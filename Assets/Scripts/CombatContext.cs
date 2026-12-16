using UnityEngine;

// Which strike an accepted press becomes. Read once at acceptance, never re-evaluated mid-swing.
public sealed partial class CombatController
{
    public AttackContext Context {get; private set;}
    public AttackDirection Direction {get; private set;}
    public AttackDirection Intent {get; private set;}
    public string MoveId=>Attack?.id;
    public bool Airborne=>airTime>CombatTuning.Live.airborneDelay;
    // The capsule must stay low for the whole of a low strike.
    public bool HoldLow=>Attack!=null && (Attack.context==AttackContext.Crouch || Attack.context==AttackContext.Slide);
    NetworkTraveller pawn;
    bool BodySliding=>pawn?pawn.slide>.05f:motor && motor.Sliding;
    bool BodyLow=>pawn?pawn.low>.5f:motor && motor.IsLow;
    public bool Low=>BodyLow;
    public float GroundSpeed=>Time.time-lastMotion<.3f?planarVelocity.magnitude:0;
    float strode;
    // Feet on a floor make noise by the stride, not by the frame.
    void StepNoise(Vector3 flat,bool sprint,bool grounded,float dt)
    {
        float speed=flat.magnitude;
        if(!grounded || speed<.4f){strode=Mathf.Min(strode,SenseTuning.Live.stride*.5f);return;}
        strode+=speed*dt;
        if(strode<SenseTuning.Live.stride)return;
        strode=0;
        var step=BodyLow && !BodySliding?NoiseKind.Sneak:sprint && speed>4.5f || BodySliding?NoiseKind.Sprint:NoiseKind.Footstep;
        Stimulus.Emit(transform.position,transform,step,GearEffects.Noise(this,step));
    }
    bool Clearance=>pawn?pawn.low<.99f || pawn.CanRise:!motor || motor.Headroom;
    float airTime,fallSpeed;
    int airStrikes;
    bool momentumLive,owed,owedHeavy,touched;
    Vector3 travel;
    Vector2 gesture;
    float gestureAt=float.NegativeInfinity;
    AttackDirection requested;
    bool directed;

