#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace HuluQiankun.Editor
{
    /// <summary>
    /// Prebuild SpriteAtlas V2 manager (manage-sprite-atlas skill & Unity 7000 SpriteAtlasImporter API compliant):
    /// - Enforces EditorSettings.spritePackerMode = SpriteAtlasV2.
    /// - Packs core UI / Logo / Item icons into Assets/Generated/Atlas_UI_Core.spriteatlasv2
    ///   with padding=4, tightPacking=false (safe for 9-slice UI), mipmaps=false, and WebGL ASTC overrides.
    /// </summary>
    public sealed class HuliSpriteAtlasBuilder : IPreprocessBuildWithReport
    {
        private const string AtlasPath = "Assets/Generated/Atlas_UI_Core.spriteatlasv2";

        public int callbackOrder => 10;

        public void OnPreprocessBuild(BuildReport report)
        {
            BuildCoreUiSpriteAtlasV2();
        }

        [MenuItem("葫里乾坤/4. 重建 UI SpriteAtlas V2 合批图集")]
        public static void BuildCoreUiSpriteAtlasV2()
        {
            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
            Directory.CreateDirectory("Assets/Generated");

            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlasAsset>(AtlasPath);
            bool created = false;
            if (atlas == null)
            {
                atlas = new SpriteAtlasAsset();
                created = true;
            }

            var packFolders = new List<Object>();
            foreach (var folder in new[]
            {
                "Assets/Art/delivery/ui",
                "Assets/Art/delivery/logo",
                "Assets/Art/delivery/items"
            })
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                var folderObj = AssetDatabase.LoadAssetAtPath<DefaultAsset>(folder);
                if (folderObj != null) packFolders.Add(folderObj);
            }

            if (packFolders.Count > 0)
            {
                atlas.Add(packFolders.ToArray());
            }

            SpriteAtlasAsset.Save(atlas, AtlasPath);
            AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(AtlasPath) is SpriteAtlasImporter importer)
            {
                importer.packingSettings = new SpriteAtlasPackingSettings
                {
                    blockOffset = 1,
                    padding = 4,
                    enableRotation = false,
                    enableTightPacking = false,
                    enableAlphaDilation = true
                };
                importer.textureSettings = new SpriteAtlasTextureSettings
                {
                    readable = false,
                    generateMipMaps = false,
                    sRGB = true,
                    filterMode = FilterMode.Bilinear,
                    anisoLevel = 1
                };
                importer.SetPlatformSettings(new TextureImporterPlatformSettings
                {
                    name = "DefaultTexturePlatform",
                    maxTextureSize = 2048,
                    format = TextureImporterFormat.Automatic,
                    textureCompression = TextureImporterCompression.Compressed,
                    overridden = false
                });
                importer.SetPlatformSettings(new TextureImporterPlatformSettings
                {
                    name = "WebGL",
                    maxTextureSize = 2048,
                    format = TextureImporterFormat.ASTC_6x6,
                    textureCompression = TextureImporterCompression.Compressed,
                    compressionQuality = 50,
                    overridden = true
                });
                importer.SaveAndReimport();
            }

            Debug.Log($"[葫里乾坤] SpriteAtlas V2 {(created ? "创建" : "更新")}完成: {AtlasPath} (folders={packFolders.Count})");
        }
    }
}
#endif
