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

        public Task<ShopCatalogResponseDto> GetShopCatalogAsync() => GetJsonAsync<ShopCatalogResponseDto>("/api/shop/catalog");

        public Task<PurchaseResponseDto> PurchaseItemAsync(string itemId)
        {
            return PostJsonAsync<PurchaseRequestDto, PurchaseResponseDto>("/api/shop/purchase", new PurchaseRequestDto { itemId = itemId });
        }

        public Task<CloudSaveDto> UpgradeSpiritAsync(string spiritId)
        {
            return PostJsonAsync<JoinRoomRequestDto, CloudSaveDto>("/api/spirits/upgrade", new JoinRoomRequestDto { spiritId = spiritId });
        }

        public Task<RewardedAdResponseDto> ClaimVoluntaryRewardedAdAsync(bool voluntaryOptIn, bool adCompleted)
        {
            return PostJsonAsync<RewardedAdRequestDto, RewardedAdResponseDto>("/api/ads/rewarded", new RewardedAdRequestDto
            {
                voluntaryOptIn = voluntaryOptIn,
                adCompleted = adCompleted
            });
        }

        public Task<PassClaimResponseDto> ClaimNeverExpirePassTierAsync(int tier)
        {
            return PostJsonAsync<PassClaimRequestDto, PassClaimResponseDto>("/api/pass/claim", new PassClaimRequestDto { tier = tier });
        }

        public Task<RoomListResponseDto> ListRoomsAsync() => GetJsonAsync<RoomListResponseDto>("/api/rooms");

        public Task<CoopRoomDto> CreateRoomAsync(string regionId, int durationMinutes, string[] affixes, string spiritId)
        {
            return PostJsonAsync<CreateRoomRequestDto, CoopRoomDto>("/api/rooms", new CreateRoomRequestDto
            {
                regionId = regionId,
                durationMinutes = durationMinutes,
                affixes = affixes ?? Array.Empty<string>(),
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
