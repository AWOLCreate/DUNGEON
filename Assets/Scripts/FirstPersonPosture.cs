using UnityEngine;

namespace StarterAssets
{
    public partial class FirstPersonController
    {
        [Header("Low movement")]
        public KeyCode crouchKey=KeyCode.LeftControl;
        public bool toggleCrouch;
        [Min(.1f)] public float crouchSpeed=2;
        [Min(1)] public float crouchHeight=1.52f;
        [Min(.05f)] public float eyeTransition=.18f;
        [Min(0)] public float crouchEyeDrop=.33f;
        [Min(0)] public float slideEyeDrop=.52f;
        [Header("Slide")]
        [Min(1)] public float minimumSlideSpeed=4.5f;
        [Min(.1f)] public float maximumSlideTime=1.2f;
        [Min(.1f)] public float slideDrag=5;
        [Min(0)] public float slideExitSpeed=2;
        [Range(0,90)] public float slideSteering=45;
        [Min(0)] public float slideCooldown=.35f;
        [Min(1)] public float slideSpeedLimit=7;
        public bool IsLow {get; private set;}
        public bool Sliding {get; private set;}
        public bool LowLocked=>IsLow || Posture>.01f || SlideBlend>.01f;
        public float EyeDrop {get; private set;}
        public float Posture {get; private set;}
        public float SlideBlend {get; private set;}
        public Vector3 SlideVelocity {get; private set;}
        public float SlideTime {get; private set;}
        public bool HeadBlocked {get; private set;}
        // Room to rise to full height from the current stance.
        public bool Headroom=>!IsLow || CanStand();
        public string PostureName=>!isActiveAndEnabled?"Disabled":Sliding?(SlideBlend<1?"Slide entry":"Slide"):
            SlideBlend>0?"Recover":!_controller.isGrounded?"Air":IsLow?(planar.sqrMagnitude>.01f?"Sneak":"Crouch"):
            planar.sqrMagnitude<.01f?"Idle":planar.magnitude>MoveSpeed+.1f?"Sprint":"Move";

        float fullHeight,fullEyeY,until,lowTime,slideAirTime,fullShellHeight,standingStep;
        Vector3 fullCenter,fullShellCenter;
        CapsuleCollider shell;
        bool held,wasDown,toggled;
        readonly Collider[] overhead=new Collider[32];
        readonly RaycastHit[] terrain=new RaycastHit[16];
        public void CrouchInput(bool pressed)=>held=pressed;

