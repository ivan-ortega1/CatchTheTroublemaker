/* Catch the Troublemaker - browser client.
 * The server owns the simulation; this file only renders snapshots and sends intent. */

const I18N = {
  en: {
    brand: 'Catch the Troublemaker', contrast: 'High contrast',
    eyebrow: 'A shared-map party game - 2-6 players',
    heroTitle: 'One kid. Fifty coins. Two very tired parents.',
    heroLede: 'Two families share one random map. Parents can only catch their own child. Troublemakers just want to fill their pockets and disappear.',
    yourName: 'Your name', namePlaceholder: 'e.g. Marta', codePlaceholder: 'ABCDE',
    createRoom: 'Create room', joinRoom: 'Join room',
    rulesTitle: 'The rules',
    rulesBody: 'A troublemaker wins the moment they hold 50 coins. Parents win by grounding both troublemakers - or by running out the clock.',
    catchTitle: 'Family only',
    catchBody: 'Dad A and Mum A can catch Troublemaker A only. Wrong-family tags do nothing. Each kid has three lives and drops every coin when caught.',
    balanceTitle: 'Keeping it fair',
    balanceBody: 'Kids run faster; parents sprint harder and can confiscate coins. Happy Meals give kids an extra life and a short speed boost; the Freeze Ray can stop either team. Empty seats become bots.',
    waitingRoom: 'Waiting room', lobbyTitle: 'Pick your seat at the table',
    roomCode: 'Room code', copy: 'Copy', copied: 'Copied!',
    lobbyHint: 'Share the code. Unclaimed roles are played by bots, so two people are enough to start.',
    players: 'Players', chooseRole: 'Choose your role',
    chooseFamilies: 'Choose the two families',
    familyHint: 'Host picks two different families. Click a chosen one to remove it.',
    familyA: 'A', familyB: 'B', needFamilies: 'Choose two different families before starting.',
    startGame: 'Start game', leave: 'Leave room', free: 'Free - bot',
    gameTitle: 'Game in progress', youAre: 'You are', spectator: 'Spectator',
    teamA: 'Family A', teamB: 'Family B', timeLeft: 'Time left', sprint: 'Sprint',
    sprinting: 'SPRINTING!', ready: 'Ready',
    moveHint: 'move', sprintHint: 'sprint', touchHint: 'Touch controls below on mobile',
    freezeHint: 'freeze ray', freezeShort: 'FREEZE', freezeReady: 'FREEZE RAY READY',
    freezeHeld: 'FREEZE RAY - fire with F', freezeFrozen: 'FROZEN', freezePickup: 'Freeze Ray picked up',
    mealPickup: 'Happy Meal! +1 life and a speed boost', mealBoost: 'SPEED BOOST',
    mealVenenousPickup: 'Venenous Happy Meal! -1 life and slowed',
    mealVenenousOut: 'Venenous Happy Meal! You are out',
    mealSlow: 'SLOWED',
    sprintShort: 'SPRINT', canvasAria: 'Game map showing both families, coins and obstacles',
    spectatorOut: "You're out - spectating",
    spectatorHint: 'Drag to pan - scroll or +/- to zoom - WASD/arrows pan too',
    spectatorHintShort: 'GHOST CAMERA', zoomIn: 'Zoom in', zoomOut: 'Zoom out', resetView: 'Reset view',
    ghostIn: 'Ghost camera in', ghostSoon: 'GHOST CAMERA…',
    gameOver: 'Game over', playAgain: 'Play again', backHome: 'Back home',
    parentsWin: 'The parents win!', kidsWin: 'gets away with it!',
    reasonGoal: 'Fifty coins, straight into the pockets.',
    reasonCaught: 'Both troublemakers were grounded.',
    reasonTimeout: 'Time ran out before the coin goal.',
    resultVoice: 'Character line', playVoice: 'Play voice line',
    voiceVictory: 'victory', voiceDefeat: 'defeat',
    statCoins: 'Coins collected', statCatches: 'Catches', statConfiscated: 'Confiscated',
    statTime: 'Duration', statLives: 'lives', statCoinsShort: 'coins',
    plusCoin: '+1 coin', caughtToast: 'Caught! Coins dropped', confiscated: 'Coin confiscated',
    footer: 'Built as an AI-assisted project - Node.js + Server-Sent Events - no external dependencies',
  },
  es: {
    brand: 'Catch the Troublemaker', contrast: 'Alto contraste',
    eyebrow: 'Un juego de mapa compartido - 2-6 jugadores',
    heroTitle: 'Un niño. Cincuenta monedas. Dos padres muy cansados.',
    heroLede: 'Dos familias comparten un mapa aleatorio. Los padres solo pueden atrapar a su propio hijo. Las travesuras solo quieren llenarse los bolsillos y desaparecer.',
    yourName: 'Tu nombre', namePlaceholder: 'p. ej. Marta', codePlaceholder: 'ABCDE',
    createRoom: 'Crear sala', joinRoom: 'Unirse',
    rulesTitle: 'Las reglas',
    rulesBody: 'Una travesura gana en cuanto tiene 50 monedas. Los padres ganan castigando a las dos travesuras o cuando se acaba el tiempo.',
    catchTitle: 'Solo la familia',
    catchBody: 'Papá A y Mamá A solo pueden atrapar a la Travesura A. Las capturas de la otra familia no cuentan. Cada niño tiene tres vidas y pierde todas las monedas al ser atrapado.',
    balanceTitle: 'Equilibrio',
    balanceBody: 'Los niños corren más; los padres esprintan más y pueden confiscar monedas. Los Happy Meals dan una vida extra y un acelerón a los niños; el Rayo Congelador puede parar a cualquier equipo. Los sitios vacíos los juegan bots.',
    waitingRoom: 'Sala de espera', lobbyTitle: 'Elige tu sitio en la mesa',
    roomCode: 'Código de sala', copy: 'Copiar', copied: '¡Copiado!',
    lobbyHint: 'Comparte el código. Los roles libres los juegan bots, así que con dos personas basta para empezar.',
    players: 'Jugadores', chooseRole: 'Elige tu rol',
    chooseFamilies: 'Elige las dos familias',
    familyHint: 'El anfitrión elige dos familias distintas. Pulsa una elegida para quitarla.',
    familyA: 'A', familyB: 'B', needFamilies: 'Elige dos familias distintas antes de empezar.',
    startGame: 'Empezar', leave: 'Salir', free: 'Libre - bot',
    gameTitle: 'Partida en curso', youAre: 'Eres', spectator: 'Espectador',
    teamA: 'Familia A', teamB: 'Familia B', timeLeft: 'Tiempo restante', sprint: 'Esprintar',
    sprinting: '¡ESPRINTANDO!', ready: 'Listo',
    moveHint: 'moverte', sprintHint: 'esprintar', touchHint: 'Controles táctiles abajo en móvil',
    freezeHint: 'rayo congelador', freezeShort: 'CONGELAR', freezeReady: 'RAYO CONGELADOR LISTO',
    freezeHeld: 'RAYO CONGELADOR - pulsa F', freezeFrozen: 'CONGELADO', freezePickup: 'Has recogido el rayo congelador',
    mealPickup: 'Happy Meal! +1 life and a speed boost', mealBoost: 'ACELERACIÓN',
    mealVenenousPickup: 'Venenous Happy Meal! -1 life and slowed',
    mealVenenousOut: 'Venenous Happy Meal! You are out',
    mealSlow: 'RALENTIZADO',
    sprintShort: 'ESPRINTAR', canvasAria: 'Mapa de la partida con las dos familias, monedas y obstáculos',
    spectatorOut: 'Estás fuera - espectador',
    spectatorHint: 'Arrastra para mover - rueda o +/- para ampliar - WASD/flechas también',
    spectatorHintShort: 'CÁMARA FANTASMA', zoomIn: 'Acercar', zoomOut: 'Alejar', resetView: 'Restablecer vista',
    ghostIn: 'Cámara fantasma en', ghostSoon: 'CÁMARA FANTASMA…',
    gameOver: 'Fin de la partida', playAgain: 'Jugar de nuevo', backHome: 'Volver al inicio',
    parentsWin: '¡Los padres ganan!', kidsWin: '¡se escapa!',
    reasonGoal: 'Cincuenta monedas directas a los bolsillos.',
    reasonCaught: 'Las dos travesuras han sido castigadas.',
    reasonTimeout: 'El tiempo se acabó antes de la meta.',
    resultVoice: 'Línea del personaje', playVoice: 'Escuchar la línea',
    voiceVictory: 'victoria', voiceDefeat: 'derrota',
    statCoins: 'Monedas recogidas', statCatches: 'Capturas', statConfiscated: 'Confiscadas',
    statTime: 'Duración', statLives: 'vidas', statCoinsShort: 'monedas',
    plusCoin: '+1 moneda', caughtToast: '¡Atrapado! Monedas perdidas', confiscated: 'Moneda confiscada',
    footer: 'Proyecto desarrollado con IA - Node.js + Server-Sent Events - sin dependencias externas',
  },
  ca: {
    brand: 'Catch the Troublemaker', contrast: 'Alt contrast',
    eyebrow: 'Un joc de mapa compartit - 2-6 jugadors',
    heroTitle: 'Un nen. Cinquanta monedes. Dos pares molt cansats.',
    heroLede: 'Dues famílies comparteixen un mapa aleatori. Els pares només poden agafar el seu fill. Els entremaliats només volen omplir-se les butxaques i desaparèixer.',
    yourName: 'El teu nom', namePlaceholder: 'p. ex. Marta', codePlaceholder: 'ABCDE',
    createRoom: 'Crear sala', joinRoom: 'Unir-se',
    rulesTitle: 'Les regles',
    rulesBody: 'Un entremaliat guanya en arribar a 50 monedes. Els pares guanyen si castiguen els dos entremaliats o si s’acaba el temps.',
    catchTitle: 'Només la família',
    catchBody: 'El Pare A i la Mare A només poden agafar l’Entremaliat A. Les etiquetes d’altra família no serveixen. Cada nen té tres vides i perd totes les monedes en ser atrapat.',
    balanceTitle: 'Equilibri',
    balanceBody: 'Els nens corren més; els pares esprinten més i poden confiscar monedes. Els Happy Meals donen una vida i una acceleració als nens; el Raig Congelador pot aturar qualsevol equip. Els llocs buits els juguen bots.',
    waitingRoom: 'Sala d’espera', lobbyTitle: 'Tria el teu lloc a la taula',
    roomCode: 'Codi de sala', copy: 'Copiar', copied: 'Copiat!',
    lobbyHint: 'Comparteix el codi. Els rols lliures els juguen bots, així que dues persones són suficients per començar.',
    players: 'Jugadors', chooseRole: 'Tria el teu rol',
    chooseFamilies: 'Tria les dues famílies',
    familyHint: 'L’amfitrió tria dues famílies diferents. Prem una de triada per treure-la.',
    familyA: 'A', familyB: 'B', needFamilies: 'Tria dues famílies diferents abans de començar.',
    startGame: 'Començar', leave: 'Sortir', free: 'Lliure - bot',
    gameTitle: 'Partida en curs', youAre: 'Ets', spectator: 'Espectador',
    teamA: 'Família A', teamB: 'Família B', timeLeft: 'Temps restant', sprint: 'Esprint',
    sprinting: 'ESPRINTANT!', ready: 'A punt',
    moveHint: 'moure’s', sprintHint: 'esprintar', touchHint: 'Controls tàctils a sota al mòbil',
    freezeHint: 'raig congelador', freezeShort: 'CONGELA', freezeReady: 'RAIG CONGELADOR A PUNT',
    freezeHeld: 'RAIG CONGELADOR - prem F', freezeFrozen: 'CONGELAT', freezePickup: 'Has agafat el raig congelador',
    mealPickup: 'Happy Meal! +1 life and a speed boost', mealBoost: 'ACCELERACIÓ',
    mealVenenousPickup: 'Venenous Happy Meal! -1 life and slowed',
    mealVenenousOut: 'Venenous Happy Meal! You are out',
    mealSlow: 'ALENTIT',
    sprintShort: 'ESPRINT', canvasAria: 'Mapa de la partida amb les dues famílies, monedes i obstacles',
    spectatorOut: 'Ets fora - espectador',
    spectatorHint: 'Arrossega per desplaçar - roda o +/- per ampliar - WASD/fletxes també',
    spectatorHintShort: 'CÀMERA ESPECTRE', zoomIn: 'Amplia', zoomOut: 'Allunya', resetView: 'Restableix la vista',
    ghostIn: 'Càmera espectre en', ghostSoon: 'CÀMERA ESPECTRE…',
    gameOver: 'Fi de la partida', playAgain: 'Jugar de nou', backHome: 'Tornar a l’inici',
    parentsWin: 'Els pares guanyen!', kidsWin: 'se’n surt!',
    reasonGoal: 'Cinquanta monedes directes a les butxaques.',
    reasonCaught: 'Els dos entremaliats han estat castigats.',
    reasonTimeout: 'El temps s’ha acabat abans de la meta.',
    resultVoice: 'Missatge del personatge', playVoice: 'Escoltar el missatge',
    voiceVictory: 'victòria', voiceDefeat: 'derrota',
    statCoins: 'Monedes recollides', statCatches: 'Captures', statConfiscated: 'Confiscades',
    statTime: 'Durada', statLives: 'vides', statCoinsShort: 'monedes',
    plusCoin: '+1 moneda', caughtToast: 'Atrapat! Monedes perdudes', confiscated: 'Moneda confiscada',
    footer: 'Projecte desenvolupat amb IA - Node.js + Server-Sent Events - sense dependències externes',
  },
};

