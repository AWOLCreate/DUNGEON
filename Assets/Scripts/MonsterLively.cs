using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random=UnityEngine.Random;

// Something a creature does when it is not striking: hops aside, runs a ring round its quarry, feints, beats its chest. It hurts nobody, and
// a blow may grow out of it (Art/Bestiary/beasts/lively.py).
[System.Serializable]
public sealed class MonsterAntic
{
    [Tooltip("The clip it plays.")] public string id="";
    [Min(0)] public float seconds,minimum,maximum=6,cooldown=4;
    [Min(0)] public float weight=1;
    [Tooltip("Done to get away from somebody who is too close.")] public bool near;
    [Tooltip("Quick enough to be out of the way of a blow it sees coming.")] public bool dodge;
    [Tooltip("The blows that may follow at once.")] public string[] into={};
    [Tooltip("Where it goes: metres to its left and ahead, degrees turned to its left, every fifteenth of a second.")] public Vector3[] way={};
}

// Going somewhere while it does it. A blow or an antic with a way of its own (MonsterStrike.way) carries the creature along that way, the same
// one its clip was made for, so its feet hold the floor. A blow with none moves as it always has: straight on, by its advance.
public sealed partial class MonsterBrain
{
    // Trials switch it off to measure the rest.
    public static bool Lively=true;
    public const float WayStep=1/15f;
    public int Antics {get;private set;}
    public int Dodges {get;private set;}
    public MonsterAntic Antic {get;private set;}
    readonly Dictionary<MonsterAntic,float> tired=new();
    float along,stride=1,nextAntic,nextCharge;
    static Vector3 Along(Vector3[] way,float t)
    {
        float x=Mathf.Clamp(t/WayStep,0,way.Length-1);int i=Mathf.Min((int)x,way.Length-2);
        return Vector3.Lerp(way[i],way[i+1],x-i);
    }
    // A variant may rest longer after a blow than its origin: the way is walked at the pace the clip is played.
    static float WayTime(MonsterStrike m,float t)
    {
        float hit=m.startup+m.active,whole=(m.way.Length-1)*WayStep;
        return t<=hit?t:hit+(t-hit)*Mathf.Max(0,whole-hit)/Mathf.Max(.01f,m.recovery);
    }
    // The way ahead is drawn out or in so that it ends where the blow reaches them.
    void SetOut(MonsterStrike m,float from)
    {
        along=from;stride=1;
        if(!m.Travels || m.flank || !Target)return;
        float ahead=Along(m.way,m.startup+m.active).y-Along(m.way,from).y;
        if(ahead>.2f)stride=Mathf.Clamp((Flat(Target.transform.position-Pos).magnitude-(m.reach-m.advance))/ahead,.25f,1.15f);
    }
    // One frame along a way, from where it was to t. turn: how fast it comes round after its quarry meanwhile, degrees a second.
    void Travel(Vector3[] way,float t,bool stretched,float turn)
    {
        var a=Along(way,along);var b=Along(way,t);along=t;
        var course=transform.rotation*Quaternion.Euler(0,a.z,0);
        if(turn>0 && Target)
        {
            var to=Flat(Target.transform.position-Pos);
            if(to.sqrMagnitude>.0001f)course=Quaternion.RotateTowards(course,Quaternion.LookRotation(to),Time.deltaTime*turn);
        }
        transform.rotation=course*Quaternion.Euler(0,-b.z,0);
        if(Time.deltaTime<=0)return;
        float ahead=b.y-a.y;if(stretched && ahead>0)ahead*=stride;
        Vector3 go=course*new Vector3(a.x-b.x,0,0)/Time.deltaTime,on=course*Vector3.forward*(ahead/Time.deltaTime),v=go+on;
        if(v.sqrMagnitude<.0001f)return;
        // Against a wall, or against them, it slides along.
        if(Free(v.normalized,Mathf.Min(.32f,v.magnitude*Time.deltaTime)))Step(v);
        else{Step(go);Step(on);}
    }
    // Whether there is floor all along the way, and nothing solid standing in it.
    bool Room(Vector3[] way,float scale=1)
    {
        if(way.Length<2)return true;
        if(!NavMesh.SamplePosition(Pos,out var from,1,NavMesh.AllAreas))return false;
        var at=from.position;var last=Vector3.zero;
        for(int i=1;i<=4;i++)
        {
            var p=Along(way,(way.Length-1)*WayStep*i/4);var step=new Vector3(last.x-p.x,0,(p.y-last.y)*scale);last=p;
            if(step.sqrMagnitude<.01f)continue;
            var to=at+transform.rotation*step;
            if(NavMesh.Raycast(at,to,out _,NavMesh.AllAreas))return false;
            at=to;
        }
        var whole=Flat(at-from.position);
        return whole.magnitude<.1f || Free(whole.normalized,Mathf.Min(.5f,whole.magnitude));
    }
    // A way that leaves the straight line needs looking at before it is taken.
    bool Uncluttered(MonsterStrike m)
    {
        if(!m.Travels)return true;
        float side=0;foreach(var p in m.way)side=Mathf.Max(side,Mathf.Abs(p.x));
        return side<.45f || Room(m.way,.8f);
    }
    MonsterAntic Fancy(float range,bool dodging)
    {
        MonsterAntic choice=null;float total=0;
        foreach(var a in data.antics)
        {
            if(a.way.Length<2 || range<a.minimum && !dodging || range>a.maximum || dodging && !a.dodge || tired.TryGetValue(a,out var until) && Time.time<until)continue;
            float w=a.weight*(a==Antic?.2f:1)*(a.near && range<Size+1.2f?2:1);
            if(w<=0 || !Room(a.way))continue;
            total+=w;if(Random.value*total<w)choice=a;
        }
        return choice;
    }
    void Begin(MonsterAntic a)
    {
        Antic=a;Antics++;tired[a]=Time.time+a.seconds+a.cooldown;along=0;stride=1;
        Enter(HuntState.Caper);
        if(a.seconds>1)Voice("Alert",.3f);
    }
    // Out of the way of a blow it has seen coming, if it has anywhere to go.
    bool Dodge(float range)
    {
        if(!Lively || (data.antics==null || data.antics.Length==0))return false;
        var a=Fancy(range,true);if(a==null)return false;
        Dodges++;Begin(a);return true;
    }
    // Between blows: true while it is at it. Whoever is waiting for a turn is the more restless for it.
    bool Caper(float range,Vector3 dir)
    {
        if(State==HuntState.Caper)
        {
            float t=Mathf.Min(Age,Antic.seconds);
            Travel(Antic.way,t,false,110);
            if(Age<Antic.seconds)return true;
            nextAntic=Time.time+Random.Range(.7f,1.8f);
            Enter(HuntState.Position);
            if(Seen && Token() && Vector3.Angle(transform.forward,dir)<40 && Clear(Target.transform.position+Vector3.up*.84f,Target.transform))
            {
                MonsterStrike next=null;float total=.6f;
                foreach(var id in Antic.into)
                {
                    var m=Named(id);
                    if(m==null || range<m.minimum || range>m.reach || reuse.TryGetValue(m,out var until) && Time.time<until || !Uncluttered(m))continue;
                    total+=m.weight;if(Random.value*total<m.weight)next=m;
                }
                if(next!=null)Launch(next);
            }
            return true;
        }
        if(!Lively || (data.antics==null || data.antics.Length==0) || !Seen || Time.time<nextAntic || State!=HuntState.Pursue && State!=HuntState.Position && State!=HuntState.Retreat)return false;
        nextAntic=Time.time+Random.Range(.35f,.7f);
        if(Random.value>(Time.time<delay || !Token()?.75f:.2f))return false;
        var a=Fancy(range,false);if(a==null)return false;
        Begin(a);return true;
    }
    // It need not come close first: a charge or a leap begins from as far off as it carries.
    bool Charge(float range,Vector3 dir)
    {
        if(!Lively || data.antics==null || data.antics.Length==0 || Time.time<delay || Time.time<nextCharge)return false;
        nextCharge=Time.time+Random.Range(.25f,.5f);
        if(Random.value>.5f || Vector3.Angle(transform.forward,dir)>24 || !Token() || !Clear(Target.transform.position+Vector3.up*.84f,Target.transform))return false;
        var m=Pick(range);if(m==null)return false;
        Launch(m);return true;
    }
    // It does not come on in a straight line.
    Vector3 Weave(float range,float near,Vector3 dir)=>data.weave<=0 || !Lively?Vector3.zero:
        Vector3.Cross(Vector3.up,dir)*(data.weave*Mathf.Sin(Time.time*2.3f+Mathf.Repeat(Mathf.Abs(GetInstanceID())*.37f,6.28f))*Mathf.Clamp01((range-near-.8f)/2.5f));
    // How fast the walk or the run is played so that the feet hold the ground: the clips are made for so much of its origin's speed.
    public float Footfall(float ratio)=>(ratio>.58f?ratio*1.25f:ratio*2.75f)*data.tread;
    // Which gait carries it the way it is going: facing its quarry it steps sideways and backwards.
    string Gait(float ratio,out float pace)
    {
        pace=0;
        if(Target && Lively)
        {
            var v=transform.InverseTransformDirection(Velocity);
            if(data.sidePace>0 && Mathf.Abs(v.x)>Mathf.Abs(v.z)*1.15f){pace=data.sidePace;return v.x<0?"StrafeL":"StrafeR";}
            if(data.backPace>0 && v.z<-Mathf.Abs(v.x)*.5f){pace=data.backPace;return "Back";}
        }
        return ratio>.58f?"Run":"Walk";
    }
}
