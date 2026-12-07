/**
 * Authoritative game engine for Catch the Troublemaker.
 *
 * Deliberately free of HTTP / socket code so it can be unit tested with
 * `node --test`. The server owns all state; clients only send intent.
 */

import { CONFIG, ROLES, ROLE_ORDER, BOT_NAMES, spawnFor } from './config.js';

const DIRS = [[1, 0], [-1, 0], [0, 1], [0, -1]];

/** Small deterministic PRNG so a room seed always rebuilds the same map. */
export function mulberry32(seed) {
  let a = seed >>> 0;
  return function rng() {
    a |= 0;
    a = (a + 0x6d2b79f5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

export const indexOfTile = (map, c, r) => r * map.cols + c;
export const isWall = (map, c, r) =>
  c < 0 || r < 0 || c >= map.cols || r >= map.rows || map.tiles[indexOfTile(map, c, r)] === 1;

/** True when a straight ray reaches `limit` tiles without entering a wall tile. */
export function rayClear(map, x, y, dx, dy, limit) {
  const step = CONFIG.freezeRay.wallStep;
  for (let t = step; t <= limit; t += step) {
    if (isWall(map, Math.floor(x + dx * t), Math.floor(y + dy * t))) return false;
  }
  return true;
}

/** All non-wall tiles reachable from a starting tile (4-connected). */
export function floodFill(map, startC, startR) {
  const { cols, rows } = map;
  const seen = new Uint8Array(cols * rows);
  if (isWall(map, startC, startR)) return seen;
  const start = indexOfTile(map, startC, startR);
  const queue = [start];
  seen[start] = 1;
  for (let head = 0; head < queue.length; head++) {
    const cur = queue[head];
    const c = cur % cols;
    const r = (cur / cols) | 0;
    for (const [dc, dr] of DIRS) {
      const nc = c + dc;
      const nr = r + dr;
      if (isWall(map, nc, nr)) continue;
      const ni = indexOfTile(map, nc, nr);
      if (seen[ni]) continue;
      seen[ni] = 1;
      queue.push(ni);
    }
  }
  return seen;
}

const MAP_THEMES = ['urban', 'rural', 'park', 'spring', 'summer', 'autumn', 'winter'];

export function pickMapTheme(seed) {
  return MAP_THEMES[((seed ^ 0xb5297a4d) >>> 0) % MAP_THEMES.length];
}

export function generateMap(seed) {
  const { cols, rows, obstacles } = CONFIG.map;
  const rand = mulberry32(seed);
  const tiles = new Uint8Array(cols * rows);

  // Solid border.
  for (let c = 0; c < cols; c++) {
    tiles[indexOfTile({ cols }, c, 0)] = 1;
    tiles[indexOfTile({ cols }, c, rows - 1)] = 1;
  }
  for (let r = 0; r < rows; r++) {
    tiles[indexOfTile({ cols }, 0, r)] = 1;
    tiles[indexOfTile({ cols }, cols - 1, r)] = 1;
  }

  // Keep a 4x4 bubble free around every spawn so nobody starts stuck.
  const protectedZones = ROLE_ORDER.map(spawnFor).map((p) => ({
    c: Math.floor(p.x), r: Math.floor(p.y),
  }));

  let placed = 0;
  let attempts = 0;
  while (placed < obstacles && attempts < obstacles * 20) {
    attempts++;
    const c = 2 + Math.floor(rand() * (cols - 5));
    const r = 2 + Math.floor(rand() * (rows - 5));
    const w = 2 + Math.floor(rand() * 3); // 2..4
    const h = 1 + Math.floor(rand() * 3); // 1..3
    let blocked = false;
    for (const zone of protectedZones) {
      if (c <= zone.c + 4 && c + w >= zone.c - 1 && r <= zone.r + 4 && r + h >= zone.r - 1) {
        blocked = true;
        break;
      }
    }
    if (blocked) continue;
    for (let rr = r; rr < r + h && rr < rows - 1; rr++) {
      for (let cc = c; cc < c + w && cc < cols - 1; cc++) {
        tiles[indexOfTile({ cols }, cc, rr)] = 1;
      }
    }
    placed++;
  }

  const map = { cols, rows, tiles: Array.from(tiles), theme: pickMapTheme(seed) };
  const start = spawnFor('fatherA');
  map.reachable = floodFill(map, Math.floor(start.x), Math.floor(start.y));
  return map;
}

/**
 * Squared distance in half-tile units, kept as an exact integer.
 */
function sqDist2(a, b) {
  const dx = Math.round((a.x - b.x) * 2);
  const dy = Math.round((a.y - b.y) * 2);
  return dx * dx + dy * dy;
}

/**
 * Map the chosen points onto roles (0 fatherA, 1 motherA, 2 troublemakerA,
 * 3 fatherB, 4 motherB, 5 troublemakerB). All 720 permutations are tested so
 * each troublemaker starts as far as possible from its own parents; keeping a
 * family's parents together only breaks ties.
 */
function assignSpawns(points) {
  const n = points.length;
  const perm = [];
  for (let i = 0; i < n; i++) perm.push(i);
  let best = perm.slice();
  let bestScore = -1;

  const scoreOf = (order) => {
    const [fa, ma, ta, fb, mb, tb] = order.map((idx) => points[idx]);
    const nearA = Math.min(sqDist2(ta, fa), sqDist2(ta, ma));
    const nearB = Math.min(sqDist2(tb, fb), sqDist2(tb, mb));
    const parents = sqDist2(fa, ma) + sqDist2(fb, mb);
    return Math.min(nearA, nearB) * 1e9 + (nearA + nearB) * 1e6 - parents;
  };

  for (;;) {
    const score = scoreOf(perm);
    if (score > bestScore) {
      bestScore = score;
      best = perm.slice();
    }
    let k = n - 2;
    while (k >= 0 && perm[k] >= perm[k + 1]) k--;
    if (k < 0) break;
    let l = n - 1;
    while (perm[l] <= perm[k]) l--;
    const swap = perm[k];
    perm[k] = perm[l];
    perm[l] = swap;
    for (let a = k + 1, b = n - 1; a < b; a++, b--) {
      const tail = perm[a];
      perm[a] = perm[b];
      perm[b] = tail;
    }
  }

  const spawns = {};
  ROLE_ORDER.forEach((role, i) => { spawns[role] = points[best[i]]; });
  return spawns;
}

/**
 * Pick one distinct, well-separated spawn point per role for this match.
 * The choice is seeded, so every peer/server rebuilds the same points, while a
 * new match seed always shuffles them around the map.
 */
export function buildSpawns(seed, map) {
  const { cols, rows } = map;
  const rand = mulberry32((seed ^ 0xa53c9e17) >>> 0);
  const candidates = [];

  for (let r = 2; r < rows - 2; r++) {
    for (let c = 2; c < cols - 2; c++) {
      const idx = r * cols + c;
      if (map.tiles[idx] === 1 || map.reachable[idx] !== 1) continue;
      let clear = true;
      for (let dr = -1; dr <= 1 && clear; dr++) {
        for (let dc = -1; dc <= 1; dc++) {
          if (isWall(map, c + dc, r + dr)) { clear = false; break; }
        }
      }
      if (clear) candidates.push(idx);
    }
  }

  for (let i = candidates.length - 1; i > 0; i--) {
    const j = Math.floor(rand() * (i + 1));
    const swap = candidates[i];
    candidates[i] = candidates[j];
    candidates[j] = swap;
  }

  const need = ROLE_ORDER.length;
  let chosen = [];
  for (const separation of [16, 14, 12, 10, 8, 6, 4, 2, 0]) {
    chosen = [];
    for (const idx of candidates) {
      const x = (idx % cols) + 0.5;
      const y = ((idx / cols) | 0) + 0.5;
      let ok = true;
      for (const p of chosen) {
        if (Math.hypot(p.x - x, p.y - y) < separation) { ok = false; break; }
      }
      if (!ok) continue;
      chosen.push({ x, y });
      if (chosen.length === need) break;
    }
    if (chosen.length === need) break;
  }

  if (chosen.length < need) {
    const spawns = {};
    ROLE_ORDER.forEach((role) => { spawns[role] = spawnFor(role); });
    return spawns;
  }

  return assignSpawns(chosen);
}

/** First step (unit direction) of a shortest 4-connected path to a target. */
export function firstStep(map, from, to) {
  const { cols, rows } = map;
  const sc = Math.max(0, Math.min(cols - 1, Math.floor(from.x)));
  const sr = Math.max(0, Math.min(rows - 1, Math.floor(from.y)));
  const tc = Math.max(0, Math.min(cols - 1, Math.floor(to.x)));
  const tr = Math.max(0, Math.min(rows - 1, Math.floor(to.y)));
  const startIdx = indexOfTile(map, sc, sr);
  const targetIdx = indexOfTile(map, tc, tr);
  if (startIdx === targetIdx || map.tiles[targetIdx] === 1) return { dx: 0, dy: 0 };

  const prev = new Int32Array(cols * rows).fill(-1);
  const seen = new Uint8Array(cols * rows);
  const queue = [startIdx];
  seen[startIdx] = 1;
  let found = -1;
  for (let head = 0; head < queue.length && found === -1; head++) {
    const cur = queue[head];
    const c = cur % cols;
    const r = (cur / cols) | 0;
    for (const [dc, dr] of DIRS) {
      const nc = c + dc;
      const nr = r + dr;
      if (isWall(map, nc, nr)) continue;
      const ni = indexOfTile(map, nc, nr);
      if (seen[ni]) continue;
      seen[ni] = 1;
      prev[ni] = cur;
      if (ni === targetIdx) { found = ni; break; }
      queue.push(ni);
    }
  }
  if (found === -1) return { dx: 0, dy: 0 };

  let step = found;
  while (prev[step] !== -1 && prev[step] !== startIdx) step = prev[step];
  return { dx: (step % cols) - sc, dy: ((step / cols) | 0) - sr };
}

/** Choose a reachable tile that is far from a threat but still nearby. */
export function fleeTarget(map, from, threat, rand) {
  const { cols, rows } = map;
  let best = null;
  let bestScore = -Infinity;
  for (let i = 0; i < 48; i++) {
    const idx = Math.floor(rand() * map.tiles.length);
    if (map.tiles[idx] === 1 || map.reachable[idx] !== 1) continue;
    const x = (idx % cols) + 0.5;
    const y = ((idx / cols) | 0) + 0.5;
    const fromDist = Math.hypot(x - from.x, y - from.y);
    if (fromDist > 13) continue;
    const threatDist = Math.hypot(x - threat.x, y - threat.y);
    const score = threatDist - fromDist * 0.12;
    if (score > bestScore) { bestScore = score; best = { x, y }; }
  }
  return best || { x: from.x, y: from.y };
}

function canStand(map, x, y, radius) {
  const r = radius;
  return !isWall(map, Math.floor(x - r), Math.floor(y - r))
    && !isWall(map, Math.floor(x + r), Math.floor(y - r))
    && !isWall(map, Math.floor(x - r), Math.floor(y + r))
    && !isWall(map, Math.floor(x + r), Math.floor(y + r));
}

export function moveWithCollision(entity, dir, speed, dt, map) {
  let { dx, dy } = dir;
  const length = Math.hypot(dx, dy);
  if (length < 0.001) return;
  dx /= length;
  dy /= length;
  const nx = entity.x + dx * speed * dt;
  const ny = entity.y + dy * speed * dt;
  const radius = CONFIG.playerRadius;
  if (canStand(map, nx, entity.y, radius)) entity.x = nx;
  if (canStand(map, entity.x, ny, radius)) entity.y = ny;
}

const round2 = (n) => Math.round(n * 100) / 100;

export class Match {
  constructor({ id, seed, humans = [], now = Date.now() }) {
    this.id = id;
    this.seed = seed;
    this.map = generateMap(seed);
    this.spawns = buildSpawns(seed, this.map);
    this.rand = mulberry32(seed ^ 0x9e3779b9);
    // A separate stream keeps item timing from shifting coin spawns. The
    // venenous roll has its own stream so meal placement stays unchanged.
    this.itemRand = mulberry32(seed ^ 0x51f0e7a3);
    this.venomRand = mulberry32(seed ^ 0x2f4d7b19);

    this.players = humans.map((h) => this.makePlayer(h));
    for (const role of ROLE_ORDER) {
      if (!this.players.some((p) => p.role === role)) {
        this.players.push(this.makePlayer({
          id: `bot-${role}-${id}`, name: BOT_NAMES[role], role, isBot: true,
        }));
      }
    }
    // Head start: nobody can be caught in the first few seconds.
    for (const p of this.players) {
      if (p.team === 'troublemakers') p.graceUntil = now + CONFIG.startGraceMs;
    }

    this.coins = [];
    this.respawns = [];
    this.nextCoinId = 1;
    this.freezeRay = null;
    this.scheduleFreezeRay(now, true);
    this.happyMeals = [];
    this.nextHappyMealAt = [];
    this.lastHappyMealAt = [];
    for (let slot = 0; slot < CONFIG.happyMeal.maxItems; slot++) {
      this.scheduleHappyMeal(now, true, slot);
    }
    this.spawnable = [];
    for (let i = 0; i < this.map.tiles.length; i++) {
      if (this.map.tiles[i] === 1 || this.map.reachable[i] !== 1) continue;
      const c = i % this.map.cols;
      const r = (i / this.map.cols) | 0;
      if (ROLE_ORDER.some((role) => {
        const s = this.spawns[role];
        return Math.abs(s.x - (c + 0.5)) < 1.5 && Math.abs(s.y - (r + 0.5)) < 1.5;
      })) continue;
      this.spawnable.push(i);
    }
    for (let i = 0; i < CONFIG.initialCoins; i++) this.spawnCoin();

    this.status = 'playing';
    // Pause keeps every deadline in "game time". While paused, gameNow() is frozen;
    // on resume the whole pause window is added to the offset, so the match clock
    // and all cooldowns continue exactly where they stopped.
    this.pausedAt = null;
    this.pausedTotalMs = 0;
    this.startedAt = now;
    this.endsAt = now + CONFIG.gameDurationMs;
    this.tickCount = 0;
    this.events = [];
    this.result = null;
    this.lastCatcherId = null;
    this.lastCaughtId = null;
    this.stats = { catches: 0, coinsCollected: 0, confiscated: 0 };
  }

  makePlayer(human) {
    const meta = ROLES[human.role];
    const spawn = this.spawns[human.role];
    const faceX = CONFIG.map.cols / 2 - spawn.x;
    const faceY = CONFIG.map.rows / 2 - spawn.y;
    const faceLen = Math.hypot(faceX, faceY) || 1;
    return {
      id: human.id,
      name: String(human.name || 'Player').slice(0, 24),
      role: human.role,
      family: meta.family,
      team: meta.team,
      color: meta.color,
      shape: meta.shape,
      isBot: !!human.isBot,
      x: spawn.x,
      y: spawn.y,
      intent: { dx: 0, dy: 0 },
      facingX: faceX / faceLen,
      facingY: faceY / faceLen,
      sprintHeld: false,
      sprintUntil: 0,
      sprintReadyAt: 0,
      coins: 0,
      lives: meta.team === 'troublemakers' ? CONFIG.livesPerTroublemaker : 0,
      eliminated: false,
      respawnAt: 0,
      graceUntil: 0,
      nextConfiscateAt: 0,
      hasFreezeRay: false,
      useHeld: false,
      frozenUntil: 0,
      boostUntil: 0,
      slowUntil: 0,
      connected: !human.isBot,
      nextThink: 0,
    };
  }

  spawnCoin(at = 0) {
    if (this.coins.length >= CONFIG.maxCoins) return;
    if (this.spawnable.length === 0) return;
    const idx = this.spawnable[Math.floor(this.rand() * this.spawnable.length)];
    this.coins.push({
      id: this.nextCoinId++,
      x: (idx % this.map.cols) + 0.5,
      y: ((idx / this.map.cols) | 0) + 0.5,
      activeAt: at,
      spawnAt: at,
    });
  }

  scheduleFreezeRay(now, first = false) {
    const cfg = CONFIG.freezeRay;
    const min = first ? cfg.firstSpawnMinMs : cfg.respawnMinMs;
    const max = first ? cfg.firstSpawnMaxMs : cfg.respawnMaxMs;
    this.nextFreezeRayAt = now + min + this.itemRand() * (max - min);
  }

  spawnFreezeRay(now) {
    if (this.freezeRay || this.spawnable.length === 0) return;
    let chosen = this.spawnable[Math.floor(this.itemRand() * this.spawnable.length)];
    for (let attempt = 0; attempt < 10; attempt++) {
      const idx = this.spawnable[Math.floor(this.itemRand() * this.spawnable.length)];
      const x = (idx % this.map.cols) + 0.5;
      const y = ((idx / this.map.cols) | 0) + 0.5;
      const occupied = this.players.some((p) =>
        !p.eliminated && now >= p.respawnAt && Math.hypot(p.x - x, p.y - y) < 3);
      if (!occupied) { chosen = idx; break; }
    }
    this.freezeRay = {
      x: (chosen % this.map.cols) + 0.5,
      y: ((chosen / this.map.cols) | 0) + 0.5,
    };
    this.events.push({
      type: 'freezeRaySpawn', x: this.freezeRay.x, y: this.freezeRay.y, now,
    });
  }

  pickupFreezeRay(player, now) {
    if (!this.freezeRay || player.hasFreezeRay) return;
    player.hasFreezeRay = true;
    this.events.push({
      type: 'freezeRayPickup', id: player.id, x: player.x, y: player.y, now,
    });
    this.freezeRay = null;
    this.scheduleFreezeRay(now);
  }

  scheduleHappyMeal(now, first, slot) {
    const cfg = CONFIG.happyMeal;
    const min = first ? cfg.firstSpawnMinMs : cfg.respawnMinMs;
    const max = first ? cfg.firstSpawnMaxMs : cfg.respawnMaxMs;
    this.nextHappyMealAt[slot] = now + min + this.itemRand() * (max - min);
  }

  spawnHappyMeal(now, slot) {
    const cfg = CONFIG.happyMeal;
    if (this.happyMeals.some((m) => m.slot === slot) || this.spawnable.length === 0) return;
    let chosen = null;
    for (let attempt = 0; attempt < 16; attempt++) {
      const idx = this.spawnable[Math.floor(this.itemRand() * this.spawnable.length)];
      const x = (idx % this.map.cols) + 0.5;
      const y = ((idx / this.map.cols) | 0) + 0.5;
      const occupied = this.players.some((p) =>
        !p.eliminated && now >= p.respawnAt && Math.hypot(p.x - x, p.y - y) < 3);
      const duplicate = this.happyMeals.some((m) => Math.hypot(m.x - x, m.y - y) < 0.5)
        || this.sameHappyMealPoint(this.lastHappyMealAt[slot], x, y)
        || (this.freezeRay && Math.hypot(this.freezeRay.x - x, this.freezeRay.y - y) < 0.5);
      if (!occupied && !duplicate) { chosen = idx; break; }
    }
    if (chosen === null) {
      // Even when every candidate is near an actor, never farm the tile that
      // was just consumed if any other spawnable tile exists.
      const alternatives = this.spawnable.filter((idx) => {
        const x = (idx % this.map.cols) + 0.5;
        const y = ((idx / this.map.cols) | 0) + 0.5;
        return !this.sameHappyMealPoint(this.lastHappyMealAt[slot], x, y)
          && !this.happyMeals.some((m) => Math.hypot(m.x - x, m.y - y) < 0.5)
          && !(this.freezeRay && Math.hypot(this.freezeRay.x - x, this.freezeRay.y - y) < 0.5);
      });
      const pool = alternatives.length > 0 ? alternatives : this.spawnable;
      chosen = pool[Math.floor(this.itemRand() * pool.length)];
    }
    const meal = {
      slot,
      x: (chosen % this.map.cols) + 0.5,
      y: ((chosen / this.map.cols) | 0) + 0.5,
      venenous: this.venomRand() < cfg.venenousChance,
    };
    this.happyMeals.push(meal);
    this.events.push({
      type: 'happyMealSpawn', x: meal.x, y: meal.y, now,
    });
  }

  sameHappyMealPoint(point, x, y) {
    return !!point && Math.abs(point.x - x) < 0.01 && Math.abs(point.y - y) < 0.01;
  }

  pickupHappyMeal(player, meal, now) {
    const cfg = CONFIG.happyMeal;
    const index = this.happyMeals.indexOf(meal);
    if (index < 0 || player.team !== 'troublemakers' || player.eliminated
        || now < player.respawnAt || now < player.frozenUntil) return;
    this.happyMeals.splice(index, 1);
    this.lastHappyMealAt[meal.slot] = { x: meal.x, y: meal.y };

    const venenous = !!meal.venenous;
    let killed = false;
    if (venenous) {
      player.lives -= cfg.venenousLivesLoss;
      player.boostUntil = 0;
      player.slowUntil = now + cfg.boostMs;
      if (player.lives <= 0) {
        // The last life behaves like a grounding: coins and a carried ray are
        // lost, but no parent gets a catch credit or a catch event.
        player.lives = 0;
        killed = true;
        const dropped = player.coins;
        player.coins = 0;
        for (let i = 0; i < dropped; i++) this.respawns.push(now + 200 + i * 45);
        if (player.hasFreezeRay) {
          player.hasFreezeRay = false;
          player.useHeld = false;
          this.scheduleFreezeRay(now);
        }
        player.eliminated = true;
        player.intent = { dx: 0, dy: 0 };
        player.frozenUntil = 0;
        player.slowUntil = 0;
      }
    } else {
      player.lives += cfg.livesGain;
      player.boostUntil = now + cfg.boostMs;
      player.slowUntil = 0;
    }

    this.events.push({
      type: 'happyMealPickup', id: player.id, x: meal.x, y: meal.y,
      value: venenous ? -cfg.venenousLivesLoss : cfg.livesGain,
      venenous, livesLeft: player.lives, killed, now,
    });
    // A fresh full window starts from the grab; the next meal is placed on a
    // different tile, so the same square is never farmed twice in a row.
    this.scheduleHappyMeal(now, false, meal.slot);
  }

  rayHitsTarget(shooter, target, dx, dy, now) {
    if (target.id === shooter.id || target.team === shooter.team) return false;
    if (target.eliminated || now < target.respawnAt) return false;
    const cfg = CONFIG.freezeRay;
    const vx = target.x - shooter.x;
    const vy = target.y - shooter.y;
    const along = vx * dx + vy * dy;
    if (along < 0 || along > cfg.length) return false;
    if (Math.abs(vx * dy - vy * dx) > cfg.hitRadius) return false;
    return rayClear(this.map, shooter.x, shooter.y, dx, dy, Math.max(cfg.wallStep, along));
  }

  /** Consumes the held item and freezes every opponent along the straight ray. */
  fireFreezeRay(shooter, now, aimX = shooter.facingX, aimY = shooter.facingY) {
    if (!shooter.hasFreezeRay || shooter.eliminated || now < shooter.frozenUntil) return false;
    shooter.hasFreezeRay = false;
    let dx = Number(aimX) || 0;
    let dy = Number(aimY) || 0;
    const len = Math.hypot(dx, dy);
    if (len < 0.001) { dx = shooter.facingX; dy = shooter.facingY; }
    else { dx /= len; dy /= len; }
    shooter.facingX = dx;
    shooter.facingY = dy;

    const hits = this.players.filter((p) => this.rayHitsTarget(shooter, p, dx, dy, now));
    this.events.push({
      type: 'freezeRay', id: shooter.id, by: shooter.id,
      x: shooter.x, y: shooter.y, facingX: round2(dx), facingY: round2(dy),
      value: hits.length, now,
    });
    for (const target of hits) {
      target.frozenUntil = Math.max(target.frozenUntil, now + CONFIG.freezeRay.freezeMs);
      this.events.push({
        type: 'freeze', id: target.id, by: shooter.id,
        x: target.x, y: target.y, value: CONFIG.freezeRay.freezeMs, now,
      });
    }
    // Restart the full respawn window from the shot, not from the earlier pickup.
    this.scheduleFreezeRay(now);
    return true;
  }

  /**
   * Bots save the item for their own family match-up: a parent wants the child it
   * can catch, and a troublemaker wants the parent that can catch it. The target
   * must be close and in a clear line, so bots do not waste shots across the map.
   */
  botUseFreezeRay(bot, now) {
    if (!bot.hasFreezeRay || bot.eliminated || now < bot.frozenUntil || now < bot.respawnAt) return;
    const wantedTeam = bot.team === 'parents' ? 'troublemakers' : 'parents';
    let best = null;
    let bestDist = Infinity;
    for (const p of this.players) {
      if (p.team !== wantedTeam || p.family !== bot.family) continue;
      if (p.eliminated || now < p.respawnAt) continue;
      const dist = Math.hypot(p.x - bot.x, p.y - bot.y);
      if (dist > CONFIG.freezeRay.botUseRange || dist >= bestDist) continue;
      const dx = (p.x - bot.x) / (dist || 1);
      const dy = (p.y - bot.y) / (dist || 1);
      if (!rayClear(this.map, bot.x, bot.y, dx, dy, dist)) continue;
      best = p;
      bestDist = dist;
    }
    if (!best) return;
    this.fireFreezeRay(bot, now, best.x - bot.x, best.y - bot.y);
  }

  getPlayer(playerId) {
    return this.players.find((p) => p.id === playerId);
  }

  setDisconnected(playerId, disconnected) {
    const p = this.getPlayer(playerId);
    if (!p || p.id.startsWith('bot-')) return;
    p.connected = !disconnected;
    // A disconnected human is taken over by a bot so the match can continue.
    p.isBot = disconnected;
    if (disconnected) p.intent = { dx: 0, dy: 0 };
  }

  get paused() {
    return this.pausedAt != null;
  }

  gameNow(now = Date.now()) {
    const at = this.pausedAt == null ? now : this.pausedAt;
    return at - this.pausedTotalMs;
  }

  pause(now = Date.now()) {
    if (this.status !== 'playing' || this.pausedAt != null) return false;
    this.pausedAt = now;
    return true;
  }

  resume(now = Date.now()) {
    if (this.pausedAt == null) return false;
    this.pausedTotalMs += Math.max(0, now - this.pausedAt);
    this.pausedAt = null;
    return true;
  }

  setInput(playerId, input, now = Date.now()) {
    if (this.paused) return;
    now = this.gameNow(now);
    const p = this.getPlayer(playerId);
    if (!p || p.eliminated || now < p.respawnAt) return;

    const use = !!input?.use;
    const frozen = now < p.frozenUntil;
    if (frozen) {
      p.intent = { dx: 0, dy: 0 };
      p.useHeld = use;
      p.sprintHeld = !!input?.sprint;
      return;
    }

    const dx = Math.max(-1, Math.min(1, Number(input?.dx) || 0));
    const dy = Math.max(-1, Math.min(1, Number(input?.dy) || 0));
    p.intent = { dx, dy };
    const len = Math.hypot(dx, dy);
    if (len > 0.001) { p.facingX = dx / len; p.facingY = dy / len; }

    const sprint = !!input?.sprint;
    if (sprint && !p.sprintHeld && now >= p.sprintReadyAt) this.triggerSprint(p, now);
    p.sprintHeld = sprint;

    if (use && !p.useHeld) this.fireFreezeRay(p, now);
    p.useHeld = use;
  }

  triggerSprint(player, now) {
    player.sprintUntil = now + CONFIG.sprint.durationMs;
    player.sprintReadyAt = now + CONFIG.sprint.cooldownMs;
    this.events.push({ type: 'sprint', id: player.id, x: player.x, y: player.y, now });
  }

  thinkBot(p, now) {
    if (now < p.nextThink || now < p.frozenUntil) return;
    p.nextThink = now + 300 + Math.floor(this.rand() * 180);

    // A bot that is near a floor pickup goes for it instead of its usual route.
    if (this.freezeRay && !p.hasFreezeRay && !p.eliminated && now >= p.respawnAt &&
        Math.hypot(this.freezeRay.x - p.x, this.freezeRay.y - p.y)
          <= CONFIG.freezeRay.botSeekRadius) {
      p.intent = firstStep(this.map, p, this.freezeRay);
      return;
    }

    // Only kids can eat a Happy Meal, so parent bots ignore it entirely.
    if (p.team === 'troublemakers' && !p.eliminated && now >= p.respawnAt) {
      let meal = null;
      let mealDist = Infinity;
      for (const m of this.happyMeals) {
        const dist = Math.hypot(m.x - p.x, m.y - p.y);
        if (dist < mealDist) { mealDist = dist; meal = m; }
      }
      if (meal && mealDist <= CONFIG.happyMeal.botSeekRadius) {
        p.intent = firstStep(this.map, p, meal);
        return;
      }
    }

    if (p.team === 'parents') {
      const child = this.players.find((q) =>
        q.team === 'troublemakers' && q.family === p.family && !q.eliminated);
      if (child) {
        const dist = Math.hypot(child.x - p.x, child.y - p.y);
        p.intent = firstStep(this.map, p, child);
        if (dist > 1.3 && dist < 5 && now >= p.sprintReadyAt) this.triggerSprint(p, now);
      } else {
        const coin = this.nearestCoin(p);
        p.intent = coin ? firstStep(this.map, p, coin) : { dx: 0, dy: 0 };
      }
      this.botUseFreezeRay(p, now);
      return;
    }

    // Troublemaker bot: run away from own parents, otherwise collect coins.
    const threats = this.players.filter((q) => q.team === 'parents' && q.family === p.family);
    let nearest = null;
    let nearestDist = Infinity;
    for (const t of threats) {
      const d = Math.hypot(t.x - p.x, t.y - p.y);
      if (d < nearestDist) { nearestDist = d; nearest = t; }
    }
    if (nearest && nearestDist < 6) {
      const target = fleeTarget(this.map, p, nearest, this.rand);
      p.intent = firstStep(this.map, p, target);
      if (nearestDist < 4.5 && now >= p.sprintReadyAt) this.triggerSprint(p, now);
    } else {
      const coin = this.nearestCoin(p, threats);
      p.intent = coin ? firstStep(this.map, p, coin) : { dx: 0, dy: 0 };
    }
    this.botUseFreezeRay(p, now);
  }

  nearestCoin(from, avoid = []) {
    let best = null;
    let bestScore = Infinity;
    for (const coin of this.coins) {
      const d = Math.hypot(coin.x - from.x, coin.y - from.y);
      let score = d;
      for (const a of avoid) {
        score += Math.max(0, 6 - Math.hypot(coin.x - a.x, coin.y - a.y)) * 0.8;
      }
      if (score < bestScore) { bestScore = score; best = coin; }
    }
    return best;
  }

  tick(now = Date.now(), dt = CONFIG.tickMs / 1000) {
    if (this.status !== 'playing' || this.paused) return;
    now = this.gameNow(now);
    this.tickCount++;

    // Scheduled coin respawns (including coins dropped by a caught child).
    for (let i = this.respawns.length - 1; i >= 0; i--) {
      if (now >= this.respawns[i]) {
        this.respawns.splice(i, 1);
        this.spawnCoin(now);
      }
    }

    // Only one Freeze Ray exists at a time: on the floor or in an inventory.
    if (!this.freezeRay && !this.players.some((p) => p.hasFreezeRay)
        && now >= this.nextFreezeRayAt) {
      this.spawnFreezeRay(now);
    }

    // Each Happy Meal slot owns its own timer, so at most two can be on the map.
    for (let slot = 0; slot < CONFIG.happyMeal.maxItems; slot++) {
      if (this.happyMeals.some((m) => m.slot === slot)) continue;
      if (now >= this.nextHappyMealAt[slot]) this.spawnHappyMeal(now, slot);
    }

    for (const p of this.players) {
      if (p.isBot) this.thinkBot(p, now);
      if (p.eliminated || now < p.respawnAt || now < p.frozenUntil) continue;
      let mult = now < p.sprintUntil
        ? (p.team === 'parents' ? CONFIG.sprint.multiplierParents : CONFIG.sprint.multiplierTroublemakers)
        : 1;
      if (now < p.boostUntil) mult *= CONFIG.happyMeal.speedMultiplier;
      if (now < p.slowUntil) mult *= CONFIG.happyMeal.venenousSpeedMultiplier;
      moveWithCollision(p, p.intent, CONFIG.speed[p.team] * mult, dt, this.map);
    }

    if (this.freezeRay) {
      for (const p of this.players) {
        if (p.eliminated || now < p.respawnAt || now < p.frozenUntil) continue;
        if (Math.hypot(this.freezeRay.x - p.x, this.freezeRay.y - p.y)
            > CONFIG.freezeRay.pickupRadius) continue;
        this.pickupFreezeRay(p, now);
        break;
      }
    }

    // Happy Meals are consumed on contact and only by the kids who need them.
    for (let i = this.happyMeals.length - 1; i >= 0; i--) {
      const meal = this.happyMeals[i];
      for (const p of this.players) {
        if (p.team !== 'troublemakers' || p.eliminated || now < p.respawnAt
            || now < p.frozenUntil) continue;
        if (Math.hypot(meal.x - p.x, meal.y - p.y) > CONFIG.happyMeal.pickupRadius) continue;
        this.pickupHappyMeal(p, meal, now);
        break;
      }
    }

    // Coin interactions. Parents confiscate, troublemakers collect.
    for (const p of this.players) {
      if (p.eliminated || now < p.respawnAt || now < p.frozenUntil) continue;
      for (let i = this.coins.length - 1; i >= 0; i--) {
        const coin = this.coins[i];
        if (now < coin.activeAt) continue;
        if (p.team === 'parents' && now < p.nextConfiscateAt) continue;
        if (Math.hypot(coin.x - p.x, coin.y - p.y) > CONFIG.coinPickupRadius) continue;
        this.coins.splice(i, 1);
        if (p.team === 'troublemakers') {
          p.coins += 1;
          this.stats.coinsCollected++;
          this.events.push({ type: 'coin', id: p.id, x: coin.x, y: coin.y, now });
        } else {
          p.nextConfiscateAt = now + CONFIG.confiscateCooldownMs;
          this.stats.confiscated++;
          this.events.push({ type: 'confiscate', id: p.id, x: coin.x, y: coin.y, now });
        }
        this.respawns.push(now + CONFIG.coinRespawnMs);
        break; // one coin per tick per player keeps movement readable
      }
    }

    // THE core rule: only the parents of the SAME family can catch their child.
    for (const parent of this.players) {
      if (parent.team !== 'parents' || now < parent.frozenUntil) continue;
      for (const child of this.players) {
        if (child.team !== 'troublemakers' || child.family !== parent.family) continue;
        if (child.eliminated || now < child.respawnAt || now < child.graceUntil) continue;
        if (Math.hypot(child.x - parent.x, child.y - parent.y) > CONFIG.catchRadius) continue;
        this.catchChild(parent, child, now);
      }
    }

    this.checkWin(now);
    if (this.events.length > CONFIG.maxEvents) {
      this.events.splice(0, this.events.length - CONFIG.maxEvents);
    }
  }

  catchChild(parent, child, now) {
    child.lives -= 1;
    this.stats.catches++;
    this.lastCatcherId = parent.id;
    this.lastCaughtId = child.id;
    const dropped = child.coins;
    child.coins = 0;
    for (let i = 0; i < dropped; i++) this.respawns.push(now + 200 + i * 45);

    // A grounded carrier loses the item immediately; it is not dropped where
    // they fell. The full respawn window starts again from the catch.
    if (child.hasFreezeRay) {
      child.hasFreezeRay = false;
      child.useHeld = false;
      this.scheduleFreezeRay(now);
    }

    this.events.push({
      type: 'catch', by: parent.id, id: child.id, family: child.family,
      dropped, livesLeft: child.lives, x: child.x, y: child.y, now,
    });

    if (child.lives <= 0) {
      child.eliminated = true;
    } else {
      const spawn = this.spawns[child.role];
      child.x = spawn.x;
      child.y = spawn.y;
      child.respawnAt = now + CONFIG.respawnMs;
      child.graceUntil = now + CONFIG.respawnMs + CONFIG.graceMs;
      child.intent = { dx: 0, dy: 0 };
    }
    child.frozenUntil = 0;
    child.boostUntil = 0; // a grounded kid starts the next life at normal speed
    child.slowUntil = 0;
  }

  checkWin(now) {
    const troublemakers = this.players.filter((p) => p.team === 'troublemakers');
    const winner = troublemakers.find((p) => p.coins >= CONFIG.coinGoal);
    if (winner) {
      this.finish('troublemakers', winner, 'reached the coin goal', now);
      return;
    }
    if (troublemakers.every((p) => p.eliminated)) {
      const catcher = this.getPlayer(this.lastCatcherId) || null;
      this.finish('parents', catcher, 'both troublemakers were grounded', now);
      return;
    }
    if (now >= this.endsAt) {
      this.finish('parents', null, 'time ran out before the coin goal', now);
    }
  }

  finish(winnerTeam, winnerPlayer, reason, now = Date.now()) {
    if (this.result) return;
    this.status = 'finished';
    // The result screen plays the winning kid's line on a troublemaker win and
    // the last grounded kid's line on a parents win (timeout included).
    const speaker = winnerTeam === 'troublemakers'
      ? winnerPlayer
      : this.getPlayer(this.lastCaughtId)
        || this.players.find((p) => p.team === 'troublemakers' && p.eliminated)
        || this.players.find((p) => p.team === 'troublemakers');
    this.result = {
      winnerTeam,
      winnerId: winnerPlayer ? winnerPlayer.id : null,
      winnerName: winnerPlayer ? winnerPlayer.name : 'The parents',
      dialogueId: speaker ? speaker.id : null,
      dialogueRole: speaker ? speaker.role : null,
      reason,
      durationMs: Math.min(now - this.startedAt, CONFIG.gameDurationMs),
      goal: CONFIG.coinGoal,
      stats: { ...this.stats },
      standings: this.players.map((p) => ({
        id: p.id, name: p.name, role: p.role, team: p.team,
        coins: p.coins, lives: p.lives, eliminated: p.eliminated,
      })),
      finishedAt: now,
    };
    this.events.push({ type: 'finish', winnerTeam, winnerId: this.result.winnerId, now });
  }

  drainEvents() {
    const out = this.events;
    this.events = [];
    return out;
  }

  getSnapshot(now = Date.now(), full = false) {
    now = this.gameNow(now);
    const snap = {
      status: this.status,
      paused: this.paused,
      now,
      tick: this.tickCount,
      remainingMs: Math.max(0, this.endsAt - now),
      goal: CONFIG.coinGoal,
      coins: this.coins
        .filter((c) => now >= c.activeAt)
        .map((c) => ({ id: c.id, x: round2(c.x), y: round2(c.y) })),
      freezeRay: this.freezeRay
        ? { x: round2(this.freezeRay.x), y: round2(this.freezeRay.y) }
        : null,
      happyMeals: this.happyMeals.map((m) => ({
        x: round2(m.x), y: round2(m.y), venenous: !!m.venenous,
      })),
      players: this.players.map((p) => ({
        id: p.id,
        name: p.name,
        role: p.role,
        team: p.team,
        family: p.family,
        color: p.color,
        shape: p.shape,
        x: round2(p.x),
        y: round2(p.y),
        coins: p.coins,
        lives: p.lives,
        eliminated: p.eliminated,
        respawnIn: Math.max(0, p.respawnAt - now),
        grace: now < p.graceUntil,
        sprintIn: Math.max(0, p.sprintReadyAt - now),
        sprinting: now < p.sprintUntil,
        hasFreezeRay: p.hasFreezeRay,
        frozen: now < p.frozenUntil,
        frozenIn: Math.max(0, p.frozenUntil - now),
        boosted: now < p.boostUntil,
        boostIn: Math.max(0, p.boostUntil - now),
        slowed: now < p.slowUntil,
        slowIn: Math.max(0, p.slowUntil - now),
        facingX: round2(p.facingX),
        facingY: round2(p.facingY),
        isBot: p.isBot,
        connected: p.connected,
      })),
      events: this.events.slice(-8),
      result: this.result,
    };
    if (full) {
      snap.map = {
        cols: this.map.cols,
        rows: this.map.rows,
        tiles: this.map.tiles.join(''),
        theme: this.map.theme || 'urban',
      };
    }
    return snap;
  }

  getResult() {
    return {
      status: this.status,
      finished: !!this.result,
      result: this.result,
    };
  }
}
