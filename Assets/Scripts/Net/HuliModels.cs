using System;

namespace HuluQiankun.Net
{
    // All DTOs use flat arrays & primitive fields for 100% Unity JsonUtility compatibility.

    [Serializable]
    public class FairPlayPolicyDto
    {
        public bool zeroPayToWin;
        public bool staminaUnlimited;
        public bool gachaForPowerForbidden;
        public bool forcedInterstitialForbidden;
        public bool passNeverExpires;
    }

    [Serializable]
    public class SpiritProgressDto
    {
        public string spiritId;
        public int level;
        public string sigilSlot1;
        public string sigilSlot2;
        public string openingSkillId;
        public string passive1Id;
        public string passive2Id;
    }

    [Serializable]
    public class PassVolumeProgressDto
    {
        public string passId;
        public bool owned;
        public int xp;
        public int claimedTier;
        public int overflowClaimed;
    }

    [Serializable]
    public class CosmeticTrialDto
    {
        public string itemId;
        public string category;
        public string trialMode;
        public int remainingMatches;
        public long expiresAtUnix;
    }

    [Serializable]
    public class CustomPveTemplateDto
    {
        public string templateId;
        public string shareCode;
        public string name;
        public string authorId;
        public string authorName;
        public string regionId;
        public int durationMinutes;
        public string aiPersonality;
        public float enemyHpScale;
        public float enemySpeedScale;
        public float spawnScale;
        public int feintRatePct;
        public bool llmDirectorEnabled;
        public string funEggMode;
        public float rewardScale;
        public int playCount;
        public bool isOfficial;
        public string shareText;
        public int combatBonus;
    }

    [Serializable]
    public class PveTemplateListResponseDto
    {
        public CustomPveTemplateDto[] templates;
        public int combatBonus;
    }

    [Serializable]
    public class CreatePveTemplateRoomRequestDto
    {
        public string spiritId;
        public string formationId;
    }

    [Serializable]
    public class CreatePveTemplateRoomResponseDto
    {
        public CoopRoomDto room;
        public CustomPveTemplateDto template;
    }

    [Serializable]
    public class ChannelComplianceDto
    {
        public string platformTier;
        public bool iapAllowed;
        public bool giftAllowed;
        public bool iaaAllowed;
        public string note;
    }

    [Serializable]
    public class VowMetaDto
    {
        public int bit;
        public int mask;
        public string id;
        public string name;
        public string description;
        public int combatBonus;
    }

    [Serializable]
    public class BundleQuoteDto
    {
        public string id;
        public string name;
        public string description;
        public string currency;
        public int discountBps;
        public string[] missingItemIds;
        public int missingCount;
        public int totalCount;
        public int originalPriceCoins;
        public int discountedPriceCoins;
        public int originalPriceJades;
        public int discountedPriceJades;
        public bool completed;
        public int combatBonus;
    }

    [Serializable]
    public class JadeTopupPackDto
    {
        public string id;
        public string name;
        public int jades;
        public int priceCny;
        public int combatBonus;
    }

    [Serializable]
    public class CelebrationTierDto
    {
        public string itemId;
        public string name;
        public int priceJades;
        public int durationSeconds;
        public int fortunePoints;
        public string visualBuffId;
        public string visualBuffName;
        public int visualBuffSecs;
        public string kind;
    }

    [Serializable]
    public class FortuneMilestoneDto
    {
        public int points;
        public string rewardItemId;
        public string rewardName;
        public string slotLabel;
    }

    [Serializable]
    public class LoadoutPresetDto
    {
        public int slotIndex;
        public string name;
        public string spiritId;
        public string formationId;
        public string openingSkillId;
        public string passive1Id;
        public string passive2Id;
    }

    [Serializable]
    public class BattleHighlightDto
    {
        public string battleId;
        public string regionId;
        public string formationId;
        public string weeklyAffixId;
        public int vowMask;
        public int vowCount;
        public int totalHeroTurns;
        public int wavesCleared;
        public string result;
        public string mvpPlayerId;
        public int partySize;
        public string shareSummary;
        public long completedAtUnix;
    }

