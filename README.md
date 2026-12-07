# 《葫里乾坤》Unity 全平台跨端客户端 (`huluqiankun-client`)

采用 **Unity (`7000.0.0a22` / 兼容 Unity 6 与 2022.3 LTS URP 2D + UGUI)** 开发，按照 **3 大运行时底座 + 1 层 `IPlatformService` 平台适配接口 + 主机预留** 解耦设计：

1. **PC / 桌面端底座 (`DesktopPlatformService`)**：Steam（含 Steam Deck）、WeGame、Epic、TapTap PC、itch.io；键鼠 + 手柄双输入与 16:9 / 16:10 安全区。
2. **原生移动端底座 (`MobilePlatformService`)**：TapTap、好游快爆、B 站、4399、App Store、Google Play、国内主流安卓商店、鸿蒙原生 (`UNITY_OPENHARMONY`)；刘海屏/折叠屏安全区与 ASTC 6x6 贴图压缩。
3. **WebGL / WASM 小游戏与网页底座 (`WebMiniGamePlatformService`)**：微信 (`wx`) / 抖音 (`tt`) / 快手 (`ks`) / QQ / B 站 / 支付宝 / 厂商快游戏 (`qg`) / Discord Activities / YouTube Playables / Poki / CrazyGames / Telegram Mini Apps；全链路 **WSS / HTTPS（零裸 TCP）**，`HuliWebSocket.jslib` 自动识别宿主 Socket，首包严格 **< 4 MiB**，战斗场景/角色图集/特效图集走 `HuliRemoteAssetLoader` + `StreamingAssets/cdn_manifest.json` 远端分包加载。
4. **主机平台预留 (`ConsolePlatformService`)**：Switch / Switch 2 / PS5 / Xbox 手柄焦点导航环与 5% TV 安全区，场景默认完整挂载 `EventSystem` 与输入模块。

## 快速接入步骤（换电脑通用）

1. 在主控仓执行 `python ./tools/sync_art_to_unity.py` 与 `python ./tools/build_cdn_bundles.py`（从 `../art` 同步正式运行贴图至被 `.gitignore` 忽略的 `Assets/Art/`，不膨胀客户端 Git 体积）。
2. 在 Unity 打开本目录，`HuliArtAssetPostprocessor` 自动完成角色脚点 Pivot `(0.5, 0.15625)`、640×640 图集切片、九宫格 Border 与各平台 ASTC/WebGL 压缩导入。
3. 点击顶部菜单 **`葫里乾坤 / 1. 扫描 Assets/Art 并生成联机主场景`** 生成 `Assets/Scenes/HuliQiankunMain.unity`。
4. 启动服务端 (`pwsh ../tools/dev_stack.ps1`)，点击 Play 即可完整体验联机大厅、6 秘境开黑回合战、联机奇遇、霓裳阁 0 数值纯外观商城与永不过期通行证。
