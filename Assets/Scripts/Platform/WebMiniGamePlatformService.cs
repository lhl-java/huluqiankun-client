using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEngine;

namespace HuluQiankun.Platform
{
    /// <summary>
    /// WebGL / WASM MiniGame and Web base covering WeChat, Douyin, Kuaishou, QQ, Bilibili, Alipay,
    /// QuickGame, Discord Activities, YouTube Playables, Poki, CrazyGames, and Telegram Mini Apps.
    /// </summary>
    public sealed class WebMiniGamePlatformService : IPlatformService
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern string HuliPlat_DetectStore();
        [DllImport("__Internal")] private static extern string HuliPlat_GetLaunchRoomCode();
        [DllImport("__Internal")] private static extern int HuliPlat_ShareRoomInvite(string roomCode, string title);
        [DllImport("__Internal")] private static extern float HuliPlat_GetCapsuleTopPx();
        [DllImport("__Internal")] private static extern float HuliPlat_GetCapsuleRightPx();
        [DllImport("__Internal")] private static extern void HuliPlat_TrackEvent(string eventName, string payload);
#endif

        public RuntimeBase Base => RuntimeBase.WebMiniGame;
        public StoreChannel Channel { get; }
        public string PlatformKey { get; }
        public bool IsTouchPrimary => Application.isMobilePlatform || PlatformKey.EndsWith("_minigame", StringComparison.Ordinal);
        public bool SupportsGamepadFocus => false;
        public bool SupportsVoluntaryRewardedAds => true;

        public WebMiniGamePlatformService()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            PlatformKey = HuliPlat_DetectStore();
#else
            PlatformKey = "wechat_minigame";
#endif
            Channel = MapStore(PlatformKey);
        }

        public Task<PlatformAuthResult> SignInAsync(string preferredNickname)
        {
            var id = "web_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            return Task.FromResult(new PlatformAuthResult
            {
                PlayerId = id,
                Nickname = string.IsNullOrEmpty(preferredNickname) ? "仙葫小友" : preferredNickname,
                PlatformKey = PlatformKey,
                AuthTicket = "minigame_ticket_" + id
            });
        }

        public string GetLaunchRoomCode()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return HuliPlat_GetLaunchRoomCode() ?? string.Empty;
#else
            return string.Empty;
#endif
        }

        public bool ShareRoomInvite(string roomCode, string inviteTitle)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return HuliPlat_ShareRoomInvite(roomCode, inviteTitle) == 1;
#else
            GUIUtility.systemCopyBuffer = roomCode;
            return true;
#endif
        }

        public Task<bool> PurchaseCosmeticOrDlcAsync(string itemId, int combatBonus)
        {
            if (combatBonus != 0)
            {
                Debug.LogError($"[FairPolicy] Blocked P2W web/minigame purchase: {itemId}");
                return Task.FromResult(false);
            }
            return Task.FromResult(true);
        }

        public Task<RewardedAdResult> ShowVoluntaryRewardedAdAsync(bool userExplicitlyClicked, bool hasPermanentAdFreeCard)
        {
            // Strictly forbid forced interstitial ads; only honor explicit player click
            if (!userExplicitlyClicked)
            {
                return Task.FromResult(new RewardedAdResult
                {
                    VoluntaryOptIn = false,
                    Completed = false,
                    Reason = "forced_interstitial_forbidden"
                });
            }
            return Task.FromResult(new RewardedAdResult
            {
                VoluntaryOptIn = true,
                Completed = true,
                SkippedByAdFreeCard = hasPermanentAdFreeCard,
                Reason = hasPermanentAdFreeCard ? "skipped_by_permanent_ad_free_card" : "voluntary_rewarded_video_ok"
            });
        }

        public void UnlockAchievement(string achievementId)
        {
            TrackEvent("achievement_unlock", "{\"id\":\"" + achievementId + "\"}");
        }

        public void TrackEvent(string eventName, string jsonPayload)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            HuliPlat_TrackEvent(eventName, jsonPayload ?? "{}");
#else
            Debug.Log($"[WebMiniGame:{PlatformKey}] {eventName}: {jsonPayload}");
#endif
        }

        public SafeAreaPadding GetSafeAreaPadding()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new SafeAreaPadding
            {
                TopPx = HuliPlat_GetCapsuleTopPx(),
                RightPx = HuliPlat_GetCapsuleRightPx(),
                BottomPx = 12f,
                LeftPx = 12f
            };
#else
            return new SafeAreaPadding { TopPx = 44f, RightPx = 96f, BottomPx = 12f, LeftPx = 12f };
#endif
        }

        private static StoreChannel MapStore(string key)
        {
            switch (key)
            {
                case "wechat_minigame": return StoreChannel.WeChatMiniGame;
                case "douyin_minigame": return StoreChannel.DouyinMiniGame;
                case "kuaishou_minigame": return StoreChannel.KuaishouMiniGame;
                case "qq_minigame": return StoreChannel.QQMiniGame;
                case "bilibili_minigame": return StoreChannel.BilibiliMiniGame;
                case "alipay_minigame": return StoreChannel.AlipayMiniGame;
                case "quickgame": return StoreChannel.QuickGame;
                case "discord": return StoreChannel.Discord;
                case "youtube_playables": return StoreChannel.YouTubePlayables;
                case "poki": return StoreChannel.Poki;
                case "crazygames": return StoreChannel.CrazyGames;
                case "telegram": return StoreChannel.Telegram;
                default: return StoreChannel.WebGL;
            }
        }
    }
}
