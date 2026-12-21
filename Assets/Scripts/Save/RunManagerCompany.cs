using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Save overhaul, RunManager's share (spec sections 14-16). A partial of RunManager, so the campaign fields are reached
// without widening them; RunManager.cs itself only gains one call at the end of RecordCycleResolution.
//
// Campaign success: RecordCycleResolution pays once per cycleToken, as before (gold, attribute points through
// CharacterSkills.AwardCampaign, reputation through GuildStanding.CampaignWon). Here the result enters the company's
// history once per token, and a resolved campaign that a crash left unfinished is finished on the next arrival at camp.
// Campaign failure: the Game Over screen no longer starts a new save. BeginNewAttempt applies CampaignRules to the same
// company as one transaction ("fail:<cycleToken>"), so quitting, crashing or pressing twice can neither skip nor repeat
// it, and the company continues its history with campaign 1, day 1.
public partial class RunManager
{
    // ---- Campaign result into history (once per campaign) ---------------------------------------------------------------
    void OnCycleResolved()
    {
        if(string.IsNullOrEmpty(cycleToken))cycleToken=Guid.NewGuid().ToString("N");
        string id="campaign-result:"+cycleToken;
        if(SaveVault.Committed(id) || DungeonParty.Guest)return;
        var h=SaveVault.History;
        h.Campaign(new CompanyHistory.CampaignEntry{attempt=h.attempt,campaign=cycleNumber,quota=quotaTarget,turnedIn=currentQuotaValue,day=currentDay,won=lastCycleSucceeded,endedAt=DateTime.UtcNow.ToString("o")});
        if(lastCycleSucceeded)CompanyStore.Account.campaignsCompleted++;else CompanyStore.Account.campaignsFailed++;
        // Written with the next save (the game-over save follows at once; a success saves on the way to camp). A crash
        // before that leaves the campaign unresolved in the file, so it is resolved, and recorded, exactly once later.
        SaveVault.Remember(id);
    }

    // ---- Overnight (spec 12): the committed night is written before its transition plays, under its own id. --------------
    // The dungeon has already grown, the day is spent and the rest applied when this runs; a crash before it leaves the
    // night undone (the dungeon is rebuilt at the earlier day), a crash after it resumes the next morning. Either way it
    // happens once: the transition shown afterwards is only presentation.
    void CommitNight()
    {
        if(DungeonParty.Guest)return;
        string expedition=KistaWorld.Live && KistaWorld.Live.plan!=null?KistaWorld.Live.plan.expedition:"";
        if(!SaveVault.Commit($"night:{expedition}:{currentDay}",null,"overnight"))SaveVault.Soon("overnight");
    }

    // ---- Abandon Expedition (pause menu, solo, confirmed): ends as a fall in the dungeon, by the same DeathRules and the
    // same once-only path (soloDeathPending is written before the scene changes, so quitting now cannot dodge it).
    bool abandoning;           // read by the camp return for its wording only
    int abandonedScene=-1;     // the dungeon already given up, until it is unloaded
    public bool AbandonExpedition()
    {
        // Once: while the camp is already loading (pressed again, or after a death), there is nothing left to abandon.
        if(!Solo || soloDeathPending || LoadingVeil.Busy || SceneManager.GetActiveScene().handle==abandonedScene || SceneManager.GetActiveScene().name!=DungeonSceneName)return false;
        abandonedScene=SceneManager.GetActiveScene().handle;
        SaveVault.History.abandoned++;
        BeginSoloDeath();
        abandoning=true;
        try{ConfirmSoloDeath();}finally{abandoning=false;}
        return true;
    }

