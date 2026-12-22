using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

// RigCheck, the ninth pass (RigCheck.Nine): the ledger rows that had no trial of their own.
//   R2.11  one writer per bone: what is written to the body after its pose is finished, frame by frame.
//   R2.12  a grip that cannot be reached: the weapon comes back, the arm is not lengthened.
//   R5.6   the first-person arms against the centre of the view (the thing aimed at).
//   R5.9   the first-person arms against the body: the same strike, cast, blow and recovery, frame for frame.
//   R5.12  an execution from the front and from the side.
//   R6.1   the parts of a strike: wind back, feet, weight, hips before shoulders before the hand, carry through, return.
public static partial class RigCheck
{
    static IEnumerator NineRun()
    {
        CharacterSkills.UseStore("Dungeon.Character.Skills.Test.Rig");   // the trial's own record, not the character's
        foreach(var a in AbilityLibrary.All)if(a.unavailable==null)CharacterSkills.Learn(a.id,out _);
        AbilityCaster.AnyScene=true;
        {var run=WritersRun();while(run.MoveNext())yield return null;}
        {var run=JointRun();while(run.MoveNext())yield return null;}
        {var run=UnreachableRun();while(run.MoveNext())yield return null;}
        {var run=JoinedCastRun();while(run.MoveNext())yield return null;}
        {var run=EyeRun();while(run.MoveNext())yield return null;}
        {var run=ExecutionShotsRun();while(run.MoveNext())yield return null;}
        {var run=PhasesRun();while(run.MoveNext())yield return null;}
        foreach(var _ in Wield(null,null))yield return null;
        Place();
    }
    static AbilityDefinition SpellOf(string profile)=>AbilityLibrary.All.Where(a=>a.unavailable==null && a.resource==AbilityResource.Mana && DungeonGait.CastBody.For(a).name==profile).OrderByDescending(a=>a.castTime).FirstOrDefault();

    // ---- R2.11 ---------------------------------------------------------------------------------------------------
    static IEnumerator WritersRun()
    {
        var all=bone.Values.Where(t=>t).Distinct().ToArray();
        var rot=new Quaternion[all.Length];var pos=new Vector3[all.Length];
        int posedFrame=-1,posedTimes=0,most=0,frames=0;bool have=false;
        Action<DungeonGait> hook=g=>
        {
            if(g!=Gait)return;
            if(Time.frameCount==posedFrame)posedTimes++;else{posedFrame=Time.frameCount;posedTimes=1;}
            most=Mathf.Max(most,posedTimes);
            for(int i=0;i<all.Length;i++){rot[i]=all[i].localRotation;pos[i]=all[i].localPosition;}
            have=true;
        };
        DungeonGait.PoseFinished+=hook;
        // JointFollow (order 10910) turns the collarbones with the arms and sets its helper bones after every pose. It is a declared
        // layer with a trial of its own (JointRun), so it is held still here: this trial is about everything else.
        JointFollow.Still=true;
        var late=new Dictionary<string,Dictionary<string,float>>();
        var counted=new Dictionary<string,int>();
        var posture=p.GetComponentInChildren<InjuryPosture>();
        float quiet=0;int quietFrames=0,quietLate=0;
        string now="";
        void Look()
        {
            if(!have)return;
            have=false;frames++;
            if(!late.ContainsKey(now)){late[now]=new();counted[now]=0;}
            counted[now]++;
            bool layer=posture && (Mathf.Abs(posture.Pitch)>.01f || Mathf.Abs(posture.Roll)>.01f || Mathf.Abs(posture.HitTwist)>.01f || posture.Shrug>.01f);
            int changed=0;
            for(int i=0;i<all.Length;i++)
            {
                float d=Quaternion.Angle(rot[i],all[i].localRotation);float m=(pos[i]-all[i].localPosition).magnitude;
                if(d<.02f && m<1e-4f)continue;
                changed++;
                late[now][all[i].name]=Mathf.Max(late[now].TryGetValue(all[i].name,out float w)?w:0,Mathf.Max(d,m*1000));
            }
            if(!layer){quietFrames++;if(changed>0){quietLate++;quiet=Mathf.Max(quiet,changed);}}
        }
        IEnumerable For(float s){for(float end=Time.time+s;Time.time<end;){Look();yield return null;}}
        IEnumerable While(Func<bool> live,float most_=4){for(float end=Time.time+most_;Time.time<end && live();){Look();yield return null;}}
        var caster=c.GetComponent<AbilityCaster>();
        try
        {
            Place();
            foreach(var _ in Wield("Loadout/Wayfarer","Loadout/Torch"))yield return null;
            now="standing";foreach(var _ in For(1))yield return null;
            now="running";pad.MoveInput(Vector2.up);pad.SprintInput(true);foreach(var _ in For(1.2f))yield return null;
            foreach(var _ in Rest())yield return null;foreach(var _ in Seconds(.5f))yield return null;
            now="a strike";if(c.Request(true)){yield return null;foreach(var _ in While(()=>c.Attack!=null))yield return null;}
            foreach(var _ in Rest())yield return null;
            now="a guard";c.SetGuardInput(true);foreach(var _ in For(.8f))yield return null;c.SetGuardInput(false);
            foreach(var _ in Rest())yield return null;
            foreach(var _ in Wield("Loadout/Staff",null))yield return null;
            foreach(var school in new[]{"Fire","Divine","Earth"})
            {
                var a=SpellOf(school);if(a==null)continue;
                caster.ResetCooldowns();c.RefillReserves();
                foreach(var _ in Seconds(.4f))yield return null;
                now="a "+school+" cast";
                if(!caster.CastFor(a)){Note($"writers: {a.id} refused ({caster.LastResult})");continue;}
                foreach(var _ in For(.2f))yield return null;
                foreach(var _ in While(()=>caster.Pending!=null || Gait.SchoolArms!=null && Gait.SchoolArms.Weight>0,5))yield return null;
                foreach(var _ in Rest())yield return null;
            }
            foreach(var _ in Wield("Loadout/Greatsword",null))yield return null;
            now="a two-handed strike";if(c.Request(false)){yield return null;foreach(var _ in While(()=>c.Attack!=null))yield return null;}
            foreach(var _ in Rest())yield return null;
            // Hurt: the injured carriage is a second, declared layer on the torso and shoulders (InjuryPosture, order 100).
            foreach(var _ in Wield("Loadout/Wayfarer",null))yield return null;
            var state=InjuryState.Of(c);
            bool was=hp.Invulnerable;hp.Invulnerable=false;
            int take=Mathf.RoundToInt(hp.CurrentHealth-hp.maxHealth*.12f);
            if(take>0)hp.TakeDamage(take);
            state.Settle();
            now="hurt, walking";pad.MoveInput(new Vector2(0,.5f));foreach(var _ in For(1.6f))yield return null;
            foreach(var _ in Rest())yield return null;
            hp.RestoreFullHealth();state.Settle();hp.Invulnerable=was;
            foreach(var _ in Seconds(1))yield return null;
        }
        finally{DungeonGait.PoseFinished-=hook;JointFollow.Still=false;}
        // The bones InjuryPosture declares as its own layer: the torso it pitches and rolls, the shoulders it lifts, and
        // the arms it carries with a blow.
        bool Declared(string n)=>n.Contains("Spine") || n.Contains("Chest") || n.Contains("Shoulder") || n.EndsWith("UpperArm") || n.EndsWith("LowerArm") || n.EndsWith("Hand");
        var stray=new List<string>();
        foreach(var kv in late.OrderBy(k=>k.Key))
        {
            Note($"writers {kv.Key}: {counted[kv.Key]} frames; written after the pose was finished: {(kv.Value.Count==0?"nothing":string.Join(", ",kv.Value.OrderByDescending(v=>v.Value).Select(v=>$"{v.Key} {v.Value:F2}")))}");
            foreach(var v in kv.Value)if(!Declared(v.Key))stray.Add(kv.Key+": "+v.Key);
        }
        Ok(most==1 && frames>300,$"the body's pose is finished once a frame, never twice ({frames} frames through {late.Count} actions; most in one frame {most})");
        Ok(quietFrames>100 && quietLate==0,$"one writer per bone (R2.11): in {quietFrames} frames with no injured carriage or blow laid over, nothing writes a bone after the pose is finished ({quietLate} frames with a late write{(quietLate>0?$", up to {quiet:F0} bones":"")})");
        Ok(stray.Count==0,$"what is written after the pose is the injured carriage alone, on the torso, shoulders and arms it declares, and no finger, leg, hip, neck or head ({(stray.Count==0?"no other bone":string.Join("; ",stray.Take(8)))})");
    }

