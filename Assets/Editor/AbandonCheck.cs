using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Abandon Expedition (pause menu, solo, in the dungeon) in play: refused at camp; the first press only asks and says what
// it costs, the second does it; it costs exactly what a fall in the dungeon costs (DeathRules: the bought bonuses, the
// day, and the pack on a high-stakes expedition), once; it is written before the scene changes, so closing the game in
// the middle does not dodge it; and the abandoned expedition is over. Saves go to a scratch folder.
//   -executeMethod AbandonCheck.Run   prints "ABANDON results N checks, M failures"
[InitializeOnLoad]
public static class AbandonCheck
{
    const string Key="Dungeon.AbandonCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static string folder;static bool wasEnabled;
    static AbandonCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("ABANDON FAIL "+what);}else Debug.Log("ABANDON ok "+what);}
    const BindingFlags Any=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static T Get<T>(object o,string f)=>(T)o.GetType().GetField(f,Any).GetValue(o);
    static void Set(object o,string f,object v)=>o.GetType().GetField(f,Any).SetValue(o,v);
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
        if(job==null)
        {
            folder=Path.Combine(Path.GetTempPath(),"DungeonAbandonCheck");if(Directory.Exists(folder))Directory.Delete(folder,true);Directory.CreateDirectory(folder);
            SaveVault.FolderOverride=folder;wasEnabled=SaveVault.Enabled;SaveVault.Enabled=true;
        }
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        Time.timeScale=1;SaveVault.FolderOverride=null;SaveVault.Enabled=wasEnabled;DeathRules.Reset();
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"ABANDON results {count} checks, {errors} failures");
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static Inventory Bag=>DungeonParty.Local<Inventory>();
    static bool In(string scene)=>SceneManager.GetActiveScene().name==scene && DungeonParty.Local<Health>() && !LoadingVeil.Busy;
    static string Saved()=>File.Exists(SaveVault.MainPath)?File.ReadAllText(SaveVault.MainPath).Replace("\\",""):"";
    static int Carried(IEnumerable<LootItemData> l)=>l.Count(i=>i!=null && !i.equipped);
    static int Worn(IEnumerable<LootItemData> l)=>l.Count(i=>i!=null && i.equipped);
    static IEnumerable<object> Go(RunManager rm,bool stakes)
    {
        rm.currentDay=1;rm.HighStakesChosen=stakes;
        rm.GoToDungeon();
        foreach(var _ in TrialWait.RealUntil(()=>In("DungeonScene"),120f))yield return null;
        foreach(var _ in Wait(2))yield return null;
    }
    static IEnumerable<object> Home()
    {
        foreach(var _ in TrialWait.RealUntil(()=>In("CampScene"),90f))yield return null;
        foreach(var _ in Wait(2))yield return null;
    }
    static IEnumerator<object> Play()
    {
        // The older death rule, which this trial was written for; DeathCheck abandons an expedition by the rule in force.
        DeathRules.everything=false;DeathRules.Reset();
        foreach(var _ in Home())yield return null;
        var rm=RunManager.Instance;var menu=SettingsMenu.Live;
        Ok(rm && RunManager.Solo && Bag && menu,"a solo player at camp, with the pause menu");
        int abandoned=SaveVault.History.abandoned,day=rm.currentDay;
        Ok(!SettingsMenu.CanAbandon && !menu.PressAbandon() && !menu.PressAbandon() && !rm.AbandonExpedition() && !rm.SoloDeathPending
            && SaveVault.History.abandoned==abandoned && rm.currentDay==day && SceneManager.GetActiveScene().name=="CampScene","at camp there is nothing to abandon: refused, and nothing changes");

        // ---- An ordinary expedition: asked, confirmed, and paid for as a fall. ----
        Bag.items.Add(new LootItemData("Abandon gem",40,.1f));
        foreach(var _ in Go(rm,false))yield return null;
        menu=SettingsMenu.Live;
        Set(rm,"savedPlayerDamageBonus",5);
        string bonuses=rm.DeathLossPreview();
        int carried=Carried(Bag.items),worn=Worn(Bag.items),gold=Bag.gold;
        Ok(SettingsMenu.CanAbandon && bonuses!="" && carried>0,$"in the dungeon with {carried} carried, {worn} worn, {gold} gold and bonuses to lose ({bonuses})");
        menu.Show(true);
        bool first=menu.PressAbandon();
        string warning=menu.AbandonWarning;
        foreach(var _ in Wait(.5f))yield return null;
        Ok(!first && menu.Open && !rm.SoloDeathPending && SceneManager.GetActiveScene().name=="DungeonScene" && SaveVault.History.abandoned==abandoned,"the first press only asks");
        Ok(warning.Contains("day is spent") && warning.Contains(bonuses) && !warning.Contains("pack") && warning.Contains("again to confirm"),"and says what it costs: "+warning);
        menu.Show(false);menu.Show(true);
        Ok(menu.AbandonWarning=="" && !menu.PressAbandon() && !rm.SoloDeathPending,"closing the menu takes the question back: the next press asks again");
        bool second=menu.PressAbandon();
        string file=Saved();
        Ok(second && !menu.Open && Time.timeScale>0,"the second press abandons, and the game is no longer paused");
        Ok(file.Contains("\"soloDeathPending\":true") || !file.Contains("\"savedPlayerDamageBonus\":5"),$"the fall is in the save before the scene has changed (still in {SceneManager.GetActiveScene().name}; {SaveVault.LastResult})");
        Ok(!rm.AbandonExpedition(),"pressed again while leaving, nothing more happens");
        foreach(var _ in Home())yield return null;
        var life=DungeonParty.Local<Health>();var items=Get<List<LootItemData>>(rm,"savedItems");
        Ok(SceneManager.GetActiveScene().name=="CampScene" && !DeathScreen.Showing && life && !life.IsDead && life.CurrentHealth>=life.maxHealth-1,$"awake at camp at full health ({(life?life.CurrentHealth:0)})");
        Ok(rm.currentDay==2,$"one day is spent (day {rm.currentDay})");
        Ok(rm.DeathLossPreview()=="" && Get<int>(rm,"savedPlayerDamageBonus")==0,"the bought bonuses are gone");
        Ok(Carried(Bag.items)==carried && Worn(Bag.items)==worn && Bag.gold==gold && Carried(items)==carried,$"the pack, the worn gear and the gold are kept ({Carried(Bag.items)} carried, {Worn(Bag.items)} worn, {Bag.gold} gold)");
        Ok(rm.RecentCampReturnSummary.Contains("Lost: ") && rm.RecentCampReturnSummary.StartsWith("You abandoned") && rm.RecentCampReturnSummary.Contains(bonuses),"camp says what it cost: "+rm.RecentCampReturnSummary);
        Ok(!rm.SoloDeathPending && !rm.FellThisExpedition && SaveVault.Save("trial") && !ExpeditionSave.Stored,"the expedition is over: nothing pending, and the save at camp keeps no dungeon to resume");
        Ok(SaveVault.History.abandoned==abandoned+1,$"counted once in the company's record ({SaveVault.History.abandoned-abandoned})");

        // ---- High stakes: the pack goes too, and the warning says so. ----
        foreach(var _ in Go(rm,true))yield return null;
        menu=SettingsMenu.Live;
        carried=Carried(Bag.items);
        menu.Show(true);menu.PressAbandon();
        Ok(rm.HighStakesLive && carried>0 && menu.AbandonWarning.Contains("your whole pack ("),"on a high-stakes expedition the warning names the pack: "+menu.AbandonWarning);
        menu.PressAbandon();
        foreach(var _ in Home())yield return null;
        Ok(Carried(Bag.items)==0 && Worn(Bag.items)==worn && Bag.gold==gold && !rm.HighStakesLive && DeathRules.carriedLoot==OnDeath.Kept,$"the pack is lost, the worn gear and the gold are kept, and the rule ends ({Carried(Bag.items)} carried, {Worn(Bag.items)} worn)");
        Ok(rm.currentDay==2 && SaveVault.History.abandoned==abandoned+2,"again one day and one entry");

        // ---- Closed in the middle: only what was written survives. ----
        foreach(var _ in Go(rm,false))yield return null;
        Set(rm,"savedPlayerDamageBonus",5);
        rm.BeginSoloDeath();   // what AbandonExpedition writes first; the game closes here
        file=Saved();
        Ok(file.Contains("\"soloDeathPending\":true"),"closed right after the second press, the save already holds the fall");
        // The way a player comes back: the title screen, then Continue.
        SaveVault.Suspend();
        SceneManager.LoadScene(TitleScreen.SceneName);
        foreach(var _ in TrialWait.RealUntil(()=>SceneManager.GetActiveScene().name==TitleScreen.SceneName,30f))yield return null;
        foreach(var _ in Wait(1))yield return null;
        TitleScreen.Continue();
        foreach(var _ in TrialWait.RealUntil(()=>SceneManager.GetActiveScene().name!=TitleScreen.SceneName && DungeonParty.Local<Health>(),90f))yield return null;
        foreach(var _ in Wait(3))yield return null;
        rm=RunManager.Instance;
        Ok(SceneManager.GetActiveScene().name=="CampScene",$"Continue leads to camp, not back into the dungeon ({SceneManager.GetActiveScene().name}; {ExpeditionSave.LastResult})");
        Ok(!rm.SoloDeathPending && rm.currentDay==2 && rm.DeathLossPreview()=="","and the next start applies it: a day and the bonuses");
    }
}
