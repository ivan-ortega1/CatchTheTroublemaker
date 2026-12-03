# Unity 2D client — Catch the Troublemaker

This folder is the **Unity client** for the game. It is **P2P only**: there is no
server URL, no LAN-server discovery and no connection test. The Node.js server in
the repository root belongs to the browser client in `public/` and is not used here.

## Run

1. Open the project in Unity 6000.6.9f1.
2. Open `Assets/Scenes/SampleScene.unity` and press **Play**. The hierarchy contains:
   - `Main Camera` (orthographic, follows the local player)
   - `Global Light 2D`
   - `EventSystem`
   - **`GameManager`** with children `UI`, `World` and `Input`
3. No backend process is needed. No runtime bootstrap is used — everything is a
   normal scene object.

If you need to recreate the scene structure, use
**Tools > Catch the Troublemaker > Setup Scene** in the editor.

## Peer-to-peer play

Use **P2P: SOLO / P2P: MULTI** on the Home screen:

- **Solo** — press **PLAY SOLO**, pick your character in the lobby and press **START**.
  Five bots fill the remaining seats; no code or LAN connection is needed.
- **Multi** — one player creates a 5-letter room, the others join with that code.
  Peers on the same LAN find each other via UDP 3002 and connect directly over TCP.
  **START is disabled until at least 2 real players are connected**; empty roles are
  bots. There is no host and no HTTP winner endpoint — every peer computes the winner
  locally. See [docs/P2P.md](../../docs/P2P.md).

The Node server and browser client remain available for server-based play; see
[docs/NETWORKING.md](../../docs/NETWORKING.md).

## Scripts

| File | Responsibility |
| --- | --- |
| `GameManager.cs` | **Central scene controller**: session state machine (Home → Lobby → Playing → Result), commands, preferences |
| `UIManager.cs` | uGUI overlay: home, waiting room, HUD, touch sprint/freeze, result screen |
| `BoardRenderer.cs` | World-space 2D map, coins and player sprites; camera follow or free spectator camera |
| `PlayerController.cs` | Input System keyboard intent and touch sprint |
| `P2PGame.cs` | Solo/multi sessions, room codes, role agreement, 2-player minimum, 20 Hz lockstep, local result |
| `P2PTransport.cs` | UDP LAN discovery + direct TCP mesh for multiplayer rooms |
| `P2PEngine.cs` | Deterministic C# rules engine (solo bots and multiplayer lockstep) |
| `CTTData.cs` | Serializable DTOs shared by the engine and UI |
| `CTTConfig.cs` | Role metadata, colours and CA/EN strings |
| `CTTDraw.cs` | Procedural textures: map, coins and the square character fallback marker |
| `CTTUI.cs` | uGUI factory: panels, labels, buttons, fields and sprite/colour fallback icons |
| `CTTHoldButton.cs` | Held-button behaviour for the touch sprint button |
| `Assets/Editor/CTTSceneSetup.cs` | Editor menu command that builds/wires the scene objects |

The runtime scripts live in `Assets/Scripts/`; this folder keeps the client notes.

## Design notes

- **Local deterministic authority:** every peer feeds its own input to the same
  `P2PEngine` and computes coins, catches, lives, the timer and the winner locally.
- **Lockstep transport:** peers broadcast only movement intent, not positions, and
  simulate a tick when every participant's input arrives (with a 250 ms fallback).
- **World-space 2D:** the map is one sprite generated with `Texture2D.SetPixels32`
  (16 px per tile); coins and players are `SpriteRenderer` objects, and the camera
  follows the local player with smoothing and map-bounds clamping. A human troublemaker
  who loses all lives keeps their seat; input stops immediately and, after a 2.5 s HUD
  countdown, a free ghost camera takes over (WASD/arrows, drag/pinch, wheel/zoom keys,
  `R`/`Home` to reset). The ghost is bounded only by the outer map wall — inner walls
  are ignored — and the HUD touch buttons are hidden with a CA/EN spectator banner.
- **Escape menu (desktop):** `Esc` quits from the menus and freezes the P2P match
  during play, opening a localized pause overlay (Resume / Restart match / Exit to
  menu / Exit to desktop). `Esc` again resumes. Every peer freezes at the same
  lockstep tick, so the clock, movement, coins, catches and bots stop for everyone.
- **Characters are selected-family sprites:** `fatherA`/`motherA`/`troublemakerA` come
  from family A and the B roles from family B. The menu legend, lobby cards, HUD strip,
  score tags and world `SpriteRenderer` objects all use the same art. The local player
  gets a thin white frame; the flat role-coloured square remains the fallback.
- **Procedural art:** the map and coins are generated with `Texture2D.SetPixels32`;
  character PNGs are copied from `Assets/Sprites/Characters/Troublemakers/` into
  `Assets/Resources/CTTCharacters/` so runtime builds can load them. CA/EN toggle included.

## Verification

The scripts are compiled against Unity 6000.6.9f1 assemblies (Input System 1.20.1,
uGUI 2.6.0) with 0 errors. `npm test` in the repository root verifies the browser
backend rules and API and still passes 38/38.
