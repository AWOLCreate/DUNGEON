using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

public enum DungeonEventKind { Blackout, Passage, Hunt, Collapse, Awakening, Sluice, Procession }

// One kind of thing that can happen to an expedition while it is under way. All of it is data.
[System.Serializable]
public sealed class DungeonEventDefinition
{
    public DungeonEventKind kind;
    public string title="";
    // Relative chance among the events that are eligible at that moment.
    [Min(0)] public float weight=1;
    // Seconds before the same event may begin again, and how many times it may happen in one expedition.
    [Min(0)] public float cooldown=240;
    [Min(0)] public int most=2;
    // How long it lasts; zero for something that simply happens.
    [Min(0)] public float duration;
    // The director's threat (0-100) it needs, and how deep (0-1) the room it happens in must be.
    [Min(0)] public float threat;
    [Range(0,1)] public float depth;
    // Destination biome id it belongs to; empty for any.
    public string biome="";
}

[System.Serializable]
public sealed class EventTuning
{
    public static EventTuning Live=new();
    public bool enabled=true;
    // No event in the first minutes; then one is considered every so often, and after one the dungeon is left alone for a while.
    [Min(0)] public float quiet=150, every=45, rest=180;
    [Range(0,1)] public float chance=.5f;
    // Nothing is ever changed nearer than this to a living player, in metres.
    [Min(0)] public float clear=14;
    [Min(1)] public float huntStep=12;
    public DungeonEventDefinition[] events=
    {
        new(){kind=DungeonEventKind.Blackout,title="The Blackout",weight=3,cooldown=200,most=3,duration=45,threat=20},
        new(){kind=DungeonEventKind.Passage,title="The Forgotten Passage",weight=2,cooldown=300,most=2,depth=.15f},
        new(){kind=DungeonEventKind.Hunt,title="The Hunt",weight=2,cooldown=300,most=2,duration=120,threat=35},
        new(){kind=DungeonEventKind.Collapse,title="The Collapse",weight=1,cooldown=400,most=1,threat=30,depth=.2f},
        new(){kind=DungeonEventKind.Awakening,title="The Awakening",weight=2,cooldown=300,most=2},
        // The Drowned Cathedral's own (DungeonEventsCathedral.cs).
        new(){kind=DungeonEventKind.Sluice,title="The Sluice Fails",weight=3,cooldown=260,most=2,duration=75,threat=15,biome="CathedralBiome"},
        new(){kind=DungeonEventKind.Procession,title="The Procession",weight=3,cooldown=260,most=2,duration=240,biome="CathedralBiome"},
    };
    public DungeonEventDefinition For(DungeonEventKind kind){foreach(var e in events)if(e.kind==kind)return e;return null;}
}

// Something that has begun: where, when, and what it is holding on to.
public sealed class DungeonEventInstance
{
    public DungeonEventDefinition rule;
    public int room=-1;
    public float began,ends;
    public string subject="";
    public MonsterBrain hunter;
    public CathedralTide.Pool basin;
    public Penitent leader;
    public float nextStep;
    public bool Over;
}

