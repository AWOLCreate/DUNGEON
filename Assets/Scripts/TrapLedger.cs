using System;
using System.Collections.Generic;
using UnityEngine;

// Sections 38-43: the shared vocabulary of the physical traps (Tripwire, SpikePit).
//   Armed      hidden and live, as built.
//   Triggered  fired: a wire tripped and its payload released, a cover cracking under weight.
//   Exposed    open and still dangerous: a pit whose cover has fallen in. Nothing closes it but a real reset.
//   Disabled   made safe by hand: a cord unhooked at its slack anchor, stakes broken off by someone in the pit.
//   Destroyed  broken: an anchor torn out by a heavy blow, stakes snapped by a heavy body.
//   Reset      re-armed by a repair (a cord hooked back, a cover laid again over an open cavity). Live like Armed.
public enum TrapState { Armed, Triggered, Exposed, Disabled, Destroyed, Reset }

// Trap state per stable identity, for the length of an expedition (the same lifetime as DungeonFixtures' memory).
// A trap's id is its tile (a room id or passage id) plus what it is, so re-entering a tile, re-furnishing it from the
// same plan, or a night of growth never rebuilds a cleared trap. Capture/Restore write and read the whole book as JSON.
public static class TrapLedger
{
    [Serializable] public sealed class Record
    {
        public string id,kind,tile,owner,by;
        public int seed,state,charges,day;
        public bool discovered;
        public float time;
        // Section 43: what has been taken from it or near it (loot, bait), the encounter seed, and how many of an
        // encounter's participants survived (-1: not an encounter, or not yet decided). Kept so re-entering never
        // duplicates loot or bait.
        public List<string> removed=new();
        public int encounterSeed,survivors=-1;
        public TrapState State=>(TrapState)state;
    }
    [Serializable] sealed class Book{public string expedition;public List<Record> records=new();}
    static readonly Dictionary<string,Record> book=new();
    public static string Expedition {get;private set;}="";
    public static int Writes {get;private set;}
    public static event Action<TrapMechanism,TrapState,TrapState,string> Changed;
    public static IEnumerable<Record> All=>book.Values;
    public static int Count=>book.Count;
    // A new expedition starts an empty book; the same expedition keeps it.
    public static void Begin(string expedition)
    {
        if(expedition==Expedition)return;
        Expedition=expedition??"";book.Clear();
    }
    public static Record Get(string id)=>id!=null && book.TryGetValue(id,out var r)?r:null;
    internal static void Write(TrapMechanism t,TrapState was,string by)
    {
        if(!t || string.IsNullOrEmpty(t.id))return;
        if(!book.TryGetValue(t.id,out var r))book[t.id]=r=new Record{id=t.id};
        r.kind=t.Kind;r.tile=t.tile;r.owner=t.owner;r.seed=t.seed;r.state=(int)t.State;r.charges=t.Charges;r.discovered=t.Discovered;
        r.by=by;r.time=Time.time;r.day=KistaWorld.Live && KistaWorld.Live.plan!=null?KistaWorld.Live.plan.day:0;
        Writes++;
        Changed?.Invoke(t,was,t.State,by);
        TrapSave.Store();
    }
    public static string Capture()
    {
        var b=new Book{expedition=Expedition};b.records.AddRange(book.Values);
        return JsonUtility.ToJson(b);
    }
    public static bool Restore(string json)
    {
        if(string.IsNullOrEmpty(json))return false;
        Book b;try{b=JsonUtility.FromJson<Book>(json);}catch{return false;}
        if(b==null)return false;
        Expedition=b.expedition??"";book.Clear();
        foreach(var r in b.records)if(r!=null && !string.IsNullOrEmpty(r.id))book[r.id]=r;
        return true;
    }
    // Records that something was taken (loot from a trapped chest, bait from an ambush) so it is never put back.
    public static void Remove(string id,string what)
    {
        if(string.IsNullOrEmpty(id) || string.IsNullOrEmpty(what))return;
        var r=Encounter(id);if(!r.removed.Contains(what))r.removed.Add(what);r.time=Time.time;Writes++;TrapSave.Store();
    }
    public static bool Removed(string id,string what)=>Get(id) is Record r && r.removed.Contains(what);
    // A record for an encounter (or any placement) that is not a trap mechanism: ambushes keep their seed and survivors here.
    public static Record Encounter(string id,int seed=0)
    {
        if(!book.TryGetValue(id,out var r)){book[id]=r=new Record{id=id,kind="encounter",encounterSeed=seed,time=Time.time,day=KistaWorld.Live && KistaWorld.Live.plan!=null?KistaWorld.Live.plan.day:0};}
        return r;
    }
    public static void Survivors(string id,int alive){var r=Encounter(id);r.survivors=alive;r.time=Time.time;Writes++;}
    // Tests only.
    public static void Clear(){book.Clear();Expedition="";}
}

// One blow from a trap.
public readonly struct TrapHit
{
    public readonly Health victim;
    public readonly string trapId,kind,triggeredBy;
    public readonly int damage;
    public readonly bool killed;
    public readonly Vector3 point;
    public readonly float time;
    public TrapHit(Health who,string id,string what,string by,int amount,bool dead,Vector3 at)
    {victim=who;trapId=id;kind=what;triggeredBy=by;damage=amount;killed=dead;point=at;time=Time.time;}
}

