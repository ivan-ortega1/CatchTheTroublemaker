using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatchTheTroublemaker
{
    /// <summary>
    /// Draws the authoritative snapshot as a normal world-space 2D scene: one
    /// SpriteRenderer for the map, one per coin and one per player. The orthographic
    /// camera follows the local player, unless that player is a grounded troublemaker:
    /// then it becomes a free pan/zoom camera. No rules are evaluated here.
    /// </summary>
    public class BoardRenderer : MonoBehaviour
    {
        [Header("World look")]
        [Tooltip("Pixels per map tile used when creating the generated sprite.")]
        public int pixelsPerTile = 16;
        [Tooltip("Orthographic camera height in world units.")]
        public float cameraSize = 7.5f;
        [Tooltip("Camera smoothing while following the local player.")]
        public float cameraSmoothing = 8f;

        private GameObject mapObject;
        private SpriteRenderer mapRenderer;
        private Texture2D mapTexture;
        private Sprite mapSprite;

        private readonly List<SpriteRenderer> coinViews = new List<SpriteRenderer>();
        private readonly Dictionary<string, PlayerView> players = new Dictionary<string, PlayerView>();
        private SpriteRenderer freezeRayView;
        private readonly List<SpriteRenderer> happyMealViews = new List<SpriteRenderer>();
        private SpriteRenderer effectOverlay;
        private SpriteRenderer chuckyView;
        private string activeEventType;

        [Header("Freeze Ray")]
        [Tooltip("Assets/Sprites/Items/SPR_FreezeRay.png, wired by Setup Scene.")]
        public Sprite freezeRaySprite;
        [Tooltip("Assets/Sprites/Effects/SPR_FrozenCharacter_IceCube.png, wired by Setup Scene.")]
        public Sprite frozenSprite;
        // Short-lived visual for the straight shot; rules and timing stay authoritative.
        // The length mirrors CONFIG.freezeRay.length / P2PConfig.FreezeRayLength.
        private const float RayLife = 0.28f;
        private readonly List<SpriteRenderer> rayBeams = new List<SpriteRenderer>();
        private readonly List<float> rayExpires = new List<float>();

        [Header("Happy Meal")]
        [Tooltip("Assets/Sprites/Items/SPR_HappyMeal.png, wired by Setup Scene.")]
        public Sprite happyMealSprite;

        [Header("Events")]
        [Tooltip("Optional: Chucky murder sprite. Loaded from Resources/CTTEvents if null.")]
        public Sprite chuckySprite;

        private int cols = 1;
        private int rows = 1;
        private string mapKey = "";
        private string mapTheme = "urban";
        private bool highContrast;
        private string followId;
        private string[] familyIds = System.Array.Empty<string>();
        private bool familiesDirty;

        // Spectator free camera. Started at the map centre and controlled by
        // WASD/arrows, mouse drag + wheel, and touch drag + pinch.
        private const float MinZoom = 1f;
        private const float MaxZoom = 3f;
        private bool spectator;
        private bool cameraInputPaused;
        private float freeZoom = 1f;
        private Vector3 freeCameraTarget;
        private bool mouseDragging;
        private Vector2 lastMouse;
        private bool touchDragging;
        private Vector2 lastTouch;
        private float lastPinchDistance;

        private sealed class PlayerView
        {
            public GameObject root;
            public SpriteRenderer body;
            public SpriteRenderer outline;
            public GameObject frozen;
            public GameObject boost;
            public Sprite sprite;
        }

        /// <summary>Family ids picked in the lobby; A roles use slot 0, B roles slot 1.</summary>
        public void SetFamilies(string[] families)
        {
            familyIds = families != null ? (string[])families.Clone() : System.Array.Empty<string>();
            familiesDirty = true; // force the next snapshot to re-apply art
        }

        private void Awake()
        {
            mapObject = new GameObject("Map", typeof(SpriteRenderer));
            mapObject.transform.SetParent(transform, false);
            mapObject.transform.position = new Vector3(0f, 0f, 1f);
            mapRenderer = mapObject.GetComponent<SpriteRenderer>();
            mapRenderer.sharedMaterial = CTTDraw.SpriteMaterial;
            mapRenderer.sortingOrder = -10;
        }

        public void Initialize(bool contrast)
        {
            highContrast = contrast;
            // Setup Scene wires the source PNGs directly; Resources is the fallback.
            EnsureFreezeRaySprite();
            EnsureFrozenSprite();
            EnsureHappyMealSprite();
            if (mapKey.Length > 0) RebuildMap();
        }

        public void SetHighContrast(bool contrast)
        {
            if (highContrast == contrast) return;
            highContrast = contrast;
            if (mapKey.Length > 0) RebuildMap();
        }

        public void SetFollowTarget(string playerId) => followId = playerId;

        /// <summary>Freezes free-camera controls while the in-match Escape menu is open.</summary>
        public void SetCameraInputPaused(bool paused)
        {
            cameraInputPaused = paused;
            if (paused)
            {
                mouseDragging = touchDragging = false;
                lastPinchDistance = 0f;
            }
        }

        /// <summary>
        /// A grounded human troublemaker keeps their seat in the snapshot but stops
        /// controlling a character. Switch to a free camera; the caller restores the
        /// follow target when the spectator plays again.
        /// </summary>
        public void SetSpectator(bool enabled)
        {
            if (spectator == enabled) return;
            spectator = enabled;
            mouseDragging = touchDragging = false;
            lastPinchDistance = 0f;
            freeZoom = MinZoom;
            freeCameraTarget = TileToWorld(cols * 0.5f, rows * 0.5f);
            if (enabled) followId = null;
        }

        public void Clear()
        {
            mapKey = "";
            if (mapRenderer != null) mapRenderer.sprite = null;
            ReleaseMapAssets();
            foreach (var view in players.Values) if (view.root != null) Destroy(view.root);
            players.Clear();
            foreach (var coin in coinViews) if (coin != null) coin.gameObject.SetActive(false);
            if (freezeRayView != null) freezeRayView.gameObject.SetActive(false);
            foreach (var meal in happyMealViews) if (meal != null) meal.gameObject.SetActive(false);
            if (chuckyView != null) chuckyView.gameObject.SetActive(false);
            if (effectOverlay != null) effectOverlay.gameObject.SetActive(false);
            activeEventType = null;
            foreach (var beam in rayBeams) if (beam != null) Destroy(beam.gameObject);
            rayBeams.Clear();
            rayExpires.Clear();
            followId = null;
            spectator = false;
            cameraInputPaused = false;
            freeZoom = MinZoom;
            mouseDragging = touchDragging = false;
            lastPinchDistance = 0f;
            Camera main = Camera.main;
            if (main != null) main.transform.position = new Vector3(0f, 0f, -10f);
        }

        /* ----------------------------- map ----------------------------- */

        public void ApplyState(CTTState snapshot)
        {
            if (snapshot == null) return;

            // The map is only sent in a full snapshot (hello / start / /state).
            // Tick snapshots omit it, but they still carry live coin and player
            // positions, so always update actors once we know the map dimensions.
            CTTMap map = snapshot.map;
            if (map != null && map.cols > 0 && map.rows > 0 && !string.IsNullOrEmpty(map.tiles))
            {
                string key = map.cols + "x" + map.rows + ":" + (map.theme ?? "") + ":" + map.tiles;
                if (key != mapKey)
                {
                    mapKey = key;
                    cols = map.cols;
                    rows = map.rows;
                    currentTiles = map.tiles;
                    mapTheme = string.IsNullOrEmpty(map.theme) ? "urban" : map.theme;
                    if (spectator) freeCameraTarget = TileToWorld(cols * 0.5f, rows * 0.5f);
                    RebuildMap();
                }
            }

            if (mapKey.Length == 0) return;
            UpdateCoins(snapshot.coins);
            UpdateFreezeRay(snapshot.freezeRay);
            UpdateHappyMeals(snapshot.happyMeals);
            UpdatePlayers(snapshot.players);
            UpdateEventVisuals(snapshot.activeEvent);
            UpdateEffectOverlay(snapshot);
        }

        private string currentTiles = "";

        private void RebuildMap()
        {
            ReleaseMapAssets();
            if (mapRenderer == null || cols <= 0 || rows <= 0) return;

            mapTexture = CTTDraw.BuildMap(new CTTMap { cols = cols, rows = rows, tiles = currentTiles, theme = mapTheme }, highContrast);
            mapSprite = Sprite.Create(mapTexture,
                new Rect(0, 0, mapTexture.width, mapTexture.height),
                new Vector2(0.5f, 0.5f), pixelsPerTile);
            mapRenderer.sprite = mapSprite;
        }

        private void ReleaseMapAssets()
        {
            if (mapSprite != null) { Destroy(mapSprite); mapSprite = null; }
            if (mapTexture != null) { Destroy(mapTexture); mapTexture = null; }
        }

        /* ----------------------------- actors ----------------------------- */

        private void UpdateCoins(CTTCoin[] coins)
        {
            int needed = coins != null ? coins.Length : 0;
            while (coinViews.Count < needed)
            {
                var go = new GameObject("Coin", typeof(SpriteRenderer));
                go.transform.SetParent(transform, false);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = CTTDraw.Coin();
                sr.sharedMaterial = CTTDraw.SpriteMaterial;
                sr.sortingOrder = 1;
                go.transform.localScale = Vector3.one * 1.6f;
                coinViews.Add(sr);
            }

            for (int i = 0; i < coinViews.Count; i++)
            {
                bool visible = i < needed;
                coinViews[i].gameObject.SetActive(visible);
                if (visible) coinViews[i].transform.position = TileToWorld(coins[i].x, coins[i].y);
            }
        }

        private void EnsureFreezeRaySprite()
        {
            if (freezeRaySprite != null) return;
            // The committed Resources copy is the exact exported PNG; Setup Scene may
            // also wire the source sub-sprite directly. Try both before falling back.
            Sprite[] sprites = Resources.LoadAll<Sprite>("CTTFreezeRay/SPR_FreezeRay");
            if (sprites != null && sprites.Length > 0) freezeRaySprite = sprites[0];
        }

        private void EnsureFrozenSprite()
        {
            if (frozenSprite != null) return;
            Sprite[] sprites = Resources.LoadAll<Sprite>("CTTFreezeRay/SPR_FrozenCharacter_IceCube");
            if (sprites != null && sprites.Length > 0) frozenSprite = sprites[0];
        }

        private void EnsureHappyMealSprite()
        {
            if (happyMealSprite != null) return;
            Sprite[] sprites = Resources.LoadAll<Sprite>("CTTHappyMeal/SPR_HappyMeal");
            if (sprites != null && sprites.Length > 0) happyMealSprite = sprites[0];
        }

        private void UpdateHappyMeals(CTTHappyMeal[] meals)
        {
            EnsureHappyMealSprite();
            int needed = meals != null ? meals.Length : 0;
            while (happyMealViews.Count < needed)
            {
                var go = new GameObject("HappyMeal", typeof(SpriteRenderer));
                go.transform.SetParent(transform, false);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sharedMaterial = CTTDraw.SpriteMaterial;
                sr.sortingOrder = 2;
                happyMealViews.Add(sr);
            }

            bool imported = happyMealSprite != null;
            Sprite drawn = imported ? happyMealSprite : CTTDraw.Shape("square");
            for (int i = 0; i < happyMealViews.Count; i++)
            {
                bool visible = i < needed;
                SpriteRenderer view = happyMealViews[i];
                view.gameObject.SetActive(visible);
                if (!visible) continue;

                if (view.sprite != drawn) view.sprite = drawn;
                view.color = imported ? Color.white : new Color(1f, 0.82f, 0.4f, 1f);

                // The exported PNG is 510x603 at 100 PPU with a (0,0) pivot.
                // Normalise it to ~0.95 tiles wide and centre it on the tile.
                float scale = imported && drawn.bounds.size.x > 0.01f
                    ? 0.95f / drawn.bounds.size.x
                    : 0.95f;
                view.transform.localScale = Vector3.one * scale;
                Vector3 centre = (drawn.bounds.min + drawn.bounds.max) * 0.5f * scale;
                view.transform.position = TileToWorld(meals[i].x, meals[i].y) - centre;
            }
        }

        private void UpdateFreezeRay(CTTFreezeRay item)
        {
            if (item == null)
            {
                if (freezeRayView != null) freezeRayView.gameObject.SetActive(false);
                return;
            }
            EnsureFreezeRaySprite();
            if (freezeRayView == null)
            {
                var go = new GameObject("FreezeRay", typeof(SpriteRenderer));
                go.transform.SetParent(transform, false);
                freezeRayView = go.GetComponent<SpriteRenderer>();
                freezeRayView.sharedMaterial = CTTDraw.SpriteMaterial;
                freezeRayView.sortingOrder = 2;
            }

            bool imported = freezeRaySprite != null;
            Sprite drawn = imported ? freezeRaySprite : CTTDraw.Shape("square");
            if (freezeRayView.sprite != drawn) freezeRayView.sprite = drawn;
            freezeRayView.color = imported ? Color.white : new Color(0.65f, 0.95f, 1f, 1f);

            // The exported PNG is 668x310 at 100 PPU. Normalise it to ~1.25 tiles
            // wide instead of using raw pixels, and centre it despite its (0,0) pivot.
            float scale = imported && drawn.bounds.size.x > 0.01f
                ? 1.25f / drawn.bounds.size.x
                : 1.25f;
            freezeRayView.transform.localScale = Vector3.one * scale;
            Vector3 centre = (drawn.bounds.min + drawn.bounds.max) * 0.5f * scale;
            freezeRayView.transform.position = TileToWorld(item.x, item.y) - centre;
            freezeRayView.gameObject.SetActive(true);
        }

        private void EnsureChuckySprite()
        {
            if (chuckySprite != null) return;
            Sprite[] sprites = Resources.LoadAll<Sprite>("CTTEvents/SPR_ChuckyMurder");
            if (sprites != null && sprites.Length > 0) chuckySprite = sprites[0];
        }

        private void UpdateEventVisuals(CTTActiveEvent evt)
        {
            activeEventType = evt == null ? null : evt.type;
            if (evt == null || evt.type != "chucky")
            {
                if (chuckyView != null) chuckyView.gameObject.SetActive(false);
                return;
            }
            EnsureChuckySprite();
            if (chuckyView == null)
            {
                var go = new GameObject("Chucky", typeof(SpriteRenderer));
                go.transform.SetParent(transform, false);
                chuckyView = go.GetComponent<SpriteRenderer>();
                chuckyView.sharedMaterial = CTTDraw.SpriteMaterial;
                chuckyView.sortingOrder = 6;
            }
            Sprite drawn = chuckySprite != null ? chuckySprite : CTTDraw.Shape("triangle");
            chuckyView.sprite = drawn;
            chuckyView.color = chuckySprite != null ? Color.white : new Color(0.85f, 0.2f, 0.2f, 1f);
            float scale = chuckySprite != null && drawn.bounds.size.x > 0.01f ? 1.1f / drawn.bounds.size.x : 0.9f;
            chuckyView.transform.localScale = Vector3.one * scale;
            Vector3 centre = (drawn.bounds.min + drawn.bounds.max) * 0.5f * scale;
            chuckyView.transform.position = TileToWorld(evt.x, evt.y) - centre;
            chuckyView.gameObject.SetActive(true);
        }

        private void UpdateEffectOverlay(CTTState snapshot)
        {
            Camera cam = Camera.main;
            CTTPlayer me = null;
            if (snapshot.players != null && !string.IsNullOrEmpty(followId))
                foreach (CTTPlayer p in snapshot.players) if (p.id == followId) { me = p; break; }
            bool boost = me != null && me.boosted && !me.eliminated && me.respawnIn <= 0f;
            bool slow = me != null && me.slowed && !me.eliminated && me.respawnIn <= 0f;
            bool quake = snapshot.activeEvent != null && snapshot.activeEvent.type == "earthquake";

            // Boost/venom are player-specific; earthquake tint applies to everyone.
            if (!boost && !slow && !quake)
            {
                if (effectOverlay != null) effectOverlay.gameObject.SetActive(false);
                return;
            }
            if (effectOverlay == null)
            {
                var go = new GameObject("EffectOverlay", typeof(SpriteRenderer));
                go.transform.SetParent(transform, false);
                effectOverlay = go.GetComponent<SpriteRenderer>();
                effectOverlay.sharedMaterial = CTTDraw.SpriteMaterial;
                effectOverlay.sprite = CTTDraw.Shape("square");
                effectOverlay.sortingOrder = 50;
            }

            // Priority: venom (green) > speed boost (yellow) > earthquake (brown tint).
            Color tint;
            if (slow) tint = new Color(0.35f, 1f, 0.35f, 0.18f);
            else if (boost) tint = new Color(1f, 0.92f, 0.2f, 0.18f);
            else tint = new Color(0.7f, 0.45f, 0.2f, 0.12f);
            effectOverlay.color = tint;

            float h = cam != null ? cam.orthographicSize * 2f : 20f;
            float w = h * (cam != null ? cam.aspect : 1.77f);
            effectOverlay.transform.localScale = new Vector3(w + 2f, h + 2f, 1f);
            Vector3 pos = cam != null ? cam.transform.position : Vector3.zero;
            effectOverlay.transform.position = new Vector3(pos.x, pos.y, -0.5f);
            effectOverlay.gameObject.SetActive(true);
        }

        /// <summary>
        /// Draws the same straight ray the engine used for hit detection. The beam
        /// fades out locally; it never changes who was frozen.
        /// </summary>
        public void PlayRayEffects(CTTEvent[] events)
        {
            if (events == null || mapKey.Length == 0) return;
            foreach (CTTEvent evt in events)
            {
                if (evt == null || evt.type != "freezeRay") continue;
                float dx = evt.facingX;
                float dy = -evt.facingY; // tile Y grows downwards, world Y upwards
                float size = Mathf.Sqrt(dx * dx + dy * dy);
                if (size < 0.001f) continue;
                dx /= size;
                dy /= size;

                var go = new GameObject("FreezeRayBeam", typeof(SpriteRenderer));
                go.transform.SetParent(transform, false);
                var beam = go.GetComponent<SpriteRenderer>();
                beam.sharedMaterial = CTTDraw.SpriteMaterial;
                beam.sprite = CTTDraw.Shape("square");
                beam.color = new Color(0.65f, 0.95f, 1f, 0.8f);
                beam.sortingOrder = 5;
                go.transform.position = TileToWorld(evt.x, evt.y) +
                    new Vector3(dx * P2PConfig.FreezeRayLength * 0.5f,
                        dy * P2PConfig.FreezeRayLength * 0.5f, -0.01f);
                go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dy, dx) * Mathf.Rad2Deg);
                go.transform.localScale = new Vector3(P2PConfig.FreezeRayLength, 0.09f, 1f);
                rayBeams.Add(beam);
                rayExpires.Add(Time.unscaledTime + RayLife);
            }
        }

        private void UpdatePlayers(CTTPlayer[] snapshotPlayers)
        {
            var seen = new HashSet<string>();
            foreach (CTTPlayer p in snapshotPlayers ?? System.Array.Empty<CTTPlayer>())
            {
                seen.Add(p.id);
                if (!players.TryGetValue(p.id, out PlayerView view))
                {
                    view = CreatePlayerView(p);
                    players[p.id] = view;
                }

                // Repaint before the visibility check: a family changed while a
                // player was eliminated must still be applied on respawn.
                Sprite sprite = CTTCharacterCatalog.SpriteForRole(familyIds, p.role);
                if (familiesDirty || sprite != view.sprite)
                {
                    view.sprite = sprite;
                    ApplyActorSprite(view, sprite, CTTConfig.ColorOf(p.role, highContrast));
                }
                else if (sprite == null)
                {
                    view.body.color = CTTConfig.ColorOf(p.role, highContrast);
                }

                view.root.SetActive(!p.eliminated && p.respawnIn <= 0f);
                if (!view.root.activeSelf) continue;

                view.root.transform.position = TileToWorld(p.x, p.y);

                // The exported ice cube sits directly over the character sprite.
                if (view.frozen != null) view.frozen.SetActive(p.frozen);

                // Happy Meal boost marker: a small gold badge above the actor.
                if (view.boost != null) view.boost.SetActive(p.boosted);

                // A thin white silhouette frame is the only marker for the local player.
                view.outline.gameObject.SetActive(p.id == followId);
            }

            var stale = new List<string>();
            foreach (var pair in players) if (!seen.Contains(pair.Key)) stale.Add(pair.Key);
            foreach (string id in stale)
            {
                if (players[id].root != null) Destroy(players[id].root);
                players.Remove(id);
            }
            familiesDirty = false;
        }

        private PlayerView CreatePlayerView(CTTPlayer p)
        {
            var root = new GameObject("Player " + p.name);
            root.transform.SetParent(transform, false);
            root.transform.localScale = Vector3.one * 1.5f;

            var outlineObject = new GameObject("Outline", typeof(SpriteRenderer));
            outlineObject.transform.SetParent(root.transform, false);
            var outline = outlineObject.GetComponent<SpriteRenderer>();
            outline.sharedMaterial = CTTDraw.SpriteMaterial;
            outline.sortingOrder = 2;
            outline.color = Color.white;
            outline.gameObject.SetActive(false);

            var bodyObject = new GameObject("Body", typeof(SpriteRenderer));
            bodyObject.transform.SetParent(root.transform, false);
            var body = bodyObject.GetComponent<SpriteRenderer>();
            body.sharedMaterial = CTTDraw.SpriteMaterial;
            body.sortingOrder = 3;

            var frozenObject = new GameObject("Frozen", typeof(SpriteRenderer));
            frozenObject.transform.SetParent(root.transform, false);
            var frozenRenderer = frozenObject.GetComponent<SpriteRenderer>();
            frozenRenderer.sharedMaterial = CTTDraw.SpriteMaterial;
            frozenRenderer.sprite = CTTDraw.Shape("square");
            frozenRenderer.color = new Color(0.65f, 0.95f, 1f, 0.5f);
            frozenRenderer.sortingOrder = 4;
            frozenObject.transform.localScale = Vector3.one * 0.32f;
            frozenObject.SetActive(false);

            var boostObject = new GameObject("Boost", typeof(SpriteRenderer));
            boostObject.transform.SetParent(root.transform, false);
            var boostRenderer = boostObject.GetComponent<SpriteRenderer>();
            boostRenderer.sharedMaterial = CTTDraw.SpriteMaterial;
            boostRenderer.sprite = CTTDraw.Shape("square");
            boostRenderer.color = new Color(1f, 0.82f, 0.4f, 0.85f);
            boostRenderer.sortingOrder = 4;
            boostObject.transform.localScale = Vector3.one * 0.14f;
            boostObject.transform.localPosition = new Vector3(0f, 0.62f, -0.03f);
            boostObject.SetActive(false);

            var view = new PlayerView
            {
                root = root, body = body, outline = outline, frozen = frozenObject,
                boost = boostObject,
            };
            ApplyActorSprite(view, CTTCharacterCatalog.SpriteForRole(familyIds, p.role),
                CTTConfig.ColorOf(p.role, highContrast));
            return view;
        }

        /// <summary>
        /// Uses the imported portrait sprites in the world. The PNGs are tall, so
        /// scale them to a roughly one-tile-high actor; the old square remains the
        /// fallback when a sprite is missing. The white silhouette is the local frame.
        /// </summary>
        private void ApplyActorSprite(PlayerView view, Sprite sprite, Color fallback)
        {
            if (view == null || view.body == null || view.outline == null) return;

            Sprite drawn = sprite != null ? sprite : CTTDraw.Shape("square");
            view.sprite = sprite;
            view.body.sprite = drawn;
            view.outline.sprite = drawn;
            view.body.color = sprite != null ? Color.white : fallback;
            view.outline.color = Color.white;

            float height = sprite != null ? sprite.bounds.size.y : 0.48f;
            float scale = sprite != null
                ? Mathf.Clamp(1.3f / Mathf.Max(0.01f, height * 1.5f), 0.05f, 4f)
                : 1f;
            view.body.transform.localScale = Vector3.one * scale;
            view.outline.transform.localScale = Vector3.one * scale * 1.12f;
            ApplyFrozenSprite(view);
        }

        /// <summary>
        /// Centres the exported ice cube over the actor. The cube is slightly taller
        /// than the character so it reads as a covering block, not a floating square.
        /// </summary>
        private void ApplyFrozenSprite(PlayerView view)
        {
            if (view == null || view.frozen == null) return;
            EnsureFrozenSprite();
            SpriteRenderer renderer = view.frozen.GetComponent<SpriteRenderer>();
            if (renderer == null) return;

            bool imported = frozenSprite != null;
            renderer.sprite = imported ? frozenSprite : CTTDraw.Shape("square");
            renderer.color = imported ? Color.white : new Color(0.65f, 0.95f, 1f, 0.5f);

            float height = imported ? frozenSprite.bounds.size.y : 0.32f;
            float scale = imported
                ? Mathf.Clamp(1.5f / Mathf.Max(0.01f, height * 1.5f), 0.05f, 4f)
                : 1f;
            view.frozen.transform.localScale = Vector3.one * scale;
            Vector2 centre = imported ? (Vector2)frozenSprite.bounds.center * scale : Vector2.zero;
            view.frozen.transform.localPosition = new Vector3(-centre.x, -centre.y, -0.02f);
        }

        /* ----------------------------- camera ----------------------------- */

        private Vector3 TileToWorld(float x, float y) =>
            new Vector3(x - (cols - 1) * 0.5f, (rows - 1) * 0.5f - y, 0f);

        /// <summary>Free-look controls, only active while spectating.</summary>
        private void Update()
        {
            for (int i = rayBeams.Count - 1; i >= 0; i--)
            {
                float left = rayExpires[i] - Time.unscaledTime;
                if (left <= 0f)
                {
                    if (rayBeams[i] != null) Destroy(rayBeams[i].gameObject);
                    rayBeams.RemoveAt(i);
                    rayExpires.RemoveAt(i);
                    continue;
                }
                Color c = rayBeams[i].color;
                c.a = 0.8f * (left / RayLife);
                rayBeams[i].color = c;
            }

            if (!spectator || cameraInputPaused) return;
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                Vector2 pan = Vector2.zero;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) pan.x -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) pan.x += 1f;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) pan.y += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) pan.y -= 1f;
                if (pan.sqrMagnitude > 0f)
                    freeCameraTarget += new Vector3(pan.x, pan.y, 0f).normalized * (9f * dt / freeZoom);

                if (keyboard.equalsKey.isPressed || keyboard.numpadPlusKey.isPressed) freeZoom += dt;
                if (keyboard.minusKey.isPressed || keyboard.numpadMinusKey.isPressed) freeZoom -= dt;
                if (keyboard.rKey.wasPressedThisFrame || keyboard.homeKey.wasPressedThisFrame)
                {
                    freeZoom = MinZoom;
                    freeCameraTarget = TileToWorld(cols * 0.5f, rows * 0.5f);
                }
                freeZoom = Mathf.Clamp(freeZoom, MinZoom, MaxZoom);
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                    freeZoom = Mathf.Clamp(freeZoom + scroll * 0.0015f, MinZoom, MaxZoom);

                Vector2 position = mouse.position.ReadValue();
                if (mouse.leftButton.isPressed)
                {
                    if (!mouseDragging) { mouseDragging = true; lastMouse = position; }
                    else { ApplyDrag(position - lastMouse); lastMouse = position; }
                }
                else mouseDragging = false;
            }

            Touchscreen touch = Touchscreen.current;
            if (touch != null)
            {
                Vector2 first = default;
                Vector2 second = default;
                int count = 0;
                foreach (var control in touch.touches)
                {
                    if (!control.press.isPressed) continue;
                    if (count == 0) first = control.position.ReadValue();
                    else if (count == 1) second = control.position.ReadValue();
                    count++;
                    if (count >= 2) break;
                }

                if (count >= 2)
                {
                    float distance = Vector2.Distance(first, second);
                    if (lastPinchDistance > 0f)
                        freeZoom = Mathf.Clamp(
                            freeZoom * (distance / Mathf.Max(1f, lastPinchDistance)), MinZoom, MaxZoom);
                    lastPinchDistance = distance;
                    touchDragging = false;
                }
                else
                {
                    lastPinchDistance = 0f;
                    if (count == 1)
                    {
                        if (!touchDragging) { touchDragging = true; lastTouch = first; }
                        else { ApplyDrag(first - lastTouch); lastTouch = first; }
                    }
                    else touchDragging = false;
                }
            }
        }

        private void ApplyDrag(Vector2 deltaPixels)
        {
            Camera main = Camera.main;
            if (main == null || deltaPixels.sqrMagnitude < 0.01f) return;
            float unitsPerPixel = (2f * main.orthographicSize) / Mathf.Max(1f, Screen.height);
            freeCameraTarget -= new Vector3(deltaPixels.x * unitsPerPixel, deltaPixels.y * unitsPerPixel, 0f);
        }

        private void LateUpdate()
        {
            Camera main = Camera.main;
            if (main == null) return;

            main.orthographic = true;
            float baseSize = spectator ? cameraSize / freeZoom : cameraSize;
            bool quake = activeEventType == "earthquake";
            if (quake)
            {
                // Gentle vision difficulty during earthquake: tiny zoom wobble + camera shake.
                baseSize *= 1f + (Mathf.PerlinNoise(Time.unscaledTime * 2.2f, 0.3f) - 0.5f) * 0.03f;
            }
            main.orthographicSize = baseSize;

            Vector3 target;
            if (spectator)
            {
                target = freeCameraTarget;
            }
            else
            {
                target = Vector3.zero;
                if (!string.IsNullOrEmpty(followId) && players.TryGetValue(followId, out PlayerView view)
                    && view.root != null)
                {
                    target = view.root.transform.position;
                }
            }

            // Ghost/follow cameras share this outer-wall-only bound: inner wall
            // tiles never clip the view, the solid map border always does.
            float halfH = main.orthographicSize;
            float halfW = halfH * main.aspect;
            float limitX = Mathf.Max(0f, cols * 0.5f - halfW);
            float limitY = Mathf.Max(0f, rows * 0.5f - halfH);
            target.x = Mathf.Clamp(target.x, -limitX, limitX);
            target.y = Mathf.Clamp(target.y, -limitY, limitY);

            Vector3 current = main.transform.position;
            Vector3 next = Vector3.Lerp(current, new Vector3(target.x, target.y, current.z),
                1f - Mathf.Exp(-cameraSmoothing * Time.unscaledDeltaTime));

            if (quake)
            {
                // Mild shake only while earthquake event is active.
                float t = Time.unscaledTime * 18f;
                float shake = 0.10f;
                next.x += (Mathf.PerlinNoise(t, 1.7f) - 0.5f) * 2f * shake;
                next.y += (Mathf.PerlinNoise(2.3f, t) - 0.5f) * 2f * shake;
            }
            main.transform.position = next;

            if (effectOverlay != null && effectOverlay.gameObject.activeSelf)
            {
                float h = main.orthographicSize * 2f;
                float w = h * main.aspect;
                effectOverlay.transform.localScale = new Vector3(w + 2f, h + 2f, 1f);
                Vector3 p = main.transform.position;
                effectOverlay.transform.position = new Vector3(p.x, p.y, -0.5f);
            }
        }
    }
}
