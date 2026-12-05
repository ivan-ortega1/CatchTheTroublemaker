import test from 'node:test';
import assert from 'node:assert/strict';

import {
  Match, buildSpawns, generateMap, firstStep, isWall, moveWithCollision, rayClear,
} from '../server/engine.js';
import { CONFIG, ROLE_ORDER } from '../server/config.js';

const NOW = 1_000_000;

function human(id, role) {
  return { id, name: id, role };
}

test('map generation is deterministic per seed and has solid borders', () => {
  const a = generateMap(12345);
  const b = generateMap(12345);
  const c = generateMap(999);
  assert.deepEqual(a.tiles, b.tiles);
  assert.notDeepEqual(a.tiles, c.tiles);
  for (let x = 0; x < a.cols; x++) {
    assert.equal(isWall(a, x, 0), true);
    assert.equal(isWall(a, x, a.rows - 1), true);
  }
  for (let y = 0; y < a.rows; y++) {
    assert.equal(isWall(a, 0, y), true);
    assert.equal(isWall(a, a.cols - 1, y), true);
  }
  assert.ok(a.reachable.some((v) => v === 1), 'there must be reachable free tiles');
});

test('each match shuffles distinct spawns and keeps kids away from their parents', () => {
  for (let seed = 1; seed <= 40; seed++) {
    const map = generateMap(seed);
    const spawns = buildSpawns(seed, map);
    const points = ROLE_ORDER.map((role) => spawns[role]);

    const keys = new Set(points.map((p) => `${p.x},${p.y}`));
    assert.equal(keys.size, ROLE_ORDER.length, 'every role needs its own tile');

    for (const p of points) {
      const c = Math.floor(p.x);
      const r = Math.floor(p.y);
      assert.equal(isWall(map, c, r), false, 'spawns must be on open tiles');
      assert.equal(map.reachable[r * map.cols + c], 1, 'spawns must be reachable');
    }

    for (let i = 0; i < points.length; i++) {
      for (let j = i + 1; j < points.length; j++) {
        const gap = Math.hypot(points[i].x - points[j].x, points[i].y - points[j].y);
        assert.ok(gap >= 4, 'spawns must not clump together');
      }
    }

    const nearestParent = (kid, a, b) => Math.min(
      Math.hypot(kid.x - a.x, kid.y - a.y),
      Math.hypot(kid.x - b.x, kid.y - b.y),
    );
    assert.ok(nearestParent(spawns.troublemakerA, spawns.fatherA, spawns.motherA) >= 8,
      'troublemakerA must start away from its own parents');
    assert.ok(nearestParent(spawns.troublemakerB, spawns.fatherB, spawns.motherB) >= 8,
      'troublemakerB must start away from its own parents');
  }
});

test('firstStep walks around walls instead of into them', () => {
  const map = generateMap(7);
  const from = { x: 2.5, y: 2.5 };
  const to = { x: 8.5, y: 2.5 };
  const step = firstStep(map, from, to);
  const next = { x: from.x + step.dx, y: from.y + step.dy };
  assert.ok(Math.abs(step.dx) + Math.abs(step.dy) === 1);
  assert.equal(isWall(map, Math.floor(next.x), Math.floor(next.y)), false);
});

test('movement collision never places a player inside a wall', () => {
  const map = generateMap(42);
  const entity = { x: 2.5, y: 2.5 };
  for (let i = 0; i < 200; i++) {
    moveWithCollision(entity, { dx: 1, dy: 0.4 }, 8, 0.05, map);
    assert.equal(isWall(map, Math.floor(entity.x), Math.floor(entity.y)), false);
  }
});

test('empty role slots are filled by bots so any room is playable', () => {
  const match = new Match({ id: 'T1', seed: 1, humans: [human('u1', 'fatherA')], now: NOW });
  assert.equal(match.players.length, 6);
  assert.deepEqual(
    ROLE_ORDER.every((role) => match.players.some((p) => p.role === role)),
    true,
  );
  assert.equal(match.players.filter((p) => p.isBot).length, 5);
});

test('a troublemaker collects a coin but a parent only confiscates it', () => {
  const match = new Match({ id: 'T2', seed: 2, humans: [], now: NOW });
  const child = match.getPlayer('bot-troublemakerA-T2');
  match.coins = [{ id: 1, x: child.x, y: child.y, activeAt: 0, spawnAt: 0 }];
  match.tick(NOW, 0.05);
  assert.equal(child.coins, 1);
  assert.equal(match.stats.coinsCollected, 1);

  const match2 = new Match({ id: 'T3', seed: 2, humans: [], now: NOW });
  match2.coins = [{ id: 1, x: 3.5, y: 3.5, activeAt: 0, spawnAt: 0 }];
  const dad2 = match2.getPlayer('bot-fatherA-T3');
  dad2.x = 3.5; dad2.y = 3.5;
  match2.tick(NOW, 0.05);
  assert.equal(match2.stats.confiscated, 1);
  assert.equal(match2.players.filter((p) => p.team === 'troublemakers').every((p) => p.coins === 0), true);
});