        void InitializePosture()
        {
            fullHeight=_controller.height;
            standingStep=_controller.stepOffset;
            fullCenter=_controller.center;
            fullEyeY=CinemachineCameraTarget.transform.localPosition.y;
            shell=transform.Find("Capsule")?.GetComponent<CapsuleCollider>();
            if(shell){fullShellHeight=shell.height;fullShellCenter=shell.center;}
        }
        void OnDisable()
        {
            held=wasDown=toggled=Sliding=false;
            planar=SlideVelocity=Vector3.zero;
            _verticalVelocity=0;
        }
        void Resize(bool low)
        {
            if(IsLow==low)return;
            IsLow=low;
            float height=low?Mathf.Clamp(crouchHeight,2*_controller.radius,fullHeight):fullHeight;
            float change=fullHeight-height;
            _controller.height=height;
            // A standing step probe can strike the lintel even when the capsule fits.
            _controller.stepOffset=low?Mathf.Min(.055f,standingStep):standingStep;
            _controller.center=fullCenter-Vector3.up*(change*.5f);
            if(shell)
            {
                shell.height=fullShellHeight-change;
                shell.center=fullShellCenter-Vector3.up*(change*.5f);
            }
        }
        bool CanStand()
        {
            // Test just the extra volume above the current top hemisphere.
            float r=_controller.radius;
            var start=_controller.center+Vector3.up*(_controller.height*.5f-r);
            var end=fullCenter+Vector3.up*(fullHeight*.5f-r);
            if(shell)end.y=Mathf.Max(end.y,fullShellCenter.y+fullShellHeight*.5f-r);
            int n=Physics.OverlapCapsuleNonAlloc(transform.TransformPoint(start),transform.TransformPoint(end),
                r-.002f,overhead,~0,QueryTriggerInteraction.Ignore);
            if(n==overhead.Length)return false;
            for(int i=0;i<n;i++)
            {
                var ob=overhead[i];
                if(ob.transform.IsChildOf(transform) || Physics.GetIgnoreLayerCollision(gameObject.layer,ob.gameObject.layer)
                   || Physics.GetIgnoreCollision(_controller,ob))continue;
                return false;
            }
            return true;
        }
        void UpdatePosture()
        {
            bool down=held||GameKeys.Held(ControlBindings.Key(ControlAction.Crouch));
            bool tap=down&&!wasDown;
            wasDown=down;
            bool allowed=!combat || combat.CanLower;
            if(!toggleCrouch)toggled=false;
            else if(tap && allowed)toggled=!toggled;
            bool want=toggleCrouch?toggled:down;
            if(Sliding && (!allowed || _input.jump || SlideTime>=maximumSlideTime))EndSlide();
            if(!Sliding && allowed && _controller.isGrounded && !LowLocked && want)
            {
                var v=Vector3.ProjectOnPlane(_controller.velocity,Vector3.up);
                if(tap && Time.time>=until && v.magnitude>=minimumSlideSpeed && planar.magnitude>=minimumSlideSpeed)
                {
                    SlideVelocity=Vector3.ClampMagnitude(v,slideSpeedLimit);
                    SlideTime=slideAirTime=0;
                    Sliding=true;
                }
                Resize(true);
            }
            HeadBlocked=false;
            if(IsLow && !Sliding && !want && SlideBlend<=.01f && !(combat && combat.HoldLow))
            {
                HeadBlocked=!CanStand();
                if(!HeadBlocked)Resize(false);
            }
            float step=Time.deltaTime/Mathf.Max(.05f,eyeTransition);
            lowTime=Mathf.MoveTowards(lowTime,IsLow?1:0,step);
            Posture=Mathf.SmoothStep(0,1,lowTime);
            SlideBlend=Mathf.MoveTowards(SlideBlend,Sliding?1:0,step);
            EyeDrop=Posture*Mathf.Lerp(crouchEyeDrop,slideEyeDrop,Mathf.SmoothStep(0,1,SlideBlend));
        }
        void UpdateEyeHeight()
        {
            var t=CinemachineCameraTarget.transform;
            Vector3 local=t.localPosition;
            local.y=fullEyeY-EyeDrop;
            t.localPosition=local;
        }
        void EndSlide()
        {
            Sliding=false;
            until=Time.time+slideCooldown;
            planar=Vector3.ClampMagnitude(SlideVelocity,Mathf.Min(crouchSpeed,MoveSpeed));
            SlideVelocity=Vector3.zero;
        }
        void MoveSlide()
        {
            float dt=Time.deltaTime;
            var dir=SlideVelocity.normalized;
            if(DesiredVelocity.sqrMagnitude>.01f)
            {
                float turn=Vector3.SignedAngle(dir,DesiredVelocity,Vector3.up);
                dir=Quaternion.AngleAxis(Mathf.Clamp(turn,-slideSteering*dt,slideSteering*dt),Vector3.up)*dir;
            }
            var ground=Vector3.up;
            var origin=transform.TransformPoint(_controller.center);
            int n=Physics.RaycastNonAlloc(origin,Vector3.down,terrain,_controller.height*.5f+.3f,~0,QueryTriggerInteraction.Ignore);
            float closest=float.PositiveInfinity;
            for(int i=0;i<n;i++)
            {
                var hit=terrain[i];
                if(hit.distance>=closest||hit.transform.IsChildOf(transform)||hit.normal.y<.6f)continue;
                ground=hit.normal;
                closest=hit.distance;
            }
            float slope=Vector3.Dot(Vector3.ProjectOnPlane(Physics.gravity,ground),dir);
            float speed=Mathf.Clamp(SlideVelocity.magnitude+(slope-slideDrag)*dt,0,slideSpeedLimit);
            SlideVelocity=dir*speed;
            var flags=_controller.Move((SlideVelocity+Vector3.up*Mathf.Min(_verticalVelocity,-2f))*dt);
            if(combat)combat.MeasureMotion(_controller.velocity,false,_controller.isGrounded,dt);
            SlideTime+=dt;
            slideAirTime=_controller.isGrounded?0:slideAirTime+dt;
            bool blocked=(flags&CollisionFlags.Sides)!=0 && Vector3.Dot(_controller.velocity,dir)<speed*.65f;
            if(blocked)SlideVelocity=Vector3.zero;
            if(blocked || speed<=slideExitSpeed || slideAirTime>.065f || SlideTime>=maximumSlideTime)EndSlide();
        }
    }
}
