using System.Linq;
using UnityEngine;
using UnityEngine.AI;

// The one place that moves the Colossus. All of his travel comes from the root tables beside his clips, walks included, so
// that the shoves of the limp and the pull of the hammer survive and no foot skates. Where the floor or masonry stops the
// root, the clip is held too, and a burst ends at the first solid thing his cap or body meets.
public sealed partial class IronColossus
{
    // How fast the root is moving, from what it moved this frame.
    public Vector3 Speed {get;private set;}
    Vector3 coast,moved;
    enum Met { Nothing, Floor, Masonry }
    // It fights on the open floor between the pillars: with those boots its root keeps this far from the middle line.
    public float floorHalfWidth=5.8f;
    public Vector3 FloorLocal(Vector3 world)=>Hall?Hall.InverseTransformPoint(world):world;
    // How far a place is outside his floor (0 inside it).
    float Outside(Vector3 at)
    {
        if(!Hall)return 0;
        float half=World.plan.rooms[World.plan.boss].length*.5f;var l=Hall.InverseTransformPoint(at);
        return Mathf.Max(0,Mathf.Max(Mathf.Abs(l.x)-floorHalfWidth,Mathf.Max(l.z-(half-6),-half+3-l.z)));
    }
    const float Body=1.5f;
    bool Blocked(Vector3 at,Vector3 dir,float length,out float clear)
        =>Brain.Masonry(at+Vector3.up*(Body+.25f),at+Vector3.up*5,Body,dir,length,out clear);
    // Moves the root by so much, in short steps, each tested before it is taken. lead: the part of him that goes first in a
    // burst (the cap, the forearm), with its radius.
    Met Shift(Vector3 by,bool burst,out float done,string lead=null,float radius=.84f)
    {
        done=0;by.y=0;float left=by.magnitude;
        if(left<1e-6f)return Met.Nothing;
        var dir=by/left;
        while(left>1e-5f)
        {
            float d=Mathf.Min(left,.12f);var at=transform.position+dir*d;
            float outside=Outside(at);
            if(outside>0 && outside>=Outside(transform.position) || !Brain.Ground(at,out var floor))return Met.Floor;
            if(Blocked(transform.position,dir,d,out _))return Met.Masonry;
            if(lead!=null){var p=Brain.Motion.Point(lead);if(Brain.Masonry(p,p,radius,dir,d,out _))return Met.Masonry;}
            transform.position=floor;left-=d;done+=d;
        }
        moved+=dir*done;
        return Met.Nothing;
    }
    // How far he could go that way before the floor ends or his body meets something.
    float Course(Vector3 dir,float want)
    {
        dir=Flat(dir).normalized;
        if(want<=0)return 0;
        float run=0;
        while(run<want){var at=transform.position+dir*(run+.25f);if(Outside(at)>0 && Outside(at)>=Outside(transform.position))break;run+=.25f;}
        run=Mathf.Min(run,want);
        if(run>0 && Blocked(transform.position,dir,run,out float clear))run=Mathf.Min(run,clear);
        return run;
    }
    // The lane of a Rush: from where he will stand when his aim is on them, the cap must be able to reach them, and his
    // body to run far enough behind it.
    bool Lane(Health foe,ColossusBeat b,bool turned)
    {
        var to=To(foe);float d=to.magnitude;
        var way=Quaternion.Euler(0,Vector3.SignedAngle(Vector3.forward,to,Vector3.up)-Mathf.Asin(Mathf.Clamp(b.aim/d,-.9f,.9f))*Mathf.Rad2Deg,0);
        var f=way*Vector3.forward;
        float run=Course(f,10.3f);
        if(run<Mathf.Clamp(d-6.2f,3,10.3f))return false;
        var cap=transform.position+way*new Vector3(2.14f,1.56f,1);
        return !Brain.Masonry(cap,cap,.84f,f,d-1.2f,out _);
    }
    // A Crosscut's jump is always five metres in a straight line, aimed so that it ends about five metres from them: nearly
    // sideways from close in, more forward from far out. It goes to his hammer's side, so he turns his right side along it.
    bool Dash(Vector3 place,out Vector3 way,out float turn)
    {
        var to=Flat(place-transform.position);float d=to.magnitude;
        float off=Mathf.Acos(Mathf.Clamp(d/(2*book.dashGap),0,.95f))*Mathf.Rad2Deg;
        way=Quaternion.Euler(0,off,0)*to.normalized;
        turn=Vector3.SignedAngle(transform.right,way,Vector3.up);
        return d>1;
    }
    // Where a Vault would come down: the mark, and the way his root goes under it.
    bool Landable(Vector3 place,ColossusBeat b,out Vector3 at,out Vector3 way)
    {
        var to=Flat(place-transform.position);float d=Mathf.Clamp(to.magnitude,6.2f,14);
        var f=transform.forward;
        at=Floored(transform.position+f*d+transform.right*.28f);
        way=f*(d-book.vaultShort);
        return Course(way,way.magnitude)>=way.magnitude-.3f;
    }
    // Turns onto the aim until the lock. The Crosscut's jump turns his side to its line.
    void Aim(ColossusBeat b,float dt)
    {
        var foe=Brain.Target;
        if(!foe || dt<=0)return;
        float off;
        if(b.work==ColossusWork.Dash)Dash(foe.transform.position,out _,out off);
        // The spin runs from his front round his right side: he turns until they stand where its cap is fastest.
        else if(b.work==ColossusWork.Hook)off=Vector3.SignedAngle(transform.forward,To(foe),Vector3.up)-95;
        else off=Off(foe.transform.position,b.aim);
        transform.rotation=Quaternion.Euler(0,Mathf.MoveTowardsAngle(transform.eulerAngles.y,transform.eulerAngles.y+Mathf.DeltaAngle(0,off),b.track*dt),0);
    }
    // The travel of one frame of a beat. False when it met something and became another beat.
    bool Travel(ColossusBeat b,float from,float to,float t)
    {
        if(freed || b.work==ColossusWork.Slump)return true;
        Met met=Met.Nothing;string lead=b.work==ColossusWork.Rush?"HammerTip":b.work==ColossusWork.Haul?"ForeL":b.work==ColossusWork.Dash?"HammerTip":null;
        float radius=b.work==ColossusWork.Haul?.6f:.84f;
        if(b.work==ColossusWork.Vault)
        {
            float a=Mathf.Clamp01((from-1.05f)/.95f),z=Mathf.Clamp01((to-1.05f)/.95f);
            if(z>a)met=Shift(dash*(z-a),true,out _);
            if(met!=Met.Nothing)dash=Vector3.zero;
            return true;
        }
        var clip=book.Clip(b.clip);
        foreach(var s in clip.root)
        {
            float a=s.Done(from),z=s.Done(to);
            if(z<=a)continue;
            if(s.yaw!=0)transform.Rotate(0,s.yaw*(z-a),0);
            var by=transform.forward*s.forward+transform.right*s.right;
            if(b.work==ColossusWork.Dash)
            {
                // Straight along the line he chose when it fired, turning to face them as he slides.
                if(dash==Vector3.zero)dash=transform.right*s.right;
                by=dash;
            }
            if(by.sqrMagnitude<1e-6f)continue;
            met=Shift(by*(z-a),s.curve!=ColossusCurve.Ease,out _,lead,radius);
            if(met!=Met.Nothing)break;
        }
        if(b.work==ColossusWork.Dash && to>.98f && Brain.Target)
        {
            float off=Vector3.SignedAngle(transform.forward,To(Brain.Target),Vector3.up);
            transform.rotation=Quaternion.Euler(0,Mathf.MoveTowardsAngle(transform.eulerAngles.y,transform.eulerAngles.y+off,(to-from)*(to<1.1f?45:260)),0);
        }
        // Someone behind him for long is slid back onto while the boot hangs.
        if(b.work==ColossusWork.Stomp && Followed && to<=.5f && Brain.Target)
        {
            var foot=Brain.Motion.Point(Move(b.strike).socket);float want=Vector3.Dot(Flat(Brain.Target.transform.position-foot),-transform.forward);
            if(want>.2f){slid+=book.slideBack*(to-from)/.5f;if(slid<=book.slideBack)Shift(-transform.forward*Mathf.Min(want,book.slideBack*(to-from)/.5f),false,out _);}
        }
        else if(b.work!=ColossusWork.Stomp || from<=0)slid=0;
        if(met==Met.Nothing)return true;
        switch(b.work)
        {
            case ColossusWork.Rush when met==Met.Masonry:Jam();return false;
            case ColossusWork.Rush:
            case ColossusWork.Backdraft:
                // The floor ends: the burn goes out and he brakes where he is.
                Free();return true;
            // Nearly there: the slide is only shorter.
            case ColossusWork.Dash when to>=1:return true;
            case ColossusWork.Dash:Cut(met==Met.Floor?"jump out of floor":"jump blocked by "+(Brain.Met?Brain.Met.name:"nothing"));return false;
            case ColossusWork.Haul when met==Met.Masonry || Fronted():Slump();return false;
        }
        return true;
    }
    // Out of floor with something solid right before his chest: that is what stopped him.
    bool Fronted(){var chest=transform.position+Vector3.up*2.4f;return Brain.Masonry(chest,chest,1.2f,transform.forward,3,out _);}
    float slid;
    // The burst is over early: no more travel, no more blow, no more flame. The clip goes on to its end.
    void Free()
    {
        if(freed)return;
        freed=true;Burning=false;Say("floor");
        foreach(var burn in beat.burns)if(BeatTime<When(beat,burn.end))Spend(burn);
        if(strike!=null && Brain.Strike==strike)Brain.Halt();
    }
    // The cap has met a wall or a pillar: he runs into his own arm, and the string is over.
    void Jam()
    {
        Jams++;
        var at=Brain.Motion.Point("HammerTip");
        foreach(var burn in beat.burns)if(BeatTime<When(beat,burn.end))Spend(burn);
        EndBeat();
        AudioCuePlayer.Play("ColossusImpact",at,Bus.Combat,1,false,10);AudioCuePlayer.Play("DebrisFall",at,Bus.Combat,.5f,false,40);
        HuntCue.Burst(at,new Color(.55f,.5f,.44f),24,-transform.forward*2+Vector3.up);Tremor.Emit(at,40,transform);
        line.Clear();line.Add(book.Action("Jam").beats[0]);index=-1;Say("jam");
        Next();
    }
    // Cold, a wall only stops the shoulder: he leans on it, getting his breath.
    void Slump()
    {
        Slumps++;EndBeat();
        var at=Brain.Motion.Point("ForeL");AudioCuePlayer.Play("ColossusImpact",at,Bus.Combat,.9f,false,10);Tremor.Emit(at,30,transform);
        HuntCue.Burst(at,new Color(.55f,.5f,.44f),18,-transform.forward+Vector3.up);
        line.Clear();line.Add(book.Action("Slump").beats[0]);index=-1;Say("slump");
        Next();
    }

