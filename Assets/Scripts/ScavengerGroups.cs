using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Section 44: intelligent Scavengers act as groups.
//   Members      the group's actual creatures: living spawned bodies and den places not yet filled (a den that has not woken
//                still holds its creature). A dead member is gone; an eliminated group (no member left) does nothing.
//   Knowledge    what members saw and heard: a player seen at a place, a fight heard, an ally's death, a trap of theirs made
//                safe. Each fact is known by the members who perceived it, and passes to another member only within
//                commRange with a clear line between them (or in the same room): no mind reading through walls.
//   Roles        reserved per tactic (Observer, Flanker, WirePlacer, Hider, Guard, Retreat, Baiter). A member holds at most
//                one; a tactic whose required role finds nobody is simplified (optional roles dropped) or abandoned.
//   Reactions    a member killed costs morale and draws survivors that heard it to the place; a group whose hider was
//                spotted is discovered and its encounter reacts; a wounded member takes the Retreat role.
// Less intelligent creatures (every tribe not in AmbushTuning.thinkers) are never put in a group: they keep MonsterBrain's
// own simple triggers (sight, sound, territory, lying in wait).
public enum ScavRole { None, Observer, Flanker, WirePlacer, Hider, Guard, Retreat, Baiter }

public sealed class ScavMember
{
    public string id;
    MonsterBrain body;bool hadBody;
    // Once a member has had a body, losing it (a carved corpse cleared away) is death, never a return to the den.
    public MonsterBrain brain {get=>body;set{body=value;if(value){hadBody=true;if(post.Length>0)PopulationLedger.Reserve(value,post);}}}
    // Section 44 with the ecology ledger: one squad per actor. Held by another squad (an event, another ambush) = not free.
    public bool HeldElsewhere(string by)=>brain && PopulationLedger.ReservedBy(brain) is string r && r.Length>0 && r!=by;
    public HuntSpawner den;       // the den it belongs to (its place there until it wakes)
    public int room=-1;           // its den room
    public ScavRole role;
    public string post="";        // the encounter it is posted to
    public bool dead;
    public bool retreating;   // on its way back to the den, wounded
    public bool Spawned=>brain;
    public bool Alive=>!dead && (brain?!brain.Life.IsDead:!hadBody);
    public Vector3 Where=>brain?brain.transform.position:den?den.transform.position:Vector3.zero;
    public Vector3 Eye=>Where+Vector3.up*(brain && brain.data?brain.data.height*.73f:1);
    public float Health01=>brain?brain.Life.CurrentHealth/(float)Mathf.Max(1,brain.Life.maxHealth):1;
}

public sealed class ScavFact
{
    public string kind;           // "seen", "heard", "fight", "loss", "safe", "open", "cleared", "loot"
    public Vector3 at;
    public int room=-1,day;
    public float time;
    public string about="";
    public readonly HashSet<string> knownBy=new();
    public override string ToString()=>$"{kind} {about} room {room} day {day} known by {knownBy.Count}";
}

public sealed class ScavGroup
{
    public string id;
    public Tribe tribe;
    public readonly List<ScavMember> members=new();
    public readonly List<int> dens=new();
    public readonly List<int> territory=new();
    public readonly List<ScavFact> facts=new();
    public float morale=1;
    public bool discovered;
    public float discoveredAt=-1;
    public int losses;
    public IEnumerable<ScavMember> Alive=>members.Where(m=>m.Alive);
    public int Survivors=>members.Count(m=>m.Alive);
    // Eliminated only when the population ledger (sections 49-50, the authority on who lives) agrees no den of the group
    // has a living creature or a place left to send.
    public bool Eliminated=>Survivors==0 && !members.Select(m=>m.den).Where(d=>d).Distinct().Any(d=>PopulationLedger.GroupAlive(d.GetInstanceID()));
    public bool Wounded=>Alive.Any() && Alive.Average(m=>m.Health01)<AmbushTuning.Live.woundedAt;
    // What the group as a whole can act on: facts at least one surviving member knows.
    public IEnumerable<ScavFact> Known=>facts.Where(f=>f.knownBy.Any(k=>members.Any(m=>m.id==k && m.Alive)));
    public ScavMember Holder(ScavRole r)=>members.FirstOrDefault(m=>m.Alive && m.role==r);
    public void ClearRoles(string post=null){foreach(var m in members)if(post==null || m.post==post){if(m.brain && m.post.Length>0)PopulationLedger.Release(m.brain,m.post);m.role=ScavRole.None;m.post="";}}
    public override string ToString()=>$"{id} ({tribe}) {Survivors}/{members.Count} alive, dens [{string.Join(",",dens)}], territory [{string.Join(",",territory)}], morale {morale:F2}{(discovered?" discovered":"")}";