    // ---- the joints' own layer -----------------------------------------------------------------------------------
    // JointFollow lifts the collarbones with the arms and turns the helper bones at the shoulders, elbows, hips and knees.
    // What it must not do is move a hand: a grip, an aim or a contact worked out before it must still hold after it.
    static IEnumerator JointRun()
    {
        var follow=visual.GetComponent<JointFollow>();
        Ok(follow && follow.Helpers==10,$"the body carries the layer that keeps its joints full, with {(follow?follow.Helpers:0)} of its 10 helper bones");
        if(!follow)yield break;
        float shift=0,turn=0,lift=0;int frames=0;
        IEnumerable While(Func<bool> live,float most=4)
        {
            for(float end=Time.time+most;Time.time<end && live();)
            {
                yield return null;frames++;
                shift=Mathf.Max(shift,follow.HandShift);turn=Mathf.Max(turn,follow.HandTurn);lift=Mathf.Max(lift,follow.Lifted);
            }
        }
        Place();
        foreach(var path in new[]{"Loadout/Wayfarer","Loadout/Greatsword","Loadout/Staff"})
        {
            foreach(var _ in Wield(path,null))yield return null;
            foreach(var heavy in new[]{false,true})
            {
                if(c.Request(heavy)){yield return null;foreach(var _ in While(()=>c.Attack!=null))yield return null;}
                foreach(var _ in Rest())yield return null;
            }
            c.SetGuardInput(true);foreach(var _ in While(()=>true,.8f))yield return null;c.SetGuardInput(false);
            foreach(var _ in Rest())yield return null;
        }
        foreach(var _ in Wield(null,null))yield return null;
        Ok(frames>60 && lift>4 && shift<.001f && turn<.2f,$"through strikes and guards with three weapons ({frames} frames) the collarbones go with the arms (up to {lift:F1} degrees) and no hand is moved by it ({shift*1000:F2} mm, {turn:F2} degrees at most)");
    }

    // ---- R2.12 ---------------------------------------------------------------------------------------------------
    static IEnumerator UnreachableRun()
    {
        float Arm(string s)=>Vector3.Distance(B(s+"UpperArm").position,B(s+"LowerArm").position)+Vector3.Distance(B(s+"LowerArm").position,B(s+"Hand").position);
        float Out(string s)=>Vector3.Distance(B(s+"UpperArm").position,B(s+"Hand").position)/Arm(s);
        float Elbow(string s)=>Vector3.Angle(B(s+"UpperArm").position-B(s+"LowerArm").position,B(s+"Hand").position-B(s+"LowerArm").position);
        Place();
        foreach(var _ in Wield(null,null))yield return null;
        foreach(var _ in Wield("Loadout/Greatsword",null))yield return null;
        var grip=HandGrip.Of(c);
        if(!c.HeldTwoHanded && grip){grip.Request(HandGrip.Hand.Main);for(float end=Time.time+3;Time.time<end && (grip.Busy || !c.HeldTwoHanded);)yield return null;}
        foreach(var _ in Seconds(1.2f))yield return null;
        var g=WeaponHold.For(c);var hold=c.GetComponent<WeaponHold>();var haft=c.Contact!=null?c.Contact.Model:null;
        if(g==null || !hold || !haft){Note($"unreachable: grip {(g!=null)}, hold {(bool)hold}, weapon {(bool)haft}, two-handed {c.HeldTwoHanded}");Ok(false,"an unreachable grip: nothing to measure");yield break;}
        float armL=Arm("Left"),armR=Arm("Right");
        var inHand=B("RightHand").InverseTransformPoint(haft.position);
        float gap0=hold.OffGap,out0=Mathf.Max(Out("Left"),Out("Right"));
        var stanceWas=g.stance;var guardWas=g.guard;
        foreach(var (label,push) in new[]{("ahead",new Vector3(0,0,1.6f)),("overhead",new Vector3(0,1.5f,.3f)),("out to the side",new Vector3(1.5f,0,.2f))})
        {
            var far=stanceWas.Select(k=>new WeaponHold.Key(k.t,k.mid.x+push.x,k.mid.y+push.y,k.mid.z+push.z,k.dir.x,k.dir.y,k.dir.z,k.r,k.l)).ToArray();
            float most=0,wanted=0,stretch=0,shift=0,gap=0,straight=0,miss=0;
            try
            {
                g.stance=far;g.guard=far;
                for(float end=Time.time+1.2f;Time.time<end;)
                {
                    yield return null;
                    most=Mathf.Max(most,Mathf.Max(Out("Left"),Out("Right")));
                    wanted=Mathf.Max(wanted,Vector3.Distance(hold.WantedGrip,B("RightUpperArm").position)/armR);
                    stretch=Mathf.Max(stretch,Mathf.Max(Mathf.Abs(Arm("Left")-armL),Mathf.Abs(Arm("Right")-armR)));
                    shift=Mathf.Max(shift,Vector3.Distance(B("RightHand").InverseTransformPoint(haft.position),inHand));
                    gap=Mathf.Max(gap,hold.OffGap);straight=Mathf.Max(straight,Mathf.Max(Elbow("Left"),Elbow("Right")));miss=Mathf.Max(miss,hold.Reached);
                }
                if(label=="ahead")Shots("Nine_Unreachable",false);
            }
            finally{g.stance=stanceWas;g.guard=guardWas;}
            Note($"unreachable {label}: the grip is asked {wanted:F2} arm lengths from the shoulder; the wrists go to {most:F3} of their arms at most (elbows {straight:F0} deg at the straightest); arm lengths change {stretch*1000:F3} mm; the weapon moves {shift*1000:F1} mm in the hand; the second hand is {gap*100:F1} cm from its place on the haft (was {gap0*100:F1}); short of the asked grip by {miss:F2} m");
            Ok(wanted>1.3f && most<=1.0005f && stretch<.0002f && shift<.004f && gap<gap0+.03f,
                $"a two-handed grip asked {wanted:F1} arm lengths away {label} (R2.12): the weapon and both hands come back within reach instead (wrists at {most:F2} of the arm, no bone longer by more than {stretch*1000:F2} mm), the weapon stays in the hand ({shift*1000:F1} mm) and the second hand on the haft ({gap*100:F1} cm)");
            foreach(var _ in Seconds(.5f))yield return null;
        }
        // The cast arms: a hand sent where it cannot go.
        var arms=Gait.SchoolArms;
        if(arms==null){Ok(false,"the cast arms: none to measure");yield break;}
        yield return null;
        float worst=0,longest=0,elbow=0;
        foreach(var to in new[]{new Vector3(0,0,3),new Vector3(0,3,0),new Vector3(-2,1,2),new Vector3(0,-3,1)})
            for(int side=0;side<2;side++)
            {
                string s=side==0?"Left":"Right";float before=Arm(s);
                float got=arms.ReachFor(side,B(s+"UpperArm").position+p.transform.rotation*to);
                worst=Mathf.Max(worst,got);longest=Mathf.Max(longest,Mathf.Abs(Arm(s)-before));elbow=Mathf.Max(elbow,Elbow(s));
            }
        Ok(worst>0 && worst<=.99f && longest<.0002f && elbow<179,$"a casting hand sent 3 m off in four directions stops at {worst:F3} of the arm's length (elbow {elbow:F0} deg, never locked straight); no bone is longer ({longest*1000:F3} mm)");
        yield return null;
        Intact("after the unreachable grips");
    }

