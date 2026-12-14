using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// QA agent: independent validation of Kista generation.
//   Plans  edit mode, thousands of seeds through KistaPlan only (no geometry)
//   Walk   play mode, builds real geometry and walks a player-sized CharacterController over every passage,
//          across every room and down to every gallery vault. The existing Strata suite trusts the NavMesh;
//          the NavMesh agent can climb 0.75 m steps and the player only 0.25 m, so this measures the player.
public static class QAGeneration
{
    static string F(float v)=>v.ToString("0.###",CultureInfo.InvariantCulture);

    // ---------------------------------------------------------------- Plans
    public static void Plans()
    {
        var profile=Resources.Load<GenerationProfile>("Kista/Strata");
        int from=QARunner.Env("QA_FROM",1),to=QARunner.Env("QA_TO",5000),extra=QARunner.Env("QA_RANDOM",5000);
        var seeds=new List<int>();
        for(int s=from;s<=to;s++)seeds.Add(s);
        var pick=new System.Random(20261213);
        for(int i=0;i<extra;i++)seeds.Add(pick.Next(int.MinValue,int.MaxValue));
        seeds.AddRange(new[]{int.MinValue,int.MaxValue,-1,int.MinValue+1});

        int generated=0,threw=0,invalid=0,noGrowth=0,mutated=0,nondeterministic=0;
        var bossDay=new int[4];
        var styles=new SortedDictionary<string,int>();
        var themes=new SortedDictionary<string,int>();
        var wingX=new SortedDictionary<int,int>();
        var yaws=new SortedDictionary<int,int>();
        var footprints=new HashSet<string>();
        var graphs=new HashSet<string>();
        long rooms=0,ways=0,vertical=0,loops=0;
        int minRooms=int.MaxValue,maxRooms=0,minNight=int.MaxValue;
        float deepest=0,spineXSpread=0;
        var failing=new List<string>();
        var timer=System.Diagnostics.Stopwatch.StartNew();
        using var csv=new StreamWriter(Path.Combine(QARunner.Evidence,"plans.csv"));
        csv.WriteLine("seed,rooms1,rooms2,rooms3,ways3,vertical3,loops3,minY,bossDay,rejected,graph");
        foreach(int seed in seeds)
        {
            var plan=new KistaPlan(seed,"kista");
            var twin=new KistaPlan(seed,"kista"){expedition=plan.expedition};
            var perDay=new int[3];
            bool ok=true;
            for(int day=1;day<=3 && ok;day++)
            {
                var before=plan.rooms.Select(r=>r.id+r.theme+r.center.ToString("F3")+r.width+"x"+r.length+"x"+r.height+"@"+r.yaw).ToArray();
                int rc=plan.rooms.Count,wc=plan.ways.Count,hadBoss=plan.boss;
                try{plan.Extend(profile);twin.Extend(profile);}
                catch(Exception e)
                {
                    threw++;ok=false;failing.Add($"{seed} day {day}: threw {e.Message}");break;
                }
                if(!plan.ValidLayout(out var fault)){invalid++;ok=false;failing.Add($"{seed} day {day}: {fault}");break;}
                if(JsonUtility.ToJson(plan)!=JsonUtility.ToJson(twin)){nondeterministic++;failing.Add($"{seed} day {day}: same seed, different plan");}
                var after=plan.rooms.Take(rc).Select(r=>r.id+r.theme+r.center.ToString("F3")+r.width+"x"+r.length+"x"+r.height+"@"+r.yaw).ToArray();
                if(!before.SequenceEqual(after)){mutated++;failing.Add($"{seed} day {day}: an existing room changed");}
                // A night must add rooms that are joined to what was already there, not only decoration.
                bool joined=plan.ways.Skip(wc).Any(w=>w.a<rc!=w.b<rc) || rc==0;
                if(plan.rooms.Count<=rc || plan.ways.Count<=wc && rc>0 || !joined){noGrowth++;failing.Add($"{seed} day {day}: no connected growth");}
                perDay[day-1]=plan.rooms.Count;
                if(day>1)minNight=Mathf.Min(minNight,plan.rooms.Count-rc);
                if(hadBoss<0 && plan.boss>=0)bossDay[day]++;
            }
            if(!ok)continue;
            generated++;
            if(plan.boss<0)bossDay[0]++;
            rooms+=plan.rooms.Count;ways+=plan.ways.Count;
            minRooms=Mathf.Min(minRooms,plan.rooms.Count);maxRooms=Mathf.Max(maxRooms,plan.rooms.Count);
            int v=plan.ways.Count(w=>w.steps[0].y!=w.steps[^1].y);vertical+=v;
            int loop=plan.ways.Count-plan.rooms.Count+1;loops+=loop;
            float minY=plan.rooms.Min(r=>r.center.y);deepest=Mathf.Min(deepest,minY);
            foreach(var w in plan.ways){styles.TryGetValue(w.style,out var n);styles[w.style]=n+1;}
            foreach(var r in plan.rooms)
            {
                themes.TryGetValue(r.theme,out var n);themes[r.theme]=n+1;
                int yaw=Mathf.RoundToInt(Mathf.Repeat(r.yaw,360));yaws.TryGetValue(yaw,out n);yaws[yaw]=n+1;
                if(Mathf.Abs(r.center.x)>12 && !r.azure){int x=Mathf.RoundToInt(r.center.x);wingX.TryGetValue(x,out n);wingX[x]=n+1;}
                else if(!r.azure)spineXSpread=Mathf.Max(spineXSpread,Mathf.Abs(r.center.x));
            }
            footprints.Add(string.Join(";",plan.rooms.Select(r=>r.theme+r.center.ToString("F1"))));
            // Connection graph with the flank each end sits on, so a mirrored wing counts as a different shape.
            string Side(int i)=>plan.rooms[i].center.x<-12?"W":plan.rooms[i].center.x>12?"E":"";
            string graph=string.Join(";",plan.ways.Select(w=>w.a+Side(w.a)+"-"+w.b+Side(w.b)));graphs.Add(graph);
            csv.WriteLine($"{seed},{perDay[0]},{perDay[1]},{perDay[2]},{plan.ways.Count},{v},{loop},{F(minY)},{(plan.boss<0?0:plan.rooms[plan.boss].day)},{plan.rejected},{Hash128.Compute(graph)}");
        }
        int total=seeds.Count;
        QARunner.Check(threw==0,$"plans: {threw} of {total} seeds threw during generation");
        QARunner.Check(invalid==0,$"plans: {invalid} of {total} seeds produced a layout ValidLayout rejects");
        QARunner.Check(nondeterministic==0,$"plans: {nondeterministic} seed-days differed between two builds of the same seed");
        QARunner.Check(mutated==0,$"plans: {mutated} nights moved or resized an existing room");
        QARunner.Check(noGrowth==0,$"plans: {noGrowth} nights added no room joined to the existing dungeon");
        if(generated>0)
        {
            QARunner.Info($"plans: {generated} complete three-day plans in {timer.ElapsedMilliseconds} ms; rooms mean {F((float)rooms/generated)} min {minRooms} max {maxRooms}; fewest rooms added by a night {minNight}");
            QARunner.Info($"plans: passages mean {F((float)ways/generated)}, with a height change {F((float)vertical/generated)}, loops mean {F((float)loops/generated)}; deepest floor {F(deepest)} m");
            QARunner.Info("plans: passage styles "+string.Join(", ",styles.Select(p=>p.Key+" "+p.Value)));
            QARunner.Info("plans: room themes "+string.Join(", ",themes.Select(p=>p.Key+" "+p.Value)));
            QARunner.Info("plans: room yaw values "+string.Join(", ",yaws.Select(p=>p.Key+"deg "+p.Value)));
            QARunner.Info($"plans: spine rooms stay within x = +/-{F(spineXSpread)} m; side-room x positions "+string.Join(", ",wingX.Select(p=>p.Key+" m: "+p.Value)));
            QARunner.Info($"plans: distinct footprints {footprints.Count} of {generated}; distinct connection graphs {graphs.Count} of {generated}");
            QARunner.Info($"plans: sovereign appears never/day1/day2/day3 = {string.Join("/",bossDay)}");
        }
        File.WriteAllLines(Path.Combine(QARunner.Evidence,"plans-failing-seeds.txt"),failing);
        foreach(var line in failing.Take(25))QARunner.Info("failing seed "+line);
        QARunner.Finish();
    }

