using System;
using System.Threading.Tasks;
using UnityEngine;

namespace HuluQiankun.Platform
{
    /// <summary>
    /// Console runtime reservation covering Nintendo Switch (incl. Switch 2), PlayStation 5, and Xbox Series X|S.
    /// Provides TV overscan safe areas and mandatory gamepad focus navigation support.
    /// </summary>
    public sealed class ConsolePlatformService : IPlatformService
    {
        public RuntimeBase Base => RuntimeBase.Console;
        public StoreChannel Channel { get; }
        public string PlatformKey => Channel == StoreChannel.PlayStation5 ? "ps5" : (Channel == StoreChannel.XboxSeries ? "xbox" : "switch");
        public bool IsTouchPrimary => false;
        public bool SupportsGamepadFocus => true;
        public bool SupportsVoluntaryRewardedAds => false;

        public ConsolePlatformService(StoreChannel channel = StoreChannel.NintendoSwitch)
        {
            Channel = channel;
        }

        public Task<PlatformAuthResult> SignInAsync(string preferredNickname)
        {
            var id = "con_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            return Task.FromResult(new PlatformAuthResult
            {
                PlayerId = id,
                Nickname = string.IsNullOrEmpty(preferredNickname) ? "玄门掌机道友" : preferredNickname,
                PlatformKey = PlatformKey,
                AuthTicket = "console_ticket_" + id
            });
        }

        public string GetLaunchRoomCode() => string.Empty;
        public bool ShareRoomInvite(string roomCode, string inviteTitle) => true;

        public Task<bool> PurchaseCosmeticOrDlcAsync(string itemId, int combatBonus)
        {
            return Task.FromResult(combatBonus == 0);
        }

        public Task<RewardedAdResult> ShowVoluntaryRewardedAdAsync(bool userExplicitlyClicked, bool hasPermanentAdFreeCard)
        {
            return Task.FromResult(new RewardedAdResult { VoluntaryOptIn = userExplicitlyClicked, Completed = false, Reason = "console_no_ads" });
        }

        public void UnlockAchievement(string achievementId)
        {
            Debug.Log($"[ConsolePlatform:{PlatformKey}] Trophy/Achievement: {achievementId}");
        }

        public void TrackEvent(string eventName, string jsonPayload) { }

        public SafeAreaPadding GetSafeAreaPadding()
        {
            // 5% TV title-safe overscan margin
            return new SafeAreaPadding
            {
                TopPx = Screen.height * 0.05f,
                BottomPx = Screen.height * 0.05f,
                LeftPx = Screen.width * 0.05f,
                RightPx = Screen.width * 0.05f
            };
        }
    }
}
