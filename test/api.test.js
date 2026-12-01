import test from 'node:test';
import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const CWD = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const PORT = 43127;
const BASE = `http://127.0.0.1:${PORT}`;
let child;

async function waitForServer() {
  for (let i = 0; i < 60; i++) {
    try {
      const res = await fetch(`${BASE}/api/health`);
      if (res.ok) return;
    } catch { /* not listening yet */ }
    await new Promise((r) => setTimeout(r, 100));
  }
  throw new Error('server did not start');
}

async function api(method, route, body) {
  const res = await fetch(`${BASE}${route}`, {
    method,
    headers: body ? { 'Content-Type': 'application/json' } : {},
    body: body ? JSON.stringify(body) : undefined,
  });
  return { status: res.status, data: await res.json() };
}

test.before(async () => {
  child = spawn(process.execPath, ['server/index.js'], {
    cwd: CWD,
    env: { ...process.env, PORT: String(PORT) },
    stdio: 'ignore',
  });
  await waitForServer();
});

test.after(() => child?.kill());

test('health and config endpoints describe the running game', async () => {
  const health = await api('GET', '/api/health');
  assert.equal(health.status, 200);
  assert.equal(health.data.ok, true);
  assert.equal(health.data.coinGoal, 50);

  const config = await api('GET', '/api/config');
  assert.equal(config.status, 200);
  assert.equal(config.data.roleOrder.length, 6);
  assert.equal(config.data.config.freezeRay.freezeMs, 3000);
  assert.equal(config.data.config.happyMeal.maxItems, 2);
  assert.equal(config.data.config.happyMeal.boostMs, 5000);
  assert.equal(config.data.config.happyMeal.speedMultiplier, 1.35);
  assert.equal(config.data.config.happyMeal.venenousChance, 0.15);
  assert.equal(config.data.config.happyMeal.venenousLivesLoss, 1);
  assert.equal(config.data.config.happyMeal.venenousSpeedMultiplier, 0.8);
  assert.match(config.data.items.freezeRay.sprite, /^\/items\//);
  assert.equal(config.data.items.freezeRay.sounds.length, 2);
  assert.match(config.data.items.happyMeal.sprite, /^\/items\//);
  assert.equal(config.data.items.happyMeal.sounds.length, 1);
  assert.match(config.data.effects.frozen, /^\/effects\//);

  const raySprite = await fetch(BASE + config.data.items.freezeRay.sprite);
  assert.equal(raySprite.status, 200);
  assert.match(raySprite.headers.get('content-type') || '', /image\/png/);
  const frozenSprite = await fetch(BASE + config.data.effects.frozen);
  assert.equal(frozenSprite.status, 200);
  assert.match(frozenSprite.headers.get('content-type') || '', /image\/png/);
  for (const sound of config.data.items.freezeRay.sounds) {
    const res = await fetch(BASE + sound);
    assert.equal(res.status, 200);
    assert.match(res.headers.get('content-type') || '', /audio\//);
  }

  const mealSprite = await fetch(BASE + config.data.items.happyMeal.sprite);
  assert.equal(mealSprite.status, 200);
  assert.match(mealSprite.headers.get('content-type') || '', /image\/png/);
  for (const sound of config.data.items.happyMeal.sounds) {
    const res = await fetch(BASE + sound);
    assert.equal(res.status, 200);
    assert.match(res.headers.get('content-type') || '', /audio\//);
  }
});

test('host picks two distinct families and the start endpoint enforces it', async () => {
  const config = await api('GET', '/api/config');
  const families = config.data.families.map((f) => f.id);
  assert.ok(families.length >= 2);
  assert.ok(config.data.families[0].sprites.troublemaker.startsWith('/characters/'));
  const sprite = await fetch(BASE + config.data.families[0].sprites.troublemaker);
  assert.equal(sprite.status, 200);
  assert.match(sprite.headers.get('content-type') || '', /image\/png/);
  assert.match(config.data.families[0].dialogue.victory, /^\/dialogue\//);
  const line = await fetch(BASE + config.data.families[0].dialogue.victory);
  assert.equal(line.status, 200);
  assert.match(line.headers.get('content-type') || '', /audio\//);
  const names = Object.fromEntries(config.data.families.map((f) => [f.id, f.name]));
  assert.equal(names.ClassicCaillou, 'The Andersons');
  assert.equal(names.EmilyAnderson, 'The Other Andersons');
  assert.equal(names.JonathanJohnson, 'The Johnsons');
  assert.equal(names.LittleBill, 'The Bills');

  const created = await api('POST', '/api/rooms', { name: 'Host' });
  const { code, playerId: hostId } = created.data;
  assert.deepEqual(created.data.lobby.families, families.slice(0, 2));

  const joined = await api('POST', `/api/rooms/${code}/join`, { name: 'Guest' });
  const guestId = joined.data.playerId;

  const denied = await api('POST', `/api/rooms/${code}/families`, {
    playerId: guestId, families: [families[0], families[1]],
  });
  assert.equal(denied.status, 403);

  const duplicate = await api('POST', `/api/rooms/${code}/families`, {
    playerId: hostId, families: [families[0], families[0]],
  });
  assert.equal(duplicate.status, 400);

  const cleared = await api('POST', `/api/rooms/${code}/families`, {
    playerId: hostId, families: [],
  });
  assert.equal(cleared.status, 200);
  assert.deepEqual(cleared.data.lobby.families, []);

  const blocked = await api('POST', `/api/rooms/${code}/start`, { playerId: hostId });
  assert.equal(blocked.status, 409);

  const chosen = await api('POST', `/api/rooms/${code}/families`, {
    playerId: hostId, families: [families[0], families[1]],
  });
  assert.deepEqual(chosen.data.lobby.families, [families[0], families[1]]);

  const started = await api('POST', `/api/rooms/${code}/start`, { playerId: hostId });
  assert.equal(started.status, 200);
});

test('create, join, swap roles and enforce host-only start', async () => {
  const created = await api('POST', '/api/rooms', { name: 'Marta' });
  assert.equal(created.status, 201);
  const { code, playerId: hostId } = created.data;
  assert.match(code, /^[A-Z2-9]{5}$/);

  const joined = await api('POST', `/api/rooms/${code}/join`, {
    name: 'Joan', preferredRole: 'troublemakerA',
  });
  assert.equal(joined.status, 200);
  const guestId = joined.data.playerId;
  assert.equal(
    joined.data.lobby.players.find((p) => p.id === guestId).role,
    'troublemakerA',
  );

  const swapped = await api('POST', `/api/rooms/${code}/role`, {
    playerId: hostId, role: 'troublemakerA',
  });
  assert.equal(swapped.status, 200);
  const roles = swapped.data.lobby.players;
  assert.equal(roles.find((p) => p.id === hostId).role, 'troublemakerA');
  assert.equal(roles.find((p) => p.id === guestId).role, null);

  const denied = await api('POST', `/api/rooms/${code}/start`, { playerId: guestId });
  assert.equal(denied.status, 403);

  const started = await api('POST', `/api/rooms/${code}/start`, { playerId: hostId });
  assert.equal(started.status, 200);
  assert.equal(started.data.status, 'playing');

  // Nobody is a spectator even if a player never picked a role.
  const afterStart = await api('GET', `/api/rooms/${code}/state`);
  assert.ok(afterStart.data.lobby.players.every((p) => p.role));
});

test('state and result endpoints expose the authoritative match', async () => {
  const created = await api('POST', '/api/rooms', { name: 'Host' });
  const { code, playerId } = created.data;
  await api('POST', `/api/rooms/${code}/join`, { name: 'Guest', preferredRole: 'fatherB' });
  await api('POST', `/api/rooms/${code}/start`, { playerId });

  const state = await api('GET', `/api/rooms/${code}/state`);
  assert.equal(state.data.status, 'playing');
  assert.equal(state.data.players.length, 6);
  assert.equal(typeof state.data.map.tiles, 'string');
  assert.ok(state.data.coins.length > 0);

  const input = await api('POST', `/api/rooms/${code}/input`, {
    playerId, dx: 1, dy: 0, sprint: false, use: true,
  });
  assert.equal(input.status, 200);

  const afterInput = await api('GET', `/api/rooms/${code}/state`);
  const me = afterInput.data.players.find((p) => p.id === playerId);
  assert.equal(typeof me.hasFreezeRay, 'boolean');
  assert.equal(typeof me.frozen, 'boolean');
  assert.equal(typeof me.frozenIn, 'number');
  assert.equal(typeof me.boosted, 'boolean');
  assert.equal(typeof me.boostIn, 'number');
  assert.equal(typeof me.slowed, 'boolean');
  assert.equal(typeof me.slowIn, 'number');
  assert.equal(typeof me.facingX, 'number');
  assert.equal('freezeRay' in afterInput.data, true);
  assert.ok(Array.isArray(afterInput.data.happyMeals));
  assert.ok(afterInput.data.happyMeals.every((m) => typeof m.venenous === 'boolean'));

  const result = await api('GET', `/api/rooms/${code}/result`);
  assert.equal(result.data.finished, false);
  assert.equal(result.data.status, 'playing');
});

test('pause freezes the authoritative match and resume continues it', async () => {
  const created = await api('POST', '/api/rooms', { name: 'Pauser' });
  const { code, playerId } = created.data;
  await api('POST', `/api/rooms/${code}/start`, { playerId });

  await api('POST', `/api/rooms/${code}/pause`, { playerId });
  const frozen = await api('GET', `/api/rooms/${code}/state`);
  assert.equal(frozen.data.paused, true);

  await new Promise((r) => setTimeout(r, 220));
  const still = await api('GET', `/api/rooms/${code}/state`);
  assert.equal(still.data.paused, true);
  assert.equal(still.data.remainingMs, frozen.data.remainingMs);
  assert.equal(still.data.tick, frozen.data.tick);

  const resumed = await api('POST', `/api/rooms/${code}/resume`, { playerId });
  assert.equal(resumed.status, 200);
  assert.equal(resumed.data.paused, false);

  await new Promise((r) => setTimeout(r, 220));
  const after = await api('GET', `/api/rooms/${code}/state`);
  assert.equal(after.data.paused, false);
  assert.ok(after.data.tick > still.data.tick, 'the simulation advances after resume');
  assert.ok(after.data.remainingMs < still.data.remainingMs, 'the timer resumes after resume');
});

test('a client that only polls and posts input is never replaced by a bot', async () => {
  // Unity can play without opening the SSE stream. Presence must be inferred
  // from recent input, both at kickoff and on every tick.
  const created = await api('POST', '/api/rooms', { name: 'UnityHost' });
  const { code, playerId: hostId } = created.data;
  const joined = await api('POST', `/api/rooms/${code}/join`, { name: 'UnityGuest' });
  const guestId = joined.data.playerId;

  await api('POST', `/api/rooms/${code}/start`, { playerId: hostId });

  // Kickoff grace window: nobody is a bot before the first input arrives.
  const initial = await api('GET', `/api/rooms/${code}/state`);
  for (const id of [hostId, guestId]) {
    const p = initial.data.players.find((x) => x.id === id);
    assert.equal(p.isBot, false, `${id} was botified at kickoff`);
    assert.equal(p.connected, true);
  }

  // Sustained input without an SSE stream keeps both humans in control.
  for (let i = 0; i < 6; i++) {
    await api('POST', `/api/rooms/${code}/input`, { playerId: hostId, dx: 1, dy: 0 });
    await api('POST', `/api/rooms/${code}/input`, { playerId: guestId, dx: -1, dy: 0 });
    await new Promise((r) => setTimeout(r, 120));
  }
  const state = await api('GET', `/api/rooms/${code}/state`);
  for (const id of [hostId, guestId]) {
    const p = state.data.players.find((x) => x.id === id);
    assert.equal(p.isBot, false, `${id} was botified without SSE`);
    assert.equal(p.connected, true);
  }
});

test('static client is served from the same server', async () => {
  const res = await fetch(`${BASE}/`);
  assert.equal(res.status, 200);
  assert.match(await res.text(), /Catch the Troublemaker/i);
});
