using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GuildUpgradeType
{
    CarryCapacity,
    Vitality,
    GuildPayout,
    OvernightRecovery,
    CombatTraining
}

[Serializable]
public class WorldProcessState
{
    public string stationId;
    public int lastUsedCycleNumber = -1;
    public int lastUsedDay = -1;
    public int lastUsedCampVisit = -1;
    public int lastUsedDungeonVisit = -1;
}

[Serializable]
public enum WorldProcessType
{
    DungeonFieldClinic,
    DungeonSharpeningStone
}

[Serializable]
public enum CaravanDecisionAction
{
    ReturnToCamp,
    StayOvernight
}

[Serializable]
public class GuildStationStockState
{
    public string stationId;
    public GuildUpgradeType offerType;
    public bool soldOut;
    public int rolledCycleNumber;
}

public partial class RunManager : MonoBehaviour
{
    private const string CampSceneName = "CampScene";
    private const string DungeonSceneName = "DungeonScene";
    private const string GuildSceneName = "GuildScene";
    private static readonly string[] GuildStationIds =
    {
        "quartermaster",
        "surgeon",
        "broker",
        "provisioner"
    };

    private static RunManager instance;
    public event Action<string> NoticeRaised;

    public static RunManager Instance
    {
        get
        {
            EnsureInstance();
            return instance;
        }
    }

    public int currentDay = 1;
    public int maxDays = 3;
    public int cycleNumber = 1;
    public const int FirstQuota = 300; // raised from 100 on 2026-12-21: one good day in Kista brings home up to about 1,140
    public const float QuotaGrowth = 1.4f;
    public int startingQuotaTarget = FirstQuota;
    public int quotaTarget = FirstQuota;
    public float quotaGrowthMultiplier = QuotaGrowth;
    public float guildTurnInGoldReturnRate = 0.45f;
    public bool enableDebugHotkeys = true;
    public bool enemiesTemporarilyDisabled;
    public int expeditionDangerLevel;
    public int playerStartingMaxHealth = 100;
    public float cycleDifficultyStep = 0.15f;
    public float dangerDifficultyStep = 0.25f;
    [Range(0.2f, 1f)] public float overnightCaravanHealPercent = 0.7f;
    [Range(0f, 1f)] public float campReturnHealPercent = 0.4f;
    public int quotaSuccessGoldBaseReward = 60;
    public int quotaSuccessGoldRewardStep = 20;
    public int carryUpgradeBaseCost = 35;
    public int carryUpgradeCostStep = 18;
    public float carryUpgradeAmount = 5f;
    public int vitalityUpgradeBaseCost = 55;
    public int vitalityUpgradeCostStep = 28;
    public int vitalityUpgradeAmount = 10;
    public int payoutUpgradeBaseCost = 50;
    public int payoutUpgradeCostStep = 24;
    public float payoutUpgradeAmount = 0.03f;
    public int recoveryUpgradeBaseCost = 40;
    public int recoveryUpgradeCostStep = 18;
    public float recoveryUpgradeAmount = 0.05f;
    public int combatUpgradeBaseCost = 55;
    public int combatUpgradeCostStep = 26;
    public int combatUpgradeAmount = 5;
    public int carryOfferWeight = 5;
    public int vitalityOfferWeight = 4;
    public int payoutOfferWeight = 3;
    public int recoveryOfferWeight = 4;
    public int combatOfferWeight = 2;
    public int dungeonFieldClinicHealAmount = 22;
    public int dungeonSharpeningDamageAmount = 6;
    public int dangerContractGoldPerLevel = 18;
    [Range(0f, 1f)] public float overnightLooseLootValueBonusRate = 0.18f;

    public int CurrentQuotaValue => currentQuotaValue;
    public bool CycleResolved => cycleResolved;
    public bool LastCycleSucceeded => lastCycleSucceeded;
    public string CycleSummary => cycleSummary;
    // The token of the last campaign that met its quota; guests award themselves from it, once.
    public string RewardToken { get; private set; } = "";
    public int ExpeditionDangerLevel => expeditionDangerLevel;
    public bool HasRecentCycleResult => hasRecentCycleResult;
    public bool RecentCycleSucceeded => recentCycleSucceeded;
    public string RecentCycleSummary => recentCycleSummary;
    public bool EnemiesTemporarilyDisabled => enemiesTemporarilyDisabled;
    public float PermanentBonusWeight => Mathf.Max(0f, savedBonusMaxWeight);
    public int PermanentBaseHealth => Mathf.Max(1, savedPlayerBaseMaxHealth > 0 ? savedPlayerBaseMaxHealth : playerStartingMaxHealth);
    public int TemporaryDungeonDamageBonus => Mathf.Max(0, savedTemporaryDungeonDamageBonus);
    public int PendingDangerContractBonus => Mathf.Max(0, savedPendingDangerContractBonus);
    public int LastReturnedDangerLevel => Mathf.Max(0, savedLastReturnedDangerLevel);
    public string RecentDeathPenaltySummary => recentDeathPenaltySummary;
    public string RecentCampReturnSummary => recentCampReturnSummary;
    public bool HasRecentDeathPenaltySummary => !string.IsNullOrWhiteSpace(recentDeathPenaltySummary);
    public bool HasRecentCampReturnSummary => !string.IsNullOrWhiteSpace(recentCampReturnSummary);

    [SerializeField] private List<LootItemData> savedItems = new List<LootItemData>();
    [SerializeField] private List<LootItemData> savedCaravanCargo = new List<LootItemData>();
    [SerializeField] private int savedGold;
    [SerializeField] private float savedBonusMaxWeight;
    [SerializeField] private int savedPlayerBaseMaxHealth = 100;
    [SerializeField] private int savedPlayerCurrentHealth = 100;
    [SerializeField] private int savedCarryUpgradePurchases;
    [SerializeField] private int savedVitalityUpgradePurchases;
    [SerializeField] private int savedPayoutUpgradePurchases;
    [SerializeField] private int savedRecoveryUpgradePurchases;
    [SerializeField] private int savedCombatUpgradePurchases;
    [SerializeField] private float savedGuildPayoutBonusRate;
    [SerializeField] private float savedOvernightHealBonusPercent;
    [SerializeField] private int savedPlayerDamageBonus;
    [SerializeField] private int savedTemporaryDungeonDamageBonus;
    [SerializeField] private int savedGuildStationRollCounter;
    [SerializeField] private int savedCampVisitCounter;
    [SerializeField] private int savedDungeonVisitCounter;
    [SerializeField] private List<GuildStationStockState> savedGuildStationStock = new List<GuildStationStockState>();
    [SerializeField] private List<WorldProcessState> savedWorldProcessStates = new List<WorldProcessState>();
    [SerializeField] private int currentQuotaValue;
    [SerializeField] private bool cycleResolved;
    // Fresh for every campaign, so its attribute reward can be granted only once.
    [SerializeField] private string cycleToken;
    // Set when this machine's player dies in the dungeon. Being raised by Resurrection does not clear it: the fall is still paid for at camp.
    [SerializeField] private bool fellThisExpedition;
    public bool FellThisExpedition => fellThisExpedition;
    public void NoteFall() { if (SceneManager.GetActiveScene().name == DungeonSceneName) fellThisExpedition = true; }

