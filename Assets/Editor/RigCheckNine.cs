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
//   R5.9   the first-person arms against the clock of the strike or cast they show: when they are fast, at the blow, at the end.
//   R5.12  an execution from the front and from the side.
//   R6.1   the parts of a strike: wind back, feet, weight, hips before shoulders before the hand, carry through, return.
public static partial class RigCheck
{
    static void NineSetup()
    {
        CharacterSkills.UseStore("Dungeon.Character.Skills.Test.Rig");   // the trial's own record, not the character's
        foreach(var a in AbilityLibrary.All)if(a.unavailable==null)CharacterSkills.Learn(a.id,out _);
        AbilityCaster.AnyScene=true;
    }
    static IEnumerator NineRun()
    {
        NineSetup();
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
        public string name;public bool cast;
        public float armClear=9,bladeCover,armCover,coverFrom=9,coverTo=-1,from,to,fastAt,blowAt=-1,blowSpeed,end,wideBody,wideEye;
        public int frames,mismatch,fast,fastOutside;
    }
    // The view has arms and movements of its own (FirstPersonViewModel); what it shares with the body is the clock.
    static IEnumerator EyeRun()
    {
        var cam=p.playerCamera;
        var vm=UnityEngine.Object.FindFirstObjectByType<FirstPersonViewModel>();
        if(!vm){Ok(false,"the first-person arms: none in the scene");yield break;}
        Place();
        foreach(var _ in Wield(null,null))yield return null;
        foreach(var _ in Seconds(.6f))yield return null;
        var arms=vm.Arms;
        if(arms==null){Ok(false,"the first-person arms: not bound");yield break;}
        float aspect=cam.aspect;
        // How far a thing of radius r is from the centre of the view, in heights of the picture; under zero it covers it.
        float Clear(Vector3 w,float r)
        {
            var v=cam.WorldToViewportPoint(w);if(v.z<=.03f)return 9;
            float d=Mathf.Sqrt(Mathf.Pow((v.x-.5f)*aspect,2)+Mathf.Pow(v.y-.5f,2));
            return d-r/(2*v.z*Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad));
        }
        // The aim: the reticle and the middle of what it is on (a disc 0.02 of the picture's height in radius; it was 0.03 until the
        // view had punches of its own: a jab goes to the middle, and passes 0.024 from it).
        const float aim=.02f;
        float ArmClear()
        {
            float best=9,k=vm.transform.lossyScale.x;   // the view is drawn small and near: its own metres
            for(int s=0;s<2;s++)
            {
                var a=arms.Of(s);
                for(int i=0;i<=6;i++)best=Mathf.Min(best,Clear(vm.transform.TransformPoint(Vector3.Lerp(a.elbowAt,a.wristAt,i/6f)),.04f*k));
                best=Mathf.Min(best,Clear(arms.Bones[a.hand].position,.034f*k));
                foreach(int j in a.joint)best=Mathf.Min(best,Clear(arms.Bones[j].position,.012f*k));
            }
            return best;
        }
        Transform Shown()=>FirstPersonCheck.Copy(vm,c.Contact!=null?c.Contact.Model:null);
        // The end of what the hand holds, or its fist, in the view's own metres.
        Vector3 Tip(int side)
        {
            var copy=side==1?Shown():null;
            if(!copy || !c.Weapon)return FirstPersonCheck.Palm(arms,side);
            var g=FirstPersonCheck.Grip(c.Weapon,c.Contact.Model);return copy.localPosition+copy.localRotation*g.On(g.top);
        }
        float BladeClear()
        {
            var copy=Shown();if(!copy || !c.Weapon)return 9;
            var g=FirstPersonCheck.Grip(c.Weapon,c.Contact.Model);float best=9;
            for(int i=0;i<=14;i++)best=Mathf.Min(best,Clear(copy.TransformPoint(g.On(Mathf.Lerp(g.bottom,g.top,i/14f))),.012f*vm.transform.lossyScale.x));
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
            var row=new EyeRow{name=k.name,cast=k.school!=null};
            // The hand that acts: the striking hand for a strike, the hand that casts for a spell.
            AttackDefinition a=null;AbilityDefinition spell=null;
            if(k.school==null){if(!c.Request(k.heavy)){Note($"eye {k.name}: refused");continue;}yield return null;a=c.Attack;if(a==null)continue;}
            else{spell=SpellOf(k.school);if(spell==null || !caster.CastFor(spell)){Note($"eye {k.name}: refused ({caster.LastResult})");continue;}yield return null;}
            // Which hand casts is only settled once the gesture has begun: both are followed, and the one it was is judged.
            int side=k.school==null && a.source==StrikeSource.LeftHand?0:1,leftCasts=0;
            var bodies=new[]{new List<Vector3>(),new List<Vector3>()};var eyes=new[]{new List<Vector3>(),new List<Vector3>()};var tip=new List<Vector3>();var prog=new List<float>();
            int life=mark.Life.CurrentHealth;int blow=-1,release=-1;bool shot=false;
            float t0=Time.time;
            Func<bool> live=k.school==null?()=>c.Attack==a:()=>caster.Pending!=null || Gait.SchoolArms!=null && Gait.SchoolArms.Weight>0;
            while(live() && Time.time<t0+6)
            {
                for(int s=0;s<2;s++){bodies[s].Add(cam.transform.InverseTransformPoint(B(s==0?"LeftHand":"RightHand").position));eyes[s].Add(arms.Of(s).wristAt);}
                if(k.school!=null)leftCasts+=Gait.SchoolArms.Side==0?1:-1;
                tip.Add(Tip(side));
                float pr=k.school==null?c.Progress:Gait.SchoolArms.Released?1+Gait.SchoolArms.Along:0;prog.Add(pr);
                float arm=ArmClear(),blade=BladeClear();
                row.frames++;row.armClear=Mathf.Min(row.armClear,arm);
                if(arm<aim)row.armCover++;
                if(blade<aim){row.bladeCover++;row.coverFrom=Mathf.Min(row.coverFrom,pr);row.coverTo=Mathf.Max(row.coverTo,pr);}
                var haft=c.Contact!=null?c.Contact.Model:null;
                if((haft && haft.gameObject.activeInHierarchy)!=(bool)Shown())row.mismatch++;
                if(blow<0 && mark.Life.CurrentHealth<life)blow=tip.Count-1;
                if(release<0 && k.school!=null && Gait.SchoolArms.Released)release=tip.Count-1;
                if(!shot && (k.school==null?c.Progress>=(a.active.x+a.active.y)*.5f:Gait.SchoolArms.Released && Gait.SchoolArms.Along>.5f)){shot=true;CombatLabCheck.Capture(cam,"Rig/Eye_"+k.name.Replace(", ","_").Replace(" ","_"),p.transform.position,999);}
                yield return null;
            }
            if(leftCasts>0)side=0;var body=bodies[side];var eye=eyes[side];
            int n=tip.Count;if(n<8){Note($"eye {k.name}: {n} frames only");continue;}
            float Wide(List<Vector3> at){float w=0;for(int i=0;i<at.Count;i++)for(int j=i+1;j<at.Count;j++)w=Mathf.Max(w,(at[i]-at[j]).magnitude);return w;}
            float[] Speed(List<Vector3> at){var s=new float[at.Count];for(int i=1;i<at.Count;i++)s[i]=(at[i]-at[i-1]).magnitude;return s;}
            // A strike is judged by the end of what strikes, a spell by the hand.
            var se=Speed(k.school==null?tip:eye);float top=se.Max();int fastest=Array.IndexOf(se,top);
            // The part of the action in which it may be fast: a strike's wind-up to the end of its blow, a spell's release and the quarter second round it.
            int first=k.school==null?0:Mathf.Max(0,release-15),last=k.school==null?prog.FindLastIndex(x=>x<=a.active.y)+3:release+15;
            row.from=k.school==null?a.active.x:0;row.to=k.school==null?a.active.y:0;row.fastAt=k.school==null?prog[fastest]:(fastest-release)/60f;
            for(int i=1;i<n;i++)if(se[i]>Mathf.Max(.6f*top,.015f)){row.fast++;if(i<first || i>last)row.fastOutside++;}
            int at=blow>=0?blow:release;
            if(at>=0){row.blowAt=prog[at];row.blowSpeed=Enumerable.Range(Mathf.Max(0,at-2),Mathf.Min(5,n-Mathf.Max(0,at-2))).Max(i=>se[i])/top;}
            row.wideBody=Wide(body);row.wideEye=Wide(eye);foreach(var _ in Seconds(.35f))yield return null;row.end=(vm.Shown.grip-vm.Held.ready.grip).magnitude;
            row.armCover/=n;row.bladeCover/=n;
            rows.Add(row);
            Note($"eye {k.name} speed by frame of {(k.school==null?"what strikes":"the hand")}, cm a frame (blow or release at frame {at}): {string.Join(" ",se.Select(v=>(v*100).ToString("F0")))}");
            Note($"eye {k.name}: {n} frames; arms nearest the aim {row.armClear:F3} of the picture's height (cover it {row.armCover:P0} of the time); the weapon crosses it {row.bladeCover:P0} of the time{(row.bladeCover>0?$" (from {row.coverFrom:F2} to {row.coverTo:F2} of the action)":"")}; "+
                (k.school==null?$"fastest at {row.fastAt:F2} (it can land from {row.from:F2} to {row.to:F2})":$"fastest {row.fastAt:+0.00;-0.00;0} s from the release")+$", {row.fastOutside} of {row.fast} fast frames outside the action; "+
                (at>=0?$"at the {(blow>=0?"blow":"release")} ({row.blowAt:F2}) it goes at {row.blowSpeed:F2} of its fastest; ":"no blow landed; ")+
                $"a third of a second after its end the weapon hand is {row.end*100:F1} cm from the ready hold; the {(side==0?"left":"right")} hand's widest apart {row.wideEye*100:F0} cm, the body's {row.wideBody*100:F0}; weapon shown in one view and not the other {row.mismatch} frames");
            foreach(var _ in Rest())yield return null;
        }
        UnityEngine.Object.Destroy(mark.gameObject);
        foreach(var _ in Seconds(.3f))yield return null;
        if(rows.Count==0){Ok(false,"the first-person arms: nothing measured");yield break;}
        var strikes=rows.Where(r=>!r.cast).ToList();var casts=rows.Where(r=>r.cast).ToList();
        var nearest=rows.OrderBy(r=>r.armClear).First();
        Ok(rows.Count>=12 && rows.All(r=>r.armCover==0),$"the first-person arms never cover the aim (R5.6): through {strikes.Count} strikes and {casts.Count} casts no forearm, hand or finger comes within {aim:F2} of the picture's height of its centre (nearest {nearest.armClear:F3}: {nearest.name}{(rows.Any(r=>r.armCover>0)?"; covered in "+string.Join(", ",rows.Where(r=>r.armCover>0).Select(r=>$"{r.name} {r.armCover:P0}")):"")})");
        // Extent: a school's gesture made with a staff in the hand is seen for what it is, as much of it as of a strike.
        if(casts.Count>0 && strikes.Count>0)
        {
            // The widest any two frames of the hand are apart, in the view against on the body. The view used to be measured at 0.61 of its
            // size. A staff in the hand is lifted and given, not waved: it is heavy and stays readable, so a quarter of the travel is enough.
            float Share(EyeRow r)=>r.wideEye/Mathf.Max(1e-4f,r.wideBody);
            // A guard held (Defence) is raised where the staff already is in the view: it has less far to go there.
            bool Held(EyeRow r)=>r.name.StartsWith("Defence");
            var travel=casts.Where(r=>!Held(r)).ToList();var guards=casts.Where(Held).ToList();
            var least=travel.OrderBy(Share).First();
            Ok(travel.Count>=5 && travel.All(r=>Share(r)>=.25f) && guards.All(r=>Share(r)>=.25f),$"a school's gesture with a staff in the hand is seen in the first-person view for what it is: from end to end the hand in the view goes at least {Share(least):F2} as far as the body's, 0.25 wanted ({least.name}; {string.Join(", ",casts.Select(r=>$"{r.name} {r.wideEye*100:F0} of {r.wideBody*100:F0} cm, {Share(r):F2}"))}), where a strike shows {strikes.Min(Share):F2} to {strikes.Max(Share):F2} of its own");
        }
        if(strikes.Count>0)
        {
            var longest=strikes.OrderByDescending(r=>r.bladeCover).First();
            Ok(rows.All(r=>r.bladeCover<.34f),$"a weapon passes over the aim only as it cuts through it: at most {longest.bladeCover:P0} of a strike ({longest.name}, from {longest.coverFrom:F2} to {longest.coverTo:F2} of it), and a held staff's shaft crosses it for at most {(casts.Count>0?casts.Max(r=>r.bladeCover):0):P0} of a cast ({(casts.Count>0?casts.OrderByDescending(r=>r.bladeCover).First().name:"-")})");
        }
        // The view no longer copies the body's hand, so what is held to one timing is the picture and the blow itself.
        Ok(strikes.Count>=6 && strikes.All(r=>r.fastAt>=r.from-.08f && r.fastAt<=r.to+.05f),$"the picture keeps the blow's own timing (R5.9): in {strikes.Count} strikes what strikes is at its fastest while it can land ({string.Join(", ",strikes.Select(r=>$"{r.name} {r.fastAt:F2} in {r.from:F2}-{r.to:F2}"))})");
        Ok(rows.All(r=>r.fastOutside==0),$"and shows no blow that is not one: of {rows.Sum(r=>r.fast)} fast frames in {rows.Count} strikes and casts ({rows.Sum(r=>r.frames)} frames) {rows.Sum(r=>r.fastOutside)} fall after the blow, or away from the release{(rows.Any(r=>r.fastOutside>0)?": "+string.Join(", ",rows.Where(r=>r.fastOutside>0).Select(r=>$"{r.name} {r.fastOutside}")):"")}");
        var hit=rows.Where(r=>r.blowAt>=0).ToList();
        if(hit.Count>0)Ok(strikes.All(r=>r.blowAt>=0) && strikes.All(r=>r.blowSpeed>.35f) && rows.All(r=>r.end<.04f),$"what lands is still being swung as it lands (at {strikes.Min(r=>r.blowSpeed):F2} of its fastest or more, {strikes.Count(r=>r.blowAt>=0)} of {strikes.Count} landed) and a third of a second after every action the hand is back at the ready hold (within {rows.Max(r=>r.end)*100:F1} cm of it, 4 allowed: {rows.OrderByDescending(r=>r.end).First().name})");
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
