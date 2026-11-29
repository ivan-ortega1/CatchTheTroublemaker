using UnityEditor;
using UnityEngine;

namespace CatchTheTroublemaker.Editor
{
    /// <summary>
    /// The exact exported item PNG, frozen-character ice PNG and both MP3s are
    /// committed under Resources/CTTFreezeRay so player builds always load them at
    /// runtime. This tool can recreate those copies from Assets/Sprites and
    /// Assets/Audio if they are deleted.
    /// </summary>
    public static class CTTFreezeRayCatalogBuilder
    {
        public const string SpriteSource = "Assets/Sprites/Items/SPR_FreezeRay.png";
        public const string FrozenSpriteSource = "Assets/Sprites/Effects/SPR_FrozenCharacter_IceCube.png";
        public const string AudioSourceFolder = "Assets/Audio/Items/FreezeRay";
        private const string ResourceFolder = "Assets/Resources/CTTFreezeRay";
        public static readonly string[] Sounds =
        {
            "FreezeRay_SFX_01.mp3",
            "FreezeRay_SFX_02.mp3",
        };

        /// <summary>The PNGs are imported as sliced sprites, so pick the first sub-sprite.</summary>
        public static Sprite LoadSprite()
        {
            return FirstSprite(SpriteSource);
        }

        /// <summary>The ice cube drawn over a frozen character.</summary>
        public static Sprite LoadFrozenSprite()
        {
            return FirstSprite(FrozenSpriteSource);
        }

        private static Sprite FirstSprite(string path)
        {
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is Sprite sprite) return sprite;
            Debug.LogWarning("[CTT] No sprite found in " + path);
            return null;
        }

        /// <summary>The two exported clips, in the order they should alternate.</summary>
        public static AudioClip[] LoadClips()
        {
            var clips = new AudioClip[Sounds.Length];
            for (int i = 0; i < Sounds.Length; i++)
            {
                string path = AudioSourceFolder + "/" + Sounds[i];
                clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clips[i] == null) Debug.LogWarning("[CTT] Missing Freeze Ray SFX: " + path);
            }
            return clips;
        }

        [MenuItem("Tools/Catch the Troublemaker/Rebuild Freeze Ray Assets")]
        public static void Rebuild()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder(ResourceFolder))
                AssetDatabase.CreateFolder("Assets/Resources", "CTTFreezeRay");

            Copy(SpriteSource, ResourceFolder + "/SPR_FreezeRay.png");
            Copy(FrozenSpriteSource, ResourceFolder + "/SPR_FrozenCharacter_IceCube.png");
            foreach (string sound in Sounds)
                Copy(AudioSourceFolder + "/" + sound, ResourceFolder + "/" + sound);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[CTT] Freeze Ray, ice cube and " + Sounds.Length
                      + " SFX clips are available under Resources.");
        }

        /// <summary>Existing copies are left untouched so local edits are not overwritten.</summary>
        private static void Copy(string source, string target)
        {
            if (AssetDatabase.LoadMainAssetAtPath(target) != null) return;
            if (AssetDatabase.LoadMainAssetAtPath(source) == null)
                Debug.LogWarning("[CTT] Missing source asset: " + source);
            else if (!AssetDatabase.CopyAsset(source, target))
                Debug.LogWarning("[CTT] Could not copy " + source + " to " + target);
        }
    }
}