    // RR-001: a solo death ends the expedition. The death is written to the save at once, so quitting on the death
    // screen cannot dodge it: the next launch applies the same return to camp.
    [SerializeField] private bool soloDeathPending;
    public bool SoloDeathPending => soloDeathPending;
    public static bool Solo => !DungeonParty.Guest && !DungeonParty.Host;
    public string DeathLossPreview() => DeathRules.purchasedBonuses == OnDeath.Lost ? BuildPersistentBonusLossSummary() : string.Empty;
    public void BeginSoloDeath()
    {
        if (!Solo || soloDeathPending) return;
        NoteFall();
        soloDeathPending = true;
        SaveVault.Gather();
        SaveVault.Save("solo death");
    }
    // A development-build revive undoes the death: nothing is left pending for the next extraction (QA H1).
    public void CancelSoloDeath()
    {
        if (!soloDeathPending) return;
        soloDeathPending = false;
        fellThisExpedition = false;
        SaveVault.Soon("death undone");
    }
    public void ConfirmSoloDeath()
    {
        if (!soloDeathPending) return;
        soloDeathPending = false;
        TravelToScene(SceneManager.GetActiveScene().name == DungeonSceneName ? CampSceneName : SceneManager.GetActiveScene().name);
    }
    // The game was closed on the death screen: the expedition is still lost.
    private void ApplyPendingSoloDeath()
    {
        soloDeathPending = false;
        fellThisExpedition = false;
        BankDangerContractBonusFromCurrentExpedition();
        savedTemporaryDungeonDamageBonus = 0;
        // The same rules as the camp-return death branch (DeathRules), so a rule change costs the same either way.
        ArmStakes(); // build queue item 1: a high-stakes expedition's loot rule survives the restart
        recentDeathPenaltySummary = DeathRules.purchasedBonuses == OnDeath.Lost ? BuildPersistentBonusLossSummary() : string.Empty;
        string gearLost = TakeDeathCosts(false); // DeathReturn.cs
        if (gearLost != "") recentDeathPenaltySummary = string.IsNullOrWhiteSpace(recentDeathPenaltySummary) ? gearLost : recentDeathPenaltySummary + ", " + gearLost;
        if (DeathRules.purchasedBonuses == OnDeath.Lost) ResetPersistentStatBonuses();
        pendingCampReturnTargetHealth = savedPlayerBaseMaxHealth;
        pendingCampReturnHealthEnforcementFrames = 45;
        recentCampReturnSummary = string.IsNullOrWhiteSpace(recentDeathPenaltySummary)
            ? "You died in the dungeon and woke at camp at full health. There was nothing to lose."
            : $"You died in the dungeon and woke at camp at full health. Lost: {recentDeathPenaltySummary}.";
        recentCampReturnSummary += refitted;
        recentCampReturnSummary += EndStakes(true);
        pendingCampReturnRecapNotice = true;
        AdvanceDayFromDungeonReturn();
        ResetExpeditionDanger();
        Notify(recentCampReturnSummary);
        SaveVault.Soon("death applied");
    }
    [SerializeField] private bool lastCycleSucceeded;
    [SerializeField] private string cycleSummary = "Cycle active.";
    [SerializeField] private bool hasRecentCycleResult;
    [SerializeField] private bool recentCycleSucceeded;
    [SerializeField] private string recentCycleSummary = string.Empty;
    [SerializeField] private int pendingCampReturnHealthEnforcementFrames;
    [SerializeField] private int pendingCampReturnTargetHealth = -1;
    [SerializeField] private CaravanDecisionAction selectedCaravanDecision = CaravanDecisionAction.ReturnToCamp;
    [SerializeField] private int savedPendingDangerContractBonus;
    [SerializeField] private int savedLastReturnedDangerLevel;
    [SerializeField] private string recentDeathPenaltySummary = string.Empty;
    [SerializeField] private string recentCampReturnSummary = string.Empty;
    [SerializeField] private bool pendingCampReturnRecapNotice;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        EnsureInstance();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
        EnsureCycleDefaults();
    }

    private void OnDestroy()
    {
        if (instance != this)
        {
            return;
        }

        SceneManager.sceneLoaded -= OnSceneLoaded;
        instance = null;
    }

    private void Update()
    {
        if (DungeonParty.Guest || DungeonParty.Host || !enableDebugHotkeys || !Debug.isDebugBuild)
        {
            return;
        }

        // Number keys belong to the ability slots; debug travel needs Ctrl held.
        bool travelKeys = GameKeys.Held(KeyCode.LeftControl) || GameKeys.Held(KeyCode.RightControl);

        if (travelKeys && GameKeys.Down(KeyCode.Alpha1))
        {
            GoToCamp();
        }

        if (travelKeys && GameKeys.Down(KeyCode.Alpha2))
        {
            GoToDungeon();
        }

        if (travelKeys && GameKeys.Down(KeyCode.Alpha3))
        {
            GoToGuild();
        }

        if (GameKeys.Down(KeyCode.N))
        {
            AdvanceDay();
        }

        if (GameKeys.Down(KeyCode.R))
        {
            StartNewCycle();
        }

        if (GameKeys.Down(KeyCode.F8))
        {
            SetEnemiesTemporarilyDisabled(!enemiesTemporarilyDisabled);
        }
    }

    public void GoToDungeon()
    {
        if (!CanLeaveGuild())
        {
            return;
        }

        if (!CanTravelToDungeon())
        {
            AudioCuePlayer.UI("Denied");
            return;
        }

        if(!DungeonParty.CanDepart())return;
        Notify("Traveling to Dungeon");
        LoadScene(DungeonSceneName);
    }

    public void GoToCamp()
    {
        if (!CanLeaveGuild())
        {
            return;
        }

        Notify("Traveling to Camp");
        LoadScene(CampSceneName);
    }

    public void GoToGuild()
    {
        if (!CanTravelToGuild())
        {
            AudioCuePlayer.UI("Denied");
            return;
        }

        Notify("Traveling to Guild");
        LoadScene(GuildSceneName);
    }

    public void TravelToScene(string sceneName)
    {
        if (sceneName == CampSceneName)
        {
            GoToCamp();
            return;
        }

        if (sceneName == DungeonSceneName)
        {
            GoToDungeon();
            return;
        }

        if (sceneName == GuildSceneName)
        {
            GoToGuild();
            return;
        }

        if (!CanLeaveGuild())
        {
            return;
        }

        Notify("Traveling to " + sceneName);
        LoadScene(sceneName);
    }

    public void AdvanceDay()
    {
        currentDay++;
        Notify("Day advanced to: " + currentDay);

        if (currentDay > maxDays)
        {
            Notify("Out of days. Go to Guild.");
        }
    }

    public bool StayOvernightAtCaravan()
    {
        if(DungeonParty.Guest)return false;
        string activeSceneName = SceneManager.GetActiveScene().name;

        if (activeSceneName != DungeonSceneName)
        {
            Notify("You can only stay overnight at the dungeon caravan.");
            return false;
        }

        if (currentDay >= maxDays)
        {
            Notify("No days remain. Head to the Guild to resolve the cycle.");
            return false;
        }

        if(KistaWorld.Live && !KistaWorld.Live.Grow())
        {
            Notify("The passage is blocked. No day spent.");
            return false;
        }
        DungeonParty.LeaveBehind();
        currentDay++;
        expeditionDangerLevel++;
        DungeonParty.Overnight();
        AudioCuePlayer.UI("Rest");
        int restoredHealth = RestoreHealthAtCaravan();
        string bedrolls = CaravanWorks.Rest(DungeonParty.Local<PlayerAttack>()?.gameObject);
        int lootBonusValue = AmplifyLooseDungeonLootValues(out int affectedLootCount);
        string lootBonusText = affectedLootCount > 0
            ? $" Loose loot gained +{lootBonusValue} total value across {affectedLootCount} item(s)."
            : string.Empty;
        cycleSummary = restoredHealth > 0
            ? $"Stayed overnight in the caravan. Day {currentDay}/{maxDays}. Danger level {expeditionDangerLevel}. Restored {restoredHealth} health.{lootBonusText}"
            : $"Stayed overnight in the caravan. Day {currentDay}/{maxDays}. Danger level {expeditionDangerLevel}.{lootBonusText}";
        cycleSummary += bedrolls;
        Notify(cycleSummary);
        CommitNight(); // save overhaul: the night is written at once, before its transition plays (Save/RunManagerCompany.cs)
        GuildTravel.Show(true,currentDay);
        return true;
    }

    // The day clock: someone still underground at midnight is carried out. The day is spent like a night at the
    // caravan, but without the rest: no recovery. When no night can be spent there, it is a return to camp.
    public string CarriedOutAtMidnight()
    {
        if(DungeonParty.Guest || SceneManager.GetActiveScene().name!=DungeonSceneName)return string.Empty;
        if(currentDay>=maxDays || (KistaWorld.Live && !KistaWorld.Live.Grow()))
        {
            cycleSummary="You collapsed in the dark and were carried back to camp.";
            Notify(cycleSummary);
            LoadScene(CampSceneName);
            return cycleSummary;
        }
        DungeonParty.LeaveBehind();
        currentDay++;
        expeditionDangerLevel++;
        AudioCuePlayer.UI("Lost");
        AmplifyLooseDungeonLootValues(out _);
        cycleSummary=$"You collapsed in the dark and woke at the caravan. Day {currentDay}/{maxDays}. Danger level {expeditionDangerLevel}. No rest, no recovery.";
        Notify(cycleSummary);
        CommitNight(); // save overhaul: written at once
        return cycleSummary;
    }

    public float GetCycleDifficultyMultiplier()
    {
        int completedCycles = Mathf.Max(0, cycleNumber - 1);
        return 1f + completedCycles * cycleDifficultyStep;
    }

    public float GetDangerMultiplier()
    {
        return 1f + Mathf.Max(0, expeditionDangerLevel) * dangerDifficultyStep;
    }

    public float GetCombatDifficultyMultiplier()
    {
        return GetCycleDifficultyMultiplier() * GetDangerMultiplier();
    }

    public void SetEnemiesTemporarilyDisabled(bool disabled)
    {
        enemiesTemporarilyDisabled = disabled;
        Notify(disabled ? "Enemies temporarily disabled." : "Enemies re-enabled.");

        if (SceneManager.GetActiveScene().name == DungeonSceneName)
        {
            ApplyEnemyToggleToActiveDungeon();
        }
    }

    public int GetRemainingQuotaValue()
    {
        return Mathf.Max(0, quotaTarget - currentQuotaValue);
    }

    public int GetGuildPayoutEstimate(int submittedValue)
    {
        int clampedValue = Mathf.Max(0, submittedValue);
        return Mathf.RoundToInt(clampedValue * GetEffectiveGuildTurnInGoldReturnRate()*NoviceGrace.Pay);
    }

    public int GetOvernightHealPercent()
    {
        return Mathf.RoundToInt(GetEffectiveOvernightHealPercent() * 100f);
    }

    public int GetCampReturnHealPercent()
    {
        return Mathf.RoundToInt(Mathf.Clamp01(campReturnHealPercent) * 100f);
    }

    public CaravanDecisionAction SelectedCaravanDecision => selectedCaravanDecision;

    public int GetQuotaSuccessGoldReward()
    {
        return Mathf.Max(0, Mathf.RoundToInt(GetBaseQuotaSuccessGoldReward() * ExpeditionModifiers.Live.reward * NoviceGrace.Pay) + savedPendingDangerContractBonus);
    }

    public string GetCaravanDecisionDisplayName(CaravanDecisionAction decision)
    {
        return decision switch
        {
            CaravanDecisionAction.ReturnToCamp => "Return to Camp",
            CaravanDecisionAction.StayOvernight => "Stay Overnight",
            _ => "Caravan Choice"
        };
    }

    public void SelectCaravanDecision(CaravanDecisionAction decision)
    {
        selectedCaravanDecision = decision;
        AudioCuePlayer.UI("Select");
        Notify($"Caravan choice set: {GetCaravanDecisionDisplayName(decision)}. {GetCaravanDecisionNoticeSummary(decision)}");
    }

    public string GetCaravanSelectorPromptText(CaravanDecisionAction decision)
    {
        string selectedText = selectedCaravanDecision == decision ? "Selected" : "Not Selected";
        bool playerInsideCaravan = IsPlayerInsideActiveCaravan();

        if (decision == CaravanDecisionAction.ReturnToCamp)
        {
            return
                $"Click  Select {GetCaravanDecisionDisplayName(decision)}  ({selectedText})\n" +
                $"Bank the haul and head back.\n" +
                $"{(playerInsideCaravan ? "Ready to confirm." : "Step into the caravan to confirm.")}";
        }

        if (currentDay >= maxDays)
        {
            return $"Click  Select {GetCaravanDecisionDisplayName(decision)}  ({selectedText})\nNo days remain. This choice will fail.";
        }

        return
            $"Click  Select {GetCaravanDecisionDisplayName(decision)}  ({selectedText})\n" +
            $"Rest, then push one more day.\n" +
            $"You recover, but the dungeon gets harsher.";
    }

    public string GetCaravanExecutePromptText()
    {
        bool playerInsideCaravan = IsPlayerInsideActiveCaravan();
        string insideText = playerInsideCaravan ? "Inside caravan" : "Outside caravan";
        return
            $"Click  Confirm Caravan Choice\n" +
            $"Selected: {GetCaravanDecisionDisplayName(selectedCaravanDecision)}  {insideText}\n" +
            $"{GetCaravanDecisionExecutionSummary(selectedCaravanDecision)}";
    }

    public bool ExecuteSelectedCaravanDecision(out string message)
    {
        message = string.Empty;
        if(DungeonParty.Guest){message="The host confirms caravan travel.";return false;}

        if (SceneManager.GetActiveScene().name != DungeonSceneName)
        {
            message = "Caravan choices can only be confirmed from the dungeon caravan.";
            return false;
        }

        if (!IsPlayerInsideActiveCaravan())
        {
            message = "You must be inside the caravan to confirm this choice.";
            return false;
        }

        if (selectedCaravanDecision == CaravanDecisionAction.StayOvernight)
        {
            if(currentDay>=maxDays){message="No days remain.";return false;}
            if(StayOvernightAtCaravan())return true;
            message="Could not stay overnight. No day spent.";
            return false;
        }

        if(!CanLeaveGuild()){message="Cannot leave yet.";return false;}
        LoadScene(CampSceneName,true);
        return true;
    }

    public int GetGuildUpgradeLevel(GuildUpgradeType upgradeType)
    {
        return upgradeType switch
        {
            GuildUpgradeType.CarryCapacity => Mathf.Max(0, savedCarryUpgradePurchases),
            GuildUpgradeType.Vitality => Mathf.Max(0, savedVitalityUpgradePurchases),
            GuildUpgradeType.GuildPayout => Mathf.Max(0, savedPayoutUpgradePurchases),
            GuildUpgradeType.OvernightRecovery => Mathf.Max(0, savedRecoveryUpgradePurchases),
            GuildUpgradeType.CombatTraining => Mathf.Max(0, savedCombatUpgradePurchases),
            _ => 0
        };
    }

    public int GetGuildUpgradeCost(GuildUpgradeType upgradeType)
    {
        if (upgradeType == GuildUpgradeType.CarryCapacity)
        {
            return Mathf.Max(1, carryUpgradeBaseCost + GetGuildUpgradeLevel(upgradeType) * carryUpgradeCostStep);
        }

        if (upgradeType == GuildUpgradeType.Vitality)
        {
            return Mathf.Max(1, vitalityUpgradeBaseCost + GetGuildUpgradeLevel(upgradeType) * vitalityUpgradeCostStep);
        }

        if (upgradeType == GuildUpgradeType.GuildPayout)
        {
            return Mathf.Max(1, payoutUpgradeBaseCost + GetGuildUpgradeLevel(upgradeType) * payoutUpgradeCostStep);
        }

        if (upgradeType == GuildUpgradeType.OvernightRecovery)
        {
            return Mathf.Max(1, recoveryUpgradeBaseCost + GetGuildUpgradeLevel(upgradeType) * recoveryUpgradeCostStep);
        }

        return Mathf.Max(1, combatUpgradeBaseCost + GetGuildUpgradeLevel(upgradeType) * combatUpgradeCostStep);
    }

    public string GetGuildUpgradeOfferSummary(GuildUpgradeType upgradeType)
    {
        return $"{GetGuildUpgradeEffectSummary(upgradeType)} for {GetGuildUpgradeCost(upgradeType)}g";
    }

    public bool TryPurchaseGuildUpgrade(GuildUpgradeType upgradeType, Inventory inventory, out string message)
    {
        message = string.Empty;

        if (inventory == null)
        {
            message = "No inventory found for guild purchase.";
            return false;
        }

        if(inventory.TryGetComponent<NetworkTraveller>(out var peer))
            return BuyForGuest(upgradeType,peer,out message);
        int cost = GetGuildUpgradeCost(upgradeType);

        if (!inventory.SpendGold(cost))
        {
            message = $"Not enough gold. Need {cost}g.";
            return false;
        }

        if (upgradeType == GuildUpgradeType.CarryCapacity)
        {
            savedCarryUpgradePurchases++;
            savedBonusMaxWeight = Mathf.Max(0f, savedBonusMaxWeight + carryUpgradeAmount);
            inventory.bonusMaxWeight = savedBonusMaxWeight;
            message = $"Bought +{carryUpgradeAmount:0.#} carry for {cost}g.";
        }
        else if (upgradeType == GuildUpgradeType.Vitality)
        {
            savedVitalityUpgradePurchases++;
            savedPlayerBaseMaxHealth = Mathf.Max(1, savedPlayerBaseMaxHealth + vitalityUpgradeAmount);
            savedPlayerCurrentHealth = Mathf.Min(savedPlayerBaseMaxHealth, savedPlayerCurrentHealth + vitalityUpgradeAmount);

            Health playerHealth = FindPlayerHealth();
            if (playerHealth != null)
            {
                int healedHealth = Mathf.Min(playerHealth.CurrentHealth + vitalityUpgradeAmount, savedPlayerBaseMaxHealth);
                playerHealth.ConfigureState(savedPlayerBaseMaxHealth, healedHealth, false);
            }

            message = $"Bought +{vitalityUpgradeAmount} max health for {cost}g.";
        }
        else if (upgradeType == GuildUpgradeType.GuildPayout)
        {
            savedPayoutUpgradePurchases++;
            savedGuildPayoutBonusRate += payoutUpgradeAmount;
            message = $"Bought +{Mathf.RoundToInt(payoutUpgradeAmount * 100f)}% guild payout for {cost}g.";
        }
        else if (upgradeType == GuildUpgradeType.OvernightRecovery)
        {
            savedRecoveryUpgradePurchases++;
            savedOvernightHealBonusPercent += recoveryUpgradeAmount;
            message = $"Bought +{Mathf.RoundToInt(recoveryUpgradeAmount * 100f)}% overnight heal for {cost}g.";
        }
        else
        {
            savedCombatUpgradePurchases++;
            savedPlayerDamageBonus += combatUpgradeAmount;
            ApplyPlayerAttackBonus();
            message = $"Bought +{combatUpgradeAmount} combat damage for {cost}g.";
        }

        return true;
    }

    bool BuyForGuest(GuildUpgradeType type,NetworkTraveller p,out string message)
    {
        int i=(int)type;
        int step=type switch
        {
            GuildUpgradeType.CarryCapacity=>carryUpgradeCostStep,
            GuildUpgradeType.Vitality=>vitalityUpgradeCostStep,
            GuildUpgradeType.GuildPayout=>payoutUpgradeCostStep,
            GuildUpgradeType.OvernightRecovery=>recoveryUpgradeCostStep,
            _=>combatUpgradeCostStep
        };
        int cost=Mathf.Max(1,GetGuildUpgradeCost(type)+step*(p.levels[i]-GetGuildUpgradeLevel(type)));
        message="Not enough gold.";
        if(!p.bag.SpendGold(cost))return false;
        p.levels[i]++;
        if(i==0)p.bag.bonusMaxWeight+=carryUpgradeAmount;
        if(i==1)p.life.ConfigureState(p.life.maxHealth+vitalityUpgradeAmount,p.life.CurrentHealth+vitalityUpgradeAmount,false);
        if(i==4)p.GetComponent<PlayerAttack>().ApplyRunDamageBonus(p.levels[i]*combatUpgradeAmount);
        message="Purchased "+GetGuildUpgradeDisplayName(type);
        return true;
    }

    public const string Smith="smith";
    public bool TryPurchaseGuildStation(string stationId, Inventory inventory, out string message)
    {
        message = string.Empty;
        if(stationId==Smith)
        {
            // The smith is a service, not stock: it never sells out and charges by the wear it removes.
            if(!inventory){message="No pack to mend.";return false;}
            bool mended=inventory.Repair(out message);
            if(mended)Notify("Smith: "+message);
            return mended;
        }
        EnsureGuildStationStock();

        GuildStationStockState stationState = GetGuildStationState(stationId);

        if (stationState == null)
        {
            message = "That guild station has no stock configured.";
            return false;
        }

        if (stationState.soldOut)
        {
            message = $"{GetGuildStationDisplayName(stationId)} is sold out for cycle {cycleNumber}.";
            return false;
        }

        bool purchased = TryPurchaseGuildUpgrade(stationState.offerType, inventory, out message);

        if (!purchased)
        {
            return false;
        }

        stationState.soldOut = true;
        message = $"{GetGuildStationDisplayName(stationId)} sold {GetGuildUpgradeDisplayName(stationState.offerType)}. {GetGuildUpgradeEffectSummary(stationState.offerType)} applied.";
        Notify(message);
        return true;
    }

    public bool IsGuildStationSoldOut(string stationId)
    {
        EnsureGuildStationStock();
        GuildStationStockState stationState = GetGuildStationState(stationId);
        return stationState != null && stationState.soldOut;
    }

    public GuildUpgradeType GetGuildStationOfferType(string stationId)
    {
        EnsureGuildStationStock();
        GuildStationStockState stationState = GetGuildStationState(stationId);
        return stationState != null ? stationState.offerType : GuildUpgradeType.CarryCapacity;
    }

    public int GetGuildStationSoldCount()
    {
        EnsureGuildStationStock();
        int soldCount = 0;

        foreach (GuildStationStockState state in savedGuildStationStock)
        {
            if (state != null && state.rolledCycleNumber == cycleNumber && state.soldOut)
            {
                soldCount++;
            }
        }

        return soldCount;
    }

    public string GetGuildStationStatusSummary()
    {
        EnsureGuildStationStock();
        int soldCount = GetGuildStationSoldCount();
        return soldCount > 0 ? $"The guild stations sell: ({soldCount} sold out this contract)" : "The guild stations sell:";
    }

    public string GetGuildStationOfferBoardSummary()
    {
        EnsureGuildStationStock();
        return
            $"{GetGuildStationBoardEntry("quartermaster")} | {GetGuildStationBoardEntry("surgeon")}\n" +
            $"{GetGuildStationBoardEntry("broker")} | {GetGuildStationBoardEntry("provisioner")}";
    }

    public string GetGuildStationPromptText(string stationId, string stationName, string stationDescription)
    {
        if(stationId==Smith)
        {
            var pack=DungeonParty.Local<Inventory>();
            int due=pack?pack.RepairCost():0;
            return due>0?$"Click  {stationName}\nMend worn gear  {due}g  (you have {pack.gold}g)":$"{stationName}\nNothing needs mending";
        }
        EnsureGuildStationStock();
        GuildStationStockState stationState = GetGuildStationState(stationId);

        if (stationState == null)
        {
            return $"Click  {stationName}";
        }

        if (stationState.soldOut)
        {
            return $"Click  {stationName}  SOLD OUT\nRestocks next cycle";
        }

        Inventory inventory = DungeonParty.Local<Inventory>();
        int currentGold = inventory != null ? inventory.gold : 0;
        GuildUpgradeType offerType = stationState.offerType;
        return $"Click  {stationName}  {GetGuildUpgradeDisplayName(offerType)}  {GetGuildUpgradeCost(offerType)}g\n{stationDescription}  {GetGuildUpgradeEffectSummary(offerType)}  Gold {currentGold}";
    }

    public bool TryUseWorldProcess(string stationId, WorldProcessType processType, Inventory inventory, out string message)
    {
        message = string.Empty;

        if (!CanUseWorldProcess(stationId, processType, out string blockReason))
        {
            message = blockReason;
            return false;
        }

        int cost = GetWorldProcessCost(processType);

        if (cost > 0)
        {
            if (inventory == null)
            {
                message = "No inventory found for this service.";
                return false;
            }

            if (!inventory.SpendGold(cost))
            {
                message = $"Need {cost}g for {GetWorldProcessDisplayName(processType)}.";
                return false;
            }
        }

        switch (processType)
        {
            case WorldProcessType.DungeonFieldClinic:
                int fieldRestored = HealPlayerFlat(dungeonFieldClinicHealAmount);
                message = fieldRestored > 0
                    ? $"Field clinic restored {fieldRestored} health."
                    : "Field clinic found no wounds to patch.";
                break;
            case WorldProcessType.DungeonSharpeningStone:
                savedTemporaryDungeonDamageBonus = Mathf.Max(savedTemporaryDungeonDamageBonus, dungeonSharpeningDamageAmount);
                ApplyPlayerAttackBonus();
                message = $"Sharpened your kit. +{dungeonSharpeningDamageAmount} damage until you leave the dungeon.";
                break;
            default:
                message = "This service is not configured.";
                return false;
        }

        MarkWorldProcessUsed(stationId);
        Notify(message);
        return true;
    }

    public bool CanUseWorldProcess(string stationId, WorldProcessType processType, out string reason)
    {
        reason = string.Empty;
        WorldProcessState state = GetOrCreateWorldProcessState(stationId);

        switch (processType)
        {
            case WorldProcessType.DungeonFieldClinic:
                if (state.lastUsedDay == currentDay)
                {
                    reason = "Already used today.";
                    return false;
                }

                return true;
            case WorldProcessType.DungeonSharpeningStone:
                if (state.lastUsedDungeonVisit == savedDungeonVisitCounter)
                {
                    reason = "Already sharpened this expedition.";
                    return false;
                }

                return true;
            default:
                reason = "Unavailable.";
                return false;
        }
    }

    public string GetWorldProcessPromptText(string stationId, string stationName, string stationDescription, WorldProcessType processType)
    {
        CanUseWorldProcess(stationId, processType, out string restriction);
        int cost = GetWorldProcessCost(processType);
        Inventory inventory = DungeonParty.Local<Inventory>();
        int currentGold = inventory != null ? inventory.gold : 0;

        if (!string.IsNullOrWhiteSpace(restriction))
        {
            return $"Click  {stationName}  ({restriction})\n{stationDescription}";
        }

        string costText = cost > 0 ? $"{cost}g" : "Free";
        return $"Click  {stationName}  {costText}\n{stationDescription}  {GetWorldProcessEffectSummary(processType)}  Gold {currentGold}";
    }

    public string GetDungeonProcessSummary()
    {
        return $"Dungeon services  Field Clinic +{dungeonFieldClinicHealAmount} hp/day  |  Sharpening Stone +{dungeonSharpeningDamageAmount} dmg/visit  |  Overnight buffs loose loot by {Mathf.RoundToInt(overnightLooseLootValueBonusRate * 100f)}%";
    }

    public string GetTemporaryRunBuffSummary()
    {
        List<string> parts = new List<string>();

        if (savedTemporaryDungeonDamageBonus > 0)
        {
            parts.Add($"+{savedTemporaryDungeonDamageBonus} dmg");
        }

        return parts.Count > 0 ? string.Join("  ", parts) : "No temp buffs";
    }

    private string GetGuildStationBoardEntry(string stationId)
    {
        GuildStationStockState stationState = GetGuildStationState(stationId);

        if (stationState == null)
        {
            return $"{GetGuildStationDisplayName(stationId)}: nothing today";
        }

        string offerText = stationState.soldOut
            ? "sold out this contract"
            : $"{GetGuildUpgradeDisplayName(stationState.offerType)} ({GetGuildUpgradeEffectSummary(stationState.offerType)})";
        return $"{GetGuildStationDisplayName(stationId)}: {offerText}";
    }

    public string GetGuildResolutionSummary(int pendingTurnInValue)
    {
        int projectedQuota = currentQuotaValue + Mathf.Max(0, pendingTurnInValue);
        int remainingAfterTurnIn = Mathf.Max(0, quotaTarget - projectedQuota);

        if (remainingAfterTurnIn <= 0)
        {
            return "Leaving after this turn-in clears quota and advances the cycle.";
        }

        return $"Leaving the guild without the quota ends the game. Still missing {remainingAfterTurnIn} value."; // build queue item 2
    }

    public string GetGuildProcessSummary()
    {
        return "Guild flow: drop loot on the tray, turn it in, buy from the stations you want, then leave for camp.";
    }

    public string GetGuildUpgradeDisplayName(GuildUpgradeType upgradeType)
    {
        return upgradeType switch
        {
            GuildUpgradeType.CarryCapacity => "Pack Frame",
            GuildUpgradeType.Vitality => "Vitality Training",
            GuildUpgradeType.GuildPayout => "Broker's Cut",
            GuildUpgradeType.OvernightRecovery => "Caravan Tonic",
            GuildUpgradeType.CombatTraining => "Combat Drills",
            _ => "Upgrade"
        };
    }

    public string GetGuildUpgradeEffectSummary(GuildUpgradeType upgradeType)
    {
        return upgradeType switch
        {
            GuildUpgradeType.CarryCapacity => $"+{carryUpgradeAmount:0.#} carry",
            GuildUpgradeType.Vitality => $"+{vitalityUpgradeAmount} max health",
            GuildUpgradeType.GuildPayout => $"+{Mathf.RoundToInt(payoutUpgradeAmount * 100f)}% payout",
            GuildUpgradeType.OvernightRecovery => $"+{Mathf.RoundToInt(recoveryUpgradeAmount * 100f)}% overnight heal",
            GuildUpgradeType.CombatTraining => $"+{combatUpgradeAmount} damage",
            _ => "Upgrade"
        };
    }

    public string GetWorldProcessDisplayName(WorldProcessType processType)
    {
        return processType switch
        {
            WorldProcessType.DungeonFieldClinic => "Field Clinic",
            WorldProcessType.DungeonSharpeningStone => "Sharpening Stone",
            _ => "Service"
        };
    }

    public string GetWorldProcessEffectSummary(WorldProcessType processType)
    {
        return processType switch
        {
            WorldProcessType.DungeonFieldClinic => $"+{dungeonFieldClinicHealAmount} health",
            WorldProcessType.DungeonSharpeningStone => $"+{dungeonSharpeningDamageAmount} damage until camp",
            _ => "Service"
        };
    }

    public int GetWorldProcessCost(WorldProcessType processType)
    {
        return processType switch
        {
            WorldProcessType.DungeonFieldClinic => 0,
            WorldProcessType.DungeonSharpeningStone => 0,
            _ => 0
        };
    }

    public string GetGuildStationDisplayName(string stationId)
    {
        return stationId switch
        {
            "quartermaster" => "Quartermaster",
            "surgeon" => "Surgeon",
            "broker" => "Broker",
            "provisioner" => "Provisioner",
            _ => "Guild Station"
        };
    }

    public string GetTravelRestrictionSummary(string destinationScene)
    {
        if (destinationScene == DungeonSceneName && currentDay >= maxDays)
        {
            return "Out of days";
        }

        if (destinationScene == GuildSceneName)
        {
            string activeSceneName = SceneManager.GetActiveScene().name;

            if (activeSceneName == DungeonSceneName)
            {
                return "Return to camp first";
            }

            if (activeSceneName == CampSceneName && currentDay <= 1)
            {
                return "Locked on day 1";
            }
        }

        return string.Empty;
    }

    public void PostNotice(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        Notify(message);
    }

    public void CommitGuildTurnIn(int amount, Inventory inventory)
    {
        FirstSteps.TurnedIn(); // RR-004: the first loop ends at the first turn-in
        if (cycleResolved)
        {
            Notify("Cycle already resolved. Press R to start a new cycle.");
            return;
        }

        int clampedAmount = Mathf.Max(0, amount);
        bool pending=currentQuotaValue<quotaTarget;
        currentQuotaValue += clampedAmount;
        float rate=inventory && inventory.TryGetComponent<NetworkTraveller>(out var peer)
            ?Mathf.Clamp(guildTurnInGoldReturnRate+peer.levels[2]*payoutUpgradeAmount,.4f,.5f)
            :GetEffectiveGuildTurnInGoldReturnRate();
        int goldPayout = Mathf.RoundToInt(clampedAmount * rate);
        goldPayout=Mathf.RoundToInt(goldPayout*ThiefArts.Fence(inventory)*NoviceGrace.Pay);

        if (inventory != null && goldPayout > 0)
        {
            inventory.AddGold(goldPayout);
        }
        if(clampedAmount>0)AudioCuePlayer.UI(pending && currentQuotaValue>=quotaTarget?"Quota":"Sale",.45f);

        cycleSummary = $"Turned in {clampedAmount}. Payout: {goldPayout} gold. Current quota progress: {currentQuotaValue}/{quotaTarget}.";
        Notify(cycleSummary);
    }

    public void StartNewCycle()
    {
        StartNextCycleInternal(false);

        if (SceneManager.GetActiveScene().name != CampSceneName)
        {
            LoadScene(CampSceneName);
        }
    }

    public void ResolveCycleAndReturnToCamp()
    {
        RecordCycleResolution();

        if (lastCycleSucceeded)
        {
            StartNextCycleInternal(true);
            return;
        }

        ResetCycleAfterFailure(true);
    }

    private void StartNextCycleInternal(bool preserveRecentResult)
    {
        if (SceneManager.GetActiveScene().name == GuildSceneName && !cycleResolved)
        {
            Notify("You are committed to this guild turn-in. Click the sell button to resolve the cycle first.");
            return;
        }

        if (!cycleResolved)
        {
            Notify("Current cycle is still active.");
            return;
        }

        cycleNumber++;
        PrepareFreshCycleState();
        quotaTarget = CalculateQuotaTarget(cycleNumber);

        if (!preserveRecentResult)
        {
            lastCycleSucceeded = false;
            hasRecentCycleResult = false;
            recentCycleSucceeded = false;
            recentCycleSummary = string.Empty;
        }

        Notify($"Started cycle {cycleNumber}. New quota target: {quotaTarget}");
    }

    private void ResetCycleAfterFailure(bool preserveRecentResult)
    {
        if (!cycleResolved)
        {
            Notify("Current cycle is still active.");
            return;
        }

        cycleNumber = 1;
        PrepareFreshCycleState();
        quotaTarget = startingQuotaTarget;

        if (!preserveRecentResult)
        {
            lastCycleSucceeded = false;
            hasRecentCycleResult = false;
            recentCycleSucceeded = false;
            recentCycleSummary = string.Empty;
        }

        cycleSummary = $"Quota failed. Reset to cycle {cycleNumber}. Quota target: {quotaTarget}.";
        Notify(cycleSummary);
    }

    public void SaveInventory(Inventory inventory)
    {
        if (inventory == null)
        {
            return;
        }

        if(!inventory.persistRun || DungeonParty.Guest)return;
        savedItems = inventory.CreateSnapshot();
        savedGold = inventory.gold;
    }

    public void LoadInventory(Inventory inventory)
    {
        if (inventory == null)
        {
            return;
        }

        if(inventory.persistRun && !DungeonParty.Guest)inventory.LoadSnapshot(savedItems, savedGold, savedBonusMaxWeight);
    }

    public void SaveCaravanCargo(CaravanZone caravanZone)
    {
        if (caravanZone == null)
        {
            return;
        }

        savedCaravanCargo = caravanZone.CreateSnapshot();
        Debug.Log($"Saved caravan cargo count: {savedCaravanCargo.Count} from scene {SceneManager.GetActiveScene().name}");
    }

    public void LoadCaravanCargo(CaravanZone caravanZone)
    {
        if (caravanZone == null)
        {
            return;
        }

        Debug.Log($"Loading caravan cargo count: {savedCaravanCargo.Count} into scene {SceneManager.GetActiveScene().name}");
        caravanZone.RestoreCargo(savedCaravanCargo);
    }

    public void ResolveCycleAtGuildExit()
    {
        if (cycleResolved)
        {
            return;
        }

        RecordCycleResolution();
    }

    private void RecordCycleResolution()
    {
        if (cycleResolved)
        {
            return;
        }

        int forfeitedDays = Mathf.Max(0, maxDays - currentDay);
        cycleResolved = true;
        lastCycleSucceeded = currentQuotaValue >= quotaTarget;
        if(!lastCycleSucceeded)AudioCuePlayer.UI("Lost");

        if (lastCycleSucceeded)
        {
            int successReward = AwardGold(GetQuotaSuccessGoldReward());
            cycleSummary = $"Quota met. Final turn-in: {currentQuotaValue}/{quotaTarget}. Contract payout: {successReward}g. {forfeitedDays} day(s) forfeited.";
            if (string.IsNullOrEmpty(cycleToken)) cycleToken = System.Guid.NewGuid().ToString("N");
            RewardToken = cycleToken;
            if (CharacterSkills.AwardCampaign(cycleToken, CharacterProgress.CampaignReward, out string attributeReward)) cycleSummary += " " + attributeReward;
            GuildStanding.CampaignWon(cycleToken);
        }
        else
        {
            cycleSummary = $"Quota failed. Final turn-in: {currentQuotaValue}/{quotaTarget}. {forfeitedDays} day(s) forfeited.";
        }

        hasRecentCycleResult = true;
        recentCycleSucceeded = lastCycleSucceeded;
        recentCycleSummary = cycleSummary;

        Notify(cycleSummary);
        OnCycleResolved(); // save overhaul: the result enters the company history once (Save/RunManagerCompany.cs)
    }

    private static void EnsureInstance()
    {
        if (instance != null)
        {
            return;
        }

        instance = FindAnyObjectByType<RunManager>();

        if (instance != null)
        {
            return;
        }

        GameObject runManagerObject = new GameObject(nameof(RunManager));
        instance = runManagerObject.AddComponent<RunManager>();
    }

    internal GuildStationStockState[] PartyStock=>savedGuildStationStock.ToArray();
    internal void PartyProgress(int cycle,int day,int quota,int goal,GuildStationStockState[] stock)
    {
        cycleNumber=cycle;currentDay=day;currentQuotaValue=quota;quotaTarget=goal;
        if(stock!=null)savedGuildStationStock=new List<GuildStationStockState>(stock);
    }
    private void LoadScene(string sceneName,bool caravanReturn=false)
    {
        if(LoadingVeil.Busy)return;
        if(DungeonParty.Guest)return;
        if(GameOverOnLeaving(sceneName))return; // build queue item 2 (RunManagerStakes.cs)
        if(SceneManager.GetActiveScene().name==DungeonSceneName)DungeonParty.LeaveBehind();
        DungeonParty.Travel(sceneName);
        LoadLocalScene(sceneName,caravanReturn);
    }
    private void LoadLocalScene(string sceneName,bool caravanReturn=false)
    {
        showArrival=false;
        if (SceneManager.GetActiveScene().name == GuildSceneName && sceneName == CampSceneName)
        {
            ResolveCycleAndReturnToCamp();
        }
        else if (SceneManager.GetActiveScene().name == GuildSceneName && sceneName != GuildSceneName)
        {
            ResolveCycleAtGuildExit();
        }

        SaveSceneState();
        if (SceneManager.GetActiveScene().name == CampSceneName && sceneName == DungeonSceneName) BeginStakes(); // build queue item 1

        if (SceneManager.GetActiveScene().name == DungeonSceneName && sceneName == CampSceneName)
        {
            bool raised = fellThisExpedition && savedPlayerCurrentHealth > 0;
            bool playerDiedInDungeon = savedPlayerCurrentHealth <= 0 || fellThisExpedition;
            ArmStakes();
            showArrival=caravanReturn && !playerDiedInDungeon;
            fellThisExpedition = false;
            BankDangerContractBonusFromCurrentExpedition();
            savedTemporaryDungeonDamageBonus = 0;

            if (playerDiedInDungeon)
            {
                // What a death costs is set in DeathRules, and taken in DeathReturn.cs. The cargo stays when someone of the party stands.
                recentDeathPenaltySummary = DeathRules.purchasedBonuses == OnDeath.Lost ? BuildPersistentBonusLossSummary() : string.Empty;
                string gearLost = TakeDeathCosts(savedPlayerCurrentHealth > 0 && !abandoning || DungeonParty.PeerStanding);
                if (gearLost != "") recentDeathPenaltySummary = string.IsNullOrWhiteSpace(recentDeathPenaltySummary) ? gearLost : recentDeathPenaltySummary + ", " + gearLost;
                AudioCuePlayer.UI(string.IsNullOrWhiteSpace(recentDeathPenaltySummary)?"Revive":"Lost");
                if (DeathRules.purchasedBonuses == OnDeath.Lost) ResetPersistentStatBonuses();
                pendingCampReturnTargetHealth = savedPlayerBaseMaxHealth;
                pendingCampReturnHealthEnforcementFrames = 45;
                recentCampReturnSummary = string.IsNullOrWhiteSpace(recentDeathPenaltySummary)
                    ? "Returned to camp revived at full health. There was nothing to lose."
                    : $"Returned to camp revived at full health. Lost: {recentDeathPenaltySummary}.";
                recentCampReturnSummary += refitted;
                if (abandoning) recentCampReturnSummary = "You abandoned the expedition. " + recentCampReturnSummary.Replace("Returned to camp revived at full health", "You are back at camp at full health");
                else if (raised) recentCampReturnSummary = "You fell in the dungeon and were raised. " + recentCampReturnSummary;
            }
            else
            {
                int restoredHealth = RestoreHealthOnCampReturn();
                pendingCampReturnTargetHealth = Mathf.Clamp(savedPlayerCurrentHealth, 0, PermanentBaseHealth);
                pendingCampReturnHealthEnforcementFrames = 45;
                recentDeathPenaltySummary = string.Empty;
                recentCampReturnSummary = restoredHealth > 0
                    ? $"Returned to camp and recovered some health.{GetBankedDangerRewardSentence()}"
                    : $"Returned to camp.{GetBankedDangerRewardSentence()}";

                if (restoredHealth > 0)
                {
                    AudioCuePlayer.UI("Rest",.27f);
                    Notify($"Returned to camp. Restored {restoredHealth} health.");
                }
            }

            recentCampReturnSummary += EndStakes(playerDiedInDungeon);
            pendingCampReturnRecapNotice = true;

            AdvanceDayFromDungeonReturn();
            ResetExpeditionDanger();

            if (playerDiedInDungeon)
            {
                Notify(recentCampReturnSummary);
            }
        }
        else if (SceneManager.GetActiveScene().name == DungeonSceneName && sceneName != DungeonSceneName)
        {
            savedTemporaryDungeonDamageBonus = 0;
        }

        AudioCuePlayer.UI("Travel",.23f);
        LoadingVeil.Load(sceneName);
    }

    private float GetEffectiveGuildTurnInGoldReturnRate()
    {
        return Mathf.Clamp(guildTurnInGoldReturnRate + savedGuildPayoutBonusRate, 0.4f, 0.5f);
    }

    private float GetEffectiveOvernightHealPercent()
    {
        return Mathf.Clamp(overnightCaravanHealPercent + savedOvernightHealBonusPercent, 0.2f, 1f);
    }

    private void EnsureGuildStationStock()
    {
        if (savedGuildStationStock == null)
        {
            savedGuildStationStock = new List<GuildStationStockState>();
        }

        bool needsReroll = savedGuildStationStock.Count != GuildStationIds.Length;

        if (!needsReroll)
        {
            foreach (string stationId in GuildStationIds)
            {
                GuildStationStockState state = GetGuildStationState(stationId);

                if (state == null || state.rolledCycleNumber != cycleNumber)
                {
                    needsReroll = true;
                    break;
                }
            }
        }

        if (!needsReroll)
        {
            return;
        }

        RerollGuildStationStock();
    }

    private GuildStationStockState GetGuildStationState(string stationId)
    {
        if (savedGuildStationStock == null)
        {
            return null;
        }

        foreach (GuildStationStockState state in savedGuildStationStock)
        {
            if (state != null && string.Equals(state.stationId, stationId, StringComparison.Ordinal))
            {
                return state;
            }
        }

        return null;
    }

    private WorldProcessState GetOrCreateWorldProcessState(string stationId)
    {
        if (savedWorldProcessStates == null)
        {
            savedWorldProcessStates = new List<WorldProcessState>();
        }

        foreach (WorldProcessState state in savedWorldProcessStates)
        {
            if (state != null && string.Equals(state.stationId, stationId, StringComparison.Ordinal))
            {
                return state;
            }
        }

        WorldProcessState newState = new WorldProcessState { stationId = stationId };
        savedWorldProcessStates.Add(newState);
        return newState;
    }

    private void MarkWorldProcessUsed(string stationId)
    {
        WorldProcessState state = GetOrCreateWorldProcessState(stationId);
        state.lastUsedCycleNumber = cycleNumber;
        state.lastUsedDay = currentDay;
        state.lastUsedCampVisit = savedCampVisitCounter;
        state.lastUsedDungeonVisit = savedDungeonVisitCounter;
    }

    private void RerollGuildStationStock()
    {
        if (savedGuildStationStock == null)
        {
            savedGuildStationStock = new List<GuildStationStockState>();
        }

        savedGuildStationStock.Clear();
        savedGuildStationRollCounter++;

        System.Random random = new System.Random(savedGuildStationRollCounter * 48611 + cycleNumber * 7919 + quotaTarget * 17);

        for (int stationIndex = 0; stationIndex < GuildStationIds.Length; stationIndex++)
        {
            GuildUpgradeType offerType = RollGuildUpgradeOffer(random);
            savedGuildStationStock.Add(new GuildStationStockState
            {
                stationId = GuildStationIds[stationIndex],
                offerType = offerType,
                soldOut = false,
                rolledCycleNumber = cycleNumber
            });
        }
    }

    private GuildUpgradeType RollGuildUpgradeOffer(System.Random random)
    {
        List<(GuildUpgradeType type, int weight)> weightedOffers = new List<(GuildUpgradeType type, int weight)>
        {
            (GuildUpgradeType.CarryCapacity, Mathf.Max(1, carryOfferWeight)),
            (GuildUpgradeType.Vitality, Mathf.Max(1, vitalityOfferWeight)),
            (GuildUpgradeType.GuildPayout, Mathf.Max(1, payoutOfferWeight)),
            (GuildUpgradeType.OvernightRecovery, Mathf.Max(1, recoveryOfferWeight)),
            (GuildUpgradeType.CombatTraining, Mathf.Max(1, combatOfferWeight))
        };

        int totalWeight = 0;

        foreach ((GuildUpgradeType _, int weight) in weightedOffers)
        {
            totalWeight += weight;
        }

        int roll = random.Next(totalWeight);

        foreach ((GuildUpgradeType type, int weight) in weightedOffers)
        {
            if (roll < weight)
            {
                return type;
            }

            roll -= weight;
        }

        return GuildUpgradeType.CarryCapacity;
    }

    private void EnsureCycleDefaults()
    {
        if (cycleNumber < 1)
        {
            cycleNumber = 1;
        }

        if (startingQuotaTarget < 1)
        {
            startingQuotaTarget = FirstQuota;
        }

        if (quotaGrowthMultiplier < 1f)
        {
            quotaGrowthMultiplier = QuotaGrowth;
        }

        guildTurnInGoldReturnRate = Mathf.Clamp(guildTurnInGoldReturnRate, 0.4f, 0.5f);

        if (cycleDifficultyStep < 0f)
        {
            cycleDifficultyStep = 0.15f;
        }

        if (dangerDifficultyStep < 0f)
        {
            dangerDifficultyStep = 0.25f;
        }

        overnightCaravanHealPercent = Mathf.Clamp(overnightCaravanHealPercent, 0.2f, 1f);
        campReturnHealPercent = Mathf.Clamp01(campReturnHealPercent);
        quotaSuccessGoldBaseReward = Mathf.Max(0, quotaSuccessGoldBaseReward);
        quotaSuccessGoldRewardStep = Mathf.Max(0, quotaSuccessGoldRewardStep);

        carryUpgradeBaseCost = Mathf.Max(1, carryUpgradeBaseCost);
        carryUpgradeCostStep = Mathf.Max(0, carryUpgradeCostStep);
        carryUpgradeAmount = Mathf.Max(1f, carryUpgradeAmount);
        vitalityUpgradeBaseCost = Mathf.Max(1, vitalityUpgradeBaseCost);
        vitalityUpgradeCostStep = Mathf.Max(0, vitalityUpgradeCostStep);
        vitalityUpgradeAmount = Mathf.Max(1, vitalityUpgradeAmount);
        payoutUpgradeBaseCost = Mathf.Max(1, payoutUpgradeBaseCost);
        payoutUpgradeCostStep = Mathf.Max(0, payoutUpgradeCostStep);
        payoutUpgradeAmount = Mathf.Clamp(payoutUpgradeAmount, 0.01f, 0.05f);
        recoveryUpgradeBaseCost = Mathf.Max(1, recoveryUpgradeBaseCost);
        recoveryUpgradeCostStep = Mathf.Max(0, recoveryUpgradeCostStep);
        recoveryUpgradeAmount = Mathf.Clamp(recoveryUpgradeAmount, 0.02f, 0.25f);
        combatUpgradeBaseCost = Mathf.Max(1, combatUpgradeBaseCost);
        combatUpgradeCostStep = Mathf.Max(0, combatUpgradeCostStep);
        combatUpgradeAmount = Mathf.Max(1, combatUpgradeAmount);
        dangerContractGoldPerLevel = Mathf.Max(0, dangerContractGoldPerLevel);
        overnightLooseLootValueBonusRate = Mathf.Clamp01(overnightLooseLootValueBonusRate);
        carryOfferWeight = Mathf.Max(1, carryOfferWeight);
        vitalityOfferWeight = Mathf.Max(1, vitalityOfferWeight);
        payoutOfferWeight = Mathf.Max(1, payoutOfferWeight);
        recoveryOfferWeight = Mathf.Max(1, recoveryOfferWeight);
        combatOfferWeight = Mathf.Max(1, combatOfferWeight);
        dungeonFieldClinicHealAmount = Mathf.Max(1, dungeonFieldClinicHealAmount);
        dungeonSharpeningDamageAmount = Mathf.Max(1, dungeonSharpeningDamageAmount);
        savedCarryUpgradePurchases = Mathf.Max(0, savedCarryUpgradePurchases);
        savedVitalityUpgradePurchases = Mathf.Max(0, savedVitalityUpgradePurchases);
        savedPayoutUpgradePurchases = Mathf.Max(0, savedPayoutUpgradePurchases);
        savedRecoveryUpgradePurchases = Mathf.Max(0, savedRecoveryUpgradePurchases);
        savedCombatUpgradePurchases = Mathf.Max(0, savedCombatUpgradePurchases);
        savedGuildPayoutBonusRate = Mathf.Max(0f, savedGuildPayoutBonusRate);
        savedOvernightHealBonusPercent = Mathf.Max(0f, savedOvernightHealBonusPercent);
        savedPlayerDamageBonus = Mathf.Max(0, savedPlayerDamageBonus);
        savedTemporaryDungeonDamageBonus = Mathf.Max(0, savedTemporaryDungeonDamageBonus);
        savedGuildStationRollCounter = Mathf.Max(0, savedGuildStationRollCounter);
        savedCampVisitCounter = Mathf.Max(0, savedCampVisitCounter);
        savedDungeonVisitCounter = Mathf.Max(0, savedDungeonVisitCounter);

        if (savedCarryUpgradePurchases == 0 && savedBonusMaxWeight > 0f)
        {
            savedCarryUpgradePurchases = Mathf.Max(0, Mathf.RoundToInt(savedBonusMaxWeight / carryUpgradeAmount));
        }

        int vitalityBonus = Mathf.Max(0, savedPlayerBaseMaxHealth - playerStartingMaxHealth);

        if (savedVitalityUpgradePurchases == 0 && vitalityBonus > 0)
        {
            savedVitalityUpgradePurchases = Mathf.Max(0, Mathf.RoundToInt((float)vitalityBonus / vitalityUpgradeAmount));
        }

        if (savedPayoutUpgradePurchases == 0 && savedGuildPayoutBonusRate > 0f)
        {
            savedPayoutUpgradePurchases = Mathf.Max(0, Mathf.RoundToInt(savedGuildPayoutBonusRate / payoutUpgradeAmount));
        }

        if (savedRecoveryUpgradePurchases == 0 && savedOvernightHealBonusPercent > 0f)
        {
            savedRecoveryUpgradePurchases = Mathf.Max(0, Mathf.RoundToInt(savedOvernightHealBonusPercent / recoveryUpgradeAmount));
        }

        if (savedCombatUpgradePurchases == 0 && savedPlayerDamageBonus > 0)
        {
            savedCombatUpgradePurchases = Mathf.Max(0, Mathf.RoundToInt((float)savedPlayerDamageBonus / combatUpgradeAmount));
        }

        if (quotaTarget < 1)
        {
            quotaTarget = CalculateQuotaTarget(cycleNumber);
        }

        EnsureGuildStationStock();
        ApplyPlayerAttackBonus();
    }

    private int CalculateQuotaTarget(int targetCycleNumber)
    {
        float scaledQuota = startingQuotaTarget * Mathf.Pow(quotaGrowthMultiplier, targetCycleNumber - 1);
        return Mathf.Max(1, Mathf.RoundToInt(scaledQuota));
    }

    private bool CanLeaveGuild()
    {
        if (SceneManager.GetActiveScene().name != GuildSceneName)
        {
            return true;
        }

        if (cycleResolved)
        {
            return true;
        }

        return true;
    }

    private bool CanTravelToDungeon()
    {
        if (currentDay >= maxDays)
        {
            Notify("No available days remain for another dungeon trip. Head to the Guild to resolve the cycle.");
            return false;
        }

        return true;
    }

    private bool CanTravelToGuild()
    {
        if (SceneManager.GetActiveScene().name == DungeonSceneName)
        {
            Notify("You can't travel directly from the dungeon to the Guild. Return to camp first.");
            return false;
        }

        if (SceneManager.GetActiveScene().name == CampSceneName && currentDay <= 1)
        {
            Notify("You can't head to the Guild from camp on day 1. Start the cycle by traveling to a dungeon.");
            return false;
        }

        return true;
    }

    private void ResetExpeditionDanger()
    {
        expeditionDangerLevel = 0;
    }

    private void PrepareFreshCycleState()
    {
        cycleToken = System.Guid.NewGuid().ToString("N");
        currentDay = 1;
        currentQuotaValue = 0;
        cycleResolved = false;
        cycleSummary = "Cycle active.";
        ResetExpeditionDanger();
        savedPendingDangerContractBonus = 0;
        savedLastReturnedDangerLevel = 0;
        recentDeathPenaltySummary = string.Empty;
        recentCampReturnSummary = string.Empty;
        pendingCampReturnRecapNotice = false;
        savedPlayerBaseMaxHealth = Mathf.Max(1, savedPlayerBaseMaxHealth > 0 ? savedPlayerBaseMaxHealth : playerStartingMaxHealth);
        savedPlayerCurrentHealth = Mathf.Clamp(savedPlayerCurrentHealth, 0, savedPlayerBaseMaxHealth);
        savedTemporaryDungeonDamageBonus = 0;
        RerollGuildStationStock();
    }

    private void AdvanceDayFromDungeonReturn()
    {
        if (currentDay < maxDays)
        {
            currentDay++;
            Debug.Log($"Returned to camp. Day advanced to: {currentDay}/{maxDays}");
            return;
        }

        currentDay = maxDays;
        Debug.Log("Returned to camp on the final available day. No dungeon days remain; head to the Guild.");
    }

    private void SaveSceneState()
    {
        Inventory inventory = DungeonParty.Local<Inventory>();
        CaravanZone caravanZone = FindAnyObjectByType<CaravanZone>();
        Health playerHealth = FindPlayerHealth();

        if (inventory != null)
        {
            SaveInventory(inventory);
        }

        if (caravanZone != null)
        {
            SaveCaravanCargo(caravanZone);
        }

        if (playerHealth != null)
        {
            SavePlayerHealth(playerHealth);
        }
    }

    bool showArrival;
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        bool arriving=showArrival && scene.name==CampSceneName && mode==LoadSceneMode.Single;
        showArrival=false;
        if (GameOverOnLoad(scene)) return; // build queue item 2: a lost campaign stays lost across restarts
        ArmStakes();
        if (soloDeathPending && scene.name != DungeonSceneName && !DungeonParty.Guest) ApplyPendingSoloDeath();
        if (scene.name == CampSceneName)
        {
            savedCampVisitCounter++;
        }
        else if (scene.name == DungeonSceneName)
        {
            savedDungeonVisitCounter++;
        }

        Inventory[] inventories = FindObjectsByType<Inventory>(FindObjectsInactive.Exclude);

        foreach (Inventory inventory in inventories)
        {
            LoadInventory(inventory);
        }

        Health playerHealth = EnsurePlayerHealth();

        if (playerHealth != null)
        {
            HealthBarUI.Ensure(playerHealth);
        }

        StartCoroutine(RestoreSceneStateDeferred());

        ApplyPlayerAttackBonus();

        CombatFeedbackUI.Ensure();
        RunStatusUI.Ensure();
        CampGuildSummaryUI.Ensure();
        EnsureInteractionPromptUI();

        if (scene.name == GuildSceneName)
        {
            GuildUpgradeStationDirector.Ensure();
            SkillMerchantStation.Ensure();
            ArmourerStation.Ensure();
            PostNotice($"{GetGuildProcessSummary()} {GetGuildStationOfferBoardSummary()}");
        }
        else if (scene.name == CampSceneName && pendingCampReturnRecapNotice && !string.IsNullOrWhiteSpace(recentCampReturnSummary))
        {
            PostNotice(recentCampReturnSummary);
            if(arriving)GuildTravel.Show(false,currentDay);
            pendingCampReturnRecapNotice = false;
        }

        if (scene.name == DungeonSceneName)
        {
            CaravanDecisionButtonDirector.Ensure();
            WorldProcessStationDirector.Ensure();
            DungeonGenerationDirector.RegenerateDungeon();
            DungeonGenerationDirector.SnapPlayerToDungeonCaravanSpawn();
            ApplyEnemyToggleToActiveDungeon();
            // Only what applies today; the services themselves explain their effect at their stations.
            if (savedTemporaryDungeonDamageBonus > 0)
            {
                PostNotice($"Carried over from last night: {GetTemporaryRunBuffSummary()}.");
            }
        }
    }

    private IEnumerator RestoreSceneStateDeferred()
    {
        int settleAttempts = 4;

        for (int attempt = 0; attempt < settleAttempts; attempt++)
        {
            yield return null;
            RestoreRuntimeStateFromSave();

            Health playerHealth = FindPlayerHealth();

            if (playerHealth != null)
            {
                HealthBarUI.Ensure(playerHealth);
                ApplyPlayerAttackBonus();
                break;
            }
        }

        while (SceneManager.GetActiveScene().name == CampSceneName && pendingCampReturnHealthEnforcementFrames > 0)
        {
            yield return null;
            RestoreRuntimeStateFromSave();
            pendingCampReturnHealthEnforcementFrames--;

            Health playerHealth = FindPlayerHealth();

            if (playerHealth != null)
            {
                HealthBarUI.Ensure(playerHealth);
            }
        }

        if (SceneManager.GetActiveScene().name != CampSceneName)
        {
            pendingCampReturnHealthEnforcementFrames = 0;
            pendingCampReturnTargetHealth = -1;
        }
    }

    private void RestoreRuntimeStateFromSave()
    {
        Inventory[] inventories = FindObjectsByType<Inventory>(FindObjectsInactive.Exclude);

        foreach (Inventory inventory in inventories)
        {
            LoadInventory(inventory);
        }

        Health playerHealth = EnsurePlayerHealth();

        if (playerHealth != null && SceneManager.GetActiveScene().name == CampSceneName && pendingCampReturnTargetHealth >= 0)
        {
            int clampedTargetHealth = Mathf.Clamp(pendingCampReturnTargetHealth, 0, playerHealth.BaseMaxHealth);
            playerHealth.ConfigureState(playerHealth.BaseMaxHealth, clampedTargetHealth, false);
            SavePlayerHealth(playerHealth);
        }

        ApplyPlayerAttackBonus();
    }

    private void ApplyEnemyToggleToActiveDungeon()
    {
        foreach(var brain in FindObjectsByType<MonsterBrain>(FindObjectsInactive.Include))
            if(brain && brain.Life && !brain.Life.IsDead)brain.gameObject.SetActive(!enemiesTemporarilyDisabled);
        EnemyAI[] enemies = FindObjectsByType<EnemyAI>(FindObjectsInactive.Include);

        foreach (EnemyAI enemy in enemies)
        {
            if (enemy == null)
            {
                continue;
            }

            if(enemy.name!="Legacy hunt template")enemy.gameObject.SetActive(!enemiesTemporarilyDisabled);
        }
    }

    private void ApplyPlayerAttackBonus()
    {
        PlayerAttack playerAttack = DungeonParty.Local<PlayerAttack>();

        if (playerAttack != null)
        {
            playerAttack.ApplyRunDamageBonus(savedPlayerDamageBonus + savedTemporaryDungeonDamageBonus);
        }
    }

    private int HealPlayerFlat(int healAmount)
    {
        int clampedHealAmount = Mathf.Max(0, healAmount);
        Health playerHealth = FindPlayerHealth();

        if (playerHealth == null)
        {
            int baseMaxHealth = Mathf.Max(1, savedPlayerBaseMaxHealth > 0 ? savedPlayerBaseMaxHealth : playerStartingMaxHealth);
            int beforeSavedHealth = Mathf.Clamp(savedPlayerCurrentHealth, 0, baseMaxHealth);
            savedPlayerCurrentHealth = Mathf.Clamp(beforeSavedHealth + clampedHealAmount, 0, baseMaxHealth);
            return Mathf.Max(0, savedPlayerCurrentHealth - beforeSavedHealth);
        }

        int beforeHealth = playerHealth.CurrentHealth;
        int targetHealth = Mathf.Clamp(beforeHealth + clampedHealAmount, 0, playerHealth.maxHealth);
        playerHealth.ConfigureState(playerHealth.BaseMaxHealth, targetHealth, false);
        SavePlayerHealth(playerHealth);
        return Mathf.Max(0, targetHealth - beforeHealth);
    }

    private int RestoreHealthOnCampReturn()
    {
        // Phase X 24: the medical tent improves recovery at camp (never to a full reset).
        float effectiveCampHealPercent = CampWorks.CampRecovery(Mathf.Clamp01(campReturnHealPercent));

        if (effectiveCampHealPercent <= 0f)
        {
            return 0;
        }

        Health playerHealth = FindPlayerHealth();
        int healAmount = Mathf.Max(1, Mathf.RoundToInt(PermanentBaseHealth * effectiveCampHealPercent));

        if (playerHealth == null)
        {
            int beforeSavedHealth = Mathf.Clamp(savedPlayerCurrentHealth, 0, PermanentBaseHealth);

            if (beforeSavedHealth <= 0)
            {
                savedPlayerCurrentHealth = 0;
                return 0;
            }

            savedPlayerCurrentHealth = Mathf.Clamp(beforeSavedHealth + healAmount, 0, PermanentBaseHealth);
            return Mathf.Max(0, savedPlayerCurrentHealth - beforeSavedHealth);
        }

        if (playerHealth.IsDead || playerHealth.CurrentHealth <= 0)
        {
            SavePlayerHealth(playerHealth);
            return 0;
        }

        int beforeHealth = playerHealth.CurrentHealth;
        playerHealth.RestoreHealth(healAmount);
        SavePlayerHealth(playerHealth);
        return Mathf.Max(0, playerHealth.CurrentHealth - beforeHealth);
    }

    private void ResetPersistentStatBonuses()
    {
        savedBonusMaxWeight = 0f;
        savedCarryUpgradePurchases = 0;
        savedVitalityUpgradePurchases = 0;
        savedPayoutUpgradePurchases = 0;
        savedRecoveryUpgradePurchases = 0;
        savedCombatUpgradePurchases = 0;
        savedGuildPayoutBonusRate = 0f;
        savedOvernightHealBonusPercent = 0f;
        savedPlayerDamageBonus = 0;
        savedTemporaryDungeonDamageBonus = 0;
        savedPlayerBaseMaxHealth = Mathf.Max(1, playerStartingMaxHealth);
        savedPlayerCurrentHealth = savedPlayerBaseMaxHealth;
    }

    private int AwardGold(int amount)
    {
        int grantedAmount = Mathf.Max(0, amount);

        if (grantedAmount <= 0)
        {
            return 0;
        }

        Inventory inventory = DungeonParty.Local<Inventory>();

        if (inventory != null)
        {
            inventory.AddGold(grantedAmount);
            savedGold = inventory.gold;
            return grantedAmount;
        }

        savedGold += grantedAmount;
        return grantedAmount;
    }

    private bool IsPlayerInsideActiveCaravan()
    {
        CaravanZone caravanZone = FindAnyObjectByType<CaravanZone>();

        if (caravanZone == null)
        {
            return false;
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        return caravanZone.IsPlayerInside(player);
    }

    public bool IsPlayerInsideCaravan()
    {
        return IsPlayerInsideActiveCaravan();
    }

    private void SavePlayerHealth(Health playerHealth)
    {
        savedPlayerBaseMaxHealth = Mathf.Max(1, playerHealth.BaseMaxHealth);
        savedPlayerCurrentHealth = Mathf.Clamp(playerHealth.CurrentHealth, 0, playerHealth.maxHealth);
    }

    private Health EnsurePlayerHealth()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player == null)
        {
            return null;
        }

        Health playerHealth = player.GetComponent<Health>();

        if (playerHealth == null)
        {
            playerHealth = player.AddComponent<Health>();
        }

        int baseMaxHealth = Mathf.Max(1, savedPlayerBaseMaxHealth > 0 ? savedPlayerBaseMaxHealth : playerStartingMaxHealth);
        int currentHealthValue = Mathf.Clamp(savedPlayerCurrentHealth, 0, baseMaxHealth);
        playerHealth.ConfigureState(baseMaxHealth, currentHealthValue, false);
        return playerHealth;
    }

    private Health FindPlayerHealth()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player == null)
        {
            return null;
        }

        return player.GetComponent<Health>();
    }

    public string GetCurrentObjectiveText()
    {
        // One line in plain words: where the contract stands and what to do next.
        string activeSceneName = SceneManager.GetActiveScene().name;
        string contract = $"Contract {cycleNumber}";
        string day = currentDay >= maxDays ? $"Day {currentDay} of {maxDays}, the last" : $"Day {currentDay} of {maxDays}";
        string quota = $"Quota {currentQuotaValue} of {quotaTarget}";

        if (activeSceneName == DungeonSceneName)
        {
            CaravanZone caravanZone = FindAnyObjectByType<CaravanZone>();
            int caravanValue = caravanZone != null ? caravanZone.CurrentCargoValue : 0;
            string sharpened = savedTemporaryDungeonDamageBonus > 0 ? "   Blade sharpened" : string.Empty;
            return $"{contract}   {day}   Caravan holds {caravanValue} in value   {GetCaravanDecisionObjectiveSummary()}{sharpened}";
        }

        string riskPay = savedPendingDangerContractBonus > 0 ? "   Risk pay waiting at the guild" : string.Empty;

        if (activeSceneName == CampSceneName)
        {
            if (currentDay <= 1)
            {
                return $"{contract}   Bring back {quotaTarget} in value within {maxDays} days";
            }

            return $"{contract}   {day}   {quota}, {GetRemainingQuotaValue()} still needed{riskPay}";
        }

        if (activeSceneName == GuildSceneName)
        {
            SellZone sellZone = FindAnyObjectByType<SellZone>();
            int trayCount = sellZone != null ? sellZone.GetLootCount() : 0;
            int trayValue = sellZone != null ? sellZone.GetLootValue() : 0;
            string tray = trayCount > 0 ? $"   On the tray: {trayCount} item(s) worth {trayValue}, pays {GetGuildPayoutEstimate(trayValue)}g" : "   Tray empty";
            return $"{contract}   {quota}, {GetRemainingQuotaValue()} still needed{tray}{riskPay}";
        }

        return $"{contract}   {quota}";
    }

    public string GetOvernightPromptSummary()
    {
        int nextDay = Mathf.Min(maxDays, currentDay + 1);
        return $"Click  Stay Overnight  Day {nextDay}/{maxDays}\nRecover, then face a harsher dungeon tomorrow.";
    }

    public int GetCurrentCaravanHaulValue()
    {
        CaravanZone caravanZone = FindAnyObjectByType<CaravanZone>();
        return caravanZone != null ? caravanZone.CurrentCargoValue : 0;
    }

    public int GetCurrentDangerContractBonusPreview()
    {
        return GetDangerContractBonusForLevel(ExpeditionDangerLevel, GetCurrentCaravanHaulValue());
    }

    public int GetProjectedDangerContractBonusPreview()
    {
        return GetDangerContractBonusForLevel(ExpeditionDangerLevel + 1, GetCurrentCaravanHaulValue());
    }

    private int GetBaseQuotaSuccessGoldReward()
    {
        return Mathf.Max(0, quotaSuccessGoldBaseReward + Mathf.Max(0, cycleNumber - 1) * quotaSuccessGoldRewardStep);
    }

    private int GetDangerContractBonusForLevel(int dangerLevel, int caravanValue)
    {
        if (dangerLevel <= 0 || caravanValue <= 0)
        {
            return 0;
        }

        return Mathf.Max(0, dangerLevel * Mathf.Max(0, dangerContractGoldPerLevel));
    }

    private void BankDangerContractBonusFromCurrentExpedition()
    {
        int currentCaravanValue = GetCurrentCaravanHaulValue();
        savedLastReturnedDangerLevel = Mathf.Max(0, expeditionDangerLevel);
        savedPendingDangerContractBonus = GetDangerContractBonusForLevel(savedLastReturnedDangerLevel, currentCaravanValue);
    }

    private string GetBankedDangerRewardSentence()
    {
        if (savedPendingDangerContractBonus <= 0 || savedLastReturnedDangerLevel <= 0)
        {
            return string.Empty;
        }

        return " A danger bonus is waiting at the guild.";
    }

    private int AmplifyLooseDungeonLootValues(out int affectedLootCount)
    {
        affectedLootCount = 0;

        if (overnightLooseLootValueBonusRate <= 0f)
        {
            return 0;
        }

        LootItem[] lootItems = FindObjectsByType<LootItem>(FindObjectsInactive.Exclude);

        if (lootItems == null || lootItems.Length == 0)
        {
            return 0;
        }

        CaravanZone caravanZone = FindAnyObjectByType<CaravanZone>();
        int totalBonusValue = 0;

        foreach (LootItem loot in lootItems)
        {
            if (loot == null)
            {
                continue;
            }

            if (caravanZone != null && caravanZone.ContainsLoot(loot))
            {
                continue;
            }

            // Only what the dungeon laid out ripens overnight. Loot a player put down (beside the caravan, say) carried no risk.
            if (loot.Loose)
            {
                continue;
            }

            int bonusValue = Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(1, loot.value) * overnightLooseLootValueBonusRate));
            loot.IncreaseValue(bonusValue);
            totalBonusValue += bonusValue;
            affectedLootCount++;
        }

        return totalBonusValue;
    }

    private string BuildPersistentBonusLossSummary()
    {
        List<string> parts = new List<string>();

        if (savedBonusMaxWeight > 0f)
        {
            parts.Add($"+{savedBonusMaxWeight:0.#} carry");
        }

        int healthBonus = Mathf.Max(0, savedPlayerBaseMaxHealth - Mathf.Max(1, playerStartingMaxHealth));

        if (healthBonus > 0)
        {
            parts.Add($"+{healthBonus} max hp");
        }

        if (savedGuildPayoutBonusRate > 0f)
        {
            parts.Add($"+{Mathf.RoundToInt(savedGuildPayoutBonusRate * 100f)}% payout");
        }

        if (savedOvernightHealBonusPercent > 0f)
        {
            parts.Add($"+{Mathf.RoundToInt(savedOvernightHealBonusPercent * 100f)}% overnight heal");
        }

        if (savedPlayerDamageBonus > 0)
        {
            parts.Add($"+{savedPlayerDamageBonus} damage");
        }

        return string.Join(", ", parts);
    }

    private string GetCaravanDecisionNoticeSummary(CaravanDecisionAction decision)
    {
        if (decision == CaravanDecisionAction.ReturnToCamp)
        {
            return "Lock the haul now and head back.";
        }

        if (currentDay >= maxDays)
        {
            return "No days remain, so this cannot be confirmed.";
        }

        return "Push one more day. You recover, but the dungeon gets harsher.";
    }

    private string GetCaravanDecisionExecutionSummary(CaravanDecisionAction decision)
    {
        if (decision == CaravanDecisionAction.ReturnToCamp)
        {
            return "Head back with the haul and recover at camp.";
        }

        if (currentDay >= maxDays)
        {
            return "No days remain. Return to camp is the only valid choice.";
        }

        return "Rest at the caravan, then face a harsher next day.";
    }

    private string GetCaravanDecisionObjectiveSummary()
    {
        if (selectedCaravanDecision == CaravanDecisionAction.ReturnToCamp)
        {
            return "Tonight: back to camp";
        }

        if (currentDay >= maxDays)
        {
            return "Tonight: back to camp (last day)";
        }

        return "Tonight: rest at the caravan";
    }

    public void Notify(string message)
    {
        Debug.Log(message);
        NoticeRaised?.Invoke(message);
    }

    private void EnsureInteractionPromptUI()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player == null)
        {
            return;
        }

        PlayerAttack playerAttack = player.GetComponent<PlayerAttack>();

        if (playerAttack != null)
        {
            InteractionPromptUI.Ensure(playerAttack.playerCamera);
            FirstPersonViewModel.Ensure(playerAttack.playerCamera);
        }
    }

    private int RestoreHealthAtCaravan()
    {
        Health playerHealth = FindPlayerHealth();
        float effectiveOvernightHealPercent = GetEffectiveOvernightHealPercent();
        int targetHealth = Mathf.Max(1, Mathf.RoundToInt(PermanentBaseHealth * effectiveOvernightHealPercent));

        if (playerHealth == null)
        {
            int beforeSavedHealth = savedPlayerCurrentHealth;
            savedPlayerCurrentHealth = Mathf.Max(savedPlayerCurrentHealth, targetHealth);
            return Mathf.Max(0, savedPlayerCurrentHealth - beforeSavedHealth);
        }

        int beforeHealth = playerHealth.CurrentHealth;
        playerHealth.HealToAtLeastPercent(effectiveOvernightHealPercent);
        SavePlayerHealth(playerHealth);
        return Mathf.Max(0, playerHealth.CurrentHealth - beforeHealth);
    }
}

