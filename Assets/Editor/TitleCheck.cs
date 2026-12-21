using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// RR-002 in play, on scratch stores and a scratch save folder: the title opens first, Continue shows only with a save,
// New Game sets the old save aside and starts a fresh campaign (settings kept), Quit to title saves and returns, Continue
// goes to camp, and a damaged save says so.
//   -executeMethod TitleCheck.Run   prints "TITLE results N checks, M failures"
[InitializeOnLoad]
public static class TitleCheck
{
    const string Key="Dungeon.TitleCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static string folder;static bool wasEnabled;
    static readonly Dictionary<string,string> real=new();
    static TitleCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("TITLE FAIL "+what);}else Debug.Log("TITLE ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        TitleSceneBuild.Ensure();
        EditorSceneManager.OpenScene(TitleSceneBuild.Path);
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Scratch(bool on)
    {
        void K(string name,Func<string> get,Action<string> set){if(on){real[name]=get();set("Dungeon.TitleCheck."+name);}else set(real[name]);}
        K("Guild",()=>GuildStanding.StorageKey,v=>GuildStanding.StorageKey=v);
        K("Camp",()=>CampWorks.StorageKey,v=>{CampWorks.StorageKey=v;CampWorks.Reload();});
        K("Caravan",()=>CaravanWorks.StorageKey,v=>CaravanWorks.StorageKey=v);
        K("Bosses",()=>BossVariants.StorageKey,v=>BossVariants.StorageKey=v);
        K("Journal",()=>ExpeditionJournal.StorageKey,v=>ExpeditionJournal.StorageKey=v);
        K("Difficulty",()=>ExpeditionDifficulty.StorageKey,v=>ExpeditionDifficulty.StorageKey=v);
        K("Contracts",()=>GuildContracts.StorageKey,v=>{GuildContracts.StorageKey=v;GuildContracts.Reload();});
        K("Look",()=>Appearance.StorageKey,v=>Appearance.StorageKey=v);
        K("Skills",()=>CharacterSkills.StorageKey,v=>CharacterSkills.UseStore(v));
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null)
        {
            folder=Path.Combine(Path.GetTempPath(),"DungeonTitleCheck");
            if(Directory.Exists(folder))Directory.Delete(folder,true);
            Directory.CreateDirectory(folder);
            SaveVault.FolderOverride=folder;wasEnabled=SaveVault.Enabled;SaveVault.Enabled=true;
            Scratch(true);
        }
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        Scratch(false);
        SaveVault.FolderOverride=null;SaveVault.Enabled=wasEnabled;
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"TITLE results {count} checks, {errors} failures");
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static IEnumerable<object> Until(Func<bool> done,float s=30){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end && !done();)yield return null;}
    static IEnumerator<object> Play()
    {
        foreach(var _ in Wait(1))yield return null;
        Ok(EditorBuildSettings.scenes.Length>0 && EditorBuildSettings.scenes[0].path==TitleSceneBuild.Path && EditorBuildSettings.scenes[0].enabled,"the title scene is first in the build list");
        Ok(SceneManager.GetActiveScene().name==TitleScreen.SceneName && UnityEngine.Object.FindAnyObjectByType<TitleScreen>(),"the game opens on the title screen");
        foreach(var _ in Wait(2.5f))yield return null;
        Ok(!TitleScreen.HasSave,"no save: Continue is hidden");
        Ok(TitleScreen.Harness(),"test runs (batch mode, -smoke, -perf, -hudshot, -destination) skip the title in a build");
        // A campaign in progress.
        var rm=RunManager.Instance;
        Ok(SaveVault.CreateCompany("Title Check",null,out var made) && SaveVault.ActiveId!="",$"a company is created from the title ({made})");
        rm=RunManager.Instance;rm.currentDay=3;
        PlayerPrefs.SetInt(GuildStanding.StorageKey+".Reputation",777);
        PlayerPrefs.SetInt(CampWorks.StorageKey+".Level."+CampWorks.Facilities[0].id,2);
        PlayerPrefs.SetInt(GameSettings.StorageKey+".TitleProbe",5);
        SaveVault.Save("title check");
        string first=SaveVault.ActiveId;
        Ok(TitleScreen.HasSave,"with a save: Continue is offered");
        TitleScreen.NewGame();
        foreach(var _ in Until(()=>SceneManager.GetActiveScene().name=="CampScene" && DungeonParty.Local<Health>()))yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        Ok(SceneManager.GetActiveScene().name=="CampScene","New Game goes to camp");
        Ok(SaveVault.ActiveId!=first && CompanyStore.Exists(first) && CompanyStore.List().Count==2,"New Game makes a second company; the first is kept as it was ("+CompanyStore.List().Count+" companies)");
        Ok(RunManager.Instance!=rm && RunManager.Instance.currentDay==1,$"a fresh campaign (day {RunManager.Instance.currentDay})");
        Ok(PlayerPrefs.GetInt(GuildStanding.StorageKey+".Reputation",0)==0 && CampWorks.Level(CampWorks.Facilities[0].id)==0,"progress starts over");
        Ok(PlayerPrefs.GetInt(GameSettings.StorageKey+".TitleProbe",0)==5,"settings are kept");
        PlayerPrefs.DeleteKey(GameSettings.StorageKey+".TitleProbe");
        // Quit to title from the Escape menu saves first.
        string quitPath=SaveVault.MainPath;
        if(File.Exists(quitPath))File.Delete(quitPath);
        Ok(SettingsMenu.Live,"the Escape menu is there");
        SettingsMenu.Live.QuitToTitle();
        foreach(var _ in Until(()=>SceneManager.GetActiveScene().name==TitleScreen.SceneName))yield return null;
        foreach(var _ in Wait(.5f))yield return null;
        Ok(SceneManager.GetActiveScene().name==TitleScreen.SceneName && File.Exists(quitPath) && Time.timeScale==1,"Quit to title saves and returns to the title");
        var huds=UnityEngine.Object.FindObjectsByType<RunStatusUI>(FindObjectsSortMode.None);
        Ok(FirstSteps.Objective()=="" && huds.All(h=>!h.GetComponent<Canvas>() || !h.GetComponent<Canvas>().enabled),$"no contract line or first-steps hint over the title menu ({huds.Length} run HUDs, all hidden)");
        TitleScreen.Continue();
        foreach(var _ in Until(()=>SceneManager.GetActiveScene().name=="CampScene" && DungeonParty.Local<Health>()))yield return null;
        Ok(SceneManager.GetActiveScene().name=="CampScene","Continue goes to camp");
        // A damaged save is set aside and reported.
        File.WriteAllText(SaveVault.MainPath,"{ not a save");
        for(int n=1;n<=CompanyStore.Backups;n++)if(File.Exists(CompanyStore.Backup(SaveVault.ActiveId,n)))File.Delete(CompanyStore.Backup(SaveVault.ActiveId,n));
        SaveVault.Load();
        Ok(TitleScreen.SaveProblem!="" && Directory.GetFiles(folder,"company.save.corrupt-*",SearchOption.AllDirectories).Length>0,"a damaged save is set aside and the title says so: "+TitleScreen.SaveProblem);
    }
}
