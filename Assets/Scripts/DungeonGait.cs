using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

// Baked local FK from the exact Blender bind. Gameplay still moves the capsule.
// The Humanoid controller supplies interaction poses above the pelvis, never root travel.
public sealed class DungeonGait
{
    sealed class Cycle
    {
        public int frames;
        public float stride, stance;
        public Vector3[] centers;
        public Quaternion[] rotations;
    }

    sealed class Bank
    {
        public readonly string[] names;
        public readonly Dictionary<string,Cycle> clips = new Dictionary<string,Cycle>();
        public Bank(TextAsset data)
        {
            using var reader = new BinaryReader(new MemoryStream(data.bytes));
            if(reader.ReadInt32()!=1) throw new InvalidDataException("Unsupported DungeonGait version");
            names=new string[reader.ReadInt32()];
            int total=reader.ReadInt32();
            for(int i=0;i<names.Length;i++) names[i]=reader.ReadString();
            for(int c=0;c<total;c++)
            {
                var name=reader.ReadString();
                var clip=new Cycle { frames=reader.ReadInt32(), stride=reader.ReadSingle(), stance=reader.ReadSingle() };
                clip.centers=new Vector3[clip.frames+1];
                clip.rotations=new Quaternion[(clip.frames+1)*names.Length];
                for(int f=0;f<=clip.frames;f++)
                {
                    clip.centers[f]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    for(int i=0;i<names.Length;i++)
                        clip.rotations[f*names.Length+i]=new Quaternion(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                }
                clips.Add(name,clip);
            }
        }
    }