public abstract class InteractiveStationBase : MonoBehaviour
{
    [Header("Feedback Hooks")]
    [SerializeField] protected Renderer[] accentRenderers;
    [SerializeField] protected Transform feedbackAnchor;
    [SerializeField] protected GameObject successEffectPrefab;
    [SerializeField] protected GameObject failureEffectPrefab;
    [SerializeField] protected AudioClip successAudioClip;
    [SerializeField] protected AudioClip failureAudioClip;
    [SerializeField] protected Color readyTint = new Color(0.9f, 0.82f, 0.45f, 1f);
    [SerializeField] protected Color unavailableTint = new Color(0.3f, 0.28f, 0.28f, 1f);
    [SerializeField] protected Color flashTint = new Color(1f, 0.95f, 0.75f, 1f);
    [SerializeField] protected float idlePulseSpeed = 2.3f;
    [SerializeField] protected float idlePulseScale = 0.04f;
    [SerializeField] protected float flashDuration = 0.18f;

    private Vector3 feedbackAnchorBaseScale = Vector3.one;
    private Coroutine flashRoutine;

    protected virtual void Awake()
    {
        if (feedbackAnchor == null)
        {
            feedbackAnchor = transform;
        }

        if (accentRenderers == null || accentRenderers.Length == 0)
        {
            accentRenderers = GetComponentsInChildren<Renderer>();
        }

        feedbackAnchorBaseScale = feedbackAnchor != null ? feedbackAnchor.localScale : Vector3.one;
    }

