using System.Linq;
using UnityEngine;

// Section 45: one Scavenger waiting overhead, on the beam above an arch, and how it comes down.
//   Waiting    crouched on the beam, facing the opening. Its own brain is paused (it does not chase or call); the perch
//              holds the body, plays a guard crouch, lets one foot hang over the edge and now and then shifts its weight
//              (its shadow moves). Health stays live: it can be shot, burned or struck while it waits.
//   Telling    the readable release: it gathers itself, grunts and knocks grit off the beam for releaseTell seconds.
//   Falling    gravity (y = y0 - g t^2 / 2) to a validated landing, never onto anyone.
//   Landed     it gathers itself (landRecover), facing its target, then its brain takes over: its own alert turn, then
//              ordinary wind-ups with their real hit windows. The landing itself deals no damage.
//   Knocked    struck or shot while waiting or telling: it loses its grip, falls straight down, takes fall damage and lies
//              stunned (interrupting the drop is a real opening).
//   Climbing   discovered with nobody to drop on: it climbs down its rope to the floor and its brain takes over.
//   Dead       killed up there: the body falls; a dead ambusher fires nothing.
public sealed class AmbushPerch : MonoBehaviour
{
    public enum Phase { Settling, Waiting, Telling, Falling, Landed, Knocked, Climbing, Released, Dead }
    public Phase Now {get;private set;}=Phase.Settling;
    public MonsterBrain Brain {get;private set;}
    public GoldenBait Owner {get;private set;}
    public Vector3 Perch {get;private set;}
    public Vector3 Facing {get;private set;}
    public Vector3 ClimbFoot {get;private set;}
    public Vector3 Landing {get;private set;}
    public Health DropOn {get;private set;}
    // Who it goes for once it is down: the one it dropped on, the one who struck it, the one who spotted it.
    public Health Quarry;
    public bool Alerted {get;private set;}
    public bool Homed {get;private set;}
    public float PhaseTime=>Time.time-since;
    public bool Waiting=>Now==Phase.Settling || Now==Phase.Waiting;
    public bool Hidden=>Waiting || Now==Phase.Telling;
    public int Hits {get;private set;}
    public float FellFrom {get;private set;}
    public float FallSeconds {get;private set;}
    public Vector3 Head=>transform.position+Vector3.up*(Brain && Brain.data?Brain.data.height*.85f:1.2f);
    // The room edge of the beam: where it steps off (clear of the beam below it).
    public Vector3 Edge=>Perch+Facing*.34f-Vector3.up*sit;
    float sit;
    // The foot that hangs over the edge (a clue seen from below, through the top of the arch).
    public Vector3 Foot{get{var f=Brain && Brain.Motion!=null?Brain.Motion.Joint("FootL"):null;return f?f.position:Edge-Vector3.up*.5f;}}
    float since,shiftAt,fallT,fallTotal;
    Vector3 fallFrom,sway;
    ParticleSystem grit;