    // ---- a cast with both hands on one conduit ---------------------------------------------------------------------
    static IEnumerator JoinedCastRun()
    {
        Place();
        foreach(var _ in Wield(null,null))yield return null;
        foreach(var _ in Wield("Loadout/Conduits/ConduitGreatstaff",null))yield return null;
        var grip=HandGrip.Of(c);
        if(!c.HeldTwoHanded && grip){grip.Request(HandGrip.Hand.Main);for(float end=Time.time+3;Time.time<end && (grip.Busy || !c.HeldTwoHanded);)yield return null;}
        foreach(var _ in Seconds(1.2f))yield return null;
        var haft=c.Contact!=null?c.Contact.Model:null;var caster=c.GetComponent<AbilityCaster>();
        if(!haft || !c.HeldTwoHanded){Note($"joined cast: weapon {(bool)haft}, two-handed {c.HeldTwoHanded}");Ok(false,"a cast with both hands on a greatstaff: nothing to measure");yield break;}
        float Off(string s)=>Vector3.Cross(haft.up,B(s+"Hand").position-haft.position).magnitude;
        float Apart()=>Vector3.Distance(B("LeftHand").position,B("RightHand").position);
        float off0=Off("Left"),apart0=Apart();
        var told=new List<string>();float worstOff=0,worstApart=0,least=9;int cast=0;
        foreach(var school in new[]{"Fire","Lightning","Divine","Earth","Wind","Arcane"})
        {
            var a=SpellOf(school);if(a==null)continue;
            caster.ResetCooldowns();c.RefillReserves();
            foreach(var _ in Rest())yield return null;
            foreach(var _ in Seconds(.6f))yield return null;
            var hand0=visual.InverseTransformPoint(B("RightHand").position);
            if(!caster.CastFor(a)){Note($"joined cast {school}: {a.id} refused ({caster.LastResult})");continue;}
            yield return null;
            float off=0,apart=0,travel=0;bool shot=false;float t0=Time.time;float asked=0,miss=0,carried=0;int kept=0,frames=0,two=0,joinedFrames=0;
            while((caster.Pending!=null || Gait.SchoolArms!=null && Gait.SchoolArms.Weight>0) && Time.time<t0+6)
            {
                off=Mathf.Max(off,Off("Left"));apart=Mathf.Max(apart,Mathf.Abs(Apart()-apart0));
                travel=Mathf.Max(travel,(visual.InverseTransformPoint(B("RightHand").position)-hand0).magnitude);
                frames++;if(Gait.SchoolArms!=null)carried=Mathf.Max(carried,Gait.SchoolArms.Carried);if(c.HeldTwoHanded)two++;if(WeaponHold.Joined(c))joinedFrames++;
                if(Gait.SchoolArms!=null && Gait.SchoolArms.HoldFrame>=Time.frameCount-1){kept++;asked=Mathf.Max(asked,Gait.SchoolArms.HoldAsked);miss=Mathf.Max(miss,Gait.SchoolArms.HoldMiss);}
                if(!shot && Gait.SchoolArms!=null && Gait.SchoolArms.Released && Gait.SchoolArms.Along>.5f){shot=true;Shots("Nine_Joined_"+school,false);}
                yield return null;
            }
            cast++;worstOff=Mathf.Max(worstOff,off);worstApart=Mathf.Max(worstApart,apart);least=Mathf.Min(least,travel);
            told.Add($"{school} {off*100:F1} cm from the shaft, spacing {apart*100:F1} cm, the staff hand travels {travel*100:F0} cm (the pair is carried {carried*100:F0} cm from its hold; held in both hands {two} of {frames} frames, joined {joinedFrames}; the hold was kept in {kept}, its place at most {asked:F2} arm lengths from the shoulder, missed by {miss*100:F1} cm)");
        }
        Note($"joined cast (greatstaff in both hands; second hand {off0*100:F1} cm from the shaft's line at rest, hands {apart0*100:F1} cm apart): {string.Join("; ",told)}");
        Ok(cast>=6 && worstOff<off0+.015f && worstApart<.02f && least>.08f,$"a cast with both hands on a greatstaff keeps the hold in {cast} schools: the second hand stays on the shaft ({worstOff*100:F1} cm from its line at most, {off0*100:F1} at rest), the hands keep their spacing (changes {worstApart*100:F1} cm at most), and the gesture is still made (the staff hand travels {least*100:F0} cm or more)");
        foreach(var _ in Rest())yield return null;
    }

