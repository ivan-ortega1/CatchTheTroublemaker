# Procés de desenvolupament amb agents d'IA

> Document de seguiment de l'activitat. Es va anar escrivint **mentre** es treballava,
> no després, perquè el procés és part de l'avaluació.

---

## 1. Eines utilitzades

| Eina | Model / versió | Per a què s'ha fet servir |
| --- | --- | --- |
| **OpenCode** (agent d'IA) | `Big Pickle` (`opencode/big-pickle`) | Disseny del joc, codi del servidor i del client, tests, documentació i raonament d'equilibri. |
| Node.js | v24.16.0 | Execució del servidor i dels tests (`node --test`). Comprovat amb `node --version`. |
| Eina de navegador de l'entorn | Chromium integrat | Prova real de la interfície: crear sala, triar rol, iniciar partida, comprovar HUD i consola. |
| Git | 2.54.0 | Control de versions, tal com demana la FAQ. |
| Unity 6.6 (6000.6.9f1) + Universal 2D | Editor instal·lat a l'equip | Segona fase: client del joc dins del projecte Unity de la plantilla. |
| Roslyn (`csc.dll`) d'Unity | Compilador del SDK 8 inclòs amb Unity | Verificació ràpida de compilació dels scripts C# sense tancar l'editor obert. |

No s'han fet servir altres models generatius, llibreries de pagament ni serveis externs.
El projecte **no té dependències npm**: la IA va proposar-ho i es va acceptar perquè facilita
que qualsevol company pugui executar-ho sense `npm install`.

---

## 2. La idea i el prompt inicial

L'usuari va enganxar la idea del joc i l'enunciat complet. Les parts que van condicionar
el treball van ser:

> **Idea:** PARENTS han de caçar els TROUBLEMAKERS abans que un arribi a 50 monedes.
> TROUBLEMAKERS: un d'ells ha d'arribar a 50 monedes i evitar ser capturat.
> **NOTA:** només els pares respectius poden caçar el seu fill (<FATHER_A> i <MOTHER_A>
> només poden caçar <TROUBLEMAKER_A>). "THIS MIGHT SOUND TOO EASY FOR THE TROUBLEMAKERS,
> SO FIND A WAY TO BALANCE DIFFICULTY FOR EACH TEAM."

I de l'enunciat (Catalan):

> "El joc ha de permetre més d'un jugador […] haurem de buscar algun protocol de
> comunicació asíncron. Has de tenir alguna mena d'endpoint que gestioni una partida
> i retorni als jugadors el resultat de qui ha guanyat. A més del bon funcionament
> del joc es valorarà l'estètica, usabilitat i accessibilitat."
>
> "El requisit principal […] és que s'ha de desenvolupar a partir d'agents d'IA […]
> És igual d'important que funcioni com la documentació i exposició de com s'ha
> aconseguit el resultat."

### Decisió prèvia: triar la tecnologia

El workspace era una plantilla buida d'**Unity 2D**. Com que l'enunciat demanava
explícitament un *endpoint*, comunicació asíncrona i jugadors en màquines diferents,
l'agent va preguntar quina tecnologia es volia fer servir i va oferir tres opcions.
L'usuari va triar **Web + Node server**. Aquesta pregunta va evitar implementar
el joc a Unity i haver de descartar-lo després.

---

## 3. Prompts i directrius → què va contestar l'agent

Les instruccions no es van donar com un únic "prompt màgic", sinó com a restriccions
acumulades. Aquest esquema recull les més importants:

| Prompt / directriu donada | Resposta / acció de l'agent |
| --- | --- |
| "Vull aquest joc, ha de seguir els requisits i la FAQ" | Va separar els requisits en una llista verificable (multijugador, sala, mapa aleatori, asíncron, endpoint, estètica/accessibilitat, documentació, Git). |
| "Web + Node server" | Arquitectura client-servidor amb servidor autoritatiu; cap decisió de joc al navegador. |
| "Només els pares respectius poden caçar el seu fill" | Regla implementada al servidor amb `child.family !== parent.family → continue`; prova unitària específica. |
| "Fes un sistema per equilibrar la dificultat" | 7 palanques documentades (velocitat, esprint, vides, pèrdua de monedes, confiscació, head start, bots). Veure §6. |
| "Gestiona una partida i retorna qui ha guanyat" | `GET /api/rooms/:code/result`, amb `winnerTeam`, `winnerId`, `reason`, `stats` i `standings`. |
| "Comunicació asíncrona" | SSE (`GET .../events`) per a estat i `POST .../input` per a intenció; *fallback* de polling. |
| "Sala d'espera o rol de master" | Lobby amb 6 rols, intercanvi de rols i start/restart només de l'amfitrió. |
| "Accessibilitat, usabilitat i estètica" | CA/EN, formes a més de colors, `aria-live`, contrast alt, mida de text, `prefers-reduced-motion`, control tàctil. |
| "Fes servir GIT" | `git init`, `.gitignore` i *commits* per fases. |
| "Documenta-ho mentre treballes" | Aquest fitxer, `README.md` i `docs/PRESENTATION.md`. |

---

## 4. Camins que va obrir l'agent (decisions tècniques)

| Decisió | Per què | Alternativa descartada |
| --- | --- | --- |
| **Servidor autoritatiu** | Evita trampes i fa que l'endpoint de resultat sigui fiable. | Sincronització peer-to-peer (complex i inconsistent). |
| **Server-Sent Events** | És HTTP pur, funciona amb `fetch`/`EventSource`, es reconnecta sol i només cal push servidor→client. | WebSocket (cal handshake i gestió de frames; massa per a un MVP). |
| **POST d'intenció, no de posició** | Missatges molt petits i tolerants a pèrdua de paquets. | Enviar coordenades absolutes (client podria falsificar-les). |
| **PRNG amb llavor per sala** | Tots els clients veuen el mateix mapa i una partida es pot reproduir. | `Math.random()` al client (maps diferents per jugador). |
| **BFS per als bots** | Els bots segueixen corredors i no s'enganxen a les parets. | Vector directe cap a l'objectiu (es quedaven encallats). |
| **Rols buits = bots** | Es pot jugar amb 2 persones i la sala no es bloqueja. | Esperar 6 jugadors humans. |
| **`server/engine.js` sense HTTP** | Es pot provar amb `node --test` sense arrencar el servidor. | Lògica dins de les rutes (no testejable). |
| **Tota la configuració a `config.js`** | Permet ajustar l'equilibri en un sol fitxer i explicar-ho a la presentació. | Constants disperses. |

---

## 5. Recerca tecnològica (no s'ha copiat cegament)

| Tecnologia / idea | Què es va investigar | Resultat |
| --- | --- | --- |
| SSE vs WebSocket vs polling | Es va valorar cost d'implementació, reconnexió i compatibilitat. Es va provar `EventSource` al navegador real. | SSE + fallback de polling. WebSocket era innecessari per a dades unidireccionals. |
| Node sense dependències | `node --version` → v24; mòduls `http`, `fs`, `crypto` i `node:test` ja disponibles. | `package.json` sense `dependencies`; `npm install` no cal. |
| Mapa aleatori connectat | Es va comprovar que un mapa amb obstacles podia deixar zones aïllades. | `floodFill` calcula les caselles assolibles i les monedes només s'hi col·loquen. |
| Col·lisió de cercles amb rajoles | Comprovació dels 4 racers del jugador abans de moure's. | Test `movement collision never places a player inside a wall`. |
| BFS de primer pas | Algorisme clàssic implementat des de zero (no llibreria). | `firstStep()` retorna la direcció correcta fins i tot girant cantonades. |
| Accessibilitat | Bases WAI-ARIA: `aria-live`, `aria-pressed`, `:focus-visible`, `prefers-reduced-motion`. | Codis de forma (■ ▲ ★) a més del color; textos CA/EN; toasts llegibles per lector de pantalla. |
| Git | FAQ ho demanava expressament per poder fer *rollback*. | Repositori inicialitzat i `.gitignore` per excloure `Library/`, `Temp/`, `node_modules/`. |

---

## 6. Equilibri: el problema i la solució

El nucli del repte era la regla "només els teus pares poden caçar-te". Això afavoreix
molt els nens. L'agent va proposar compensacions i es van ajustar després de provar-les:

| Palanca |valor| Efecte |
| --- | --- | --- |
| Velocitat base | nens 6.3 / pares 5.0 | Un nen pot escapar en línia recta. |
| Esprint | nens ×1.6 / pares ×1.55, 1.4 s, 7 s de recàrrega | Els pares poden tancar distància, però no és una captura automàtica. |
| Vides | 3 per nen | Un error no elimina el jugador. |
| Captura | perd totes les monedes, 3 s fora de joc, 1.5 s d'immunitat | Capturar té un cost real. |
| Confiscació dels pares | 1 moneda cada 900 ms | Els pares poden frenar, no buidar el mapa. |
| Head start | 5 s d'immunitat a l'inici | Els nens poden agafar un avantatge inicial. |
| Posició inicial | cada nen lluny dels seus pares (al costat de l'altra família, que no pot caçar-lo) | EvitaSpawn-camping a l'inici. |

A més, el límit de 6 minuts evita partits interminables i dona la victòria
als pares si cap nen arriba a la meta.

---

## 7. Iteracions i reformulacions (el que no va funcionar a la primera)

| # | Problema trobat | Causa | Reformulació |
| --- | --- | --- | --- |
| 1 | El workspace era Unity però l'enunciat demanava endpoint i multi-màquina. | Plantilla del curs, no decisió del joc. | Es va preguntar a l'usuari i es va pivotar a web + Node; Unity es va deixar intacte. |
| 2 | Les rutes `/api/rooms/:code/join` retornaven 404. | `parts[1]` és `rooms`, no el codi; desplaçament d'un segment. | Desestructuració correcta `[root, resource, code, action]`. |
| 3 | Prova "el nen recull una moneda" fallava. | La moneda s'havia col·locat a la posició del pare, que la confiscava primer. | Canviar la prova per posar la moneda a la posició real del nen. |
| 4 | Els bots es quedaven encallats contra les parets. | Moviment vectorial directe. | Implementar BFS (`firstStep`) i `fleeTarget` per fugir. |
| 5 | Apareixien esdeveniments duplicats en reconnectar. | `hello` i la següent trama SSE incloïen els mateixos events. | Deduplicació al client amb clau `tipus:temps:id`. |
| 6 | Captures massa ràpides: pare esprintava a 9.9 caselles/s. | Multiplicador d'esprint dels pares massa alt (×1.9). | Baixat a ×1.55, durada 1.4 s, afegit head start de 5 s i cooldown de confiscació. |
| 7 | Un jugador que tancava la pestanya es quedava quiet al mapa. | Cap gestió de desconnexió. | `setDisconnected` converteix el lloc en bot; en reconnectar recupera el control. |
| 8 | Guard d'estat de connexió massa complicat i erroni. | Condició `p.isBot !== false && p.id.startsWith('bot-')`. | Simplificat a `if (!p || p.id.startsWith('bot-')) return;`. |
| 9 | El `fetch` del client podia fallar si el servidor es reiniciava. | SSE no sempre es reconnecta immediatament. | `onerror` tanca l'SSE i arrenca polling de 250 ms com a *fallback*. |
| 10 | L'amfitrió podia començar sense triar rol i el HUD mostrava "—". | `start` filtrava els jugadors sense rol i els 6 llocs acabaven sent bots. | Assignació automàtica d'un rol lliure a l'inici i etiqueta *Spectator* com a fallback. |
| 11 | L'usuari va demanar **fer-ho amb el projecte Unity Universal 2D**, no només web. | Primera entrega pensada com a client web. | Es va mantenir el servidor Node (endpoint i asíncron) i es va afegir un client Unity complet a `Assets/CatchTheTroublemaker/`. |
| 12 | Unity no podia obrir el projecte en mode batch perquè l'editor ja estava obert amb el mateix projecte. | Bloqueig d'instància d'Unity. | Es va copiar el projecte a una carpeta temporal per compilar-lo sense tocar l'editor de l'usuari; a més es va verificar amb el `csc` d'Unity. |
| 13 | Errors de compilació C# en la primera passada. | `CttApi` vs `CTTApi`, paràmetre `size` duplicat, `Screen` (enum) enfront de `UnityEngine.Screen`, mètode estàtic que feia servir un camp d'instància. | Corregits i recompilats fins a 0 errors. |
| 14 | El primer *patch* de presència (`room.seen`) no funcionava: tots els jugadors es convertien en bots en iniciar. | `syncPresence()` només es cridava a `start`/`restart`, abans que arribés cap input; després ja no es tornava a cridar. | Cridar-ho al *tick loop* (20 Hz) i a `/input`, i donar una finestra de gràcia inicial a cada jugador. Prova de regressió afegida → 15/15 tests. |
| 15 | L'usuari va demanar **"un joc 2D normal de Unity, amb un GameManager"**, no un *bootstrap* de codi. | El primer client Unity creava càmera, UI i escena en temps d'execució (`RuntimeInitializeOnLoadMethod`), sense res a la Hierarchy. | Es va dividir `CTTGame` en `GameManager` + `NetworkManager`, `UIManager`, `BoardRenderer` i `PlayerController`; es va afegir un Editor script que escriu l'escena amb el `GameManager` i els seus fills; i es va passar el mapa i els jugadors a `SpriteRenderer` en espai de món amb càmera ortogràfica que segueix el jugador local. |
| 16 | Amb dos dispositius, el comptador de jugadors del lobby es quedava a 1 si el client navegador perdia l'SSE. | `onPacket('state')` actualitzava el *snapshot* però ignorava `data.lobby`, que `/state` sí que inclou mentre la partida no ha començat. | Sincronitzar `state.lobby` i tornar a cridar `renderLobby()` també al camí de *polling*, perquè el recompte no depengui només de l'esdeveniment SSE `lobby`. |
| 17 | En P2P MULTI, dos equips de la mateixa LAN es descobrien però el comptador es quedava a 1. | `P2PTransport` obria el TCP mesh a partir dels beacons UDP, però cap dels dos extrems enviava el primer `hello`: `SayHello()` es feia amb la llista de peers buida i `OnPeerJoined()` només s'activa en rebre un `hello`. A més, `runInBackground: 0` podia aturar el `Pump()` del creador en perdre el focus. | Enviar un `hello` immediatament en establir cada socket (entrada i sortida) i activar `runInBackground` a `ProjectSettings`. Així ambdós costats registren l'altre sense esperar cap acció manual. |
| 18 | L'usuari va detectar que el recompte només pujava en triar rol, que es podia començar sense rols, que no es detectaven sortides i que un client tardà veia 1 jugador. | Faltava propagar l'identificador del creador, el lobby mostrava rols assignats automàticament (amagant qui no havia triat) i només hi havia un `bye` explícit. | `P2PMessage.host` + `P2PTransport.HostId` propaguen el *master*; START exigeix mínim 2 humans, tots els rols triats i ser el creador; `ping` cada 2 s amb timeout de 6 s detecta desconnexions; el lobby mostra només els rols triats de debò i promou el peer més petit si marxa el master. |
| 19 | El recompte del master seguia sense pujar en unir-se un client, i es va demanar una llista visible de noms d'usuari. | S'havia afegit el mètode `SendHello()` però **no es cridava** des de `ReadLoop()`: el socket TCP existia, però ningú enviava la identitat fins que un canvi de rol emetia un altre missatge. | Cridar `SendHello(peer)` just després de crear l'escriptor al socket; afegir `people` al rosters (`id|nom|rol;...`) per sincronitzar noms; i pintar al lobby la llista de jugadors amb `(YOU)` i `[HOST]`, que creix i s'elimina amb els esdeveniments `PeerJoined`/`PeerLeft`. |
| 20 | L'usuari va afegir `Assets/Audio/Music` i va demanar la música de menú/lobby i de partida. | `GameManager` només tenia un `AudioSource` de partida i la reproduïa en prémer START (abans de validar l'inici), sense tema de menú. | Dues fonts (`MenuMusic`, `MatchMusic`) amb els clips nous, controlades per `SetPhase()`: tema de menú a Home/Lobby, tema de partida només a Playing, i silenci a Result. L'editor script també les cableja automàticament. |
| 21 | L'usuari va afegir tres SFX i els volia en hover/click de qualsevol botó i en recollida de moneda. | El client Unity no tenia cap gestor d'SFX ni llegia els esdeveniments `coin` dels snapshots. | `CttSfx` (creat per `GameManager`) reprodueix els clips amb `PlayOneShot`; `CttUi.Button` afegeix `EventTrigger.PointerEnter` i un listener a `onClick`; `CTTState.events` s'ha afegit al DTO i `GameManager.OnStateReceived` reprodueix el so només per a `type == "coin"`. El mode P2P converteix `DrainEvents()` al mateix DTO. |
| 22 | L'usuari va avisar que els fitxers d'hover i press estaven intercanviats de nom. | El codi apuntava `hoverClip` a `SFX_ButtonHover.wav`, però aquell fitxer conté el so de clic. | S'han intercanviat les referències a `CTTSceneSetup.cs` i `SampleScene.unity`: `hoverClip` → `SFX_ButtonPress.wav` i `pressClip` → `SFX_ButtonHover.wav`, mantenint els noms semàntics dels camps. |
| 23 | L'usuari va demanar sentir només les monedes que recull ell, tant en Solo com en Multi P2P. | `OnStateReceived` reproduïa `PlayCoin()` per a qualsevol esdeveniment `coin` del snapshot, inclosos els dels bots i els altres jugadors. | Nou filtre `IsMyCoinEvent(evt)` que compara `evt.id` amb `PlayerId` (`local-solo` a Solo, `transport.PeerId` a Multi i l'id del servidor a Online). Així el so sona només per a la recollida pròpia. |
| 24 | L'usuari va demanar substituir els quadrats dels personatges pels sprites de les famílies triades. | La fase anterior mostrava les imatges reals només a les targetes del selector; el menú, el lobby, el HUD i el món encara pintaven quadrats de color. | `CTTCharacterCatalog.SpriteForRole()` resol `fatherA`/`motherA`/`troublemakerA` des de `families[0]` i els de B des de `families[1]`, amb valors per defecte abans d'haver triat. `UIManager`, `BoardRenderer` i el client navegador comparteixen aquesta correspondència; el quadrat de color només queda com a *fallback*. |