    // ---- Between blows: he stands, turns in shuffles, and walks ----
    string gait="Idle";float gaitAt,stand;
    public string Going=>gait;
    public float GaitAt=>gaitAt;
    float nextPath;NavMeshPath path;readonly Vector3[] corners=new Vector3[24];int cornerCount;
    // Whether his boots are down and he could begin something.
    bool Still
    {
        get
        {
            if(gait is not ("Walk" or "BreachWalk" or "TurnLeft" or "TurnRight" or "BreachTurnLeft" or "BreachTurnRight"))return true;
            var c=book.Clip(gait);
            foreach(var s in c.root)if(gaitAt>s.start+.02f && gaitAt<s.end-.02f)return false;
            return true;
        }
    }
    void Gait(string name){if(gait==name)return;gait=name;gaitAt=0;}
    // Advances the clip he goes by and moves the root by its table; where the root is stopped the clip waits.
    void Go(float turnTo,float turnRate)
    {
        var clip=book.Clip(gait);float dt=Time.deltaTime,to=gaitAt+dt;
        float share=0,yaw=0,forward=0;
        void Take(float a,float b){foreach(var s in clip.root){float w=s.Done(b)-s.Done(a);if(w<=0)continue;share+=w;forward+=s.forward*w;yaw+=s.yaw*w;}}
        if(to<clip.length)Take(gaitAt,to);else{Take(gaitAt,clip.length);Take(0,to-clip.length);}
        bool held=false;
        if(forward>0)
        {
            // He comes round onto his way only while the ground carries him.
            transform.rotation=Quaternion.Euler(0,Mathf.MoveTowardsAngle(transform.eulerAngles.y,transform.eulerAngles.y+Mathf.DeltaAngle(0,turnTo),turnRate*dt),0);
            held=Shift(transform.forward*forward,false,out float done)!=Met.Nothing && done<forward*.5f;
        }
        if(yaw!=0)transform.Rotate(0,Mathf.Abs(yaw)>Mathf.Abs(turnTo)?turnTo:yaw,0);
        if(held)stuck+=dt;
        // Stopped for more than a moment, he puts the foot down where he is: hung in mid-stride he could begin nothing.
        if(!held || stuck>.2f){Steps(clip,gaitAt,to);gaitAt=to%clip.length;}
        if(!held && forward>0)stuck=0;
        Brain.Motion.Play(gait,gaitAt/clip.length,1,.2f);
    }
    float stuck;
    void Steps(ColossusClip clip,float from,float to)
    {
        bool Past(float at)=>from<at && to>=at;
        switch(gait)
        {
            case "Walk":
                if(Past(.5f))AudioCuePlayer.Play("ColossusClunk",Floored(Brain.Motion.Point("HammerTip")),Bus.Footfalls,.7f,false,60);
                if(Past(1.2f))Thud("FootR",1);
                if(Past(1.5f))AudioCuePlayer.Play("ColossusScrape",Floored(Brain.Motion.Point("FootL")),Bus.Footfalls,.45f,false,80);
                if(Past(2.2f))Thud("FootL",.6f);
                break;
            case "BreachWalk":
                if(Past(.02f) || Past(1.02f))Sputter();
                if(Past(.72f))Thud("FootR",.8f);
                if(Past(1.72f))Thud("FootL",.8f);
                break;
            default:
                foreach(var s in clip.root)if(Past(s.end))Thud(s.yaw>0?"FootR":"FootL",.5f);
                break;
        }
    }
    // In place, turning in shuffles when someone has gone round him.
    void Stand()
    {
        var foe=Brain.Target;
        if(!Still){Go(foe?Vector3.SignedAngle(transform.forward,To(foe),Vector3.up):0,Hot?book.turnHot:book.turnCold);return;}
        if(foe && !Puppet)
        {
            float off=Vector3.SignedAngle(transform.forward,To(foe),Vector3.up);
            if(Mathf.Abs(off)>13){Turn(off);return;}
        }
        Idle();
    }
    void Idle()
    {
        Gait(Hot?"BreachIdle":"Idle");
        float length=book.Clip(gait).length;gaitAt=(gaitAt+Time.deltaTime)%length;
        Brain.Motion.Play(gait,gaitAt/length,1,.25f);
    }
    void Turn(float off){Gait((Hot?"Breach":"")+(off>0?"TurnRight":"TurnLeft"));Go(off,Hot?book.turnHot:book.turnCold);}
    bool hemmed;float faced;
    void Pursue(Health foe)
    {
        var goal=foe.transform.position;var to=To(foe);float d=to.magnitude;
        float near=Hot?4.5f:3.6f;
        // Hemmed in at the side of his floor with room for nothing: he goes back to the middle of the hall, where he has it.
        var here=Hall.InverseTransformPoint(transform.position);
        bool before=Vector3.Angle(transform.forward,to)<30;
        faced=before?faced+Time.deltaTime:hemmed?faced:0;
        if(d<near+1 || beat!=null)faced=0;
        hemmed=faced>1.5f && Mathf.Abs(here.x)>(hemmed?1.2f:3);
        if(hemmed){goal=Hall.TransformPoint(0,here.y,Mathf.Clamp(Hall.InverseTransformPoint(goal).z,here.z-4,here.z+4));near=0;}
        if(Time.time>=nextPath)
        {
            nextPath=Time.time+.3f;path??=new NavMeshPath();cornerCount=0;
            if(NavMesh.SamplePosition(transform.position,out var a,1.5f,NavMesh.AllAreas) && NavMesh.SamplePosition(goal,out var b,2,NavMesh.AllAreas) && NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path))
                cornerCount=path.GetCornersNonAlloc(corners);
        }
        var way=Flat(goal-transform.position);
        for(int i=1;i<cornerCount;i++){way=Flat(corners[i]-transform.position);if(way.magnitude>.6f)break;}
        float off=Vector3.SignedAngle(transform.forward,way,Vector3.up),face=Vector3.SignedAngle(transform.forward,to,Vector3.up);
        bool walking=gait is "Walk" or "BreachWalk";
        if(!Still){Go(walking || hemmed?off:face,Hot?book.turnHot:book.turnCold);return;}
        // Close enough, or held at the edge of his floor: he only turns to keep them before him.
        bool reach=d<near || !hemmed && stuck>.4f && Course(transform.forward,1)<.5f;
        if(reach || Mathf.Abs(off)>(walking?40:13))
        {
            float turn=reach?face:off;
            if(Mathf.Abs(turn)>13){Turn(turn);return;}
            Idle();if(stuck>0)stuck=Mathf.Max(0,stuck-Time.deltaTime*.4f);return;
        }
        Gait(Hot?"BreachWalk":"Walk");
        Go(off,Hot?book.turnHot:book.turnCold);
    }
}
