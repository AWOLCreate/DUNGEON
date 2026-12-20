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
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"GUARD results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static IEnumerator Play()
    {
        while(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>())yield return null;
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
        var at=stand.position+who.transform.forward*4;
        for(int turn=0;turn<12;turn++)
        {
            var tryAt=stand.position+Quaternion.Euler(0,turn*30,0)*Vector3.forward*4;
            if(UnityEngine.AI.NavMesh.SamplePosition(tryAt,out var ground,1,UnityEngine.AI.NavMesh.AllAreas) && !UnityEngine.AI.NavMesh.Raycast(stand.position,ground.position,out _,UnityEngine.AI.NavMesh.AllAreas)){at=ground.position;break;}
        }
        var foe=UnityEngine.Object.Instantiate(hound.prefab,at,Quaternion.LookRotation(Vector3.ProjectOnPlane(who.transform.position-at,Vector3.up))).GetComponent<MonsterBrain>();
        int agreed=0,wrong=0,windups=0;MonsterStrike seen=null;float seenAt=-1;
        bool unarmed=!who.GetComponent<CombatController>().Weapon;
        for(float end=Time.time+70;Time.time<end && (GuardWarning.Warned<2 || windups<5);)
        {
            yield return null;
            if(!foe)break;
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
