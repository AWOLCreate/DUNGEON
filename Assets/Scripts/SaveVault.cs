using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

// Phase X milestone 31 (sections 172-175), extended by the save overhaul of 2026-12-21 (Documentation/Save/ARCHITECTURE.md).
//
// A save file holds the campaign (RunManager's state, items named rather than referenced) and a copy of every
// progression store, with a schema version and a checksum. Since the overhaul it belongs to a COMPANY: an independent
// save with its own id, folder, revision counter, three rotating backups, transaction ledger and lifetime history.
// CompanyStore does the disk work (staging file, flush, read back, rotation, recovery); this class captures and applies.
//   Version 1: progression in PlayerPrefs only, no save file.
//   Version 2: one file, <Saves>/dungeon.save, one backup. Migrated once into a company (originals left untouched).
//   Version 3: <Saves>/Companies/<id>/company.save: companyId, revision, meta, transactions, history.
// The PlayerPrefs stores are the working copy of the active company (CompanyRuntime.Owner). For the company that owns
// them, stores fill only what is missing (newer progress written since the save is never rolled back); for any other
// company they are emptied first and written from the file.
// Saved: at once for committed events (Commit, Save), a second after ordinary changes (Soon), periodically, on scene
// changes and when the game closes. Nothing is written on the title screen by itself.
public static class SaveVault
{
    public const int Version=3;
    public const string Game="Dungeon";
    public static bool Enabled=true;
    public static string FolderOverride;
    // In the editor, saves stay inside the project (Library), so a test project never touches another's.
    // Asked for on the main thread before anything is read or written, and kept: a development build refuses to name it to the
    // worker thread that writes ordinary saves (SaveAsync), and every one of those failed there.
    static string home;
    public static string Folder=>FolderOverride ?? (home??=Application.isEditor?Path.GetFullPath(Path.Combine(Application.dataPath,"..","Library","DungeonSaves")):Path.Combine(Application.persistentDataPath,"Saves"));
    public static string LegacyPath=>Path.Combine(Folder,"dungeon.save");
    public static string MainPath=>ActiveId!=""?CompanyStore.Primary(ActiveId):LegacyPath;
    public static string BackupPath=>ActiveId!=""?CompanyStore.Backup(ActiveId,1):LegacyPath+".bak";
    public static string LegacyBackupPath=>Path.Combine(Folder,"dungeon.v1-backup.json");

    [Serializable] public sealed class Entry{public string key,kind,value;}
    [Serializable] public sealed class SaveFile
    {
        public string game=Game;public int version=Version;public string savedAt,scene;
        public string run;public List<string> items=new();public List<Entry> prefs=new();
        // Version 3
        public string companyId="";public long revision;
        public CompanyStore.CompanyMeta meta=new();
        public List<string> transactions=new();
        public CompanyHistory history=new();
        public string check;
    }
    public static string LastResult {get;private set;}=""; // what the last load or save did, for the trials and the log
    public static int Saves {get;private set;}
    public static int Loads {get;private set;}
    public static int Migrations {get;private set;}
    public static int Recovered {get;private set;}
    public static int Quarantined=>CompanyStore.SetAsideCount;
    public static int Restored {get;private set;}
    public static int Damaged {get;private set;}
    public static int Failures {get;private set;}
    public static string MigrationReport {get;private set;}="";
    // One sentence for the player when a company had to be recovered (empty otherwise).
    public static string RecoveryNote {get;private set;}="";
    // Told after every write attempt: true when it reached the disk and was checked. Drives the save insignia.
    public static event Action<bool> Written;
    public static event Action Writing;

