# Exposició — esquema de presentació

Durada suggerida: 8–10 minuts + 3 minuts de demo i preguntes.
Guions detallats a `README.md` i `docs/AI_PROCESS.md`.

---

### 1. Portada
- **Catch the Troublemaker** / *Catch l'entremaliat*
- Joc multijugador de mapa compartit, fet amb agents d'IA.
- Autors · DAM2 · data.

### 2. La idea (30 s)
- Dues famílies: pares + entremaliat.
- Pares → capturar abans dels 50 coins. Nens → arribar a 50 i escapar.
- **Regla clau:** només els pares del mateix fill poden capturar-lo.
- Repte explícit de l'enunciat: equilibrar això.

### 3. Requisits → solució (1 min)

| Requisit | Solució |
| --- | --- |
| >1 jugador, màquines diferents | Unity P2P a la LAN; navegadors connectats a un servidor Node |
| Sala / master | Lobby P2P per codi (master només per iniciar) o lobby del servidor |
| Mapa aleatori | PRNG amb llavor per sala + BFS |
| Comunicació asíncrona | Unity: malla TCP lockstep; navegador: SSE + POST d'intenció |
| Endpoint del guanyador | Navegador: `GET /api/rooms/:code/result`; Unity: resultat local idèntic a cada peer |
| Estètica / usabilitat / accessibilitat | uGUI + canvas, CA/EN, tàctil, ARIA (web), contrast, formes |
| Documentar el procés IA | `docs/AI_PROCESS.md` |
| Git | Repositori amb *commits* per fases |

### 4. Arquitectura (1 min)
- Dibuixar al quadre dos camins separats:
  - **Unity P2P:** `peers → UDP 3002 (descobriment) → malla TCP (intenció 20 Hz) → P2PEngine local → resultat idèntic`.
  - **Navegador:** `POST /input → Servidor (20 Hz) → Motor → snapshots SSE → Navegador`.
- **Unity P2P:** cada peer calcula monedes, captures i guanyador amb el mateix motor determinista; no hi ha servidor, ni camp d'URL, ni endpoint.
- **Navegador:** el servidor és autoritatiu i el client només dibuixa snapshots.
- Motor pur (`engine.js`) → testejable sense HTTP; `P2PEngine.cs` en reprodueix les regles.
- **Client Unity:** `GameManager` a l'escena coordina `P2PGame`/`P2PTransport`/`P2PEngine`,
  `UIManager`, `BoardRenderer` i `PlayerController`. El món és 2D de veritat: mapa i
  actors són `SpriteRenderer` i la càmera ortogràfica segueix el jugador.

### 5. El joc en acció (demo, 3 min)
1. Obrir `SampleScene` en dues instàncies de Unity i prémer Play (no cal servidor).
2. En una, triar **P2P: MULTI**, crear sala i copiar el codi; a l'altra, unir-s'hi amb el codi.
3. Triar rols: un pare A i un entremaliat A. La resta són bots.
4. Start → explicar HUD: monedes per família, temps, vides, esprint.
5. Moure's amb WASD; demostrar captura *correcta* i captura d'**altra família** (no fa res).
6. Mostrar que el resultat apareix igual als dos peers, sense cap endpoint.
7. Opcional: `node server/index.js` i obrir `http://localhost:3000` per mostrar el client navegador per separat.
- **Punt fort per a la defensa:** Unity funciona sense servidor; el navegador conserva el mode servidor com a client alternatiu.

### 6. Equilibri (1,5 min) — el punt important
- Problema: "només els teus pares poden caçar-te" afavoreix els nens.
- Taula ràpida de 7 contrapessos: velocitat, esprint, vides, pèrdua de monedes,
  confiscació, head start, bots i posicions inicials.
- **Dada observada:** abans l'esprint dels pares era ×1.9 (9.9 caselles/s) i les
  captures eren massa ràpides; després d'ajustar a ×1.55 i afegir 5 s d'immunitat,
  la partida dura més i hi ha marge de remuntada.

### 7. Accessibilitat i usabilitat (45 s)
- Color **+ forma** al navegador (■ pare, ▲ mare, ★ entremaliat); el client Unity fa
  servir **quadres de color** amb marc per al jugador local → no depèn només del color.
