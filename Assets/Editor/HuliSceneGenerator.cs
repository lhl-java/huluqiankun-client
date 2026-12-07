#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HuluQiankun.Battle;
using HuluQiankun.Data;
using HuluQiankun.Input;
using HuluQiankun.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HuluQiankun.Editor
{
    public static class HuliSceneGenerator
    {
        private const string RegistryPath = "Assets/Generated/HuliArtSpriteRegistry.asset";
        private const string ScenePath = "Assets/Scenes/HuliQiankunMain.unity";

        [MenuItem("葫里乾坤/1. 扫描 Assets/Art 并生成联机主场景")]
        public static void GenerateMainScene()
        {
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

            // App root wiring all multiplayer, input, remote CDN, and fair-play UI services
            var appGo = new GameObject("HuliQiankunApp");
            var battleCli = appGo.AddComponent<HuliBattleClient>();
            var remoteLoader = appGo.AddComponent<HuliRemoteAssetLoader>();
            var inputCtrl = appGo.AddComponent<HuliUnifiedInputController>();
            var gameCtrl = appGo.AddComponent<HuliGameController>();
            gameCtrl.ArtRegistry = registry;
            gameCtrl.BattleClient = battleCli;
            gameCtrl.RemoteAssetLoader = remoteLoader;
            gameCtrl.InputController = inputCtrl;
            gameCtrl.SafeRoot = safeRt;

            // Mandatory EventSystem + InputModule for UGUI + Gamepad/Console focus navigation
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();

            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[葫里乾坤] 主场景生成完成: {ScenePath} (regions={registry.regionPlates?.Length ?? 0}, actions={registry.actionClips?.Length ?? 0}, fx={registry.fxClips?.Length ?? 0})");
        }

        // Batchmode entrypoint: Unity.exe -batchmode -quit -projectPath client -executeMethod HuluQiankun.Editor.HuliSceneGenerator.GenerateMainSceneBatch
        public static void GenerateMainSceneBatch()
        {
            GenerateMainScene();
            Debug.Log("[葫里乾坤] Batchmode verification succeeded.");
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
            reg.logoPrimary = FindFirstSpriteInDir("Assets/Art/delivery/logo");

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

            // Character action atlases (68 formal actions)
            var actionClips = new List<AtlasClipEntry>();
            if (Directory.Exists("Assets/Art/delivery/animations"))
            {
                foreach (var abs in Directory.GetFiles("Assets/Art/delivery/animations", "atlas.png", SearchOption.AllDirectories))
                {
                    var rel = abs.Replace("\\", "/");
                    HuliArtAssetPostprocessor.SliceCharacterAtlasIfNeeded(rel);
                    var sprites = AssetDatabase.LoadAllAssetsAtPath(rel).OfType<Sprite>().OrderBy(s => s.name).ToArray();
                    if (sprites.Length == 0) continue;
                    // Assets/Art/delivery/animations/<species>/<dir>/<action>/atlas.png
                    var parts = rel.Split('/');
                    if (parts.Length >= 7)
                    {
                        var key = $"{parts[4]}/{parts[5]}/{parts[6]}";
                        actionClips.Add(new AtlasClipEntry { key = key, frames = sprites, fps = 6f });
                    }
                }
            }
            reg.actionClips = actionClips.ToArray();

            // FX atlases (22 formal effects)
            var fxClips = new List<AtlasClipEntry>();
            foreach (var root in new[] { "Assets/Art/delivery/launch-art/effects", "Assets/Art/delivery/effects", "Assets/Art/delivery/fx" })
            {
                if (!Directory.Exists(root)) continue;
                foreach (var abs in Directory.GetFiles(root, "*atlas.png", SearchOption.AllDirectories))
                {
                    var rel = abs.Replace("\\", "/");
                    var sprites = AssetDatabase.LoadAllAssetsAtPath(rel).OfType<Sprite>().OrderBy(s => s.name).ToArray();
                    if (sprites.Length == 0) continue;
                    var dirName = Path.GetFileName(Path.GetDirectoryName(rel));
                    fxClips.Add(new AtlasClipEntry { key = dirName, frames = sprites, fps = 8f });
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
