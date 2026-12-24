using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Sections 19-23 trial, Play Mode in the combat lab with the real controller, creatures and damage path.
//   -executeMethod ExecutionCheck.Run    prints "EXEC PASS/FAIL ..." and "EXEC results N checks, M failures"
// Covers: target ranking and sticky selection, two simultaneous claimants, damage before/during/after immunity, every
// immunity exit, repeated requests, a low four-legged target (Hound) and a large one (Brute), the boss phase rule, the
// opening expiring and the creature recovering, the crimson glow only on true unblockables (and cancelled with the
// attack), the skull marker (appear, emphasis in reach, occlusion, dissolve), and no combat words left in the HUD code.
public static class ExecutionCheck
{
    public static void Run()=>PhaseIIITest.BeginExecution();
    // Makes Assets/Resources/ExecutionRules.asset with the code defaults (family rows included) when it is missing.
    public static void MakeRules()
    {
        const string path="Assets/Resources/ExecutionRules.asset";
        if(!AssetDatabase.LoadAssetAtPath<ExecutionRules>(path))
        {
            var r=ScriptableObject.CreateInstance<ExecutionRules>();
            r.families=ExecutionVariants.Defaults();
            AssetDatabase.CreateAsset(r,path);AssetDatabase.SaveAssets();
        }
        var made=AssetDatabase.LoadAssetAtPath<ExecutionRules>(path);
        // Families added since the asset was made get their default rows; rows already tuned are left alone.
        if(made){int added=0;foreach(var d in ExecutionVariants.Defaults())if(!made.families.Exists(x=>x!=null && x.family==d.family)){made.families.Add(d);added++;}
            if(added>0){EditorUtility.SetDirty(made);AssetDatabase.SaveAssets();Debug.Log($"EXEC rules asset: {added} new family rows");}}
        Debug.Log($"EXEC rules asset {(made?"present":"missing")}, {(made?made.families.Count:0)} family rows");
        if(Application.isBatchMode)EditorApplication.Exit(made?0:1);
    }
}

