using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random=UnityEngine.Random;

// Section 35: territories instead of one room, and section 49: what a creature does when no player is near.
//
// Territory. A creature's first den is its Home. A species that roams (EcologyTuning senses: roamRooms) moves its den from
// room to connected room, never further than roamRooms joins from Home, resting between moves; a pack moves together.
// A move is MonsterBrain.Resettle: the whole way has to be a complete NavMesh path, the creature walks it, and nothing is
// ever placed. Species with roamRooms 0 (the Brute on its ground, the Crystalback on its seam, the Sentinel at its post,
// the ambushers) stay where they were put, as before. The leash is the definition's, scaled by the species' pursuit.
//
// Fidelity. PopulationLedger gives each creature a tier from the nearest living player (never the camera):
//   Full     everything, every frame.
//   Reduced  the same behaviour; it looks about less often.
//   Simple   resting or travelling only: it walks its mesh path corner to corner without body casts, looks about rarely,
//            starts no quarrels. Anything that needs more (a sound, a quarry, a blow, a trail, a door) puts it back to Full
//            behaviour on the spot, at the same place with the same health.
// Changing tier never moves a creature, heals it or makes another.
public sealed partial class MonsterBrain
{
    public SimTier Tier {get;internal set;}
    // Hurt or fighting, it stays at full fidelity until this time whatever the distance.
    internal float fullUntil;
    public Vector3 Home {get;private set;}
    public int HomeRoom {get;private set;}=-1;
    public int Roams {get;private set;}
    public int FarSteps {get;private set;}
    public int SoughtAllies {get;private set;}
    public float Leash=>data.leash*Senses.pursuit;
    public Vector3 EyePoint=>Eye;
    float ScanPace=>Tier==SimTier.Full?1:Tier==SimTier.Reduced?EcologyTuning.Live.tiers.reducedPace:EcologyTuning.Live.tiers.simplePace;
    bool homeSet,gateNear,hasRally;
    float nextRoam,nextGate,rallyBy,stallAt;
    bool travelled;
    Vector3 stallPos,wideFrom;float wideAt;
    // On the road and not getting anywhere (the last metre of a den on a ledge, a packmate in the way): true after a few seconds.
    bool Stalled()
    {
        // Shuffling against something is not getting anywhere either: it must also leave a 2 m circle every 12 s.
        if(stallAt<=0 || (Pos-wideFrom).sqrMagnitude>4){wideFrom=Pos;wideAt=Time.time;}
        else if(Time.time-wideAt>12)return true;
        if((Pos-stallPos).sqrMagnitude>.25f || stallAt<=0){stallPos=Pos;stallAt=Time.time;return false;}
        return Time.time-stallAt>3;
    }
    int graphSeen=-1,farAt;
    Vector3[] farWay;
    Vector3 farGoal,rally;
    static readonly List<int> options=new();
    static readonly List<float> weights=new();

