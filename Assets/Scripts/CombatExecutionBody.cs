using UnityEngine;

// The executor's side of a finishing strike in first person (the person's brief, 2026-12-21): the view is guided softly
// toward the execution point and dips as the weight is committed, and the free hand reaches out, takes hold of the body
// and, in the withdrawal, pushes it away. Presentation only: the strike's outcome is decided in CombatExecution.
public sealed partial class CombatController
{
    // --- The view ------------------------------------------------------------------------------
    // Yaw: a soft pull toward the target's core through the engagement and the grab, gone by the strike (kept: the player
    // ends up facing what they finished). Pitch: a lean toward the core of at most a few degrees and a dip as the weight
    // is committed, both given back through the withdrawal, so the view returns level and the horizon stays put.
    // Additive to the mouse, never a lock.
    float dipShown,aimShown;
    public float ViewDip=>dipShown;
    public float ViewLean=>aimShown;
    public float ViewGuided {get;private set;}
    void GuideView(IExecutable t)
    {
        if(pawn || !motor || !player || !player.playerCamera || t==null || !t.Root)return;
        var rules=ExecutionRules.Live;
        float dt=Time.deltaTime;
        float pull=Stage switch{ExecutionStage.Engage=>1,ExecutionStage.Grab=>1,ExecutionStage.Anticipate=>.6f,ExecutionStage.Strike=>.25f,_=>0}*rules.viewGuide;
        float yaw=0,aim=aimShown;
        var eye=player.playerCamera.transform;
        var to=t.Core-eye.position;
        if(pull>0)
        {
            float wantYaw=Vector3.SignedAngle(Vector3.ProjectOnPlane(eye.forward,Vector3.up),Vector3.ProjectOnPlane(to,Vector3.up),Vector3.up);
            float k=1-Mathf.Exp(-9*pull*dt);
            yaw=Mathf.Clamp(wantYaw*k,-160*dt,160*dt);
            // The lean: toward the core from the player's own pitch (without what this adds), never more than 8 degrees.
            float own=motor.ViewPitch-aimShown-dipShown;
            float coreDown=-Mathf.Atan2(to.y,Vector3.ProjectOnPlane(to,Vector3.up).magnitude)*Mathf.Rad2Deg;
            // A body on the ground (pinned, knocked down) draws the eye further down: the form's own look-down.
            float wantAim=Mathf.Clamp(Mathf.DeltaAngle(own,coreDown)*.5f+Form.lookDown,-8,8+Form.lookDown)*Mathf.Clamp01(rules.viewGuide/.55f);
            aim=Mathf.Lerp(aimShown,wantAim,k);
        }
        else if(Stage>=ExecutionStage.Withdraw)aim=Mathf.MoveTowards(aimShown,0,Mathf.Max(Mathf.Abs(aimShown),1)*dt/.25f);
        ViewGuided+=Mathf.Abs(yaw)+Mathf.Abs(aim-aimShown);
        // The dip: committed at the strike, held through the stop, given back over the follow-through and withdrawal.
        float dip=Stage switch
        {
            ExecutionStage.Strike=>Mathf.SmoothStep(0,1,ExecutionSequence.Within(Clock,Pace)),
            ExecutionStage.Stop=>1,
            ExecutionStage.Follow=>1-.35f*ExecutionSequence.Within(Clock,Pace),
            ExecutionStage.Withdraw=>.65f*(1-Mathf.SmoothStep(0,1,ExecutionSequence.Within(Clock,Pace))),
            _=>0
        }*rules.viewDip;
        float pitch=dip-dipShown+aim-aimShown;dipShown=dip;aimShown=aim;
        motor.NudgeView(yaw,pitch);
    }
    // Whatever lean or dip is still shown when the strike ends (cut short, abandoned) is given back at once.
    void ResetViewDip(){if((dipShown!=0 || aimShown!=0) && motor)motor.NudgeView(0,-dipShown-aimShown);dipShown=aimShown=0;}

