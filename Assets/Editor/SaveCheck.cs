using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Phase X milestone 31 (sections 172-175): the save, in Play Mode at the camp, against a folder and keys of its own.
//   -executeMethod SaveCheck.Run   prints "SAVE results N checks, M failures"
[InitializeOnLoad]
public static class SaveCheck
{
    const string Key="Dungeon.SaveCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static SaveCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("SAVE FAIL "+what);}else Debug.Log("SAVE ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static string skillsWas,guildWas,journalWas,caravanWas,bossesWas,contractsWas,lookWas;
    static void TestKeys()
    {
        skillsWas=CharacterSkills.StorageKey;guildWas=GuildStanding.StorageKey;journalWas=ExpeditionJournal.StorageKey;caravanWas=CaravanWorks.StorageKey;
        bossesWas=BossVariants.StorageKey;contractsWas=GuildContracts.StorageKey;lookWas=Appearance.StorageKey;
        CharacterSkills.StorageKey="Dungeon.SaveTest.Skills";GuildStanding.StorageKey="Dungeon.SaveTest.Guild";ExpeditionJournal.StorageKey="Dungeon.SaveTest.Journal";
        CaravanWorks.StorageKey="Dungeon.SaveTest.Caravan";BossVariants.StorageKey="Dungeon.SaveTest.Bosses";GuildContracts.StorageKey="Dungeon.SaveTest.Contracts";Appearance.StorageKey="Dungeon.SaveTest.Look";
        foreach(var (k,_) in SaveVault.Stores())PlayerPrefs.DeleteKey(k);
        GuildStanding.ResetStanding();CharacterSkills.StorageKey=CharacterSkills.StorageKey;
    }
    static void RealKeys()
    {
        foreach(var (k,_) in SaveVault.Stores())PlayerPrefs.DeleteKey(k);
        CharacterSkills.StorageKey=skillsWas;GuildStanding.StorageKey=guildWas;ExpeditionJournal.StorageKey=journalWas;CaravanWorks.StorageKey=caravanWas;
        BossVariants.StorageKey=bossesWas;GuildContracts.StorageKey=contractsWas;Appearance.StorageKey=lookWas;
        GuildStanding.ResetStanding();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);errors++;}
        try{RealKeys();}catch(Exception e){Debug.LogException(e);}
        SaveVault.Enabled=false;SaveVault.FolderOverride=null;
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"SAVE results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<Inventory>(),90f))yield return null;
        foreach(var _ in TrialWait.Seconds(.7f))yield return null; // settle after the load on game time (Art/QA/FRAME_WAITS.md)
        var rm=RunManager.Instance;var bag=DungeonParty.Local<Inventory>();
        string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Library","SaveCheck"));
        if(Directory.Exists(folder))Directory.Delete(folder,true);
        SaveVault.FolderOverride=folder;SaveVault.Enabled=true;
        TestKeys();
        Ok(SaveVault.MainPath.StartsWith(folder),"the trial saves into its own folder");

        // ---- Version 1 to 2: progress kept in the stores, one of them damaged. ----
        PlayerPrefs.SetInt(GuildStanding.StorageKey+".Reputation",120);
        PlayerPrefs.SetString(GuildStanding.StorageKey+".Done","first:kista|contract:a");
        PlayerPrefs.SetString(ExpeditionJournal.StorageKey,"{\"beasts\":[{\"name\":\"Scav");
        CharacterSkills.ResetCharacter();
        CharacterSkills.Learn("fireball",out _);PlayerPrefs.SetString(CharacterSkills.StorageKey,PlayerPrefs.GetString(CharacterSkills.StorageKey,"{}"));
        bool loaded=SaveVault.Load();
        Ok(!loaded && SaveVault.Migrations==1 && File.Exists(SaveVault.LegacyBackupPath) && File.Exists(SaveVault.MainPath),$"progress from before the save file is migrated: backup written, first save made ({SaveVault.MigrationReport})");
        var legacy=JsonUtility.FromJson<SaveVault.SaveFile>(File.ReadAllText(SaveVault.LegacyBackupPath));
        Ok(legacy.version==1 && legacy.prefs.Any(e=>e.key==GuildStanding.StorageKey+".Reputation" && e.value=="120") && legacy.prefs.Any(e=>e.key==CharacterSkills.StorageKey),
            $"the backup holds the old stores as they were ({legacy.prefs.Count})");
        Ok(PlayerPrefs.GetString(ExpeditionJournal.StorageKey).StartsWith("{\"beasts\":[{\"name\":\"Scav") && SaveVault.MigrationReport.Contains("1 damaged") && SaveVault.Damaged>0,"a damaged store is kept as it was, not deleted, reported, and does not stop the save");
        PlayerPrefs.DeleteKey(ExpeditionJournal.StorageKey);

        // ---- Ordinary save and load: the campaign itself. ----
        var dagger=Resources.Load<ItemDefinition>("Loadout/Dagger");var claw=Resources.Load<ItemDefinition>("Hunt/Claw");
        bag.items.RemoveAll(i=>!i.equipped);
        bag.AddItem(dagger.Create());var c=claw.Create();c.quantity=3;bag.AddItem(c);bag.gold=777;
        rm.SaveInventory(bag);
        rm.currentDay=2;
        int refsBefore=System.Text.RegularExpressions.Regex.Matches(JsonUtility.ToJson(rm),"\"instanceID\":[1-9-]").Count;
        Ok(SaveVault.Save("trial"),$"the game saves ({SaveVault.LastResult})");
        int items=bag.items.Count;
        // Lose it all, as closing the game used to.
        bag.items.Clear();bag.gold=0;rm.SaveInventory(bag);rm.currentDay=1;
        Ok(SaveVault.Load() && SaveVault.LastResult=="loaded","and loads");
        rm.LoadInventory(bag);
        Ok(rm.currentDay==2 && bag.gold==777,$"the campaign comes back: day {rm.currentDay}, {bag.gold} gold");
        Ok(bag.items.Count==items && bag.items.Any(i=>i.definition==dagger) && bag.items.Any(i=>i.definition==claw && i.quantity==3),$"the pack comes back with every item's kind ({bag.items.Count} entries)");
        int refsAfter=System.Text.RegularExpressions.Regex.Matches(JsonUtility.ToJson(rm),"\"instanceID\":[1-9-]").Count;
        Ok(refsAfter>=refsBefore,$"the running game's own references are untouched ({refsBefore} before, {refsAfter} after)");

        // ---- Backups and interrupted saving. ----
        Ok(SaveVault.Save("second") && File.Exists(SaveVault.BackupPath) && SaveVault.Valid(File.ReadAllText(SaveVault.BackupPath),out _,out _),"each save keeps the one before it as a valid backup");
        File.WriteAllText(SaveVault.MainPath+".tmp","{\"game\":\"Dungeon\",\"version\":2,\"run\":\"{\\\"curr");
        rm.currentDay=1;
        Ok(SaveVault.Load() && SaveVault.LastResult=="loaded" && rm.currentDay==2,"a save cut short while being written (power lost) leaves the last good save in place");
        Ok(SaveVault.Save("after") && !File.Exists(SaveVault.MainPath+".tmp"),"and the next save goes through");

        // ---- Damaged and invalid data. ----
        bag.gold=555;rm.SaveInventory(bag);rm.currentDay=3;SaveVault.Save("newest");
        string good=File.ReadAllText(SaveVault.MainPath);
        File.WriteAllText(SaveVault.MainPath,good.Substring(0,good.Length/2));
        rm.currentDay=1;
        Ok(SaveVault.Load() && SaveVault.LastResult.StartsWith("loaded the backup") && rm.currentDay==2,$"a damaged save falls back to the backup ({SaveVault.LastResult})");
        Ok(Directory.GetFiles(folder,"company.save.corrupt-*",SearchOption.AllDirectories).Length==1,"and the damaged file is set aside, not deleted");
        Ok(!SaveVault.Valid(good.Replace("\"version\": 3","\"version\": 99"),out _,out var future) && future.Contains("version 99"),$"a save from an unknown version is refused ({future})");
        Ok(!SaveVault.Valid(good.Replace("\"scene\": \"","\"scene\": \"X"),out _,out var tampered) && tampered.Contains("checksum"),$"a save changed by hand is refused ({tampered})");
        Ok(!SaveVault.Valid("",out _,out _) && !SaveVault.Valid("not json at all",out _,out _),"so is an empty or foreign file");

        // ---- Stores: filled when missing, never rolled back. ----
        SaveVault.Save("stores");
        PlayerPrefs.SetInt(GuildStanding.StorageKey+".Reputation",300);
        SaveVault.Load();
        Ok(PlayerPrefs.GetInt(GuildStanding.StorageKey+".Reputation")==300,"newer progress made since the save is not rolled back by loading");
        PlayerPrefs.DeleteKey(GuildStanding.StorageKey+".Reputation");
        int restored=SaveVault.Restored;
        SaveVault.Load();
        Ok(PlayerPrefs.GetInt(GuildStanding.StorageKey+".Reputation")==120 && SaveVault.Restored>restored,"a store that was lost (wiped settings) comes back from the save");

        // ---- Duplicate rewards. ----
        bool first=CharacterSkills.AwardCampaign("save-trial-token",2,out _);
        SaveVault.Save("reward");
        SaveVault.Load();
        bool again=CharacterSkills.AwardCampaign("save-trial-token",2,out _);
        Ok(first && !again,"a campaign reward is not granted again after saving and loading");

        // ---- Items whose kind is gone. ----
        var cap=new List<string>();string run=SaveVault.CaptureRun(rm,cap);
        var renamed=cap.Select((n,i)=>i==0?"NoSuchThing":n).ToList();
        SaveVault.ApplyRun(rm,run,renamed);
        bag.items.Clear();rm.LoadInventory(bag);
        Ok(bag.items.Count==cap.Count(n=>true) - CountCargo(rm) && bag.items.Any(i=>i.definition==null && !string.IsNullOrEmpty(i.itemName)),"an item whose kind no longer exists is kept by name and value, not deleted");

        // ---- Closing the game. ----
        int saves=SaveVault.Saves;
        SaveVault.Quit();
        Ok(SaveVault.Saves==saves+1 && SaveVault.LastResult.Contains("closing"),"closing the game saves");
        Directory.Delete(folder,true);
    }
    static int CountCargo(RunManager rm){var f=typeof(RunManager).GetField("savedCaravanCargo",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);return (f?.GetValue(rm) as List<LootItemData>)?.Count??0;}
}
