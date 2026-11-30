using UnityEditor;
using UnityEngine;

namespace CatchTheTroublemaker.Editor
{
    /// <summary>
    /// The exact exported Happy Meal PNG and MP3 are committed under
    /// Resources/CTTHappyMeal so player builds always load them at runtime.
    /// This tool can recreate those copies from Assets/Sprites and Assets/Audio
    /// if they are deleted.
    /// </summary>
    public static class CTTHappyMealCatalogBuilder
    {
        public const string SpriteSource = "Assets/Sprites/Items/SPR_HappyMeal.png";
        public const string AudioSource = "Assets/Audio/Items/SFX_HappyMeal.mp3";
        private const string ResourceFolder = "Assets/Resources/CTTHappyMeal";

        /// <summary>The PNG is imported as a sliced sprite, so pick the first sub-sprite.</summary>
        public static Sprite LoadSprite()
        {
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(SpriteSource))
                if (asset is Sprite sprite) return sprite;
            Debug.LogWarning("[CTT] No sprite found in " + SpriteSource);
            return null;
        }

        /// <summary>The single exported pickup clip.</summary>
        public static AudioClip LoadClip()
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioSource);
            if (clip == null) Debug.LogWarning("[CTT] Missing Happy Meal SFX: " + AudioSource);
            return clip;
        }

        [MenuItem("Tools/Catch the Troublemaker/Rebuild Happy Meal Assets")]
        public static void Rebuild()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder(ResourceFolder))
                AssetDatabase.CreateFolder("Assets/Resources", "CTTHappyMeal");

            Copy(SpriteSource, ResourceFolder + "/SPR_HappyMeal.png");
            Copy(AudioSource, ResourceFolder + "/SFX_HappyMeal.mp3");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[CTT] Happy Meal sprite and SFX are available under Resources.");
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
