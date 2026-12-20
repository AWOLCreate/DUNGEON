using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// RR-001 in play: a solo player dies in the dungeon, the death screen comes up within 3 s with what is lost and kept,
// the death is already in the save, confirming wakes the player at camp at full health on the next day, and a game
// closed on the death screen applies the same at the next start. Saves go to a scratch folder.
//   -executeMethod DeathCheck.Run   prints "DEATH results N checks, M failures"
[InitializeOnLoad]
public static class DeathCheck
{
    const string Key="Dungeon.DeathCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static string folder;static bool wasEnabled;
    static DeathCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("DEATH FAIL "+what);}else Debug.Log("DEATH ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null){folder=Path.Combine(Path.GetTempPath(),"DungeonDeathCheck");Directory.CreateDirectory(folder);SaveVault.FolderOverride=folder;wasEnabled=SaveVault.Enabled;SaveVault.Enabled=true;}
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        SaveVault.FolderOverride=null;SaveVault.Enabled=wasEnabled;
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"DEATH results {count} checks, {errors} failures");
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static IEnumerator<object> Play()
    {
        // Waits on time, not frames (Art/QA/FRAME_WAITS.md): loads on the wall clock, the death screen on unscaled time.
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<Health>(),90f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        var rm=RunManager.Instance;var life=DungeonParty.Local<Health>();
        Ok(rm && life && RunManager.Solo,"a solo player in the dungeon");
        // QA H1: a development revive undoes the death completely.
        life.TakeDamage(99999);
        foreach(var _ in TrialWait.Until(()=>DeathScreen.Showing,4f,scaled:false))yield return null;
        life.GetComponent<PlayerDeathHandler>().RevivePlayer();
        foreach(var _ in Wait(.3f))yield return null;
        Ok(!rm.SoloDeathPending && !DeathScreen.Showing && !life.IsDead && !(bool)typeof(RunManager).GetField("fellThisExpedition",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(rm),"a development revive leaves no death pending for the next extraction");
        int day=rm.currentDay;
        life.TakeDamage(99999);
        float fell=Time.realtimeSinceStartup;
        foreach(var _ in TrialWait.Until(()=>DeathScreen.Showing,4f,scaled:false))yield return null; // was 600 frames: 1 s at 600 fps though 3 s are allowed
        Ok(DeathScreen.Showing && Time.realtimeSinceStartup-fell<3,$"the death screen comes up within 3 s ({Time.realtimeSinceStartup-fell:F1} s)");
        Ok(rm.SoloDeathPending,"the death is marked at once");
        var saved=File.Exists(SaveVault.MainPath)?File.ReadAllText(SaveVault.MainPath):"";
        Ok(saved.Contains("soloDeathPending\\\":true") || saved.Contains("\"soloDeathPending\":true"),$"and written to the save before anything else happens ({SaveVault.LastResult}, {SaveVault.MainPath}, enabled {SaveVault.Enabled})");
        foreach(var _ in Wait(DeathScreen.Delay+.2f))yield return null;
        DeathScreen.Confirm();
        foreach(var _ in TrialWait.RealUntil(()=>SceneManager.GetActiveScene().name=="CampScene",90f))yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        life=DungeonParty.Local<Health>();
        Ok(SceneManager.GetActiveScene().name=="CampScene" && !DeathScreen.Showing,"confirming returns to camp");
        Ok(life && !life.IsDead && life.CurrentHealth>=life.maxHealth-1,$"awake at camp at full health ({(life?life.CurrentHealth:0)})");
        Ok(!rm.SoloDeathPending && rm.currentDay==Mathf.Min(day+1,rm.maxDays),$"the day ended ({day} to {rm.currentDay})");
        Ok(rm.RecentCampReturnSummary.Contains("full health"),"camp says what happened: "+rm.RecentCampReturnSummary);
        // Closed on the death screen: the next start (any scene but the dungeon) applies the death.
        day=rm.currentDay;
        typeof(RunManager).GetField("soloDeathPending",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(rm,true);
        SceneManager.LoadScene("CampScene");
        foreach(var _ in Wait(2))yield return null;
        Ok(!rm.SoloDeathPending && rm.RecentCampReturnSummary.Contains("You died") && rm.currentDay==Mathf.Min(day+1,rm.maxDays),"a death left on the screen is applied at the next start: "+rm.RecentCampReturnSummary);
        // The player text never names the debug revive.
        var src=File.ReadAllText("Assets/Scripts/PlayerDeathHandler.cs");
        // The screen lists what DeathRules says, so a rule change shows on screen as it does in play (Agent 2's DeathRules).
        var probeBag=new GameObject("Death lines").AddComponent<Inventory>();
        DeathScreen.Lines("+5 damage",probeBag,out var lostNow,out var keptNow);
        Ok(lostNow.Contains("+5 damage") && keptNow.Contains("What you wear") && keptNow.Contains("What you carry"),$"by today's rules bonuses go, gear stays (lost: {lostNow} kept: {keptNow})");
        DeathRules.equipment=OnDeath.Lost;DeathRules.purchasedBonuses=OnDeath.Kept;
        DeathScreen.Lines("+5 damage",probeBag,out lostNow,out keptNow);
        Ok(lostNow.Contains("What you wear") && !lostNow.Contains("+5") && keptNow.Contains("Purchased stat bonuses") && rm.DeathLossPreview()=="",$"a changed rule changes the screen (lost: {lostNow} kept: {keptNow})");
        DeathRules.Reset();UnityEngine.Object.DestroyImmediate(probeBag.gameObject);
        Ok(!src.Contains("Press Y") && src.Contains("Debug.isDebugBuild"),"Y revives only in development builds and is never named");
    }
}