test('only the parents of the same family can catch their child', () => {
  const match = new Match({ id: 'T4', seed: 3, humans: [], now: NOW });
  match.coins = [];
  const dadA = match.getPlayer('bot-fatherA-T4');
  const childA = match.getPlayer('bot-troublemakerA-T4');
  const dadB = match.getPlayer('bot-fatherB-T4');
  childA.graceUntil = 0; // skip the deliberate 5s head start for this rule test

  // Wrong parent sits exactly on top of the child: no catch.
  dadB.x = childA.x; dadB.y = childA.y;
  match.tick(NOW, 0.05);
  assert.equal(childA.lives, CONFIG.livesPerTroublemaker);
  assert.equal(match.stats.catches, 0);

  // Right parent catches, child drops coins and respawns with grace.
  childA.coins = 7;
  dadA.x = childA.x; dadA.y = childA.y;
  match.tick(NOW + 50, 0.05);
  assert.equal(childA.lives, CONFIG.livesPerTroublemaker - 1);
  assert.equal(childA.coins, 0);
  assert.ok(childA.respawnAt > NOW);
  assert.ok(match.respawns.length >= 7, 'dropped coins are scheduled to respawn');
});

test('a grounded human stays in snapshots so clients can switch to spectating', () => {
  const match = new Match({
    id: 'T9', seed: 9, humans: [human('kid', 'troublemakerA'), human('dad', 'fatherA')], now: NOW,
  });
  match.coins = [];
  const child = match.getPlayer('kid');
  const dad = match.getPlayer('dad');
  child.graceUntil = 0;
  child.lives = 1;
  child.coins = 4;
  dad.x = child.x; dad.y = child.y;
  match.tick(NOW, 0.05);

  assert.equal(child.eliminated, true);
  const shown = match.getSnapshot(NOW + 50, false).players.find((p) => p.id === 'kid');
  assert.equal(shown.eliminated, true, 'the eliminated flag drives spectator mode');
  assert.equal(shown.connected, true, 'grounding a kid must not disconnect the human');
  assert.equal(shown.isBot, false, 'a grounded human seat is never taken by a bot');
  assert.equal(shown.lives, 0);
  assert.equal(shown.coins, 0);

  const before = { x: child.x, y: child.y };
  match.setInput('kid', { dx: 1, dy: 0, sprint: true }, NOW + 100);
  match.tick(NOW + 150, 0.05);
  assert.deepEqual({ x: child.x, y: child.y }, before, 'spectator input never moves the grounded actor');
});

test('pause freezes the match clock and simulation until resumed', () => {
  const match = new Match({
    id: 'TPAUSE', seed: 9, humans: [human('kid', 'troublemakerA')], now: NOW,
  });
  match.tick(NOW, 0.05);
  const kid = match.getPlayer('kid');
  const before = match.getSnapshot(NOW, false);
  assert.equal(before.paused, false);

  assert.equal(match.pause(NOW + 1000), true);
  assert.equal(match.paused, true);
  const frozen = match.getSnapshot(NOW + 1000, false);
  match.setInput('kid', { dx: 1, dy: 0, sprint: false }, NOW + 2000);
  match.tick(NOW + 10_000, 0.05);
  const during = match.getSnapshot(NOW + 10_000, false);
  assert.equal(during.paused, true);
  assert.equal(during.remainingMs, frozen.remainingMs, 'the timer must not drain while paused');
  assert.equal(during.tick, before.tick, 'no simulation ticks while paused');
  assert.equal(kid.intent.dx, 0, 'input posted while paused is ignored');

  assert.equal(match.resume(NOW + 20_000), true);
  match.tick(NOW + 20_050, 0.05);
  const after = match.getSnapshot(NOW + 20_050, false);
  assert.equal(after.paused, false);
  assert.equal(after.tick, before.tick + 1);
  assert.equal(after.remainingMs, during.remainingMs - 50, 'the clock resumes where it stopped');
});

test('reaching the coin goal wins for the troublemakers', () => {
  const match = new Match({ id: 'T5', seed: 4, humans: [], now: NOW });
  const child = match.getPlayer('bot-troublemakerB-T5');
  child.coins = CONFIG.coinGoal - 1;
  match.coins = [{ id: 1, x: child.x, y: child.y, activeAt: 0, spawnAt: 0 }];
  match.tick(NOW, 0.05);
  assert.equal(match.status, 'finished');
  assert.equal(match.result.winnerTeam, 'troublemakers');
  assert.equal(match.result.winnerId, child.id);
  assert.equal(match.result.dialogueId, child.id);
  assert.equal(match.result.dialogueRole, 'troublemakerB');
  assert.equal(match.getResult().finished, true);
});

