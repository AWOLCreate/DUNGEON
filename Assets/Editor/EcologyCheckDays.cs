using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// EcologyCheck, pass 2 (DungeonScene):
//   -executeMethod EcologyCheck.Paths   stairs, a door, a barrier, and the rooms nothing may settle in, on the generated mesh
//   -executeMethod EcologyCheck.Days    several days and nights with nobody near (-ecoRepl on|off, -ecoDaySeconds N, -ecoDays N)
//   -executeMethod EcologyCheck.Perf    frame time and allocation per fidelity tier with N creatures (-ecoN N). Indicative only:
//                                       the editor in batch mode, no rendering, not a player build.
public static partial class EcologyCheck
{
    static float Along(Vector3 a,Vector3 b,out Vector3[] corners)
    {
        corners=null;
        var path=new NavMeshPath();
        if(!NavMesh.SamplePosition(a,out var x,3,NavMesh.AllAreas) || !NavMesh.SamplePosition(b,out var y,3,NavMesh.AllAreas) ||
           !NavMesh.CalculatePath(x.position,y.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)return -1;
        corners=path.corners;float d=0;
        for(int i=1;i<corners.Length;i++)d+=Vector3.Distance(corners[i-1],corners[i]);
        return d;
    }
    static bool Level(Vector3 at)=>NavMesh.SamplePosition(at,out var hit,1,NavMesh.AllAreas) && Mathf.Abs(hit.position.y-at.y)<.35f && Flat(hit.position,at)<.5f;
    static Vector3 PointAlong(Vector3[] corners,float metres,out Vector3 dir)
    {
        dir=Vector3.forward;
        for(int i=1;i<corners.Length;i++)
        {
            float seg=Vector3.Distance(corners[i-1],corners[i]);
            if(metres<=seg || i==corners.Length-1){dir=(corners[i]-corners[i-1]).normalized;return Vector3.Lerp(corners[i-1],corners[i],seg>0?Mathf.Clamp01(metres/seg):0);}
            metres-=seg;
        }
        return corners[^1];
    }

    // ================================================================================================ Paths (section 35)
    static IEnumerator<object> PathsRun()
    {
        foreach(var _ in FindPlayer(true))yield return null;
        Time.captureFramerate=30;
        hp.Invulnerable=true;
        for(int i=0;i<900 && !RoomGraph.Ready;i++)yield return null;
        var world=KistaWorld.Live;var plan=world.plan;
        var original=EcologyTuning.Live;var tuning=Object.Instantiate(original);EcologyTuning.Swap(tuning);
        tuning.Of(Tribe.Hound).roamRooms=0;tuning.Of(Tribe.Scavenger).roamRooms=0;      // they go where the trial sends them
        foreach(var den in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))den.enabled=false;
        PopulationLedger.Force=SimTier.Full;
        var home=p.transform.position;
        var houndDef=Resources.Load<MonsterDefinition>("Hunt/Hound");
        // Joins far from the player, each with a whole way on the mesh.
        var joins=new List<(int a,int b,float rise,float walk,Vector3[] way)>();
        for(int a=1;a<plan.rooms.Count;a++)
            foreach(int b in RoomGraph.Neighbours(a))
            {
                if(b<=a || b==0 || !RoomGraph.Suits(houndDef,a) || !RoomGraph.Suits(houndDef,b) || Flat(RoomGraph.Position(a),home)<45 || Flat(RoomGraph.Position(b),home)<45)continue;
                // Both ends on the mesh at floor level (a sunken room's centre is down in its pit: not a fair place to start a walk).
                if(!Level(RoomGraph.Position(a)) || !Level(RoomGraph.Position(b)))continue;
                float walk=Along(RoomGraph.Position(a),RoomGraph.Position(b),out var way);
                if(walk>0)joins.Add((a,b,Mathf.Abs(RoomGraph.Position(a).y-RoomGraph.Position(b).y),walk,way));
            }
        Data($"PATHS seed {plan.seed}: {plan.rooms.Count} rooms, {joins.Count} usable joins away from the player; rises {string.Join(", ",joins.Select(j=>$"{plan.rooms[j.a].id}-{plan.rooms[j.b].id} {j.rise:0.0} m over {j.walk:0} m"))}; gates in the dungeon {DungeonGate.Gates.Count}");
        Ok(joins.Count>=3,$"{joins.Count} joins between rooms have a complete way on the NavMesh");
        if(joins.Count<3)yield break;
        var byRise=joins.OrderByDescending(j=>j.rise).ToList();
        var stair=byRise[0];
        var rest=joins.Where(j=>j.a!=stair.a || j.b!=stair.b).OrderBy(j=>j.walk).ToList();
        var doorJoin=rest[0];var wallJoin=rest.Count>1?rest[^1]:rest[0];

        // ---- Stairs and ramps: a change of level is walked, on the mesh, every frame.
        var h=Place(world,"Hound",RoomGraph.Position(stair.a));
        yield return null;yield return null;
        float y0=h.transform.position.y,yMin=y0,yMax=y0,stride=0;int off=0,frames=0;var was=h.transform.position;
        bool sent=h.Resettle(RoomGraph.Position(stair.b));
        for(float until=Time.time+150;Time.time<until && h.Migrating;)
        {
            yield return null;
            var at=h.transform.position;frames++;
            stride=Mathf.Max(stride,(at-was).magnitude);was=at;yMin=Mathf.Min(yMin,at.y);yMax=Mathf.Max(yMax,at.y);
            if(!NavMesh.SamplePosition(at,out _,1.2f,NavMesh.AllAreas))off++;
        }
        float short1=Flat(h.transform.position,RoomGraph.Position(stair.b));
        Ok(sent && !h.Migrating && short1<3 && yMax-yMin>=Mathf.Min(1,stair.rise*.8f) && stride<.7f && off==0,
            $"stairs: a Hound walks {plan.rooms[stair.a].id} to {plan.rooms[stair.b].id} across a {stair.rise:0.0} m change of level (its height ranged {yMax-yMin:0.0} m over {frames} frames, longest step {stride:0.00} m, {off} frames off the mesh, arrived {short1:0.0} m from the den)");
        Object.Destroy(h.gameObject);yield return null;

        // ---- A shut door across the way: one that cannot work a latch stops at it; one that can goes through.
        var mid=PointAlong(doorJoin.way,doorJoin.walk*.5f,out var along);
        var door=DungeonFixtures.Gate(null,"eco.way",mid,Quaternion.LookRotation(Vector3.ProjectOnPlane(along,Vector3.up)),"door",false);
        // Stone either side, so the door is the only way through the passage.
        var side=Vector3.Cross(Vector3.up,along).normalized;
        var jambL=Wall(mid-side*(door.size.x*.5f+4),new Vector3(8,4,.5f));var jambR=Wall(mid+side*(door.size.x*.5f+4),new Vector3(8,4,.5f));
        jambL.transform.rotation=jambR.transform.rotation=door.transform.rotation;
        yield return null;yield return null;Physics.SyncTransforms();
        h=Place(world,"Hound",RoomGraph.Position(doorJoin.a));
        yield return null;yield return null;
        sent=h.Resettle(RoomGraph.Position(doorJoin.b));
        stride=0;was=h.transform.position;
        for(float until=Time.time+120;Time.time<until && h.Migrating;){yield return null;stride=Mathf.Max(stride,(h.transform.position-was).magnitude);was=h.transform.position;}
        float toA=Along(h.transform.position,RoomGraph.Position(doorJoin.a),out _),toDoor=Flat(h.transform.position,mid);
        bool thisSide=Vector3.Dot(h.transform.position-mid,along)<0;
        Data($"DOOR on the way {plan.rooms[doorJoin.a].id}-{plan.rooms[doorJoin.b].id} ({doorJoin.walk:0} m): Hound sent {sent}, balked {h.Balked}, doorways {h.Doorways}, stopped {toDoor:0.0} m from the door on {(thisSide?"its own":"the FAR")} side, {toA:0.0} m of walking from where it began; longest step {stride:0.00} m");
        Ok(sent && !h.Migrating && thisSide && !door.IsOpen && h.Doorways==0 && stride<.7f && Flat(h.Origin,h.transform.position)<1.5f,
            $"a shut door: a Hound cannot work the latch; it stops on its own side ({toDoor:0.0} m from the door, balked {h.Balked}) and settles there. It is not put through");
        Object.Destroy(h.gameObject);yield return null;
        var s=Place(world,"Scavenger",RoomGraph.Position(doorJoin.a));
        yield return null;yield return null;
        sent=s.Resettle(RoomGraph.Position(doorJoin.b));
        for(float until=Time.time+150;Time.time<until && s.Migrating;)yield return null;
        Ok(sent && s.Doorways>=1 && Vector3.Dot(s.transform.position-mid,along)>0 && Flat(s.transform.position,RoomGraph.Position(doorJoin.b))<3,
            $"an accessible door: a Scavenger works the latch ({s.Doorways}) and walks on to the next room (arrived {Flat(s.transform.position,RoomGraph.Position(doorJoin.b)):0.0} m from the den)");
        Object.Destroy(s.gameObject);Object.Destroy(door.gameObject);Object.Destroy(jambL);Object.Destroy(jambR);yield return null;

        // ---- A barrier the mesh does not know about (a fall of stone across the passage): no way round, nothing is moved.
        mid=PointAlong(wallJoin.way,wallJoin.walk*.5f,out along);
        var fall=Wall(mid,new Vector3(26,5,1.2f));fall.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(along,Vector3.up));
        yield return null;Physics.SyncTransforms();
        h=Place(world,"Hound",RoomGraph.Position(wallJoin.a));
        yield return null;yield return null;
        sent=h.Resettle(RoomGraph.Position(wallJoin.b));
        stride=0;was=h.transform.position;
        for(float until=Time.time+150;Time.time<until && h.Migrating;){yield return null;stride=Mathf.Max(stride,(h.transform.position-was).magnitude);was=h.transform.position;}
        thisSide=Vector3.Dot(h.transform.position-mid,along)<0;
        Data($"BARRIER {plan.rooms[wallJoin.a].id}-{plan.rooms[wallJoin.b].id}: sent {sent}, migrating {h.Migrating}, state {h.State}, own side {thisSide}, den {Flat(h.Origin,h.transform.position):0.0} m from where it stands, {Flat(h.transform.position,mid):0.0} m from the fall");
        Ok(!h.Migrating && thisSide && stride<.7f && Flat(h.Origin,h.transform.position)<1.5f,
            sent?$"a barrier across the way ({plan.rooms[wallJoin.a].id}-{plan.rooms[wallJoin.b].id}): the Hound walks up to it, makes no way for a few seconds, and settles where it stands ({Flat(h.transform.position,mid):0.0} m short, longest step {stride:0.00} m): a partial path never ends in a jump"
                :"a barrier across the way: the road is refused outright (no complete path), the Hound stays where it is");
        Object.Destroy(h.gameObject);Object.Destroy(fall);yield return null;

