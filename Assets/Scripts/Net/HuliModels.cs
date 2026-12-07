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
    public class CloudSaveDto
    {
        public int version;
        public long updatedAtUnix;
        public int spiritShards;
        public int cosmeticCoins;
        public bool passOwned;
        public int passXp;
        public int passClaimedTier;
        public int passOverflowClaimed;
        public bool adFreeOwned;
        public string equippedSpiritId;
        public string equippedSkinId;
        public string equippedRoomThemeId;
        public string equippedEmotePackId;
        public string[] ownedCosmetics;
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
        public CloudSaveDto save;
        public RegionMetaDto[] regions;
        public SpiritMetaDto[] spirits;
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
        public int priceCoins;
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
        public ShopItemDto[] items;
        public PassTierDto[] passTiers;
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
        public string equippedRoomThemeId;
        public string equippedEmotePackId;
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
        public string[] affixes;
        public string status;
        public string battleId;
        public string sharedVisualTheme;
        public string sharedVisualOwner;
        public int visualCombatBonus;
        public RoomMemberDto[] members;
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
        public long clientTime;
    }
}
