using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HuluQiankun.Audio;
using HuluQiankun.Battle;
using HuluQiankun.Data;
using HuluQiankun.Input;
using HuluQiankun.Net;
using HuluQiankun.Platform;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HuluQiankun.UI
{
    /// <summary>
    /// Full runtime controller for 《葫里乾坤》:
    /// - Wires IPlatformService, HuliLobbyClient, HuliBattleClient, HuliVfxAndPopupLayer,
    ///   HuliRemoteAssetLoader, and HuliUnifiedInputController.
    /// - Renders painted courtyard/battle plates, 70 sliced character action animations,
    ///   22 sliced multi-frame VFX clips, overhead HP/Shield/ATB bars, floating damage/heal popups,
    ///   shared Spring Fortune lantern/mist ambiance (0 combat bonus), and fair-play UI cards.
    /// </summary>
    public sealed class HuliGameController : MonoBehaviour
    {
        [Header("Server Endpoints (WSS / HTTPS only)")]
        public string GatewayHttpUrl = "http://127.0.0.1:19290";

        [Header("Bindings")]
        public HuliArtSpriteRegistry ArtRegistry;
        public HuliBattleClient BattleClient;
        public HuliVfxAndPopupLayer VfxLayer;
        public HuliAudioManager AudioManager;
        public HuliRemoteAssetLoader RemoteAssetLoader;
        public HuliUnifiedInputController InputController;
        public RectTransform SafeRoot;

        private sealed class ActorWidget
        {
            public GameObject Root;
            public RectTransform Rect;
            public Image SpriteImage;
            public Image ShadowImage;
            public Text NameLabel;
            public Image HpFill;
            public Image ShieldFill;
            public Image AtbFill;
            public GameObject ActiveMarker;
            public bool Alive = true;
            public float HitFlashTimer;
            public float RecoilTimer;
            public float RecoilDir;
            public float LungeTimer;
            public string OneShotAction;
            public float OneShotTimer;
            public float OneShotFps = 10f;
        }

        private HuliLobbyClient _lobby;
        private IPlatformService _platform;
        private Font _uiFont;

        private CloudSaveDto _save;
        private CoopRoomDto _currentRoom;
        private ShopCatalogResponseDto _shopCatalog;
        private RotationCurrentResponseDto _rotation;
        private ChannelComplianceDto _compliance;
        private PassBookshelfStatusDto _passStatus;
        private SpiritChronicleResponseDto _chronicle;
        private string _activeMatchTicketId;
        private string _lastWonBattleId;
        private float _nextMatchPollTime;
        private int _selectedCelebrationTierIdx = 0; // 0: ¥1 爆竹, 1: ¥6 祥狮, 2: ¥30 满城烟火
        private int _selectedAiStanceIdx = 0;        // 0: balanced, 1: aggressive, 2: defensive

        private string _selectedRegionId = "huliyun";
        private string _selectedSpiritId = "char_001";
        private string _selectedFormationId = "tianfu";
        private int _selectedDuration = 6;
        private int _selectedMatchTargetSize = 4; // Flexible 2..5 (default 4 keeps queue fast, supports 5-stack)
        private int _selectedVowMask = 0;         // 0..15 optional zero-P2W Trial Vows
        private readonly HashSet<string> _selectedAffixes = new HashSet<string>();

        private Text _topStatusText;
        private Text _logBannerText;
        private GameObject _lobbyView;
        private GameObject _battleView;
        private GameObject _spiritsView;
        private GameObject _shopView;
        private GameObject _workshopView;

        // Custom PVE Tactical Template Workshop state
        private CustomPveTemplateDto[] _pveTemplates;
        private InputField _tplNameInput;
        private InputField _tplShareCodeInput;
        private Text _tplConfigSummaryText;
        private Text _tplListSummaryText;
        private int _tplPersonalityIdx;
        private float _tplHpScale = 1.15f;
        private float _tplSpeedScale = 1.05f;
        private float _tplSpawnScale = 1.00f;
        private int _tplFeintRatePct = 35;
        private bool _tplLlmEnabled = true;
        private int _tplFunEggIdx;
        private string _lastCreatedShareCode = "";

        private Text _roomSummaryText;
        private InputField _joinCodeInput;
        private Image _battlePlateImage;
        private RectTransform _battleShakeRoot;
        private RectTransform _battleStageRoot;
        private RectTransform _vfxRoot;
        private Text _battleHudText;
        private Text _battleHudCenterText;
        private Text _battleHudRightText;
        private Text _skillTooltipText;
        private Text _battleCurioText;
        private Button[] _curioButtons = new Button[3];
        private GameObject _curioPanel;
        private GameObject _curioPrevSelected;
        private GameObject _reconnectOverlay;
        private Text _reconnectOverlayText;
        private Button _basicButton;
        private Button _skill1Button;
        private Button _skill2Button;
        private Button _skill3Button;
        private Button _guardButton;
        private Button _autoButton;
        private Button _resonanceButton;
        private Button _extractButton;
        private Button _matchTargetSizeButton;
        private Button _vowToggleButton;
        private Button _curioAdRerollButton;
        private Button _rewindTurnButton;
        private Button _shareChallengeButton;
        private Button _pinReplayButton;
        private Button _passCycleButton;
        private Button _buyPassButton;
        private Button _buyBundleButton;
        private Button _buyFestBoxButton;
        private Button _topupJadesButton;
        private Button _voluntaryAdButton;
        private Text _spiritChronicleText;

        private Transform _spiritsCardRow;
        private Transform _shopCardGrid;
        private Text _passSummaryText;
        private Button _audioPresetButton;
        private Text _shopPageText;
        private string _shopCategoryFilter = "all";
        private int _shopPageIndex;
        private Sprite _footShadowSprite;
        private bool _battleFinishedAudioPlayed;

        private readonly Dictionary<string, ActorWidget> _actorWidgets = new Dictionary<string, ActorWidget>();
        private float _animClock;
        private long _lastFxSeq;
        private long _lastSignalSeq;

        private async void Start()
        {
            ApplyCliOverrides();
            _platform = PlatformServiceLocator.Current;
            _lobby = new HuliLobbyClient(GatewayHttpUrl);
            if (BattleClient != null)
            {
                BattleClient.BindLobby(_lobby);
                BattleClient.OnSnapshotReceived += HandleBattleSnapshot;
                BattleClient.OnStatusChanged += HandleBattleStatus;
            }
            if (InputController != null)
            {
                InputController.OnBattleHotkey += HandleBattleHotkey;
                InputController.OnResonanceHotkey += () => BattleClient?.SendResonance();
                InputController.OnToggleAutoHotkey += () => BattleClient?.SendToggleAuto();
                InputController.OnQuickSignalKey += code => BattleClient?.SendQuickSignal(code);
            }

            _uiFont = LoadUiFont();
            if (AudioManager == null)
            {
                AudioManager = GetComponent<HuliAudioManager>() ?? gameObject.AddComponent<HuliAudioManager>();
            }
            _footShadowSprite = BuildSoftShadowSprite();
            BuildRuntimeUI();
            if (VfxLayer != null)
            {
                VfxLayer.Initialize(_vfxRoot, _battleShakeRoot, ArtRegistry, _uiFont);
            }
            SwitchTab("lobby");

            if (RemoteAssetLoader != null)
            {
                var manifest = await RemoteAssetLoader.LoadManifestAsync();
                if (manifest != null)
                {
                    SetBanner($"首包核验: {manifest.initialBundleBytes / 1024f:F1} KiB (< 4 MiB: {manifest.initialBundleUnder4MiB})");
                }
            }

            await SignInAndLoadAsync();
        }

        private void ApplyCliOverrides()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], "--gateway", StringComparison.OrdinalIgnoreCase))
                    GatewayHttpUrl = args[i + 1];
            }
        }

        private string GetCliArg(string flag, string fallback)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            }
            return fallback;
        }

        private async Task SignInAndLoadAsync()
        {
            var preferredNick = GetCliArg("--nick", "葫云道友");
            var preferredPid = GetCliArg("--pid", "");
            var auth = await _platform.SignInAsync(preferredNick);
            var pid = string.IsNullOrEmpty(preferredPid) ? auth.PlayerId : preferredPid;
            var login = await _lobby.LoginAsync(pid, preferredNick, auth.PlatformKey, auth.AuthTicket);
            if (login == null)
            {
                SetBanner($"离线预览模式（未连接 {GatewayHttpUrl}；请运行 pwsh ./tools/dev_stack.ps1 启动服务端）");
                RefreshHeader();
                RebuildSpiritsCards();
                return;
            }
            _save = login.save;
            _compliance = login.compliance;
            _rotation = await _lobby.GetRotationCurrentAsync();
            _shopCatalog = await _lobby.GetShopCatalogAsync();
            _passStatus = await _lobby.GetPassStatusAsync();
            _chronicle = await _lobby.GetSpiritChronicleAsync();
            string weekLabel = _rotation?.currentWeekly != null ? _rotation.currentWeekly.name : (login.currentWeekly != null ? login.currentWeekly.name : "五行轮换");
            SetBanner($"已登录 [{login.platformTier}] {login.nickname} · {weekLabel} · 零数值良心服 · 随时畅玩");
            RefreshHeader();
            UpdateRoomSummary();
            RebuildSpiritsCards();
            RebuildShopCards();

            var launchRoom = _platform.GetLaunchRoomCode();
            if (!string.IsNullOrEmpty(launchRoom))
            {
                await JoinRoomByCodeAsync(launchRoom);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float unscaledDt = Time.unscaledDeltaTime;
            _animClock += dt;
            var snap = BattleClient != null ? BattleClient.LatestSnapshot : null;
            if (snap != null && snap.actors != null && _battleView != null && _battleView.activeSelf && ArtRegistry != null)
            {
                for (int i = 0; i < snap.actors.Length; i++)
                {
                    var a = snap.actors[i];
                    if (_actorWidgets.TryGetValue(a.actorId, out var w) && w.SpriteImage != null)
                    {
                        // 4-stage action playback: play one-shot attack/cast/hit at 10-12 FPS, then return cleanly to idle
                        string playAction = a.animAction;
                        int frameIdx = 0;
                        Sprite[] frames = null;
                        if (!string.IsNullOrEmpty(w.OneShotAction))
                        {
                            w.OneShotTimer += dt;
                            frames = ArtRegistry.FindActionFrames(a.speciesId, a.directionId, w.OneShotAction);
                            if (frames != null && frames.Length > 0)
                            {
                                frameIdx = Mathf.FloorToInt(w.OneShotTimer * w.OneShotFps);
                                if (frameIdx >= frames.Length)
                                {
                                    w.OneShotAction = null;
                                    w.OneShotTimer = 0f;
                                    frames = null;
                                }
                            }
                            else
                            {
                                w.OneShotAction = null;
                                w.OneShotTimer = 0f;
                            }
                        }
                        if (frames == null)
                        {
                            frames = ArtRegistry.FindActionFrames(a.speciesId, a.directionId, string.IsNullOrEmpty(playAction) ? "idle" : playAction);
                            if (frames != null && frames.Length > 0)
                            {
                                frameIdx = Mathf.FloorToInt(_animClock * 7f) % frames.Length;
                            }
                        }
                        if (frames != null && frames.Length > 0)
                        {
                            w.SpriteImage.sprite = frames[Mathf.Clamp(frameIdx, 0, frames.Length - 1)];
                        }

                        // Hit-flash (0.085s white flash) + horizontal recoil + squash-and-stretch punch
                        Color baseTint = w.Alive ? Color.white : new Color(0.45f, 0.45f, 0.45f, 0.40f);
                        if (w.HitFlashTimer > 0f)
                        {
                            w.HitFlashTimer = Mathf.Max(0f, w.HitFlashTimer - unscaledDt);
                            float flashK = w.HitFlashTimer / 0.085f;
                            w.SpriteImage.color = Color.Lerp(baseTint, new Color(1f, 0.96f, 0.85f, 1f), flashK);
                        }
                        else
                        {
                            w.SpriteImage.color = baseTint;
                        }

                        float offsetX = 0f;
                        Vector3 scale = Vector3.one;
                        if (w.RecoilTimer > 0f)
                        {
                            w.RecoilTimer = Mathf.Max(0f, w.RecoilTimer - unscaledDt);
                            float k = w.RecoilTimer / 0.20f;
                            offsetX += w.RecoilDir * Mathf.Sin(k * Mathf.PI) * 20f;
                            scale = new Vector3(1f - 0.12f * k, 1f + 0.14f * k, 1f);
                        }
                        else if (w.LungeTimer > 0f)
                        {
                            w.LungeTimer = Mathf.Max(0f, w.LungeTimer - unscaledDt);
                            float k = w.LungeTimer / 0.18f;
                            float dir = a.side == "hero" ? 1f : -1f;
                            offsetX += dir * Mathf.Sin(k * Mathf.PI) * 24f;
                            scale = new Vector3(1f + 0.14f * k, 1f - 0.10f * k, 1f);
                        }
                        w.SpriteImage.rectTransform.anchoredPosition = new Vector2(offsetX, 0f);
                        w.SpriteImage.rectTransform.localScale = scale;
                    }
                }
            }
            if (_reconnectOverlay != null && BattleClient != null)
            {
                _reconnectOverlay.SetActive(BattleClient.IsReconnecting);
            }
            if (!string.IsNullOrEmpty(_activeMatchTicketId) && Time.unscaledTime >= _nextMatchPollTime)
            {
                _nextMatchPollTime = Time.unscaledTime + 2.0f;
                _ = PollMatchStatusAsync();
            }
        }

        private void HandleBattleStatus(string status)
        {
            SetBanner(status);
            if (_reconnectOverlayText != null && BattleClient != null && BattleClient.IsReconnecting)
            {
                _reconnectOverlayText.text = status;
            }
        }

        private void HandleBattleHotkey(int index)
        {
            if (BattleClient == null || !BattleClient.IsConnected) return;
            switch (index)
            {
                case 1: BattleClient.SendAction("basic"); break;
                case 2: BattleClient.SendAction("skill1"); break;
                case 3: BattleClient.SendAction("skill2"); break;
                case 4: BattleClient.SendAction("skill3"); break;
                case 5: BattleClient.SendAction("guard"); break;
            }
        }

        private void HandleBattleSnapshot(BattleSnapshotDto snap)
        {
            if (snap == null) return;
            SwitchTab("battle");
            if (_battlePlateImage != null)
            {
                var plate = ArtRegistry != null ? ArtRegistry.FindRegionPlate(snap.regionId) : null;
                if (plate != null) _battlePlateImage.sprite = plate;
                else if (RemoteAssetLoader != null) _ = ApplyRemoteRegionPlateAsync(snap.regionId);
                // Soft 3-layer value separation so high-contrast actors & VFX pop cleanly over painted background
                _battlePlateImage.color = new Color(0.84f, 0.86f, 0.84f, 1f);
            }
            if (snap.phase != "finished") _battleFinishedAudioPlayed = false;

            bool hasSpringTheme = !string.IsNullOrEmpty(snap.sharedVisualTheme);
            VfxLayer?.SetSpringSharedThemeActive(hasSpringTheme);

            string sharedTag = hasSpringTheme
                ? $"共享:{snap.sharedVisualTheme}(0数值)"
                : "常规道场";
            string rttStr = BattleClient.LastRttMs >= 0 ? $"{BattleClient.LastRttMs}ms" : "--";
            string polarityTag = snap.polarityMode == "spirit_surge"
                ? " · 易势:灵气(-1火)"
                : (snap.polarityMode == "blade_edge" ? " · 易势:剑意(普攻+30%)" : "");
            string vowTag = snap.vowNames != null && snap.vowNames.Length > 0 ? $" · 誓约:{string.Join("+", snap.vowNames)}" : "";
            string schoolTag = snap.curioSchoolSynergies != null && snap.curioSchoolSynergies.Length > 0 ? $" · 流派:{string.Join("+", snap.curioSchoolSynergies)}" : "";
            string dirTag = !string.IsNullOrEmpty(snap.enemyDirective)
                ? $" · {snap.enemyDirective}" + ((snap.tacticalMode == "utility_plus_llm" || snap.tacticalMode == "utility_plus_free_llm_registry") ? "(免费智脑)" : "")
                : "";
            string tplTag = !string.IsNullOrEmpty(snap.customTemplateCode)
                ? $" · 工坊:{snap.customTemplateName}[{snap.customTemplateCode}/{snap.aiPersonality}]"
                : "";

            if (_battleHudText != null)
            {
                _battleHudText.text = $"【{snap.regionName}】波:{snap.wave}/{snap.targetWaves} · 阵:{(string.IsNullOrEmpty(snap.formationName) ? "天覆阵" : snap.formationName)}{tplTag}{vowTag}{schoolTag}{dirTag}";
            }
            if (_battleHudCenterText != null)
            {
                _battleHudCenterText.text = $"🔥灵火 {snap.teamOrbEnergy}/{snap.maxOrbEnergy}   ✦共鸣 {snap.resonance}/{snap.maxResonance}   第{snap.heroTurnCount}手";
            }
            if (_battleHudRightText != null)
            {
                _battleHudRightText.text = $"{(string.IsNullOrEmpty(snap.weeklyAffixName) ? "常驻试炼" : snap.weeklyAffixName)}{polarityTag} | {rttStr} | {sharedTag}";
            }

            if (_resonanceButton != null) _resonanceButton.interactable = (snap.vowMask & 2) == 0 && snap.resonance >= snap.maxResonance && snap.phase == "active";
            if (_extractButton != null) _extractButton.gameObject.SetActive(snap.canExtract);
            if (_rewindTurnButton != null)
            {
                bool showRewind = snap.canRewind && ((_compliance == null || _compliance.iaaAllowed) || (_save != null && _save.adFreeOwned));
                _rewindTurnButton.gameObject.SetActive(showRewind);
                SetButtonText(_rewindTurnButton, (_save != null && _save.adFreeOwned) ? "⏳免广回溯(1次)" : "⏳乾坤倒转(1次)");
            }
            if (_shareChallengeButton != null)
                _shareChallengeButton.gameObject.SetActive(snap.phase == "finished" && (snap.result == "victory" || snap.result == "extracted"));
            if (_pinReplayButton != null)
                _pinReplayButton.gameObject.SetActive(snap.phase == "finished");
            RefreshSkillButtonLabels(snap);

            // Sync actor sprites + overhead HP / Shield / ATB bars
            if (_battleStageRoot != null && snap.actors != null)
            {
                var present = new HashSet<string>();
                for (int i = 0; i < snap.actors.Length; i++)
                {
                    var a = snap.actors[i];
                    present.Add(a.actorId);
                    var w = GetOrCreateActorWidget(a);
                    w.Rect.anchorMin = new Vector2(a.posX, 1f - a.posY);
                    w.Rect.anchorMax = w.Rect.anchorMin;
                    w.Rect.anchoredPosition = Vector2.zero;
                    w.Alive = a.alive;
                    if (w.HitFlashTimer <= 0f)
                        w.SpriteImage.color = a.alive ? Color.white : new Color(0.45f, 0.45f, 0.45f, 0.40f);
                    if (w.ShadowImage != null)
                        w.ShadowImage.color = a.alive ? new Color(0.04f, 0.08f, 0.06f, 0.42f) : new Color(0.04f, 0.08f, 0.06f, 0.14f);

                    float hpRatio = a.maxHp > 0 ? Mathf.Clamp01((float)a.hp / a.maxHp) : 0f;
                    float shRatio = a.maxHp > 0 ? Mathf.Clamp01((float)a.shield / a.maxHp) : 0f;
                    float atbRatio = Mathf.Clamp01(a.atb / 1000f);
                    w.HpFill.rectTransform.anchorMax = new Vector2(hpRatio, 1f);
                    w.ShieldFill.rectTransform.anchorMax = new Vector2(shRatio, 1f);
                    w.AtbFill.rectTransform.anchorMax = new Vector2(atbRatio, 1f);
                    string tags = "";
                    if (a.vulnerableStacks > 0) tags += $" [破绽x{a.vulnerableStacks}]";
                    if (a.exposedTurns > 0) tags += " [虚晃破绽+35%暴]";
                    else if (a.feinting) tags += " [虚晃试探]";
                    if (a.charging) tags += " [蓄力!]";
                    else if (!string.IsNullOrEmpty(a.intentTag)) tags += $" [{a.intentTag}]";
                    if (a.reviveMark) tags += " [回生印]";
                    if (a.reflectTurns > 0) tags += " [反震]";
                    if (a.isAi) tags += " [灵偶]";
                    if (a.side == "hero" && !string.IsNullOrEmpty(a.companionPetId)) tags += " [🐾伴宠]";
                    w.NameLabel.text = $"{a.name} {a.hp}/{a.maxHp}" + (a.shield > 0 ? $" (+{a.shield}盾)" : "") + tags;
                    w.ActiveMarker.SetActive(a.actorId == snap.activeActorId && a.alive);
                }

                // Remove defeated wave actors no longer in snapshot
                var toRemove = new List<string>();
                foreach (var kv in _actorWidgets)
                {
                    if (!present.Contains(kv.Key)) toRemove.Add(kv.Key);
                }
                for (int i = 0; i < toRemove.Count; i++)
                {
                    if (_actorWidgets[toRemove[i]].Root != null) Destroy(_actorWidgets[toRemove[i]].Root);
                    _actorWidgets.Remove(toRemove[i]);
                }
            }

            // Trigger newly arrived multi-frame VFX clips + floating combat numbers + crit shake
            if (VfxLayer != null && snap.recentEvents != null)
            {
                for (int i = 0; i < snap.recentEvents.Length; i++)
                {
                    var ev = snap.recentEvents[i];
                    if (ev.seq <= _lastFxSeq) continue;
                    _lastFxSeq = ev.seq;

                    float fxSize = (ev.fxId == "fx_001_summon" || ev.fxId.Contains("reveal")) ? 420f : 270f;
                    VfxLayer.SpawnOneShotFx(ev.fxId, ev.posX, ev.posY, fxSize);

                    // 4-stage actor combat animation + hit-flash + recoil + audio feedback
                    if (!string.IsNullOrEmpty(ev.sourceActor) && _actorWidgets.TryGetValue(ev.sourceActor, out var srcW))
                    {
                        srcW.LungeTimer = 0.18f;
                        srcW.OneShotAction = (ev.isHeal || ev.isShield || ev.fxId == "fx_001_summon") ? "cast" : "attack";
                        srcW.OneShotTimer = 0f;
                        srcW.OneShotFps = 11f;
                    }
                    bool isDamageEvent = ev.amount > 0 && !ev.isHeal && !ev.isShield;
                    if (isDamageEvent && !string.IsNullOrEmpty(ev.targetActor) && _actorWidgets.TryGetValue(ev.targetActor, out var tgtW))
                    {
                        tgtW.HitFlashTimer = 0.085f;
                        tgtW.RecoilTimer = 0.20f;
                        tgtW.RecoilDir = ev.posX >= 0.5f ? 1f : -1f;
                        tgtW.OneShotAction = "hit";
                        tgtW.OneShotTimer = 0f;
                        tgtW.OneShotFps = 12f;
                    }

                    if (ev.amount > 0)
                    {
                        if (ev.isHeal)
                        {
                            VfxLayer.SpawnFloatingText($"+{ev.amount}", ev.posX, ev.posY, new Color(0.32f, 0.96f, 0.56f), 30);
                            AudioManager?.PlaySfx("heal", 0.85f);
                        }
                        else if (ev.isShield)
                        {
                            VfxLayer.SpawnFloatingText($"+{ev.amount} 盾", ev.posX, ev.posY, new Color(0.45f, 0.88f, 1f), 28);
                            AudioManager?.PlaySfx("shield", 0.85f);
                        }
                        else if (ev.isCrit)
                        {
                            Color critCol = new Color(1f, 0.84f, 0.22f);
                            string dmgSkin = ResolveActorDamageSkin(snap, ev.sourceActor);
                            if (dmgSkin == "vfx_dmg_peach_ink") critCol = new Color(1f, 0.56f, 0.78f);
                            else if (dmgSkin == "vfx_dmg_gold_jade") critCol = new Color(0.98f, 0.94f, 0.35f);
                            VfxLayer.SpawnFloatingText($"暴击 -{ev.amount}!", ev.posX, ev.posY, critCol, 36, 94f);
                            VfxLayer.TriggerShake(11f, 0.24f);
                            VfxLayer.TriggerHitStop(0.045f);
                            AudioManager?.PlaySfx("crit", 1f, duckBgm: true);
                        }
                        else
                        {
                            Color dmgCol = new Color(1f, 0.36f, 0.32f);
                            string dmgSkin = ResolveActorDamageSkin(snap, ev.sourceActor);
                            if (dmgSkin == "vfx_dmg_gold_jade") dmgCol = new Color(1f, 0.85f, 0.36f);
                            else if (dmgSkin == "vfx_dmg_peach_ink") dmgCol = new Color(0.98f, 0.62f, 0.74f);
                            VfxLayer.SpawnFloatingText($"-{ev.amount}", ev.posX, ev.posY, dmgCol, 29);
                            VfxLayer.TriggerShake(4.5f, 0.12f);
                            AudioManager?.PlaySfx(ev.fxId == "attack-contact" ? "attack" : "skill", 0.9f);
                        }
                    }
                    else if (!string.IsNullOrEmpty(ev.actionName))
                    {
                        VfxLayer.SpawnFloatingText(ev.actionName, ev.posX, ev.posY, new Color(1f, 0.94f, 0.68f), 26, 56f, 1.25f);
                        if (ev.fxId == "fx_001_summon" || ev.actionName.Contains("共鸣"))
                        {
                            VfxLayer.TriggerHitStop(0.050f);
                            VfxLayer.TriggerShake(12f, 0.28f);
                            AudioManager?.PlaySfx("resonance", 1f, duckBgm: true);
                        }
                        else if (ev.fxId == "reward-spark")
                        {
                            AudioManager?.PlaySfx("curio", 0.9f);
                        }
                    }
                }
            }

            // Show overhead Quick Signal speech bubbles
            if (VfxLayer != null && snap.recentSignals != null)
            {
                for (int i = 0; i < snap.recentSignals.Length; i++)
                {
                    var sig = snap.recentSignals[i];
                    if (sig.seq <= _lastSignalSeq) continue;
                    _lastSignalSeq = sig.seq;
                    float sx = 0.28f, sy = 0.65f;
                    if (snap.actors != null)
                    {
                        for (int j = 0; j < snap.actors.Length; j++)
                        {
                            if (snap.actors[j].playerId == sig.playerId || snap.actors[j].actorId == sig.playerId)
                            {
                                sx = snap.actors[j].posX;
                                sy = Mathf.Max(0.18f, snap.actors[j].posY - 0.14f);
                                break;
                            }
                        }
                    }
                    string bubble = string.IsNullOrEmpty(sig.emotePackId) ? $"{sig.nickname}: {sig.label}" : $"🧧 {sig.nickname}: {sig.label}";
                    VfxLayer.SpawnFloatingText(bubble, sx, sy, new Color(1f, 0.95f, 0.65f), 26, 48f, 2.0f);
                }
            }

            // Between-wave Co-op Curio 3-choice vote modal
            if (_curioPanel != null)
            {
                bool wasVisible = _curioPanel.activeSelf;
                bool showCurio = snap.phase == "curio_vote" && snap.curioOptions != null && snap.curioOptions.Length > 0;
                _curioPanel.SetActive(showCurio);
                if (showCurio)
                {
                    if (!wasVisible && EventSystem.current != null)
                    {
                        _curioPrevSelected = EventSystem.current.currentSelectedGameObject;
                    }
                    if (_battleCurioText != null)
                        _battleCurioText.text = $"联机奇遇三选一（灵骰重随剩余:{snap.rerollsLeft} | 跳过换灵粹剩余:{snap.skipsLeft}）";
                    for (int i = 0; i < 3; i++)
                    {
                        if (_curioButtons[i] == null) continue;
                        if (i < snap.curioOptions.Length)
                        {
                            var opt = snap.curioOptions[i];
                            _curioButtons[i].gameObject.SetActive(true);
                            var lbl = _curioButtons[i].GetComponentInChildren<Text>();
                            if (lbl != null) lbl.text = $"{opt.name}\n{opt.description}";
                            var capturedId = opt.id;
                            _curioButtons[i].onClick.RemoveAllListeners();
                            _curioButtons[i].onClick.AddListener(() => BattleClient.SendCurioVote(capturedId));
                        }
                        else
                        {
                            _curioButtons[i].gameObject.SetActive(false);
                        }
                    }
                    if (!wasVisible && EventSystem.current != null && _curioButtons[0] != null && _curioButtons[0].gameObject.activeInHierarchy)
                    {
                        EventSystem.current.SetSelectedGameObject(_curioButtons[0].gameObject);
                    }
                    if (_curioAdRerollButton != null)
                    {
                        bool canAdReroll = snap.rerollsLeft == 0 && !snap.adRerollUsed &&
                            ((_compliance == null || _compliance.iaaAllowed) || (_save != null && _save.adFreeOwned));
                        _curioAdRerollButton.gameObject.SetActive(canAdReroll);
                        SetButtonText(_curioAdRerollButton, (_save != null && _save.adFreeOwned) ? "免广直跳·再重随(1次)" : "自愿激励重随(1次)");
                    }
                }
                else if (wasVisible && EventSystem.current != null && _curioPrevSelected != null && _curioPrevSelected.activeInHierarchy)
                {
                    EventSystem.current.SetSelectedGameObject(_curioPrevSelected);
                    _curioPrevSelected = null;
                }
            }

            if (snap.phase == "finished")
            {
                bool won = snap.result == "victory" || snap.result == "extracted";
                if (won)
                {
                    _lastWonBattleId = snap.battleId;
                }
                if (!_battleFinishedAudioPlayed)
                {
                    _battleFinishedAudioPlayed = true;
                    AudioManager?.PlaySfx(won ? "victory" : "defeat", 1f, duckBgm: true);
                }
                SetBanner($"战斗结算: {snap.result} · {snap.heroTurnCount}手破阵 · 波次:{snap.wave} · MVP:{snap.mvpPlayerId} · 可一键生成约战分享卡");
                _ = RefreshCloudSaveAsync();
            }
        }

        private ActorWidget GetOrCreateActorWidget(ActorSnapshotDto a)
        {
            if (_actorWidgets.TryGetValue(a.actorId, out var existing)) return existing;

            var go = new GameObject("Actor_" + a.actorId, typeof(RectTransform));
            go.transform.SetParent(_battleStageRoot, false);
            var rt = go.GetComponent<RectTransform>();
            rt.pivot = new Vector2(0.5f, 0.15625f);
            float dim = a.role == "boss" ? 310f : 230f;
            rt.sizeDelta = new Vector2(dim, dim);

            // Grounded soft contact shadow under foot pivot for clear depth separation
            var shadowGo = new GameObject("FootShadow", typeof(RectTransform), typeof(Image));
            shadowGo.transform.SetParent(rt, false);
            var shadowImg = shadowGo.GetComponent<Image>();
            shadowImg.raycastTarget = false;
            shadowImg.sprite = _footShadowSprite;
            shadowImg.color = new Color(0.04f, 0.08f, 0.06f, 0.42f);
            SetAnchors(shadowImg.rectTransform, new Vector2(0.18f, 0.06f), new Vector2(0.82f, 0.22f));

            var sprGo = new GameObject("Sprite", typeof(RectTransform), typeof(Image));
            sprGo.transform.SetParent(rt, false);
            var img = sprGo.GetComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = true;
            if (ArtRegistry != null)
            {
                var frames = ArtRegistry.FindActionFrames(a.speciesId, a.directionId, a.animAction);
                img.sprite = (frames != null && frames.Length > 0) ? frames[0] : ArtRegistry.FindPortrait(a.speciesId);
            }
            if (img.sprite == null && RemoteAssetLoader != null)
            {
                _ = ApplyRemotePortraitAsync(img, a.speciesId);
            }
            Stretch(img.rectTransform, 0, 0, 0, 0);

            // Overhead status HUD (Active arrow + Name + HP/Shield + ATB)
            var hud = CreatePanel("OverheadHud", rt, new Vector2(0.05f, 0.88f), new Vector2(0.95f, 1.15f), new Color(0.05f, 0.10f, 0.08f, 0.78f));
            var marker = CreateText("ActiveMarker", hud, "▼ 行动回合", 18, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.25f));
            SetAnchors(marker.rectTransform, new Vector2(0, 0.95f), new Vector2(1, 1.48f));
            marker.gameObject.SetActive(false);

            var nameLbl = CreateText("Name", hud, a.name, 16, TextAnchor.MiddleCenter, Color.white);
            SetAnchors(nameLbl.rectTransform, new Vector2(0.02f, 0.50f), new Vector2(0.98f, 0.98f));

            var hpBg = CreatePanel("HpBg", hud, new Vector2(0.04f, 0.24f), new Vector2(0.96f, 0.48f), new Color(0.18f, 0.18f, 0.18f, 1f));
            var hpFillRt = CreatePanel("HpFill", hpBg, Vector2.zero, Vector2.one,
                a.side == "hero" ? new Color(0.20f, 0.78f, 0.44f, 1f) : new Color(0.86f, 0.24f, 0.24f, 1f));
            var shFillRt = CreatePanel("ShieldFill", hpBg, Vector2.zero, new Vector2(0f, 1f), new Color(0.36f, 0.82f, 1f, 0.72f));

            var atbBg = CreatePanel("AtbBg", hud, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.20f), new Color(0.15f, 0.15f, 0.15f, 1f));
            var atbFillRt = CreatePanel("AtbFill", atbBg, Vector2.zero, new Vector2(0f, 1f), new Color(0.96f, 0.76f, 0.22f, 1f));

            var w = new ActorWidget
            {
                Root = go,
                Rect = rt,
                SpriteImage = img,
                ShadowImage = shadowImg,
                NameLabel = nameLbl,
                HpFill = hpFillRt.GetComponent<Image>(),
                ShieldFill = shFillRt.GetComponent<Image>(),
                AtbFill = atbFillRt.GetComponent<Image>(),
                ActiveMarker = marker.gameObject
            };
            _actorWidgets[a.actorId] = w;
            return w;
        }

        private async Task RefreshCloudSaveAsync()
        {
            var latest = await _lobby.GetCloudSaveAsync();
            if (latest != null)
            {
                _save = latest;
                RefreshHeader();
                RebuildSpiritsCards();
                RebuildShopCards();
            }
        }

        private async Task CreateRoomAsync()
        {
            var affixes = new List<string>(_selectedAffixes).ToArray();
            var rm = await _lobby.CreateRoomAsync(_selectedRegionId, _selectedDuration, affixes, _selectedSpiritId, _selectedFormationId, _selectedVowMask);
            if (rm == null) { SetBanner("建房失败，请确认服务端已运行"); return; }
            _currentRoom = rm;
            UpdateRoomSummary();
            SetBanner($"已创建 6 位开黑房号: {rm.roomCode}（阵法:{rm.formationId} | 誓约码:{rm.vowMask} | {rm.weeklyAffixName}）");
        }

        private async Task TriggerBattleAdRerollAsync()
        {
            bool adFree = _save != null && _save.adFreeOwned;
            var res = await _platform.ShowVoluntaryRewardedAdAsync(true, adFree);
            if (!res.VoluntaryOptIn) return;
            BattleClient?.SendCurioRerollAd(true, res.Completed);
        }

        private async Task TriggerBattleRewindTurnAsync()
        {
            bool adFree = _save != null && _save.adFreeOwned;
            var res = await _platform.ShowVoluntaryRewardedAdAsync(true, adFree);
            if (!res.VoluntaryOptIn) return;
            BattleClient?.SendRewindTurn(true, res.Completed);
        }

        private static string ResolveActorDamageSkin(BattleSnapshotDto snap, string sourceActorId)
        {
            if (snap?.actors == null || string.IsNullOrEmpty(sourceActorId)) return "";
            for (int i = 0; i < snap.actors.Length; i++)
                if (snap.actors[i].actorId == sourceActorId) return snap.actors[i].damageSkinId ?? "";
            return "";
        }

        private async Task CastOrClaimCelebrationAsync()
        {
            if (_currentRoom == null) { SetBanner("请先创建或加入开黑房后再施放双零庆功礼炮"); return; }
            // Dual-Zero rule: cheer teammate's active celebration for pure visual headdress buff (0 coins, 0 stats!)
            if (_currentRoom.celebrations != null)
            {
                for (int i = _currentRoom.celebrations.Length - 1; i >= 0; i--)
                {
                    var cel = _currentRoom.celebrations[i];
                    if (cel.claimedBy == null || Array.IndexOf(cel.claimedBy, _lobby.PlayerId) < 0)
                    {
                        var claim = await _lobby.ClaimRoomCelebrateAsync(_currentRoom.roomCode, cel.celebrationId);
                        if (claim != null && claim.save != null)
                        {
                            _save = claim.save;
                            RefreshHeader();
                            SetBanner($"🧧 抱拳贺岁！获得【{claim.visualBuffName}】纯视觉头饰（0发币防刷 · 累计获赞:{claim.cheerCount}）");
                            return;
                        }
                    }
                }
            }
            string[] tiers = { "firework_cracker", "firework_lion_dance", "firework_grand_sky" };
            string tierId = tiers[_selectedCelebrationTierIdx % tiers.Length];
            int tplId = (_selectedCelebrationTierIdx % 3) + 1;
            var resp = await _lobby.CastRoomCelebrateAsync(_currentRoom.roomCode, tierId, tplId, true);
            if (resp != null && resp.save != null)
            {
                _save = resp.save;
                _currentRoom = resp.room ?? _currentRoom;
                _selectedCelebrationTierIdx = (_selectedCelebrationTierIdx + 1) % tiers.Length;
                RefreshHeader();
                UpdateRoomSummary();
                string unlocked = resp.newlyUnlockedShowcaseIds != null && resp.newlyUnlockedShowcaseIds.Length > 0
                    ? $" · 新解锁福气外观:{string.Join(",", resp.newlyUnlockedShowcaseIds)}"
                    : "";
                SetBanner((resp.celebration != null ? resp.celebration.label : "🧧 已施放庆功礼炮") + $" | 永久福气:{resp.totalFortunePoints}{unlocked}");
            }
            else
            {
                SetBanner("施放礼炮需对应灵石（¥1爆竹10灵石 / ¥6醒狮60灵石 / ¥30满城300灵石，请先在霓裳阁补充灵石）");
            }
        }

        private async Task ConfigureCustomAiCompanionAsync()
        {
            if (_currentRoom == null) await CreateRoomAsync();
            if (_currentRoom == null) return;
            string[] stances = { "balanced", "aggressive", "defensive" };
            string stance = stances[_selectedAiStanceIdx % stances.Length];
            _selectedAiStanceIdx = (_selectedAiStanceIdx + 1) % stances.Length;
            // Pick a complementary spirit (prefer healer/tank) for solo commander comfort
            string aiSpirit = _selectedSpiritId == "char_004" ? "char_003" : "char_004";
            var updated = await _lobby.ConfigureRoomAiAsync(_currentRoom.roomCode, aiSpirit, "", "", "", stance);
            if (updated != null)
            {
                _currentRoom = updated;
                UpdateRoomSummary();
                SetBanner($"已编入自定义灵偶队友【{aiSpirit} · 战术:{stance}】（单人冷启动也可当小队指挥官爽玩）");
            }
            else
            {
                SetBanner("自定义灵偶编队失败（房间已满 5 人或仅房主可配）");
            }
        }

        private async Task PinLatestReplayAsync()
        {
            var bid = BattleClient?.LatestSnapshot?.battleId ?? _lastWonBattleId;
            if (string.IsNullOrEmpty(bid)) { SetBanner("暂无可珍藏的战报记录"); return; }
            var res = await _lobby.PinFavoriteReplayAsync(bid, false);
            if (res != null && res.save != null)
            {
                _save = res.save;
                RefreshHeader();
                SetBanner($"已永久珍藏战报 {bid}（当前珍藏 {_save.favoriteReplays?.Length ?? 0}/{res.capacity}）");
            }
            else
            {
                SetBanner("珍藏战报失败（请等待结算完成或扩容永久珍藏位）");
            }
        }

        private async Task QuickSavePresetSlotAsync()
        {
            if (_save == null) return;
            string openId = "open_gourd_omen", p1 = "pas_break_edge", p2 = "pas_pursuit_vulnerable";
            if (_save.spirits != null)
            {
                for (int i = 0; i < _save.spirits.Length; i++)
                {
                    if (_save.spirits[i].spiritId == _selectedSpiritId)
                    {
                        openId = _save.spirits[i].openingSkillId;
                        p1 = _save.spirits[i].passive1Id;
                        p2 = _save.spirits[i].passive2Id;
                        break;
                    }
                }
            }
            int cap = 2 + _save.extraLoadoutSlots;
            int slot = (_save.loadoutPresets != null && _save.loadoutPresets.Length < cap) ? _save.loadoutPresets.Length + 1 : 1;
            var res = await _lobby.SaveLoadoutPresetAsync(new LoadoutPresetDto
            {
                slotIndex = slot,
                name = $"{_selectedFormationId}·{_selectedSpiritId}",
                spiritId = _selectedSpiritId,
                formationId = _selectedFormationId,
                openingSkillId = openId,
                passive1Id = p1,
                passive2Id = p2
            });
            if (res != null && res.save != null)
            {
                _save = res.save;
                SetBanner($"已保存构筑预设至第 {slot}/{res.totalSlots} 席（永久保存永不锁槽）");
            }
        }

        private async Task UnlockPermanentLoadoutSlotAsync()
        {
            var res = await _lobby.UnlockLoadoutPresetSlotAsync();
            if (res != null && res.save != null)
            {
                _save = res.save;
                RefreshHeader();
                SetBanner($"永久买断成功！当前构筑预设席位：{res.totalSlots}/6（永不过期永不锁槽）");
            }
            else
            {
                SetBanner("解锁永久预设槽需 60 灵石（¥6 一次性买断，或已达 6 席上限）");
            }
        }

        private async Task TopupJadesQuickAsync()
        {
            var res = await _lobby.TopupJadesAsync("topup_18");
            if (res != null && res.save != null)
            {
                _save = res.save;
                RefreshHeader();
                RebuildShopCards();
                SetBanner($"已合规充入 {res.pack?.name}（当前灵石:{res.spiritJades} · 0 数值良心服）");
            }
            else
            {
                SetBanner("当前渠道模式已关闭内购充值（严格遵守无版号小游戏合规门控）");
            }
        }

        private async Task ShareChallengeCardAsync()
        {
            if (string.IsNullOrEmpty(_lastWonBattleId)) { SetBanner("请先通关一局后再签发权威约战分享卡"); return; }
            var card = await _lobby.CreateChallengeCardAsync(_lastWonBattleId);
            if (card == null) { SetBanner("签发约战分享卡失败（需已完成结算的胜局）"); return; }
            _platform.ShareRoomInvite(card.cardId, card.shareText);
            SetBanner($"已签发权威约战卡：{card.shareText}");
        }

        private async Task CyclePassVolumeAsync()
        {
            string[] vols = { "pass_spring_journey", "pass_peach_rain", "pass_moon_lotus", "pass_cloud_autumn" };
            string cur = _save?.activePassId ?? "pass_spring_journey";
            int nextIdx = 0;
            for (int i = 0; i < vols.Length; i++)
                if (vols[i] == cur) { nextIdx = (i + 1) % vols.Length; break; }
            var st = await _lobby.SelectPassVolumeAsync(vols[nextIdx]);
            if (st != null)
            {
                _passStatus = st;
                await RefreshCloudSaveAsync();
                SetBanner($"已切换永不绝版手记书架在研册：{st.activePassId}（零冷却、进度永久保留）");
            }
        }

        private async Task StartTrialForItemAsync(string itemId)
        {
            var resp = await _lobby.StartCosmeticTrialAsync(itemId, false, true, false);
            if (resp != null && resp.save != null)
            {
                _save = resp.save;
                SetBanner($"已开启 1 小时免费实战试穿【{itemId}】（0 数值，开房即生效）");
                RebuildShopCards();
                return;
            }
            bool adFree = _save != null && _save.adFreeOwned;
            var adRes = await _platform.ShowVoluntaryRewardedAdAsync(true, adFree);
            if (!adRes.VoluntaryOptIn) return;
            var renew = await _lobby.StartCosmeticTrialAsync(itemId, true, true, adRes.Completed);
            if (renew != null && renew.save != null)
            {
                _save = renew.save;
                SetBanner(renew.skippedByCard
                    ? $"永久免广告卡直跳：续 1 小时试穿【{itemId}】"
                    : $"自愿激励续 1 小时试穿【{itemId}】已生效");
                RebuildShopCards();
            }
        }

        private async Task BuyFirstAvailableBundleAsync()
        {
            _shopCatalog = await _lobby.GetShopCatalogAsync();
            if (_shopCatalog?.bundles == null) return;
            for (int i = 0; i < _shopCatalog.bundles.Length; i++)
            {
                var b = _shopCatalog.bundles[i];
                if (!b.completed && b.missingCount > 0)
                {
                    bool useJades = b.currency == "jades";
                    var resp = await _lobby.BuyBundleAsync(b.id, useJades ? 0 : b.discountedPriceCoins, useJades ? b.discountedPriceJades : 0);
                    if (resp != null && resp.save != null)
                    {
                        _save = resp.save;
                        _shopCatalog = await _lobby.GetShopCatalogAsync();
                        RefreshHeader();
                        RebuildShopCards();
                        string paidStr = useJades ? $"{resp.paidJades}灵石(原{resp.originalJades})" : $"{resp.paidCoins}外观币(原{resp.originalCoins})";
                        SetBanner($"Steam 式缺口 8.5 折补齐成功【{b.name}】：实付 {paidStr}（0 数值）");
                        return;
                    }
                    string needStr = useJades ? $"{b.discountedPriceJades} 灵石" : $"{b.discountedPriceCoins} 外观币";
                    SetBanner($"补齐包【{b.name}】需 {needStr}，当前余额不足");
                    return;
                }
            }
            SetBanner("所有纯外观补齐合集均已集齐！");
        }

        private async Task BuyFestivalBoxAsync()
        {
            _shopCatalog = await _lobby.GetShopCatalogAsync();
            if (_shopCatalog?.festivalBoxes == null || _shopCatalog.festivalBoxes.Length == 0)
            {
                SetBanner("当前无生效中的节庆四选一自选匣");
                return;
            }
            var box = _shopCatalog.festivalBoxes[0];
            int pickIdx = 0;
            if (box.optionItemIds != null && _save?.ownedCosmetics != null)
            {
                for (int i = 0; i < box.optionItemIds.Length; i++)
                {
                    if (Array.IndexOf(_save.ownedCosmetics, box.optionItemIds[i]) < 0)
                    {
                        pickIdx = i;
                        break;
                    }
                }
            }
            var resp = await _lobby.BuyFestivalBoxAsync(box.id, pickIdx);
            if (resp != null && resp.save != null)
            {
                _save = resp.save;
                _shopCatalog = await _lobby.GetShopCatalogAsync();
                RefreshHeader();
                RebuildShopCards();
                string chosenName = (box.optionItemNames != null && pickIdx < box.optionItemNames.Length) ? box.optionItemNames[pickIdx] : box.id;
                SetBanner($"节庆四选一自选匣已直购【{chosenName}】（0 抽卡、0 数值）！");
            }
            else
            {
                SetBanner("节庆自选匣购买失败（外观币不足或所选项均已拥有）");
            }
        }

        private async Task EnqueueMatchAsync()
        {
            string premadeCode = _currentRoom != null && _currentRoom.status == "waiting" ? _currentRoom.roomCode : "";
            int target = _selectedMatchTargetSize;
            if (_currentRoom != null && _currentRoom.members != null && _currentRoom.members.Length >= target && _currentRoom.members.Length < 5)
            {
                target = 5;
            }
            var st = await _lobby.EnqueueMatchAsync(_selectedRegionId, _selectedDuration, _selectedFormationId, target, _selectedSpiritId, premadeCode, false);
            if (st == null) { SetBanner("匹配入队失败，请确认服务端已运行"); return; }
            if (st.status == "matched" && !string.IsNullOrEmpty(st.battleWsUrl))
            {
                _activeMatchTicketId = null;
                _currentRoom = st.room;
                ClearBattleStage();
                BattleClient?.ConnectToBattle(st.roomCode, st.battleWsUrl);
                SetBanner($"匹配成功！房间 {st.roomCode} 已进入秘境");
                return;
            }
            _activeMatchTicketId = st.ticketId;
            _nextMatchPollTime = Time.unscaledTime + 2.0f;
            SetBanner($"已加入补位匹配队列（{st.partySize}/{st.targetSize}，不可拆车队）· 可随时点【灵偶补位秒开】");
        }

        private async Task PollMatchStatusAsync()
        {
            if (string.IsNullOrEmpty(_activeMatchTicketId)) return;
            var st = await _lobby.GetMatchStatusAsync(_activeMatchTicketId);
            if (st == null || st.status == "cancelled")
            {
                _activeMatchTicketId = null;
                return;
            }
            if (st.status == "matched" && !string.IsNullOrEmpty(st.battleWsUrl))
            {
                _activeMatchTicketId = null;
                _currentRoom = st.room;
                ClearBattleStage();
                BattleClient?.ConnectToBattle(st.roomCode, st.battleWsUrl);
                SetBanner($"补位匹配成功！房间 {st.roomCode} 自动开战");
                return;
            }
            SetBanner($"补位匹配中 ({st.partySize}/{st.targetSize}) · 等待 {st.waitSeconds}s · 放宽档位:{st.wideningTier} · 可一键灵偶补位");
        }

        private async Task FillAiMatchAsync()
        {
            var resp = await _lobby.FillAiAndStartAsync(_selectedRegionId, _selectedDuration, _selectedFormationId, _selectedMatchTargetSize, _selectedSpiritId, _activeMatchTicketId ?? "");
            if (resp == null || string.IsNullOrEmpty(resp.battleWsUrl))
            {
                SetBanner("灵偶补位启动失败，请确认服务端已运行");
                return;
            }
            _activeMatchTicketId = null;
            _currentRoom = resp.room;
            ClearBattleStage();
            BattleClient?.ConnectToBattle(resp.room != null ? resp.room.roomCode : "", resp.battleWsUrl);
            SetBanner("已自动补齐互补职能 AI 灵偶队友（零等待秒开）！");
        }

        private async Task ClaimPassOverflowAsync()
        {
            string activePass = _save?.activePassId ?? "pass_spring_journey";
            var resp = await _lobby.ClaimPassOverflowAsync(activePass);
            if (resp != null && resp.save != null)
            {
                _save = resp.save;
                RefreshHeader();
                RebuildShopCards();
                SetBanner($"往季追忆溢出兑换成功：+{resp.rewardCoins} 外观币（0 数值 · 绝不绝版）");
            }
            else
            {
                SetBanner("请先领满当前手记 1~4 档并累计溢出 200 游历经验");
            }
        }

        private void RefreshSkillButtonLabels(BattleSnapshotDto snap)
        {
            if (snap?.actors == null) return;
            ActorSnapshotDto mine = null;
            for (int i = 0; i < snap.actors.Length; i++)
            {
                var a = snap.actors[i];
                if (a.actorId == snap.activeActorId && a.side == "hero")
                {
                    mine = a;
                    break;
                }
                if (mine == null && _lobby != null && a.playerId == _lobby.PlayerId)
                    mine = a;
            }
            if (mine == null) return;

            string[] labels;
            string tooltip;
            switch (mine.speciesId)
            {
                case "char_002":
                    labels = new[] { "[1] 桃木点枝", "[2] 桃华绽放(2)", "[3] 春风净邪(3)", "[4] 花影迷踪(2)" };
                    tooltip = "【桃枝】普攻溅射+1火 | 绝技一:全敌挂破绽 | 绝技二:全队驱散治疗拉条 | 绝技三:蚀劲减攻+急救拉条";
                    break;
                case "char_003":
                    labels = new[] { "[1] 玄砚重击", "[2] 玄砚镇岳(2)", "[3] 青玉护佑(2)", "[4] 山岳反震(3)" };
                    tooltip = "【砚山】普攻自盾+1火 | 绝技一:嘲讽压制蓄力 | 绝技二:全队护盾+稳心免控 | 绝技三:反震壁垒自动反击";
                    break;
                case "char_004":
                    labels = new[] { "[1] 清铃水波", "[2] 灵泉回春(2)", "[3] 净莲祈福(3)", "[4] 生生不息(3)" };
                    tooltip = "【铃溪】普攻顺带治愈+1火 | 绝技一:全队大疗(半血急救) | 绝技二:全队净化拉条 | 绝技三:赐予免死回生印";
                    break;
                default:
                    labels = new[] { "[1] 青葫灵击", "[2] 青玉剑诀(2)", "[3] 乾坤葫阵(3)", "[4] 玄镜破甲(3)" };
                    tooltip = "【葫小满】普攻接力破绽+1火 | 绝技一:高伤挂2层破绽 | 绝技二:全体引爆破绽穿防 | 绝技三:2.4倍破盾打断蓄力";
                    break;
            }
            SetButtonText(_basicButton, labels[0]);
            SetButtonText(_skill1Button, labels[1]);
            SetButtonText(_skill2Button, labels[2]);
            SetButtonText(_skill3Button, labels[3]);
            SetButtonText(_guardButton, "[5] 守势化劲");
            SetButtonText(_autoButton, mine.autoPlay ? "[A] 托管:开" : "[A] 智能托管");
            if (_skillTooltipText != null) _skillTooltipText.text = tooltip;
        }

        private static void SetButtonText(Button btn, string text)
        {
            if (btn == null) return;
            var lbl = btn.GetComponentInChildren<Text>();
            if (lbl != null) lbl.text = text;
        }

        private async Task JoinRoomByCodeAsync(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return;
            var trimmed = code.Trim();
            // Smart Challenge Card paste support (#HULI:TJC_xxx# or TJC_xxx)
            if (trimmed.Contains("TJC_"))
            {
                int start = trimmed.IndexOf("TJC_", StringComparison.Ordinal);
                int end = trimmed.IndexOf('#', start);
                string cardId = end > start ? trimmed.Substring(start, end - start) : trimmed.Substring(start);
                var accepted = await _lobby.AcceptChallengeCardAsync(cardId, _selectedSpiritId);
                if (accepted == null || accepted.room == null) { SetBanner($"约战卡 {cardId} 不存在或已过期"); return; }
                _currentRoom = accepted.room;
                _selectedVowMask = accepted.room.vowMask;
                UpdateRoomSummary();
                SetBanner($"已应战 {accepted.card?.ownerNickname} 的约战卡（誓约码:{accepted.room.vowMask}，原纪录 {accepted.card?.bestTurns} 手）！点【现有人数秒开】开打");
                return;
            }
            var rm = await _lobby.JoinRoomAsync(trimmed, _selectedSpiritId);
            if (rm == null) { SetBanner($"加入房间 {trimmed} 失败"); return; }
            _currentRoom = rm;
            UpdateRoomSummary();
            SetBanner($"已加入房间 {rm.roomCode}（全队共享视觉:{rm.sharedVisualTheme}）");
        }

        private async Task StartBattleAsync()
        {
            if (_currentRoom == null) await CreateRoomAsync();
            if (_currentRoom == null) return;
            var started = await _lobby.StartBattleAsync(_currentRoom.roomCode);
            if (started == null) { SetBanner("启动战斗失败（仅房主可开局）"); return; }
            ClearBattleStage();
            BattleClient?.ConnectToBattle(_currentRoom.roomCode, started.battleWsUrl);
        }

        private async Task BuyFairItemAsync(string itemId)
        {
            if (_shopCatalog?.items == null) return;
            ShopItemDto found = null;
            for (int i = 0; i < _shopCatalog.items.Length; i++)
            {
                if (_shopCatalog.items[i].id == itemId) { found = _shopCatalog.items[i]; break; }
            }
            if (found == null) return;
            bool platOk = await _platform.PurchaseCosmeticOrDlcAsync(found.id, found.combatBonus);
            if (!platOk) { SetBanner("良心商业化校验拦截：禁止任何非零数值商品"); return; }
            var resp = await _lobby.PurchaseItemAsync(itemId);
            if (resp != null && resp.save != null)
            {
                _save = resp.save;
                RefreshHeader();
                RebuildShopCards();
                SetBanner($"已获得纯外观/特权【{found.name}】(combatBonus={resp.combatBonus})");
            }
        }

        private async Task TriggerVoluntaryAdAsync()
        {
            bool adFree = _save != null && _save.adFreeOwned;
            var adRes = await _platform.ShowVoluntaryRewardedAdAsync(true, adFree);
            if (!adRes.VoluntaryOptIn) return;
            var resp = await _lobby.ClaimVoluntaryRewardedAdAsync(true, adRes.Completed);
            if (resp != null && resp.save != null)
            {
                _save = resp.save;
                RefreshHeader();
                RebuildShopCards();
                SetBanner(resp.skippedByCard
                    ? $"永久免广告特权卡生效：跳过广告直接领取 +{resp.rewardCoins} 外观币 / +{resp.rewardShards} 灵粹"
                    : $"自愿激励奖励已领取：+{resp.rewardCoins} 外观币 / +{resp.rewardShards} 灵粹");
            }
        }

        private async Task ClaimNextPassTierAsync()
        {
            if (_save == null) return;
            string activePass = string.IsNullOrEmpty(_save.activePassId) ? "pass_spring_journey" : _save.activePassId;
            int claimed = _save.passClaimedTier;
            if (_save.passVolumes != null)
            {
                for (int i = 0; i < _save.passVolumes.Length; i++)
                    if (_save.passVolumes[i].passId == activePass) { claimed = _save.passVolumes[i].claimedTier; break; }
            }
            int nextTier = claimed + 1;
            var resp = await _lobby.ClaimNeverExpirePassTierAsync(nextTier, activePass);
            if (resp != null && resp.save != null)
            {
                _save = resp.save;
                RefreshHeader();
                RebuildShopCards();
                SetBanner($"手记【{activePass}】第 {resp.claimedTier} 档已领取（0 数值纯外观）");
            }
            else
            {
                SetBanner($"领取第 {nextTier} 档失败（请先解锁当前手记并累计足够游历经验）");
            }
        }

        private void ClearBattleStage()
        {
            foreach (var kv in _actorWidgets)
            {
                if (kv.Value.Root != null) Destroy(kv.Value.Root);
            }
            _actorWidgets.Clear();
            _lastFxSeq = 0;
            _lastSignalSeq = 0;
        }

        private void SwitchTab(string tab)
        {
            if (_lobbyView != null) _lobbyView.SetActive(tab == "lobby");
            if (_battleView != null) _battleView.SetActive(tab == "battle");
            if (_spiritsView != null) _spiritsView.SetActive(tab == "spirits");
            if (_shopView != null) _shopView.SetActive(tab == "shop");
            if (_workshopView != null) _workshopView.SetActive(tab == "workshop");
        }

        private void RefreshHeader()
        {
            if (_topStatusText == null) return;
            string nick = _lobby?.Nickname ?? "未登录";
            int shards = _save?.spiritShards ?? 0;
            int coins = _save?.cosmeticCoins ?? 0;
            int jades = _save?.spiritJades ?? 0;
            int fortune = _save?.fortunePoints ?? 0;
            string adTag = (_save != null && _save.adFreeOwned) ? "永久免广" : "无强制插屏";
            _topStatusText.text = $"{nick} [{_platform.PlatformKey}] | 灵粹:{shards} | 外观币:{coins} | 灵石:{jades} | 福气:{fortune} | 随时玩·{adTag}";
        }

        private void UpdateRoomSummary()
        {
            if (_roomSummaryText == null) return;
            string weekLine = _rotation?.currentWeekly != null
                ? $"本周五行轮换：【{_rotation.currentWeekly.name}】 正向:{_rotation.currentWeekly.incentiveDesc} | 考验:{_rotation.currentWeekly.challengeDesc}"
                : "本周五行轮换：登录后自动同步（建房即冻结）";
            if (_currentRoom == null)
            {
                _roomSummaryText.text = $"{weekLine}\n当前备战：秘境={_selectedRegionId} | 阵法={_selectedFormationId} | 仙灵={_selectedSpiritId} | 节奏={_selectedDuration}分钟 | 补位目标={_selectedMatchTargetSize}人(上限5人)\n支持【1~5人弹性秒开】、【6位房号五黑】、【不可拆车队补位】与【一键灵偶补位】！";
                return;
            }
            string members = "";
            if (_currentRoom.members != null)
            {
                for (int i = 0; i < _currentRoom.members.Length; i++)
                {
                    var m = _currentRoom.members[i];
                    members += $"  • {m.nickname} ({m.spiritId} Lv.{m.spiritLevel})\n";
                }
            }
            string theme = string.IsNullOrEmpty(_currentRoom.sharedVisualTheme)
                ? "未装备共享节庆主题"
                : $"🧧 全队共享春节视觉主题: {_currentRoom.sharedVisualTheme} (提供者:{_currentRoom.sharedVisualOwner}, 0数值)";
            _roomSummaryText.text = $"{weekLine}\n房间号: {_currentRoom.roomCode} ({(_currentRoom.members != null ? _currentRoom.members.Length : 1)}/5人) | 秘境:{_currentRoom.regionId} | 阵法:{_currentRoom.formationId} | 冻结周常:{_currentRoom.weeklyAffixName}\n{theme}\n队伍成员:\n{members}";
        }

        private string OpeningLabel(string id)
        {
            if (_rotation?.openings != null)
            {
                for (int i = 0; i < _rotation.openings.Length; i++)
                    if (_rotation.openings[i].id == id) return _rotation.openings[i].name;
            }
            return string.IsNullOrEmpty(id) ? "默认开场技" : id;
        }

        private string PassiveLabel(string id)
        {
            if (_rotation?.passives != null)
            {
                for (int i = 0; i < _rotation.passives.Length; i++)
                    if (_rotation.passives[i].id == id) return _rotation.passives[i].name;
            }
            return string.IsNullOrEmpty(id) ? "默认被动" : id;
        }

        private async Task CycleSpiritLoadoutAsync(string spiritId, int slotIndex)
        {
            if (_save?.spirits == null || _rotation == null) return;
            SpiritProgressDto prog = null;
            for (int i = 0; i < _save.spirits.Length; i++)
                if (_save.spirits[i].spiritId == spiritId) { prog = _save.spirits[i]; break; }
            if (prog == null) return;

            string openId = prog.openingSkillId;
            string p1Id = prog.passive1Id;
            string p2Id = prog.passive2Id;

            if (slotIndex == 0 && _rotation.openings != null && _rotation.openings.Length > 0)
            {
                int idx = 0;
                for (int i = 0; i < _rotation.openings.Length; i++)
                    if (_rotation.openings[i].id == openId) { idx = (i + 1) % _rotation.openings.Length; break; }
                openId = _rotation.openings[idx].id;
            }
            else if ((slotIndex == 1 || slotIndex == 2) && _rotation.passives != null && _rotation.passives.Length > 1)
            {
                string currentId = slotIndex == 1 ? p1Id : p2Id;
                string otherId = slotIndex == 1 ? p2Id : p1Id;
                string otherGroup = "";
                for (int i = 0; i < _rotation.passives.Length; i++)
                    if (_rotation.passives[i].id == otherId) { otherGroup = _rotation.passives[i].exclusiveGroup; break; }

                int curIdx = 0;
                for (int i = 0; i < _rotation.passives.Length; i++)
                    if (_rotation.passives[i].id == currentId) { curIdx = i; break; }

                for (int step = 1; step <= _rotation.passives.Length; step++)
                {
                    var cand = _rotation.passives[(curIdx + step) % _rotation.passives.Length];
                    if (cand.id != otherId && cand.exclusiveGroup != otherGroup)
                    {
                        if (slotIndex == 1) p1Id = cand.id;
                        else p2Id = cand.id;
                        break;
                    }
                }
            }

            var updated = await _lobby.UpdateSpiritLoadoutAsync(spiritId, openId, p1Id, p2Id);
            if (updated != null)
            {
                _save = updated;
                RebuildSpiritsCards();
                SetBanner($"已免费切换构筑：{OpeningLabel(openId)} / {PassiveLabel(p1Id)} + {PassiveLabel(p2Id)}（互斥校验通过）");
            }
        }

        private void RebuildSpiritsCards()
        {
            if (_spiritsCardRow == null) return;
            for (int i = _spiritsCardRow.childCount - 1; i >= 0; i--) Destroy(_spiritsCardRow.GetChild(i).gameObject);

            var names = new Dictionary<string, string>
            {
                ["char_001"] = "葫小满 · 破绽/破甲斩",
                ["char_002"] = "桃枝 · 群攻/花影蚀劲",
                ["char_003"] = "砚山 · 援护/山岳反震",
                ["char_004"] = "铃溪 · 灵泉/生生不息"
            };
            string[] ids = { "char_001", "char_002", "char_003", "char_004" };
            for (int i = 0; i < ids.Length; i++)
            {
                var sid = ids[i];
                int lvl = 1;
                string openId = "", p1Id = "", p2Id = "";
                if (_save?.spirits != null)
                {
                    for (int j = 0; j < _save.spirits.Length; j++)
                    {
                        if (_save.spirits[j].spiritId == sid)
                        {
                            lvl = _save.spirits[j].level;
                            openId = _save.spirits[j].openingSkillId;
                            p1Id = _save.spirits[j].passive1Id;
                            p2Id = _save.spirits[j].passive2Id;
                        }
                    }
                }
                var card = CreatePanel("Card_" + sid, _spiritsCardRow, Vector2.zero, Vector2.one, new Color(0.96f, 0.94f, 0.88f, 0.96f), ArtRegistry != null ? ArtRegistry.panelMainBlank : null);
                var portraitGo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
                portraitGo.transform.SetParent(card, false);
                var pImg = portraitGo.GetComponent<Image>();
                pImg.preserveAspect = true;
                if (ArtRegistry != null) pImg.sprite = ArtRegistry.FindPortrait(sid);
                SetAnchors(pImg.rectTransform, new Vector2(0.10f, 0.48f), new Vector2(0.90f, 0.94f));

                var title = CreateText("Title", card, $"{names[sid]}\nLv.{lvl} · 4绝技全免费", 19, TextAnchor.MiddleCenter, new Color(0.12f, 0.28f, 0.22f));
                SetAnchors(title.rectTransform, new Vector2(0.05f, 0.36f), new Vector2(0.95f, 0.48f));

                var openBtn = CreateButton("Open_" + sid, card, "开场:" + OpeningLabel(openId), () => _ = CycleSpiritLoadoutAsync(sid, 0));
                SetAnchors(openBtn.GetComponent<RectTransform>(), new Vector2(0.08f, 0.26f), new Vector2(0.92f, 0.35f));

                var pRow = CreateRow("Passives_" + sid, card, new Vector2(0.08f, 0.16f), new Vector2(0.92f, 0.25f));
                CreateButton("P1_" + sid, pRow, "被动1:" + PassiveLabel(p1Id), () => _ = CycleSpiritLoadoutAsync(sid, 1));
                CreateButton("P2_" + sid, pRow, "被动2:" + PassiveLabel(p2Id), () => _ = CycleSpiritLoadoutAsync(sid, 2));

                var btn = CreateButton("Up_" + sid, card, "灵粹无痛培养", async () =>
                {
                    var updated = await _lobby.UpgradeSpiritAsync(sid);
                    if (updated != null) { _save = updated; RefreshHeader(); RebuildSpiritsCards(); SetBanner($"{names[sid]} 境界提升！"); }
                });
                SetAnchors(btn.GetComponent<RectTransform>(), new Vector2(0.08f, 0.04f), new Vector2(0.56f, 0.14f));

                var loreBtn = CreateButton("Lore_" + sid, card, "仙灵小传", () => ShowSpiritChronicle(sid));
                SetAnchors(loreBtn.GetComponent<RectTransform>(), new Vector2(0.58f, 0.04f), new Vector2(0.92f, 0.14f));
            }
        }

        private void ShowSpiritChronicle(string spiritId)
        {
            if (_chronicle?.entries == null) { SetBanner("仙灵手札加载中..."); return; }
            for (int i = 0; i < _chronicle.entries.Length; i++)
            {
                var e = _chronicle.entries[i];
                if (e.spiritId == spiritId)
                {
                    string txt = $"【{e.title} · {e.origin}】{e.story} {e.anecdote}";
                    if (_spiritChronicleText != null) _spiritChronicleText.text = txt;
                    SetBanner(txt);
                    return;
                }
            }
        }

        private void RebuildShopCards()
        {
            if (_shopCardGrid == null || _shopCatalog?.items == null) return;
            for (int i = _shopCardGrid.childCount - 1; i >= 0; i--) Destroy(_shopCardGrid.GetChild(i).gameObject);

            var filtered = new List<ShopItemDto>();
            for (int i = 0; i < _shopCatalog.items.Length; i++)
            {
                var it = _shopCatalog.items[i];
                if (MatchesShopCategory(it.category, _shopCategoryFilter)) filtered.Add(it);
            }

            const int pageSize = 8;
            int totalPages = Mathf.Max(1, Mathf.CeilToInt(filtered.Count / (float)pageSize));
            _shopPageIndex = Mathf.Clamp(_shopPageIndex, 0, totalPages - 1);
            int start = _shopPageIndex * pageSize;
            int end = Mathf.Min(start + pageSize, filtered.Count);

            if (_shopPageText != null)
            {
                _shopPageText.text = $"第 {_shopPageIndex + 1}/{totalPages} 页（共 {filtered.Count} 件 0数值纯外观）";
            }

            bool iapOk = _compliance == null || _compliance.iapAllowed;
            for (int i = start; i < end; i++)
            {
                var it = filtered[i];
                bool owned = _save?.ownedCosmetics != null && Array.IndexOf(_save.ownedCosmetics, it.id) >= 0;
                var card = CreatePanel("Shop_" + it.id, _shopCardGrid, Vector2.zero, Vector2.one, new Color(0.97f, 0.95f, 0.89f, 0.97f));

                var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(card, false);
                var iconImg = iconGo.GetComponent<Image>();
                iconImg.preserveAspect = true;
                if (ArtRegistry != null) iconImg.sprite = ArtRegistry.FindShopIcon(it.iconKey);
                if (iconImg.sprite == null && RemoteAssetLoader != null && !string.IsNullOrEmpty(it.iconKey))
                {
                    _ = ApplyRemoteSpriteAsync(iconImg, it.iconKey);
                }
                SetAnchors(iconImg.rectTransform, new Vector2(0.24f, 0.50f), new Vector2(0.76f, 0.92f));

                string priceTag = it.currency == "jades" ? $"灵石:{it.priceJades}(¥{it.priceCny / 100f:0.#})" : $"游历外观币:{it.priceCoins}";
                var lbl = CreateText("Info", card, $"{it.name}\n0 数值纯外观 | {priceTag}", 16, TextAnchor.MiddleCenter, new Color(0.12f, 0.28f, 0.22f));
                SetAnchors(lbl.rectTransform, new Vector2(0.04f, 0.24f), new Vector2(0.96f, 0.49f));

                var capturedId = it.id;
                var btnRow = CreateRow("CardOps_" + it.id, card, new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.22f));
                if (iapOk)
                {
                    var btn = CreateButton("Buy_" + it.id, btnRow, owned ? "已拥有" : "明码直购", () => _ = BuyFairItemAsync(capturedId));
                    btn.interactable = !owned || it.category == "celebration_firework" || it.category == "loadout_slot" || it.category == "replay_slot";
                }
                if (!owned && (it.category == "skin" || it.category == "companion_pet" || it.category == "drop_skin" || it.category == "room_theme" || it.category == "formation_sigil" || it.category == "damage_skin" || it.category == "emote_pack" || it.category == "banner"))
                {
                    CreateButton("Trial_" + it.id, btnRow, it.category == "companion_pet" ? "1局试带" : "1局试穿", () => _ = StartTrialForItemAsync(capturedId));
                }
            }

            if (_passSummaryText != null && _save != null)
            {
                string activeVol = string.IsNullOrEmpty(_save.activePassId) ? "pass_spring_journey" : _save.activePassId;
                int volXp = _save.passXp;
                int volClaimed = _save.passClaimedTier;
                if (_save.passVolumes != null)
                {
                    for (int i = 0; i < _save.passVolumes.Length; i++)
                    {
                        if (_save.passVolumes[i].passId == activeVol)
                        {
                            volXp = _save.passVolumes[i].xp;
                            volClaimed = _save.passVolumes[i].claimedTier;
                            break;
                        }
                    }
                }
                _passSummaryText.text =
                    $"【永不绝版手记(4册)】在研:{activeVol} | 经验:{volXp} | 已领:{volClaimed}/4 | 永久免广:{_save.adFreeOwned} | 永久福气:{_save.fortunePoints}/300 (获赞:{_save.cheerReceived})";
            }
            if (_voluntaryAdButton != null)
                _voluntaryAdButton.gameObject.SetActive(_compliance == null || _compliance.iaaAllowed);
            if (_buyPassButton != null)
                _buyPassButton.gameObject.SetActive(iapOk);
            if (_buyBundleButton != null)
                _buyBundleButton.gameObject.SetActive(iapOk);
            if (_buyFestBoxButton != null)
                _buyFestBoxButton.gameObject.SetActive(iapOk);
            if (_topupJadesButton != null)
                _topupJadesButton.gameObject.SetActive(iapOk);
        }

        private void SetBanner(string msg)
        {
            if (_logBannerText != null) _logBannerText.text = msg;
        }

        private void BuildRuntimeUI()
        {
            if (SafeRoot == null) return;
            var focusables = new List<Selectable>();

            // Top bar with painted Logo + status
            var topBar = CreatePanel("TopBar", SafeRoot, new Vector2(0, 0.91f), new Vector2(1, 1), new Color(0.10f, 0.23f, 0.18f, 0.95f));
            if (ArtRegistry != null && ArtRegistry.logoHorizontal != null)
            {
                var logoGo = new GameObject("Logo", typeof(RectTransform), typeof(Image));
                logoGo.transform.SetParent(topBar, false);
                var lImg = logoGo.GetComponent<Image>();
                lImg.sprite = ArtRegistry.logoHorizontal;
                lImg.preserveAspect = true;
                SetAnchors(lImg.rectTransform, new Vector2(0.01f, 0.08f), new Vector2(0.17f, 0.92f));
            }
            _topStatusText = CreateText("TopStatus", topBar, "《葫里乾坤》加载中...", 22, TextAnchor.MiddleLeft, Color.white);
            SetAnchors(_topStatusText.rectTransform, new Vector2(0.18f, 0.08f), new Vector2(0.86f, 0.92f));
            _audioPresetButton = CreateButton("BtnAudioVol", topBar, AudioManager != null ? AudioManager.GetStatusLabel() : "🔊高(0dB)", () =>
            {
                AudioManager?.CycleVolumePreset();
                SetButtonText(_audioPresetButton, AudioManager != null ? AudioManager.GetStatusLabel() : "🔊高(0dB)");
            });
            SetAnchors(_audioPresetButton.GetComponent<RectTransform>(), new Vector2(0.87f, 0.14f), new Vector2(0.99f, 0.86f));

            // Nav bar
            var navBar = CreatePanel("NavBar", SafeRoot, new Vector2(0, 0.83f), new Vector2(1, 0.91f), new Color(0.15f, 0.30f, 0.24f, 0.94f));
            var navLayout = navBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            navLayout.spacing = 12;
            navLayout.padding = new RectOffset(16, 16, 8, 8);
            navLayout.childControlWidth = true;
            navLayout.childControlHeight = true;

            focusables.Add(CreateButton("TabLobby", navBar, "庭院开黑大厅", () => SwitchTab("lobby")));
            focusables.Add(CreateButton("TabBattle", navBar, "多人回合战场", () => SwitchTab("battle")));
            focusables.Add(CreateButton("TabSpirits", navBar, "仙灵图鉴(零抽卡)", () => { RebuildSpiritsCards(); SwitchTab("spirits"); }));
            focusables.Add(CreateButton("TabShop", navBar, "霓裳阁(0数值/灵宠/手记)", () => { RebuildShopCards(); SwitchTab("shop"); }));
            focusables.Add(CreateButton("TabWorkshop", navBar, "自定义PVE工坊(6位分享码)", () => { _ = RefreshPveTemplatesAsync(); SwitchTab("workshop"); }));

            // Main content area
            var content = CreatePanel("ContentRoot", SafeRoot, new Vector2(0, 0.08f), new Vector2(1, 0.83f), new Color(0.93f, 0.90f, 0.82f, 0.96f));

            // 1) Lobby view with painted courtyard backdrop
            _lobbyView = CreatePanel("LobbyView", content, Vector2.zero, Vector2.one, Color.white).gameObject;
            var lobbyImg = _lobbyView.GetComponent<Image>();
            if (ArtRegistry != null && ArtRegistry.courtyardBg != null)
            {
                lobbyImg.sprite = ArtRegistry.courtyardBg;
                lobbyImg.color = new Color(1f, 1f, 1f, 0.92f);
            }
            var lobbyRt = _lobbyView.GetComponent<RectTransform>();
            var summaryPlate = CreatePanel("RoomSummaryPlate", lobbyRt, new Vector2(0.03f, 0.60f), new Vector2(0.97f, 0.96f), new Color(0.96f, 0.93f, 0.85f, 0.92f), ArtRegistry != null ? ArtRegistry.panelMainBlank : null);
            _roomSummaryText = CreateText("RoomSummary", summaryPlate, "", 21, TextAnchor.UpperLeft, new Color(0.12f, 0.27f, 0.21f));
            Stretch(_roomSummaryText.rectTransform, 24, 14, 24, 14);

            var regionRow = CreateRow("RegionRow", lobbyRt, new Vector2(0.03f, 0.47f), new Vector2(0.97f, 0.57f));
            string[] regionIds = { "huliyun", "taoxi", "qinghuang", "mozhao", "yuelian", "yunfeng" };
            string[] regionNames = { "葫云观", "桃溪桥畔", "青篁石庭", "墨沼石台", "月莲池", "云峰灵台" };
            for (int i = 0; i < regionIds.Length; i++)
            {
                var rid = regionIds[i];
                CreateButton("Region_" + rid, regionRow, regionNames[i], () => { _selectedRegionId = rid; UpdateRoomSummary(); });
            }

            var formRow = CreateRow("FormationRow", lobbyRt, new Vector2(0.03f, 0.35f), new Vector2(0.97f, 0.45f));
            string[] fIds = { "tianfu", "dizai", "fengyang", "yunchui", "huyi" };
            string[] fNames = { "天覆阵(攻)", "地载阵(盾)", "风扬阵(速)", "云垂阵(疗)", "虎翼阵(破绽)" };
            for (int i = 0; i < fIds.Length; i++)
            {
                var fid = fIds[i];
                CreateButton("Form_" + fid, formRow, fNames[i], () => { _selectedFormationId = fid; UpdateRoomSummary(); });
            }

            var spiritRow = CreateRow("SpiritRow", lobbyRt, new Vector2(0.03f, 0.22f), new Vector2(0.97f, 0.33f));
            string[] sIds = { "char_001", "char_002", "char_003", "char_004" };
            string[] sNames = { "葫小满(攻)", "桃枝(群)", "砚山(盾)", "铃溪(奶)" };
            for (int i = 0; i < sIds.Length; i++)
            {
                var sid = sIds[i];
                CreateButton("Spirit_" + sid, spiritRow, sNames[i], () => { _selectedSpiritId = sid; UpdateRoomSummary(); });
            }
            CreateButton("Dur3", spiritRow, "3分钟速局", () => { _selectedDuration = 3; UpdateRoomSummary(); });
            CreateButton("Dur6", spiritRow, "6分钟标准", () => { _selectedDuration = 6; UpdateRoomSummary(); });
            CreateButton("Dur12", spiritRow, "12分钟秘境", () => { _selectedDuration = 12; UpdateRoomSummary(); });
            CreateButton("AffixEndless", spiritRow, "词缀:无尽试炼", () => { ToggleAffix("endless"); UpdateRoomSummary(); });
            _matchTargetSizeButton = CreateButton("MatchSize", spiritRow, "补位:4人", () =>
            {
                _selectedMatchTargetSize = _selectedMatchTargetSize >= 5 ? 2 : _selectedMatchTargetSize + 1;
                SetButtonText(_matchTargetSizeButton, $"补位:{_selectedMatchTargetSize}人");
                UpdateRoomSummary();
            });
            _vowToggleButton = CreateButton("VowToggle", spiritRow, "誓约:0条", () =>
            {
                int[] presets = { 0, 1, 3, 7, 15 };
                int next = 0;
                for (int i = 0; i < presets.Length; i++)
                    if (presets[i] == _selectedVowMask) { next = presets[(i + 1) % presets.Length]; break; }
                _selectedVowMask = next;
                int cnt = ((next & 1) != 0 ? 1 : 0) + ((next & 2) != 0 ? 1 : 0) + ((next & 4) != 0 ? 1 : 0) + ((next & 8) != 0 ? 1 : 0);
                SetButtonText(_vowToggleButton, $"誓约:{cnt}条");
                UpdateRoomSummary();
            });

            var actionRow = CreateRow("LobbyActionRow", lobbyRt, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.19f));
            focusables.Add(CreateButton("BtnCreateRoom", actionRow, "创建开黑房", () => _ = CreateRoomAsync()));
            focusables.Add(CreateButton("BtnStartBattle", actionRow, "现有人数秒开", () => _ = StartBattleAsync()));
            focusables.Add(CreateButton("BtnMatchBackfill", actionRow, "车队补位匹配", () => _ = EnqueueMatchAsync()));
            focusables.Add(CreateButton("BtnFillAi", actionRow, "灵偶补位秒开", () => _ = FillAiMatchAsync()));
            focusables.Add(CreateButton("BtnCfgAi", actionRow, "编自定义灵偶", () => _ = ConfigureCustomAiCompanionAsync()));
            focusables.Add(CreateButton("BtnCelebrate", actionRow, "🧧爆竹/醒狮/抱拳", () => _ = CastOrClaimCelebrationAsync()));
            _joinCodeInput = CreateInputField("JoinCodeInput", actionRow, "房号或约战卡");
            CreateButton("BtnJoinRoom", actionRow, "加入/应战", () => _ = JoinRoomByCodeAsync(_joinCodeInput.text));
            UpdateRoomSummary();

            // 2) Battle view (ShakeRoot -> BattlePlate -> Actors -> 22-VFX & Popup Layer -> HUD)
            _battleView = CreatePanel("BattleView", content, Vector2.zero, Vector2.one, new Color(0.08f, 0.14f, 0.12f, 1f)).gameObject;
            var battleRt = _battleView.GetComponent<RectTransform>();
            _battleShakeRoot = CreatePanel("BattleShakeRoot", battleRt, Vector2.zero, Vector2.one, new Color(0, 0, 0, 0));

            var plateGo = new GameObject("BattlePlate", typeof(RectTransform), typeof(Image));
            plateGo.transform.SetParent(_battleShakeRoot, false);
            _battlePlateImage = plateGo.GetComponent<Image>();
            if (ArtRegistry != null) _battlePlateImage.sprite = ArtRegistry.FindRegionPlate(_selectedRegionId);
            Stretch(_battlePlateImage.rectTransform, 0, 0, 0, 0);

            _battleStageRoot = CreatePanel("BattleStage", _battleShakeRoot, Vector2.zero, Vector2.one, new Color(0, 0, 0, 0));
            _vfxRoot = CreatePanel("VfxAndPopupRoot", _battleShakeRoot, Vector2.zero, Vector2.one, new Color(0, 0, 0, 0));

            var hudBar = CreatePanel("BattleHud", battleRt, new Vector2(0.01f, 0.88f), new Vector2(0.99f, 0.99f), new Color(0.08f, 0.18f, 0.14f, 0.90f));
            _battleHudText = CreateText("BattleHudLeft", hudBar, "等待进入多人战局...", 19, TextAnchor.MiddleLeft, new Color(0.92f, 0.96f, 0.92f));
            SetAnchors(_battleHudText.rectTransform, new Vector2(0.01f, 0.06f), new Vector2(0.41f, 0.94f));
            _battleHudCenterText = CreateText("BattleHudCenter", hudBar, "🔥灵火 --   ✦共鸣 --", 21, TextAnchor.MiddleCenter, new Color(1f, 0.90f, 0.48f));
            SetAnchors(_battleHudCenterText.rectTransform, new Vector2(0.42f, 0.06f), new Vector2(0.68f, 0.94f));
            _battleHudRightText = CreateText("BattleHudRight", hudBar, "延迟:--", 18, TextAnchor.MiddleRight, new Color(0.76f, 0.92f, 0.86f));
            SetAnchors(_battleHudRightText.rectTransform, new Vector2(0.69f, 0.06f), new Vector2(0.99f, 0.94f));

            var tipBar = CreatePanel("SkillTooltipBar", battleRt, new Vector2(0.01f, 0.18f), new Vector2(0.99f, 0.23f), new Color(0.07f, 0.15f, 0.12f, 0.82f));
            _skillTooltipText = CreateText("SkillTooltipText", tipBar, "【战术提示】按键 [1-5] 释放招式 · [R] 乾坤共鸣 · [F1-F4] 队友快捷信号 · 手柄支持十字键/摇杆导航", 17, TextAnchor.MiddleLeft, new Color(0.96f, 0.92f, 0.78f));
            Stretch(_skillTooltipText.rectTransform, 14, 2, 14, 2);

            var skillRow = CreateRow("BattleSkillsCore", battleRt, new Vector2(0.01f, 0.095f), new Vector2(0.99f, 0.175f));
            _basicButton = CreateButton("BtnBasic", skillRow, "[1] 普攻", () => BattleClient?.SendAction("basic"));
            _skill1Button = CreateButton("BtnSkill1", skillRow, "[2] 绝技一", () => BattleClient?.SendAction("skill1"));
            _skill2Button = CreateButton("BtnSkill2", skillRow, "[3] 绝技二", () => BattleClient?.SendAction("skill2"));
            _skill3Button = CreateButton("BtnSkill3", skillRow, "[4] 绝技三", () => BattleClient?.SendAction("skill3"));
            _guardButton = CreateButton("BtnGuard", skillRow, "[5] 守势", () => BattleClient?.SendAction("guard"));
            _resonanceButton = CreateButton("BtnResonance", skillRow, "[R] 乾坤共鸣", () => BattleClient?.SendResonance());
            _autoButton = CreateButton("BtnAuto", skillRow, "[A] 智能托管", () => BattleClient?.SendToggleAuto());

            var utilRow = CreateRow("BattleSkillsUtil", battleRt, new Vector2(0.01f, 0.015f), new Vector2(0.99f, 0.088f));
            CreateButton("Sig1", utilRow, "[F1] 集火", () => BattleClient?.SendQuickSignal("focus_fire"));
            CreateButton("Sig2", utilRow, "[F2] 盾奶", () => BattleClient?.SendQuickSignal("need_shield_heal"));
            CreateButton("Sig3", utilRow, "[F3] 共鸣", () => BattleClient?.SendQuickSignal("trigger_resonance"));
            CreateButton("Sig4", utilRow, "[F4] 稳守", () => BattleClient?.SendQuickSignal("hold_steady"));
            _extractButton = CreateButton("BtnExtract", utilRow, "无尽撤离", () => BattleClient?.SendExtract());
            _extractButton.gameObject.SetActive(false);
            _rewindTurnButton = CreateButton("BtnRewind", utilRow, "⏳乾坤倒转(1次)", () => _ = TriggerBattleRewindTurnAsync());
            _rewindTurnButton.gameObject.SetActive(false);
            _shareChallengeButton = CreateButton("BtnShareCard", utilRow, "签发约战卡", () => _ = ShareChallengeCardAsync());
            _shareChallengeButton.gameObject.SetActive(false);
            _pinReplayButton = CreateButton("BtnPinReplay", utilRow, "珍藏战报", () => _ = PinLatestReplayAsync());
            _pinReplayButton.gameObject.SetActive(false);

            // Curio vote overlay
            _curioPanel = CreatePanel("CurioOverlay", battleRt, new Vector2(0.14f, 0.24f), new Vector2(0.86f, 0.78f), new Color(0.13f, 0.24f, 0.19f, 0.96f)).gameObject;
            var curioRt = _curioPanel.GetComponent<RectTransform>();
            _battleCurioText = CreateText("CurioTitle", curioRt, "联机奇遇三选一", 26, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.65f));
            SetAnchors(_battleCurioText.rectTransform, new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.95f));
            var cRow = CreateRow("CurioChoices", curioRt, new Vector2(0.05f, 0.28f), new Vector2(0.95f, 0.72f));
            for (int i = 0; i < 3; i++) _curioButtons[i] = CreateButton("CurioOpt_" + i, cRow, "奇遇", null);
            var cOps = CreateRow("CurioOps", curioRt, new Vector2(0.12f, 0.06f), new Vector2(0.88f, 0.22f));
            CreateButton("BtnReroll", cOps, "灵骰重随", () => BattleClient?.SendCurioReroll());
            _curioAdRerollButton = CreateButton("BtnAdReroll", cOps, "自愿激励重随(1次)", () => _ = TriggerBattleAdRerollAsync());
            _curioAdRerollButton.gameObject.SetActive(false);
            CreateButton("BtnSkip", cOps, "跳过换灵粹(+35)", () => BattleClient?.SendCurioSkip());
            _curioPanel.SetActive(false);

            // Reconnecting overlay
            _reconnectOverlay = CreatePanel("ReconnectOverlay", battleRt, new Vector2(0.28f, 0.40f), new Vector2(0.72f, 0.60f), new Color(0.08f, 0.14f, 0.12f, 0.94f)).gameObject;
            _reconnectOverlayText = CreateText("ReconnectText", _reconnectOverlay.transform, "正在重领票据重连...", 24, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.55f));
            Stretch(_reconnectOverlayText.rectTransform, 16, 12, 16, 12);
            _reconnectOverlay.SetActive(false);

            // 3) Spirits view with 4 painted character portrait cards
            _spiritsView = CreatePanel("SpiritsView", content, Vector2.zero, Vector2.one, new Color(0.92f, 0.89f, 0.80f, 1f)).gameObject;
            var spRt = _spiritsView.GetComponent<RectTransform>();
            var spTitle = CreateText("SpiritsHeader", spRt, "【仙灵图鉴 · 仙灵小传 · 永久构筑预设】全部 4 位首发仙灵零抽卡免费开放", 22, TextAnchor.MiddleCenter, new Color(0.12f, 0.28f, 0.22f));
            SetAnchors(spTitle.rectTransform, new Vector2(0.03f, 0.90f), new Vector2(0.97f, 0.98f));
            _spiritsCardRow = CreateRow("SpiritsCards", spRt, new Vector2(0.03f, 0.16f), new Vector2(0.97f, 0.88f));
            _spiritChronicleText = CreateText("ChronicleLine", spRt, "点击任意仙灵卡片的【仙灵小传】阅读观内轶事（纯叙事 0 数值）", 18, TextAnchor.MiddleLeft, new Color(0.16f, 0.28f, 0.22f));
            SetAnchors(_spiritChronicleText.rectTransform, new Vector2(0.03f, 0.08f), new Vector2(0.68f, 0.15f));
            var presetRow = CreateRow("PresetOps", spRt, new Vector2(0.69f, 0.07f), new Vector2(0.97f, 0.15f));
            CreateButton("SavePreset", presetRow, "存构筑预设", () => _ = QuickSavePresetSlotAsync());
            CreateButton("UnlockPreset", presetRow, "买断+1预设槽(¥6)", () => _ = UnlockPermanentLoadoutSlotAsync());
            RebuildSpiritsCards();

            // 4) Fair Shop & Never-Expiring Pass view with icon cards
            _shopView = CreatePanel("ShopView", content, Vector2.zero, Vector2.one, new Color(0.92f, 0.89f, 0.80f, 1f)).gameObject;
            var shRt = _shopView.GetComponent<RectTransform>();
            _passSummaryText = CreateText("PassSummary", shRt, "【霓裳阁 · 零 Pay-to-Win 良心商业化】所有商品硬约束 combatBonus == 0", 20, TextAnchor.MiddleCenter, new Color(0.12f, 0.28f, 0.22f));
            SetAnchors(_passSummaryText.rectTransform, new Vector2(0.03f, 0.91f), new Vector2(0.97f, 0.98f));

            var filterRow = CreateRow("ShopFilterRow", shRt, new Vector2(0.03f, 0.83f), new Vector2(0.97f, 0.90f));
            CreateButton("CatAll", filterRow, "全部外观", () => { _shopCategoryFilter = "all"; _shopPageIndex = 0; RebuildShopCards(); });
            CreateButton("CatPets", filterRow, "祥瑞灵宠", () => { _shopCategoryFilter = "pet"; _shopPageIndex = 0; RebuildShopCards(); });
            CreateButton("CatSkins", filterRow, "角色皮肤", () => { _shopCategoryFilter = "skin"; _shopPageIndex = 0; RebuildShopCards(); });
            CreateButton("CatFx", filterRow, "掉落/阵纹/飘字", () => { _shopCategoryFilter = "vfx"; _shopPageIndex = 0; RebuildShopCards(); });
            CreateButton("CatRoom", filterRow, "房景/庆典/战旗", () => { _shopCategoryFilter = "room"; _shopPageIndex = 0; RebuildShopCards(); });
            CreateButton("CatPass", filterRow, "手记/免广/DLC", () => { _shopCategoryFilter = "pass"; _shopPageIndex = 0; RebuildShopCards(); });
            CreateButton("ShopPrev", filterRow, "◀ 上一页", () => { _shopPageIndex = Mathf.Max(0, _shopPageIndex - 1); RebuildShopCards(); });
            _shopPageText = CreateText("ShopPageText", filterRow, "第 1/1 页", 17, TextAnchor.MiddleCenter, new Color(0.12f, 0.28f, 0.22f));
            CreateButton("ShopNext", filterRow, "下一页 ▶", () => { _shopPageIndex++; RebuildShopCards(); });

            var gridRt = CreatePanel("ShopGrid", shRt, new Vector2(0.03f, 0.21f), new Vector2(0.97f, 0.82f), new Color(0, 0, 0, 0));
            var grid = gridRt.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(410f, 200f);
            grid.spacing = new Vector2(18f, 14f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            grid.childAlignment = TextAnchor.UpperCenter;
            _shopCardGrid = gridRt;

            var shRow = CreateRow("ShopActions", shRt, new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.18f));
            _passCycleButton = CreateButton("CyclePass", shRow, "切换手记书架(1~4册)", () => _ = CyclePassVolumeAsync());
            _buyPassButton = CreateButton("BuyPass", shRow, "解锁当前手记", () => _ = BuyFairItemAsync(_save?.activePassId ?? "pass_spring_journey"));
            CreateButton("ClaimPass", shRow, "领手记档位", () => _ = ClaimNextPassTierAsync());
            CreateButton("ClaimOverflow", shRow, "往季追忆溢出", () => _ = ClaimPassOverflowAsync());
            _buyBundleButton = CreateButton("BuyBundle", shRow, "缺口8.5折补齐包", () => _ = BuyFirstAvailableBundleAsync());
            _buyFestBoxButton = CreateButton("BuyFestBox", shRow, "节庆四选一匣", () => _ = BuyFestivalBoxAsync());
            _topupJadesButton = CreateButton("TopupJades", shRow, "合规充灵石(¥18)", () => _ = TopupJadesQuickAsync());
            _voluntaryAdButton = CreateButton("VoluntaryAd", shRow, "自愿激励视频", () => _ = TriggerVoluntaryAdAsync());

            // 5) Custom PVE Tactical Template Workshop (create, tune sliders, generate 6-char share code, one-click room!)
            _workshopView = CreatePanel("WorkshopView", content, Vector2.zero, Vector2.one, new Color(0.93f, 0.90f, 0.82f, 1f)).gameObject;
            var wsRt = _workshopView.GetComponent<RectTransform>();
            var wsHeader = CreateText("WorkshopHeader", wsRt, "【自定义 PVE 战术工坊】调校拟人 AI 性格/虚晃频率/大模型军师 → 生成 6 位分享码与好友/观众一键开黑（服务端安全限幅防刷）", 19, TextAnchor.MiddleCenter, new Color(0.12f, 0.28f, 0.22f));
            SetAnchors(wsHeader.rectTransform, new Vector2(0.03f, 0.90f), new Vector2(0.97f, 0.98f));

            var wsCfgPlate = CreatePanel("WorkshopCfgPlate", wsRt, new Vector2(0.03f, 0.66f), new Vector2(0.97f, 0.89f), new Color(0.97f, 0.95f, 0.89f, 0.96f), ArtRegistry != null ? ArtRegistry.panelMainBlank : null);
            _tplConfigSummaryText = CreateText("TplConfigSummary", wsCfgPlate, "", 20, TextAnchor.MiddleLeft, new Color(0.12f, 0.27f, 0.21f));
            Stretch(_tplConfigSummaryText.rectTransform, 20, 10, 20, 10);

            var wsTuneRow = CreateRow("WorkshopTuneRow", wsRt, new Vector2(0.03f, 0.52f), new Vector2(0.97f, 0.64f));
            _tplNameInput = CreateInputField("TplNameInput", wsTuneRow, "模板名(如:虚晃试炼)");
            CreateButton("TplPersonality", wsTuneRow, "AI性格:轮换", () => { _tplPersonalityIdx = (_tplPersonalityIdx + 1) % 5; RefreshWorkshopSummary(); });
            CreateButton("TplHp", wsTuneRow, "血量倍率+0.2", () => { _tplHpScale = _tplHpScale >= 2.0f ? 0.60f : Mathf.Round((_tplHpScale + 0.20f) * 100f) / 100f; RefreshWorkshopSummary(); });
            CreateButton("TplSpd", wsTuneRow, "移速倍率+0.15", () => { _tplSpeedScale = _tplSpeedScale >= 1.45f ? 0.75f : Mathf.Round((_tplSpeedScale + 0.15f) * 100f) / 100f; RefreshWorkshopSummary(); });
            CreateButton("TplSpawn", wsTuneRow, "刷怪倍率+0.25", () => { _tplSpawnScale = _tplSpawnScale >= 1.45f ? 0.75f : Mathf.Round((_tplSpawnScale + 0.25f) * 100f) / 100f; RefreshWorkshopSummary(); });
            CreateButton("TplFeint", wsTuneRow, "虚晃频率+15%", () => { _tplFeintRatePct = _tplFeintRatePct >= 60 ? 0 : _tplFeintRatePct + 15; RefreshWorkshopSummary(); });
            CreateButton("TplLlm", wsTuneRow, "免费智脑:开关", () => { _tplLlmEnabled = !_tplLlmEnabled; RefreshWorkshopSummary(); });
            CreateButton("TplEgg", wsTuneRow, "趣味彩蛋:轮换", () => { _tplFunEggIdx = (_tplFunEggIdx + 1) % 4; RefreshWorkshopSummary(); });

            var wsActRow = CreateRow("WorkshopActRow", wsRt, new Vector2(0.03f, 0.37f), new Vector2(0.97f, 0.49f));
            CreateButton("BtnSaveTpl", wsActRow, "保存并生成6位分享码", () => _ = SaveCustomPveTemplateAsync());
            _tplShareCodeInput = CreateInputField("TplShareCodeInput", wsActRow, "输入6位分享码(如XM8888)");
            CreateButton("BtnPlayShareCode", wsActRow, "按码一键开黑建房", () => _ = CreateRoomFromShareCodeAsync(_tplShareCodeInput.text));
            CreateButton("BtnPlayOfficialFeint", wsActRow, "试玩官方【XM8888虚晃演武】", () => _ = CreateRoomFromShareCodeAsync("XM8888"));
            CreateButton("BtnRefreshTpls", wsActRow, "刷新工坊列表", () => _ = RefreshPveTemplatesAsync());

            var wsListPlate = CreatePanel("WorkshopListPlate", wsRt, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.35f), new Color(0.96f, 0.94f, 0.87f, 0.95f));
            _tplListSummaryText = CreateText("TplListSummary", wsListPlate, "点击【刷新工坊列表】查看官方与玩家分享的 6 位码 PVE 战术模板", 18, TextAnchor.UpperLeft, new Color(0.14f, 0.28f, 0.22f));
            Stretch(_tplListSummaryText.rectTransform, 18, 10, 18, 10);
            RefreshWorkshopSummary();

            // Bottom log banner
            var bottomBar = CreatePanel("BottomBanner", SafeRoot, new Vector2(0, 0), new Vector2(1, 0.08f), new Color(0.10f, 0.20f, 0.16f, 0.95f));
            _logBannerText = CreateText("BannerText", bottomBar, "《葫里乾坤》就绪", 21, TextAnchor.MiddleLeft, new Color(0.96f, 0.92f, 0.78f));
            Stretch(_logBannerText.rectTransform, 18, 4, 18, 4);

            if (InputController != null) InputController.FocusRing = focusables.ToArray();
            if (EventSystem.current != null && focusables.Count > 0)
            {
                EventSystem.current.SetSelectedGameObject(focusables[0].gameObject);
            }
        }

        private void ToggleAffix(string affix)
        {
            if (!_selectedAffixes.Add(affix)) _selectedAffixes.Remove(affix);
        }

        private Font LoadUiFont()
        {
            var builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (builtin != null) return builtin;
            return Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 24);
        }

        private RectTransform CreatePanel(string name, Transform parent, Vector2 min, Vector2 max, Color color, Sprite bg = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            if (bg != null) { img.sprite = bg; img.type = Image.Type.Sliced; }
            var rt = go.GetComponent<RectTransform>();
            SetAnchors(rt, min, max);
            return rt;
        }

        private RectTransform CreateRow(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var rt = CreatePanel(name, parent, min, max, new Color(0, 0, 0, 0));
            var hl = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 10;
            hl.childControlWidth = true;
            hl.childControlHeight = true;
            return rt;
        }

        private Text CreateText(string name, Transform parent, string value, int fontSize, TextAnchor align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<Text>();
            txt.font = _uiFont;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color;
            txt.text = value;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private Button CreateButton(string name, Transform parent, string label, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            if (ArtRegistry != null && ArtRegistry.buttonPrimaryNormal != null)
            {
                img.sprite = ArtRegistry.buttonPrimaryNormal;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
            else
            {
                img.color = new Color(0.18f, 0.42f, 0.32f, 1f);
            }
            var btn = go.GetComponent<Button>();
            btn.onClick.AddListener(() =>
            {
                AudioManager?.PlaySfx("ui_click", 0.65f);
                onClick?.Invoke();
            });
            var txt = CreateText("Label", go.transform, label, 20, TextAnchor.MiddleCenter, Color.white);
            Stretch(txt.rectTransform, 8, 4, 8, 4);
            return btn;
        }

        private static readonly string[] WorkshopPersonalities = { "feinter", "flanker", "kiter", "disruptor", "balanced" };
        private static readonly string[] WorkshopPersonalityLabels = { "虚晃博弈(feinter)", "绕背突袭(flanker)", "拉扯风筝(kiter)", "断救压制(disruptor)", "均衡灵机(balanced)" };
        private static readonly string[] WorkshopFunEggs = { "", "golden_toad_rain", "reverse_polarity", "giant_crit_banter" };
        private static readonly string[] WorkshopFunEggLabels = { "关闭", "金蟾元宝雨", "阴阳易势彩蛋", "暴击整活喊话" };

        private void RefreshWorkshopSummary()
        {
            if (_tplConfigSummaryText == null) return;
            string pLabel = WorkshopPersonalityLabels[_tplPersonalityIdx % WorkshopPersonalityLabels.Length];
            string eggLabel = WorkshopFunEggLabels[_tplFunEggIdx % WorkshopFunEggLabels.Length];
            string codeNote = string.IsNullOrEmpty(_lastCreatedShareCode) ? "保存后自动生成 6 位分享码" : $"最新分享码：【{_lastCreatedShareCode}】";
            _tplConfigSummaryText.text =
                $"拟人 AI 性格：{pLabel} | 血量：{_tplHpScale:0.00}x | 移速：{_tplSpeedScale:0.00}x | 刷怪：{_tplSpawnScale:0.00}x | 虚晃率：{_tplFeintRatePct}%\n" +
                $"免费大模型慢脑军师：{(_tplLlmEnabled ? "开启(自动追踪最新免费源)" : "关闭(纯本地快脑)")} | 趣味彩蛋：{eggLabel} | 秘境：{_selectedRegionId} | {codeNote}";
        }

        private async Task RefreshPveTemplatesAsync()
        {
            if (_lobby == null) return;
            var res = await _lobby.ListPveTemplatesAsync();
            if (res?.templates == null) return;
            _pveTemplates = res.templates;
            if (_tplListSummaryText != null)
            {
                string lines = "【社区与官方自定义 PVE 模板（输入 6 位码一键开黑）】\n";
                int lim = Mathf.Min(_pveTemplates.Length, 6);
                for (int i = 0; i < lim; i++)
                {
                    var t = _pveTemplates[i];
                    lines += $"  • [{t.shareCode}] {t.name} — 性格:{t.aiPersonality} · 血{t.enemyHpScale:0.0}x/速{t.enemySpeedScale:0.0}x/虚晃{t.feintRatePct}% · 智脑:{(t.llmDirectorEnabled ? "开" : "关")} · 已玩{t.playCount}次\n";
                }
                _tplListSummaryText.text = lines;
            }
        }

        private async Task SaveCustomPveTemplateAsync()
        {
            if (_lobby == null) return;
            string name = _tplNameInput != null && !string.IsNullOrWhiteSpace(_tplNameInput.text)
                ? _tplNameInput.text.Trim()
                : "道友虚晃试炼";
            var created = await _lobby.CreatePveTemplateAsync(new CustomPveTemplateDto
            {
                name = name,
                regionId = _selectedRegionId,
                durationMinutes = _selectedDuration,
                aiPersonality = WorkshopPersonalities[_tplPersonalityIdx % WorkshopPersonalities.Length],
                enemyHpScale = _tplHpScale,
                enemySpeedScale = _tplSpeedScale,
                spawnScale = _tplSpawnScale,
                feintRatePct = _tplFeintRatePct,
                llmDirectorEnabled = _tplLlmEnabled,
                funEggMode = WorkshopFunEggs[_tplFunEggIdx % WorkshopFunEggs.Length]
            });
            if (created != null && !string.IsNullOrEmpty(created.shareCode))
            {
                _lastCreatedShareCode = created.shareCode;
                if (_tplShareCodeInput != null) _tplShareCodeInput.text = created.shareCode;
                GUIUtility.systemCopyBuffer = created.shareText ?? created.shareCode;
                RefreshWorkshopSummary();
                await RefreshPveTemplatesAsync();
                SetBanner($"自定义 PVE 模板已保存！6 位分享码：【{created.shareCode}】（已复制，奖励系数={created.rewardScale:0.00} 防刷保护）");
            }
        }

        private async Task CreateRoomFromShareCodeAsync(string rawCode)
        {
            if (_lobby == null) return;
            string code = (rawCode ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(code)) code = "XM8888";
            var res = await _lobby.CreateRoomFromPveTemplateAsync(code, _selectedSpiritId, _selectedFormationId);
            if (res?.room != null)
            {
                _currentRoom = res.room;
                UpdateRoomSummary();
                SwitchTab("lobby");
                SetBanner($"已按 6 位分享码【{code}】一键建房（房号:{res.room.roomCode}，模板:{res.template?.name}），可拉好友或直接开打！");
            }
            else
            {
                SetBanner($"未找到 6 位分享码【{code}】，请核对后重试。");
            }
        }

        private static bool MatchesShopCategory(string category, string filter)
        {
            if (string.IsNullOrEmpty(filter) || filter == "all") return true;
            switch (filter)
            {
                case "pet": return category == "companion_pet";
                case "skin": return category == "skin" || category == "avatar_frame";
                case "vfx": return category == "drop_skin" || category == "formation_sigil" || category == "damage_skin" || category == "emote_pack" || category == "share_card_skin";
                case "room": return category == "room_theme" || category == "celebration_firework" || category == "banner";
                case "pass": return category == "pass" || category == "ad_free_card" || category == "dlc" || category == "loadout_slot" || category == "replay_slot";
                default: return true;
            }
        }

        private async Task ApplyRemoteRegionPlateAsync(string regionId)
        {
            if (RemoteAssetLoader == null) return;
            var sp = await RemoteAssetLoader.LoadRegionPlateAsync(regionId);
            if (sp != null && _battlePlateImage != null) _battlePlateImage.sprite = sp;
        }

        private async Task ApplyRemotePortraitAsync(Image target, string speciesId)
        {
            if (RemoteAssetLoader == null || target == null) return;
            var sp = await RemoteAssetLoader.LoadPortraitAsync(speciesId);
            if (sp != null && target != null) target.sprite = sp;
        }

        private async Task ApplyRemoteSpriteAsync(Image target, string relativePath)
        {
            if (RemoteAssetLoader == null || target == null) return;
            var sp = await RemoteAssetLoader.LoadSpriteAsync(relativePath);
            if (sp != null && target != null) target.sprite = sp;
        }

        private static Sprite BuildSoftShadowSprite()
        {
            const int w = 64, h = 32;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w * 2f - 1f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private InputField CreateInputField(string name, Transform parent, string placeholder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(InputField));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = Color.white;
            var ph = CreateText("Placeholder", go.transform, placeholder, 20, TextAnchor.MiddleCenter, new Color(0.45f, 0.45f, 0.45f));
            Stretch(ph.rectTransform, 8, 4, 8, 4);
            var txt = CreateText("Text", go.transform, "", 20, TextAnchor.MiddleCenter, Color.black);
            Stretch(txt.rectTransform, 8, 4, 8, 4);
            var input = go.GetComponent<InputField>();
            input.placeholder = ph;
            input.textComponent = txt;
            return input;
        }

        private static void SetAnchors(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rt, float l, float b, float r, float t)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
        }
    }
}
