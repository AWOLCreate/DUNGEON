using System.Collections.Generic;
using UnityEngine;

// Phase IX: what a restless dungeon is allowed to do about it. Everything here moves a living creature along the floor
// or adds an arrival by a stated rule at a den. Nothing is made stronger, nothing dead comes back, nothing appears in view.
[System.Serializable]
public sealed class PressureTuning
{
    public static PressureTuning Live=new();
    public bool enabled=true;
    // While the threat is at least "active", one idle creature at a time is drawn a room nearer the party, this often (seconds).
    [Min(1)] public float drawEvery=40;
    // It sets off only from at least this far from every player.
    [Min(0)] public float unseen=16;
    // Share of living creatures that change den overnight, and what each further night adds.
    [Range(0,1)] public float nightShare=.3f, nightStep=.15f;
    // Arrivals from the new depths per night after the first, and the most in one night.
    [Min(0)] public int nightArrivals=1, arrivalCap=3;
    // Smallest side of a room a Brute, and anything else, will take as a den.
    [Min(0)] public float bruteRoom=12, smallRoom=6;
}

public sealed partial class DungeonDirector
{
    public int Drawn {get;private set;}
    public int Wandered {get;private set;}
    public int Arrived {get;private set;}
    // Night arrivals not sent because the population was already at the night's target.
    public int Held {get;private set;}
    // Dynamic events may begin only when the dungeon is neither resting nor already in a fight.
    public bool EventReady=>Threat>=DirectorTuning.Live.uneasy && Mood!=Mood.Relief && Mood!=Mood.Intense;
    KistaWorld watched;
    int watchedDay;
    float nextDraw;
    void Respond()
    {
        var world=KistaWorld.Live;var rules=PressureTuning.Live;
        if(!world || world.plan==null || !rules.enabled){watched=null;return;}
        if(world!=watched){watched=world;watchedDay=world.plan.day;nextDraw=Time.time+rules.drawEvery;return;}
        if(world.plan.day>watchedDay){watchedDay=world.plan.day;Overnight(world);}
        if(Time.time<nextDraw)return;
        nextDraw=Time.time+rules.drawEvery*(Mood==Mood.Hunting?.6f:1);
        if(Threat>=DirectorTuning.Live.active && Mood!=Mood.Relief && Mood!=Mood.Intense)Draw(world);
    }
    public static int RoomOf(KistaWorld world,Transform[] rooms,Vector3 at)
    {
        int best=-1;float nearest=float.MaxValue;
        for(int i=0;i<rooms.Length && i<world.plan.rooms.Count;i++)
        {
            var r=world.plan.rooms[i];var local=rooms[i].InverseTransformPoint(at);
            if(Mathf.Abs(local.z)<r.length/2 && Mathf.Abs(local.x)<r.width/2 && local.y>=-.5f && local.y<r.height)return i;
            float d=(rooms[i].position-at).sqrMagnitude;
            if(d<nearest){nearest=d;best=i;}
        }
        return best;
    }
    // A den has to be a room this kind can live in: never the gate, never a royal hall, and big enough for its body.
    public static bool Suits(MonsterDefinition kind,KistaPlan plan,int room)
    {
        if(room<=0 || room>=plan.rooms.Count || room==plan.boss)return false;
        var r=plan.rooms[room];
        if(r.azure || r.theme=="Throne" || r.theme=="Gate")return false;
        if(CathedralPlan.Here(plan) && !CathedralDens.Suits(kind.tribe,plan,room))return false;
        var rules=PressureTuning.Live;
        return Mathf.Min(r.width,r.length)>=(kind.tribe==Tribe.Brute?rules.bruteRoom:rules.smallRoom);
    }
    internal static List<int>[] Graph(KistaPlan plan)
    {
        var g=new List<int>[plan.rooms.Count];
        for(int i=0;i<g.Length;i++)g[i]=new();
        foreach(var w in plan.ways)if(w.a>=0 && w.b>=0 && w.a<g.Length && w.b<g.Length){g[w.a].Add(w.b);g[w.b].Add(w.a);}
        return g;
    }
    // The next room on the shortest way from one room to another, and how many rooms away that is. -1 when there is none.
    internal static int Toward(List<int>[] g,int from,int to,out int hops)
    {
        hops=0;
        if(from<0 || to<0 || from==to)return -1;
        var prev=new int[g.Length];
        for(int i=0;i<prev.Length;i++)prev[i]=-1;
        var queue=new Queue<int>();
        queue.Enqueue(to);prev[to]=to;
        while(queue.Count>0)
        {
            int at=queue.Dequeue();
            if(at==from)break;
            foreach(int next in g[at])if(prev[next]<0){prev[next]=at;queue.Enqueue(next);}
        }
        if(prev[from]<0)return -1;
        for(int at=from;at!=to;at=prev[at])hops++;
        return prev[from];
    }
    internal static List<Vector3> Party()
    {
        var list=new List<Vector3>();
        foreach(var p in FindObjectsByType<PlayerAttack>(FindObjectsInactive.Exclude))
            if(p.TryGetComponent<Health>(out var h) && !h.IsDead)list.Add(p.transform.position);
        return list;
    }
    internal static bool Unoccupied(MonsterBrain b)=>b && b.isActiveAndEnabled && b.data && !b.Life.IsDead && !b.Target && !b.Migrating &&
        (b.State==HuntState.Idle || b.State==HuntState.Patrol);
    // One idle creature, the one with the shortest way to go, moves its den one room nearer the party.
    // It walks the whole way; into the room the party is standing in only when the dungeon is hunting.
    public bool Draw(KistaWorld world)
    {
        var party=Party();
        if(party.Count==0 || DungeonParty.Guest)return false;
        var rooms=world.Rooms;var plan=world.plan;var g=Graph(plan);var rules=PressureTuning.Live;
        var occupied=new HashSet<int>();
        foreach(var at in party)occupied.Add(RoomOf(world,rooms,at));
        MonsterBrain chosen=null;int goal=-1,least=int.MaxValue;
        foreach(var b in FindObjectsByType<MonsterBrain>(FindObjectsInactive.Exclude))
        {
            if(!Unoccupied(b))continue;
            bool near=false;
            foreach(var at in party)near|=(at-b.transform.position).sqrMagnitude<rules.unseen*rules.unseen;
            if(near)continue;
            int from=RoomOf(world,rooms,b.Origin);
            foreach(int to in occupied)
            {
                int next=Toward(g,from,to,out int hops);
                if(next<0 || hops>=least || !Suits(b.data,plan,next))continue;
                if(occupied.Contains(next) && Mood!=Mood.Hunting)continue;
                chosen=b;goal=next;least=hops;
            }
        }
        if(!chosen || !chosen.Resettle(rooms[goal].position))return false;
        Drawn++;
        return true;
    }
    // The night the dungeon grew: some of the living change dens, and something may come up from the new depths.
    public void Overnight(KistaWorld world)
    {
        // Section 49: the once-per-night population update (stable night id; a second call for the same night does nothing).
        if(!DungeonParty.Guest)PopulationLedger.Night(world);
        Relocate(world);
    }
    void Relocate(KistaWorld world)
    {
        if(DungeonParty.Guest)return;
        var rooms=world.Rooms;var plan=world.plan;var g=Graph(plan);var rules=PressureTuning.Live;
        var rng=plan.Stream(4242);
        var party=Party();
        var occupied=new HashSet<int>();
        foreach(var at in party)occupied.Add(RoomOf(world,rooms,at));
        float share=Mathf.Clamp01(rules.nightShare+rules.nightStep*Mathf.Max(0,plan.day-2));
        var options=new List<int>();
        foreach(var b in FindObjectsByType<MonsterBrain>(FindObjectsInactive.Exclude))
        {
            if(!Unoccupied(b) || rng.NextDouble()>=share)continue;
            int from=RoomOf(world,rooms,b.Origin);
            if(from<0)continue;
            options.Clear();
            foreach(int next in g[from])if(Suits(b.data,plan,next) && !occupied.Contains(next))options.Add(next);
            if(options.Count==0)continue;
            if(b.Resettle(rooms[options[rng.Next(options.Count)]].position))Wandered++;
        }
        // Arrivals take a den in the deepest rooms that were already there, as if they had come up out of the new ones.
        int arrivals=Mathf.Min(rules.arrivalCap,rules.nightArrivals*(plan.day-1));
        // Section 50: overnight additions share the regional accounting. The night may not lift the living population past
        // the day's target (100, 110, 120, then 130% of the initial figure).
        int spare=PopulationLedger.NightRoom(world);
        if(arrivals>spare){Held+=arrivals-Mathf.Max(0,spare);arrivals=Mathf.Max(0,spare);}
        var residents=world.biomeResidents;
        if(arrivals<=0 || residents==null || residents.Length==0)return;
        var dens=new List<int>();
        for(int i=1;i<plan.rooms.Count;i++)
        {
            var r=plan.rooms[i];
            if(r.day>=plan.day || occupied.Contains(i) || !Suits(residents[0],plan,i))continue;
            bool close=false;
            foreach(var at in party)close|=(at-rooms[i].position).sqrMagnitude<20*20;
            if(!close)dens.Add(i);
        }
        dens.Sort((a,b)=>plan.rooms[b].depth.CompareTo(plan.rooms[a].depth));
        for(int n=0;n<arrivals && dens.Count>0;n++)
        {
            int pick=rng.Next(Mathf.Max(1,Mathf.CeilToInt(dens.Count/3f)));
            int room=dens[pick];dens.RemoveAt(pick);
            var r=plan.rooms[room];
            int rank=Mathf.Min(residents.Length-1,r.depth>.68f?2:room<3?0:1);
            // Early campaigns: of a night's arrivals only the first may be a Brute (NoviceGrace.Ramping).
            if(rank==2 && n>0 && NoviceGrace.Ramping)rank=1;
            while(rank>0 && !Suits(residents[rank],plan,room))rank--;
            var den=HuntSpawner.Place(residents[rank].tribe,rooms[room].position,world.transform);
            den.monster=CreatureVariants.Pick(residents[rank],r.depth,plan.day,CreatureVariants.Stream(plan.seed,plan.day,room+5000),DungeonDarkness.IsDark(plan,room),true,out den.leader);den.name=r.id+" Night "+plan.day;den.triggerDistance=32;den.addition=true;
            Arrived++;
        }
    }
}