    // ---- Campaign failure: a new attempt for the same company -----------------------------------------------------------
    public string LastFailureSummary {get;private set;}="";
    public bool BeginNewAttempt()
    {
        if(DungeonParty.Guest)return false;
        // Only from a failed campaign (the Game Over screen). A new attempt changes the cycle token, so the state, not the
        // id alone, is what keeps a second press from applying it again.
        if(!gameOver){LoadingVeil.Load(CampSceneName);return false;}
        if(string.IsNullOrEmpty(cycleToken))cycleToken=Guid.NewGuid().ToString("N");
        string id="fail:"+cycleToken;
        bool applied=SaveVault.Commit(id,ApplyCampaignFailure,"campaign failed: a new attempt");
        // Applied now or before (a second press, a relaunch): either way the company is at camp, campaign 1.
        LoadingVeil.Load(CampSceneName);
        return applied;
    }
    void ApplyCampaignFailure()
    {
        int failedCampaign=cycleNumber;
        gameOver=false;gameOverSummary="";
        // The campaign itself, by the established reset (campaign 1, its starting quota, fresh day and station stock).
        cycleResolved=true;
        ResetCycleAfterFailure(true);
        if(CampaignRules.gold==OnFailure.Reset)savedGold=0;
        if(CampaignRules.statBonuses==OnFailure.Reset)ResetPersistentStatBonuses();
        if(savedItems!=null)
        {
            if(CampaignRules.carriedLoot==OnFailure.Reset)savedItems.RemoveAll(i=>i!=null && !i.equipped);
            if(CampaignRules.equipment==OnFailure.Reset){savedItems.RemoveAll(i=>i!=null && i.equipped);StartingArmory.Forget();}
        }
        if(CampaignRules.caravanCargo==OnFailure.Reset)savedCaravanCargo?.Clear();
        if(CampaignRules.temporaryEffects==OnFailure.Reset)
        {
            savedTemporaryDungeonDamageBonus=0;expeditionDangerLevel=0;highStakesLive=highStakesChosen=false;DeathRules.Reset();
            soloDeathPending=false;fellThisExpedition=false;
        }
        // The expedition in progress, if any, ends.
        ExpeditionSave.Clear();CreatureSave.Clear();AmbushLedger.Clear(true);PlayerPrefs.DeleteKey(TrapSave.StorageKey);
        if(CampaignRules.campFacilities==OnFailure.Reset)foreach(var f in CampWorks.Facilities)PlayerPrefs.DeleteKey(CampWorks.StorageKey+".Level."+f.id);
        if(CampaignRules.warehouse==OnFailure.Reset)PlayerPrefs.DeleteKey(CampWorks.StorageKey+".Stored");
        CampWorks.Reload();
        if(CampaignRules.caravanFittings==OnFailure.Reset)CaravanWorks.ResetCaravan();
        if(CampaignRules.guildStanding==OnFailure.Reset)GuildStanding.ResetStanding();
        if(CampaignRules.contracts==OnFailure.Reset)GuildContracts.Forget();
        pendingCampReturnTargetHealth=savedPlayerBaseMaxHealth;pendingCampReturnHealthEnforcementFrames=45;
        savedPlayerCurrentHealth=savedPlayerBaseMaxHealth;
        var h=SaveVault.History;
        LastFailureSummary=recentCampReturnSummary=
            $"Campaign {failedCampaign} failed. The company begins attempt {h.attempt}: Campaign 1, Day 1. Lost: {CampaignRules.Describe(true)}. Kept: {CampaignRules.Describe(false)}. Highest campaign: {Mathf.Max(h.highestCampaign,failedCampaign)}.";
        pendingCampReturnRecapNotice=true;
        // The live pack follows the file, or leaving this scene would write the old gold and gear back (Inventory.OnDisable).
        var bag=DungeonParty.Local<Inventory>();
        if(bag && bag.persistRun)bag.LoadSnapshot(savedItems??new List<LootItemData>(),savedGold,savedBonusMaxWeight);
        PlayerPrefs.Save();
    }

    // A campaign resolved in the file but not carried on (the game closed between the guild's verdict and the camp):
    // finished on arrival at camp, once. A failure without its game over is taken to the Game Over screen.
    void SettleResolvedCycle()
    {
        if(DungeonParty.Guest || gameOver || !cycleResolved)return;
        if(lastCycleSucceeded){StartNextCycleInternal(true);SaveVault.Soon("campaign carried on");return;}
        gameOver=true;
        gameOverSummary=$"The guild was owed {quotaTarget} and received {currentQuotaValue}. Campaign {cycleNumber}, day {currentDay}.";
        SaveVault.Gather();SaveVault.Save("game over");
        GameOver.Screen(gameOverSummary);
    }

