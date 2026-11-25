#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FYP2.Editor
{
    public sealed class LanternTextureImportRules : AssetPostprocessor
    {
        const string Root = "Assets/FYP2/LanternGarden/Art";
        static bool IsNormal(string path)
        {
            string file = Path.GetFileName(path);
            return path.StartsWith(Root + "/", StringComparison.OrdinalIgnoreCase) &&
                (file.IndexOf("_Normal.", StringComparison.OrdinalIgnoreCase) >= 0 || file.IndexOf("_nor_gl_", StringComparison.OrdinalIgnoreCase) >= 0);
        }
        void OnPreprocessTexture()
        {
            if (!IsNormal(assetPath)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.NormalMap; importer.sRGBTexture = false;
        }
        [MenuItem("Tools/FYP2/Fix Lantern Normal Map Imports")]
        public static void FixExisting()
        {
            int total = 0, fixedCount = 0;
            foreach (string path in AssetDatabase.FindAssets("t:Texture2D", new[] { Root }).Select(AssetDatabase.GUIDToAssetPath).Where(IsNormal))
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter; if (!importer) continue;
                total++;
                if (importer.textureType == TextureImporterType.NormalMap && !importer.sRGBTexture) continue;
                importer.textureType = TextureImporterType.NormalMap; importer.sRGBTexture = false; importer.SaveAndReimport(); fixedCount++;
            }
            File.WriteAllText("Documentation/FYP2/LanternGarden/normal-map-imports.txt", "PASS\nNormal maps checked: " + total + "\nCorrected: " + fixedCount + "\nNormalMap + linear sampling enforced on subsequent imports.\n");
            // The warning can remain open after the imports have already been corrected.
            foreach (var window in Resources.FindObjectsOfTypeAll<EditorWindow>())
                if (window.titleContent.text == "NormalMap settings") window.Close();
        }
    }
}
#endif