public static partial class PhaseIIITest
{
    const string ExKey="Dungeon.ExecutionCheck";
    static IEnumerator exJob;
    static int exFrame=-1,exCount,exErr;
    [InitializeOnLoadMethod] static void ExHook(){EditorApplication.update-=ExTick;EditorApplication.update+=ExTick;}
    internal static void BeginExecution()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("batch mode only");
        Directory.CreateDirectory("Logs/Executions");
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetBool(ExKey,true);
        EditorApplication.EnterPlaymode();
    }
    static void ExTick()
    {
        if(!SessionState.GetBool(ExKey,false) || !EditorApplication.isPlaying || EditorApplication.isCompiling || exFrame==Time.frameCount)return;
        exFrame=Time.frameCount;
        if(Time.time<.55f)return;
        try
        {
            Time.captureFramerate=30;
            if(Time.time>400)throw new TimeoutException();
            exJob??=ExecRun();
            if(exJob.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);exErr++;}
        SessionState.SetBool(ExKey,false);
        Debug.Log($"EXEC results {exCount+count} checks, {exErr+errors} failures");
        EditorApplication.Exit(exErr+errors>0?1:0);
    }
    static void Ex(bool ok,string what){exCount++;if(!ok)exErr++;Debug.Log("EXEC "+(ok?"PASS ":"FAIL ")+what);}

    static IEnumerator ExecRun()
    {
        p=Object.FindAnyObjectByType<PlayerAttack>();c=p.GetComponent<CombatController>();
        hp=p.GetComponent<Health>();bag=p.GetComponent<Inventory>();
        ThiefArts.Roll=()=>.99f;
        foreach(var _ in Run(Arm(true)))yield return null;
        foreach(var n in Object.FindObjectsByType<HuntSpawner>(FindObjectsInactive.Exclude))n.enabled=false;
        hp.ConfigureState(5000,5000,false);
        var rules=CombatTuning.Live;
        var actor=new GameObject("Exec attacker").transform;
        var blow=new MonsterStrike{damage=9,id="test",defense=Defense.Either};
        void Hit(){actor.position=p.transform.position+p.transform.forward*2;hp.ReceiveHit(new CombatImpact(actor,p.transform.position+Vector3.up,blow.id,"trial",9,1.2f,3,blow,-p.transform.forward));}
        IEnumerable Wait(float s){float until=Time.time+s;while(Time.time<until)yield return null;}
        bool Running()=>c.Attack!=null && c.Attack.context==AttackContext.Execution;
        // A fresh broken creature in front of the player at a given gap: frozen (brain off, posture filled directly) or,
        // with real, broken through the ordinary path so it is in its staggered state with its brain running.
        MonsterBrain made=null;
        IEnumerable Make(string tribe,float gap,int life,float side=0,bool real=false)
        {
            var m=tribe.Contains("/")?SpawnPath(tribe,arena+new Vector3(side,0,6)):Spawn(tribe,arena+new Vector3(side,0,6),false);
            yield return null;yield return null;
            m.enabled=false;
            var at=arena+p.transform.rotation*new Vector3(side,0,gap+m.Size);
            m.transform.SetPositionAndRotation(at,Quaternion.LookRotation(Vector3.ProjectOnPlane(p.transform.position-at,Vector3.up)));
            Physics.SyncTransforms();
            m.Life.ConfigureState(life,life,false);
            if(real)
            {
                m.enabled=true;
                m.posture.Add(m.posture.maximum-1,m.transform.position);
                m.Life.ReceiveHit(new CombatImpact(p.transform,m.transform.position+Vector3.up,"test","Blow",1,0,0));
                m.Life.ConfigureState(life,life,false);
            }
            else m.posture.Add(m.posture.maximum+1,m.transform.position);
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

        var view=p.GetComponent<ThirdPersonAnimationTest>();
        var score=typeof(CombatController).GetMethod("Score",BindingFlags.NonPublic|BindingFlags.Instance);
        string Scores(params IExecutable[] ts)=>string.Join(" ",ts.Select(t=>{var a=new object[]{t,false};float s=(float)score.Invoke(c,a);return Name(t)+(t.Open?"":"(closed)")+"="+(s<1e9f?s.ToString("F2"):"none");}));
        // --- 1. Choosing the body: line of sight, aim, distance, angle; a sticky choice (first-person view) ---
        view.SetThirdPerson(false);
        foreach(var _ in Fresh())yield return null;
        foreach(var _ in Make("Scavenger",.55f,500,-.32f))yield return null;
        var left=made;
        foreach(var _ in Make("Scavenger",.55f,500,.32f))yield return null;
        var right=made;
        yield return null;yield return null;
        PlacePlayer(arena,-12);yield return null;
        var first=c.Finishable();
        Debug.Log("EXEC note scores at -12 deg: "+Scores(left,right));
        PlacePlayer(arena,4);yield return null;
        var kept=c.Finishable();
        PlacePlayer(arena,16);yield return null;
        var swapped=c.Finishable();
        Ex(first==left && kept==left && swapped==right,$"two openings side by side: aim picks the left one ({Name(first)}), a small turn keeps it ({Name(kept)}), a clear turn takes the right one ({Name(swapped)})");
        Debug.Log("EXEC note scores at 16 deg: "+Scores(left,right));
        var slab=GameObject.CreatePrimitive(PrimitiveType.Cube);
        var eye=p.playerCamera.transform.position;
        slab.transform.SetPositionAndRotation(Vector3.Lerp(eye,right.Core,.75f),Quaternion.LookRotation(Vector3.ProjectOnPlane(right.Core-eye,Vector3.up)));
        slab.transform.localScale=new Vector3(.3f,1.4f,.02f);   // an upright wall, tall enough to cover the broken body's slumped core and its eyes
        Physics.SyncTransforms();yield return null;
        var walled=c.Finishable();
        Ex(walled==left,$"with a wall in front of the aimed body the one in sight is chosen ({Name(walled)})");
        Object.DestroyImmediate(slab);Physics.SyncTransforms();
        Ex(rules.executeKey!=KeyCode.F && rules.executeKey!=KeyCode.E && rules.executeKey!=KeyCode.G,
            $"the finishing strike has its own key ({rules.executeKey}); taking (F), carving (E) and dropping (G) never start one");
        Object.Destroy(left.gameObject);Object.Destroy(right.gameObject);
        view.SetThirdPerson(true);
        yield return null;

        // --- 2. Two claimants in the same frame ----------------------------------------------------------
        foreach(var _ in Fresh())yield return null;
        foreach(var _ in Make("Scavenger",.55f,600))yield return null;
        var prize=made;
        yield return null;
        var other=new GameObject("Second player (claimant)");
        int refused0=ExecutionLedger.Refused;
        bool theirs=ExecutionLedger.Reserve(prize,other);
        bool mine=c.Execute();
        Ex(theirs && !mine && c.Finishable()==null && ExecutionLedger.Holder(prize)==other && c.Attack==null,"same frame, the other claimant reserved first: this player is refused and pays nothing");
        ExecutionLedger.Free(prize,other);
        mine=c.Execute();
        bool second=ExecutionLedger.Reserve(prize,other);
        Ex(mine && !second && ExecutionLedger.Holder(prize)==c && ExecutionLedger.Refused>refused0,"same frame the other way round: this player holds it, the second request is refused");
        float until0=prize.posture.Until;
        bool again=c.Execute();
        Ex(!again && Mathf.Approximately(prize.posture.Until,until0),"pressing again during the strike neither restarts it nor extends the hold or the immunity");
        while(Running())yield return null;
        Ex(ExecutionLedger.Holder(prize)==null && c.Victim==null,"the reservation is free once the strike is over");
        var ghost=new GameObject("Claimant that leaves");
        foreach(var _ in Make("Scavenger",.55f,600,2))yield return null;
        var loose=made;
        ExecutionLedger.Reserve(loose,ghost);
        Object.DestroyImmediate(ghost);
        Ex(ExecutionLedger.Holder(loose)==null,"a claimant that disappears (disconnect, scene change) holds nothing");
        Object.Destroy(other);Object.Destroy(prize.gameObject);Object.Destroy(loose.gameObject);
        yield return null;

        // --- 3. Damage before, during and after the immunity window ----------------------------------------
        foreach(var _ in Fresh())yield return null;
        // The break cue (R19.3): the real posture break plays "Fracture"; the key must resolve to real clips.
        string heard=null;AudioClip heardClip=null;
        System.Action<string,Bus,AudioSource> ear=(k,b,s)=>{if(k=="Fracture"){heard=k;heardClip=s?s.clip:null;}};
        AudioCuePlayer.Played+=ear;
        foreach(var _ in Make("Scavenger",.55f,4000,0,true))yield return null;
        var tough=made;
        yield return null;
        AudioCuePlayer.Played-=ear;
        {
            var fracture=Resources.LoadAll<AudioClip>("Resonance/Kista").Where(a=>a.name.StartsWith("Fracture")).Select(a=>a.name).ToArray();
            bool audioOn=AudioCuePlayer.Count>0 && AudioListener.volume>0 && !AudioListener.pause;
            Ex(tough.posture.Broken && AudioCuePlayer.Has("Fracture") && fracture.Length>0 && (heard!=null || !audioOn),
                $"the break has its cue: \"Fracture\" resolves to {string.Join(", ",fracture)}; played at the break: {(heard!=null?"yes, "+(heardClip?heardClip.name:"no clip (muted copy)"):"no")} (audio bank {AudioCuePlayer.Count} keys, listener volume {AudioListener.volume:F2})");
        }
        int v0=hp.CurrentHealth;Hit();yield return null;
        bool before=hp.CurrentHealth<v0;
        foreach(var _ in Fresh())yield return null;
        yield return null;
        bool begun=c.Execute();
        float from=c.ImmuneFrom;
        int v1=hp.CurrentHealth,r1=c.ImmuneRefused;
        yield return null;
        Hit();yield return null;
        bool during=begun && hp.CurrentHealth==v1 && c.ImmuneRefused==r1+1 && Running() && c.Phase!=CombatPhase.Hit && c.Phase!=CombatPhase.Stagger;
        // A status tick (bleeding, poison) is not a hit: it still counts, and it does not interrupt the strike.
        int v2=hp.CurrentHealth;hp.TakeDamage(2);yield return null;
        bool tick=hp.CurrentHealth==v2-2 && Running() && c.Victim==tough;
        bool protectedDuring=false;
        while(Running()){protectedDuring|=HitReaction.Protected!=null && HitReaction.Protected(HitReaction.Of(c));yield return null;}
        float window=c.ImmuneTo-from;
        Ex(protectedDuring && !(HitReaction.Protected!=null && HitReaction.Protected(HitReaction.Of(c))),"no hit reaction or stagger inside the protected frames (HitReaction.Protected), and none withheld after");
        int v3=hp.CurrentHealth;Hit();yield return null;
        bool after=hp.CurrentHealth<v3;
        Ex(before && during && after,$"hits land before ({before}), are refused during ({during}) and land again after ({after}) the finishing strike; immunity lasted {window:F2}s from commitment to completion");
        Ex(tick,"a status tick during the strike still counts and does not interrupt it (other effects untouched)");
        Ex(c.LastEnd==ExecutionEnd.Completed && c.ExecutionLanded && !tough.Life.IsDead && c.LastExecutionDamage>0 && tough.Life.CurrentHealth==4000-c.LastExecutionDamage,
            $"a healthy creature survives its finishing strike ({c.LastExecutionDamage} critical damage, once, at impact)");
        // The survivor regains composure and recovers its posture.
        float t0=Time.time;
        while(Time.time-t0<3 && (tough.posture.Broken || tough.State==HuntState.Stagger))yield return null;
        Ex(!tough.posture.Broken && tough.State!=HuntState.Stagger && Time.time-t0<=ExecutionRules.Live.composure+tough.posture.respite+.5f,$"it gathers itself {Time.time-t0:F2}s after the blow and fights on");
        Object.Destroy(tough.gameObject);
        yield return null;

        // --- 4. Every exit releases reservation, hold and immunity ------------------------------------------
        string[] exits={"Misaligned","TargetLost","Disabled","Replaced","Died","SceneFree"};
        foreach(var exit in exits)
        {
            foreach(var _ in Fresh())yield return null;
            foreach(var _ in Make("Scavenger",.55f,3000))yield return null;
            var t=made;
            yield return null;
            float opened=t.posture.Until;
            if(exit=="SceneFree")
            {
                // A scene change: everything the claimant held is let go (ExecutionLedger.FreeAll / sceneUnloaded).
                bool held=ExecutionLedger.Reserve(t,c);
                ExecutionLedger.FreeAll(c);
                Ex(held && ExecutionLedger.Holder(t)==null,"scene change: every reservation the player held is released");
                Object.Destroy(t.gameObject);
                continue;
            }
            bool go=c.Execute();
            yield return null;
            switch(exit)
            {
                case "Misaligned":t.transform.position+=p.transform.forward*5;Physics.SyncTransforms();break;
                case "TargetLost":t.gameObject.SetActive(false);break;
                case "Disabled":c.enabled=false;break;
                case "Replaced":p.enabled=false;break;
                case "Died":hp.TakeDamage(hp.CurrentHealth+10);break;
            }
            float wait=Time.time;
            while(c.Victim!=null && Time.time-wait<2)yield return null;
            bool free=c.Victim==null && !c.ExecutionImmune && ExecutionLedger.Holder(t)==null;
            bool expect=c.LastEnd.ToString()==exit;
            bool unheld=!t.gameObject.activeSelf || !t.posture.Broken || t.posture.Until<=Mathf.Max(opened,Time.time)+.02f;
            bool nothing=t.Life.CurrentHealth==3000;
            if(exit=="Disabled")c.enabled=true;
            if(exit=="Replaced")p.enabled=true;
            if(exit=="Died")hp.RestoreFullHealth();
            yield return null;yield return null;
            int hv=hp.CurrentHealth;Hit();yield return null;
            bool hurtable=hp.CurrentHealth<hv;
            Ex(go && free && expect && unheld && nothing && hurtable,$"exit {exit}: ended as {c.LastEnd}, reservation and immunity released ({free}), the hold given back ({unheld}), nothing dealt ({nothing}), hurtable again ({hurtable})");
            Object.Destroy(t.gameObject);
            yield return null;
        }
        // Tight space (R20.7), in the first-person view: a low wall in the step-in path refuses a strike that needs the step;
        // with walls close behind and beside, a body already in reach is still finished on the spot (no step at all).
        view.SetThirdPerson(false);
        foreach(var _ in Fresh())yield return null;
        foreach(var _ in Wait(.5f))yield return null;
        {
            float stepGap=c.ExecuteReach+.4f;
            foreach(var _ in Make("Scavenger",stepGap,3000))yield return null;
            var distant=made;
            yield return null;
            bool offeredFar=c.Finishable()==distant;
            var low=GameObject.CreatePrimitive(PrimitiveType.Cube);
            low.transform.SetPositionAndRotation(arena+p.transform.forward*(stepGap*.5f)+Vector3.up*.35f,p.transform.rotation);
            low.transform.localScale=new Vector3(1.6f,.7f,.1f);
            Physics.SyncTransforms();yield return null;
            bool refused=!c.Execute() && c.Attack==null && ExecutionLedger.Holder(distant)==null;
            Object.DestroyImmediate(low);Object.Destroy(distant.gameObject);Physics.SyncTransforms();
            yield return null;
            foreach(var _ in Make("Scavenger",.3f,3000))yield return null;
            var close=made;
            var walls=new System.Collections.Generic.List<GameObject>();
            foreach(var (off,size) in new[]{(new Vector3(0,1,-.55f),new Vector3(2,2,.1f)),(new Vector3(-.6f,1,0),new Vector3(.1f,2,1.4f)),(new Vector3(.6f,1,0),new Vector3(.1f,2,1.4f))})
            {
                var w=GameObject.CreatePrimitive(PrimitiveType.Cube);
                w.transform.SetPositionAndRotation(arena+p.transform.rotation*off,p.transform.rotation);w.transform.localScale=size;walls.Add(w);
            }
            Physics.SyncTransforms();yield return null;
            var at0=p.transform.position;
            bool closeGo=c.Execute();
            while(Running())yield return null;
            float closeMoved=Vector3.Distance(at0,p.transform.position);
            foreach(var w in walls)Object.DestroyImmediate(w);
            Physics.SyncTransforms();
            Ex(offeredFar && refused,$"tight space: a body {stepGap:F2} m off (reach {c.ExecuteReach:F2} m plus the step) is offered in the open, and refused with a low wall across the step: no lunge through it, nothing reserved");
            Ex(closeGo && c.ExecutionLanded && c.LastExecutionDamage>0 && c.Aligned<.02f,$"tight space: hemmed in by walls behind and beside, a body in reach is finished with no alignment step (stepped {c.Aligned:F2} m; the strike's own footwork moved {closeMoved:F2} m), {c.LastExecutionDamage} damage");
            Object.Destroy(close.gameObject);
        }
        // The highest solid surface under a point, ignoring the player and the given body (the step treads and the floor).
        float? Tread(Vector3 from,Transform ignore,float depth)
        {
            float? best=null;
            foreach(var hit in Physics.RaycastAll(from,Vector3.down,depth,~0,QueryTriggerInteraction.Ignore))
            {
                if(hit.collider.transform.IsChildOf(ignore) || hit.collider.transform.IsChildOf(p.transform))continue;
                if(best==null || hit.point.y>best)best=hit.point.y;
            }
            return best;
        }
        // How far the bottom of the player's capsule is above whatever holds it up (a tread, its edge, the floor).
        float Support(Transform ignore)
        {
            var cc=p.GetComponent<CharacterController>();float r=cc.radius*.95f;
            var from=p.transform.position+cc.center-Vector3.up*(cc.height*.5f-r)+Vector3.up*.5f;
            float best=9;
            foreach(var hit in Physics.SphereCastAll(from,r,Vector3.down,1.5f,~0,QueryTriggerInteraction.Ignore))
            {
                if(hit.collider.transform.IsChildOf(ignore) || hit.collider.transform.IsChildOf(p.transform) || hit.distance<=0)continue;
                best=Mathf.Min(best,hit.distance-.5f);
            }
            return Mathf.Max(0,best);
        }
        // Uneven stairs (R51B.18): steps of unequal rise between the player and the body, up and then down. The step in
        // climbs or descends on the ground (the controller's own step offset), the blow lands at the body's core, and the
        // player ends standing on a tread, never floating or sunk into a riser.
        foreach(bool upward in new[]{true,false})
        {
            foreach(var _ in Fresh())yield return null;
            foreach(var _ in Wait(.3f))yield return null;
            var parts=new System.Collections.Generic.List<GameObject>();
            // Uneven rises summing to 0.5 m: within the finisher's height rule (CombatTuning.executeStep 0.6 m).
            float[] rises=upward?new[]{.09f,.16f,.11f,.14f}:new[]{.11f,.07f,.12f,.06f};
            float top=rises.Sum();
            var fwd=p.transform.forward;var rot=p.transform.rotation;
            GameObject Block(Vector3 centre,Vector3 size){var b=GameObject.CreatePrimitive(PrimitiveType.Cube);b.transform.SetPositionAndRotation(centre,rot);b.transform.localScale=size;parts.Add(b);return b;}
            // Treads 0.28 m deep from 0.4 m ahead; going down, the player starts on a landing at the top.
            float h=upward?0:top;
            for(int i=0;i<rises.Length;i++)
            {
                h+=upward?rises[i]:-rises[i];
                float z=.4f+i*.28f;
                if(h>.001f)Block(arena+fwd*(z+.14f)+Vector3.up*(h*.5f),new Vector3(2,h,.28f));
            }
            if(!upward)Block(arena+fwd*(-.4f)+Vector3.up*(top*.5f),new Vector3(2,top,1.5f));
            Physics.SyncTransforms();
            if(!upward){var cc=p.GetComponent<CharacterController>();cc.enabled=false;p.transform.position=arena+Vector3.up*(top+.05f);cc.enabled=true;}
            foreach(var _ in Wait(.4f))yield return null;
            foreach(var _ in Make("Scavenger",c.ExecuteReach+.2f,3000))yield return null;
            var climb=made;
            // On the tread under it (or the floor at the bottom going down).
            var feet=climb.transform.position;
            float ground=Tread(feet+Vector3.up*2,climb.transform,4)??feet.y;
            climb.transform.position=new Vector3(feet.x,ground,feet.z);Physics.SyncTransforms();
            yield return null;
            float rise=climb.transform.position.y-p.transform.position.y;
            var start=p.transform.position;
            bool offeredStair=c.Finishable()==climb;
            float startGap=Vector3.ProjectOnPlane(climb.transform.position-p.transform.position,Vector3.up).magnitude;
            bool goStair=c.Execute();
            float worst=0;
            while(Running())
            {
                // Clearance between the player's feet and the tread under them, every frame.
                worst=Mathf.Max(worst,Support(climb.transform));
                yield return null;
            }
            bool landedStair=c.ExecutionLanded;
            foreach(var _ in Wait(.3f))yield return null;
            float floorGap=Support(climb.transform);
            bool standing=floorGap<.06f && p.GetComponent<CharacterController>().isGrounded;
            Ex(offeredStair && goStair && landedStair && c.LastExecutionDamage>0 && standing,
                $"uneven stairs {(upward?"up":"down")} (rises {string.Join("/",rises.Select(r=>r.ToString("F2")))} m): a body {rise:+0.00;-0.00} m {(upward?"above":"below")} is finished with {c.Variant.clip}, {c.LastExecutionDamage} damage; stepped {Vector3.Distance(start,p.transform.position):F2} m, largest gap under the capsule during the strike {worst:F2} m, ends grounded on a tread ({standing}, {floorGap:F2} m; offered {offeredStair}, begun {goStair}, landed {landedStair}, began {startGap:F2} m from the body, alignment step {c.Aligned:F2} m)");
            Object.Destroy(climb.gameObject);
            foreach(var b in parts)Object.DestroyImmediate(b);
            Physics.SyncTransforms();
        }
        view.SetThirdPerson(true);
        // And the completed exit, already seen in 3. A death of the target during the strike:
        foreach(var _ in Fresh())yield return null;
        foreach(var _ in Make("Scavenger",.55f,20))yield return null;
        var frail=made;
        yield return null;
        c.Execute();
        yield return null;
        while(Running())yield return null;
        Ex(frail.Life.IsDead && c.LastEnd==ExecutionEnd.Completed && c.LastExecutionDamage==20 && ExecutionLedger.Holder(frail)==null,
            $"a nearly dead creature dies of the damage ({c.LastExecutionDamage} dealt, dead {frail.Life.IsDead}, ended {c.LastEnd}; health reaches zero by the blow, not by rule)");
        Object.Destroy(frail.gameObject);

        // --- 5. Low four-legged and large targets --------------------------------------------------------
        // Hollow Fang hound (four-legged, low), Deepcrawler (low, not four-legged), Crystalback (nonhumanoid), Brute (large), Scavenger.
        const string deep="World/Hollowdeep/Creatures/";
        foreach(var (tribe,expect) in new[]{("Hound",ExecutionShape.Quadruped),(deep+"Deepcrawler",ExecutionShape.Low),(deep+"Crystalback",ExecutionShape.Nonhumanoid),("Brute",ExecutionShape.Large),("Scavenger",ExecutionShape.Humanoid),
            // The ecology kinds, by the body each wears: Crypt Skeleton and Grave Knight (Scavenger frame), Vault Spider and
            // Brood Mother (spider legs), Gloom Bat (on the wing, MonsterDefinition.aloft above the floor).
            ("Skeleton",ExecutionShape.Humanoid),("Knight",ExecutionShape.Humanoid),("Spider",ExecutionShape.Quadruped),("Broodmother",ExecutionShape.Quadruped),("Bat",ExecutionShape.Flier)})
        {
            foreach(var _ in Fresh())yield return null;
            foreach(var _ in Make(tribe,.5f,5000))yield return null;
            var body=made;
            yield return null;yield return null;
            var core=body.Core;
            bool offered=c.Finishable()==body;
            var startAt=p.transform.position;
            bool go=c.Execute();
            var variant=c.Variant;
            string clip=c.Attack?.clip;
            bool shot=false,posing=false,grounded=true,landedYet=false,scaled=true;float stopSeen=0;
            while(Running())
            {
                if(!shot && c.ExecutionLanded){shot=true;ObserveShot("Exec_"+System.IO.Path.GetFileName(tribe),body.transform.position,p.transform.position);stopSeen=c.LastStop;posing|=body.Posing;}
                if(c.Aligned>0 && !landedYet)grounded&=shell.isGrounded;
                landedYet=c.ExecutionLanded;
                scaled&=Mathf.Approximately(Time.timeScale,1);
                yield return null;
            }
            float moved=Vector3.Distance(startAt,p.transform.position);
            // A flier is struck where it hangs: its core is above its aloft height, and the pose reaches up to it.
            bool upThere=expect!=ExecutionShape.Flier || core.y-body.transform.position.y>=body.data.aloft && (clip=="FinishRise" || clip=="FinishSnatch");
            Ex(offered && go && variant.shape==expect && c.ExecutionLanded && c.LastExecutionDamage>0 && body.Life.CurrentHealth<5000 && moved<=variant.lunge+.05f && upThere && ExecutionVariants.Authored(clip),
                $"{System.IO.Path.GetFileName(tribe)} ({body.data.title}, body {body.data.Body}, height {body.data.height:F2} m{(body.data.aloft>0?$", flying {body.data.aloft:F2} m up":"")}, {variant.shape}; expected {expect}): {variant.name}, pose {clip}{(ExecutionVariants.Authored(clip)?"":" (not baked)")}, core at {core.y-body.transform.position.y:F2} m, stepped in {moved:F2} m on the ground ({grounded}), {c.LastExecutionDamage} damage");
            if(tribe=="Scavenger")Ex(stopSeen>0 && posing && scaled,$"hit-stop at impact is local: the player holds {stopSeen:F3} s, the creature's pose holds with it ({posing}), Time.timeScale stays 1 ({scaled})");
            Object.Destroy(body.gameObject);
            yield return null;
        }
        // Tunable in the Inspector (Decision rule 2), and a unique item can carry its own finishing strike (R21.2).
        {
            var live=ExecutionRules.Live;
            Ex(live.hideFlags!=HideFlags.DontSave && live.families.Count==ExecutionVariants.Families.Count(),$"the rules are an asset (Resources/ExecutionRules) with {live.families.Count} family rows and the telegraph and skull values");
            var relic=ScriptableObject.CreateInstance<ItemDefinition>();relic.id="trial_relic";relic.weapon=WeaponClass.Sword;
            var plain=ExecutionVariants.For(relic,false,false,ExecutionShape.Humanoid);
            live.items.Add(new ExecutionRules.ItemOverride{item="trial_relic",clip="FinishHammer",name="Relic verdict",weight=1.5f});
            var own=ExecutionVariants.For(relic,false,false,ExecutionShape.Humanoid);
            live.items.RemoveAt(live.items.Count-1);
            Object.DestroyImmediate(relic);
            Ex(own.clip=="FinishHammer" && own.name=="Relic verdict" && Mathf.Approximately(own.weight,plain.weight*1.5f) && plain.clip=="FinishThrust",$"a unique item override replaces the pose, name and weight ({plain.name}/{plain.clip} becomes {own.name}/{own.clip})");
        }
        // A flier by hand: bare hands, a shield arm and a gauntlet reach up and seize it; weapons rise into it.
        {
            var bare=ExecutionVariants.For(null,false,false,ExecutionShape.Flier);var shieldArm=ExecutionVariants.For(null,false,true,ExecutionShape.Flier);
            var blade=Variant(ExecutionFamily.Blade);var bladeUp=ExecutionVariants.For(Resources.Load<ItemDefinition>("Loadout/Wayfarer"),false,false,ExecutionShape.Flier);
            Ex(bare.clip=="FinishSnatch" && shieldArm.clip=="FinishSnatch" && ExecutionVariants.Authored("FinishSnatch") && bladeUp.clip=="FinishRise" && blade.clip!=bladeUp.clip,
                $"fliers: bare hands {bare.clip}, shield arm {shieldArm.clip} (baked {ExecutionVariants.Authored("FinishSnatch")}), a sword {bladeUp.clip} instead of its level {blade.clip}");
        }
        // Every family and grip has its own variant.
        var fams=ExecutionVariants.Families.ToList();
        int distinct=fams.Select(f=>Variant(f).clip).Distinct().Count();
        Ex(distinct==fams.Count,$"{fams.Count} weapon families and grips, {distinct} distinct finishing poses: "+string.Join(", ",fams.Select(f=>f+"="+Variant(f).clip+(ExecutionVariants.Authored(Variant(f).clip)?"":"(fallback)"))));
        {
            var katana=Resources.Load<ItemDefinition>("Armory/ArmoryIronKatana");
            var one=ExecutionVariants.For(katana,false,false,ExecutionShape.Humanoid);var two=ExecutionVariants.For(katana,true,false,ExecutionShape.Humanoid);
            var sword=Variant(ExecutionFamily.Blade);
            Ex(katana && one.family==ExecutionFamily.Curved && two.family==ExecutionFamily.Curved && one.clip=="FinishDraw" && ExecutionVariants.Authored("FinishDraw") && one.clip!=sword.clip && one.pace<sword.pace,
                $"the Iron Katana ({(katana?katana.id:"missing")}) finishes with its own {one.name} ({one.clip}, pace {one.pace:F2} against the arming sword's {sword.pace:F2}) in one hand and two");
        }
        // R21.15, R21.16: the shipped wand, grimoire and runic gauntlet each finish with their own pose, distinct from the
        // staff's discharge and the bare-handed combination, with the low-body and large-body adaptations.
        foreach(var (path,fam,clip) in new[]{("Loadout/Conduits/ConduitWand",ExecutionFamily.Wand,"FinishBurst"),
            ("Loadout/Conduits/ConduitGrimoire",ExecutionFamily.Tome,"FinishSeal"),("Loadout/Conduits/ConduitGauntlet",ExecutionFamily.Gauntlet,"FinishRune")})
        {
            var item=Resources.Load<ItemDefinition>(path);
            var v=ExecutionVariants.For(item,false,false,ExecutionShape.Humanoid);
            var low=ExecutionVariants.For(item,false,false,ExecutionShape.Low);
            var big=ExecutionVariants.For(item,false,false,ExecutionShape.Large);
            var odd=ExecutionVariants.For(item,false,false,ExecutionShape.Nonhumanoid);
            var staff=Variant(ExecutionFamily.Focus);var bare=Variant(ExecutionFamily.Unarmed);
            Ex(item && v.family==fam && v.clip==clip && ExecutionVariants.Authored(clip) && v.clip!=staff.clip && v.clip!=bare.clip && ExecutionVariants.Authored(low.clip) && low.clip!=clip,
                $"the {(item?item.displayName:"missing "+path)} ({(item?item.id:"")}, conduit {(item?item.conduit.ToString():"")}) finishes with its own {v.name} ({v.clip}, pace {v.pace:F2}); low body {low.clip}, large {big.clip}, nonhumanoid {odd.clip}");
        }
        Ex(ExecutionVariants.Clips.All(ExecutionVariants.Authored),"every finishing pose is in the baked strike library: "+string.Join(", ",ExecutionVariants.Clips.Where(x=>!ExecutionVariants.Authored(x))));

        // --- 6. The boss phase rule -----------------------------------------------------------------------
        {
            var holder=new GameObject("Phase rule probe");
            holder.SetActive(false);
            var life=holder.AddComponent<Health>();
            var king=holder.AddComponent<KistaSovereign>();
            typeof(KistaSovereign).GetProperty("Life").SetValue(king,life);
            life.ConfigureState(1000,800,false);
            int capOne=king.Cap(10000);
            typeof(KistaSovereign).GetProperty("Stage").SetValue(king,2);
            int capTwo=king.Cap(10000);
            Ex(capOne==800-Mathf.FloorToInt(1000*king.awakeningThreshold) && capTwo==10000,
                $"Sovereign: in his first stage a finishing blow can take him only to the awakening line ({capOne} of 800), in the second it is uncapped");
            Ex(!king.Open,"and he cannot be finished outside a posture break (throne, rise, awakening)");
            Object.DestroyImmediate(holder);
            var colossus=Resources.Load<MonsterDefinition>("World/Hollowdeep/Creatures/Colossus");
            // How far a finishing blow may take it, and that it opens only on a break, are met in a live fight by ColossusTrial (restart, breaks).
            Ex(colossus && colossus.executable && !colossus.finishUnarmed,"the Iron Colossus can be finished when its posture breaks, and never bare-handed");
        }

        // --- 7. Opening expiry and the skull ------------------------------------------------------------------
        view.SetThirdPerson(false);
        foreach(var _ in Fresh())yield return null;
        foreach(var _ in Make("Scavenger",.55f,600,0,true))yield return null;
        var lapse=made;
        for(int i=0;i<15;i++)yield return null;   // the view settles from third to first person, the skull settles from its overshoot
        Debug.Log($"EXEC note skull at {p.playerCamera.WorldToScreenPoint(lapse.Core)} (chest), mark at {ExecutionMark.ScreenOf(lapse)}, appeared {ExecutionMark.Appeared}");
        bool marked=ExecutionMark.Marked(lapse);
        float near=ExecutionMark.Emphasis(lapse);
        float nearAlpha=ExecutionMark.AlphaOf(lapse),nearDepth=Vector3.Dot(lapse.Core-p.playerCamera.transform.position,p.playerCamera.transform.forward);
        PlacePlayer(arena+Vector3.back*(c.ExecuteReach+c.ExecuteApproach(lapse)+1.2f));
        for(int i=0;i<8;i++)yield return null;
        float far=ExecutionMark.Emphasis(lapse);
        bool farMarked=ExecutionMark.Marked(lapse) && c.Finishable()==null;
        PlacePlayer(arena);
        for(int i=0;i<8;i++)yield return null;
        SkullShot("Exec_Skull",lapse);
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.SetPositionAndRotation(Vector3.Lerp(p.playerCamera.transform.position,lapse.Core,.5f),Quaternion.LookRotation(lapse.Core-p.playerCamera.transform.position));
        wall.transform.localScale=new Vector3(2,3,.05f);
        Physics.SyncTransforms();
        for(int i=0;i<4;i++)yield return null;
        bool occluded=!ExecutionMark.Marked(lapse);
        Object.DestroyImmediate(wall);Physics.SyncTransforms();
        Ex(marked && farMarked && near>far,$"the skull marks the opening ({marked}), stays out of reach but smaller ({far:F2} vs {near:F2} in reach)");
        Ex(occluded,"behind a wall the skull is cleared");
        Ex(nearDepth<1.1f && nearAlpha<.99f && nearAlpha>0,$"close up (core {nearDepth:F2} m ahead) the skull thins to alpha {nearAlpha:F2} so it stays out of the strike's way");
        t0=Time.time;
        while(lapse.posture.Broken && Time.time-t0<6)yield return null;
        for(int i=0;i<15;i++)yield return null;
        Ex(!lapse.posture.Broken && c.Finishable()==null && !c.Execute() && !ExecutionMark.Marked(lapse),$"an opening left alone expires after {Time.time-t0:F1}s: no skull, nothing offered");
        t0=Time.time;
        while(lapse.State==HuntState.Stagger && Time.time-t0<3)yield return null;
        Ex(lapse.State!=HuntState.Stagger && lapse.posture.Value<lapse.posture.maximum,"and the creature recovers and returns to the fight");
        Object.Destroy(lapse.gameObject);
        foreach(var _ in Fresh())yield return null;
        foreach(var _ in Make("Scavenger",.55f,600))yield return null;
        var used=made;
        // Appearance (R23.15): a scale overshoot that settles, and the ink ring turning in.
        float peakScale=0,firstInk=0,settledScale=0;bool inkSeen=false;
        for(int i=0;i<15;i++)
        {
            yield return null;
            float s=ExecutionMark.Emphasis(used);
            if(i<4)peakScale=Mathf.Max(peakScale,s);
            if(!inkSeen && ExecutionMark.Marked(used)){firstInk=ExecutionMark.InkAngleOf(used);inkSeen=true;}
            settledScale=s;
        }
        float settledInk=ExecutionMark.InkAngleOf(used);
        Ex(peakScale>settledScale*1.1f && Mathf.Abs(firstInk)>5 && Mathf.Abs(settledInk)<.5f,$"the skull appears with an overshoot ({peakScale:F2} settling to {settledScale:F2}) and its ink ring turning in ({firstInk:F0} to {settledInk:F0} degrees)");
        int dis=ExecutionMark.Dissolved;
        c.Execute();
        for(int i=0;i<15;i++)yield return null;
        Ex(!ExecutionMark.Marked(used) && ExecutionMark.Dissolved>dis && ExecutionMark.Pooled<=8,$"the skull dissolves on use and returns to its pool ({ExecutionMark.Pooled} pooled)");
        while(Running())yield return null;
        Object.Destroy(used.gameObject);

        view.SetThirdPerson(true);
        // --- 8. The crimson glow: only on true unblockables, cancelled with the attack ----------------------
        foreach(var _ in Fresh())yield return null;
        var launch=typeof(MonsterBrain).GetMethod("Launch",BindingFlags.NonPublic|BindingFlags.Instance);
        MonsterBrain Winding(string id,out MonsterStrike s)
        {
            var m=Spawn("Hound",arena+new Vector3(0,0,3.2f),false);
            m.transform.rotation=Quaternion.Euler(0,180,0);
            s=m.data.attacks.First(a=>a.id==id);
            return m;
        }
        var lunger=Winding("Lunge",out var lunge);
        var swiper=Winding("Swipe",out var swipe);
        swiper.transform.position+=Vector3.right*2;
        yield return null;yield return null;
        // Glow cost (R22.16), editor batch: rendered draw calls and batches per frame, before and while the lunge glows.
        double drawsOff=0,batchesOff=0,drawsOn=0,batchesOn=0;int offN=0,onN=0;
        var meter=new GameObject("Glow cost camera").AddComponent<Camera>();meter.enabled=false;meter.fieldOfView=50;
        meter.transform.position=lunger.transform.position+Vector3.up*1.2f+lunger.transform.forward*3.5f;meter.transform.LookAt(lunger.transform.position+Vector3.up*.5f);
        (int d,int b) Measure(){var rt=RenderTexture.GetTemporary(640,360,24);meter.targetTexture=rt;meter.Render();meter.targetTexture=null;RenderTexture.ReleaseTemporary(rt);return (UnityStats.drawCalls,UnityStats.setPassCalls);}
        for(int i=0;i<3;i++)yield return null;
        var baseline=Measure();drawsOff=baseline.d;batchesOff=baseline.b;offN=1;
        int shells0=UnblockableGlow.ShellCount;
        // Secondary cues (R22.12): the creature's own sounds at the launch, the pulse pattern, and the silhouette brightening
        // as rendered (mean light over the body's pixels before and while it glows).
        var heardCues=new System.Collections.Generic.List<string>();
        System.Action<string,Bus,AudioSource> cueEar=(k,b,s)=>heardCues.Add(k);
        Color[] Light(){var rt=RenderTexture.GetTemporary(320,180,24);meter.targetTexture=rt;meter.Render();var last=RenderTexture.active;RenderTexture.active=rt;
            var tex=new Texture2D(320,180,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,320,180),0,0);RenderTexture.active=last;meter.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
            var px=tex.GetPixels();Object.DestroyImmediate(tex);return px;}
        var lightOff=Light();Color[] lightOn=null;
        int keepRate=Time.captureFramerate;Time.captureFramerate=240;
        AudioCuePlayer.Played+=cueEar;
        lunger.enabled=false;swiper.enabled=false;
        launch.Invoke(lunger,new object[]{lunge});
        launch.Invoke(swiper,new object[]{swipe});
        lunger.enabled=true;swiper.enabled=true;
        float early=0,late=0,peak=0;bool swiperGlow=false,slot=false,pulsed=false;
        float accentGap=float.MaxValue;bool accentSeen=false;int extra=0;
        int pulsePeaks=0;float prevLv=0,prevSlope=0;
        t0=Time.time;
        while(lunger.Committed && Time.time-t0<lunge.startup+lunge.active)
        {
            float a=lunger.AttackTime,lv=UnblockableGlow.LevelOf(lunger);
            if(a<lunge.startup*.3f)early=Mathf.Max(early,lv);
            if(a>lunge.startup*.5f && a<lunge.startup*.7f)late=Mathf.Max(late,lv);
            UnblockableGlow.Level(a,lunge.startup,lunge.active,out bool pul);pulsed|=pul;
            if(pul){float slope=lv-prevLv;if(prevSlope>0 && slope<0)pulsePeaks++;if(Mathf.Abs(slope)>1e-4f)prevSlope=slope;}
            prevLv=lv;
            if(lightOn==null && a>lunge.startup*.55f && a<lunge.startup*.78f)lightOn=Light();
            peak=Mathf.Max(peak,lv);
            swiperGlow|=UnblockableGlow.Glowing(swiper);
            slot|=lunger.GetComponentsInChildren<Renderer>().Any(UnblockableGlow.HasSlot);
            if(a>lunge.startup*.82f && a<lunge.startup*.9f)GlowShot("Exec_Glow",lunger);
            if(onN==0 && a>lunge.startup*.5f && a<lunge.startup*.78f){var on=Measure();drawsOn=on.d;batchesOn=on.b;onN=1;
                extra=lunger.GetComponentsInChildren<Renderer>().Where(UnblockableGlow.HasSlot).Sum(r=>r is SkinnedMeshRenderer k?k.sharedMesh.subMeshCount:r.GetComponent<MeshFilter>().sharedMesh.subMeshCount);}
            var acc=UnblockableGlow.AccentOf(lunger);
            var motion=(MonsterMotion)typeof(MonsterBrain).GetProperty("Motion",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(lunger);
            var joint=motion!=null && !string.IsNullOrEmpty(lunge.socket)?motion.Joint(lunge.socket):null;
            if(acc){accentSeen=true;if(joint)accentGap=Mathf.Min(accentGap,Vector3.Distance(acc.position,joint.position));}
            yield return null;
        }
        Ex(!lunge.blockable && swipe.blockable,"the Hound's lunge is unblockable by definition, its swipe is not");
        Ex(early>0 && late>early && peak>=.99f && pulsed && slot,$"the lunge glows crimson from the wind-up ({early:F2}), builds ({late:F2}), pulses before release and peaks ({peak:F2}) on the body's own renderers");
        Ex(!swiperGlow,"the blockable swipe never glows");
        AudioCuePlayer.Played-=cueEar;
        Time.captureFramerate=keepRate;
        // Silhouette brightening: the pixels the glow changed, and how much brighter they are (luminance).
        int litPx=0;float gain=0,redGain=0;
        if(lightOn!=null)for(int i=0;i<lightOff.Length;i++){float d=(lightOn[i].r*.3f+lightOn[i].g*.59f+lightOn[i].b*.11f)-(lightOff[i].r*.3f+lightOff[i].g*.59f+lightOff[i].b*.11f);if(d>.02f){litPx++;gain+=d;redGain+=lightOn[i].r-lightOff[i].r;}}
        if(litPx>0){gain/=litPx;redGain/=litPx;}
        Ex((heardCues.Contains("HoundLunge") || heardCues.Contains("Lunge")) && litPx>40 && gain>.04f && redGain>gain,
            $"secondary cues: the Hound's own sounds at the launch ({string.Join(", ",heardCues.Distinct())}, played muted), {pulsePeaks} pulse peaks sampled live in the last 30% of the wind-up (frame-limited; the full pattern is the next line), the silhouette brightens: {litPx} pixels of the rendered body light up by {gain:F2} in luminance ({redGain:F2} in red) with its crimson rim");
        Ex(accentSeen && accentGap<.15f,$"the striking limb carries the accent through the wind-up (socket {lunge.socket}, {(accentGap<1e9f?accentGap:-1):F3} m from the joint)");
        {
            double dOff=offN>0?drawsOff/offN:0,bOff=offN>0?batchesOff/offN:0,dOn=onN>0?drawsOn/onN:0,bOn=onN>0?batchesOn/onN:0;
            int shells=UnblockableGlow.ShellCount-shells0;
            bool measured=dOff>0 || dOn>0;
            Ex(onN>0 && extra>0 && (!measured || dOn-dOff<=extra+3),$"glow cost, editor batch mode (not a build): {(measured?$"measured draw calls {dOff:F0} without and {dOn:F0} with the glow (+{dOn-dOff:F0}), SetPass calls {bOff:F0} and {bOn:F0} (+{bOn-bOff:F0}); ":"UnityStats reads 0 in batch mode, no measured count; ")}the glow adds {extra} draws per camera (one per sub-mesh of {shells} pooled rim shells, unlit additive, one material ({UnblockableGlow.MaterialsMade}), per-renderer property blocks so outside the SRP Batcher)");
            Object.Destroy(meter.gameObject);

        }
        for(int i=0;i<20;i++)yield return null;
        Ex(!UnblockableGlow.Glowing(lunger) && !lunger.GetComponentsInChildren<Renderer>().Any(UnblockableGlow.HasSlot) && UnblockableGlow.AccentOf(lunger)==null,"after the danger the glow and the limb accent dissipate and the rim shells stop drawing");
        // Cancelled mid wind-up: it goes with the attack.
        lunger.enabled=false;
        foreach(var _ in Wait(.3f))yield return null;
        launch.Invoke(lunger,new object[]{lunge});
        lunger.enabled=true;
        foreach(var _ in Wait(lunge.startup*.4f))yield return null;
        bool lit=UnblockableGlow.Glowing(lunger);
        int cut=UnblockableGlow.Cancelled;
        lunger.Life.TakeDamage(lunger.Life.CurrentHealth+5);
        for(int i=0;i<10;i++)yield return null;
        Ex(lit && !UnblockableGlow.Glowing(lunger) && UnblockableGlow.Cancelled>cut,"a lunge cut short (the hound killed mid wind-up) takes its glow with it");
        {
            // The pulse pattern as the glow itself draws it: a fresh lunge held at 61 ages across the last 30% of its
            // wind-up, one frame each, reading the level the glow painted.
            var pulser=Winding("Lunge",out var pulseLunge);
            yield return null;yield return null;
            pulser.enabled=false;
            launch.Invoke(pulser,new object[]{pulseLunge});
            var beganField=typeof(MonsterBrain).GetField("began",BindingFlags.NonPublic|BindingFlags.Instance);
            var levels=new System.Collections.Generic.List<float>();
            for(int k=0;k<=60;k++)
            {
                beganField.SetValue(pulser,Time.time-pulseLunge.startup*(.7f+.3f*k/60f));
                yield return null;
                levels.Add(UnblockableGlow.LevelOf(pulser));
            }
            int peaks=0;for(int k=1;k+1<levels.Count;k++)if(levels[k]>levels[k-1] && levels[k]>=levels[k+1] && levels[k]>levels.Min()+.05f)peaks++;
            Ex(peaks==3,$"pulse pattern: {peaks} pulses in the last 30% of the wind-up as the glow draws it (levels {levels.Min():F2} to {levels.Max():F2})");
            Object.Destroy(pulser.gameObject);
        }
        Ex(UnblockableGlow.MaterialsMade==1,$"one shared glow material for the whole run ({UnblockableGlow.MaterialsMade}); intensity by property block");
        Object.Destroy(lunger.gameObject);Object.Destroy(swiper.gameObject);

        // --- 9. No combat words left on screen ----------------------------------------------------------------
        Ex(GuardWarning.Text=="","the guard warning carries no words");
        var regent=Resources.Load<MonsterDefinition>("Kista/Regent");
        var bad=new Regex(@"\b(UNBLOCKABLE|Unblockable|BLOCKABLE|HEAVY ATTACK|PARRY|parry|DODGE|dodge|EXECUTE|Execute|CRITICAL OPPORTUNITY|OPENING|Strike now|RMB|Guard|Roll|Move away|Leave|Jump|Step off)\b");
        var lines=SovereignMoves.Live?SovereignMoves.Live.actions.Select(a=>a.title).ToList():new System.Collections.Generic.List<string>();
        var loud=lines.Where(l=>bad.IsMatch(l)).ToList();
        Ex(regent && lines.Count>0 && loud.Count==0,$"the Sovereign's banner names his moves only ({string.Join(", ",lines.Distinct())}){(loud.Count>0?" BAD: "+string.Join(", ",loud):"")}");
        Ex(ScanHud(out var found),"no combat instruction text in the HUD and in-world labels"+(found.Length>0?": "+found:""));
        Object.Destroy(actor.gameObject);
    }
    static ExecutionVariant Variant(ExecutionFamily f)
    {
        // A representative item for each family, so the mapping itself is exercised.
        var w=ScriptableObject.CreateInstance<ItemDefinition>();
        bool two=false,shield=false,none=false;
        switch(f)
        {
            case ExecutionFamily.Unarmed:none=true;break;
            case ExecutionFamily.Shield:none=true;shield=true;break;
            case ExecutionFamily.Blade:w.weapon=WeaponClass.Sword;break;
            case ExecutionFamily.Longblade:w.weapon=WeaponClass.Sword;two=true;break;
            case ExecutionFamily.Greatblade:w.weapon=WeaponClass.Greatsword;two=true;break;
            case ExecutionFamily.Dagger:w.weapon=WeaponClass.Dagger;break;
            case ExecutionFamily.Paired:w.weapon=WeaponClass.Dagger;w.paired=true;break;
            case ExecutionFamily.Spear:w.weapon=WeaponClass.Polearm;break;
            case ExecutionFamily.Polearm:w.weapon=WeaponClass.Polearm;two=true;break;
            case ExecutionFamily.Axe:w.weapon=WeaponClass.Axe;break;
            case ExecutionFamily.Greataxe:w.weapon=WeaponClass.Axe;two=true;break;
            case ExecutionFamily.Mace:w.weapon=WeaponClass.Mace;break;
            case ExecutionFamily.Hammer:w.weapon=WeaponClass.Hammer;two=true;break;
            case ExecutionFamily.Focus:w.conduit=ConduitKind.Staff;break;
            case ExecutionFamily.Bow:w.weapon=WeaponClass.Bow;two=true;break;
            case ExecutionFamily.Curved:w.weapon=WeaponClass.Sword;w.id="trial.katana";break;
            case ExecutionFamily.Wand:w.conduit=ConduitKind.Wand;break;
            case ExecutionFamily.Tome:w.conduit=ConduitKind.Grimoire;break;
            case ExecutionFamily.Gauntlet:w.conduit=ConduitKind.RunicGauntlet;break;
        }
        var v=ExecutionVariants.For(none?null:w,two,shield,ExecutionShape.Humanoid);
        Object.DestroyImmediate(w);
        if(v.family!=f)Debug.Log($"EXEC note family {f} resolved as {v.family}");
        return v;
    }
    static MonsterBrain SpawnPath(string path,Vector3 at)
    {
        var m=Object.Instantiate(Resources.Load<MonsterDefinition>(path).prefab,at,Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
        m.gameObject.name="Clash "+System.IO.Path.GetFileName(path);
        return m;
    }
    static string Name(IExecutable t)=>t==null?"none":t.Root.name+"@"+t.Root.position.x.ToString("F1");
    // Source scan of the files that draw combat HUD or labels over creatures: no instruction words in drawn strings.
    static bool ScanHud(out string found)
    {
        string[] files={"CombatController.cs","CombatClash.cs","CombatExecution.cs","MonsterBrain.cs","EnemyPosture.cs","GuardWarning.cs","KistaBanner.cs","ExecutionMark.cs","CombatFeedbackUI.cs","DamageNumbers.cs","HurtReadout.cs"};
        var drawn=new Regex(@"GUI\.(Label|Box|Button)\s*\([^;]*""([^""]*)""");
        var words=new Regex(@"\b(UNBLOCKABLE|BLOCKABLE|CANNOT BE BLOCKED|Cannot be (blocked|parried)|HEAVY ATTACK|PARRY|DODGE|EXECUTE|Finish|CRITICAL OPPORTUNITY|OPENING|Opening|Strike now|BROKEN|ARMORED)\b");
        var hits=new System.Collections.Generic.List<string>();
        foreach(var f in files)
        {
            var path="Assets/Scripts/"+f;
            if(!File.Exists(path))continue;
            int n=0;
            foreach(var line in File.ReadAllLines(path))
            {
                n++;
                if(line.TrimStart().StartsWith("//") || line.Contains("DebugView") || line.Contains("if(debug)") || line.Contains("debug?"))continue;
                foreach(Match m in drawn.Matches(line))if(words.IsMatch(m.Groups[2].Value))hits.Add(f+":"+n);
            }
        }
        found=string.Join(", ",hits);
        return hits.Count==0;
    }
    // Pictures: an observation camera beside the fight, and the player's own view with the skull canvas rendered in.
    static void ObserveShot(string name,Vector3 target,Vector3 player)
    {
        var mid=(target+player)*.5f+Vector3.up*1f;
        var side=Vector3.Cross(Vector3.up,(target-player).normalized);
        var cam=new GameObject("Exec observer").AddComponent<Camera>();
        cam.enabled=false;cam.fieldOfView=50;
        cam.transform.position=mid+side*3.2f+Vector3.up*.4f;
        cam.transform.LookAt(mid);
        Render(cam,name);
        Object.Destroy(cam.gameObject);
    }
    static void GlowShot(string name,MonsterBrain m)
    {
        if(File.Exists("Logs/Executions/"+name+".png"))return;
        var cam=new GameObject("Exec glow observer").AddComponent<Camera>();
        cam.enabled=false;cam.fieldOfView=40;
        var at=m.transform.position+Vector3.up*.6f;
        cam.transform.position=at+m.transform.right*2.2f+m.transform.forward*1.2f+Vector3.up*.5f;
        cam.transform.LookAt(at);
        Render(cam,name);
        Object.Destroy(cam.gameObject);
    }
    static void SkullShot(string name,IExecutable t)
    {
        var canvas=Object.FindObjectsByType<ExecutionMark>(FindObjectsInactive.Include).FirstOrDefault()?.GetComponent<Canvas>();
        var cam=p.playerCamera;
        if(!canvas || !cam)return;
        canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;canvas.planeDistance=Mathf.Max(cam.nearClipPlane*2,.2f);
        Canvas.ForceUpdateCanvases();
        Render(cam,name,Screen.width,Screen.height);
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;
    }
    static void Render(Camera cam,string name,int w=960,int h=540)
    {
        var rt=RenderTexture.GetTemporary(w,h,24);
        var old=cam.targetTexture;var last=RenderTexture.active;
        cam.targetTexture=rt;cam.Render();
        RenderTexture.active=rt;
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
        Directory.CreateDirectory("Logs/Executions");
        File.WriteAllBytes("Logs/Executions/"+name+".png",tex.EncodeToPNG());
        cam.targetTexture=old;RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);
        Object.Destroy(tex);
    }
}

