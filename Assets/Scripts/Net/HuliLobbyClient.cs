using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace HuluQiankun.Net
{
    /// <summary>
    /// HTTPS / HTTP JSON client for huli_lobby (via huli_ws_gateway or direct).
    /// All payloads use flat JsonUtility DTOs and support CORS preflight on WebGL/MiniGames.
    /// </summary>
    public sealed class HuliLobbyClient
    {
        public string BaseUrl { get; set; }
        public string AuthToken { get; private set; }
        public string PlayerId { get; private set; }
        public string Nickname { get; private set; }
        public string PlatformKey { get; private set; }

        public HuliLobbyClient(string baseUrl = "http://127.0.0.1:19290")
        {
            BaseUrl = baseUrl.TrimEnd('/');
        }

        public async Task<LoginResponseDto> LoginAsync(string playerId, string nickname, string platformKey, string authTicket)
        {
            var req = new LoginRequestDto
            {
                playerId = playerId,
                nickname = nickname,
                platform = platformKey,
                authTicket = authTicket
            };
            var resp = await PostJsonAsync<LoginRequestDto, LoginResponseDto>("/api/auth/login", req);
            if (resp != null)
            {
                AuthToken = resp.token;
                PlayerId = resp.playerId;
                Nickname = resp.nickname;
                PlatformKey = resp.platform;
            }
            return resp;
        }

        public Task<CloudSaveDto> GetCloudSaveAsync() => GetJsonAsync<CloudSaveDto>("/api/cloud-save");

        public Task<RotationCurrentResponseDto> GetRotationCurrentAsync() => GetJsonAsync<RotationCurrentResponseDto>("/api/rotation/current");

        public Task<ShopCatalogResponseDto> GetShopCatalogAsync() => GetJsonAsync<ShopCatalogResponseDto>("/api/shop/catalog");

        public Task<PurchaseResponseDto> PurchaseItemAsync(string itemId)
        {
            return PostJsonAsync<PurchaseRequestDto, PurchaseResponseDto>("/api/shop/purchase", new PurchaseRequestDto { itemId = itemId });
        }

        public Task<CloudSaveDto> UpgradeSpiritAsync(string spiritId)
        {
            return PostJsonAsync<JoinRoomRequestDto, CloudSaveDto>("/api/spirits/upgrade", new JoinRoomRequestDto { spiritId = spiritId });
        }

        public Task<CloudSaveDto> UpdateSpiritLoadoutAsync(string spiritId, string openingSkillId, string passive1Id, string passive2Id)
        {
            return PostJsonAsync<UpdateLoadoutRequestDto, CloudSaveDto>("/api/spirits/loadout", new UpdateLoadoutRequestDto
            {
                spiritId = spiritId,
                openingSkillId = openingSkillId,
                passive1Id = passive1Id,
                passive2Id = passive2Id
            });
        }

        public Task<RewardedAdResponseDto> ClaimVoluntaryRewardedAdAsync(bool voluntaryOptIn, bool adCompleted)
        {
            return PostJsonAsync<RewardedAdRequestDto, RewardedAdResponseDto>("/api/ads/rewarded", new RewardedAdRequestDto
            {
                voluntaryOptIn = voluntaryOptIn,
                adCompleted = adCompleted
            });
        }

        public Task<PassClaimResponseDto> ClaimNeverExpirePassTierAsync(int tier, string passId = "")
        {
            return PostJsonAsync<PassClaimRequestDto, PassClaimResponseDto>("/api/pass/claim", new PassClaimRequestDto { passId = passId, tier = tier });
        }

        public Task<PassBookshelfStatusDto> GetPassStatusAsync() => GetJsonAsync<PassBookshelfStatusDto>("/api/pass/status");

        public Task<PassBookshelfStatusDto> SelectPassVolumeAsync(string passId)
        {
            return PostJsonAsync<PassSelectRequestDto, PassBookshelfStatusDto>("/api/pass/select", new PassSelectRequestDto { passId = passId });
        }

        public Task<PassOverflowResponseDto> ClaimPassOverflowAsync(string passId = "")
        {
            return PostJsonAsync<PassSelectRequestDto, PassOverflowResponseDto>("/api/pass/claim-overflow", new PassSelectRequestDto { passId = passId });
        }

        public Task<CosmeticTrialResponseDto> StartCosmeticTrialAsync(string itemId, bool useRewardedAd = false, bool voluntaryOptIn = true, bool adCompleted = false, string trialMode = "match")
        {
            return PostJsonAsync<CosmeticTrialRequestDto, CosmeticTrialResponseDto>("/api/cosmetics/trial", new CosmeticTrialRequestDto
            {
                itemId = itemId,
                trialMode = trialMode,
                useRewardedAd = useRewardedAd,
                voluntaryOptIn = voluntaryOptIn,
                adCompleted = adCompleted
            });
        }

        public Task<PveTemplateListResponseDto> ListPveTemplatesAsync()
        {
            return GetJsonAsync<PveTemplateListResponseDto>("/api/pve-templates");
        }

        public Task<CustomPveTemplateDto> CreatePveTemplateAsync(CustomPveTemplateDto tpl)
        {
            return PostJsonAsync<CustomPveTemplateDto, CustomPveTemplateDto>("/api/pve-templates", tpl);
        }

        public Task<CustomPveTemplateDto> GetPveTemplateByCodeAsync(string shareCode)
        {
            return GetJsonAsync<CustomPveTemplateDto>("/api/pve-templates/" + Uri.EscapeDataString((shareCode ?? "").Trim().ToUpperInvariant()));
        }

        public Task<CreatePveTemplateRoomResponseDto> CreateRoomFromPveTemplateAsync(string shareCode, string spiritId, string formationId = "tianfu")
        {
            return PostJsonAsync<CreatePveTemplateRoomRequestDto, CreatePveTemplateRoomResponseDto>(
                "/api/pve-templates/" + Uri.EscapeDataString((shareCode ?? "").Trim().ToUpperInvariant()) + "/create-room",
                new CreatePveTemplateRoomRequestDto { spiritId = spiritId, formationId = formationId });
        }

        public Task<BundleBuyResponseDto> BuyBundleAsync(string bundleId, int expectedPriceCoins, int expectedPriceJades = 0)
        {
            return PostJsonAsync<BundleBuyRequestDto, BundleBuyResponseDto>("/api/shop/buy-bundle", new BundleBuyRequestDto
            {
                bundleId = bundleId,
                expectedPriceCoins = expectedPriceCoins,
                expectedPriceJades = expectedPriceJades
            });
        }

        public Task<TopupResponseDto> TopupJadesAsync(string packId)
        {
            return PostJsonAsync<TopupRequestDto, TopupResponseDto>("/api/shop/topup", new TopupRequestDto { packId = packId });
        }

        public Task<SpiritChronicleResponseDto> GetSpiritChronicleAsync() => GetJsonAsync<SpiritChronicleResponseDto>("/api/spirits/chronicle");

        public Task<LoadoutPresetUnlockResponseDto> UnlockLoadoutPresetSlotAsync()
        {
            return PostJsonAsync<PassSelectRequestDto, LoadoutPresetUnlockResponseDto>("/api/loadout/presets/unlock", new PassSelectRequestDto());
        }

        public Task<LoadoutPresetSaveResponseDto> SaveLoadoutPresetAsync(LoadoutPresetDto preset)
        {
            return PostJsonAsync<LoadoutPresetDto, LoadoutPresetSaveResponseDto>("/api/loadout/presets/save", preset);
        }

        public Task<LoadoutPresetApplyResponseDto> ApplyLoadoutPresetAsync(int slotIndex)
        {
            return PostJsonAsync<LoadoutPresetApplyRequestDto, LoadoutPresetApplyResponseDto>("/api/loadout/presets/apply", new LoadoutPresetApplyRequestDto { slotIndex = slotIndex });
        }

        public Task<ReplayFavoriteResponseDto> PinFavoriteReplayAsync(string battleId, bool unpin = false)
        {
            return PostJsonAsync<ReplayFavoriteRequestDto, ReplayFavoriteResponseDto>("/api/replays/favorite", new ReplayFavoriteRequestDto { battleId = battleId, unpin = unpin });
        }

        public Task<ReplayUnlockResponseDto> UnlockReplaySlotsAsync()
        {
            return PostJsonAsync<PassSelectRequestDto, ReplayUnlockResponseDto>("/api/replays/unlock-slots", new PassSelectRequestDto());
        }

        public Task<ShopGiftResponseDto> GiftCosmeticAsync(string targetPlayerId, string itemId)
        {
            return PostJsonAsync<ShopGiftRequestDto, ShopGiftResponseDto>("/api/shop/gift", new ShopGiftRequestDto { targetPlayerId = targetPlayerId, itemId = itemId });
        }

        public Task<CoopRoomDto> ConfigureRoomAiAsync(string roomCode, string spiritId, string openingSkillId, string passive1Id, string passive2Id, string aiStance = "balanced", string aiPlayerId = "", bool remove = false)
        {
            return PostJsonAsync<RoomAiConfigRequestDto, CoopRoomDto>("/api/rooms/" + roomCode + "/ai-config", new RoomAiConfigRequestDto
            {
                aiPlayerId = aiPlayerId,
                spiritId = spiritId,
                openingSkillId = openingSkillId,
                passive1Id = passive1Id,
                passive2Id = passive2Id,
                aiStance = aiStance,
                remove = remove
            });
        }

        public Task<PurchaseResponseDto> BuyFestivalBoxAsync(string boxId, int chosenItemIndex)
        {
            return PostJsonAsync<FestivalBoxBuyRequestDto, PurchaseResponseDto>("/api/shop/buy-festival-box", new FestivalBoxBuyRequestDto
            {
                boxId = boxId,
                chosenItemIndex = chosenItemIndex
            });
        }

        public Task<RoomListResponseDto> ListRoomsAsync() => GetJsonAsync<RoomListResponseDto>("/api/rooms");

        public Task<CoopRoomDto> CreateRoomAsync(string regionId, int durationMinutes, string[] affixes, string spiritId, string formationId = "tianfu", int vowMask = 0, string challengeCardId = "")
        {
            return PostJsonAsync<CreateRoomRequestDto, CoopRoomDto>("/api/rooms", new CreateRoomRequestDto
            {
                regionId = regionId,
                durationMinutes = durationMinutes,
                formationId = formationId,
                vowMask = vowMask,
                challengeCardId = challengeCardId,
                affixes = affixes ?? Array.Empty<string>(),
                spiritId = spiritId
            });
        }

        public Task<RoomCelebrateResponseDto> CastRoomCelebrateAsync(string roomCode, string itemId = "firework_cracker", int blessingTemplateId = 1, bool autoBuy = true)
        {
            return PostJsonAsync<RoomCelebrateRequestDto, RoomCelebrateResponseDto>("/api/rooms/" + roomCode + "/celebrate", new RoomCelebrateRequestDto
            {
                itemId = itemId,
                blessingTemplateId = blessingTemplateId,
                autoBuy = autoBuy
            });
        }

        public Task<RoomCelebrateClaimResponseDto> ClaimRoomCelebrateAsync(string roomCode, string celebrationId)
        {
            return PostJsonAsync<RoomCelebrateClaimRequestDto, RoomCelebrateClaimResponseDto>("/api/rooms/" + roomCode + "/celebrate/claim", new RoomCelebrateClaimRequestDto { celebrationId = celebrationId });
        }

        public Task<ChallengeCardDto> CreateChallengeCardAsync(string battleId, string cardSkinId = "")
        {
            return PostJsonAsync<ChallengeCreateRequestDto, ChallengeCardDto>("/api/challenges/create", new ChallengeCreateRequestDto
            {
                battleId = battleId,
                cardSkinId = cardSkinId
            });
        }

        public Task<ChallengeAcceptResponseDto> AcceptChallengeCardAsync(string cardId, string spiritId)
        {
            return PostJsonAsync<JoinRoomRequestDto, ChallengeAcceptResponseDto>("/api/challenges/" + Uri.EscapeDataString(cardId ?? "") + "/accept", new JoinRoomRequestDto { spiritId = spiritId });
        }

        public Task<MatchStatusResponseDto> EnqueueMatchAsync(string regionId, int durationMinutes, string formationId, int targetSize, string spiritId, string roomCode = "", bool allowAnyRegion = false)
        {
            return PostJsonAsync<MatchEnqueueRequestDto, MatchStatusResponseDto>("/api/match/enqueue", new MatchEnqueueRequestDto
            {
                roomCode = roomCode,
                regionId = regionId,
                durationMinutes = durationMinutes,
                formationId = formationId,
                targetSize = targetSize,
                spiritId = spiritId,
                allowAnyRegion = allowAnyRegion
            });
        }

        public Task<MatchStatusResponseDto> GetMatchStatusAsync(string ticketId)
        {
            return GetJsonAsync<MatchStatusResponseDto>("/api/match/status?ticketId=" + Uri.EscapeDataString(ticketId ?? ""));
        }

        public Task<MatchStatusResponseDto> CancelMatchAsync(string ticketId)
        {
            return PostJsonAsync<MatchCancelRequestDto, MatchStatusResponseDto>("/api/match/cancel", new MatchCancelRequestDto { ticketId = ticketId });
        }

        public Task<MatchFillAiResponseDto> FillAiAndStartAsync(string regionId, int durationMinutes, string formationId, int targetSize, string spiritId, string ticketId = "")
        {
            return PostJsonAsync<MatchFillAiRequestDto, MatchFillAiResponseDto>("/api/match/fill-ai", new MatchFillAiRequestDto
            {
                ticketId = ticketId,
                regionId = regionId,
                durationMinutes = durationMinutes,
                formationId = formationId,
                targetSize = targetSize,
                spiritId = spiritId
            });
        }

        public Task<CoopRoomDto> JoinRoomAsync(string roomCode, string spiritId)
        {
            return PostJsonAsync<JoinRoomRequestDto, CoopRoomDto>("/api/rooms/" + roomCode + "/join", new JoinRoomRequestDto { spiritId = spiritId });
        }

        public Task<StartBattleResponseDto> StartBattleAsync(string roomCode)
        {
            return PostJsonAsync<JoinRoomRequestDto, StartBattleResponseDto>("/api/rooms/" + roomCode + "/start", new JoinRoomRequestDto());
        }

        public Task<ReconnectTicketResponseDto> RequestReconnectTicketAsync(string roomCode)
        {
            return PostJsonAsync<JoinRoomRequestDto, ReconnectTicketResponseDto>("/api/rooms/" + roomCode + "/reconnect-ticket", new JoinRoomRequestDto());
        }

        private async Task<TResp> GetJsonAsync<TResp>(string path) where TResp : class
        {
            using (var req = UnityWebRequest.Get(BaseUrl + path))
            {
                AttachHeaders(req);
                var op = req.SendWebRequest();
                while (!op.isDone) await Task.Yield();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"[HuliLobbyClient] GET {path} failed ({req.responseCode}): {req.error} {req.downloadHandler?.text}");
                    return null;
                }
                return JsonUtility.FromJson<TResp>(req.downloadHandler.text);
            }
        }

        private async Task<TResp> PostJsonAsync<TReq, TResp>(string path, TReq payload) where TResp : class
        {
            var json = JsonUtility.ToJson(payload);
            var bodyBytes = Encoding.UTF8.GetBytes(json);
            using (var req = new UnityWebRequest(BaseUrl + path, UnityWebRequest.kHttpVerbPOST))
            {
                req.uploadHandler = new UploadHandlerRaw(bodyBytes);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                AttachHeaders(req);
                var op = req.SendWebRequest();
                while (!op.isDone) await Task.Yield();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"[HuliLobbyClient] POST {path} failed ({req.responseCode}): {req.error} {req.downloadHandler?.text}");
                    return null;
                }
                return JsonUtility.FromJson<TResp>(req.downloadHandler.text);
            }
        }

        private void AttachHeaders(UnityWebRequest req)
        {
            if (!string.IsNullOrEmpty(AuthToken))
                req.SetRequestHeader("Authorization", "Bearer " + AuthToken);
            if (!string.IsNullOrEmpty(PlatformKey))
                req.SetRequestHeader("X-Platform", PlatformKey);
        }
    }
}
