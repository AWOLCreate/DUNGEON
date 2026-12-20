using UnityEngine;

// Sections 26-27, the body's share: laid over the finished pose each frame (after LiveCharacterAnimation's gait, weapon hold
// and thumb limits; before the first-person view model and foley), on the spine and chest only, so the legs keep the feet
// the gait placed and both hands stay on whatever they hold (arms ride the chest rigidly: grip contact, aim and guard are
// kept). The camera is not under these bones and is never moved.
//   Injury: a guarded, slightly hunched torso (Injured and worse), laboured breathing (Wounded and worse) and a limp roll
//   timed to the gait's own contact phase on the hurt side (Critical, Near death), scaled by actual speed: standing still
//   shows no limp, and nothing ever plays by itself.
//   Grip-aware carriage: a two-handed weapon carried out of the fighting stance adds effort to the hunch.
//   Hit reactions: the last HitReaction outcome compresses the torso away from the side it came from (front, rear, left,
//   right variants), scaled by its outcome, eased out over its show time.
//   R26.4: the same blow twists the shoulders (both arms and the weapon together, so grips stay closed) away from its side;
//   HitReaction moves the feet one short recovery step. R27.7: Wounded and worse draw the shoulders up (not two-handed).
//   R27.13: near death a blow's reaction lasts longer (HitReaction.Strain) and the torso strains forward as it comes back.
//   R27.16: out of any action, a hurt body brings a free hand in to protect the torso (lower ribs); R27.21: a grimoire in hand
//   is drawn in close to the chest. Both by a two-bone reach on that arm only, blended in and out (control is never taken:
//   any strike, guard, reaction, cast or interaction lets the arm go at once).
[DefaultExecutionOrder(100)]
public sealed class InjuryPosture : MonoBehaviour
{
    InjuryState state;HitReaction hit;Health life;CombatController combat;LiveCharacterAnimation motion;CharacterController body;Animator rig;
    Transform spine,chest,visual;Transform hand,lShoulder,rShoulder,lArm,rArm;
    // Degrees, for the trials: what was laid over the pose in the last frame (pitch forward +, roll toward the right +).
    public float Pitch {get;private set;}
    public float Roll {get;private set;}
    public float HitPitch {get;private set;}
    public float HitRoll {get;private set;}
    // R26.4 weapon displacement: degrees the shoulders (and the weapon in hand) were twisted away from the blow, and how far that
    // moved the weapon hand this frame (metres).
    public float HitTwist {get;private set;}
    public float WeaponShift {get;private set;}
    // R27.7 shoulder tension (Wounded and worse): degrees both shoulders are drawn up. Not with a two-handed grip (the hands
    // would part); the arms hang from the raised shoulders, the hands keep what they hold.
    public float Shrug {get;private set;}
    // How much the twist changed the distance between the hands this frame (metres): 0 when both arms ride it together.
    public float GripGapChange {get;private set;}
    Transform leftHand;
    Transform lLower,rLower;
    // R27.13: degrees of strain laid on the torso while coming back from a blow near death.
    public float StrainShown {get;private set;}
    // R27.16 / R27.21: weights shown last frame (0..1), which hand ("left", "right" or ""), and how far the reach put that hand
    // from its target (metres).
    public float TorsoGuardShown {get;private set;}
    public string TorsoGuardHand {get;private set;}="";
    public float GrimoireShown {get;private set;}
    public float ReachMiss {get;private set;}
    float guardW,bookW,effortW,daggerW,shieldW,limpBump,staffBump;
    // R27.19 degrees of carrying effort; R27.17 / R27.20 / R27.22 weights and the staff's lowering (metres) last frame.
    public float EffortShown {get;private set;}
    public float DaggerShown {get;private set;}
    public float ShieldDroopShown {get;private set;}
    public float StaffDipShown {get;private set;}
    Transform staffModel;MeshFilter staffMesh;
    public float StaffSwingShown {get;private set;}
    public float StaffFootShown {get;private set;}=9;
    public float StaffSlideShown {get;private set;}
    Transform slideModel;Vector3 slideLast,slideExpected;
    // Undo last frame's staff slide (only if nothing else has placed the model since).
    void Unslide()
    {
        if(slideModel && slideLast!=Vector3.zero && (slideModel.localPosition-slideExpected).sqrMagnitude<1e-10f)slideModel.localPosition-=slideLast;
        slideModel=null;slideLast=Vector3.zero;
    }
    void OnDisable()=>Unslide();
    public bool Bound=>spine && chest;
    // Why nothing was laid over the pose this frame ("" when it was).
    public string Skip {get;private set;}="";
    // The hurt side favoured by the limp (+1 right leg, -1 left).
    public int Side=1;
    void Start()
    {
        state=InjuryState.Of(this);life=GetComponent<Health>();combat=GetComponent<CombatController>();
        motion=GetComponent<LiveCharacterAnimation>();body=GetComponent<CharacterController>();
        rig=transform.Find("CharacterGroundOffset/AnimatedCharacterVisual")?.GetComponent<Animator>();
        if(!rig)rig=GetComponentInChildren<Animator>();
        if(rig && rig.isHuman)
        {
            spine=rig.GetBoneTransform(HumanBodyBones.Spine);
            chest=rig.GetBoneTransform(HumanBodyBones.Chest)??rig.GetBoneTransform(HumanBodyBones.UpperChest);
            visual=rig.transform;
            hand=rig.GetBoneTransform(HumanBodyBones.RightHand);leftHand=rig.GetBoneTransform(HumanBodyBones.LeftHand);
            lShoulder=rig.GetBoneTransform(HumanBodyBones.LeftShoulder);rShoulder=rig.GetBoneTransform(HumanBodyBones.RightShoulder);
            lArm=rig.GetBoneTransform(HumanBodyBones.LeftUpperArm);rArm=rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
            lLower=rig.GetBoneTransform(HumanBodyBones.LeftLowerArm);rLower=rig.GetBoneTransform(HumanBodyBones.RightLowerArm);
        }
    }
    void LateUpdate()
    {
        Unslide();
        Pitch=Roll=HitPitch=HitRoll=HitTwist=WeaponShift=Shrug=GripGapChange=StrainShown=TorsoGuardShown=GrimoireShown=ReachMiss=EffortShown=DaggerShown=ShieldDroopShown=StaffDipShown=StaffSwingShown=StaffSlideShown=0;StaffFootShown=9;TorsoGuardHand="";
        Skip=!Bound?"unbound":!state?"no state":life && life.IsDead?"dead":!rig.enabled?"rig off":motion && !motion.enabled?"motion off":"";
        if(Skip!="")return;
        if(!hit && combat)combat.TryGetComponent(out hit);
        var v=body?body.velocity:Vector3.zero;
        float speed=new Vector2(v.x,v.z).magnitude;
        float moving=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,1.6f,speed));
        float pitch=0,roll=0;limpBump=staffBump=0;
        // Guarded torso and carrying effort.
        // R27.19: a greatsword or hammer (or any heavy two-handed weapon) carried out of a strike or guard is visible effort.
        var it=InjuryTuning.Live;
        var w=combat?combat.Weapon:null;
        bool heavy=w && combat.HeldTwoHanded && (w.weapon==WeaponClass.Greatsword || w.weapon==WeaponClass.Hammer || w.weight>=it.heavyWeight);
        effortW=Mathf.MoveTowards(effortW,heavy && combat.Attack==null && !combat.Guarding?1:0,Time.deltaTime*(heavy?3:9));
        EffortShown=effortW*state.Guard*it.heavyEffort;
        pitch+=state.Guard*5f+EffortShown;
        // Breathing: deeper and quicker as the bands worsen (independent of the steps).
        float rate=Mathf.Lerp(.25f,.75f,state.Breath);
        pitch+=Mathf.Sin(Time.time*rate*Mathf.PI*2)*state.Breath*.9f;
        // Limp: on the half of the gait cycle when the hurt leg bears weight, the torso drops and rolls over it.
        if(motion && state.Limp>.01f && moving>.01f)
        {
            float phase=motion.ContactPhase;
            float half=Side>0?(phase>=.5f?(phase-.5f)*2:-1):(phase<.5f?phase*2:-1);
            float bump=half>=0?Mathf.Sin(half*Mathf.PI):0;
            roll+=Side*state.Limp*moving*bump*4.5f;
            pitch+=state.Limp*moving*bump*2.5f;
            limpBump=state.Limp*moving*bump;
            // The staff's support: held most of the way down as a walking stick while the limp is established (staffCarry), the
            // rest following the step itself, so each step moves it only a little.
            float carry=InjuryTuning.Live.staffCarry;
            staffBump=Mathf.Clamp01(moving*5)*Mathf.Clamp01(state.Limp*1.6f)*(carry+(1-carry)*bump);
        }
        // Hit reaction: pushed away from the blow.
        if(hit)
        {
            float k=hit.Intensity;
            if(k>0)
            {
                var d=hit.LastLocal;
                HitPitch=-d.z*k*9f;   // a blow from ahead rocks the chest back, from behind folds it forward
                HitRoll=-d.x*k*8f;    // from the right it leans left
                pitch+=HitPitch;roll+=HitRoll;
                // The blow knocks the guard aside: the shoulders twist away from its side, carrying both arms and the weapon
                // together (a two-handed grip stays closed), a frontal blow pushing the weapon side back.
                HitTwist=(Mathf.Abs(d.x)>.2f?Mathf.Sign(d.x):1)*-k*HitTuning.Live.weaponTwist;
            }
            // R27.13: straining back from it near death: a forward hunch that peaks halfway through the (longer) recovery.
            if(hit.Strain>1.001f && hit.Progress<1)
            {
                var ht=HitTuning.Live;
                StrainShown=ht.strainPitch*Mathf.Clamp01((hit.Strain-1)/Mathf.Max(.01f,ht.strainedRecovery-1))*Mathf.Sin(hit.Progress*Mathf.PI);
                pitch+=StrainShown;
            }
        }
        Pitch=pitch;Roll=roll;
        if(lShoulder && rShoulder && lArm && rArm && !(combat && combat.HeldTwoHanded && combat.Weapon))
        {
            Shrug=state.Breath*InjuryTuning.Live.shoulderTension;
            if(Shrug>.01f)foreach(var (s,a) in new[]{(lShoulder,lArm),(rShoulder,rArm)})
            {
                var dir=a.position-s.position;if(dir.sqrMagnitude<1e-6f)continue;
                var lifted=Quaternion.AngleAxis(Shrug,Vector3.Cross(dir,visual.up).normalized)*dir;
                if(lifted.y<dir.y)lifted=Quaternion.AngleAxis(-Shrug,Vector3.Cross(dir,visual.up).normalized)*dir;
                s.rotation=Quaternion.FromToRotation(dir,lifted)*s.rotation;
            }
        }
        if(Mathf.Abs(pitch)>=.01f || Mathf.Abs(roll)>=.01f || Mathf.Abs(HitTwist)>=.01f)Torso(pitch,roll);
        Arms(moving);
    }
    void Torso(float pitch,float roll)
    {
        var handWas=hand?hand.position:Vector3.zero;
        var right=visual.right;var ahead=visual.forward;
        // 40% at the spine, 60% at the chest.
        spine.rotation=Quaternion.AngleAxis(pitch*.4f,right)*Quaternion.AngleAxis(-roll*.4f,ahead)*spine.rotation;
        chest.rotation=Quaternion.AngleAxis(pitch*.6f,right)*Quaternion.AngleAxis(-roll*.6f,ahead)*chest.rotation;
        if(Mathf.Abs(HitTwist)>.01f)
        {
            float gapWas=hand && leftHand?Vector3.Distance(hand.position,leftHand.position):0;
            chest.rotation=Quaternion.AngleAxis(HitTwist,visual.up)*chest.rotation;
            if(hand && leftHand)GripGapChange=Mathf.Abs(Vector3.Distance(hand.position,leftHand.position)-gapWas);
        }
        if(hand)WeaponShift=(hand.position-handWas).magnitude;
    }
    // R27.16 and R27.21: a free hand guards the torso; a grimoire is drawn to the chest. Out of any action only.
    void Arms(float moving)
    {
        var t=InjuryTuning.Live;
        float dt=Time.deltaTime;
        bool engaged=!combat || combat.Attack!=null || combat.Guarding || combat.ExtraPose!=null || !combat.CanInteract ||
            combat.CastGesture!=null && combat.CastGesture.Weight>0 || hit && hit.Intensity>.05f;
        var held=combat?CastingContext.HandsOf(combat):default;
        bool twoHands=combat && combat.HeldTwoHanded && combat.Weapon;
        // Which hand holds a grimoire, and which is free (the off hand first; the main hand when the weapon rides in the off hand).
        int book=!combat || twoHands?-1:held.main && held.main.conduit==ConduitKind.Grimoire && !held.main.paired?1:held.off && !held.offEmpty && held.off.conduit==ConduitKind.Grimoire?0:-1;
        int free=!combat || twoHands || held.main && held.main.paired?-1:held.offEmpty && book!=0?0:DungeonGait.FreeMainHand(combat) && book!=1?1:-1;
        float hurt=state.Dead?0:state.Guard;
        float rate=engaged?9:2.5f;
        guardW=Mathf.MoveTowards(guardW,!engaged && free>=0?hurt*t.torsoGuard:0,dt*rate);
        bookW=Mathf.MoveTowards(bookW,!engaged && book>=0?hurt*t.grimoireDraw:0,dt*rate);
        if(guardW>.001f && free>=0)
        {
            TorsoGuardShown=guardW;TorsoGuardHand=free==0?"left":"right";
            ReachMiss=Reach(free,t.torsoGuardAt,guardW);
        }
        if(bookW>.001f && book>=0)
        {
            GrimoireShown=bookW;
            float miss=Reach(book,t.grimoireAt,bookW);
            if(guardW<=.001f)ReachMiss=miss;
        }
        // R27.17: a dagger (both when paired) is drawn in close.
        // Paired daggers count as a two-handed hold, but each hand carries its own blade, so each is drawn in on its own.
        bool dagger=combat && held.main && held.main.weapon==WeaponClass.Dagger;
        daggerW=Mathf.MoveTowards(daggerW,!engaged && dagger?hurt*t.daggerDraw:0,dt*rate);
        if(daggerW>.001f && dagger)
        {
            DaggerShown=daggerW;
            Reach(1,ChestPoint(1,t.daggerAt),daggerW,true);
            if(held.main.paired || held.off && !held.offEmpty && held.off.weapon==WeaponClass.Dagger)Reach(0,ChestPoint(0,t.daggerAt),daggerW,true);
        }
        // R27.20: a shield droops at rest (not on the move, never in a guard).
        bool shield=combat && combat.Shielded && lArm && lLower;
        shieldW=Mathf.MoveTowards(shieldW,!engaged && shield?hurt*(1-moving):0,dt*rate);
        if(shieldW>.001f && shield)
        {
            ShieldDroopShown=shieldW*t.shieldDroop;
            var dir=lLower.position-lArm.position;
            var axis=Vector3.Cross(dir,Vector3.down);
            if(axis.sqrMagnitude>1e-6f)lArm.rotation=Quaternion.AngleAxis(ShieldDroopShown,axis.normalized)*lArm.rotation;
        }
        // R27.22: a staff takes some of a limping step: while the hurt leg bears weight the staff's hand comes down a little and
        // the staff is swung steeper about the hand, so its foot meets the ground beside and behind the body for the step.
        var staffItem=combat?combat.Weapon:null;
        bool staff=staffItem && (staffItem.conduit==ConduitKind.Staff || staffItem.conduit==ConduitKind.Greatstaff) && !engaged && staffBump>.01f;
        if(staff)
        {
            var model=combat.Contact!=null?combat.Contact.Model:null;
            if(model!=staffModel){staffModel=model;staffMesh=model?model.GetComponentInChildren<MeshFilter>():null;}
            bool offHolds=DungeonGait.FreeMainHand(combat);
            int first=offHolds?0:1;
            var grip=first==0?leftHand:hand;
            if(staffMesh && staffMesh.sharedMesh && grip)
            {
                var b=staffMesh.sharedMesh.bounds;var mt=staffMesh.transform;var e=b.extents;
                var ax=e.x>=e.y && e.x>=e.z?Vector3.right*e.x:e.y>=e.z?Vector3.up*e.y:Vector3.forward*e.z;
                Vector3 e1=mt.TransformPoint(b.center+ax),e2=mt.TransformPoint(b.center-ax);
                var foot=e1.y<e2.y?e1:e2;
                float ground=transform.position.y;
                // The hand comes down only as far as the staff, held near upright, cannot reach the ground by itself.
                float reachDown=(foot-grip.position).magnitude*.96f;
                float dip=Mathf.Clamp(grip.position.y-ground-.01f-reachDown,0,t.staffSupport)*staffBump;
                if(dip>.001f)
                {
                    var delta=Vector3.down*dip;
                    var fromB=(first==0?hand:leftHand).position;
                    Reach(first,grip.position+delta,1,true,false);
                    if(combat.HeldTwoHanded)Reach(1-first,fromB+delta,1,true,false);
                    StaffDipShown=dip;
                }
                if(!combat.HeldTwoHanded)
                {
                    foot=e1.y<e2.y?mt.TransformPoint(b.center+ax):mt.TransformPoint(b.center-ax);
                    var to=foot-grip.position;float len=to.magnitude;
                    float needY=Mathf.Clamp((ground+.01f-grip.position.y)/Mathf.Max(.05f,len),-.95f,1);
                    if(len>.05f && to.y/len>needY)
                    {
                        var h=Vector3.ProjectOnPlane(to,Vector3.up);if(h.sqrMagnitude<1e-6f)h=-visual.forward;
                        h=(h.normalized+visual.right*(first==0?-1f:1f)).normalized;   // beside the body, clear of the legs
                        var want=h*Mathf.Sqrt(1-needY*needY)+Vector3.up*needY;
                        Quaternion.FromToRotation(to/len,want).ToAngleAxis(out float ang,out var axis);
                        if(ang>180)ang-=360;
                        ang=Mathf.Clamp(ang,-t.staffSwing,t.staffSwing)*staffBump;
                        if(Mathf.Abs(ang)>.01f && axis.sqrMagnitude>.5f){grip.rotation=Quaternion.AngleAxis(ang,axis)*grip.rotation;StaffSwingShown=ang;}
                        // What an upright staff still cannot reach, the hand takes by sliding up the shaft (the staff slides down
                        // through the grip a little; the hand stays on the shaft). Undone at the start of the next frame.
                        Vector3 p1=mt.TransformPoint(b.center+ax),p2=mt.TransformPoint(b.center-ax);
                        var low=p1.y<p2.y?p1:p2;var high=p1.y<p2.y?p2:p1;
                        var u=(low-high).normalized;
                        float rest=low.y-ground-.01f;
                        if(rest>.001f && u.y<-.2f && model.parent)
                        {
                            float s=Mathf.Min(rest/-u.y,t.staffSlide)*staffBump;
                            slideModel=model;slideLast=model.parent.InverseTransformVector(u*s);
                            model.localPosition+=slideLast;slideExpected=model.localPosition;
                            StaffSlideShown=s;
                        }
                        StaffFootShown=Mathf.Min(mt.TransformPoint(b.center+ax).y,mt.TransformPoint(b.center-ax).y)-ground;
                    }
                }
            }
        }
    }
    // Two-bone reach of one arm (0 left, 1 right) toward a point given from the chest in the body's frame (x outward to that
    // arm's side), blended by w. The elbow is kept out and down. Returns how far the hand ends from the full target.
    Vector3 ChestPoint(int side,Vector3 at)=>chest.position+visual.right*(at.x*(side==0?-1:1))+visual.up*at.y+visual.forward*at.z;
    float Reach(int side,Vector3 at,float w)=>Reach(side,ChestPoint(side,at),w,true);
    float Reach(int side,Vector3 target,float w,bool world,bool swing=true)
    {
        var up=side==0?lArm:rArm;var lo=side==0?lLower:rLower;var hd=side==0?leftHand:hand;
        if(!up || !lo || !hd || !chest)return 0;
        // A delta reach (swing off: the staff) keeps the hand's own world rotation, so what it holds is moved, not tilted.
        var handRot=hd.rotation;
        float outward=side==0?-1:1;
        var upWas=up.rotation;var loWas=lo.localRotation;
        Vector3 a=up.position,b=lo.position,c=hd.position;
        float l1=(b-a).magnitude,l2=(c-b).magnitude;
        if(l1<1e-4f || l2<1e-4f)return 0;
        float d=Mathf.Clamp((target-a).magnitude,Mathf.Abs(l1-l2)+.01f,l1+l2-.005f);
        float cur=Vector3.Angle(a-b,c-b);
        float want=Mathf.Acos(Mathf.Clamp((l1*l1+l2*l2-d*d)/(2*l1*l2),-1,1))*Mathf.Rad2Deg;
        var axis=Vector3.Cross(a-b,c-b);
        if(axis.sqrMagnitude<1e-8f)axis=Vector3.Cross(a-b,visual.forward);
        lo.rotation=Quaternion.AngleAxis(want-cur,axis.normalized)*lo.rotation;
        up.rotation=Quaternion.FromToRotation(hd.position-a,target-a)*up.rotation;
        // Swing the elbow about the shoulder-to-hand line so it points out and down (not into the ribs).
        var line=(target-a).normalized;
        var elbow=Vector3.ProjectOnPlane(lo.position-a,line);
        var hint=Vector3.ProjectOnPlane(visual.right*outward-visual.up*.6f-visual.forward*.2f,line);
        if(swing && elbow.sqrMagnitude>1e-6f && hint.sqrMagnitude>1e-6f)up.rotation=Quaternion.AngleAxis(Vector3.SignedAngle(elbow,hint,line),line)*up.rotation;
        float miss=(hd.position-target).magnitude;
        var upFull=up.rotation;var loFull=lo.localRotation;
        up.rotation=Quaternion.Slerp(upWas,upFull,w);
        lo.localRotation=Quaternion.Slerp(loWas,loFull,w);
        if(!swing)hd.rotation=handRot;
        return miss;
    }
}
