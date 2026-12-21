using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;

// Save overhaul (2026-12-21, Documentation/Save/ARCHITECTURE.md): the only class that reads and writes company files.
// No Unity scene objects are touched here, so the disk half of a save can run off the main thread.
//
// <Saves>/profile.json                  account record (last company, legacy import, lifetime account statistics)
// <Saves>/Companies/<id>/company.save   primary; .bak1..3 rotating verified backups; .tmp staging; .meta.json header
// Write: revision above the last one -> .tmp (flushed to disk) -> read back and validated -> bak2->bak3, bak1->bak2,
// primary->bak1 -> .tmp becomes the primary -> header. Read: the newest valid of primary, a valid newer .tmp (a swap cut
// short), bak1..bak3; every damaged candidate is set aside as .corrupt-<stamp>, never deleted.
public static class CompanyStore
{
    public const int Backups=3;
    public const string File_="company.save";
    [Serializable] public sealed class CompanyMeta
    {
        public string id="",name="",character="",created="",lastPlayed="",location="Camp",status="At camp",difficulty="";
        public long revision;public int version;
        public double playtime;                           // seconds of play, never counted while suspended
        public int campaign=1,day=1,days=3,quota,quotaTarget,highestCampaign=1,party=1;
        public bool inExpedition,damaged;
        public string damage="";                          // one plain sentence when the company had to be recovered
        public string look="";                            // Appearance record of the leader, for the list preview
    }
    [Serializable] public sealed class Profile
    {
        public int version=1;
        public string lastCompany="";
        public List<string> legacyImported=new();         // SHA-256 of every legacy save already turned into a company
        public double playtime;public int companiesCreated,campaignsCompleted,campaignsFailed,deaths,expeditions;
    }

    public static string Root=>SaveVault.Folder;
    public static string CompaniesFolder=>Path.Combine(Root,"Companies");
    public static string Folder(string id)=>Path.Combine(CompaniesFolder,id);
    public static string Primary(string id)=>Path.Combine(Folder(id),File_);
    public static string Temp(string id)=>Primary(id)+".tmp";
    public static string Backup(string id,int n)=>Primary(id)+".bak"+n;
    public static string MetaPath(string id)=>Path.Combine(Folder(id),"company.meta.json");
    public static string ProfilePath=>Path.Combine(Root,"profile.json");
    public static bool ValidId(string id)=>!string.IsNullOrEmpty(id) && id.Length==32 && id.All(c=>c>='0'&&c<='9'||c>='a'&&c<='f');
    public static string NewId()=>Guid.NewGuid().ToString("N");