// A grounded troublemaker waits briefly before the free ghost camera takes over.
const GHOST_DELAY_MS = 2500;

const FALLBACK_ROLES = {
  fatherA: { short: 'FA', shape: 'square', color: '#ff8a5b', name: { en: 'Dad A', ca: 'Pare A', es: 'Papá A' } },
  motherA: { short: 'MA', shape: 'triangle', color: '#ffd166', name: { en: 'Mum A', ca: 'Mare A', es: 'Mamá A' } },
  troublemakerA: { short: 'TA', shape: 'star', color: '#ef476f', name: { en: 'Troublemaker A', ca: 'Entremaliat A', es: 'Travesura A' } },
  fatherB: { short: 'FB', shape: 'square', color: '#4cc9f0', name: { en: 'Dad B', ca: 'Pare B', es: 'Papá B' } },
  motherB: { short: 'MB', shape: 'triangle', color: '#8ac4ff', name: { en: 'Mum B', ca: 'Mare B', es: 'Mamá B' } },
  troublemakerB: { short: 'TB', shape: 'star', color: '#9b5de5', name: { en: 'Troublemaker B', ca: 'Entremaliat B', es: 'Travesura B' } },
};
const FAMILY_NAMES = {
  ClassicCaillou: 'The Andersons',
  EmilyAnderson: 'The Other Andersons',
  JonathanJohnson: 'The Johnsons',
  LittleBill: 'The Bills',
};
// Accents sampled from each family's character art. The lobby cards, hero
// portraits and family badges share these colours so the menu feels like the
// cast it represents instead of a generic dark theme.
const FAMILY_ACCENTS = {
  ClassicCaillou: '#7fc46a',
  EmilyAnderson: '#a06be0',
  JonathanJohnson: '#4fc3b0',
  LittleBill: '#f2933f',
};
const familyAccent = (id) => FAMILY_ACCENTS[id] || '#ffd166';
const dialogueUrl = (id, outcome) => {
  const name = outcome === 'victory' ? 'DIA_Troublemakervictory' : 'DIA_Troublemakerdefeat';
  const extension = id === 'JonathanJohnson' ? 'wav' : 'mp3';
  return `/dialogue/Characters/Troublemakers/${id}/Troublemaker/${name}.${extension}`;
};
const FALLBACK_FREEZE_ASSETS = {
  sprite: '/items/SPR_FreezeRay.png',
  frozen: '/effects/SPR_FrozenCharacter_IceCube.png',
  sounds: [
    '/audio/items/FreezeRay/FreezeRay_SFX_01.mp3',
    '/audio/items/FreezeRay/FreezeRay_SFX_02.mp3',
  ],
};
const freezeAssets = () => state.items?.freezeRay || FALLBACK_FREEZE_ASSETS;
const FALLBACK_HAPPY_ASSETS = {
  sprite: '/items/SPR_HappyMeal.png',
  sounds: ['/audio/items/SFX_HappyMeal.mp3'],
};
const happyAssets = () => state.items?.happyMeal || FALLBACK_HAPPY_ASSETS;

function happyMealImage() {
  const src = happyAssets().sprite;
  if (!state.happyMealImage || state.happyMealImage.src !== new URL(src, location.href).href) {
    const img = new Image();
    img.src = src;
    state.happyMealImage = img;
  }
  return state.happyMealImage;
}

function freezeRayImage() {
  const src = freezeAssets().sprite;
  if (!state.freezeRayImage || state.freezeRayImage.src !== new URL(src, location.href).href) {
    const img = new Image();
    img.src = src;
    state.freezeRayImage = img;
  }
  return state.freezeRayImage;
}

function frozenImage() {
  const src = state.effects?.frozen
    || state.items?.effects?.frozen
    || FALLBACK_FREEZE_ASSETS.frozen;
  if (!state.frozenImage || state.frozenImage.src !== new URL(src, location.href).href) {
    const img = new Image();
    img.src = src;
    state.frozenImage = img;
  }
  return state.frozenImage;
}

function playFreezeRaySound() {
  const sounds = freezeAssets().sounds || [];
  if (!sounds.length) return;
  // Both exported clips are valid; alternating keeps the effect from feeling static.
  const index = state.freezeSoundIndex % sounds.length;
  state.freezeSoundIndex++;
  const src = sounds[index];
  const audio = new Audio(src);
  state.freezeSounds.push(audio);
  if (state.freezeSounds.length > 8) {
    const old = state.freezeSounds.shift();
    old.pause();
    old.currentTime = 0;
  }
  audio.play().catch(() => {});
}

function playHappyMealSound() {
  const src = happyAssets().sounds?.[0] || FALLBACK_HAPPY_ASSETS.sounds[0];
  const audio = new Audio(src);
  state.happySounds.push(audio);
  if (state.happySounds.length > 4) {
    const old = state.happySounds.shift();
    old.pause();
    old.currentTime = 0;
  }
  audio.play().catch(() => {});
}

const FALLBACK_FAMILIES = ['ClassicCaillou', 'EmilyAnderson', 'JonathanJohnson', 'LittleBill']
  .map((id) => ({
    id,
    name: FAMILY_NAMES[id] || id.replace(/([a-z0-9])([A-Z])/g, '$1 $2'),
    sprites: {
      troublemaker: `/characters/Troublemakers/${id}/Troublemaker.png`,
      father: `/characters/Troublemakers/${id}/Father.png`,
      mother: `/characters/Troublemakers/${id}/Mother.png`,
    },
    dialogue: {
      victory: dialogueUrl(id, 'victory'),
      defeat: dialogueUrl(id, 'defeat'),
    },
  }));
const TEAM_NAMES = {
  parents: { en: 'Parents', ca: 'Pares' },
  troublemakers: { en: 'Troublemakers', ca: 'Entremaliats' },
};

