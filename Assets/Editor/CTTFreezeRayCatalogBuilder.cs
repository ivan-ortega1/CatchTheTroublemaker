using UnityEditor;
using UnityEngine;

namespace CatchTheTroublemaker.Editor
{
    /// <summary>
    /// Runtime code cannot read Assets/Sprites or Assets/Audio directly, so mirror the
    /// exported Freeze Ray art and both SFX clips under Resources. Run from
    /// Tools > Catch the Troublemaker > Rebuild Freeze Ray Assets, or use Setup Scene.
    /// </summary>
    public static class CTTFreezeRayCatalogBuilder
    {
        private const string SpriteSource = "Assets/Sprites/Items/SPR_FreezeRay.png";
        private const string AudioSourceFolder = "Assets/Audio/Items/FreezeRay";
        private const string ResourceFolder = "Assets/Resources/CTTFreezeRay";
        private static readonly string[] Sounds =
        {
            "FreezeRay_SFX_01.mp3",
            "FreezeRay_SFX_02.mp3",
        };

        [MenuItem("Tools/Catch the Troublemaker/Rebuild Freeze Ray Assets")]
        public static void Rebuild()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder(ResourceFolder))
                AssetDatabase.CreateFolder("Assets/Resources", "CTTFreezeRay");

            Copy(SpriteSource, ResourceFolder + "/SPR_FreezeRay.png");
            foreach (string sound in Sounds)
                Copy(AudioSourceFolder + "/" + sound, ResourceFolder + "/" + sound);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[CTT] Freeze Ray sprite and " + Sounds.Length + " SFX clips are available under Resources.");
        }

        /// <summary>Existing copies are left untouched so local edits are not overwritten.</summary>
        private static void Copy(string source, string target)
        {
            if (AssetDatabase.LoadMainAssetAtPath(target) != null) return;
            if (AssetDatabase.LoadMainAssetAtPath(source) == null)
                Debug.LogWarning("[CTT] Missing Freeze Ray source asset: " + source);
            else if (!AssetDatabase.CopyAsset(source, target))
                Debug.LogWarning("[CTT] Could not copy " + source + " to " + target);
        }
    }
}
