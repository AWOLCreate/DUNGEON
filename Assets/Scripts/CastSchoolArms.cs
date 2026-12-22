using UnityEngine;

// Super prompt section 6 (R6.16-R6.26): what the arms do in a cast, by school, so that a watcher can name the school from
// the body alone. The cast gesture (CastPose) raises the casting arm the same way for every spell; this is laid over it
// once it has been applied. Each school gives the casting hand a place to gather at and a path to let go along, as a
// direction and a reach from the shoulder in the chest's own frame (x out to that arm's side, y up, z ahead; 1 = the
// arm's full length), and the arm is solved onto it at its own bone lengths: nothing is stretched, the elbow never
// folds past a living joint and the hand never asks for more than the arm has. The other arm joins in only when its
// hand is empty (an open posture, a gathering, a push and a braced guard take two hands). A two-handed conduit keeps
// both hands where they hold it. The follow-through runs on its own clock from the release, so a sweep or a circle is
// finished even when the spell's own recovery is short; a strike, a guard or a blow taken ends it at once.
public sealed class CastSchoolArms
{
    public enum School { None, Fire, Lightning, Ice, Arcane, Divine, Healing, Dark, Earth, Wind, Summoning, Defence, Gravity }
    sealed class Arm
    {
        public Transform upper,fore,hand;public float a,b;
        public float Length=>a+b;
    }
    readonly Arm[] arms=new Arm[2];
    readonly Transform chest;
    School school;
    float weight,clock,gatherClock,size=1;
    bool released;
    int side;
    public School Showing=>weight>0?school:School.None;
    public float Weight=>weight;
    // 0 while gathering, then 0..1 along the release path.
    public float Along {get;private set;}
    public bool Released=>released;
    public int Side=>side;
    public CastSchoolArms(Animator body)
    {
        chest=body.GetBoneTransform(HumanBodyBones.Chest);
        arms[0]=Make(body,HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand);
        arms[1]=Make(body,HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand);
    }
    static Arm Make(Animator body,HumanBodyBones u,HumanBodyBones f,HumanBodyBones h)
    {
        var arm=new Arm{upper=body.GetBoneTransform(u),fore=body.GetBoneTransform(f),hand=body.GetBoneTransform(h)};
        if(!arm.upper || !arm.fore || !arm.hand)return null;
        arm.a=Vector3.Distance(arm.upper.position,arm.fore.position);arm.b=Vector3.Distance(arm.fore.position,arm.hand.position);
        return arm;
    }
    // Seconds the release path takes.
    public static float FollowTime(School s)=>s switch
    {
        School.Fire=>.42f,School.Lightning=>.09f,School.Ice=>.6f,School.Arcane=>.5f,School.Divine=>.5f,School.Healing=>.55f,School.Dark=>.5f,
        School.Earth=>.34f,School.Wind=>.62f,School.Summoning=>.75f,School.Defence=>.3f,School.Gravity=>.4f,_=>.3f
    };
    static float Ease(float t)=>t*t*(3-2*t);
    // Where the hand is asked to be. lead: the casting arm (the other arm's place is given when it joins in).
    // u: 0..1 along the release; k: seconds gathered so far; t: time, for a tremble.
    public static Vector3 Place(School s,bool lead,bool released,float u,float k,float t)
    {
        float e=Ease(u);
        switch(s)
        {
            case School.Fire:
            {
                // Sweeping release: the hand is drawn back low and wide, then carried in one flat arc out, ahead and across.
                if(!lead)return released?Vector3.Lerp(new Vector3(.35f,-.5f,-.2f),new Vector3(.6f,-.35f,-.35f),e):new Vector3(.35f,-.5f,-.2f);
                float az=(released?Mathf.Lerp(-40,128,e):-40)*Mathf.Deg2Rad,up=released?Mathf.Lerp(-.3f,.12f,e):-.3f;
                return new Vector3(Mathf.Cos(az)*.9f,up,Mathf.Sin(az)*.9f);
            }
            case School.Lightning:
                // Sharp snap: cocked high beside the head, then thrown straight out in under a tenth of a second.
                if(!lead)return released?new Vector3(.3f,-.55f,-.3f):new Vector3(.25f,-.55f,-.1f);
                return released?Vector3.Lerp(new Vector3(.35f,.72f,-.12f),new Vector3(-.12f,.08f,.97f),1-(1-u)*(1-u)):new Vector3(.35f,.72f,-.12f);
            case School.Ice:
                // Controlled extension: from the chest straight out along one line, slowly, with no overshoot.
                if(!lead)return new Vector3(.15f,-.6f,.05f);
                return Vector3.Lerp(new Vector3(-.2f,-.02f,.42f),new Vector3(-.08f,.06f,.97f),released?e:0);
            case School.Arcane:
            {
                // Rotational: the hand draws a circle in front of the chest; on release the circle winds in and ahead.
                if(!lead)return new Vector3(.2f,-.55f,.1f);
                float turn=(k*1.7f+(released?u*1.25f:0))*Mathf.PI*2,r=.24f*(released?1-e:1),ahead=released?Mathf.Lerp(.58f,.93f,e):.58f;
                return new Vector3(-.05f+Mathf.Cos(turn)*r,.1f+Mathf.Sin(turn)*r,ahead);
            }
            case School.Divine:
                // Open posture: both arms lifted and spread, opening further as it is given.
                return Vector3.Lerp(new Vector3(.74f,.42f,.24f),new Vector3(.9f,.3f,.3f),released?e:0);
            case School.Healing:
                // Gathering: the hands are drawn together to the heart, then opened forward and low to give.
                return released?Vector3.Lerp(new Vector3(-.3f,-.12f,.42f),new Vector3(.2f,-.22f,.8f),e):Vector3.Lerp(new Vector3(.45f,-.3f,.45f),new Vector3(-.3f,-.12f,.42f),Mathf.Clamp01(k/.3f));
            case School.Dark:
            {
                // Restrained tension: clawed in close under the chin, the other arm held across the body; it trembles,
                // and lets go only a short way.
                float shake=Mathf.Sin(t*Mathf.PI*22)*.012f*(released?1-e:1);
                if(!lead)return new Vector3(-.42f+shake,-.38f,.3f);
                return Vector3.Lerp(new Vector3(-.2f+shake,.2f,.3f),new Vector3(-.12f,.1f,.47f),released?e:0);
            }
            case School.Earth:
                // Grounded push: both palms drawn back low at the hips, then driven forward and low from the legs.
                return Vector3.Lerp(new Vector3(.22f,-.62f,-.12f),new Vector3(.02f,-.4f,.88f),released?e:0);
            case School.Wind:
            {
                // Circular follow-through: wound across the body, then carried round one whole circle in front and let
                // run out ahead.
                if(!lead)return released?Vector3.Lerp(new Vector3(.4f,-.45f,-.1f),new Vector3(.55f,-.3f,-.35f),e):new Vector3(.4f,-.45f,-.1f);
                float turn=(released?Mathf.Lerp(150,-210,e):150)*Mathf.Deg2Rad,r=.58f;
                var on=new Vector3(Mathf.Cos(turn)*r,.02f+Mathf.Sin(turn)*r,.6f);
                return released && u>.82f?Vector3.Lerp(on,new Vector3(.1f,.1f,.95f),Ease((u-.82f)/.18f)):on;
            }
            case School.Summoning:
                // Deliberate placement: the hand goes out, then is lowered slowly onto a spot on the floor ahead.
                if(!lead)return new Vector3(.2f,-.55f,.15f);
                return Vector3.Lerp(new Vector3(.05f,-.02f,.72f),new Vector3(.05f,-.62f,.7f),released?e:0);
            case School.Defence:
                // Braced guard: forearms raised and crossed in front, held.
                return lead?Vector3.Lerp(new Vector3(-.34f,.3f,.5f),new Vector3(-.3f,.3f,.6f),released?e:0):Vector3.Lerp(new Vector3(-.3f,.02f,.46f),new Vector3(-.26f,.02f,.56f),released?e:0);
            case School.Gravity:
                // A weight pressed down: the palm lifted, then brought down on the thing aimed at.
                if(!lead)return new Vector3(.2f,-.55f,.1f);
                return Vector3.Lerp(new Vector3(.08f,.5f,.55f),new Vector3(.08f,-.32f,.72f),released?e*e:0);
        }
        return new Vector3(0,-.3f,.6f);
    }
    // Schools in which an empty second hand takes part.
    public static bool TwoHanded(School s)=>s==School.Divine || s==School.Healing || s==School.Earth || s==School.Defence || s==School.Dark;
    // gather, through: 0..1 from the body's cast spring. castSide: 0 the left arm casts, 1 the right. otherEmpty: the
    // other hand holds nothing. joined: both hands are on one conduit. stop: a strike, guard, blow or broken cast.
    public void Apply(School asked,float amount,float gather,float through,int castSide,bool leadHolds,bool otherEmpty,bool joined,bool stop,float dt)
    {
        if(chest==null || arms[0]==null || arms[1]==null)return;
        bool gathering=asked!=School.None && gather>.02f && through<=0;
        if(gathering && (released || weight<=0 || school!=asked))
        {
            // A new cast.
            if(weight<=0 || school!=asked)gatherClock=0;
            school=asked;released=false;clock=0;side=castSide;size=amount;
        }
        if(!released && school!=School.None && through>.02f && weight>0){released=true;clock=0;}
        if(released)clock+=dt;else if(gathering)gatherClock+=dt;
        float follow=FollowTime(school);
        Along=released?Mathf.Clamp01(clock/follow):0;
        float want=stop || school==School.None?0:released?(clock<follow+.16f?1:0):gathering?1:0;
        weight=Mathf.MoveTowards(weight,want,dt*(stop?12:want>weight?7:3.6f));
        if(weight<=0){if(want<=0){school=School.None;released=false;}return;}
        float w=Ease(weight)*Mathf.Clamp01(size);
        var lead=arms[side];var other=arms[1-side];
        if(joined && hasRest && restSide==side){Together(lead,other,w);return;}
        // With both hands on one conduit the pair moves less far: the hold comes first (Hold puts the second hand back
        // on the shaft afterwards). The leading hand goes only as far as leaves the second hand able to follow it.
        // What the leading hand holds keeps most of the line the cast gesture gave it (a staff carried by a lowered arm
        // would otherwise swing up through the head), as far as the wrist allows.
        var carried=lead.hand.rotation;var wristWas=lead.hand.localRotation;
        var upperWas=lead.upper.rotation;var foreWas=lead.fore.localRotation;
        var place=Place(school,true,released,Along,gatherClock,Time.time);
        float go=w*(joined?.6f:1);
        for(int tries=0;tries<6;tries++)
        {
            lead.upper.rotation=upperWas;lead.fore.localRotation=foreWas;lead.hand.localRotation=wristWas;
            Solve(lead,side,place,go);
            if(leadHolds)
            {
                var keep=Quaternion.Inverse(lead.fore.rotation)*carried;
                float turn=Quaternion.Angle(wristWas,keep);
                lead.hand.localRotation=Quaternion.Slerp(wristWas,keep,turn<1?0:Mathf.Min(.8f,55/turn));
            }
            if(!joined || !hasRest || !restOn || Vector3.Distance(other.upper.position,restOn.TransformPoint(restAt))<=other.Length*.97f)break;
            go*=.6f;
        }
        if(!joined && otherEmpty && TwoHanded(school))Solve(other,1-side,Place(school,school==School.Divine || school==School.Healing || school==School.Earth,released,Along,gatherClock,Time.time),w);
    }
    // Both hands on one conduit. Rest: where the second hand is against the leading one while nothing is cast (the hold
    // WeaponHold made). Hold: the second hand put back there, so a cast gesture never takes it off the shaft.
    // The place is kept against the conduit itself (its mount in the hand is turned by a cast, so a place kept against
    // the hand left the shaft).
    Vector3 restAt;Quaternion restTurn;Vector3 restIn;Quaternion restInTurn;bool hasRest;int restSide=-1;Transform restOn;
    // Both hands on one conduit, the gesture itself. The two hands and what they hold are carried as one piece: each
    // hand keeps the place and the turn it had against the chest in the hold, and the pair is moved together along
    // the school's path, as far as both arms reach (never past JoinedTravel). Nothing is turned, so the second hand
    // cannot leave the shaft and the spacing of the hands cannot change.
    public const float JoinedTravel=.3f;
    Vector3 restLead,restOther;Quaternion restLeadTurn,restOtherTurn;
    // For trials: how far the pair was carried from its hold in the last frame (m).
    public float Carried {get;private set;}
    void Together(Arm lead,Arm other,float w)
    {
        float sign=side==0?-1:1;
        var place=Place(school,true,released,Along,gatherClock,Time.time);
        var from=chest.TransformPoint(restLead);var fromOther=chest.TransformPoint(restOther);
        var to=lead.upper.position+chest.rotation*new Vector3(place.x*sign,place.y,place.z)*lead.Length;
        var move=Vector3.ClampMagnitude(to-from,JoinedTravel)*w;
        // As far as both arms can follow: each hand stays between an elbow folded to 55 degrees and 97 % of its arm
        // (or as folded or as straight as the hold itself already has that arm). Where the path leaves that, the pair
        // slides along the limit instead of stopping: the nearest place both arms can reach.
        void Within(Arm arm,Vector3 held,ref Vector3 by)
        {
            var s=arm.upper.position;var at=held+by-s;float d=at.magnitude,was=Vector3.Distance(s,held);
            if(d<1e-5f)return;
            float least=Mathf.Min(Mathf.Sqrt(arm.a*arm.a+arm.b*arm.b-2*arm.a*arm.b*Mathf.Cos(55*Mathf.Deg2Rad)),was);
            float most=Mathf.Max(arm.Length*.97f,Mathf.Min(was,arm.Length*.985f));
            by+=at/d*(Mathf.Clamp(d,least,most)-d);
        }
        for(int i=0;i<10;i++){Within(lead,from,ref move);Within(other,fromOther,ref move);}
        Carried=move.magnitude;
        if(move.sqrMagnitude<1e-8f)return;
        // The arms come off the hold's own pose as the pair leaves its place (no step where the gesture begins).
        float k=Ease(Mathf.Clamp01(move.magnitude/.03f));
        Reach(lead,side,from+move,k);Reach(other,1-side,fromOther+move,k);
        lead.hand.rotation=Quaternion.Slerp(lead.hand.rotation,chest.rotation*restLeadTurn,k);
        other.hand.rotation=Quaternion.Slerp(other.hand.rotation,chest.rotation*restOtherTurn,k);
    }
    public void Rest(int leadSide,Transform conduit)
    {
        if(arms[0]==null || arms[1]==null || !conduit || chest==null)return;
        var other=arms[1-leadSide];
        restLead=chest.InverseTransformPoint(arms[leadSide].hand.position);restOther=chest.InverseTransformPoint(other.hand.position);
        restLeadTurn=Quaternion.Inverse(chest.rotation)*arms[leadSide].hand.rotation;restOtherTurn=Quaternion.Inverse(chest.rotation)*other.hand.rotation;
        restAt=conduit.InverseTransformPoint(other.hand.position);restTurn=Quaternion.Inverse(conduit.rotation)*other.hand.rotation;
        // How the conduit lies in the leading hand: WeaponHold sets that afresh every frame, for the pose of that frame.
        var hand=arms[leadSide].hand;
        restIn=Quaternion.Inverse(hand.rotation)*(conduit.position-hand.position);restInTurn=Quaternion.Inverse(hand.rotation)*conduit.rotation;
        hasRest=true;restSide=leadSide;restOn=conduit;
    }
    public void Forget(){hasRest=false;restSide=-1;restOn=null;}
    // For trials: how far the second hand's place was from its shoulder (arm lengths), how far short of it the hand
    // was left (m), and the frame it was last put there.
    public float HoldAsked {get;private set;}
    public float HoldMiss {get;private set;}
    public int HoldFrame {get;private set;}
    public void Hold(int leadSide,float amount)
    {
        if(!hasRest || !restOn || restSide!=leadSide || amount<=0 || arms[0]==null || arms[1]==null || chest==null)return;
        var lead=arms[leadSide];var other=arms[1-leadSide];
        float k=Ease(Mathf.Clamp01(amount));
        var turnWas=other.hand.rotation;
        // The conduit goes with the leading hand as it lay there in the hold; left where the cast's own pose had put it, it stood
        // up to 6 cm and some degrees off, and the second hand could not reach its place on it.
        restOn.SetPositionAndRotation(Vector3.Lerp(restOn.position,lead.hand.position+lead.hand.rotation*restIn,k),Quaternion.Slerp(restOn.rotation,lead.hand.rotation*restInTurn,k));
        var to=restOn.TransformPoint(restAt);
        HoldAsked=Vector3.Distance(other.upper.position,to)/other.Length;
        Reach(other,1-leadSide,to,k);
        HoldMiss=Vector3.Distance(other.hand.position,to);HoldFrame=Time.frameCount;
        other.hand.rotation=Quaternion.Slerp(turnWas,restOn.rotation*restTurn,k);
    }
    void Solve(Arm arm,int which,Vector3 place,float w)
    {
        if(w<=0)return;
        float sign=which==0?-1:1;
        // Never further than the arm reaches.
        var dir=new Vector3(place.x*sign,place.y,place.z);
        var target=arm.upper.position+chest.rotation*dir*arm.Length;
        Reach(arm,which,target,w);
    }
    // For trials: one arm sent to a point in the world, however far (R2.12: what cannot be reached is not reached for
    // by lengthening the arm). Gives the wrist's distance from the shoulder as a share of the arm's length.
    public float ReachFor(int which,Vector3 world)
    {
        var arm=arms[which];if(arm==null || chest==null)return -1;
        Reach(arm,which,world,1);
        return Vector3.Distance(arm.upper.position,arm.hand.position)/arm.Length;
    }
    // Two bones onto a point, at their own lengths. The elbow hangs down, out and a little back.
    void Reach(Arm arm,int which,Vector3 target,float w)
    {
        float sign=which==0?-1:1;
        Quaternion u0=arm.upper.rotation,f0=arm.fore.localRotation;
        var s=arm.upper.position;
        var to=target-s;float d=to.magnitude;
        if(d<1e-4f)return;
        // Between an elbow folded to 55 degrees and an arm a little short of straight.
        float least=Mathf.Sqrt(arm.a*arm.a+arm.b*arm.b-2*arm.a*arm.b*Mathf.Cos(55*Mathf.Deg2Rad)),most=arm.Length*.985f;
        float reach=Mathf.Clamp(d,least,most);
        var n=to/d;
        float along=(arm.a*arm.a-arm.b*arm.b+reach*reach)/(2*reach),high=Mathf.Sqrt(Mathf.Max(0,arm.a*arm.a-along*along));
        var hint=chest.rotation*new Vector3(sign*.55f,-.75f,-.35f);
        var pole=Vector3.ProjectOnPlane(hint,n);
        if(pole.sqrMagnitude<1e-5f)pole=Vector3.ProjectOnPlane(chest.rotation*Vector3.down,n);
        pole.Normalize();
        var elbow=s+n*along+pole*high;var wrist=s+n*reach;
        arm.upper.rotation=Quaternion.FromToRotation(arm.fore.position-s,elbow-s)*arm.upper.rotation;
        arm.fore.rotation=Quaternion.FromToRotation(arm.hand.position-arm.fore.position,wrist-arm.fore.position)*arm.fore.rotation;
        if(w<1)
        {
            var u1=arm.upper.rotation;var f1=arm.fore.localRotation;
            arm.upper.rotation=Quaternion.Slerp(u0,u1,w);
            arm.fore.localRotation=Quaternion.Slerp(f0,f1,w);
        }
    }
}