        // ---- Rooms nothing settles in: the gate, the boss hall, royal rooms.
        var shut=Enumerable.Range(0,plan.rooms.Count).Where(i=>!RoomGraph.Suits(houndDef,i) && !RoomGraph.Suits(Resources.Load<MonsterDefinition>("Hunt/Scavenger"),i)).ToList();
        int beside=-1;
        foreach(int n in RoomGraph.Neighbours(0))if(RoomGraph.Suits(houndDef,n)){beside=n;break;}
        if(beside<0)foreach(int closed in shut)foreach(int n in RoomGraph.Neighbours(closed))if(beside<0 && RoomGraph.Suits(houndDef,n))beside=n;
        tuning.Of(Tribe.Hound).roamRooms=3;tuning.Of(Tribe.Hound).roamEvery=4;
        p.gameObject.SetActive(false);                       // nobody to be drawn to
        // This row is about which rooms may be kept, so the traps in the passages by the gate do not pen the pack in.
        bool wary=MonsterBrain.TrapWary;MonsterBrain.TrapWary=false;
        var pack=new List<MonsterBrain>();
        if(beside>0)for(int i=0;i<3;i++){var one=Place(world,"Hound",RoomGraph.Position(beside)+Vector3.right*(i-1)*2);if(one)pack.Add(one);}
        yield return null;
        var zone=Object.FindAnyObjectByType<CaravanZone>();
        var seen=new HashSet<int>();bool trespass=false;float nearCaravan=float.MaxValue;
        for(float until=Time.time+150;Time.time<until && pack.Count>0;)
        {
            yield return null;
            foreach(var one in pack)
            {
                if(!one)continue;
                int room=RoomGraph.RoomOf(one.Origin);seen.Add(room);
                trespass|=shut.Contains(room);
                if(zone)nearCaravan=Mathf.Min(nearCaravan,Flat(one.Origin,zone.transform.position));
            }
        }
        p.gameObject.SetActive(true);MonsterBrain.TrapWary=wary;
        Ok(beside>0 && pack.Count>0 && seen.Count>=2 && !trespass,
            $"safe and guarded rooms: Hounds set down in {(beside>0?plan.rooms[beside].id:"-")} beside {(RoomGraph.Neighbours(beside).Contains(0)?"the gate room":"a closed room")} roamed {string.Join(", ",seen.Select(r=>plan.rooms[r].id))} for 150 s and never took a den in {string.Join(", ",shut.Select(r=>plan.rooms[r].id+" ("+plan.rooms[r].theme+")"))}{(zone?$"; nearest den to the caravan {nearCaravan:0} m":"")}");
        EcologyTuning.Swap(original);PopulationLedger.Force=null;
    }

    // ============================================================================== Days (sections 49 and 50, measured)
    static IEnumerator<object> DaysRun()
    {
        foreach(var _ in FindPlayer(true))yield return null;
        Time.captureFramerate=30;
        hp.Invulnerable=true;
        for(int i=0;i<900 && !RoomGraph.Ready;i++)yield return null;
        var world=KistaWorld.Live;
        bool on=Arg("-ecoRepl","off")=="on";
        int days=int.Parse(Arg("-ecoDays","4")),seconds=int.Parse(Arg("-ecoDaySeconds","240"));
        float share=float.Parse(Arg("-ecoKill","0.25"),System.Globalization.CultureInfo.InvariantCulture);
        var original=EcologyTuning.Live;var tuning=Object.Instantiate(original);EcologyTuning.Swap(tuning);
        tuning.replenish.enabled=on;
        if(Arg("-ecoVacancy","on")=="off")tuning.vacancyDelay=0;
        // The ledger's clock runs ten times the world's, so a 4-minute day here is 40 minutes of population accounting.
        const float Fast=10;
        PopulationLedger.Clock=()=>Time.time*Fast;
        var reports=new List<NightReport>();Action<NightReport> heard=r=>reports.Add(r);
        PopulationLedger.NightApplied+=heard;
        int groups=0;Action<HuntSpawner,RegionRecord> sentGroup=(d,r)=>groups+=d.count;
        PopulationLedger.Reinforced+=sentGroup;
        Data($"DAYS seed {world.plan.seed}, replenishment {(on?"ON":"off")}, {days} days of {seconds} s (ledger clock x{Fast:0}: {seconds*Fast/60:0} min a day), the player kills {share:P0} of the living each day; novice grace {NoviceGrace.Active}");
        var lines=new List<string>();
        bool bounded=true,capped=true,once=true;int worstRoom=0;float leastShare=1;int refilledAll=0,emptiedAll=0;
        for(int day=1;day<=days;day++)
        {
            // Everything is real for the measurement: every den sends.
            foreach(var den in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))den.triggerDistance=0;
            foreach(var _ in Wait(6))yield return null;
            PopulationLedger.Census(true);
            int initial=PopulationLedger.Initial,start=PopulationLedger.Living+PopulationLedger.Pending,target=PopulationLedger.Target(initial,world.plan.day);
            int deadStart=PopulationLedger.Actors.Count(a=>a.dead),byCreatureStart=PopulationLedger.Actors.Count(a=>a.dead && a.killedByCreature);
            int cap=PopulationLedger.CasualtyCap,addedBefore=groups;
            var samples=new List<int>{PopulationLedger.Living};
            var emptied=new HashSet<int>();int killed=0;
            float t0=Time.time;bool worked=false;
            while(Time.time-t0<seconds)
            {
                yield return null;
                if(!worked && Time.time-t0>=seconds*.25f)
                {
                    // The player's day: the shallowest rooms first, every creature in a room, with real blows.
                    worked=true;
                    PopulationLedger.Census(true);
                    var living=PopulationLedger.Actors.Where(a=>a.Alive && a.actor && !a.unique).ToList();
                    int want=Mathf.CeilToInt(living.Count*share);
                    foreach(var room in living.GroupBy(a=>RoomGraph.RoomOf(a.actor.Origin)).OrderBy(g=>g.Key))
                    {
                        if(killed>=want)break;
                        foreach(var a in room){a.actor.Life.Invulnerable=false;a.actor.Life.ReceiveHit(Blow(p.transform,a.actor,99999));killed++;}
                        emptied.Add(room.Key);
                    }
                }
                if(Mathf.FloorToInt((Time.time-t0)/60)>samples.Count-1){PopulationLedger.Census(true);samples.Add(PopulationLedger.Living);}
            }
            PopulationLedger.Census(true);
            var alive=PopulationLedger.Actors.Where(a=>a.Alive && a.actor).ToList();
            var perRoom=alive.GroupBy(a=>RoomGraph.RoomOf(a.actor.Origin)).ToDictionary(g=>g.Key,g=>g.Count());
            int rooms=perRoom.Count,most=perRoom.Count>0?perRoom.Values.Max():0,refilled=emptied.Count(r=>perRoom.ContainsKey(r));
            int byCreature=PopulationLedger.Actors.Count(a=>a.dead && a.killedByCreature)-byCreatureStart;
            int end=PopulationLedger.Living+PopulationLedger.Pending,added=groups-addedBefore;
            int roams=alive.Sum(a=>a.actor.Roams);
            var tiers=alive.GroupBy(a=>a.actor.Tier).OrderBy(g=>g.Key).Select(g=>g.Key+" "+g.Count());
            lines.Add($"day {world.plan.day}: rooms {RoomGraph.Count}, initial {initial}, target {target}, start {start}, the player kills {killed} (rooms {string.Join(",",emptied.Select(r=>world.plan.rooms[r].id))}), living by the minute {string.Join("/",samples)}, end {end} ({(float)end/Mathf.Max(1,initial):P0} of initial); to creatures {byCreature} (cap {cap}); reinforcements {added}; living in {rooms} rooms, most in one {most}; emptied rooms held again {refilled} of {emptied.Count}; roams so far {roams}; tiers {string.Join(", ",tiers)}");
            bounded&=byCreature<=cap;
            capped&=end<=Mathf.CeilToInt(target*tuning.replenish.livingCap)+0 || end<=start;
            worstRoom=Mathf.Max(worstRoom,most);leastShare=Mathf.Min(leastShare,(float)end/Mathf.Max(1,initial));
            refilledAll+=refilled;emptiedAll+=emptied.Count;
            if(day==days)break;
            int nights=reports.Count;
            bool grew=world.Grow();
            foreach(var _ in Wait(5))yield return null;
            bool again=PopulationLedger.Night(world);
            once&=!grew || reports.Count==nights+1 && !again;
            if(!grew){lines.Add($"the plan would not grow after day {day}");break;}
            var n=PopulationLedger.LastNight;
            lines.Add($"night {n.id.Split(':')[^1]}: survivors {n.survivors}, in dens {n.pending}, dead {n.dead} ({n.killedByPlayers} to the player, {n.killedByCreatures} to creatures), groups alive {n.groupsAlive} gone {n.groupsGone}, routes checked {n.revalidated}, stranded {n.stranded}, arrivals held back so far {DungeonDirector.Live.Held}");
        }
        PopulationLedger.NightApplied-=heard;PopulationLedger.Reinforced-=sentGroup;
        foreach(var line in lines)Data("DAYS "+line);
        Data($"DAYS summary ({(on?"ON":"off")}): least end-of-day population {leastShare:P0} of initial; most creatures keeping one room {worstRoom}; rooms the player emptied that were held again by evening {refilledAll} of {emptiedAll}; nights applied {reports.Count}; reinforcements {groups}; neighbours drawn by a vacancy {MonsterBrain.Drawn} (vacancy delay {EcologyTuning.Live.vacancyDelay:0} s)");
        Ok(bounded,"every day, deaths to other creatures stayed inside the day's budget");
        Ok(capped,"no day ended above the living cap (unless it began there): the dungeon does not crowd");
        Ok(once,$"each night was applied exactly once ({reports.Count} nights), and asking again changed nothing");
        Ok(worstRoom<=8,$"nobody piles up: the fullest room held {worstRoom}");
        Ok(on?groups>0:groups==0,on?$"replenishment on: {groups} creatures were sent over the run":"replenishment off: nothing was sent");
        Ok(leastShare>=(on?.5f:.3f),$"the population never fell under {(on?"half":"three tenths")} of the initial figure with the player killing {share:P0} a day ({leastShare:P0})");
        EcologyTuning.Swap(original);PopulationLedger.Clock=()=>Time.time;
    }

    // ============================================================================================ Perf (section 49.9)
    static IEnumerator<object> PerfRun()
    {
        foreach(var _ in FindPlayer(true))yield return null;
        QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
        Time.captureFramerate=30;
        hp.Invulnerable=true;
        for(int i=0;i<900 && !RoomGraph.Ready;i++)yield return null;
        var world=KistaWorld.Live;var plan=world.plan;
        int n=int.Parse(Arg("-ecoN","60"));
        foreach(var den in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))den.enabled=false;
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))Object.Destroy(m.gameObject);
        foreach(var _ in Wait(2))yield return null;
        var alloc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame");
        var main=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread",1);
        var ms=new List<double>();var bytes=new List<long>();var mainMs=new List<double>();
        IEnumerable<object> Measure(int frames)
        {
            ms.Clear();bytes.Clear();mainMs.Clear();
            var clock=System.Diagnostics.Stopwatch.StartNew();
            for(int i=0;i<frames;i++)
            {
                yield return null;
                ms.Add(clock.Elapsed.TotalMilliseconds);clock.Restart();
                bytes.Add(alloc.Valid?alloc.LastValue:0);
                if(main.Valid)mainMs.Add(main.LastValue*1e-6);
            }
        }
        string Line(string label,out double mean)
        {
            var sorted=ms.OrderBy(x=>x).ToList();mean=ms.Average();
            return $"{label}: frame {mean:0.00} ms mean, {sorted[sorted.Count/2]:0.00} median, {sorted[(int)(sorted.Count*.95f)]:0.00} p95, {sorted[^1]:0.0} worst{(mainMs.Count>0?$"; main thread {mainMs.Average():0.00} ms":"")}; GC {bytes.Average()/1024:0.0} KB a frame";
        }
        foreach(var _ in Measure(300))yield return null;
        string baseLine=Line("no creatures",out double baseMs);double baseKb=bytes.Average()/1024;
        // N creatures over the rooms that can hold them, away from the player.
        var houndDef=Resources.Load<MonsterDefinition>("Hunt/Hound");
        var rooms=Enumerable.Range(1,plan.rooms.Count-1).Where(i=>RoomGraph.Suits(houndDef,i) && Flat(RoomGraph.Position(i),p.transform.position)>45).ToList();
        var herd=new List<MonsterBrain>();
        for(int i=0;i<n*3 && herd.Count<n && rooms.Count>0;i++)
        {
            int room=rooms[i%rooms.Count];float reach=Mathf.Max(2,RoomGraph.Size(room)*.3f);
            var spot=RoomGraph.Position(room)+Quaternion.Euler(0,i*47,0)*Vector3.forward*(reach*((i/rooms.Count)%4+1)/4f);
            // One kind to a room, so what is measured is creatures living, not a war between them.
            int slot=i%rooms.Count;
            var one=Place(world,slot%5==4?"Brute":slot%5<2?"Hound":"Scavenger",spot);
            if(one)herd.Add(one);
        }
        yield return null;
        Data($"PERF {herd.Count} creatures ({herd.Count(m=>m.data.tribe==Tribe.Hound)} Hounds, {herd.Count(m=>m.data.tribe==Tribe.Scavenger)} Scavengers, {herd.Count(m=>m.data.tribe==Tribe.Brute)} Brutes) in {rooms.Count} rooms; editor batch mode, no rendering: indicative, not a build");
        Data("PERF "+baseLine);
        var mean=new Dictionary<SimTier,double>();var kb=new Dictionary<SimTier,double>();
        foreach(var tier in new[]{SimTier.Full,SimTier.Reduced,SimTier.Simple})
        {
            PopulationLedger.Force=tier;
            foreach(var _ in Wait(3))yield return null;
            int scans=MonsterBrain.ScanCount,smells=MonsterBrain.SmellCount;
            System.Array.Clear(MonsterBrain.ProbeBytes,0,16);MonsterBrain.Probe=true;
            foreach(var _ in Measure(450))yield return null;
            string line=Line($"{herd.Count} at {tier}",out double m);mean[tier]=m;kb[tier]=bytes.Average()/1024;
            MonsterBrain.Probe=false;
            int alive=herd.Count(x=>x && !x.Life.IsDead);
            Data($"PERF {tier} brain allocation a frame, bytes: temper {MonsterBrain.ProbeBytes[0]/450}, knock step {MonsterBrain.ProbeBytes[1]/450}, distant {MonsterBrain.ProbeBytes[2]/450}, hunt {MonsterBrain.ProbeBytes[3]/450}, pose {MonsterBrain.ProbeBytes[4]/450}, steps {MonsterBrain.ProbeBytes[5]/450}; inside hunt: scan {MonsterBrain.ProbeBytes[6]/450} (sight of its quarry {MonsterBrain.ProbeBytes[14]/450}, looking for one {MonsterBrain.ProbeBytes[15]/450}; of which the light probe {MonsterBrain.ProbeBytes[7]/450}, veils {MonsterBrain.ProbeBytes[8]/450}), quarrel {MonsterBrain.ProbeBytes[9]/450}, sense {MonsterBrain.ProbeBytes[10]/450}, forage {MonsterBrain.ProbeBytes[11]/450}, roam {MonsterBrain.ProbeBytes[12]/450}, patrol {MonsterBrain.ProbeBytes[13]/450}; all brains {MonsterBrain.ProbeBytes.Take(6).Sum()/450} of {(kb[tier]-baseKb)*1024:0} over the empty dungeon");
            Data($"PERF {line}; over the empty dungeon {(m-baseMs)*1000/Mathf.Max(1,alive):0} microseconds and {(kb[tier]-baseKb)*1024/Mathf.Max(1,alive):0} bytes a creature a frame; {(MonsterBrain.ScanCount-scans)/450f:0.0} sight scans and {(MonsterBrain.SmellCount-smells)/450f:0.0} scent queries a frame; alive {alive}");
        }
        PopulationLedger.Force=null;
        foreach(var _ in Wait(3))yield return null;
        foreach(var _ in Measure(450))yield return null;
        var byTier=herd.Where(x=>x).GroupBy(x=>x.Tier).OrderBy(g=>g.Key).Select(g=>g.Key+" "+g.Count());
        Data("PERF "+Line($"{herd.Count} as the game runs them, tiers by distance ({string.Join(", ",byTier)})",out double asRun));
        alloc.Dispose();main.Dispose();
        Ok(herd.Count>=n*.8f,$"{herd.Count} of {n} creatures were set down");
        Ok(mean[SimTier.Simple]<=mean[SimTier.Full]*1.05,$"the simple tier costs no more than the full one ({mean[SimTier.Simple]:0.00} ms against {mean[SimTier.Full]:0.00} ms a frame, empty dungeon {baseMs:0.00} ms)");
        Ok(kb[SimTier.Simple]<=kb[SimTier.Full]+.5,$"and allocates no more ({kb[SimTier.Simple]:0.0} KB against {kb[SimTier.Full]:0.0} KB a frame, empty dungeon {baseKb:0.0} KB)");
    }
}
