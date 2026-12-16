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
            foreach(var extra in new[]{"DungeonRush","DungeonContext","DungeonEvasion","DungeonClash","DungeonHands"})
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
    float lastYaw,guardMix,turnSpeed;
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
        for(int i=0;i<joints.Length;i++)
        {
            var name=bank.names[i];
            fingers[i]=char.IsDigit(name[name.Length-1]);
            joints[i]=Array.Find(transforms,b=>b.name==name);
            if(!joints[i]) throw new InvalidDataException("Missing gait bone "+name);
        }
        for(int i=0;i<joints.Length;i++) upper[i]=joints[i].IsChildOf(joints[spine]);
        if(skin && HasPose("Hand_Fist"))Joints=new HandJoints(bank.names,joints,skin);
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
        Sample(back?clips["Back"]:walk,phase,1);
        if(!back)
        {
            Sample(jog,phase,jogMix);
            Sample(run,phase,runMix);
        }
        Sample(side,phase,lateral);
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
        if(combat && combat.Style && combat.Blend>0)
        {
            float amount=combat.Blend;
            float commitment=combat.Attack?.movingBody??.1f;
            float body=(remote?remote.grounded:controller.isGrounded)?amount*Mathf.Lerp(1,commitment,move):0;
            void Layer(string name,float t,float w)
            {
                if(!HasPose(name))return;
                var clip=strikes.clips[name];
                Sample(clip,t,body*w);
                if(body*w<1)Sample(clip,t,(amount-body)*w/(1-body*w),true);
            }
            Layer(combat.Style.stance,idle,1);
            guardMix=Mathf.MoveTowards(guardMix,combat.Guarding?1:0,dt*9);
            if(guardMix>0)Layer(combat.Style.guard,idle,guardMix);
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
        if(combat && combat.Attack==null && priorAttack!=null && (priorAttack.fullBody || priorProgress<.9f))
        {
            // Leave a whole-body strike through the pose it ended in, not with a cut.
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
        pose[spine]*=Quaternion.Euler(8*load+lean.z*.26f,0,-lean.x*.25f-Mathf.Clamp(turnSpeed*.018f,-5,5)*move);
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
            (combat==null || combat.Attack==null),forecast,desired,combat && combat.DebugView);
    }
}
