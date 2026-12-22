using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Three stops 6B: saves written before the camp and the guild were rebuilt still hold everything. Each .save file of a
// folder (copies) is loaded in a folder of its own; then one full save in the old format, with cargo, a filled warehouse,
// every facility and fitting, worn kit and gold. Camp and guild are entered with each.
//   -executeMethod OldSaveCheck.Run -oldSaves <folder>   prints "OLDSAVE results N checks, M failures"
[InitializeOnLoad]
public static class OldSaveCheck
{
    const string Key="Dungeon.OldSaveCheck";
    static int count,errors;static IEnumerator<object> job;
    static readonly List<(string key,string kind,string value)> kept=new();
    static OldSaveCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("OLDSAVE FAIL "+what);}else Debug.Log("OLDSAVE ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
    }
    static string Read(string key,string kind)=>kind=="i"?PlayerPrefs.GetInt(key).ToString():kind=="f"?PlayerPrefs.GetFloat(key).ToString("R",System.Globalization.CultureInfo.InvariantCulture):PlayerPrefs.GetString(key);
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        // The editor's own stores are put back as they were.
        if(job==null)foreach(var (k,kind) in SaveVault.Stores().ToList())if(PlayerPrefs.HasKey(k))kept.Add((k,kind,Read(k,kind)));
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);errors++;}
        SaveVault.Enabled=false;SaveVault.FolderOverride=null;ExpeditionSave.Persist=true;
        foreach(var (k,_) in SaveVault.Stores().ToList())PlayerPrefs.DeleteKey(k);
        foreach(var (k,kind,v) in kept){if(kind=="i")PlayerPrefs.SetInt(k,int.Parse(v));else if(kind=="f")PlayerPrefs.SetFloat(k,float.Parse(v,System.Globalization.CultureInfo.InvariantCulture));else PlayerPrefs.SetString(k,v);}
        PlayerPrefs.Save();
        SessionState.SetBool(Key,false);EditorApplication.update-=Tick;
        Debug.Log($"OLDSAVE results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static List<LootItemData> List(string field)=>(List<LootItemData>)typeof(RunManager).GetField(field,F).GetValue(RunManager.Instance);
    static int Gold=>(int)typeof(RunManager).GetField("savedGold",F).GetValue(RunManager.Instance);
    static string Names(IEnumerable<LootItemData> l)=>string.Join(", ",l.Where(i=>i!=null).Select(i=>i.itemName+(i.quantity>1?" x"+i.quantity:"")+(i.equipped?"*":"")).OrderBy(x=>x));
    [Serializable] sealed class V2{public string game="Dungeon";public int version=2;public string savedAt,scene;public string run;public List<string> items=new();public List<SaveVault.Entry> prefs=new();public string check;}
    [Serializable] sealed class Peek{public int savedGold,currentDay,cycleNumber,currentQuotaValue;public List<LootItemData> savedItems=new(),savedCaravanCargo=new();}
    static string Fresh(string name)
    {
        SaveVault.Suspend();
        string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Library","OldSaveCheck",name));
        if(Directory.Exists(folder))Directory.Delete(folder,true);
        Directory.CreateDirectory(folder);
        SaveVault.FolderOverride=folder;SaveVault.Enabled=true;CompanyStore.ForgetProfile();CompanyStore.ForgetRevisions();
        CompanyRuntime.Unload();
        return folder;
    }
    static IEnumerable<object> Go(string scene)
    {
        SceneManager.LoadScene(scene);yield return null;
        foreach(var _ in TrialWait.RealUntil(()=>SceneManager.GetActiveScene().name==scene && DungeonParty.Local<Inventory>(),60f))yield return null;
        foreach(var _ in TrialWait.Seconds(1f))yield return null;
        ExpeditionJournal.Shut();
    }
    // Loads the old file and holds every part of it against what the game now has.
    static IEnumerable<object> Hold(string name,string text)
    {
        // As in play: a save is loaded at the title, where no player stands with a pack of their own.
        SceneManager.LoadScene(TitleScreen.SceneName);yield return null;
        foreach(var _ in TrialWait.RealUntil(()=>SceneManager.GetActiveScene().name==TitleScreen.SceneName,30f))yield return null;
        foreach(var _ in TrialWait.Seconds(.3f))yield return null;
        string folder=Fresh(name);
        File.WriteAllText(SaveVault.LegacyPath,text);
        string hash=CompanyStore.Hash(SaveVault.LegacyPath);
        if(!SaveVault.Valid(text,out var f,out var fault)){Ok(false,$"{name}: not a readable save ({fault})");yield break;}
        var then=JsonUtility.FromJson<Peek>(f.run);
        bool loaded=SaveVault.Load();
        Ok(loaded,$"{name}: loads ({f.savedAt}, day {then.currentDay}, contract {then.cycleNumber})");
        var rm=RunManager.Instance;
        Ok(rm.currentDay==then.currentDay && rm.cycleNumber==then.cycleNumber && rm.CurrentQuotaValue==then.currentQuotaValue,$"{name}: day, contract and what was turned in ({then.currentQuotaValue})");
        Ok(Gold==then.savedGold,$"{name}: gold {Gold} of {then.savedGold}");
        Ok(Names(List("savedItems"))==Names(then.savedItems),$"{name}: kit, {then.savedItems.Count} entries: {Names(List("savedItems"))}");
        Ok(Names(List("savedCaravanCargo"))==Names(then.savedCaravanCargo),$"{name}: cargo, {then.savedCaravanCargo.Count} entries: {Names(List("savedCaravanCargo"))}");
        var wrong=f.prefs.Where(e=>!PlayerPrefs.HasKey(e.key) || Read(e.key,e.kind)!=e.value).Select(e=>e.key).ToList();
        Ok(wrong.Count==0,$"{name}: all {f.prefs.Count} stores as they were"+(wrong.Count>0?": not "+string.Join(", ",wrong):""));
        if(rm.IsGameOver)
        {
            SceneManager.LoadScene("CampScene");
            foreach(var _ in TrialWait.RealUntil(()=>SceneManager.GetActiveScene().name.StartsWith("GameOver"),20f))yield return null;
            Ok(SceneManager.GetActiveScene().name.StartsWith("GameOver"),$"{name}: a lost campaign still ends at the game over scene ({SceneManager.GetActiveScene().name})");
            SaveVault.Suspend();yield break;
        }
        int warehouse=CampWorks.Warehouse.Count;string levels=string.Join(" ",CampWorks.Facilities.Select(x=>x.id+CampWorks.Level(x.id)));
        string kit=Names(then.savedItems);int gold=then.savedGold;
        foreach(var _ in Go("CampScene"))yield return null;
        var bag=DungeonParty.Local<Inventory>();
        Ok(bag.gold==gold && Names(bag.items)==kit,$"{name}: at the new camp the player has the gold ({bag.gold} of {gold}) and the kit: {Names(bag.items)}");
        Ok(HubStop.Of(StopKind.Fire) && HubStop.Of(StopKind.Table) && HubStop.Of(StopKind.Caravan),$"{name}: and the three stops");
        Ok(CampWorks.Warehouse.Count==warehouse && string.Join(" ",CampWorks.Facilities.Select(x=>x.id+CampWorks.Level(x.id)))==levels,$"{name}: warehouse {warehouse} entries, facilities {levels}");
        foreach(var _ in Go("GuildScene"))yield return null;
        bag=DungeonParty.Local<Inventory>();
        Ok(bag.gold==gold && Names(bag.items)==kit && HubStop.Of(StopKind.Counter),$"{name}: the same at the new guild");
        Ok(CompanyStore.Hash(SaveVault.LegacyPath)==hash,$"{name}: the old file is untouched");
        SaveVault.Suspend();
    }
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<Inventory>(),90f))yield return null;
        foreach(var _ in TrialWait.Seconds(.7f))yield return null;
        var a=Environment.GetCommandLineArgs();int at=Array.IndexOf(a,"-oldSaves");
        var files=at>0?Directory.GetFiles(a[at+1],"*.save").OrderBy(x=>x).ToList():new List<string>();
        Ok(files.Count>0,$"{files.Count} old saves were given");
        ExpeditionSave.Persist=false;

        // The full one, in the same old format.
        SceneManager.LoadScene("CampScene");yield return null;
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<Inventory>(),40f))yield return null;
        foreach(var _ in TrialWait.Seconds(.7f))yield return null;
        Fresh("full-make");
        var all=Resources.LoadAll<ItemDefinition>("").Where(d=>d.value>0 && d.weight>0).OrderBy(d=>d.name).ToList();
        var rm=RunManager.Instance;rm.currentDay=2;rm.cycleNumber=3;
        typeof(RunManager).GetField("savedGold",F).SetValue(rm,1234);
        var kit=List("savedItems");kit.Clear();
        var sword=Resources.Load<ItemDefinition>("Loadout/Dagger").Create();sword.equipped=true;kit.Add(sword);
        foreach(var d in all.Take(4))kit.Add(d.Create());
        var cargo=List("savedCaravanCargo");cargo.Clear();foreach(var d in all.Skip(10).Take(8))cargo.Add(d.Create());
        foreach(var x in CampWorks.Facilities)PlayerPrefs.SetInt(CampWorks.StorageKey+".Level."+x.id,x.gold.Length);
        foreach(var x in CaravanWorks.Fittings)PlayerPrefs.SetInt(CaravanWorks.StorageKey+".Level."+x.id,x.prices.Length);
        CampWorks.Reload();
        var live=DungeonParty.Local<Inventory>();var had=live.items.ToList();live.items.Clear();
        foreach(var d in all.Skip(20).Take(6))live.items.Add(d.Create());
        int stored=0;for(int i=0;i<6;i++)if(CampWorks.Deposit(live,0,out var why))stored++;else Debug.Log("OLDSAVE deposit: "+why);
        live.items.Clear();live.items.AddRange(had);
        Ok(stored==6,$"six things were put in the warehouse ({stored})");
        // Put in last: storing things saves the live pack over the run's copy.
        typeof(RunManager).GetField("savedGold",F).SetValue(rm,1234);
        kit=List("savedItems");kit.Clear();sword.equipped=true;kit.Add(sword);foreach(var d in all.Take(4))kit.Add(d.Create());
        var f=new V2{savedAt=DateTime.UtcNow.ToString("o"),scene="CampScene"};
        f.run=SaveVault.CaptureRun(rm,f.items);
        foreach(var (k,kind) in SaveVault.Stores())if(PlayerPrefs.HasKey(k))f.prefs.Add(new SaveVault.Entry{key=k,kind=kind,value=Read(k,kind)});
        Ok(f.run.Contains("\"savedGold\":1234") && f.items.Count>=5+cargo.Count,$"the full old save holds 1234 gold, a kit of 5 and cargo of {cargo.Count} ({f.items.Count} items written)");
        f.check="";uint h=2166136261;foreach(char ch in JsonUtility.ToJson(f)){h^=ch;h*=16777619;}f.check=h.ToString("x8");
        foreach(var _ in Hold("full",JsonUtility.ToJson(f,true)))yield return null;
        // The given ones after it: a lost campaign among them leaves the game over scene up, so it goes last by name.
        foreach(var file in files)foreach(var _ in Hold(Path.GetFileNameWithoutExtension(file),File.ReadAllText(file)))yield return null;
        CompanyRuntime.Unload();
    }
}
