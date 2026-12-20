using System.Collections.Generic;
using UnityEngine;

// Section 49.1: what a den holds is decided from the room it is in, the passages about it, how many adventurers came,
// and what its depth band can still afford. KistaWorld asks here for each room as it is populated (in room order, the
// host only), so the same plan, party and tuning always give the same dungeon.
//   room size      a great hall keeps one more than a common room; a close chamber is too small for the heaviest kind
//   passages       a long passage may hold a den of the lightest kind of its own (a share of them, by the plan's seed)
//   party size     each living player beyond the first adds a share of a creature to every den (solo adds nothing)
//   band budget    each depth band has threat to spend (a base and so much a room); a den that would overspend it
//                  first loses its extra creatures, then steps down a kind. A den is never taken away by the budget.
// The numbers are EcologyTuning.Live.spawn. With one player they leave today's dungeon nearly as it was.
public static class DenRules
{
    public struct Den{public int rank,count;public float threat;public string why;}
    static readonly Dictionary<int,float> spent=new();
    static readonly Dictionary<int,int> roomsIn=new();
    static string forPlan="";
    public static readonly List<string> Log=new();
    // For trials: the party size to plan for (0: count the living players).
    public static int PartyOverride;
    public static int Party=>PartyOverride>0?PartyOverride:Mathf.Max(1,LivingPlayers.Count);
    public static float Spent(int band)=>spent.TryGetValue(band,out var s)?s:0;
    public static float Budget(int band){var t=EcologyTuning.Live.spawn;return (t.budgetBase+t.budgetPerRoom*(roomsIn.TryGetValue(band,out var n)?n:0))*(1+(Party-1)*t.budgetPerExtraPlayer);}
    // A roll in 0..1 that is this plan's, this room's and this question's alone (neighbouring seeds of System.Random begin alike).
    static float Chance(int seed,int index,int salt)
    {
        unchecked
        {
            uint h=(uint)seed*374761393u+(uint)index*668265263u+(uint)salt*2246822519u;
            h=(h^(h>>13))*1274126177u;h^=h>>16;
            return (h&0xFFFFFF)/16777216f;
        }
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset(){spent.Clear();roomsIn.Clear();forPlan="";Log.Clear();PartyOverride=0;}
    static void Sync(KistaPlan plan)
    {
        string key=plan.expedition+":"+plan.seed;
        if(key==forPlan)return;
        forPlan=key;spent.Clear();roomsIn.Clear();Log.Clear();
    }
    static float Threat(int rank,int count)
    {
        var w=EcologyTuning.Live.spawn.rankThreat;
        return (w!=null && w.Length>0?w[Mathf.Clamp(rank,0,w.Length-1)]:1+rank)*count;
    }
    // The kind a room's depth gives before anything else is weighed (0 lightest), and whether the den is left empty.
    // RR-008: a new character's first day (NoviceGrace) meets none of the heaviest, and every other den past the first rooms
    // stays empty. Early campaigns ramp up after the first day: days two and three keep every other den of the heaviest.
    public static int BaseRank(KistaPlan plan,int i,out bool quiet)
    {
        var r=plan.rooms[i];
        int rank=i<3?0:r.depth>.68f && i%2==0?2:1;
        bool grace=NoviceGrace.Active && plan.day<=1;
        if(grace && rank==2)rank=1;
        else if(rank==2 && NoviceGrace.Ramping && (i/2)%2!=0)rank=1;
        quiet=grace && i>=3 && i%2==1;
        return rank;
    }
    public struct Tally{public int dens,creatures,heaviest,passages,stepped;public float threat;public string bands;}
    // What the whole plan would hold under the present tuning and party, worked out afresh: nothing in the world changes.
    public static Tally Forecast(KistaPlan plan,int kinds)
    {
        var keepSpent=new Dictionary<int,float>(spent);var keepRooms=new Dictionary<int,int>(roomsIn);var keepLog=new List<string>(Log);string keepFor=forPlan;
        spent.Clear();roomsIn.Clear();Log.Clear();forPlan=plan.expedition+":"+plan.seed;
        var t=new Tally();
        for(int i=1;i<plan.rooms.Count;i++)
        {
            if(plan.rooms[i].azure)continue;
            int rank=Mathf.Min(BaseRank(plan,i,out bool quiet),kinds-1);
            var den=Room(plan,i,rank,quiet,kinds);
            if(quiet)continue;
            t.dens++;t.creatures+=den.count;t.threat+=den.threat;
            if(den.rank==kinds-1 && kinds>1)t.heaviest++;
            if(den.why.Contains("band budget"))t.stepped++;
        }
        for(int w=0;w<plan.ways.Count;w++)if(Passage(plan,w,out var p)){t.dens++;t.creatures+=p.count;t.threat+=p.threat;t.passages++;}
        var parts=new List<string>();
        foreach(var b in roomsIn.Keys)parts.Add($"band {b}: {Spent(b):0.#} of {Budget(b):0.#}");
        parts.Sort();t.bands=string.Join(", ",parts);
        spent.Clear();foreach(var e in keepSpent)spent[e.Key]=e.Value;
        roomsIn.Clear();foreach(var e in keepRooms)roomsIn[e.Key]=e.Value;
        Log.Clear();Log.AddRange(keepLog);forPlan=keepFor;
        return t;
    }
    // The den of room i: the kind (index into the biome's residents, lightest first) and how many it sends.
    public static Den Room(KistaPlan plan,int i,int rank,bool quiet,int kinds)
    {
        var t=EcologyTuning.Live.spawn;var r=plan.rooms[i];
        var den=new Den{rank=rank,count=1,why=""};
        if(i==0)Sync(plan);
        Sync(plan);
        if(!t.enabled || quiet){if(quiet)den.why="left empty (novice grace)";return den;}
        roomsIn[r.band]=(roomsIn.TryGetValue(r.band,out var n)?n:0)+1;
        float area=r.width*r.length;
        // Room size.
        if(area<=t.closeChamber && den.rank>=kinds-1 && kinds>1 && den.rank>0){den.rank--;den.why+=$"close chamber ({area:0} m2): no room for the heaviest; ";}
        if(area>=t.greatHall){den.count++;den.why+=$"great hall ({area:0} m2): one more; ";}
        // Party size.
        int party=Party;
        if(party>1)
        {
            float more=(party-1)*t.perExtraPlayer;
            int add=Mathf.FloorToInt(more)+(Chance(plan.seed,i,6160)<more-Mathf.Floor(more)?1:0);
            if(add>0){den.count+=add;den.why+=$"party of {party}: {add} more; ";}
        }
        Afford(r.band,ref den,r.id);
        return den;
    }
    // A long passage may hold a den of its own, of the lightest kind.
    public static bool Passage(KistaPlan plan,int w,out Den den)
    {
        var t=EcologyTuning.Live.spawn;var way=plan.ways[w];
        den=new Den{rank=0,count=1,why=""};
        Sync(plan);
        if(!t.enabled || t.passageChance<=0 || way.azure || way.steps==null || way.steps.Length<2)return false;
        if(way.a==0 || way.b==0 || way.a==plan.boss || way.b==plan.boss || plan.rooms[way.a].azure || plan.rooms[way.b].azure)return false;
        float length=Length(way);
        if(length<t.passageLength)return false;
        if(Chance(plan.seed,w,7310)>=t.passageChance)return false;
        den.why=$"passage {way.id} ({length:0} m): a den of its own; ";
        int band=plan.rooms[way.a].band;
        // A passage den is an extra: when the band cannot afford it, it is not placed at all.
        float cost=Threat(0,1);
        if(Spent(band)+cost>Budget(band)){Log.Add($"{way.id} band {band}: passage den refused, budget {Spent(band):0.#}/{Budget(band):0.#}");return false;}
        den.threat=cost;spent[band]=Spent(band)+cost;
        Log.Add($"{way.id} band {band}: kind 0 x1 threat {cost:0.#} ({Spent(band):0.#}/{Budget(band):0.#}) {den.why}");
        return true;
    }
    public static float Length(KistaPlan.Way way){float d=0;for(int j=1;j<way.steps.Length;j++)d+=Vector3.Distance(way.steps[j-1],way.steps[j]);return d;}
    static void Afford(int band,ref Den den,string id)
    {
        float budget=Budget(band),had=Spent(band);
        while(had+Threat(den.rank,den.count)>budget && den.count>1){den.count--;den.why+="band budget: one fewer; ";}
        while(had+Threat(den.rank,den.count)>budget && den.rank>0){den.rank--;den.why+="band budget: a lighter kind; ";}
        den.threat=Threat(den.rank,den.count);
        spent[band]=had+den.threat;
        Log.Add($"{id} band {band}: kind {den.rank} x{den.count} threat {den.threat:0.#} ({spent[band]:0.#}/{Budget(band):0.#}) {den.why}");
    }
    // ---- Habitat (sections 34 and 49.1) and den sites (section 51D) ------------------------------------------------
    public static int Habitats {get;private set;}
    public static int Sites {get;private set;}
    public static readonly List<string> HabitatLog=new();
    // Who keeps a room of this theme instead of the biome's resident of that rank, if anyone. A crypt keeps Skeletons, with a
    // Grave Knight over them in the deep; a chapel in the deep a Grave Knight; a den Spiders; a gallery's high vault Bats.
    public static MonsterDefinition HabitatKind(string theme,int rank,out MonsterDefinition leader)
    {
        leader=null;
        string kind=theme=="Ossuary"?"Skeleton":theme=="Chapel" && rank>=2?"Knight":theme=="Den" && rank>=1?"Spider":theme=="Gallery" && rank==0?"Bat":null;
        if(kind==null)return null;
        if(theme=="Ossuary" && rank>=2)leader=Resources.Load<MonsterDefinition>("Hunt/Knight");
        // Section 51D.4: deep down the den is a Brood Mother's, her Spiders about her.
        if(theme=="Den" && rank>=2)leader=Resources.Load<MonsterDefinition>("Hunt/Broodmother");
        return Resources.Load<MonsterDefinition>("Hunt/"+kind);
    }
    public static bool SiteTheme(string theme)=>theme is "Ossuary" or "Prison" or "Chapel" or "Shrine" or "Den" or "Barracks" or "Guard";
    // Called for each room's own den as it is placed. The number and the threat stay what the rules gave: only who it is changes.
    public static void Habitat(Transform world,HuntSpawner den,KistaPlan plan,int i,int rank,Transform room,bool plain,bool sunk)
    {
        var rules=EcologyTuning.Live.spawn;var r=plan.rooms[i];
        if(habitatPlan!=plan.expedition){habitatPlan=plan.expedition;Habitats=Sites=0;HabitatLog.Clear();}
        if(rules.habitats && plain)
        {
            var kind=HabitatKind(r.theme,rank,out var leader);
            if(kind && kind.prefab)
            {
                den.monster=kind;den.leader=leader;Habitats++;
                HabitatLog.Add($"{r.id} ({r.theme}, kind {rank}): {den.count} x {kind.title}{(leader?" under a "+leader.title:"")}");
            }
        }
        if(rules.sites && SiteTheme(r.theme))
        {
            float off=sunk?1.7f:2.7f;
            var site=DenSite.Place(DenSite.For(r.theme),r.id+" "+DenSite.For(r.theme),den.transform.position-room.forward*off-room.right*off,room.rotation,world,den,i,r.band);
            if(site)Sites++;
        }
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetHabitat(){Habitats=Sites=0;HabitatLog.Clear();habitatPlan="";}
    static string habitatPlan="";
}
