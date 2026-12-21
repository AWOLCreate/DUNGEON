using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// The person's Sekiro brief (2026-12-21), milestone 1: Play Mode in the combat lab with the real controller and creatures.
//   -executeMethod ExecutionSekiroCheck.Run    prints "SEKIRO PASS/FAIL ..." and "SEKIRO results N checks, M failures"
// Covers: the left click (the real PlayerAttack path) finishing a broken creature, an unbroken one still taking an
// ordinary blow, executing straight out of a blow's recovery and out of a parry, clicks during the strike swallowed, the
// staged timeline (impact at ~0.5 s, ~1.3 s in all, every stage in order, the pose held in the stop), the view guided and
// dipped and given back, the free hand on the body's shoulder, the posture break as its own moment (and a plain stagger
// without it), the crimson glowing mark, the impact's breath, a killed body held on the blade, shoved and then collapsing,
// and the guard raised straight out of the return to stance. Pictures in Logs/Executions/Sekiro_*.png.
public static class ExecutionSekiroCheck
{
    public static void Run()=>PhaseIIITest.BeginSekiro();
}

public static partial class PhaseIIITest
{
    const string SkKey="Dungeon.ExecutionSekiro";
    static IEnumerator skJob;
    static int skFrame=-1,skCount,skErr;
    [InitializeOnLoadMethod] static void SkHook(){EditorApplication.update-=SkTick;EditorApplication.update+=SkTick;}
    internal static void BeginSekiro()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("batch mode only");
        Directory.CreateDirectory("Logs/Executions");
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetBool(SkKey,true);
        EditorApplication.EnterPlaymode();
    }
    static void SkTick()
    {
        if(!SessionState.GetBool(SkKey,false) || !EditorApplication.isPlaying || EditorApplication.isCompiling || skFrame==Time.frameCount)return;
        skFrame=Time.frameCount;
        if(Time.time<.55f)return;
        try
        {
            Time.captureFramerate=60;
            if(Time.time>400)throw new TimeoutException();
            skJob??=SekiroRun();
            if(skJob.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);skErr++;}
        SessionState.SetBool(SkKey,false);
        Debug.Log($"SEKIRO results {skCount+count} checks, {skErr+errors} failures");
        EditorApplication.Exit(skErr+errors>0?1:0);
    }
    static void Sk(bool ok,string what){skCount++;if(!ok)skErr++;Debug.Log("SEKIRO "+(ok?"PASS ":"FAIL ")+what);}

    static IEnumerator SekiroRun()
    {
        p=Object.FindAnyObjectByType<PlayerAttack>();c=p.GetComponent<CombatController>();
        hp=p.GetComponent<Health>();bag=p.GetComponent<Inventory>();
        ThiefArts.Roll=()=>.99f;
        foreach(var _ in Run(Arm(true)))yield return null;
        foreach(var n in Object.FindObjectsByType<HuntSpawner>(FindObjectsInactive.Exclude))n.enabled=false;
        hp.ConfigureState(5000,5000,false);
        var view=p.GetComponent<ThirdPersonAnimationTest>();
        view.SetThirdPerson(false);
        var click=typeof(PlayerAttack).GetMethod("Attack",BindingFlags.NonPublic|BindingFlags.Instance);
        var timed=typeof(CombatController).GetMethod("Timed",BindingFlags.NonPublic|BindingFlags.Instance);
        var motor=p.GetComponent<StarterAssets.FirstPersonController>();
        void Click(){click.Invoke(p,null);c.Release();}
        bool Running()=>c.Attack!=null && c.Attack.context==AttackContext.Execution;
        MonsterBrain made=null;
        // A creature at a gap ahead; broken through the ordinary path (brain on, staggered) unless told otherwise.
        IEnumerable Make(string tribe,float gap,int life,bool broken=true,float side=0)
        {
            var m=Spawn(tribe,arena+new Vector3(side,0,6),false);
            yield return null;yield return null;
            m.enabled=false;
            var at=arena+p.transform.rotation*new Vector3(side,0,gap+m.Size);
            m.transform.SetPositionAndRotation(at,Quaternion.LookRotation(Vector3.ProjectOnPlane(p.transform.position-at,Vector3.up)));
            Physics.SyncTransforms();
            m.Life.ConfigureState(life,life,false);
            m.enabled=true;
            if(broken)
            {
                m.posture.Add(m.posture.maximum-1,m.transform.position);
                m.Life.ReceiveHit(new CombatImpact(p.transform,m.transform.position+Vector3.up,"test","Blow",1,0,0));
                m.Life.ConfigureState(life,life,false);
            }
            made=m;
        }
        IEnumerable Fresh()
        {
            foreach(var _ in Run(Rest()))yield return null;
            if(hp.IsDead)hp.RestoreFullHealth();
            hp.ConfigureState(5000,5000,false);
            PlacePlayer(arena);
            yield return null;
        }
        Transform hand=p.transform.Find("CharacterGroundOffset/AnimatedCharacterVisual").GetComponent<Animator>().GetBoneTransform(HumanBodyBones.LeftHand);

        // --- 1. The posture break is its own moment; a plain stagger is not -------------------------------
        foreach(var _ in Fresh())yield return null;
        int moments0=ExecutionBody.BreakMoments,tones0=ExecutionBody.Tones;
        foreach(var _ in Make("Scavenger",.6f,4000,false))yield return null;
        var plain=made;
        plain.Life.ReceiveHit(new CombatImpact(p.transform,plain.transform.position+Vector3.up,"test","Blow",5,1.5f,0));
        foreach(var _ in Wait(.3f))yield return null;
        Sk(ExecutionBody.BreakMoments==moments0 && !plain.posture.Broken,$"a plain blow ({plain.State}) is not a posture break: no break moment");
        plain.posture.Add(plain.posture.maximum+1,plain.transform.position);
        yield return null;yield return null;
        bool momentAt=ExecutionBody.BreakMoments==moments0+1;
        float joltPitch=0,slumpPitch=0,sink=0;
        for(float t0=Time.time;Time.time-t0<.45f;)
        {
            float pi=ExecutionBody.PitchOf(plain);
            if(Time.time-t0<.15f)joltPitch=Mathf.Min(joltPitch,pi);
            slumpPitch=pi;sink=ExecutionBody.SinkOf(plain);
            yield return null;
        }
        Sk(momentAt && joltPitch<-4 && slumpPitch>6 && sink>.02f,$"the break is its own moment: crack and thud, jolt back ({joltPitch:F1} deg) collapsing into a slump ({slumpPitch:F1} deg forward, knees {sink*100:F0} cm down)");
        Sk(ExecutionBody.Tones==tones0+1,"a short tone confirms the opening a moment after the break");
        Sk(ExecutionMark.Marked(plain),"the opening carries the mark");
        var markColor=ExecutionMark.ColorOf(plain);var glow=ExecutionMark.GlowOf(plain);
        Sk(markColor.r>markColor.g*4 && markColor.r<.95f && glow.a>0,$"the mark is dark crimson ({markColor}) and glows ({glow.a:F2})");
        PhaseIIITest_SkullShot("Sekiro_Mark",plain);
        Object.Destroy(plain.gameObject);
        yield return null;

        // --- 2. The left click executes (the bug); an unbroken creature takes an ordinary blow ------------
        foreach(var _ in Fresh())yield return null;
        foreach(var _ in Make("Scavenger",.55f,4000,false))yield return null;
        var whole=made;
        yield return null;
        Click();yield return null;
        Sk(c.Attack!=null && c.Attack.context!=AttackContext.Execution && c.Victim==null,"left click on a creature that is not broken: an ordinary blow");
        foreach(var _ in Run(Rest()))yield return null;
        Object.Destroy(whole.gameObject);
        foreach(var _ in Fresh())yield return null;
        foreach(var _ in Make("Scavenger",.55f,4000))yield return null;
        var tough=made;
        // Aim a little off so the guide has something to do.
        motor.NudgeView(9,-6);
        yield return null;
        int clicks0=c.ClickExecutions;
        float yaw0=p.transform.eulerAngles.y,pitch0=motor.ViewPitch,guided0=c.ViewGuided;
        Click();
        float start=Time.time;
        Sk(Running() && c.Victim==(IExecutable)tough && c.ClickExecutions==clicks0+1,"left click on a broken creature starts the finishing strike (the reported bug)");
        // Follow the timeline.
        float impactAt=-1,dipMax=0,grabMax=0,handMiss=99,poseAtStop=-1;bool poseHeld=true;
        var stages=new System.Collections.Generic.List<ExecutionStage>();
        bool swallowed=true;float hushPeak=0;bool shotGrab=false,shotStop=false;
        while(Running())
        {
            yield return null;
            if(!Running())break;
            if(stages.Count==0 || stages[^1]!=c.Stage)stages.Add(c.Stage);
            if(impactAt<0 && c.ExecutionLanded)impactAt=Time.time-start;
            dipMax=Mathf.Max(dipMax,c.ViewDip);
            grabMax=Mathf.Max(grabMax,c.GrabShown);
            if(c.Stage==ExecutionStage.Anticipate && c.GrabShown>.95f)handMiss=Mathf.Min(handMiss,Vector3.Distance(hand.position,c.GrabTarget));
            if(c.Stage==ExecutionStage.Stop){if(poseAtStop<0)poseAtStop=c.PoseProgress;else poseHeld&=Mathf.Abs(c.PoseProgress-poseAtStop)<.002f;}
            hushPeak=Mathf.Max(hushPeak,AudioCuePlayer.Hush);
            if(c.Stage==ExecutionStage.Follow && Time.frameCount%2==0){int before=c.ClickExecutions;Click();swallowed&=Running() && !c.Buffered && c.ClickExecutions==before;}
            if(!shotGrab && c.Stage==ExecutionStage.Anticipate){shotGrab=true;Render(p.playerCamera,"Sekiro_Grab_View",Screen.width,Screen.height);ObserveShot("Sekiro_Grab_Side",tough.transform.position,p.transform.position);}
            if(!shotStop && c.Stage==ExecutionStage.Stop){shotStop=true;Render(p.playerCamera,"Sekiro_Impact_View",Screen.width,Screen.height);ObserveShot("Sekiro_Impact_Side",tough.transform.position,p.transform.position);}
        }
        float total=Time.time-start;
        float wantTotal=ExecutionSequence.Length(c.Pace),wantImpact=ExecutionSequence.ImpactTime(c.Pace);
        var order=new[]{ExecutionStage.Engage,ExecutionStage.Grab,ExecutionStage.Anticipate,ExecutionStage.Strike,ExecutionStage.Stop,ExecutionStage.Follow,ExecutionStage.Withdraw,ExecutionStage.Recover};
        Sk(order.All(stages.Contains) && stages.SequenceEqual(stages.OrderBy(s=>(int)s)),"stages in order: "+string.Join(" > ",stages));
        Sk(Mathf.Abs(impactAt-wantImpact)<.07f,$"the blow lands at {impactAt*1000:F0} ms (timeline {wantImpact*1000:F0} ms)");
        Sk(Mathf.Abs(total-wantTotal)<.12f && total>=1f && total<=1.6f,$"the whole execution takes {total:F2} s (timeline {wantTotal:F2} s at pace {c.Pace:F2})");
        Sk(poseAtStop>0 && poseHeld,$"the pose is held through the localized stop at {poseAtStop:F3}");
        Sk(c.ViewGuided-guided0>2 && dipMax>ExecutionRules.Live.viewDip*.9f && c.ViewDip==0,$"the view is guided toward the body ({c.ViewGuided-guided0:F1} deg), dips {dipMax:F1} deg at the strike and is given back");
        Sk(Mathf.Abs(Mathf.DeltaAngle(motor.ViewPitch,pitch0))<15,$"the horizon stays steady and the camera is not spun (pitch {pitch0:F1} -> {motor.ViewPitch:F1}, yaw {yaw0:F0} -> {p.transform.eulerAngles.y:F0})");
        Sk(grabMax>.99f && handMiss<.22f,$"the free hand takes hold of the body's shoulder (weight {grabMax:F2}, hand {handMiss*100:F0} cm from the hold)");
        Sk(swallowed,"clicks during the strike are swallowed: nothing buffered, nothing restarted");
        Sk(hushPeak>.3f && AudioCuePlayer.Hush==0,$"the surroundings sink for a breath at the impact ({hushPeak:F2}) and come straight back");
        Sk(!tough.Life.IsDead && c.LastEnd==ExecutionEnd.Completed && c.LastExecutionDamage>0,$"a survivor takes {c.LastExecutionDamage} once, at impact");
        Object.Destroy(tough.gameObject);
        yield return null;

        // --- 3. Out of a blow's recovery, and out of a parry, without breaking rhythm --------------------
        foreach(var _ in Fresh())yield return null;
        foreach(var _ in Make("Scavenger",.55f,4000,false))yield return null;
        var mid=made;
        c.Request(false);
        while(c.Attack!=null && c.Progress<c.Attack.active.y+.02f)yield return null;
        mid.enabled=false;mid.posture.Add(mid.posture.maximum+1,mid.transform.position);mid.enabled=true;
        yield return null;
        bool fromRecovery=c.Attack!=null && c.Attack.context!=AttackContext.Execution;
        Click();
        Sk(fromRecovery && Running() && c.Victim==(IExecutable)mid,"a click in a blow's recovery goes straight into the finishing strike");
        while(Running())yield return null;
        Object.Destroy(mid.gameObject);
        foreach(var _ in Fresh())yield return null;
        foreach(var _ in Make("Scavenger",.55f,4000))yield return null;
        var parried=made;
        timed.Invoke(c,new object[]{CombatPhase.Parry,.4f,c.Weapon?"SwordParry":"BoxParry"});
        bool inParry=c.Phase==CombatPhase.Parry;
        Click();
        Sk(inParry && Running(),"a click straight out of a parry finishes the body the parry broke");
        // --- 4. Readiness: the guard comes up straight out of the return to stance ------------------------
        while(Running() && c.Stage<ExecutionStage.Recover)yield return null;
        c.SetGuardInput(true);
        yield return null;yield return null;
        Sk(!Running() && c.ReadyAgain && c.Guarding,$"holding guard in the return to stance raises it at once ({c.Phase})");
        c.SetGuardInput(false);
        Object.Destroy(parried.gameObject);

        // --- 5. A body the blow kills: held on the blade, shoved away, then it falls ----------------------
        foreach(var _ in Fresh())yield return null;
        foreach(var _ in Make("Scavenger",.55f,30))yield return null;
        var doomed=made;
        int collapses0=ExecutionBody.Collapses;
        Click();
        bool held=false;Vector3 atImpact=default;bool killedAtImpact=false;
        while(Running())
        {
            yield return null;
            if(c.ExecutionLanded && atImpact==default){atImpact=doomed.transform.position;killedAtImpact=doomed.Life.IsDead;}
            if(c.Stage==ExecutionStage.Follow)held|=doomed.DeathHeld;
        }
        foreach(var _ in Wait(.6f))yield return null;
        float shoved=Vector3.Distance(Vector3.ProjectOnPlane(atImpact,Vector3.up),Vector3.ProjectOnPlane(doomed.transform.position,Vector3.up));
        ObserveShot("Sekiro_Collapse_Side",doomed.transform.position,p.transform.position);
        Sk(killedAtImpact && held && !doomed.DeathHeld,"health is resolved at the impact; the body stays on the blade through the follow-through, then falls");
        Sk(shoved>.25f,$"the body is shoved away ({shoved:F2} m) before it collapses");
        Sk(ExecutionBody.Collapses==collapses0+1,"the collapse is heard");
        Object.Destroy(doomed.gameObject);
        Debug.Log($"SEKIRO note presence layers {ExecutionPresence.Layers}, impacts {ExecutionPresence.Impacts}");
    }
    static void PhaseIIITest_SkullShot(string name,IExecutable t)=>SkullShot(name,t);
}