    // ---- The active company --------------------------------------------------------------------------------------------
    public static string ActiveId {get;private set;}="";
    public static CompanyStore.CompanyMeta Meta {get;private set;}=new();
    public static CompanyHistory History {get;private set;}=new();
    static readonly List<string> committed=new();
    static readonly HashSet<string> committedSet=new();
    public const int TransactionLimit=512;
    public static bool Committed(string id)=>!string.IsNullOrEmpty(id) && committedSet.Contains(id);
    // A committed gameplay decision: applied once per id, ever, and written at once. Returns false when it already was.
    public static bool Commit(string id,Action apply,string why=null)
    {
        if(string.IsNullOrEmpty(id) || Committed(id))return false;
        apply?.Invoke();
        Remember(id);
        Gather();Save(why??id);
        return true;
    }
    // Records an id as done without applying anything (for a step that already took effect through its own path).
    public static void Remember(string id)
    {
        if(string.IsNullOrEmpty(id) || !committedSet.Add(id))return;
        committed.Add(id);
        while(committed.Count>TransactionLimit){committedSet.Remove(committed[0]);committed.RemoveAt(0);}
    }
    static void Adopt(SaveFile f)
    {
        ActiveId=f.companyId;Meta=f.meta??new CompanyStore.CompanyMeta();Meta.id=ActiveId;History=f.history??new CompanyHistory();
        committed.Clear();committedSet.Clear();foreach(var t in f.transactions??new List<string>())Remember(t);
    }
    static void Forget(){ActiveId="";Meta=new CompanyStore.CompanyMeta();History=new CompanyHistory();committed.Clear();committedSet.Clear();}

