using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

// Phase X milestone 31 (sections 172-175): one versioned, recoverable save for the whole character and campaign.
//
// Audit (172). Before this, progression lived in two places. The stores (guild reputation and rank, contracts, learned
// skills and attributes, ability mastery and specializations, appearance and cosmetics, caravan fittings, the journal's
// bestiary and archive, boss records) wrote PlayerPrefs as they changed. The campaign itself (pack, equipment, gold,
// caravan cargo, cycle, day, quota, guild upgrades, station stock) lived only in RunManager's memory: closing the game
// lost it. Nothing was versioned or backed up.
//
// Now (173-175): a save file holds the campaign (RunManager's state, with items named rather than referenced) and a copy
// of every progression store, with a schema version and a checksum. It is written to a temporary file, checked by
// reading it back, and only then swapped in, keeping the previous save as a backup: an interrupted or crashed save
// leaves the last good one in place. Loading checks the file, falls back to the backup when it is damaged, and sets a
// damaged file aside (never deletes it). Stores are only filled from the save when they are missing or unreadable, so
// the save can never roll newer progress back. Older data is migrated after a backup of it is written.
//   Version 1: progression in PlayerPrefs only, no save file (every save made before this milestone).
//   Version 2: this file.
// Saved: on every scene load, every two minutes, and when the game closes. Loaded once, before the first scene.
public static class SaveVault
{
    public const int Version=2;
    public const string Game="Dungeon";
    public static bool Enabled=true;
    public static string FolderOverride;
    // In the editor, saves stay inside the project (Library), so a test project never touches another's.
    public static string Folder=>FolderOverride ?? (Application.isEditor?Path.GetFullPath(Path.Combine(Application.dataPath,"..","Library","DungeonSaves")):Path.Combine(Application.persistentDataPath,"Saves"));
    public static string MainPath=>Path.Combine(Folder,"dungeon.save");
    static string TempPath=>MainPath+".tmp";
    public static string BackupPath=>MainPath+".bak";
    public static string LegacyBackupPath=>Path.Combine(Folder,"dungeon.v1-backup.json");

    [Serializable] public sealed class Entry{public string key,kind,value;}
    [Serializable] public sealed class SaveFile
    {
        public string game=Game;public int version=Version;public string savedAt,scene;
        public string run;public List<string> items=new();public List<Entry> prefs=new();
        public string check;
    }
    public static string LastResult {get;private set;}=""; // what the last load or save did, for the trials and the log
    public static int Saves {get;private set;}
    public static int Loads {get;private set;}
    public static int Migrations {get;private set;}
    public static int Recovered {get;private set;}
    public static int Quarantined {get;private set;}
    public static int Restored {get;private set;}
    public static int Damaged {get;private set;}
    public static string MigrationReport {get;private set;}="";

    // ---- What is saved ----------------------------------------------------------------------------------------------
    // Every progression store, by key and kind (i int, f float, s string). JSON stores are checked when restored.
    public static IEnumerable<(string key,string kind)> Stores()
    {
        string g=GuildStanding.StorageKey,c=CaravanWorks.StorageKey,b=BossVariants.StorageKey,skills=CharacterSkills.StorageKey;
        yield return (g+".Reputation","i");yield return (g+".Done","s");
        yield return (skills,"j");
        foreach(var a in AbilityLibrary.All){yield return (skills+".Mastery."+a.id+".points","f");yield return (skills+".Mastery."+a.id+".spec","s");}
        yield return (GuildContracts.StorageKey,"j");
        yield return (ExpeditionJournal.StorageKey,"j");
        // Sections 45-47: applied night ids, ambush encounters and their outcomes for the expedition in progress.
        yield return (AmbushLedger.StorageKey,"j");
        // Section 37.13: the creatures of the expedition in progress, with who earned each body (CreatureSave).
        yield return (CreatureSave.StorageKey,"j");
        // Section 43: the trap ledger of the expedition in progress, beside it (TrapSave).
        yield return (TrapSave.StorageKey,"j");
        // Section 37.13 in play: which expedition was left in the middle, to be taken up again by Continue (ExpeditionSave).
        yield return (ExpeditionSave.StorageKey,"j");
        foreach(var f in CaravanWorks.Fittings)yield return (c+".Level."+f.id,"i");
        yield return (c+".Packed","s");yield return (c+".Day","i");
        foreach(var k in new[]{"Treated","Mended","Brewed"})yield return (c+"."+k,"i");
        yield return (b+".Records","j");yield return (b+".Request.kista","s");yield return (b+".Request.colossus","s");
        // Phase X 24: the camp's facilities and warehouse belong to the campaign (the host, solo: the player).
        foreach(var f in CampWorks.Facilities)yield return (CampWorks.StorageKey+".Level."+f.id,"i");
        yield return (CampWorks.StorageKey+".Stored","j");
        yield return (ExpeditionDifficulty.StorageKey+".Chosen","i");
        yield return (Appearance.StorageKey,"j");yield return (Appearance.StorageKey+".Bought","s");
        for(int i=0;i<Appearance.PresetCount;i++)yield return (Appearance.StorageKey+".Preset"+i,"j");
    }
    static string Read(string key,string kind)=>kind=="i"?PlayerPrefs.GetInt(key).ToString():kind=="f"?PlayerPrefs.GetFloat(key).ToString("R",System.Globalization.CultureInfo.InvariantCulture):PlayerPrefs.GetString(key);
    static void Write(string key,string kind,string value)
    {
        if(kind=="i" && int.TryParse(value,out int i))PlayerPrefs.SetInt(key,i);
        else if(kind=="f" && float.TryParse(value,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out float f))PlayerPrefs.SetFloat(key,f);
        else if(kind=="s" || kind=="j")PlayerPrefs.SetString(key,value);
    }
    static bool Readable(string kind,string value)=>kind!="j" || string.IsNullOrEmpty(value) || ValidJson(value);
    static bool ValidJson(string s){s=s.Trim();if(!s.StartsWith("{") || !s.EndsWith("}"))return false;try{JsonUtility.FromJson<Probe>(s);return Balanced(s);}catch{return false;}}
    [Serializable] sealed class Probe{}
    static bool Balanced(string s){int depth=0;bool str=false;for(int i=0;i<s.Length;i++){char ch=s[i];if(str){if(ch=='\\')i++;else if(ch=='"')str=false;continue;}if(ch=='"')str=true;else if(ch=='{'||ch=='[')depth++;else if(ch=='}'||ch==']'){depth--;if(depth<0)return false;}}return depth==0 && !str;}