    [Serializable]
    public class SpiritChronicleEntryDto
    {
        public string spiritId;
        public string title;
        public string origin;
        public string personality;
        public string story;
        public string anecdote;
        public string[] voiceLines;
        public string skinId;
        public int combatBonus;
    }

    [Serializable]
    public class SpiritChronicleResponseDto
    {
        public SpiritChronicleEntryDto[] entries;
        public int collectedSkins;
        public int totalSkins;
        public bool seriesCompleted;
        public int combatBonus;
    }

    [Serializable]
    public class FestivalBoxViewDto
    {
        public string id;
        public string name;
        public string description;
        public string grantMode;
        public int priceCoins;
        public int originalPriceCoins;
        public string[] optionItemIds;
        public string[] optionItemNames;
        public int combatBonus;
    }

    [Serializable]
    public class RoomCelebrationDto
    {
        public string celebrationId;
        public string itemId;
        public string kind;
        public string casterId;
        public string casterName;
        public int blessingTemplateId;
        public string blessingText;
        public string label;
        public int fortuneAwarded;
        public int rewardCoins;
        public string visualBuffId;
        public string visualBuffName;
        public int visualBuffSecs;
        public int cheerCount;
        public long createdAtUnix;
        public string[] claimedBy;
    }

    [Serializable]
    public class ChallengeCardDto
    {
        public string cardId;
        public string battleId;
        public string ownerPlayerId;
        public string ownerNickname;
        public string regionId;
        public string formationId;
        public string weeklyAffixId;
        public int vowMask;
        public int vowCount;
        public int bestTurns;
        public int partySize;
        public string cardSkinId;
        public string shareText;
        public int acceptCount;
        public int beatCount;
        public int combatBonus;
    }

    [Serializable]
    public class CloudSaveDto
    {
        public int version;
        public long updatedAtUnix;
        public int spiritShards;
        public int cosmeticCoins;
        public int spiritJades;
        public bool passOwned;
        public int passXp;
        public int passClaimedTier;
        public int passOverflowClaimed;
        public string activePassId;
        public PassVolumeProgressDto[] passVolumes;
        public bool adFreeOwned;
        public string equippedSpiritId;
        public string equippedSkinId;
        public string equippedCompanionPetId;
        public string equippedDropSkinId;
        public string equippedRoomThemeId;
        public string equippedEmotePackId;
        public string equippedFormationSigilId;
        public string equippedShareCardSkinId;
        public string equippedDamageSkinId;
        public int fortunePoints;
        public int cheerReceived;
        public int celebrationFireworks;
        public int extraLoadoutSlots;
        public LoadoutPresetDto[] loadoutPresets;
        public int extraReplaySlots;
        public BattleHighlightDto[] recentReplays;
        public BattleHighlightDto[] favoriteReplays;
        public string[] ownedCosmetics;
        public string[] usedFreeTrials;
        public CosmeticTrialDto[] activeTrials;
        public int weeklyKey;
        public int weeklyAdClaims;
        public int weeklyTrialAdClaims;
        public int weeklyCelebrationCoins;
        public string[] unlockedAchievements;
        public SpiritProgressDto[] spirits;
        public int battlesCompleted;
    }

    [Serializable]
    public class RegionMetaDto
    {
        public string id;
        public string name;
        public string plateKey;
    }

    [Serializable]
    public class SpiritMetaDto
    {
        public string id;
        public string name;
        public string role;
        public string portraitKey;
        public string description;
        public string[] skillNames;
        public string defaultOpening;
        public string defaultPassive1;
        public string defaultPassive2;
    }

    [Serializable]
    public class OpeningSkillMetaDto
    {
        public string id;
        public string name;
        public string description;
        public int combatBonus;
    }

    [Serializable]
    public class PassiveSkillMetaDto
    {
        public string id;
        public string name;
        public string exclusiveGroup;
        public string description;
        public int combatBonus;
    }

    [Serializable]
    public class FormationMetaDto
    {
        public string id;
        public string name;
        public string element;
        public string description;
    }