    void Rooted()
    {
        if(homeSet && graphSeen==RoomGraph.Version)return;
        if(!homeSet){Home=Origin;homeSet=true;nextRoam=Time.time+Senses.roamEvery*Random.Range(.4f,1.2f);}
        // The plan grew overnight (or a trial changed the graph): rooms are looked up again and any stored way is dropped.
        graphSeen=RoomGraph.Version;HomeRoom=RoomGraph.RoomOf(Home);farWay=null;
    }
    // Traps a kind has learned the hard way this expedition: one of them was struck by it, and the rest keep clear.
    static readonly Dictionary<Tribe,HashSet<string>> learned=new();
    static string learnedFor="";
    public static int TrapsLearned(Tribe t)=>learned.TryGetValue(t,out var s)?s.Count:0;
    public int RoutesRefused {get;private set;}
    // Off: roamers take no notice of traps or of the day's losses (for comparison runs; the game leaves it on).
    public static bool TrapWary=true;
    // Going about unhurried: no quarry, not running for its life, not thrown about. What it knows of its own ground counts then.
    public bool AtAWalk=>!Target && !Tracking && State!=HuntState.Flee && State!=HuntState.Pursue && State!=HuntState.Flinch && State!=HuntState.Stagger && knock.sqrMagnitude<.0001f;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void TrapSense(){learned.Clear();learnedFor="";TrapDamage.Struck-=Learn;TrapDamage.Struck+=Learn;}
    static void Learn(TrapHit hit)
    {
        if(!hit.victim || !hit.victim.TryGetComponent<MonsterBrain>(out var m) || !m.data)return;
        if(learnedFor!=TrapLedger.Expedition){learned.Clear();learnedFor=TrapLedger.Expedition;}
        if(!learned.TryGetValue(m.data.tribe,out var set))learned[m.data.tribe]=set=new();
        set.Add(hit.trapId);
    }
    // A live trap this creature knows of: its own kind set it, it lies on its home ground, or its kind has been caught by it.
    public bool KnowsTrap(TrapMechanism t)
    {
        if(!t || !t.Live)return false;
        if(t.owner!="" && t.owner==data.tribe.ToString())return true;
        float ground=EcologyTuning.Live.homeGround;
        if(homeSet && (t.transform.position-Home).sqrMagnitude<=ground*ground)return true;
        return learnedFor==TrapLedger.Expedition && learned.TryGetValue(data.tribe,out var set) && set.Contains(t.id);
    }
    // Does the walk from here to there pass a trap it knows? Roaming is unhurried: it goes another way or stays.
    static NavMeshPath trapWay;
    public bool RouteClear(Vector3 to)=>!TrapOnWay(to);
    bool TrapOnWay(Vector3 to)
    {
        if(TrapMechanism.All.Count==0)return false;
        trapWay??=new NavMeshPath();
        if(!NavMesh.SamplePosition(Pos,out var a,1.5f,NavMesh.AllAreas) || !NavMesh.SamplePosition(to,out var b,3,NavMesh.AllAreas) ||
            !TrapPaths.Path(this,a.position,b.position,trapWay) || trapWay.status!=NavMeshPathStatus.PathComplete)return false;
        var corners=trapWay.corners;float berth=EcologyTuning.Live.trapBerth;
        foreach(var t in TrapMechanism.All)
        {
            if(!KnowsTrap(t))continue;
            // The trap's floor (a wire's whole span, a pit's cover), not the post it hangs from.
            var at=t.transform.position;float reach=berth;
            if(TrapPaths.Footprint(t,out var centre,out _,out var size)){at=centre;reach=berth+Mathf.Max(size.x,size.z)*.5f;}
            for(int i=1;i<corners.Length;i++)
            {
                var seg=corners[i]-corners[i-1];float len=seg.sqrMagnitude;
                var near=len<.0001f?corners[i]:corners[i-1]+seg*Mathf.Clamp01(Vector3.Dot(at-corners[i-1],seg)/len);
                if(Mathf.Abs(near.y-at.y)<2.5f && Flat(near-at).sqrMagnitude<reach*reach)return true;
            }
        }
        return false;
    }
    // Sections 49.2 and 49.3: a room whose keepers have just died is noticed by the neighbours. After a while (not into the
    // fight) the creatures next door think of moving sooner than they would have, and the empty room draws them.
    static readonly Dictionary<int,float> vacated=new();
    static int vacatedFor=-1;
    public static int Drawn {get;private set;}
    public static void Vacated(int room)
    {
        if(room<0 || !RoomGraph.Ready)return;
        if(vacatedFor!=RoomGraph.Version){vacated.Clear();vacatedFor=RoomGraph.Version;}
        vacated[room]=Time.time;
        float wait=EcologyTuning.Live.vacancyDelay;
        if(wait<=0)return;
        var near=RoomGraph.Neighbours(room);
        foreach(var m in group)
        {
            if(!m || m.Life.IsDead || m.Target || m.migrating || m.Senses.roamRooms<=0)continue;
            int at=RoomGraph.RoomOf(m.Origin);bool beside=false;
            foreach(int n in near)if(n==at){beside=true;break;}
            if(!beside)continue;
            float soon=Time.time+wait*Random.Range(.8f,1.6f);
            if(m.nextRoam>soon){m.nextRoam=soon;Drawn++;}
        }
    }
    // Without a quarry, with nothing to listen to and nothing to pick up: time to move on?
    bool Roam()
    {
        var row=Senses;
        // Where it first stood is its home ground, whether or not its kind roams (KnowsTrap reads it).
        if(!DungeonParty.Guest)Rooted();
        if(row.roamRooms<=0 || DungeonParty.Guest || !RoomGraph.Ready)return false;
        if(migrating){travelled=true;return false;}
        if(State!=HuntState.Idle && State!=HuntState.Patrol)return false;
        Rooted();
        // Just arrived: it rests in the new room before it thinks of moving again.
        if(travelled){travelled=false;nextRoam=Time.time+row.roamEvery*Random.Range(.6f,1.5f)/Mathf.Max(.5f,DungeonDirector.Activity);}
        if(Time.time<nextRoam || HomeRoom<0)return false;
        // The day has already cost the dungeon its share (to each other, to the ruins): nothing sets out until the night.
        if(TrapWary && !PopulationLedger.CasualtiesLeft)return false;
        // Rested: the next rest is as long again, give or take, and shorter in a restless dungeon.
        nextRoam=Time.time+row.roamEvery*Random.Range(.6f,1.5f)/Mathf.Max(.5f,DungeonDirector.Activity);
        // In a pack, the others follow the one that moves: only one of them chooses.
        if(row.packRoam)
            foreach(var peer in group)
                if(peer!=this && peer.data.tribe==data.tribe && !peer.Life.IsDead && peer.isActiveAndEnabled && (peer.migrating || peer.GetInstanceID()<GetInstanceID()) &&
                    (peer.Pos-Pos).sqrMagnitude<=data.callRange*data.callRange)return false;
        int here=RoomGraph.RoomOf(Origin);
        if(here<0)return false;
        options.Clear();weights.Clear();float total=0;
        foreach(int next in RoomGraph.Neighbours(here))
        {
            int hops=RoomGraph.Hops(HomeRoom,next);
            if(hops<0 || hops>row.roamRooms || !RoomGraph.Suits(data,next))continue;
            if(TrapWary && TrapOnWay(RoomGraph.Position(next))){RoutesRefused++;continue;}
            // Emptier rooms draw it (natural redistribution); rooms others already keep draw it less, so nobody piles up.
            int kept=0;
            foreach(var peer in group)
                if(peer!=this && !peer.Life.IsDead && !(row.packRoam && peer.data.tribe==data.tribe && (peer.Pos-Pos).sqrMagnitude<=data.callRange*data.callRange) &&
                    RoomGraph.RoomOf(peer.Origin)==next)kept++;
            float w=1f/(1+kept*2);
            if(kept==0 && vacatedFor==RoomGraph.Version && vacated.ContainsKey(next))w*=Mathf.Max(1,EcologyTuning.Live.vacancyPull);
            options.Add(next);weights.Add(w);total+=w;
        }
        if(options.Count==0)return false;
        float roll=Random.value*total;int pick=options[0];
        for(int i=0;i<options.Count;i++){roll-=weights[i];if(roll<=0){pick=options[i];break;}}
        // Its own corner of the room, not the middle everyone would choose.
        float spread=Mathf.Max(1,RoomGraph.Size(pick)*.22f);
        var off=Random.insideUnitCircle*spread;
        var den=RoomGraph.Position(pick)+new Vector3(off.x,0,off.y);
        if(!Resettle(den) && !Resettle(RoomGraph.Position(pick)))return false;
        travelled=true;stallAt=0;
        Roams++;
        if(row.packRoam)
            foreach(var peer in group)
            {
                if(peer==this || peer.data.tribe!=data.tribe || (peer.Pos-Pos).sqrMagnitude>data.callRange*data.callRange || !DungeonDirector.Unoccupied(peer))continue;
                var beside=Random.insideUnitCircle*2.2f;
                peer.Rooted();
                if(peer.Resettle(Origin+new Vector3(beside.x,0,beside.y)) || peer.Resettle(Origin)){peer.Roams++;peer.nextRoam=nextRoam;peer.travelled=true;peer.stallAt=0;}
            }
        return true;
    }
    // True when this frame was dealt with the simple way (section 49). False: run the full hunt.
    bool Distant()
    {
        if(Tier<SimTier.Simple || Target || Committed || Tracking || Carrying || knock.sqrMagnitude>.0001f || DungeonParty.Guest)return false;
        if(State!=HuntState.Idle && State!=HuntState.Patrol && State!=HuntState.Migrate)return false;
        // A shut door near by is worked (or balked at) by the full behaviour.
        if(Time.time>=nextGate)
        {
            nextGate=Time.time+.5f;gateNear=false;
            foreach(var gate in DungeonGate.Gates)
                if(!gate.IsOpen && (gate.transform.position-Pos).sqrMagnitude<16){gateNear=true;break;}
            // Somebody beside it is on the move: it behaves in full too, so it shifts about and is not a post in the way.
            if(!gateNear)
                foreach(var peer in group)
                    if(peer!=this && !peer.Life.IsDead && peer.State!=HuntState.Idle && (peer.Pos-Pos).sqrMagnitude<25){gateNear=true;break;}
        }
        if(gateNear)return false;
        if(Time.time>=nextScan)Scan();
        if(Target)return false;
        // Away from its den with no road set (sent back to a post, home from a chase): the full behaviour walks it there.
        if(!migrating && Flat(Origin-Pos).sqrMagnitude>16)return false;
        if(!migrating)
        {
            if(State!=HuntState.Idle)Enter(HuntState.Idle);
            Roam();
            return true;
        }
        if(farWay==null || farGoal!=Origin)
        {
            farWay=null;
            if(NavMesh.SamplePosition(Pos,out var a,1.5f,NavMesh.AllAreas) && NavMesh.SamplePosition(Origin,out var b,1.5f,NavMesh.AllAreas) &&
                TrapPaths.Path(this,a.position,b.position,path) && path.status==NavMeshPathStatus.PathComplete)farWay=path.corners;
            // No whole way any more (the floor changed): it stays where it has got to. It is never put anywhere.
            if(farWay==null){migrating=false;Origin=Pos;Enter(HuntState.Idle);return true;}
            farAt=1;farGoal=Origin;
            if(State!=HuntState.Migrate)Enter(HuntState.Migrate);
        }
        if(farAt>=farWay.Length || Time.time>migrateBy || Stalled())
        {
            if(Flat(Origin-Pos).magnitude>=1)Origin=Pos;
            migrating=false;farWay=null;
            Enter(HuntState.Idle);
            return true;
        }
        var to=farWay[farAt]-Pos;
        float step=data.speed*.5f*Chill*Time.deltaTime;
        if(to.magnitude<=step){transform.position=farWay[farAt];farAt++;}
        else{transform.position=Pos+to.normalized*step;Turn(Flat(to),data.turnSpeed);}
        Goal=Origin;FarSteps++;
        return true;
    }
    // Its den can no longer be walked to (the floor changed overnight): it makes its stand where it is. Nothing is moved.
    internal void Strand(){migrating=false;farWay=null;Origin=Pos;}
    // Section 35: hurt and running, a creature that keeps company makes for its kin rather than an empty den.
    void SeekAllies()
    {
        var row=Senses;hasRally=false;
        if(row.seekAllies<=0)return;
        float best=row.seekAllies*row.seekAllies;MonsterBrain friend=null;
        foreach(var peer in group)
        {
            if(peer==this || peer.Life.IsDead || peer.data.tribe!=data.tribe)continue;
            float d=(peer.Pos-Pos).sqrMagnitude;
            // Kin already beside it are no help to run to.
            if(d<36 || d>=best || !Walkable(peer.Pos))continue;
            best=d;friend=peer;
        }
        if(!friend)return;
        hasRally=true;rally=friend.Pos;SoughtAllies++;
        rallyBy=Time.time+Mathf.Sqrt(best)/Mathf.Max(.5f,data.speed)+4;
        fleeUntil=Mathf.Max(fleeUntil,rallyBy);
    }
    // Running to its kin, in or out of its pursuer's sight. True while it is still on the way.
    bool Rallying()
    {
        if(!hasRally)return false;
        if(State!=HuntState.Flee || Committed){hasRally=false;return false;}
        if(Flat(rally-Pos).magnitude>3 && Time.time<rallyBy)
        {
            lost=Mathf.Max(lost,Time.time+1);
            Go(rally,data.speed*1.05f);
            return true;
        }
        // Arrived: kin in earshot are told where the trouble was last seen (what it knows, not where the quarry is now).
        hasRally=false;
        Calls++;
        Stimulus.Emit(Eye,transform,NoiseKind.Shout);
        foreach(var peer in group)
        {
            if(peer==this || peer.Life.IsDead || peer.Target || peer.data.tribe!=data.tribe || (peer.Pos-Pos).sqrMagnitude>data.callRange*data.callRange)continue;
            if(peer.State==HuntState.Flinch || peer.State==HuntState.Stagger || peer.Committed)continue;
            peer.HeardAt=last;peer.HeardTime=Time.time;peer.HeardKind=NoiseKind.Shout;
            peer.Suspicion=1;
            peer.Enter(HuntState.Investigate);
        }
        Enter(HuntState.Position);
        return false;
    }
}