    // ---- The campaign: RunManager's state, items by name. --------------------------------------------------------------
    static readonly string[] ItemLists={"savedItems","savedCaravanCargo"};
    static List<LootItemData> List(RunManager rm,string field)=>typeof(RunManager).GetField(field,BindingFlags.Instance|BindingFlags.NonPublic)?.GetValue(rm) as List<LootItemData>;
    static readonly Regex Reference=new("\"definition\":\\{\"instanceID\":-?\\d+\\}");
    public static string CaptureRun(RunManager rm,List<string> items)
    {
        foreach(var field in ItemLists)foreach(var it in List(rm,field)??new List<LootItemData>())items.Add(it!=null && it.definition?it.definition.name:"");
        return Reference.Replace(JsonUtility.ToJson(rm),"\"definition\":{\"instanceID\":0}");
    }
    public static void ApplyRun(RunManager rm,string json,List<string> items)
    {
        // Object references (prefabs, scene objects) are the running game's own: only data comes from the save.
        var live=TopLevel(JsonUtility.ToJson(rm));var saved=TopLevel(json);
        var merged=new StringBuilder("{");bool first=true;
        foreach(var (key,value) in live)
        {
            string use=value.Contains("\"instanceID\"") && !ItemLists.Contains(key)?value:saved.FirstOrDefault(s=>s.key==key).value??value;
            if(!first)merged.Append(',');first=false;
            merged.Append('"').Append(key).Append("\":").Append(use);
        }
        merged.Append('}');
        JsonUtility.FromJsonOverwrite(merged.ToString(),rm);
        var defs=new Dictionary<string,ItemDefinition>();
        foreach(var d in Resources.LoadAll<ItemDefinition>(""))defs[d.name]=d;
        int n=0;
        foreach(var field in ItemLists)foreach(var it in List(rm,field)??new List<LootItemData>())
        {
            string name=n<items.Count?items[n]:"";n++;
            // An item whose kind no longer exists keeps its name, value and weight rather than vanishing.
            if(it!=null)it.definition=name!="" && defs.TryGetValue(name,out var d)?d:null;
        }
    }
    // The top-level members of a JSON object, each value kept as raw text.
    static List<(string key,string value)> TopLevel(string json)
    {
        var list=new List<(string,string)>();int i=json.IndexOf('{')+1;
        while(i>0 && i<json.Length)
        {
            int k=json.IndexOf('"',i);if(k<0)break;int ke=json.IndexOf('"',k+1);string key=json.Substring(k+1,ke-k-1);
            int v=json.IndexOf(':',ke)+1;int depth=0;bool str=false;int j=v;
            for(;j<json.Length;j++)
            {
                char ch=json[j];
                if(str){if(ch=='\\')j++;else if(ch=='"')str=false;continue;}
                if(ch=='"')str=true;else if(ch=='{'||ch=='[')depth++;else if(ch=='}'||ch==']'){if(depth==0)break;depth--;}else if(ch==',' && depth==0)break;
            }
            list.Add((key,json.Substring(v,j-v)));
            if(j>=json.Length || json[j]=='}')break;
            i=j+1;
        }
        return list;
    }