    [Serializable]
    public class WeeklyWuXingMetaDto
    {
        public string id;
        public string element;
        public string name;
        public string incentiveDesc;
        public string challengeDesc;
        public int bonusCoinsPct;
    }

    [Serializable]
    public class SeasonalThemeMetaDto
    {
        public string id;
        public string name;
        public string themeDesc;
        public string zeroFomoNote;
        public int combatBonus;
    }

    [Serializable]
    public class RotationCurrentResponseDto
    {
        public bool zeroPayToWin;
        public WeeklyWuXingMetaDto currentWeekly;
        public SeasonalThemeMetaDto currentSeason;
        public WeeklyWuXingMetaDto[] weeklySchedule;
        public FormationMetaDto[] formations;
        public OpeningSkillMetaDto[] openings;
        public PassiveSkillMetaDto[] passives;
    }

    [Serializable]
    public class UpdateLoadoutRequestDto
    {
        public string spiritId;
        public string openingSkillId;
        public string passive1Id;
        public string passive2Id;
    }

    [Serializable]
    public class PassOverflowResponseDto
    {
        public int claimedSteps;
        public int rewardCoins;
        public bool neverExpires;
        public int combatBonus;
        public CloudSaveDto save;
    }

    [Serializable]
    public class MatchEnqueueRequestDto
    {
        public string roomCode;
        public string regionId;
        public int durationMinutes;
        public string formationId;
        public int targetSize;
        public string spiritId;
        public bool allowAnyRegion;
    }

    [Serializable]
    public class MatchFillAiRequestDto
    {
        public string ticketId;
        public string regionId;
        public int durationMinutes;
        public string formationId;
        public int targetSize;
        public string spiritId;
    }

    [Serializable]
    public class MatchCancelRequestDto
    {
        public string ticketId;
    }

    [Serializable]
    public class MatchStatusResponseDto
    {
        public string ticketId;
        public string status;
        public string regionId;
        public int durationMinutes;
        public int targetSize;
        public int partySize;
        public int waitSeconds;
        public int wideningTier;
        public bool canFillAi;
        public string roomCode;
        public string battleId;
        public string battleWsUrl;
        public string ticket;
        public CoopRoomDto room;
    }

    [Serializable]
    public class MatchFillAiResponseDto
    {
        public string battleId;
        public string battleWsUrl;
        public string ticket;
        public CoopRoomDto room;
        public bool aiFilled;
    }

    [Serializable]
    public class LoginRequestDto
    {
        public string playerId;
        public string nickname;
        public string platform;
        public string authTicket;
    }

    [Serializable]
    public class LoginResponseDto
    {
        public string playerId;
        public string nickname;
        public string platform;
        public string platformTier;
        public string token;
        public FairPlayPolicyDto policy;
        public ChannelComplianceDto compliance;
        public CloudSaveDto save;
        public RegionMetaDto[] regions;
        public SpiritMetaDto[] spirits;
        public VowMetaDto[] vows;
        public WeeklyWuXingMetaDto currentWeekly;
        public SeasonalThemeMetaDto currentSeason;
    }

    [Serializable]
    public class ShopItemDto
    {
        public string id;
        public string name;
        public string category;
        public string tier;
        public string currency;
        public int priceCoins;
        public int priceJades;
        public int priceCny;
        public int combatBonus; // MUST ALWAYS BE 0
        public bool isGacha;    // MUST ALWAYS BE FALSE
        public bool teamSharedVisual;
        public bool neverExpires;
        public bool seasonReset;
        public bool giftable;
        public string iconKey;
        public string description;
    }

    [Serializable]
    public class PassTierDto
    {
        public int tier;
        public int requiredXp;
        public string rewardItemId;
        public string rewardName;
        public int rewardCoins;
        public int combatBonus;
    }

    [Serializable]
    public class ShopCatalogResponseDto
    {
        public FairPlayPolicyDto policy;
        public ChannelComplianceDto compliance;
        public ShopItemDto[] items;
        public JadeTopupPackDto[] topupPacks;
        public CelebrationTierDto[] celebrationTiers;
        public FortuneMilestoneDto[] fortuneMilestones;
        public string[] blessingTemplates;
        public PassTierDto[] passTiers;
        public BundleQuoteDto[] bundles;
        public FestivalBoxViewDto[] festivalBoxes;
    }

