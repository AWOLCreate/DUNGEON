using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Section 27 carriage and recovery, measured on the player's body in the combat lab (dungeon-injury):
//   R27.13 strained recovery near death, R27.16 a free hand protecting the torso, R27.17 a dagger kept close, R27.19 a
//   greatsword or hammer carried with effort, R27.20 a shield drooping at rest, R27.21 a grimoire drawn to the chest,
//   R27.22 a staff taking some of a limping step; and that every one lets go at once for a guard or a strike (R27.23).
//   Each case stands (or walks) healthy, then hurt, and compares bone positions in the body's own frame.
//   -executeMethod InjuryCarriageCheck.Run   prints "CARRIAGE results N checks, M failures"
//   Captures: C:\Users\Titan\Documents\Dungeon-logs\injury\carriage\*.png
[InitializeOnLoad]
public static class InjuryCarriageCheck
{
    const string Key="Dungeon.InjuryCarriageCheck";
    static IEnumerator job;
    static int checks,fails;
    static PlayerAttack p;static CombatController c;static Inventory bag;static Health hp;static StarterAssetsInputs pad;
    static CharacterController shell;static Animator anim;static Transform visual;static InjuryState state;static InjuryPosture pose;static HitReaction react;
    static Vector3 arena;
    static string Out=>Path.Combine(InjuryCheck.Captures,"carriage");
    static InjuryCarriageCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    // InjuryCarriageCheck.View: first-person captures (the player's own camera, with its view-model arms) of the grimoire,
    // free-hand and staff cases healthy and hurt, and an 8-frame side strip of one hurt step with the staff. Prints notes.
    public static void View(){SessionState.SetString(Key+".mode","view");Begin();}
    public static void Run(){SessionState.SetString(Key+".mode","");Begin();}
    static void Begin()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch only");
        Directory.CreateDirectory(Out);
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Ok(bool pass,string what){checks++;if(!pass)fails++;Debug.Log((pass?"CARRIAGE PASS ":"CARRIAGE FAIL ")+what);}
    static void Note(string what)=>Debug.Log("CARRIAGE note "+what);
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Time.captureFramerate=0;
        Debug.Log($"CARRIAGE results {checks} checks, {fails} failures");
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(fails>0?1:0);
    }
    static IEnumerable Seconds(float s){for(float end=Time.time+s;Time.time<end;)yield return null;}
    static Transform Bone(HumanBodyBones b)=>anim.GetBoneTransform(b);
    static Transform Chest=>Bone(HumanBodyBones.Chest)??Bone(HumanBodyBones.UpperChest);
    // A bone's position from the chest, in the body's frame (x right, y up, z ahead).
    static Vector3 FromChest(HumanBodyBones b)=>visual.InverseTransformDirection(Bone(b).position-Chest.position);
    static float HipsHeight=>Bone(HumanBodyBones.Hips).position.y-p.transform.position.y;
    static string V(Vector3 v)=>$"({v.x*100:0.0}, {v.y*100:0.0}, {v.z*100:0.0}) cm";

    static IEnumerator Play()
    {
        while(!(p=Object.FindAnyObjectByType<PlayerAttack>()))yield return null;
        for(int i=0;i<40;i++)yield return null;
        c=p.GetComponent<CombatController>();bag=p.GetComponent<Inventory>();hp=p.GetComponent<Health>();
        pad=p.GetComponent<StarterAssetsInputs>();shell=p.GetComponent<CharacterController>();
        visual=p.transform.Find("CharacterGroundOffset/AnimatedCharacterVisual");anim=visual.GetComponent<Animator>();
        foreach(var m in MonsterBrain.Living.ToArray())if(m)m.gameObject.SetActive(false);
        foreach(var s in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))s.enabled=false;
        Time.captureFramerate=60;
        bag.bonusMaxWeight+=500;
        InjuryDirector.Ensure();InjuryDirector.Equip(p.gameObject);
        state=InjuryState.Of(c);react=HitReaction.Of(c);
        pose=p.GetComponent<InjuryPosture>();
        Ok(pose && pose.Bound,"the player carries the injury posture, bound to its humanoid bones");
        if(!pose)yield break;
        int layer=Physics.Raycast(p.transform.position+Vector3.up,Vector3.down,out var under,5,~0,QueryTriggerInteraction.Ignore)?under.collider.gameObject.layer:0;
        var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Carriage floor";floor.layer=layer;
        floor.transform.position=new Vector3(300,-.5f,300);floor.transform.localScale=new Vector3(160,1,160);
        Physics.SyncTransforms();
        arena=new Vector3(300,.05f,300);
        Place();
        for(int i=0;i<20;i++)yield return null;
        if(SessionState.GetString(Key+".mode","")=="view"){var v=ViewRun();while(v.MoveNext())yield return null;hp.ConfigureState(100,100,false);state.Settle();yield break;}
        var run=Cases();while(run.MoveNext())yield return null;
        run=Recovery();while(run.MoveNext())yield return null;
        hp.ConfigureState(100,100,false);state.Settle();
    }
    static void Place(){shell.enabled=false;p.transform.SetPositionAndRotation(arena,Quaternion.identity);shell.enabled=true;Physics.SyncTransforms();}
    static ItemDefinition Item(string path)=>string.IsNullOrEmpty(path)?null:Resources.Load<ItemDefinition>(path);
    static IEnumerable Rest()
    {
        pad.MoveInput(Vector2.zero);pad.SprintInput(false);pad.LookInput(Vector2.zero);
        c.SetGuardInput(false);c.Release();
        for(float until=Time.time+5;(c.Attack!=null || !c.CanInteract) && Time.time<until;)yield return null;
    }
    static IEnumerable Wield(string main,string off)
    {
        foreach(var _ in Rest())yield return null;
        var want=new[]{Item(main),Item(off)};
        for(int i=bag.items.Count-1;i>=0;i--)
        {
            if(!bag.items[i].equipped || !(bag.items[i].definition.slot==GearSlot.MainHand || bag.items[i].definition.slot==GearSlot.OffHand) || want.Contains(bag.items[i].definition))continue;
            for(float until=Time.time+4;bag.items[i].equipped && Time.time<until;){bag.Unequip(i);yield return null;}
        }
        foreach(var d in want)
        {
            if(!d)continue;
            if(!bag.items.Any(i=>i.definition==d))bag.AddItem(d.Create());
            int at=bag.items.FindIndex(i=>i.definition==d);
            for(float until=Time.time+4;!bag.items[at].equipped && Time.time<until;){bag.Equip(at,d.slot);yield return null;}
            if(!bag.items[at].equipped)Note("could not equip "+d.name);
        }
        foreach(var _ in Seconds(.8f))yield return null;
        foreach(var _ in Rest())yield return null;
    }
    static void Health(int percent){hp.ConfigureState(100,percent,false);state.Settle();}

    // One standing (or walking) sample: means over a second.
    sealed class Sample
    {
        public Vector3 right,left;public float hips,pitch,guard,book,miss,carriage,handY,leftY,effort,dagger,droop;public int n;
        public void Add()
        {
            right+=FromChest(HumanBodyBones.RightHand);left+=FromChest(HumanBodyBones.LeftHand);hips+=HipsHeight;pitch+=pose.Pitch;
            guard+=pose.TorsoGuardShown;book+=pose.GrimoireShown;miss+=pose.ReachMiss;carriage+=Gait.CarriageShown;
            handY+=Bone(HumanBodyBones.RightHand).position.y-p.transform.position.y;leftY+=Bone(HumanBodyBones.LeftHand).position.y-p.transform.position.y;effort+=pose.EffortShown;dagger+=pose.DaggerShown;droop+=pose.ShieldDroopShown;n++;
        }
        public Sample Done(){float k=1f/Mathf.Max(1,n);right*=k;left*=k;hips*=k;pitch*=k;guard*=k;book*=k;miss*=k;carriage*=k;handY*=k;leftY*=k;effort*=k;dagger*=k;droop*=k;return this;}
    }
    static DungeonGait Gait=>p.GetComponent<LiveCharacterAnimation>().Gait;
    static IEnumerable Measure(Sample into,float settle=1.2f,float seconds=1f,bool walk=false)
    {
        pad.MoveInput(walk?new Vector2(0,.5f):Vector2.zero);
        foreach(var _ in Seconds(settle))yield return null;
        for(float end=Time.time+seconds;Time.time<end;){into.Add();yield return null;}
        into.Done();
        pad.MoveInput(Vector2.zero);
    }
    static IEnumerable Pair(string name,string main,string off,int hurt,Sample well,Sample sick,bool walk=false,bool shots=false)
    {
        Place();Health(100);
        foreach(var _ in Wield(main,off))yield return null;
        Place();
        foreach(var _ in Measure(well,1.2f,1f,walk))yield return null;
        if(shots)Shots(name+"_healthy");
        foreach(var _ in Rest())yield return null;
        Place();Health(hurt);
        foreach(var _ in Measure(sick,1.6f,1f,walk))yield return null;
        if(shots)Shots(name+"_hurt");
        Note($"{name} at {hurt}% ({state.Band}): right hand {V(well.right)} -> {V(sick.right)}, left hand {V(well.left)} -> {V(sick.left)}, pelvis {well.hips*100:0.0} -> {sick.hips*100:0.0} cm, torso pitch {well.pitch:0.0} -> {sick.pitch:0.0} deg, carriage {sick.carriage:0.00}, torso guard {sick.guard:0.00}, grimoire {sick.book:0.00}, reach miss {sick.miss*100:0.0} cm, effort {sick.effort:0.0} deg, dagger {sick.dagger:0.00}, shield droop {sick.droop:0.0} deg");
        foreach(var _ in Rest())yield return null;
        Health(100);
        foreach(var _ in Seconds(.6f))yield return null;
    }
    static float Flat(Vector3 v)=>new Vector2(v.x,v.z).magnitude;

    static IEnumerator Cases()
    {
        // ---- R27.16: a free hand protects the torso -------------------------------------------------------------------
        var w=new Sample();var s=new Sample();
        foreach(var _ in Pair("FreeHand","Loadout/Wayfarer",null,20,w,s,false,true))yield return null;
        Ok(s.guard>.6f && s.left.z>.08f && s.left.magnitude<w.left.magnitude-.06f && s.miss<.06f && w.guard<.01f,
            $"R27.16: hurt (Critical), the free left hand comes in to the torso: {V(w.left)} -> {V(s.left)} from the chest, {(w.left.magnitude-s.left.magnitude)*100:0.0} cm nearer, ahead of the ribs; weight {s.guard:0.00} (healthy {w.guard:0.00}), {s.miss*100:0.0} cm off its mark");
        var swordHurt=s;
        Ok(Vector3.Distance(w.right,s.right)<.06f,$"the sword hand keeps its carriage meanwhile (moved {Vector3.Distance(w.right,s.right)*100:0.0} cm)");
        // It lets go for a guard and for a strike (control is never taken).
        Place();Health(20);
        foreach(var _ in Seconds(1.6f))yield return null;
        float before=pose.TorsoGuardShown;
        c.SetGuardInput(true);
        float guarded=1;for(float end=Time.time+.5f;Time.time<end;){if(Time.time>end-.2f)guarded=Mathf.Min(guarded,pose.TorsoGuardShown);yield return null;}
        bool blocking=c.Guarding;
        c.SetGuardInput(false);
        foreach(var _ in Rest())yield return null;
        foreach(var _ in Seconds(1.6f))yield return null;
        float again=pose.TorsoGuardShown;
        c.Press();c.Release();
        float inStrike=1;bool struck=false;for(float end=Time.time+.6f;Time.time<end;){if(c.Attack!=null){struck=true;inStrike=Mathf.Min(inStrike,pose.TorsoGuardShown);}yield return null;}
        foreach(var _ in Rest())yield return null;
        Ok(before>.6f && blocking && guarded<.05f && again>.6f && struck && inStrike<.6f,
            $"R27.16/R27.23: the protecting hand lets go at once for a guard ({before:0.00} -> {guarded:0.00} within 0.3 s, guarding {blocking}) and a strike (lowest {inStrike:0.00} in the swing, struck {struck}), and comes back after ({again:0.00})");
        Health(100);
        // Unarmed: the off hand guards too.
        w=new Sample();s=new Sample();
        foreach(var _ in Pair("FreeHandUnarmed",null,null,8,w,s))yield return null;
        Ok(s.guard>.8f && s.left.magnitude<w.left.magnitude-.04f,$"R27.16 unarmed, near death: the left hand guards the torso (weight {s.guard:0.00}, {(w.left.magnitude-s.left.magnitude)*100:0.0} cm nearer the chest)");
        // A two-handed grip is never parted for it.
        w=new Sample();s=new Sample();
        foreach(var _ in Pair("Greatsword","Loadout/Greatsword",null,20,w,s,false,true))yield return null;
        Ok(s.guard<.01f,$"a two-handed grip keeps both hands on the weapon (torso guard {s.guard:0.00})");
        // ---- R27.19: greatsword and warhammer take visible effort -----------------------------------------------------
        var hammerW=new Sample();var hammerS=new Sample();
        foreach(var _ in Pair("Warhammer","Loadout/Warhammer",null,20,hammerW,hammerS,false,true))yield return null;
        bool greatOk=w.hips-s.hips>.008f && s.pitch-swordHurt.pitch>2.5f && s.effort>2.5f;
        bool hammerOk=hammerW.hips-hammerS.hips>.006f && hammerS.pitch-swordHurt.pitch>2.5f && hammerS.effort>2.5f;
        Ok(greatOk && hammerOk,$"R27.19: hurt, a greatsword sinks the stance {(w.hips-s.hips)*100:0.0} cm and hunches the torso {s.pitch-w.pitch:0.0} deg ({s.pitch-swordHurt.pitch:0.0} deg more than a one-handed sword at the same health) (hands {(w.handY-s.handY)*100:0.0} cm lower); a warhammer {(hammerW.hips-hammerS.hips)*100:0.0} cm and {hammerS.pitch-hammerW.pitch:0.0} deg ({hammerS.pitch-swordHurt.pitch:0.0} more than the sword) (hands {(hammerW.handY-hammerS.handY)*100:0.0} cm lower)");
        // ---- R27.17: a dagger stays close ------------------------------------------------------------------------------
        w=new Sample();s=new Sample();
        foreach(var _ in Pair("Dagger","Loadout/Dagger",null,20,w,s,false,true))yield return null;
        Ok(Flat(s.right)<Flat(w.right)-.03f && s.dagger>.3f,$"R27.17: hurt, the dagger hand is drawn in: {Flat(w.right)*100:0.0} -> {Flat(s.right)*100:0.0} cm from the chest across the body ({V(w.right)} -> {V(s.right)}; the other dagger {Flat(w.left)*100:0.0} -> {Flat(s.left)*100:0.0} cm), weight {s.dagger:0.00}");
        // ---- R27.20: shields droop during rest (and less on the move) ---------------------------------------------------
        w=new Sample();s=new Sample();
        foreach(var _ in Pair("Shield","Loadout/Wayfarer","Loadout/Ward",20,w,s,false,true))yield return null;
        var ww=new Sample();var sw=new Sample();
        foreach(var _ in Pair("ShieldWalking","Loadout/Wayfarer","Loadout/Ward",20,ww,sw,true))yield return null;
        float restDroop=w.leftY-s.leftY,walkDroop=ww.leftY-sw.leftY;
        Ok(restDroop>.03f && restDroop>walkDroop+.02f,$"R27.20: hurt and at rest, the shield arm droops {restDroop*100:0.0} cm ({s.droop:0.0} deg at the shoulder); walking only {walkDroop*100:0.0} cm (it is lifted to travel)");
        // ---- R27.21: a grimoire comes closer to the chest ---------------------------------------------------------------
        w=new Sample();s=new Sample();
        foreach(var _ in Pair("Grimoire","Loadout/Conduits/ConduitGrimoire",null,20,w,s,false,true))yield return null;
        var held=CastingContext.HandsOf(c);
        Ok(held.main && held.main.conduit==ConduitKind.Grimoire && s.book>.4f && s.right.magnitude<w.right.magnitude-.04f && s.right.z>.05f,
            $"R27.21: hurt, the Bound Grimoire is drawn in to the chest: book hand {V(w.right)} -> {V(s.right)}, {(w.right.magnitude-s.right.magnitude)*100:0.0} cm nearer, in front of it; weight {s.book:0.00}, {s.miss*100:0.0} cm off its mark (held [{held}])");
        // ---- R27.22: a staff takes some of a limping step ---------------------------------------------------------------
        var staffLimp=new Limp();var swordLimp=new Limp();
        var staffWell=new Limp();
        foreach(var _ in Limping("Loadout/Staff",staffWell,100))yield return null;
        foreach(var _ in Limping("Loadout/Staff",staffLimp))yield return null;
        foreach(var _ in Limping("Loadout/Wayfarer",swordLimp))yield return null;
        float swing=staffLimp.swingHi-staffLimp.swingLo;
        Ok(staffLimp.lowest<.05f && staffLimp.mean<staffWell.mean-.15f && staffLimp.drop<swordLimp.drop-.002f && staffLimp.bumps>2 && swing<=25,
            $"R27.22: limping near death, the staff is carried as a walking stick (its foot {staffWell.mean*100:0} cm up when healthy, {staffLimp.mean*100:0} cm limping) and set down for each hurt step ({staffLimp.tipDip*100:0.0} cm lower while the hurt leg bears weight; the swing varies only {swing:0} deg over a stride), to {staffLimp.lowest*100:0.0} cm off the ground at the deepest ({staffLimp.bumps} steps), and the pelvis drops {staffLimp.drop*100:0.0} cm over that leg against {swordLimp.drop*100:0.0} cm with a sword");
    }
    sealed class Limp{public float tipDip,drop,lowest=9,onStep,mean,swingLo=999,swingHi=-999;public int bumps;public List<float> all=new();}
    static IEnumerable Limping(string item,Limp into,int health=8)
    {
        Place();Health(100);
        foreach(var _ in Wield(item,null))yield return null;
        Place();Health(health);
        pad.MoveInput(new Vector2(0,.5f));
        foreach(var _ in Seconds(1.5f))yield return null;
        var model=c.Contact!=null?c.Contact.Model:null;
        var rends=model?model.GetComponentsInChildren<Renderer>():new Renderer[0];
        // The lower end of the held model's longest axis (its mesh, not the renderer bounds, which batch mode may leave a frame stale).
        var mesh=model?model.GetComponentInChildren<MeshFilter>():null;
        float Tip()
        {
            if(!mesh || !mesh.sharedMesh)return 9;
            var bb=mesh.sharedMesh.bounds;var e=bb.extents;
            var ax=e.x>=e.y && e.x>=e.z?Vector3.right*e.x:e.y>=e.z?Vector3.up*e.y:Vector3.forward*e.z;
            return Mathf.Min(mesh.transform.TransformPoint(bb.center+ax).y,mesh.transform.TransformPoint(bb.center-ax).y)-p.transform.position.y;
        }
        string geo="";var on=new List<float>();var off=new List<float>();var hipsOn=new List<float>();var hipsOff=new List<float>();bool was=false;
        for(float end=Time.time+4;Time.time<end;)
        {
            float b=Gait.LimpShown;into.all.Add(Tip());into.swingLo=Mathf.Min(into.swingLo,pose.StaffSwingShown);into.swingHi=Mathf.Max(into.swingHi,pose.StaffSwingShown);
            if(b>.5f){on.Add(Tip());if(Tip()<into.lowest-.005f && item.Contains("Staff")){geo=$"hand {(Bone(HumanBodyBones.RightHand).position.y-p.transform.position.y)*100:0.0} cm up, left hand {(Bone(HumanBodyBones.LeftHand).position.y-p.transform.position.y)*100:0.0} cm, staff axis {V(visual.InverseTransformDirection(model.up))} (x100), dip shown {pose.StaffDipShown*100:0.0} cm, swung {pose.StaffSwingShown:0.0} deg, foot by the posture {pose.StaffFootShown*100:0.0} cm, slid {pose.StaffSlideShown*100:0.0} cm, two-handed {c.HeldTwoHanded}";if(b>.9f)Shots("StaffStep");}into.lowest=Mathf.Min(into.lowest,Tip());hipsOn.Add(HipsHeight);if(!was)into.bumps++;was=true;}
            else if(b<.05f){off.Add(Tip());hipsOff.Add(HipsHeight);was=false;}
            yield return null;
        }
        pad.MoveInput(Vector2.zero);
        float Mean(List<float> l)=>l.Count>0?l.Average():0;
        into.tipDip=Mean(off)-Mean(on);into.onStep=Mean(on);into.mean=Mean(into.all);into.drop=Mean(hipsOff)-Mean(hipsOn);
        Note($"limping with {item} at 8% ({state.Band}): {rends.Length} renderers on the held model, lowest end of its longest axis {Mean(off)*100:0.0} cm off-step and {Mean(on)*100:0.0} cm on the hurt step; pelvis {Mean(hipsOff)*100:0.0} / {Mean(hipsOn)*100:0.0} cm; {into.bumps} hurt steps; at the deepest: {geo}");
        foreach(var _ in Rest())yield return null;
        Health(100);
        foreach(var _ in Seconds(.6f))yield return null;
    }

    // ---- R27.13: strained recovery near death -----------------------------------------------------------------------
    static IEnumerator Recovery()
    {
        foreach(var _ in Wield("Loadout/Wayfarer",null))yield return null;
        var results=new Dictionary<string,(float shown,float step,float strain,float span,string outcome)>();
        foreach(var (name,health) in new[]{("healthy",100),("near death",14)})
        {
            Place();Health(health);
            foreach(var _ in Seconds(1.6f))yield return null;
            var (stagger,secs)=react.Judge(13,0,false,Vector3.forward);
            float shown=0,stepT=0,strain=0;
            for(float end=Time.time+2.5f;Time.time<end;)
            {
                if(react.Intensity>0)shown+=Time.deltaTime;
                if(react.Stepping)stepT+=Time.deltaTime;
                strain=Mathf.Max(strain,pose.StrainShown);
                yield return null;
            }
            results[name]=(shown,stepT,strain,react.ShowSpan,react.Last.ToString());
            if(name=="near death")Ok(Mathf.Approximately(secs,HitTuning.Live.staggerSeconds) || !stagger,$"the strain is presentation only: a stagger still lasts {HitTuning.Live.staggerSeconds:0.00} s (returned {secs:0.00}, stagger {stagger})");
            Health(100);
            foreach(var _ in Seconds(1))yield return null;
        }
        var a=results["healthy"];var b=results["near death"];
        Ok(a.outcome==b.outcome && b.shown>a.shown*1.4f && b.step>a.step*1.4f && b.strain>2 && a.strain<.01f,
            $"R27.13: near death the same {b.outcome} blow is strained back from: reaction {a.shown:0.00} s -> {b.shown:0.00} s, recovery step {a.step:0.00} s -> {b.step:0.00} s, torso straining {b.strain:0.0} deg forward (healthy {a.strain:0.0})");
        // Still playable: it moves under input straight after.
        Place();Health(14);
        foreach(var _ in Seconds(1.6f))yield return null;
        react.Judge(13,0,false,Vector3.forward);
        var from=p.transform.position;
        pad.MoveInput(new Vector2(0,1));
        foreach(var _ in Seconds(.6f))yield return null;
        pad.MoveInput(Vector2.zero);
        float moved=Vector3.Distance(from,p.transform.position);
        Ok(moved>.5f,$"and it stays playable: the player walks {moved:0.00} m in the 0.6 s of the strained recovery");
        foreach(var _ in Rest())yield return null;
    }

    // ---- first person and the step strip -----------------------------------------------------------------------------
    static IEnumerator ViewRun()
    {
        foreach(var (name,main,hurt) in new[]{("Grimoire","Loadout/Conduits/ConduitGrimoire",20),("FreeHand","Loadout/Wayfarer",20),("Staff","Loadout/Staff",8)})
        {
            Place();Health(100);
            foreach(var _ in Wield(main,null))yield return null;
            Place();
            foreach(var _ in Seconds(1.2f))yield return null;
            Eye("FP_"+name+"_healthy");
            Health(hurt);
            foreach(var _ in Seconds(1.6f))yield return null;
            Eye("FP_"+name+"_hurt");
            Note($"first person {name} at {hurt}%: torso guard {pose.TorsoGuardShown:0.00} ({pose.TorsoGuardHand}), grimoire {pose.GrimoireShown:0.00}, camera pitch {p.playerCamera.transform.localEulerAngles.x:0.0}");
            if(name=="Staff")
            {
                // The hurt step itself, in first person and from the side: 8 frames from the step's start to its end.
                pad.MoveInput(new Vector2(0,.5f));
                foreach(var _ in Seconds(1.5f))yield return null;
                float last=Gait.LimpShown;
                for(float until=Time.time+4;Time.time<until && !(last<.02f && Gait.LimpShown>=.02f);){last=Gait.LimpShown;yield return null;}
                var frames=new List<Texture2D>();var fp=new List<Texture2D>();var trace=new List<string>();
                int step=0;
                for(float until=Time.time+1.2f;Time.time<until && frames.Count<8;)
                {
                    if(step%3==0)
                    {
                        float yaw=p.transform.eulerAngles.y;
                        frames.Add(Grab(null,p.transform.position+Vector3.up*.85f,yaw+90,1f));
                        fp.Add(Grab(p.playerCamera,default,999,0));
                        trace.Add($"{Gait.LimpShown:0.00}/{pose.StaffSwingShown:0}deg/{pose.StaffDipShown*100:0}cm/{pose.StaffSlideShown*100:0}cm");
                    }
                    step++;
                    yield return null;
                }
                pad.MoveInput(Vector2.zero);
                Strip(frames,"StaffStepStrip_side.png");Strip(fp,"StaffStepStrip_fp.png");
                Note("staff hurt step, 8 frames 3 game frames apart (limp weight / swing / hand dip / slide): "+string.Join("  ",trace));
                foreach(var t in frames.Concat(fp))Object.Destroy(t);
            }
            foreach(var _ in Rest())yield return null;
            Health(100);
        }
    }
    static void Eye(string name){var t=Grab(p.playerCamera,default,999,0);File.WriteAllBytes(Path.Combine(Out,name+".png"),t.EncodeToPNG());Object.Destroy(t);}
    static Texture2D Grab(Camera source,Vector3 center,float angle,float size)
    {
        var view=source;
        if(angle!=999)
        {
            view=new GameObject("Carriage view").AddComponent<Camera>();
            view.enabled=false;view.orthographic=true;view.orthographicSize=size;
            view.transform.rotation=Quaternion.Euler(3,angle,0);
            view.transform.position=center-view.transform.forward*4;
        }
        var last=RenderTexture.active;var old=view.targetTexture;
        int w=angle==999?640:320,h=angle==999?360:480;
        var target=RenderTexture.GetTemporary(w,h,24);
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
        try{view.targetTexture=target;view.Render();RenderTexture.active=target;tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();}
        finally{view.targetTexture=old;RenderTexture.active=last;RenderTexture.ReleaseTemporary(target);if(view!=source)Object.Destroy(view.gameObject);}
        return tex;
    }
    static void Strip(List<Texture2D> frames,string file)
    {
        if(frames.Count==0)return;
        int w=frames[0].width,h=frames[0].height,cols=Mathf.Min(4,frames.Count),rowsN=(frames.Count+cols-1)/cols;
        var all=new Texture2D(w*cols,h*rowsN,TextureFormat.RGB24,false);
        for(int i=0;i<frames.Count;i++)all.SetPixels(i%cols*w,(rowsN-1-i/cols)*h,w,h,frames[i].GetPixels());
        all.Apply();File.WriteAllBytes(Path.Combine(Out,file),all.EncodeToPNG());Object.Destroy(all);
    }
    static void Shots(string name)
    {
        float yaw=p.transform.eulerAngles.y;
        var mid=p.transform.position+Vector3.up*1.1f;
        Capture(name+"_front",mid,yaw+180);
        Capture(name+"_side",mid,yaw+90);
    }
    static void Capture(string name,Vector3 center,float angle)
    {
        var view=new GameObject("Carriage view").AddComponent<Camera>();
        view.enabled=false;view.orthographic=true;view.orthographicSize=.75f;
        view.transform.rotation=Quaternion.Euler(3,angle,0);
        view.transform.position=center-view.transform.forward*4;
        var last=RenderTexture.active;
        var target=RenderTexture.GetTemporary(640,640,24);
        var tex=new Texture2D(640,640,TextureFormat.RGB24,false);
        try
        {
            view.targetTexture=target;view.Render();
            RenderTexture.active=target;tex.ReadPixels(new Rect(0,0,640,640),0,0);tex.Apply();
            File.WriteAllBytes(Path.Combine(Out,name+".png"),tex.EncodeToPNG());
        }
        finally{RenderTexture.active=last;RenderTexture.ReleaseTemporary(target);Object.Destroy(tex);Object.Destroy(view.gameObject);}
    }
}
