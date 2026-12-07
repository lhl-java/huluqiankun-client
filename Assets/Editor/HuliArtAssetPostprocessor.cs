#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace HuluQiankun.Editor
{
    /// <summary>
    /// Automatically applies 《葫里乾坤》 resource-specification & unity-import-guide rules
    /// whenever formal runtime PNGs are imported under Assets/Art/:
    /// - 640x640 character action atlases: PPU=180, foot pivot (0.5, 0.15625), 644px stride Multiple slicing
    /// - VFX atlases: center pivot (0.5, 0.5), Multiple slicing
    /// - Nine-slice buttons/panels: exact Left/Bottom/Right/Top borders
    /// - Multi-platform compression: WebGL DXT5, Android/iOS/HarmonyOS ASTC 6x6
    /// </summary>
    public sealed class HuliArtAssetPostprocessor : AssetPostprocessor
    {
        private const float CharacterFootPivotX = 0.5f;
        private const float CharacterFootPivotY = 0.15625f; // 1 - 540/640

        private static readonly Dictionary<string, Vector4> ExactBorders = new Dictionary<string, Vector4>
        {
            ["button-primary-normal.png"] = new Vector4(224, 64, 224, 64),
            ["button-primary-pressed.png"] = new Vector4(224, 64, 224, 64),
            ["button-primary-selected.png"] = new Vector4(224, 64, 224, 64),
            ["button-primary-disabled.png"] = new Vector4(224, 64, 224, 64),
            ["panel-main-blank.png"] = new Vector4(160, 176, 160, 160)
        };

        private void OnPreprocessTexture()
        {
            string p = assetPath.Replace("\\", "/");
            if (!p.StartsWith("Assets/Art/")) return;

            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.sRGBTexture = true;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;

            if (p.Contains("/animations/") && p.EndsWith("/atlas.png"))
            {
                settings.spriteMode = (int)SpriteImportMode.Multiple;
                settings.spritePixelsPerUnit = 180f;
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(CharacterFootPivotX, CharacterFootPivotY);
                ti.maxTextureSize = 2048;
            }
            else if ((p.Contains("/effects/") || p.Contains("/fx/")) && p.EndsWith("atlas.png"))
            {
                settings.spriteMode = (int)SpriteImportMode.Multiple;
                settings.spritePixelsPerUnit = 100f;
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spritePivot = new Vector2(0.5f, 0.5f);
                ti.maxTextureSize = 2048;
            }
            else
            {
                settings.spriteMode = (int)SpriteImportMode.Single;
                settings.spritePixelsPerUnit = 100f;
                string fileName = Path.GetFileName(p);
                if (ExactBorders.TryGetValue(fileName, out var border))
                {
                    settings.spriteBorder = border;
                }
                ti.maxTextureSize = p.Contains("/scenes/") ? 2048 : 1024;
            }

            ti.SetTextureSettings(settings);

            int maxSz = p.EndsWith("/atlas.png") || p.Contains("/scenes/") ? 2048 : 1024;
            ApplyPlatform(ti, "WebGL", maxSz, TextureImporterFormat.DXT5);
            ApplyPlatform(ti, "Android", maxSz, TextureImporterFormat.ASTC_6x6);
            ApplyPlatform(ti, "iPhone", maxSz, TextureImporterFormat.ASTC_6x6);
#if UNITY_OPENHARMONY
            ApplyPlatform(ti, "OpenHarmony", maxSz, TextureImporterFormat.ASTC_6x6);
#endif
        }

        private static void ApplyPlatform(TextureImporter ti, string platform, int maxSize, TextureImporterFormat fmt)
        {
            var ps = ti.GetPlatformTextureSettings(platform);
            ps.overridden = true;
            ps.maxTextureSize = maxSize;
            ps.format = fmt;
            ps.compressionQuality = 50;
            ti.SetPlatformTextureSettings(ps);
        }

        public static void SliceCharacterAtlasIfNeeded(string assetPath)
        {
            var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) return;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (tex == null) return;

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(ti);
            if (dp == null) return;
            dp.InitSpriteEditorDataProvider();

            // Character atlases use 640px fixed cell, 644px stride (2px outer pad, 4px inter-cell gap):
            // 1288x1288 -> 2x2 (4 frames), 1932x1288 -> 3x2 (6 frames)
            const int cell = 640;
            const int stride = 644;
            const int pad = 2;
            int cols = Mathf.Max(1, tex.width / stride);
            int rows = Mathf.Max(1, tex.height / stride);
            var existing = dp.GetSpriteRects();
            if (existing != null && existing.Length == cols * rows) return;

            var rects = new List<SpriteRect>(cols * rows);
            int idx = 0;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int x = pad + c * stride;
                    int yTop = pad + r * stride;
                    int yUnity = tex.height - yTop - cell;
                    if (x + cell > tex.width || yUnity < 0) continue;
                    rects.Add(new SpriteRect
                    {
                        name = $"frame_{idx:00}",
                        spriteID = GUID.Generate(),
                        rect = new Rect(x, yUnity, cell, cell),
                        alignment = SpriteAlignment.Custom,
                        pivot = new Vector2(CharacterFootPivotX, CharacterFootPivotY)
                    });
                    idx++;
                }
            }
            if (rects.Count > 0)
            {
                dp.SetSpriteRects(rects.ToArray());
                dp.Apply();
                ti.SaveAndReimport();
            }
        }
    }
}
#endif