    // ---- Names ---------------------------------------------------------------------------------------------------------
    public const int NameMax=28;
    // A company name is shown text only (the folder is the id), but it is still kept to plain printable characters.
    public static string CleanName(string raw)
    {
        if(raw==null)return "";
        var chars=raw.Select(c=>char.IsControl(c)?' ':c).Where(c=>c!='<' && c!='>').ToArray();
        string s=string.Join(" ",new string(chars).Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries));
        return s.Length>NameMax?s.Substring(0,NameMax).TrimEnd():s;
    }
    public static string NameProblem(string raw,string exceptId=null)
    {
        string s=CleanName(raw);
        if(s.Length<2)return "A company needs a name of at least two letters.";
        if(List().Any(m=>m.id!=exceptId && string.Equals(m.name,s,StringComparison.OrdinalIgnoreCase)))return "Another company already bears that name.";
        return "";
    }

    // ---- Profile -------------------------------------------------------------------------------------------------------
    static Profile profile;
    public static Profile Account{get{if(profile==null)profile=ReadProfile();return profile;}}
    public static void ForgetProfile()=>profile=null;
    static Profile ReadProfile()
    {
        foreach(var path in new[]{ProfilePath,ProfilePath+".bak"})
        {
            try{if(File.Exists(path)){var p=JsonUtility.FromJson<Profile>(File.ReadAllText(path));if(p!=null)return p;}}
            catch(Exception e){Debug.LogWarning("Profile: "+Path.GetFileName(path)+" unreadable: "+e.Message);}
        }
        return new Profile();
    }
    public static void SaveProfile()
    {
        try{Directory.CreateDirectory(Root);WriteAtomic(ProfilePath,JsonUtility.ToJson(Account,true),ProfilePath+".bak");}
        catch(Exception e){Debug.LogWarning("Profile: not written: "+e.Message);}
    }

    // ---- Listing -------------------------------------------------------------------------------------------------------
    // The header of every company folder; a missing or damaged header is rebuilt from the newest valid save file.
    public static List<CompanyMeta> List()
    {
        var list=new List<CompanyMeta>();
        if(!Directory.Exists(CompaniesFolder))return list;
        foreach(var dir in Directory.GetDirectories(CompaniesFolder))
        {
            string id=Path.GetFileName(dir);
            if(!ValidId(id))continue;
            var m=ReadMeta(id);
            if(m==null)
            {
                if(!Exists(id))continue; // an empty folder from a creation cut short: not a company
                var f=Read(id,out _,out _,setAside:false);
                m=f!=null?f.meta:new CompanyMeta{id=id,name="Unnamed company",damaged=true,status="Damaged",damage="This company's save could not be read."};
                if(f!=null)WriteMeta(id,m);
            }
            m.id=id;list.Add(m);
        }
        return list.OrderByDescending(m=>m.lastPlayed).ToList();
    }
    public static bool Exists(string id)=>ValidId(id) && Directory.Exists(Folder(id)) && Candidates(id).Any(File.Exists);
    public static CompanyMeta ReadMeta(string id)
    {
        try{var p=MetaPath(id);if(!File.Exists(p))return null;var m=JsonUtility.FromJson<CompanyMeta>(File.ReadAllText(p));return m!=null && m.id==id?m:null;}
        catch{return null;}
    }
    public static void WriteMeta(string id,CompanyMeta m)
    {
        try{WriteAtomic(MetaPath(id),JsonUtility.ToJson(m,true),null);}catch(Exception e){Debug.LogWarning("Company header not written: "+e.Message);}
    }

    // ---- Writing -------------------------------------------------------------------------------------------------------
    public enum Fault{None,Stale,Invalid,Storage,IO}
    public static Fault LastFault {get;private set;}
    public static string LastFaultText {get;private set;}="";
    static readonly object gate=new();
    static readonly Dictionary<string,long> written=new();       // the newest revision on disk per company
    public static long WrittenRevision(string id){lock(gate)return written.TryGetValue(id,out var r)?r:0;}
    public static void NoteRevision(string id,long r){lock(gate){if(!written.TryGetValue(id,out var w) || r>w)written[id]=r;}}
    public static void ForgetRevisions(){lock(gate)written.Clear();}
    // Test hook: throws at the named step, as a power cut there would stop the write.
    public static string FailAt;
    static void Step(string name){if(FailAt==name)throw new IOException("simulated interruption at "+name);}

    // Writes the given (already validated in memory) file text as the company's new primary. Safe off the main thread.
    public static bool Write(string id,long revision,string json,Func<string,(bool ok,string fault)> validate)
    {
        lock(gate)
        {
            LastFault=Fault.None;LastFaultText="";
            if(!ValidId(id)){LastFault=Fault.Invalid;LastFaultText="bad company id";return false;}
            if(written.TryGetValue(id,out var w) && revision<=w){LastFault=Fault.Stale;LastFaultText=$"revision {revision} is not newer than {w}";return false;}
            string tmp=Temp(id),main=Primary(id);
            try
            {
                Directory.CreateDirectory(Folder(id));
                Step("temp");
                using(var s=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None))
                {
                    var bytes=System.Text.Encoding.UTF8.GetBytes(json);
                    // Test hook "partial": the power goes halfway through the file.
                    if(FailAt=="partial"){s.Write(bytes,0,bytes.Length/2);s.Flush(true);throw new IOException("simulated interruption at partial");}
                    s.Write(bytes,0,bytes.Length);
                    s.Flush(true);
                }
                Step("validate");
                var (ok,fault)=validate(File.ReadAllText(tmp));
                if(!ok){LastFault=Fault.Invalid;LastFaultText=fault;TryDelete(tmp);return false;}
                Step("rotate");
                if(File.Exists(main))
                {
                    for(int n=Backups;n>1;n--)if(File.Exists(Backup(id,n-1))){TryDelete(Backup(id,n));File.Move(Backup(id,n-1),Backup(id,n));}
                    TryDelete(Backup(id,1));
                    File.Move(main,Backup(id,1));
                }
                Step("replace");
                File.Move(tmp,main);
                written[id]=revision;
                return true;
            }
            catch(Exception e)
            {
                bool full=e is IOException && ((e.HResult&0xFFFF)==0x70 || (e.HResult&0xFFFF)==0x27);
                LastFault=full?Fault.Storage:Fault.IO;
                LastFaultText=full?"not enough free disk space":e.Message;
                Debug.LogWarning("Company save not written: "+e.Message);
                return false;
            }
        }
    }
    static void WriteAtomic(string path,string text,string backup)
    {
        string tmp=path+".tmp";
        File.WriteAllText(tmp,text);
        if(File.Exists(path)){if(backup!=null)File.Copy(path,backup,true);File.Delete(path);}
        File.Move(tmp,path);
    }
    static void TryDelete(string p){try{if(File.Exists(p))File.Delete(p);}catch{}}

    // ---- Reading -------------------------------------------------------------------------------------------------------
    public static IEnumerable<string> Candidates(string id)
    {
        yield return Primary(id);yield return Temp(id);
        for(int n=1;n<=Backups;n++)yield return Backup(id,n);
    }
    // The newest valid save of a company. `from` names the file used; `lost` lists the newer files that were damaged.
    public static SaveVault.SaveFile Read(string id,out string from,out List<string> lost,bool setAside=true)
    {
        from="";lost=new List<string>();
        SaveVault.SaveFile best=null;
        var bad=new List<(string path,string fault)>();
        foreach(var path in Candidates(id))
        {
            if(!File.Exists(path))continue;
            string text;try{text=File.ReadAllText(path);}catch(Exception e){bad.Add((path,e.Message));continue;}
            if(!SaveVault.Valid(text,out var f,out var fault)){bad.Add((path,fault));continue;}
            if(f.companyId!="" && f.companyId!=id){bad.Add((path,"belongs to another company"));continue;}
            if(best==null || f.revision>best.revision){best=f;from=path;}
        }
        foreach(var (path,fault) in bad)
        {
            // A staging file left by a write that was cut short before it was checked is not damage, only leftovers.
            bool staging=path==Temp(id);
            if(!staging)lost.Add($"{Path.GetFileName(path)}: {fault}");
            if(setAside)SetAside(path,fault,staging);
        }
        if(setAside && best!=null && from==Temp(id))
        {
            // A write cut short after it was checked but before the swap: finish the swap now.
            try{var main=Primary(id);if(File.Exists(main)){TryDelete(Backup(id,Backups));for(int n=Backups;n>1;n--)if(File.Exists(Backup(id,n-1)))File.Move(Backup(id,n-1),Backup(id,n));File.Move(main,Backup(id,1));}File.Move(Temp(id),main);from=main;}
            catch(Exception e){Debug.LogWarning("Company save: could not finish an interrupted swap: "+e.Message);}
        }
        if(best!=null)NoteRevision(id,best.revision);
        return best;
    }
    public static int SetAsideCount {get;private set;}
    static void SetAside(string path,string fault,bool staging)
    {
        try
        {
            string aside=path+(staging?".interrupted-":".corrupt-")+DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
            File.Move(path,aside);SetAsideCount++;
            Debug.LogWarning($"Company save: {Path.GetFileName(path)} set aside as {Path.GetFileName(aside)} ({fault})");
        }
        catch(Exception e){Debug.LogWarning("Company save: could not set aside "+path+": "+e.Message);}
    }

    // ---- Deleting (only through the menu's deliberate confirmation) -----------------------------------------------------
    // The folder is moved into Companies/.deleted, not erased: a mistaken deletion can still be recovered by hand.
    public static bool Delete(string id)
    {
        if(!ValidId(id) || !Directory.Exists(Folder(id)))return false;
        try
        {
            string bin=Path.Combine(CompaniesFolder,".deleted");Directory.CreateDirectory(bin);
            Directory.Move(Folder(id),Path.Combine(bin,id+"-"+DateTime.UtcNow.ToString("yyyyMMddHHmmss")));
            if(Account.lastCompany==id){Account.lastCompany="";SaveProfile();}
            return true;
        }
        catch(Exception e){Debug.LogWarning("Company not deleted: "+e.Message);return false;}
    }

    public static string Hash(string path){using var sha=SHA256.Create();using var s=File.OpenRead(path);return BitConverter.ToString(sha.ComputeHash(s)).Replace("-","").ToLowerInvariant();}
}
