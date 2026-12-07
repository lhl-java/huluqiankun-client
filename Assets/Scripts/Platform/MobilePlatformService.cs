using System;
using System.Threading.Tasks;
using UnityEngine;

namespace HuluQiankun.Platform
{
    /// <summary>
    /// Native mobile runtime base covering TapTap, HYKB, Bilibili, 4399, App Store, Google Play,
    /// Android stores, and HarmonyOS NEXT (UNITY_OPENHARMONY).
    /// </summary>
    public sealed class MobilePlatformService : IPlatformService
    {
        public RuntimeBase Base => RuntimeBase.NativeMobile;
        public StoreChannel Channel { get; }
        public string PlatformKey => Channel == StoreChannel.HarmonyOS ? "harmony_os" : "taptap_mobile";
        public bool IsTouchPrimary => true;
        public bool SupportsGamepadFocus => true;
        public bool SupportsVoluntaryRewardedAds => true;

        public MobilePlatformService()
        {
#if UNITY_OPENHARMONY
            Channel = StoreChannel.HarmonyOS;
#elif UNITY_IOS
            Channel = StoreChannel.AppStore;
#else
            Channel = StoreChannel.TapTapMobile;
#endif
        }

        public Task<PlatformAuthResult> SignInAsync(string preferredNickname)
        {
            var id = SystemInfo.deviceUniqueIdentifier;
            var shortId = string.IsNullOrEmpty(id) ? Guid.NewGuid().ToString("N").Substring(0, 8) : id.Substring(0, Math.Min(8, id.Length));
            return Task.FromResult(new PlatformAuthResult
            {
                PlayerId = "mob_" + shortId,
                Nickname = string.IsNullOrEmpty(preferredNickname) ? "灵葫道友" : preferredNickname,
                PlatformKey = PlatformKey,
                AuthTicket = "mobile_ticket_" + shortId
            });
        }

        public string GetLaunchRoomCode() => string.Empty;

        public bool ShareRoomInvite(string roomCode, string inviteTitle)
        {
            GUIUtility.systemCopyBuffer = roomCode;
            return true;
        }

        public Task<bool> PurchaseCosmeticOrDlcAsync(string itemId, int combatBonus)
        {
            if (combatBonus != 0)
            {
                Debug.LogError($"[FairPolicy] Blocked P2W mobile purchase: {itemId}");
                return Task.FromResult(false);
            }
            return Task.FromResult(true);
        }

        public Task<RewardedAdResult> ShowVoluntaryRewardedAdAsync(bool userExplicitlyClicked, bool hasPermanentAdFreeCard)
        {
            if (!userExplicitlyClicked)
            {
                return Task.FromResult(new RewardedAdResult
                {
                    VoluntaryOptIn = false,
                    Completed = false,
                    Reason = "forced_ad_forbidden"
                });
            }
            return Task.FromResult(new RewardedAdResult
            {
                VoluntaryOptIn = true,
                Completed = true,
                SkippedByAdFreeCard = hasPermanentAdFreeCard,
                Reason = hasPermanentAdFreeCard ? "permanent_ad_free_card" : "voluntary_ad_completed"
            });
        }

        public void UnlockAchievement(string achievementId)
        {
            Debug.Log($"[MobilePlatform:{PlatformKey}] Achievement unlocked: {achievementId}");
        }

        public void TrackEvent(string eventName, string jsonPayload)
        {
            Debug.Log($"[MobilePlatform:{PlatformKey}] Event {eventName}: {jsonPayload}");
        }

        public SafeAreaPadding GetSafeAreaPadding()
        {
            var safe = Screen.safeArea;
            return new SafeAreaPadding
            {
                LeftPx = safe.xMin,
                BottomPx = safe.yMin,
                RightPx = Mathf.Max(0f, Screen.width - safe.xMax),
                TopPx = Mathf.Max(0f, Screen.height - safe.yMax)
            };
        }
    }
}
