using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// Phase X milestone 17: expedition modifiers. One library of data; every system reads the combined effect of an
// expedition's modifiers from here instead of keeping its own special cases. An expedition's modifiers follow from its
// identity (destination, expedition id, seed), so the same expedition always has the same ones: they persist without
// being saved, and every player in a party derives the same set. Only which hidden ones have been found is stored.
public static class ExpeditionModifiers
{
    // What a modifier does, as multipliers and additions every system can read. Neutral is 1 for scales, 0 for additions.
    public struct Effects
    {
        public float treasure;     // spoils per room
        public float creatures;    // dens per room
        public float lights;       // share of fires that still burn
        public float supernatural; // chance a supernatural encounter is eligible
        public float disturbance;  // collapse and quake opportunities
        public float cursed;       // cursed treasure and status opportunities
        public float minerals;     // deposits, where the destination has them
        public float nightDanger;  // creatures added overnight
        public float rivalry;      // creature-against-creature encounters
        public float royal;        // rare encounter and boss chance
        public float caches;       // supply caches of a lost party, per night
        public float arcane;       // unusual magical conditions
        public float reward;       // contract reward
        public int reputation;     // extra reputation on success
        public static Effects Neutral=>new Effects{treasure=1,creatures=1,lights=1,supernatural=1,disturbance=1,cursed=1,minerals=1,nightDanger=1,rivalry=1,royal=1,reward=1};
    }
    public sealed class Modifier
    {
        public string id,name,description;
        public string[] destinations;   // empty: every destination
        public bool needsMinerals;      // only where the destination has deposits
        public int difficulty,rank;     // least difficulty tier and guild rank that may roll it
        public int weight=10;
        public bool major=true;
        public bool known;              // shown at the expedition table; otherwise found by exploring
        public string discovery;        // what reveals it in the dungeon
        public string[] conflicts=new string[0];
        public int maxStack=1;
        public System.Action<Effects[]> apply;  // writes into a one-element array: structs cannot be captured by ref
        public float risk;              // how much harder it makes the expedition, 0 to 1, for the rewards check
    }
    static Modifier M(string id,string name,string text,bool known,string discovery,float risk,System.Action<Effects[]> apply,int weight=10,string[] conflicts=null,bool minerals=false)=>
        new Modifier{id=id,name=name,description=text,known=known,discovery=discovery,risk=risk,apply=apply,weight=weight,conflicts=conflicts??new string[0],needsMinerals=minerals,destinations=new string[0]};
    public static readonly Modifier[] All=
    {
        M("abundant","Abundant","More treasure lies in the rooms.",true,null,0,e=>{e[0].treasure*=1.5f;}),
        M("infested","Infested","More creatures have made their dens here.",true,null,.6f,e=>{e[0].creatures*=1.5f;e[0].reward*=1.1f;},conflicts:new[]{"territorial"}),
        M("forsaken","Forsaken","Many of the old fires have gone out.",false,"a room with every fire cold",.4f,e=>{e[0].lights*=.45f;e[0].reward*=1.1f;},conflicts:new[]{"arcane"}),
        M("haunted","Haunted","Restless things walk here.",false,"the first supernatural encounter",.5f,e=>{e[0].supernatural*=2;e[0].cursed*=1.2f;e[0].reward*=1.15f;e[0].reputation+=1;}),
        M("unstable","Unstable","The stone is restless: more quakes and falls.",true,null,.5f,e=>{e[0].disturbance*=1.8f;e[0].reward*=1.1f;}),
        M("cursed","Cursed","Treasure here carries curses more often.",false,"the first cursed find",.4f,e=>{e[0].cursed*=2;e[0].treasure*=1.15f;}),
        M("rich_veins","Rich Veins","The seams are thick with ore.",true,null,.1f,e=>{e[0].minerals*=1.7f;},minerals:true),
        M("long_night","The Long Night","Nights are more dangerous here, and more is to be found after them.",true,null,.7f,e=>{e[0].nightDanger*=1.8f;e[0].treasure*=1.2f;e[0].reward*=1.25f;e[0].reputation+=1;}),
        M("territorial","Territorial Conflict","Rival creatures fight over this ground.",false,"two creatures seen fighting",.2f,e=>{e[0].rivalry*=2.5f;},conflicts:new[]{"infested"}),
        M("royal","Royal Presence","Something old and crowned stirs in the depths.",false,"the throne's blue light",.8f,e=>{e[0].royal*=1.6f;e[0].reward*=1.3f;e[0].reputation+=2;},weight:5),
        M("lost","Lost Expedition","Another party went in and did not come out. Their supplies are still down there.",true,null,0,e=>{e[0].caches+=1;},weight:8),
        M("arcane","Arcane Disturbance","Strange light and stranger forces move through the halls.",false,"the first arcane anomaly",.3f,e=>{e[0].arcane+=1;e[0].lights*=1.2f;e[0].reward*=1.05f;},conflicts:new[]{"forsaken"}),
    };
    // How much likelier a creature variant is under the expedition's modifiers: cursed ones under Cursed, the uncanny ones under Haunted.
    public static float VariantScale(string variant)=>variant=="cursed"?Live.cursed:variant=="shadow" || variant=="ancient"?Live.supernatural:1;
    public static Modifier Get(string id)=>All.FirstOrDefault(m=>m.id==id);
    // Ordinary expeditions: zero to two major modifiers.
    public static int MaxMajor=2;