    // ---- Roles --------------------------------------------------------------------------------------------------------
    // Reserves members for a tactic's roles by utility (health, nearness to the post, not already busy, not wounded for a
    // forward role). Required roles must all be filled or nothing is reserved; optional ones are filled when someone is free.
    public bool Reserve(string post,Vector3 at,ScavRole[] required,ScavRole[] optional,out string why,out List<ScavMember> got)
    {
        why="";got=new();
        var free=Alive.Where(m=>m.role==ScavRole.None && !m.HeldElsewhere(post)).ToList();
        var tune=AmbushTuning.Live;
        float Score(ScavMember m,ScavRole r)
        {
            float s=m.Health01*2-Vector3.Distance(m.Where,at)*.02f;
            bool forward=r==ScavRole.Hider || r==ScavRole.Flanker;
            if(r==ScavRole.Baiter)s+=m.Health01<tune.woundedAt?3:0;   // a wounded member is the best lure for a false retreat
            if(forward && m.Health01<tune.woundedAt)s-=5;
            if(r==ScavRole.Observer || r==ScavRole.Retreat)s+=m.Health01<tune.woundedAt?1:0;
            return s;
        }
        var picked=new List<(ScavMember m,ScavRole r)>();
        foreach(var r in required)
        {
            var best=free.Where(m=>!picked.Any(p=>p.m==m)).OrderByDescending(m=>Score(m,r)).FirstOrDefault();
            if(best==null || (r==ScavRole.Hider || r==ScavRole.Flanker) && best.Health01<tune.woundedAt){why="missing role "+r+" (no fit surviving member)";return false;}
            picked.Add((best,r));
        }
        foreach(var r in optional??new ScavRole[0])
        {
            var best=free.Where(m=>!picked.Any(p=>p.m==m)).OrderByDescending(m=>Score(m,r)).FirstOrDefault();
            if(best!=null)picked.Add((best,r));
        }
        foreach(var (m,r) in picked){m.role=r;m.post=post;if(m.brain)PopulationLedger.Reserve(m.brain,post);got.Add(m);}
        return true;
    }

    // ---- Knowledge ----------------------------------------------------------------------------------------------------
    public ScavFact Learn(string kind,Vector3 at,int room,int day,string about,ScavMember by,float merge=3)
    {
        var f=facts.FirstOrDefault(x=>x.kind==kind && x.about==about && x.room==room && (x.at-at).sqrMagnitude<merge*merge);
        if(f==null){f=new ScavFact{kind=kind,at=at,room=room,day=day,about=about,time=Time.time};facts.Add(f);}
        else {f.at=at;f.time=Time.time;f.day=day;}
        if(by!=null)f.knownBy.Add(by.id);
        if(facts.Count>200)facts.RemoveAt(0);
        return f;
    }
    // Members pass on what they know to those near enough to tell: within range and with a clear line, or in the same room.
    public int Share(System.Func<Vector3,int> roomOf)
    {
        int passed=0;var tune=AmbushTuning.Live;
        var alive=Alive.Where(m=>m.Spawned).ToList();
        for(int i=0;i<alive.Count;i++)for(int j=i+1;j<alive.Count;j++)
        {
            var a=alive[i];var b=alive[j];
            if(!CanTalk(a,b,roomOf,tune.commRange))continue;
            foreach(var f in facts)
            {
                bool ka=f.knownBy.Contains(a.id),kb=f.knownBy.Contains(b.id);
                if(ka==kb)continue;
                f.knownBy.Add(ka?b.id:a.id);passed++;
            }
        }
        return passed;
    }
    // Strictly inside a room's volume (no nearest-room fallback): two members count as sharing a room only when both are
    // really in it, so a wall between them is never talked through.
    public static int Within(KistaWorld w,Transform[] rooms,Vector3 at)
    {
        for(int i=0;i<rooms.Length && i<w.plan.rooms.Count;i++)
        {
            var r=w.plan.rooms[i];var local=rooms[i].InverseTransformPoint(at);
            if(Mathf.Abs(local.z)<r.length/2 && Mathf.Abs(local.x)<r.width/2 && local.y>=-.5f && local.y<r.height)return i;
        }
        return -1;
    }
    public static bool CanTalk(ScavMember a,ScavMember b,System.Func<Vector3,int> roomOf,float range)
    {
        if(a==null || b==null || !a.Alive || !b.Alive)return false;
        if((a.Where-b.Where).sqrMagnitude>range*range)return false;
        if(roomOf!=null){int ra=roomOf(a.Where);if(ra>=0 && ra==roomOf(b.Where))return true;}
        return TrapAnchors.Sight(a.Eye,b.Eye);
    }
}