test('grounding both troublemakers wins for the parents', () => {
  const match = new Match({ id: 'T6', seed: 5, humans: [], now: NOW });
  match.coins = [];
  for (const role of ['troublemakerA', 'troublemakerB']) {
    const child = match.getPlayer(`bot-${role}-T6`);
    child.lives = 1;
    child.graceUntil = 0;
    const dad = match.getPlayer(`bot-father${role.at(-1)}-T6`);
    dad.x = child.x; dad.y = child.y;
  }
  match.tick(NOW, 0.05);
  assert.equal(match.status, 'finished');
  assert.equal(match.result.winnerTeam, 'parents');
  assert.equal(match.result.reason, 'both troublemakers were grounded');
  assert.equal(match.result.dialogueRole, 'troublemakerB', 'the last grounded kid says the defeat line');
});

test('time running out wins for the parents', () => {
  const match = new Match({ id: 'T7', seed: 6, humans: [], now: NOW });
  match.endsAt = NOW - 1;
  match.tick(NOW, 0.05);
  assert.equal(match.status, 'finished');
  assert.equal(match.result.winnerTeam, 'parents');
  assert.match(match.result.reason, /time ran out/);
  assert.equal(match.result.dialogueRole, 'troublemakerA', 'no catch yet: use the first kid as a safe fallback');
});

test('a timeout plays the last grounded troublemaker line', () => {
  const match = new Match({ id: 'T7b', seed: 7, humans: [], now: NOW });
  match.coins = [];
  const child = match.getPlayer('bot-troublemakerA-T7b');
  const dad = match.getPlayer('bot-fatherA-T7b');
  child.graceUntil = 0;
  child.lives = 1;
  dad.x = child.x; dad.y = child.y;
  match.tick(NOW, 0.05);
  match.endsAt = NOW - 1;
  match.tick(NOW + 50, 0.05);
  assert.equal(match.result.winnerTeam, 'parents');
  assert.equal(match.result.dialogueRole, child.role);
});

test('snapshot exposes everything clients and the result endpoint need', () => {
  const match = new Match({ id: 'T8', seed: 8, humans: [human('u1', 'motherB')], now: NOW });
  const snap = match.getSnapshot(NOW, true);
  assert.equal(snap.players.length, 6);
  assert.equal(snap.goal, CONFIG.coinGoal);
  assert.equal(typeof snap.map.tiles, 'string');
  assert.equal(snap.map.tiles.length, CONFIG.map.cols * CONFIG.map.rows);
  assert.equal(snap.status, 'playing');
});

function allHumanMatch(id, seed = 11) {
  return new Match({
    id, seed, now: NOW,
    humans: ROLE_ORDER.map((role) => human(`p-${role}`, role)),
  });
}

test('rayClear stops at walls but travels through open tiles', () => {
  const map = { cols: 3, rows: 3, tiles: [1, 1, 1, 1, 0, 0, 1, 0, 0] };
  assert.equal(rayClear(map, 1.5, 1.5, 1, 0, 1), true);
  assert.equal(rayClear(map, 1.5, 1.5, -1, 0, 1), false);
});

test('the Freeze Ray spawns on a random tile and is picked up by either team', () => {
  const match = allHumanMatch('TFR1');
  match.coins = [];
  match.nextFreezeRayAt = NOW;
  match.tick(NOW, 0.05);
  assert.ok(match.freezeRay, 'a random Freeze Ray appears when the timer elapses');
  const item = { ...match.freezeRay };

  const dad = match.getPlayer('p-fatherA');
  dad.x = item.x;
  dad.y = item.y;
  match.tick(NOW + 50, 0.05);
  assert.equal(dad.hasFreezeRay, true, 'a parent can carry it');
  assert.equal(match.freezeRay, null);
  assert.ok(match.nextFreezeRayAt > NOW, 'the next pickup is scheduled after pickup');


  const kidMatch = allHumanMatch('TFR1b');
  kidMatch.coins = [];
  kidMatch.freezeRay = { x: 8.5, y: 8.5 };
  const kid = kidMatch.getPlayer('p-troublemakerB');
  kid.x = 8.5; kid.y = 8.5;
  kidMatch.tick(NOW, 0.05);
  assert.equal(kid.hasFreezeRay, true, 'a troublemaker can carry it too');
  assert.equal(kidMatch.freezeRay, null);
});