    [Serializable]
    public class PassSelectRequestDto
    {
        public string passId;
    }

    [Serializable]
    public class PassVolumeStatusDto
    {
        public string passId;
        public string name;
        public string description;
        public int priceJades;
        public int priceCoins;
        public bool neverExpires;
        public bool seasonReset;
        public bool owned;
        public int xp;
        public int claimedTier;
        public int overflowClaimed;
        public bool isActive;
    }

    [Serializable]
    public class PassBookshelfStatusDto
    {
        public string activePassId;
        public bool neverExpires;
        public bool owned;
        public int xp;
        public int claimedTier;
        public PassVolumeStatusDto[] bookshelf;
    }

    [Serializable]
    public class CosmeticTrialRequestDto
    {
        public string itemId;
        public string trialMode;
        public bool useRewardedAd;
        public bool voluntaryOptIn;
        public bool adCompleted;
    }

    [Serializable]
    public class CosmeticTrialResponseDto
    {
        public bool trialActive;
        public bool alreadyOwned;
        public string trialMode;
        public int remainingMatches;
        public string itemId;
        public long expiresAtUnix;
        public bool freeTrial;
        public bool skippedByCard;
        public int combatBonus;
        public CloudSaveDto save;
    }

    [Serializable]
    public class BundleBuyRequestDto
    {
        public string bundleId;
        public int expectedPriceCoins;
        public int expectedPriceJades;
    }

    [Serializable]
    public class BundleBuyResponseDto
    {
        public bool purchased;
        public string bundleId;
        public string currency;
        public string[] grantedItems;
        public int paidCoins;
        public int originalCoins;
        public int paidJades;
        public int originalJades;
        public int combatBonus;
        public CloudSaveDto save;
    }

    [Serializable]
    public class TopupRequestDto
    {
        public string packId;
    }

    [Serializable]
    public class TopupResponseDto
    {
        public bool credited;
        public JadeTopupPackDto pack;
        public int spiritJades;
        public int combatBonus;
        public CloudSaveDto save;
    }

    [Serializable]
    public class LoadoutPresetUnlockResponseDto
    {
        public bool unlocked;
        public int totalSlots;
        public bool neverExpires;
        public int combatBonus;
        public CloudSaveDto save;
    }

    [Serializable]
    public class LoadoutPresetSaveResponseDto
    {
        public bool saved;
        public LoadoutPresetDto preset;
        public int totalSlots;
        public CloudSaveDto save;
    }

    [Serializable]
    public class LoadoutPresetApplyRequestDto
    {
        public int slotIndex;
    }

    [Serializable]
    public class LoadoutPresetApplyResponseDto
    {
        public bool applied;
        public LoadoutPresetDto preset;
        public CloudSaveDto save;
    }

    [Serializable]
    public class ReplayFavoriteRequestDto
    {
        public string battleId;
        public bool unpin;
    }

    [Serializable]
    public class ReplayFavoriteResponseDto
    {
        public bool pinned;
        public bool alreadyPinned;
        public int capacity;
        public int combatBonus;
        public CloudSaveDto save;
    }

    [Serializable]
    public class ReplayUnlockResponseDto
    {
        public bool expanded;
        public int capacity;
        public int combatBonus;
        public CloudSaveDto save;
    }

    [Serializable]
    public class RoomAiConfigRequestDto
    {
        public string aiPlayerId;
        public string spiritId;
        public string openingSkillId;
        public string passive1Id;
        public string passive2Id;
        public string aiStance;
        public bool remove;
    }

    [Serializable]
    public class ShopGiftRequestDto
    {
        public string targetPlayerId;
        public string itemId;
    }

    [Serializable]
    public class ShopGiftResponseDto
    {
        public bool gifted;
        public string giftId;
        public string itemId;
        public string targetPlayerId;
        public int paidJades;
        public int combatBonus;
        public int senderJades;
    }

    [Serializable]
    public class FestivalBoxBuyRequestDto
    {
        public string boxId;
        public int chosenItemIndex;
    }