### Què va funcionar a la primera

- La generació determinista del mapa i les proves de col·lisió.
- La regla de captura per família (amb la seva prova unitària).
- El càlcul del guanyador i l'endpoint `/result`.
- El renderitzat del mapa a canvas i el HUD en temps real.

### Què va caldrar reformular

- El **rutatge HTTP** (error de segment).
- El **moviment dels bots** (de vector directe a BFS).
- L'**equilibri** després d'observar una partida real.
- La **gestió de desconnexions** i la deduplicació d'esdeveniments.

---

## 8. Verificació real

- `npm test` → **14/14 proves correctes** (10 de motor + 4 d'API HTTP).
- Prova al navegador:
  1. Sala `FQJFD` creada amb el nom "Marta".
  2. Rol `Troublemaker A` seleccionat; 6 rols i 1 jugador al lobby; botó Start actiu per a l'amfitrió.
  3. Partida iniciada: HUD `0/50 monedes · 3 vides`, temporitzador `5:59`, canvas dibuixant.
  4. Després d'uns segons: `scoreA = 1`, `lives = 2` i 2 *toasts* → una moneda recollida i una captura
     vàlida, sense errors a la consola.
- Prova de l'endpoint final amb `GAME_DURATION_MS=2000`: la partida va acabar per temps
  i `GET /api/rooms/<cod>/result` va retornar `winnerTeam: "parents"`, `reason`,
  `stats` (7 monedes, 2 confiscades) i `standings` dels 6 jugadors. La pantalla de
  resultat es va mostrar correctament.
- Els resultats guardats s'escriuen a `data/matches.jsonl` (append-only), per si es volen
  recuperar partides.

---

## 9. Lliçons apreses (esquema)

- **Preguntar abans de construir.** Una pregunta sobre l'stack va estalviar refactoritzar un projecte Unity sencer.
- **Separar motor de transport.** Poder provar les regles amb `node --test` va descobrir errors abans del navegador.
- **Provar el que es documenta.** L'equilibri no és una opinió: es va observar una partida i es van ajustar els números.
- **L'agent proposa, l'humà valida.** Es va decidir no copiar la primera suggerència (WebSocket / moviment directe) i investigar alternatives.
- **Documentar en el moment.** Aquest fitxer serveix de guió per a la presentació i evita haver de reconstruir el procés després.
- **Git des del principi.** Amb canvis d'equilibri i de rutes, tenir *commits* permet comparar i tornar enrere.

---

## 10. Sobre l'exportació de la conversa

L'ordre complerta està dins de la sessió d'OpenCode. Les parts rellevants
(prompt inicial, pregunta d'stack, decisions, iteracions) s'han reproduït de forma
esquemàtica en aquest document. Per a la presentació es pot exportar/copiar la
sessió des de la pròpia interfície d'OpenCode i destacar les seccions 3, 4 i 7.

---

## 11. Segona fase: el client Unity Universal 2D

Després de la primera entrega, l'usuari va dir:

> "Thanks, but now do it with the Unity Universal 2D Project that I created in the same folder I'm sharing"

**Directriu interpretada:** el joc ha de ser el projecte Unity de la plantilla, no un
lloc web independent. No cal llençar el treball fet: l'enunciat continua exigint un
*endpoint* i comunicació asíncrona entre màquines, així que el servidor Node es manté
com a **backend autoritatiu** i Unity es converteix en un client més.

### Prompt / restriccions → resposta de l'agent

| Directriu | Resposta de l'agent |
| --- | --- |
| "Fes-ho amb el Unity Universal 2D Project" | Es va inspeccionar `ProjectVersion.txt` (6000.6.9f1), `manifest.json` (Input System 1.20.1, uGUI 2.6.0, URP 17.6.0) i `ProjectSettings.asset` (`activeInputHandler: 1`, és a dir, **només Input System**). |
| "El projecte que he creat jo" | No es va sobreescriure res de la plantilla: es va crear `Assets/CatchTheTroublemaker/` amb 9 scripts C# i el seu README. |
| "Ha de ser jugable" | Primer es va fer amb `CttBootstrap` (tot en temps d'execució); després, a petició de l'usuari, es va refactoritzar a un `GameManager` **a l'escena** amb managers fills. Veure §12. |
| "Sense dependències noves" | Tota l'art és procedural (`Texture2D.SetPixels32`): monedes, parets, mapa i formes ■ ▲ ★. No cal importar sprites. |
| "Comunicació asíncrona també a Unity" | `DownloadHandlerScript` propi que llegeix l'SSE del servidor i encua els esdeveniments per al *main thread*; sondeig `/state` com a *fallback*. |
| "Que es pugui jugar entre màquines" | Camp *Server URL* a la pantalla inicial; es desa a `PlayerPrefs`. Un jugador Unity pot jugar contra un de navegador. |

### Decisions tècniques de la fase Unity

| Decisió | Per què | Alternativa descartada |
| --- | --- | --- |
| UI construïda per codi (uGUI) | Zero *drag & drop* a l'inspector; qualsevol escena serveix. | Prefabs i canvas muntats a mà (fràgil i lent de documentar). |
| Input System (no `UnityEngine.Input`) | El projecte té `activeInputHandler: 1`; la API antiga dóna errors. | Activar *Both* i fer servir la API clàssica. |
| `RuntimeInitializeOnLoadMethod` (fase inicial) | L'editor no cal que reimporti escenes noves. | Afegir manualment un GameObject a `SampleScene` — **aquesta és la decisió que es va corregir a la §12** perquè l'usuari volia un joc Unity convencional. |
| SSE amb `DownloadHandlerScript` | `EventSource` no existeix a Unity; cal llegir el flux `text/event-stream` a trossos. | Fer només *polling* (funciona, però menys "asíncron" i menys immediat). |
| `PlayerPrefs` per a codi i `playerId` | Reconnectar després de recarregar l'escena és trivial. | Demanar sempre el codi a mà. |
| DTOs separats (`CTTData.cs`) | `JsonUtility` no pot deserialitzar arrays al nivell arrel; es va adaptar l'estructura a objectes. | `SimpleJSON` / Newtonsoft (dependència extra). |

### Verificació d'aquesta fase

- Compilació dels 9 scripts amb el compilador Roslyn inclòs en Unity 6, referenciant
  `UnityEngine.*`, `UnityEngine.UI.dll` i `Unity.InputSystem.dll` → **0 errors**.
- Importació real en una còpia temporal del projecte amb Unity en *batch mode*: es
  van generar els 9 fitxers `.meta`, confirmant que l'editor reconeix els scripts.
- El backend passa amb **15/15 tests** (`npm test`), inclòs un test de regressió que
  simula un client Unity que només fa *polling* i envia input sense obrir l'SSE.
- Prova end-to-end real contra el servidor: sala, dos humans, rols, start, 3 s d'input
  sense SSE → tots dos segueixen `isBot: false`, `connected: true`, i `/result` respon.
- L'editor original de l'usuari es va deixar obert i sense modificacions d'escena.

### Canvi al servidor derivat d'Unity

`syncPresence()` abans només considerava "connectat" qui tenia un flux SSE obert.
Això feia que un client Unity que encara no hagués connectat l'SSE es convertís en bot
a l'iniciar la partida. Es va afegir `room.seen` (marca de temps actualitzada per
`/input` i per l'obertura del flux), amb una finestra de 10 segons.

**Primera iteració (insuficient):** només es cridava `syncPresence()` a `start`/`restart`,
és a dir, abans que el client hagués pogut enviar cap input. Una prova end-to-end va
demostrar que els dos humans es convertien en bots a `tick 0` i no es recuperaven mai.

**Correcció:** cridar `syncPresence()` al *tick loop* (20 Hz) i just després de cada
`/input`, més una finestra de gràcia que marca `room.seen` per a tots els humans a
l'inici (i al reinici). Amb això, un client que només sondeja `/state` es manté humà
mentre enviï intencions, i torna a ser bot automàticament si deixa de fer-ho durant
10 s. És un canvi de robustesa que també beneficia el client web.

---

## 12. Tercera fase: joc Unity 2D convencional amb `GameManager`

L'usuari va revisar la segona entrega i va dir:

> "Try again, make it following a normal 2D unity game, with a Game manager".

**Directriu interpretada:** el client havia de semblar un projecte Unity de veritat:
un `GameManager` a la Hierarchy, objectes al món 2D i una càmera que segueix el
jugador — no una interfície muntada per codi en un objecte buit. Quan se li va
preguntar l'abast, va triar **"GameManager + world 2D (Recommended)"**.

### Prompt / restriccions → resposta de l'agent

| Directriu | Resposta de l'agent |
| --- | --- |
| "Un joc 2D normal amb Game manager" | Es va crear `GameManager.cs` (MonoBehaviour, singleton) amb la màquina d'estats `Home → Lobby → Playing → Result` i referències públiques als altres managers. |
| "No només codi en temps d'execució" | Es va eliminar `CTTBootstrap.cs` i es va afegir `Editor/CTTSceneSetup.cs`, que escriu l'escena `SampleScene.unity` amb `GameManager` → `Network / UI / World / Input`, `Main Camera` ortogràfica i `EventSystem` amb `InputSystemUIInputModule`. |
| "Món 2D" | `BoardRenderer.cs` dibuixa el mapa com **una sola sprite** generada amb `Texture2D.SetPixels32` (16 px per casella) i monedes/jugadors com a `SpriteRenderer` separats. La càmera segueix el jugador local amb *smoothing* i retalla els límits del mapa. |
| "Que segueixi sent autoritatiu" | `PlayerController.cs` només llegeix `WASD` / teclat Input System i el *D-pad* tàctil; `GameManager.Update()` envia `{dx, dy, sprint}` cada 100 ms. Cap posició es decideix al client. |
| "No trencar el que ja funcionava" | El servidor Node, el web client, els DTO i el transport SSE/polling es van conservar. El canvi és només al client Unity i a l'escena. |

### Decisions tècniques d'aquesta refactorització

| Decisió | Per què | Alternativa descartada |
| --- | --- | --- |
| Un `GameManager` coordinator + managers especialitzats | `CTTGame.cs` tenia ~600 línies barrejant xarxa, UI i render; ara cada fitxer té una sola responsabilitat i es pot provar per separat. | Un únic `GameManager` enorme (el problema original). |
| Esdeveniments C# (`Action<...>`) de `NetworkManager` → `GameManager` | Desacopla el transport de la lògica de pantalla; `UIManager` no sap res de HTTP. | Crides directes a UI des de les callbacks HTTP. |
| Editor script + escena desada | L'usuari veu els objectes a la Hierarchy i pot ajustar valors a l'Inspector (`cameraSize`, `pollInterval`, `SendInterval`). | Tornar a crear-ho tot a `Awake()`. |
| Còpia temporal del projecte per executar l'editor en *batch* | L'editor de l'usuari estava obert amb el mateix projecte i Unity bloqueja una segona instància. | Tancar l'editor de l'usuari (no acceptable). |
| `SpriteRenderer` en espai de món | És el que s'espera d'un joc 2D: càmera, profunditat (sorting orders) i objectes que es poden inspeccionar. | Dibuixar el mapa en un `RawImage` de canvas (fase anterior). |
| **Quadres de color** per a tots els personatges | L'usuari va demanar explicitament "the characters just being colored icon squares". S'han eliminat les formes ■ ▲ ★ i les etiquetes 3D del client Unity: ara el mateix quadrat pla apareix al menú (llegenda de 6), al lobby (una fitxa per rol) i al HUD (tira de 6). El jugador local es distingeix amb un marc blanc. | Formes diferents per rol al client Unity (es conserven al client web). |
| **Tots els panels fills del Canvas** | Bug detectat en provar l'escena: només es veien els botons CA/EN perquè `Card()` i `HudPanel` es creaven amb `parent = null` (arrel de l'escena). uGUI no renderitza `Graphic` que no estigui dins d'un `Canvas`. Ara tots els panels reben `canvas.transform` i els botons globals s'afegeixen al final per quedar per sobre. | Continuar afegint `Graphic` a l'arrel i esperar que el `ScreenSpaceOverlay` els trobi. |
| **Sense fons opac global al Canvas** | Segon bug del mateix prova: un `Image` opac a pantalla completa creat a `Build()` tapava tot el món 2D durant la partida (l'overlay es dibuixa per sobre de l'escena). Cada panell de menú/lobby/resultat ja té el seu propi fons; s'ha eliminat el global i el HUD és transparent. | Fer transparent el fons només en jugar (fràgil: qualsevol estat nou el tornava a posar opac). |
| **Monedes = cercles grocs** | L'usuari va demanar "display the coins as yellow circles". `CTTDraw.Coin()` ara és un disc groc brillant amb vora més fosca i un reflex; les monedes s'han fet una mica més grans. | El disc amb vora marró de la versió anterior. |
| **Diagnòstic de connexió** | L'usuari va veure "cannot connect to destination host" en canviar a dades mòbils. El problema no és codi sinó adreçament: `localhost` és el dispositiu client. S'ha afegit un botó **TEST** (`GET /api/health`), un missatge accionable al `CTTApi`, i el servidor ara imprimeix les IP LAN en arrencar. | Deixar l'error brut d'`UnityWebRequest` i esperar que l'usuari endevini què és `localhost`. |
| **Joc entre xarxes** | Per jugar des d'una altra màquina cal la IP LAN de l'amfitrió; per a dades mòbils cal una URL pública (túnel Cloudflare/ngrok o hostatge al núvol). S'ha creat `docs/NETWORKING.md` i el servidor detecta l'IP primària amb un socket UDP (sense enviar dades) per imprimir un únic `SHARE THIS`. | Imprimir totes les IP, incloses les virtuals/APIPA, i que l'usuari triï la incorrecta. |
| **Descobriment LAN automàtic** | L'usuari no aconseguia escriure la IP a la segona màquina (PlayerPrefs conservava `localhost`/port 4000). S'ha afegit un servidor UDP a la porta 3001 que respon a `CTT_DISCOVER` amb la URL HTTP, i un client Unity que ho detecta en arrencar si `localhost` falla, més el botó **FIND LAN**. Així qualsevol màquina de la mateixa xarxa troba l'amfitrió sense configuració. | Dependre que l'usuari copiï manualment una IP (fràgil: ports antics, `localhost`, errors de tecleig). |
| **Colors de personatge idèntics al menú** | S'han eliminat els tintats de *grace* i *sprint* als `SpriteRenderer` perquè l'usuari va demanar "the same colors like when selecting in the menu". El jugador local es distingeix només amb el marc blanc. Totes les icones UI (menú, lobby, HUD) fan servir la mateixa paleta i el mateix estat de contrast. | Barrejar colors amb blanc/groc segons l'estat del jugador. |
| **Mode P2P sense amfitrió** | L'usuari va demanar "full peer-to-peer, no host" i va acceptar eliminar l'endpoint del guanyador. S'ha portat `server/engine.js` a C# (`P2PEngine.cs`), s'ha afegit descobriment UDP + malla TCP (`P2PTransport.cs`) i lockstep a 20 Hz (`P2PGame.cs`). La llavor és XOR de les llavors de tots els peers i les decisions empatades es resolen per id més baix: cap amfitrió permanent. El guanyador es calcula localment a cada màquina. | Dependre d'un Node sempre viu; o fer que un client "amfitrió" decidís la simulació (encara seria un servidor). |
| **Paritat motor JS/C#** | Per evitar que el port canviés l'equilibri, s'ha executat el motor C# amb un *stub* de UnityEngine i s'ha comparat amb `server/engine.js` durant 400 ticks: mateix mapa, monedes, vides i posicions, tant amb 6 humans com amb 2 humans + 4 bots. | Suposar que el port era correcte sense comparar-lo. |
| **P2P Solo / Multi** | L'usuari va demanar triar entre jugar sol (triar personatge i 5 bots) o amb almenys 2 jugadors reals que s'uneixen amb el codi. S'ha afegit el botó **P2P: SOLO / P2P: MULTI** a la Home, una sessió local sense transport per a Solo i un mínim de 2 humans comprovat tant al lobby (START desactivat amb missatge) com a `P2PGame.StartMatch()`. Un sol jugador pot prémer START: els altres responen amb la seva llavor. | Començar una partida "multijugador" amb una sola persona, o obligar tothom a prémer START. |

### Resultat i verificació

- `GameManager`, `NetworkManager`, `UIManager`, `BoardRenderer`, `PlayerController` i
  `Editor/CTTSceneSetup.cs` compilen amb **0 errors** amb el Roslyn d'Unity 6 i amb la
  compilació real de l'editor (es va regenerar `Assembly-CSharp.dll`).
- L'scene setup en *batch mode* va escriure `SampleScene.unity` (1496 línies) amb
  totes les referències serialitzades (`network`, `ui`, `board`, `playerInput`) i sense
  errors de compilació al log. Aquesta escena es va copiar al projecte original.
- `npm test` → **15/15** (cap canvi al servidor en aquesta fase).
- Iteració final de UI: els panels de fase es paren a `canvas.transform`; sense això
  només els botons CA/EN (fills del Canvas) eren visibles a Play. Compilació de nou
  amb 0 errors després del canvi.
- Iteració de món: s'ha tret el fons opac global del Canvas (tapava mapa, monedes i
  jugadors), `ApplyState` actualitza actors també amb snapshots sense `map`, i s'usa
  un material `Sprite-Unlit` compatible amb URP. Monedes = cercles grocs; jugadors =
  quadrats amb el color exacte de la selecció de rol.
- Iteració de xarxa: compilació 0 errors i `npm test` 15/15; arrencada del servidor
  al port 3999 verifica que ara mostra les IP LAN disponibles.
- Iteració P2P: compilació 0 errors de tots els scripts (inclosos `P2PEngine`,
  `P2PTransport`, `P2PGame`); prova de paritat JS↔C# de 400 ticks amb 6 humans i amb
  2 humans + 4 bots → resultats idèntics. `docs/P2P.md` descriu el protocol i els límits.
- Prova end-to-end sense SSE repetida: dos humans amb `/input` i `/state`, sense obrir
  el flux d'esdeveniments, continuen `isBot: false` i `connected: true` després de 3 s;
  `GET /api/rooms/<cod>/result` respon correctament.
- Iteració del comptador del lobby: `npm test` → **15/15** després de sincronitzar el lobby també al *polling* del client navegador.
- Iteració Solo/Multi: compilació de tots els scripts (`Assets/Scripts` + `Assets/Editor`)
  amb el Roslyn d'Unity 6 → **0 errors** (només avisos preexistents de
  `FindFirstObjectByType`); `npm test` → **15/15**. `docs/P2P.md`, `README.md` i el
  README del client descriuen els dos fluxos i el mínim de 2 jugadors reals.
