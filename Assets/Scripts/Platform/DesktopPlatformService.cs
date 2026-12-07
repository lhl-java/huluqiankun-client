using System;
using System.Threading.Tasks;
using UnityEngine;

namespace HuluQiankun.Platform
{
    /// <summary>
    /// PC / Desktop runtime base covering Steam (incl. Steam Deck), WeGame, Epic, TapTap PC, and itch.io.
    /// </summary>
    public sealed class DesktopPlatformService : IPlatformService
    {
        public RuntimeBase Base => RuntimeBase.DesktopPC;
        public StoreChannel Channel { get; }
        public string PlatformKey => Channel == StoreChannel.SteamDeck ? "steam_deck" : "steam";
        public bool IsTouchPrimary => false;
        public bool SupportsGamepadFocus => true;
        public bool SupportsVoluntaryRewardedAds => false;

        public DesktopPlatformService(StoreChannel channel = StoreChannel.Steam)
        {
            Channel = channel;
        }

        public Task<PlatformAuthResult> SignInAsync(string preferredNickname)
        {
            var deviceId = SystemInfo.deviceUniqueIdentifier;
            var shortId = string.IsNullOrEmpty(deviceId) ? Guid.NewGuid().ToString("N").Substring(0, 8) : deviceId.Substring(0, Math.Min(8, deviceId.Length));
            return Task.FromResult(new PlatformAuthResult
            {
                PlayerId = "pc_" + shortId,
                Nickname = string.IsNullOrEmpty(preferredNickname) ? "清风道友" : preferredNickname,
                PlatformKey = PlatformKey,
                AuthTicket = "desktop_ticket_" + shortId
            });
        }

        public string GetLaunchRoomCode()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], "--room", StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            }
            return string.Empty;
        }

        public bool ShareRoomInvite(string roomCode, string inviteTitle)
        {
            GUIUtility.systemCopyBuffer = roomCode;
            return true;
        }

        public Task<bool> PurchaseCosmeticOrDlcAsync(string itemId, int combatBonus)
        {
            if (combatBonus != 0)
            {
                Debug.LogError($"[FairPolicy] Blocked non-zero combatBonus purchase: {itemId}");
                return Task.FromResult(false);
            }
            return Task.FromResult(true);
        }

        public Task<RewardedAdResult> ShowVoluntaryRewardedAdAsync(bool userExplicitlyClicked, bool hasPermanentAdFreeCard)
        {
            return Task.FromResult(new RewardedAdResult
            {
                VoluntaryOptIn = userExplicitlyClicked,
                Completed = hasPermanentAdFreeCard,
                SkippedByAdFreeCard = hasPermanentAdFreeCard,
                Reason = "pc_buy_to_play_no_ads"
            });
        }

        public void UnlockAchievement(string achievementId)
        {
            Debug.Log($"[DesktopPlatform] Achievement unlocked: {achievementId}");
        }

        public void TrackEvent(string eventName, string jsonPayload)
        {
            Debug.Log($"[DesktopPlatform] Telemetry {eventName}: {jsonPayload}");
        }

        public SafeAreaPadding GetSafeAreaPadding()
        {
            // Support 16:9 and 16:10 widescreen (Steam Deck) cleanly
            return new SafeAreaPadding { TopPx = 8f, BottomPx = 8f, LeftPx = 12f, RightPx = 12f };
        }
    }
}