    // --- The free hand -------------------------------------------------------------------------
    // Weapon styles that reach out with the free hand (ExecutionStyles may refine this per style).
    public float GrabShown {get;private set;}
    public Vector3 GrabTarget {get;private set;}
    Transform gUpper,gFore,gHand,gChest;float gA,gB;bool gReady;
    bool HandFree=>!HeldTwoHanded && !Shielded && !OffHandBusy && !(Weapon && Weapon.paired);
    bool GrabStyle=>ExecutionStyles.Grabs(this,Victim);
    void ExecutionPose()
    {
        if(Victim==null || Attack==null || Attack.context!=AttackContext.Execution || pawn || health.IsDead){GrabShown=0;return;}
        if(!HandFree || !GrabStyle){GrabShown=0;return;}
        if(!gReady)
        {
            gReady=true;
            var visual=transform.Find("CharacterGroundOffset/AnimatedCharacterVisual");
            var a=visual?visual.GetComponent<Animator>():null;
            if(!a)return;
            gUpper=a.GetBoneTransform(HumanBodyBones.LeftUpperArm);gFore=a.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            gHand=a.GetBoneTransform(HumanBodyBones.LeftHand);gChest=a.GetBoneTransform(HumanBodyBones.Chest)??a.GetBoneTransform(HumanBodyBones.Spine);
            if(gUpper && gFore && gHand){gA=Vector3.Distance(gUpper.position,gFore.position);gB=Vector3.Distance(gFore.position,gHand.position);}
        }
        if(!gUpper || !gFore || !gHand || !gChest || gA<=0 || !ExecutionLedger.Exists(Victim) || !Victim.Root){GrabShown=0;return;}
        float w=Stage switch
        {
            ExecutionStage.Engage=>.45f*ExecutionSequence.Within(Clock,Pace),
            ExecutionStage.Grab=>Mathf.Lerp(.45f,1,Mathf.SmoothStep(0,1,ExecutionSequence.Within(Clock,Pace))),
            ExecutionStage.Anticipate or ExecutionStage.Strike or ExecutionStage.Stop or ExecutionStage.Follow=>1,
            ExecutionStage.Withdraw=>1-Mathf.SmoothStep(.55f,1,ExecutionSequence.Within(Clock,Pace)),
            _=>0
        };
        GrabShown=w;
        if(w<=0)return;
        // The near shoulder of the body (the executor's left), on its surface toward the executor.
        var core=Victim.Core;
        var toMe=Vector3.ProjectOnPlane(transform.position-Victim.Root.position,Vector3.up).normalized;
        var shoulder=core+Vector3.up*Mathf.Min(.14f,Victim.Height*.07f)+toMe*Mathf.Min(Victim.Radius*.75f,.24f)-transform.right*.13f;
        // The withdrawal: the hand drives forward through the shove.
        if(Stage==ExecutionStage.Withdraw)shoulder+=transform.forward*.28f*Mathf.SmoothStep(0,1,Mathf.Min(1,ExecutionSequence.Within(Clock,Pace)*1.8f));
        GrabTarget=shoulder;
        Reach(shoulder,w);
    }
    // Two bones onto a point at their own lengths (the cast arms' solver): the elbow hangs down, out and back.
    void Reach(Vector3 target,float w)
    {
        Quaternion u0=gUpper.rotation,f0=gFore.localRotation;
        var s=gUpper.position;var to=target-s;float d=to.magnitude;
        if(d<1e-4f)return;
        float least=Mathf.Sqrt(gA*gA+gB*gB-2*gA*gB*Mathf.Cos(55*Mathf.Deg2Rad)),most=(gA+gB)*.985f;
        float reach=Mathf.Clamp(d,least,most);
        var n=to/d;
        float along=(gA*gA-gB*gB+reach*reach)/(2*reach),high=Mathf.Sqrt(Mathf.Max(0,gA*gA-along*along));
        var pole=Vector3.ProjectOnPlane(gChest.rotation*new Vector3(-.55f,-.75f,-.35f),n);
        if(pole.sqrMagnitude<1e-5f)pole=Vector3.ProjectOnPlane(gChest.rotation*Vector3.down,n);
        pole.Normalize();
        var elbow=s+n*along+pole*high;var wrist=s+n*reach;
        gUpper.rotation=Quaternion.FromToRotation(gFore.position-s,elbow-s)*gUpper.rotation;
        gFore.rotation=Quaternion.FromToRotation(gHand.position-gFore.position,wrist-gFore.position)*gFore.rotation;
        if(w<1)
        {
            var u1=gUpper.rotation;var f1=gFore.localRotation;
            gUpper.rotation=Quaternion.Slerp(u0,u1,w);
            gFore.localRotation=Quaternion.Slerp(f0,f1,w);
        }
    }
}
