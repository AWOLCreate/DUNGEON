using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Super-prompt sections 24-25 (sp-lighting): gradual darkness from the dungeon's graph depth, and the volumetric shafts.
//   -executeMethod LightCheck.Run  [-lightSeeds 11,3,7,212] [-lightBoss 212]   (DungeonScene; one play session, a scene load per seed)
//      per seed: the depth table; continuity along every passage; walk (1.6 m/s) and sprint (6 m/s) from the entrance to the
//      deepest room and back at 30 frames a second, with the largest one-frame change of ambient, key light, fog and
//      reflection; rooms below the entrance stay deep; an overnight extension relights no visited room; eye-level captures
//      per zone (Logs/LightCheck/*.png in the Unity copy). The boss seed also checks the warm-to-cold boss approach.
//   -executeMethod LightCheck.Perf [-lightSeeds 11] [-perfShafts on|off|both]   frame cost along the seed's route (editor batch numbers)
// Each prints "LIGHT results N checks, M failures".
[InitializeOnLoad]
public static partial class LightCheck
{
    const string Key="Dungeon.LightCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static bool paced=true;static double lastTick;
    static float started;
    static LightCheck(){if(SessionState.GetString(Key,"")!="")EditorApplication.update+=Tick;}
    // Also reads "-name,value" as one argument (how an array of extra arguments can arrive through powershell -File).
    static string Arg(string name,string fallback){var a=Environment.GetCommandLineArgs().SelectMany(x=>x.StartsWith("-") && x.Contains(",")?x.Split(","):new[]{x}).ToArray();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:fallback;}
    static void Ok(bool pass,string what){count++;if(!pass)errors++;Debug.Log("LIGHT "+(pass?"PASS ":"FAIL ")+what);}
    static void Data(string what)=>Debug.Log("LIGHT data "+what);
    static int[] seeds;static int boss;
    static void Begin(string mode)
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        SessionState.SetString(Key,mode);
        SessionState.SetString(Key+".Seeds",Arg("-lightSeeds",mode=="perf"?"11":mode=="vol"?"11,212":mode=="clues"?"11,3,7,212,5,19,42,77,101,150":"11,3,7,212"));
        SessionState.SetInt(Key+".Boss",int.Parse(Arg("-lightBoss","212")));
        SessionState.SetString(Key+".Shafts",Arg("-perfShafts","both"));
        var list=SessionState.GetString(Key+".Seeds","11").Split(',').Select(int.Parse).ToArray();
        Seed(list[0],list[0]==SessionState.GetInt(Key+".Boss",212));
        SessionState.SetString("Dungeon.Modifiers.Force","none");
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        EditorApplication.update-=Tick;EditorApplication.update+=Tick;
        EditorApplication.EnterPlaymode();
    }
    static void Seed(int seed,bool throne){SessionState.SetInt("Kista.Seed",seed);SessionState.SetInt("Kista.Force",throne?1:-1);}
    public static void Run()=>Begin("light");
    public static void Perf()=>Begin("perf");
    // Section 25 checks only, on the first seed (a quicker loop while tuning).
    public static void Volume()=>Begin("vol");
    // The generated traps' own clues (TrapMechanism.All) under ClueLights, over ten seeds so every kind turns up.
    public static void Clues()=>Begin("clues");
    // Diagnosis of rendered-brightness drops along the seed's route (what SuperCheck.Dark counts): per metre the view's
    // brightness, the same view a frame later, the view with every point light off, the lights switched since the last
    // metre and the heading.
    public static void Drops()=>Begin("drops");
    // The depth gradient as the eye sees it (LightCheckGradient.cs): eye-level views from the entrance to the deepest room
    // on each seed, one contact sheet a seed.   [-lightSeeds 11,3,7]
    public static void Gradient()=>Begin("gradient");
    // The shaft views alone (LightCheckGradient.ShaftViews): -executeMethod LightCheck.Shafts [-lightSeeds 3,212]
    public static void Shafts()=>Begin("shafts");
    static void Tick()
    {
        string mode=SessionState.GetString(Key,"");
        if(mode=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
        try
        {
            if(started==0)started=Time.realtimeSinceStartup;
            // Each seed of a full run walks its route in and out at real pace (about 15 minutes a seed): the limit grows with them.
            int seedCount=SessionState.GetString(Key+".Seeds","11").Split(',').Length;
            if(Time.realtimeSinceStartup-started>600+1200*seedCount)throw new TimeoutException("LightCheck ran out of time");
            // Real-time pacing: WorldMood blends by unscaled (real) time, so frames are held to a real 1/30 s while it
            // matters; otherwise batch frames run several times faster than the game clock and every blend looks slower.
            if(paced){double wait=1000/30.0-(Time.realtimeSinceStartupAsDouble-lastTick)*1000;if(wait>0)System.Threading.Thread.Sleep((int)wait);}
            lastTick=Time.realtimeSinceStartupAsDouble;
            job??=mode=="perf"?PerfRun():mode=="drops"?DropsRun():mode=="gradient" || mode=="shafts"?GradientRun():LightRun();
            if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");SessionState.SetInt("Kista.Force",-1);SessionState.EraseString("Dungeon.Modifiers.Force");
        EditorApplication.update-=Tick;
        Time.captureFramerate=0;WorldMood.BlendSeconds=2.2f;
        Debug.Log($"LIGHT results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.time+s;Time.time<end;)yield return null;}
    static PlayerAttack p;
    static IEnumerable<object> FindWorld(KistaWorld old)
    {
        for(int i=0;i<2400 && (!(p=DungeonParty.Local<PlayerAttack>()) || !KistaWorld.Live || KistaWorld.Live==old || !WorldMood.Live);i++)yield return null;
        foreach(var _ in Wait(2))yield return null;
        p=DungeonParty.Local<PlayerAttack>();
        p.GetComponent<Health>().ConfigureState(90000,90000,false);
        foreach(var m in MonsterBrain.Living.ToList())if(m)m.gameObject.SetActive(false);
        // The throne hall seals whoever walks in until its King falls (KistaSeal): the King stays asleep for this test.
        foreach(var k in Object.FindObjectsByType<KistaSovereign>(FindObjectsSortMode.None))k.gameObject.SetActive(false);
    }
    static void Put(Vector3 feet,float yaw)
    {
        var cc=p.GetComponent<CharacterController>();bool was=cc.enabled;cc.enabled=false;
        p.transform.SetPositionAndRotation(feet,Quaternion.Euler(0,yaw,0));cc.enabled=was;Physics.SyncTransforms();
    }
    static float Lum(Color x)=>x.r*.2126f+x.g*.7152f+x.b*.0722f;
    static List<Transform> RoomsOf(KistaWorld w)=>typeof(KistaWorld).GetField("rooms",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(w) as List<Transform>;
    // The deepest reachable room (by band, then path length) and the path to it.
    static Vector3[] Route(KistaWorld w,out int target,out float total)
    {
        var plan=w.plan;var rooms=RoomsOf(w);target=-1;total=0;
        UnityEngine.AI.NavMesh.SamplePosition(rooms[0].position+Vector3.up*.1f,out var sh,4,UnityEngine.AI.NavMesh.AllAreas);
        UnityEngine.AI.NavMeshPath best=null;float bestScore=-1;
        for(int i=1;i<rooms.Count && i<plan.rooms.Count;i++)
        {
            if(!rooms[i])continue;
            var path=new UnityEngine.AI.NavMeshPath();
            if(!UnityEngine.AI.NavMesh.SamplePosition(rooms[i].position,out var h,4,UnityEngine.AI.NavMesh.AllAreas))continue;
            if(!UnityEngine.AI.NavMesh.CalculatePath(sh.position,h.position,UnityEngine.AI.NavMesh.AllAreas,path) || path.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete)continue;
            float len=0;for(int k=1;k<path.corners.Length;k++)len+=Vector3.Distance(path.corners[k-1],path.corners[k]);
            float score=plan.rooms[i].band*1000+len+(i==plan.boss?100000:0);
            if(score>bestScore){bestScore=score;best=path;target=i;}
        }
        if(best==null)return null;
        for(int k=1;k<best.corners.Length;k++)total+=Vector3.Distance(best.corners[k-1],best.corners[k]);
        return best.corners;
    }
    static Vector3 Along(Vector3[] c,float d)
    {
        for(int k=1;k<c.Length;k++){float seg=Vector3.Distance(c[k-1],c[k]);if(d<=seg)return Vector3.Lerp(c[k-1],c[k],seg<1e-4f?0:d/seg);d-=seg;}
        return c[^1];
    }
    // Per-frame limits at 30 frames a second: no one-frame change above this share of the larger of the two values
    // (the reported step was 76% of the ambient, 88% of the key light and reflection, 45% of the fog density in one frame).
    const float StepShare=.08f;
    static IEnumerator<object> LightRun()
    {
        var list=SessionState.GetString(Key+".Seeds","11").Split(',').Select(int.Parse).ToArray();
        int bossSeed=SessionState.GetInt(Key+".Boss",212);
        KistaWorld old=null;
        for(int si=0;si<list.Length;si++)
        {
            int seed=list[si];
            if(si>0)
            {
                Seed(seed,seed==bossSeed);
                old=KistaWorld.Live;
                SceneManager.LoadScene("DungeonScene");
            }
            foreach(var _ in FindWorld(old))yield return null;
            if(SessionState.GetString(Key,"")=="clues"){var only=RealClueRun(seed);while(only.MoveNext())yield return only.Current;continue;}
            if(si==0 || seed==bossSeed){var vol=VolumeRun(seed,3);while(vol.MoveNext())yield return vol.Current;if(si==0){vol=VolumeRun(seed,2);while(vol.MoveNext())yield return vol.Current;}var clue=ClueRun(seed);while(clue.MoveNext())yield return clue.Current;}
            {var real=RealClueRun(seed);while(real.MoveNext())yield return real.Current;}
            if(SessionState.GetString(Key,"")=="vol"){if(si+1<list.Length && list[si+1]==bossSeed){continue;}yield break;}
            var run=SeedRun(seed,seed==bossSeed);
            while(run.MoveNext())yield return run.Current;
        }
    }
    static IEnumerator<object> SeedRun(int seed,bool bossSeed)
    {
        Time.captureFramerate=30;
        var w=KistaWorld.Live;var plan=w.plan;var rooms=RoomsOf(w);var mood=WorldMood.Live;
        var tune=DepthLightTuning.Live;
        Data($"seed {seed}: day {plan.day}, {plan.rooms.Count} rooms, {plan.ways.Count} passages, boss room {plan.boss}, darkness factor {WorldMood.Darkness:F3}");
        // ---- The depth table ----
        var entrance=plan.rooms[0].center;
        foreach(var (r,i) in plan.rooms.Select((r,i)=>(r,i)))
            Data($"seed {seed} room {i} {r.theme} band {r.band} day {r.day} mood {w.RoomMood(i)} graph {w.RoomMetres(i):F0} m straight {Vector3.Distance(entrance,r.center):F0} m below {Mathf.Max(0,entrance.y-r.center.y):F0} m depth {w.RoomDepth(i):F2} shade {w.RoomShade(i):F2}");
        bool table=true;string bad="";
        for(int i=1;i<plan.rooms.Count;i++)
        {
            float straight=Vector3.Distance(entrance,plan.rooms[i].center),graph=w.RoomMetres(i);
            // The graph distance is never shorter than the straight line; the depth is the graph's, not the line's.
            if(graph+.5f<straight || Mathf.Abs(w.RoomDepth(i)-Mathf.Clamp01(graph/tune.deepMetres))>1e-4f){table=false;bad+=$" room {i}";}
        }
        Ok(table,$"seed {seed}: every room's light depth comes from its walked graph distance (never the straight line){bad}");
        // A deep room below or beside the entrance: close as the crow flies, far by the way in.
        var folded=Enumerable.Range(1,plan.rooms.Count-1).OrderByDescending(i=>w.RoomMetres(i)/Mathf.Max(1,Vector3.Distance(entrance,plan.rooms[i].center))).First();
        float fs=Vector3.Distance(entrance,plan.rooms[folded].center);
        Data($"seed {seed}: most folded room {folded} ({w.RoomMood(folded)}): {fs:F0} m from the entrance in a line, {w.RoomMetres(folded):F0} m by the way in, {Mathf.Max(0,entrance.y-plan.rooms[folded].center.y):F0} m below; shade {w.RoomShade(folded):F2}");
        bool deepStays=true;string deepWhy="";
        for(int i=1;i<plan.rooms.Count;i++)
        {
            var c=plan.rooms[i].center;
            bool under=entrance.y-c.y>=6 && new Vector2(c.x-entrance.x,c.z-entrance.z).magnitude<45;
            KistaWorld.Zone(w.RoomMood(i),Mathf.Clamp01(w.RoomMetres(i)/tune.deepMetres),w.Roofed(i),out _,out float want);
            if(under && (plan.rooms[i].band<2 || w.RoomShade(i)<tune.buriedShade-1e-4f) && plan.rooms[i].band>=2)deepStays=false;
            if(Mathf.Abs(want-w.RoomShade(i))>1e-4f){deepStays=false;deepWhy+=$" room {i} shade {w.RoomShade(i):F2} vs {want:F2}";}
            if(under)deepWhy+=$" [room {i} lies {entrance.y-c.y:F0} m under, {new Vector2(c.x-entrance.x,c.z-entrance.z).magnitude:F0} m across: band {plan.rooms[i].band}, shade {w.RoomShade(i):F2}]";
        }
        Ok(deepStays,$"seed {seed}: rooms below the entrance keep the shade of their depth by the way in{deepWhy}");
        // No reversal: from one roofed room to a roofed room deeper along a passage, the shade never falls (R24.19). A roofless
        // court further in is open sky again and is listed, not judged.
        {
            int back=0,courts=0;string backWhy="";float steepest=0;string steepWay="";
            foreach(var way in plan.ways)
            {
                int a=way.a,b=way.b;if(a<0 || b<0 || a>=plan.rooms.Count || b>=plan.rooms.Count)continue;
                if(w.RoomMetres(a)>w.RoomMetres(b))(a,b)=(b,a);
                float fall=w.RoomShade(a)-w.RoomShade(b);
                if(fall>.02f){if(w.Roofed(a) && w.Roofed(b)){back++;backWhy+=$" {way.id} room {a} {w.RoomShade(a):F2} -> room {b} {w.RoomShade(b):F2}";}else courts++;}
                // What the passage has to carry: the ratio of the place's brightness (1-(1-D)s^2) between its two rooms.
                float k=1-WorldMood.Darkness,la=1-k*w.RoomShade(a)*w.RoomShade(a),lb=1-k*w.RoomShade(b)*w.RoomShade(b),ratio=Mathf.Max(la,lb)/Mathf.Max(1e-3f,Mathf.Min(la,lb));
                if(ratio>steepest){steepest=ratio;steepWay=$"{way.id} room {a} ({w.RoomMood(a)}{(w.Roofed(a)?"":", court")}, shade {w.RoomShade(a):F2}) -> room {b} ({w.RoomMood(b)}, shade {w.RoomShade(b):F2})";}
            }
            Data($"seed {seed}: the largest change of the place's brightness any one passage carries is {steepest:F2} times ({steepWay})");
            Ok(back==0,$"seed {seed}: no roofed room is lighter than the roofed room before it on the way in ({back} reversals{backWhy}; {courts} passages come out into a roofless court)");
            // Two rooms' worth of darkness never falls on one passage: the brightness of the place changes by at most 2.5 times
            // across any passage (it was 3.8 times from a daylit outer hall straight into the deep, seed 11 p6).
            Ok(steepest<=2.5f,$"seed {seed}: no passage carries more than a 2.5-fold change in the brightness of the place ({steepest:F2})");
        }
        // ---- Continuity along every passage, read every quarter metre ----
        float worstPerMetre=0;string worstWay="";bool ends=true;
        for(int k=0;k<plan.ways.Count;k++)
        {
            var way=plan.ways[k];
            var pts=way.steps.Select(s=>w.transform.TransformPoint(s)+Vector3.up*.9f).ToArray();
            float len=0;for(int j=1;j<pts.Length;j++)len+=Vector3.Distance(pts[j-1],pts[j]);
            float prev=-1;
            for(float d=-1.5f;d<=len+1.5f;d+=.25f)
            {
                Vector3 at=d<0?pts[0]+(pts[0]-pts[1]).normalized*-d:d>len?pts[^1]+(pts[^1]-pts[^2]).normalized*(d-len):Along(pts,d);
                if(!w.LightAt(at,out var s))continue;
                if(prev>=0){float per=Mathf.Abs(s.shade-prev)/.25f;if(per>worstPerMetre){worstPerMetre=per;worstWay=$"{way.id} {w.RoomMood(way.a)}->{w.RoomMood(way.b)} at {d:F2} m of {len:F1}";}}
                prev=s.shade;
            }
            // The change of light reaches into each room by at most doorBlend metres: past that (toward the room's middle, where
            // the room is that deep) the reading is the room's own.
            float into=DepthLightTuning.Live.doorBlend+.5f;
            var ca=w.transform.TransformPoint(plan.rooms[way.a].center);var cb=w.transform.TransformPoint(plan.rooms[way.b].center);
            ca.y=pts[0].y;cb.y=pts[^1].y;
            var ia=new KistaWorld.LightSample{shade=w.RoomShade(way.a)};var ib=new KistaWorld.LightSample{shade=w.RoomShade(way.b)};
            if(Vector3.Distance(pts[0],ca)>into+.5f)w.LightAt(pts[0]+(ca-pts[0]).normalized*into,out ia);
            if(Vector3.Distance(pts[^1],cb)>into+.5f)w.LightAt(pts[^1]+(cb-pts[^1]).normalized*into,out ib);
            if(Mathf.Abs(ia.shade-w.RoomShade(way.a))>.02f || Mathf.Abs(ib.shade-w.RoomShade(way.b))>.02f){ends=false;worstWay+=$" (door of {way.id}: {ia.shade:F2}/{w.RoomShade(way.a):F2}, {ib.shade:F2}/{w.RoomShade(way.b):F2})";}
        }
        Ok(worstPerMetre<.25f && ends,$"seed {seed}: the shade changes smoothly along every passage and reaches each room's own value within the door blend (steepest {worstPerMetre:F3} per metre, {worstWay})");
        // ---- Walk and sprint, both ways ----
        var corners=Route(w,out int target,out float total);
        Ok(corners!=null,$"seed {seed}: a complete path from the entrance to the deepest room (room {target}, {w.RoomMood(target)}, band {(target>=0?plan.rooms[target].band:-1)}, {total:F0} m)");
        if(corners==null)yield break;
        var cc=p.GetComponent<CharacterController>();
        var csv=new StringBuilder("pass,metre,place,sky,shade,ambSky,keyIntensity,fogDensity,fogLum,reflection\n");
        // Where the light changes along the route: every metre in a passage between two moods or where the shade moves.
        var window=new bool[Mathf.CeilToInt(total)+2];
        {
            float lastShade=-1;string lastPlace=null;
            for(int m=0;m<window.Length;m++)
            {
                if(!w.LightAt(Along(corners,m)+Vector3.up*.9f,out var s))continue;
                bool change=s.from!=s.to || lastShade>=0 && Mathf.Abs(s.shade-lastShade)>.005f || lastPlace!=null && s.Place!=lastPlace;
                lastShade=s.shade;lastPlace=s.Place;
                if(change)for(int k=Mathf.Max(0,m-20);k<=Mathf.Min(window.Length-1,m+20);k++)window[k]=true;
            }
        }
        foreach(var (name,speed,back) in new[]{("walk in",1.6f,false),("walk out",1.6f,true),("sprint in",6f,false),("sprint out",6f,true)})
        {
            WorldMood.BlendSeconds=2.2f;
            float d0=back?total:0;
            Put(Along(corners,d0),0);cc.enabled=false;
            foreach(var _ in Wait(4))yield return null;
            float[] prev=null;float[] worst=new float[4];string[] where=new string[4];string[] names={"ambient","key light","fog density","reflection"};
            float travelled=0,lastRow=-9;
            while(travelled<total)
            {
                travelled=Mathf.Min(total,travelled+speed/30f);
                float d=back?total-travelled:travelled;
                // A sprint is paced the whole way; a walk within 20 m of every change of light (the plateaus between are
                // walked at batch speed to keep the run short, and not counted).
                bool counted=speed>3 || window[Mathf.Clamp((int)d,0,window.Length-1)];
                paced=counted;
                if(!counted){prev=null;}
                var pos=Along(corners,d);var ahead=Along(corners,back?d-1:d+1)-pos;ahead.y=0;
                p.transform.SetPositionAndRotation(pos,ahead.sqrMagnitude>1e-4f?Quaternion.LookRotation(ahead):p.transform.rotation);
                yield return null;
                var now=new[]{Lum(RenderSettings.ambientSkyColor),RenderSettings.sun?RenderSettings.sun.intensity:0,RenderSettings.fogDensity,RenderSettings.reflectionIntensity};
                if(prev!=null && counted)for(int k=0;k<4;k++)
                {
                    float share=Mathf.Abs(now[k]-prev[k])/Mathf.Max(k==1?.01f:1e-4f,Mathf.Max(now[k],prev[k]));   // the end of a key light's fade, under a hundredth, is not seen
                    if(share>worst[k]){worst[k]=share;where[k]=$"{d:F1} m ({mood.Place}, {prev[k]:F4} -> {now[k]:F4})";}
                }
                if(counted)prev=now;
                if(Mathf.Abs(d-lastRow)>=.5f){lastRow=d;csv.Append($"{name},{d:F1},{mood.Place},{mood.Sky:F3},{mood.Shade:F3},{now[0]:F4},{now[1]:F3},{now[2]:F4},{Lum(RenderSettings.fogColor):F4},{now[3]:F2}\n");}
            }
            paced=true;
            Data($"seed {seed} {name} at {speed} m/s over {total:F0} m ({(speed>3?"all of it":$"{window.Count(x=>x)} m near changes of light")} at a real 30 frames a second): largest one-frame change "+string.Join(", ",Enumerable.Range(0,4).Select(k=>$"{names[k]} {worst[k]*100:F1}% at {where[k]}")));
            Ok(worst.All(x=>x<=StepShare),$"seed {seed} {name}: no one-frame step in ambient, key light, fog or reflection above {StepShare*100:F0}% (largest {worst.Max()*100:F1}%)");
        }
        // ---- What the eye sees: the rendered view along the route, SuperCheck.Dark's measure (a fall of over 40% within
        // a metre), with the eye on the floor under the route and never inside stone. SuperCheck slides the eye along the
        // straight lines between path corners, which pass under stairs and through tombs and pillars (drop-*.png).
        foreach(var (name,speed,back) in new[]{("walk in",1.6f,false),("sprint out",6f,true)})
        {
            float d0=back?total:0;
            Put(Floor(Along(corners,d0)),0);cc.enabled=false;
            foreach(var _ in Wait(4))yield return null;
            float prevSeen=-1,prevRaw=-1,lastMetre=-1,travelled=0;int drops=0,small=0,rawDrops=0,views=0,skipped=0,lightFalls=0,litDrops=0;float worstLight=0;string worstLightAt="";WorldMood.State? prevState=null;var where=new List<string>();
            while(travelled<total)
            {
                travelled=Mathf.Min(total,travelled+speed/30f);
                float d=back?total-travelled:travelled;
                var pos=Floor(Along(corners,d));var ahead=Along(corners,back?d-1:d+1)-Along(corners,d);ahead.y=0;
                p.transform.SetPositionAndRotation(pos,ahead.sqrMagnitude>1e-4f?Quaternion.LookRotation(ahead):p.transform.rotation);
                yield return null;
                float metre=Mathf.Round(d);
                if(metre==lastMetre || Mathf.Abs(d-metre)>speed/60f)continue;
                lastMetre=metre;
                var cam=Camera.main;
                if(!cam || InStone(cam.transform.position)){skipped++;prevSeen=prevRaw=-1;prevState=null;continue;}
                SmallSeen(cam);float plainRaw=rawSeen;float seen=SmallSeen(cam,true);views++;
                // The same view under the light of the previous metre: what the change of light alone does to it.
                var nowState=mood.Applied;float lightOnly=0;
                if(prevState.HasValue)
                {
                    float under=SmallSeen(cam);float underRaw=rawSeen;
                    mood.Show(prevState.Value);SmallSeen(cam);float wasRaw=rawSeen;mood.Show(nowState);
                    float fall=(wasRaw-underRaw)/Mathf.Max(1e-4f,wasRaw);lightOnly=fall;
                    if(fall>worstLight){worstLight=fall;worstLightAt=$"{metre:F0} m ({mood.Place}, {wasRaw:F3} -> {underRaw:F3})";}
                    if(fall>.4f && wasRaw-underRaw>.01f)lightFalls++;
                }
                prevState=nowState;
                // Counted: over 40% and over 0.03 of luminance (8 of 255 levels; the reported step was 0.084). Smaller falls in the
                // near-black of the deep (a flame's own glow leaving the frame) are listed, not counted.
                if(prevSeen>0 && seen<prevSeen*.6f && prevSeen-seen>.01f){bool big=prevSeen-seen>.03f;if(big){drops++;if(lightOnly>=.08f)litDrops++;}else small++;if(where.Count<8)where.Add($"{metre:F0} m {prevSeen:F3}->{seen:F3} ({mood.Place}{(big?"":", under 0.03")}; the change of light alone darkens this same view by {lightOnly*100:F1}%)");}
                if(prevRaw>0 && plainRaw<prevRaw*.6f && prevRaw-plainRaw>.01f)rawDrops++;
                prevSeen=seen;prevRaw=plainRaw;
            }
            Data($"seed {seed} rendered {name} at {speed} m/s: {views} views a metre apart ({skipped} skipped with the eye in stone), {drops} falls over 40% and 0.03 within a metre ({small} more under 0.03) in the light of the place (view with fires and lamps off, less its brightest tenth){(where.Count>0?": "+string.Join("; ",where):"")}; {rawDrops} in the plain view (where looked at: fires and lit door frames passing out of view)");
            Data($"seed {seed} rendered {name}: the same view under the previous metre's light and this one's: largest darkening {worstLight*100:F1}% at {worstLightAt}");
            Ok(lightFalls==0 && worstLight<.08f,$"seed {seed} rendered {name}: a metre's change of light never darkens the view by more than 8% ({lightFalls} over 40%, largest {worstLight*100:F1}%)");
            // Listed, not judged: falls in the view itself also come from what enters and leaves it (a lit door jamb at the eye,
            // drop-153/155 on seed 7); the check above holds the view still and changes only the light.
            Ok(litDrops==0,$"seed {seed} rendered {name}: no fall of the view by 40% within a metre comes from the light ({drops} such falls with fires and lamps off; in {litDrops} of them the change of light alone darkens the same view by 8% or more: the rest is what passes out of view)");
        }
        cc.enabled=true;
        Directory.CreateDirectory("Logs/LightCheck");
        File.WriteAllText($"Logs/LightCheck/route-seed{seed}.csv",csv.ToString());
        // ---- Local per player (R24.12): the light of the place is the local player's place, whoever else stands elsewhere.
        // A party member's replica (NetworkTraveller, as DungeonParty makes for a remote player) stands in the deepest room
        // with a lamp while the local player stands at the gate. Network play itself is not exercised (on hold).
        {
            Put(rooms[0].position+Vector3.up*.15f,0);
            foreach(var _ in Wait(3.5f))yield return null;
            float amb0=Lum(RenderSettings.ambientSkyColor),shade0=mood.Shade;string place0=mood.Place;
            var other=new GameObject("Party replica (LightCheck)");other.AddComponent<NetworkTraveller>();
            other.transform.position=rooms[target].position+Vector3.up;
            var lamp=other.AddComponent<Light>();lamp.type=LightType.Point;lamp.intensity=2;lamp.range=8;
            foreach(var _ in Wait(2))yield return null;
            bool mine=DungeonParty.Local<PlayerAttack>()==p;
            w.LightAt(other.transform.position,out var theirs);
            float amb1=Lum(RenderSettings.ambientSkyColor);
            Data($"seed {seed} local light: local player at the gate ({place0}, shade {shade0:F2}, ambient {amb0:F4}); with a party replica in room {target} ({theirs.Place}, shade {theirs.shade:F2}): place {mood.Place}, shade {mood.Shade:F2}, ambient {amb1:F4}");
            Ok(mine && mood.Place==place0 && Mathf.Abs(mood.Shade-shade0)<1e-3f && Mathf.Abs(amb1-amb0)<=amb0*.01f && theirs.shade>shade0+.3f,
                $"seed {seed}: the light stays the local player's own while a party member stands in the deep (their place reads shade {theirs.shade:F2}, ours stays {mood.Shade:F2}); network play unverified");
            Object.Destroy(other);
        }
        // ---- Boss approach: warm torches give way to cold blue ----
        if(plan.boss>=0)
        {
            var vigil=plan.ways.FirstOrDefault(x=>x.b==plan.boss || x.a==plan.boss);
            if(vigil!=null)
            {
                int from=vigil.a==plan.boss?vigil.b:vigil.a;
                var site=plan.ways.FirstOrDefault(x=>(x.b==from || x.a==from) && x!=vigil);
                var path=new List<Vector3>();
                if(site!=null){var s=site.steps.Select(q=>w.transform.TransformPoint(q)).ToList();if(site.b!=from)s.Reverse();path.AddRange(s);}
                var v=vigil.steps.Select(q=>w.transform.TransformPoint(q)).ToList();if(vigil.b!=plan.boss)v.Reverse();path.AddRange(v);
                var pts=path.Select(q=>q+Vector3.up*.9f).ToArray();
                float len=0;for(int j=1;j<pts.Length;j++)len+=Vector3.Distance(pts[j-1],pts[j]);
                WorldMood.BlendSeconds=0;
                float lastCool=-1;bool cooling=true;var line=new StringBuilder();
                for(float d=0;d<=len;d+=len/24)
                {
                    Put(Along(pts,d)-Vector3.up*.9f,0);yield return null;yield return null;
                    var m=mood.Current;float cool=m.sun.b/Mathf.Max(.01f,m.sun.r+m.sun.b);
                    line.Append($" {cool:F2}");
                    if(lastCool>=0 && cool<lastCool-.01f)cooling=false;
                    lastCool=cool;
                }
                WorldMood.BlendSeconds=2.2f;
                Data($"seed {seed} boss approach (site -> vigil -> throne, {len:F0} m): key-light blue share{line}");
                Ok(cooling && lastCool>.45f,$"seed {seed}: the boss approach turns from warm to cold blue without a reversal (ends at {lastCool:F2})");
            }
        }
        // ---- Eye-level captures per zone ----
        var zones=new Dictionary<string,int>();
        for(int i=0;i<plan.rooms.Count && i<rooms.Count;i++)
        {
            if(!rooms[i])continue;
            string z=w.RoomMood(i);if(z=="outer")z=w.RoomDepth(i)<tune.outerSpan*.5f?"outer-shallow":"outer-deep";
            if(i==plan.boss)z="throne";
            if(!zones.ContainsKey(z) || plan.rooms[i].width*plan.rooms[i].length>plan.rooms[zones[z]].width*plan.rooms[zones[z]].length)zones[z]=i;
        }
        // Per zone (R24.13-17): local contrast (bright pools against dark recesses, never one flat level), what a carried
        // light adds (it should matter in the deep and hardly at all in daylight), and no dark screen overlay anywhere.
        int flat=0,overlays=0;float deepGain=-1,openGain=-1,deepShade=-1;string zoneLine="";
        (float p10,float p50,float p95) Spread(){var px=shotTex.GetPixels32();var v=new float[px.Length];for(int k=0;k<px.Length;k++)v[k]=(px[k].r*.3f+px[k].g*.59f+px[k].b*.11f)/255;Array.Sort(v);return (v[v.Length/10],v[v.Length/2],v[v.Length*95/100]);}
        foreach(var (z,i) in zones.OrderBy(x=>x.Value))
        {
            var t=rooms[i];var r=plan.rooms[i];
            Put(t.position-t.forward*(r.length*.4f)+Vector3.up*.15f,t.eulerAngles.y);
            foreach(var _ in Wait(3.2f))yield return null;
            Shoot($"seed{seed}-{i:00}-{z}",out float lum);
            var (p10,p50,p95)=Spread();
            // Normalized interpercentile range: (95th - 10th percentile) / median. A plain ratio of brightest to median marks a
            // bright daylit view flat however varied it is (the gate: 1.48).
            float spread=(p95-p10)/Mathf.Max(p50,.004f);if(spread<.6f)flat++;
            // A dark overlay: any active screen-space graphic covering most of the screen in a dark colour, or a volume
            // pushing exposure down.
            foreach(var g in Object.FindObjectsByType<UnityEngine.UI.Graphic>(FindObjectsSortMode.None))
            {
                if(!g.isActiveAndEnabled || !g.canvas || g.canvas.renderMode!=RenderMode.ScreenSpaceOverlay || g.color.a<.05f || g.canvasRenderer.GetAlpha()<.05f)continue;
                var rc=g.rectTransform.rect;var sc=g.canvas.transform.localScale;
                if(rc.width*sc.x<Screen.width*.8f || rc.height*sc.y<Screen.height*.8f)continue;
                if(g.color.maxColorComponent<.3f){overlays++;Data($"seed {seed} capture {z}: full-screen dark graphic {g.name} ({g.color})");}
            }
            foreach(var vol in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None))
                if(vol.isActiveAndEnabled && vol.weight>0 && vol.profile && vol.profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var ca) && ca.active && ca.postExposure.overrideState && ca.postExposure.value<-.01f){overlays++;Data($"seed {seed} capture {z}: volume {vol.name} exposure {ca.postExposure.value:F2}");}
            // A carried light: the Mage's Light on the player's shoulder.
            var orb=ConjuredLight.Cast(p.transform,LightKind.MageLight);
            foreach(var _ in Wait(1.2f))yield return null;
            Shoot(null,out float withOrb);
            if(orb)orb.End();
            foreach(var _ in Wait(.6f))yield return null;
            float gain=(withOrb-lum)/Mathf.Max(lum,.004f);
            // The throne hall is a lit place at the bottom of the dark: a carried light is not what one sees by there.
            if(mood.Shade>deepShade && !ThroneHall.Lends){deepShade=mood.Shade;deepGain=gain;}
            if(z=="outer-shallow")openGain=gain;
            zoneLine+=$" {z}: 10/50/95% {p10:F3}/{p50:F3}/{p95:F3} (spread {spread:F1}), carried light +{gain*100:F0}%;";
            Seen(false,$"seed{seed}-{i:00}-{z}-novolume");Seen(true);
            Data($"seed {seed} capture {z} (room {i}, depth {w.RoomDepth(i):F2}, shade {mood.Shade:F2}): mean brightness {lum:F3}");
        }
        Data($"seed {seed} zones:{zoneLine}");
        Ok(flat==0,$"seed {seed}: every zone keeps local contrast ((95th - 10th percentile) / median at least 0.6; {flat} flat of {zones.Count})");
        Ok(overlays==0,$"seed {seed}: no dark screen overlay or exposure cut stands in for the lighting ({overlays} found over {zones.Count} zones)");
        Ok(deepGain>.25f && (openGain<0 || openGain<deepGain*.5f),$"seed {seed}: a carried light matters in the deepest zone (+{deepGain*100:F0}% at shade {deepShade:F2}) and far less in daylight ({(openGain<0?"no daylight capture":$"+{openGain*100:F0}%")})");
        // ---- Overnight extension: no visited room relights ----
        if(plan.day<3 && !bossSeed)
        {
            int n=plan.rooms.Count;
            var before=Enumerable.Range(0,n).Select(i=>(w.RoomMetres(i),w.RoomShade(i))).ToArray();
            var probes=Enumerable.Range(0,n).Where(i=>i<rooms.Count && rooms[i]).Select(i=>rooms[i].position+Vector3.up).ToArray();
            var readBefore=probes.Select(q=>{w.LightAt(q,out var s);return s.shade;}).ToArray();
            // Stand in a visited room and let the light settle.
            var stand=rooms[Mathf.Min(n-1,Mathf.Max(1,target))];
            Put(stand.position+Vector3.up*.15f,0);foreach(var _ in Wait(3.5f))yield return null;
            float ambBefore=Lum(RenderSettings.ambientSkyColor),keyBefore=RenderSettings.sun?RenderSettings.sun.intensity:0;
            bool grew=w.Grow();
            foreach(var _ in Wait(3.5f))yield return null;
            var after=Enumerable.Range(0,n).Select(i=>(w.RoomMetres(i),w.RoomShade(i))).ToArray();
            var readAfter=probes.Select(q=>{w.LightAt(q,out var s);return s.shade;}).ToArray();
            int changed=Enumerable.Range(0,n).Count(i=>Mathf.Abs(before[i].Item1-after[i].Item1)>1e-3f || Mathf.Abs(before[i].Item2-after[i].Item2)>1e-5f);
            int readChanged=Enumerable.Range(0,probes.Length).Count(i=>Mathf.Abs(readBefore[i]-readAfter[i])>1e-5f);
            float ambAfter=Lum(RenderSettings.ambientSkyColor),keyAfter=RenderSettings.sun?RenderSettings.sun.intensity:0;
            Data($"seed {seed} extension: grew {grew}, day {plan.day}->{w.plan.day}, rooms {n}->{w.plan.rooms.Count}, passages ->{w.plan.ways.Count}; old rooms changed {changed}, readings changed {readChanged}; ambient where we stand {ambBefore:F4} -> {ambAfter:F4}, key {keyBefore:F3} -> {keyAfter:F3}");
            Ok(grew && w.plan.rooms.Count>n && changed==0 && readChanged==0 && Mathf.Abs(ambAfter-ambBefore)<=Mathf.Max(.0005f,ambBefore*.01f),
                $"seed {seed}: appending a night's tiles ({n} -> {w.plan.rooms.Count} rooms) relights none of the {n} visited rooms");
        }
    }
    // ================================================================================================================
    // Section 25: shafts where light enters, glows around lights, nothing through walls, tiers.
    // ================================================================================================================
    static float Seen(bool on,string file=null)
    {
        VolumetricTuning.Live.enabled=on;
        VolumetricShafts.Live.SendMessage("LateUpdate");
        Shoot(file,out float lum);
        return lum;
    }
    // Section 41 readability in section 24's dark: a dart trap's clue (a plate standing proud of the floor with a dark
    // seam, three holes in an odd stone) built 6 m ahead in the deepest passage of the route, seen with and without its
    // clue light. The traps measured 0.036 peak change for such a clue in a deep passage (mean view 0.027). The clue must
    // stand out (peak change at least 0.08) while the view as a whole stays dark (mean up by under 0.006).
    // The generated traps themselves (TrapMechanism.All, section 41): each one in a shaded place, seen from a standing spot
    // 4 to 7 m off with a clear line to its clue, the way the traps pass looked from doorways. Its clue must stand out under
    // its clue light while the view stays dark; the dart trap's figures are reported against the traps pass's 0.027 mean.
    // What a clue light adds to the view outside the clue itself: with the clue hidden, light on against off, averaged over
    // every pixel the clue does not occupy (the clue's pixels: where showing it changes the view, lit or unlit).
    static float Around(float[] bare,float[] unlit,float[] bareLit,float[] withLit)
    {
        double sum=0;int n=0;
        for(int i=0;i<bare.Length;i++)
        {
            if(Mathf.Abs(bare[i]-unlit[i])>.004f || Mathf.Abs(bareLit[i]-withLit[i])>.004f)continue;
            sum+=bareLit[i]-bare[i];n++;
        }
        return n==0?0:(float)(sum/n);
    }
    static IEnumerator<object> RealClueRun(int seed)
    {
        var w=KistaWorld.Live;var clueLights=ClueLights.Live;if(!clueLights)yield break;
        WorldMood.ForceHour=13;
        var traps=TrapMechanism.All.Where(t=>t && ClueLights.ClueBounds(t.transform,out _)).ToList();
        Data($"seed {seed}: {traps.Count} generated traps with clues ({string.Join(", ",traps.GroupBy(t=>t.Kind).Select(g=>$"{g.Count()} {g.Key}"))})");
        var cc=p.GetComponent<CharacterController>();
        var view=p.GetComponent<StarterAssets.FirstPersonController>().CinemachineCameraTarget.transform;
        int tested=0,readable=0,dark=0;float dartMean=-1,dartBefore=-1,dartAfter=-1;
        foreach(var trap in traps.OrderBy(t=>t.Kind=="darts"?0:1))
        {
            if(tested>=6)break;
            ClueLights.ClueBounds(trap.transform,out var b);
            if(!w.LightAt(b.center,out var ls) || ls.shade<.5f)continue;
            // Clue parts placed inside other geometry (a pillar, a wall) cannot be seen whatever the light: listed for the traps owner.
            var buried=trap.GetComponentsInChildren<Renderer>().Where(r=>r.name.StartsWith("Clue") && r.enabled)
                .Where(r=>Physics.OverlapSphere(r.bounds.center,.002f,~0,QueryTriggerInteraction.Ignore).Any(c=>!c.transform.IsChildOf(trap.transform) && !c.transform.IsChildOf(p.transform)))
                .Select(r=>$"{r.transform.parent?.name}/{r.name}").Distinct().ToList();
            if(buried.Count>0)Data($"seed {seed} trap {trap.Kind} '{trap.id}': clue parts inside other geometry: {string.Join(", ",buried)}");
            // A standing spot with a clear view of the clue.
            var stands=new List<Vector3>();
            for(int k=0;k<24 && stands.Count<6;k++)
            {
                float ang=k*15f,r=4+(k%3);
                var tryAt=b.center+Quaternion.Euler(0,ang,0)*Vector3.forward*r;
                if(!UnityEngine.AI.NavMesh.SamplePosition(tryAt,out var hit,1.2f,UnityEngine.AI.NavMesh.AllAreas))continue;
                var eye=hit.position+Vector3.up*1.6f;
                // Every clue part in clear sight (a pillar or a door jamb in front of it does not count as a view of it).
                bool clear=true;
                foreach(var part in trap.GetComponentsInChildren<Renderer>().Where(r=>r.name.StartsWith("Clue") && r.enabled))
                {
                    var c=part.bounds.center;
                    if(Physics.Linecast(eye,c,out var block,~0,QueryTriggerInteraction.Ignore) && !block.collider.transform.IsChildOf(trap.transform) && Vector3.Distance(block.point,c)>Mathf.Max(.15f,part.bounds.extents.magnitude)){clear=false;break;}
                }
                if(!clear)continue;
                stands.Add(hit.position);
            }
            // The stand with the best view of the clue: the most pixels the clue changes in the dark, its light off (a pillar
            // without a collider can still hide it from a stand the line test passed).
            bool seen=false;int bestPx=0;string bestLine=null;float bMean=0,bBefore=0,bAfter=0,bUp=0;
            foreach(var standAt in stands)
            {
            Vector3? stand=standAt;
            var fwd=b.center-stand.Value;fwd.y=0;
            Put(stand.Value,Quaternion.LookRotation(fwd).eulerAngles.y);cc.enabled=false;
            var to=b.center-view.position;view.localRotation=Quaternion.Euler(Mathf.Atan2(-to.y,new Vector2(to.x,to.z).magnitude)*Mathf.Rad2Deg,0,0);
            foreach(var _ in Wait(2))yield return null;
            var parts=trap.GetComponentsInChildren<Renderer>().Where(r=>r.name.StartsWith("Clue") && r.enabled).ToArray();
            var mine=clueLights.GetComponentsInChildren<Light>().Where(l=>l.enabled).ToArray();
            float[] View(){Shoot(null,out _);var px=shotTex.GetPixels32();var v=new float[px.Length];for(int i=0;i<px.Length;i++)v[i]=(px[i].r*.3f+px[i].g*.59f+px[i].b*.11f)/255;return v;}
            float Peak(float[] a,float[] c){float pk=0;for(int i=0;i<a.Length;i++)pk=Mathf.Max(pk,Mathf.Abs(a[i]-c[i]));return pk;}
            foreach(var l in mine)l.enabled=true;
            foreach(var r in parts)r.enabled=false;var bareLit=View();
            foreach(var r in parts)r.enabled=true;var withLit=View();
            foreach(var l in mine)l.enabled=false;var unlit=View();
            foreach(var r in parts)r.enabled=false;var bare=View();
            foreach(var r in parts)r.enabled=true;foreach(var l in mine)l.enabled=true;
            float before=Peak(bare,unlit),after=Peak(bareLit,withLit),mean=unlit.Average(),up=Around(bare,unlit,bareLit,withLit);
            int px=0;for(int i=0;i<bare.Length;i++)if(Mathf.Abs(bare[i]-unlit[i])>.004f || Mathf.Abs(bareLit[i]-withLit[i])>.004f)px++;
            if(px<=bestPx)continue;
            bestPx=px;seen=true;bMean=mean;bBefore=before;bAfter=after;bUp=up;
            foreach(var l in mine)l.enabled=true;Shoot($"seed{seed}-trap-{trap.Kind}-{tested}-lit",out _);foreach(var l in mine)l.enabled=false;Shoot($"seed{seed}-trap-{trap.Kind}-{tested}-unlit",out _);foreach(var l in mine)l.enabled=true;
            bestLine=$"seed {seed} trap {trap.Kind} '{trap.id}' at shade {ls.shade:F2}, seen from {Vector3.Distance(stand.Value,b.center):F1} m (best of {stands.Count} stands, clue on {px} pixels): view mean {mean:F3}; clue peak change {before:F3} without its light, {after:F3} with ({mine.Length} clue lights near); view outside the clue up {up:F4}";
            }
            if(seen)
            {
                Data(bestLine);
                tested++;if(bAfter>=.08f)readable++;if(bUp<.006f)dark++;
                if(trap.Kind=="darts" && dartMean<0){dartMean=bMean;dartBefore=bBefore;dartAfter=bAfter;}
            }
            if(!seen && stands.Count>0)Data($"seed {seed} trap {trap.Kind} '{trap.id}': its clue changes no pixel from any of {stands.Count} clear stands (not counted)");
        }
        view.localRotation=Quaternion.identity;cc.enabled=true;WorldMood.ForceHour=-1;
        if(tested==0){Data($"seed {seed}: no generated trap stands in a shaded place with a clear view of its clue");yield break;}
        if(dartMean>=0)Data($"seed {seed} dart trap clue: view mean luminance {dartMean:F3}, clue peak change {dartBefore:F3} -> {dartAfter:F3} with its clue light");
        Ok(readable==tested,$"seed {seed}: every generated trap clue in the shade stands out under its clue light ({readable} of {tested} at a peak change of 0.08 or more)");
        Ok(dark==tested,$"seed {seed}: no clue light lifts the dark around it ({dark} of {tested} with the view outside the clue up under 0.006)");
    }
    static IEnumerator<object> ClueRun(int seed)
    {
        var w=KistaWorld.Live;var clueLights=ClueLights.Live;
        Ok(clueLights,$"seed {seed}: clue lights are installed");
        if(!clueLights)yield break;
        WorldMood.ForceHour=13;
        var corners=Route(w,out _,out float total);if(corners==null)yield break;
        float spot=-1,bestShade=-1,bestFar=-1;
        var fires=Object.FindObjectsByType<Light>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(l=>l.intensity>.1f && (l.type==LightType.Point || l.type==LightType.Spot) && l.name!="NearSight").Select(l=>l.transform.position).ToList();
        for(float d=6;d<total-6;d+=1)
        {
            if(!w.LightAt(Floor(Along(corners,d))+Vector3.up,out var a) || a.room>=0)continue;
            if(!w.LightAt(Floor(Along(corners,d+6f))+Vector3.up,out var b) || b.room>=0)continue;
            var dir=Along(corners,d+6f)-Along(corners,d);dir.y=0;
            if(Vector3.Angle(dir,Along(corners,d+1)-Along(corners,d))>8)continue;
            // The darkest stretch: deep, and as far from any burning fire as the route allows (the traps' own sight points
            // looked down unlit passages).
            if(Mathf.Min(a.shade,b.shade)<.9f)continue;
            var mid=Along(corners,d+3);float far=fires.Count==0?99:fires.Min(f=>Vector3.Distance(f,mid));
            if(far>bestFar){bestFar=far;bestShade=Mathf.Min(a.shade,b.shade);spot=d;}
        }
        Ok(spot>=0,$"seed {seed}: a deep passage on the route for the clue test ({spot:F0} m, shade {bestShade:F2}, nearest burning fire {bestFar:F0} m)");
        if(spot<0)yield break;
        var eye=Floor(Along(corners,spot));var at=Floor(Along(corners,spot+6f));var fwd=at-eye;fwd.y=0;fwd.Normalize();
        Put(eye,Quaternion.LookRotation(fwd).eulerAngles.y);var cc=p.GetComponent<CharacterController>();cc.enabled=false;
        // A real dart trap (section 41's DartTrap, through TrapVariant.Spawn as TrapDirectorVariants places one in a passage):
        // its proud slab and gap on the floor 6 m ahead, its holes and odd stone in the wall to the right at waist height.
        float half=2.6f;if(Physics.Raycast(at+Vector3.up*1.05f,Vector3.Cross(Vector3.up,fwd),out var wallHit,8,~0,QueryTriggerInteraction.Ignore))half=wallHit.distance-.01f;
        var dart=TrapVariant.Spawn<DartTrap>(KistaWorld.Live.transform,"lightcheck.darts","lightcheck",at,Quaternion.LookRotation(fwd),seed,"",x=>x.span=half);
        var root=dart.transform;
        Ok(TrapMechanism.All.Contains(dart),$"seed {seed}: the dart trap is a real TrapMechanism ({dart.Kind}, launcher wall {half:F1} m to the side)");
        foreach(var _ in Wait(3))yield return null;
        var parts=root.GetComponentsInChildren<Renderer>().Where(r=>r.name.StartsWith("Clue")).ToArray();
        float[] View(){Shoot(null,out _);var px=shotTex.GetPixels32();var v=new float[px.Length];for(int i=0;i<px.Length;i++)v[i]=(px[i].r*.3f+px[i].g*.59f+px[i].b*.11f)/255;return v;}
        (float peak,float mean) Diff(float[] a,float[] b){float pk=0,m=0;for(int i=0;i<a.Length;i++){float d=Mathf.Abs(a[i]-b[i]);pk=Mathf.Max(pk,d);m+=b[i];}return (pk,m/b.Length);}
        // Looking at the clue, the way a wary player scans the floor ahead.
        var view=p.GetComponent<StarterAssets.FirstPersonController>().CinemachineCameraTarget.transform;
        var toClue=Vector3.Lerp(at,dart.launcher.position,.35f)-view.position;view.localRotation=Quaternion.Euler(Mathf.Atan2(-toClue.y,new Vector2(toClue.x,toClue.z).magnitude)*Mathf.Rad2Deg,0,0);
        foreach(var _ in Wait(1))yield return null;
        // Four renders in the same frame (nothing else may change between them): clue hidden or shown, its light off or on.
        int lit=clueLights.Lit;var mine=clueLights.GetComponentsInChildren<Light>().Where(l=>l.enabled).ToArray();
        void Lights(bool on){foreach(var l in mine)l.enabled=on;}
        Lights(true);
        foreach(var r in parts)r.enabled=false;var bareLit=View();
        foreach(var r in parts)r.enabled=true;var withLit=View();Shoot($"seed{seed}-clue-lit",out _);
        Lights(false);var unlit=View();Shoot($"seed{seed}-clue-unlit",out _);
        foreach(var r in parts)r.enabled=false;var bare=View();
        foreach(var r in parts)r.enabled=true;Lights(true);
        view.localRotation=Quaternion.identity;
        var before=Diff(bare,unlit);var after=Diff(bareLit,withLit);float around=Around(bare,unlit,bareLit,withLit);
        float meanBare=bare.Average(),meanLit=withLit.Average();
        Data($"seed {seed} dart trap clue (real DartTrap) 6 m ahead in a passage of shade {bestShade:F2}: {lit} clue light(s); clue peak change {before.peak:F3} without, {after.peak:F3} with; view mean {meanBare:F3} bare, {unlit.Average():F3} with the clue, {meanLit:F3} with clue and light");
        Ok(lit>=1 && after.peak>=.08f && after.peak>before.peak,$"seed {seed}: a trap clue in the deep stands out under its clue light (peak change {before.peak:F3} -> {after.peak:F3})");
        Ok(around<.006f,$"seed {seed}: the clue light does not lift the dark around it (mean of the view outside the clue up {around:F4}; whole view {meanLit-unlit.Average():F4})");
        Data($"seed {seed} dart trap clue: view mean luminance {unlit.Average():F3} without its clue light, {meanLit:F3} with; clue peak change {before.peak:F3} -> {after.peak:F3}");
        Object.Destroy(root.gameObject);cc.enabled=true;WorldMood.ForceHour=-1;
    }
    static IEnumerator<object> VolumeRun(int seed,int quality)
    {
        Time.captureFramerate=30;
        var w=KistaWorld.Live;var plan=w.plan;var rooms=RoomsOf(w);var vol=VolumetricShafts.Live;var tune=VolumetricTuning.Live;
        Ok(vol && vol.isActiveAndEnabled,$"seed {seed}: the volumetric light is installed and its shader is supported");
        if(!vol || !vol.isActiveAndEnabled)yield break;
        tune.quality=quality;WorldMood.ForceHour=13;
        string how=quality>=3?"ray-marched":"geometry";
        Ok(quality<3 || vol.Marching,$"seed {seed}: the high tier ray-marches the scattering at 1/{tune.resolution} resolution, {tune.marchSamples} samples a ray");
        foreach(var _ in Wait(.5f))yield return null;
        Data($"seed {seed}: {vol.Shafts} shafts built ({plan.rooms.Count} rooms)");
        // A ruined court at midday: shafts down through the open roof.
        int court=Enumerable.Range(0,Mathf.Min(rooms.Count,plan.rooms.Count)).Where(i=>rooms[i] && plan.rooms[i].depth<.3f && plan.rooms[i].theme!="Throne" && i>0).DefaultIfEmpty(-1).First();
        float courtGain=0;
        if(court>=0)
        {
            var t=rooms[court];var r=plan.rooms[court];
            Put(t.position-t.forward*(r.length*.42f)-t.right*(r.width*.3f)+Vector3.up*.15f,Quaternion.LookRotation(t.forward+t.right*.4f).eulerAngles.y);
            foreach(var _ in Wait(3.2f))yield return null;
            float off=Seen(false,$"seed{seed}-court{court}-shafts-off"),on=Seen(true,$"seed{seed}-court{court}-shafts-on");
            courtGain=on-off;
            Data($"seed {seed} court room {court} at 13:00: {vol.ShaftsLit} shafts lit, {vol.Glows} glows; mean brightness {off:F4} off, {on:F4} on");
            Ok(vol.ShaftsLit>0 && courtGain>.002f,$"seed {seed} ({how}): sun shafts stand in the roofless court at midday and show ({courtGain:+0.0000;-0.0000})");
            WorldMood.ForceHour=23.5f;foreach(var _ in Wait(.3f))yield return null;
            float offN=Seen(false),onN=Seen(true);
            Ok(onN-offN<courtGain,$"seed {seed} ({how}): at night the court's shafts are fainter (moonlight, {onN-offN:+0.0000;-0.0000} against {courtGain:+0.0000;-0.0000})");
            WorldMood.ForceHour=13;
        }
        else Data($"seed {seed}: no roofless court");
        // An enclosed passage between two roofed halls: clearer than the shafts.
        var deepWay=plan.ways.Where(x=>plan.rooms[x.a].depth>=.3f && plan.rooms[x.b].depth>=.3f).OrderByDescending(x=>x.steps.Length).FirstOrDefault();
        if(deepWay!=null)
        {
            var pts=deepWay.steps.Select(q=>w.transform.TransformPoint(q)).ToArray();
            var mid=pts[pts.Length/2];var dir=pts[pts.Length/2+1]-mid;dir.y=0;
            Put(mid+Vector3.up*.1f,Quaternion.LookRotation(dir).eulerAngles.y);
            foreach(var _ in Wait(3.2f))yield return null;
            float off=Seen(false,$"seed{seed}-passage-off"),on=Seen(true,$"seed{seed}-passage-on");
            Data($"seed {seed} enclosed passage {deepWay.id}: {vol.Glows} glows; brightness {off:F4} off, {on:F4} on");
            Ok(on-off<Mathf.Max(.002f,courtGain*.5f),$"seed {seed} ({how}): an enclosed passage stays clearer than a shaft ({on-off:+0.0000;-0.0000})");
        }
        // A fire seen across open floor glows; the same kind of fire behind a wall adds nothing.
        var fires=w.Flames.Select(f=>f.at).ToList();
        Vector3? clear=null,hidden=null;Vector3 clearFire=default,hiddenFire=default;
        foreach(var f in fires)
        {
            foreach(var (dx,dz) in new[]{(5f,0f),(-5f,0f),(0f,5f),(0f,-5f),(7f,3f),(-7f,-3f),(3f,7f),(-3f,-7f),(9f,0f),(0f,9f),(-9f,0f),(0f,-9f)})
            {
                var spot=f+new Vector3(dx,0,dz);
                if(!UnityEngine.AI.NavMesh.SamplePosition(spot,out var hit,1,UnityEngine.AI.NavMesh.AllAreas))continue;
                var eye=hit.position+Vector3.up*1.6f;
                bool blocked=Physics.Linecast(eye,f,out var wall,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && (wall.point-f).sqrMagnitude>.8f;
                // Behind a wall: nothing else lit in view either (no other fire within 12 m of that spot with a clear line).
                if(blocked && hidden==null && !fires.Any(o=>(o-eye).sqrMagnitude<14*14 && !Physics.Linecast(eye,o,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))){hidden=hit.position;hiddenFire=f;}
                if(!blocked && clear==null){clear=hit.position;clearFire=f;}
            }
            if(clear!=null && hidden!=null)break;
        }
        foreach(var (spot,fire,name) in new[]{(clear,clearFire,"in view"),(hidden,hiddenFire,"behind a wall")})
        {
            if(spot==null){Data($"seed {seed}: no spot with a fire {name}");continue;}
            var look=fire-spot.Value;look.y=0;
            Put(spot.Value+Vector3.up*.05f,Quaternion.LookRotation(look).eulerAngles.y);
            var view=p.GetComponent<StarterAssets.FirstPersonController>().CinemachineCameraTarget.transform;
            var d=fire-view.position;view.localRotation=Quaternion.Euler(Mathf.Atan2(-d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg,0,0);
            // Only this fire's glow, so nothing else in view can answer for it.
            vol.Solo=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l=>l.type==LightType.Point).OrderBy(l=>(l.transform.position-fire).sqrMagnitude).FirstOrDefault();
            foreach(var _ in Wait(2.5f))yield return null;
            Seen(false,$"seed{seed}-fire-{(name=="in view"?"seen":"walled")}-off");float offC=centre;
            Seen(true,$"seed{seed}-fire-{(name=="in view"?"seen":"walled")}-on");float onC=centre;int drawn=vol.Glows;
            vol.Solo=null;
            Data($"seed {seed} fire {name} {Vector3.Distance(spot.Value,fire):F1} m away: its glow drawn {drawn}; centre of view brightness {offC:F4} off, {onC:F4} on");
            if(name=="in view")Ok(drawn==1 && onC-offC>.002f,$"seed {seed} ({how}): a fire in view scatters a glow into the air ({onC-offC:+0.0000;-0.0000} at the centre of view)");
            else Ok((quality>=3?drawn==0:drawn==1) && Mathf.Abs(onC-offC)<.001f,$"seed {seed} ({how}): a fire behind a wall shows nothing through the stone ({onC-offC:+0.0000;-0.0000} at the centre of view, {(quality>=3?"left out of the march: no line of sight":"glow drawn behind it, hidden by depth")})");
        }
        // Light leakage at silhouettes (R25.12): the half-resolution scattering against the same view marched at full
        // resolution, upsampled plainly (bilinear) and with regard to depth. Looking at the fire in view, where lit air lies
        // behind nearer stone.
        if(quality>=3 && clear!=null)
        {
            var look=clearFire-clear.Value;look.y=0;
            Put(clear.Value+Vector3.up*.05f,Quaternion.LookRotation(look).eulerAngles.y);
            foreach(var _ in Wait(1.5f))yield return null;
            float[] View(){Seen(true);var px=shotTex.GetPixels32();var v=new float[px.Length];for(int i=0;i<px.Length;i++)v[i]=(px[i].r*.3f+px[i].g*.59f+px[i].b*.11f)/255;return v;}
            (float mean,float p999,float max) Against(float[] a,float[] b){var d=new float[a.Length];double s=0;for(int i=0;i<a.Length;i++){d[i]=Mathf.Abs(a[i]-b[i]);s+=d[i];}Array.Sort(d);return ((float)(s/d.Length),d[(int)(d.Length*.999f)],d[^1]);}
            int res0=tune.resolution;bool aware0=tune.depthAware;
            tune.resolution=1;var full=View();
            tune.resolution=2;tune.depthAware=false;var plain=View();
            tune.depthAware=true;var aware=View();
            tune.resolution=4;var quarter=View();
            tune.resolution=res0;tune.depthAware=aware0;
            var pl=Against(plain,full);var aw=Against(aware,full);var qu=Against(quarter,full);
            Data($"seed {seed} scattering at reduced resolution against full resolution (luminance difference, mean / 99.9th percentile / largest): half bilinear {pl.mean:F5} / {pl.p999:F4} / {pl.max:F4}; half depth-aware {aw.mean:F5} / {aw.p999:F4} / {aw.max:F4}; quarter depth-aware {qu.mean:F5} / {qu.p999:F4} / {qu.max:F4}");
            Ok(aw.p999<=pl.p999+.001f && aw.p999<.02f,$"seed {seed} (ray-marched): the half-resolution scattering upsampled by depth stays within 0.02 of the full-resolution march on 99.9% of the view ({aw.p999:F4}; bilinear {pl.p999:F4}): no halo of lit air on nearer stone");
        }
        // A spell's light that comes and goes takes part like any other.
        var spell=new GameObject("Test spell light").AddComponent<Light>();spell.type=LightType.Point;spell.color=new Color(.55f,.3f,1);spell.intensity=3;spell.range=8;
        spell.transform.position=Camera.main.transform.position+Camera.main.transform.forward*3;
        int before=vol.Glows;foreach(var _ in Wait(1.2f))yield return null;
        bool joined=false;foreach(var _ in Wait(.2f)){joined|=vol.Glows>before || vol.Glows>=tune.participatingLights;yield return null;}
        Object.Destroy(spell.gameObject);
        Ok(joined,$"seed {seed} ({how}): a transient spell light gets its glow ({before} -> {vol.Glows})");
        // Tiers.
        var tiers=new StringBuilder();bool tiersOk=true;
        foreach(int q in new[]{0,1,2,3})
        {
            tune.quality=q;
            if(court>=0){var t=rooms[court];var r=plan.rooms[court];Put(t.position-t.forward*(r.length*.42f)+Vector3.up*.15f,t.eulerAngles.y);}
            foreach(var _ in Wait(.4f))yield return null;
            int dust=Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Count(x=>x.name=="Dust" && x.transform.parent && x.transform.parent.name=="Shaft" && x.gameObject.activeInHierarchy);
            // Other systems' particle effects named Dust (FallingDebris's trap dust) are gameplay, not volumetric light: listed, not counted.
            int otherDust=Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Count(x=>x.name=="Dust" && x.gameObject.activeInHierarchy)-dust;
            tiers.Append($" tier {q}: {vol.Glows} {(vol.Marching?"marched lights":"glows")}, {vol.ShaftsLit} shafts, {dust} shaft dust (+{otherDust} trap dust, not volumetric);");
            if(q==0 && (vol.Glows>0 || vol.ShaftsLit>0))tiersOk=false;
            if(q==1 && vol.ShaftsLit>0)tiersOk=false;
            if(q<3 && dust>0)tiersOk=false;
            if(q==3 && !vol.Marching || q<3 && vol.Marching)tiersOk=false;
            if(court>=0 && q>=2 && vol.ShaftsLit==0)tiersOk=false;
        }
        Ok(tiersOk,$"seed {seed}: quality tiers fall back in order (off: no glow, shaft, march or shaft dust; glows only; plus geometry shafts; ray-marched plus shaft dust):{tiers}");
        tune.quality=-1;tune.enabled=true;WorldMood.ForceHour=-1;
        foreach(var _ in Wait(.3f))yield return null;
        // The throne hall's high window.
        if(plan.boss>=0 && plan.boss<rooms.Count && rooms[plan.boss])
        {
            var t=rooms[plan.boss];var r=plan.rooms[plan.boss];
            Put(t.position-t.forward*(r.length*.4f)+Vector3.up*.15f,t.eulerAngles.y);
            foreach(var _ in Wait(3.2f))yield return null;
            float off=Seen(false,$"seed{seed}-throne-window-off"),on=Seen(true,$"seed{seed}-throne-window-on");
            Data($"seed {seed} throne hall: {vol.ShaftsLit} shafts lit ({string.Join(", ",vol.Lit().Select(x=>$"kind {x.kind} {x.length:F1} m from {x.origin:F1}"))}), {vol.Glows} glows; brightness {off:F4} off, {on:F4} on");
            Ok(on>off,$"seed {seed}: the throne hall's high window throws a cold shaft ({on-off:+0.0000;-0.0000})");
        }
    }
    static RenderTexture shot;static Texture2D shotTex;static float centre;
    // The floor under a route point (the path's straight lines cut through stair treads and over drops).
    static Vector3 Floor(Vector3 at)
    {
        foreach(var h in Physics.RaycastAll(at+Vector3.up*1.2f,Vector3.down,3.5f,~0,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance))
            if(!h.collider.transform.IsChildOf(p.transform))return h.point;
        return at;
    }
    static bool InStone(Vector3 eye)
    {
        foreach(var c in Physics.OverlapSphere(eye,.25f,~0,QueryTriggerInteraction.Ignore))if(!c.transform.IsChildOf(p.transform))return true;
        return false;
    }
    static RenderTexture small;static Texture2D smallTex;
    // With place=true the view is rendered with every point and spot light off: what is left is the light of the place
    // itself (ambient, key light, fog, reflections, exposure and grading), the part this lighting system sets. Fires and
    // lamps a step away legitimately brighten a door frame and leave the view as it is walked past (drop-206/207, 268/269).
    static float SmallSeen(Camera cam,bool place=false)
    {
        Light[] off=place?Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l=>l.enabled && l.type!=LightType.Directional).ToArray():System.Array.Empty<Light>();
        foreach(var l in off)l.enabled=false;
        small??=new RenderTexture(160,90,24,RenderTextureFormat.ARGB32);smallTex??=new Texture2D(160,90,TextureFormat.RGB24,false);
        var old=cam.targetTexture;cam.targetTexture=small;cam.Render();cam.targetTexture=old;
        foreach(var l in off)l.enabled=true;
        var prev=RenderTexture.active;RenderTexture.active=small;smallTex.ReadPixels(new Rect(0,0,160,90),0,0);smallTex.Apply();RenderTexture.active=prev;
        var px=smallTex.GetPixels();var v=new float[px.Length];float s=0;
        for(int i=0;i<px.Length;i++){v[i]=px[i].r*.3f+px[i].g*.59f+px[i].b*.11f;s+=v[i];}
        rawSeen=s/px.Length;
        // The light of the place, not of one flame: the brightest tenth of the view (a brazier or candle filling a corner
        // as it is walked past) is left out. A change of the place's light moves the whole view and still counts.
        System.Array.Sort(v);float t=0;int keep=(int)(v.Length*.9f);for(int i=0;i<keep;i++)t+=v[i];
        return t/keep;
    }
    static float rawSeen;
    static void Shoot(string file,out float lum)
    {
        lum=-1;var cam=Camera.main;if(!cam)return;
        shot??=new RenderTexture(960,540,24,RenderTextureFormat.ARGB32);shotTex??=new Texture2D(960,540,TextureFormat.RGB24,false);
        var old=cam.targetTexture;cam.targetTexture=shot;cam.Render();cam.targetTexture=old;
        var prev=RenderTexture.active;RenderTexture.active=shot;shotTex.ReadPixels(new Rect(0,0,960,540),0,0);shotTex.Apply();RenderTexture.active=prev;
        Directory.CreateDirectory("Logs/LightCheck");
        if(file!=null)File.WriteAllBytes($"Logs/LightCheck/{file}.png",shotTex.EncodeToPNG());
        var px=shotTex.GetPixels32();double s=0,c=0;int cn=0;
        for(int i=0;i<px.Length;i++){var q=px[i];double v=q.r*.3+q.g*.59+q.b*.11;s+=v;int x=i%960,y=i/960;if(x>=336 && x<624 && y>=189 && y<351){c+=v;cn++;}}
        lum=(float)(s/px.Length/255);centre=(float)(c/Mathf.Max(1,cn)/255);
    }

    // ================================================================================================================
    // Frame cost along a fixed route: the seed's entrance-to-deepest path, a view every 2 m, rendered at 1280x720 with
    // a GPU read back each time so the time includes the GPU. Editor batch mode: indicative, not a player build.
    // ================================================================================================================
    static IEnumerator<object> DropsRun()
    {
        paced=false;
        foreach(var _ in FindWorld(null))yield return null;
        Time.captureFramerate=30;
        var w=KistaWorld.Live;
        var corners=Route(w,out int target,out float total);
        float from=float.Parse(Arg("-dropFrom","0")),to=Mathf.Min(total,float.Parse(Arg("-dropTo","9999")));
        var all=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l=>l.type!=LightType.Directional).ToArray();
        var was=all.ToDictionary(l=>l,l=>l.enabled && l.gameObject.activeInHierarchy);
        Put(Along(corners,from),0);var ccDrops=p.GetComponent<CharacterController>();ccDrops.enabled=false;
        foreach(var _ in Wait(3))yield return null;
        float prev=-1;
        for(float d=from;d<=to;d+=1/30f*1.6f)
        {
            var pos=Floor(Along(corners,d));var ahead=Along(corners,d+1)-Along(corners,d);ahead.y=0;
            float yaw=ahead.sqrMagnitude>1e-4f?Quaternion.LookRotation(ahead).eulerAngles.y:0;
            p.transform.SetPositionAndRotation(pos,Quaternion.Euler(0,yaw,0));
            yield return null;
            if(Mathf.Abs(d-Mathf.Round(d))>.03f || InStone(Camera.main.transform.position))continue;
            Shoot(Arg("-dropShots","")=="on"?$"drop-{Mathf.Round(d):000}":null,out float a);yield return null;Shoot(null,out float b);
            int switched=0;var names=new List<string>();
            foreach(var l in all){if(!l)continue;bool now=l.enabled && l.gameObject.activeInHierarchy;if(now!=was[l]){switched++;if(names.Count<4)names.Add($"{l.name}{(now?"+":"-")}{Vector3.Distance(l.transform.position,pos):F0}m");}was[l]=now;}
            var on=all.Where(l=>l && l.enabled && l.gameObject.activeInHierarchy).ToArray();
            foreach(var l in on)l.enabled=false;
            Shoot(null,out float dark);
            foreach(var l in on)l.enabled=true;
            string tag=prev>0 && a<prev*.6f && prev-a>.01f?" DROP":"";
            Data($"drop trace {Mathf.Round(d):F0} m yaw {yaw:F0}: view {a:F3} next frame {b:F3} lights off {dark:F3}; {on.Length} lights on, {switched} switched {string.Join(" ",names)}; place {WorldMood.Live.Place} shade {WorldMood.Live.Shade:F2}{tag}; {w.Explain(pos+Vector3.up*.9f)}; feet reading {(w.LightAt(p.transform.position,out var fs)?$"{fs.from}->{fs.to} room {fs.room} shade {fs.shade:F2}":"none")} at {p.transform.position:F1} (route {pos:F1}), local player {(DungeonParty.Local<PlayerAttack>()==p)}");
            prev=a;
        }
    }
    static IEnumerator<object> PerfRun()
    {
        paced=false;
        foreach(var _ in FindWorld(null))yield return null;
        Time.captureFramerate=30;
        var w=KistaWorld.Live;int seed=w.plan.seed;
        var corners=Route(w,out int target,out float total);
        Ok(corners!=null,$"perf seed {seed}: route to room {target}, {total:F0} m");
        if(corners==null)yield break;
        string which=SessionState.GetString(Key+".Shafts","both");
        var modes=which=="both"?new[]{false,true,false,true}:new[]{which=="on"};   // alternated, so a busy machine weighs on both
        var cam=Camera.main;var rt=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);var one=new Texture2D(4,4,TextureFormat.RGBA32,false);
        var draws=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render,"Draw Calls Count");
        var batches=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render,"Batches Count");
        var setpass=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render,"SetPass Calls Count");
        var gc=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory,"GC Allocated In Frame");
        foreach(bool on in modes)
        {
            VolumetricTuning.Live.enabled=on;
            yield return null;yield return null;
            var ms=new List<double>();var dc=new List<long>();var bc=new List<long>();var sp=new List<long>();var frame=new List<double>();var alloc=new List<long>();var vis=new List<int>();
            for(float d=0;d<=total;d+=2)
            {
                var pos=Floor(Along(corners,d));var ahead=Along(corners,d+1)-Along(corners,d);ahead.y=0;
                Put(pos,ahead.sqrMagnitude>1e-4f?Quaternion.LookRotation(ahead).eulerAngles.y:0);
                var t0=System.Diagnostics.Stopwatch.StartNew();
                yield return null;   // one game frame: scripts, lights, mood, shafts
                frame.Add(t0.Elapsed.TotalMilliseconds);
                var sw=System.Diagnostics.Stopwatch.StartNew();
                var old=cam.targetTexture;cam.targetTexture=rt;cam.Render();cam.targetTexture=old;
                var prev=RenderTexture.active;RenderTexture.active=rt;one.ReadPixels(new Rect(0,0,4,4),0,0);one.Apply();RenderTexture.active=prev;
                ms.Add(sw.Elapsed.TotalMilliseconds);
                dc.Add(UnityStats.drawCalls);bc.Add(UnityStats.triangles);sp.Add(UnityStats.setPassCalls);alloc.Add(gc.LastValue);
                // Draws the volumetric light adds (one per visible shell, glow or dust system; the counters read 0 in batch mode).
                int extra=0;if(VolumetricShafts.Live)foreach(var r in VolumetricShafts.Live.GetComponentsInChildren<Renderer>())if(r.enabled && r.isVisible)extra++;
                vis.Add(extra);
            }
            double P(List<double> x,double q){var s=x.OrderBy(v=>v).ToList();return s[Mathf.Clamp((int)Math.Round(q*(s.Count-1)),0,s.Count-1)];}
            Data($"PERF seed {seed} shafts {(on?"on":"off")} ({ms.Count} views, 1280x720, editor batch mode): render+readback median {P(ms,.5):F2} ms, p95 {P(ms,.95):F2} ms, max {ms.Max():F2} ms; game frame median {P(frame,.5):F2} ms p95 {P(frame,.95):F2} ms; draw calls mean {dc.Average():F0} max {dc.Max()}; triangles mean {bc.Average()/1000:F0}k max {bc.Max()/1000}k; set-pass mean {sp.Average():F0} max {sp.Max()}; GC per frame mean {alloc.Average()/1024:F1} KB; volumetric draws visible mean {vis.Average():F1} max {vis.Max()}");
        }
        draws.Dispose();batches.Dispose();setpass.Dispose();gc.Dispose();
        // The depth reading itself: what WorldMood and LightLife pay for it.
        var probe=Along(corners,total*.5f);var sw2=System.Diagnostics.Stopwatch.StartNew();
        for(int i=0;i<2000;i++)w.LightAt(probe+Vector3.right*(i%7),out _);
        Data($"PERF LightAt: {sw2.Elapsed.TotalMilliseconds*1000/2000:F1} microseconds a reading ({w.plan.rooms.Count} rooms, {w.plan.ways.Count} passages)");
        Object.Destroy(one);rt.Release();
        VolumetricTuning.Live.enabled=true;
    }
}