test('firing consumes the ray, freezes only opponents and ignores walls', () => {
  const match = allHumanMatch('TFR2');
  match.coins = [];
  const shooter = match.getPlayer('p-fatherA');
  const target = match.getPlayer('p-troublemakerA');
  const ally = match.getPlayer('p-fatherB');
  shooter.x = 3.5; shooter.y = 3.5;
  shooter.facingX = 1; shooter.facingY = 0;
  shooter.hasFreezeRay = true;
  target.x = 6.5; target.y = 3.5;
  ally.x = 5.0; ally.y = 3.5;
  assert.equal(rayClear(match.map, shooter.x, shooter.y, 1, 0, 3), true);

  match.setInput(shooter.id, { dx: 1, dy: 0, sprint: false, use: true }, NOW);
  assert.equal(shooter.hasFreezeRay, false, 'using the item removes it from inventory');
  assert.ok(target.frozenUntil > NOW, 'an opponent in the ray is frozen');
  assert.equal(ally.frozenUntil, 0, 'teammates are never frozen');

  const events = match.drainEvents();
  assert.ok(events.some((e) => e.type === 'freezeRay' && e.id === shooter.id));
  assert.ok(events.some((e) => e.type === 'freeze' && e.id === target.id));

  // The ray cannot pass through a wall tile.
  const blocked = allHumanMatch('TFR2b');
  blocked.coins = [];
  const blockShooter = blocked.getPlayer('p-fatherA');
  const blockTarget = blocked.getPlayer('p-troublemakerA');
  blockShooter.hasFreezeRay = true;
  blockShooter.x = 3.5; blockShooter.y = 3.5;
  blockTarget.x = 20.5; blockTarget.y = 20.5;
  blocked.map.tiles[Math.floor(4.5) + Math.floor(3.5) * blocked.map.cols] = 1;
  blocked.setInput(blockShooter.id, { dx: 1, dy: 0, use: true }, NOW);
  assert.equal(blockTarget.frozenUntil, 0);
});

test('frozen characters stop moving, show state in snapshots and thaw automatically', () => {
  const match = allHumanMatch('TFR3');
  match.coins = [];
  const kid = match.getPlayer('p-troublemakerB');
  kid.frozenUntil = NOW + 1000;
  const before = { x: kid.x, y: kid.y };

  match.setInput(kid.id, { dx: 1, dy: 0 }, NOW + 50);
  match.tick(NOW + 50, 0.05);
  assert.deepEqual({ x: kid.x, y: kid.y }, before, 'frozen input never moves the character');
  const frozen = match.getSnapshot(NOW + 50, false).players.find((p) => p.id === kid.id);
  assert.equal(frozen.frozen, true);
  assert.ok(frozen.frozenIn > 0);

  match.setInput(kid.id, { dx: 0, dy: 0 }, NOW + 1100);
  match.setInput(kid.id, { dx: 1, dy: 0 }, NOW + 1150);
  match.tick(NOW + 1150, 0.05);
  assert.ok(kid.x > before.x, 'movement resumes after the freeze expires');
  const thawed = match.getSnapshot(NOW + 1150, false).players.find((p) => p.id === kid.id);
  assert.equal(thawed.frozen, false);
});

test('pause keeps Freeze Ray timers frozen with the match clock', () => {
  const match = allHumanMatch('TFR4');
  match.coins = [];
  const kid = match.getPlayer('p-troublemakerA');
  kid.frozenUntil = NOW + 3000;
  match.pause(NOW + 100);
  match.tick(NOW + 10_000, 0.05);
  const snap = match.getSnapshot(NOW + 10_000, false);
  const shown = snap.players.find((p) => p.id === kid.id);
  assert.equal(shown.frozen, true);
  assert.equal(shown.frozenIn, 2900);
  assert.equal(snap.freezeRay, null);
});

test('firing restarts the full Freeze Ray respawn window', () => {
  const match = allHumanMatch('TFR5');
  match.coins = [];
  const shooter = match.getPlayer('p-fatherA');
  shooter.hasFreezeRay = true;
  shooter.facingX = 1; shooter.facingY = 0;
  match.nextFreezeRayAt = NOW - 1; // would already be spawning if it had not fired

  match.setInput(shooter.id, { dx: 1, dy: 0, sprint: false, use: true }, NOW);
  assert.equal(shooter.hasFreezeRay, false, 'the shot consumes the item');
  const delay = match.nextFreezeRayAt - NOW;
  assert.ok(delay >= CONFIG.freezeRay.respawnMinMs && delay <= CONFIG.freezeRay.respawnMaxMs,
    `respawn delay ${delay}ms must be a fresh 12-22s window after the shot`);
  assert.equal(match.freezeRay, null, 'no duplicate appears while the fresh window runs');

  match.tick(NOW + CONFIG.freezeRay.respawnMaxMs, 0.05);
  assert.ok(match.freezeRay, 'the next pickup appears once the fresh window ends');
});

test('bots walk to a nearby Freeze Ray and pick it up', () => {
  const match = new Match({ id: 'TFR6', seed: 11, humans: [], now: NOW });
  match.coins = [];
  match.nextFreezeRayAt = NOW + 1_000_000;
  const bot = match.getPlayer('bot-fatherA-TFR6');
  bot.x = 3.5; bot.y = 3.5;
  bot.nextThink = 0;
  match.freezeRay = { x: 4.5, y: 3.5 };

  match.tick(NOW, 0.05);
  match.tick(NOW + 50, 0.05);
  assert.equal(bot.hasFreezeRay, true, 'a bot within seek range collects the floor item');
  assert.equal(match.freezeRay, null);
});