    protected virtual void Update()
    {
        RefreshFeedbackVisuals();
    }

    public void ConfigureFeedbackTargets(Renderer[] renderers, Transform anchor)
    {
        accentRenderers = renderers;
        feedbackAnchor = anchor != null ? anchor : transform;
        feedbackAnchorBaseScale = feedbackAnchor != null ? feedbackAnchor.localScale : Vector3.one;
    }

    protected abstract bool IsStationAvailable();

    protected void PlayPositiveFeedback()
    {
        if (successAudioClip != null)
        {
            AudioCuePlayer.PlayClip(successAudioClip, transform.position, 0.22f);
        }
        else
        {
            AudioCuePlayer.PlayStationUse(transform.position);
        }

        SpawnFeedbackBurst(successEffectPrefab, flashTint);
        BeginFlash(flashTint);
    }

    protected void PlayNegativeFeedback()
    {
        if (failureAudioClip != null)
        {
            AudioCuePlayer.PlayClip(failureAudioClip, transform.position, 0.18f);
        }
        else
        {
            AudioCuePlayer.PlayStationLocked(transform.position);
        }

        SpawnFeedbackBurst(failureEffectPrefab, unavailableTint);
        BeginFlash(unavailableTint);
    }

    private void RefreshFeedbackVisuals()
    {
        bool available = IsStationAvailable();
        Color targetColor = available ? readyTint : unavailableTint;

        if (accentRenderers != null)
        {
            foreach (Renderer renderer in accentRenderers)
            {
                if (renderer == null)
                {
                    continue;
                }

                renderer.material.color = Color.Lerp(renderer.material.color, targetColor, Time.deltaTime * 8f);
            }
        }

        if (feedbackAnchor != null && flashRoutine == null)
        {
            float pulse = available ? 1f + Mathf.Sin(Time.time * idlePulseSpeed) * idlePulseScale : 1f;
            feedbackAnchor.localScale = feedbackAnchorBaseScale * pulse;
        }
    }