    // ---- What is saved ----------------------------------------------------------------------------------------------
    // Every progression store, by key and kind (i int, f float, s string, j json). JSON stores are checked when restored.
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
        // Overhaul audit: thief talents, the starting-armory claim (else a second free kit) and the first-steps stage.
        foreach(var e in CompanyRuntime.ExtraStores())yield return e;
    }
    // Stores() and the per-expedition keys of the expedition in progress.
    static IEnumerable<(string key,string kind)> AllStores()
    {
        foreach(var e in Stores())yield return e;
        var book=ExpeditionSave.Read();
        if(book!=null)foreach(var e in CompanyRuntime.ExpeditionKeys(book.destination,book.expedition))yield return e;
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
        // The quota rule is the game's, not the save's: a company from before a change meets the new one from its next campaign on.
        // The campaign under way keeps the quota it was given (quotaTarget).
        rm.startingQuotaTarget=RunManager.FirstQuota;rm.quotaGrowthMultiplier=RunManager.QuotaGrowth;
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
    public static string SceneLabel(string scene)
    {
        switch(scene)
        {
            case "CampScene":return "The Camp";
            case "GuildScene":return "The Guild";
            case "DungeonScene":var d=DestinationDefinition.Selected;return d?d.title:"The Ruins of Kista";
            default:return string.IsNullOrEmpty(scene)?"The Camp":scene;
        }
    }
    // The header the company list shows, from the running game.
    static void Describe(CompanyStore.CompanyMeta m,RunManager rm,string scene)
    {
        m.id=ActiveId;m.version=Version;m.lastPlayed=DateTime.UtcNow.ToString("o");
        if(string.IsNullOrEmpty(m.created))m.created=m.lastPlayed;
        m.playtime+=CompanyRuntime.TakePlaytime();
        if(rm){m.campaign=rm.cycleNumber;m.day=rm.currentDay;m.days=rm.maxDays;m.quota=rm.CurrentQuotaValue;m.quotaTarget=rm.quotaTarget;}
        m.highestCampaign=Mathf.Max(m.highestCampaign,m.campaign);History.highestCampaign=Mathf.Max(History.highestCampaign,m.highestCampaign);
        m.character=CharacterSkills.Name;
        m.party=1; // the company's own adventurer; guests' records arrive with multiplayer persistence (ARCHITECTURE.md 5)
        if(scene!=TitleScreen.SceneName)
        {
            m.location=SceneLabel(scene);
            m.inExpedition=scene=="DungeonScene";
        }
        m.status=rm && rm.IsGameOver?"Awaiting campaign resolution":rm && rm.SoloDeathPending?"Awaiting death resolution":m.inExpedition?"In expedition":m.location=="The Guild"?"At the guild":"At camp";
        m.look=PlayerPrefs.GetString(Appearance.StorageKey,"");
        m.damaged=false;m.damage="";
    }
    public static SaveFile Capture()
    {
        ExpeditionSave.Store();
        string scene=SceneManager.GetActiveScene().name;
        var f=new SaveFile{savedAt=DateTime.UtcNow.ToString("o"),scene=scene,companyId=ActiveId};
        f.run=CaptureRun(RunManager.Instance,f.items);
        SaveFile previous=null;
        foreach(var (key,kind) in AllStores())
        {
            if(!PlayerPrefs.HasKey(key))continue;
            string value=Read(key,kind);
            if(!Readable(kind,value))
            {
                // A damaged store does not stop the save: the last good copy of it is carried over, and it stays as it is.
                previous??=ActiveId!=""?CompanyStore.Read(ActiveId,out _,out _,setAside:false)??new SaveFile():new SaveFile();
                var good=previous.prefs.FirstOrDefault(e=>e.key==key);
                if(good!=null)f.prefs.Add(good);
                Damaged++;
                continue;
            }
            f.prefs.Add(new Entry{key=key,kind=kind,value=value});
        }
        Describe(Meta,RunManager.Instance,scene);
        f.meta=Meta;f.history=History;f.transactions=new List<string>(committed);
        return f;
    }
    // Version 3 seals the text itself: the hash of the file exactly as written with its check left empty. (Hashing a
    // second serialisation of the parsed object failed whenever a double such as playtime did not print back the same.)
    static string Hash(string body){uint h=2166136261;foreach(char ch in body){h^=ch;h*=16777619;}return h.ToString("x8");}
    public static string Seal(SaveFile f)
    {
        f.check="";
        string json=JsonUtility.ToJson(f,true);
        const string empty="\"check\": \"\"";
        int at=json.LastIndexOf(empty,StringComparison.Ordinal);
        f.check=Hash(json);
        return at<0?json:json.Substring(0,at)+"\"check\": \""+f.check+"\""+json.Substring(at+empty.Length);
    }
    static string Unsealed(string json,string check)
    {
        string sealedAs="\"check\": \""+check+"\"";
        int at=json.LastIndexOf(sealedAs,StringComparison.Ordinal);
        return at<0?null:json.Substring(0,at)+"\"check\": \"\""+json.Substring(at+sealedAs.Length);
    }
    static bool OnTitle=>SceneManager.GetActiveScene().name==TitleScreen.SceneName;
    // A company created on the fly when play begins without one (a test harness, the editor straight into camp).
    public const string FirstName="The First Company";
    public static string NextDefaultName()
    {
        var names=new HashSet<string>(CompanyStore.List().Select(m=>m.name),StringComparer.OrdinalIgnoreCase);
        if(!names.Contains(FirstName))return FirstName;
        for(int i=2;;i++)if(!names.Contains("Company "+i))return "Company "+i;
    }
    public static CompanyStore.Fault LastFault=>CompanyStore.LastFault;
    public static bool Save(string why="")=>Save(why,false);
    // Timings of the last write, in milliseconds (main-thread capture and serialisation; disk and check), and its size.
    public static double LastCaptureMs {get;private set;}
    public static double LastWriteMs {get;private set;}
    public static int LastBytes {get;private set;}
    public static int AsyncWrites {get;private set;}
    public static int StaleDropped {get;private set;}
    static long assigned;
    static bool Ready(bool creating)
    {
        if(!Enabled || DungeonParty.Guest || !RunManager.Instance)return false;
        if(OnTitle && !creating && ActiveId=="")return false;
        if(ActiveId=="")
        {
            // Play began without a company: it becomes one, never written over another.
            ActiveId=CompanyStore.NewId();Meta=new CompanyStore.CompanyMeta{id=ActiveId,name=NextDefaultName()};
            CompanyRuntime.Owner=ActiveId;
        }
        return true;
    }
    // The snapshot, taken whole on the main thread: a revision above every one handed out before, and its text.
    static (string id,long revision,string json) Prepare()
    {
        var clock=System.Diagnostics.Stopwatch.StartNew();
        var f=Capture();
        f.revision=Math.Max(Math.Max(CompanyStore.WrittenRevision(ActiveId),Meta.revision),assigned)+1;assigned=f.revision;f.meta.revision=f.revision;
        string json=Seal(f);
        LastCaptureMs=clock.Elapsed.TotalMilliseconds;LastBytes=json.Length;
        return (ActiveId,f.revision,json);
    }
    static (bool,string) Check(string t)=>Valid(t,out _,out var fault)?(true,""):(false,fault);
    static void Finished(string id,long revision,bool ok,string why,CompanyStore.Fault fault,string faultText)
    {
        if(!ok)
        {
            if(fault==CompanyStore.Fault.Stale){StaleDropped++;Written?.Invoke(true);return;} // a newer save already stands
            Failures++;LastResult="save failed: "+faultText;Debug.LogWarning("Save: "+LastResult);Written?.Invoke(false);return;
        }
        if(id==ActiveId)
        {
            Meta.revision=Math.Max(Meta.revision,revision);
            CompanyStore.WriteMeta(ActiveId,Meta);
            if(CompanyStore.Account.lastCompany!=ActiveId){CompanyStore.Account.lastCompany=ActiveId;CompanyStore.SaveProfile();}
            if(CompanyRuntime.Owner!=ActiveId)CompanyRuntime.Owner=ActiveId;
        }
        Saves++;LastResult="saved"+(why!=""?" ("+why+")":"");
        Written?.Invoke(true);
    }
    static bool Save(string why,bool creating)
    {
        Flush(); // a background write still running lands first; this one is newer
        if(!Ready(creating))return false;
        try
        {
            Writing?.Invoke();
            Keeper.Done();
            var (id,revision,json)=Prepare();
            var clock=System.Diagnostics.Stopwatch.StartNew();
            bool ok=CompanyStore.Write(id,revision,json,Check);
            LastWriteMs=clock.Elapsed.TotalMilliseconds;
            Finished(id,revision,ok,why,CompanyStore.LastFault,CompanyStore.LastFaultText);
            return ok;
        }
        catch(Exception e){Failures++;LastResult="save failed: "+e.Message;Debug.LogWarning("Save: "+LastResult);Written?.Invoke(false);return false;}
    }
    // Ordinary and periodic saves (spec 8): the snapshot is taken now, on the main thread; the disk write and its check run
    // on a worker thread. One write at a time; a request made while one is running is folded into a single follow-up, and
    // an older snapshot can never land after a newer one (CompanyStore refuses a revision that is not newer).
    static System.Threading.Tasks.Task<(bool ok,CompanyStore.Fault fault,string text,double ms)> inFlight;
    static (string id,long revision,string why) flying;
    static string queued;
    public static bool InFlight=>inFlight!=null;
    public static void SaveAsync(string why)
    {
        if(inFlight!=null){queued=why;return;}
        if(!Ready(false))return;
        try
        {
            Writing?.Invoke();
            Keeper.Done();
            var (id,revision,json)=Prepare();
            flying=(id,revision,why);AsyncWrites++;
            inFlight=System.Threading.Tasks.Task.Run(()=>
            {
                var clock=System.Diagnostics.Stopwatch.StartNew();
                bool ok=CompanyStore.Write(id,revision,json,Check);
                return (ok,CompanyStore.LastFault,CompanyStore.LastFaultText,clock.Elapsed.TotalMilliseconds);
            });
        }
        catch(Exception e){Failures++;LastResult="save failed: "+e.Message;Debug.LogWarning("Save: "+LastResult);Written?.Invoke(false);}
    }
    // Main thread, every frame: hands a finished background write its result, then starts the folded follow-up.
    static void Pump()
    {
        if(inFlight==null || !inFlight.IsCompleted)return;
        var t=inFlight;inFlight=null;
        if(t.IsFaulted){Failures++;LastResult="save failed: "+t.Exception?.GetBaseException().Message;Written?.Invoke(false);}
        else{var r=t.Result;LastWriteMs=r.ms;Finished(flying.id,flying.revision,r.ok,flying.why,r.fault,r.text);}
        if(queued!=null){var w=queued;queued=null;SaveAsync(w);}
    }
    // Waits for a background write still running (before leaving, closing, or switching company).
    public static void Flush(){if(inFlight!=null){try{inFlight.Wait(10000);}catch{}Pump();}queued=null;}

    // ---- Reading ----------------------------------------------------------------------------------------------------
    public static bool Valid(string json,out SaveFile f,out string fault)
    {
        f=null;fault="";
        if(string.IsNullOrWhiteSpace(json)){fault="empty";return false;}
        if(!ValidJson(json)){fault="not readable (cut short or damaged)";return false;}
        try{f=JsonUtility.FromJson<SaveFile>(json);}catch(Exception e){fault="unreadable: "+e.Message;return false;}
        if(f==null || f.game!=Game){fault="not a Dungeon save";return false;}
        if(f.version<1 || f.version>Version){fault=$"version {f.version} is not one this game knows";return false;}
        if(f.check!=ChecksumAs(json,f)){fault="checksum does not match";return false;}
        if(string.IsNullOrEmpty(f.run) || !ValidJson(f.run)){fault="campaign record damaged";return false;}
        if(Reference.Matches(f.run).Count!=f.items.Count){fault="item list does not match the campaign";return false;}
        foreach(var e in f.prefs)if(!Readable(e.kind,e.value)){fault="store "+e.key+" damaged";return false;}
        if(f.version>=3 && !CompanyStore.ValidId(f.companyId)){fault="no company id";return false;}
        return true;
    }
    // A version 2 file was checksummed without the version 3 fields: check it as it was written.
    static string ChecksumAs(string json,SaveFile f)
    {
        if(f.version>=3){var text=Unsealed(json,f.check??"");return text==null?"":Hash(text);}
        var v2=JsonUtility.FromJson<V2>(json);
        string was=v2.check;v2.check="";string body=JsonUtility.ToJson(v2);v2.check=was;
        uint h=2166136261;foreach(char ch in body){h^=ch;h*=16777619;}
        return h.ToString("x8");
    }
    [Serializable] sealed class V2{public string game=Game;public int version;public string savedAt,scene;public string run;public List<string> items=new();public List<Entry> prefs=new();public string check;}

    // Reloads the active company from disk (the newest valid copy). False when there is none that can be trusted.
    public static bool Load()
    {
        if(!Enabled || DungeonParty.Guest)return false;
        Loads++;
        if(ActiveId=="")
        {
            if(!Directory.Exists(CompanyStore.CompaniesFolder) && !File.Exists(LegacyPath) && !File.Exists(LegacyPath+".bak")){MigrateLegacy();return false;}
            ImportLegacy();
            string last=CompanyStore.Account.lastCompany;
            return CompanyStore.Exists(last) && Activate(last);
        }
        return Activate(ActiveId);
    }
    // Makes a company the one in play: its file applied, its stores the working copy. Only from the title (or a trial).
    public static bool Activate(string id)
    {
        Flush();
        RecoveryNote="";
        if(!CompanyStore.ValidId(id)){LastResult="no such company";return false;}
        var f=CompanyStore.Read(id,out var from,out var lost);
        if(f==null)
        {
            LastResult="no trustworthy save for this company";Debug.LogWarning("Save: "+LastResult+" ("+string.Join("; ",lost)+")");
            var m=CompanyStore.ReadMeta(id)??new CompanyStore.CompanyMeta{id=id,name="Unnamed company"};
            m.damaged=true;m.status="Damaged";m.damage="Every copy of this company's save is damaged. The damaged files were kept for repair; nothing was replaced.";
            CompanyStore.WriteMeta(id,m);
            RecoveryNote=m.damage;
            return false;
        }
        if(lost.Count>0 || from!=CompanyStore.Primary(id))
        {
            Recovered++;
            string when=DateTime.TryParse(f.savedAt,null,System.Globalization.DateTimeStyles.RoundtripKind,out var t)?t.ToLocalTime().ToString("MMM d, HH:mm"):"an earlier save";
            RecoveryNote=$"The latest save of {f.meta?.name} was damaged, so its backup from {when} was restored. Anything done after that could not be recovered.";
            LastResult="loaded the backup ("+string.Join("; ",lost)+")";Debug.LogWarning("Save: "+LastResult);
        }
        else LastResult="loaded";
        Apply(f,id);
        if(CompanyStore.Account.lastCompany!=id){CompanyStore.Account.lastCompany=id;CompanyStore.SaveProfile();}
        // A recovered company is written back at once, so the restored copy becomes the primary again.
        if(Recovered>0 && RecoveryNote!=""){string said=LastResult;Save("recovered",true);LastResult=said;}
        return true;
    }
    static void Apply(SaveFile f,string id)
    {
        f=Migrate(f,id);
        bool own=CompanyRuntime.Owner==id;
        if(!own)
        {
            // Another company's stores are in PlayerPrefs (or none): empty everything, then write this one's verbatim.
            CompanyRuntime.Unload();
            foreach(var e in f.prefs){Write(e.key,e.kind,e.value);Restored++;}
            CompanyRuntime.Reread();
        }
        else
        {
            // Stores fill only what is missing or unreadable: newer progress written since the save is never rolled back.
            foreach(var e in f.prefs)
            {
                bool have=PlayerPrefs.HasKey(e.key) && Readable(e.kind,Read(e.key,e.kind));
                if(!have){Write(e.key,e.kind,e.value);Restored++;}
            }
        }
        CompanyRuntime.Owner=id;
        PlayerPrefs.Save();
        Adopt(f);
        if(!RunManager.Instance)new GameObject(nameof(RunManager)).AddComponent<RunManager>();
        ApplyRun(RunManager.Instance,f.run,f.items);
    }
    // Field-level steps from an older version of the file to this one.
    static SaveFile Migrate(SaveFile f,string id)
    {
        if(f.version==Version)return f;
        Migrations++;
        if(f.version<3)
        {
            f.companyId=id;f.revision=Math.Max(1,f.revision);
            f.meta??=new CompanyStore.CompanyMeta();f.meta.id=id;
            if(string.IsNullOrEmpty(f.meta.name))f.meta.name=FirstName;
            if(string.IsNullOrEmpty(f.meta.created))f.meta.created=f.savedAt??DateTime.UtcNow.ToString("o");
            f.transactions??=new List<string>();f.history??=new CompanyHistory();
        }
        f.version=Version;
        return f;
    }

    // ---- Companies ------------------------------------------------------------------------------------------------------
    // A new company: everything of the one before is let go of, a bare campaign begins, and the first save is written
    // and read back before play starts. A creation that cannot be verified is undone (nothing half-made is left listed).
    public static bool CreateCompany(string name,string difficulty,out string problem)
    {
        problem=CompanyStore.NameProblem(name);
        if(problem!="")return false;
        if(!Enabled){problem="Saving is turned off.";return false;}
        if(ActiveId!="" && !OnTitle){Gather();Save("leaving for a new company");}
        CompanyRuntime.Unload();
        Forget();
        ActiveId=CompanyStore.NewId();
        Meta=new CompanyStore.CompanyMeta{id=ActiveId,name=CompanyStore.CleanName(name),difficulty=difficulty??"",created=DateTime.UtcNow.ToString("o")};
        CompanyRuntime.Owner=ActiveId;
        CompanyStore.Account.companiesCreated++;
        if(!Save("company created",true) || CompanyStore.Read(ActiveId,out _,out _,setAside:false)==null)
        {
            problem=CompanyStore.LastFault==CompanyStore.Fault.Storage?"There is not enough free disk space to create a company.":"The company could not be saved. Nothing was created.";
            try{if(Directory.Exists(CompanyStore.Folder(ActiveId)))Directory.Delete(CompanyStore.Folder(ActiveId),true);}catch{}
            Forget();CompanyRuntime.Owner="";
            return false;
        }
        CompanyStore.SaveProfile();
        return true;
    }
    public static bool Rename(string id,string name,out string problem)
    {
        problem=CompanyStore.NameProblem(name,id);
        if(problem!="")return false;
        string clean=CompanyStore.CleanName(name);
        if(id==ActiveId){Meta.name=clean;if(!OnTitle){Gather();}return Save("renamed",true)||Fail(out problem);}
        // Not in play: rewrite its newest file with the new name, through the same checked path.
        var f=CompanyStore.Read(id,out _,out _);
        if(f==null){problem="That company's save could not be read.";return false;}
        f.meta.name=clean;f.revision=Math.Max(f.revision,CompanyStore.WrittenRevision(id))+1;f.meta.revision=f.revision;
        if(!CompanyStore.Write(id,f.revision,Seal(f),t=>Valid(t,out _,out var fault)?(true,""):(false,fault)))return Fail(out problem);
        CompanyStore.WriteMeta(id,f.meta);
        return true;
    }
    static bool Fail(out string problem){problem="The new name could not be saved.";return false;}
    public static bool DeleteCompany(string id)
    {
        if(id==ActiveId){CompanyRuntime.Unload();Forget();}
        return CompanyStore.Delete(id);
    }
    // Back to the title with no company in play (the stores stay, owned, until another company is activated).
    public static void Suspend(){Flush();Keeper.Done();ActiveId="";}

    // ---- Legacy -----------------------------------------------------------------------------------------------------
    // Version 2 to 3: the single save becomes a company. A verified copy of every legacy file is made first; the
    // originals are never changed or deleted; the import is recorded by the file's hash, so it never happens twice.
    public static bool ImportLegacy()
    {
        string[] legacy={LegacyPath,LegacyPath+".bak"};
        string source=legacy.FirstOrDefault(p=>File.Exists(p) && Valid(SafeRead(p),out _,out _));
        if(source==null)
        {
            if(legacy.Any(File.Exists))MigrationReport="The old save could not be read; it was left untouched.";
            return false;
        }
        string hash=CompanyStore.Hash(source);
        if(CompanyStore.Account.legacyImported.Contains(hash))return false;
        // The copy first, checked byte for byte.
        string copy=Path.Combine(Folder,"migration-"+DateTime.UtcNow.ToString("yyyyMMddHHmmss"));
        try
        {
            Directory.CreateDirectory(copy);
            var lines=new List<string>();
            foreach(var file in Directory.GetFiles(Folder).Where(p=>Path.GetFileName(p).StartsWith("dungeon.")))
            {
                string to=Path.Combine(copy,Path.GetFileName(file));
                File.Copy(file,to,false);
                string a=CompanyStore.Hash(file),b=CompanyStore.Hash(to);
                if(a!=b)throw new IOException("copy of "+Path.GetFileName(file)+" does not match");
                lines.Add(a+"  "+Path.GetFileName(file));
            }
            File.WriteAllLines(Path.Combine(copy,"SHA256SUMS.txt"),lines);
        }
        catch(Exception e){MigrationReport="Migration postponed: the backup of the old save could not be verified ("+e.Message+"). Nothing was changed.";Debug.LogWarning("Save: "+MigrationReport);return false;}
        Valid(SafeRead(source),out var f,out _);
        string id=CompanyStore.NewId();
        // The stores in PlayerPrefs are this save's own working copy: the new company owns them.
        CompanyRuntime.Owner=id;
        Apply(f,id);
        ActiveId=id;Meta.name=NextDefaultName();
        Migrations++;
        if(!Save("migrated from the single save",true))
        {
            MigrationReport="Migration failed while writing the company; the old save is untouched and will be tried again.";
            try{Directory.Delete(CompanyStore.Folder(id),true);}catch{}
            Forget();return false;
        }
        CompanyStore.Account.legacyImported.Add(hash);CompanyStore.Account.lastCompany=id;CompanyStore.SaveProfile();
        LastResult=MigrationReport=$"Your save was moved into the company \"{Meta.name}\". The original files were kept, with a checked copy in {Path.GetFileName(copy)}.";
        Debug.Log("Save: "+MigrationReport);
        return true;
    }
    static string SafeRead(string path){try{return File.ReadAllText(path);}catch{return "";}}
    // Version 1 to 3: progression kept only in PlayerPrefs. Validate what is there, keep a backup of it all, then the
    // first company is written from it.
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
        try{Directory.CreateDirectory(Folder);File.WriteAllText(LegacyBackupPath,Seal(backup));}
        catch(Exception e){LastResult="legacy backup failed, nothing migrated: "+e.Message;Debug.LogWarning("Save: "+LastResult);return;}
        Migrations++;
        LastResult=MigrationReport=$"migrated from version 1: {backup.prefs.Count} stores kept, {damaged} damaged left untouched, backup written";
        Save("migration",true);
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
    public static void Quit(){if(OnTitle)return;Gather();Save("closing");}
    public static void Soon(string why){if(Enabled && !DungeonParty.Guest)Keeper.Soon(why);}
    public static bool Pending=>Keeper.Pending;
    public static void CancelPending()=>Keeper.Done();
    public static float AutosaveInterval=30;
    // The running scene's pack, cargo and health go into RunManager first, as a scene change would.
    public static void Gather()
    {
        var rm=RunManager.Instance;
        if(!rm || DungeonParty.Guest)return;
        typeof(RunManager).GetMethod("SaveSceneState",BindingFlags.Instance|BindingFlags.NonPublic)?.Invoke(rm,null);
    }
    sealed class Keeper:MonoBehaviour
    {
        static float due=-1,next;static string why="";
        void Awake(){next=Time.unscaledTime+AutosaveInterval;}
        public static void Soon(string reason){due=Time.unscaledTime+1;why=reason;}
        public static bool Pending=>due>0;
        public static void Done()=>due=-1;
        void Update()
        {
            // The title menu is not play: nothing is written there by itself.
            if(OnTitle || ActiveId=="" && !Application.isEditor && !TitleScreen.Harness()){due=-1;next=Time.unscaledTime+AutosaveInterval;return;}
            Pump();
            // Batched and periodic saves write on a worker thread; critical ones (overnight, death, campaign, leaving) are
            // written at once through Save.
            if(due>0 && Time.unscaledTime>=due){due=-1;SaveAsync(why);next=Time.unscaledTime+AutosaveInterval;}
            if(Time.unscaledTime>=next){next=Time.unscaledTime+AutosaveInterval;Gather();SaveAsync("autosave");}
        }
    }
}