test('bots fire the Freeze Ray at their own family target when it is close', () => {
  function stage(shooterId, targetId, id) {
    const match = new Match({ id, seed: 11, humans: [], now: NOW });
    match.coins = [];
    match.nextFreezeRayAt = NOW + 1_000_000;
    const shooter = match.getPlayer(shooterId);
    const target = match.getPlayer(targetId);
    for (const p of match.players) {
      if (p !== shooter && p !== target) p.eliminated = true;
    }
    shooter.x = 10.5; shooter.y = 10.5;
    shooter.hasFreezeRay = true;
    shooter.frozenUntil = 0;
    shooter.respawnAt = 0;
    shooter.nextThink = 0;
    target.x = 13.5; target.y = 10.5;
    target.eliminated = false;
    target.respawnAt = 0;
    target.frozenUntil = 0;
    // Open a straight three-tile lane so the bot has a clear shot.
    for (let c = 10; c <= 13; c++) match.map.tiles[10 * match.map.cols + c] = 0;
    return { match, shooter, target };
  }

  const parentShot = stage('bot-fatherA-TFR7', 'bot-troublemakerA-TFR7', 'TFR7');
  parentShot.match.tick(NOW, 0.05);
  assert.equal(parentShot.shooter.hasFreezeRay, false, 'the parent bot spends the item');
  assert.ok(parentShot.target.frozenUntil > NOW, 'the parent freezes its own child');

  const childShot = stage('bot-troublemakerB-TFR8', 'bot-fatherB-TFR8', 'TFR8');
  childShot.match.tick(NOW, 0.05);
  assert.equal(childShot.shooter.hasFreezeRay, false, 'the troublemaker bot spends the item');
  assert.ok(childShot.target.frozenUntil > NOW, 'the troublemaker freezes its own parent');

  const events = childShot.match.drainEvents();
  assert.ok(events.some((e) => e.type === 'freezeRay' && e.id === childShot.shooter.id));
});

test('a caught Freeze Ray carrier loses it and restarts the respawn window', () => {
  function stageCatch(id, lives) {
    const match = new Match({ id, seed: 3, humans: [], now: NOW });
    match.coins = [];
    match.nextFreezeRayAt = NOW - 1; // overdue when the carrier is caught
    const dad = match.getPlayer(`bot-fatherA-${id}`);
    const child = match.getPlayer(`bot-troublemakerA-${id}`);
    child.lives = lives;
    child.graceUntil = 0;
    child.hasFreezeRay = true;
    child.useHeld = true;
    child.isBot = false; // keep the carrier from firing at the parent before the catch
    dad.x = child.x; dad.y = child.y;
    match.tick(NOW, 0.05);
    return { match, child };
  }

  const grounded = stageCatch('TFR9', 2);
  assert.equal(grounded.child.lives, 1, 'a normal catch costs a life');
  assert.equal(grounded.child.hasFreezeRay, false, 'the item is lost on the spot');
  assert.equal(grounded.child.useHeld, false, 'stale use input cannot fire after respawn');
  assert.equal(grounded.match.freezeRay, null, 'the item is not dropped on the floor');
  const delay = grounded.match.nextFreezeRayAt - NOW;
  assert.ok(delay >= CONFIG.freezeRay.respawnMinMs && delay <= CONFIG.freezeRay.respawnMaxMs,
    `respawn delay ${delay}ms must restart from the catch`);

  const eliminated = stageCatch('TFR10', 1);
  assert.equal(eliminated.child.eliminated, true, 'the final catch eliminates the carrier');
  assert.equal(eliminated.child.hasFreezeRay, false);
  const finalDelay = eliminated.match.nextFreezeRayAt - NOW;
  assert.ok(finalDelay >= CONFIG.freezeRay.respawnMinMs
    && finalDelay <= CONFIG.freezeRay.respawnMaxMs);
});

test('Happy Meals spawn on random tiles but never exceed two on the map', () => {
  const match = allHumanMatch('THM1');
  match.coins = [];
  match.nextFreezeRayAt = NOW + 1_000_000;
  match.nextHappyMealAt = [NOW, NOW];

  match.tick(NOW, 0.05);
  assert.equal(match.happyMeals.length, CONFIG.happyMeal.maxItems);
  assert.deepEqual(match.happyMeals.map((m) => m.slot).sort(), [0, 1]);
  const first = match.happyMeals.map((m) => `${m.x},${m.y}`).join('|');

  // Keep both timers overdue: occupied slots must not spawn duplicates.
  for (let i = 1; i <= 20; i++) {
    match.nextHappyMealAt = [NOW + i, NOW + i];
    match.tick(NOW + i, 0.05);
  }
  assert.equal(match.happyMeals.length, CONFIG.happyMeal.maxItems);
  assert.equal(match.happyMeals.map((m) => `${m.x},${m.y}`).join('|'), first);

  const snap = match.getSnapshot(NOW + 21, false);
  assert.equal(snap.happyMeals.length, CONFIG.happyMeal.maxItems);
  assert.ok(snap.happyMeals.every((m) => typeof m.x === 'number' && typeof m.y === 'number'));
});