// Builds and keeps the groups of the live dungeon. Owned by AmbushDirector (single authority: host or solo).
public static class ScavengerGroups
{
    public static readonly List<ScavGroup> All=new();
    public static bool Thinks(Tribe t)=>AmbushTuning.Live.thinkers!=null && System.Array.IndexOf(AmbushTuning.Live.thinkers,t)>=0;
    public static ScavGroup Of(MonsterBrain b)=>b?All.FirstOrDefault(g=>g.members.Any(m=>m.brain==b)):null;
    public static ScavMember Member(MonsterBrain b)=>b?All.SelectMany(g=>g.members).FirstOrDefault(m=>m.brain==b):null;
    public static void Clear()=>All.Clear();
    // Den places not yet filled: what the den will still send, less the bodies it already sent.
    public static int Unspawned(HuntSpawner den)
    {
        if(!den || !den.monster || !den.enabled && den.Complete)return 0;
        if(den.enabled)return den.Pending;   // the den's own count of places not yet sent (population ledger)
        int sent=den.GetComponentsInChildren<MonsterBrain>(true).Length;
        return Mathf.Max(0,den.count-sent);
    }
    // Groups form from dens of thinking tribes whose rooms are within groupHops of each other.
    public static void Form(KistaWorld w)
    {
        var plan=w.plan;var rooms=w.Rooms;var g=DungeonDirector.Graph(plan);var tune=AmbushTuning.Live;
        var dens=w.GetComponentsInChildren<HuntSpawner>(true).Where(d=>d.monster && Thinks(d.monster.tribe)).ToList();
        foreach(var den in dens)
        {
            if(All.Any(x=>x.members.Any(m=>m.den==den)))continue;
            int room=DungeonDirector.RoomOf(w,rooms,den.transform.position);
            var group=All.FirstOrDefault(x=>x.tribe==den.monster.tribe && x.dens.Any(d=>Hops(g,d,room)<=tune.groupHops));
            if(group==null){group=new ScavGroup{id="G-"+(room>=0?plan.rooms[room].id:den.name),tribe=den.monster.tribe};All.Add(group);
                // Morale and discovery carry over from the saved book (a reload keeps what the group has learned).
                var saved=AmbushLedger.Groups.FirstOrDefault(x=>x.id==group.id);if(saved!=null){group.morale=saved.morale;group.discovered=saved.discovered;}}
            if(!group.dens.Contains(room))group.dens.Add(room);
            int places=Mathf.Max(1,den.count);
            for(int k=0;k<places;k++)group.members.Add(new ScavMember{id=$"{group.id}/{den.name}#{k}",den=den,room=room});
            group.territory.Clear();
            for(int i=0;i<plan.rooms.Count;i++)if(group.dens.Any(d=>Hops(g,d,i)<=tune.territoryHops))group.territory.Add(i);
        }
        Bind(w);
    }
    // Spawned bodies take the places of their den, in order.
    public static void Bind(KistaWorld w)
    {
        foreach(var group in All)foreach(var den in group.members.Select(m=>m.den).Where(d=>d).Distinct())
        {
            var bodies=den.GetComponentsInChildren<MonsterBrain>(true).ToList();
            var places=group.members.Where(m=>m.den==den).ToList();
            foreach(var b in bodies)
            {
                if(places.Any(m=>m.brain==b))continue;
                var empty=places.FirstOrDefault(m=>!m.brain && !m.dead);
                if(empty!=null)empty.brain=b;
            }
        }
    }
    public static List<int>[] Graph(KistaPlan plan)=>DungeonDirector.Graph(plan);
    public static int Hops(List<int>[] g,int from,int to)
    {
        if(from<0 || to<0)return int.MaxValue;
        if(from==to)return 0;
        DungeonDirector.Toward(g,from,to,out int hops);
        return hops>0?hops:int.MaxValue;
    }
}
