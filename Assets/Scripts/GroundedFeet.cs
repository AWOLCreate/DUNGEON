using UnityEngine;

// Post-pose correction. Preserve segment lengths and use the authored knee as pole.
internal sealed class GroundedFeet
{
    readonly CharacterController motor;
    readonly Transform visual;
    readonly Leg[] legs;
    public string Stance => (legs[0].locked?"L":"-")+(legs[1].locked?"R":"-");
    readonly RaycastHit[] hits=new RaycastHit[16];
    sealed class Leg
    {
        public Transform hip,knee,foot,toe;
        public Vector3 anchor,lastBall,ease;
        public bool locked,seen;
    }
    public GroundedFeet(Animator a,CharacterController motor)
    {
        this.motor=motor;
        visual=a.transform;
        Transform B(HumanBodyBones id)=>a.GetBoneTransform(id);
        legs=new[]{
            new Leg{hip=B(HumanBodyBones.LeftUpperLeg),knee=B(HumanBodyBones.LeftLowerLeg),foot=B(HumanBodyBones.LeftFoot),toe=B(HumanBodyBones.LeftToes)},
            new Leg{hip=B(HumanBodyBones.RightUpperLeg),knee=B(HumanBodyBones.RightLowerLeg),foot=B(HumanBodyBones.RightFoot),toe=B(HumanBodyBones.RightToes)}
        };
    }

    public void Apply(float phase,float speed,float yaw,bool enable,Vector3 forecast,Vector3 desired,bool debug)
    {
        Vector3 center=motor.transform.TransformPoint(motor.center);
        if(debug)
        {
            Debug.DrawRay(center,forecast,Color.yellow);
            Debug.DrawRay(center,desired*.18f,Color.green);
            Debug.DrawRay(center,motor.velocity*.18f,Color.blue);
            Debug.DrawRay(center,visual.forward,Color.white);
        }
        float floor=center.y-motor.height*.5f-motor.skinWidth;
        for(int i=0;i<2;i++)
        {
            var leg=legs[i];
            float p=Mathf.Repeat(phase+.5f*i,1);
            var foot=leg.foot;
            var poseBall=leg.toe?leg.toe.position:foot.position;
            // Standing, the foot is on the ground while its ball is: a heel raised over the ball (a strike's pivot)
            // is still a planted foot.
            float clearance=leg.toe && speed<.08f?poseBall.y-floor-.033f:foot.position.y-floor-.102f;
            bool plant=enable && Mathf.Abs(yaw)<38 && (speed<.08f || p>.055f && p<Mathf.Lerp(.285f,.14f,speed/4)) &&
                Mathf.Abs(clearance)<.016f;
            // Travelling, the contact is read from the foot itself and not from a window of the stride: the ball is
            // planted from the moment the pose sets it down and slows it until the pose lifts it or carries it off.
            // (The window let the ball creep forward through the heel's rise, and missed the stride of a limp.)
            float keep=RigTuning.Live.gaitLock;
            float dt=Time.deltaTime;
            float poseSpeed=leg.seen && dt>1e-5f?Vector3.ProjectOnPlane(poseBall-leg.lastBall,Vector3.up).magnitude/dt:0;
            // The ground under the body moved with it, so the pose's ball speed over the ground is what counts.
            leg.lastBall=poseBall;leg.seen=true;
            float ballHeight=poseBall.y-floor-.033f;
            if(keep>0 && enable && speed>=.08f && leg.toe)
            {
                plant=Mathf.Abs(yaw)<38 && (leg.locked?ballHeight<.014f && poseSpeed<1.6f:ballHeight<.008f && poseSpeed<.9f);
                if(!plant){Release(leg,ballHeight,poseSpeed,keep,dt);continue;}
            }
            else leg.ease=Vector3.zero;
            if(!plant){leg.locked=false;continue;}
            // The ground is read under the ball when there is one (the ankle rides up and down over it).
            float rest=leg.toe?.243f:.312f;
            int n=Physics.RaycastNonAlloc(poseBall+.21f*Vector3.up,Vector3.down,hits,.55f,~0,QueryTriggerInteraction.Ignore);
            float nearest=float.PositiveInfinity;
            Vector3 normal=Vector3.up;
            for(int j=0;j<n;j++)
            {
                if(hits[j].distance>=nearest || hits[j].transform.IsChildOf(motor.transform) || hits[j].normal.y<.7f)continue;
                nearest=hits[j].distance;
                normal=hits[j].normal;
            }
            if(!float.IsFinite(nearest)){leg.locked=false;continue;}
            // The contact held is the ball of the foot: the poses turn and roll the foot over it (a pivot), so an
            // anchor at the ankle dragged the ball over the ground whenever the foot turned.
            var ball=leg.toe?leg.toe.position:foot.position;
            if(!leg.locked)leg.anchor=ball;
            bool travelling=keep>0 && speed>=.08f && leg.toe;
            if((ball-leg.anchor).sqrMagnitude>(travelling?.0144f:.0049f))
            {
                if(travelling)Release(leg,ballHeight,poseSpeed,keep,dt);else leg.locked=false;
                continue;
            }
            leg.locked=true;
            var tilt=Quaternion.FromToRotation(Vector3.up,normal);
            var aim=tilt*foot.rotation;
            // The ankle goes where it puts the ball on the anchor once the foot lies along the ground.
            var target=leg.anchor-tilt*(ball-foot.position);
            leg.ease=leg.anchor-ball;leg.ease.y=0;
            target.y=foot.position.y+Mathf.Clamp(rest-nearest,-.067f,.067f);
            Solve(leg,target,aim);
            if(debug)Debug.DrawRay(target,normal*.25f,Color.cyan);
        }
    }
    // Let a foot go over a few frames, lifted while it catches up, and keep a foot that is still moving fast clear of
    // the ground: a ball skimming the floor at the stride's speed reads as a slide.
    void Release(Leg leg,float ballHeight,float poseSpeed,float keep,float dt)
    {
        leg.locked=false;
        leg.ease=Vector3.Lerp(leg.ease,Vector3.zero,1-Mathf.Exp(-28*dt));
        float clear=.026f*Mathf.Max(Mathf.SmoothStep(0,1,Mathf.InverseLerp(.3f,1.5f,poseSpeed)),Mathf.SmoothStep(0,1,leg.ease.magnitude/.03f))*keep;
        var move=leg.ease*keep+Vector3.up*Mathf.Max(0,clear-ballHeight);
        if(move.sqrMagnitude>1e-8f)Solve(leg,leg.foot.position+move,leg.foot.rotation);
    }
    void Solve(Leg leg,Vector3 target,Quaternion aim)
    {
        var foot=leg.foot;
        var hip=leg.hip.position;
        float a=Vector3.Distance(hip,leg.knee.position),b=Vector3.Distance(leg.knee.position,foot.position);
        var axis=(target-hip).normalized;
        float d=Mathf.Clamp((target-hip).magnitude,Mathf.Abs(a-b)+.001f,a+b-.0005f);
        float along=(a*a-b*b+d*d)/(2*d);
        var pole=Vector3.ProjectOnPlane(leg.knee.position-hip,axis);
        if(Vector3.Dot(pole.normalized,visual.forward)<.55f)pole=Vector3.ProjectOnPlane(visual.forward,axis);
        var k=hip+axis*along+pole.normalized*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
        leg.hip.rotation=Quaternion.FromToRotation(leg.knee.position-hip,k-hip)*leg.hip.rotation;
        leg.knee.rotation=Quaternion.FromToRotation(foot.position-k,hip+axis*d-k)*leg.knee.rotation;
        foot.rotation=aim;
    }
}
