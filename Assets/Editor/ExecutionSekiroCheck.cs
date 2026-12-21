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

        // --- 6. Milestone 2: the weapon's identity and how the body was broken ---------------------------
        foreach(var _ in Fresh())yield return null;
        foreach(var _ in Make("Scavenger",.55f,4000))yield return null;
        var subject=made;
        ExecutionVariant V(ExecutionFamily f)=>new(f,ExecutionShape.Humanoid,false,"test","FinishThrust",.5f,1,1,.44f,.1f,1,1,.66f);
        ExecutionForm F(ExecutionFamily f,BreakCause cause){subject.BrokeBy(cause);return ExecutionStyles.For(c,subject,V(f));}
        var weapons=new (ExecutionFamily f,System.Func<ExecutionForm,bool> ok,string what)[]
        {
            (ExecutionFamily.Blade,x=>x.grab && x.push==ExecutionPush.Shove,"a longsword grabs the shoulder, thrusts and pushes"),
            (ExecutionFamily.Greatblade,x=>!x.grab && x.push==ExecutionPush.Drop,"a greatsword brings down a heavy overhead"),
            (ExecutionFamily.Curved,x=>x.flourish==ExecutionFlourish.Draw,"a katana draws and slashes"),
            (ExecutionFamily.Dagger,x=>x.grab,"a dagger grabs and stabs"),
            (ExecutionFamily.Hammer,x=>x.flourish==ExecutionFlourish.ForceDown && x.push==ExecutionPush.Drop,"a warhammer forces the body down and crushes"),
            (ExecutionFamily.Greataxe,x=>x.name.Contains("diagonal"),"a battle axe swings a savage diagonal"),
            (ExecutionFamily.Spear,x=>x.push==ExecutionPush.Kick,"a spear impales and kicks the body off"),
            (ExecutionFamily.Shield,x=>x.flourish==ExecutionFlourish.ShieldBash && x.push==ExecutionPush.Bash,"a shield bashes, then the weapon finishes"),
            (ExecutionFamily.Unarmed,x=>x.grab && x.flourish==ExecutionFlourish.Knee,"bare hands grab, knee and punch"),
            (ExecutionFamily.Focus,x=>x.flourish==ExecutionFlourish.Discharge,"a staff discharges at point-blank range"),
        };
        foreach(var w in weapons){var x=F(w.f,BreakCause.Pressure);Sk(w.ok(x),$"weapon: {w.what} ({x})");}
        var causes=new (BreakCause cause,ExecutionFamily f,System.Func<ExecutionForm,bool> ok,string what)[]
        {
            (BreakCause.Parry,ExecutionFamily.Blade,x=>x.name.Contains("chest") && x.pose==BreakPose.Back,"a perfect parry: an exposed-chest thrust"),
            (BreakCause.Heavy,ExecutionFamily.Blade,x=>x.pose==BreakPose.Knees && x.lookDown>0,"a heavy overhead: on its knees, struck downward"),
            (BreakCause.Shield,ExecutionFamily.Blade,x=>x.pose==BreakPose.Ground && x.push==ExecutionPush.Pin,"a shield bash: on the ground, a ground execution"),
            (BreakCause.Clash,ExecutionFamily.Blade,x=>x.pace<1 && x.flourish==ExecutionFlourish.Counter,"a clash: an immediate counterstrike"),
            (BreakCause.Low,ExecutionFamily.Blade,x=>x.pose==BreakPose.Ground && x.name.Contains("Downward"),"a low sweep: a downward thrust"),
            (BreakCause.Rear,ExecutionFamily.Blade,x=>x.rear && x.pose==BreakPose.Forward,"from behind: a rear execution"),
            (BreakCause.Magic,ExecutionFamily.Focus,x=>x.flourish==ExecutionFlourish.Discharge && x.name.Contains("discharge"),"magic: a point-blank discharge"),
            (BreakCause.WeakPoint,ExecutionFamily.Blade,x=>x.weight>1,"a weak point: a targeted strike"),
        };
        foreach(var k in causes){var x=F(k.f,k.cause);Sk(k.ok(x),$"break: {k.what} ({x})");}
        Object.Destroy(subject.gameObject);
        // Live: a heavy blow that breaks the posture drops the body to its knees, and the execution follows on from it.
        foreach(var _ in Fresh())yield return null;
        foreach(var _ in Make("Scavenger",.55f,4000,false))yield return null;
        var kneeling=made;
        kneeling.posture.Add(kneeling.posture.maximum-1,kneeling.transform.position);
        bool swung=c.Request(true);
        float until=Time.time+3;
        while(!kneeling.posture.Broken && Time.time<until)yield return null;
        foreach(var _ in Wait(.45f))yield return null;
        var heavyCause=kneeling.Cause;var heavyPose=ExecutionBody.PoseOf(kneeling);float heavySink=ExecutionBody.SinkOf(kneeling);
        ObserveShot("Sekiro_Break_Knees",kneeling.Core,p.transform.position);
        Sk(swung && heavyCause==BreakCause.Heavy && heavyPose==BreakPose.Knees && heavySink>.2f,$"a heavy blow that breaks the posture drops the body to its knees ({heavyCause}, {heavyPose}, sunk {heavySink:F2} m)");
        while(c.Attack!=null && !Running())yield return null;
        Click();
        bool heavyGo=Running() && c.Form.cause==BreakCause.Heavy;
        float lean=0;
        while(Running()){lean=Mathf.Max(lean,c.ViewLean);yield return null;}
        Sk(heavyGo,$"the execution continues from it: {c.Form}");
        Object.Destroy(kneeling.gameObject);
        // Live: a body put on the ground (a shield bash) is executed there, pinned rather than shoved away.
        foreach(var _ in Fresh())yield return null;
        foreach(var _ in Make("Scavenger",.55f,4000))yield return null;
        var grounded=made;
        grounded.BrokeBy(BreakCause.Shield);
        foreach(var _ in Wait(.4f))yield return null;
        float groundPitch=ExecutionBody.PitchOf(grounded),groundHead=System.Array.Find(grounded.visual.GetComponentsInChildren<Transform>(),t=>t.name=="Head").position.y-grounded.transform.position.y;
        ObserveShot("Sekiro_Break_Ground",grounded.Core,p.transform.position);
        var restAt=grounded.transform.position;
        Click();
        bool pinGo=Running() && c.Form.push==ExecutionPush.Pin;
        float slid=0;
        while(Running()){if(c.Stage<=ExecutionStage.Withdraw)slid=Vector3.Distance(restAt,grounded.transform.position);yield return null;}
        Sk(ExecutionBody.PoseOf(grounded)==BreakPose.Ground && groundPitch<-60 && groundHead>0 && groundHead<.5f,$"knocked down: flat on its back on the floor, not through it (head {groundHead:F2} m up, pitched {groundPitch:F0} deg)");
        Sk(pinGo && slid<.15f,$"a ground execution pins the body instead of shoving it ({slid:F2} m through the withdrawal; afterwards it is free to move again)");
        Object.Destroy(grounded.gameObject);
        Debug.Log($"SEKIRO note flourishes {ExecutionPresence.Flourishes}");

        // --- 7. Milestone 3: what the body is -------------------------------------------------------------
        // One live execution per creature: its break pose, the form chosen at the click, the look, the push, the damage.
        BreakPose brokePose=BreakPose.Stand;float brokeRoll=0,brokeSink=0,maxLean=0,moved=0;int dealtNow=0,maxLife=0;bool went=false;ExecutionForm formNow=default;
        IEnumerable Live(string tribe,int life,float gap=.55f)
        {
            foreach(var _ in Fresh())yield return null;
            foreach(var _ in Make(tribe,gap,life))yield return null;
            var m=made;maxLife=m.Life.maxHealth;
            foreach(var _ in Wait(.4f))yield return null;
            brokePose=ExecutionBody.PoseOf(m);brokeRoll=ExecutionBody.RollOf(m);brokeSink=ExecutionBody.SinkOf(m);
            ObserveShot("Sekiro_Break_"+tribe,m.Core,p.transform.position);
            var from=m.transform.position;
            Click();
            went=Running();formNow=c.Form;maxLean=0;
            moved=0;
            while(Running()){maxLean=Mathf.Max(maxLean,c.ViewLean);if(c.Stage<=ExecutionStage.Withdraw)moved=Vector3.Distance(Vector3.ProjectOnPlane(from,Vector3.up),Vector3.ProjectOnPlane(m.transform.position,Vector3.up));yield return null;}
            dealtNow=c.LastExecutionDamage;
            foreach(var _ in Wait(.3f))yield return null;
            if(m)Object.Destroy(m.gameObject);
        }
        foreach(var _ in Live("Hound",4000))yield return null;
        Sk(went && brokePose==BreakPose.Side && brokeRoll>30,$"a hound collapses onto its side ({brokePose}, rolled {brokeRoll:F0} deg)");
        Sk(formNow.push==ExecutionPush.Pin && formNow.lookDown>=8 && moved<.15f,$"it is pinned and finished with a downward strike, the view drawn down ({formNow}; lean {maxLean:F1} deg, moved {moved:F2} m)");
        int bones0=ExecutionPresence.BonesScattered;
        foreach(var _ in Live("Skeleton",30))yield return null;
        Sk(went && formNow.creature==ExecutionFlourish.Scatter && ExecutionPresence.BonesScattered-bones0>=8,$"a skeleton is broken apart: its bones scatter ({ExecutionPresence.BonesScattered-bones0} pieces; {formNow})");
        int fl0=ExecutionPresence.Flourishes;
        foreach(var _ in Live("Knight",4000))yield return null;
        Sk(went && formNow.creature==ExecutionFlourish.Gap && formNow.weight>1 && ExecutionPresence.Flourishes>fl0,$"an armoured knight: its weapon forced aside and the gap in the armour taken ({formNow})");
        foreach(var _ in Live("Brute",4000,.6f))yield return null;
        Sk(went && brokePose==BreakPose.Kneel && formNow.weight>=1.25f,$"a giant drops to one knee and its weak point is struck ({brokePose}; {formNow}, {dealtNow} damage)");
        foreach(var _ in Live("Broodmother",9000,.6f))yield return null;
        Sk(went && formNow.boss && formNow.push==ExecutionPush.Crash,$"a boss crashes down under its own execution ({formNow})");
        Sk(dealtNow>=Mathf.CeilToInt(maxLife*ExecutionRules.Live.bossPhase)-1,$"and loses a whole phase of its health ({dealtNow} of {maxLife})");
        Debug.Log($"SEKIRO note presence layers {ExecutionPresence.Layers}, impacts {ExecutionPresence.Impacts}");
    }
    static void PhaseIIITest_SkullShot(string name,IExecutable t)=>SkullShot(name,t);
}