// The crimson telegraph and the skull in real Kista dungeon light (R0.5, R22.12, R22.13): the generated dungeon scene in
// batch mode, a Hound winding up its unblockable lunge in a hall, and a broken Scavenger with its skull, rendered to PNG
// (Logs/Executions/Dungeon_*.png) from the player's own camera and from beside. Muted, off-screen.
//   -executeMethod ExecutionLight.Run    prints "LIGHT results N checks, M failures"
[InitializeOnLoad]
public static class ExecutionLight
{
    const string Key="Dungeon.ExecutionLight";
    static IEnumerator job;
    static int checks,fails;
    static ExecutionLight(){EditorApplication.update-=Tick;EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("batch mode only");
        Directory.CreateDirectory("Logs/Executions");
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Ok(bool pass,string what){checks++;if(!pass)fails++;Debug.Log("LIGHT "+(pass?"PASS ":"FAIL ")+what);}
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false) || !EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetBool(Key,false);
        Debug.Log($"LIGHT results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static IEnumerator Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>KistaWorld.Live && DungeonParty.Local<PlayerAttack>(),120))yield return null;
        foreach(var _ in TrialWait.Seconds(.7f))yield return null;
        var who=DungeonParty.Local<PlayerAttack>();var life=who.GetComponent<Health>();var c=who.GetComponent<CombatController>();
        foreach(var s in UnityEngine.Object.FindObjectsByType<HuntSpawner>())s.enabled=false;
        foreach(var m in MonsterBrain.Living.ToArray())if(m)UnityEngine.Object.Destroy(m.gameObject);
        NightProwlers.Enabled=false;
        life.Invulnerable=true;
        // A hall a little way in, where the dungeon's own darkness and torches apply.
        var rooms=KistaWorld.Live.Rooms;
        var hall=rooms[Mathf.Min(2,rooms.Length-1)];
        UnityEngine.AI.NavMesh.SamplePosition(hall.position,out var stand,6,UnityEngine.AI.NavMesh.AllAreas);
        var body=who.GetComponent<CharacterController>();
        // Face the longest clear line in the hall.
        float bestYaw=0,bestRun=0;
        for(int turn=0;turn<12;turn++)
        {
            var dir=Quaternion.Euler(0,turn*30,0)*Vector3.forward;
            float run=Physics.Raycast(stand.position+Vector3.up*1.2f,dir,out var hit,12)?hit.distance:12;
            if(run>bestRun){bestRun=run;bestYaw=turn*30;}
        }
        body.enabled=false;who.transform.SetPositionAndRotation(stand.position+Vector3.up*.05f,Quaternion.Euler(0,bestYaw,0));body.enabled=true;
        foreach(var _ in TrialWait.Seconds(.5f))yield return null;
        var cam=who.playerCamera;
        Ok(cam && bestRun>3.5f,$"a hall with {bestRun:F1} m of clear floor ahead (room {Array.IndexOf(rooms,hall)}, at {stand.position})");
        // 1. The Hound's unblockable lunge, from the player's eyes and from beside.
        var hound=Resources.Load<MonsterDefinition>("Hunt/Hound");
        var at=who.transform.position+who.transform.forward*Mathf.Min(4.5f,bestRun-1);
        var foe=UnityEngine.Object.Instantiate(hound.prefab,at,Quaternion.LookRotation(-who.transform.forward)).GetComponent<MonsterBrain>();
        foreach(var _ in TrialWait.Frames(3))yield return null;
        var lunge=foe.data.attacks.First(a=>a.id=="Lunge");
        foe.enabled=false;
        typeof(MonsterBrain).GetMethod("Launch",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(foe,new object[]{lunge});
        foe.enabled=true;
        bool lit=false,shot=false;
        foreach(var _ in TrialWait.Until(()=>!foe || foe.AttackTime>lunge.startup*.6f,3))
        {
            lit|=UnblockableGlow.Glowing(foe);
            yield return null;
        }
        if(foe && UnblockableGlow.Glowing(foe)){Shot(cam,"Dungeon_Glow_View");Side(foe.transform,"Dungeon_Glow_Side");shot=true;}
        Ok(lit && shot,$"the lunge glows in dungeon light (level {UnblockableGlow.LevelOf(foe):F2}); Logs/Executions/Dungeon_Glow_View.png and _Side.png");
        if(foe)UnityEngine.Object.Destroy(foe.gameObject);
        foreach(var _ in TrialWait.Seconds(.6f))yield return null;
        // 2. A broken Scavenger 1.6 m ahead, its skull at the chest, from the player's eyes.
        var scav=Resources.Load<MonsterDefinition>("Hunt/Scavenger");
        var spot=who.transform.position+who.transform.forward*1.6f;
        var prey=UnityEngine.Object.Instantiate(scav.prefab,spot,Quaternion.LookRotation(-who.transform.forward)).GetComponent<MonsterBrain>();
        foreach(var _ in TrialWait.Frames(3))yield return null;
        prey.enabled=false;
        prey.Life.ConfigureState(2000,2000,false);
        prey.posture.Add(prey.posture.maximum+1,prey.transform.position);
        foreach(var _ in TrialWait.Seconds(.4f))yield return null;
        bool marked=ExecutionMark.Marked(prey);
        var canvas=UnityEngine.Object.FindObjectsByType<ExecutionMark>(FindObjectsInactive.Include).FirstOrDefault()?.GetComponent<Canvas>();
        if(canvas){canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;canvas.planeDistance=Mathf.Max(cam.nearClipPlane*2,.2f);Canvas.ForceUpdateCanvases();}
        Shot(cam,"Dungeon_Skull_View");
        if(canvas){canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;}
        Ok(marked,$"the skull marks the broken Scavenger in dungeon light (emphasis {ExecutionMark.Emphasis(prey):F2}, alpha {ExecutionMark.AlphaOf(prey):F2}); Logs/Executions/Dungeon_Skull_View.png");
        UnityEngine.Object.Destroy(prey.gameObject);
    }
    // At the screen's own size: the skull canvas is laid out in screen pixels, so a capture at another size would misplace it.
    static void Shot(Camera cam,string name)=>Render(cam,name,Screen.width,Screen.height);
    static void Side(Transform t,string name)
    {
        var view=new GameObject("Light observer").AddComponent<Camera>();
        view.enabled=false;view.fieldOfView=45;view.nearClipPlane=.05f;
        var at=t.position+Vector3.up*.6f;
        view.transform.position=at+t.right*2.4f+t.forward*1.1f+Vector3.up*.5f;
        view.transform.LookAt(at);
        Render(view,name,960,540);
        UnityEngine.Object.Destroy(view.gameObject);
    }
    static void Render(Camera cam,string name,int w,int h)
    {
        var rt=RenderTexture.GetTemporary(w,h,24);
        var old=cam.targetTexture;var last=RenderTexture.active;
        cam.targetTexture=rt;cam.Render();
        RenderTexture.active=rt;
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
        File.WriteAllBytes("Logs/Executions/"+name+".png",tex.EncodeToPNG());
        cam.targetTexture=old;RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);
        UnityEngine.Object.Destroy(tex);
    }
}