test('only troublemakers collect a Happy Meal, gaining a life and a speed boost', () => {
  const meal = { slot: 0, x: 8.5, y: 8.5 };
  const match = allHumanMatch('THM2');
  match.coins = [];
  match.nextFreezeRayAt = NOW + 1_000_000;
  match.nextHappyMealAt = [NOW + 1_000_000, NOW + 1_000_000];
  match.happyMeals = [{ ...meal }];

  const dad = match.getPlayer('p-fatherA');
  dad.x = meal.x; dad.y = meal.y;
  match.tick(NOW, 0.05);
  assert.equal(match.happyMeals.length, 1, 'parents cannot consume it');
  assert.equal(dad.boostUntil, 0);
  assert.equal(match.drainEvents().some((e) => e.type === 'happyMealPickup'), false);

  dad.x = 2.5; dad.y = 2.5;
  const kid = match.getPlayer('p-troublemakerA');
  kid.x = meal.x; kid.y = meal.y;
  const livesBefore = kid.lives;
  match.drainEvents();
  match.tick(NOW + 50, 0.05);

  assert.equal(match.happyMeals.length, 0, 'the meal is consumed on contact');
  assert.equal(kid.lives, livesBefore + CONFIG.happyMeal.livesGain);
  assert.equal(kid.boostUntil, NOW + 50 + CONFIG.happyMeal.boostMs);

  const events = match.drainEvents();
  const pickup = events.find((e) => e.type === 'happyMealPickup');
  assert.ok(pickup, 'a pickup event is emitted');
  assert.equal(pickup.id, kid.id);
  assert.equal(pickup.value, CONFIG.happyMeal.livesGain);

  const shown = match.getSnapshot(NOW + 50, false).players.find((p) => p.id === kid.id);
  assert.equal(shown.boosted, true);
  assert.equal(shown.boostIn, CONFIG.happyMeal.boostMs);
});

test('the Happy Meal speed boost lasts five seconds and then expires', () => {
  function moved(withMeal) {
    const match = allHumanMatch(withMeal ? 'THM3a' : 'THM3b');
    match.coins = [];
    match.nextFreezeRayAt = NOW + 1_000_000;
    match.nextHappyMealAt = [NOW + 1_000_000, NOW + 1_000_000];
    for (const p of match.players) {
      if (p.id !== 'p-troublemakerA') p.eliminated = true;
    }
    const kid = match.getPlayer('p-troublemakerA');
    kid.eliminated = false;
    kid.graceUntil = 0;
    kid.x = 3.5; kid.y = 3.5;
    for (let c = 3; c <= 12; c++) match.map.tiles[3 * match.map.cols + c] = 0;
    if (withMeal) kid.boostUntil = NOW + CONFIG.happyMeal.boostMs;
    match.setInput(kid.id, { dx: 1, dy: 0 }, NOW);
    match.tick(NOW, 1);
    return kid.x - 3.5;
  }
  const normal = moved(false);
  const boosted = moved(true);
  assert.ok(boosted > normal, `boosted movement ${boosted} should exceed ${normal}`);
  assert.ok(Math.abs(boosted / normal - CONFIG.happyMeal.speedMultiplier) < 0.001);

  const match = allHumanMatch('THM3c');
  const kid = match.getPlayer('p-troublemakerA');
  kid.boostUntil = NOW + CONFIG.happyMeal.boostMs;
  assert.equal(match.getSnapshot(NOW + 1000, false).players.find((p) => p.id === kid.id).boosted, true);
  assert.equal(match.getSnapshot(NOW + CONFIG.happyMeal.boostMs, false)
    .players.find((p) => p.id === kid.id).boosted, false);
});

