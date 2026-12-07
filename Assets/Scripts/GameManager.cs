using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatchTheTroublemaker
{
    public enum GamePhase { Home, Lobby, Playing, Result }

    /// <summary>
    /// Central scene controller. It owns the hostless match session and coordinates
    /// the P2P, UI, world and input managers. Every peer runs the same deterministic
    /// rules locally, so no server decides the winner.
    /// Add it to a GameObject in the scene  -  no runtime bootstrap is involved.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Scene managers (wired in the Inspector)")]
        public UIManager ui;
        public BoardRenderer board;
        public PlayerController playerInput;
        public CTTCharacterCatalog characterCatalog;

        private const string LangKey = "ctt_lang";
        private const string LangLegacyKey = "ctt_catalan";
        private const string ContrastKey = "ctt_contrast";
        private const string FamilyKey = "ctt_p2p_families";

        [Header("Music (wired in the Inspector)")]
        public AudioSource menuMusic;
        public AudioSource matchMusic;

        [Header("SFX clips (wired in the Inspector)")]
        public AudioClip hoverClip;
        public AudioClip pressClip;
        public AudioClip coinClip;
        public AudioClip[] freezeClips;
        public AudioClip[] happyMealClips;

        public GamePhase Phase { get; private set; }
        public string RoomCode { get; private set; }
        public string PlayerId { get; private set; }
        public bool HighContrast { get; private set; }
        public string Language { get; private set; }
        public string[] SelectedFamilies { get; private set; }
        public CTTLobby Lobby { get; private set; }
        public CTTState State { get; private set; }
        public CTTResult Result { get; private set; }

        // A grounded troublemaker is dead immediately, but the free ghost camera
        // only takes over after this pause (same value in both clients).
        private const float GhostDelaySeconds = 2.5f;

        private P2PGame p2p;
        public bool IsP2pHost => p2p != null && p2p.IsHost;
        public bool IsP2pSolo => p2p != null && p2p.RoomCode == "SOLO";
        private string lastDialogueKey;
        private bool localGrounded;
        private float ghostAt;
        private bool paused;
        private Action afterResume;
        // Snapshots can be replayed after a reconnect; never play a one-shot twice.
        private readonly HashSet<string> playedEvents = new HashSet<string>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // The scene builder wires these. Manual setups may place managers as
            // siblings instead of children, so search the whole scene as a fallback.
            if (ui == null) ui = FindFirstObjectByType<UIManager>(FindObjectsInactive.Include);
            if (board == null) board = FindFirstObjectByType<BoardRenderer>(FindObjectsInactive.Include);
            if (playerInput == null) playerInput = FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);

            // Fallback for hand-built scenes: locate the two music sources by name.
            foreach (AudioSource source in FindObjectsByType<AudioSource>())
            {
                if (source.name == "MenuMusic") menuMusic = source;
                else if (source.name == "MatchMusic") matchMusic = source;
            }

            // SFX is created at runtime; GameManager owns the clip references. Setup
            // Scene wires the two source files directly; Resources is the fallback.
            bool clipsReady = freezeClips != null && freezeClips.Length > 0;
            if (clipsReady)
                foreach (AudioClip clip in freezeClips)
                    if (clip == null) { clipsReady = false; break; }
            if (!clipsReady) freezeClips = Resources.LoadAll<AudioClip>("CTTFreezeRay");

            bool mealReady = happyMealClips != null && happyMealClips.Length > 0;
            if (mealReady)
                mealReady = happyMealClips[0] != null;
            if (!mealReady) happyMealClips = Resources.LoadAll<AudioClip>("CTTHappyMeal");
            AudioClip mealClip = happyMealClips != null && happyMealClips.Length > 0
                ? happyMealClips[0]
                : null;

            CttSfx sfx = GetComponent<CttSfx>();
            if (sfx == null) sfx = gameObject.AddComponent<CttSfx>();
            AudioClip chuckyLoop = Resources.Load<AudioClip>("CTTEvents/SFX_ChuckyMurderLaughLoop");
            sfx.Configure(hoverClip, pressClip, coinClip, freezeClips, mealClip, chuckyLoop);

            if (ui == null || board == null || playerInput == null)
            {
                Debug.LogError("[CTT] GameManager is missing one or more manager references " +
                               "(ui, board, playerInput). Check the scene Inspector.");
                enabled = false;
                return;
            }

            string savedLang = PlayerPrefs.GetString(LangKey, "");
            if (string.IsNullOrEmpty(savedLang))
                savedLang = PlayerPrefs.GetInt(LangLegacyKey, 0) == 1 ? "ca" : "en";
            Language = savedLang == "ca" || savedLang == "es" ? savedLang : "en";
            HighContrast = PlayerPrefs.GetInt(ContrastKey, 0) == 1;
            if (characterCatalog == null) characterCatalog = CTTCharacterCatalog.Current;

            ui.CreateRequested += CreateRoom;
            ui.JoinRequested += JoinRoom;
            ui.RoleRequested += SelectRole;
            ui.FamilyRequested += ToggleFamily;
            ui.StartRequested += StartMatch;
            ui.RematchRequested += Rematch;
            ui.LeaveRequested += LeaveRoom;
            ui.LanguageToggled += ToggleLanguage;
            ui.ContrastToggled += ToggleContrast;
            ui.P2pKindToggled += ToggleP2pKind;
            ui.PauseResumeRequested += ResumeFromPause;
            ui.PauseRestartRequested += RestartFromPause;
            ui.PauseMenuRequested += ExitToMenuFromPause;
            ui.PauseQuitRequested += ExitDesktopFromPause;

            // Every match runs the same hostless engine locally on each peer.
            p2p = GetComponent<P2PGame>();
            if (p2p == null) p2p = gameObject.AddComponent<P2PGame>();
            p2p.LobbyChanged += OnP2pLobby;
            p2p.StateChanged += OnStateReceived;
            p2p.ResultChanged += OnResultReceived;
            p2p.Error += error => ui.Toast(error);
            p2p.HostLeft += OnHostLeft;

            ui.Initialize(this);
            board.Initialize(HighContrast);
            playerInput.Initialize(ui);
        }

        private void Start()
        {
            SetPhase(GamePhase.Home);
            board.Clear();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            // Escape quits from every menu phase and toggles the in-match menu while
            // playing. Pausing is authoritative: the engine freezes its clock, so the
            // timer, movement, coins and catches stop for everyone.
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (Phase == GamePhase.Playing) SetPaused(!paused);
                else QuitGame();
                return;
            }
            if (paused)
            {
                // P2P broadcasts local input every frame, so keep it neutral while
                // the menu is up instead of repeating the last held direction.
                playerInput?.ClearUse();
                if (p2p != null && p2p.IsActive)
                {
                    p2p.SetLocalInput(0, 0, false);
                    p2p.ClearLocalUse();
                }
                return;
            }
            if (Phase != GamePhase.Playing || playerInput == null) return;

            // A grounded troublemaker stops driving a character at once, even during
            // the pause before the ghost camera appears. Local input is broadcast
            // every tick, so explicitly neutralise it after grounding.
            if (IsLocalGrounded(State))
            {
                playerInput.ClearUse();
                if (p2p != null && p2p.IsActive)
                {
                    p2p.SetLocalInput(0, 0, false);
                    p2p.ClearLocalUse();
                }
                return;
            }

            // Every peer feeds its own input straight into the local lockstep
            // simulation; no HTTP request is involved.
            if (p2p != null && p2p.IsActive)
            {
                Vector3 localIntent = playerInput.ReadIntent();
                bool use = playerInput.ConsumeUse();
                p2p.SetLocalInput((int)localIntent.x, (int)localIntent.y, localIntent.z > 0.5f, use);
            }
        }

        /* ----------------------------- phase ----------------------------- */

        private void SetPhase(GamePhase phase)
        {
            Phase = phase;
            if (phase != GamePhase.Playing) CttSfx.Instance?.SetChuckyLoop(false);
            afterResume = null;
            playedEvents.Clear();
            SetPaused(false, false);
            playerInput?.ClearUse();
            if (p2p != null && p2p.IsActive) p2p.ClearLocalUse();
            localGrounded = false;
            ghostAt = 0f;
            ui.ShowPhase(phase);
            board.SetSpectator(false);
            if (phase != GamePhase.Playing) board.SetFollowTarget(null);
            if (phase != GamePhase.Result)
            {
                CttSfx.Instance?.StopDialogue();
                lastDialogueKey = "";
            }
            UpdateMusic(phase);
        }

        /// <summary>Menu/lobby theme in Home+Lobby, match theme while playing,
        /// silence on the result screen.</summary>
        private void UpdateMusic(GamePhase phase)
        {
            if (menuMusic != null)
            {
                if (phase == GamePhase.Home || phase == GamePhase.Lobby)
                {
                    if (!menuMusic.isPlaying) menuMusic.Play();
                }
                else menuMusic.Stop();
            }
            if (matchMusic != null)
            {
                if (phase == GamePhase.Playing)
                {
                    if (!matchMusic.isPlaying) matchMusic.Play();
                }
                else matchMusic.Stop();
            }
        }

        private void EnterGame()
        {
            if (p2p == null || !p2p.IsActive) return;
            RoomCode = p2p.RoomCode;
            PlayerId = p2p.PlayerId;
            SetPhase(GamePhase.Playing);
            board.SetSpectator(false);
            board.SetFollowTarget(PlayerId);
        }

        /* ----------------------------- commands ----------------------------- */

        private void CreateRoom(string rawName)
        {
            string name = Sanitize(rawName);
            PlayerPrefs.SetString(CTTConfig.NamePrefKey, name);
            PlayerPrefs.Save();

            SetPhase(GamePhase.Lobby);
            if (ui.P2pSolo) p2p.CreateSolo(name);
            else p2p.Create(name);
            RoomCode = p2p.RoomCode;
            PlayerId = p2p.PlayerId;
        }

        private void JoinRoom(string roomCode) => JoinRoomInternal(roomCode);

        private void JoinRoomInternal(string roomCode)
        {
            string code = (roomCode ?? "").Trim().ToUpperInvariant();
            if (code.Length != 5)
            {
                ui.Toast(CTTConfig.Tr("invalidCode", Language));
                return;
            }

            string name = Sanitize(ui.PlayerName);
            SetPhase(GamePhase.Lobby);
            p2p.Join(code, name);
            if (!p2p.IsActive)
            {
                SetPhase(GamePhase.Home);
                return;
            }
            RoomCode = p2p.RoomCode;
            PlayerId = p2p.PlayerId;
        }

        /// <summary>Host/master toggles one family card. A selected card can always be
        /// removed; a third family cannot be added until one of the two is removed.</summary>
        private void ToggleFamily(string id)
        {
            if (string.IsNullOrEmpty(id) || p2p == null || !p2p.IsActive) return;
            p2p.SetFamilies(NextFamilies(id, p2p.Families));
        }

        private static string[] NextFamilies(string id, string[] current)
        {
            var result = new List<string>();
            bool wasSelected = false;
            foreach (string family in current ?? Array.Empty<string>())
            {
                if (string.IsNullOrEmpty(family)) continue;
                if (family == id) { wasSelected = true; continue; }
                result.Add(family);
            }
            if (!wasSelected && result.Count < 2) result.Add(id);
            return result.ToArray();
        }

        private void SelectRole(string role)
        {
            if (p2p != null && p2p.IsActive) p2p.SetRole(role);
        }

        private void StartMatch()
        {
            if (p2p != null && p2p.IsActive) p2p.StartMatch();
        }

        private void Rematch()
        {
            if (p2p == null || !p2p.IsActive) return;
            if (!p2p.IsHost) return; // only the room master can restart a P2P match
            p2p.Rematch();
        }

        private void LeaveRoom()
        {
            if (p2p != null && p2p.IsActive) p2p.Leave();
            RoomCode = null;
            PlayerId = null;
            Lobby = null;
            State = null;
            Result = null;
            board.Clear();
            SetPhase(GamePhase.Home);
        }

        /* ----------------------------- pause menu ----------------------------- */

        /// <summary>
        /// Shows/hides the pause menu and freezes the lockstep match. Remote
        /// snapshots call this with notify=false so they do not echo the command.
        /// </summary>
        private void SetPaused(bool value, bool notify = true)
        {
            // The pause menu belongs to a live match only; phase changes always clear it.
            if (value && Phase != GamePhase.Playing) value = false;
            if (paused == value && !notify) return;
            paused = value;
            ui.SetPauseVisible(value);
            board.SetCameraInputPaused(value);
            if (value && p2p != null && p2p.IsActive)
                p2p.SetLocalInput(0, 0, false);
            if (!notify) return;

            if (p2p != null && p2p.IsActive) p2p.SetPaused(value);
            if (!value) RunAfterResume();
        }

        private void RunAfterResume()
        {
            Action next = afterResume;
            afterResume = null;
            next?.Invoke();
        }

        private void ResumeFromPause()
        {
            if (paused) SetPaused(false);
        }

        private void RestartFromPause()
        {
            if (!paused) return;
            if (p2p != null && p2p.IsActive && !p2p.IsHost) return;
            afterResume = null;
            SetPaused(false, false);
            Rematch(); // the new match starts unpaused and SetPhase() closes the menu
        }

        private void ExitToMenuFromPause()
        {
            if (!paused) { LeaveRoom(); return; }
            // Pause is local-only; close it locally and leave cleanly so host-quit
            // notifies the other players.
            afterResume = null;
            SetPaused(false, false);
            LeaveRoom();
        }

        private void ExitDesktopFromPause()
        {
            if (!paused)
            {
                if (p2p != null && p2p.IsActive) p2p.Leave();
                QuitGame();
                return;
            }
            afterResume = null;
            SetPaused(false, false);
            if (p2p != null && p2p.IsActive) p2p.Leave();
            QuitGame();
        }

        private void QuitGame()
        {
#if UNITY_EDITOR
            // A standalone build really exits; in the Editor Unity only logs it.
            Debug.Log("[CTT] Quit requested (the Editor keeps running).");
#endif
            Application.Quit();
        }

        /* ----------------------------- network callbacks ----------------------------- */

        /// <summary>Keeps the world art in sync with the family pair picked in the lobby.</summary>
        private void ApplyLobby(CTTLobby lobby)
        {
            Lobby = lobby;
            if (board != null && lobby != null) board.SetFamilies(lobby.families);
        }

        private void OnP2pLobby(CTTLobby lobby)
        {
            ApplyLobby(lobby);
            if (Phase == GamePhase.Lobby)
                ui.RenderLobby(lobby, p2p == null ? PlayerId : p2p.PlayerId);
        }

        private void OnHostLeft()
        {
            if (p2p != null) p2p.Leave();
            RoomCode = null;
            PlayerId = null;
            Lobby = null;
            State = null;
            Result = null;
            board.Clear();
            SetPhase(GamePhase.Home);
            ui.Toast("ERROR: SERVER HOST QUIT");
        }

        private void OnStateReceived(CTTState snapshot)
        {
            if (snapshot == null) return;
            State = snapshot;
            if (snapshot.lobby != null) ApplyLobby(snapshot.lobby);

            if (snapshot.events != null)
            {
                var fresh = new List<CTTEvent>();
                foreach (CTTEvent evt in snapshot.events)
                {
                    if (!IsFreshEvent(evt)) continue;
                    fresh.Add(evt);
                    if (IsMyCoinEvent(evt)) CttSfx.Instance?.PlayCoin();
                    if (evt.type == "freezeRay") CttSfx.Instance?.PlayFreezeRay();
                    if (evt.type == "happyMealPickup")
                    {
                        CttSfx.Instance?.PlayHappyMeal();
                        if (!string.IsNullOrEmpty(PlayerId)
                            && string.Equals(evt.id, PlayerId, StringComparison.Ordinal))
                        {
                            string mealKey = evt.killed ? "mealVenenousOut"
                                : evt.venenous ? "mealVenenousPickup" : "mealPickup";
                            ui.Toast(CTTConfig.Tr(mealKey, Language));
                        }
                    }
                }
                if (fresh.Count > 0) board.PlayRayEffects(fresh.ToArray());
            }

            if (snapshot.status == "playing")
            {
                if (Phase != GamePhase.Playing) EnterGame();
                bool grounded = IsLocalGrounded(snapshot);
                if (grounded && !localGrounded)
                {
                    localGrounded = true;
                    ghostAt = Time.unscaledTime + GhostDelaySeconds;
                }
                else if (!grounded && localGrounded)
                {
                    localGrounded = false;
                    ghostAt = 0f;
                }

                float ghostIn = localGrounded ? Mathf.Max(0f, ghostAt - Time.unscaledTime) : 0f;
                bool spectating = localGrounded && ghostIn <= 0f;
                board.SetSpectator(spectating);
                CttSfx.Instance?.SetChuckyLoop(snapshot.activeEvent != null && snapshot.activeEvent.type == "chucky");
                if (!spectating) board.SetFollowTarget(PlayerId);
                board.ApplyState(snapshot);
                ui.UpdateHud(snapshot, PlayerId, spectating, ghostIn);
            }
            else if (snapshot.status == "finished" && snapshot.result != null)
            {
                OnResultReceived(snapshot.result);
            }
            else if (Phase == GamePhase.Lobby)
            {
                ui.RenderLobby(Lobby, PlayerId);
            }
        }

        /// <summary>
        /// A troublemaker who used all three lives keeps their seat in every snapshot,
        /// but stops being playable. Missing players get the same ghost treatment.
        /// The free camera is switched on separately, after the short delay.
        /// </summary>
        private bool IsLocalGrounded(CTTState snapshot)
        {
            if (snapshot == null || string.IsNullOrEmpty(PlayerId)) return false;
            CTTPlayer me = null;
            foreach (CTTPlayer p in snapshot.players ?? System.Array.Empty<CTTPlayer>())
                if (p.id == PlayerId) { me = p; break; }
            return me == null || (me.team == "troublemakers" && me.eliminated);
        }

        /// <summary>
        /// Events are usually drained once, but a reconnect can replay a snapshot.
        /// The type/id/timestamp triple identifies a one-shot event across clients.
        /// </summary>
        private bool IsFreshEvent(CTTEvent evt)
        {
            if (evt == null) return false;
            string key = evt.type + "|" + evt.id + "|" + evt.now;
            return playedEvents.Add(key);
        }

        /// <summary>
        /// Coin events are broadcast for every player; play the sound only for the
        /// local player. P2P Solo ("local-solo") and P2P Multi (the transport peer
        /// id) both set PlayerId before play.
        /// </summary>
        private bool IsMyCoinEvent(CTTEvent evt)
        {
            return evt != null && evt.type == "coin"
                && !string.IsNullOrEmpty(PlayerId)
                && string.Equals(evt.id, PlayerId, StringComparison.Ordinal);
        }

        private void OnResultReceived(CTTResult result)
        {
            Result = result;
            SetPhase(GamePhase.Result);
            ui.ShowResult(result);
            PlayResultDialogue(result);
        }

        /// <summary>
        /// Plays the family voice line once per finished match. Snapshots and the
        /// result callback can both deliver the same result, hence the key.
        /// </summary>
        private void PlayResultDialogue(CTTResult result)
        {
            if (result == null) return;
            string key = result.finishedAt + "|" + result.winnerTeam + "|" +
                         result.dialogueId + "|" + result.dialogueRole;
            if (key == lastDialogueKey) return;
            lastDialogueKey = key;
            CttSfx.Instance?.PlayDialogue(
                CTTDialogue.ForResult(result, Lobby == null ? null : Lobby.families));
        }

        /* ----------------------------- preferences ----------------------------- */

        private void ToggleP2pKind()
        {
            if (Phase != GamePhase.Home)
            {
                ui.Toast(CTTConfig.Tr("backHome", Language));
                return;
            }
            if (p2p != null && p2p.IsActive) p2p.Leave();
            ui.SetP2pSolo(!ui.P2pSolo);
        }

        private void ToggleLanguage()
        {
            Language = Language == "en" ? "es" : Language == "es" ? "ca" : "en";
            PlayerPrefs.SetString(LangKey, Language);
            PlayerPrefs.SetInt(LangLegacyKey, Language == "ca" ? 1 : 0);
            PlayerPrefs.Save();
            ui.Refresh(Language, HighContrast, State, Lobby, Result, PlayerId, Phase, paused);
        }

        private void ToggleContrast()
        {
            HighContrast = !HighContrast;
            PlayerPrefs.SetInt(ContrastKey, HighContrast ? 1 : 0);
            PlayerPrefs.Save();
            board.SetHighContrast(HighContrast);
            ui.Refresh(Language, HighContrast, State, Lobby, Result, PlayerId, Phase, paused);
        }

        private static string Sanitize(string value)
        {
            string result = (value ?? "").Trim();
            if (result.Length == 0) result = "Player";
            return result.Substring(0, Mathf.Min(24, result.Length));
        }
    }
}