const $ = (id) => document.getElementById(id);
const esc = (value) => String(value ?? '').replace(/[&<>"']/g, (ch) => ({
  '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;',
}[ch]));

const state = {
  lang: (() => { const v = localStorage.getItem('ctt-lang'); return v === 'ca' || v === 'es' ? v : 'en'; })(),
  code: localStorage.getItem('ctt-code') || null,
  playerId: localStorage.getItem('ctt-playerId') || null,
  lobby: null,
  map: null,
  snapshot: null,
  prevSnapshot: null,
  config: { sprint: { cooldownMs: 6500 } },
  items: null,
  effects: null,
  freezeRayImage: null,
  frozenImage: null,
  happyMealImage: null,
  freezeSounds: [],
  freezeSoundIndex: 0,
  happySounds: [],
  roles: FALLBACK_ROLES,
  families: FALLBACK_FAMILIES,
  screen: 'home',
  isHost: false,
  role: null,
  source: null,
  pollTimer: null,
  keys: new Set(),
  touch: {},
  lastInputSig: '',
  lastInputAt: 0,
  renderPositions: new Map(),
  particles: [],
  rays: [],
  useRequested: false,
  seenEvents: new Set(),
  lastResult: null,
  dialogueAudio: null,
  dialogueUrl: null,
  lastDialogueResultKey: null,
  // Ghost camera: centre tile coordinates plus zoom (1 = whole map). `dead`
  // starts immediately on grounding; `spectator` only flips after the delay.
  dead: false,
  ghostAt: 0,
  spectator: false,
  camera: { x: 0, y: 0, zoom: 1 },
  view: { scale: 1, ox: 0, oy: 0 },
  drag: null,
  lastFrameAt: 0,
};

const t = (key) => I18N[state.lang][key] ?? I18N.en[key] ?? key;
const roleMeta = (role) => state.roles[role] || FALLBACK_ROLES[role] || FALLBACK_ROLES.fatherA;
const roleName = (role) => roleMeta(role).name?.[state.lang] || role;
const teamName = (team) => TEAM_NAMES[team]?.[state.lang] || team;

// A grounded troublemaker keeps their seat in every snapshot (so presence and
// the result still work). Input stops at once; the ghost camera starts later.
function isDeadTroublemaker(snap) {
  if (!snap || !state.playerId) return false;
  const me = snap.players?.find((p) => p.id === state.playerId);
  return !me || (me.team === 'troublemakers' && !!me.eliminated);
}

// The A roles wear family 1's portraits and the B roles wear family 2's,
// matching the internal A/B slots used by the engine. Defaults keep the home
// screen populated before a host picks the pair.
const SPRITE_PART = {
  fatherA: 'father', motherA: 'mother', troublemakerA: 'troublemaker',
  fatherB: 'father', motherB: 'mother', troublemakerB: 'troublemaker',
};
function spriteFamilyForRole(role) {
  const ids = state.lobby?.families?.length
    ? state.lobby.families
    : FALLBACK_FAMILIES.slice(0, 2).map((f) => f.id);
  const slot = String(role).endsWith('B') ? 1 : 0;
  const id = ids[slot] || ids[0];
  return state.families.find((f) => f.id === id)
    || FALLBACK_FAMILIES.find((f) => f.id === id)
    || FALLBACK_FAMILIES[0];
}
const roleSprite = (role) => spriteFamilyForRole(role).sprites[SPRITE_PART[role] || 'father'];

function roleIcon(role, className = 'role-glyph') {
  const meta = roleMeta(role);
  return `<span class="${esc(className)} role-sprite" style="background:${esc(meta.color)}"
            title="${esc(roleName(role))}">
            <img src="${esc(roleSprite(role))}" alt="" />
            <span class="role-code" aria-hidden="true">${esc(meta.short)}</span>
          </span>`;
}

const roleImages = new Map();
function roleImage(role) {
  const src = roleSprite(role);
  if (!roleImages.has(src)) {
    const img = new Image();
    img.src = src;
    roleImages.set(src, img);
  }
  return roleImages.get(src);
}

function paintHeroArt() {
  const families = state.families?.length ? state.families : FALLBACK_FAMILIES;
  document.querySelectorAll('.art-player').forEach((el, i) => {
    const family = families[i % families.length];
    if (!family) return;
    el.dataset.family = family.id;
    el.style.setProperty('--player-color', familyAccent(family.id));
    el.innerHTML = `<img src="${esc(family.sprites.troublemaker)}" alt="" />`;
  });
}

// ---- Result dialogue -------------------------------------------------------
// The engine marks the speaker; these helpers only choose the family clip.

function stopDialogue() {
  if (state.dialogueAudio) {
    state.dialogueAudio.pause();
    state.dialogueAudio.currentTime = 0;
    state.dialogueAudio = null;
  }
  state.dialogueUrl = null;
}

function playDialogue(src) {
  if (!src) return;
  stopDialogue();
  state.dialogueUrl = src;
  const audio = new Audio(src);
  state.dialogueAudio = audio;
  // Autoplay can be blocked; the Result screen keeps a manual play button.
  audio.play().catch(() => {});
}

function speakerRoleForResult(result) {
  if (!result) return 'troublemakerA';
  if (result.dialogueRole) return result.dialogueRole;
  const standings = result.standings || [];
  const id = result.dialogueId || (result.winnerTeam === 'troublemakers' ? result.winnerId : null);
  const speaker = standings.find((s) => s.id === id);
  if (speaker) return speaker.role;
  const grounded = standings.filter((s) => s.team === 'troublemakers' && s.eliminated);
  return grounded.length ? grounded[grounded.length - 1].role : 'troublemakerA';
}

function dialogueUrlForResult(result, role) {
  const family = spriteFamilyForRole(role);
  const outcome = result.winnerTeam === 'troublemakers' ? 'victory' : 'defeat';
  return (family.dialogue && family.dialogue[outcome]) || dialogueUrl(family.id, outcome);
}

function applyI18n() {
  document.documentElement.lang = state.lang;
  document.querySelectorAll('[data-i18n]').forEach((el) => { el.textContent = t(el.dataset.i18n); });
  document.querySelectorAll('[data-i18n-placeholder]').forEach((el) => { el.placeholder = t(el.dataset.i18nPlaceholder); });
  document.querySelectorAll('[data-i18n-aria]').forEach((el) => { el.setAttribute('aria-label', t(el.dataset.i18nAria)); });
  $('btn-lang').textContent = 'ES / CA / EN';
}

function showScreen(name) {
  if (name !== 'result') stopDialogue();
  state.screen = name;
  document.querySelectorAll('.screen').forEach((s) => s.classList.toggle('active', s.id === `screen-${name}`));
}

async function api(method, route, body) {
  const res = await fetch(`/api${route}`, {
    method,
    headers: body ? { 'Content-Type': 'application/json' } : {},
    body: body ? JSON.stringify(body) : undefined,
  });
  let data = {};
  try { data = await res.json(); } catch { /* empty response */ }
  if (!res.ok) {
    const error = new Error(data.error || `HTTP ${res.status}`);
    error.status = res.status;
    throw error;
  }
  return data;
}

/* ---------------- Lobby flow ---------------- */

async function createRoom() {
  const name = $('player-name').value.trim() || 'Player';
  try {
    const data = await api('POST', '/rooms', { name });
    state.code = data.code;
    state.playerId = data.playerId;
    state.lobby = data.lobby;
    localStorage.setItem('ctt-code', state.code);
    localStorage.setItem('ctt-playerId', state.playerId);
    localStorage.setItem('ctt-name', name);
    $('home-error').textContent = '';
    showScreen('lobby');
    renderLobby();
    connectStream();
  } catch (err) {
    $('home-error').textContent = err.message;
  }
}

async function joinRoom() {
  const code = $('join-code').value.trim().toUpperCase();
  const name = $('player-name').value.trim() || 'Player';
  if (code.length !== 5) {
    $('home-error').textContent = state.lang === 'ca' ? 'El codi té 5 caràcters.' : 'Room codes have 5 characters.';
    return;
  }
  try {
    const data = await api('POST', `/rooms/${code}/join`, { name, playerId: state.playerId });
    state.code = code;
    state.playerId = data.playerId;
    state.lobby = data.lobby;
    localStorage.setItem('ctt-code', code);
    localStorage.setItem('ctt-playerId', data.playerId);
    localStorage.setItem('ctt-name', name);
    $('home-error').textContent = '';
    showScreen('lobby');
    renderLobby();
    connectStream();
  } catch (err) {
    $('home-error').textContent = err.message;
  }
}

async function resumeRoom() {
  if (!state.code || !state.playerId) return false;
  const name = localStorage.getItem('ctt-name') || 'Player';
  try {
    const data = await api('POST', `/rooms/${state.code}/join`, { name, playerId: state.playerId });
    state.lobby = data.lobby;
    showScreen('lobby');
    renderLobby();
    connectStream();
    return true;
  } catch (err) {
    // A finished/deleted room produces a 404/409 on join: try a read-only state
    // request so a player can still watch or re-enter an ongoing match.
    if (err.status === 404 || err.status === 409) {
      try {
        const data = await api('GET', `/rooms/${state.code}/state`);
        if (!data.lobby?.players.some((p) => p.id === state.playerId)) {
          localStorage.removeItem('ctt-code');
          localStorage.removeItem('ctt-playerId');
          state.code = null;
          state.playerId = null;
          return false;
        }
        state.lobby = data.lobby;
        if (data.map) { state.map = data.map; state.snapshot = data; }
        connectStream();
        if (data.status === 'playing') enterGame();
        else if (data.result) showResult(data.result);
        else { showScreen('lobby'); renderLobby(); }
        return true;
      } catch { /* room really is gone */ }
    }
    localStorage.removeItem('ctt-code');
    state.code = null;
    return false;
  }
}