    private void BeginFlash(Color flashColor)
    {
        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
        }

        flashRoutine = StartCoroutine(FlashRoutine(flashColor));
    }

    private System.Collections.IEnumerator FlashRoutine(Color flashColor)
    {
        float elapsed = 0f;

        while (elapsed < flashDuration)
        {
            elapsed += Time.deltaTime;
            float normalized = 1f - Mathf.Clamp01(elapsed / flashDuration);

            if (feedbackAnchor != null)
            {
                feedbackAnchor.localScale = feedbackAnchorBaseScale * (1f + normalized * 0.12f);
            }

            if (accentRenderers != null)
            {
                foreach (Renderer renderer in accentRenderers)
                {
                    if (renderer == null)
                    {
                        continue;
                    }

                    renderer.material.color = Color.Lerp(renderer.material.color, flashColor, normalized);
                }
            }

            yield return null;
        }

        if (feedbackAnchor != null)
        {
            feedbackAnchor.localScale = feedbackAnchorBaseScale;
        }

        flashRoutine = null;
    }

    private void SpawnFeedbackBurst(GameObject effectPrefab, Color fallbackColor)
    {
        Vector3 position = feedbackAnchor != null ? feedbackAnchor.position : transform.position + Vector3.up * 1.1f;

        if (effectPrefab != null)
        {
            GameObject spawnedEffect = Instantiate(effectPrefab, position, Quaternion.identity);
            Destroy(spawnedEffect, 2f);
            return;
        }

        HuntCue.Burst(position,fallbackColor,9,Vector3.up*.42f);
    }
}