- Català/anglès, mida de text, alt contrast, `prefers-reduced-motion`.
- `aria-live` per a esdeveniments; teclat complet i control tàctil.

### 8. Procés amb IA (1,5 min)
- Eina: **OpenCode (Big Pickle)**.
- Prompt inicial = idea + enunciat complet + FAQ.
- **Pregunta prèvia:** quina tecnologia? → l'usuari va triar Web + Node.
- **Segon prompt:** "fes-ho amb el Unity Universal 2D Project" → es va afegir el client Unity
  conservant el servidor Node com a backend (l'enunciat demana endpoint i multi-màquina).
- **Tercer prompt:** "un joc 2D normal de Unity, amb un GameManager" → es va refactoritzar
  el client en managers especialitzats i es va muntar l'escena a la Hierarchy.
- **Quart prompt:** "full peer-to-peer, no host" → es va afegir un mode P2P amb motor
  determinista en C#, descobriment LAN i lockstep; l'endpoint del guanyador queda només
  al mode servidor opcional, tal com va decidir l'usuari.
- **Cinquè prompt:** Solo o multiplayer dins del P2P → botó **P2P: SOLO / P2P: MULTI**;
  Solo = 1 humà + 5 bots sense xarxa; Multi = codi de 5 lletres i START bloquejat fins
  a 2 jugadors reals (els llocs lliures són bots).
- **Sisè prompt:** treure el mètode antic per IP i deixar només P2P a Unity → s'han
  eliminat camp d'URL, FIND LAN, TEST, selector de mode, transport HTTP/SSE i descobriment
  de servidor; el servidor Node queda només per al client navegador.
- No es va copiar la primera resposta: es van investigar SSE, BFS, PRNG i `node --test`.

### 9. Iteracions (1 min) — "què va fallar"
- Rutes API desplaçades → 404 → corregit.
- Bots encallats a parets → BFS.
- Test amb la moneda al lloc equivocat → corregit.
- Esdeveniments duplicats → deduplicació.
- Desconnexions → bot que agafa el relleu.
- Equilibri ajustat després d'una partida real.
- Client Unity: `CttApi` vs `CTTApi`, paràmetre duplicat, enum `Screen` vs `UnityEngine.Screen`
  → 0 errors de compilació amb el Roslyn d'Unity.
- Presència del servidor: sense SSE un client Unity es convertia en bot → `room.seen`,
  recalculat al *tick loop* i a `/input`, amb finestra de gràcia a l'inici.
- Primer client Unity només codi (`CttBootstrap`) → l'usuari va demanar un joc 2D normal
  amb `GameManager` → es va dividir en managers i es va escriure l'escena amb un Editor script.
- P2P permetia començar amb un sol jugador → ara el lobby desactiva START i mostra el
  motiu fins a 2 humans; Solo és un flux separat sense transport.

### 10. Verificació i lliçons (45 s)
- **38/38 tests** (`npm test`): regles + API + presència sense SSE.
- Prova al navegador: sala, rol, start, moneda, captura, sense errors de consola.
- Scripts Unity compilats amb 0 errors i importats per Unity 6; l'escena `SampleScene`
  conté el `GameManager` amb `UI`, `World` i `Input` i referències serialitzades.
- Lliçó: preguntar abans, separar motor de transport, provar l'equilibri, documentar sobre la marxa, fer servir Git.

### Preguntes probables
- *Per què SSE i no WebSocket?* → només cal push unidireccional; HTTP pur i reconnexió automàtica.
- *I si un jugador no connecta?* → els rols lliures els agafen bots.
- *Es pot falsejar la victòria des del client?* → al mode servidor no (el motor del
  servidor decideix); al mode P2P tots els peers calculen el mateix resultat amb el
  mateix motor determinista, sense endpoint.
- *On es desa la partida?* → el navegador escriu `data/matches.jsonl`; el P2P no desa partides.
- *Per què Unity i Node alhora?* → Unity és el client P2P que demanava l'usuari; Node es conserva per al client navegador i el seu endpoint.
- *Cal importar sprites?* → no: monedes, parets, mapa i formes es generen amb `Texture2D` en temps d'execució.
- *Com es reconnecta a Unity?* → en P2P es torna a unir amb el mateix codi de sala; no es desa cap sessió de servidor.
