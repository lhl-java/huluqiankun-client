#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace HuluQiankun.Editor
{
    /// <summary>
    /// Automatically applies 《葫里乾坤》 resource-specification & unity-import-guide rules
    /// whenever formal runtime PNGs are imported under Assets/Art/:
    /// - 640x640 character action atlases: PPU=180, foot pivot (0.5, 0.15625), 644px stride Multiple slicing
    /// - All 22 VFX atlases: exact atlasRectXYWH slicing from sibling animation.json (4096 maxTextureSize)
    /// - Nine-slice buttons/panels: exact Left/Bottom/Right/Top borders
    /// - Multi-platform compression: WebGL DXT5, Android/iOS/HarmonyOS ASTC 6x6
    /// </summary>
    public sealed class HuliArtAssetPostprocessor : AssetPostprocessor
    {
        private const float CharacterFootPivotX = 0.5f;
        private const float CharacterFootPivotY = 0.15625f; // 1 - 540/640

        private static readonly Regex AtlasRectRegex = new Regex(
            @"""atlasRectXYWH""\s*:\s*\[\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*\]",
            RegexOptions.Compiled);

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

            int platformMax = 1024;
            if (p.Contains("/animations/") && p.EndsWith("/atlas.png"))
            {
                settings.spriteMode = (int)SpriteImportMode.Multiple;
                settings.spritePixelsPerUnit = 180f;
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(CharacterFootPivotX, CharacterFootPivotY);
                ti.maxTextureSize = 2048;
                platformMax = 2048;
            }
            else if ((p.Contains("/effects/") || p.Contains("/fx/")) && p.EndsWith("atlas.png"))
            {
                settings.spriteMode = (int)SpriteImportMode.Multiple;
                settings.spritePixelsPerUnit = 100f;
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spritePivot = new Vector2(0.5f, 0.5f);
                ti.maxTextureSize = 4096;
                platformMax = 4096;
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
                bool isLarge = p.Contains("/scenes/") || p.Contains("/logo/");
                ti.maxTextureSize = isLarge ? 2048 : 1024;
                platformMax = ti.maxTextureSize;
            }

            ti.SetTextureSettings(settings);

            ApplyPlatform(ti, "WebGL", platformMax, TextureImporterFormat.DXT5);
            ApplyPlatform(ti, "Android", platformMax, TextureImporterFormat.ASTC_6x6);
            ApplyPlatform(ti, "iPhone", platformMax, TextureImporterFormat.ASTC_6x6);
#if UNITY_OPENHARMONY
            ApplyPlatform(ti, "OpenHarmony", platformMax, TextureImporterFormat.ASTC_6x6);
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

        public static void SliceFxAtlasIfNeeded(string assetPath)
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

            var rects = new List<SpriteRect>();
            string animJsonPath = Path.Combine(Path.GetDirectoryName(assetPath) ?? "", "animation.json");
            if (File.Exists(animJsonPath))
            {
                string raw = File.ReadAllText(animJsonPath);
                var matches = AtlasRectRegex.Matches(raw);
                for (int i = 0; i < matches.Count; i++)
                {
                    int x = int.Parse(matches[i].Groups[1].Value);
                    int yTop = int.Parse(matches[i].Groups[2].Value);
                    int w = int.Parse(matches[i].Groups[3].Value);
                    int h = int.Parse(matches[i].Groups[4].Value);
                    int yUnity = tex.height - yTop - h;
                    if (x < 0 || yUnity < 0 || x + w > tex.width || yUnity + h > tex.height) continue;
                    rects.Add(new SpriteRect
                    {
                        name = $"fx_{i:000}",
                        spriteID = GUID.Generate(),
                        rect = new Rect(x, yUnity, w, h),
                        alignment = SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f)
                    });
                }
            }
            else if (assetPath.Contains("fx_001_summon"))
            {
                // fx_001_summon: 1548x1548, 3x3 cells of 512x512 (stride 516, pad 2), first 8 frames valid
                const int cell = 512;
                const int stride = 516;
                const int pad = 2;
                for (int idx = 0; idx < 8; idx++)
                {
                    int r = idx / 3;
                    int c = idx % 3;
                    int x = pad + c * stride;
                    int yTop = pad + r * stride;
                    int yUnity = tex.height - yTop - cell;
                    rects.Add(new SpriteRect
                    {
                        name = $"fx_{idx:000}",
                        spriteID = GUID.Generate(),
                        rect = new Rect(x, yUnity, cell, cell),
                        alignment = SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f)
                    });
                }
            }

            if (rects.Count == 0) return;
            var existing = dp.GetSpriteRects();
            if (existing != null && existing.Length == rects.Count) return;

            dp.SetSpriteRects(rects.ToArray());
            dp.Apply();
            ti.SaveAndReimport();
        }
    }
}
#endif
