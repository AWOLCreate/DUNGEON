using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// Phase X section 192: procedural generation tested over many seeds, as the game really builds them.
// Part one, plans only: 100 Hollowdeep seeds and 40 Kista seeds over three days, for validity and real variety.
// Part two, in Play Mode: each seed is built as a world and grown night by night. The builder itself refuses a night
// with a room that cannot be walked to and from the entrance, or a stair a player cannot climb, and rolls it back;
// that is counted. On top, every ladder must start and end where a player can stand, every lift have its cage, every
// cart stand on the floor, every deposit sit on a floor inside its room, every den sit on the navigation mesh inside
// its room, and the boss stand in the sealed hall.
//   GenerationQA.Run [-seeds N]   prints "GEN results N checks, M failures"; per-seed lines "GEN seed ..."
[InitializeOnLoad]
public static class GenerationQA
{
    const string Key="GenerationQA.mode";
    static int checks,fails;
    static IEnumerator<bool> job;
    static GenerationQA(){EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("GEN FAIL "+what);}else Debug.Log("GEN ok "+what);}
    static int Arg(string name,int fallback){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length && int.TryParse(a[i+1],out int v)?v:fallback;}

    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        checks=fails=0;
        try{Plans();}catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetInt("GenerationQA.checks",checks);SessionState.SetInt("GenerationQA.fails",fails);
        SessionState.SetInt("GenerationQA.seeds",Arg("-seeds",100));
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetString(Key,"run");
        EditorApplication.EnterPlaymode();
    }

    // ---- Part one: plans --------------------------------------------------------------------------------------------
    static string Signature(KistaPlan p)=>string.Join(",",p.rooms.Select(r=>$"{r.module}:{Mathf.RoundToInt(r.center.x/8)}:{Mathf.RoundToInt(r.center.y/4)}:{Mathf.RoundToInt(r.center.z/8)}"));
    static HashSet<string> Shape(KistaPlan p)=>new(p.rooms.Select(r=>$"{r.module??r.theme}@{Mathf.RoundToInt(r.center.x/10)},{Mathf.RoundToInt(r.center.y/5)},{Mathf.RoundToInt(r.center.z/10)}"));
    static void Plans()
    {
        var mines=AssetDatabase.LoadAssetAtPath<DestinationDefinition>("Assets/Resources/World/Hollowdeep.asset");
        var kista=AssetDatabase.LoadAssetAtPath<DestinationDefinition>("Assets/Resources/Kista/Ruins.asset") ?? Resources.Load<DestinationDefinition>("Kista/Ruins");
        foreach(var (dest,count,from) in new[]{(mines,100,1000),(kista,40,2000)})
        {
            if(!dest){Ok(false,"destination missing");continue;}
            var plans=new List<KistaPlan>();var faults=new List<string>();
            for(int seed=from;seed<from+count;seed++)
            {
                var p=new KistaPlan(seed,dest.id);
                try{for(int d=1;d<=3;d++){p.Extend(dest.biome.generation,-1,dest.biome);if(!p.ValidLayout(out var f))faults.Add($"{seed}/{d}: {f}");}}
                catch(Exception e){faults.Add($"{seed}: {e.Message}");}
                plans.Add(p);
            }
            string name=dest.title;
            Ok(faults.Count==0,$"{name}: {count} seeds over three nights all lay out with an entrance, every room joined, no volumes intersecting and every grade climbable ({(faults.Count==0?"no faults":string.Join("; ",faults.Take(5)))})");
            // Variety, beyond different numbers: the arrangement of kinds of room in space.
            var sigs=plans.Select(Signature).ToList();
            int distinct=sigs.Distinct().Count();
            var shapes=plans.Select(Shape).ToList();
            float worst=0,sum=0;int pairs=0;
            for(int i=0;i<shapes.Count;i++)for(int j=0;j<i;j++)
            {
                float inter=shapes[i].Intersect(shapes[j]).Count(),uni=shapes[i].Union(shapes[j]).Count();
                float s=uni>0?inter/uni:1;worst=Mathf.Max(worst,s);sum+=s;pairs++;
            }
            var rooms=plans.Select(p=>p.rooms.Count).ToList();
            var drops=plans.Select(p=>p.rooms.Max(r=>r.center.y)-p.rooms.Min(r=>r.center.y)).ToList();
            var kinds=plans.Select(p=>p.rooms.Select(r=>r.module??r.theme).Distinct().Count()).ToList();
            var span=plans.Select(p=>{var xs=p.rooms.Select(r=>r.center.x);var zs=p.rooms.Select(r=>r.center.z);return Mathf.Max(xs.Max()-xs.Min(),zs.Max()-zs.Min());}).ToList();
            Ok(distinct==count && worst<.6f && sum/pairs<.2f,
                $"{name}: layouts really differ: {distinct} of {count} distinct, rooms placed alike {sum/pairs:P0} on average and at most {worst:P0} between any two; {rooms.Min()}-{rooms.Max()} rooms, {kinds.Min()}-{kinds.Max()} kinds of room, {drops.Min():0}-{drops.Max():0} m from top to bottom, {span.Min():0}-{span.Max():0} m across");
            if(dest==mines)
            {
                int deep=plans.Count(p=>p.rooms.Any(r=>r.region=="foundry" || r.region=="below"));
                int vertical=plans.Count(p=>p.ways.Any(w=>Mathf.Abs(w.steps[0].y-w.steps[^1].y)>2) && p.rooms.Any(r=>r.module=="Shaft" || r.module=="Span" || r.module=="Ledge" || r.module=="Walkway"));
                int boss=plans.Count(p=>p.boss>=0 && p.rooms[p.boss].azure);
                Ok(deep>=count/2 && vertical>=count*.9f,$"{name}: lower regions reached in {deep} of {count} three-night expeditions; {vertical} have climbing passages and vertical rooms");
                Ok(boss>0 && plans.Where(p=>p.boss>=0).All(p=>p.rooms[p.boss].azure && p.rooms[p.boss].module=="EternalFoundry"),$"{name}: the boss hall, when it appears ({boss} of {count}), is always the sealed Eternal Foundry");
            }
        }
    }

    // ---- Part two: built worlds -------------------------------------------------------------------------------------
    static void Tick()
    {
        if(SessionState.GetString(Key,"")=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
        bool more=false;
        try{job??=Worlds();more=job.MoveNext();}
        catch(Exception e){Debug.LogException(e);fails++;}
        if(more)return;
        SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");
        Debug.Log($"GEN results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static IEnumerator<bool> Worlds()
    {
        checks=SessionState.GetInt("GenerationQA.checks",0);fails=SessionState.GetInt("GenerationQA.fails",0);
        while(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>()){if(TrialWait.Overdue("GenerationQA.load",90f)){Ok(false,"no world or player");yield break;}yield return true;}
        var live=KistaWorld.Live;var root=live.transform.parent;var at=live.transform.position;
        Object.Destroy(live.gameObject);
        yield return true;
        var me=DungeonParty.Local<PlayerAttack>();var cc=me.GetComponent<CharacterController>();
        cc.enabled=false;me.transform.position=at+Vector3.down*400;
        float r=cc.radius,h=cc.height;
        bool Stand(Vector3 p)=>Physics.Raycast(p+Vector3.up*.5f,Vector3.down,out var hit,.9f,~0,QueryTriggerInteraction.Ignore) &&
            !Physics.CheckCapsule(hit.point+Vector3.up*(r+.08f),hit.point+Vector3.up*(h-r),r*.9f,~0,QueryTriggerInteraction.Ignore);
        string Why(Vector3 p){if(!Physics.Raycast(p+Vector3.up*.5f,Vector3.down,out var hit,.9f,~0,QueryTriggerInteraction.Ignore))return "no floor";var hits=Physics.OverlapCapsule(hit.point+Vector3.up*(r+.08f),hit.point+Vector3.up*(h-r),r*.9f,~0,QueryTriggerInteraction.Ignore);if(hits.Length==0)return "clear";float up=Physics.Raycast(hit.point+Vector3.up*.05f,Vector3.up,out var u,5,~0,QueryTriggerInteraction.Ignore)?u.distance:9;string side="";foreach(var ht in new[]{.15f,.35f,.6f,1f,1.5f}){float m=9;for(int k=0;k<16;k++){var dir=Quaternion.Euler(0,k*22.5f,0)*Vector3.forward;if(Physics.Raycast(hit.point+Vector3.up*ht,dir,out var sh,3,~0,QueryTriggerInteraction.Ignore))m=Mathf.Min(m,sh.distance);}side+=$"{ht}:{m:0.00} ";}return $"blocked by {string.Join("/",hits.Select(c=>c.name+"<"+(c.transform.parent?c.transform.parent.name:"")))} ceiling {up:0.00} walls {side} r {r} floor at {hit.point.y-p.y:0.00}";}
        bool OnFloor(Vector3 p,float reach)=>Physics.Raycast(p+Vector3.up*.3f,Vector3.down,reach+.3f,~0,QueryTriggerInteraction.Ignore);
        bool Inside(KistaWorld w,int room,Vector3 p)
        {
            var c=w.plan.cells.FirstOrDefault(x=>x.id==w.plan.rooms[room].id);
            var local=Quaternion.Inverse(Quaternion.Euler(0,c.yaw,0))*(w.transform.InverseTransformPoint(p)-c.center);
            // A sunken room (Oubliette, pit forms) keeps its den in a pit up to 2 m below the floor its volume is measured from.
            return Mathf.Abs(local.x)<=c.size.x*.5f+.5f && Mathf.Abs(local.z)<=c.size.z*.5f+.5f && local.y>-c.size.y*.5f-2.5f && local.y<c.size.y*.5f+1;
        }
        var mines=Resources.Load<DestinationDefinition>("World/Hollowdeep");var ruins=Resources.Load<DestinationDefinition>("Kista/Ruins");
        int seeds=SessionState.GetInt("GenerationQA.seeds",100);
        foreach(var (dest,count,from) in new[]{(mines,seeds,1000),(ruins,Mathf.Max(5,seeds/5),2000)})
        {
            int built=0,nights=0,rolled=0,ladders=0,badLadders=0,lifts=0,badLifts=0,carts=0,badCarts=0,deposits=0,badDeposits=0,dens=0,badDens=0,bosses=0,badBoss=0,minerals=0;
            var problems=new List<string>();
            var started=Time.realtimeSinceStartup;
            for(int seed=from;seed<from+count;seed++)
            {
                SessionState.SetInt("Kista.Seed",seed);
                KistaWorld w=null;
                try{w=KistaWorld.Create(root,at,dest);}catch(Exception e){problems.Add($"{seed}: entrance {e.Message}");}
                if(!w){yield return true;continue;}
                built++;nights++;
                for(int d=2;d<=3;d++){if(w.Grow())nights++;else rolled++;}
                Physics.SyncTransforms();
                foreach(var (room,l) in w.ladders){if(!l)continue;ladders++;if(!(Stand(l.BottomExit) && Stand(l.TopExit))){badLadders++;problems.Add($"{seed}: ladder in {w.plan.rooms[room].module} rise {l.height:0.0} bottom {Why(l.BottomExit)} top {Stand(l.TopExit)} at {l.TopExit}");}}
                foreach(var (room,l) in w.lifts){if(!l)continue;lifts++;if(!l.cage || l.rise<=0 || string.IsNullOrEmpty(l.key)){badLifts++;problems.Add($"{seed}: lift in {w.plan.rooms[room].module}");}}
                foreach(var (room,piece,kind) in w.fixtures){if(kind!="cart" || !piece)continue;carts++;if(!OnFloor(piece.transform.position,1.2f) || !Inside(w,room,piece.transform.position)){badCarts++;problems.Add($"{seed}: cart in {w.plan.rooms[room].module}");}}
                foreach(var (room,lode) in w.deposits)
                {
                    if(!lode)continue;deposits++;
                    var dep=lode.GetComponent<MineralDeposit>();if(dep && dep.mineral)minerals++;
                    if(!Inside(w,room,lode.transform.position) || !OnFloor(lode.transform.position,1.5f)){badDeposits++;problems.Add($"{seed}: deposit in {w.plan.rooms[room].module} at {lode.transform.position}");}
                }
                foreach(var den in w.GetComponentsInChildren<HuntSpawner>())
                {
                    dens++;
                    int room=Enumerable.Range(0,w.plan.rooms.Count).Where(i=>Inside(w,i,den.transform.position)).DefaultIfEmpty(-1).First();
                    if(room<=0 || !NavMesh.SamplePosition(den.transform.position,out _,2.5f,NavMesh.AllAreas) || !den.monster){badDens++;problems.Add($"{seed}: den {den.name} room {room} at {w.transform.InverseTransformPoint(den.transform.position)} mesh {NavMesh.SamplePosition(den.transform.position,out _,2.5f,NavMesh.AllAreas)} cells {string.Join(" ",w.plan.cells.Where(c=>(c.center-w.transform.InverseTransformPoint(den.transform.position)).magnitude<30).Select(c=>$"{c.id}:{w.plan.rooms.FirstOrDefault(q=>q.id==c.id)?.theme}/{w.plan.rooms.FirstOrDefault(q=>q.id==c.id)?.form} c{c.center} s{c.size} y{c.yaw}"))}");}
                }
                if(w.plan.boss>=0 && w.plan.boss<w.plan.rooms.Count && w.plan.day>=w.plan.rooms[w.plan.boss].day)
                {
                    bosses++;
                    Transform boss=dest==mines?(w.Colossus?w.Colossus.transform:null):(w.King?w.King.transform:null);
                    if(!boss || !Inside(w,w.plan.boss,boss.position)){badBoss++;problems.Add($"{seed}: boss {(boss?"outside its hall":"missing")}");}
                }
                Debug.Log($"GEN seed {dest.id} {seed}: {w.plan.rooms.Count} rooms over {w.plan.day} nights, {w.ladders.Count} ladders, {w.lifts.Count} lifts, {w.deposits.Count} deposits, boss {(w.plan.boss>=0?"yes":"no")}");
                Object.Destroy(w.gameObject);
                yield return true;yield return true;
            }
            string name=dest.title;
            Debug.Log($"GEN {name}: {count} seeds built in {Time.realtimeSinceStartup-started:0} s");
            Ok(built==count,$"{name}: every seed's entrance builds ({built} of {count})");
            Ok(rolled<=nights/20,$"{name}: {nights} nights built with every room walkable to and from the entrance and every stair climbable; {rolled} nights refused by the builder and rolled back");
            if(dest==mines)
            {
                Ok(ladders>0 && badLadders==0,$"{name}: ladders start and end where a player can stand ({ladders-badLadders} of {ladders})");
                Ok(lifts>0 && badLifts==0,$"{name}: lifts have their cage, rise and saved state ({lifts-badLifts} of {lifts})");
                Ok(carts>0 && badCarts==0,$"{name}: minecarts stand on the floor of their room ({carts-badCarts} of {carts})");
                Ok(deposits>0 && badDeposits==0 && minerals==deposits,$"{name}: deposits sit on a floor inside their room, each with a mineral ({deposits-badDeposits} of {deposits}, {minerals} with minerals)");
            }
            Ok(dens>0 && badDens==0,$"{name}: creature dens sit on the navigation mesh inside a room beyond the entrance, each with its creature ({dens-badDens} of {dens})");
            Ok(badBoss==0,$"{name}: the boss stands in its sealed hall whenever the hall is built ({bosses-badBoss} of {bosses})");
            if(problems.Count>0)Debug.Log("GEN problems "+name+": "+string.Join("; ",problems.Take(20)));
        }
        cc.enabled=true;
    }
}