function renderLobby() {
  const lobby = state.lobby;
  if (!lobby) return;
  state.isHost = lobby.hostId === state.playerId;
  state.role = lobby.players.find((p) => p.id === state.playerId)?.role || null;
  $('room-code').textContent = lobby.code;

  const chosenFamilies = lobby.families || [];
  const startBtn = $('btn-start');
  startBtn.disabled = !state.isHost || chosenFamilies.length !== 2;
  startBtn.title = !state.isHost
    ? (state.lang === 'ca' ? 'Només l’amfitrió' : 'Host only')
    : chosenFamilies.length !== 2 ? t('needFamilies') : '';
  renderFamilyGrid();

  $('player-list').innerHTML = lobby.players.map((p) => `
    <li style="--role-color:${esc(roleMeta(p.role).color)}">
      ${roleIcon(p.role)}
      <span class="who">${esc(p.name)}</span>
      ${p.id === lobby.hostId ? `<span class="host-badge">${state.lang === 'ca' ? 'AMFITRIÓ' : 'HOST'}</span>` : ''}
      <span class="tag">${esc(roleName(p.role))}</span>
    </li>`).join('');

  $('role-grid').innerHTML = lobby.roles.map((slot) => {
    const owner = slot.takenBy ? lobby.players.find((p) => p.id === slot.takenBy) : null;
    const selected = slot.takenBy === state.playerId;
    return `
      <button class="role-btn ${selected ? 'selected' : ''} ${owner && !selected ? 'taken' : ''}"
              data-role="${esc(slot.role)}" aria-pressed="${selected}">
        ${roleIcon(slot.role)}
        <span class="role-meta">
          <strong>${esc(roleName(slot.role))}</strong>
          <small>${esc(teamName(slot.team))} - ${owner ? esc(owner.name) : esc(t('free'))}</small>
        </span>
      </button>`;
  }).join('');
}

function renderFamilyGrid() {
  const grid = $('family-grid');
  if (!grid || !state.lobby) return;
  const chosen = state.lobby.families || [];
  grid.innerHTML = state.families.map((family) => {
    const slot = chosen.indexOf(family.id);
    const canPick = state.isHost && (slot >= 0 || chosen.length < 2);
    const badge = slot === 0 ? t('familyA') : slot === 1 ? t('familyB') : '';
    return `
      <button class="family-btn ${slot >= 0 ? 'selected' : ''}"
              data-family="${esc(family.id)}" aria-pressed="${slot >= 0}"
              ${canPick ? '' : 'disabled'}>
        <span class="family-slot">${esc(badge)}</span>
        <span class="family-sprites">
          <img src="${esc(family.sprites.troublemaker)}" alt="" />
          <img src="${esc(family.sprites.father)}" alt="" />
          <img src="${esc(family.sprites.mother)}" alt="" />
        </span>
        <strong>${esc(family.name)}</strong>
      </button>`;
  }).join('');
}

async function toggleFamily(id) {
  const chosen = state.lobby?.families || [];
  const next = [];
  let wasSelected = false;
  for (const family of chosen) {
    if (family === id) { wasSelected = true; continue; }
    next.push(family);
  }
  if (!wasSelected && next.length < 2) next.push(id);
  try {
    const data = await api('POST', `/rooms/${state.code}/families`, {
      playerId: state.playerId, families: next,
    });
    state.lobby = data.lobby;
    renderLobby();
  } catch (err) {
    $('lobby-error').textContent = err.message;
  }
}

async function startGame() {
  try {
    await api('POST', `/rooms/${state.code}/start`, { playerId: state.playerId });
    const data = await api('GET', `/rooms/${state.code}/state`);
    state.map = data.map;
    state.snapshot = data;
    enterGame();
  } catch (err) {
    $('lobby-error').textContent = err.message;
  }
}

/* ---------------- Async transport ---------------- */

function onPacket(type, data) {
  if (type === 'hello') {
    if (data.lobby) { state.lobby = data.lobby; renderLobby(); }
    if (data.map) { state.map = data.map; state.snapshot = data; }
    if (data.status === 'playing') enterGame();
    else if (data.status === 'finished' && data.result) showResult(data.result);
  } else if (type === 'lobby') {
    state.lobby = data;
    renderLobby();
  } else if (type === 'start') {
    state.map = data.map;
    state.snapshot = data;
    enterGame();
  } else if (type === 'state') {
    // The /state poll also carries the lobby while the match has not started.
    // Without this, a broken SSE stream leaves the player counter frozen.
    if (data.lobby) {
      state.lobby = data.lobby;
      if (state.screen === 'lobby') renderLobby();
    }
    if (data.players) {
      state.prevSnapshot = state.snapshot;
      state.snapshot = data;
      if (data.map) state.map = data.map;
      processEvents(data.events || []);
      updateHUD(data);
    }
    if (data.status === 'finished' && data.result && state.screen !== 'result') showResult(data.result);
  } else if (type === 'result') {
    showResult(data.result);
  }
}

function startPolling() {
  if (state.pollTimer) return;
  const poll = async () => {
    try {
      const data = await api('GET', `/rooms/${state.code}/state`);
      onPacket('state', data);
      const result = await api('GET', `/rooms/${state.code}/result`);
      if (result.finished) onPacket('result', result);
    } catch { /* server may be restarting */ }
  };
  poll();
  state.pollTimer = setInterval(poll, 250);
}

function connectStream() {
  if (state.source) { state.source.close(); state.source = null; }
  if (state.pollTimer) { clearInterval(state.pollTimer); state.pollTimer = null; }
  if (typeof EventSource === 'undefined') { startPolling(); return; }

  const url = `/api/rooms/${state.code}/events?playerId=${encodeURIComponent(state.playerId)}`;
  const source = new EventSource(url);
  state.source = source;
  ['hello', 'lobby', 'start', 'state', 'result'].forEach((name) => {
    source.addEventListener(name, (event) => {
      try { onPacket(name, JSON.parse(event.data)); } catch { /* malformed packet */ }
    });
  });
  source.onerror = () => {
    if (source.readyState === EventSource.CLOSED) {
      source.close();
      if (state.source === source) state.source = null;
      startPolling(); // asynchronous HTTP fallback
    }
  };
}

/* ---------------- Input ---------------- */

function currentIntent() {
  const k = state.keys;
  let dx = 0; let dy = 0;
  if (k.has('a') || k.has('arrowleft') || state.touch.left) dx -= 1;
  if (k.has('d') || k.has('arrowright') || state.touch.right) dx += 1;
  if (k.has('w') || k.has('arrowup') || state.touch.up) dy -= 1;
  if (k.has('s') || k.has('arrowdown') || state.touch.down) dy += 1;
  const sprint = k.has(' ') || k.has('shift') || !!state.touch.sprint;
  return { dx, dy, sprint };
}

function bindInput() {
  window.addEventListener('keydown', (e) => {
    const key = e.key.toLowerCase();
    if (state.screen === 'game' && ['arrowup', 'arrowdown', 'arrowleft', 'arrowright', ' ', 'f'].includes(key)) e.preventDefault();
    if (key === 'f' && !e.repeat && state.screen === 'game') state.useRequested = true;
    state.keys.add(key);
  });
  window.addEventListener('keyup', (e) => state.keys.delete(e.key.toLowerCase()));
  window.addEventListener('blur', () => { state.keys.clear(); state.touch = {}; });

  document.querySelectorAll('.pad[data-dir]').forEach((btn) => {
    const dir = btn.dataset.dir;
    const down = (e) => { e.preventDefault(); state.touch[dir] = true; btn.classList.add('held'); };
    const up = () => { state.touch[dir] = false; btn.classList.remove('held'); };
    btn.addEventListener('pointerdown', down);
    btn.addEventListener('pointerup', up);
    btn.addEventListener('pointercancel', up);
    btn.addEventListener('pointerleave', up);
  });
  const sprintBtn = $('btn-sprint');
  sprintBtn.addEventListener('pointerdown', (e) => {
    e.preventDefault(); state.touch.sprint = true; sprintBtn.classList.add('held');
  });
  ['pointerup', 'pointercancel', 'pointerleave'].forEach((evt) =>
    sprintBtn.addEventListener(evt, () => { state.touch.sprint = false; sprintBtn.classList.remove('held'); }));

  $('btn-freeze').addEventListener('pointerdown', (e) => {
    e.preventDefault();
    if (!$('btn-freeze').disabled) state.useRequested = true;
  });

  setInterval(() => {
    if (state.screen !== 'game' || !state.snapshot || !state.code || !state.playerId) return;
    if (isDeadTroublemaker(state.snapshot)) return; // a dead player cannot drive a character during the delay either
    const intent = currentIntent();
    const use = state.useRequested;
    const sig = `${intent.dx}|${intent.dy}|${intent.sprint}|${use ? 1 : 0}`;
    if (sig !== state.lastInputSig || Date.now() - state.lastInputAt > 1200) {
      state.lastInputSig = sig;
      state.lastInputAt = Date.now();
      if (use) state.useRequested = false;
      api('POST', `/rooms/${state.code}/input`, { playerId: state.playerId, ...intent, use }).catch(() => {});
    }
  }, 60);
}

/* ---------------- Rendering ---------------- */

const canvas = $('game-canvas');
const ctx = canvas.getContext('2d');

/* ---------------- Ghost free camera ---------------- */
// Only grounded human troublemakers get this, and only after the short delay.
// The map is still drawn from the same snapshots; only the view transform changes.

function baseScale() {
  return state.map ? Math.min(canvas.width / state.map.cols, canvas.height / state.map.rows) : 1;
}