    // ---- Writing ----------------------------------------------------------------------------------------------------
    public static SaveFile Capture()
    {
        ExpeditionSave.Store();
        var f=new SaveFile{savedAt=DateTime.UtcNow.ToString("o"),scene=SceneManager.GetActiveScene().name};
        f.run=CaptureRun(RunManager.Instance,f.items);
        SaveFile previous=null;
        foreach(var (key,kind) in Stores())
        {
            if(!PlayerPrefs.HasKey(key))continue;
            string value=Read(key,kind);
            if(!Readable(kind,value))
            {
                // A damaged store does not stop the save: the last good copy of it is carried over, and it stays as it is.
                previous??=File.Exists(MainPath) && Valid(SafeRead(MainPath),out var p,out _)?p:new SaveFile();
                var good=previous.prefs.FirstOrDefault(e=>e.key==key);
                if(good!=null)f.prefs.Add(good);
                Damaged++;
                continue;
            }
            f.prefs.Add(new Entry{key=key,kind=kind,value=value});
        }
        f.check=Checksum(f);
        return f;
    }
    static string Checksum(SaveFile f)
    {
        string was=f.check;f.check="";
        string body=JsonUtility.ToJson(f);f.check=was;
        uint h=2166136261;foreach(char ch in body){h^=ch;h*=16777619;}
        return h.ToString("x8");
    }
    public static bool Save(string why="")
    {
        if(!Enabled || DungeonParty.Guest || !RunManager.Instance)return false;
        try
        {
            Directory.CreateDirectory(Folder);
            var f=Capture();
            string json=JsonUtility.ToJson(f,true);
            File.WriteAllText(TempPath,json);
            // Read it back before trusting it.
            if(!Valid(File.ReadAllText(TempPath),out _,out string fault)){LastResult="save refused: "+fault;Debug.LogWarning("Save: "+LastResult);return false;}
            if(File.Exists(MainPath))File.Replace(TempPath,MainPath,BackupPath,true);
            else File.Move(TempPath,MainPath);
            Keeper.Done();Saves++;LastResult="saved"+(why!=""?" ("+why+")":"");
            return true;
        }
        catch(Exception e){LastResult="save failed: "+e.Message;Debug.LogWarning("Save: "+LastResult);return false;}
    }