public class GuildUpgradeStation : InteractiveStationBase
{
    [SerializeField] private string stationId = "quartermaster";
    [SerializeField] private string stationName = "Guild Station";
    [SerializeField] private string stationDescription = "Browse this cycle's stock.";
    [SerializeField] private bool createFloatingLabel = true;

    private TextMesh floatingLabel;

    public string StationId => stationId;

    protected override void Awake()
    {
        base.Awake();
    }

    private void Start()
    {
        if (createFloatingLabel)
        {
            EnsureFloatingLabel();
        }
    }

    protected override void Update()
    {
        base.Update();

        if (floatingLabel == null)
        {
            return;
        }

        floatingLabel.text = GetFloatingLabelText();
    }

    public void Configure(string newStationId, string newStationName, string newStationDescription)
    {
        stationId = string.IsNullOrWhiteSpace(newStationId) ? "quartermaster" : newStationId;
        stationName = string.IsNullOrWhiteSpace(newStationName) ? "Guild Station" : newStationName;
        stationDescription = string.IsNullOrWhiteSpace(newStationDescription) ? "Browse this cycle's stock." : newStationDescription;
    }

    public void Press(Inventory inventory)
    {
        if (RunManager.Instance == null)
        {
            return;
        }

        if (RunManager.Instance.TryPurchaseGuildStation(stationId, inventory, out string message))
        {
            PlayPositiveFeedback();
        }
        else if (!string.IsNullOrWhiteSpace(message))
        {
            RunManager.Instance.PostNotice(message);
            PlayNegativeFeedback();
        }
    }

