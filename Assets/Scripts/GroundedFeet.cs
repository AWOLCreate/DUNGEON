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
        public Vector3 anchor;
        public bool locked;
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
            float clearance=foot.position.y-floor-.102f;
            bool plant=enable && Mathf.Abs(yaw)<38 && (speed<.08f || p>.055f && p<Mathf.Lerp(.285f,.14f,speed/4)) &&
                Mathf.Abs(clearance)<.016f;
            if(!plant){leg.locked=false;continue;}
            int n=Physics.RaycastNonAlloc(foot.position+.21f*Vector3.up,Vector3.down,hits,.55f,~0,QueryTriggerInteraction.Ignore);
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
            if((ball-leg.anchor).sqrMagnitude>.0049f){leg.locked=false;continue;}
            leg.locked=true;
            var target=foot.position+(leg.anchor-ball);
            target.y=foot.position.y+Mathf.Clamp(.312f-nearest,-.067f,.067f);
            var aim=Quaternion.FromToRotation(Vector3.up,normal)*foot.rotation;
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
            if(debug)Debug.DrawRay(target,normal*.25f,Color.cyan);
        }
    }
}