    // ---- R5.6 and R5.9 -------------------------------------------------------------------------------------------
    sealed class EyeRow
    {
        public string name;
        public float together,best,fastBody,fastEye,armClear=9,bladeCover,armCover,lag,rms,match,blowBody=-1,blowEye=-1,blowAt=-1,endBody,endEye,peakBody,peakEye;
        public int frames,mismatch,alone,fast,fastAlone,parked,travelling;
        public float pathBody,pathEye,wideBody,wideEye;
        public float coverFrom=9,coverTo=-1;
    }
    static IEnumerator EyeRun()
    {
        var cam=p.playerCamera;
        var vm=UnityEngine.Object.FindFirstObjectByType<FirstPersonViewModel>();
        if(!vm){Ok(false,"the first-person arms: none in the scene");yield break;}
        const BindingFlags hidden=BindingFlags.NonPublic|BindingFlags.Instance;
        Transform[] Field(string n)=>typeof(FirstPersonViewModel).GetField(n,hidden)?.GetValue(vm) as Transform[];
        Transform One(string n)=>typeof(FirstPersonViewModel).GetField(n,hidden)?.GetValue(vm) as Transform;
        Place();
        foreach(var _ in Wield(null,null))yield return null;
        foreach(var _ in Seconds(.6f))yield return null;
        var source=Field("source");var proxy=Field("proxy");
        if(source==null || proxy==null){Ok(false,"the first-person arms: not bound");yield break;}
        Transform P(Transform body){int i=Array.IndexOf(source,body);return i>=0?proxy[i]:null;}
        float aspect=cam.aspect,tan=Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad);
        // How far a thing of radius r is from the centre of the view, in heights of the picture; under zero it covers it.
        float Clear(Vector3 w,float r)
        {
            var v=cam.WorldToViewportPoint(w);if(v.z<=.03f)return 9;
            float d=Mathf.Sqrt(Mathf.Pow((v.x-.5f)*aspect,2)+Mathf.Pow(v.y-.5f,2));
            return d-r/(2*v.z*tan);
        }
        // The aim: the reticle and the middle of what it is on (a disc 0.03 of the picture's height in radius).
        const float aim=.03f;
        float ArmClear()
        {
            float best=9;
            foreach(var s in new[]{"Left","Right"})
            {
                Transform e=P(B(s+"LowerArm")),w=P(B(s+"Hand"));if(!e || !w)continue;
                float k=w.lossyScale.x/Mathf.Max(1e-4f,B(s+"Hand").lossyScale.x);
                for(int i=0;i<=6;i++)best=Mathf.Min(best,Clear(Vector3.Lerp(e.position,w.position,i/6f),.04f*k));
                for(int i=0;i<source.Length;i++)
                {
                    if(!source[i] || !proxy[i] || !source[i].IsChildOf(B(s+"Hand")))continue;
                    best=Mathf.Min(best,Clear(proxy[i].position,(source[i]==B(s+"Hand")?.034f:.012f)*k));
                }
            }
            return best;
        }
        float BladeClear()
        {
            var replica=One("replica");if(!replica || !replica.gameObject.activeInHierarchy)return 9;
            float lo=0,hi=0;var up=replica.up;
            foreach(var r in replica.GetComponentsInChildren<Renderer>())
            {
                var b=r.bounds;
                for(int i=0;i<8;i++){float s=Vector3.Dot(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1))-replica.position,up);lo=Mathf.Min(lo,s);hi=Mathf.Max(hi,s);}
            }
            float best=9;
            for(int i=0;i<=14;i++)best=Mathf.Min(best,Clear(replica.position+up*Mathf.Lerp(lo,hi,i/14f),.012f));
            return best;
        }
        var mark=UnityEngine.Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/Scavenger").prefab,arena+Vector3.forward*1.5f,Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
        yield return null;yield return null;
        mark.enabled=false;mark.Life.ConfigureState(50000,50000,false);
        var caster=c.GetComponent<AbilityCaster>();
        var rows=new List<EyeRow>();
        var cases=new (string name,string main,bool heavy,string school)[]{
            ("fists, light",null,false,null),("fists, heavy",null,true,null),("sword, light","Loadout/Wayfarer",false,null),("sword, heavy","Loadout/Wayfarer",true,null),
            ("warhammer, light","Loadout/Warhammer",false,null),("greatsword, light","Loadout/Greatsword",false,null),
            ("Fire cast","Loadout/Staff",false,"Fire"),("Ice cast","Loadout/Staff",false,"Ice"),("Divine cast","Loadout/Staff",false,"Divine"),("Earth cast","Loadout/Staff",false,"Earth"),
            ("Defence cast","Loadout/Staff",false,"Defence"),("Wind cast","Loadout/Staff",false,"Wind"),("Lightning cast","Loadout/Staff",false,"Lightning")};
        string held="-";
        foreach(var k in cases)
        {
            if(k.main!=held){foreach(var _ in Wield(null,null))yield return null;foreach(var _ in Wield(k.main,null))yield return null;held=k.main;}
            Place();
            mark.transform.SetPositionAndRotation(arena+Vector3.forward*(mark.Size+(c.Weapon?c.Weapon.reach:.9f)*.6f),Quaternion.Euler(0,180,0));Physics.SyncTransforms();
            mark.Life.ConfigureState(50000,50000,false);
            caster.ResetCooldowns();c.RefillReserves();
            foreach(var _ in Rest())yield return null;
            foreach(var _ in Seconds(.8f))yield return null;
            var row=new EyeRow{name=k.name};
            // The lead hand: the weapon hand for a strike, the hand that casts for a spell.
            AttackDefinition a=null;AbilityDefinition spell=null;
            if(k.school==null){if(!c.Request(k.heavy)){Note($"eye {k.name}: refused");continue;}yield return null;a=c.Attack;if(a==null)continue;}
            else{spell=SpellOf(k.school);if(spell==null || !caster.CastFor(spell)){Note($"eye {k.name}: refused ({caster.LastResult})");continue;}yield return null;}
            string side=k.school!=null && Gait.SchoolArms!=null && Gait.SchoolArms.Side==0?"Left":"Right";
            Transform hb=B(side+"Hand"),he=P(hb);
            var body=new List<Vector3>();var eye=new List<Vector3>();var prog=new List<float>();
            int life=mark.Life.CurrentHealth;int blow=-1,release=-1;bool shot=false;
            float t0=Time.time;
            Func<bool> live=k.school==null?()=>c.Attack==a:()=>caster.Pending!=null || Gait.SchoolArms!=null && Gait.SchoolArms.Weight>0;
            while(live() && Time.time<t0+6)
            {
                body.Add(cam.transform.InverseTransformPoint(hb.position));eye.Add(cam.transform.InverseTransformPoint(he.position));
                float pr=k.school==null?c.Progress:Gait.SchoolArms.Released?1+Gait.SchoolArms.Along:0;prog.Add(pr);
                float arm=ArmClear(),blade=BladeClear();
                row.frames++;row.armClear=Mathf.Min(row.armClear,arm);
                if(arm<aim)row.armCover++;
                if(blade<aim){row.bladeCover++;row.coverFrom=Mathf.Min(row.coverFrom,pr);row.coverTo=Mathf.Max(row.coverTo,pr);}
                var haft=c.Contact!=null?c.Contact.Model:null;var replica=One("replica");
                if((haft && haft.gameObject.activeInHierarchy)!=(replica && replica.gameObject.activeInHierarchy))row.mismatch++;
                if(blow<0 && mark.Life.CurrentHealth<life)blow=body.Count-1;
                if(release<0 && k.school!=null && Gait.SchoolArms.Released)release=body.Count-1;
                if(!shot && (k.school==null?c.Progress>=(a.active.x+a.active.y)*.5f:Gait.SchoolArms.Released && Gait.SchoolArms.Along>.5f)){shot=true;CombatLabCheck.Capture(cam,"Rig/Eye_"+k.name.Replace(", ","_").Replace(" ","_"),p.transform.position,999);}
                yield return null;
            }
            int n=body.Count;if(n<8){Note($"eye {k.name}: {n} frames only");continue;}
            // Each hand's travel from where it began, as a share of its furthest: the same curve if the two are one motion.
            float Wide(List<Vector3> at){float w=0;for(int i=0;i<at.Count;i++)for(int j=i+1;j<at.Count;j++)w=Mathf.Max(w,(at[i]-at[j]).magnitude);return w;}
            float[] Travel(List<Vector3> at){float top=at.Max(v=>(v-at[0]).magnitude);return at.Select(v=>(v-at[0]).magnitude/Mathf.Max(1e-4f,top)).ToArray();}
            float[] Speed(List<Vector3> at){var s=new float[at.Count];for(int i=1;i<at.Count;i++)s[i]=(at[i]-at[i-1]).magnitude;return s;}
            var tb=Travel(body);var te=Travel(eye);var sb=Speed(body);var se=Speed(eye);
            float Match(int shift)
            {
                float ab=0,aa=0,bb=0;float ma=sb.Average(),mb=se.Average();
                for(int i=0;i<n;i++){int j=i+shift;if(j<0 || j>=n)continue;ab+=(sb[i]-ma)*(se[j]-mb);aa+=(sb[i]-ma)*(sb[i]-ma);bb+=(se[j]-mb)*(se[j]-mb);}
                return ab/Mathf.Sqrt(Mathf.Max(1e-12f,aa*bb));
            }
            int bestShift=0;float best=-2;
            for(int s=-8;s<=8;s++){float m=Match(s);if(m>best){best=m;bestShift=s;}}
            row.lag=bestShift;row.match=Match(0);row.best=best;
            int w0=k.school==null?0:Mathf.Max(0,release-2);
            int fb=w0,fe=w0;for(int i=w0;i<n;i++){if(sb[i]>sb[fb])fb=i;if(se[i]>se[fe])fe=i;}
            row.fastBody=fb;row.fastEye=fe;
            row.together=Enumerable.Range(Mathf.Max(0,fe-1),Mathf.Min(3,n-Mathf.Max(0,fe-1))).Max(i=>sb[i])/Mathf.Max(1e-5f,sb[fb]);
            // Lag would show as the eye's hand moving while the body's is still, or making its fast moves while the
            // body's is not moving: counted frame by frame.
            float topB=sb.Max(),topE=se.Max();
            for(int i=2;i<n-2;i++)
            {
                float near=Mathf.Max(Mathf.Max(sb[i-2],sb[i-1]),Mathf.Max(sb[i],Mathf.Max(sb[i+1],sb[i+2])));
                if(near<.1f*topB && se[i]>Mathf.Max(.3f*topE,.008f)){row.alone++;Note($"eye {k.name}: the view's hand moves alone at frame {i}: body {near*100:F2} cm of {topB*100:F1}, eye {se[i]*100:F2} of {topE*100:F1}");}
                if(se[i]>Mathf.Max(.6f*topE,.015f)){row.fast++;if(Mathf.Max(sb[i-1],Mathf.Max(sb[i],sb[i+1]))<.2f*topB){row.fastAlone++;Note($"eye {k.name}: the view's hand is fast alone at frame {i}: body {Mathf.Max(sb[i-1],Mathf.Max(sb[i],sb[i+1]))*100:F2} cm of {topB*100:F1}, eye {se[i]*100:F2} of {topE*100:F1}");}}
            }
            // Extent: how much of the body's hand's path the eye's hand covers, and how often it sits still while
            // the body's is travelling (3 cm a frame or more against under 3 mm).
            row.pathBody=sb.Sum();row.pathEye=se.Sum();row.wideBody=Wide(body);row.wideEye=Wide(eye);
            for(int i=1;i<n;i++)if(sb[i]>=.03f){row.travelling++;if(se[i]<.003f)row.parked++;}
            row.rms=Mathf.Sqrt(Enumerable.Range(0,n).Average(i=>(tb[i]-te[i])*(tb[i]-te[i])));
            int at=blow>=0?blow:release;
            if(at>=0){row.blowBody=tb[at];row.blowEye=te[at];row.blowAt=prog[at];}
            row.endBody=tb[n-1];row.endEye=te[n-1];
            row.peakBody=Array.IndexOf(tb,tb.Max());row.peakEye=Array.IndexOf(te,te.Max());
            row.armCover/=n;row.bladeCover/=n;
            rows.Add(row);
            Note($"eye {k.name} hand's distance from where it began, by frame, as a share of its furthest, body then eye: {string.Join(" ",tb.Select(v=>(v*100).ToString("F0")))} | {string.Join(" ",te.Select(v=>(v*100).ToString("F0")))} (furthest from its start: body {body.Max(v=>(v-body[0]).magnitude)*100:F0} cm, eye {eye.Max(v=>(v-eye[0]).magnitude)*100:F0} cm; widest apart any two frames: body {Wide(body)*100:F0} cm, eye {Wide(eye)*100:F0} cm; eye's hand in the camera's frame at the start, the release and its furthest: {eye[0]*100:F0} {eye[Mathf.Clamp(at,0,n-1)]*100:F0} {eye[Array.IndexOf(te,te.Max())]*100:F0})");
            Note($"eye {k.name} hand speed by frame, cm a frame, body then eye (blow or release at frame {at}): {string.Join(" ",sb.Select(v=>(v*100).ToString("F0")))} | {string.Join(" ",se.Select(v=>(v*100).ToString("F0")))}");
            Note($"eye {k.name}: {n} frames; arms nearest the aim {row.armClear:F3} of the picture's height (cover it {row.armCover:P0} of the time); the weapon crosses it {row.bladeCover:P0} of the time{(row.bladeCover>0?$" (from {row.coverFrom:F2} to {row.coverTo:F2} of the action)":"")}; "+
                $"hand speed, eye against body: match {row.match:F2} with no shift, best at {row.lag:+0;-0;0} frames ({best:F2}); travel curves differ {row.rms:F2} rms; furthest at frame {row.peakBody:F0} (body) and {row.peakEye:F0} (eye), fastest{(k.school!=null?" after the release":"")} at frame {row.fastBody:F0} and {row.fastEye:F0}; the eye's hand moves while the body's is still in {row.alone} frames, and {row.fastAlone} of its {row.fast} fast frames fall where the body's is not moving; "+
                (at>=0?$"at the {(blow>=0?"blow":"release")} ({row.blowAt:F2}) the body's hand is at {row.blowBody:F2} of its travel and the eye's at {row.blowEye:F2}; ":"no blow landed; ")+
                $"at the end {row.endBody:F2} and {row.endEye:F2}; the eye's hand covers {row.pathEye*100:F0} cm against the body's {row.pathBody*100:F0} ({row.pathEye/Mathf.Max(1e-4f,row.pathBody):F2}) and is still in {row.parked} of the {row.travelling} frames in which the body's travels; weapon shown in one view and not the other {row.mismatch} frames");
            foreach(var _ in Rest())yield return null;
        }
        UnityEngine.Object.Destroy(mark.gameObject);
        foreach(var _ in Seconds(.3f))yield return null;
        if(rows.Count==0){Ok(false,"the first-person arms: nothing measured");yield break;}
        var strikes=rows.Where(r=>!r.name.EndsWith("cast")).ToList();var casts=rows.Where(r=>r.name.EndsWith("cast")).ToList();
        var nearest=rows.OrderBy(r=>r.armClear).First();
        Ok(rows.Count>=12 && rows.All(r=>r.armCover==0),$"the first-person arms never cover the aim (R5.6): through {strikes.Count} strikes and {casts.Count} casts no forearm, hand or finger comes within {aim:F2} of the picture's height of its centre (nearest {nearest.armClear:F3}: {nearest.name})");
        // Extent: a school's gesture made with a staff in the hand is seen for what it is, as much of it as of a strike.
        if(casts.Count>0 && strikes.Count>0)
        {
            // From end to end: the widest any two frames of the hand are apart, in the view against on the body.
            // (The length of the path counts a hand that trembles in place as one that travels.)
            float Share(EyeRow r)=>r.wideEye/Mathf.Max(1e-4f,r.wideBody);
            // A guard held (Defence) is raised where the staff already is in the view: it has less far to go there.
            bool Held(EyeRow r)=>r.name.StartsWith("Defence");
            var travel=casts.Where(r=>!Held(r)).ToList();var guards=casts.Where(Held).ToList();
            var least=travel.OrderBy(Share).First();
            Ok(travel.Count>=5 && travel.All(r=>Share(r)>=.27f) && guards.All(r=>Share(r)>=.15f),$"a school's gesture with a staff in the hand is seen in the first-person view for what it is: from end to end the hand in the view goes at least {Share(least):F2} as far as the body's ({least.name}; {string.Join(", ",casts.Select(r=>$"{r.name} {r.wideEye*100:F0} of {r.wideBody*100:F0} cm, {Share(r):F2}"))}), where a strike shows {strikes.Min(Share):F2} to {strikes.Max(Share):F2} of its own");
        }
        if(strikes.Count>0)
        {
            var longest=strikes.OrderByDescending(r=>r.bladeCover).First();
            Ok(rows.All(r=>r.bladeCover<.34f),$"a weapon passes over the aim only as it cuts through it: at most {longest.bladeCover:P0} of a strike ({longest.name}, from {longest.coverFrom:F2} to {longest.coverTo:F2} of it), and a held staff's shaft crosses it for at most {(casts.Count>0?casts.Max(r=>r.bladeCover):0):P0} of a cast ({(casts.Count>0?casts.OrderByDescending(r=>r.bladeCover).First().name:"-")})");
        }
        var loosest=strikes.OrderBy(r=>r.match).FirstOrDefault();
        Ok(strikes.Count>=6 && strikes.All(r=>Mathf.Abs(r.lag)<=1 && r.match>.5f && r.together>=.7f),$"both views share one timing (R5.9): in {strikes.Count} strikes the first-person hand is at its fastest while the body's is at its own (frames {string.Join(", ",strikes.Select(r=>$"{r.fastEye:F0}/{r.fastBody:F0}"))}; the body's hand is then at {strikes.Min(r=>r.together):P0} of its fastest or more) and their speeds match best with no shift (weakest match {(loosest!=null?loosest.match:0):F2}: {(loosest!=null?loosest.name:"-")})");
        Ok(rows.All(r=>r.alone==0 && r.fastAlone==0),$"and neither view runs ahead of or behind the other: in {rows.Count} strikes and casts ({rows.Sum(r=>r.frames)} frames) the first-person hand never moves while the body's is still ({rows.Sum(r=>r.alone)} frames) and makes none of its {rows.Sum(r=>r.fast)} fast moves where the body's is not moving ({rows.Sum(r=>r.fastAlone)})");
        // A hand that goes under 12 cm in the view from end to end (a guard held where the staff already is) has no
        // point of its travel to compare: a centimetre of it is a tenth. Those are named and left out of this line.
        var hit=rows.Where(r=>r.blowBody>=0 && r.wideEye>=.12f).ToList();
        var small=rows.Where(r=>r.blowBody>=0 && r.wideEye<.12f).ToList();
        if(hit.Count>0)Ok(hit.All(r=>Mathf.Abs(r.blowBody-r.blowEye)<.25f) && rows.All(r=>Mathf.Abs(r.endBody-r.endEye)<.25f),$"the blow or release and the recovery fall at the same point of the motion in both views: at the blow the two hands are within {hit.Max(r=>Mathf.Abs(r.blowBody-r.blowEye)):F2} of their travel of one another ({hit.Count} actions{(small.Count>0?"; not placed, the hand in the view going under 12 cm in all: "+string.Join(", ",small.Select(r=>$"{r.name} {r.wideEye*100:F0} cm")):"")}), at the end within {rows.Max(r=>Mathf.Abs(r.endBody-r.endEye)):F2}");
        else Ok(false,"no blow or release was recorded");
        Ok(rows.All(r=>r.mismatch==0),$"what the hands hold is the same in both views in every frame ({rows.Sum(r=>r.frames)} frames; shown in one and not the other {rows.Sum(r=>r.mismatch)} frames)");
    }

    // ---- R5.12 ---------------------------------------------------------------------------------------------------
    static IEnumerator ExecutionShotsRun()
    {
        Place();
        foreach(var _ in Wield(null,null))yield return null;
        foreach(var _ in Wield("Loadout/Wayfarer",null))yield return null;
        var def=Resources.Load<MonsterDefinition>("Hunt/Scavenger");
        var prey=UnityEngine.Object.Instantiate(def.prefab,arena+Vector3.forward*3,Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
        yield return null;yield return null;
        prey.enabled=false;
        var rules=CombatTuning.Live;
        float room=prey.Size+c.Weapon.reach*.55f;
        int top=prey.Life.maxHealth,low=Mathf.FloorToInt(top*rules.executeHealth);
        prey.transform.SetPositionAndRotation(arena+Vector3.forward*room,Quaternion.Euler(0,180,0));Physics.SyncTransforms();
        foreach(var _ in Seconds(.8f))yield return null;
        prey.Life.ConfigureState(5000,5000,false);
        for(int tries=0;tries<4 && !prey.posture.Broken;tries++)
        {
            prey.posture.Add(prey.posture.maximum-prey.posture.Value-1,prey.transform.position);
            if(c.Request(false)){yield return null;while(c.Attack!=null)yield return null;}
            foreach(var _ in Rest())yield return null;
        }
        prey.Life.ConfigureState(top,low,false);
        prey.transform.SetPositionAndRotation(arena+Vector3.forward*room,Quaternion.Euler(0,180,0));Physics.SyncTransforms();
        Place();
        yield return null;
        int had=c.Executions;
        bool begun=c.Execute();
        var move=c.Attack;
        float yaw=p.transform.eulerAngles.y;var mid=(p.transform.position+prey.transform.position)*.5f+Vector3.up*.85f;
        int shots=0;float t0=Time.time;float ended=-1;
        var d=new Drive();float h0=B("Hips").position.y-p.transform.position.y;
        var at=move!=null?new[]{.04f,move.active.x*.6f,move.active.x,(move.active.x+move.active.y)*.5f,move.active.y,2f}:new float[0];
        while(Time.time<t0+3 && shots<at.Length)
        {
            bool over=c.Attack!=move;
            if(over && ended<0)ended=Time.time;
            float pr=over?(Time.time>ended+.25f?3:1.5f):c.Progress;
            if(!over)d.sink=Mathf.Max(d.sink,h0-(B("Hips").position.y-p.transform.position.y));
            if(pr>=at[shots])
            {
                shots++;
                CombatLabCheck.Capture(p.playerCamera,$"Rig/Execution_Front_{shots}",mid,yaw+180,1.25f);
                CombatLabCheck.Capture(p.playerCamera,$"Rig/Execution_Side_{shots}",mid,yaw+90,1.25f);
                CombatLabCheck.Capture(p.playerCamera,$"Rig/Execution_Quarter_{shots}",mid,yaw+135,1.25f);
            }
            yield return null;
        }
        foreach(var _ in Seconds(.5f))yield return null;
        string dir=Out;
        int files=System.IO.Directory.Exists(dir)?System.IO.Directory.GetFiles(dir,"Execution_*.png").Count(f=>System.IO.File.GetLastWriteTime(f)>DateTime.Now.AddMinutes(-5)):0;
        Note($"execution shots: begun {begun} ({(move!=null?move.id:"-")}, active {(move!=null?move.active.x:0):F2}-{(move!=null?move.active.y:0):F2}), creature dead {prey.Life.IsDead}, executions {c.Executions-had}; {shots} moments, {files} pictures; pelvis sinks {d.sink*100:F1} cm");
        Ok(begun && prey.Life.IsDead && c.Executions>had && shots==6 && files>=18,$"an execution is captured from the front, the side and between (R5.12): the real one ({(move!=null?move.id:"-")}) begins, connects and ends the creature, and {shots} moments of it are written from each side ({files} pictures, Rig/Execution_Front_1-6, Execution_Side_1-6, Execution_Quarter_1-6)");
        if(prey)UnityEngine.Object.Destroy(prey.gameObject);
        foreach(var _ in Rest())yield return null;
    }

    // ---- R6.1 ----------------------------------------------------------------------------------------------------
    sealed class Phases
    {
        public string name,id;
        public float windBack,windAt,hipAway,weightBack,weightOn,sink,hipPeak,chestPeak,handPeak,hipTurn,chestTurn,carry,carryTime,speedOut,rest,endJump,back,recoverSpeed,strikeSpeed,slide,active0,active1,total,sinkAt,brake;
    }
    static IEnumerator PhasesRun()
    {
        float HipYaw(){var v=visual.InverseTransformDirection(B("RightUpperLeg").position-B("LeftUpperLeg").position);return Mathf.Atan2(-v.z,v.x)*Mathf.Rad2Deg;}
        float ChestYaw(){var v=visual.InverseTransformDirection(B("RightUpperArm").position-B("LeftUpperArm").position);return Mathf.Atan2(-v.z,v.x)*Mathf.Rad2Deg;}
        var rows=new List<Phases>();
        string held="-";
        foreach(var (name,item,heavy) in new[]{("fists, light",(string)null,false),("fists, heavy",null,true),("sword, light","Loadout/Wayfarer",false),("sword, heavy","Loadout/Wayfarer",true),
            ("dagger, light","Loadout/Dagger",false),("warhammer, light","Loadout/Warhammer",false),("warhammer, heavy","Loadout/Warhammer",true),("greatsword, light","Loadout/Greatsword",false),("greatsword, heavy","Loadout/Greatsword",true)})
        {
            if(item!=held){foreach(var _ in Wield(null,null))yield return null;foreach(var _ in Wield(item,null))yield return null;held=item;}
            Place();
            foreach(var _ in Rest())yield return null;
            foreach(var _ in Seconds(1))yield return null;
            var hand0=visual.InverseTransformPoint(B("RightHand").position);
            float pelvis0=B("Hips").position.y-p.transform.position.y;
            float Weight(){var h=visual.InverseTransformPoint(B("Hips").position);var f=(visual.InverseTransformPoint(B("LeftToes").position)+visual.InverseTransformPoint(B("RightToes").position))*.5f;return h.z-f.z;}
            float weight0=Weight(),hip0=HipYaw(),chest0=ChestYaw();
            if(!c.Request(heavy)){Note($"phases {name}: refused");continue;}
            yield return null;
            var a=c.Attack;if(a==null)continue;
            var t=new List<float>();var pr=new List<float>();var hand=new List<Vector3>();var left=new List<Vector3>();var hip=new List<float>();var chest=new List<float>();var weight=new List<float>();var pelvis=new List<float>();
            var meter=new FootMeter();float began=Time.time;
            void Take(){t.Add(Time.time-began);pr.Add(c.Attack==a?c.Progress:1.01f);hand.Add(visual.InverseTransformPoint(B("RightHand").position));left.Add(visual.InverseTransformPoint(B("LeftHand").position));hip.Add(Mathf.DeltaAngle(hip0,HipYaw()));chest.Add(Mathf.DeltaAngle(chest0,ChestYaw()));weight.Add(Weight()-weight0);pelvis.Add(pelvis0-(B("Hips").position.y-p.transform.position.y));}
            while(c.Attack==a && Time.time<began+5){Take();meter.Sample();yield return null;}
            int over=t.Count;
            // And what follows the strike: the return to the stance.
            for(float end=Time.time+.6f;Time.time<end;){Take();yield return null;}
            int n=t.Count;if(over<8)continue;
            float Path(List<Vector3> v){float s=0;for(int i=1;i<over;i++)s+=(v[i]-v[i-1]).magnitude;return s;}
            bool lefty=Path(left)>Path(hand)*1.15f;
            if(lefty){hand=left;hand0=visual.InverseTransformPoint(B("LeftHand").position);hand0=left[0];}
            int i0=pr.FindIndex(v=>v>=a.active.x);int i1=pr.FindIndex(v=>v>=a.active.y);if(i0<1)i0=1;if(i1<=i0)i1=Mathf.Min(over-1,i0+1);
            var row=new Phases{name=name+(lefty?" (left hand)":""),id=a.id,active0=t[i0],active1=t[i1],total=t[over-1],slide=meter.slide};
            // The line of the blow: from where the hand is furthest back before the strike to where it is as the strike ends.
            var axis=(hand[i1]-hand[i0]);if(axis.magnitude<.02f)axis=hand[Mathf.Min(over-1,i1+2)]-hand[Mathf.Max(0,i0-2)];
            axis.Normalize();
            float Along(int i)=>Vector3.Dot(hand[i]-hand[0],axis);
            float Rate(List<float> v,int i)=>i<2 || i>=n-2?0:Mathf.Abs(Mathf.DeltaAngle(v[i-2],v[i+2]))/Mathf.Max(1e-4f,t[i+2]-t[i-2]);
            float Speed(int i)=>i<1?0:(hand[i]-hand[i-1]).magnitude/Mathf.Max(1e-4f,t[i]-t[i-1]);
            int back=0;for(int i=0;i<=i0;i++)if(Along(i)<Along(back))back=i;
            row.windBack=-Along(back);row.windAt=t[back];
            // Hips turned away in the wind-up, and the turn they drive through from there.
            int away=0;for(int i=0;i<=i0;i++)if(Mathf.Abs(hip[i])>Mathf.Abs(hip[away]))away=i;
            row.hipAway=hip[away];
            int from=Mathf.Max(2,back),to=Mathf.Min(n-3,i1+6);
            int hp_=from,cp=from,sp=from;
            for(int i=from;i<=to;i++){if(Rate(hip,i)>Rate(hip,hp_))hp_=i;if(Rate(chest,i)>Rate(chest,cp))cp=i;if(Speed(i)>Speed(sp))sp=i;}
            row.hipPeak=t[hp_];row.chestPeak=t[cp];row.handPeak=t[sp];row.strikeSpeed=Speed(sp);
            row.hipTurn=Mathf.Abs(Mathf.DeltaAngle(hip[from],hip[to]));row.chestTurn=Mathf.Abs(Mathf.DeltaAngle(chest[from],chest[to]));
            for(int i=0;i<=i0;i++)row.weightBack=Mathf.Min(row.weightBack,weight[i]);
            for(int i=back;i<over;i++)row.weightOn=Mathf.Max(row.weightOn,weight[i]);
            for(int i=0;i<over;i++)if(pelvis[i]>row.sink){row.sink=pelvis[i];row.sinkAt=t[i];}
            // Carried through: how far the hand goes on along the blow after the strike is over, and for how long.
            // (Until it has slowed to a quarter of its fastest or turned back on itself.)
            Vector3 going;
            i1=sp;
            going=hand[i1]-hand[Mathf.Max(0,i1-2)];
            int far=i1;for(int i=i1+1;i<n;i++){if(Speed(i)<row.strikeSpeed*.1f || Vector3.Dot(hand[i]-hand[i-1],hand[i-1]-hand[i-2])<0)break;far=i;}
            float path=0;for(int i=i1+1;i<=far;i++)path+=(hand[i]-hand[i-1]).magnitude;
            row.carry=path;row.carryTime=t[far]-t[i1];row.speedOut=Speed(i1);
            // The return: how near the stance the hand is when the body is free again and 0.6 s later, and how gently it goes.
            row.back=(hand[n-1]-hand0).magnitude;
            for(int i=far+1;i<n;i++)row.recoverSpeed=Mathf.Max(row.recoverSpeed,Speed(i));
            row.endJump=Enumerable.Range(over,Mathf.Min(2,n-over)).Max(i=>Mathf.Max(0,(hand[i]-hand[i-1]).magnitude-(hand[i-1]-hand[i-2]).magnitude));
            row.rest=Enumerable.Range(n-6,5).Average(i=>Speed(i));
            // Coming to rest: the most speed the hand loses in one frame as the strike ends (its last six frames and
            // the three after, never before its blow has ended: a fist stopping at full reach is the blow itself), as a share of its fastest. A hand that stops dead loses all it has in one frame.
            int ended=over;for(int i=0;i<over;i++)if(t[i]>=row.active1){ended=i;break;}
            for(int i=Mathf.Max(Mathf.Max(2,over-6),ended+2);i<Mathf.Min(n,over+4);i++)row.brake=Mathf.Max(row.brake,(Speed(i-1)-Speed(i))/Mathf.Max(.01f,row.strikeSpeed));
            rows.Add(row);
            Note($"phases {name} hand speed by frame, m/s (strike from frame {i0}, action over at {over}): {string.Join(" ",Enumerable.Range(1,n-1).Select(i=>Speed(i).ToString("F1")))}");
            Note($"phases {name} ({a.id}, strikes {row.active0:F2}-{row.active1:F2} s of {row.total:F2}): winds back {row.windBack*100:F1} cm by {row.windAt:F2} s, hips {row.hipAway:+0;-0} deg away; weight goes back {-row.weightBack*100:F1} cm then on {row.weightOn*100:F1} cm; pelvis sinks {row.sink*100:F1} cm (at {row.sinkAt:F2} s); "+
                $"fastest turn of the hips at {row.hipPeak:F2} s ({row.hipTurn:F0} deg), of the shoulders at {row.chestPeak:F2} s ({row.chestTurn:F0} deg), fastest hand at {row.handPeak:F2} s ({row.strikeSpeed:F1} m/s); past its fastest it carries on {row.carry*100:F0} cm over {row.carryTime:F2} s before it has slowed to a tenth or turned back; "+
                $"0.6 s after, the hand is {row.back*100:F1} cm from where it began and moving at {row.rest:F2} m/s, having returned at {row.recoverSpeed:F1} m/s at most; planted balls slide {row.slide*100:F1} cm");
        }
        if(rows.Count<8){Ok(false,$"the parts of a strike: {rows.Count} strikes measured");yield break;}
        string Each(Func<Phases,string> f)=>string.Join("; ",rows.Select(r=>r.name+" "+f(r)));
        Ok(rows.All(r=>r.windBack>.03f || Mathf.Abs(r.hipAway)>4),$"anticipation (R6.1): every strike winds back before it goes, the hand against the line of the blow or the hips away from it ({Each(r=>$"{r.windBack*100:F0} cm, {Mathf.Abs(r.hipAway):F0} deg")})");
        Ok(rows.All(r=>r.slide<.05f),$"foot placement: the feet stay where they are planted through the strike (balls slide {rows.Max(r=>r.slide)*100:F1} cm at most)");
        Ok(rows.All(r=>r.weightOn-r.weightBack>.015f && r.sink>.004f),$"centre of gravity: the pelvis lowers and the weight goes from the back foot onto the blow ({Each(r=>$"{(r.weightOn-r.weightBack)*100:F1} cm, sinks {r.sink*100:F1}")})");
        Ok(rows.All(r=>r.hipTurn>5 && r.hipPeak<=r.chestPeak+.001f && r.chestPeak<=r.handPeak+.02f),$"hip drive and the delayed shoulder: the hips turn fastest first, the shoulders after, the hand last ({Each(r=>$"{r.hipPeak:F2}/{r.chestPeak:F2}/{r.handPeak:F2} s")})");
        Ok(rows.All(r=>r.carry>.1f && r.carryTime>.03f),$"follow-through: the hand does not stop where it strikes; it carries on along the blow and slows over a distance ({Each(r=>$"{r.carry*100:F0} cm in {r.carryTime:F2} s")})");
        Ok(rows.All(r=>r.rest<.35f && r.recoverSpeed<r.strikeSpeed && r.endJump<.01f && r.brake<.35f),$"recovery: the hand returns slower than it struck, passes into the stance without a jump as the strike ends, comes to rest over several frames (it loses {rows.Max(r=>r.brake)*100:F0} % of its fastest speed in one frame at most: {Each(r=>$"{r.brake*100:F0}")}), and is at rest 0.6 s after ({Each(r=>$"{r.recoverSpeed:F1} against {r.strikeSpeed:F1} m/s, {r.endJump*100:F1} cm of a jump as it ends")})");
    }
}