test('a grabbed Happy Meal restarts the timer and respawns at a different tile', () => {
  const match = allHumanMatch('THM4');
  match.coins = [];
  match.nextFreezeRayAt = NOW + 1_000_000;
  match.nextHappyMealAt = [NOW + 1_000_000, NOW + 1_000_000];

  const idxA = match.spawnable[0];
  const idxB = match.spawnable[match.spawnable.length - 1];
  const point = (idx) => ({
    x: (idx % match.map.cols) + 0.5,
    y: ((idx / match.map.cols) | 0) + 0.5,
  });
  const firstPoint = point(idxA);
  match.spawnable = [idxA, idxB];
  match.happyMeals = [{ slot: 0, ...firstPoint }];
  match.lastHappyMealAt[0] = { ...firstPoint };

  const kid = match.getPlayer('p-troublemakerB');
  kid.x = firstPoint.x; kid.y = firstPoint.y;
  match.tick(NOW, 0.05);
  assert.equal(match.happyMeals.length, 0);

  const delay = match.nextHappyMealAt[0] - NOW;
  assert.ok(delay >= CONFIG.happyMeal.respawnMinMs
    && delay <= CONFIG.happyMeal.respawnMaxMs,
  `respawn delay ${delay}ms must be a fresh 12-22s window after the grab`);

  // Offer only the consumed tile first, then a different tile. Keep every
  // actor out of the placement check so the only rejection is the tile just
  // consumed; the spawner must skip it instead of falling back to it.
  for (const p of match.players) p.eliminated = true;
  let roll = 0;
  match.itemRand = () => (roll++ % 2 === 0 ? 0 : 0.5);
  match.spawnHappyMeal(NOW + delay, 0);
  assert.equal(match.happyMeals.length, 1);
  assert.notDeepEqual(
    { x: match.happyMeals[0].x, y: match.happyMeals[0].y },
    firstPoint,
  );
  assert.deepEqual(
    { x: match.happyMeals[0].x, y: match.happyMeals[0].y },
    point(idxB),
  );
});

test('a caught troublemaker loses the Happy Meal speed boost', () => {
  const match = new Match({ id: 'THM5', seed: 3, humans: [], now: NOW });
  match.coins = [];
  match.nextFreezeRayAt = NOW + 1_000_000;
  match.nextHappyMealAt = [NOW + 1_000_000, NOW + 1_000_000];
  const dad = match.getPlayer('bot-fatherA-THM5');
  const child = match.getPlayer('bot-troublemakerA-THM5');
  child.lives = 2;
  child.graceUntil = 0;
  child.boostUntil = NOW + CONFIG.happyMeal.boostMs;
  child.isBot = false;
  dad.x = child.x; dad.y = child.y;

  match.tick(NOW, 0.05);
  assert.equal(child.lives, 1);
  assert.equal(child.boostUntil, 0, 'the boost ends when the kid is grounded');
  const shown = match.getSnapshot(NOW, false).players.find((p) => p.id === child.id);
  assert.equal(shown.boosted, false);
});

test('the venenous roll has its own RNG stream and does not move meal placement', () => {
  function spawned(id, venomRoll) {
    const match = allHumanMatch(id, 17);
    match.coins = [];
    match.nextFreezeRayAt = NOW + 1_000_000;
    match.nextHappyMealAt = [NOW, NOW];
    match.venomRand = () => venomRoll;
    match.tick(NOW, 0.05);
    return match;
  }
  const venomousMatch = spawned('THV1a', 0);
  const healthyMatch = spawned('THV1b', 0.99);
  const venomous = venomousMatch.happyMeals;
  const healthy = healthyMatch.happyMeals;
  assert.equal(venomous.length, CONFIG.happyMeal.maxItems);
  assert.ok(venomous.every((m) => m.venenous));
  assert.ok(healthy.every((m) => !m.venenous));
  assert.deepEqual(
    venomous.map((m) => [m.x, m.y]),
    healthy.map((m) => [m.x, m.y]),
    'venenous rolls must not change which tiles are chosen',
  );
  const snap = venomousMatch.getSnapshot(NOW, false);
  assert.ok(snap.happyMeals.every((m) => m.venenous === true));
});

test('a venenous Happy Meal costs a life, slows the kid and clears any boost', () => {
  const match = allHumanMatch('THV2');
  match.coins = [];
  match.nextFreezeRayAt = NOW + 1_000_000;
  match.nextHappyMealAt = [NOW + 1_000_000, NOW + 1_000_000];
  const kid = match.getPlayer('p-troublemakerA');
  kid.lives = 3;
  kid.boostUntil = NOW + CONFIG.happyMeal.boostMs;
  match.drainEvents();

  const badMeal = { slot: 0, x: 8.5, y: 8.5, venenous: true };
  match.happyMeals = [badMeal];
  match.pickupHappyMeal(kid, badMeal, NOW);

  assert.equal(kid.lives, 2, 'a venenous meal removes one life without killing a 3-life kid');
  assert.equal(kid.eliminated, false);
  assert.equal(kid.boostUntil, 0, 'the opposing speed boost is cleared');
  assert.equal(kid.slowUntil, NOW + CONFIG.happyMeal.boostMs);
  const pickup = match.drainEvents().find((e) => e.type === 'happyMealPickup');
  assert.equal(pickup.value, -CONFIG.happyMeal.venenousLivesLoss);
  assert.equal(pickup.venenous, true);
  assert.equal(pickup.livesLeft, 2);
  assert.equal(pickup.killed, false);

  const shown = match.getSnapshot(NOW, false).players.find((p) => p.id === kid.id);
  assert.equal(shown.boosted, false);
  assert.equal(shown.slowed, true);
  assert.equal(shown.slowIn, CONFIG.happyMeal.boostMs);
  assert.equal(match.getSnapshot(NOW + CONFIG.happyMeal.boostMs, false)
    .players.find((p) => p.id === kid.id).slowed, false);

  // Picking a good meal afterwards clears the slowdown.
  const goodMeal = { slot: 1, x: 4.5, y: 4.5, venenous: false };
  match.happyMeals = [goodMeal];
  match.pickupHappyMeal(kid, goodMeal, NOW + 100);
  assert.equal(kid.lives, 3);
  assert.equal(kid.slowUntil, 0);
  assert.equal(kid.boostUntil, NOW + 100 + CONFIG.happyMeal.boostMs);
});

