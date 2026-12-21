using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Sections 45, 47, 48: what the intelligent groups did, per expedition, under stable identities.
//   Nights      one record per completed night, keyed by the night id "<expedition>:<day reached>". A night id that is already
//               in the book is never applied again, whatever reloads, rebuilds or re-entries happen.
//   Encounters  each prepared encounter (Golden Bait, alarm line, dark corridor, barricade...) with its tile, its bait's
//               identity, its participants and its outcome. Re-entering the tile never rebuilds it or lays its bait again.
//   Groups      each thinking group's surviving members and what it knows, so only survivors carry knowledge forward.
// Capture/Restore write and read the book as JSON; Store/Load keep it in PlayerPrefs under StorageKey, which SaveVault saves
// with the other stores, so a reload of the game keeps it too.
public static class AmbushLedger
{
    public const string StorageKey="Dungeon.Ambush";
    [Serializable] public sealed class Snapshot
    {
        public int day,runDay,danger,rooms,ways,living,denSlots,survivors,groups,budget,traps,armed,disabled,loot;
        public string graph="",trapStates="";
        public override string ToString()=>$"day {day} (run day {runDay}, danger {danger}) rooms {rooms} passages {ways} [{graph}] living creatures {living} + {denSlots} unspawned, groups {groups} with {survivors} surviving thinkers, budget {budget}, traps {traps} ({armed} live, {disabled} made safe: {trapStates}), loose loot {loot}";
    }
    [Serializable] public sealed class Night
    {
        public string id,expedition;
        public int day,accepted,rejected,spent;
        public bool carriedOut;
        public Snapshot before=new(),after=new();
        public List<string> lines=new();
        public float time;
    }
    [Serializable] public sealed class Encounter
    {
        public string id,kind,group,tile,state="Prepared",bait="",baitBy="",outcome="";
        public int day,sprung,spotted,avoided;
        public bool baitTaken;
        public List<string> members=new(),fallen=new();
        public Vector3 at;
        public Vector3 facing;   // a barricade: the doorway's inward direction (its crates are stacked from the record)
        public int count;
        public List<Vector3> spots=new();   // a funnel: where its crates stand
        // What it takes to set a prepared encounter up again over a dungeon built again for a mid-expedition resume
        // (ExpeditionSave): the post places, the site's geometry, the loot's identity, the trap ids it stands on.
        public string site="",loot="";
        public int room=-1;
        public Vector3 cover,inward,side,climbFoot,flank,rear,look,fallback,baitAt,lootAt;
        public float radius,width,wall,ceiling;
        public Quaternion rot=Quaternion.identity;
        public List<Place> places=new();
        public List<Vector3> landings=new();
    }
    [Serializable] public sealed class Place{public string role="",member="";public Vector3 spot,facing;public bool actor;}
    [Serializable] public sealed class GroupRecord
    {
        public string id;
        public List<string> dens=new(),alive=new(),dead=new(),knows=new();
        public float morale=1;
        public bool eliminated,discovered;
    }
    [Serializable] sealed class Book
    {
        public string expedition="";
        public List<Night> nights=new();
        public List<Encounter> encounters=new();
        public List<GroupRecord> groups=new();
        // Every night id the population ledger (the single overnight authority) has applied for this expedition.
        public List<string> applied=new();
    }
    static Book book=new();
    public static string Expedition=>book.expedition;
    public static IReadOnlyList<Night> Nights=>book.nights;
    public static IReadOnlyList<Encounter> Encounters=>book.encounters;
    public static IReadOnlyList<GroupRecord> Groups=>book.groups;
    public static int Writes {get;private set;}
    public static string NightId(string expedition,int day)=>$"{expedition}:{day}";
    // A new expedition starts an empty book; the same one keeps it (and a book loaded for it from the save).
    public static void Begin(string expedition)
    {
        if(expedition==book.expedition)return;
        if(Load() && book.expedition==expedition){Hand();return;}
        book=new Book{expedition=expedition??""};
    }
    public static bool Applied(string nightId)=>book.nights.Any(n=>n.id==nightId);
    public static IReadOnlyList<string> PopulationNights=>book.applied;
    // Gives the saved night ids back to the population ledger, so a reload never advances the same night twice.
    static void Hand(){foreach(var id in book.applied)PopulationLedger.Remember(id);foreach(var n in book.nights)PopulationLedger.Remember(n.id);}
    public static Night Get(string nightId)=>book.nights.FirstOrDefault(n=>n.id==nightId);
    public static Night Record(Night n){book.nights.Add(n);Changed();return n;}
    public static Encounter Find(string id)=>book.encounters.FirstOrDefault(e=>e.id==id);
    public static Encounter Add(Encounter e){if(Find(e.id)==null)book.encounters.Add(e);Changed();return Find(e.id);}
    public static GroupRecord Group(string id)
    {
        var g=book.groups.FirstOrDefault(x=>x.id==id);
        if(g==null){g=new GroupRecord{id=id};book.groups.Add(g);}
        return g;
    }
    public static void Changed()
    {
        Writes++;
        string prefix=book.expedition+":";
        foreach(var id in PopulationLedger.AppliedNights)if(id.StartsWith(prefix) && !book.applied.Contains(id))book.applied.Add(id);
        Store();
    }
    public static string Capture()=>JsonUtility.ToJson(book);
    public static bool Restore(string json)
    {
        if(string.IsNullOrEmpty(json))return false;
        Book b;try{b=JsonUtility.FromJson<Book>(json);}catch{return false;}
        if(b==null)return false;
        book=b;book.nights??=new();book.encounters??=new();book.groups??=new();book.applied??=new();
        Hand();
        return true;
    }
    // The live copy in PlayerPrefs (SaveVault puts it in the save file with the other stores).
    public static bool Persist=true;
    public static void Store(){if(!Persist || !Application.isPlaying)return;PlayerPrefs.SetString(StorageKey,Capture());}
    public static bool Load()=>Persist && PlayerPrefs.HasKey(StorageKey) && Restore(PlayerPrefs.GetString(StorageKey));
    // Tests only.
    public static void Clear(bool prefs=false){book=new Book();if(prefs)PlayerPrefs.DeleteKey(StorageKey);}
}