function clampSpectatorCamera() {
  const cam = state.camera;
  cam.zoom = Math.max(1, Math.min(3, cam.zoom));
  if (!state.map) return;
  const scale = baseScale() * cam.zoom;
  const halfW = canvas.width / (2 * scale);
  const halfH = canvas.height / (2 * scale);
  // The ghost may pass through inner wall tiles, but the view stops at the solid
  // outer border. If an axis is smaller than the viewport, centre it instead.
  const clampAxis = (value, size, halfView) => halfView >= size / 2
    ? size / 2
    : Math.max(halfView, Math.min(size - halfView, value));
  cam.x = clampAxis(cam.x, state.map.cols, halfW);
  cam.y = clampAxis(cam.y, state.map.rows, halfH);
}

function resetSpectatorCamera() {
  state.camera.x = state.map ? state.map.cols / 2 : 0;
  state.camera.y = state.map ? state.map.rows / 2 : 0;
  state.camera.zoom = 1;
  clampSpectatorCamera();
}

function zoomSpectatorCamera(factor, clientX, clientY) {
  if (!state.spectator || !state.map) return;
  const view = state.view;
  const rect = canvas.getBoundingClientRect();
  const px = clientX == null ? canvas.width / 2 : ((clientX - rect.left) / rect.width) * canvas.width;
  const py = clientY == null ? canvas.height / 2 : ((clientY - rect.top) / rect.height) * canvas.height;
  const mapX = (px - view.ox) / view.scale;
  const mapY = (py - view.oy) / view.scale;
  const zoom = Math.max(1, Math.min(3, state.camera.zoom * factor));
  if (zoom === state.camera.zoom) return;
  state.camera.zoom = zoom;
  const scale = baseScale() * zoom;
  // Keep the tile under the cursor pinned to the same screen position.
  state.camera.x = mapX - (px - canvas.width / 2) / scale;
  state.camera.y = mapY - (py - canvas.height / 2) / scale;
  clampSpectatorCamera();
}

function endSpectatorDrag() {
  if (!state.drag) return;
  state.drag = null;
  canvas.classList.remove('dragging');
}

function bindSpectatorCamera() {
  canvas.addEventListener('pointerdown', (e) => {
    if (!state.spectator) return;
    if (canvas.setPointerCapture) canvas.setPointerCapture(e.pointerId);
    state.drag = { id: e.pointerId, x: e.clientX, y: e.clientY };
    canvas.classList.add('dragging');
  });
  canvas.addEventListener('pointermove', (e) => {
    if (!state.spectator || !state.drag || state.drag.id !== e.pointerId) return;
    const rect = canvas.getBoundingClientRect();
    const dx = ((e.clientX - state.drag.x) / rect.width) * canvas.width;
    const dy = ((e.clientY - state.drag.y) / rect.height) * canvas.height;
    state.camera.x -= dx / state.view.scale;
    state.camera.y -= dy / state.view.scale;
    state.drag.x = e.clientX;
    state.drag.y = e.clientY;
    clampSpectatorCamera();
  });
  canvas.addEventListener('pointerup', endSpectatorDrag);
  canvas.addEventListener('pointercancel', endSpectatorDrag);
  canvas.addEventListener('pointerleave', endSpectatorDrag);
  canvas.addEventListener('wheel', (e) => {
    if (!state.spectator) return;
    e.preventDefault();
    zoomSpectatorCamera(e.deltaY < 0 ? 1.12 : 1 / 1.12, e.clientX, e.clientY);
  }, { passive: false });
  $('btn-zoom-in').addEventListener('click', () => zoomSpectatorCamera(1.25));
  $('btn-zoom-out').addEventListener('click', () => zoomSpectatorCamera(1 / 1.25));
  $('btn-reset-view').addEventListener('click', resetSpectatorCamera);
}

function enterGame() {
  showScreen('game');
  state.renderPositions = new Map();
  state.particles = [];
  state.rays = [];
  state.useRequested = false;
  state.lastInputSig = '';
  state.dead = false;
  state.ghostAt = 0;
  state.spectator = false;
  endSpectatorDrag();
  resetSpectatorCamera();
  if (state.snapshot) updateHUD(state.snapshot);
}

function addParticles(x, y, color, count) {
  if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;
  for (let i = 0; i < count; i++) {
    const angle = Math.random() * Math.PI * 2;
    const speed = 0.6 + Math.random() * 1.8;
    state.particles.push({
      x, y, vx: Math.cos(angle) * speed, vy: Math.sin(angle) * speed,
      life: 1, color,
    });
  }
}

function processEvents(events) {
  for (const ev of events) {
    const key = `${ev.type}:${ev.now}:${ev.id || ''}:${ev.by || ''}`;
    if (state.seenEvents.has(key)) continue;
    state.seenEvents.add(key);
    if (state.seenEvents.size > 200) state.seenEvents.clear();

    if (ev.type === 'coin') {
      addParticles(ev.x, ev.y, '#ffd166', 7);
      if (ev.id === state.playerId) toast(t('plusCoin'), 'coin');
    } else if (ev.type === 'catch') {
      addParticles(ev.x, ev.y, '#ef476f', 20);
      toast(`${roleName(roleOf(ev.id))}: ${t('caughtToast')} (${ev.dropped})`, 'catch');
    } else if (ev.type === 'confiscate') {
      addParticles(ev.x, ev.y, '#4cc9f0', 6);
    } else if (ev.type === 'freezeRayPickup') {
      addParticles(ev.x, ev.y, '#a5f3fc', 10);
      if (ev.id === state.playerId) toast(t('freezePickup'), 'freeze');
    } else if (ev.type === 'happyMealPickup') {
      addParticles(ev.x, ev.y, '#ffd166', 14);
      playHappyMealSound();
      if (ev.id === state.playerId) {
        const key = ev.killed ? 'mealVenenousOut'
          : ev.venenous ? 'mealVenenousPickup' : 'mealPickup';
        toast(t(key), 'meal');
      }
    } else if (ev.type === 'freezeRay') {
      const length = state.config.freezeRay?.length || 7.5;
      state.rays.push({
        x: ev.x, y: ev.y,
        dx: Number(ev.facingX) || 0, dy: Number(ev.facingY) || 0,
        length, expires: performance.now() + 260,
      });
      addParticles(ev.x, ev.y, '#a5f3fc', 12);
      playFreezeRaySound();
      if (ev.id === state.playerId) toast(t('freezeHeld'), 'freeze');
    } else if (ev.type === 'freeze') {
      addParticles(ev.x, ev.y, '#a5f3fc', 14);
      if (ev.id === state.playerId) toast(t('freezeFrozen'), 'freeze');
    } else if (ev.type === 'finish') {
      addParticles(ev.x || 10, ev.y || 10, '#ffffff', 24);
    }
  }
}

function roleOf(playerId) {
  return state.snapshot?.players.find((p) => p.id === playerId)?.role || 'fatherA';
}

function toast(text, cls = '') {
  const el = document.createElement('div');
  el.className = `toast ${cls}`;
  el.textContent = text.replace(/<[^>]*>/g, '');
  $('toasts').appendChild(el);
  setTimeout(() => el.remove(), 2600);
  while ($('toasts').children.length > 5) $('toasts').firstElementChild.remove();
}

function roundRect(c, x, y, w, h, r) {
  const radius = Math.min(r, w / 2, h / 2);
  c.beginPath();
  c.moveTo(x + radius, y);
  c.arcTo(x + w, y, x + w, y + h, radius);
  c.arcTo(x + w, y + h, x, y + h, radius);
  c.arcTo(x, y + h, x, y, radius);
  c.arcTo(x, y, x + w, y, radius);
  c.closePath();
}

function drawShape(c, shape, x, y, size) {
  c.beginPath();
  if (shape === 'square') {
    roundRect(c, x - size, y - size, size * 2, size * 2, size * 0.35);
  } else if (shape === 'triangle') {
    c.moveTo(x, y - size * 1.15);
    c.lineTo(x + size, y + size * 0.85);
    c.lineTo(x - size, y + size * 0.85);
    c.closePath();
  } else {
    for (let i = 0; i < 10; i++) {
      const angle = -Math.PI / 2 + (i * Math.PI) / 5;
      const radius = i % 2 === 0 ? size * 1.15 : size * 0.5;
      const px = x + Math.cos(angle) * radius;
      const py = y + Math.sin(angle) * radius;
      if (i === 0) c.moveTo(px, py); else c.lineTo(px, py);
    }
    c.closePath();
  }
  c.fill();
  c.stroke();
}

function renderPosition(player, scale) {
  let pos = state.renderPositions.get(player.id);
  if (!pos) { pos = { x: player.x, y: player.y }; state.renderPositions.set(player.id, pos); }
  const factor = player.id === state.playerId ? 0.45 : 0.3;
  pos.x += (player.x - pos.x) * factor;
  pos.y += (player.y - pos.y) * factor;
  return pos;
}