test('a venenous Happy Meal at one life eliminates without a catch or credit', () => {
  const match = allHumanMatch('THV3');
  match.coins = [];
  match.nextFreezeRayAt = NOW + 1_000_000;
  match.nextHappyMealAt = [NOW + 1_000_000, NOW + 1_000_000];
  const kid = match.getPlayer('p-troublemakerA');
  const dad = match.getPlayer('p-fatherA');
  kid.lives = 1;
  kid.coins = 3;
  kid.hasFreezeRay = true;
  match.lastCatcherId = dad.id;
  const catchesBefore = match.stats.catches;
  match.drainEvents();

  const badMeal = { slot: 0, x: 8.5, y: 8.5, venenous: true };
  match.happyMeals = [badMeal];
  match.pickupHappyMeal(kid, badMeal, NOW);

  assert.equal(kid.lives, 0);
  assert.equal(kid.eliminated, true);
  assert.equal(kid.coins, 0, 'coins are dropped like a grounding');
  assert.equal(match.respawns.length, 3);
  assert.equal(kid.hasFreezeRay, false, 'a carried Freeze Ray is lost');
  const delay = match.nextFreezeRayAt - NOW;
  assert.ok(delay >= CONFIG.freezeRay.respawnMinMs && delay <= CONFIG.freezeRay.respawnMaxMs);
  assert.equal(kid.slowUntil, 0, 'an eliminated kid is not left slowed');
  assert.equal(match.stats.catches, catchesBefore, 'no parent gets a catch credit');
  assert.equal(match.lastCatcherId, dad.id, 'the previous catcher is unchanged');

  const events = match.drainEvents();
  const pickup = events.find((e) => e.type === 'happyMealPickup');
  assert.equal(pickup.killed, true);
  assert.equal(pickup.livesLeft, 0);
  assert.equal(events.some((e) => e.type === 'catch'), false);
  assert.equal(match.getSnapshot(NOW, false).players.find((p) => p.id === kid.id).eliminated, true);
});

test('the venenous slowdown lasts five seconds and is cleared by a catch', () => {
  function moved(slowed) {
    const match = allHumanMatch(slowed ? 'THV4a' : 'THV4b');
    match.coins = [];
    match.nextFreezeRayAt = NOW + 1_000_000;
    match.nextHappyMealAt = [NOW + 1_000_000, NOW + 1_000_000];
    for (const p of match.players) {
      if (p.id !== 'p-troublemakerA') p.eliminated = true;
    }
    const kid = match.getPlayer('p-troublemakerA');
    kid.eliminated = false;
    kid.graceUntil = 0;
    kid.x = 3.5; kid.y = 3.5;
    for (let c = 3; c <= 12; c++) match.map.tiles[3 * match.map.cols + c] = 0;
    if (slowed) kid.slowUntil = NOW + CONFIG.happyMeal.boostMs;
    match.setInput(kid.id, { dx: 1, dy: 0 }, NOW);
    match.tick(NOW, 1);
    return kid.x - 3.5;
  }
  const normal = moved(false);
  const slowed = moved(true);
  assert.ok(slowed < normal, `slowed movement ${slowed} should be below ${normal}`);
  assert.ok(Math.abs(slowed / normal - CONFIG.happyMeal.venenousSpeedMultiplier) < 0.001);

  const match = new Match({ id: 'THV4c', seed: 3, humans: [], now: NOW });
  match.coins = [];
  match.nextFreezeRayAt = NOW + 1_000_000;
  match.nextHappyMealAt = [NOW + 1_000_000, NOW + 1_000_000];
  const dad = match.getPlayer('bot-fatherA-THV4c');
  const child = match.getPlayer('bot-troublemakerA-THV4c');
  child.lives = 2;
  child.graceUntil = 0;
  child.slowUntil = NOW + CONFIG.happyMeal.boostMs;
  child.isBot = false;
  dad.x = child.x; dad.y = child.y;

  match.tick(NOW, 0.05);
  assert.equal(child.lives, 1);
  assert.equal(child.slowUntil, 0, 'the slowdown ends when the kid is grounded');
  const shown = match.getSnapshot(NOW, false).players.find((p) => p.id === child.id);
  assert.equal(shown.slowed, false);
});
