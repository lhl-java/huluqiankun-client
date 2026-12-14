#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HuluQiankun.Audio;
using HuluQiankun.Battle;
using HuluQiankun.Data;
using HuluQiankun.Input;
using HuluQiankun.UI;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace HuluQiankun.Editor
{
    public static class HuliSceneGenerator
    {
        private const string RegistryPath = "Assets/Generated/HuliArtSpriteRegistry.asset";
        private const string ScenePath = "Assets/Scenes/HuliQiankunMain.unity";

        [MenuItem("葫里乾坤/1. 扫描 Assets/Art 并生成联机主场景")]
        public static void GenerateMainScene()
        {
            EnsureUrpPipelineAssigned();
            var registry = RebuildArtRegistry();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Orthographic 2D camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.16f, 0.13f, 1f);
            cam.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();

            // 1920x1080 ScaleWithScreenSize Canvas
            var canvasGo = new GameObject("HuliUICanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform));
            var safeRt = safeGo.GetComponent<RectTransform>();
            safeRt.SetParent(canvasGo.transform, false);
            safeRt.anchorMin = Vector2.zero;
            safeRt.anchorMax = Vector2.one;
            safeRt.offsetMin = Vector2.zero;
            safeRt.offsetMax = Vector2.zero;
            safeGo.AddComponent<HuliSafeAreaFitter>();

            // App root wiring multiplayer, audio, VFX/popups, input, remote CDN, and fair-play UI services
            var appGo = new GameObject("HuliQiankunApp");
            var battleCli = appGo.AddComponent<HuliBattleClient>();
            var vfxLayer = appGo.AddComponent<HuliVfxAndPopupLayer>();
            var audioMgr = appGo.AddComponent<HuliAudioManager>();
            var remoteLoader = appGo.AddComponent<HuliRemoteAssetLoader>();
            var inputCtrl = appGo.AddComponent<HuliUnifiedInputController>();
            var gameCtrl = appGo.AddComponent<HuliGameController>();
            gameCtrl.ArtRegistry = registry;
            gameCtrl.BattleClient = battleCli;
            gameCtrl.VfxLayer = vfxLayer;
            gameCtrl.AudioManager = audioMgr;
            gameCtrl.RemoteAssetLoader = remoteLoader;
            gameCtrl.InputController = inputCtrl;
            gameCtrl.SafeRoot = safeRt;

            // Mandatory EventSystem + InputModule for UGUI + Gamepad/Console focus navigation
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            esGo.AddComponent<InputSystemUIInputModule>();
#else
            esGo.AddComponent<StandaloneInputModule>();
#endif

            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();

            int totalFxFrames = registry.fxClips != null ? registry.fxClips.Sum(c => c.frames != null ? c.frames.Length : 0) : 0;
            int totalActFrames = registry.actionClips != null ? registry.actionClips.Sum(c => c.frames != null ? c.frames.Length : 0) : 0;
            Debug.Log($"[葫里乾坤] 主场景生成完成: {ScenePath} (regions={registry.regionPlates?.Length ?? 0}, actions={registry.actionClips?.Length ?? 0} [{totalActFrames}f], fx={registry.fxClips?.Length ?? 0} [{totalFxFrames}f], shopIcons={registry.shopIcons?.Length ?? 0})");
        }

        [MenuItem("葫里乾坤/2. 生成场景并编译 Windows 测试客户端")]
        public static void BuildWindowsClient()
        {
            GenerateMainScene();

            PlayerSettings.productName = "HuluQiankun";
            PlayerSettings.runInBackground = true;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;

            const string outDir = "Builds/Windows";
            Directory.CreateDirectory(outDir);
            string exePath = Path.Combine(outDir, "HuliQiankun.exe");

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"[葫里乾坤] Windows 客户端编译失败: {report.summary.result}, errors={report.summary.totalErrors}");
            }
            Debug.Log($"[葫里乾坤] Windows 客户端编译成功: {exePath} ({report.summary.totalSize / (1024f * 1024f):F1} MiB)");
        }

        [MenuItem("葫里乾坤/3. 生成场景并编译 WebGL 发布客户端 (Brotli + 轻首包拆图)")]
        public static void BuildWebGLClient()
        {
            BuildWebGLInternal(slimMiniGameBoot: true, development: false, outDir: "Builds/WebGL");
        }

        [MenuItem("葫里乾坤/3b. 编译 WebGL 开发调试客户端 (全量本地图)")]
        public static void BuildWebGLDevClient()
        {
            BuildWebGLInternal(slimMiniGameBoot: false, development: true, outDir: "Builds/WebGL_Dev");
        }

        private static void BuildWebGLInternal(bool slimMiniGameBoot, bool development, string outDir)
        {
            GenerateMainScene();
            HuliSpriteAtlasBuilder.BuildCoreUiSpriteAtlasV2();

            var reg = AssetDatabase.LoadAssetAtPath<HuliArtSpriteRegistry>(RegistryPath);
            KeyedSprite[] savedRegions = null;
            KeyedSprite[] savedPortraits = null;
            if (slimMiniGameBoot && reg != null)
            {
                // Strip non-boot region plates & 1536px portraits from static scene bundle;
                // HuliGameController fetches them on demand via HuliRemoteAssetLoader + cdn_manifest.json.
                savedRegions = reg.regionPlates;
                savedPortraits = reg.characterPortraits;
                reg.regionPlates = savedRegions != null
                    ? savedRegions.Where(r => string.Equals(r.key, "huliyun", StringComparison.OrdinalIgnoreCase)).ToArray()
                    : Array.Empty<KeyedSprite>();
                reg.characterPortraits = Array.Empty<KeyedSprite>();
                reg.InvalidateCache();
                EditorUtility.SetDirty(reg);
                AssetDatabase.SaveAssets();
            }

            try
            {
                PlayerSettings.productName = "HuluQiankun";
                PlayerSettings.runInBackground = true;
                PlayerSettings.defaultWebScreenWidth = 1280;
                PlayerSettings.defaultWebScreenHeight = 720;
                PlayerSettings.WebGL.compressionFormat = development ? WebGLCompressionFormat.Disabled : WebGLCompressionFormat.Brotli;
                PlayerSettings.WebGL.decompressionFallback = !development;
                PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
                PlayerSettings.WebGL.dataCaching = true;

                Directory.CreateDirectory(outDir);

                var opts = new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = outDir,
                    target = BuildTarget.WebGL,
                    options = development ? BuildOptions.Development : BuildOptions.None
                };

                BuildReport report = BuildPipeline.BuildPlayer(opts);
                if (report.summary.result != BuildResult.Succeeded)
                {
                    throw new Exception($"[葫里乾坤] WebGL 客户端编译失败: {report.summary.result}, errors={report.summary.totalErrors}");
                }
                Debug.Log($"[葫里乾坤] WebGL 客户端编译成功 (slim={slimMiniGameBoot}, dev={development}): {outDir} ({report.summary.totalSize / (1024f * 1024f):F1} MiB)");
            }
            finally
            {
                if (slimMiniGameBoot && reg != null)
                {
                    reg.regionPlates = savedRegions;
                    reg.characterPortraits = savedPortraits;
                    reg.InvalidateCache();
                    EditorUtility.SetDirty(reg);
                    AssetDatabase.SaveAssets();
                }
            }
        }

        private static void EnsureUrpPipelineAssigned()
        {
            Directory.CreateDirectory("Assets/Generated");
            const string rendererPath = "Assets/Generated/HuliUniversalRenderer.asset";
            const string pipelinePath = "Assets/Generated/HuliURPAsset.asset";

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, rendererPath);
            }

            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (urpAsset == null)
            {
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urpAsset, pipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            for (int i = 0; i < QualitySettings.count; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urpAsset;
            }
            AssetDatabase.SaveAssets();
        }

        public static void GenerateMainSceneBatch()
        {
            GenerateMainScene();
            Debug.Log("[葫里乾坤] Batchmode scene verification succeeded.");
        }

        public static void BuildWindowsClientBatch()
        {
            BuildWindowsClient();
            Debug.Log("[葫里乾坤] Batchmode Windows client build succeeded.");
        }

        public static void BuildWebGLClientBatch()
        {
            HuliTmpFontBuilder.BuildChineseTmpFontAsset();
            BuildWebGLClient();
            Debug.Log("[葫里乾坤] Batchmode WebGL Release build + SpriteAtlas V2 + TMP CJK SDF succeeded.");
        }

        private static HuliArtSpriteRegistry RebuildArtRegistry()
        {
            Directory.CreateDirectory("Assets/Generated");
            var reg = AssetDatabase.LoadAssetAtPath<HuliArtSpriteRegistry>(RegistryPath);
            if (reg == null)
            {
                reg = ScriptableObject.CreateInstance<HuliArtSpriteRegistry>();
                AssetDatabase.CreateAsset(reg, RegistryPath);
            }

            reg.panelMainBlank = LoadSprite("Assets/Art/delivery/ui/panel-main-blank.png");
            reg.buttonPrimaryNormal = LoadSprite("Assets/Art/delivery/ui/button-primary-normal.png");
            reg.buttonPrimaryPressed = LoadSprite("Assets/Art/delivery/ui/button-primary-pressed.png");
            reg.buttonPrimarySelected = LoadSprite("Assets/Art/delivery/ui/button-primary-selected.png");
            reg.buttonPrimaryDisabled = LoadSprite("Assets/Art/delivery/ui/button-primary-disabled.png");
            reg.logoPrimary = LoadSprite("Assets/Art/delivery/logo/huliqk-logo-compact.png") ?? FindFirstSpriteInDir("Assets/Art/delivery/logo");
            reg.logoHorizontal = LoadSprite("Assets/Art/delivery/logo/huliqk-logo-horizontal.png") ?? reg.logoPrimary;
            reg.courtyardBg = LoadSprite("Assets/Art/delivery/scenes/bg-login.png");

            // 6 Launch Battle Regions
            var regionMap = new (string id, string path)[]
            {
                ("huliyun", "Assets/Art/delivery/scenes/bg-battle-huliyun.png"),
                ("taoxi", "Assets/Art/delivery/scenes/bg-battle-peach.png"),
                ("qinghuang", "Assets/Art/delivery/scenes/bg-battle-qinghuang.png"),
                ("mozhao", "Assets/Art/delivery/scenes/bg-battle-inkmarsh.png"),
                ("yuelian", "Assets/Art/delivery/scenes/bg-battle-moonlotus.png"),
                ("yunfeng", "Assets/Art/delivery/scenes/bg-battle-yunfeng.png")
            };
            var regions = new List<KeyedSprite>();
            foreach (var (id, path) in regionMap)
            {
                var sp = LoadSprite(path);
                if (sp != null) regions.Add(new KeyedSprite { key = id, sprite = sp });
            }
            reg.regionPlates = regions.ToArray();

            // Character & enemy portraits
            var species = new[] { "char_001", "char_002", "char_003", "char_004", "mob_001", "boss_001" };
            var portraits = new List<KeyedSprite>();
            foreach (var s in species)
            {
                var sp = LoadSprite($"Assets/Art/delivery/characters/{s}-master-1536.png");
                if (sp != null) portraits.Add(new KeyedSprite { key = s, sprite = sp });
            }
            reg.characterPortraits = portraits.ToArray();

            // Fair Shop & 0-value Companion Pet item icons (bespoke Image 2.6 max assets + formal icons)
            var shopKeys = new[]
            {
                "delivery/items/batch02/reward_chest.png",
                "delivery/items/item-contract-256.png",
                "delivery/items/batch02/equip_robe.png",
                "delivery/items/item-coin-256.png",
                "delivery/items/batch02/equip_bell.png",
                "delivery/items/batch02/item_scroll.png",
                "delivery/items/batch02/equip_fan.png",
                "delivery/launch-art/assets/avatar_frames/avatar-frame-selected.png",
                "delivery/launch-art/assets/b06_ui_badge_online/badge-online.png",
                "delivery/items/batch02/sigil_round.png",
                "delivery/items/batch02/sigil_square.png",
                "delivery/items/commerce/pet_cloud_gourd.png",
                "delivery/items/commerce/pet_golden_toad.png",
                "delivery/items/commerce/pet_lucky_pixiu.png",
                "delivery/items/commerce/pet_crimson_koi.png",
                "delivery/items/commerce/pet_mini_lion.png",
                "delivery/items/commerce/drop_gold_ingot.png",
                "delivery/items/commerce/firework_cracker.png"
            };
            var shopIcons = new List<KeyedSprite>();
            foreach (var key in shopKeys)
            {
                var sp = LoadSprite("Assets/Art/" + key);
                if (sp != null) shopIcons.Add(new KeyedSprite { key = key, sprite = sp });
            }
            reg.shopIcons = shopIcons.ToArray();

            // Character action atlases (70 formal atlases covering all 68 launch actions)
            var actionClips = new List<AtlasClipEntry>();
            if (Directory.Exists("Assets/Art/delivery/animations"))
            {
                foreach (var abs in Directory.GetFiles("Assets/Art/delivery/animations", "atlas.png", SearchOption.AllDirectories))
                {
                    var rel = abs.Replace("\\", "/");
                    HuliArtAssetPostprocessor.SliceCharacterAtlasIfNeeded(rel);
                    var sprites = AssetDatabase.LoadAllAssetsAtPath(rel).OfType<Sprite>().OrderBy(s => s.name).ToArray();
                    if (sprites.Length == 0) continue;
                    var parts = rel.Split('/');
                    if (parts.Length >= 7)
                    {
                        var key = $"{parts[4]}/{parts[5]}/{parts[6]}";
                        actionClips.Add(new AtlasClipEntry { key = key, frames = sprites, fps = 6f });
                    }
                }
            }
            reg.actionClips = actionClips.ToArray();

            // All 22 formal VFX atlases sliced to exact per-frame sprites from animation.json
            var fxClips = new List<AtlasClipEntry>();
            foreach (var root in new[] { "Assets/Art/delivery/launch-art/effects", "Assets/Art/delivery/effects", "Assets/Art/delivery/fx" })
            {
                if (!Directory.Exists(root)) continue;
                foreach (var abs in Directory.GetFiles(root, "*atlas.png", SearchOption.AllDirectories))
                {
                    var rel = abs.Replace("\\", "/");
                    HuliArtAssetPostprocessor.SliceFxAtlasIfNeeded(rel);
                    var sprites = AssetDatabase.LoadAllAssetsAtPath(rel).OfType<Sprite>().OrderBy(s => s.name).ToArray();
                    if (sprites.Length == 0) continue;
                    var dirName = Path.GetFileName(Path.GetDirectoryName(rel));
                    fxClips.Add(new AtlasClipEntry { key = dirName, frames = sprites, fps = sprites.Length >= 20 ? 16f : 12f });
                }
            }
            reg.fxClips = fxClips.ToArray();

            EditorUtility.SetDirty(reg);
            AssetDatabase.SaveAssets();
            return reg;
        }

        private static Sprite LoadSprite(string assetPath) => AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);

        private static Sprite FindFirstSpriteInDir(string dir)
        {
            if (!Directory.Exists(dir)) return null;
            foreach (var f in Directory.GetFiles(dir, "*.png", SearchOption.AllDirectories))
            {
                var sp = LoadSprite(f.Replace("\\", "/"));
                if (sp != null) return sp;
            }
            return null;
        }
    }
}
#endif