    // Whether there is ore in the ground there. (It went by "has rooms of its own", which was the mines alone until the cathedral.)
    public static bool Ore(string destination)=>destination=="hollowdeep";
    static bool Fits(Modifier m,string destination,bool hasMinerals,int difficulty,int rank)=>
        (m.destinations.Length==0 || m.destinations.Contains(destination)) && (!m.needsMinerals || hasMinerals) && difficulty>=m.difficulty && rank>=m.rank;

    // The modifiers of one expedition, chosen from its identity alone.
    public static List<Modifier> Roll(string destination,string expedition,int seed,bool hasMinerals,int difficulty=0,int rank=0)
    {
        var rng=new System.Random(unchecked(seed*7919+(expedition??"").GetHashCode()*31+(destination??"").GetHashCode()));
        // Zero, one or two, weighted toward one.
        double r=rng.NextDouble();int count=r<.3?0:r<.8?1:2;
        count=Mathf.Min(count,MaxMajor);
        var pool=All.Where(m=>Fits(m,destination,hasMinerals,difficulty,rank)).ToList();
        var chosen=new List<Modifier>();
        while(chosen.Count<count && pool.Count>0)
        {
            int total=pool.Sum(m=>m.weight),lot=rng.Next(total);
            Modifier pick=pool[0];
            foreach(var m in pool){pick=m;lot-=m.weight;if(lot<0)break;}
            chosen.Add(pick);
            // Nothing it conflicts with, and nothing that conflicts with it, can join it.
            pool.RemoveAll(m=>m==pick || chosen.Count(c=>c==m)>=m.maxStack || pick.conflicts.Contains(m.id) || m.conflicts.Contains(pick.id));
        }
        return chosen;
    }
    public static Effects Combine(IEnumerable<Modifier> mods)
    {
        var e=new[]{Effects.Neutral};
        foreach(var m in mods)m.apply?.Invoke(e);
        return e[0];
    }

    // The expedition being played. Set by the world when it is built.
    public static List<Modifier> Active {get;private set;}=new();
    public static Effects Live {get;private set;}=Effects.Neutral;
    static string activeKey;
    // What the expedition table offers for each destination until one is taken: rolled once, so the table and the dungeon agree.
    static readonly Dictionary<string,List<Modifier>> offers=new();
    public static List<Modifier> Offered(string destination,bool hasMinerals)
    {
        if(!offers.TryGetValue(destination??"",out var list))
        {
            // The table always has word of something: a roll of none is rolled again (an expedition begun without the table
            // still rolls zero, one or two as before).
            for(int tries=0;tries<24 && (list==null || list.Count==0);tries++)
                list=Roll(destination,System.Guid.NewGuid().ToString("N"),Random.Range(0,int.MaxValue),hasMinerals);
            offers[destination??""]=list;
        }
        return list;
    }
    public static void Begin(string destination,string expedition,int seed,bool hasMinerals)
    {
        // An expedition keeps the set it set out with, across nights and reloads: the first night takes the table's offer
        // (or rolls one) and records it under the expedition's own id.
        string record=$"Dungeon.Modifiers.{destination}.{expedition}.set";
        if(PlayerPrefs.HasKey(record))Active=PlayerPrefs.GetString(record).Split(',').Select(Get).Where(m=>m!=null).ToList();
        else
        {
            if(offers.TryGetValue(destination??"",out var offer)){Active=offer;offers.Remove(destination??"");}
            else Active=Roll(destination,expedition,seed,hasMinerals);
            PlayerPrefs.SetString(record,string.Join(",",Active.Select(m=>m.id)));
        }
#if UNITY_EDITOR
        // Trials may name the modifiers outright ("none" for none).
        var forced=UnityEditor.SessionState.GetString("Dungeon.Modifiers.Force","");
        if(forced=="none")Active=new();
        else if(forced!="")Active=forced.Split(',').Select(Get).Where(m=>m!=null).ToList();
#endif
        Live=ExpeditionDifficulty.Begin(destination,expedition,Combine(Active));
        activeKey=$"Dungeon.Modifiers.{destination}.{expedition}";
    }
    public static void End(){Active=new();Live=Effects.Neutral;activeKey=null;ExpeditionDifficulty.End();}

    // Hidden modifiers become known when something in the dungeon gives them away; that is kept per expedition.
    public static bool Discovered(string id)=>activeKey!=null && PlayerPrefs.GetInt(activeKey+"."+id,0)==1;
    public static bool Discover(string id)
    {
        var m=Active.FirstOrDefault(x=>x.id==id);
        if(m==null || m.known || Discovered(id))return false;
        PlayerPrefs.SetInt(activeKey+"."+id,1);
        return true;
    }
    // What a player may see: the public ones, and the hidden ones they have found.
    public static void ForgetDiscoveries(){if(activeKey!=null)foreach(var m in All)PlayerPrefs.DeleteKey(activeKey+"."+m.id);}
    public static IEnumerable<Modifier> Visible=>Active.Where(m=>m.known || Discovered(m.id));
    public static string Banner=>Visible.Any()?string.Join("   /   ",Visible.Select(m=>m.name)):"";
}
