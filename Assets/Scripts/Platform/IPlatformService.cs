using System;
using System.Threading.Tasks;
using UnityEngine;

namespace HuluQiankun.Platform
{
    public enum RuntimeBase
    {
        DesktopPC,
        NativeMobile,
        WebMiniGame,
        Console
    }

    public enum StoreChannel
    {
        Steam, SteamDeck, WeGame, Epic, TapTapPC, Itch,
        TapTapMobile, HYKB, BilibiliMobile, Store4399, AppStore, GooglePlay, AndroidCN, HarmonyOS,
        WeChatMiniGame, DouyinMiniGame, KuaishouMiniGame, QQMiniGame, BilibiliMiniGame, AlipayMiniGame, QuickGame,
        Discord, YouTubePlayables, Poki, CrazyGames, Telegram, WebGL,
        NintendoSwitch, PlayStation5, XboxSeries
    }

    [Serializable]
    public struct PlatformAuthResult
    {
        public string PlayerId;
        public string Nickname;
        public string PlatformKey;
        public string AuthTicket;
    }

    [Serializable]
    public struct SafeAreaPadding
    {
        public float TopPx;
        public float BottomPx;
        public float LeftPx;
        public float RightPx;
    }

    [Serializable]
    public struct RewardedAdResult
    {
        public bool VoluntaryOptIn;
        public bool Completed;
        public bool SkippedByAdFreeCard;
        public string Reason;
    }

    /// <summary>
    /// Unified cross-platform adapter isolating login, friend room invites, cloud save hints,
    /// zero-P2W storefront payments, strictly voluntary rewarded ads, achievements, telemetry, and safe areas.
    /// </summary>
    public interface IPlatformService
    {
        RuntimeBase Base { get; }
        StoreChannel Channel { get; }
        string PlatformKey { get; }
        bool IsTouchPrimary { get; }
        bool SupportsGamepadFocus { get; }
        bool SupportsVoluntaryRewardedAds { get; }

        Task<PlatformAuthResult> SignInAsync(string preferredNickname);
        string GetLaunchRoomCode();
        bool ShareRoomInvite(string roomCode, string inviteTitle);
        Task<bool> PurchaseCosmeticOrDlcAsync(string itemId, int combatBonus);
        Task<RewardedAdResult> ShowVoluntaryRewardedAdAsync(bool userExplicitlyClicked, bool hasPermanentAdFreeCard);
        void UnlockAchievement(string achievementId);
        void TrackEvent(string eventName, string jsonPayload);
        SafeAreaPadding GetSafeAreaPadding();
    }

    public static class PlatformServiceLocator
    {
        private static IPlatformService _current;

        public static IPlatformService Current
        {
            get
            {
                if (_current == null)
                {
                    _current = CreateDefault();
                }
                return _current;
            }
        }

        public static void Register(IPlatformService custom) => _current = custom;

        private static IPlatformService CreateDefault()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new WebMiniGamePlatformService();
#elif UNITY_ANDROID || UNITY_IOS || UNITY_OPENHARMONY
            return new MobilePlatformService();
#elif UNITY_SWITCH || UNITY_PS5 || UNITY_GAMECORE
            return new ConsolePlatformService();
#else
            return new DesktopPlatformService();
#endif
        }
    }
}