    // ---- Reading ----------------------------------------------------------------------------------------------------
    public static bool Valid(string json,out SaveFile f,out string fault)
    {
        f=null;fault="";
        if(string.IsNullOrWhiteSpace(json)){fault="empty";return false;}
        if(!ValidJson(json)){fault="not readable (cut short or damaged)";return false;}
        try{f=JsonUtility.FromJson<SaveFile>(json);}catch(Exception e){fault="unreadable: "+e.Message;return false;}
        if(f==null || f.game!=Game){fault="not a Dungeon save";return false;}
        if(f.version<1 || f.version>Version){fault=$"version {f.version} is not one this game knows";return false;}
        if(f.check!=Checksum(f)){fault="checksum does not match";return false;}
        if(string.IsNullOrEmpty(f.run) || !ValidJson(f.run)){fault="campaign record damaged";return false;}
        if(Reference.Matches(f.run).Count!=f.items.Count){fault="item list does not match the campaign";return false;}
        foreach(var e in f.prefs)if(!Readable(e.kind,e.value)){fault="store "+e.key+" damaged";return false;}
        return true;
    }
    // Loads the best save there is and applies it. Returns false when there is none, or none that can be trusted.
    public static bool Load()
    {
        if(!Enabled || DungeonParty.Guest)return false;
        Loads++;
        SaveFile f=null;string fault="";
        bool anyFile=File.Exists(MainPath) || File.Exists(BackupPath);
        if(!anyFile)
        {
            // No save file at all: progression made before this milestone lives in PlayerPrefs (version 1).
            MigrateLegacy();
            return false;
        }
        if(File.Exists(MainPath) && Valid(SafeRead(MainPath),out f,out fault)){LastResult="loaded";}
        else
        {
            if(File.Exists(MainPath))Quarantine(MainPath,fault);
            if(File.Exists(BackupPath) && Valid(SafeRead(BackupPath),out f,out var bfault)){Recovered++;LastResult="loaded the backup ("+fault+")";Debug.LogWarning("Save: "+LastResult);}
            else {LastResult="no trustworthy save: starting from the stores alone";Debug.LogWarning("Save: "+LastResult);return false;}
        }
        Apply(f);
        return true;
    }
    static string SafeRead(string path){try{return File.ReadAllText(path);}catch{return "";}}
    static void Quarantine(string path,string fault)
    {
        try
        {
            string aside=path+".corrupt-"+DateTime.UtcNow.ToString("yyyyMMddHHmmss");
            File.Move(path,aside);Quarantined++;
            Debug.LogWarning($"Save: {Path.GetFileName(path)} set aside as {Path.GetFileName(aside)} ({fault})");
        }
        catch(Exception e){Debug.LogWarning("Save: could not set aside "+path+": "+e.Message);}
    }
    static void Apply(SaveFile f)
    {
        f=Migrate(f);
        // Stores fill only what is missing or unreadable: newer progress written since the save is never rolled back.
        foreach(var e in f.prefs)
        {
            bool have=PlayerPrefs.HasKey(e.key) && Readable(e.kind,Read(e.key,e.kind));
            if(!have){Write(e.key,e.kind,e.value);Restored++;}
        }
        PlayerPrefs.Save();
        ApplyRun(RunManager.Instance,f.run,f.items);
    }
    // Field-level steps from an older version of the file to this one. Version 1 never had a file, so a file is at
    // least version 2; this is where later versions add their steps (initialize new fields, carry renamed ones).
    static SaveFile Migrate(SaveFile f)
    {
        if(f.version==Version)return f;
        Migrations++;
        f.version=Version;
        return f;
    }
    // Version 1 to 2: validate what is there, keep a backup of it all, then write the first save.
    public static void MigrateLegacy()
    {
        var backup=new SaveFile{version=1,savedAt=DateTime.UtcNow.ToString("o"),scene=SceneManager.GetActiveScene().name,run="{}"};
        int damaged=0;
        foreach(var (key,kind) in Stores())
        {
            if(!PlayerPrefs.HasKey(key))continue;
            string value=Read(key,kind);
            backup.prefs.Add(new Entry{key=key,kind=kind,value=value});
            if(!Readable(kind,value)){damaged++;Debug.LogWarning("Save: legacy store "+key+" is damaged; kept as it was and in the backup");}
        }
        if(backup.prefs.Count==0){LastResult="new game: nothing to migrate";if(!OnTitle)Save("first save");return;}
        try{Directory.CreateDirectory(Folder);backup.check=Checksum(backup);File.WriteAllText(LegacyBackupPath,JsonUtility.ToJson(backup,true));}
        catch(Exception e){LastResult="legacy backup failed, nothing migrated: "+e.Message;Debug.LogWarning("Save: "+LastResult);return;}
        Migrations++;
        LastResult=MigrationReport=$"migrated from version 1: {backup.prefs.Count} stores kept, {damaged} damaged left untouched, backup written";
        Save("migration");
    }

    // ---- When ---------------------------------------------------------------------------------------------------------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if(Application.isBatchMode){Enabled=false;return;} // trials turn it on themselves, with their own folder
        Load();
        SceneManager.sceneLoaded+=(s,m)=>Keeper.Soon("scene "+s.name);
        Application.quitting+=Quit;
        var go=new GameObject("Save keeper");go.hideFlags=HideFlags.HideInHierarchy;UnityEngine.Object.DontDestroyOnLoad(go);go.AddComponent<Keeper>();
    }
    public static void Quit(){Gather();Save("closing");}
    // Spec 160: gold changed hands for something kept in a store (a fitting, a facility, a skill, a contract paid). Both are
    // written to the file together within a second, so a crash cannot keep the purchase and give the gold back, or the reverse.
    static bool OnTitle=>SceneManager.GetActiveScene().name==TitleScreen.SceneName;
    public static void Soon(string why){if(Enabled && !DungeonParty.Guest)Keeper.Soon(why);}
    public static bool Pending=>Keeper.Pending;
    // The running scene's pack, cargo and health go into RunManager first, as a scene change would.
    public static void Gather()
    {
        var rm=RunManager.Instance;
        if(!rm || DungeonParty.Guest)return;
        typeof(RunManager).GetMethod("SaveSceneState",BindingFlags.Instance|BindingFlags.NonPublic)?.Invoke(rm,null);
    }
    sealed class Keeper:MonoBehaviour
    {
        static Keeper live;static float due=-1,next;static string why="";
        void Awake(){live=this;next=Time.unscaledTime+120;}
        public static void Soon(string reason){due=Time.unscaledTime+1;why=reason;}
        public static bool Pending=>due>0;
        public static void Done()=>due=-1;
        void Update()
        {
            // The title menu is not play: nothing is written there by itself, so a first launch does not offer Continue.
            if(OnTitle){due=-1;next=Time.unscaledTime+120;return;}
            if(due>0 && Time.unscaledTime>=due){due=-1;Save(why);next=Time.unscaledTime+120;}
            if(Time.unscaledTime>=next){next=Time.unscaledTime+120;Gather();Save("autosave");}
        }
    }
}
