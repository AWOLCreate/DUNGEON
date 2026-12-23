using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// The Drowned Cathedral's trials.
//   CathedralCheck.Plan   edit mode: 60 expeditions laid out and dressed, every room its own type, the tide's hours.
//   CathedralCheck.Run    play mode: raises the cathedral, grows it two nights (KistaWorld refuses a night with an unreachable
//                         room), then the water, the sluice, a drowned chest and wading.
//   CathedralCheck.Plans  writes Art/Cathedral/rooms.json for preview.py.
public static class CathedralCheck
{
    static int count,errors;
    static void Ok(bool pass,string what){count++;if(!pass)errors++;Debug.Log((pass?"CATHEDRAL PASS ":"CATHEDRAL FAIL ")+what);}
    static void Finish(){Debug.Log($"CATHEDRAL results {count} checks, {errors} failures");if(Application.isBatchMode)EditorApplication.Exit(errors>0?1:0);}
    [MenuItem("Dungeon/Drowned Cathedral/Check plans")]
    public static void Plan()
    {
        count=errors=0;
        var place=PhaseXWorld.Cathedral();var biome=place.biome;
        var own=CathedralRooms.Themes.SelectMany(t=>t).Distinct().ToArray();
        var mines=AssetDatabase.LoadAssetAtPath<DestinationDefinition>("Assets/Resources/World/Hollowdeep.asset").biome.regions.SelectMany(r=>r.themes);
        Ok(own.All(m=>KistaRooms.Of(m)==null) && !own.Intersect(mines).Any(),$"none of the {own.Length} room types is Kista's or Hollowdeep's");
        bool sound=true,mine=true,entrance=true,boss=true,slabs=true,kept=true,wet=true,once=true;bool open=true,phrases=true;int least=int.MaxValue,most=0,altars=0,snares=0,gates=0,gated=0,high=0,twins=0,pairs=0,berths=0;var used=new System.Collections.Generic.HashSet<string>();
        var beasts=new System.Collections.Generic.Dictionary<Tribe,int>();var traps=new System.Collections.Generic.Dictionary<string,int>();bool alive=biome.generation.opportunity.Any(o=>o>0);
        for(int seed=0;seed<60;seed++)
        {
            var plan=new KistaPlan(seed,CathedralPlan.Id);
            try{for(int day=0;day<3;day++){plan.Extend(biome.generation,-1,biome);sound&=plan.ValidLayout(out _);}}catch(System.Exception){sound=false;continue;}
            least=Mathf.Min(least,plan.rooms.Count);most=Mathf.Max(most,plan.rooms.Count);
            entrance&=plan.rooms[0].module=="Tide Porch";boss&=plan.boss<0?!plan.rooms.Any(r=>r.module=="High Altar"):alive && plan.rooms[plan.boss].module=="High Altar" && plan.rooms.Count(r=>r.module=="High Altar")==1;if(plan.boss>=0)altars++;
            mine&=plan.rooms.All(r=>own.Contains(r.module) && r.theme!="Gallery" && string.IsNullOrEmpty(r.form));
            var shut=CathedralWays.Of(plan).ToArray();gates+=shut.Length;high+=shut.Count(g=>g.high);if(shut.Length>0)gated++;
            var left=plan.ways.Where((c,k)=>!shut.Any(g=>g.way==k)).ToArray();var walked=new HashSet<int>{0};for(bool more=true;more;){more=false;foreach(var c in left)if(walked.Contains(c.a)!=walked.Contains(c.b)){walked.Add(c.a);walked.Add(c.b);more=true;}}
            open&=walked.Count==plan.rooms.Count;
            foreach(var c in plan.ways){pairs++;if(plan.rooms[c.a].module==plan.rooms[c.b].module)twins++;}
            for(int i=0;i<plan.rooms.Count;i++)
            {
                if(CathedralWays.Berth(plan,i,out _,out _))berths++;
                if(plan.rooms[i].module==ChoirBells.Room){var p=ChoirBells.Of(plan,i);phrases&=p.Length==4 && p.Distinct().Count()>=3 && Enumerable.Range(1,3).All(k=>p[k]!=p[k-1]) && p.SequenceEqual(ChoirBells.Of(plan,i));}
                used.Add(plan.rooms[i].module);var s=CathedralPlan.Shape(plan,i);
                slabs&=Mathf.Abs(CathedralFloors.Slabs(s).Sum(q=>q.width*q.length)-plan.rooms[i].width*plan.rooms[i].length)<.1f;
                // Who keeps it, and what waits in it.
                if(i==0 || plan.rooms[i].azure)continue;
                var keep=CathedralDens.Of(plan,i,DenRules.BaseRank(plan,i,out _));kept&=keep.Count>0;
                foreach(var k in keep){beasts.TryGetValue(k.kind,out int n);beasts[k.kind]=n+k.count;wet&=k.kind!=Tribe.SluiceEel || k.at.y<-.6f;}
                if(CathedralSnares.Wanted(plan,i)>0 && CathedralSnares.Order(plan,i,traps).FirstOrDefault() is {kind:not null} site){traps.TryGetValue(site.kind,out int n);traps[site.kind]=n+1;snares++;}
            }
            var again=new KistaPlan(seed,CathedralPlan.Id){expedition=plan.expedition};for(int day=0;day<3;day++)again.Extend(biome.generation,-1,biome);once&=JsonUtility.ToJson(again)==JsonUtility.ToJson(plan);
        }
        Ok(sound,$"60 expeditions lay out and validate over three days ({least} to {most} rooms)");
        Ok(entrance,"every expedition starts at the Tide Porch");Ok(mine,"every room is one of the cathedral's own types");
        Ok(used.Count>=20,$"generation uses all twenty ordinary types ({used.Count})");Ok(open,$"with every tide gate shut every room can still be walked to ({gates/60f:0.0} gates to an expedition, {gated} of 60 have one, {high} open at the flood and {gates-high} at the ebb)");
        Ok(gated>=30 && high>0 && gates>high,"most expeditions have a gate, and there are both kinds");Ok(twins<=pairs*.06f,$"rooms of one kind seldom stand side by side ({twins} of {pairs} neighbours)");
        Ok(berths>=60,$"reliquaries float in {berths/60f:0.0} rooms to an expedition");Ok(phrases,"every belfry's phrase is four strokes on at least three bells, none twice running, and the same each time");Ok(slabs,"every floor is laid whole");Ok(once,"the same seed raises the same cathedral");
        Ok(boss && (alive?altars>=20:altars==0),alive?$"the boss waits in the High Altar and nowhere else ({altars} of 60 expeditions find it)":"no boss site before the cathedral has a boss");
        Ok(kept && wet && CathedralEcology.Kinds.Where(t=>t!=Tribe.Immured).All(beasts.ContainsKey),"every room has somebody in it, and eels only where there is water ("+string.Join(", ",beasts.Select(b=>$"{b.Key} {b.Value/60f:0.0}"))+" to an expedition)");
        Ok(CathedralSnares.Kinds.All(traps.ContainsKey),$"all five traps are laid ({snares/60f:0.0} to an expedition: {string.Join(", ",traps.Select(t=>$"{t.Key} {t.Value}"))})");
        bool dawn=true,bell=true,flood=true;
        for(int seed=0;seed<97;seed++)
        {
            bool rung=false,up=false;float was=0;
            for(float t=DayClock.Dawn;t<DayClock.Midnight;t+=.01f)
            {
                float v=TideTable.Level(t,seed);if(t<7)dawn&=v==0;if(TideTable.Warned(t,seed))rung=true;
                if(v>0 && was==0){bell&=rung;rung=false;}
                was=v;up|=v>=1;
            }
            flood&=up;
        }
        Ok(dawn,"the first hour of every day is the ebb");Ok(bell,"the bells ring before every flood");Ok(flood,"every day has a flood");
        Finish();
    }
    public static void Plans()
    {
        var b=new StringBuilder("[");string F(float v)=>v.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture);string L(params float[] v)=>"["+string.Join(",",v.Select(F))+"]";
        foreach(var m in CathedralRooms.Themes.SelectMany(t=>t).Distinct())
        {
            var s=m=="High Altar"?CathedralRooms.Make(m,40,60,1):CathedralRooms.Make(m,22,24,1);
            if(b.Length>1)b.Append(',');
            b.Append($"{{\"m\":\"{m}\",\"hx\":{F(s.hx)},\"hz\":{F(s.hz)},\"cut\":{F(s.cut)},\"slabs\":["+string.Join(",",CathedralFloors.Slabs(s).Select(q=>L(q.x,q.z,q.width,q.length,q.y)))+
                "],\"drops\":["+string.Join(",",CathedralFloors.Drops(s).Select(q=>L(q.x,q.z,q.yaw,q.run,q.low,q.high)))+
                "],\"blocks\":["+string.Join(",",s.blocks.Select(q=>$"[\"{q.key}\",{F(q.at.x)},{F(q.at.y)},{F(q.at.z)},{F(q.yaw)},{F(q.scale)},{F(q.width)}]"))+
                "],\"fires\":["+string.Join(",",s.fires.Select(q=>L(q.x,q.z)))+"],\"wheel\":"+(s.wheel is Vector3 w?L(w.x,w.z):"null")+",\"chest\":"+(s.chest is Vector3 c?L(c.x,c.y,c.z):"null")+"}");
        }
        File.WriteAllText("Art/Cathedral/rooms.json",b+"]");
    }
    const string Key="Cathedral.Trial";
    [MenuItem("Dungeon/Drowned Cathedral/Check in play")]
    public static void Run()
    {
        SessionState.SetBool(Key,true);SessionState.SetInt("Kista.Seed",11);
        CathedralBuild.Arm();
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        EditorApplication.EnterPlaymode();
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Start()
    {
        if(!SessionState.GetBool(Key,false))return;
        SessionState.EraseBool(Key);
        EditorApplication.update+=Begin;
    }
    // On the tide's own object, which outlives scenes: a component of the editor's cannot be added to one.
    static void Begin()
    {
        if(!CathedralTide.Live)return;
        EditorApplication.update-=Begin;CathedralTide.Live.StartCoroutine(Trial());
    }
    static IEnumerator Trial()
    {
        count=errors=0;
        for(float limit=Time.time+60;!KistaWorld.Live && Time.time<limit;)yield return null;
        var world=KistaWorld.Live;
        Ok(world && CathedralPlan.Here(world.plan),"the dungeon scene raises the cathedral (seed 11)");
        if(!world){Close();yield break;}
        CathedralTide.Force=0;
        // The fixtures and the tide furnish on their own updates.
        for(int night=1;night<3;night++){yield return new WaitForSeconds(1);Ok(world.Grow(),$"night {night} joins on, every room reachable both ways");}
        yield return new WaitForSeconds(1.5f);
        var tide=CathedralTide.Live;var plan=world.plan;
        int wet=Enumerable.Range(0,plan.rooms.Count).Count(i=>CathedralPlan.Shape(plan,i).cut>0);
        Ok(tide.Pools.Count==wet && wet>0,$"every sunken floor holds water ({tide.Pools.Count} of {wet})");
        Ok(tide.Pools.All(p=>p.sluice || !CathedralPlan.Shape(plan,p.room).wheel.HasValue) && tide.Pools.All(p=>p.sluice || p.cut<=.4f || p.room==plan.boss),"every one a man could wade in has its sluice (the boss's hall has wheels of its own)");
        Ok(!world.GetComponentsInChildren<Transform>().Any(t=>t.name.StartsWith("Undercroft")),"no Kista stair is built");
        var no=new List<string>();
        foreach(var p in tide.Pools.Where(p=>p.sluice))
        {
            var at=p.sluice.transform.position+p.sluice.transform.forward*.9f;if(NavMesh.SamplePosition(at,out _,.8f,NavMesh.AllAreas))continue;
            NavMesh.SamplePosition(at,out var near,6,NavMesh.AllAreas);no.Add($"{plan.rooms[p.room].id} {plan.rooms[p.room].theme} wheel at {p.floor.InverseTransformPoint(p.sluice.transform.position):0.0}, half {p.half:0.0}, nearest floor {(near.hit?p.floor.InverseTransformPoint(near.position).ToString("0.00"):"none")}");
        }
        Ok(no.Count==0,$"there is floor to stand on at every sluice ({string.Join("; ",no)})");
        var deep=tide.Pools.FirstOrDefault(p=>p.chest);
        Ok(deep!=null,"something lies drowned");
        if(deep!=null)
        {
            Ok(!CathedralTide.Holds(deep.chest.transform.position),"at the ebb its lid is free");
            CathedralTide.Force=1;yield return new WaitForSeconds(1.4f/tide.drain+1);
            Ok(deep.surface<-CathedralPlan.Clearance+.02f && deep.surface>-CathedralPlan.Clearance-.05f,$"the flood stops short of the dry floor ({deep.surface:0.00})");
            Ok(CathedralTide.Holds(deep.chest.transform.position),"at the flood the water holds the lid down");
            Ok(SurfaceSound.Under(deep.chest.transform.position)=="Water","steps there sound of water");
            var body=new GameObject("Wader");body.transform.position=deep.chest.transform.position+Vector3.up*.05f;
            var life=body.AddComponent<Health>();yield return new WaitForSeconds(1);
            var bearer=StatusBearer.Of(life,false);
            Ok(bearer && bearer.Has(StatusKind.Wet) && bearer.Wade<.75f,$"a wader is wet and slow ({(bearer?bearer.Wade:1):0.00})");
            body.transform.position=deep.sluice.transform.position;yield return new WaitForSeconds(1);
            Ok(bearer && bearer.Wade==1,"and at full pace again on the dry floor");
            deep.sluice.Restore(1);yield return new WaitForSeconds(1.4f/tide.drain+1);
            Ok(!CathedralTide.Holds(deep.chest.transform.position),"its sluice lets that basin down at the flood");
            Ok(tide.Pools.Where(p=>p!=deep).All(p=>p.surface>-CathedralPlan.Clearance-.05f),"and no other");
        }
        CathedralTide.Force=-1;Close();
    }
    static void Close()
    {
        Debug.Log($"CATHEDRAL results {count} checks, {errors} failures");SessionState.EraseInt("Kista.Seed");
        if(Application.isBatchMode)EditorApplication.Exit(errors>0?1:0);else EditorApplication.ExitPlaymode();
    }
}