    public string GetPromptText()
    {
        if (RunManager.Instance == null)
        {
            return $"Click  {stationName}";
        }

        return RunManager.Instance.GetGuildStationPromptText(stationId, stationName, stationDescription);
    }

    protected override bool IsStationAvailable()
    {
        return RunManager.Instance != null && !RunManager.Instance.IsGuildStationSoldOut(stationId);
    }

    private string GetFloatingLabelText()
    {
        if (RunManager.Instance == null)
        {
            return stationName;
        }

        if (stationId==RunManager.Smith)
        {
            return $"{stationName}\nMends worn gear";
        }

        if (RunManager.Instance.IsGuildStationSoldOut(stationId))
        {
            return $"{stationName}\nSOLD OUT";
        }

        GuildUpgradeType offerType = RunManager.Instance.GetGuildStationOfferType(stationId);
        return $"{stationName}\n{RunManager.Instance.GetGuildUpgradeDisplayName(offerType)}  {RunManager.Instance.GetGuildUpgradeCost(offerType)}g";
    }

    private void EnsureFloatingLabel()
    {
        if (floatingLabel != null)
        {
            return;
        }

        GameObject labelObject = new GameObject("StationLabel");
        labelObject.transform.SetParent(transform, false);
        labelObject.transform.localPosition = new Vector3(0f, 1.7f, 0f);
        labelObject.transform.localRotation = Quaternion.Euler(20f, 180f, 0f);
        floatingLabel = labelObject.AddComponent<TextMesh>();
        floatingLabel.anchor = TextAnchor.MiddleCenter;
        floatingLabel.alignment = TextAlignment.Center;
        floatingLabel.fontSize = 42;
        floatingLabel.characterSize = 0.06f;
        floatingLabel.color = new Color(0.98f, 0.95f, 0.84f, 1f);
        floatingLabel.fontStyle = FontStyle.Bold;
        floatingLabel.text = GetFloatingLabelText();
    }
}

public class WorldProcessStation : InteractiveStationBase
{
    [SerializeField] private string stationId = "dungeon_field_clinic";
    [SerializeField] private string stationName = "Service Station";
    [SerializeField] private string stationDescription = "Use this service.";
    [SerializeField] private WorldProcessType processType = WorldProcessType.DungeonFieldClinic;
    [SerializeField] private bool createFloatingLabel = true;

    private TextMesh floatingLabel;

    public void Configure(string newStationId, string newStationName, string newStationDescription, WorldProcessType newProcessType)
    {
        stationId = string.IsNullOrWhiteSpace(newStationId) ? "process_station" : newStationId;
        stationName = string.IsNullOrWhiteSpace(newStationName) ? "Service Station" : newStationName;
        stationDescription = string.IsNullOrWhiteSpace(newStationDescription) ? "Use this service." : newStationDescription;
        processType = newProcessType;
    }

    private void Start()
    {
        if (createFloatingLabel)
        {
            EnsureFloatingLabel();
        }
    }

    protected override void Update()
    {
        base.Update();

        if (floatingLabel != null)
        {
            floatingLabel.text = GetFloatingLabelText();
        }
    }

    public void Press(Inventory inventory)
    {
        if (RunManager.Instance == null)
        {
            return;
        }

        if (RunManager.Instance.TryUseWorldProcess(stationId, processType, inventory, out string message))
        {
            PlayPositiveFeedback();
        }
        else if (!string.IsNullOrWhiteSpace(message))
        {
            RunManager.Instance.PostNotice(message);
            PlayNegativeFeedback();
        }
    }

    public string GetPromptText()
    {
        if (RunManager.Instance == null)
        {
            return $"Click  {stationName}";
        }

        return RunManager.Instance.GetWorldProcessPromptText(stationId, stationName, stationDescription, processType);
    }

