using UnityEngine;

namespace StarterAssets
{
    // Phase X milestone 5: ladder traversal. While climbing, normal walking and gravity are suspended; the body is held
    // on the ladder's line, W/S climb, Space lets go. Mouse look stays free. Exits only at the ladder's two endpoints,
    // and only where the body fits, so a climber can never be pushed into a ceiling or a wall.
    public partial class FirstPersonController
    {
        public LadderClimb Ladder {get;private set;}
        public float ClimbHeight {get;private set;}
        public bool Climbing=>Ladder;
        // Tests drive the climb without a keyboard.
        public float? ClimbAxisOverride;
        [Min(.5f)] public float climbSpeed=2.2f;
        float climbCooldown;

        public bool BeginClimb(LadderClimb ladder,bool fromTop)
        {
            if(!ladder || Ladder || Time.time<climbCooldown || !_controller.enabled)return false;
            if(Sliding || IsLow)return false;
            Ladder=ladder;
            ClimbHeight=fromTop?ladder.Height-1.1f:0;
            _verticalVelocity=0;planar=Vector3.zero;
            Place();
            ladder.Mounted(this);
            return true;
        }
        public void EndClimb(bool top)
        {
            if(!Ladder)return;
            var l=Ladder;
            var exit=top?l.TopExit:l.BottomExit;
            float h=_controller.height,r=_controller.radius;
            if(top && Physics.CheckCapsule(exit+Vector3.up*(r+.05f),exit+Vector3.up*(h-r),r*.95f,~0,QueryTriggerInteraction.Ignore))
                return; // No room on the landing: stay on the ladder.
            Ladder=null;climbCooldown=Time.time+.45f;
            _controller.enabled=false;transform.position=exit+Vector3.up*.04f;_controller.enabled=true;
            _verticalVelocity=-2;planar=Vector3.zero;
            l.Dismounted(this);
        }
        public void LetGo()
        {
            if(!Ladder)return;
            var l=Ladder;Ladder=null;climbCooldown=Time.time+.6f;
            _controller.Move(l.transform.forward*.35f);
            _verticalVelocity=0;l.Dismounted(this);
        }
        void Place()
        {
            var at=Ladder.Base+Vector3.up*ClimbHeight;
            _controller.enabled=false;transform.position=at;_controller.enabled=true;
        }
        // Called first in Update: true while climbing, so walking and gravity do not run.
        bool ClimbUpdate()
        {
            if(!Ladder)return false;
            if(!Ladder.isActiveAndEnabled){LetGo();return false;}
            if(combat && (combat.Rooted || combat.Broken)){LetGo();return false;}
            float axis=ClimbAxisOverride ?? Mathf.Clamp(_input.move.y,-1,1);
            if(_input.jump){_input.jump=false;LetGo();return true;}
            float next=Mathf.Clamp(ClimbHeight+axis*climbSpeed*Time.deltaTime,0,Ladder.Height);
            // Head room above the climber before rising.
            if(axis>0)
            {
                var head=Ladder.Base+Vector3.up*(next+_controller.height);
                if(next<Ladder.Height-1.1f && Physics.Raycast(head-Vector3.up*.3f,Vector3.up,.35f,~0,QueryTriggerInteraction.Ignore))next=ClimbHeight;
            }
            ClimbHeight=next;
            Place();
            if(axis>0 && ClimbHeight>=Ladder.Height-.02f)EndClimb(true);
            else if(axis<0 && ClimbHeight<=.01f)EndClimb(false);
            return true;
        }
    }
}
