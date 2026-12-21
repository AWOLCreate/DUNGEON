using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Save overhaul trial, milestone 3: spec tests F (campaign success, repeated) and G (campaign failure keeps the company,
// applies CampaignRules once, cannot be undone by quitting), plus the company history. Disposable company, own folder.
//   -executeMethod CampaignSaveCheck.Run   prints "CAMPAIGN-SAVE results N checks, M failures"
[InitializeOnLoad]
public static class CampaignSaveCheck
{
    const string Key="Dungeon.CampaignSaveCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static CampaignSaveCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("CAMPAIGN-SAVE FAIL "+what);}else Debug.Log("CAMPAIGN-SAVE ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);errors++;}
        SaveVault.Enabled=false;SaveVault.FolderOverride=null;
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"CAMPAIGN-SAVE results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    const BindingFlags Any=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static object F(string n)=>typeof(RunManager).GetField(n,Any).GetValue(RunManager.Instance);
    static void S(string n,object v)=>typeof(RunManager).GetField(n,Any).SetValue(RunManager.Instance,v);
    static void M(string n,params object[] a)=>typeof(RunManager).GetMethods(Any).First(m=>m.Name==n && m.GetParameters().Length==a.Length).Invoke(RunManager.Instance,a);
    static int Gold=>(int)F("savedGold");
    static List<LootItemData> Items=>(List<LootItemData>)F("savedItems");
    static List<LootItemData> Cargo=>(List<LootItemData>)F("savedCaravanCargo");
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<Inventory>(),90f))yield return null;
        foreach(var _ in TrialWait.Seconds(.7f))yield return null;
        string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Library","CampaignSaveCheck"));
        if(Directory.Exists(folder))Directory.Delete(folder,true);
        SaveVault.FolderOverride=folder;SaveVault.Enabled=true;CompanyStore.ForgetProfile();CompanyStore.ForgetRevisions();
        SaveVault.Suspend();CompanyRuntime.Owner="";
        Ok(SaveVault.CreateCompany("Trial Company",null,out var made),"a disposable company "+made);
        string id=SaveVault.ActiveId;
        var rm=RunManager.Instance;rm.LoadInventory(DungeonParty.Local<Inventory>());
        // ---- Test F: three campaigns won in a row. ----
        int startQuota=rm.quotaTarget;
        for(int c=1;c<=3;c++)
        {
            rm=RunManager.Instance;
            int quota=rm.quotaTarget,gold=Gold,points=CharacterSkills.UnspentPoints;
            S("currentQuotaValue",quota+5);rm.currentDay=3;
            M("RecordCycleResolution");
            int paid=Gold-gold,granted=CharacterSkills.UnspentPoints-points;
            M("RecordCycleResolution");M("RecordCycleResolution");
            Ok(Gold-gold==paid && CharacterSkills.UnspentPoints-points==granted && paid>0,$"campaign {c}: the reward ({paid} gold, {granted} attribute point(s)) is paid once though the verdict is asked three times");
            SaveVault.Gather();SaveVault.Save("won "+c);
            // The game closes between the verdict and the camp: the next arrival carries the campaign on, once.
            SaveVault.Suspend();CompanyStore.ForgetRevisions();SaveVault.Activate(id);RunManager.Instance.LoadInventory(DungeonParty.Local<Inventory>());
            rm=RunManager.Instance;
            Ok(rm.CycleResolved && Gold-gold==paid,"after a relaunch the verdict stands and nothing is paid again");
            M("SettleResolvedCycle");M("SettleResolvedCycle");
            int expect=Mathf.Max(1,Mathf.RoundToInt(rm.startingQuotaTarget*Mathf.Pow(rm.quotaGrowthMultiplier,c)));
            Ok(rm.cycleNumber==c+1 && rm.currentDay==1 && rm.quotaTarget==expect && rm.CurrentQuotaValue==0 && !rm.CycleResolved,$"campaign {c+1} begins on day 1 of {rm.maxDays} with quota {rm.quotaTarget} (formula {expect})");
            Ok(SaveVault.History.campaignsCompleted==c && SaveVault.History.campaigns.Count==c,$"history: {SaveVault.History.campaignsCompleted} campaign(s) completed");
            SaveVault.Save("campaign "+(c+1));
        }
        Ok(SaveVault.Meta.highestCampaign==4 && SaveVault.History.bestConsecutiveCampaigns==3,"highest campaign 4, three in a row");
        // A company from before the quota was raised: its campaign under way keeps its quota, the next one follows the new rule.
        rm=RunManager.Instance;int under=rm.quotaTarget=137;rm.startingQuotaTarget=100;rm.quotaGrowthMultiplier=1.5f;SaveVault.Save("old rule");
        SaveVault.Suspend();CompanyStore.ForgetRevisions();SaveVault.Activate(id);RunManager.Instance.LoadInventory(DungeonParty.Local<Inventory>());rm=RunManager.Instance;
        Ok(rm.quotaTarget==under && rm.startingQuotaTarget==RunManager.FirstQuota && Mathf.Approximately(rm.quotaGrowthMultiplier,RunManager.QuotaGrowth),$"an older company keeps the quota it was given ({rm.quotaTarget}) and follows the new rule afterwards (from {rm.startingQuotaTarget}, x{rm.quotaGrowthMultiplier})");

        // ---- Test G: the deadline passes with the quota unmet at campaign 4. ----
        rm=RunManager.Instance;
        PlayerPrefs.SetInt(GuildStanding.StorageKey+".Reputation",250);
        PlayerPrefs.SetInt(CampWorks.StorageKey+".Level."+CampWorks.Facilities[0].id,1);
        CharacterSkills.Rename("Maren",out _);
        S("savedGold",640);if(DungeonParty.Local<Inventory>())DungeonParty.Local<Inventory>().gold=640;S("savedCarryUpgradePurchases",2);S("savedTemporaryDungeonDamageBonus",3);
        Items.Clear();Items.Add(new LootItemData("Old Sword",20,1f){equipped=true});Items.Add(new LootItemData("Silver Cup",55,1f){quantity=2});
        Cargo.Clear();Cargo.Add(new LootItemData("Hide",12,1f));
        PlayerPrefs.SetString(CharacterSkills.StorageKey+".Armory","{\"claimed\":true}");
        S("currentQuotaValue",1);rm.currentDay=3;
        M("RecordCycleResolution");
        S("gameOver",true);S("gameOverSummary","trial");
        SaveVault.Save("game over"); // not Gather: the trial set the file's pack directly
        // Quitting at the Game Over screen does not undo it.
        SaveVault.Suspend();CompanyStore.ForgetRevisions();SaveVault.Activate(id);RunManager.Instance.LoadInventory(DungeonParty.Local<Inventory>());
        rm=RunManager.Instance;
        Ok(rm.IsGameOver && rm.cycleNumber==4 && Gold==640,"after quitting on the Game Over screen the failure stands");
        bool first=rm.BeginNewAttempt();
        foreach(var _ in TrialWait.RealUntil(()=>SceneManager.GetActiveScene().name=="CampScene" && DungeonParty.Local<Inventory>() && !LoadingVeil.Busy,60f))yield return null;
        foreach(var _ in TrialWait.Seconds(.5f))yield return null;
        rm=RunManager.Instance;
        Ok(first && CompanyStore.Exists(id) && SaveVault.ActiveId==id,"the failed company is kept: no new save file is made");
        Ok(rm.cycleNumber==1 && rm.currentDay==1 && rm.quotaTarget==startQuota && rm.CurrentQuotaValue==0 && !rm.IsGameOver,$"campaign 1, day 1, starting quota {rm.quotaTarget}");
        Ok(Gold==0 || DungeonParty.Local<Inventory>().gold==0,"gold is lost");
        Ok((int)F("savedCarryUpgradePurchases")==0 && (int)F("savedTemporaryDungeonDamageBonus")==0,"purchased stat bonuses and temporary effects are lost");
        Ok(!Items.Any(i=>i.itemName=="Silver Cup" || i.itemName=="Old Sword") && Cargo.Count==0,"pack loot, worn gear and caravan cargo are lost");
        Ok(!PlayerPrefs.HasKey(CharacterSkills.StorageKey+".Armory"),"the starting armory offers a kit again");
        Ok(PlayerPrefs.GetInt(GuildStanding.StorageKey+".Reputation")==250 && PlayerPrefs.GetInt(CampWorks.StorageKey+".Level."+CampWorks.Facilities[0].id)==1 && CharacterSkills.Name=="Maren","guild standing, camp facilities and the adventurer are kept (open categories: established behaviour)");
        var h=SaveVault.History;
        Ok(h.campaignsFailed==1 && h.attempt==2 && h.campaignsCompleted==3 && SaveVault.Meta.highestCampaign==4,$"history: 3 won, 1 failed, attempt {h.attempt}, highest campaign {SaveVault.Meta.highestCampaign}");
        Ok(rm.RecentCampReturnSummary.Contains("Lost:") && rm.RecentCampReturnSummary.Contains("Kept:"),"the camp says what was lost and kept: "+rm.RecentCampReturnSummary);
        // Pressing again, or relaunching, applies nothing twice.
        S("savedGold",33);
        Ok(!rm.BeginNewAttempt() && Gold==33,"a second press applies nothing");
        foreach(var _ in TrialWait.RealUntil(()=>!LoadingVeil.Busy && DungeonParty.Local<Inventory>(),60f))yield return null;
        SaveVault.Suspend();CompanyStore.ForgetRevisions();SaveVault.Activate(id);RunManager.Instance.LoadInventory(DungeonParty.Local<Inventory>());
        Ok(SaveVault.History.campaignsFailed==1 && SaveVault.History.attempt==2 && RunManager.Instance.cycleNumber==1,"nor does a relaunch");
        SaveVault.Suspend();
    }
}