function draw(now) {
  requestAnimationFrame(draw);
  if (state.screen !== 'game' || !state.snapshot || !state.map) return;

  const { cols, rows, tiles } = state.map;
  const W = canvas.width;
  const H = canvas.height;
  const dt = state.lastFrameAt ? Math.min(0.05, (now - state.lastFrameAt) / 1000) : 0;
  state.lastFrameAt = now;

  if (state.spectator) {
    const k = state.keys;
    let px = 0; let py = 0;
    if (k.has('a') || k.has('arrowleft')) px -= 1;
    if (k.has('d') || k.has('arrowright')) px += 1;
    if (k.has('w') || k.has('arrowup')) py -= 1;
    if (k.has('s') || k.has('arrowdown')) py += 1;
    if (px || py) {
      const len = Math.hypot(px, py);
      const viewScale = baseScale() * state.camera.zoom;
      const step = (420 * dt) / viewScale;
      state.camera.x += (px / len) * step;
      state.camera.y += (py / len) * step;
      clampSpectatorCamera();
    }
  }

  const scale = state.spectator ? baseScale() * state.camera.zoom : baseScale();
  const centerX = state.spectator ? state.camera.x : cols / 2;
  const centerY = state.spectator ? state.camera.y : rows / 2;
  const ox = W / 2 - centerX * scale;
  const oy = H / 2 - centerY * scale;
  state.view = { scale, ox, oy };

  const theme = (state.map.theme || 'urban').toLowerCase();
  const palettes = {
    urban:  { sky1:'#9fd7ff', sky2:'#dff4ff', floorA:'#bfc7d6', floorB:'#aeb8ca', wall:'#6a74a8', wallTop:'#9aa6de', line:'#3a416e', accent:'#ffe06a', accent2:'#7ad7ff' },
    rural:  { sky1:'#9be7ff', sky2:'#e8fbff', floorA:'#8fd86a', floorB:'#7ac857', wall:'#c96a3a', wallTop:'#f0a06a', line:'#7a3518', accent:'#fff59a', accent2:'#ffb3d1' },
    park:   { sky1:'#8fe3ff', sky2:'#e9fbff', floorA:'#7edc78', floorB:'#66c766', wall:'#4fa85a', wallTop:'#8be08a', line:'#2f6f3a', accent:'#ff9ad1', accent2:'#ffe36e' },
    spring: { sky1:'#b9f0ff', sky2:'#fff3fb', floorA:'#97e68a', floorB:'#7fd676', wall:'#7bbf6a', wallTop:'#b8f0a0', line:'#4f8a45', accent:'#ffb3d9', accent2:'#fff08a' },
    summer: { sky1:'#57c9ff', sky2:'#fff0a8', floorA:'#ffe06a', floorB:'#f6cf4f', wall:'#4ec2d8', wallTop:'#9be8f5', line:'#1f7f9a', accent:'#ff8a7a', accent2:'#7dffb2' },
    autumn: { sky1:'#ffcf8a', sky2:'#ffe9c8', floorA:'#f2b45e', floorB:'#e39a4a', wall:'#b05a2a', wallTop:'#e08a55', line:'#6f2f18', accent:'#d9483b', accent2:'#ffd166' },
    winter: { sky1:'#d9f2ff', sky2:'#ffffff', floorA:'#dff3ff', floorB:'#cbe8fb', wall:'#7aa7d8', wallTop:'#c8e6ff', line:'#3f6796', accent:'#ffffff', accent2:'#9ad7ff' },
  };
  const pal = palettes[theme] || palettes.urban;

  ctx.clearRect(0, 0, W, H);
  const bg = ctx.createLinearGradient(0, 0, 0, H);
  bg.addColorStop(0, pal.sky1);
  bg.addColorStop(1, pal.sky2);
  ctx.fillStyle = bg;
  ctx.fillRect(0, 0, W, H);

  // Cartoon floor tiles.
  for (let r = 0; r < rows; r++) {
    for (let c = 0; c < cols; c++) {
      if (tiles[r * cols + c] === '1' || tiles[r * cols + c] === 1) continue;
      const x = ox + c * scale;
      const y = oy + r * scale;
      ctx.fillStyle = ((c + r) & 1) === 0 ? pal.floorA : pal.floorB;
      ctx.fillRect(x, y, scale + 0.5, scale + 0.5);
      ctx.fillStyle = 'rgba(255,255,255,0.18)';
      ctx.fillRect(x + scale * 0.08, y + scale * 0.08, scale * 0.84, scale * 0.18);
      const hash = (c * 73856093) ^ (r * 19349663);
      if ((hash & 15) === 0) {
        ctx.fillStyle = pal.accent;
        ctx.beginPath(); ctx.arc(x + scale * 0.28, y + scale * 0.72, Math.max(1, scale * 0.06), 0, Math.PI * 2); ctx.fill();
      } else if ((hash & 15) === 1) {
        ctx.fillStyle = pal.accent2;
        ctx.beginPath(); ctx.arc(x + scale * 0.72, y + scale * 0.35, Math.max(1, scale * 0.05), 0, Math.PI * 2); ctx.fill();
      }
    }
  }
  // Cartoon walls/props.
  for (let r = 0; r < rows; r++) {
    for (let c = 0; c < cols; c++) {
      if (tiles[r * cols + c] !== '1' && tiles[r * cols + c] !== 1) continue;
      const x = ox + c * scale;
      const y = oy + r * scale;
      roundRect(ctx, x + scale * 0.06, y + scale * 0.08, scale * 0.88, scale * 0.86, scale * 0.22);
      ctx.fillStyle = pal.wall;
      ctx.fill();
      ctx.strokeStyle = pal.line;
      ctx.lineWidth = Math.max(1.5, scale * 0.07);
      ctx.stroke();
      roundRect(ctx, x + scale * 0.14, y + scale * 0.14, scale * 0.72, scale * 0.24, scale * 0.12);
      ctx.fillStyle = pal.wallTop;
      ctx.fill();
      const hash = (c * 91573) ^ (r * 32771);
      if (theme === 'urban') {
        ctx.fillStyle = ((hash & 1) === 0) ? pal.accent : pal.accent2;
        ctx.fillRect(x + scale * 0.28, y + scale * 0.52, scale * 0.14, scale * 0.14);
        ctx.fillRect(x + scale * 0.58, y + scale * 0.52, scale * 0.14, scale * 0.14);
      } else if (theme === 'winter') {
        ctx.fillStyle = 'rgba(255,255,255,0.9)';
        roundRect(ctx, x + scale * 0.18, y + scale * 0.12, scale * 0.64, scale * 0.18, scale * 0.1); ctx.fill();
      } else if (theme === 'park' || theme === 'spring' || theme === 'rural') {
        ctx.fillStyle = pal.accent2;
        ctx.beginPath(); ctx.arc(x + scale * 0.35, y + scale * 0.58, scale * 0.1, 0, Math.PI*2); ctx.fill();
        ctx.fillStyle = pal.accent;
        ctx.beginPath(); ctx.arc(x + scale * 0.66, y + scale * 0.66, scale * 0.08, 0, Math.PI*2); ctx.fill();
      } else if (theme === 'autumn') {
        ctx.fillStyle = pal.accent;
        ctx.beginPath(); ctx.arc(x + scale * 0.68, y + scale * 0.62, scale * 0.1, 0, Math.PI*2); ctx.fill();
      } else if (theme === 'summer') {
        ctx.fillStyle = pal.accent;
        ctx.fillRect(x + scale * 0.2, y + scale * 0.56, scale * 0.6, scale * 0.1);
      }
    }
  }
  ctx.strokeStyle = pal.line;
  ctx.lineWidth = Math.max(3, scale * 0.18);
  ctx.strokeRect(ox + scale * 0.05, oy + scale * 0.05, cols * scale - scale * 0.1, rows * scale - scale * 0.1);

  // Coins.
  for (const coin of state.snapshot.coins) {
    const bob = Math.sin(now / 380 + coin.id * 0.7) * scale * 0.06;
    const x = ox + coin.x * scale;
    const y = oy + coin.y * scale + bob;
    const radius = scale * 0.15;
    const glow = ctx.createRadialGradient(x, y, 0, x, y, radius * 2.2);
    glow.addColorStop(0, 'rgba(255,230,140,0.55)');
    glow.addColorStop(1, 'rgba(255,209,102,0)');
    ctx.fillStyle = glow;
    ctx.fillRect(x - radius * 2.2, y - radius * 2.2, radius * 4.4, radius * 4.4);
    ctx.beginPath();
    ctx.arc(x, y, radius, 0, Math.PI * 2);
    ctx.fillStyle = '#ffd166';
    ctx.fill();
    ctx.strokeStyle = '#a86b00';
    ctx.lineWidth = Math.max(1, scale * 0.025);
    ctx.stroke();
    ctx.beginPath();
    ctx.arc(x - radius * 0.3, y - radius * 0.3, radius * 0.22, 0, Math.PI * 2);
    ctx.fillStyle = 'rgba(255,255,255,0.85)';
    ctx.fill();
  }

  // Freeze Ray pickup, drawn from the exported sprite when it finishes loading.
  if (state.snapshot.freezeRay) {
    const item = state.snapshot.freezeRay;
    const x = ox + item.x * scale;
    const y = oy + item.y * scale;
    const pulse = 1 + Math.sin(now / 260) * 0.08;
    const glow = ctx.createRadialGradient(x, y, 0, x, y, scale * 1.1);
    glow.addColorStop(0, 'rgba(165,243,252,0.55)');
    glow.addColorStop(1, 'rgba(165,243,252,0)');
    ctx.fillStyle = glow;
    ctx.fillRect(x - scale * 1.1, y - scale * 1.1, scale * 2.2, scale * 2.2);
    const img = freezeRayImage();
    if (img.complete && img.naturalWidth > 0) {
      const w = scale * 1.25 * pulse;
      const h = w * (img.naturalHeight / img.naturalWidth);
      ctx.drawImage(img, x - w / 2, y - h / 2, w, h);
    } else {
      ctx.fillStyle = '#a5f3fc';
      roundRect(ctx, x - scale * 0.28, y - scale * 0.28, scale * 0.56, scale * 0.56, scale * 0.1);
      ctx.fill();
    }
  }

  // Happy Meals: consumed on contact, so they only exist as floor pickups.
  for (const meal of state.snapshot.happyMeals || []) {
    const x = ox + meal.x * scale;
    const y = oy + meal.y * scale;
    const pulse = 1 + Math.sin(now / 310) * 0.07;
    const glow = ctx.createRadialGradient(x, y, 0, x, y, scale * 1.05);
    glow.addColorStop(0, 'rgba(255,209,102,0.5)');
    glow.addColorStop(1, 'rgba(255,209,102,0)');
    ctx.fillStyle = glow;
    ctx.fillRect(x - scale * 1.05, y - scale * 1.05, scale * 2.1, scale * 2.1);
    const img = happyMealImage();
    if (img.complete && img.naturalWidth > 0) {
      const w = scale * 0.95 * pulse;
      const h = w * (img.naturalHeight / img.naturalWidth);
      ctx.drawImage(img, x - w / 2, y - h / 2, w, h);
    } else {
      ctx.fillStyle = '#ffd166';
      roundRect(ctx, x - scale * 0.26, y - scale * 0.26, scale * 0.52, scale * 0.52, scale * 0.1);
      ctx.fill();
      ctx.strokeStyle = '#a86b00';
      ctx.lineWidth = Math.max(1, scale * 0.025);
      ctx.stroke();
    }
  }

  // Players.
  for (const p of state.snapshot.players) {
    if (p.eliminated) continue;
    const pos = renderPosition(p, scale);
    const x = ox + pos.x * scale;
    const y = oy + pos.y * scale;
    const size = scale * 0.34;
    const mine = p.id === state.playerId;
    ctx.save();
    ctx.globalAlpha = p.grace ? 0.42 + 0.35 * Math.sin(now / 90) : 1;
    if (p.sprinting) {
      ctx.shadowColor = p.color;
      ctx.shadowBlur = scale * 0.8;
    }

    const img = roleImage(p.role);
    let box = null;
    if (img.complete && img.naturalWidth > 0) {
      // Keep the portrait's aspect ratio; the tall sprites are normalised to
      // roughly 2.6 shape-sizes high so they do not dwarf the coins.
      const h = size * 2.6;
      const w = h * (img.naturalWidth / img.naturalHeight);
      box = { x: x - w / 2, y: y - h * 0.62, w, h };
      ctx.drawImage(img, box.x, box.y, w, h);
      if (mine) {
        ctx.strokeStyle = '#ffffff';
        ctx.lineWidth = Math.max(2, scale * 0.08);
        roundRect(ctx, box.x - 2, box.y - 2, w + 4, h + 4, scale * 0.16);
        ctx.stroke();
      }
    } else {
      // Shape/colour fallback while the PNG finishes loading.
      ctx.fillStyle = p.color;
      ctx.strokeStyle = mine ? '#ffffff' : 'rgba(8,10,28,0.85)';
      ctx.lineWidth = mine ? Math.max(2, scale * 0.1) : Math.max(1, scale * 0.04);
      drawShape(ctx, p.shape, x, y, size);
    }
    ctx.restore();

    // The Happy Meal boost is visible without needing another held-item icon.
    if (p.boosted) {
      ctx.save();
      ctx.globalAlpha = 0.8;
      ctx.strokeStyle = '#ffd166';
      ctx.lineWidth = Math.max(1, scale * 0.05);
      ctx.beginPath();
      ctx.arc(x, y - scale * 0.45, scale * 0.65, 0, Math.PI * 2);
      ctx.stroke();
      ctx.restore();
    }

    // Frozen players are covered by the exported ice-cube sprite.
    if (p.frozen) {
      const img = frozenImage();
      if (img.complete && img.naturalWidth > 0) {
        // Centre the cube on the character portrait. Keep its aspect ratio so
        // the ice does not stretch into the tall character sprite.
        const target = box || {
          x: x - size * 0.8, y: y - size * 1.45, w: size * 1.6, h: size * 2.9,
        };
        const cx = target.x + target.w / 2;
        const cy = target.y + target.h / 2;
        const h = Math.max(target.w * 1.2, target.h * 1.02);
        const w = h * (img.naturalWidth / img.naturalHeight);
        ctx.save();
        ctx.globalAlpha = 0.95;
        ctx.drawImage(img, cx - w / 2, cy - h / 2, w, h);
        ctx.restore();
      } else {
        // Last-resort marker while the PNG is still loading.
        ctx.save();
        ctx.globalAlpha = 0.48;
        ctx.fillStyle = '#a5f3fc';
        ctx.strokeStyle = '#e0faff';
        ctx.lineWidth = Math.max(1, scale * 0.04);
        roundRect(ctx, x - scale * 0.42, y - scale * 1.1,
          scale * 0.84, scale * 2.2, scale * 0.08);
        ctx.fill();
        ctx.stroke();
        ctx.restore();
      }
    }

    if (p.hasFreezeRay) {
      const img = freezeRayImage();
      const h = scale * 0.4;
      const w = img.complete && img.naturalWidth > 0
        ? h * (img.naturalWidth / img.naturalHeight)
        : h;
      ctx.save();
      ctx.globalAlpha = 0.95;
      if (img.complete && img.naturalWidth > 0) ctx.drawImage(img, x - w / 2, y - scale * 1.25, w, h);
      else {
        ctx.fillStyle = '#a5f3fc';
        roundRect(ctx, x - h / 2, y - scale * 1.25, h, h, scale * 0.05);
        ctx.fill();
      }
      ctx.restore();
    }

    ctx.font = `800 ${Math.max(9, scale * 0.36)}px "DK Black Bamboo", system-ui, sans-serif`;
    ctx.textAlign = 'center';
    ctx.fillStyle = 'rgba(8,10,28,0.85)';
    ctx.fillText(roleMeta(p.role).short, x, y + scale * 0.1);
    ctx.fillStyle = p.color;
    ctx.fillText(roleMeta(p.role).short, x, y + scale * 0.08);

    if (p.team === 'troublemakers') {
      const label = `${p.coins}/${state.snapshot.goal}`;
      ctx.font = `800 ${Math.max(9, scale * 0.32)}px "DK Black Bamboo", system-ui, sans-serif`;
      const width = ctx.measureText(label).width + scale * 0.3;
      roundRect(ctx, x - width / 2, y - scale * 0.95, width, scale * 0.42, scale * 0.12);
      ctx.fillStyle = 'rgba(10,13,34,0.88)';
      ctx.fill();
      ctx.fillStyle = '#ffd166';
      ctx.fillText(label, x, y - scale * 0.64);
    }
  }

  // Freeze Ray beams (short-lived, driven by engine events).
  for (let i = state.rays.length - 1; i >= 0; i--) {
    const ray = state.rays[i];
    const life = (ray.expires - now) / 260;
    if (life <= 0) { state.rays.splice(i, 1); continue; }
    const len = Math.hypot(ray.dx, ray.dy) || 1;
    const dx = ray.dx / len;
    const dy = ray.dy / len;
    const x1 = ox + ray.x * scale;
    const y1 = oy + ray.y * scale;
    const x2 = x1 + dx * ray.length * scale;
    const y2 = y1 + dy * ray.length * scale;
    ctx.save();
    ctx.globalAlpha = Math.max(0, Math.min(1, life));
    ctx.strokeStyle = 'rgba(165,243,252,0.95)';
    ctx.shadowColor = '#67e8f9';
    ctx.shadowBlur = scale * 0.5;
    ctx.lineWidth = Math.max(2, scale * 0.18);
    ctx.lineCap = 'round';
    ctx.beginPath();
    ctx.moveTo(x1, y1);
    ctx.lineTo(x2, y2);
    ctx.stroke();
    ctx.strokeStyle = 'rgba(255,255,255,0.85)';
    ctx.lineWidth = Math.max(1, scale * 0.05);
    ctx.stroke();
    ctx.restore();
  }

  // Particles.
  for (let i = state.particles.length - 1; i >= 0; i--) {
    const p = state.particles[i];
    p.x += p.vx * 0.016;
    p.y += p.vy * 0.016;
    p.life -= 0.02;
    if (p.life <= 0) { state.particles.splice(i, 1); continue; }
    ctx.globalAlpha = p.life;
    ctx.fillStyle = p.color;
    ctx.beginPath();
    ctx.arc(ox + p.x * scale, oy + p.y * scale, scale * 0.08 * p.life, 0, Math.PI * 2);
    ctx.fill();
  }
  ctx.globalAlpha = 1;
}