    protected override bool IsStationAvailable()
    {
        return RunManager.Instance != null && RunManager.Instance.CanUseWorldProcess(stationId, processType, out _);
    }

    private string GetFloatingLabelText()
    {
        if (RunManager.Instance == null)
        {
            return stationName;
        }

        // The station's name is on its own sign just below (CreateProcessStation); above it floats only what it costs now.
        if (!RunManager.Instance.CanUseWorldProcess(stationId, processType, out _))
        {
            return "Used";
        }

        int cost = RunManager.Instance.GetWorldProcessCost(processType);
        return cost > 0 ? $"{cost}g" : "Free";
    }

    private void EnsureFloatingLabel()
    {
        if (floatingLabel != null)
        {
            return;
        }

        GameObject labelObject = new GameObject("StationLabel");
        labelObject.transform.SetParent(transform, false);
        labelObject.transform.localPosition = new Vector3(0f, 1.78f, -0.24f); // just above the service's own sign board
        labelObject.transform.localRotation = Quaternion.Euler(18f, 180f, 0f);
        floatingLabel = labelObject.AddComponent<TextMesh>();
        floatingLabel.anchor = TextAnchor.MiddleCenter;
        floatingLabel.alignment = TextAlignment.Center;
        floatingLabel.fontSize = 38;
        floatingLabel.characterSize = 0.055f;
        floatingLabel.color = new Color(0.95f, 0.94f, 0.88f, 1f);
        floatingLabel.fontStyle = FontStyle.Bold;
        floatingLabel.text = GetFloatingLabelText();
    }
}

public class GuildUpgradeStationDirector : MonoBehaviour
{
    private const string RootName = "GuildUpgradeStations";
    private const string GuildSceneName = "GuildScene";

    private static GuildUpgradeStationDirector instance;

    public static void Ensure()
    {
        if (SceneManager.GetActiveScene().name != GuildSceneName)
        {
            return;
        }

        if (FindAnyObjectByType<GuildUpgradeStation>() != null)
        {
            return;
        }

        if (instance == null)
        {
            instance = FindAnyObjectByType<GuildUpgradeStationDirector>();
        }

        if (instance != null)
        {
            return;
        }

        GameObject root = new GameObject(RootName, typeof(GuildUpgradeStationDirector));
        instance = root.GetComponent<GuildUpgradeStationDirector>();
        instance.BuildPlaceholderStations();
    }

    private void BuildPlaceholderStations()
    {
        SellZone sellZone = FindAnyObjectByType<SellZone>();
        Vector3 anchor = sellZone != null ? sellZone.transform.position : new Vector3(-0.5f, 0f, 4.5f);
        anchor.y = 0f;

        CreateStation(
            "quartermaster",
            "Quartermaster Desk",
            "Heavy duty guild stock. One purchase per cycle.",
            anchor + new Vector3(3.6f, 0f, 1.35f),
            new Color(0.42f, 0.3f, 0.2f, 1f));

        CreateStation(
            "surgeon",
            "Surgeon's Bench",
            "Recovery and bodywork. One purchase per cycle.",
            anchor + new Vector3(-3.6f, 0f, 1.35f),
            new Color(0.24f, 0.35f, 0.42f, 1f));

        CreateStation(
            "broker",
            "Broker Window",
            "Market leverage. One purchase per cycle.",
            anchor + new Vector3(3.6f, 0f, -1.35f),
            new Color(0.34f, 0.29f, 0.16f, 1f));

        CreateStation(
            "provisioner",
            "Provisioner's Shelf",
            "Caravan sustain. One purchase per cycle.",
            anchor + new Vector3(-3.6f, 0f, -1.35f),
            new Color(0.18f, 0.37f, 0.25f, 1f));

        CreateStation(
            RunManager.Smith,
            "Smith's Anvil",
            "Mends worn weapons and armour.",
            anchor + new Vector3(0f, 0f, -3.4f),
            new Color(0.3f, 0.3f, 0.33f, 1f));
    }

    private void CreateStation(string stationId, string stationName, string stationDescription, Vector3 position, Color accentColor)
    {
        GameObject root = new GameObject(stationName, typeof(BoxCollider), typeof(GuildUpgradeStation));
        root.transform.SetParent(transform, false);
        root.transform.position = position;

        BoxCollider collider = root.GetComponent<BoxCollider>();
        collider.size = new Vector3(1.45f, 1.5f, 1.1f);
        collider.center = new Vector3(0f, 0.75f, 0f);

        GuildUpgradeStation station = root.GetComponent<GuildUpgradeStation>();
        station.Configure(stationId, stationName, stationDescription);

        Transform counter = CreatePrimitive(root.transform, "Counter", PrimitiveType.Cube, new Vector3(0f, 0.45f, 0f), new Vector3(1.3f, 0.9f, 1f), accentColor);
        Transform top = CreatePrimitive(root.transform, "Top", PrimitiveType.Cube, new Vector3(0f, 0.98f, 0f), new Vector3(1.18f, 0.14f, 0.82f), new Color(0.77f, 0.73f, 0.67f, 1f));
        Transform sign = CreatePrimitive(root.transform, "Sign", PrimitiveType.Cube, new Vector3(0f, 1.52f, -0.28f), new Vector3(0.96f, 0.42f, 0.08f), new Color(0.14f, 0.14f, 0.16f, 1f));
        Transform trim = CreatePrimitive(root.transform, "Trim", PrimitiveType.Cylinder, new Vector3(0f, 1.18f, 0f), new Vector3(0.04f, 0.35f, 0.04f), accentColor);
        trim.localRotation = Quaternion.Euler(0f, 0f, 90f);

        if (top != null)
        {
            CreatePrimitive(top, "TokenA", PrimitiveType.Cylinder, new Vector3(-0.24f, 0.3f, 0f), new Vector3(0.11f, 0.05f, 0.11f), new Color(0.88f, 0.77f, 0.35f, 1f));
            CreatePrimitive(top, "TokenB", PrimitiveType.Cylinder, new Vector3(0.08f, 0.3f, 0.12f), new Vector3(0.11f, 0.05f, 0.11f), new Color(0.88f, 0.77f, 0.35f, 1f));
        }

        if (sign != null)
        {
            GameObject labelObject = new GameObject("Header");
            labelObject.transform.SetParent(sign, false);
            labelObject.transform.localPosition = new Vector3(0f, 0f, -0.55f);
            labelObject.transform.localRotation = Quaternion.identity;
            TextMesh label = labelObject.AddComponent<TextMesh>();
            label.text = stationName;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.fontSize = 40;
            label.characterSize = 0.055f;
            label.color = new Color(0.96f, 0.93f, 0.84f, 1f);
            label.fontStyle = FontStyle.Bold;
        }

        station.ConfigureFeedbackTargets(root.GetComponentsInChildren<Renderer>(), sign != null ? sign : root.transform);
    }

    private Transform CreatePrimitive(Transform parent, string objectName, PrimitiveType primitiveType, Vector3 localPosition, Vector3 localScale, Color color)
    {
        GameObject primitive = GameObject.CreatePrimitive(primitiveType);
        primitive.name = objectName;
        primitive.transform.SetParent(parent, false);
        primitive.transform.localPosition = localPosition;
        primitive.transform.localScale = localScale;

        Collider collider = primitive.GetComponent<Collider>();
        if (collider != null)
        {
            Destroy(collider);
        }

        Renderer renderer = primitive.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = CreateMaterial(color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        return primitive.transform;
    }

    private Material CreateMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material material = new Material(shader);
        material.color = color;
        return material;
    }
}

public class WorldProcessStationDirector : MonoBehaviour
{
    private const string RootName = "WorldProcessStations";
    private const string DungeonSceneName = "DungeonScene";

    private static WorldProcessStationDirector instance;

    public static void Ensure()
    {
        string sceneName = SceneManager.GetActiveScene().name;

        if (sceneName != DungeonSceneName)
        {
            return;
        }

        if (FindAnyObjectByType<WorldProcessStation>() != null)
        {
            return;
        }

        if (instance == null)
        {
            instance = FindAnyObjectByType<WorldProcessStationDirector>();
        }

        if (instance != null)
        {
            return;
        }

        GameObject root = new GameObject(RootName, typeof(WorldProcessStationDirector));
        instance = root.GetComponent<WorldProcessStationDirector>();
        instance.BuildStationsForScene(sceneName);
    }

    private void BuildStationsForScene(string sceneName)
    {
        if (sceneName == DungeonSceneName)
        {
            BuildDungeonStations();
        }
    }

    private void BuildDungeonStations()
    {
        CaravanZone caravanZone = FindAnyObjectByType<CaravanZone>();
        Vector3 anchor = caravanZone != null ? caravanZone.transform.position : new Vector3(0f, 0f, 2f);
        anchor.y = 0f;

        CreateProcessStation(
            "dungeon_field_clinic",
            "Field Clinic",
            "Emergency patching at the caravan. Once per day.",
            WorldProcessType.DungeonFieldClinic,
            anchor + new Vector3(CoreSet.Has("CaravanWagon") ? 3.2f : 2.3f, 0f, 1f),
            new Color(0.27f, 0.47f, 0.44f, 1f));

        CreateProcessStation(
            "dungeon_sharpening",
            "Sharpening Stone",
            "Bring your edge back. Once per expedition.",
            WorldProcessType.DungeonSharpeningStone,
            anchor + new Vector3(CoreSet.Has("CaravanWagon") ? -3.2f : -2.3f, 0f, 1f),
            new Color(0.42f, 0.39f, 0.22f, 1f));
    }

    private void CreateProcessStation(string stationId, string stationName, string stationDescription, WorldProcessType processType, Vector3 position, Color accentColor)
    {
        GameObject root = new GameObject(stationName, typeof(BoxCollider), typeof(WorldProcessStation));
        root.transform.SetParent(transform, false);
        root.transform.position = position;

        BoxCollider collider = root.GetComponent<BoxCollider>();
        collider.size = new Vector3(1.3f, 1.3f, 1.1f);
        collider.center = new Vector3(0f, 0.65f, 0f);

        WorldProcessStation station = root.GetComponent<WorldProcessStation>();
        station.Configure(stationId, stationName, stationDescription, processType);

        // RR-006: modelled props (ServiceProps) in place of the coloured boxes, when the kits are there.
        bool dressed = ServiceProps.Dress(root.transform, processType);
        Transform baseBlock = dressed ? null : CreatePrimitive(root.transform, "Base", PrimitiveType.Cube, new Vector3(0f, 0.35f, 0f), new Vector3(1.15f, 0.7f, 0.95f), accentColor);
        Transform top = dressed ? null : CreatePrimitive(root.transform, "Top", PrimitiveType.Cube, new Vector3(0f, 0.84f, 0f), new Vector3(1f, 0.14f, 0.72f), new Color(0.78f, 0.76f, 0.71f, 1f));
        Transform sign = CreatePrimitive(root.transform, "Sign", PrimitiveType.Cube, new Vector3(0f, 1.36f, -0.24f), new Vector3(0.9f, 0.34f, 0.08f), dressed ? new Color(0.3f, 0.21f, 0.13f, 1f) : new Color(0.15f, 0.16f, 0.18f, 1f));

        if (baseBlock != null)
        {
            CreatePrimitive(baseBlock, "Orb", PrimitiveType.Sphere, new Vector3(0f, 0.72f, 0f), new Vector3(0.22f, 0.22f, 0.22f), new Color(0.92f, 0.88f, 0.64f, 1f));
        }

        if (top != null)
        {
            CreatePrimitive(top, "ToolA", PrimitiveType.Cylinder, new Vector3(-0.2f, 0.18f, 0f), new Vector3(0.09f, 0.03f, 0.09f), new Color(0.88f, 0.79f, 0.42f, 1f));
            CreatePrimitive(top, "ToolB", PrimitiveType.Cylinder, new Vector3(0.18f, 0.18f, 0.08f), new Vector3(0.09f, 0.03f, 0.09f), new Color(0.88f, 0.79f, 0.42f, 1f));
        }

        if (sign != null)
        {
            GameObject labelObject = new GameObject("Header");
            labelObject.transform.SetParent(sign, false);
            labelObject.transform.localPosition = new Vector3(0f, 0f, -0.55f);
            TextMesh label = labelObject.AddComponent<TextMesh>();
            label.text = stationName;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.fontSize = 34;
            label.characterSize = 0.05f;
            label.color = new Color(0.96f, 0.93f, 0.84f, 1f);
            label.fontStyle = FontStyle.Bold;
        }

        station.ConfigureFeedbackTargets(root.GetComponentsInChildren<Renderer>(), sign != null ? sign : root.transform);
    }

    private Transform CreatePrimitive(Transform parent, string objectName, PrimitiveType primitiveType, Vector3 localPosition, Vector3 localScale, Color color)
    {
        GameObject primitive = GameObject.CreatePrimitive(primitiveType);
        primitive.name = objectName;
        primitive.transform.SetParent(parent, false);
        primitive.transform.localPosition = localPosition;
        primitive.transform.localScale = localScale;

        Collider collider = primitive.GetComponent<Collider>();
        if (collider != null)
        {
            Destroy(collider);
        }

        Renderer renderer = primitive.GetComponent<Renderer>();
        if (renderer != null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");

            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            renderer.sharedMaterial = new Material(shader);
            renderer.sharedMaterial.color = color;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        return primitive.transform;
    }
}