    // Remote and scripted callers state the direction outright.
    public void Aim(AttackDirection direction){requested=direction;directed=true;}
    public AttackDirection ReadDirection()
    {
        var rules=CombatTuning.Live;
        if(rules.modifierKeys)
        {
            if(GameKeys.Held(rules.thrust))return Intent=AttackDirection.Thrust;
            var keys=new Vector2((GameKeys.Held(rules.right)?1:0)-(GameKeys.Held(rules.left)?1:0),
                (GameKeys.Held(rules.high)?1:0)-(GameKeys.Held(rules.low)?1:0));
            if(keys.sqrMagnitude>0)return Intent=CombatTuning.Sector(keys,Intent,.5f,rules.hysteresis);
        }
#if ENABLE_INPUT_SYSTEM
        var pad=UnityEngine.InputSystem.Gamepad.current;
        if(rules.gamepadStick && pad!=null)
        {
            var stick=pad.rightStick.ReadValue();
            if(GameKeys.Held(pad.rightStickButton))return Intent=AttackDirection.Thrust;
            if(stick.magnitude>=rules.stickDeadZone)return Intent=CombatTuning.Sector(stick,Intent,rules.stickDeadZone,rules.hysteresis);
        }
#endif
        if(rules.mouseGesture && Time.unscaledTime-gestureAt<=rules.gestureSeconds)
            return Intent=CombatTuning.Sector(gesture,Intent,rules.gestureDeadZone,rules.hysteresis);
        return Intent=AttackDirection.None;
    }
    // A flick is the motion gathered over a short window; ordinary aiming decays out of it.
    public void Gesture(Vector2 delta)
    {
        var rules=CombatTuning.Live;
        if(!rules.mouseGesture)return;
        float age=Time.unscaledTime-gestureAt;
        gesture=age>rules.gestureSeconds?delta:gesture*Mathf.Clamp01(1-Time.unscaledDeltaTime/rules.gestureSeconds)+delta;
        if(delta.sqrMagnitude>0)gestureAt=Time.unscaledTime;
    }
    bool Holds(AttackContext context)
    {
        var rules=CombatTuning.Live;
        var local=transform.InverseTransformDirection(planarVelocity);
        float speed=Time.time-lastMotion>.16f?0:new Vector2(local.x,local.z).magnitude;
        float Off(Vector2 axis)=>speed<rules.repositionSpeed?180:Vector2.Angle(new Vector2(local.x,local.z),axis);
        switch(context)
        {
            case AttackContext.Execution:return executing;
            case AttackContext.Riposte:return Time.time<RiposteUntil;
            case AttackContext.PerfectDodge:return Time.time<CounterUntil;
            case AttackContext.Evasive:return Time.time<evasiveUntil;
            case AttackContext.Slide:return BodySliding;
            case AttackContext.Air:return Airborne && !BodySliding && airStrikes<rules.airAttacks;
            case AttackContext.Crouch:return BodyLow && !BodySliding && !Airborne;
            case AttackContext.Sprint:
                float forward=SpeedAlong(transform.forward);
                return !BodyLow && !Airborne && sprintTime>=rules.sprintSeconds && forward>planarVelocity.magnitude*rules.sprintAlignment;
            case AttackContext.Backpedal:return !BodyLow && !Airborne && Off(Vector2.down)<=rules.repositionSector;
            case AttackContext.StrafeLeft:return !BodyLow && !Airborne && Off(Vector2.left)<=rules.repositionSector;
            case AttackContext.StrafeRight:return !BodyLow && !Airborne && Off(Vector2.right)<=rules.repositionSector;
            case AttackContext.Standing:return !Airborne && !BodySliding;
            default:return false;
        }
    }
    // First context in the configured order that is physically true and that this weapon has a strike for.
    AttackDefinition Select(bool heavy,AttackDirection direction,out AttackContext context)
    {
        foreach(var candidate in CombatTuning.Live.priority)
        {
            if(!Holds(candidate))continue;
            context=candidate;
            if(candidate==AttackContext.Standing)return Style.Resolve(candidate,heavy,direction);
            // A strike out of a quickstep follows the line of the step: Low is the backstep, Thrust the step in.
            var move=candidate==AttackContext.Evasive?Style.Resolve(candidate,false,Line):Style.Resolve(candidate,heavy);
            // A slide has one strike, a counter one weight. A held press still throws it rather than nothing.
            if(move==null && (candidate==AttackContext.Slide || candidate==AttackContext.PerfectDodge || candidate==AttackContext.Riposte ||
                candidate==AttackContext.Execution))move=Style.Resolve(candidate,false);
            // A rising strike needs room to rise. Fall back to the low-profile one.
            if(move!=null && move.rises && !Clearance)
            {
                move=heavy?Style.Resolve(candidate,false):null;
                if(move!=null && move.rises)move=null;
            }
            if(move!=null && (candidate!=AttackContext.Sprint || move.Momentum(SpeedAlong(transform.forward))>0))return move;
        }
        context=AttackContext.Standing;
        return null;
    }
    float EntrySpeed(AttackDefinition move)
    {
        switch(move.axis)
        {
            case MomentumAxis.Descent:travel=Vector3.down;return fallSpeed;
            case MomentumAxis.Travel:
                travel=planarVelocity.sqrMagnitude>.01f?planarVelocity.normalized:transform.forward;
                return SpeedAlong(travel);
            default:travel=transform.forward;return SpeedAlong(travel);
        }
    }
    float LiveSpeed=>Attack.axis==MomentumAxis.Descent?fallSpeed:SpeedAlong(travel);
    void TrackAir(Vector3 velocity,bool grounded,float dt)
    {
        var rules=CombatTuning.Live;
        if(grounded)
        {
            if(owed)touched=true;
            airTime=0;airStrikes=0;
            // Keep the last falling speed for the frame of contact, then forget it.
            if(Attack==null || Attack.context!=AttackContext.Air)fallSpeed=0;
        }
        else
        {
            airTime+=dt;
            fallSpeed=Mathf.Clamp(-velocity.y,0,rules.fallReference);
        }
    }
    Vector3 footing;
    bool footed;
    float stood,adrift;
    void TrackFooting(bool grounded,float dt)
    {
        if(!grounded){stood=0;adrift+=dt;return;}
        adrift=0;stood+=dt;
        // Only a spot with floor under the middle of the body is worth returning to, never a rim.
        if(stood>=.4f && Physics.Raycast(transform.position+Vector3.up*.5f,Vector3.down,1.1f,~0,QueryTriggerInteraction.Ignore))
        {
            footing=transform.position;footed=true;
        }
    }
    // True once, when the body has dropped out of the level. The caller moves it; nothing else is lost.
    public bool Fallen(out Vector3 solid)
    {
        solid=footing;
        var rules=CombatTuning.Live;
        if(!footed || adrift<rules.rescueSeconds || transform.position.y>footing.y-rules.rescueDepth)return false;
        adrift=stood=0;fallSpeed=0;airTime=0;
        Notice("Back on solid ground");
        return true;
    }
    // An aerial strike that reaches the floor pays for it after the swing.
    // Whether the swing ended in the air or on the floor, the landing is paid once.
    bool SettleLanding()
    {
        if(!owed || !touched || Attack!=null || Phase!=CombatPhase.Ready && Phase!=CombatPhase.Idle)return false;
        owed=touched=false;
        var rules=CombatTuning.Live;
        Timed(CombatPhase.Landing,owedHeavy?rules.heavyLanding:rules.landing,Weapon?"SwordLand":"BoxLand");
        return true;
    }
    void DrawDirection()
    {
        var rules=CombatTuning.Live;
        var shown=Attack!=null?Direction:Intent;
        if(!rules.indicator || shown==AttackDirection.None || MenuOpen || Phase==CombatPhase.Disabled)return;
        float x=Screen.width*.5f,y=Screen.height*.5f;
        var at=shown switch{AttackDirection.Left=>new Vector2(-34,0),AttackDirection.Right=>new Vector2(34,0),
            AttackDirection.High=>new Vector2(0,-34),AttackDirection.Low=>new Vector2(0,34),_=>Vector2.zero};
        var saved=GUI.color;
        GUI.color=new Color(1,.93f,.78f,Attack!=null?.95f:.6f);
        bool flat=at.y==0 && at.x!=0;
        // Shape, not colour, carries the direction: a bar on the chosen side, a square for a thrust.
        var size=shown==AttackDirection.Thrust?new Vector2(7,7):flat?new Vector2(4,18):new Vector2(18,4);
        GUI.DrawTexture(new Rect(x+at.x-size.x*.5f,y+at.y-size.y*.5f,size.x,size.y),Texture2D.whiteTexture);
        GUI.color=saved;
    }
}