function updateHUD(snap) {
  const me = snap.players.find((p) => p.id === state.playerId);
  const dead = isDeadTroublemaker(snap);
  const now = performance.now();

  if (dead && !state.dead) {
    // Grounding is immediate: drop controls and arm the ghost camera timer.
    state.dead = true;
    state.ghostAt = now + GHOST_DELAY_MS;
    state.keys.clear();
    state.touch = {};
    state.useRequested = false;
    state.lastInputSig = '';
    endSpectatorDrag();
  } else if (!dead && state.dead) {
    state.dead = false;
    state.ghostAt = 0;
  }
  const remaining = state.dead ? Math.max(0, state.ghostAt - now) : 0;
  const spectating = state.dead && remaining === 0;

  if (spectating !== state.spectator) {
    // Entering/leaving ghost mode: drop held input and start from map centre.
    state.keys.clear();
    state.touch = {};
    state.useRequested = false;
    state.lastInputSig = '';
    endSpectatorDrag();
    if (spectating) resetSpectatorCamera();
  }
  state.spectator = spectating;
  $('screen-game').classList.toggle('spectator', dead);
  $('spectator-banner').hidden = !spectating;
  canvas.classList.toggle('spectating', spectating);

  if (spectating || !me) {
    $('hud-role').textContent = t('spectator');
    $('hud-role').style.background = 'rgba(255,255,255,0.14)';
    $('hud-role').style.color = '#ffffff';
    $('hud-lives').textContent = spectating ? t('spectatorOut') : '';
  } else {
    const meta = roleMeta(me.role);
    $('hud-role').innerHTML = `${roleIcon(me.role, 'hud-role-icon')}<span>${esc(roleName(me.role))}</span>`;
    $('hud-role').style.background = meta.color;
    $('hud-role').style.color = '#10132a';
  }

  for (const [id, role] of [['dot-a', 'fatherA'], ['dot-b', 'fatherB']]) {
    const dot = $(id);
    dot.className = 'dot-sprite';
    dot.innerHTML = `<img src="${esc(roleSprite(role))}" alt="" />`;
  }

  if (!spectating && me) {
    if (state.dead && remaining > 0) {
      $('hud-lives').textContent = `${t('ghostIn')} ${(remaining / 1000).toFixed(1)}s`;
    } else {
      const child = snap.players.find((p) => p.team === 'troublemakers' && p.family === me.family);
      if (me.team === 'troublemakers') {
        $('hud-lives').textContent = `${me.coins}/${snap.goal} ${t('statCoinsShort')} - ${me.lives} ${t('statLives')}`;
      } else if (child) {
        $('hud-lives').textContent = `${roleName(child.role)}: ${child.coins}/${snap.goal} ${t('statCoinsShort')} - ${child.lives} ${t('statLives')}`;
      }
    }
  }

  const mins = Math.floor(snap.remainingMs / 60000);
  const secs = Math.floor((snap.remainingMs % 60000) / 1000);
  $('hud-timer').textContent = `${mins}:${String(secs).padStart(2, '0')}`;

  const ta = snap.players.find((p) => p.role === 'troublemakerA');
  const tb = snap.players.find((p) => p.role === 'troublemakerB');
  $('score-a').textContent = ta ? ta.coins : 0;
  $('score-b').textContent = tb ? tb.coins : 0;
  $('bar-a').style.width = `${Math.min(100, ((ta?.coins || 0) / snap.goal) * 100)}%`;
  $('bar-b').style.width = `${Math.min(100, ((tb?.coins || 0) / snap.goal) * 100)}%`;

  if (spectating) {
    $('sprint-fill').style.width = '0%';
    $('sprint-label').textContent = t('spectatorHintShort');
  } else if (state.dead && remaining > 0) {
    $('sprint-fill').style.width = '0%';
    $('sprint-label').textContent = t('ghostSoon');
  } else if (me) {
    const cooldown = state.config.sprint?.cooldownMs || 6500;
    $('sprint-fill').style.width = `${Math.max(0, 100 - (me.sprintIn / cooldown) * 100)}%`;
    $('sprint-label').textContent = me.sprinting ? t('sprinting') : (me.sprintIn > 0 ? `${t('sprint')} ${(me.sprintIn / 1000).toFixed(1)}s` : t('ready'));
  }

  const freezeEl = $('hud-freeze');
  const canUse = !!me && !state.dead;
  $('btn-freeze').disabled = !canUse || !me.hasFreezeRay || !!me.frozen;
  if (!canUse) {
    freezeEl.hidden = true;
  } else if (me.frozen) {
    freezeEl.hidden = false;
    freezeEl.textContent = `${t('freezeFrozen')} ${(me.frozenIn / 1000).toFixed(1)}s`;
  } else if (me.hasFreezeRay) {
    freezeEl.hidden = false;
    freezeEl.textContent = t('freezeHeld');
  } else {
    freezeEl.hidden = true;
  }

  const boostEl = $('hud-boost');
  if (!canUse || !me.boosted) {
    boostEl.hidden = true;
  } else {
    boostEl.hidden = false;
    boostEl.textContent = `${t('mealBoost')} ${(me.boostIn / 1000).toFixed(1)}s`;
  }

  const slowEl = $('hud-slow');
  if (!canUse || !me.slowed) {
    slowEl.hidden = true;
  } else {
    slowEl.hidden = false;
    slowEl.textContent = `${t('mealSlow')} ${(me.slowIn / 1000).toFixed(1)}s`;
  }
}

