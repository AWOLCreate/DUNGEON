using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Warnings for blows that cannot be blocked or parried (Phase VIII+ item 27).
//   -executeMethod GuardWarningCheck.Run    prints "GUARD results N checks, M failures"
[InitializeOnLoad]
public static class GuardWarningCheck
{
    const string Key="Dungeon.GuardWarningCheck";
    static IEnumerator job;
    static int checks,fails;
    static GuardWarningCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        // -guardSeed N builds that Kista layout (the intermittent no-engagement runs came from particular seeds).
        var args=Environment.GetCommandLineArgs();int given=Array.IndexOf(args,"-guardSeed");
        if(given>=0 && given+1<args.Length)SessionState.SetInt("Kista.Seed",int.Parse(args[given+1]));
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("GUARD FAIL "+what);}else Debug.Log("GUARD ok "+what);}
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetBool(Key,false);SessionState.EraseInt("Kista.Seed");
        EditorApplication.update-=Tick;
        Debug.Log($"GUARD results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static IEnumerator Play()
    {
        while(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>())yield return null;
        Debug.Log($"GUARD note: seed {KistaWorld.Live.plan.seed}");
        // Let the generated hall settle (spawners, lights, brains) on game time, not on a frame count.
        foreach(var _ in TrialWait.Seconds(.7f))yield return null;
        var who=DungeonParty.Local<PlayerAttack>();var life=who.GetComponent<Health>();
        foreach(var s in UnityEngine.Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))s.enabled=false;
        foreach(var m in MonsterBrain.Living.ToArray())if(m)UnityEngine.Object.Destroy(m.gameObject);
        NightProwlers.Enabled=false;
        StatusTuning.Live.enabled=false;
        var hound=Resources.Load<MonsterDefinition>("Hunt/Hound");var brute=Resources.Load<MonsterDefinition>("Hunt/Brute");
        var lunge=hound.attacks.First(a=>a.id=="Lunge");var swipe=hound.attacks.First(a=>a.id=="Swipe");var bite=hound.attacks.First(a=>a.id=="Bite");
        Ok(GuardWarning.Classify(lunge,true,true)==GuardWarning.Kind.Unblockable && GuardWarning.Classify(lunge,false,true)==GuardWarning.Kind.Unblockable,"a Hound's lunge cannot be blocked, armed or not");
        Ok(GuardWarning.Classify(swipe,true,true)==GuardWarning.Kind.None && GuardWarning.Classify(swipe,false,true)==GuardWarning.Kind.None,"its swipe can be guarded either way: no warning");
        Ok(GuardWarning.Classify(bite,true,true)==GuardWarning.Kind.None && GuardWarning.Classify(bite,false,true)==GuardWarning.Kind.Unparryable,"its bite can be parried with a weapon but not bare-handed");
        Ok(GuardWarning.Classify(swipe,true,false)==GuardWarning.Kind.Unparryable && GuardWarning.Classify(null,true,true)==GuardWarning.Kind.None,"a style that cannot parry is cautioned; no strike, no warning");
        Ok(brute.attacks.Any(a=>GuardWarning.Classify(a,true,true)==GuardWarning.Kind.Unblockable),"the Brute has a blow that cannot be blocked ("+string.Join(", ",brute.attacks.Where(a=>!a.blockable).Select(a=>a.id))+")");
        // A real bout: a Hound hunts a player who only stands there.
        Ok(GuardWarning.Warned==0 && GuardWarning.Cautioned==0 && GuardWarning.Current==GuardWarning.Kind.None,"nothing is warned of with no creature about");
        life.Invulnerable=true;
        // In a hall of the dungeon, on walkable floor.
        var hall=KistaWorld.Live.Rooms[Mathf.Min(1,KistaWorld.Live.Rooms.Length-1)];
        UnityEngine.AI.NavMesh.SamplePosition(hall.position,out var stand,6,UnityEngine.AI.NavMesh.AllAreas);
        var body=who.GetComponent<CharacterController>();
        if(body)body.enabled=false;who.transform.position=stand.position+Vector3.up*.1f;if(body)body.enabled=true;
        yield return null;
        // Where the Hound starts: 4 m off on open floor it can really cross. A clear NavMesh line alone was not enough
        // (seeds 1068993312, 1437423671: the Hound saw the player and pursued, but never moved off its spawn point; QA
        // 2026-12-19), so a spot also needs the same floor height, a complete path, and nothing solid in between at knee
        // and chest height. Every spot that qualifies is kept, so a Hound that still has not moved is placed at the next.
        var spots=new System.Collections.Generic.List<Vector3>();
        foreach(float dist in new[]{4f,3.5f,5f})for(int turn=0;turn<12;turn++)
        {
            var tryAt=stand.position+Quaternion.Euler(0,turn*30,0)*Vector3.forward*dist;
            if(!UnityEngine.AI.NavMesh.SamplePosition(tryAt,out var ground,1,UnityEngine.AI.NavMesh.AllAreas) || UnityEngine.AI.NavMesh.Raycast(stand.position,ground.position,out _,UnityEngine.AI.NavMesh.AllAreas))continue;
            if(Mathf.Abs(ground.position.y-stand.position.y)>.25f)continue;
            var route=new UnityEngine.AI.NavMeshPath();
            if(!UnityEngine.AI.NavMesh.CalculatePath(ground.position,stand.position,UnityEngine.AI.NavMesh.AllAreas,route) || route.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete)continue;
            bool blocked=false;
            foreach(float h in new[]{.35f,.9f,1.4f})
                foreach(var hit in Physics.RaycastAll(ground.position+Vector3.up*h,stand.position-ground.position,Vector3.Distance(ground.position,stand.position),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    if(!hit.transform.IsChildOf(who.transform))blocked=true;
            if(!blocked)spots.Add(ground.position);
        }
        if(spots.Count==0)spots.Add(stand.position+who.transform.forward*4);
        int spot=0;var at=spots[0];
        Debug.Log($"GUARD note: {spots.Count} open spawn spots around {stand.position}; first {at}");
        MonsterBrain Spawn(Vector3 p)=>UnityEngine.Object.Instantiate(hound.prefab,p,Quaternion.LookRotation(Vector3.ProjectOnPlane(who.transform.position-p,Vector3.up))).GetComponent<MonsterBrain>();
        var foe=Spawn(at);
        int agreed=0,wrong=0,windups=0;MonsterStrike seen=null;float seenAt=-1;
        bool unarmed=!who.GetComponent<CombatController>().Weapon;
        float placed=Time.time;
        for(float end=Time.time+70;Time.time<end && (GuardWarning.Warned<2 || windups<5);)
        {
            yield return null;
            if(!foe)break;
            // Engagement watchdog (setup only): no wind-up yet and the Hound has not left its spot after 6 s: next spot.
            if(windups==0 && Time.time-placed>6 && Vector3.Distance(foe.transform.position,at)<.5f && spot+1<spots.Count)
            {
                {
                    var p=foe.transform.position;float rad=foe.Size*.96f;var dir=Vector3.ProjectOnPlane(who.transform.position-p,Vector3.up).normalized;
                    var cast=Physics.CapsuleCastAll(p+Vector3.up*(rad+.07f),p+Vector3.up*(foe.data.height-rad),rad,dir,.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                    var down=Physics.RaycastAll(p+dir*.1f+Vector3.up*.27f,Vector3.down,.65f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                    UnityEngine.AI.NavMesh.SamplePosition(p,out var nav,2,UnityEngine.AI.NavMesh.AllAreas);
                    Debug.Log($"GUARD note: stranded spot {p}: navmesh {nav.position} ({nav.position.y-p.y:+0.00;-0.00} m); toward the player the body cast hits "+string.Join("; ",cast.Select(h=>$"{h.collider.name} ({h.collider.GetType().Name}, d {h.distance:0.000}, normal {h.normal}, top {h.collider.bounds.max.y-p.y:+0.00;-0.00} m, trigger {h.collider.isTrigger})"))+
                        "; ground under the next step: "+string.Join("; ",down.Select(h=>$"{h.collider.name} (d {h.distance:0.00}, normal y {h.normal.y:0.00})")));
                }
                Debug.Log($"GUARD note: Hound stuck at {at} (state {foe.State}, target {(foe.Target?foe.Target.name:"none")}); trying spot {spot+1} of {spots.Count}");
                UnityEngine.Object.Destroy(foe.gameObject);
                at=spots[++spot];foe=Spawn(at);placed=Time.time;
                continue;
            }
            if(foe.State==HuntState.Prepare && foe.Strike!=null && foe.AttackTime>.1f && foe.Target==life)
            {
                var want=GuardWarning.Classify(foe.Strike,!unarmed,true);
                if(GuardWarning.Current==want)agreed++;else wrong++;
                float began=Time.time-foe.AttackTime;
                if(foe.Strike!=seen || Mathf.Abs(began-seenAt)>.05f){windups++;seen=foe.Strike;seenAt=began;}
            }
        }
        if(windups<3)Debug.Log($"GUARD note: Hound {(foe?$"state {foe.State}, target {(foe.Target?foe.Target.name:"none")}, {Vector3.Distance(foe.transform.position,who.transform.position):F1} m away, at {foe.transform.position}":"gone")}; player at {who.transform.position}, spawned at {at}");
        Ok(windups>=3,$"the Hound wound up {windups} blows at the player");
        Ok(GuardWarning.Warned>=1,$"its lunges were warned of ({GuardWarning.Warned} unblockable, {GuardWarning.Cautioned} unparryable)");
        Ok(GuardWarning.Warned+GuardWarning.Cautioned<=windups,"each wind-up is announced once at most");
        Ok(agreed>0 && wrong<=windups*2,$"the warning on screen matches the blow being wound up ({agreed} frames agree, {wrong} differ)");
        if(foe)UnityEngine.Object.Destroy(foe.gameObject);
        for(float end=Time.time+1;Time.time<end;)yield return null;
        Ok(GuardWarning.Current==GuardWarning.Kind.None && GuardWarning.Text=="","the warning clears when the creature is gone");
    }
}