    static Bank bank;
    static Bank strikes;
    public static bool HasPose(string key)
    {
        if(string.IsNullOrEmpty(key))return false;
        if(strikes==null)
        {
            var data=Resources.Load<TextAsset>("DungeonCombat");
            if(!data)return false;
            strikes=new Bank(data);
            foreach(var extra in new[]{"DungeonRush","DungeonContext","DungeonEvasion","DungeonClash","DungeonFinish","DungeonHands","DungeonGrips"})
            {
                var more=Resources.Load<TextAsset>(extra);
                if(!more)continue;
                var additions=new Bank(more);
                if(!System.Linq.Enumerable.SequenceEqual(strikes.names,additions.names))
                    throw new InvalidDataException(extra+" poses use a different bind");
                foreach(var entry in additions.clips)strikes.clips[entry.Key]=entry.Value;
            }
        }
        return strikes.clips.ContainsKey(key);
    }
    // Phase VIII item 56: every clip that closes a hand into the Phase VII fist closes it into the corrected one
    // (Art/PhaseVIII/fist.py), fingers further in and the thumb folded across them. A hand on its way into or
    // out of the old fist is carried part of the way, so blends stay continuous.
    int[][] hands;
    // Review only: shows the Phase VII fist for before-and-after sheets.
    public static bool PhaseVIIFist;
    // Review only: another fist clip to show in place of Hand_Fist.
    public static string FistTry;
    // Review only: how far each hand's fingers were from the old fist on the last frame (degrees, left and right).
    public static readonly float[] FistApart=new float[2];
    static readonly (string was,string now)[] Remaps={("Hand_Boxing","Hand_Fist"),("Hand_Grip","Hand_GripX"),("Hand_Support","Hand_SupportX"),
        ("Hand_Defend","Hand_DefendX"),("Hand_Parry","Hand_ParryX"),("Hand_Loose","Hand_LooseX"),("Hand_Open","Hand_OpenX"),("Hand_Rest","Hand_RestX"),
        ("Hand_Pickup","Hand_PickupX"),("Hand_Carry","Hand_CarryX"),("Hand_Interact","Hand_InteractX")};
    // Every Phase VII hand shape baked into the strike, guard and weapon clips is carried to its new version (fingers that
    // close about the knuckle line and never into the palm or each other: Art/PhaseX/Hands/hand_wall.py). A hand already
    // nearer a new shape than any old one (the resting, carrying and reaching hands sampled below) is left as it is,
    // so it is never turned twice.
    void Fist()
    {
        if(PhaseVIIFist)return;
        if(!HasPose("Hand_Fist") || !HasPose("Hand_Boxing"))return;
        if(hands==null)
        {
            var sides=new List<int>[]{new(),new()};
            for(int i=0;i<joints.Length;i++)if(fingers[i])sides[joints[i].name.StartsWith("Left")?0:1].Add(i);
            hands=new[]{sides[0].ToArray(),sides[1].ToArray()};
        }
        // Each hand is carried from whichever Phase VII shape it is nearest (the fist, the guard's open hand, the parry) to
        // that shape's new version, by the part of the way it is that shape.
        foreach(var hand in hands)
        {
            float apart=CarryFist(joints,hand);
            if(apart>=0)FistApart[hand==hands[0]?0:1]=apart;
        }
    }
    // Carries one hand from whichever old shape it is nearest to that shape's new version; returns how far it was (degrees),
    // or -1 with nothing to carry. Shared with HandWall, which holds every pose of every clip to the hand's walls.
    public static float CarryFist(Transform[] joints,int[] hand)
    {
        float apart=float.MaxValue;Quaternion[] old=null,fist=null;
        foreach(var (was,now) in Remaps)
        {
            if(!HasPose(was) || !HasPose(now))continue;
            var o=strikes.clips[was].rotations;float sum=0;
            foreach(var i in hand)sum+=Quaternion.Angle(joints[i].localRotation,o[i]);
            sum/=Mathf.Max(1,hand.Length);
            if(sum<apart){apart=sum;old=o;fist=strikes.clips[now=="Hand_Fist" && FistTry!=null && HasPose(FistTry)?FistTry:now].rotations;}
        }
        if(old==null)return -1;
        foreach(var (_,now) in Remaps)
        {
            if(!HasPose(now))continue;
            var o=strikes.clips[now].rotations;float sum=0;
            foreach(var i in hand)sum+=Quaternion.Angle(joints[i].localRotation,o[i]);
            if(sum/Mathf.Max(1,hand.Length)<apart)return apart;
        }
        float w=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(12,30,apart));
        if(w>0)
            foreach(var i in hand)
            {
                // Near the old shape the hand takes the new one exactly (the old clips' small differences in a curled
                // thumb are what put it through a finger); further off, the clip's own difference is carried along.
                var q=joints[i].localRotation;
                var carried=Quaternion.Slerp(fist[i],q*Quaternion.Inverse(old[i])*fist[i],Mathf.InverseLerp(12,30,apart));
                joints[i].localRotation=Quaternion.Slerp(q,carried,w);
            }
        return apart;
    }
    // Every pose of every baked clip, for tests: the bone names, then (clip, frame, rotations in name order).
    public static string[] PoseNames {get{HasPose("Hand_Fist");return strikes?.names;}}
    public static IEnumerable<(string clip,int frame,Quaternion[] rotations)> AllPoses()
    {
        HasPose("Hand_Fist");
        bank ??= new Bank(Resources.Load<TextAsset>("DungeonGait"));
        foreach(var source in new[]{bank,strikes})
        {
            if(source==null)continue;
            int n=source.names.Length;
            foreach(var entry in source.clips)
                for(int f=0;f<=entry.Value.frames;f++)
                {
                    var r=new Quaternion[n];
                    Array.Copy(entry.Value.rotations,f*n,r,0,n);
                    yield return (entry.Key,f,r);
                }
        }
    }
    // The person's hand rig spec: every finger joint has an anatomical range, enforced on every frame after all clips,
    // blends and shape carries. Fingers flex only about their knuckle line, the knuckle 0-90 degrees, the middle joint
    // 0-100, the tip joint 0-80 (never past straight); sideways and twist at most 15 degrees at the knuckle and 6 at the
    // others. Thumb joints turn at most 80, 65 and 85 degrees from their bind (base to tip). Measured on the skin's bind.
    public sealed class HandJoints
    {
        public static readonly float[] Flex={90,100,80},Side={15,6,6},Thumb={80,65,85};
        readonly List<(int i,Quaternion bind,Vector3 axis,float sign,int j,bool thumb)> list=new();
        // The thumb's tip joint is a hinge (super-prompt section 3). Its axis is measured, per hand, from the hand's first
        // authored shapes, which all close it about one line; its zero is the open hand. Closed 0-80 degrees, never back
        // past straight, and at most TipSide degrees any other way.
        readonly List<(int i,Quaternion open,Vector3 hinge)> tips=new();
        public const float TipSide=3;
        // Review only: leaves the thumb tips as the clips have them, for before-and-after sheets.
        public static bool FreeThumbTip;
        public HandJoints(string[] names,Transform[] joints,SkinnedMeshRenderer skin)
        {
            var bones=skin.bones;var bp=skin.sharedMesh.bindposes;
            Matrix4x4 Mesh(string n){int b=Array.FindIndex(bones,t=>t && t.name==n);return b<0?Matrix4x4.identity:bp[b].inverse;}
            Quaternion fist=Quaternion.identity;
            foreach(var side in new[]{"Left","Right"})
            {
                var K=(Vector3)(Mesh(side+"Index1").GetColumn(3)-Mesh(side+"Little1").GetColumn(3));
                foreach(var d in new[]{"Thumb","Index","Middle","Ring","Little"})
                    for(int j=1;j<=3;j++)
                    {
                        var n=side+d+j;int i=Array.IndexOf(names,n);if(i<0)continue;
                        var parent=j==1?side+"Hand":side+d+(j-1);
                        var cr=Mesh(n).rotation;var pr=Mesh(parent).rotation;
                        var bind=Quaternion.Inverse(pr)*cr;
                        var axis=(Quaternion.Inverse(cr)*K).normalized;
                        // Which way is toward the palm: the way the fist clip turns this joint.
                        float sign=1;
                        if(HasPose("Hand_Fist") && d!="Thumb")
                        {
                            var dev=Quaternion.Inverse(bind)*strikes.clips["Hand_Fist"].rotations[i];
                            sign=Mathf.Sign(Vector3.Dot(new Vector3(dev.x,dev.y,dev.z),axis))*Mathf.Sign(dev.w);
                            if(sign==0)sign=1;
                        }
                        list.Add((i,bind,axis,sign,j-1,d=="Thumb"));
                        if(d=="Thumb" && j==3 && HasPose("Hand_Open"))
                        {
                            var open=strikes.clips["Hand_Open"].rotations[i];var sum=Vector3.zero;
                            foreach(var closed in new[]{"Hand_Grip","Hand_Boxing","Hand_Support","Hand_Loose"})
                            {
                                if(!HasPose(closed))continue;
                                var q=Quaternion.Inverse(open)*strikes.clips[closed].rotations[i];
                                if(q.w<0)q=new Quaternion(-q.x,-q.y,-q.z,-q.w);
                                sum+=new Vector3(q.x,q.y,q.z).normalized;
                            }
                            if(sum.sqrMagnitude>.25f)tips.Add((i,open,sum.normalized));
                        }
                    }
            }
        }
        public void Apply(Transform[] joints)
        {
            foreach(var (i,bind,axis,sign,j,thumb) in list)
            {
                var t=joints[i];var dev=Quaternion.Inverse(bind)*t.localRotation;
                if(dev.w<0)dev=new Quaternion(-dev.x,-dev.y,-dev.z,-dev.w);
                if(thumb)
                {
                    float angle=Quaternion.Angle(Quaternion.identity,dev);
                    if(angle>Thumb[j])t.localRotation=bind*Quaternion.Slerp(Quaternion.identity,dev,Thumb[j]/angle);
                    continue;
                }
                // Swing-twist about the knuckle line: the twist is the flexion, the swing the sideways turn.
                var v=new Vector3(dev.x,dev.y,dev.z);var p=Vector3.Dot(v,axis)*axis;
                var twist=new Quaternion(p.x,p.y,p.z,dev.w);
                float m=Mathf.Sqrt(twist.x*twist.x+twist.y*twist.y+twist.z*twist.z+twist.w*twist.w);
                twist=m<1e-6f?Quaternion.identity:new Quaternion(twist.x/m,twist.y/m,twist.z/m,twist.w/m);
                var swing=dev*Quaternion.Inverse(twist);
                float flex=2*Mathf.Atan2(Vector3.Dot(new Vector3(twist.x,twist.y,twist.z),axis),twist.w)*Mathf.Rad2Deg*sign;
                float keep=Mathf.Clamp(flex,0,Flex[j]);
                float sw=Quaternion.Angle(Quaternion.identity,swing);
                if(Mathf.Abs(keep-flex)<.01f && sw<=Side[j])continue;
                if(sw>Side[j])swing=Quaternion.Slerp(Quaternion.identity,swing,Side[j]/sw);
                t.localRotation=bind*swing*Quaternion.AngleAxis(keep*sign,axis);
            }
            Tips(joints);
        }
        // Holds each thumb's tip joint to its hinge. Part of Apply; also run once more after the poses that are laid over
        // the limited hand (a cast's fingers, a carried light's grip), so nothing reaches the screen past it.
        public void Tips(Transform[] joints)
        {
            if(FreeThumbTip)return;
            foreach(var (i,open,hinge) in tips)
            {
                var t=joints[i];var dev=Quaternion.Inverse(open)*t.localRotation;
                if(dev.w<0)dev=new Quaternion(-dev.x,-dev.y,-dev.z,-dev.w);
                var p=Vector3.Dot(new Vector3(dev.x,dev.y,dev.z),hinge)*hinge;
                var twist=new Quaternion(p.x,p.y,p.z,dev.w);
                float m=Mathf.Sqrt(twist.x*twist.x+twist.y*twist.y+twist.z*twist.z+twist.w*twist.w);
                twist=m<1e-6f?Quaternion.identity:new Quaternion(twist.x/m,twist.y/m,twist.z/m,twist.w/m);
                var swing=dev*Quaternion.Inverse(twist);
                float flex=2*Mathf.Atan2(Vector3.Dot(new Vector3(twist.x,twist.y,twist.z),hinge),twist.w)*Mathf.Rad2Deg;
                float keep=Mathf.Clamp(flex,0,Thumb[2]>80?80:Thumb[2]),sw=Quaternion.Angle(Quaternion.identity,swing);
                if(Mathf.Abs(keep-flex)<.01f && sw<=TipSide)continue;
                if(sw>TipSide)swing=Quaternion.Slerp(Quaternion.identity,swing,TipSide/sw);
                t.localRotation=open*swing*Quaternion.AngleAxis(keep,hinge);
            }
        }
        // Each finger joint's flexion now (degrees, toward the palm positive), for tests.
        public IEnumerable<(int i,float flex,float side,bool thumb,int j)> Measure(Transform[] joints)
        {
            foreach(var (i,bind,axis,sign,j,thumb) in list)
            {
                var dev=Quaternion.Inverse(bind)*joints[i].localRotation;
                if(dev.w<0)dev=new Quaternion(-dev.x,-dev.y,-dev.z,-dev.w);
                if(thumb){yield return (i,Quaternion.Angle(Quaternion.identity,dev),0,true,j);continue;}
                var v=new Vector3(dev.x,dev.y,dev.z);var p=Vector3.Dot(v,axis)*axis;
                var twist=new Quaternion(p.x,p.y,p.z,dev.w);
                float m=Mathf.Sqrt(twist.x*twist.x+twist.y*twist.y+twist.z*twist.z+twist.w*twist.w);
                twist=m<1e-6f?Quaternion.identity:new Quaternion(twist.x/m,twist.y/m,twist.z/m,twist.w/m);
                var swing=dev*Quaternion.Inverse(twist);
                yield return (i,2*Mathf.Atan2(Vector3.Dot(new Vector3(twist.x,twist.y,twist.z),axis),twist.w)*Mathf.Rad2Deg*sign,Quaternion.Angle(Quaternion.identity,swing),false,j);
            }
        }
    }
    public HandJoints Joints;
    CombatController combat;
    readonly StarterAssets.FirstPersonController motor;
    readonly ThirdPersonAnimationTest third;
    readonly GroundedFeet feet;
    Vector3 previous,lean;
    float lastYaw,guardMix,shieldGuardMix,turnSpeed;
    // Metres the shield hand moves in a shield guard, in the body frame: across toward the middle, up, forward. The hand keeps
    // its turn, so the shield is carried up and across still upright.
    public static Vector3 ShieldGuardRaise=new(.13f,.15f,.07f);
    public float ShieldGuardShown=>shieldGuardMix;
    readonly Transform[] joints;
    readonly bool[] fingers;
    readonly Quaternion[] pose;
    readonly Quaternion[] previousPose, transitionPose;
    AttackDefinition priorAttack;
    int priorSequence;
    float aloft=1,leaving,priorProgress;
    Vector3 priorCenter,transitionCenter;
    float lowPhase;
    readonly bool[] upper;
    readonly Animator animator;
    readonly Transform hips;
    readonly Vector3 bind;
    readonly Inventory inventory;
    readonly NetworkTraveller remote;
    readonly CharacterController controller;
    readonly int spine;
    readonly Contact[] contacts;
    readonly struct Contact
    {
        readonly Transform bone;
        readonly Vector3 local;
        public Contact(Transform joint,Vector3 bindOffset)
        {
            bone=joint;
            local=joint.InverseTransformVector(bindOffset);
        }
        public float Height => bone.TransformPoint(local).y;
    }
    // ---- Super-prompt sections 3, 4 and 6: the free off hand, the body's lean and a cast's body drive -------------------
    // Review only: the pose as it was before each (the support grip on an empty hand; the spine-only lean; no cast drive).
    public static bool GripFreeHand,LegacyLean,StillCast;
    // An off hand with nothing in it beside a one-handed weapon: asked of the shared contract, never of the gear slots.
    public static bool FreeOffHand(CombatController actor)
    {
        if(!actor || GripFreeHand)return false;
        var h=CastingContext.HandsOf(actor);
        // Physically empty, beside a weapon in the other hand. (Without equipment's resolver the fallback cannot tell a
        // two-handed hold, so the item's own flags are asked.)
        return h.main && h.offEmpty && (CastingContext.Hands!=null || !(h.main.twoHanded || h.main.paired));
    }
    // The mirror case: the weapon is carried in the off hand (a staff or other conduit held left) and the main hand has
    // nothing, yet the weapon's clips close that hand on a haft that is not there.
    public static bool FreeMainHand(CombatController actor)
    {
        if(!actor || GripFreeHand || CastingContext.Hands==null)return false;
        var h=CastingContext.HandsOf(actor);
        return h.off && h.mainEmpty && actor.Weapon;
    }
    // What the pose writer last applied, for trials: overall lean (degrees forward, right), the share of the body's own
    // (clip) lean it took out, the free hand's weights and the cast drive (-1 gathered .. +1 driven through).
    public Vector2 LeanShown {get;private set;}
    public float FreeHand=>freeHand[0];
    public float FreeArm=>freeHand[0]*Mathf.SmoothStep(0,1,freeArm[0]);
    public float FreeMain=>freeHand[1];
    public float CastDrive=>castNow;
    // The cast's body profile in use (a school's or a kind's name), and what the drives added on the last frame:
    // degrees of pitch, of turn at the hips and at the chest, and metres the pelvis lowered.
    public string CastProfile=>castSpec.name;
    public Vector4 DriveShown {get;private set;}
    // 0-1: the limp, the guarded carriage and the deflection turn shown on the last frame.
    public float LimpShown {get;private set;}
    // Wading (CathedralTide): metres of water over the feet as the body feels it, eased, and how much of the wade is shown.
    public float WaterShown {get;private set;}
    public float WadeShown {get;private set;}
    float waterWant,armsWade,wadeBeat;int waterLook;
    public float CarriageShown {get;private set;}
    public float ParryShown {get;private set;}
    readonly int[][] arms={new int[4],new int[4]};
    readonly int[] legs=new int[6];
    readonly int chest,neck,hipsIndex;
    readonly Quaternion[] looseUpper=new Quaternion[2],looseLower=new Quaternion[2],looseHand=new Quaternion[2];
    readonly float[] freeHand=new float[2],freeArm=new float[2];
    Vector2 flat,leanNow,leanRate,leanBase,leanRef;
    float leanScale=1,leanOwn=1,castNow,castRate,slope,castCharge,sinkNow,sinkRate,pitchNow,pitchRate,parryKick;
    int deflections=-1;
    bool leanBegun;
    InjuryState injury;HitReaction hurt;InjuryPosture hurtPose;AbilityCaster caster;bool looked;
    CastBody castSpec=CastBody.Plain;
    // ---- Section 6: how the body gathers and lets go for a cast. One profile per school (and a few kinds of spell), so
    // that a watcher can tell them apart without the effect: metres the stance lowers, degrees the hips and the casting
    // shoulder turn away in the gather, the chest's pitch in the gather, what the release drives back through, and the
    // spring it all moves on (rad/s, damping). charge: the gather deepens as the charge builds.
    public struct CastBody
    {
        public string name;public float sink,hipAway,chestAway,gatherPitch,driveHip,driveChest,drivePitch,w,z;public bool charge;
        // What the arms do (CastSchoolArms), and how much of it: a toggle is a brief activation.
        public CastSchoolArms.School arms;public float armSize;
        public static readonly CastBody Plain=new CastBody{name="Plain",sink=.045f,hipAway=9,chestAway=8,gatherPitch=1.5f,driveHip=5,driveChest=7,drivePitch=5,w=13,z=.6f};
        CastBody Scaled(float k,float quick,string tag)
        {
            var c=this;c.name+=tag;c.sink*=k;c.hipAway*=k;c.chestAway*=k;c.gatherPitch*=k;c.driveHip*=k;c.driveChest*=k;c.drivePitch*=k;c.w*=quick;c.armSize=(c.armSize<=0?1:c.armSize)*Mathf.Lerp(k,1,.3f);return c;
        }
        public static CastBody For(AbilityDefinition a)
        {
            var c=Plain;
            if(a==null)return c;
            string id=a.id??"";
            bool ward=a.targeting==AbilityTargeting.Self && (id.Contains("barrier") || id.Contains("armor") || id.Contains("shield") || id.Contains("ward") || id.Contains("guard"));
            if(id.Contains("summon"))
                // Summoning: a deliberate placement, slow, reaching down to the ground.
                c=new CastBody{arms=CastSchoolArms.School.Summoning,name="Summoning",sink=.05f,hipAway=2,chestAway=2,gatherPitch=7,driveHip=1,driveChest=2,drivePitch=3,w=6,z=.95f};
            else if(ward)
                // Defence: a braced guard. It lowers and holds; nothing is thrown.
                c=new CastBody{arms=CastSchoolArms.School.Defence,name="Defence",sink=.05f,hipAway=0,chestAway=0,gatherPitch=2,driveHip=0,driveChest=0,drivePitch=-1,w=16,z=.8f};
            else if(a.Heals)
                // Healing: gathers inward, then opens to give.
                c=new CastBody{arms=CastSchoolArms.School.Healing,name="Healing",sink=.02f,hipAway=0,chestAway=0,gatherPitch=5,driveHip=0,driveChest=0,drivePitch=-3,w=8,z=.9f};
            else switch(a.discipline)
            {
                // Fire: a sweeping release, the chest carried well through.
                case AbilityDiscipline.Pyromancy:c=new CastBody{arms=CastSchoolArms.School.Fire,name="Fire",sink=.04f,hipAway=8,chestAway=12,gatherPitch=1,driveHip=8,driveChest=14,drivePitch=3,w=11,z=.55f};break;
                // Lightning: a small gather and a sharp snap.
                case AbilityDiscipline.StormMagic:c=new CastBody{arms=CastSchoolArms.School.Lightning,name="Lightning",sink=.02f,hipAway=4,chestAway=6,gatherPitch=0,driveHip=3,driveChest=9,drivePitch=4,w=24,z=.5f};break;
                // Ice: a controlled extension, slow, no overshoot, straight ahead.
                case AbilityDiscipline.Cryomancy:c=new CastBody{arms=CastSchoolArms.School.Ice,name="Ice",sink=.03f,hipAway=3,chestAway=3,gatherPitch=1,driveHip=2,driveChest=3,drivePitch=8,w=7,z=.95f};break;
                // Arcane: rotation, hips and shoulders wound and unwound.
                case AbilityDiscipline.Arcana:c=new CastBody{arms=CastSchoolArms.School.Arcane,name="Arcane",sink=.035f,hipAway=13,chestAway=12,gatherPitch=0,driveHip=11,driveChest=12,drivePitch=2,w=12,z=.6f};break;
                // Divine: an open posture, the chest lifted and the stance rising.
                case AbilityDiscipline.DivineMagic:c=new CastBody{arms=CastSchoolArms.School.Divine,name="Divine",sink=-.012f,hipAway=0,chestAway=0,gatherPitch=-5,driveHip=0,driveChest=0,drivePitch=-2,w=8,z=.9f};break;
                // Dark: restrained tension, hunched and held in.
                case AbilityDiscipline.Necromancy:case AbilityDiscipline.ShadowArts:c=new CastBody{arms=CastSchoolArms.School.Dark,name="Dark",sink=.03f,hipAway=7,chestAway=10,gatherPitch=-3,driveHip=3,driveChest=5,drivePitch=2,w=9,z=.95f};break;   // drawn in and turned away, pulling
                // Gravity: a weight pressed down from above; the body settles under it.
                case AbilityDiscipline.GravityMagic:c=new CastBody{arms=CastSchoolArms.School.Gravity,name="Gravity",sink=.055f,hipAway=2,chestAway=2,gatherPitch=-2,driveHip=1,driveChest=2,drivePitch=7,w=9,z=.8f};break;
                // Earth: a grounded push, the lowest stance of any school, driven straight ahead from the legs.
                case AbilityDiscipline.EarthMagic:c=new CastBody{arms=CastSchoolArms.School.Earth,name="Earth",sink=.095f,hipAway=1,chestAway=1,gatherPitch=4,driveHip=0,driveChest=1,drivePitch=10,w=10,z=.75f};break;
                // Wind: wound up across the body and unwound through a whole turn of the shoulders.
                case AbilityDiscipline.WindMagic:c=new CastBody{arms=CastSchoolArms.School.Wind,name="Wind",sink=.025f,hipAway=10,chestAway=17,gatherPitch=0,driveHip=10,driveChest=19,drivePitch=2,w=10,z=.5f};break;
                case AbilityDiscipline.UtilityMagic:c=Plain.Scaled(.6f,1,"");c.name="Utility";break;
            }
            var mode=CastRules.Mode(a);
            // A toggle is a brief activation; a charge deepens as it builds; a channel is held (see the pose writer).
            if(mode==CastMode.Toggle)c=c.Scaled(.5f,1.5f," toggle");
            else if(mode==CastMode.Charge){c.charge=true;c.name+=" charge";c.sink=Mathf.Max(c.sink,.035f);}   // a charge plants as it builds, whatever its school
            else if(mode==CastMode.Hold)c.name+=" channel";
            return c;
        }
    }
    // The arms' share of a cast, by school, laid over the cast gesture once it has been applied (LiveCharacterAnimation).
    CastSchoolArms schoolArms;
    float thinOff;
    CastSchoolArms.School armsNow;float armsSize=1;
    public CastSchoolArms SchoolArms=>schoolArms;
    // R3.20: a thin wand carried in the off hand is held in the weapon grip's own finger shape (the same the main hand
    // closes on it with). The off hand's hold (MeleeContact.Carry, laid on after the pose) is a full clench made for a
    // torch's haft: on a shaft this thin it closed the fingers through it.
    void ThinHold(float dt)
    {
        if(!HasPose("Hand_GripX"))return;
        var carried=CastingContext.HandsOf(combat).off;
        thinOff=Mathf.MoveTowards(thinOff,carried && carried.conduit==ConduitKind.Wand && !combat.HeldTwoHanded?1:0,dt*6);
        if(thinOff<=0)return;
        var grip=strikes.clips["Hand_GripX"].rotations;
        for(int i=arms[0][3]+1;i<joints.Length && fingers[i];i++)joints[i].localRotation=Quaternion.Slerp(joints[i].localRotation,grip[i],thinOff);
        WeaponHold.OpenLeft(combat,carried);
    }
    // Both arms and hands as the two-handed hold left them, before any cast gesture is laid over (called between
    // WeaponHold.After and CombatController.AfterPose).
    Transform[] heldBones;Quaternion[] heldPose;int heldFrame=-1;float heldBack;
    // 2026-12-21: a guard behind a shield on the off arm is the shield's. The weapon stays in its ready stance (the weapon's
    // own block is not layered, in Evaluate) and the shield arm is lifted and brought in across the body, so the shield
    // covers the chest and face instead of the sword going up. Laid last, over every other arm layer (LiveCharacterAnimation).
    public void ShieldGuardArm()
    {
        if(!combat || shieldGuardMix<=0 || !combat.Shielded || combat.Braced)return;
        var visual=animator.transform;
        var a=joints[arms[0][1]];var b=joints[arms[0][2]];var c=joints[arms[0][3]];
        float w=Mathf.SmoothStep(0,1,shieldGuardMix)*combat.Blend;
        // The shield is taken up again where it is lifted to, by its own handle and with a straight wrist (WeaponHold.Bear).
        if(WeaponHold.Lift(combat,visual.rotation*ShieldGuardRaise*w))return;
        var keep=c.rotation;
        WeaponHold.Reach(a,b,c,c.position+visual.rotation*ShieldGuardRaise*w,b.position-(a.position+c.position)*.5f);
        c.rotation=keep;
    }
    // Wading with a weapon in both hands: raised out of the water, both arms as one about the line of the shoulders, so neither
    // hand leaves its grip. After WeaponHold has set that grip.
    public void WadeHaft()
    {
        if(LegacyLean || armsWade<=.001f || !combat || !combat.Weapon || combat.Blend<=.01f || !combat.HeldTwoHanded)return;
        var la=joints[arms[0][1]];var ra=joints[arms[1][1]];
        float up=Mathf.Lerp(20,60,Mathf.InverseLerp(.8f,1.2f,WaterShown))*armsWade*combat.Blend-2.5f*wadeBeat*armsWade;
        var raise=Quaternion.AngleAxis(-up,(ra.position-la.position).normalized);
        la.rotation=raise*la.rotation;ra.rotation=raise*ra.rotation;
    }
    public void HoldSnapshot()
    {
        if(!combat || !animator || !(combat.HeldTwoHanded && combat.Weapon))return;
        if(heldBones==null)
        {
            var list=new System.Collections.Generic.List<Transform>();
            foreach(var id in new[]{HumanBodyBones.LeftShoulder,HumanBodyBones.RightShoulder})
            {
                var root=animator.GetBoneTransform(id);
                if(!root)continue;
                foreach(HumanBodyBones each in System.Enum.GetValues(typeof(HumanBodyBones)))
                {
                    if(each==HumanBodyBones.LastBone)continue;
                    var t=animator.GetBoneTransform(each);
                    if(t && t.IsChildOf(root))list.Add(t);
                }
            }
            heldBones=list.ToArray();heldPose=new Quaternion[heldBones.Length];
        }
        // Only the hold itself is kept: while nothing is cast, struck, guarded or suffered, and not while a cast's
        // hold is still being let go.
        var conduit=combat.Contact!=null?combat.Contact.Model:null;
        bool quiet=conduit && WeaponHold.Joined(combat) && combat.Attack==null && !combat.Guarding && combat.ExtraPose==null && combat.CastGesture.Weight<=0 && (schoolArms==null || schoolArms.Weight<=0) && heldBack<=0;
        if(!quiet)return;
        for(int i=0;i<heldBones.Length;i++)heldPose[i]=heldBones[i].localRotation;
        heldFrame=Time.frameCount;
        // Where the second hand is on the conduit, as the hold has just put it.
        schoolArms??=new CastSchoolArms(animator);schoolArms.Rest(1,conduit);
    }
    public void CastArms(float dt)
    {
        if(!combat || !animator)return;
        ThinHold(dt);
        schoolArms??=new CastSchoolArms(animator);
        if(castSpec.arms!=CastSchoolArms.School.None){armsNow=castSpec.arms;armsSize=castSpec.armSize<=0?1:castSpec.armSize;}
        var gesture=combat.CastGesture;
        bool raised=gesture.Weight>0;
        bool stop=StillCast || combat.Attack!=null || combat.Guarding || combat.Phase==CombatPhase.Hit || combat.Phase==CombatPhase.Stagger || combat.Phase==CombatPhase.Disabled
            || gesture.Showing.StartsWith("CastBroken");
        var held=CastingContext.HandsOf(combat);
        int side=gesture.Style==CastPose.Kind.Hand || gesture.Style==CastPose.Kind.Symbol?0:1;
        bool joined=gesture.Style==CastPose.Kind.Both || combat.HeldTwoHanded && combat.Weapon;
        bool otherEmpty=!joined && (side==0?held.mainEmpty || !combat.Weapon:held.offEmpty);
        // Both hands on one conduit: the hold as it stands while nothing is cast is what a cast keeps (the cast gesture
        // took the second hand 40 cm off a greatstaff's shaft; RigCheck.Nine).
        // The cast poses are one-handed: they stand a greatstaff upright at the side, where its place for the second
        // hand is 1.7 to 2 arm lengths from that shoulder (RigCheck.Nine). With both hands on it the arms keep the hold
        // they had as the cast began (HoldSnapshot), carried by the body's own cast, and the school's motion is made
        // from there by both hands, as far as the second can follow. The hold is let go over a fifth of a second after.
        bool both=combat.HeldTwoHanded && combat.Weapon && WeaponHold.Joined(combat) && combat.Attack==null && !combat.Guarding && heldFrame>=0;
        if(!both){schoolArms.Forget();heldBack=0;}
        else
        {
            heldBack=raised || schoolArms.Weight>0?1:Mathf.MoveTowards(heldBack,0,dt*5);
            if(heldBack>0)
            {
                float k=Mathf.SmoothStep(0,1,heldBack);
                for(int i=0;i<heldBones.Length;i++)heldBones[i].localRotation=Quaternion.Slerp(heldBones[i].localRotation,heldPose[i],k);
            }
        }
        schoolArms.Apply(raised || schoolArms.Weight>0?armsNow:CastSchoolArms.School.None,armsSize,raised?Mathf.Max(0,-castNow):0,raised?Mathf.Max(0,castNow):0,side,side==1?combat.Weapon && !held.mainEmpty:!held.offEmpty,otherEmpty,joined,stop,dt);
        if(both)schoolArms.Hold(1,heldBack);
        if(schoolArms.Weight<=0 && !raised)armsNow=CastSchoolArms.School.None;
    }
    static Quaternion At(Cycle clip,float t,int i)
    {
        float f=Mathf.Repeat(t,1.0001f)*clip.frames;int a=Mathf.Min(clip.frames-1,(int)f);int n=clip.rotations.Length/(clip.frames+1);
        return Quaternion.Slerp(clip.rotations[a*n+i],clip.rotations[(a+1)*n+i],f-a);
    }
    // Overall lean for a speed straight ahead (m/s): the person's table, walk 3-6, run 7-12, sprint 15-22 degrees.
    static float LeanAhead(float s)=>s<=2?2.3f*s:s<=4?4.6f+2.5f*(s-2):Mathf.Min(20,9.6f+4.5f*(s-4));
    // A damped spring stepped exactly, so the motion is the same at any frame rate.
    static void Spring(ref float x,ref float v,float target,float w,float z,float dt)
    {
        if(dt<=0)return;
        float d=x-target,wd=w*Mathf.Sqrt(1-z*z),e=Mathf.Exp(-z*w*dt),c=Mathf.Cos(wd*dt),s=Mathf.Sin(wd*dt),b=(v+z*w*d)/wd;
        x=target+e*(d*c+b*s);
        v=e*((b*wd-z*w*d)*c-(d*wd+z*w*b)*s);
        if(Mathf.Abs(x-target)<.01f && Mathf.Abs(v)<.05f){x=target;v=0;}
    }
    // The line from pelvis to neck against the body's own frame: degrees forward, degrees to the right.
    Vector2 Line(Transform visual)
    {
        var u=visual.InverseTransformDirection(joints[neck].position-hips.position);
        return new Vector2(Mathf.Atan2(u.z,u.y),Mathf.Atan2(u.x,u.y))*Mathf.Rad2Deg;
    }
    // Where the bank's pose puts a joint against the pelvis's parent (no transforms read: the pose is not applied yet).
    Quaternion Posed(int i)
    {
        var q=pose[i];
        for(var t=joints[i].parent;t && t!=hips.parent;t=t.parent)
        {
            int k=Array.IndexOf(joints,t);
            q=(k<0?t.localRotation:pose[k])*q;
        }
        return q;
    }
    static void Leg(Transform hip,Transform knee,Transform foot,Vector3 target,Quaternion aim,Vector3 forward)
    {
        var h=hip.position;
        float a=Vector3.Distance(h,knee.position),b=Vector3.Distance(knee.position,foot.position);
        var to=target-h;
        float d=Mathf.Clamp(to.magnitude,Mathf.Abs(a-b)+.001f,a+b-.0005f);
        var axis=to.normalized;
        float along=(a*a-b*b+d*d)/(2*d);
        var pole=Vector3.ProjectOnPlane(knee.position-h,axis);
        if(pole.sqrMagnitude<1e-6f)pole=Vector3.ProjectOnPlane(forward,axis);
        var k=h+axis*along+pole.normalized*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
        hip.rotation=Quaternion.FromToRotation(knee.position-h,k-h)*hip.rotation;
        knee.rotation=Quaternion.FromToRotation(foot.position-knee.position,h+axis*d-knee.position)*knee.rotation;
        foot.rotation=aim;
    }
    readonly Vector3[] footPin=new Vector3[2],footOff=new Vector3[2];
    readonly Vector3[] footFrom=new Vector3[2];
    readonly float[] footStep={-1,-1};
    readonly int[] toes={-1,-1};
    readonly bool[] footDown=new bool[2];
    readonly Vector3[] footLast=new Vector3[2];bool footSeen;
    int footFrame=-9;float footYaw,strideKept,plantShown=1;
    // Holds the thumb tips to their hinge once more, after the poses laid over the limited hand (LiveCharacterAnimation).
    // The last write of the frame to the body's bones. PoseFinished tells a trial that the pose is finished (RigCheck.Nine
    // compares the bones at the end of the frame with what they were here: one writer per bone, R2.11).
    public static System.Action<DungeonGait> PoseFinished;
    public void LimitTips(){WornFists();Joints?.Tips(joints);Tuck();PoseFinished?.Invoke(this);}
    // A weapon worn on the fist is made round the closed fist and does not bend: the hand in it is that fist, whatever it does.
    void WornFists()
    {
        if(!HasPose("Hand_Fist"))return;
        var fist=strikes.clips["Hand_Fist"].rotations;
        for(int hand=0;hand<2;hand++)
        {
            if(combat==null || combat.Contact==null || !combat.Contact.WornOn(hand==0))continue;
            for(int i=arms[hand][3]+1;i<joints.Length && fingers[i];i++)joints[i].localRotation=fist[i];
        }
    }
    // The person, 2026-12-23: the little finger stood up from the closed fist. Its knuckle lies 15 mm ahead of the ring finger's as the
    // body was modelled; as the hand closes it goes back and in beside it (metres, in the hand's own axes, right hand; mirrored in x for
    // the left). Zero on an open hand, worked out from the pose each time, so it never creeps.
    public static readonly Vector3 LittleTuck=new(-.002f,-.016f,-.010f);
    // On a handle it only comes in along the handle, beside the ring finger: drawn back as well, it would not reach round it.
    public static readonly Vector3 LittleOnHandle=new(0,-.002f,-.010f);
    readonly float[] onHandle={-1,-1};
    readonly int[] little={-1,-1};readonly Vector3[] littleAt=new Vector3[2];readonly Quaternion[] littleOpen=new Quaternion[4];
    void BindTuck(SkinnedMeshRenderer skin)
    {
        if(!skin || !HasPose("Hand_Fist"))return;
        var bones=skin.bones;var bp=skin.sharedMesh.bindposes;
        for(int hand=0;hand<2;hand++)
        {
            string side=hand==0?"Left":"Right";
            int h=Array.FindIndex(bones,b=>b && b.name==side+"Hand"),a=Array.FindIndex(bones,b=>b && b.name==side+"Little1"),m=Array.FindIndex(bones,b=>b && b.name==side+"Little2");
            if(h<0 || a<0 || m<0)continue;
            littleAt[hand]=(bp[h]*bp[a].inverse).GetColumn(3);
            littleOpen[hand*2]=bp[h].rotation*Quaternion.Inverse(bp[a].rotation);littleOpen[hand*2+1]=bp[a].rotation*Quaternion.Inverse(bp[m].rotation);
            little[hand]=Array.IndexOf(bank.names,side+"Little1");
        }
    }
    // How far each hand's little finger is closed: 0 open, 1 the fist.
    float LittleClosed(int hand)
    {
        int i=little[hand];var fist=strikes.clips["Hand_Fist"].rotations;float is_=0,full=0;
        for(int j=0;j<2;j++){is_+=Quaternion.Angle(littleOpen[hand*2+j],joints[i+j].localRotation);full+=Quaternion.Angle(littleOpen[hand*2+j],fist[i+j]);}
        return full<1?0:Mathf.Clamp01(is_/full);
    }
    public void Tuck()
    {
        for(int hand=0;hand<2;hand++)
        {
            int i=little[hand];if(i<0)continue;
            bool holds=combat && combat.Contact!=null && combat.Contact.Grips(hand==0,combat.HeldTwoHanded);
            onHandle[hand]=onHandle[hand]<0?holds?1:0:Mathf.MoveTowards(onHandle[hand],holds?1:0,Time.deltaTime*6);
            float shut=LittleClosed(hand);
            var at=Vector3.Lerp(LittleTuck*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,.95f,shut)),LittleOnHandle*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.1f,.45f,shut)),onHandle[hand]);
            if(hand==0)at.x=-at.x;
            var t=joints[i];t.localPosition=littleAt[hand]+t.parent.InverseTransformVector(t.parent.rotation*at);
        }
    }
    Vector3 center;
    Vector2 direction=Vector2.up;
    float phase, idle, speed, air, landing, load;
    bool airborne;
    public float Phase => phase;
    public float ContactPhase {get;private set;}
    public string DebugPose => $"{locomotion} {phase:P0}   Planted {feet.Stance}   {speed:F2} m/s";
    string locomotion;

    public DungeonGait(Animator animator, CharacterController controller)
    {
        bank ??= new Bank(Resources.Load<TextAsset>("DungeonGait"));
        this.animator=animator;
        var skin=animator.GetComponentInChildren<SkinnedMeshRenderer>();
        this.controller=controller;
        remote=controller.GetComponent<NetworkTraveller>();
        motor=controller.GetComponent<StarterAssets.FirstPersonController>();
        third=controller.GetComponent<ThirdPersonAnimationTest>();
        feet=new GroundedFeet(animator,controller);
        lastYaw=controller.transform.eulerAngles.y;
        inventory=controller.GetComponent<Inventory>();
        joints=new Transform[bank.names.Length];
        fingers=new bool[joints.Length];
        pose=new Quaternion[joints.Length];
        previousPose=new Quaternion[joints.Length];
        transitionPose=new Quaternion[joints.Length];
        upper=new bool[joints.Length];
        var transforms=animator.GetComponentsInChildren<Transform>();
        spine=Array.IndexOf(bank.names,"Spine");
        chest=Array.IndexOf(bank.names,"Chest");neck=Array.IndexOf(bank.names,"Neck");hipsIndex=Array.IndexOf(bank.names,"Hips");
        var arm=new[]{"Shoulder","UpperArm","LowerArm","Hand"};
        for(int i=0;i<4;i++){arms[0][i]=Array.IndexOf(bank.names,"Left"+arm[i]);arms[1][i]=Array.IndexOf(bank.names,"Right"+arm[i]);}
        var leg=new[]{"LeftUpperLeg","LeftLowerLeg","LeftFoot","RightUpperLeg","RightLowerLeg","RightFoot"};
        for(int i=0;i<6;i++)legs[i]=Array.IndexOf(bank.names,leg[i]);
        toes[0]=Array.IndexOf(bank.names,"LeftToes");toes[1]=Array.IndexOf(bank.names,"RightToes");
        for(int i=0;i<joints.Length;i++)
        {
            var name=bank.names[i];
            fingers[i]=char.IsDigit(name[name.Length-1]);
            joints[i]=Array.Find(transforms,b=>b.name==name);
            if(!joints[i]) throw new InvalidDataException("Missing gait bone "+name);
        }
        for(int i=0;i<joints.Length;i++) upper[i]=joints[i].IsChildOf(joints[spine]);
        if(skin && HasPose("Hand_Fist"))Joints=new HandJoints(bank.names,joints,skin);
        BindTuck(skin);
        hips=joints[Array.IndexOf(bank.names,"Hips")];
        bind=hips.localPosition;
        // Sole points relative to the ankle and ball in the selected FBX bind.
        contacts=new Contact[6];
        for(int i=0;i<2;i++)
        {
            var foot=animator.GetBoneTransform(i==0?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot);
            var toe=animator.GetBoneTransform(i==0?HumanBodyBones.LeftToes:HumanBodyBones.RightToes);
            var facing=controller.transform.rotation;
            contacts[3*i]=new Contact(foot,facing*new Vector3(0,-.099f,-.022f));
            contacts[3*i+1]=new Contact(toe,facing*new Vector3(0,-.033f,0));
            contacts[3*i+2]=new Contact(toe,facing*new Vector3(0,-.032f,.057f));
        }
    }

    void Sample(Cycle clip,float t,float weight,bool upperOnly=false)
    {
        if(weight<=0)return;
        float f=Mathf.Clamp01(t)*clip.frames;
        int a=Mathf.Min(clip.frames-1,(int)f);
        float k=f-a;
        if(!upperOnly)center=Vector3.Lerp(center,Vector3.Lerp(clip.centers[a],clip.centers[a+1],k),weight);
        int offset=a*joints.Length;
        for(int i=0;i<joints.Length;i++)
        {
            if(upperOnly&&!upper[i])continue;
            var q=Quaternion.Slerp(clip.rotations[offset+i],clip.rotations[offset+i+joints.Length],k);
            pose[i]=weight>=1?q:Quaternion.Slerp(pose[i],q,weight);
        }
    }

    static float ActionWeight(AnimatorStateInfo s)
    {
        return s.IsName("Locomotion") || s.IsName("Jump") || s.IsName("Land") || s.IsName("Attack") ? 0 : 1;
    }

    public void Evaluate(float dt)
    {
        if(!combat)combat=controller.GetComponent<CombatController>();
        var world=Vector3.ProjectOnPlane((remote?remote.velocity:controller.velocity),Vector3.up);
        var desired=motor?motor.DesiredVelocity:world;
        var visual=animator.transform;
        bool free=third && third.IsThirdPerson && combat && !combat.Ready;
        var forecast=world*.18f+desired*.14f;
        var facing=controller.transform.rotation;
        if(free && forecast.sqrMagnitude>.01f)facing=Quaternion.LookRotation(forecast);
        if(motor && motor.Sliding)facing=Quaternion.LookRotation(motor.SlideVelocity);
        visual.rotation=Quaternion.RotateTowards(visual.rotation,facing,(free?510:1080)*dt);
        float yaw=visual.eulerAngles.y;
        float angular=dt>0?Mathf.DeltaAngle(lastYaw,yaw)/dt:0;
        lastYaw=yaw;
        turnSpeed=Mathf.Lerp(turnSpeed,angular,1-Mathf.Exp(-12*dt));
        var acceleration=dt>0?(world-previous)/dt:Vector3.zero;
        previous=world;
        lean=Vector3.Lerp(lean,Vector3.ClampMagnitude(visual.InverseTransformDirection(acceleration),28),1-Mathf.Exp(-9*dt));
        var v=visual.InverseTransformDirection((remote?remote.velocity:controller.velocity));
        var planar=new Vector2(v.x,v.z);
        float actual=planar.magnitude;
        float follow=1-Mathf.Exp(-18*dt);
        speed=Mathf.Lerp(speed,actual,follow);
        if(actual>.05f) direction=Vector2.Lerp(direction,planar/actual,follow);
        float burden=inventory?Mathf.Clamp01(inventory.currentWeight/Mathf.Max(1,inventory.MaxWeight)):0;
        load=Mathf.Lerp(load,burden,1-Mathf.Exp(-5*dt));
        var clips=bank.clips;
        var walk=clips["Walk"];
        var jog=clips["Jog"];
        var run=clips["Run"];
        var side=clips[direction.x<0?"StrafeLeft":"StrafeRight"];
        float jogMix=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.65f,3.75f,speed));
        float runMix=Mathf.SmoothStep(0,1,Mathf.InverseLerp(4,6,speed));
        // Water to the knee and over it: nobody runs in it. The step is a walk's, taken as fast as the ground really passes.
        if(--waterLook<=0){waterLook=6;waterWant=CathedralTide.Live && CathedralTide.Live.Pools.Count>0?CathedralTide.DepthAt(controller.transform.position):0;}
        WaterShown=Mathf.Lerp(WaterShown,waterWant,1-Mathf.Exp(-5*dt));
        float wade=(remote?remote.grounded:controller.isGrounded)?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.1f,.5f,WaterShown))*Mathf.Min(1,RigTuning.Live.wade):0;
        WadeShown=Mathf.MoveTowards(WadeShown,wade,dt*3);
        jogMix*=1-.75f*WadeShown;runMix*=1-WadeShown;
        float stride=Mathf.Lerp(Mathf.Lerp(walk.stride,jog.stride,jogMix),run.stride,runMix);
        bool back=direction.y<0;
        if(back)stride=clips["Back"].stride;
        // Match distance travelled, not a fixed clip timer. Blend cardinal velocities
        // in stride space so diagonals do not restart the supporting leg.
        float x=Mathf.Abs(direction.x)/side.stride;
        float z=Mathf.Abs(direction.y)/stride;
        float lateral=x/Mathf.Max(.001f,x+z);
        float move=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.04f,1.1f,speed))*Mathf.Clamp01(direction.magnitude);
        idle=Mathf.Repeat(idle+dt/3,1);
        float pivot=Mathf.Clamp01((Mathf.Abs(turnSpeed)-38)/180)*(1-move);
        locomotion=!(remote?remote.grounded:controller.isGrounded)?"Air":pivot>.2f?"Pivot":move<.1f?"Idle":
            lateral>.5f?(direction.x<0?"Strafe L":"Strafe R"):back?"Back":runMix>.5f?"Run":jogMix>.5f?"Jog":"Walk";
        phase=Mathf.Repeat(phase+dt*(Mathf.Min(3.1f,actual*(x+z))+pivot*1.35f),1);
        if(!looked && combat){looked=true;injury=InjuryState.Of(combat,false);hurt=combat.GetComponent<HitReaction>();hurtPose=combat.GetComponent<InjuryPosture>();caster=combat.GetComponent<AbilityCaster>();}
        if(combat && !injury && Time.frameCount%30==0){injury=InjuryState.Of(combat,false);hurt=combat.GetComponent<HitReaction>();hurtPose=combat.GetComponent<InjuryPosture>();}
        // Section 27: a limp. The hurt leg's time on the ground is hurried through and the sound leg's drawn out, so the
        // step on the hurt side is the short one; the footfalls still follow the distance covered.
        float limping=injury && !injury.Dead?injury.Limp*move*RigTuning.Live.injury:0;
        int hurtLeg=hurtPose?hurtPose.Side:1;
        float stepPhase=limping>0?Mathf.Repeat(phase-.3f*limping/(2*Mathf.PI)*Mathf.Sin(2*Mathf.PI*(phase-(hurtLeg>0?.25f:.75f))),1):phase;
        Sample(back?clips["Back"]:walk,stepPhase,1);
        if(!back)
        {
            Sample(jog,stepPhase,jogMix);
            Sample(run,stepPhase,runMix);
        }
        Sample(side,stepPhase,lateral);
        Sample(clips["Idle"],idle,1-move);
        if(pivot>.01f)Sample(clips[turnSpeed>0?"StrafeRight":"StrafeLeft"],phase,pivot*.43f);
        if(!(remote?remote.grounded:controller.isGrounded))
        {
            if(!airborne){airborne=true;air=0;}
            air+=dt;
            landing=0;
            float progress=Mathf.Clamp01(.5f-v.y/13);
            Sample(clips["Jump"],progress,Mathf.Clamp01(air*10));
        }
        else
        {
            if(airborne && air>.10f)landing=.36f;
            airborne=false;
            if(landing>0)
            {
                float t=1-landing/.36f;
                Sample(clips["Land"],t,Mathf.Clamp01(Mathf.Min(t*6,(1-t)*4)));
                landing=Mathf.Max(0,landing-dt);
            }
        }
        // The free off hand's arm is the body's own traversal arm (hanging at rest, swinging with the stride, thrown by a
        // jump or a landing), remembered here before the fighting layers put the weapon stance over the upper body.
        for(int hand=0;hand<2;hand++){looseUpper[hand]=Posed(arms[hand][1]);looseLower[hand]=pose[arms[hand][2]];looseHand[hand]=pose[arms[hand][3]];}
        if(combat && combat.Style && combat.Blend>0)
        {
            float amount=combat.Blend;
            float commitment=combat.Attack?.movingBody??.1f;
            // A strike plants the body, but only as far as the body is really standing: while it is still travelling
            // the legs keep their stride under the strike (planted legs over moving ground slide the whole way).
            var rigTune=RigTuning.Live;
            strideKept=rigTune.strideKeep*Mathf.SmoothStep(0,1,Mathf.InverseLerp(rigTune.strideFrom,rigTune.strideFull,actual));
            // The share changes over a fifth of a second, never in one frame: the legs are not thrown from their
            // stride into the stance (or back) when a strike begins or ends on the move.
            float plantNow=Mathf.Lerp(1,commitment,move)*(1-strideKept);
            plantShown=rigTune.strideKeep>0 && dt>0 && move>.05f?Mathf.MoveTowards(plantShown,plantNow,dt*5):plantNow;
            float body=(remote?remote.grounded:controller.isGrounded)?amount*plantShown:0;
            void Layer(string name,float t,float w)
            {
                if(!HasPose(name))return;
                var clip=strikes.clips[name];
                Sample(clip,t,body*w);
                if(body*w<1)Sample(clip,t,(amount-body)*w/(1-body*w),true);
            }
            Layer(combat.Style.stance,idle,1);
            guardMix=Mathf.MoveTowards(guardMix,combat.Guarding?1:0,dt*9);
            // A shield on the off arm guards instead of the weapon (the arm is lifted below, after the pose is set).
            bool shieldGuard=combat.Shielded && !combat.Braced;
            shieldGuardMix=Mathf.MoveTowards(shieldGuardMix,combat.Guarding && shieldGuard?1:0,dt*9);
            if(guardMix>0 && !shieldGuard)Layer(combat.Style.guard,idle,guardMix);
            if(combat.Attack!=null && !combat.Attack.fullBody)
            {
                // PoseProgress holds for a few hundredths of a second on impact; the strike itself never waits.
                Layer(combat.Attack.clip,combat.PoseProgress,1);
                if(combat.Elevation>0)Layer(combat.AimClip,combat.PoseProgress,combat.Elevation);
                if(combat.Pitch>38)Layer(combat.DeepClip,combat.PoseProgress,Mathf.InverseLerp(38,54,combat.Pitch));
                // A held heavy sinks further into its wind-up as the charge gathers, and breathes while it waits.
                if(combat.ChargeShown>0)
                    Layer(combat.Attack.clip+"Charge",.2f+.63f*Mathf.PingPong(Time.time*.9f,1),Mathf.SmoothStep(0,1,combat.ChargeShown));
                Enter(combat.Morphed?combat.EnterSpan:combat.ComboIndex>0?.22f:0);
            }
            else if(combat.Attack==null && combat.ExtraPose!=null)
            {
                float time=combat.ExtraTime;
                if(combat.ExtraPose=="Draw" && !combat.Weapon)time=1-time;
                // A quickstep is a whole-body clip: the feet are part of it.
                if(combat.ExtraWhole && HasPose(combat.ExtraPose))
                    Sample(strikes.clips[combat.ExtraPose],time,amount*Mathf.Clamp01(Mathf.Min(time*9,(1-time)*5)));
                // A cast's gesture pose (most spells borrow the sword's "Draw") is an arm and torso gesture: it does not
                // bring its own stance. Layered whole, it pulled both feet to the sword stance and back within a few
                // frames each time the cast changed phase, whatever was in the hands.
                else if(combat.Phase==CombatPhase.Switching && (combat.Casting || caster && caster.Stage!=CastStage.None))
                {
                    if(HasPose(combat.ExtraPose))Sample(strikes.clips[combat.ExtraPose],time,amount*Mathf.Clamp01(Mathf.Sin(time*Mathf.PI)*3),true);
                }
                else Layer(combat.ExtraPose,time,Mathf.Clamp01(Mathf.Sin(time*Mathf.PI)*3));
            }
        }
        // The person's playtest: a hit taken outside the fighting stance showed no reaction at all, because reactions only
        // layered over the stance. A flinch or stagger now also plays over standing and walking: upper body only on the
        // move, so the feet keep their step; the whole body when standing.
        if(combat && combat.Attack==null && (combat.ExtraPose=="Flinch" || combat.ExtraPose=="Stagger") && HasPose(combat.ExtraPose) && (!combat.Style || combat.Blend<1))
        {
            float time=combat.ExtraTime,loose=combat.Style?1-combat.Blend:1;
            float w=loose*Mathf.Clamp01(Mathf.Min(time*8,(1-time)*3));
            Sample(strikes.clips[combat.ExtraPose],time,w,move>.15f);
        }
        bool low=(remote?remote.low>0:motor && motor.Posture>0) && HasPose("LowIdle");
        if(low)
        {
            float weight=remote?remote.low:motor.Posture;
            float skid=Mathf.SmoothStep(0,1,remote?remote.slide:motor.SlideBlend);
            string prefix=combat && combat.Weapon?"Armed":"";
            locomotion=remote?"Low":motor.PostureName;
            lowPhase=Mathf.Repeat(lowPhase+dt*(Mathf.Min(actual,2.25f)/.85f+pivot*.95f),1);
            float gait=Mathf.Max(move,pivot*.55f);
            // One posture blend; the authored cycles only replace the low pose.
            var lowClips=strikes.clips;
            Sample(lowClips[prefix+"LowIdle"],idle,weight);
            Sample(lowClips[prefix+(back?"LowBack":"LowForward")],lowPhase,weight*gait);
            // The baked low side cycles carry their feet the other way round from the standing strafes
            // (QA-008: LowLeft's planted foot travels left), so the names are crossed here.
            Sample(lowClips[prefix+((pivot>move?turnSpeed:direction.x)<0?"LowRight":"LowLeft")],
                lowPhase,weight*gait*(pivot>move?1:lateral));
            Sample(lowClips[prefix+"Slide"],Mathf.Repeat((remote?remote.skidTime:motor.SlideTime)/.79f,1),skid);
        }
        if(combat && combat.Attack!=null && combat.Attack.fullBody && HasPose(combat.Attack.clip))
        {
            // The authored strike replaces the crouch, slide or jump beneath it for its whole length.
            // An aerial strike that reaches the floor hands its legs back to the landing underneath.
            bool flying=combat.Attack.context==AttackContext.Air;
            aloft=flying?Mathf.MoveTowards(aloft,(remote?remote.grounded:controller.isGrounded)?0:1,dt*7):1;
            var strike=strikes.clips[combat.Attack.clip];
            // A stepping strike thrown while the body keeps travelling (back-pedalling, strafing) leaves the legs their stride.
            var context=combat.Attack.context;
            if(!low && !flying && (context==AttackContext.Standing || context==AttackContext.Backpedal || context==AttackContext.StrafeLeft || context==AttackContext.StrafeRight))
                aloft*=1-strideKept;
            Sample(strike,combat.PoseProgress,combat.Blend*aloft);
            if(aloft<1)Sample(strike,combat.PoseProgress,combat.Blend,true);
            if(combat.Elevation>0 && HasPose(combat.AimClip))
            {
                var aimed=strikes.clips[combat.AimClip];
                Sample(aimed,combat.PoseProgress,combat.Elevation*combat.Blend*aloft);
                if(aloft<1)Sample(aimed,combat.PoseProgress,combat.Elevation*combat.Blend,true);
            }
            Enter(.16f);
        }
        else aloft=1;
        // A strike that was cut short (withdrawn, stepped out of, struck) also leaves through the pose it was in.
        if(combat && combat.Attack==null && priorAttack!=null)
        {
            // Leave every strike through the pose it ended in, not with a cut: a strike that ran its whole length still
            // ended a few centimetres from the stance (the hand jumped 2 to 9 cm in the frame it ended; RigCheck.Nine).
            Array.Copy(previousPose,transitionPose,pose.Length);
            transitionCenter=priorCenter;
            leaving=.2f;
        }
        if(leaving>0 && combat && combat.Attack==null)
        {
            float hold=Mathf.SmoothStep(0,1,leaving/.2f);
            for(int i=0;i<pose.Length;i++)pose[i]=Quaternion.Slerp(pose[i],transitionPose[i],hold);
            center=Vector3.Lerp(center,transitionCenter,hold);
            leaving=Mathf.Max(0,leaving-dt);
        }
        else if(combat && combat.Attack!=null)leaving=0;
        void Enter(float span)
        {
            if(priorAttack!=combat.Attack || priorSequence!=combat.Sequence)
            {
                Array.Copy(previousPose,transitionPose,pose.Length);
                transitionCenter=priorCenter;
            }
            float into=combat.Progress-combat.EnterFrom;
            if(span<=0 || into>=span)return;
            float enter=Mathf.SmoothStep(0,1,into/span);
            for(int i=0;i<pose.Length;i++)pose[i]=Quaternion.Slerp(transitionPose[i],pose[i],enter);
            center=Vector3.Lerp(transitionCenter,center,enter);
        }
        priorAttack=combat?.Attack;
        if(priorAttack!=null)priorProgress=combat.Progress;
        priorSequence=combat?combat.Sequence:0;
        // Every frame, so that a strike can start from whatever was on screen.
        Array.Copy(pose,previousPose,pose.Length);
        priorCenter=center;
        if(LegacyLean)pose[spine]*=Quaternion.Euler(8*load+lean.z*.26f,0,-lean.x*.25f-Mathf.Clamp(turnSpeed*.018f,-5,5)*move);
        var state=animator.GetCurrentAnimatorStateInfo(0);
        float action=ActionWeight(state);
        float transition=0;
        if(animator.IsInTransition(0))
        {
            transition=animator.GetAnimatorTransitionInfo(0).normalizedTime;
            var next=animator.GetNextAnimatorStateInfo(0);
            action=Mathf.Lerp(action,ActionWeight(next),transition);
            if(next.IsName("Attack"))Sample(clips["Reach"],next.normalizedTime,transition,true);
        }
        if(state.IsName("Attack"))Sample(clips["Reach"],state.normalizedTime,1-transition,true);
        // An interaction still fading out must not displace an active hand sweep.
        if(low || combat && (combat.Attack!=null || combat.Guarding || combat.ExtraPose!=null))action=0;
        if(combat && combat.Attack!=null && combat.Attack.fullBody)low=false;
        hips.localPosition=bind+hips.parent.InverseTransformVector(visual.rotation*center);
        for(int i=0;i<joints.Length;i++)
        {
            var joint=joints[i];
            joint.localRotation=upper[i] && action>0?Quaternion.Slerp(pose[i],joint.localRotation,action):pose[i];
        }
        bool grounded=remote?remote.grounded:controller.isGrounded;
        bool skidding=remote?remote.slide>0:motor && motor.SlideBlend>0;
        bool engaged=combat && (combat.Attack!=null || combat.Guarding || combat.ExtraPose!=null);
        var tune=RigTuning.Live;
        float hurting=injury && !injury.Dead?injury.Guard*tune.injury:0;
        // ---- Section 3: a hand with nothing in it beside a weapon in the other. The stance, guard and strike clips were
        // authored with both hands closed on the weapon; with nothing in a hand it showed as a raised fist gripping air.
        // Out of an action the arm is the body's traversal arm (standing, or the bare-handed crouch and slide); in a
        // strike, guard or reaction it keeps the clip's arm, which balances the blow; the fingers are relaxed (below,
        // after the hand shapes are carried). Asked of the shared contract (physically empty), never of the gear slots.
        float crouchW=low?(remote?remote.low:motor.Posture):0;
        float slideW=low?Mathf.SmoothStep(0,1,remote?remote.slide:motor.SlideBlend):0;
        float slideAt=low?Mathf.Repeat((remote?remote.skidTime:motor.SlideTime)/.79f,1):0;
        float stepMix=Mathf.Max(move,pivot*.55f);
        Quaternion Bare(int i)
        {
            var book=strikes.clips;
            var q=Quaternion.Slerp(At(book["LowIdle"],idle,i),At(book[back?"LowBack":"LowForward"],lowPhase,i),stepMix);
            return slideW>0?Quaternion.Slerp(q,At(book["Slide"],slideAt,i),slideW):q;
        }
        for(int hand=0;hand<2;hand++)
        {
            bool empty=combat && combat.Blend>0 && (hand==0?FreeOffHand(combat):FreeMainHand(combat));
            freeHand[hand]=Mathf.MoveTowards(freeHand[hand],empty?1:0,dt*6);
            freeArm[hand]=Mathf.MoveTowards(freeArm[hand],empty && !engaged?1:0,dt*(engaged?9:3.2f));
            if(freeHand[hand]<=0 || freeArm[hand]<=0)continue;
            // A hurt body keeps its empty arm nearer the torso: some of the stance's raised arm is let back in.
            float w=freeHand[hand]*Mathf.SmoothStep(0,1,freeArm[hand])*(1-action)*(1-.35f*hurting);
            var upperArm=joints[arms[hand][1]];
            var aim=hips.parent.rotation*looseUpper[hand];Quaternion fore=looseLower[hand],wrist=looseHand[hand];
            if(crouchW>0 && HasPose("LowIdle") && HasPose("Slide"))
            {
                aim=Quaternion.Slerp(aim,upperArm.parent.rotation*Bare(arms[hand][1]),crouchW);
                fore=Quaternion.Slerp(fore,Bare(arms[hand][2]),crouchW);wrist=Quaternion.Slerp(wrist,Bare(arms[hand][3]),crouchW);
            }
            upperArm.rotation=Quaternion.Slerp(upperArm.rotation,aim,w);
            joints[arms[hand][2]].localRotation=Quaternion.Slerp(joints[arms[hand][2]].localRotation,fore,w);
            joints[arms[hand][3]].localRotation=Quaternion.Slerp(joints[arms[hand][3]].localRotation,wrist,w);
        }
        // ---- Section 4: lean and weight transfer. The overall lean (pelvis to neck) follows the body's own smoothed
        // velocity, its acceleration and braking, its turn rate and the slope, through a damped spring; it is shared
        // between pelvis, spine and chest, and the legs are solved back onto the feet the gait placed. Every number is
        // in RigTuning (Inspector).
        if(!LegacyLean)
        {
            flat=Vector2.Lerp(flat,new Vector2(v.x,v.z),1-Mathf.Exp(-10*dt));
            // A weapon stance already crouches the body forward: it takes a little less.
            float armed=combat && combat.Weapon?Mathf.Lerp(1,tune.leanArmed,combat.Blend):1;
            float ahead=flat.y>=0?tune.leanAhead.Evaluate(flat.y)*armed:-tune.leanBack*Mathf.Clamp(-flat.y/4,0,1.25f);
            float aside=tune.leanAside*Mathf.Clamp(flat.x/4,-1.25f,1.25f);
            // Into a turn, by how hard the path curves; with and against a change of speed; into a slope; under a load.
            aside+=Mathf.Clamp(turnSpeed*flat.magnitude*tune.leanTurn,-tune.leanTurnMost,tune.leanTurnMost);
            ahead+=Mathf.Clamp(lean.z*tune.leanChange.x,-tune.leanChangeMost.x,tune.leanChangeMost.x)+tune.leanLoad*load;
            aside+=Mathf.Clamp(lean.x*tune.leanChange.y,-tune.leanChangeMost.y,tune.leanChangeMost.y);
            slope=Mathf.Lerp(slope,grounded && actual>.6f?Mathf.Clamp(v.y/actual,-.5f,.6f):0,1-Mathf.Exp(-6*dt));
            ahead+=slope*tune.leanSlope;
            var want=new Vector2(ahead,aside);
            // A settling dead zone, then one limit for any direction.
            float size=want.magnitude;
            want=size<tune.leanDeadZone?Vector2.zero:want*((size-tune.leanDeadZone)/size);
            float over=want.x*want.x/(tune.leanLimit.x*tune.leanLimit.x)+want.y*want.y/(tune.leanLimit.y*tune.leanLimit.y);
            if(over>1)want/=Mathf.Sqrt(over);
            // Actions own their own body: a strike, guard, reaction, crouch, slide, jump or landing takes most of the lean
            // out and keeps the clip's own; a cast keeps some.
            var gesture=combat?combat.CastGesture:null;
            bool casting=gesture!=null && gesture.Weight>0;
            float scale=skidding?0:engaged?(combat.Guarding?tune.leanGuard:combat.Attack!=null?tune.leanStrike:tune.leanReaction):
                !grounded?tune.leanAir:landing>0?tune.leanLanding:low?tune.leanCrouch:casting?tune.leanCast:1;
            bool own=!engaged && !skidding && !low && grounded && landing<=0 && action<=0;
            leanScale=Mathf.MoveTowards(leanScale,scale,dt*4);
            leanOwn=Mathf.MoveTowards(leanOwn,own?1:0,dt*4);
            Spring(ref leanNow.x,ref leanRate.x,want.x*leanScale,tune.leanSpring.x,Mathf.Clamp(tune.leanSpring.y,.05f,.98f),dt);
            Spring(ref leanNow.y,ref leanRate.y,want.y*leanScale,tune.leanSpring.x,Mathf.Clamp(tune.leanSpring.y,.05f,.98f),dt);
            // The clips lean too (a run by 5 degrees bare-handed, by none under a weapon stance). The lean shown is
            // measured from the standing pose, so what the clip already has is taken out of what is added.
            var line=Line(visual);
            if(!leanBegun){leanBegun=true;leanBase=leanRef=line;}
            leanBase=Vector2.Lerp(leanBase,line,1-Mathf.Exp(-30*dt));
            if(own && move<.02f && pivot<.02f)leanRef=Vector2.Lerp(leanRef,line,1-Mathf.Exp(-3*dt));
            var add=Vector2.ClampMagnitude(leanNow-(leanBase-leanRef)*leanOwn,24);
            LeanShown=leanNow;
            float hipTurn=0,chestTurn=0,sink=0;Vector2 push=default;
            // ---- Section 6, casts: the body gathers (the stance lowers, the hips turn a little away, the casting shoulder
            // is drawn back) and drives back through on release, then recovers. Each school has its own profile (CastBody).
            // A quick cast only has time for a short gather; a channel holds a part of its gather and works at it; a
            // charge deepens as it builds; a toggle is a brief activation.
            var spell=caster?caster.Pending:null;
            var stage=caster?caster.Stage:CastStage.None;
            if(spell!=null){castSpec=CastBody.For(spell);castCharge=Mathf.Clamp01(caster.Charge);}
            else
            {
                castCharge=Mathf.MoveTowards(castCharge,0,dt*4);
                if(!casting && Mathf.Abs(castNow)<.01f)castSpec=CastBody.Plain;
            }
            float drive=0;
            if(casting && !StillCast)drive=gesture.Showing.EndsWith("Ready")?-gesture.Weight:gesture.Showing.EndsWith("Release")?gesture.Weight:0;
            bool channel=spell!=null && stage==CastStage.Sustained && !StillCast;
            if(channel)drive=-.7f;
            // A charged skill that raises no casting arm (a weapon art paid in stamina) still loads the body while its
            // key is held: the gather is the body's alone.
            if(!casting && spell!=null && castSpec.charge && stage==CastStage.Windup && !StillCast)drive=-1;
            if(castSpec.charge && drive<0)drive*=.45f+.55f*castCharge;
            Spring(ref castNow,ref castRate,drive,castSpec.w,castSpec.z,dt);
            float gather=Mathf.Max(0,-castNow)*tune.castDrive,through=Mathf.Max(0,castNow)*tune.castDrive;
            // The casting side: the free or catalyst hand is the left; a raised weapon is the right.
            float sideOf=gesture!=null && (gesture.Style==CastPose.Kind.Hand || gesture.Style==CastPose.Kind.Symbol)?-1:1;
            float effort=channel?Mathf.Sin(Time.time*Mathf.PI*3.2f):castSpec.charge?Mathf.Sin(Time.time*Mathf.PI*18)*castCharge:0;
            hipTurn+=sideOf*(castSpec.hipAway*gather-castSpec.driveHip*through);
            chestTurn+=sideOf*(castSpec.chestAway*gather-castSpec.driveChest*through)+(channel?0:.7f)*effort*gather;
            sink+=castSpec.sink*gather-.004f*through+(channel?.008f*effort*gather:0);
            add.x+=castSpec.gatherPitch*gather+castSpec.drivePitch*through+(channel?1.2f*effort*gather:0);
            // ---- Section 6, strikes: the clips carry the swing; the body's commitment is added by weight. A light blow
            // barely plants; a heavy one loads the hips before it lands and follows through after; a finishing strike
            // most of all; a held charge sinks and coils further as it builds and trembles with the strain.
            float wantSink=0,wantPitch=0,strain=0;
            if(combat && combat.Attack!=null)
            {
                var blow=combat.Attack;float prog=combat.Progress,begins=Mathf.Max(.01f,blow.active.x),ends=Mathf.Max(blow.active.y,begins+.01f);
                float mass=Mathf.Clamp((combat.Weapon?combat.Weapon.weight:1.5f)/4f,.35f,1.5f);
                float force=(blow.context==AttackContext.Execution?1.3f:blow.heavy?1:.35f)*tune.strikeDrive;
                float loading=prog<begins?Mathf.SmoothStep(0,1,prog/begins):1-Mathf.SmoothStep(0,1,(prog-begins)/(ends-begins));
                float carry=prog<begins?0:Mathf.SmoothStep(0,1,(prog-begins)/(ends-begins))*(1-Mathf.SmoothStep(0,1,(prog-ends)/Mathf.Max(.01f,1-ends)));
                wantSink=.022f*force*mass*loading+.012f*force*carry;
                wantPitch=-1.5f*force*loading+4.5f*force*mass*carry;
                float charge=combat.ChargeShown*tune.strikeDrive;
                if(charge>0){wantSink+=.03f*charge;wantPitch-=2*charge;strain=.6f*Mathf.Sin(Time.time*Mathf.PI*16)*charge;}
            }
            // A deflection: the torso turns with the weapon that carries the blow aside, and the stance braces.
            if(combat)
            {
                if(deflections>=0 && combat.Deflections>deflections)parryKick=1;
                deflections=combat.Deflections;
            }
            parryKick=Mathf.MoveTowards(parryKick,0,dt*2.2f);
            float parry=parryKick*parryKick*(3-2*parryKick)*tune.parryDrive;
            ParryShown=parry;
            if(combat && combat.Phase==CombatPhase.Parry)wantSink+=.01f*tune.parryDrive;
            wantSink+=.02f*parry;wantPitch-=2.5f*parry;
            Spring(ref sinkNow,ref sinkRate,wantSink,16,.8f,dt);
            Spring(ref pitchNow,ref pitchRate,wantPitch,16,.7f,dt);
            sink+=sinkNow;add.x+=pitchNow;chestTurn+=strain+10*parry;hipTurn+=4*parry;
            // ---- Sections 26-27, the whole-body share (InjuryPosture lays the torso's own over this afterwards).
            // A limp: the pelvis drops over the hurt leg while it bears weight. A staff in the hand takes some of it.
            float bump=0;
            bool staff=combat && combat.Weapon && (combat.Weapon.conduit==ConduitKind.Staff || combat.Weapon.conduit==ConduitKind.Greatstaff);
            if(limping>.001f && grounded && !low)
            {
                float half=hurtLeg>0?(phase>=.5f?(phase-.5f)*2:-1):(phase<.5f?phase*2:-1);
                bump=half>=0?Mathf.Sin(half*Mathf.PI)*limping*leanOwn:0;
                sink+=.028f*bump*(staff?.6f:1);
                add.y+=hurtLeg*1.2f*bump;
            }
            LimpShown=bump;
            // Wading: the body leans into the water and drives through it from the hips, each side in turn with its leg.
            float deepW=Mathf.InverseLerp(.35f,1.15f,WaterShown),wading=WadeShown*leanOwn*RigTuning.Live.wade,beat=Mathf.Sin(2*Mathf.PI*phase);
            if(wading>.001f)
            {
                float go=wading*move*(back?-.5f:1);
                // With the water at the chin the body stands up tall again.
                float chin=1-Mathf.InverseLerp(.95f,1.2f,WaterShown);add.x+=(Mathf.Lerp(2,7,deepW)*(.15f+.85f*chin)-4.5f*(1-chin))*go;add.y+=(beat>0?-1:1)*beat*beat*2.6f*wading*move;
                hipTurn+=-beat*Mathf.Lerp(3,9,deepW)*wading*move;chestTurn+=beat*Mathf.Lerp(3,13,deepW)*wading*move;
                sink+=(.012f+.022f*deepW)*chin*wading*move;
                // Standing in it, the body gives a little to the swell.
                add.y+=Mathf.Sin(Time.time*1.3f)*1.1f*deepW*wading*(1-move);add.x+=Mathf.Sin(Time.time*.9f+1)*.8f*deepW*wading*(1-move);
            }
            // A blow: the pelvis gives away from it, the knees take some, and a blow to one side turns the body with it.
            if(hurt)
            {
                float jolt=hurt.Intensity*tune.injury;
                if(jolt>0)
                {
                    var src=hurt.LastLocal;
                    push-=new Vector2(src.x,src.z)*.05f*jolt;
                    sink+=(src.z<0?.04f:.025f)*jolt;
                    hipTurn+=src.x*5*jolt;chestTurn+=src.x*6*jolt;
                }
            }
            // Injured carriage by what is held, out of any action: a heavy two-handed weapon drags the stance down.
            float carriage=hurting*leanOwn*(combat && combat.Weapon && combat.Blend>0?1:0);
            CarriageShown=carriage;
            if(carriage>.01f && combat.HeldTwoHanded)sink+=.015f*carriage;
            DriveShown=new Vector4(add.x-(leanNow.x-(leanBase.x-leanRef.x)*leanOwn),hipTurn,chestTurn,sink);
            if(add.sqrMagnitude>1e-4f || Mathf.Abs(hipTurn)+Mathf.Abs(chestTurn)>1e-3f || Mathf.Abs(sink)>1e-4f || push.sqrMagnitude>1e-8f ||
               wading>.001f || tune.footHold>0 && grounded && !low && actual<.3f || footStep[0]>=0 || footStep[1]>=0 || footOff[0].sqrMagnitude+footOff[1].sqrMagnitude>1e-8f)
            {
                var sp=joints[spine];var ch=joints[chest];var nk=joints[neck];
                float whole=Mathf.Max(.01f,(nk.position-hips.position).magnitude);
                float upper1=(nk.position-sp.position).magnitude/whole,upper2=(nk.position-ch.position).magnitude/whole;
                // Shares of the whole at the pelvis, the spine and the chest, scaled so the line from pelvis to neck
                // turns by the amount asked and no joint takes it all.
                var share=tune.leanShares;
                float unit=1/Mathf.Max(.1f,share.x+share.y*upper1+share.z*upper2);
                Quaternion Turn(float part,float about)=>Quaternion.AngleAxis(about,visual.up)*
                    Quaternion.AngleAxis(add.x*part*unit,visual.right)*Quaternion.AngleAxis(-add.y*part*unit,visual.forward);
                var lf=joints[legs[2]];var rf=joints[legs[5]];
                Vector3 lp=lf.position,rp=rf.position;Quaternion lr=lf.rotation,rr=rf.rotation;
                // A limp's step: the hurt leg bears the weight for less of the stride (the timing above), so the ground it
                // covers under the body is shorter by the same share, and the sound leg's is longer. Without this the
                // hurt foot would cross its whole range in the shorter time and slide.
                if(limping>.001f && grounded && !low)
                {
                    var way=visual.rotation*new Vector3(direction.x,0,direction.y);
                    way=way.sqrMagnitude>1e-4f?way.normalized:visual.forward;
                    float k=tune.limpStep*limping*leanOwn;
                    var under=hips.position;
                    float lk=hurtLeg>0?.6f*k:-k,rk=hurtLeg>0?-k:.6f*k;
                    lp+=way*(Vector3.Dot(lp-under,way)*lk);
                    rp+=way*(Vector3.Dot(rp-under,way)*rk);
                }
                // The foot on its way forward is lifted: out of the water while it is shallow enough to step over, and with the
                // knee driven up and forward against it when it is not.
                if(wading>.001f && move>.01f)
                {
                    float high=(WaterShown<.45f?Mathf.Lerp(.08f,.17f,Mathf.InverseLerp(.15f,.4f,WaterShown)):Mathf.Lerp(.17f,.10f,Mathf.InverseLerp(.45f,1.1f,WaterShown)))*wading*move;
                    float up=beat*beat*high;
                    if(beat>0){rp+=Vector3.up*up;rr=Quaternion.AngleAxis(14*beat*beat*wading*move,visual.right)*rr;}
                    else {lp+=Vector3.up*up;lr=Quaternion.AngleAxis(14*beat*beat*wading*move,visual.right)*lr;}
                }
                // A planted foot stays planted while the body stands: through a strike, a guard, a cast, a change of
                // stance. The ground contact is the ball of the foot:
                // the strike clips turn and roll the foot over it, which is a pivot and is kept. What is held is the
                // ball's place on the ground. When the pose asks the foot to be somewhere else by more than a short
                // leash (the change of stance at the first blow, a long sweep), the foot is lifted and set down there
                // in one short step, one foot at a time, instead of being dragged.
                {
                    bool still=grounded && !low && actual<.3f && tune.footHold>0;
                    float yawNow=visual.eulerAngles.y;
                    bool turning=Mathf.Abs(Mathf.DeltaAngle(footYaw,yawNow))>90*Mathf.Max(dt,1e-4f);
                    footYaw=yawNow;
                    bool hold=still && !turning;
                    // Nothing is carried over a gap: a hold left from an earlier moment is somewhere else by now.
                    if(footFrame!=Time.frameCount-1){footSeen=false;footDown[0]=footDown[1]=false;footOff[0]=footOff[1]=Vector3.zero;footStep[0]=footStep[1]=-1;}
                    footFrame=Time.frameCount;
                    var balls=new[]{toes[0]>=0?joints[toes[0]].position:lp,toes[1]>=0?joints[toes[1]].position:rp};
                    float floor=Mathf.Min(balls[0].y,balls[1].y);
                    for(int f=0;f<2;f++)
                    {
                        var ball=balls[f];float lift=0;
                        // A foot the pose itself is carrying fast (a hop inside a cast, a lunge) is not planted, and is
                        // kept clear of the floor while it travels: a ball skimming the ground at speed reads as a slide.
                        float carried=footSeen && dt>1e-5f?Vector3.ProjectOnPlane(ball-footLast[f],Vector3.up).magnitude/dt:0;
                        footLast[f]=ball;
                        bool down=ball.y<floor+.025f && carried<1;
                        float under=controller.transform.TransformPoint(controller.center-Vector3.up*controller.height*.5f).y-controller.skinWidth;
                        float skim=Mathf.Max(0,.026f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.3f,1.5f,carried))-(ball.y-under-.033f));
                        if(footStep[f]>=0)
                        {
                            footStep[f]+=dt/Mathf.Max(.04f,tune.footStepTime);
                            float u=Mathf.Clamp01(footStep[f]);
                            // Up first, then across, then down: the foot is clear of the floor while it travels.
                            footOff[f]=footFrom[f]*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,.8f,u)));
                            lift=Mathf.Pow(Mathf.Sin(Mathf.PI*u),.6f)*tune.footStepLift;
                            if(u>=1){footStep[f]=-1;footOff[f]=Vector3.zero;footDown[f]=false;}
                        }
                        else if(hold && down)
                        {
                            if(!footDown[f]){footDown[f]=true;footPin[f]=ball+footOff[f];}
                            var gap=footPin[f]-ball;gap.y=0;
                            if(gap.magnitude>tune.footLeash*3){gap=gap.normalized*(tune.footLeash*3);footPin[f]=ball+gap;}
                            if(gap.magnitude>tune.footLeash && footStep[1-f]<0){footStep[f]=0;footFrom[f]=gap;}
                            footOff[f]=gap;
                        }
                        else
                        {
                            footDown[f]=false;
                            // What is left when the strike ends is stepped off if it is more than a shuffle.
                            if(still && down && footOff[f].magnitude>.015f && footStep[1-f]<0){footStep[f]=0;footFrom[f]=footOff[f];}
                            else footOff[f]=Vector3.MoveTowards(footOff[f],Vector3.zero,dt*(still && down?.06f:.5f));
                        }
                        var footMove=footOff[f]*tune.footHold+Vector3.up*Mathf.Max(lift,still?skim*tune.footHold:0);
                        if(f==0)lp+=footMove;else rp+=footMove;
                    }
                    footSeen=true;
                }
                hips.rotation=Turn(share.x,hipTurn)*hips.rotation;
                sp.rotation=Turn(share.y,chestTurn*.5f)*sp.rotation;
                ch.rotation=Turn(share.z,chestTurn*.5f)*ch.rotation;
                // The head rides the lean but keeps some of its level, and stays on what the eyes are on through a turn.
                nk.rotation=Quaternion.AngleAxis(-Mathf.Clamp(add.x,-8,20)*tune.neckReturn,visual.right)*Quaternion.AngleAxis(-(hipTurn+chestTurn)*.6f,visual.up)*nk.rotation;
                // Weight goes with the lean: the pelvis travels a little the way the body leans, and lowers for a gather.
                hips.position+=visual.rotation*new Vector3(add.y*tune.leanTravel+push.x,-sink,add.x*tune.leanTravel+push.y);
                Leg(joints[legs[0]],joints[legs[1]],lf,lp,lr,visual.forward);
                Leg(joints[legs[3]],joints[legs[4]],rf,rp,rr,visual.forward);
            }
            // Wading, the arms: held out for balance in the shallows and up out of the water in the deep, sweeping with the stride.
            armsWade=Mathf.MoveTowards(armsWade,casting || action>0?0:wading*Mathf.Lerp(.22f*move,1,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.65f,1.05f,WaterShown))),dt*(engaged || casting?9:2.5f));wadeBeat=beat*move;
            if(armsWade>.001f)
            {
                bool drawn=combat && combat.Weapon && combat.Blend>.01f;
                // The nearer the water comes to the neck, the higher the hands.
                float neck=Mathf.InverseLerp(.8f,1.2f,WaterShown);
                // (A weapon in both hands is raised by WadeHaft, once its grip is set.)
                if(!(drawn && combat.HeldTwoHanded))for(int hand=0;hand<2;hand++)
                {
                    var up=joints[arms[hand][1]];var fore=joints[arms[hand][2]];var palm=joints[arms[hand][3]];
                    float wing=hand==0?-1:1;bool holds=drawn && freeHand[hand]<.5f;
                    float w=armsWade*(holds?Mathf.Lerp(.5f,.95f,neck):1),sweep=wing*beat*move*(holds?.4f:1);
                    var out_=visual.rotation*new Vector3(wing*.80f,Mathf.Lerp(-.34f,.26f,neck)+.05f*sweep,.34f+.30f*sweep).normalized;
                    up.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(fore.position-up.position,out_),w)*up.rotation;
                    var on=visual.rotation*new Vector3(wing*(.18f-.22f*sweep),Mathf.Lerp(.26f,.95f,neck),.80f).normalized;
                    fore.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(palm.position-fore.position,on),w)*fore.rotation;
                }
            }
            // Section 27, the arms: a hurt body carries what it holds differently when it is only travelling or resting.
            // A sword is let down on the move; a dagger or a grimoire is drawn in close; a shield droops at rest; a staff is
            // set down with the hurt leg's step. Never in a strike, guard, reaction or cast: grip, aim and guard are kept.
            if((carriage>.01f || bump>.001f && staff) && !casting && combat)
            {
                var held=CastingContext.HandsOf(combat);
                var item=combat.Weapon;
                bool close=item.paired || item.conduit==ConduitKind.Grimoire || combat.Style && combat.Style.name.Contains("Dagger");
                var weaponArm=joints[arms[1][1]];var offArm=joints[arms[0][1]];
                float lower=combat.HeldTwoHanded?7:close?-5:13*move;
                weaponArm.rotation=Quaternion.AngleAxis(lower*carriage+(staff?9*bump:0),visual.right)*Quaternion.AngleAxis(close?-9*carriage:0,visual.up)*weaponArm.rotation;
                if(held.off && !held.offEmpty && !combat.HeldTwoHanded)
                {
                    bool book=held.off.conduit==ConduitKind.Grimoire;
                    float droop=book?-6:combat.Shielded?12*(1-move):0;
                    if(droop!=0)offArm.rotation=Quaternion.AngleAxis(droop*carriage,visual.right)*Quaternion.AngleAxis(book?9*carriage:0,visual.up)*offArm.rotation;
                }
            }
        }
        // Keep the imported digit bends independent of interaction upper-body masks.
        if(HasPose("Hand_Rest") && (!combat || combat.Blend<1))
        {
            string key=state.IsName("Pickup")?"Pickup":state.IsName("Carry")?"Carry":action>.2f?"Interact":"Rest";
            var hand=strikes.clips[HasPose("Hand_"+key+"X")?"Hand_"+key+"X":"Hand_"+key];
            float w=combat?1-combat.Blend:1;
            // On the move an empty hand closes to a loose curl; a flat open hand reads as a chop.
            float curl=key=="Rest" && HasPose("Hand_Loose")?.75f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.2f,4.6f,speed)):0;
            var loose=curl>0?strikes.clips[HasPose("Hand_LooseX")?"Hand_LooseX":"Hand_Loose"]:null;
            for(int i=0;i<joints.Length;i++)
                if(fingers[i])joints[i].localRotation=Quaternion.Slerp(joints[i].localRotation,loose!=null?Quaternion.Slerp(hand.rotations[i],loose.rotations[i],curl):hand.rotations[i],w);
        }
        Fist();
        for(int hand=0;hand<2;hand++)
        {
            if(freeHand[hand]<=0 || !HasPose("Hand_RestX") || !HasPose("Hand_LooseX"))continue;
            // Relaxed and slightly curled; a little closer on the move and in the effort of a strike. An empty weapon-side
            // hand closes again for a blow of its own.
            float much=freeHand[hand]*(hand==1?Mathf.SmoothStep(0,1,freeArm[hand]):1);
            float curl=Mathf.Clamp01(.2f+.55f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.2f,4.6f,speed))+(combat && combat.Attack!=null?.3f:0));
            var open=strikes.clips["Hand_RestX"].rotations;var closed=strikes.clips["Hand_LooseX"].rotations;
            for(int i=arms[hand][3]+1;i<joints.Length && fingers[i];i++)
                joints[i].localRotation=Quaternion.Slerp(joints[i].localRotation,Quaternion.Slerp(open[i],closed[i],curl),much);
        }
        Joints?.Apply(joints);
        // Rotation blending can lower the sole between two otherwise valid poses.
        // Only lift the visual pelvis; never pin a swinging foot or move gameplay.
        if((remote?remote.grounded:controller.isGrounded) && dt>0)
        {
            float floor=controller.transform.TransformPoint(controller.center-Vector3.up*controller.height*.5f).y-controller.skinWidth;
            float lowest=float.PositiveInfinity;
            foreach(var probe in contacts)lowest=Mathf.Min(lowest,probe.Height);
            if(lowest<floor)hips.position+=Vector3.up*Mathf.Min(.055f,floor-lowest);
        }
        ContactPhase=low?lowPhase:phase;
        feet.Apply(low?lowPhase:phase,actual,turnSpeed,(remote?remote.grounded:controller.isGrounded) && dt>0 && pivot<.12f &&
            (!motor || motor.SlideBlend<=0) &&
            (combat==null || combat.Attack==null || (actual>=.3f?RigTuning.Live.gaitLock>0:RigTuning.Live.footHold>0)),forecast,desired,combat && combat.DebugView);
    }
}