// Phase IX: the dungeon's event director. It asks the threat director whether the moment is right, picks among the events that are
// possible just then, checks the consequences before committing to them, and remembers what happened for the rest of the expedition.
// It warns through the world (a sound, a light, a voice), never through a notice.
public sealed partial class DungeonEvents : MonoBehaviour
{
    public static DungeonEvents Live {get;private set;}
    public readonly List<DungeonEventInstance> Active=new();
    public readonly List<DungeonEventInstance> History=new();
    public readonly List<GameObject> Rubble=new();
    // Events considered and refused because their consequences failed the check.
    public int Refused {get;private set;}
    // What persists: how often each event has happened and which ways are blocked, by expedition.
    static string expedition="";
    static readonly Dictionary<DungeonEventKind,int> happened=new();
    static readonly Dictionary<DungeonEventKind,float> last=new();
    static readonly List<string> blocked=new();
    static int sequence;
    KistaWorld world;
    float next,born;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Wake()
    {
        if(Live)return;
        var home=new GameObject("Dungeon events");
        DontDestroyOnLoad(home);
        Live=home.AddComponent<DungeonEvents>();
    }
    public int Count(DungeonEventKind kind)=>happened.TryGetValue(kind,out int n)?n:0;
    public IReadOnlyList<string> Blocked=>blocked;
    public bool Running(DungeonEventKind kind)=>Active.Any(a=>a.rule.kind==kind);
    void Update()
    {
        var now=KistaWorld.Live;
        if(now!=world)
        {
            world=now;Active.Clear();Rubble.Clear();born=Time.time;next=0;
            if(world && world.plan!=null)
            {
                if(world.plan.expedition!=expedition){expedition=world.plan.expedition;happened.Clear();last.Clear();blocked.Clear();History.Clear();sequence=0;}
                // What fell earlier in this expedition is still lying there.
                foreach(string id in blocked.ToArray()){var way=world.plan.ways.FirstOrDefault(w=>w.id==id);if(way!=null)Pile(way,false);}
            }
        }
        if(!world || world.plan==null)return;
        for(int i=Active.Count-1;i>=0;i--)
        {
            Tend(Active[i]);
            if(Active[i].Over)Active.RemoveAt(i);
        }
        var rules=EventTuning.Live;
        // A party's dungeon has no events until they travel between machines.
        if(!rules.enabled || DungeonParty.Host || DungeonParty.Guest || Time.time<born+rules.quiet || Time.time<next)return;
        next=Time.time+rules.every;
        var director=DungeonDirector.Live;
        if(!director || !director.EventReady || Active.Count>0)return;
        var rng=new System.Random(unchecked(world.plan.seed*2749+world.plan.day*131+sequence++*17+9001));
        if(rng.NextDouble()>=rules.chance)return;
        var open=rules.events.Where(e=>Eligible(e,director.Threat)).ToList();
        // Tried in weighted order until one can really happen here and now.
        while(open.Count>0)
        {
            float total=open.Sum(e=>e.weight),roll=(float)rng.NextDouble()*total;
            var pick=open[^1];
            foreach(var e in open){roll-=e.weight;if(roll<0){pick=e;break;}}
            open.Remove(pick);
            if(Begin(pick.kind,rng)!=null){next=Time.time+rules.rest;return;}
        }
    }
    // The rules that do not depend on where: how often, how recently, how tense, and whose dungeon this is.
    public bool Eligible(DungeonEventDefinition e,float threat)
    {
        if(e==null || e.weight<=0 || Count(e.kind)>=e.most || threat<e.threat)return false;
        if(last.TryGetValue(e.kind,out float t) && Time.time-t<e.cooldown && Time.time>=t)return false;
        string biome=DestinationDefinition.Active && DestinationDefinition.Active.biome?DestinationDefinition.Active.biome.name:"";
        return e.biome=="" || e.biome==biome;
    }
    // Begins one event if a place for it can be found and its consequences pass. Also the tests' way in.
    public DungeonEventInstance Begin(DungeonEventKind kind,System.Random rng=null)
    {
        if(!world || world.plan==null || DungeonParty.Guest)return null;
        var rule=EventTuning.Live.For(kind);
        if(rule==null || Count(kind)>=rule.most)return null;
        rng??=new System.Random(unchecked(world.plan.seed*2749+sequence++*17+77));
        var e=new DungeonEventInstance{rule=rule,began=Time.time,ends=Time.time+rule.duration};
        bool ok=kind switch
        {
            DungeonEventKind.Blackout=>Blackout(e,rng),
            DungeonEventKind.Passage=>Passage(e,rng),
            DungeonEventKind.Hunt=>Hunt(e,rng),
            DungeonEventKind.Collapse=>Collapse(e,rng),
            DungeonEventKind.Sluice=>Sluice(e,rng),
            DungeonEventKind.Procession=>Procession(e,rng),
            _=>Awakening(e,rng)
        };
        if(!ok)return null;
        happened[kind]=Count(kind)+1;last[kind]=Time.time;
        History.Add(e);
        if(rule.duration>0)Active.Add(e);else e.Over=true;
        return e;
    }
    // ---- Helpers ----------------------------------------------------------------------------------------
    HashSet<int> Occupied(Transform[] rooms)
    {
        var set=new HashSet<int>();
        foreach(var at in DungeonDirector.Party())set.Add(DungeonDirector.RoomOf(world,rooms,at));
        return set;
    }
    bool Clear(Vector3 at)
    {
        float keep=EventTuning.Live.clear;
        foreach(var p in DungeonDirector.Party())if((p-at).sqrMagnitude<keep*keep)return false;
        return true;
    }
    static bool Ordinary(KistaPlan plan,int i)
    {
        var r=plan.rooms[i];
        return i!=0 && i!=plan.boss && !r.azure && r.theme!="Throne" && r.theme!="Vigil" && r.theme!="Gate";
    }
    int Hops(List<int>[] g,int from,HashSet<int> to)
    {
        int best=int.MaxValue;
        foreach(int t in to){if(t==from)return 0;if(DungeonDirector.Toward(g,from,t,out int h)>=0)best=Mathf.Min(best,h);}
        return best;
    }
    // ---- The Blackout -----------------------------------------------------------------------------------
    // An ordinary lit room beside the party, or the one they stand in, loses its fires for a while. Azure fires are never touched,
    // so nothing here can look like a boss hall, and the fires catch again by themselves.
    bool Blackout(DungeonEventInstance e,System.Random rng)
    {
        var gloom=DungeonDarkness.Live;
        if(!gloom)return false;
        var rooms=world.Rooms;var plan=world.plan;var g=DungeonDirector.Graph(plan);
        var party=Occupied(rooms);
        var near=Enumerable.Range(0,Mathf.Min(rooms.Length,plan.rooms.Count)).Where(i=>Ordinary(plan,i) && !gloom.Dark.Contains(i) && plan.rooms[i].depth>=e.rule.depth && Hops(g,i,party)<=1).ToList();
        while(near.Count>0)
        {
            int room=near[rng.Next(near.Count)];near.Remove(room);
            int out_=gloom.Blackout(room,e.rule.duration);
            if(out_==0)continue;
            e.room=room;e.subject=out_+" braziers";
            AudioCuePlayer.Play("Draft",rooms[room].position+Vector3.up*2,Bus.Environment,.7f);
            FxWorks.Event(DungeonEventKind.Blackout,rooms[room].position+Vector3.up*2);
            // What shuns the light comes to see: up to two idle creatures next door walk in. Nothing appears; they come on foot.
            int drawn=0;
            foreach(var b in FindObjectsByType<MonsterBrain>(FindObjectsInactive.Exclude))
            {
                if(drawn>=2 || !DungeonDirector.Unoccupied(b) || b.data.lightShy<=0 || !DungeonDirector.Suits(b.data,plan,room))continue;
                int from=DungeonDirector.RoomOf(world,rooms,b.Origin);
                if(from==room || DungeonDirector.Toward(g,from,room,out int hops)<0 || hops>1)continue;
                if(b.Resettle(rooms[room].position))drawn++;
            }
            return true;
        }
        return false;
    }
    // ---- The Forgotten Passage --------------------------------------------------------------------------
    // Something sealed gives way by itself, out of the party's sight: a treasury gate whose lever nobody has pulled, or a loose stone.
    // Both were laid with the dungeon and checked then, so nothing new is built and nothing can intersect.
    bool Passage(DungeonEventInstance e,System.Random rng)
    {
        var rooms=world.Rooms;var plan=world.plan;
        var sealed_=new List<Interactable>();
        foreach(var thing in Interactable.All)
        {
            if(!thing || !Clear(thing.transform.position))continue;
            int room=DungeonDirector.RoomOf(world,rooms,thing.transform.position);
            if(room<0 || plan.rooms[room].depth<e.rule.depth)continue;
            if(thing is DungeonGate gate && gate.mechanismOnly && gate.hint=="" && !gate.IsOpen || thing is SecretCache cache && !cache.Found)sealed_.Add(thing);
        }
        if(sealed_.Count==0)return false;
        var pick=sealed_.OrderBy(t=>t.id).ElementAt(rng.Next(sealed_.Count));
        if(pick is DungeonGate bars)bars.Drive(true);
        else if(!((SecretCache)pick).Reveal())return false;
        e.room=DungeonDirector.RoomOf(world,rooms,pick.transform.position);e.subject=pick.id;
        // Stone grinding somewhere: loud enough to turn a head, and creatures hear it as well.
        AudioCuePlayer.Play("Portcullis",pick.transform.position+Vector3.up,Bus.Environment,1);
        FxWorks.Event(DungeonEventKind.Passage,pick.transform.position+Vector3.up*.1f);
        Stimulus.Emit(pick.transform.position+Vector3.up,pick.transform,NoiseKind.Mechanism);
        return true;
    }
    // ---- The Hunt ---------------------------------------------------------------------------------------
    // One dangerous creature, at least two rooms off and out of sight, starts toward the party and keeps coming room by room,
    // on foot and by the doors it can use. It calls as it sets out: that is the warning.
    bool Hunt(DungeonEventInstance e,System.Random rng)
    {
        var rooms=world.Rooms;var plan=world.plan;var g=DungeonDirector.Graph(plan);
        var party=Occupied(rooms);
        MonsterBrain best=null;int least=int.MaxValue;
        foreach(var b in FindObjectsByType<MonsterBrain>(FindObjectsInactive.Exclude))
        {
            if(!DungeonDirector.Unoccupied(b) || b.data.tribe==Tribe.Scavenger || !Clear(b.transform.position))continue;
            int hops=Hops(g,DungeonDirector.RoomOf(world,rooms,b.Origin),party);
            // The Brute before the Hound at the same distance.
            int rank=hops*2+(b.data.tribe==Tribe.Brute?0:1);
            if(hops<2 || hops==int.MaxValue || rank>=least)continue;
            best=b;least=rank;
        }
        if(!best)return false;
        e.hunter=best;e.subject=best.data.tribe.ToString();e.room=DungeonDirector.RoomOf(world,rooms,best.Origin);
        best.Bay();FxWorks.Omen();
        e.nextStep=Time.time;
        return true;
    }
    void Tend(DungeonEventInstance e)
    {
        if(e.Over)return;
        if(e.basin!=null || e.leader){Drowned(e);return;}
        if(Time.time>=e.ends){e.Over=true;return;}
        if(e.rule.kind!=DungeonEventKind.Hunt)return;
        var b=e.hunter;
        // It ends when the hunter has found someone, or is dead.
        if(!b || b.Life.IsDead || b.Target){e.Over=true;return;}
        if(Time.time<e.nextStep || !DungeonDirector.Unoccupied(b))return;
        e.nextStep=Time.time+EventTuning.Live.huntStep;
        var rooms=world.Rooms;var plan=world.plan;var g=DungeonDirector.Graph(plan);
        int from=DungeonDirector.RoomOf(world,rooms,b.Origin);
        int goal=-1,least=int.MaxValue;
        foreach(int to in Occupied(rooms))
        {
            int step=DungeonDirector.Toward(g,from,to,out int hops);
            if(step>=0 && hops<least){least=hops;goal=step;}
        }
        // A room it cannot live in (too small, royal) is where the hunt stops.
        // Already in the party's room: it has only to notice them.
        if(goal<0)return;
        if(!DungeonDirector.Suits(b.data,plan,goal)){e.Over=true;return;}
        if(b.Resettle(rooms[goal].position)){e.room=goal;b.Bay();}
    }
    // ---- The Collapse -----------------------------------------------------------------------------------
    // A way that is not needed falls in. Not needed means: with it gone every room can still be reached from the entrance.
    // That is checked twice, on the plan before anything moves and on the walkable floor after; if the second check fails the rubble is taken away again.
    public static bool Spare(KistaPlan plan,KistaPlan.Way way,IEnumerable<string> gone)
    {
        var skip=new HashSet<string>(gone){way.id};
        var seen=new HashSet<int>{0};var queue=new Queue<int>();queue.Enqueue(0);
        while(queue.Count>0)
        {
            int at=queue.Dequeue();
            foreach(var w in plan.ways)
            {
                if(skip.Contains(w.id))continue;
                int next=w.a==at?w.b:w.b==at?w.a:-1;
                if(next>=0 && seen.Add(next))queue.Enqueue(next);
            }
        }
        return seen.Count==plan.rooms.Count;
    }
    bool Collapse(DungeonEventInstance e,System.Random rng)
    {
        var rooms=world.Rooms;var plan=world.plan;
        var party=Occupied(rooms);
        // The cathedral's sea gates are shut half the day: a way that is only spare because of one of them is not spare.
        var gated=CathedralWays.Gated(plan);var gone=gated.Count>0?blocked.Concat(gated).ToList():(IEnumerable<string>)blocked;
        var spare=plan.ways.Where(w=>!w.azure && !blocked.Contains(w.id) && !gated.Contains(w.id) && w.a<rooms.Length && w.b<rooms.Length && !party.Contains(w.a) && !party.Contains(w.b) && w.a!=plan.boss && w.b!=plan.boss &&
            Mathf.Max(plan.rooms[w.a].depth,plan.rooms[w.b].depth)>=e.rule.depth && Spare(plan,w,gone)).OrderBy(w=>w.id).ToList();
        while(spare.Count>0)
        {
            var way=spare[rng.Next(spare.Count)];spare.Remove(way);
            var mid=world.transform.TransformPoint(Middle(way,out _));
            if(!Clear(mid))continue;
            // Nothing living under it.
            bool under=false;
            foreach(var b in FindObjectsByType<MonsterBrain>(FindObjectsInactive.Exclude))under|=b && !b.Life.IsDead && (b.transform.position-mid).sqrMagnitude<5*5;
            if(under)continue;
            var pile=Pile(way,true);
            e.room=way.a;e.subject=way.id;
            pending=(e,pile,way,Time.frameCount+3);
            blocked.Add(way.id);
            return true;
        }
        return false;
    }
    (DungeonEventInstance e,GameObject pile,KistaPlan.Way way,int frame) pending;
    void LateUpdate()
    {
        // Two frames after the fall, once the floor has been cut: is every room still within reach of the entrance? If not, it did not happen.
        if(pending.pile==null || Time.frameCount<pending.frame)return;
        var (e,pile,way,_)=pending;pending=default;
        if(!world || !pile)return;
        var rooms=world.Rooms;bool whole=true;
        var path=new NavMeshPath();
        for(int i=1;i<rooms.Length && whole;i++)
            whole=NavMesh.CalculatePath(rooms[0].position,rooms[i].position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete;
        if(whole)return;
        Refused++;
        Rubble.Remove(pile);Destroy(pile);blocked.Remove(way.id);
        happened[DungeonEventKind.Collapse]=Mathf.Max(0,Count(DungeonEventKind.Collapse)-1);
        History.Remove(e);
        Debug.LogWarning($"IX collapse of {way.id} withdrawn: a room would have been cut off");
    }
    static Vector3 Middle(KistaPlan.Way way,out Vector3 along)
    {
        // The middle of its length, measured along its steps.
        float total=0;
        for(int i=1;i<way.steps.Length;i++)total+=Vector3.Distance(way.steps[i-1],way.steps[i]);
        float half=total*.5f;
        for(int i=1;i<way.steps.Length;i++)
        {
            float d=Vector3.Distance(way.steps[i-1],way.steps[i]);
            if(half<=d || i==way.steps.Length-1){along=(way.steps[i]-way.steps[i-1]).normalized;return Vector3.Lerp(way.steps[i-1],way.steps[i],d>0?Mathf.Clamp01(half/d):0);}
            half-=d;
        }
        along=Vector3.forward;return way.steps[0];
    }
    GameObject Pile(KistaPlan.Way way,bool loud)
    {
        var local=Middle(way,out var along);
        var root=new GameObject("Collapse "+way.id);
        root.transform.SetParent(world.transform,false);
        root.transform.localPosition=local;
        var flat=Vector3.ProjectOnPlane(along,Vector3.up);
        root.transform.localRotation=Quaternion.LookRotation(flat.sqrMagnitude>.01f?flat:Vector3.forward);
        // Furniture to the baker, a hole to the walkers.
        root.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild=true;
        var wall=root.AddComponent<BoxCollider>();wall.size=new Vector3(5,3.4f,2.2f);wall.center=Vector3.up*1.7f;
        var cut=root.AddComponent<NavMeshObstacle>();cut.shape=NavMeshObstacleShape.Box;cut.size=new Vector3(5,3.4f,2.6f);cut.center=wall.center;cut.carving=true;cut.carveOnlyStationary=false;
        root.AddComponent<SoundBarrier>();
        var stone=Resources.Load<Material>("Hunt/Masonry");var dark=Resources.Load<Material>("Hunt/Slate");
        var rng=new System.Random(way.id.GetHashCode());
        for(int i=0;i<20;i++)
        {
            var rock=GameObject.CreatePrimitive(i%3==0?PrimitiveType.Sphere:PrimitiveType.Cube);
            ColliderStrip.Strip(rock);
            rock.transform.SetParent(root.transform,false);
            float x=((float)rng.NextDouble()-.5f)*4.2f,z=((float)rng.NextDouble()-.5f)*1.9f;
            // Heaped: highest in the middle of its depth.
            float top=3.1f*(1-Mathf.Abs(z)/1.4f)*(.55f+.45f*(float)rng.NextDouble());
            float size=.55f+(float)rng.NextDouble()*.7f;
            rock.transform.localPosition=new Vector3(x,Mathf.Max(.25f,top-size*.4f)*(float)rng.NextDouble()+size*.3f,z);
            rock.transform.localScale=new Vector3(size,size*(.6f+.5f*(float)rng.NextDouble()),size*(.7f+.4f*(float)rng.NextDouble()));
            rock.transform.localRotation=Quaternion.Euler(rng.Next(360),rng.Next(360),rng.Next(360));
            var m=i%4==0?dark:stone;if(m)rock.GetComponent<Renderer>().sharedMaterial=m;
        }
        Rubble.Add(root);
        if(loud && Application.isPlaying)
        {
            var at=root.transform.position+Vector3.up*1.5f;
            AudioCuePlayer.Play("Smash",at,Bus.Environment,1);
            AudioCuePlayer.Play("Heavy",at,Bus.Environment,.9f);
            if(!FxWorks.Falls(at))HuntCue.Burst(at,new Color(.55f,.5f,.45f),40,Vector3.up);
            Stimulus.Emit(at,root.transform,NoiseKind.Mechanism);
        }
        return root;
    }
    // ---- The Awakening ----------------------------------------------------------------------------------
    // A shrine wakes: one already knelt at can be knelt at again, an untouched one gives more. Either is likelier to take, and says so.
    // It is a choice the party walks to, never something done to them.
    bool Awakening(DungeonEventInstance e,System.Random rng)
    {
        var rooms=world.Rooms;var plan=world.plan;
        var asleep=Interactable.All.OfType<Shrine>().Where(s=>s && !s.Awake && plan.rooms[Mathf.Max(0,DungeonDirector.RoomOf(world,rooms,s.transform.position))].depth>=e.rule.depth).OrderBy(s=>s.id).ToList();
        if(asleep.Count==0)return false;
        var shrine=asleep[rng.Next(asleep.Count)];
        // A shrine of fortune that wakes has a shard to give, when there is one to be had.
        var better=shrine.kind==ShrineKind.Fortune?SkillShards.Pick(rng):null;
        if(!shrine.Awaken(better && better.worldPrefab?better:null))return false;
        e.room=DungeonDirector.RoomOf(world,rooms,shrine.transform.position);e.subject=shrine.id;
        FxWorks.Woke(shrine.transform,shrine.glow?shrine.glow.color:Color.white);
        return true;
    }
}
