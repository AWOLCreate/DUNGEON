using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Save overhaul trial, milestones 1-2 (spec tests A, H, I, L and the company rules of sections 4 and 18-19), in Play Mode
// at the camp, against a save folder of its own. Disposable companies only.
//   -executeMethod CompanyCheck.Run   prints "COMPANY results N checks, M failures"
[InitializeOnLoad]
public static class CompanyCheck
{
    const string Key="Dungeon.CompanyCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static CompanyCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("COMPANY FAIL "+what);}else Debug.Log("COMPANY ok "+what);}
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
        CompanyStore.FailAt=null;ExpeditionSave.Persist=true;
        SaveVault.Enabled=false;SaveVault.FolderOverride=null;
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"COMPANY results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static object Field(object o,string name)=>o.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public)?.GetValue(o);
    static void SetField(object o,string name,object v)=>o.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public)?.SetValue(o,v);
    static int Gold=>(int)Field(RunManager.Instance,"savedGold");
    static int Rep=>PlayerPrefs.GetInt(GuildStanding.StorageKey+".Reputation",0);
    static string CampKey=>CampWorks.StorageKey+".Level."+CampWorks.Facilities[0].id;
    static string Look=>PlayerPrefs.GetString(Appearance.StorageKey,"");
    static string Skills=>PlayerPrefs.GetString(CharacterSkills.StorageKey,"");
    static long Rev(string path){if(!File.Exists(path))return -1;return SaveVault.Valid(File.ReadAllText(path),out var f,out _)?f.revision:-2;}
    // Sets a whole company's worth of distinct progress (spec test A list).
    static void Shape(int cycle,int gold,int rep,int camp,string name,string look,string dest,string exp,int tier)
    {
        var rm=RunManager.Instance;rm.cycleNumber=cycle;rm.currentDay=2;SetField(rm,"savedGold",gold);var bag=DungeonParty.Local<Inventory>();if(bag)bag.gold=gold; // the live pack is what a save gathersSetField(rm,"currentQuotaValue",cycle*10);
        PlayerPrefs.SetInt(GuildStanding.StorageKey+".Reputation",rep);GuildStanding.ResetStanding();PlayerPrefs.SetInt(GuildStanding.StorageKey+".Reputation",rep);
        PlayerPrefs.SetInt(CampKey,camp);CampWorks.Reload();
        CharacterSkills.Rename(name,out _);
        PlayerPrefs.SetString(Appearance.StorageKey,look);
        // An expedition in progress with its own tier record (per-expedition dynamic key).
        PlayerPrefs.SetString(ExpeditionSave.StorageKey,$"{{\"version\":1,\"destination\":\"{dest}\",\"expedition\":\"{exp}\",\"day\":1,\"seed\":5}}");
        PlayerPrefs.SetInt($"{ExpeditionDifficulty.StorageKey}.{dest}.{exp}",tier);
        PlayerPrefs.Save();
    }
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<Inventory>(),90f))yield return null;
        foreach(var _ in TrialWait.Seconds(.7f))yield return null;
        string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Library","CompanyCheck"));
        if(Directory.Exists(folder))Directory.Delete(folder,true);
        Directory.CreateDirectory(folder);
        SaveVault.FolderOverride=folder;SaveVault.Enabled=true;CompanyStore.ForgetProfile();CompanyStore.ForgetRevisions();
        ExpeditionSave.Persist=false; // the camp would close an expedition record; the trial keeps one open as if underground
        SaveVault.Suspend();CompanyRuntime.Owner="";

        // ---- Test L: a version 2 single save (the person's format before the overhaul) becomes a company. ----
        var rm=RunManager.Instance;rm.currentDay=2;rm.cycleNumber=4;
        PlayerPrefs.SetInt(GuildStanding.StorageKey+".Reputation",345);
        var v2=LegacyV2(rm);
        File.WriteAllText(SaveVault.LegacyPath,v2);File.WriteAllText(SaveVault.LegacyPath+".bak",v2);
        string legacyHash=CompanyStore.Hash(SaveVault.LegacyPath);
        rm.currentDay=1;rm.cycleNumber=1;
        Ok(SaveVault.Load(),$"the old single save is imported ({SaveVault.MigrationReport})");
        var list=CompanyStore.List();
        Ok(list.Count==1 && list[0].name==SaveVault.FirstName && list[0].campaign==4 && list[0].day==2,$"into one company named \"{list.FirstOrDefault()?.name}\" at campaign {list.FirstOrDefault()?.campaign}, day {list.FirstOrDefault()?.day}");
        Ok(RunManager.Instance.cycleNumber==4 && RunManager.Instance.currentDay==2 && Rep==345,"its campaign and stores are the company's");
        var copy=Directory.GetDirectories(folder,"migration-*").FirstOrDefault();
        Ok(copy!=null && File.Exists(Path.Combine(copy,"SHA256SUMS.txt")) && File.Exists(Path.Combine(copy,"dungeon.save")) && CompanyStore.Hash(Path.Combine(copy,"dungeon.save"))==legacyHash,"a verified copy of every old file was made first");
        Ok(File.Exists(SaveVault.LegacyPath) && CompanyStore.Hash(SaveVault.LegacyPath)==legacyHash,"the original save is untouched");
        string migrated=SaveVault.ActiveId;
        SaveVault.Suspend();CompanyStore.ForgetProfile();
        SaveVault.Load();SaveVault.Suspend();SaveVault.Load();
        Ok(CompanyStore.List().Count==1 && SaveVault.ActiveId==migrated,"importing again changes nothing (no second company, no doubled progress)");

        // ---- Section 18: one primary, three rotating verified backups, increasing revisions. ----
        string id=SaveVault.ActiveId;
        for(int i=0;i<5;i++){RunManager.Instance.currentDay=1+i%3;SaveVault.Save("rotation "+i);}
        long p=Rev(CompanyStore.Primary(id)),b1=Rev(CompanyStore.Backup(id,1)),b2=Rev(CompanyStore.Backup(id,2)),b3=Rev(CompanyStore.Backup(id,3));
        Ok(p>b1 && b1>b2 && b2>b3 && b3>0 && !File.Exists(CompanyStore.Backup(id,4)),$"primary and three backups, each valid, newest first (revisions {p}, {b1}, {b2}, {b3})");
        Ok(!CompanyStore.Write(id,p-1,File.ReadAllText(CompanyStore.Primary(id)),_=>(true,"")) && CompanyStore.LastFault==CompanyStore.Fault.Stale && Rev(CompanyStore.Primary(id))==p,"an older snapshot can never overwrite a newer save");

        // ---- Test H: a write cut short at each step leaves the newest consistent save. ----
        foreach(var step in new[]{"temp","partial","validate","rotate","replace"})
        {
            RunManager.Instance.currentDay=2;SaveVault.Save("good before "+step);long before=Rev(CompanyStore.Primary(id));
            RunManager.Instance.currentDay=3;
            CompanyStore.FailAt=step;
            bool wrote=SaveVault.Save("interrupted "+step);
            CompanyStore.FailAt=null;
            CompanyStore.ForgetRevisions();
            RunManager.Instance.currentDay=1;
            bool loaded=SaveVault.Activate(id);
            long after=Rev(CompanyStore.Primary(id));
            // Cut before the new file was complete: the last save stands. Cut after it was complete: the new one is taken.
            bool complete=step=="validate" || step=="rotate" || step=="replace";
            Ok(!wrote && loaded && after>=before && RunManager.Instance.currentDay==(complete?3:2) && !File.Exists(CompanyStore.Temp(id)),
               $"cut at '{step}': not reported as saved, and the company loads at day {RunManager.Instance.currentDay} (revision {before} -> {after})");
        }

        // ---- Test I: damage. ----
        SaveVault.Save("before damage");RunManager.Instance.currentDay=2;SaveVault.Save("newest");
        long newest=Rev(CompanyStore.Primary(id)),older=Rev(CompanyStore.Backup(id,1));
        string good=File.ReadAllText(CompanyStore.Primary(id));
        File.WriteAllText(CompanyStore.Primary(id),good.Substring(0,good.Length/2));
        CompanyStore.ForgetRevisions();
        Ok(SaveVault.Activate(id) && SaveVault.Meta.revision>=older && SaveVault.RecoveryNote!="",$"a damaged primary falls back to the newest backup and says so: \"{SaveVault.RecoveryNote}\"");
        Ok(Directory.GetFiles(CompanyStore.Folder(id),"company.save.corrupt-*").Length>=1,"the damaged file is kept for diagnosis");
        foreach(var path in new[]{CompanyStore.Primary(id),CompanyStore.Backup(id,1),CompanyStore.Backup(id,2)})File.WriteAllText(path,"{\"game\":\"Dungeon\",\"version\":3,\"run\":\"{");
        CompanyStore.ForgetRevisions();
        Ok(SaveVault.Activate(id) && Rev(CompanyStore.Primary(id))>0,"with the primary and two backups damaged, the third backup is used");
        int companies=CompanyStore.List().Count;
        foreach(var path in CompanyStore.Candidates(id).ToList())if(File.Exists(path))File.WriteAllText(path,"garbage");
        CompanyStore.ForgetRevisions();
        Ok(!SaveVault.Activate(id) && SaveVault.RecoveryNote!="","with every copy damaged, loading fails and the player is told: \""+SaveVault.RecoveryNote+"\"");
        var dm=CompanyStore.List().FirstOrDefault(m=>m.id==id);
        Ok(CompanyStore.List().Count==companies && dm!=null && dm.damaged && Directory.GetFiles(CompanyStore.Folder(id),"*.corrupt-*").Length>=4,"no empty company replaces it; it is listed as damaged and every damaged file is kept");

        // ---- Section 4: names. ----
        SaveVault.Suspend();
        Ok(CompanyStore.NameProblem("")!="" && CompanyStore.NameProblem("x")!="","a name needs at least two letters");
        Ok(CompanyStore.CleanName("  The\tFallen\n<b>Order</b>  ").All(c=>!char.IsControl(c) && c!=(char)60) && CompanyStore.CleanName("  The  Fallen ").Length==10,"control characters and markup are stripped: \""+CompanyStore.CleanName("  The\tFallen\n<b>Order</b>  ")+"\"");
        Ok(CompanyStore.CleanName(new string('A',60)).Length==CompanyStore.NameMax,"long names are cut to "+CompanyStore.NameMax);
        Ok(CompanyStore.NameProblem("../../Windows")=="" && SaveVault.CreateCompany("../../Windows",null,out _) && Directory.Exists(CompanyStore.Folder(SaveVault.ActiveId)) && !Directory.Exists(Path.Combine(folder,"..","..","Windows")),"a name is never a path: the folder is the company's id");
        string pathy=SaveVault.ActiveId;
        Ok(!SaveVault.CreateCompany("../../windows",null,out var dup) && dup!="","a duplicate name is refused: "+dup);

        // ---- Section 4: an interrupted creation leaves nothing behind. ----
        int before2=CompanyStore.List().Count;
        CompanyStore.FailAt="temp";
        Ok(!SaveVault.CreateCompany("Half Made",null,out var half) && CompanyStore.List().Count==before2 && SaveVault.ActiveId=="","a creation that cannot be saved is undone: "+half);
        CompanyStore.FailAt=null;

        // ---- Test A: two companies, everything different, switched back and forth. ----
        Ok(SaveVault.CreateCompany("The Fallen Order",null,out var e1),"company A created "+e1);
        string a=SaveVault.ActiveId;
        Shape(5,700,410,2,"Aldric","{\"lookA\":1}","kista","expA",2);
        SaveVault.Save("A");
        Ok(SaveVault.CreateCompany("Ashen Lantern",null,out var e2),"company B created "+e2);
        string b=SaveVault.ActiveId;
        Ok(RunManager.Instance.cycleNumber==1 && Gold==0 && Rep==0 && PlayerPrefs.GetInt(CampKey,0)==0 && Look=="" && !PlayerPrefs.HasKey($"{ExpeditionDifficulty.StorageKey}.kista.expA") && CharacterSkills.Name!="Aldric",
           $"a new company starts with nothing of the other (campaign {RunManager.Instance.cycleNumber}, gold {Gold}, reputation {Rep}, name {CharacterSkills.Name}, camp {PlayerPrefs.GetInt(CampKey,0)}, look \"{Look}\", expA {PlayerPrefs.HasKey($"{ExpeditionDifficulty.StorageKey}.kista.expA")})");
        Shape(2,90,15,0,"Bryn","{\"lookB\":1}","kista","expB",0);
        SaveVault.Save("B");
        bool clean=true;string trace="";
        for(int round=0;round<3;round++)
        {
            SaveVault.Suspend();Ok(SaveVault.Activate(a),"switch to A, round "+round);
            bool okA=RunManager.Instance.cycleNumber==5 && Gold==700 && Rep==410 && PlayerPrefs.GetInt(CampKey,0)==2 && CharacterSkills.Name=="Aldric" && Look=="{\"lookA\":1}"
                && PlayerPrefs.GetInt($"{ExpeditionDifficulty.StorageKey}.kista.expA",-1)==2 && !PlayerPrefs.HasKey($"{ExpeditionDifficulty.StorageKey}.kista.expB");
            SaveVault.Suspend();Ok(SaveVault.Activate(b),"switch to B, round "+round);
            bool okB=RunManager.Instance.cycleNumber==2 && Gold==90 && Rep==15 && PlayerPrefs.GetInt(CampKey,0)==0 && CharacterSkills.Name=="Bryn" && Look=="{\"lookB\":1}"
                && PlayerPrefs.GetInt($"{ExpeditionDifficulty.StorageKey}.kista.expB",-1)==0 && !PlayerPrefs.HasKey($"{ExpeditionDifficulty.StorageKey}.kista.expA");
            if(!okA || !okB){clean=false;trace+=$" round {round}: A {okA}, B {okB};";}
            if(!okA && round==0){SaveVault.Suspend();SaveVault.Activate(a);trace+=$" [A: campaign {RunManager.Instance.cycleNumber}, gold {Gold}, rep {Rep}, camp {PlayerPrefs.GetInt(CampKey,0)}, name {CharacterSkills.Name}, look {Look}, expA {PlayerPrefs.GetInt($"{ExpeditionDifficulty.StorageKey}.kista.expA",-1)}, expB {PlayerPrefs.HasKey($"{ExpeditionDifficulty.StorageKey}.kista.expB")}]";SaveVault.Suspend();SaveVault.Activate(b);}
        }
        Ok(clean,"three round trips: campaign, gold, reputation, camp, character, appearance and expedition records never cross"+trace);
        Ok(CompanyRuntime.UnloadMisses.Count==0,"every unload step was found ("+string.Join(", ",CompanyRuntime.UnloadMisses)+")");

        // ---- Section 18: transactions. ----
        int applied=0;
        Ok(SaveVault.Commit("trial:once",()=>applied++) && !SaveVault.Commit("trial:once",()=>applied++) && applied==1,"a committed transaction applies once");
        SaveVault.Suspend();SaveVault.Activate(b);
        Ok(!SaveVault.Commit("trial:once",()=>applied++) && applied==1,"and still once after the company is loaded again");
        SaveVault.Suspend();SaveVault.Activate(a);
        Ok(!SaveVault.Committed("trial:once"),"another company's transactions are its own");

        // ---- Rename and delete. ----
        Ok(SaveVault.Rename(b,"Ashen Lanterns",out _) && CompanyStore.List().First(m=>m.id==b).name=="Ashen Lanterns","a company not in play can be renamed");
        SaveVault.Suspend();SaveVault.Activate(b);
        Ok(SaveVault.Meta.name=="Ashen Lanterns","and the name is in its save");
        int n=CompanyStore.List().Count;
        Ok(SaveVault.DeleteCompany(pathy) && CompanyStore.List().Count==n-1 && Directory.GetDirectories(Path.Combine(CompanyStore.CompaniesFolder,".deleted")).Length==1,"a deleted company is moved aside, not erased");
        // ---- Account data stays out of companies. ----
        Ok(!SaveVault.Stores().Any(s=>s.key.StartsWith(GameSettings.StorageKey) || s.key.StartsWith("Dungeon.Controls") || s.key.StartsWith("Mix.")),"settings, controls and audio are account-wide, never in a company");
        Ok(CompanyStore.Account.lastCompany==b,"the profile remembers the last company played");

        // ---- Test J: background writes. Snapshots are taken in order; an older one never lands after a newer one. ----
        long startRev=SaveVault.Meta.revision;int writes=SaveVault.AsyncWrites;
        for(int i=1;i<=5;i++){RunManager.Instance.currentDay=i%3+1;SaveVault.SaveAsync("burst "+i);}
        int dayAsked=RunManager.Instance.currentDay;
        SaveVault.Flush();          // the first write lands; the four asked for meanwhile fold into one follow-up
        SaveVault.Flush();          // which lands too
        var landed=CompanyStore.Read(b,out _,out _);
        Ok(!SaveVault.InFlight && SaveVault.AsyncWrites-writes<=2 && landed!=null && landed.revision>startRev && SaveVault.Meta.revision==landed.revision && landed.run.Contains($"\"currentDay\":{dayAsked}"),
           $"five quick saves become {SaveVault.AsyncWrites-writes} background write(s); the newest (day {dayAsked}, revision {landed?.revision}) is what stands");

        // ---- Test K: a large company. Timings are measured, not assumed. ----
        var h=SaveVault.History;
        for(int i=0;i<200;i++)h.Campaign(new CompanyHistory.CampaignEntry{attempt=1,campaign=i+1,won=i%5!=0,quota=100+i*40,turnedIn=90+i*41,day=3});
        for(int i=0;i<400;i++)h.Kill("Species "+i);
        var bag=(List<LootItemData>)typeof(RunManager).GetField("savedItems",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(RunManager.Instance);
        for(int i=0;i<300;i++)bag.Add(new LootItemData("Trial Relic "+i,10+i,1f));
        for(int i=0;i<500;i++)SaveVault.Remember("trial:big:"+i);
        var clock=System.Diagnostics.Stopwatch.StartNew();
        bool bigSaved=SaveVault.Save("large company");
        double whole=clock.Elapsed.TotalMilliseconds;
        double capture=SaveVault.LastCaptureMs,disk=SaveVault.LastWriteMs;int bytes=SaveVault.LastBytes;
        SaveVault.Suspend();CompanyStore.ForgetRevisions();
        clock.Restart();bool bigLoaded=SaveVault.Activate(b);double load=clock.Elapsed.TotalMilliseconds;
        Ok(bigSaved && bigLoaded && SaveVault.History.campaigns.Count==200 && SaveVault.History.killsBy.Count>=400,
           $"a large company (200 campaigns, 400 species, 300 items, 500 transactions; {bytes/1024} KB) saves and loads: capture {capture:0.0} ms on the main thread, disk and check {disk:0.0} ms, whole save {whole:0.0} ms, load {load:0.0} ms");
        Debug.Log($"COMPANY perf large company: {bytes} bytes; capture {capture:0.00} ms; write+verify {disk:0.00} ms; sync save {whole:0.00} ms; load {load:0.00} ms");
        SaveVault.Suspend();
    }
    // A version 2 save as the game wrote it before the overhaul (fields and checksum of that version).
    [Serializable] sealed class V2{public string game="Dungeon";public int version=2;public string savedAt,scene;public string run;public List<string> items=new();public List<SaveVault.Entry> prefs=new();public string check;}
    static string LegacyV2(RunManager rm)
    {
        var f=new V2{savedAt=DateTime.UtcNow.ToString("o"),scene="CampScene"};
        f.run=SaveVault.CaptureRun(rm,f.items);
        f.prefs.Add(new SaveVault.Entry{key=GuildStanding.StorageKey+".Reputation",kind="i",value="345"});
        f.check="";string body=JsonUtility.ToJson(f);uint h=2166136261;foreach(char ch in body){h^=ch;h*=16777619;}f.check=h.ToString("x8");
        return JsonUtility.ToJson(f,true);
    }
}