    [Serializable]
    public class RoomCelebrateRequestDto
    {
        public string itemId;
        public int blessingTemplateId;
        public bool autoBuy;
    }

    [Serializable]
    public class RoomCelebrateResponseDto
    {
        public RoomCelebrationDto celebration;
        public int totalFortunePoints;
        public string[] newlyUnlockedShowcaseIds;
        public int combatBonus;
        public CoopRoomDto room;
        public CloudSaveDto save;
    }

    [Serializable]
    public class RoomCelebrateClaimRequestDto
    {
        public string celebrationId;
    }

    [Serializable]
    public class RoomCelebrateClaimResponseDto
    {
        public bool claimed;
        public int rewardCoins;
        public string visualBuffId;
        public string visualBuffName;
        public long visualBuffExpiresAtUnix;
        public int cheerCount;
        public int combatBonus;
        public CloudSaveDto save;
    }

    [Serializable]
    public class ChallengeCreateRequestDto
    {
        public string battleId;
        public string cardSkinId;
    }

    [Serializable]
    public class ChallengeAcceptResponseDto
    {
        public CoopRoomDto room;
        public ChallengeCardDto card;
    }

    [Serializable]
    public class PurchaseRequestDto
    {
        public string itemId;
    }

    [Serializable]
    public class PurchaseResponseDto
    {
        public bool purchased;
        public bool alreadyOwned;
        public int combatBonus;
        public ShopItemDto item;
        public CloudSaveDto save;
    }

    [Serializable]
    public class RewardedAdRequestDto
    {
        public bool voluntaryOptIn;
        public bool adCompleted;
    }

    [Serializable]
    public class RewardedAdResponseDto
    {
        public bool granted;
        public bool skippedByCard;
        public int rewardCoins;
        public int rewardShards;
        public int combatBonus;
        public CloudSaveDto save;
    }

    [Serializable]
    public class PassClaimRequestDto
    {
        public string passId;
        public int tier;
    }

    [Serializable]
    public class PassClaimResponseDto
    {
        public int claimedTier;
        public string rewardItemId;
        public int rewardCoins;
        public bool neverExpires;
        public int combatBonus;
        public CloudSaveDto save;
    }

    [Serializable]
    public class RoomMemberDto
    {
        public string playerId;
        public string nickname;
        public string spiritId;
        public int spiritLevel;
        public string openingSkillId;
        public string passive1Id;
        public string passive2Id;
        public string equippedSkinId;
        public string companionPetId;
        public string equippedRoomThemeId;
        public string equippedEmotePackId;
        public string formationSigilId;
        public string damageSkinId;
        public string aiStance;
        public bool ready;
        public bool isAi;
    }

    [Serializable]
    public class CoopRoomDto
    {
        public string roomCode;
        public string hostPlayerId;
        public string regionId;
        public int durationMinutes;
        public string formationId;
        public string weeklyAffixId;
        public string weeklyAffixName;
        public int vowMask;
        public string challengeCardId;
        public CustomPveTemplateDto customTemplate;
        public string[] affixes;
        public string status;
        public string battleId;
        public string sharedVisualTheme;
        public string sharedVisualOwner;
        public int visualCombatBonus;
        public RoomMemberDto[] members;
        public RoomCelebrationDto[] celebrations;
    }

    [Serializable]
    public class RoomListResponseDto
    {
        public CoopRoomDto[] rooms;
    }

    [Serializable]
    public class CreateRoomRequestDto
    {
        public string regionId;
        public int durationMinutes;
        public string formationId;
        public int vowMask;
        public string challengeCardId;
        public CustomPveTemplateDto customTemplate;
        public string[] affixes;
        public string spiritId;
    }

    [Serializable]
    public class JoinRoomRequestDto
    {
        public string spiritId;
    }

    [Serializable]
    public class StartBattleResponseDto
    {
        public string battleId;
        public string battleWsUrl;
        public string ticket;
        public CoopRoomDto room;
    }

    [Serializable]
    public class ReconnectTicketResponseDto
    {
        public string battleId;
        public string playerId;
        public string ticket;
        public string battleWsUrl;
    }

