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
            var m=Spawn(tribe,arena+new Vector3(side,0,6),false);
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
        slab.transform.SetPositionAndRotation(Vector3.Lerp(eye,right.Core,.75f),Quaternion.LookRotation(right.Core-eye));
        slab.transform.localScale=new Vector3(.3f,.6f,.02f);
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
        foreach(var _ in Make("Scavenger",.55f,4000,0,true))yield return null;
        var tough=made;
        yield return null;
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
        foreach(var (tribe,expect) in new[]{("Hound",ExecutionShape.Quadruped),("Brute",ExecutionShape.Large),("Scavenger",ExecutionShape.Humanoid)})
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
            bool shot=false;
            while(Running())
            {
                if(!shot && c.ExecutionLanded){shot=true;ObserveShot("Exec_"+tribe,body.transform.position,p.transform.position);}
                yield return null;
            }
            float moved=Vector3.Distance(startAt,p.transform.position);
            Ex(offered && go && variant.shape==expect && c.ExecutionLanded && c.LastExecutionDamage>0 && body.Life.CurrentHealth<5000 && moved<=variant.lunge+.05f,
                $"{tribe} (height {body.data.height:F2} m, {variant.shape}): {variant.name}, pose {clip}, core at {core.y-body.transform.position.y:F2} m, stepped in {moved:F2} m, {c.LastExecutionDamage} damage");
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
        // Every family and grip has its own variant.
        var fams=ExecutionVariants.Families.ToList();
        int distinct=fams.Select(f=>Variant(f).clip).Distinct().Count();
        Ex(distinct==fams.Count,$"{fams.Count} weapon families and grips, {distinct} distinct finishing poses: "+string.Join(", ",fams.Select(f=>f+"="+Variant(f).clip+(ExecutionVariants.Authored(Variant(f).clip)?"":"(fallback)"))));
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
            Ex(colossus && !colossus.executable,"the Iron Colossus keeps its existing rule: never finishable");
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
        for(int i=0;i<3;i++)yield return null;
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
        lunger.enabled=false;swiper.enabled=false;
        launch.Invoke(lunger,new object[]{lunge});
        launch.Invoke(swiper,new object[]{swipe});
        lunger.enabled=true;swiper.enabled=true;
        float early=0,late=0,peak=0;bool swiperGlow=false,slot=false,pulsed=false;
        t0=Time.time;
        while(lunger.Committed && Time.time-t0<lunge.startup+lunge.active)
        {
            float a=lunger.AttackTime,lv=UnblockableGlow.LevelOf(lunger);
            if(a<lunge.startup*.3f)early=Mathf.Max(early,lv);
            if(a>lunge.startup*.5f && a<lunge.startup*.7f)late=Mathf.Max(late,lv);
            UnblockableGlow.Level(a,lunge.startup,lunge.active,out bool pul);pulsed|=pul;
            peak=Mathf.Max(peak,lv);
            swiperGlow|=UnblockableGlow.Glowing(swiper);
            slot|=lunger.GetComponentsInChildren<Renderer>().Any(UnblockableGlow.HasSlot);
            if(a>lunge.startup*.82f && a<lunge.startup*.9f)GlowShot("Exec_Glow",lunger);
            yield return null;
        }
        Ex(!lunge.blockable && swipe.blockable,"the Hound's lunge is unblockable by definition, its swipe is not");
        Ex(early>0 && late>early && peak>=.99f && pulsed && slot,$"the lunge glows crimson from the wind-up ({early:F2}), builds ({late:F2}), pulses before release and peaks ({peak:F2}) on the body's own renderers");
        Ex(!swiperGlow,"the blockable swipe never glows");
        for(int i=0;i<20;i++)yield return null;
        Ex(!UnblockableGlow.Glowing(lunger) && !lunger.GetComponentsInChildren<Renderer>().Any(UnblockableGlow.HasSlot),"after the danger the glow dissipates and the extra material slot is removed");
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
        Ex(UnblockableGlow.MaterialsMade==1,$"one shared glow material for the whole run ({UnblockableGlow.MaterialsMade}); intensity by property block");
        Object.Destroy(lunger.gameObject);Object.Destroy(swiper.gameObject);

        // --- 9. No combat words left on screen ----------------------------------------------------------------
        Ex(GuardWarning.Text=="","the guard warning carries no words");
        var regent=Resources.Load<MonsterDefinition>("Kista/Regent");
        var hint=typeof(KistaSovereign).GetMethod("Hint",BindingFlags.NonPublic|BindingFlags.Static);
        var bad=new Regex(@"\b(UNBLOCKABLE|Unblockable|BLOCKABLE|HEAVY ATTACK|PARRY|parry|DODGE|dodge|EXECUTE|Execute|CRITICAL OPPORTUNITY|OPENING|Strike now|RMB|Guard|Roll|Move away|Leave|Jump|Step off)\b");
        var lines=regent?regent.attacks.Select(a=>(string)hint.Invoke(null,new object[]{a})).ToList():new System.Collections.Generic.List<string>();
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
        }
        var v=ExecutionVariants.For(none?null:w,two,shield,ExecutionShape.Humanoid);
        Object.DestroyImmediate(w);
        if(v.family!=f)Debug.Log($"EXEC note family {f} resolved as {v.family}");
        return v;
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