- La documentació del client (`Assets/CatchTheTroublemaker/README.md`) s'ha reescrit
  per explicar la nova estructura i la comanda **Tools > Catch the Troublemaker >
  Setup Scene** per si cal refer l'escena.

---

## 13. Quarta fase: selector de dues famílies amb els sprites importats

L'usuari va afegir `Assets/Sprites/Characters/Troublemakers/` amb quatre carpetes
(`ClassicCaillou`, `EmilyAnderson`, `JonathanJohnson`, `LittleBill`), cadascuna amb
`Troublemaker.png`, `Father.png` i `Mother.png`, i va demanar:

> "Only 2 different families per match; the master/host picks both on a family select
> screen showing the family name and all 3 sprites together; no repeated family."

Abans de codificar es van aclarir tres decisions amb l'usuari:

| Pregunta | Resposta triada |
| --- | --- |
| On ha d'estar el selector? | En **tots els modes** (servidor, P2P Multi i P2P Solo) i en **Unity + navegador**. |
| On es mostren els sprites? | Inicialment només al **selector i al lobby**; al món i al HUD es conservaven els quadrats de color. **Decisió substituïda després** per la petició següent: ara les icones de personatge de totes les pantalles i del món fan servir els sprites de les famílies triades (veure §14). |
| Com es deselecciona? | Clicar una targeta triada la treu; una tercera no pot substituir-ne cap fins que se n'elimini una. |

