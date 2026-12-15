using UnityEngine;
using System;
using UnityEditor;
using System.Collections;
using System.Linq;
using Object=UnityEngine.Object;
public static partial class PhaseIIITest
{
    public static void Strata()
    {
        PhaseVIBuild.Stress();
        Begin("strata","Assets/Scenes/DungeonScene.unity");
    }
    static IEnumerator StrataRun()
    {
        var dest=DestinationDefinition.Active;
        var live=KistaWorld.Live;
        Vector3 at=live.transform.position;
        var root=live.transform.parent;
        int paths=0,nests=0,loot=0,lofts=0;
        long elapsed=0,max=0;
        var layouts=new System.Collections.Generic.HashSet<string>();
        var graphs=new System.Collections.Generic.HashSet<string>();
        using var report=new System.IO.StreamWriter("Logs/KistaVIII.csv");
        report.AutoFlush=true;
        report.WriteLine("seed,day,rooms,branches,vertical,descent,depth,reachable,badRoutes,overlaps,boss,elapsedMs,graph,layout,band,chance,attempts,blue");
        Object.Destroy(live.gameObject);
        yield return null;
        for(int seed=1;seed<=100;seed++)
        {
            SessionState.SetInt("Kista.Seed",seed);
            var timer=System.Diagnostics.Stopwatch.StartNew();
            var world=KistaWorld.Create(root,at,dest);
            void Record()
            {
                var plan=world.plan;
                var graph=Hash128.Compute(string.Join(";",plan.ways.Select(w=>w.a+"-"+w.b))).ToString();
                var layout=Hash128.Compute(string.Join(";",plan.rooms.Select(r=>r.theme+r.center.ToString("F2")+r.yaw))).ToString();
                if(plan.day==1){layouts.Add(layout);graphs.Add(graph);}
                int vertical=plan.ways.Count(w=>w.steps[0].y!=w.steps[^1].y);
                int branches=plan.rooms.Count(r=>r.ports.Count(p=>!string.IsNullOrEmpty(p.link))>2);
                int reachable=world.Rooms.Count(r=>{
                    var path=new UnityEngine.AI.NavMeshPath();
                    return UnityEngine.AI.NavMesh.CalculatePath(at,r.position,UnityEngine.AI.NavMesh.AllAreas,path) &&
                           path.status==UnityEngine.AI.NavMeshPathStatus.PathComplete;
                });
                int overlaps=0;
                for(int i=0;i<plan.cells.Count;i++)for(int j=0;j<i;j++)
                    if(plan.cells[i].id!=plan.cells[j].id && plan.cells[i].Overlaps(plan.cells[j]))overlaps++;
                int band=plan.opportunitySite<0?-1:plan.rooms[plan.opportunitySite].band;
                float chance=dest.biome.generation.Chance(band);
                if((world.AzureSources>0)!=(plan.boss>=0) || (plan.boss>=0)!=!!world.King ||
                    plan.placementAttempts>0 && band<2)throw new InvalidOperationException("Invalid royal signal");
                report.WriteLine(FormattableString.Invariant($"{seed},{plan.day},{plan.rooms.Count},{branches},{vertical},{-plan.rooms.Min(r=>r.center.y)},{plan.rooms.Max(r=>r.depth):F3},{reachable},{world.Unreachable},{overlaps},{plan.boss},{timer.ElapsedMilliseconds},{graph},{layout},{band},{chance},{plan.placementAttempts},{world.AzureSources}"));
            }
            Record();
            bool connected=world.Unreachable==0;
            connected&=world.Grow();
            Record();
            connected&=world.Unreachable==0;
            connected&=world.Grow();
            Record();
            elapsed+=timer.ElapsedMilliseconds;max=System.Math.Max(max,timer.ElapsedMilliseconds);
            Physics.SyncTransforms();
            bool valid=connected && world.Unreachable==0;
            paths+=world.plan.rooms.Count-1;
            foreach(var nest in world.GetComponentsInChildren<HuntSpawner>())
            {
                nests++;
                var def=nest.monster;
                if(HuntSpawner.Space(nest.transform.position,def.radius,def.height,out var spot) &&
                    UnityEngine.AI.NavMesh.SamplePosition(spot,out _,1,UnityEngine.AI.NavMesh.AllAreas))continue;
                valid=false;Debug.LogWarning("VI nest "+seed+" "+nest.name);
            }
            foreach(var drop in world.GetComponentsInChildren<LootItem>())
            {
                loot++;
                if(Physics.Raycast(drop.transform.position,Vector3.down,1,~0,QueryTriggerInteraction.Ignore) &&
                    UnityEngine.AI.NavMesh.SamplePosition(drop.transform.position,out _,1,UnityEngine.AI.NavMesh.AllAreas))continue;
                valid=false;Debug.LogWarning("VI loot "+seed+" "+drop.name);
            }
            foreach(var r in world.plan.rooms.Where(r=>r.theme=="Gallery"))
            {
                lofts++;
                var path=new UnityEngine.AI.NavMeshPath();
                var cache=at+r.center+new Vector3(4.25f,-3.6f,-1.45f);
                if(!UnityEngine.AI.NavMesh.CalculatePath(at+r.center,cache,UnityEngine.AI.NavMesh.AllAreas,path) ||
                    path.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete ||
                    !UnityEngine.AI.NavMesh.CalculatePath(cache,at+r.center,UnityEngine.AI.NavMesh.AllAreas,path) ||
                    path.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete)
                {valid=false;Debug.LogWarning("VI vault "+seed+" "+r.id);}
                if(UnityEngine.AI.NavMesh.CalculatePath(at+r.center,at+r.center+Vector3.up*4.2f,UnityEngine.AI.NavMesh.AllAreas,path)
                   && path.status==UnityEngine.AI.NavMeshPathStatus.PathComplete)continue;
                valid=false;Debug.LogWarning("VI loft "+seed+" "+r.id);
            }
            Check(valid,"strata "+seed);
            if(seed==2 || seed==37 || seed==84)
            {
                var stairs=world.plan.ways.First(w=>w.style=="Stairs" && w.steps[^1].y<w.steps[0].y);
                Shot("Stairs"+seed,world.transform,stairs.steps[0]+Vector3.up*1.6f,stairs.steps[^1]+Vector3.up);
            }
            Object.Destroy(world.gameObject);
            yield return null;
        }
        Check(layouts.Count==100 && graphs.Count>1,$"layouts {layouts.Count} graphs {graphs.Count}");
        Debug.Log($"VI 100 builds: paths {paths} lofts {lofts} nests {nests} loot {loot} mean {elapsed/100}ms max {max}ms");
    }
    public static void Tour()
    {
        System.IO.Directory.CreateDirectory("Logs/Combat/Hunt/KThrone");
        SessionState.SetInt("Kista.Seed",212);
        SessionState.SetInt("Kista.Force",2);
        Begin("kista","Assets/Scenes/CampScene.unity");
    }
    static void MoveK(Vector3 point)
    {
        var motor=p.GetComponent<CharacterController>();
        motor.enabled=false;p.transform.position=point+Vector3.up*.18f;motor.enabled=true;
    }
    static void Shot(string name,Transform place,Vector3 at,Vector3 look)
    {
        var cam=new GameObject("Observer").AddComponent<Camera>();
        cam.enabled=false;cam.fieldOfView=60;
        cam.transform.SetPositionAndRotation(place.TransformPoint(at),Quaternion.LookRotation(place.TransformDirection(look-at)));
        CombatLabCheck.Capture(cam,"Hunt/K"+name,place.position,999,1);
        Object.Destroy(cam.gameObject);
    }
    static IEnumerator KistaRun()
    {
        var table=ExpeditionTable.Current;
        Check(table,"table");
        Shot("Camp",table.transform,new(1,2.05f,-2),Vector3.up*.82f);
        table.Open();yield return null;
        Check(ExpeditionTable.Reading,"open map");
        table.Confirm();
        for(int i=0;i<200 && !KistaWorld.Live;i++)yield return null;
        var w=KistaWorld.Live;
        p=Object.FindAnyObjectByType<PlayerAttack>();
        var door=GameObject.Find("OuterDungeonDoor").transform;
        MoveK(door.position-Vector3.forward*11);
        for(int i=0;i<11;i++)yield return null;
        Shot("Gate",door,new(2.5f,2,-12),new(0,3,0));
        var root=w.Rooms[0];
        door.GetComponentInChildren<DungeonDoorInteractable>().Use(p.gameObject);
        Check(Vector3.Distance(p.transform.position,root.position)<11,"gate to court");
        Check(w.Unreachable==0 && w.plan.boss<0,"day 1 nav and no boss");
        var item=w.GetComponentsInChildren<LootItem>().First();
        var pickup=item.name;Object.Destroy(item.gameObject);
        for(int i=0;i<3;i++)
        {
            int index=new[]{0,1,w.plan.last}[i];
            var room=w.Rooms[index];
            MoveK(room.position+Vector3.right*3);
            for(int j=0;j<10;j++)yield return null;
            Shot("Room"+i,room,new(-2,2.4f,-7),new(1,2.9f,4));
            if(i==1)
            {
                Shot("Spiral",room,new(3,5,4),new(6,-2,0));
                var lower=room.TransformPoint(4,-2,-1);
                var upper=room.TransformPoint(0,5,0);
                var a=AudioCuePlayer.Play("Stone",lower,Bus.Footfalls);
                var b=AudioCuePlayer.Play("Cut",upper,Bus.Attacks);
                var ui=AudioCuePlayer.Play("Select",default,Bus.UI);
                Check(a && b && a!=b && ui && !ui.GetComponent<AudioReverbFilter>().enabled &&
                    w.Region(lower)==SpaceTone.Cave && w.Region(upper)==SpaceTone.Passage &&
                    a.GetComponent<AudioReverbFilter>().decayTime>b.GetComponent<AudioReverbFilter>().decayTime,
                    "parallel upper/lower profiles and dry UI");
                KistaWorld.Dry=true;
                var direct=AudioCuePlayer.Play("Steel",upper,Bus.Attacks);
                Check(direct && !direct.GetComponent<AudioReverbFilter>().enabled,"dry A/B");
                KistaWorld.Dry=false;
            }
        }
        MoveK(GameObject.Find("CaravanFloor").transform.position);
        yield return null;
        int dayBefore=RunManager.Instance.currentDay;
        string priorPlan=JsonUtility.ToJson(w.plan);
        int priorRooms=w.Rooms.Length;
        SessionState.SetBool("Kista.TestReject",true);
        bool spent;
        try{spent=RunManager.Instance.StayOvernightAtCaravan();}
        finally{SessionState.SetBool("Kista.TestReject",false);}
        Check(!spent && RunManager.Instance.currentDay==dayBefore && w.Rooms.Length==priorRooms &&
            JsonUtility.ToJson(w.plan)==priorPlan && w.Rooms[0]==root && !w.King,"failed night rolled back");
        yield return null;
        RunManager.Instance.StayOvernightAtCaravan();
        yield return null;
        Check(w.plan.boss>=0 && w.Unreachable==0,"day 2 throne");
        var hall=w.Rooms[w.plan.boss];
        if(SessionState.GetString(Key,"")=="sovereign" || SessionState.GetString(Key,"")=="unbound"){var trial=SessionState.GetString(Key,"")=="unbound"?UnboundRun(w,hall):SovereignRun(w,hall);while(trial.MoveNext())yield return trial.Current;yield break;}
        // The hall seals whoever walks in, so the look before the fight is taken from its doorway.
        MoveK(w.King.Doorway(0,1.5f));
        for(int i=0;i<12;i++)yield return null;
        Shot("Hall",hall,new(3,4,-24),new(0,7,16));
        Check(!w.plan.awake && w.King.Phase=="Throne" && !w.King.Sealed,"safe observation from the doorway");
        MoveK(hall.TransformPoint(0,0,8));
        for(int i=0;i<9;i++)yield return null;
        Shot("Seat",hall,new(3,4,17),new(0,4,25));
        var king=w.King;
        var voice=AudioCuePlayer.Play("Toll",p.transform.position+Vector3.up,Bus.Environment);
        Check(w.Region(hall.position)==SpaceTone.Throne && voice && voice.GetComponent<AudioReverbFilter>().enabled,"throne acoustics");
        var playerCombat=p.GetComponent<CombatController>();
        if(AudioRenderer.Start())sound=new System.Collections.Generic.List<float>();
        king.Challenge();
        Check(w.plan.awake,"challenge");
        var life=p.GetComponent<Health>();
        int initial=life.CurrentHealth;
        int frameNo=0;
        for(int i=0;i<450;i++)
        {
            p.transform.rotation=Quaternion.LookRotation(hall.forward);
            if(king.Phase=="Judgment" && king.Age>king.Attack.startup+.11f && king.Age<king.Attack.startup+.22f)
                playerCombat.Guard(true);
            if(i%2==0)
            {
                var pt=hall.InverseTransformPoint(king.transform.position);
                Shot("Throne/"+(frameNo++).ToString("D4"),hall,new(5,3.9f,pt.z-7),pt+Vector3.up*2);
            }
            if(i==150 || i==285)Shot("March"+i,hall,new(6,3,6),hall.InverseTransformPoint(king.transform.position)+Vector3.up*2);
            yield return null;
        }
        Debug.Log("VI king "+king.Phase+" "+hall.InverseTransformPoint(king.transform.position)+" hp "+life.CurrentHealth);
        Check(life.CurrentHealth<initial,"boss hit");
        Check(playerCombat.Deflections>0,"royal parry");
        if(sound!=null){AudioRenderer.Stop();SaveMix(sound,"ThroneMix");sound=null;}
        for(int j=0;j<48 && !king.posture.Broken;j++)
            king.Life.ReceiveHit(new CombatImpact(p.transform,king.transform.position,"Test","Box",1,0,0));
        Check(king.posture.Broken && !king.Active,"break");
        float locked=king.posture.Until;
        king.Life.ReceiveHit(new CombatImpact(p.transform,king.transform.position,"Test","Box",1,0,0));
        Check(king.posture.Until==locked,"attacks cannot extend break");
        for(int j=0;j<35;j++)yield return null;
        Shot("Break",hall,new(4,2,6),hall.InverseTransformPoint(king.transform.position)+Vector3.up*2);
        int beforeRecovery=life.CurrentHealth;
        while(king.posture.Broken)yield return null;
        yield return null;
        Check(king.posture.Value==0 && life.CurrentHealth==beforeRecovery,"safe posture recovery");
        king.Life.TakeDamage(2000);
        for(int j=0;j<71;j++)yield return null;
        Check(w.plan.defeated && Items().Count(x=>x.definition && x.definition.id.StartsWith("kista."))==3,"unique rewards");
        MoveK(GameObject.Find("CaravanFloor").transform.position);
        yield return null;
        RunManager.Instance.StayOvernightAtCaravan();
        yield return null;
        Check(w.plan.day==3 && w.King==king && king.Life.IsDead && hall==w.Rooms[w.plan.boss] && root==w.Rooms[0] && w.Unreachable==0 &&
            !w.GetComponentsInChildren<LootItem>().Any(x=>x.name==pickup),"persistent 3 days");
        foreach(int force in new[]{0,1,3,4})
        {
            SessionState.SetInt("Kista.Force",force);SessionState.SetInt("Kista.Seed",60+force);
            DungeonGenerationDirector.RegenerateDungeon();
            yield return null;
            w=KistaWorld.Live;
            for(int day=1;day<=3;day++)
            {
                if(day>1)w.Grow();
                yield return null;
                Check(w.Unreachable==0 && (w.King!=null)==(day>=force && force>0 && force<4),"world "+force+" day "+day);
            }
        }
        SessionState.SetBool("Kista.Legacy",true);
        DungeonGenerationDirector.RegenerateDungeon();
        for(int i=0;i<14;i++)yield return null;
        var previous=GameObject.Find("InnerDungeonDoor").transform;
        Shot("Before",previous,new(0,1.7f,1),new(0,1.5f,8));
    }
}
