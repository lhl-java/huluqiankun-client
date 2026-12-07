using System;
using System.Collections.Generic;
using System.Threading.Tasks;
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
    /// Main runtime controller for 《葫里乾坤》: wires IPlatformService, HuliLobbyClient,
    /// HuliBattleClient, HuliRemoteAssetLoader, HuliUnifiedInputController, and UGUI views.
    /// Enforces fair-play & zero-P2W UI invariants (no stamina bar, combatBonus == 0 badges).
    /// </summary>
    public sealed class HuliGameController : MonoBehaviour
    {
        [Header("Server Endpoints (WSS / HTTPS only)")]
        public string GatewayHttpUrl = "http://127.0.0.1:19290";

        [Header("Bindings")]
        public HuliArtSpriteRegistry ArtRegistry;
        public HuliBattleClient BattleClient;
        public HuliRemoteAssetLoader RemoteAssetLoader;
        public HuliUnifiedInputController InputController;
        public RectTransform SafeRoot;

        private HuliLobbyClient _lobby;
        private IPlatformService _platform;
        private Font _uiFont;

        private CloudSaveDto _save;
        private CoopRoomDto _currentRoom;
        private ShopCatalogResponseDto _shopCatalog;

        private string _selectedRegionId = "huliyun";
        private string _selectedSpiritId = "char_001";
        private int _selectedDuration = 6;
        private readonly HashSet<string> _selectedAffixes = new HashSet<string>();

        private Text _topStatusText;
        private Text _logBannerText;
        private GameObject _lobbyView;
        private GameObject _battleView;
        private GameObject _spiritsView;
        private GameObject _shopView;

        private Text _roomSummaryText;
        private InputField _joinCodeInput;
        private Image _battlePlateImage;
        private Text _battleHudText;
        private Text _battleActorsText;
        private Text _battleCurioText;
        private Button[] _curioButtons = new Button[3];
        private GameObject _curioPanel;
        private Button _resonanceButton;
        private Button _extractButton;
        private Text _spiritsInfoText;
        private Text _shopInfoText;

        private readonly Dictionary<string, Image> _actorImages = new Dictionary<string, Image>();
        private RectTransform _battleStageRoot;
        private float _animClock;

        private async void Start()
        {
            _platform = PlatformServiceLocator.Current;
            _lobby = new HuliLobbyClient(GatewayHttpUrl);
            if (BattleClient != null)
            {
                BattleClient.BindLobby(_lobby);
                BattleClient.OnSnapshotReceived += HandleBattleSnapshot;
                BattleClient.OnStatusChanged += SetBanner;
            }
            if (InputController != null)
            {
                InputController.OnBattleHotkey += HandleBattleHotkey;
                InputController.OnResonanceHotkey += () => BattleClient?.SendResonance();
                InputController.OnQuickSignalKey += code => BattleClient?.SendQuickSignal(code);
            }

            _uiFont = LoadUiFont();
            BuildRuntimeUI();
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

        private async Task SignInAndLoadAsync()
        {
            var auth = await _platform.SignInAsync("葫云道友");
            var login = await _lobby.LoginAsync(auth.PlayerId, auth.Nickname, auth.PlatformKey, auth.AuthTicket);
            if (login == null)
            {
                SetBanner($"离线预览模式（未连接 {GatewayHttpUrl}；请运行 pwsh ./tools/dev_stack.ps1 启动服务端）");
                RefreshHeader();
                return;
            }
            _save = login.save;
            _shopCatalog = await _lobby.GetShopCatalogAsync();
            SetBanner($"已登录 [{login.platformTier}] {login.nickname} · 零数值良心服 · 随时畅玩无体力限制");
            RefreshHeader();
            RefreshSpiritsView();
            RefreshShopView();

            var launchRoom = _platform.GetLaunchRoomCode();
            if (!string.IsNullOrEmpty(launchRoom))
            {
                await JoinRoomByCodeAsync(launchRoom);
            }
        }

        private void Update()
        {
            _animClock += Time.deltaTime;
            var snap = BattleClient != null ? BattleClient.LatestSnapshot : null;
            if (snap != null && snap.actors != null && _battleView != null && _battleView.activeSelf && ArtRegistry != null)
            {
                for (int i = 0; i < snap.actors.Length; i++)
                {
                    var a = snap.actors[i];
                    if (_actorImages.TryGetValue(a.actorId, out var img) && img != null)
                    {
                        var frames = ArtRegistry.FindActionFrames(a.speciesId, a.directionId, a.animAction);
                        if (frames != null && frames.Length > 0)
                        {
                            int idx = Mathf.FloorToInt(_animClock * 6f) % frames.Length;
                            img.sprite = frames[idx];
                        }
                    }
                }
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
                case 4: BattleClient.SendAction("guard"); break;
            }
        }

        private void HandleBattleSnapshot(BattleSnapshotDto snap)
        {
            if (snap == null) return;
            SwitchTab("battle");
            if (_battlePlateImage != null && ArtRegistry != null)
            {
                var plate = ArtRegistry.FindRegionPlate(snap.regionId);
                if (plate != null) _battlePlateImage.sprite = plate;
            }

            string sharedTag = string.IsNullOrEmpty(snap.sharedVisualTheme)
                ? "常规道场氛围"
                : $"全队共享节庆主题:{snap.sharedVisualTheme}(0数值加成)";
            string rttStr = BattleClient.LastRttMs >= 0 ? $"{BattleClient.LastRttMs}ms" : "--";

            if (_battleHudText != null)
            {
                _battleHudText.text =
                    $"【{snap.regionName}】 第 {snap.wave}/{snap.targetWaves} 波 | 阶段:{snap.phase} | 灵火:{snap.teamOrbEnergy}/{snap.maxOrbEnergy} | " +
                    $"乾坤共鸣:{snap.resonance}/{snap.maxResonance} | 羁绊:{(string.IsNullOrEmpty(snap.synergyName) ? "单人" : snap.synergyName)} | " +
                    $"延迟:{rttStr} | {sharedTag}";
            }

            if (_resonanceButton != null) _resonanceButton.interactable = snap.resonance >= snap.maxResonance && snap.phase == "active";
            if (_extractButton != null) _extractButton.gameObject.SetActive(snap.canExtract);

            // Render / update positioned 2D sprite actors matching scene-placements.json normalized coords
            if (_battleStageRoot != null && snap.actors != null)
            {
                var summary = "";
                for (int i = 0; i < snap.actors.Length; i++)
                {
                    var a = snap.actors[i];
                    summary += $"{(a.side == "hero" ? "[友]" : "[敌]")} {a.name} HP:{a.hp}/{a.maxHp} 盾:{a.shield} ATB:{a.atb} {(a.actorId == snap.activeActorId ? "◀行动" : "")}\n";
                    if (!_actorImages.TryGetValue(a.actorId, out var img) || img == null)
                    {
                        var go = new GameObject("Actor_" + a.actorId, typeof(RectTransform), typeof(Image));
                        go.transform.SetParent(_battleStageRoot, false);
                        img = go.GetComponent<Image>();
                        img.preserveAspect = true;
                        if (ArtRegistry != null)
                        {
                            var frames = ArtRegistry.FindActionFrames(a.speciesId, a.directionId, a.animAction);
                            img.sprite = (frames != null && frames.Length > 0) ? frames[0] : ArtRegistry.FindPortrait(a.speciesId);
                        }
                        _actorImages[a.actorId] = img;
                    }
                    var rt = img.rectTransform;
                    rt.anchorMin = new Vector2(a.posX, 1f - a.posY);
                    rt.anchorMax = rt.anchorMin;
                    rt.pivot = new Vector2(0.5f, 0.15625f);
                    rt.sizeDelta = a.role == "boss" ? new Vector2(280, 280) : new Vector2(210, 210);
                    rt.anchoredPosition = Vector2.zero;
                    img.color = a.alive ? Color.white : new Color(0.5f, 0.5f, 0.5f, 0.45f);
                }
                if (_battleActorsText != null) _battleActorsText.text = summary;
            }

            // Between-wave Co-op Curio 3-choice vote modal
            if (_curioPanel != null)
            {
                bool showCurio = snap.phase == "curio_vote" && snap.curioOptions != null && snap.curioOptions.Length > 0;
                _curioPanel.SetActive(showCurio);
                if (showCurio)
                {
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
                }
            }

            if (snap.phase == "finished")
            {
                SetBanner($"战斗结算: {snap.result} · 通关波次:{snap.wave} · MVP:{snap.mvpPlayerId} · 收益已同步云存档");
                _ = RefreshCloudSaveAsync();
            }
        }

        private async Task RefreshCloudSaveAsync()
        {
            var latest = await _lobby.GetCloudSaveAsync();
            if (latest != null)
            {
                _save = latest;
                RefreshHeader();
                RefreshSpiritsView();
                RefreshShopView();
            }
        }

        private async Task CreateRoomAsync()
        {
            var affixes = new List<string>(_selectedAffixes).ToArray();
            var rm = await _lobby.CreateRoomAsync(_selectedRegionId, _selectedDuration, affixes, _selectedSpiritId);
            if (rm == null) { SetBanner("建房失败，请确认服务端已运行"); return; }
            _currentRoom = rm;
            UpdateRoomSummary();
            SetBanner($"已创建 6 位开黑房号: {rm.roomCode}（可分享邀请好友）");
        }

        private async Task JoinRoomByCodeAsync(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return;
            var rm = await _lobby.JoinRoomAsync(code.Trim(), _selectedSpiritId);
            if (rm == null) { SetBanner($"加入房间 {code} 失败"); return; }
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
            ClearActorImages();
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
                RefreshShopView();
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
                RefreshShopView();
                SetBanner(resp.skippedByCard
                    ? $"永久免广告特权卡生效：直接跳过广告领取 +{resp.rewardCoins} 外观币 / +{resp.rewardShards} 灵粹"
                    : $"自愿激励奖励已领取：+{resp.rewardCoins} 外观币 / +{resp.rewardShards} 灵粹");
            }
        }

        private async Task ClaimNextPassTierAsync()
        {
            if (_save == null) return;
            int nextTier = _save.passClaimedTier + 1;
            var resp = await _lobby.ClaimNeverExpirePassTierAsync(nextTier);
            if (resp != null && resp.save != null)
            {
                _save = resp.save;
                RefreshHeader();
                RefreshShopView();
                SetBanner($"永不过期通行证第 {resp.claimedTier} 档已领取（0 数值纯外观）");
            }
            else
            {
                SetBanner($"领取第 {nextTier} 档失败（请先解锁通行证并累计足够游历经验）");
            }
        }

        private void ClearActorImages()
        {
            foreach (var kv in _actorImages)
            {
                if (kv.Value != null) Destroy(kv.Value.gameObject);
            }
            _actorImages.Clear();
        }

        private void SwitchTab(string tab)
        {
            if (_lobbyView != null) _lobbyView.SetActive(tab == "lobby");
            if (_battleView != null) _battleView.SetActive(tab == "battle");
            if (_spiritsView != null) _spiritsView.SetActive(tab == "spirits");
            if (_shopView != null) _shopView.SetActive(tab == "shop");
        }

        private void RefreshHeader()
        {
            if (_topStatusText == null) return;
            string nick = _lobby?.Nickname ?? "未登录";
            int shards = _save?.spiritShards ?? 0;
            int coins = _save?.cosmeticCoins ?? 0;
            string adTag = (_save != null && _save.adFreeOwned) ? "已享永久免广告" : "无强制插屏";
            _topStatusText.text = $"《葫里乾坤》 | {nick} [{_platform.PlatformKey}] | 灵粹:{shards} | 外观币:{coins} | 随时玩·无限畅游(无体力卡死) | {adTag}";
        }

        private void UpdateRoomSummary()
        {
            if (_roomSummaryText == null) return;
            if (_currentRoom == null)
            {
                _roomSummaryText.text = $"当前选择：秘境={_selectedRegionId} | 仙灵={_selectedSpiritId} | 节奏={_selectedDuration}分钟 | 点击下方创建或加入 6 位开黑房间";
                return;
            }
            string members = "";
            if (_currentRoom.members != null)
            {
                for (int i = 0; i < _currentRoom.members.Length; i++)
                {
                    var m = _currentRoom.members[i];
                    members += $"  - {m.nickname} ({m.spiritId} Lv.{m.spiritLevel})\n";
                }
            }
            string theme = string.IsNullOrEmpty(_currentRoom.sharedVisualTheme)
                ? "未装备共享节庆主题"
                : $"全队共享视觉主题: {_currentRoom.sharedVisualTheme} (提供者:{_currentRoom.sharedVisualOwner}, 0数值加成)";
            _roomSummaryText.text = $"房间号: {_currentRoom.roomCode} | 秘境:{_currentRoom.regionId} | 时长:{_currentRoom.durationMinutes}分钟\n{theme}\n队伍成员:\n{members}";
        }

        private void RefreshSpiritsView()
        {
            if (_spiritsInfoText == null || _save?.spirits == null) return;
            var txt = "【仙灵图鉴与无痛成长】全部 4 位首发仙灵零抽卡免费开放，随正常游玩积累灵粹平滑养成：\n\n";
            for (int i = 0; i < _save.spirits.Length; i++)
            {
                var sp = _save.spirits[i];
                txt += $"• {sp.spiritId}  当前等级 Lv.{sp.level}  法印:[{sp.sigilSlot1}, {sp.sigilSlot2}]\n";
            }
            _spiritsInfoText.text = txt;
        }

        private void RefreshShopView()
        {
            if (_shopInfoText == null) return;
            var txt = "【霓裳阁 · 零 Pay-to-Win 良心商业化】所有商品硬约束 combatBonus == 0、拒绝概率抽卡、通行证永不过期：\n\n";
            if (_shopCatalog?.items != null)
            {
                for (int i = 0; i < _shopCatalog.items.Length; i++)
                {
                    var it = _shopCatalog.items[i];
                    bool owned = _save?.ownedCosmetics != null && Array.IndexOf(_save.ownedCosmetics, it.id) >= 0;
                    txt += $"• [{it.tier}] {it.name} | 外观币:{it.priceCoins} | 数值加成:{it.combatBonus} | {(owned ? "已拥有" : "可直购")}\n";
                }
            }
            if (_save != null)
            {
                txt += $"\n【新春游历通行证（永不过期 / 不赛季清零）】已解锁:{_save.passOwned} | 游历经验:{_save.passXp} | 已领档位:{_save.passClaimedTier}/4";
            }
            _shopInfoText.text = txt;
        }

        private void SetBanner(string msg)
        {
            if (_logBannerText != null) _logBannerText.text = msg;
        }

        private void BuildRuntimeUI()
        {
            if (SafeRoot == null) return;
            var focusables = new List<Selectable>();

            // Top bar
            var topBar = CreatePanel("TopBar", SafeRoot, new Vector2(0, 0.91f), new Vector2(1, 1), new Color(0.11f, 0.24f, 0.19f, 0.94f));
            _topStatusText = CreateText("TopStatus", topBar, "《葫里乾坤》加载中...", 24, TextAnchor.MiddleLeft, Color.white);
            Stretch(_topStatusText.rectTransform, 18, 8, 18, 8);

            // Nav bar
            var navBar = CreatePanel("NavBar", SafeRoot, new Vector2(0, 0.83f), new Vector2(1, 0.91f), new Color(0.16f, 0.31f, 0.25f, 0.92f));
            var navLayout = navBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            navLayout.spacing = 12;
            navLayout.padding = new RectOffset(16, 16, 8, 8);
            navLayout.childControlWidth = true;
            navLayout.childControlHeight = true;

            focusables.Add(CreateButton("TabLobby", navBar, "庭院开黑大厅", () => SwitchTab("lobby")));
            focusables.Add(CreateButton("TabBattle", navBar, "多人回合战场", () => SwitchTab("battle")));
            focusables.Add(CreateButton("TabSpirits", navBar, "仙灵图鉴(零抽卡)", () => { RefreshSpiritsView(); SwitchTab("spirits"); }));
            focusables.Add(CreateButton("TabShop", navBar, "霓裳阁(0数值/永不过期通行证)", () => { RefreshShopView(); SwitchTab("shop"); }));

            // Main content area
            var content = CreatePanel("ContentRoot", SafeRoot, new Vector2(0, 0.08f), new Vector2(1, 0.83f), new Color(0.93f, 0.90f, 0.82f, 0.96f), ArtRegistry != null ? ArtRegistry.panelMainBlank : null);

            // 1) Lobby view
            _lobbyView = CreatePanel("LobbyView", content, Vector2.zero, Vector2.one, new Color(0, 0, 0, 0)).gameObject;
            var lobbyRt = _lobbyView.GetComponent<RectTransform>();
            _roomSummaryText = CreateText("RoomSummary", lobbyRt, "", 24, TextAnchor.UpperLeft, new Color(0.13f, 0.28f, 0.22f));
            SetAnchors(_roomSummaryText.rectTransform, new Vector2(0.03f, 0.56f), new Vector2(0.97f, 0.95f));

            var regionRow = CreateRow("RegionRow", lobbyRt, new Vector2(0.03f, 0.42f), new Vector2(0.97f, 0.53f));
            string[] regionIds = { "huliyun", "taoxi", "qinghuang", "mozhao", "yuelian", "yunfeng" };
            string[] regionNames = { "葫云观", "桃溪桥畔", "青篁石庭", "墨沼石台", "月莲池", "云峰灵台" };
            for (int i = 0; i < regionIds.Length; i++)
            {
                var rid = regionIds[i];
                CreateButton("Region_" + rid, regionRow, regionNames[i], () => { _selectedRegionId = rid; UpdateRoomSummary(); });
            }

            var spiritRow = CreateRow("SpiritRow", lobbyRt, new Vector2(0.03f, 0.28f), new Vector2(0.97f, 0.39f));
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

            var actionRow = CreateRow("LobbyActionRow", lobbyRt, new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.22f));
            focusables.Add(CreateButton("BtnCreateRoom", actionRow, "创建开黑房", () => _ = CreateRoomAsync()));
            focusables.Add(CreateButton("BtnInvite", actionRow, "复制/分享房号", () => { if (_currentRoom != null) { _platform.ShareRoomInvite(_currentRoom.roomCode, "来《葫里乾坤》一起开黑！"); SetBanner($"已分享房号 {_currentRoom.roomCode}"); } }));
            focusables.Add(CreateButton("BtnStartBattle", actionRow, "立即开战(单人/多人)", () => _ = StartBattleAsync()));
            _joinCodeInput = CreateInputField("JoinCodeInput", actionRow, "输入6位房号");
            CreateButton("BtnJoinRoom", actionRow, "加入房间", () => _ = JoinRoomByCodeAsync(_joinCodeInput.text));
            UpdateRoomSummary();

            // 2) Battle view
            _battleView = CreatePanel("BattleView", content, Vector2.zero, Vector2.one, new Color(0.08f, 0.14f, 0.12f, 1f)).gameObject;
            var battleRt = _battleView.GetComponent<RectTransform>();
            var plateGo = new GameObject("BattlePlate", typeof(RectTransform), typeof(Image));
            plateGo.transform.SetParent(battleRt, false);
            _battlePlateImage = plateGo.GetComponent<Image>();
            _battlePlateImage.preserveAspect = false;
            if (ArtRegistry != null) _battlePlateImage.sprite = ArtRegistry.FindRegionPlate(_selectedRegionId);
            Stretch(_battlePlateImage.rectTransform, 0, 0, 0, 0);

            _battleStageRoot = CreatePanel("BattleStage", battleRt, Vector2.zero, Vector2.one, new Color(0, 0, 0, 0));
            var hudBar = CreatePanel("BattleHud", battleRt, new Vector2(0.02f, 0.87f), new Vector2(0.98f, 0.98f), new Color(0.08f, 0.18f, 0.14f, 0.86f));
            _battleHudText = CreateText("BattleHudText", hudBar, "等待进入多人战局...", 22, TextAnchor.MiddleLeft, Color.white);
            Stretch(_battleHudText.rectTransform, 14, 4, 14, 4);

            var actorsBox = CreatePanel("ActorsBox", battleRt, new Vector2(0.02f, 0.22f), new Vector2(0.42f, 0.84f), new Color(0.06f, 0.12f, 0.10f, 0.65f));
            _battleActorsText = CreateText("ActorsText", actorsBox, "", 20, TextAnchor.UpperLeft, Color.white);
            Stretch(_battleActorsText.rectTransform, 12, 12, 12, 12);

            var skillRow = CreateRow("BattleSkills", battleRt, new Vector2(0.02f, 0.03f), new Vector2(0.98f, 0.18f));
            CreateButton("BtnBasic", skillRow, "[1] 普攻", () => BattleClient?.SendAction("basic"));
            CreateButton("BtnSkill1", skillRow, "[2] 绝技一", () => BattleClient?.SendAction("skill1"));
            CreateButton("BtnSkill2", skillRow, "[3] 绝技二", () => BattleClient?.SendAction("skill2"));
            CreateButton("BtnGuard", skillRow, "[4] 守势", () => BattleClient?.SendAction("guard"));
            _resonanceButton = CreateButton("BtnResonance", skillRow, "[R] 乾坤共鸣", () => BattleClient?.SendResonance());
            CreateButton("Sig1", skillRow, "信号:集火", () => BattleClient?.SendQuickSignal("focus_fire"));
            CreateButton("Sig2", skillRow, "信号:盾奶", () => BattleClient?.SendQuickSignal("need_shield_heal"));
            _extractButton = CreateButton("BtnExtract", skillRow, "无尽撤离(保留收益)", () => BattleClient?.SendExtract());
            _extractButton.gameObject.SetActive(false);

            // Curio vote overlay
            _curioPanel = CreatePanel("CurioOverlay", battleRt, new Vector2(0.15f, 0.25f), new Vector2(0.85f, 0.78f), new Color(0.14f, 0.25f, 0.20f, 0.96f)).gameObject;
            var curioRt = _curioPanel.GetComponent<RectTransform>();
            _battleCurioText = CreateText("CurioTitle", curioRt, "联机奇遇三选一", 26, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.65f));
            SetAnchors(_battleCurioText.rectTransform, new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.95f));
            var cRow = CreateRow("CurioChoices", curioRt, new Vector2(0.05f, 0.28f), new Vector2(0.95f, 0.72f));
            for (int i = 0; i < 3; i++) _curioButtons[i] = CreateButton("CurioOpt_" + i, cRow, "奇遇", null);
            var cOps = CreateRow("CurioOps", curioRt, new Vector2(0.20f, 0.06f), new Vector2(0.80f, 0.22f));
            CreateButton("BtnReroll", cOps, "灵骰重随", () => BattleClient?.SendCurioReroll());
            CreateButton("BtnSkip", cOps, "跳过换灵粹(+35)", () => BattleClient?.SendCurioSkip());
            _curioPanel.SetActive(false);

            // 3) Spirits view
            _spiritsView = CreatePanel("SpiritsView", content, Vector2.zero, Vector2.one, new Color(0, 0, 0, 0)).gameObject;
            var spRt = _spiritsView.GetComponent<RectTransform>();
            _spiritsInfoText = CreateText("SpiritsText", spRt, "", 24, TextAnchor.UpperLeft, new Color(0.13f, 0.28f, 0.22f));
            SetAnchors(_spiritsInfoText.rectTransform, new Vector2(0.04f, 0.25f), new Vector2(0.96f, 0.94f));
            var spRow = CreateRow("UpgradeRow", spRt, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.20f));
            for (int i = 0; i < sIds.Length; i++)
            {
                var sid = sIds[i];
                CreateButton("Up_" + sid, spRow, $"培养 {sNames[i]}", async () =>
                {
                    var updated = await _lobby.UpgradeSpiritAsync(sid);
                    if (updated != null) { _save = updated; RefreshHeader(); RefreshSpiritsView(); SetBanner($"{sid} 境界提升（灵粹自然养成）"); }
                });
            }

            // 4) Fair Shop & Never-Expiring Pass view
            _shopView = CreatePanel("ShopView", content, Vector2.zero, Vector2.one, new Color(0, 0, 0, 0)).gameObject;
            var shRt = _shopView.GetComponent<RectTransform>();
            _shopInfoText = CreateText("ShopText", shRt, "", 22, TextAnchor.UpperLeft, new Color(0.13f, 0.28f, 0.22f));
            SetAnchors(_shopInfoText.rectTransform, new Vector2(0.04f, 0.26f), new Vector2(0.96f, 0.95f));
            var shRow = CreateRow("ShopRow", shRt, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.21f));
            CreateButton("BuyRoomTheme", shRow, "直购春节招财共享道场(0数值)", () => _ = BuyFairItemAsync("room_spring_fortune"));
            CreateButton("BuyPass", shRow, "解锁永不过期游历通行证", () => _ = BuyFairItemAsync("pass_spring_journey"));
            CreateButton("ClaimPass", shRow, "顺序领取通行证档位", () => _ = ClaimNextPassTierAsync());
            CreateButton("BuyAdFree", shRow, "买断永久免广告卡", () => _ = BuyFairItemAsync("card_permanent_ad_free"));
            CreateButton("VoluntaryAd", shRow, "自愿激励视频(或免广告直领)", () => _ = TriggerVoluntaryAdAsync());

            // Bottom log banner
            var bottomBar = CreatePanel("BottomBanner", SafeRoot, new Vector2(0, 0), new Vector2(1, 0.08f), new Color(0.10f, 0.20f, 0.16f, 0.95f));
            _logBannerText = CreateText("BannerText", bottomBar, "《葫里乾坤》就绪", 22, TextAnchor.MiddleLeft, new Color(0.96f, 0.92f, 0.78f));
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
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            var txt = CreateText("Label", go.transform, label, 22, TextAnchor.MiddleCenter, Color.white);
            Stretch(txt.rectTransform, 8, 4, 8, 4);
            return btn;
        }

        private InputField CreateInputField(string name, Transform parent, string placeholder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(InputField));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = Color.white;
            var ph = CreateText("Placeholder", go.transform, placeholder, 22, TextAnchor.MiddleCenter, new Color(0.45f, 0.45f, 0.45f));
            Stretch(ph.rectTransform, 8, 4, 8, 4);
            var txt = CreateText("Text", go.transform, "", 22, TextAnchor.MiddleCenter, Color.black);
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
