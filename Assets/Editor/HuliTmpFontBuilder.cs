#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace HuluQiankun.Editor
{
    /// <summary>
    /// Extracts the deduplicated Chinese UI character set from StreamingAssets/contracts/ui-core-copy.zh-CN.json
    /// and runtime scripts, and bakes a reusable TMP SDF FontAsset under Assets/Resources/Fonts/HuliCJK_SDF.asset
    /// (following optimize-text-mesh-pro skill guidelines for WebGL/Mobile CJK fallback).
    /// </summary>
    public static class HuliTmpFontBuilder
    {
        private const string CharsetOutPath = "Assets/Generated/huli-ui-charset.txt";
        private const string FontAssetOutPath = "Assets/Resources/Fonts/HuliCJK_SDF.asset";

        [MenuItem("葫里乾坤/5. 提取中文 UI 字符集并烘焙 TMP SDF 字体")]
        public static void BuildChineseTmpFontAsset()
        {
            string charset = ExtractUiCharset();
            Directory.CreateDirectory("Assets/Generated");
            File.WriteAllText(CharsetOutPath, charset, Encoding.UTF8);

            Directory.CreateDirectory("Assets/Resources/Fonts");
            Font osFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "SimHei" },
                36);
            if (osFont == null)
            {
                Debug.LogWarning("[葫里乾坤] 未在当前系统找到中文字体，仅完成字符集导出: " + CharsetOutPath);
                return;
            }

            var fontAsset = TMP_FontAsset.CreateFontAsset(osFont);
            if (fontAsset == null)
            {
                Debug.LogWarning("[葫里乾坤] TMP_FontAsset.CreateFontAsset 返回 null，请检查已安装字体。");
                return;
            }

            fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            fontAsset.TryAddCharacters(charset, out _);

            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetOutPath) != null)
            {
                AssetDatabase.DeleteAsset(FontAssetOutPath);
            }
            AssetDatabase.CreateAsset(fontAsset, FontAssetOutPath);
            if (fontAsset.material != null) AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            if (fontAsset.atlasTextures != null)
            {
                for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    if (fontAsset.atlasTextures[i] != null)
                        AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[i], fontAsset);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[葫里乾坤] TMP 中文 SDF 字体资产烘焙完成: {FontAssetOutPath} (预热字符数={charset.Length})");
        }

        public static string ExtractUiCharset()
        {
            var chars = new SortedSet<char>();
            // Basic printable ASCII + common punctuation
            for (char c = ' '; c <= '~'; c++) chars.Add(c);
            foreach (var extra in "《》【】·：，。！？（）「」¥—…🔥✦⏳▼◀▶🔊🔉🔈🔇") chars.Add(extra);

            CollectFromFile("Assets/StreamingAssets/contracts/ui-core-copy.zh-CN.json", chars);
            if (Directory.Exists("Assets/Scripts"))
            {
                foreach (var file in Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories))
                {
                    CollectChineseFromFile(file, chars);
                }
            }

            var sb = new StringBuilder(chars.Count);
            foreach (var c in chars) sb.Append(c);
            return sb.ToString();
        }

        private static void CollectFromFile(string path, SortedSet<char> chars)
        {
            if (!File.Exists(path)) return;
            string text = File.ReadAllText(path, Encoding.UTF8);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (!char.IsControl(c)) chars.Add(c);
            }
        }

        private static void CollectChineseFromFile(string path, SortedSet<char> chars)
        {
            if (!File.Exists(path)) return;
            string text = File.ReadAllText(path, Encoding.UTF8);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c >= 0x4E00 && c <= 0x9FFF) chars.Add(c);
            }
        }
    }
}
#endif