function showResult(result) {
  if (!result) return;
  state.lastResult = result;
  showScreen('result');
  const card = document.querySelector('.result-card');
  card.classList.remove('win-parents', 'win-troublemakers');
  card.classList.add(result.winnerTeam === 'parents' ? 'win-parents' : 'win-troublemakers');

  const isParents = result.winnerTeam === 'parents';
  $('result-title').textContent = isParents
    ? t('parentsWin')
    : `${result.winnerName} ${t('kidsWin')}`;
  const reasonKey = {
    'reached the coin goal': 'reasonGoal',
    'both troublemakers were grounded': 'reasonCaught',
    'time ran out before the coin goal': 'reasonTimeout',
  }[result.reason];
  $('result-reason').textContent = reasonKey ? t(reasonKey) : result.reason;

  const seconds = Math.round(result.durationMs / 1000);
  $('result-stats').innerHTML = `
    <div class="stat"><strong>${seconds}s</strong><span>${t('statTime')}</span></div>
    <div class="stat"><strong>${result.stats.catches}</strong><span>${t('statCatches')}</span></div>
    <div class="stat"><strong>${result.stats.coinsCollected}</strong><span>${t('statCoins')}</span></div>
    <div class="stat"><strong>${result.stats.confiscated}</strong><span>${t('statConfiscated')}</span></div>`;

  const role = speakerRoleForResult(result);
  $('result-dialogue').hidden = false;
  $('result-dialogue-sprite').src = roleSprite(role);
  $('result-dialogue-name').textContent = `${t('resultVoice')}: ${roleName(role)} - ` +
    t(isParents ? 'voiceDefeat' : 'voiceVictory');

  const key = `${result.finishedAt}|${result.winnerTeam}|${result.dialogueId || ''}|${role}`;
  if (key !== state.lastDialogueResultKey) {
    state.lastDialogueResultKey = key;
    playDialogue(dialogueUrlForResult(result, role));
  }
}

/* ---------------- Bootstrap ---------------- */

async function bootstrap() {
  applyI18n();
  $('player-name').value = localStorage.getItem('ctt-name') || '';

  try {
    const cfg = await api('GET', '/config');
    state.config = cfg.config;
    state.items = cfg.items || null;
    state.effects = cfg.effects || null;
    state.roles = cfg.roles;
    state.families = cfg.families || [];
  } catch { /* fall back to built-in values */ }
  paintHeroArt();

  $('btn-create').addEventListener('click', createRoom);
  $('btn-join').addEventListener('click', joinRoom);
  $('join-code').addEventListener('keydown', (e) => { if (e.key === 'Enter') joinRoom(); });

  $('btn-dialogue').addEventListener('click', () => {
    if (state.dialogueUrl) playDialogue(state.dialogueUrl);
  });

  $('btn-copy').addEventListener('click', async () => {
    if (!state.code) return;
    try { await navigator.clipboard.writeText(state.code); } catch { /* clipboard blocked */ }
    $('btn-copy').textContent = t('copied');
    setTimeout(() => { $('btn-copy').textContent = t('copy'); }, 1400);
  });

  $('role-grid').addEventListener('click', async (e) => {
    const btn = e.target.closest('.role-btn');
    if (!btn) return;
    try {
      const data = await api('POST', `/rooms/${state.code}/role`, { playerId: state.playerId, role: btn.dataset.role });
      state.lobby = data.lobby;
      renderLobby();
    } catch (err) { $('lobby-error').textContent = err.message; }
  });

  $('family-grid').addEventListener('click', (e) => {
    const btn = e.target.closest('.family-btn');
    if (btn && !btn.disabled) toggleFamily(btn.dataset.family);
  });

  $('btn-start').addEventListener('click', startGame);
  $('btn-leave').addEventListener('click', () => {
    state.source?.close(); state.source = null;
    if (state.pollTimer) { clearInterval(state.pollTimer); state.pollTimer = null; }
    localStorage.removeItem('ctt-code');
    state.code = null; state.lobby = null; state.snapshot = null;
    showScreen('home');
  });
  $('btn-again').addEventListener('click', async () => {
    try {
      await api('POST', `/rooms/${state.code}/restart`, { playerId: state.playerId });
      const data = await api('GET', `/rooms/${state.code}/state`);
      state.map = data.map;
      state.snapshot = data;
      state.lastResult = null;
      enterGame();
    } catch (err) { console.error(err); }
  });
  $('btn-home').addEventListener('click', () => {
    localStorage.removeItem('ctt-code');
    state.code = null; state.lobby = null; state.snapshot = null; state.map = null;
    showScreen('home');
  });

  $('btn-lang').addEventListener('click', () => {
    state.lang = state.lang === 'en' ? 'es' : state.lang === 'es' ? 'ca' : 'en';
    localStorage.setItem('ctt-lang', state.lang);
    applyI18n();
    if (state.lobby) renderLobby();
    if (state.snapshot) updateHUD(state.snapshot);
    if (state.lastResult) showResult(state.lastResult);
  });

  $('btn-contrast').addEventListener('click', (e) => {
    const on = document.body.classList.toggle('hc');
    e.currentTarget.setAttribute('aria-pressed', String(on));
    localStorage.setItem('ctt-contrast', String(on));
  });
  if (localStorage.getItem('ctt-contrast') === 'true') {
    document.body.classList.add('hc');
    $('btn-contrast').setAttribute('aria-pressed', 'true');
  }

  const setFont = (level) => {
    document.body.classList.remove('large', 'xlarge');
    if (level === 2) document.body.classList.add('xlarge');
    else if (level === 1) document.body.classList.add('large');
    localStorage.setItem('ctt-font', String(level));
  };
  let fontLevel = Number(localStorage.getItem('ctt-font') || 0);
  $('btn-font-plus').addEventListener('click', () => { fontLevel = Math.min(2, fontLevel + 1); setFont(fontLevel); });
  $('btn-font-minus').addEventListener('click', () => { fontLevel = Math.max(0, fontLevel - 1); setFont(fontLevel); });
  setFont(fontLevel);

  bindInput();
  bindSpectatorCamera();
  requestAnimationFrame(draw);
  await resumeRoom();
}

bootstrap();