    public static AmbushPerch Post(MonsterBrain b,GoldenBait owner,Vector3 perchFeet,Vector3 facing,Vector3 climbFoot,ParticleSystem dust)
    {
        var p=b.GetComponent<AmbushPerch>();if(!p)p=b.gameObject.AddComponent<AmbushPerch>();
        p.Brain=b;p.Owner=owner;p.Perch=perchFeet;p.Facing=Vector3.ProjectOnPlane(facing,Vector3.up).normalized;p.ClimbFoot=climbFoot;p.grit=dust;
        // Its home becomes the floor under the arch: once down it fights there, not pulled back to a den across the ruins.
        p.Brain=b;p.Homed=Vector3.Distance(b.Origin,climbFoot)<3 || p.Rehome(climbFoot);if(p.Homed)p.HomeWhy="homed under the arch";
        p.Hold();
        p.Enter(Phase.Settling);
        b.Life.Impact+=p.Struck;
        b.Life.Died+=p.Killed;
        return p;
    }
    void OnDestroy(){if(Brain){Brain.Life.Impact-=Struck;Brain.Life.Died-=Killed;}}
    void Enter(Phase p){Now=p;since=Time.time;}
    void Hold()
    {
        transform.position=Perch+sway-Vector3.up*sit;
        var face=Time.time<glanceUntil?glance:Facing;
        if(face.sqrMagnitude>.01f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(face,Vector3.up),Now==Phase.Settling?1:Time.deltaTime*5);
    }
    // A noise elsewhere draws its eye for a moment (a thrown distraction): it turns its head that way.
    float glanceUntil;Vector3 glance;
    public bool Distracted=>Time.time<glanceUntil;
    public void Glance(Vector3 at,float seconds)
    {
        var d=Vector3.ProjectOnPlane(at-transform.position,Vector3.up);
        if(d.sqrMagnitude<.01f)return;
        glance=d.normalized;glanceUntil=Time.time+seconds;
    }
    void Update()
    {
        if(!Brain)return;
        switch(Now)
        {
            case Phase.Settling:
                // Its brain runs Start (motion, volumes) once before it is paused.
                Hold();
                if(Brain.Motion!=null)
                {
                    Brain.enabled=false;Enter(Phase.Waiting);shiftAt=Time.time+2;
                    // It sits on the edge of the beam, hips on the wood, legs over the side.
                    var hip=Brain.Motion.Joint("Hip");
                    if(hip)sit=Mathf.Clamp(hip.position.y-transform.position.y-.12f,0,1.2f);
                }
                break;
            case Phase.Waiting:
                if(Time.time>=shiftAt)
                {
                    // A shift of weight: the body (and its shadow) moves a hand's width, grit trickles off the beam.
                    shiftAt=Time.time+AmbushTuning.Live.clueEvery*(.8f+.4f*Mathf.PerlinNoise(Time.time,name.Length*.37f));
                    sway=Quaternion.LookRotation(Facing)*new Vector3(Mathf.Sin(Time.time)*.12f,0,0);
                    Grit(4);
                }
                Hold();Pose("Guard");Dangle();
                break;
            case Phase.Telling:
                Hold();Pose("Alert");Dangle();
                if(DropOn)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(Vector3.ProjectOnPlane(DropOn.transform.position-transform.position,Vector3.up).normalized+Facing*.01f),Time.deltaTime*6);
                if(PhaseTime>=AmbushTuning.Live.releaseTell){transform.position=Edge;Fall(Landing,Phase.Falling);}
                break;
            case Phase.Falling:
            case Phase.Knocked:
            case Phase.Dead:
                if(fallTotal>0 && fallT<fallTotal)
                {
                    fallT=Mathf.Min(fallTotal,fallT+Time.deltaTime);
                    float drop=.5f*Physics.gravity.magnitude*fallT*fallT;
                    var flat=Vector3.Lerp(new Vector3(fallFrom.x,0,fallFrom.z),new Vector3(Landing.x,0,Landing.z),fallT/fallTotal);
                    transform.position=new Vector3(flat.x,Mathf.Max(Landing.y,fallFrom.y-drop),flat.z);
                    if(Now!=Phase.Dead)Pose(Now==Phase.Knocked?"HeavyHit":"Recover",.1f);
                    if(fallT>=fallTotal)Touchdown();
                    break;
                }
                if(Now==Phase.Knocked){Pose("Stunned");if(PhaseTime>=AmbushTuning.Live.knockedStun)Release();}
                break;
            case Phase.Landed:
                Pose("Recover",Mathf.Clamp01(PhaseTime/Mathf.Max(.05f,AmbushTuning.Live.landRecover)));
                if(DropOn)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(Vector3.ProjectOnPlane(DropOn.transform.position-transform.position,Vector3.up).normalized+transform.forward*.01f),Time.deltaTime*8);
                if(PhaseTime>=AmbushTuning.Live.landRecover)Release();
                break;
            case Phase.Climbing:
            {
                float t=Mathf.Clamp01(PhaseTime/1.8f);
                transform.position=Vector3.Lerp(Perch,ClimbFoot,t);
                Pose("Walk",-1,.6f);
                if(t>=1)Release();
                break;
            }
        }
    }
    Transform legTop;
    void Dangle()
    {
        // One foot hangs over the edge of the beam while it waits (applied right after the pose, so the position the
        // spotting rules read is the one drawn).
        if(!Hidden || Brain==null || Brain.Motion==null)return;
        var foot=Brain.Motion.Joint("FootL");
        // The top of the left leg: the highest joint above the foot whose parent also carries the other foot (the hips).
        if(!legTop && foot){legTop=foot;while(legTop.parent && !legTop.parent.GetComponentsInChildren<Transform>().Any(t=>t.name=="FootR"))legTop=legTop.parent;if(legTop==foot)legTop=null;}
        var thigh=legTop;
        if(!thigh)return;
        // Swing the thigh so the foot hangs down past the room edge of the beam (a clue seen from below).
        var want=(Facing*.45f+Vector3.down).normalized;var have=foot.position-thigh.position;
        // The other leg hangs too, a little further out.
        var right=Brain.Motion.Joint("ThighR");var footR=Brain.Motion.Joint("FootR");
        if(right && footR){var hr=footR.position-right.position;if(hr.sqrMagnitude>.0001f)right.rotation=Quaternion.FromToRotation(hr,(Facing*.7f+Vector3.down).normalized)*right.rotation;}

        if(have.sqrMagnitude>.0001f)thigh.rotation=Quaternion.FromToRotation(have,want)*thigh.rotation;
    }
    void Pose(string clip,float progress=-1,float speed=1){if(Brain && Brain.Motion!=null)Brain.Motion.Play(clip,progress,speed);}
    public void Grit(int n){if(grit){grit.transform.position=Perch+Vector3.up*.05f+Facing*.2f;grit.Emit(n);}}

    // ---- Coming down --------------------------------------------------------------------------------------------------
    public bool Drop(Health target,Vector3 landing)
    {
        if(Now!=Phase.Waiting || !Brain || Brain.Life.IsDead)return false;
        DropOn=target;Quarry=target;Landing=landing;
        Enter(Phase.Telling);
        Grit(18);
        AudioCuePlayer.Play(Brain.data.tribe+"Alert",Head,Bus.Voices,.32f);
        AudioCuePlayer.Play("Groan",Perch,Bus.Environment,.22f);
        return true;
    }
    public bool ClimbDown()
    {
        if(Now!=Phase.Waiting || !Brain || Brain.Life.IsDead)return false;
        Enter(Phase.Climbing);Grit(10);
        return true;
    }
    void Fall(Vector3 to,Phase as_)
    {
        fallFrom=transform.position;Landing=to;
        FellFrom=fallFrom.y-to.y;
        fallTotal=Mathf.Sqrt(2*Mathf.Max(.05f,FellFrom)/Physics.gravity.magnitude);FallSeconds=fallTotal;fallT=0;
        Enter(as_);
    }
    void Touchdown()
    {
        AudioCuePlayer.Play("Heavy",transform.position,Bus.Environment,.45f);
        Stimulus.Emit(transform.position,null,NoiseKind.Landing,60);
        HuntCue.Burst(transform.position+Vector3.up*.1f,new Color(.6f,.56f,.48f),10);
        if(Now==Phase.Dead){Brain.enabled=true;return;}
        if(Now==Phase.Knocked)
        {
            if(AmbushTuning.Live.knockedFall>0 && !Brain.Life.IsDead)Brain.Life.TakeDamage(Mathf.Min(AmbushTuning.Live.knockedFall,Brain.Life.CurrentHealth-1));
            since=Time.time;   // the stun counts from the floor
            return;
        }
        Enter(Phase.Landed);
    }
    void Release()
    {
        Enter(Phase.Released);
        sway=Vector3.zero;
        if(Brain)Brain.enabled=true;
        if(Owner)Owner.Released(this);else AlertQuarry();
    }
    // Down and free: it goes for its quarry through the creature's Alert (unless its group falls back instead).
    // Why the brain would not take a new home (Resettle's own refusals, read from outside), for the trial's report.
    public string HomeWhy {get;private set;}=""; 
    bool Rehome(Vector3 at)
    {
        var b=Brain;
        if(!b || !b.Life){HomeWhy="initializing";return false;}
        HomeWhy=b.Life.IsDead?"dead":b.Target?"has a target ("+b.Target.name+")":b.Committed?"mid-blow":!b.isActiveAndEnabled?"brain off":b.State==HuntState.Flinch||b.State==HuntState.Stagger?"staggered":!MonsterBrain.Fits(b.data,at,out _)?"no room at "+at.ToString("F1"):"";
        if(b.Resettle(at)){HomeWhy="homed";return true;}
        if(HomeWhy=="")HomeWhy="refused (migrating or no way)";
        return false;
    }
    public bool AlertQuarry()
    {
        if(!Brain || !Brain.Life || Brain.Life.IsDead || !Quarry || Quarry.IsDead)return false;
        // The arch is its ground now: a home left behind across the ruins would pull it off the chase at once (its leash).
        if((Brain.transform.position-Brain.Origin).magnitude>Brain.Leash*.5f && !Rehome(Brain.transform.position)){Brain.Strand();Homed=(Brain.Origin-Brain.transform.position).magnitude<1;HomeWhy+="; stranded where it landed";}
        Alerted=Brain.Alert(Quarry.transform,Quarry.transform.position);
        return Alerted;
    }
    // Where a body falls straight down from the perch.
    Vector3 Below()
    {
        var at=(Hidden?Edge:transform.position)+Vector3.up*.2f;
        foreach(var h in Physics.RaycastAll(at,Vector3.down,30,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
        {
            if(h.collider.GetComponentInParent<Health>() || h.collider.isTrigger || h.distance<.5f || h.normal.y<.6f)continue;
            return h.point;
        }
        return ClimbFoot;
    }
    void Struck(CombatImpact hit)
    {
        Hits++;
        if(!Hidden || !Brain || !Brain.Life || Brain.Life.IsDead)return;
        var by=hit.source?hit.source.GetComponentInParent<Health>():null;if(by && by!=Brain.Life)Quarry=by;
        if(Owner)Owner.Disturbed(this,by);
        AudioCuePlayer.Play(Brain.data.tribe+"Hurt",Head,Bus.Voices,.45f);
        var to=Below();transform.position=Edge;Fall(to,Phase.Knocked);
    }
    void Killed()
    {
        if(Now==Phase.Released || Now==Phase.Landed){Enter(Phase.Released);if(Owner)Owner.Lost(this);return;}
        bool airborne=Now==Phase.Falling || Now==Phase.Knocked;
        if(Owner)Owner.Lost(this);
        if(airborne){Now=Phase.Dead;return;}   // keeps falling where it was going
        bool up=Hidden || Now==Phase.Settling;var below=Below();if(up)transform.position=Edge;Fall(below,Phase.Dead);
    }
}
