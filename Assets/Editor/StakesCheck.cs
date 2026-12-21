using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Build queue item 1, loot risk on death, in play: the toggle is at the expedition table and off by default; an
// expedition set out with it loses the carried pack on a solo death (listed under Lost on the death screen), also when
// the game is closed on the death screen; worn gear and caravan cargo stay; the next expedition without it keeps the
// pack again; and a pack carried out alive is valued up once. Saves go to a scratch folder.
//   -executeMethod StakesCheck.Run   prints "STAKES results N checks, M failures"
[InitializeOnLoad]
public static class StakesCheck
{
    const string Key="Dungeon.StakesCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static string folder;static bool wasEnabled;
    static StakesCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("STAKES FAIL "+what);}else Debug.Log("STAKES ok "+what);}
    const BindingFlags Any=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static T Get<T>(object o,string f)=>(T)o.GetType().GetField(f,Any).GetValue(o);
    static void Set(object o,string f,object v)=>o.GetType().GetField(f,Any).SetValue(o,v);
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        var table=File.ReadAllText("Assets/Scripts/ExpeditionTable.cs");
        Ok(table.Contains("HighStakesChosen") && table.Contains("HighStakesTerms"),"the expedition table has the high-stakes row");
        Ok(RunManager.HighStakesTerms.Contains("pack") && RunManager.HighStakesTerms.Contains("35%"),"and says what it risks and pays before setting out: "+RunManager.HighStakesTerms);
        SessionState.SetInt("StakesCheck.Count",count);SessionState.SetInt("StakesCheck.Errors",errors);
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null)
        {
            count=SessionState.GetInt("StakesCheck.Count",0);errors=SessionState.GetInt("StakesCheck.Errors",0);
            folder=Path.Combine(Path.GetTempPath(),"DungeonStakesCheck");if(Directory.Exists(folder))Directory.Delete(folder,true);Directory.CreateDirectory(folder);
            SaveVault.FolderOverride=folder;wasEnabled=SaveVault.Enabled;SaveVault.Enabled=true;
        }
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        SaveVault.FolderOverride=null;SaveVault.Enabled=wasEnabled;DeathRules.Reset();
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"STAKES results {count} checks, {errors} failures");
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static Inventory Bag=>DungeonParty.Local<Inventory>();
    static bool In(string scene)=>SceneManager.GetActiveScene().name==scene && DungeonParty.Local<Health>() && !LoadingVeil.Busy;
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>In("CampScene"),90f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        var rm=RunManager.Instance;
        Ok(rm && RunManager.Solo && Bag,"a solo player at camp");
        Ok(!rm.HighStakesChosen && !rm.HighStakesLive && DeathRules.carriedLoot==OnDeath.Kept,"high stakes is off unless chosen, and the pack is kept by default");

        // ---- An expedition with high stakes, lost on a death the game is closed on. ----
        rm.currentDay=1;
        Bag.items.Add(new LootItemData("Stakes gem",40,.1f));
        rm.HighStakesChosen=true;
        Ok(rm.HighStakesChosen,"the table's toggle takes the choice");
        rm.GoToDungeon();
        foreach(var _ in TrialWait.RealUntil(()=>In("DungeonScene"),120f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        Ok(rm.HighStakesLive && !rm.HighStakesChosen && DeathRules.carriedLoot==OnDeath.Lost,"the expedition set out with high stakes (the choice goes back to off for the next)");
        var carried=Bag.items.Count(i=>i!=null && !i.equipped);var worn=Bag.items.Count(i=>i!=null && i.equipped);
        Ok(carried>0 && Bag.items.Any(i=>i!=null && i.itemName=="Stakes gem"),$"carrying loot into the dungeon ({carried} carried, {worn} worn)");
        DeathScreen.Lines("",Bag,out var lost,out var kept);
        Ok(lost.Contains("What you carry") && kept.Contains("What you wear"),$"the death screen lists the carried pack under Lost (lost: {lost} kept: {kept})");
        var life=DungeonParty.Local<Health>();
        life.Invulnerable=false;life.TakeDamage(99999);
        foreach(var _ in TrialWait.Until(()=>DeathScreen.Showing,4f,scaled:false))yield return null;
        Ok(DeathScreen.Showing && rm.SoloDeathPending,"a solo death brings up the death screen");
        var saved=File.Exists(SaveVault.MainPath)?File.ReadAllText(SaveVault.MainPath):"";
        Ok(saved.Contains("highStakesLive\\\":true") || saved.Contains("\"highStakesLive\":true"),"the save already holds the high-stakes expedition");
        // Closed on the death screen: statics are gone at the next start, the save's flag is not.
        DeathRules.Reset();
        SceneManager.LoadScene("CampScene");
        foreach(var _ in TrialWait.RealUntil(()=>In("CampScene"),90f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        var items=Get<List<LootItemData>>(rm,"savedItems");
        Ok(!rm.SoloDeathPending && !items.Any(i=>i!=null && !i.equipped),$"the pack is lost even though the game closed on the death screen ({items.Count(i=>i!=null && !i.equipped)} carried left)");
        Ok(items.Count(i=>i!=null && i.equipped)==worn && Bag.items.Count(i=>i!=null && i.equipped)==worn,$"worn gear is kept ({worn})");
        Ok(rm.RecentCampReturnSummary.Contains("carried item") && rm.RecentCampReturnSummary.Contains("High stakes"),"camp says what was lost: "+rm.RecentCampReturnSummary);
        Ok(!rm.HighStakesLive && DeathRules.carriedLoot==OnDeath.Kept,"the expedition's rule ends with it");

        // ---- A high-stakes death confirmed on the death screen, as a player usually leaves it. ----
        rm.currentDay=1;
        Bag.items.Add(new LootItemData("Second gem",25,.1f));
        rm.HighStakesChosen=true;
        rm.GoToDungeon();
        foreach(var _ in TrialWait.RealUntil(()=>In("DungeonScene"),120f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        life=DungeonParty.Local<Health>();
        life.Invulnerable=false;life.TakeDamage(99999);
        foreach(var _ in TrialWait.Until(()=>DeathScreen.Showing,4f,scaled:false))yield return null;
        foreach(var _ in Wait(DeathScreen.Delay+.2f))yield return null;
        DeathScreen.Confirm();
        foreach(var _ in TrialWait.RealUntil(()=>In("CampScene"),90f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        items=Get<List<LootItemData>>(rm,"savedItems");
        Ok(!items.Any(i=>i!=null && !i.equipped) && !Bag.items.Any(i=>i!=null && !i.equipped),$"confirmed on the death screen, the pack is lost too ({Bag.items.Count(i=>i!=null && !i.equipped)} carried at camp)");
        Ok(!rm.HighStakesLive && DeathRules.carriedLoot==OnDeath.Kept,"and the rule ends with that expedition");
        // The rule reaches only the pack: the caravan's cargo is a list of its own, untouched by a death.
        var cargo=Get<List<LootItemData>>(rm,"savedCaravanCargo");
        var ingot=new LootItemData("Cargo ingot",30,1);cargo.Add(ingot);
        items.Add(new LootItemData("Pack ingot",30,1));
        Set(rm,"highStakesLive",true);Set(rm,"soloDeathPending",true);
        typeof(RunManager).GetMethod("ApplyPendingSoloDeath",Any).Invoke(rm,null);
        Ok(cargo.Contains(ingot) && !items.Any(i=>i!=null && i.itemName=="Pack ingot"),"loot already loaded into the caravan's cargo stays safe");
        cargo.Remove(ingot);rm.currentDay=1;

        // ---- The next expedition without it keeps the pack. ----
        rm.currentDay=1;
        Bag.items.Add(new LootItemData("Plain gem",40,.1f));
        rm.GoToDungeon();
        foreach(var _ in TrialWait.RealUntil(()=>In("DungeonScene"),120f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        DeathScreen.Lines("",Bag,out lost,out kept);
        Ok(!rm.HighStakesLive && DeathRules.carriedLoot==OnDeath.Kept && kept.Contains("What you carry"),$"an expedition without it keeps loot again (kept: {kept})");
        rm.GoToCamp();
        foreach(var _ in TrialWait.RealUntil(()=>In("CampScene"),90f))yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        var gem=Bag.items.FirstOrDefault(i=>i!=null && i.itemName=="Plain gem");
        Ok(gem!=null && gem.value==40 && !gem.staked,"and pays nothing extra");

        // ---- High stakes, carried out alive: valued up once. ----
        for(int run=0;run<2;run++)
        {
            rm.currentDay=1;rm.HighStakesChosen=true;
            rm.GoToDungeon();
            foreach(var _ in TrialWait.RealUntil(()=>In("DungeonScene"),120f))yield return null;
            foreach(var _ in Wait(2))yield return null;
            rm.GoToCamp();
            foreach(var _ in TrialWait.RealUntil(()=>In("CampScene"),90f))yield return null;
            foreach(var _ in Wait(1.5f))yield return null;
            gem=Bag.items.FirstOrDefault(i=>i!=null && i.itemName=="Plain gem");
            if(run==0)Ok(gem!=null && gem.value==54 && gem.staked && rm.RecentCampReturnSummary.Contains("High stakes paid"),$"carried out alive, the pack is worth 35% more ({gem?.value}; {rm.RecentCampReturnSummary})");
            else Ok(gem!=null && gem.value==54,$"but only once per thing carried ({gem?.value})");
        }
        Ok(DeathRules.carriedLoot==OnDeath.Kept && !rm.HighStakesLive,"and the rules are back to the default afterwards");
    }
}