    // ---------------------------------------------------------------- Walk
    const float Step=1/50f,Speed=4,Gravity=-15;
    static CharacterController body;
    static Vector3 lastStuck;

    // Moves a capsule with the player's own dimensions along the points. No teleporting, no NavMesh agent.
    static bool Traverse(IList<Vector3> pts,out string why)
    {
        why=null;
        body.enabled=false;body.transform.position=pts[0]+Vector3.up*.12f;body.enabled=true;
        float vy=0;
        float floor=pts.Min(p=>p.y)-6;
        for(int k=1;k<pts.Count;k++)
        {
            float budget=Vector3.Distance(pts[k-1],pts[k])/Speed*3+4,t=0;
            while(true)
            {
                var pos=body.transform.position;
                var d=pts[k]-pos;var flat=new Vector3(d.x,0,d.z);
                if(flat.magnitude<.35f && Mathf.Abs(d.y)<.9f)break;
                if(pos.y<floor){why=$"fell out of the level near {pos}";lastStuck=pos;return false;}
                if(t>budget)
                {
                    why=flat.magnitude<.35f?$"reached the spot but {F(d.y)} m off in height at {pos}":$"stopped at {pos}, {F(flat.magnitude)} m short of point {k}/{pts.Count-1}"+Blocker(pos,flat.normalized);
                    lastStuck=pos;return false;
                }
                vy=body.isGrounded?-2:vy+Gravity*Step;
                body.Move(flat.normalized*Mathf.Min(Speed*Step,flat.magnitude)+Vector3.up*vy*Step);
                t+=Step;
            }
        }
        return true;
    }
    // What the capsule is pressed against, and how tall that thing is above the walker's feet.
    static string Blocker(Vector3 feet,Vector3 dir)
    {
        float r=body.radius*.96f;
        var low=feet+body.center+Vector3.down*(body.height*.5f-body.radius);
        var high=feet+body.center+Vector3.up*(body.height*.5f-body.radius);
        if(!Physics.CapsuleCast(low-dir*.1f,high-dir*.1f,r,dir,out var hit,.6f,~0,QueryTriggerInteraction.Ignore))return "; nothing solid within 0.5 m ahead";
        var c=hit.collider;var b=c.bounds;
        string shape=c is MeshCollider m?(m.convex?"convex mesh":"mesh"):c.GetType().Name;
        string path=c.name;
        for(var t=c.transform.parent;t && path.Length<70;t=t.parent)path=t.name+"/"+path;
        return $"; against {path} [{shape}] contact {F(hit.point.y-feet.y)} m above the feet; collider spans {F(b.min.y-feet.y)} to {F(b.max.y-feet.y)} m above the feet and is {F(b.size.x)} x {F(b.size.z)} m";
    }
    static bool Nav(Vector3 a,Vector3 b,out Vector3[] corners)
    {
        corners=null;
        if(!NavMesh.SamplePosition(a,out var ha,2.5f,NavMesh.AllAreas) || !NavMesh.SamplePosition(b,out var hb,2.5f,NavMesh.AllAreas))return false;
        var path=new NavMeshPath();
        if(!NavMesh.CalculatePath(ha.position,hb.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)return false;
        corners=path.corners;
        return corners.Length>=2;
    }
    public static IEnumerator WalkRun()
    {
        for(int i=0;i<300 && !KistaWorld.Live;i++)yield return null;
        var live=KistaWorld.Live;
        if(!live){QARunner.Fail("walk: the dungeon scene produced no Kista world");yield break;}
        var dest=DestinationDefinition.Active;
        Vector3 at=live.transform.position;
        var root=live.transform.parent;
        Object.Destroy(live.gameObject);
        yield return null;

        // The player prefab's controller: height 2, radius 0.5, step 0.25, slope 45, centre 0.93.
        var player=Object.FindAnyObjectByType<PlayerAttack>();
        var source=player?player.GetComponent<CharacterController>():null;
        var go=new GameObject("QA walker");
        body=go.AddComponent<CharacterController>();
        body.height=source?source.height:2;body.radius=source?source.radius:.5f;
        body.stepOffset=source?source.stepOffset:.25f;body.slopeLimit=source?source.slopeLimit:45;
        body.center=source?source.center:new Vector3(0,.93f,0);body.skinWidth=source?source.skinWidth:.02f;
        QARunner.Info($"walk: capsule height {F(body.height)} radius {F(body.radius)} step {F(body.stepOffset)} slope {F(body.slopeLimit)} (copied from the player: {(bool)source})");

        int from=QARunner.Env("QA_FROM",101),to=QARunner.Env("QA_TO",200);
        int builds=0,legs=0,bad=0,badSeeds=0,growFailures=0;
        long buildMs=0,maxMs=0;
        using var csv=new StreamWriter(Path.Combine(QARunner.Evidence,$"walk-{from}-{to}.csv"));
        csv.AutoFlush=true;
        csv.WriteLine("seed,day,kind,id,detail,rise,length,result,reason");
        var failing=new List<string>();
        for(int seed=from;seed<=to;seed++)
        {
            SessionState.SetInt("Kista.Seed",seed);
            SessionState.SetInt("Kista.Force",-1);
            var timer=System.Diagnostics.Stopwatch.StartNew();
            KistaWorld world;
            try{world=KistaWorld.Create(root,at,dest);}
            catch(Exception e)
            {
                bad++;badSeeds++;failing.Add($"{seed} day 1: could not be built: {e.Message}");
                csv.WriteLine($"{seed},1,build,,,,,FAIL,{e.Message.Replace(',',';')}");
                QARunner.Fail($"walk seed {seed}: the entrance could not be built: {e.Message}");
                continue;
            }
            int seedBad=0,wayDone=0,roomDone=0;
            for(int day=1;day<=3;day++)
            {
                if(day>1)
                {
                    int rooms=world.plan.rooms.Count;
                    bool grew=world.Grow();
                    if(!grew || world.plan.rooms.Count<=rooms)
                    {
                        growFailures++;seedBad++;failing.Add($"{seed} day {day}: night added nothing (Grow returned {grew})");
                        csv.WriteLine($"{seed},{day},grow,,,,,FAIL,Grow returned {grew}");
                        break;
                    }
                }
                // Nothing may spawn and wander into the walker's way.
                foreach(var nest in world.GetComponentsInChildren<HuntSpawner>())nest.enabled=false;
                // Loot is placed 0.4 m above the floor and falls when physics runs. The walk happens inside one frame,
                // so it would still be hovering in the walker's way. This suite measures architecture only.
                foreach(var drop in world.GetComponentsInChildren<LootItem>())drop.gameObject.SetActive(false);
                Physics.SyncTransforms();
                var plan=world.plan;
                var T=world.transform;
                Vector3 Inside(KistaPlan.Port p,float by=2.6f)=>T.TransformPoint(p.floor-Quaternion.Euler(0,p.yaw,0)*Vector3.forward*by);
                void Leg(string kind,string id,string detail,float rise,IList<Vector3> pts)
                {
                    float length=0;
                    for(int i=1;i<pts.Count;i++)length+=Vector3.Distance(pts[i-1],pts[i]);
                    foreach(bool back in new[]{false,true})
                    {
                        legs++;
                        var route=back?pts.Reverse().ToList():pts;
                        bool ok=Traverse(route,out var why);
                        csv.WriteLine($"{seed},{day},{kind},{id},{detail}{(back?" (back)":"")},{F(rise)},{F(length)},{(ok?"ok":"FAIL")},{why?.Replace(',',';')}");
                        if(ok)continue;
                        seedBad++;
                        failing.Add($"{seed} day {day}: {kind} {id} {detail}{(back?" back":"")}: {why}");
                    }
                }
                // Every passage added today, from inside one room to inside the other.
                for(;wayDone<plan.ways.Count;wayDone++)
                {
                    var w=plan.ways[wayDone];
                    var pa=Array.Find(plan.rooms[w.a].ports,p=>p.link==w.id);
                    var pb=Array.Find(plan.rooms[w.b].ports,p=>p.link==w.id);
                    var pts=new List<Vector3>{Inside(pa)};
                    pts.AddRange(w.steps.Select(s=>T.TransformPoint(s)));
                    pts.Add(Inside(pb));
                    Leg("passage",w.id,$"{w.style} {plan.rooms[w.a].theme}>{plan.rooms[w.b].theme}",w.steps[^1].y-w.steps[0].y,pts);
                }
                // Every room: from its first doorway to each other doorway and to its middle, following the NavMesh
                // route with the player's capsule. Rooms gain doorways on later days, so all rooms are re-walked.
                for(int i=0;i<plan.rooms.Count;i++)
                {
                    var r=plan.rooms[i];
                    var doors=r.ports.Where(p=>!string.IsNullOrEmpty(p.link)).ToArray();
                    if(doors.Length==0)continue;
                    if(i>=roomDone)
                    {
                        if(Nav(Inside(doors[0]),T.TransformPoint(r.center),out var mid))Leg("room",r.id,r.theme+" door>middle",0,mid);
                        else{seedBad++;failing.Add($"{seed} day {day}: room {r.id} {r.theme}: no NavMesh route from its door to its middle");csv.WriteLine($"{seed},{day},room,{r.id},{r.theme} door>middle,,,FAIL,no NavMesh route");}
                        if(r.theme=="Gallery")
                        {
                            if(Nav(Inside(doors[0]),T.TransformPoint(r.center+new Vector3(4.25f,-3.6f,-1.45f)),out var vault))Leg("vault",r.id,"Gallery door>vault floor",-3.6f,vault);
                            else
                            {
                                // Say where the NavMesh stops: entrance, each of the 21 treads, the vault floor.
                                var chain=new List<Vector3>{T.TransformPoint(r.Local(6,0,5.3f))};
                                for(int k=0;k<21;k++)chain.Add(T.TransformPoint(r.Local(6,0,0)+Quaternion.Euler(0,r.yaw+k*13.5f,0)*Vector3.forward*2.55f-Vector3.up*(k+1)*3.6f/22));
                                chain.Add(T.TransformPoint(r.center+new Vector3(4.25f,-3.6f,-1.45f)));
                                string where="";
                                for(int k=0;k<chain.Count && where.Length<160;k++)
                                {
                                    bool on=NavMesh.SamplePosition(chain[k],out var hit,.45f,NavMesh.AllAreas);
                                    if(!on){where+=$" [{k}: no mesh within 0.45 m]";continue;}
                                    if(k>0 && NavMesh.SamplePosition(chain[k-1],out var prev,.45f,NavMesh.AllAreas))
                                    {
                                        var path=new NavMeshPath();
                                        bool joined=NavMesh.CalculatePath(prev.position,hit.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete;
                                        if(!joined)where+=$" [{k-1}>{k}: not joined, heights {F(prev.position.y-T.position.y-r.center.y)} and {F(hit.position.y-T.position.y-r.center.y)}]";
                                    }
                                }
                                seedBad++;failing.Add($"{seed} day {day}: gallery {r.id}: no NavMesh route to the vault;{where}");csv.WriteLine($"{seed},{day},vault,{r.id},,,,FAIL,no NavMesh route{where.Replace(',',';')}");
                            }
                            // The spiral the way a person takes it, whatever the NavMesh thinks: in from the north side, tread by tread.
                            {
                                var spiral=new List<Vector3>{T.TransformPoint(r.Local(6,0,5.3f))};
                                for(int k=0;k<21;k++)spiral.Add(T.TransformPoint(r.Local(6,0,0)+Quaternion.Euler(0,r.yaw+k*13.5f,0)*Vector3.forward*2.55f-Vector3.up*(k+1)*3.6f/22));
                                spiral.Add(T.TransformPoint(r.Local(6,-3.6f,0)+Quaternion.Euler(0,r.yaw+21*13.5f,0)*Vector3.forward*2.55f));
                                Leg("spiral",r.id,"Gallery floor>vault by the treads",-3.6f,spiral);
                            }
                            // The loft stair the way a person takes it: from the landing by the west wall, up the treads, onto the deck.
                            float sz=r.length*.5f-3.6f;
                            Leg("loft",r.id,"Gallery stair foot>loft",4.2f,new List<Vector3>{
                                T.TransformPoint(r.Local(-r.width*.5f+1.1f,0,sz)),T.TransformPoint(r.Local(-1.2f,4.2f,sz)),T.TransformPoint(r.Local(0,4.2f,0))});
                            // The NavMesh's own route to the loft, walked by the player's capsule. Recorded, not counted as a
                            // defect of the stair: it shows where creatures can go that a player cannot.
                            if(Nav(Inside(doors[0]),T.TransformPoint(r.center+Vector3.up*4.2f),out var loft))
                            {
                                bool ok=Traverse(loft,out var why);
                                navOnly+=ok?0:1;navRoutes++;
                                csv.WriteLine($"{seed},{day},loft-nav,{r.id},Gallery door>loft by the NavMesh route,4.2,,{(ok?"ok":"player cannot follow")},{why?.Replace(',',';')}");
                            }
                        }
                    }
                    for(int d=1;d<doors.Length;d++)
                    {
                        // Only doorway pairs that are new today.
                        if(i<roomDone && !plan.ways.Skip(wayDoneAtDayStart).Any(w=>w.id==doors[d].link || w.id==doors[0].link))continue;
                        if(Nav(Inside(doors[0]),Inside(doors[d]),out var cross))Leg("room",r.id,$"{r.theme} door>door {d}",0,cross);
                        else{seedBad++;failing.Add($"{seed} day {day}: room {r.id} {r.theme}: no NavMesh route between two of its doors");csv.WriteLine($"{seed},{day},room,{r.id},{r.theme} door>door {d},,,FAIL,no NavMesh route");}
                    }
                }
                roomDone=plan.rooms.Count;wayDoneAtDayStart=wayDone;
            }
            wayDoneAtDayStart=0;
            builds++;buildMs+=timer.ElapsedMilliseconds;maxMs=Math.Max(maxMs,timer.ElapsedMilliseconds);
            if(seedBad>0){bad+=seedBad;badSeeds++;QARunner.Fail($"walk seed {seed}: {seedBad} problems");}
            else QARunner.Pass($"walk seed {seed}: {world.plan.rooms.Count} rooms, {world.plan.ways.Count} passages walked both ways");
            body.enabled=false;
            Object.Destroy(world.gameObject);
            yield return null;
        }
        File.WriteAllLines(Path.Combine(QARunner.Evidence,$"walk-{from}-{to}-failing.txt"),failing);
        foreach(var line in failing.Take(40))QARunner.Info("failing "+line);
        QARunner.Info($"walk: NavMesh routes to gallery lofts that the player's capsule cannot follow: {navOnly} of {navRoutes}");
        QARunner.Info($"walk: seeds {from}-{to}: {builds} built, {legs} legs walked, {bad} problems in {badSeeds} seeds, {growFailures} nights that added nothing; build+walk mean {(builds>0?buildMs/builds:0)} ms max {maxMs} ms");
    }
    static int wayDoneAtDayStart,navOnly,navRoutes;
}