    // ---- Lifetime statistics (spec 16): authoritative events only ------------------------------------------------------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CompanyBoot()
    {
        Health.Lost-=OnLost;Health.Lost+=OnLost;
        ExecutionLedger.Committed-=OnExecution;ExecutionLedger.Committed+=OnExecution;
        TrapLedger.Changed-=OnTrap;TrapLedger.Changed+=OnTrap;
        SceneManager.sceneLoaded-=OnCompanyScene;SceneManager.sceneLoaded+=OnCompanyScene;
        var go=new GameObject("Company record");go.hideFlags=HideFlags.HideInHierarchy;DontDestroyOnLoad(go);go.AddComponent<CompanyRecord>();
    }
    static string lastScene="";
    static void OnCompanyScene(Scene s,LoadSceneMode m)
    {
        if(m!=LoadSceneMode.Single)return;
        var rm=Instance;var h=SaveVault.History;
        if(rm && !DungeonParty.Guest && SaveVault.ActiveId!="")
        {
            if(s.name==DungeonSceneName && lastScene==CampSceneName && !ExpeditionSave.Resuming){h.expeditions++;CompanyStore.Account.expeditions++;expeditionStart=Time.realtimeSinceStartup;}
            if(s.name==CampSceneName && lastScene==DungeonSceneName)
            {
                if(rm.recentDeathPenaltySummary=="" && !rm.recentCampReturnSummary.StartsWith("You died"))
                {
                    h.extractions++;
                    int value=0,best=0;string bestName="";
                    foreach(var it in rm.savedCaravanCargo.Concat(rm.savedItems.Where(i=>i!=null && !i.equipped)))
                    {
                        if(it==null)continue;int v=it.value*Mathf.Max(1,it.quantity);value+=v;
                        if(it.value>best){best=it.value;bestName=it.itemName;}
                    }
                    h.lootExtracted+=value;h.bestExpeditionValue=Mathf.Max(h.bestExpeditionValue,value);
                    if(best>h.mostValuableItemValue){h.mostValuableItemValue=best;h.mostValuableItem=bestName;}
                }
                if(expeditionStart>0)h.longestExpeditionSeconds=Math.Max(h.longestExpeditionSeconds,Time.realtimeSinceStartup-expeditionStart);
                expeditionStart=0;
            }
            if(s.name==CampSceneName)rm.SettleResolvedCycle();
        }
        lastScene=s.name;
    }
    static float expeditionStart;
    static bool Mine(Transform t){var me=DungeonParty.Local<Health>();return me && t && t.root==me.transform.root;}
    static void OnLost(Health who,int amount,Transform dealer)
    {
        if(!who || SaveVault.ActiveId=="" || DungeonParty.Guest)return;
        var h=SaveVault.History;var me=DungeonParty.Local<Health>();
        if(me && who==me){h.damageTaken+=amount;if(who.CurrentHealth<=0){h.deaths++;CompanyStore.Account.deaths++;}return;}
        if(!Mine(dealer))return;
        h.damageDealt+=amount;
        if(who.CurrentHealth<=0)h.Kill(who.name.Replace("(Clone)","").Trim());
    }
    static void OnExecution(CombatController c,IExecutable t,ExecutionVariant v){if(c && Mine(c.transform) && SaveVault.ActiveId!="")SaveVault.History.executions++;}
    static void OnTrap(TrapMechanism trap,TrapState from,TrapState to,string why){if(to==TrapState.Disabled && SaveVault.ActiveId!="")SaveVault.History.trapsDisarmed++;}

    // Slow facts read once a second: days and overnights, depth, bosses felled, gold in and out, loot sold.
    sealed class CompanyRecord:MonoBehaviour
    {
        string company="";int day,gold,quota,campaign;float next;
        void Update()
        {
            if(Time.unscaledTime<next)return;next=Time.unscaledTime+1;
            var rm=Instance;
            if(!rm || SaveVault.ActiveId=="" || DungeonParty.Guest){company="";return;}
            var h=SaveVault.History;
            var bag=DungeonParty.Local<Inventory>();
            int g=bag && bag.persistRun?bag.gold:rm.savedGold;
            if(company!=SaveVault.ActiveId || rm.cycleNumber!=campaign){company=SaveVault.ActiveId;day=rm.currentDay;gold=g;quota=rm.currentQuotaValue;campaign=rm.cycleNumber;return;}
            string scene=SceneManager.GetActiveScene().name;
            if(rm.currentDay>day){h.daysSurvived+=rm.currentDay-day;if(scene==DungeonSceneName)h.overnights+=rm.currentDay-day;}
            day=rm.currentDay;
            if(g>gold)h.goldEarned+=g-gold;else if(g<gold && scene!=TitleScreen.SceneName)h.goldSpent+=gold-g;
            gold=g;
            if(rm.currentQuotaValue>quota)h.lootSold+=rm.currentQuotaValue-quota;
            quota=rm.currentQuotaValue;
            if(KistaWorld.Live && KistaWorld.Live.plan!=null)h.deepestDay=Mathf.Max(h.deepestDay,KistaWorld.Live.plan.day);
            int bosses=BossVariants.Records.AllRecords.Sum(r=>r.defeats);
            h.bossesDefeated=Mathf.Max(h.bossesDefeated,bosses);
            h.highestCampaign=Mathf.Max(h.highestCampaign,rm.cycleNumber);
        }
    }
}