// Damage attribution for traps (section 42). A trap's blow is the trap's, never a player's: a player who trips, cuts
// or baits a wire, or lures a creature onto a cover, does not earn harvest credit for what it kills.
//   During the damage call, TrapDamage.Current is the trap's id (Health.AnyDamage listeners can read it) and a creature
//   receives a CombatImpact whose kind is "trap", id the trap's id and source the trap's own transform (never a player).
//   After it, Struck fires with the TrapHit; Last(victim) keeps the most recent one.
public static class TrapDamage
{
    public const string Source="trap";
    public static string Current {get;private set;}
    public static event Action<TrapHit> Struck;
    static readonly Dictionary<Health,TrapHit> last=new();
    public static bool Last(Health victim,out TrapHit hit){hit=default;return victim && last.TryGetValue(victim,out hit);}
    // Never: a trap's kill earns nobody harvest credit, whoever armed or tripped it.
    // A trap a player set (owner "player", R51D.3) is theirs: what it catches is credited to them, as caltrops are.
    public static bool PlayerCredit(in TrapHit hit)=>TrapLedger.Get(hit.trapId)?.owner==TrapMechanism.PlayerOwner;
    public static int Deal(Health victim,int amount,TrapMechanism trap,Vector3 point,float stagger=0,float push=0)
    {
        if(!victim || victim.IsDead || amount<=0 || !trap || DungeonParty.Guest)return 0;
        int before=victim.CurrentHealth;
        // A trap a player set is their device (PlayerOwned on it): its blow is credited through HarvestRight.Owner like caltrops.
        Current=trap.owner==TrapMechanism.PlayerOwner && trap.setter?null:trap.id;
        try
        {
            // A creature reels from it through its own reaction (source: the trap, so no player is blamed); a player's
            // body takes it whole: a fall onto stakes cannot be parried or dodged.
            if(victim.TryGetComponent<MonsterBrain>(out _))
                victim.ReceiveHit(new CombatImpact(trap.transform,point,trap.id,Source,amount,stagger,push,null,victim.transform.position-point));
            else victim.TakeDamage(DamageKinds.Felt(victim,DamageKinds.Trap(trap.Kind),amount));
        }
        finally{Current=null;}
        int dealt=Mathf.Max(0,before-victim.CurrentHealth);
        var hit=new TrapHit(victim,trap.id,trap.Kind,trap.LastBy,dealt,victim.IsDead,point);
        last[victim]=hit;
        trap.Hits++;if(victim.IsDead)trap.Kills++;
        Struck?.Invoke(hit);
        return dealt;
    }
}

// What a body weighs on a cover, in kilograms. Bodies standing together add up; a heavy enough thing set down counts.
public static class TrapWeight
{
    public static float ItemScale=5;
    public static float Of(Health h)
    {
        if(!h)return 0;
        // Light Step (R41.9): the trap specialist treads 12 kg lighter per rank.
        if(h.TryGetComponent<PlayerAttack>(out _))return Mathf.Max(20,75+(h.TryGetComponent<Inventory>(out var bag)?Mathf.Max(0,bag.currentWeight):0)-12*ThiefArts.Rank("lightstep"));
        if(h.TryGetComponent<MonsterBrain>(out var m) && m.data)return m.data.tribe switch
        {
            Tribe.Scavenger=>32,Tribe.Hound=>48,Tribe.Brute=>190,Tribe.Crystalback=>140,Tribe.Burrower=>70,
            Tribe.Sentinel=>160,Tribe.Deepcrawler=>45,Tribe.Mimic=>90,Tribe.Colossus=>900,
            Tribe.Skeleton=>28,Tribe.Spider=>40,Tribe.Knight=>150,Tribe.Bat=>2,Tribe.Broodmother=>110,
            Tribe.SeaBishop=>1400,Tribe.Relicback=>38,Tribe.Penitent=>62,Tribe.SluiceEel=>85,Tribe.VigilSaint=>420,Tribe.Immured=>70,Tribe.Votive=>1,_=>60
        };
        return 60;
    }
    public static float Of(LootItem item)=>item && !item.Claimed?item.weight*item.quantity*ItemScale:0;
    // Where a body's feet are.
    public static float Feet(Component c)
    {
        if(!c)return 0;
        if(c.TryGetComponent<CharacterController>(out var cc) && cc.enabled)return cc.bounds.min.y;
        // A flier (MonsterDefinition.aloft: the Gloom Bat) hangs above the floor it travels: its feet never press a trigger.
        if(c.TryGetComponent<MonsterBrain>(out var mb))return c.transform.position.y+mb.Aloft;
        return c.TryGetComponent<Collider>(out var col) && col.enabled?col.bounds.min.y:c.transform.position.y;
    }
    public static string Name(Component c)
    {
        if(!c)return "";
        if(c.TryGetComponent<PlayerAttack>(out _))return "player";
        if(c.TryGetComponent<MonsterBrain>(out var m) && m.data)return m.data.tribe.ToString();
        if(c.TryGetComponent<LootItem>(out _))return "item";
        return c.name;
    }
}