### Implementació

| Peça | Què fa |
| --- | --- |
| `CTTCharacterCatalog.cs` + `CTTCharacterCatalogBuilder.cs` | `ScriptableObject` amb l'id, el nom i els tres sprites per família; l'eina d'editor escaneja les carpetes (`Tools > Catch the Troublemaker > Rebuild Character Catalog`) i escriu `Assets/Resources/CTTCharacterCatalog.asset` perquè *builds* i *plays* no necessitin `AssetDatabase`. |
| `CTTData.cs`, `NetworkManager.cs`, `server/index.js` | `CTTLobby.families` viatja a `lobbyInfo`; nou endpoint host-only `POST /api/rooms/:code/families` amb validació (màxim 2, ids coneguts, sense duplicats); `/start` torna 409 si no hi ha exactament dues famílies. `/api/config` exposa les targetes amb URLs `/characters/...` i el servidor serveix els PNG des de `Assets/`. |
| `UIManager.cs`, `CTTConfig.cs`, `CTTUI.cs` | Quatre targetes al lobby amb nom i tres sprites, insígnia **A**/**B**, targetes de convidat desactivades i `START` desactivat fins a tenir dues famílies. Texts CA/EN nous. El món i el HUD no canvien. |
| `P2PTransport.cs`, `P2PGame.cs`, `GameManager.cs` | `P2PMessage.families` (`A~B`) s'envia amb `hello`/`roster`; només el master pot canviar-les, i els *joiners* tardans reben la selecció al roster. Solo també comença amb dues famílies per defecte. El toggle `NextFamilies()` implementa "clic per treure, tercera bloquejada". |
| `public/` | Selector equivalent al navegador amb imatges, insígnies i POST `/families`; fallback si `/api/config` no respon.

**Decisió clau:** els ids de família són **metadades de presentació**. El motor manté
els slots interns `A`/`B`, els colors de rol i la regla "només els pares de la seva
família poden agafar el nen". Així la paritat JS↔C# del motor no es toca i el canvi
no pot alterar l'equilibri.

**Incidència de l'editor:** es va intentar generar l'asset amb `-executeMethod` en
*batch mode*, però l'editor de l'usuari ja tenia el projecte obert i Unity va refusar
una segona instància (`return code 1`). Igual que en fases anteriors, no es va tancar
l'editor: es va escriure el YAML de l'asset directament amb els GUID i `internalID`
extrets dels `.meta` (els PNG estan tallats com a *sprite sheet*, això cal per obtenir
el sub-asset `Sprite`), i es va deixar l'eina d'editor per regenerar-lo quan calgui.

**Correcció de les targetes en blanc:** l'asset serialitzat pot no estar importat
quan l'editor encara no ha refet l'AssetDatabase, i llavors `Resources.Load` retorna
null i les targetes no pinten cap imatge. Perquè sempre surtin els sprites reals de
`Sprites/Characters/Troublemakers/<família>/`, es van copiar els 12 PNG (idèntics byte
a byte) a `Assets/Resources/CTTCharacters/<família>/` amb GUID nous, i
`CTTCharacterCatalog.SpriteFor()` els carrega per ruta amb `Resources.LoadAll<Sprite>`
(els PNG estan importats com a *sprite sheet*, per això cal `LoadAll`). La UI prefereix
aquest sprite i només cau al camp de l'asset si la còpia no existeix. L'eina d'editor
torna a copiar qualsevol fitxer que falti, sense sobreescriure els existents.

**Noms finals de les famílies:** l'usuari va triar els noms visiblement més clars
`The Andersons`, `The Other Andersons`, `The Johnsons` i `The Bills`. Per evitar que
les targetes mostrin noms diferents segons quina font es consulti, la correspondència
està centralitzada a `CTTCharacterCatalog.DisplayNameFor()`, `server/index.js` i
`public/app.js`; l'eina d'editor i el catàleg serialitzat fan servir la mateixa taula.
Els ids de carpeta (`ClassicCaillou`, `EmilyAnderson`, `JonathanJohnson`, `LittleBill`)
no es toquen perquè són les claus del protocol i de la validació.

### Verificació

- Roslyn d'Unity 6: **0 errors** (`Assets/Scripts` + `Assets/Editor`, només avisos
  preexistents de `FindFirstObjectByType`).
- `npm test`: **16/16**; el nou test comprova `/api/config`, el servei dels PNG,
  el rebuig 403 a no-amfitrió, el rebuig 400 a duplicats, el bloqueig de `/start`
  sense dues famílies i l'acceptació final.
- `git status` revisat abans de desar; els `.csproj` generats per Unity es deixen sense
  *commit*, com en les iteracions anteriors.

---

## 14. Cinquena fase: icones de personatge amb les famílies triades

L'usuari va demanar:

> "Can you change the square icons for the characters to sprites of the selected
> families (father, mother and troublemaker of Family A / Family B)?"

Això **substitueix** la decisió de la fase anterior que reservava les imatges reals
només per al selector i el lobby. Els rols interns, els colors i la regla de captura
per família no es toquen: només canvia la presentació.

### Correspondència

| Rol | Família | Sprite |
| --- | --- | --- |
| `fatherA`, `motherA`, `troublemakerA` | `lobby.families[0]` | `Father.png`, `Mother.png`, `Troublemaker.png` |
| `fatherB`, `motherB`, `troublemakerB` | `lobby.families[1]` | els mateixos noms dins de la carpeta B |

Abans que l'amfitrió triï dues famílies s'usen les dues primeres del catàleg, així
la pantalla d'inici i una sala nova mai no mostren icones buides. Si algun PNG falta,
es conserva el quadrat del color del rol (comportament *fallback* de les fases prèvies).

### Implementació

- `CTTCharacterCatalog.cs`: noves funcions `SpriteNameForRole`, `SlotOfRole`,
  `EffectiveFamilies`, `FamilyIdForRole` i `SpriteForRole`. Llegeixen primer la còpia
  de `Resources` i, si no hi és, cauen al camp serialitzat del catàleg.
- `UIManager.cs`: la llegenda de la Home, les targetes de rol del lobby, el strip del
  HUD, el rètol del jugador local i les dues etiquetes de puntuació ara són `Image`
  amb sprite. `RenderLobby()` i `UpdateHud()` refresquen les imatges quan canvia la
  selecció; els jugadors eliminats es mostren atenuats i el local segueix escalat.
- `BoardRenderer.cs`: els `SpriteRenderer` del món substitueixen el quadrat procedural
  pel PNG. Com que els PNG són alts, s'escalonen a una alçada aproximada d'una
  casella; el marc blanc del jugador local és ara el contorn blanc del mateix sprite.
- `GameManager.cs`: `ApplyLobby()` passa `lobby.families` al `BoardRenderer` a cada
  resposta HTTP, missatge P2P o snapshot, de manera que Solo, Multi i Online comparteixen
  la mateixa font de dades.
- `public/app.js`, `public/index.html`, `public/styles.css`: el client del navegador
  fa servir la mateixa correspondència a les targetes de rol, la llista de jugadors,
  el HUD i els actors del canvas. El codi de rol (`FA`, `TA`, …) es conserva com a
  pista d'accessibilitat sobre la imatge; mentre el PNG carrega, el canvas dibuixa
  la forma antiga.

**Decisió clau:** les dades de família continuen sent només metadades de presentació.
El motor JS i el port C# segueixen treballant amb els slots `A`/`B`, de manera que la
paritat de 400 ticks i les proves d'equilibri no s'han de repetir.

### Verificació

- Roslyn d'Unity 6: **0 errors** (`Assets/Scripts` + `Assets/Editor`; només els avisos
  preexistents de `FindFirstObjectByType`).
- `node --check public/app.js`: sense errors de sintaxi.
- `npm test`: **16/16**; el servidor i el selector de famílies no s'han modificat.
- `git status` revisat abans de desar.

---

## 15. Sisena fase: veu del personatge a la pantalla de resultat

L'usuari va afegir `Assets/Audio/Dialogue/Characters/Troublemakers/` amb dues línies
per família (`DIA_Troublemakervictory` i `DIA_Troublemakerdefeat`) i va demanar:

> "Show the correct family-specific troublemaker dialogue on the Result screen:
> victory is the troublemaker who reached 50 coins first; defeat is the last
> troublemaker caught before the match ended."

### Regla del locutor

El motor ja tenia `winnerId` (el nen que arriba a la meta, o l'últim pare que captura),
però això **no** identifica el nen en una victòria dels pares. Per això s'afegeixen
`dialogueId` i `dialogueRole` al resultat, sense canviar `winnerId` ni cap regla de joc:

| Desenllaç | Locutor | Línia |
| --- | --- | --- |
| Un troublemaker arriba a 50 monedes | `winnerPlayer` | `DIA_Troublemakervictory` |
| Els dos grounded / temps esgotat | `lastCaughtId` (amb *fallback* al primer eliminat i després al primer nen) | `DIA_Troublemakerdefeat` |

`server/engine.js` desa `lastCaughtId` a `catchChild()` i calcula el locutor a
`finish()`. `P2PEngine.cs` fa exactament el mateix amb `Find(lastCaughtId)` i
`FirstTroublemaker()`, de manera que Solo, Multi i el servidor mostren la mateixa línia.
`CTTResult` i el `MatchResult` del P2P porten els dos camps nous.

### Selecció de la família i reproducció

La correspondència és la mateixa que ja fan servir les icones: `troublemakerA` →
`families[0]`, `troublemakerB` → `families[1]`, aplicada també quan el resultat només
porta `winnerId` o cap camp explícit (es busca a `standings` i, si no hi ha res, al
primer nen eliminat). Els ids de carpeta segueixen sent claus de protocol; els noms
visibles no es toquen.

- **Unity:** `CTTDialogue.cs` resol `Resources/CTTAudio/<família>/Troublemaker/<línia>`
  amb `Resources.Load<AudioClip>`. Com que els fitxers exportats són `.mp3` llevat de
  `JonathanJohnson` (`.wav`), l'eina `CTTDialogueCatalogBuilder.cs` (**Tools > Catch the
  Troublemaker > Rebuild Dialogue Catalog**) copia els vuit clips al `Resources` amb
  GUID nous; els originals no es modifiquen. `CttSfx` té una `AudioSource` independent
  per al diàleg, i `GameManager` ho reprodueix **un sol cop per partida** (clau
  `finishedAt|equip|id|rol`) perquè SSE, *polling* i l'endpoint poden lliurar el mateix
  resultat. `UIManager.ShowResult()` reprodueix només l'àudio: el rètol
  «CHARACTER LINE / MISSATGE DEL PERSONATGE» es va retirar per deixar espai a les
  estadístiques i la classificació.
- **Navegador:** `/api/config` inclou les URLs `dialogue.victory` / `dialogue.defeat`
  per targeta, i el servidor serveix `/dialogue/...` des de `Assets/Audio/Dialogue`
  amb MIME `audio/mpeg` o `audio/wav`. `showResult()` crea un `Audio` amb la línia
  correcta (amb la mateixa clau anti-duplicats) i la pantalla ofereix un botó
  **Play voice line / Escoltar el missatge** per si el navegador bloqueja l'autoplay.

**Decisió clau:** el locutor viatja amb el resultat perquè el client no ha de deduir
qui ha estat capturat a partir d'esdeveniments perduts. El motor només afegeix
metadades de presentació, així que l'equilibri i la paritat JS↔C# no es alteren.

### Verificació

- Roslyn d'Unity 6: **0 errors** amb els dos fitxers nous inclosos al `.rsp`.
- `node --check public/app.js`: net. `npm test`: **17/17** (noves comprovacions del
  locutor en victòria, captura i temps esgotat, i de les URLs d'àudio a `/api/config`).
- Prova de navegador: els vuit clips responen 200 amb `audio/*` i el cromàtic els
  descodifica (`duration ≈ 3.1 s`). Amb `GAME_DURATION_MS=4000` es va forçar una
  victòria dels pares: la pantalla va mostrar «Troublemaker A · defeat» i va demanar
  `ClassicCaillou/DIA_Troublemakerdefeat.mp3`. Amb un *launcher* temporal que baixa
  `coinGoal` a 1 i les famílies `JonathanJohnson` / `LittleBill`, un nen va arribar a
  la meta: «Troublemaker A · victory» i `JonathanJohnson/DIA_Troublemakervictory.wav`.
  Consola neta en ambdós casos. Cap d'aquests ajustos de prova es va desar al projecte.

---

## 16. Mode espectador amb càmera lliure

> "Add an spectator mode for real players when they lost all their lives if they're playing as a troublemaker character"

### Decisió

El motor no es toca. Un nen humà amb 0 vides ja continua al snapshot amb
`eliminated: true`, `connected: true` i `isBot: false`, així que presència, resultat
i paritat Servidor/P2P es mantenen; només el client canvia de **vista**. L'usuari
va triar explícitament càmera lliure en lloc de seguir un altre jugador.

- **Navegador:** `isDeadTroublemaker()` ho dedueix del snapshot. En entrar s'atura
  l'enviament d'intents i es netegen tecles/pad, però la càmera no es lliura fins
  2,5 s després (`state.dead` / `state.ghostAt`): mentrestant l'HUD mostra
  «Ghost camera in 2.5s» i el rètol resta amagat. En acabar apareix el rètol amb
  zoom in/out/reset. `draw()` substitueix la transformació de "mapa sencer" per
  `state.camera` (centre en caselles + zoom 1–3): arrossegar, roda del ratolí,
  WASD/fletxes i botons. El zoom manté fixat el punt sota el cursor.
- **Unity:** `GameManager.IsLocalGrounded()` fa el mateix càlcul i ignora
  l'input de joc; en P2P a més posa l'input local a neutre perquè l'última
  direcció premuda no continuï emesa a cada tick. L'estat `ghostAt` retarda
  `board.SetSpectator()` 2,5 s i `UIManager.UpdateHud(..., ghostIn)` mostra el
  compte enrere CA/EN. `BoardRenderer.SetSpectator()` substitueix el seguiment
  del jugador per un objectiu lliure controlat amb el nou Input System (tecles,
  arrossegar amb ratolí, roda i gestos tàctils de drag/pinch; R/Home
  restableixen zoom i centre). `UIManager` amaga el pad tàctil des de la mort,
  mostra el rètol en acabar el retard (conservat també a `Refresh()`), i restaura
  `SetFollowTarget` quan es torna a jugar.
- **Parets:** el ghost només xoca amb el marc exterior del mapa. El
  `clampSpectatorCamera()` del navegador i el `LateUpdate()` d'Unity només fan servir
  `cols/rows`; cap `tiles[i] === 1` interior participa en el càlcul. El marge
  d'una casella que permetia sortir del mapa s'ha eliminat al navegador.

### Verificació

- `npm test`: **18/18**. Nova prova: un troublemaker humà posat a terra segueix al
  snapshot com a humà connectat i el seu intent s'ignora.
- Roslyn d'Unity 6: **0 errors**. `node --check public/app.js`: net.
- Prova de navegador amb un *launcher* temporal (1 vida per al nen humà, 50 per a
  l'altre, `coinGoal=500`, port 3110): en ser agafat, durant la pausa l'HUD deia
  «Ghost camera in 2.5s / GHOST CAMERA…», el rètol era amagat i els controls ja
  tenen `display:none`. El rètol i el `canvas.spectating` van aparèixer **2507,5 ms**
  després, amb «You're out — spectating / GHOST CAMERA». Els botons +/−, la roda i
  la fletxa dreta van canviar la transformació de la càmera i **Reset view** la va
  restaurar. No es va enviar cap `POST /input` més (7 abans, 7 després) i la
  consola va quedar neta en recarregar. Cap ajust de prova es va desar al projecte.

---

## 17. Retard del ghost i col·lisió només amb el marc exterior

> "The recently dead troublemaker player will have a 2.5 second delay before entering into free-camera (ghost mode), and the ghost players will only have collisions with the outer walls and not the inner walls in the map"

### Interpretació

El motor no es toca: `eliminated: true` ja identifica el nen mort i tots els
clients reben el mateix snapshot. El retard és una decoració local (2,5 s des del
moment en què cada client detecta la pròpia mort), així que no cal afegir
timestamps ni camps nous al protocol. La mort, en canvi, desactiva l'input de joc
immediatament; només la càmera espera.

### Canvis

- **Navegador:** `state.dead` s'arma amb `ghostAt = now + 2500`. `state.spectator`
  (i per tant el rètol, el canvas `spectating` i el pan/zoom) no es posa a `true`
  fins que expira. L'HUD mostra el compte enrere i «GHOST CAMERA…» durant la pausa.
- **Unity:** `GameManager` fa el mateix amb `Time.unscaledTime`, passa `ghostIn`
  a `UIManager.UpdateHud()` i només crida `board.SetSpectator(true)` quan arriba a
  zero. `Refresh()` conserva tant `Spectating` com el compte enrere.
- **Marc exterior:** `clampSpectatorCamera()` deixà de permetre una casella de
  *overscroll* i ara centra l'eix si el viewport és més gran que el mapa. Unity ja
  feia servir `Mathf.Max(0f, cols * 0.5f - halfW)`. En cap cas es consulten les
  caselles interiors (`tiles[i] === 1`), així que el ghost les travessa lliurement.

### Verificació

La mateixa prova de navegador descrita a la secció 16 va mesurar **2507,5 ms**
entre «Ghost camera in» i l'aparició del rètol, sense nous `POST /input` ni errors
de consola. Roslyn i `npm test` es van tornar a executar sense canvis respecte al
resultat anterior.

---

## 18. Menú d'Escape i pausa autoritativa

> "Can you add an option to exit the game? When you're in menu, when you hit escape the game closes, but when you hit escape while in a game, it shows a menu asking you to restart the match, exit to menu, or exit to desktop (AKA closing the game)"
>
> "The game should pause if the user hits escape during a game and displays the pause menu"

### Decisió

L'usuari va triar explícitament **només Unity** per a la interacció amb `Esc`; el
navegador no mostra el menú. En canvi, la pausa ha de ser real i autoritativa: el
servidor/P2P congela la partida per a tothom, no només atura l'input local. El
tancament real només existeix en una build d'escriptori; a l'Editor,
`Application.Quit()` només ho registra.

### Canvis

- `GameManager.Update()` detecta `Keyboard.current.escapeKey.wasPressedThisFrame`.
  Fora de `Playing` crida `Application.Quit()`; dins de `Playing` crida
  `SetPaused()` amb notificació a la transport.
- `Match` (servidor) guarda `pausedAt` / `pausedTotalMs`. `gameNow(now)` devolia el
  temps congelat mentre està en pausa i suma el interval en reprendre, així
  `remainingMs`, cooldowns, respawns i botons no salten. `tick()` i `setInput()`
  no fan res mentre `paused`, i el snapshot inclou `paused`.
- Nous endpoints `POST /pause` i `POST /resume` (qualsevol jugador connectat).
  El bucle autoritatiu continua enviant snapshots congelats i no substitueix
  jugadors per bots mentre la partida està aturada.
- En P2P, `P2PGame.SetPaused()` emet un missatge `pause` i totes les peers s'aturen
  al mateix `pendingTick` (dos ticks de marge). Reprendre reprèn exactament aquell
  tick amb el mateix `simNow`. Solo s'atura immediatament.
- El menú és una capa nova de `UIManager` (`PausePanel`) construïda després del HUD
  però abans del *toast*. Botons CA/EN: `RESUME`, `RESTART MATCH`, `EXIT TO MENU` i
  `EXIT TO DESKTOP`. `ShowPhase()` i `Refresh()` netegen/restauren la visibilitat.
- `SetPaused(value, notify)` distingeix la comanda local dels snapshots remots
  (`notify=false`). `pauseRequestPending` evita que un snapshot antic tanqui el menú
  abans de la resposta HTTP. `Exit to menu` i `Exit to desktop` primer reprenen i
  només després surten, per no deixar els altres jugadors congelats.
- `BoardRenderer.SetCameraInputPaused()` bloqueja el pan/zoom del ghost darrere
  del menú, i l'input local/P2P es neutralitza igual que abans.

### Verificació

- `npm test`: **20/20**. Noves proves: el motor no avança ni el rellotge ni el tick
  mentre està en pausa i reprèn exactament on ho va deixar; l'API exposa
  `/pause` + `/resume` i el snapshot congelat no canvia durant 220 ms.
- Roslyn d'Unity 6: **0 errors** (només els avisos `FindFirstObjectByType` ja coneguts).
- No cal cap prova de navegador perquè `public/app.js` no es toca.

## 19. Freeze Ray autoritatiu

> "A new item should appear randomly on the map at random times, pickupable by both
> parents and troublemakers. Using it fires a straight ray in the facing direction;
> only opponents hit are frozen, with a transparent cyan square in front, until they
> thaw automatically. Add the exported sprite and both MP3s, with alternating SFX."

### Decisió

L'objecte és únic i autoritatiu: el servidor (o el motor lockstep P2P) decideix
quan apareix, qui el recull, on arriba el raig i qui es congela. Els clients només
mostren l'estat rebut. El raig s'atura en parets, no colpeja companys d'equip i
la pausa existent continua congelant temporitzadors i desbloquejos.

### Canvis

- `server/config.js` afegeix `freezeRay` (primera aparició 8–14 s, reaparició
  12–22 s, radi de recollida 0,65, llargada 7,5, radi de cop 0,55, pas de paret
  0,12 i bloqueig 3 s). `Match` utilitza un RNG determinista separat per a l'objecte
  i emet `freezeRaySpawn`, `freezeRayPickup`, `freezeRay` i `freeze`.
- El raig es calcula amb la direcció desada del jugador, comprova la línia lliure
  amb `rayClear()` i només congela equips contraris. La finestra completa de
  reaparició (12–22 s) es reinicia tant en disparar com quan el portador és
  capturat: l'objecte no cau a terra, desapareix de l'inventari i torna a una
  casella aleatòria del mapa. Els bots s'acosten a l'objecte si el tenen a 6
  caselles i només gasten el raig contra el seu pare/fill de la mateixa família
  quan el tenen a 4,5 caselles i amb línia directa. Un jugador congelat no es pot
  moure ni disparar, i es descongela sol amb el rellotge de partida (congelat
  també en pausa).
- `GET /api/config` publica `config.freezeRay`, el manifest `items.freezeRay` i
  `effects.frozen`; el servidor serveix `SPR_FreezeRay.png`, el cub de gel i els
  dos MP3 des de `/items/`, `/effects/` i `/audio/items/`.
- Navegador: `F` i el botó tàctil `FREEZE` envien `use`; el canvas dibuixa
  l'objecte amb el sprite exportat, el raig i l'estat al HUD. Quan un personatge
  està congelat, `SPR_FrozenCharacter_IceCube.png` es dibuixa a sobre del seu
  retrat. Els dos clips es alternen a cada tret.
- Unity: `PlayerController`/`UIManager` capturen `F` i el botó, `GameManager`
  conserva l'intent fins al següent POST (o el passa al lockstep P2P), neteja
  l'input en pausa/grounded i deduplica esdeveniments. `BoardRenderer` mostra
  l'objecte, el cub de gel centrat sobre el personatge i un feix que s'esfuma.
- Els fitxers exactes exportats són còpies byte a byte a
  `Resources/CTTFreezeRay/SPR_FreezeRay.png`,
  `Resources/CTTFreezeRay/SPR_FrozenCharacter_IceCube.png` i als dos MP3, així
  qualsevol *build* els carrega sense dependre de què s'hagi executat l'editor.
  *Setup Scene* també pot assignar directament els sub-sprites d'Items/Effects i
  els clips d'`Assets/Audio/Items/FreezeRay`. El cub s'escala una mica més que
  l'actor i se centra malgrat el pivot (0,0) de la imatge original.
- `CttSfx.PlayFreezeRay()` tria a l'atzar entre `FreezeRay_SFX_01.mp3` i
  `FreezeRay_SFX_02.mp3`, evitant repetir el mateix clip dues vegades seguides.
  El marc cian de resguard només apareix si el sprite real no s'ha pogut carregar.

### Verificació

- `npm test`: **29/29**. Noves proves: aparició i recollida per qualsevol equip,
  raig que no travessa parets ni colpeja aliats, bloqueig de moviment i
  descongelació automàtica, congelació dels temporitzadors en pausa, reinici de
  la reaparició després del tret, bots que recullen l'objecte i bots que
  disparen contra el seu pare/fill, portador capturat que perd l'objecte, i
  rutes d'assets/config a l'API.
- Roslyn d'Unity 6: **0 errors**.
- E2E de navegador: sprite, cub de gel i `FreezeRay_SFX_01.mp3` carregats amb
  HTTP 200, recollida i tret amb `F` sense errors de consola.

## 20. Happy Meal per als entremaliats

> "A new Happy Meal pickup must appear randomly like the Freeze Ray. Only
> troublemakers can collect it: it gives one extra life and a temporary speed
> boost. At most two can exist at once, and a grabbed one restarts its respawn
> cooldown on a different tile. Use the exported sprite and audio."

### Decisió

És un objecte de consum, no d'inventari: en tocar-lo desapareix, suma una vida
i activa una acceleració temporal. El servidor (i el motor lockstep P2P) continua
sent l'únic que decideix aparició, restricció d'equip, vides i velocitat; els
clients només dibuixen l'estat. No cal cap tecla ni botó nou perquè la recollida
és per contacte, igual que les monedes. El temporitzador usa el rellotge de
partida, així que la pausa autoritativa el congela.

### Canvis

- `server/config.js` afegeix `happyMeal`: dues caselles itinerants, primera
  aparició 8–14 s, reaparició 12–22 s després de cada recollida, radi 0,65,
  `+1` vida, multiplicador `1.35` durant 5 s i radi de cerca de bots 6. El mateix
  RNG determinista de l'objecte manté separats els temporitzadors de les dues
  caselles.
- `server/engine.js` emet `happyMealSpawn` i `happyMealPickup`, guarda
  `lastHappyMealAt[slot]` per evitar la casella acabada de consumir i exposa
  `happyMeals[]`, `boosted` i `boostIn` al snapshot. Només els
  troublemakers actius i no congelats poden recollir-les; els pares les ignoren.
  En ser agafat, el nen perd l'acceleració juntament amb la vida.
- `P2PEngine.cs` i `P2PGame.cs` porten exactament les mateixes regles al mode
  P2P Solo/Multi amb el RNG propi i esdeveniments positionals
  `happyMealSpawn||x|y|now` i `happyMealPickup|id|x|y|lives|now`, analitzats
  amb branques dedicades per no confondre el valor amb el timestamp.
- `GET /api/config` publica `config.happyMeal` i el manifest
  `items.happyMeal`; el fitxer `Assets/Sprites/Items/SPR_HappyMeal.png` es
  serveix des de `/items/` i l'àudio exportat
  `Assets/Audio/Items/SFX_HappyMeal.mp3` des de `/audio/items/`.
- Navegador: el canvas dibuixa fins a dues caselles amb el sprite exportat i un
  halo daurat, mostra un cercle daurat sobre el jugador accelerat i afegeix
  `SPEED BOOST` al HUD. La recollida pròpia mostra un *toast* i reprodueix l'SFX.
- Unity: `BoardRenderer` agrupa les caselles en `happyMealViews` i centra el
  sub-sprite `happy-meal_0` malgrat el seu pivot (0,0); `PlayerView` afegeix un
  marcador daurat; `CttSfx.PlayHappyMeal()` reprodueix l'únic MP3; `UIManager`
  mostra el compte enrere en segons (`boostIn` és en mil·lisegons).
- Els fitxers exactes són també còpies byte a byte a
  `Resources/CTTHappyMeal/SPR_HappyMeal.png` i
  `Resources/CTTHappyMeal/SFX_HappyMeal.mp3`, amb guies `.meta` separades per
  no barrejar el clip amb els dos del Freeze Ray. *Setup Scene* crida
  `CTTHappyMealCatalogBuilder.Rebuild()` i connecta els fitxers originals als
  camps serialitzats; `Resources` continua sent el resguard per a *builds* on
  l'editor no s'hagi executat.

### Verificació

- `npm test`: **34/34**. Noves proves: límit de dues caselles, recollida només
  per troublemakers, `+1` vida i esdeveniment, multiplicador de velocitat i
  caducitat als 5 s, reinici de 12–22 s després de la recollida, canvi de
  casella, pèrdua de l'acceleració en ser agafat, manifest i rutes HTTP de
  sprite/àudio, i camps nous del snapshot.
- E2E d'assets: `/items/SPR_HappyMeal.png` i
  `/audio/items/SFX_HappyMeal.mp3` responen HTTP 200 amb `image/png` i `audio/*`,
  i `/api/config` publica ambdues rutes.
- Roslyn d'Unity 6: **0 errors** (només avisos preexistents de `FindFirstObjectByType`).
- `git diff --check`: sense problemes d'espaiat.

## 21. Variant verenosa del Happy Meal

> "Some Happy Meals should be venenous with a low chance. They take one life
> from the troublemaker without killing them unless only one life remains, and
> slow them down for the same duration as the good speed boost. Keep the same
> sprite and SFX; only the toast/HUD may reveal the difference. It must behave
> identically in the authoritative server and in Unity P2P Solo/Multi."

### Decisió

La variant és una propietat de la casella (`venenous`), no un objecte nou:
comparteixen sprite, halo, àudio i regles de contacte. El 15 % de les caselles
són verenoses, resten 1 vida i multipliquen la velocitat per `0.8` durant els
mateixos 5 s del boost bo. Amb exactament 1 vida, la darrera vida es perd i el
nen queda a terra com en una captura: deixa caure les monedes i un eventual
Freeze Ray, però cap pare rep crèdit ni s'emetrà l'esdeveniment `catch`. Recollir
un tipus esborra el temporitzador de l'altre, així que boost i slowdown mai se
supervenen. El llançament verenós fa servir un RNG dedicat per no desplaçar la
seqüència de col·locació de les caselles.

### Canvis

- `server/config.js` i `P2PConfig` afegeixen `venenousChance: 0.15`,
  `venenousLivesLoss: 1` i `venenousSpeedMultiplier: 0.8`; el rellotge de 5 s és
  el mateix `boostMs` existent.
- `server/engine.js` i `P2PEngine.cs` desenrotllen el llançament amb
  `venomRand`, desplacen el càlcul de vida/velocitat a `pickupHappyMeal`, apliquen
  el multiplicador al moviment i netegen `slowUntil` en ser agafat. El snapshot
  exposa `happyMeals[].venenous`, `slowed` i `slowIn`; l'esdeveniment
  `happyMealPickup` s'estén a `...|venenous|livesLeft|killed` conservant els
  primers sis camps.
- `P2PGame.ParseEvents` llegeix els tres camps nous i `CTTData` els reflectiona
  a `CTTEvent`, `CTTHappyMeal` i `CTTPlayer`.
- Navegador i Unity mostren només text: *toast* diferent per a verenós, per a
  "fora de joc" i compte enrere `SLOWED`/`ALENTIT` al HUD; no hi ha sprites ni
  àudio nous. La pausa autoritativa i el mode espectre resten intactes perquè
  els temporitzadors segueixen sent temps de partida.

### Verificació

- `npm test`: **38/38**. Noves proves: RNG separat sense canvi de caselles,
  pèrdua d'una vida amb slowdown, esborrament recíproc boost/slowdown, mort a
  1 vida sense `catch` ni crèdit, multiplicador `0.8` i expiració als 5 s, i
  pèrdua del slowdown en ser agafat.
- `GET /api/config` i `/api/state` exposeixen els paràmetres i camps nous.
- Roslyn d'Unity 6: **0 errors** (només avisos preexistents de
  `FindFirstObjectByType`).
- `git diff --check`: sense problemes d'espaiat. Cap *push*; només commits
  locals.

## 22. Català, Happy Meal anglès i tipografia DK Black Bamboo

> "In Catalan, 'grounded' must use castigat/castigada/castigats/castigades and
> correct forms of castigar, not 'posat a terra'. Do not localize 'Happy Meal'
> item text; keep it in English in all languages. Find and fix all game text
> that can overlap in the UI. Change the font of all text in the game to
> Assets/Fonts/DK_Black_Bamboo."

### Decisió

La paraula *grounded* es tradueix pel verb **castigar**, no per *posar a terra*.
Els missatges d'objecte són noms propis del joc i es queden en anglès a tots dos
idiomes; la prosa catalana pot dir "Happy Meals" sense traduir la marca. La
tipografia és comuna al navegador i a Unity: el TTF s'importa com a `Font`, se
serveix per HTTP i s'assigna abans de construir cap pantalla. Com que el fitxer
només inclou llatí occidental, els símbols decoratius que no hi són (`•`, `·`,
`—`, `−`, `★`, `✓`, fletxes) s'han substituït per equivalents ASCII als textos
visibles; així no apareixen glifs buits a `uGUI`.

### Canvis

- `CTTConfig.cs`: regles i `reasonCaught` catalans amb *castiguen* /
  *castigats*; els tres textos `meal*` són idèntics en anglès. `public/app.js`
  fa el mateix a `rulesBody`, `reasonCaught`, `mealPickup`,
  `mealVenenousPickup`, `mealVenenousOut` i `balanceBody`.
- Navegador: `@font-face` carrega `/fonts/DK_Black_Bamboo.ttf`; el servidor
  exposa `Assets/Fonts` amb MIME `font/ttf` i el `body` i els textos del canvas
  (`ctx.font`) fan servir `"DK Black Bamboo"` amb *fallback* del sistema.
- Unity: `UIManager.uiFont` apunta al TTF, `CTTSceneSetup` el torna a assignar
  en regenerar l'escena i `CttUi.SetFont()` el fixa abans de cada `Build()`.
  `CttUi.Font` també intenta `Resources.Load` i, si no hi és, manté els
  tipus de lletra integrats com a resguard.
- Superposicions: Home separa el camp del servidor dels botons FIND/TEST/MODE,
  regles i estat; Lobby compacta codi, jugadors, noms, pistes, famílies, rols i
  START/LEAVE sense trepitjar-se; Result separa estadístiques, línia de veu i
  botons; el HUD mou la pista per sobre dels controls tàctils i el *toast*
  canvia de posició segons la fase. Al navegador s'afegeixen `min-width: 0`,
  wrapping i ajust de textos llargs.

### Verificació

- `npm test`: **38/38**.
- Roslyn d'Unity 6: **0 errors** (només avisos preexistents de
  `FindFirstObjectByType`).
- `node --check public/app.js` i `node --check server/index.js`: correctes.
- Ruta `/fonts/DK_Black_Bamboo.ttf`: HTTP 200, `font/ttf`; el navegador
  confirma `document.fonts` amb `DK Black Bamboo` en estat `loaded`.
- Inspecció del DOM a 1000 px: sense desbordaments de pàgina ni encavalcaments
  als blocs de Home/Lobby; només l'art decoratiu girat i els sprites de família
  sobresurten uns píxels dins del seu propi contenidor.
- `git diff --check`: sense problemes d'espaiat. Cap *push*; només commits
  locals.

## 23. Menú amb la paleta dels personatges

> "Can you try and make the menu UI look more beautiful and have colors that fit
> the characters inside it?"

### Decisió

La paleta del menú surt de l'art de les quatre famílies, no d'una combinació
genèrica: verd de Caillou, porpra d'Emily, turquesa dels Johnson i taronja dels
Bills, amb el groc assolellat i la crema com a colors compartits. Així el menú
sembla part del repartiment i no un panell fosc aliè als sprites. Els colors de
rol A/B es mantenen intactes perquè continuen identificant jugadors durant la
partida; només els accents de menú, les targetes de família i els retrats
canvien.

### Canvis

- Navegador: fons de lliçó amb degradats suaus i una trama de punts; barra
  superior amb marca multicolor; targetes d'informació amb una franja i una
  lluentor pròpies de cada família; panell de creació amb vora daurada; botons
  principals daurats i secundaris porpra/turquesa.
- Home: el tauler decoratiu ara mostra els quatre entremaliats reals dins
  d'anells del color de la seva família; el rètol `50` es converteix en una
  etiqueta daurada.
- Lobby: el codi de sala sembla un tiquet; els jugadors porten una vora del
  color del seu rol; les targetes de família tenen una franja i un fons del seu
  accent; les targetes de rol també es voregen amb el color del personatge.
- Unity: `CttUi` comparteix la mateixa paleta càlida; `CTTConfig.FamilyColor`
  centralitza els quatre accents; Home, Lobby i Result porten una cinta de
  quatre colors; les targetes de família i de rol tenen barres d'accent; els
  codis del llegendari d'Home es tenyeixen amb el color del rol.
- Mode d'alt contrast: els gradients del menú es desactiven i els panells tornen
  a fons negre per conservar la llegibilitat.

### Verificació

- `npm test`: **38/38**.
- Roslyn d'Unity 6: **0 errors**.
- `node --check public/app.js` i `node --check server/index.js`: correctes.
- Inspecció del DOM: els quatre accents de família es resolen a
  `#7fc46a`, `#a06be0`, `#4fc3b0` i `#f2933f`; Home i Lobby no tenen
  encavalcaments nous a 1000 px.
- `git diff --check`: sense problemes d'espaiat. Cap *push*; només commits
  locals.

## 24. Unity només P2P: fora el mètode antic per IP

> "Can you remove the old connection method with an IP adress and only keep the
> P2P connection method in the game?"

### Decisió

El client Unity deixa de tenir dos mètodes de connexió. El camí HTTP/SSE amb URL
de servidor, descoberta LAN i botó de prova era el mètode antic per IP; s'elimina
sencer i P2P passa a ser l'única opció. El servidor Node es conserva perquè el
client navegador de `public/` encara el necessita, però Unity no hi connecta.

### Canvis

- Home: fora el camp **Server URL**, **FIND LAN**, **TEST** i el commutador
  **MODE: ONLINE / MODE: P2P**. Queden el nom, el selector **P2P: SOLO /
  P2P: MULTI**, el botó de crear/jugar, el codi de sala i el JOIN.
- `GameManager`: elimina les branques de servidor, la reconnexió desada, el
  sondeig de `CTTApi.ServerUrl`, la descoberta automàtica i les comandes HTTP de
  crear/unir/rol/famílies/iniciar/repetir/pausa. Tota la partida passa per
  `P2PGame` i el motor determinista local.
- Eliminats `NetworkManager.cs`, `CTTApi.cs`, `CTTSseClient.cs` i
  `CTTLanDiscovery.cs`, juntament amb els DTOs de peticions/respostes HTTP que
  només feien servir ells.
- Escena i editor: el `GameManager` ja no té el fill `Network` ni la referència
  serialitzada `network`; `Tools > Catch the Troublemaker > Setup Scene` deixa de
  crear aquests components. S'afegeix **Clear Legacy Connection Settings** per
  esborrar les claus antigues de `PlayerPrefs`.
- `CTTConfig`: s'eliminen els textos de servidor, TEST, FIND, modes i errors de
  connexió que ja no es mostren.
- Docs: README, `docs/P2P.md`, `docs/NETWORKING.md`, el README del client Unity i
  la presentació expliquen que Unity és P2P-only i que el servidor queda per al
  navegador.

### Verificació

- Roslyn d'Unity 6: **0 errors** (només avisos preexistents de
  `FindFirstObjectByType`).
- `npm test`: **38/38** (servidor i navegador intactes).
- `node --check public/app.js` i `node --check server/index.js`: correctes.
- `git diff --check`: sense problemes d'espaiat. Cap *push*; només commits
  locals.

## 25. Ajustos de la sala d'espera i dels resultats

> "In the waiting lobby, the 'Choose the two families' and the text below it is
> overlapping with the family select buttons ... And in the results screen, remove
> the 'character line: troublemaker X - X' and fix the text ..."

### Decisió

Els textos de la sala no tenien prou marge vertical: els rètols de famílies
trepitjaven les targetes i el codi gran de la sala quedava massa a prop del
comptador de jugadors. Es redistribueix tota la columna amb separacions explícites.
A la pantalla de resultats s'elimina el rètol «CHARACTER LINE» (el so del
personatge es continua reproduint) i es dona una caixa pròpia a les estadístiques
perquè títol, motiu i classificació no es toquin.

### Canvis

- Sala: codi, comptador, noms, avís, rètol de famílies, pista, targetes, rètol de
  rols, les dues files de rols i START/LEAVE se separen entre 6 i 20 px; les
  targetes de família baixen a `y = 402` i les files de rols a `y = 554/654`.
- Resultats: `GAME OVER`, títol, motiu i estadístiques ocupen franges distintes;
  la llista de jugadors comença més avall. La durada i la línia
  captures/monedes/confiscades se separen amb una línia en blanc.
- S'eliminen `resultSpeakerIcon`, `resultSpeakerLabel` i les claus
  `resultVoice`, `voiceVictory` i `voiceDefeat`; el diàleg continua sonant.
- README i aquest registre s'actualitzen perquè ningú esperi el rètol del personatge.

### Verificació

- Roslyn d'Unity 6: **0 errors**.
- `npm test`: **38/38**.
- `git diff --check`: net; commit local sense *push*.

## 26. Tutorial de controls a baix i fora el D-pad tàctil

> "When playing a match, can you please put the controls tutorial on the bottom of
> the screen again and remove the touch pad arrow controls on the bottom left side
> edge of the screen to move the character please?"

### Decisió

Durant la partida, el tutorial de teclat torna a la vora inferior de la pantalla.
El *D-pad* tàctil de l'esquerra s'elimina perquè ja no cal: el moviment és només
amb teclat i la zona queda lliure per al text. Els botons tàctils de SPRINT i
FREEZE es conserven a la dreta.

### Canvis

- El rètol `moveHint` passa de `y = 444` a `y = 38` (anchor inferior, 1400 × 40),
  per sota de la fila de personatges i sense tocar els botons de la dreta.
- S'elimina `BuildTouchPad()`, `HoldAt()`, el camp `touchPad` i les propietats
  `TouchX` / `TouchY`; `PlayerController` només llegeix teclat i el SPRINT tàctil.
- El text CA/EN ja no diu «(or use the pad below)» / «(o el pad de sota)».
- README i el README del client Unity actualitzen la taula de controls i els
  scripts; el SPRINT/FREEZE tàctil continua documentat.

### Verificació

- Roslyn d'Unity 6: **0 errors**.
- `npm test`: **38/38**.
- `git diff --check`: net; commit local sense *push*.