    [Serializable]
    public class ActorSnapshotDto
    {
        public string actorId;
        public string playerId;
        public string side;
        public string speciesId;
        public string name;
        public string role;
        public string directionId;
        public string animAction;
        public string equippedSkinId;
        public string companionPetId;
        public string formationSigilId;
        public string damageSkinId;
        public string aiStance;
        public string openingSkillId;
        public string passive1Id;
        public string passive2Id;
        public int slotIndex;
        public float posX;
        public float posY;
        public int hp;
        public int maxHp;
        public int shield;
        public int atb;
        public bool alive;
        public bool connected;
        public bool guarding;
        public bool stunned;
        public int debuffTurns;
        public int weakenTurns;
        public int vulnerableStacks;
        public int growthStacks;
        public bool reviveMark;
        public int controlImmune;
        public int reflectTurns;
        public bool charging;
        public string chargeSkill;
        public bool feinting;
        public int exposedTurns;
        public string intentTag;
        public bool autoPlay;
        public bool isAi;
        public int damageDealt;
        public int healingDone;
        public int shieldGranted;
    }

    [Serializable]
    public class FxEventDto
    {
        public long seq;
        public string fxId;
        public string sourceActor;
        public string targetActor;
        public string actionName;
        public int amount;
        public bool isHeal;
        public bool isShield;
        public bool isCrit;
        public float posX;
        public float posY;
        public long timestampMs;
    }

    [Serializable]
    public class QuickSignalDto
    {
        public long seq;
        public string playerId;
        public string nickname;
        public string signalCode;
        public string label;
        public string emotePackId;
        public long timestampMs;
    }

    [Serializable]
    public class CurioSpecDto
    {
        public string id;
        public string name;
        public string school;
        public string description;
        public string kind;
        public int value;
    }

    [Serializable]
    public class CurioVoteEntryDto
    {
        public string playerId;
        public string curioId;
    }

    [Serializable]
    public class BattleSnapshotDto
    {
        public string type;
        public string battleId;
        public string roomCode;
        public string regionId;
        public string regionName;
        public string plateKey;
        public string phase;
        public string result;
        public long tick;
        public long elapsedMs;
        public int durationMinutes;
        public int wave;
        public int targetWaves;
        public bool endlessMode;
        public bool canExtract;
        public string activeActorId;
        public string activePlayerId;
        public long turnRemainingMs;
        public int teamOrbEnergy;
        public int maxOrbEnergy;
        public int resonance;
        public int maxResonance;
        public string synergyName;
        public string synergyDesc;
        public string formationId;
        public string formationName;
        public string weeklyAffixId;
        public string weeklyAffixName;
        public string weeklyAffixDesc;
        public string polarityMode;
        public int vowMask;
        public string[] vowNames;
        public string challengeCardId;
        public int heroTurnCount;
        public bool adRerollUsed;
        public bool rewindUsed;
        public bool canRewind;
        public string[] curioSchoolSynergies;
        public string tacticalMode;
        public string enemyDirective;
        public string customTemplateCode;
        public string customTemplateName;
        public string aiPersonality;
        public string funEggMode;
        public string[] affixes;
        public string sharedVisualTheme;
        public string sharedVisualOwner;
        public int visualCombatBonus;
        public int rerollsLeft;
        public int skipsLeft;
        public int bonusShards;
        public CurioSpecDto[] activeCurios;
        public CurioSpecDto[] curioOptions;
        public CurioVoteEntryDto[] curioVotes;
        public ActorSnapshotDto[] actors;
        public FxEventDto[] recentEvents;
        public QuickSignalDto[] recentSignals;
        public string mvpPlayerId;
    }

    [Serializable]
    public class PongDto
    {
        public string type;
        public long clientTime;
        public long serverTime;
    }

    [Serializable]
    public class BattleCommandDto
    {
        public string type;
        public string action;
        public string targetId;
        public string curioId;
        public string signalCode;
        public bool voluntaryOptIn;
        public bool adCompleted;
        public long clientTime;
    }
}
