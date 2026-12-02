using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace CatchTheTroublemaker.Editor
{
    /// <summary>
    /// Wires the scene objects used by the game: a GameManager plus the network, UI,
    /// world and input managers, an EventSystem and an orthographic camera.
    /// It works both on the currently open scene and on SampleScene in batch mode.
    /// Run from Tools > Catch the Troublemaker > Setup Scene.
    /// </summary>
    public static class CttSceneSetup
    {
        public const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private const string MenuClip = "Assets/Audio/Music/Menu&LobbyMusic_ICanFeelItComing.mp3";
        private const string MatchClip = "Assets/Audio/Music/MatchMusic_BigRock.mp3";
        // The two exported files were named the other way round: the file called
        // SFX_ButtonPress contains the hover sound and vice versa. Keep the semantic
        // GameManager fields and point them at the correct files.
        private const string HoverSfx = "Assets/Audio/Sound/SFX_ButtonPress.wav";
        private const string PressSfx = "Assets/Audio/Sound/SFX_ButtonHover.wav";
        private const string CoinSfx = "Assets/Audio/Sound/SFX_CoinPickup.mp3";
        private const string UiFontPath = "Assets/Fonts/DK_Black_Bamboo.ttf";

        [MenuItem("Tools/Catch the Troublemaker/Reset Connection Settings")]
        public static void ResetConnectionSettings()
        {
            string old = PlayerPrefs.GetString(CTTConfig.PlayerPrefKey, CTTConfig.DefaultServer);
            PlayerPrefs.DeleteKey(CTTConfig.PlayerPrefKey);
            PlayerPrefs.DeleteKey("ctt_code");
            PlayerPrefs.DeleteKey("ctt_playerId");
            PlayerPrefs.Save();
            Debug.Log("[CTT] Cleared saved server URL (" + old + ") and room session. Press Play again.");
        }

        [MenuItem("Tools/Catch the Troublemaker/Setup Scene")]
        public static void Build()
        {
            var active = EditorSceneManager.GetActiveScene();
            var scene = active.IsValid() && !string.IsNullOrEmpty(active.path)
                && Object.FindFirstObjectByType<GameManager>() != null
                ? active
                : EditorSceneManager.OpenScene(ScenePath);

            Setup(scene);
        }

        private static void Setup(UnityEngine.SceneManagement.Scene scene)
        {
            // Make the runtime item copies available before wiring the scene.
            CTTFreezeRayCatalogBuilder.Rebuild();
            CTTHappyMealCatalogBuilder.Rebuild();
            ConfigureCamera();
            ConfigureEventSystem();

            GameManager manager = FindOrCreate<GameManager>("Game Manager");
            NetworkManager network = FindExisting<NetworkManager>() ??
                                     Ensure<NetworkManager>(Child(manager.transform, "Network"));
            UIManager ui = FindExisting<UIManager>() ??
                           Ensure<UIManager>(Child(manager.transform, "UI"));
            BoardRenderer board = FindExisting<BoardRenderer>() ??
                                  Ensure<BoardRenderer>(Child(manager.transform, "World"));
            PlayerController input = FindExisting<PlayerController>() ??
                                     Ensure<PlayerController>(Child(manager.transform, "Input"));

            // The transport helpers must live on the same object as NetworkManager.
            Ensure<CTTApi>(network.gameObject);
            Ensure<CttSseClient>(network.gameObject);

            manager.network = network;
            manager.ui = ui;
            manager.board = board;
            manager.playerInput = input;

            ui.uiFont = AssetDatabase.LoadAssetAtPath<Font>(UiFontPath);
            if (ui.uiFont == null)
                Debug.LogWarning("[CTT] Display font missing: " + UiFontPath);
            EditorUtility.SetDirty(ui);

            ConfigureMusic(manager);

            manager.hoverClip = AssetDatabase.LoadAssetAtPath<AudioClip>(HoverSfx);
            manager.pressClip = AssetDatabase.LoadAssetAtPath<AudioClip>(PressSfx);
            manager.coinClip = AssetDatabase.LoadAssetAtPath<AudioClip>(CoinSfx);
            if (manager.hoverClip == null || manager.pressClip == null || manager.coinClip == null)
                Debug.LogWarning("[CTT] Some SFX clips are missing in Assets/Audio/Sound.");

            // Point the in-game item, ice overlay and alternating shots at the exact
            // exported files. Resources copies stay only as a fallback for hand-built scenes.
            board.freezeRaySprite = CTTFreezeRayCatalogBuilder.LoadSprite();
            board.frozenSprite = CTTFreezeRayCatalogBuilder.LoadFrozenSprite();
            manager.freezeClips = CTTFreezeRayCatalogBuilder.LoadClips();
            if (board.freezeRaySprite == null || board.frozenSprite == null ||
                manager.freezeClips == null || manager.freezeClips.Length != 2 ||
                manager.freezeClips[0] == null || manager.freezeClips[1] == null)
                Debug.LogWarning("[CTT] Freeze Ray sprite, ice cube or one of its two SFX clips is missing.");

            AudioClip mealClip = CTTHappyMealCatalogBuilder.LoadClip();
            board.happyMealSprite = CTTHappyMealCatalogBuilder.LoadSprite();
            manager.happyMealClips = mealClip == null
                ? System.Array.Empty<AudioClip>()
                : new[] { mealClip };
            if (board.happyMealSprite == null || mealClip == null)
                Debug.LogWarning("[CTT] Happy Meal sprite or SFX is missing.");

            EditorUtility.SetDirty(manager);
            EditorUtility.SetDirty(board);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[CTT] Scene setup complete: GameManager + Network/UI/World/Input wired (" + scene.path + ").");
        }

        private static void ConfigureMusic(GameManager manager)
        {
            Transform root = Child(manager.transform, "Music").transform;
            manager.menuMusic = WireMusic(root, "MenuMusic", MenuClip);
            manager.matchMusic = WireMusic(root, "MatchMusic", MatchClip);
        }

        private static AudioSource WireMusic(Transform root, string name, string clipPath)
        {
            GameObject go = Child(root, name);
            AudioSource source = Ensure<AudioSource>(go);
            source.loop = true;
            source.playOnAwake = false;
            source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
            if (source.clip == null)
                Debug.LogWarning("[CTT] Missing music clip: " + clipPath);
            EditorUtility.SetDirty(source);
            return source;
        }

        private static void ConfigureCamera()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                go.tag = "MainCamera";
                camera = go.GetComponent<Camera>();
            }
            camera.orthographic = true;
            camera.orthographicSize = 7.5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = CTTConfig.Parse("#10152f");
            camera.transform.position = new Vector3(0f, 0f, -10f);
        }

        private static void ConfigureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        private static GameObject Child(Transform parent, string name)
        {
            foreach (Transform child in parent)
                if (child.name == name) return child.gameObject;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static T FindExisting<T>() where T : Component => Object.FindFirstObjectByType<T>();

        private static T FindOrCreate<T>(string name) where T : Component
        {
            T found = FindExisting<T>();
            if (found != null) return found;
            return new GameObject(name).AddComponent<T>();
        }

        private static T Ensure<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }
    }
}
