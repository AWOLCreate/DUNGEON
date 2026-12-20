using System;
using UnityEngine;
using UnityEngine.AI;

// Section 44: a member's errand on foot. The creature's brain is paused and its body walks the navigation mesh to a place
// (to lay a wire, to look at a fallen ally's body, to answer a bell, to move to a new den), works there for a moment, and
// hands back to its brain. Nothing is teleported: if the way is blocked, it gives up; if it is struck, or it sees a player
// on the way, it drops the errand and its brain takes over at once. The work happens only on arrival, so a member killed
// on the way lays no wire.
public sealed class AmbushErrand : MonoBehaviour
{
    public enum Phase { Starting, Walking, Working, Done, Failed }
    public MonsterBrain Brain {get;private set;}
    public Vector3 Goal {get;private set;}
    public string Why {get;private set;}="";
    public Phase Now {get;private set;}
    public string Outcome {get;private set;}="";
    public float Walked {get;private set;}
    public float Started {get;private set;}
    Action<AmbushErrand> arrived,failed;
    float work,since,timeout;
    Vector3[] corners;int corner;
    float stuck;Vector3 last;
    static readonly RaycastHit[] ground=new RaycastHit[8];

    public static AmbushErrand Send(MonsterBrain b,Vector3 goal,string why,float workSeconds,Action<AmbushErrand> arrived,Action<AmbushErrand> failed=null)
    {
        if(!b || b.Life.IsDead)return null;
        var old=b.GetComponent<AmbushErrand>();if(old)Destroy(old);
        var e=b.gameObject.AddComponent<AmbushErrand>();
        e.Brain=b;e.Goal=goal;e.Why=why;e.work=workSeconds;e.arrived=arrived;e.failed=failed;
        e.timeout=AmbushTuning.Live.errandTimeout;e.Started=Time.time;e.Now=Phase.Starting;
        b.Life.Impact+=e.Struck;
        return e;
    }
    void OnDestroy(){if(Brain)Brain.Life.Impact-=Struck;}
    void Struck(CombatImpact hit){if(Now==Phase.Walking || Now==Phase.Working || Now==Phase.Starting)Fail("struck on the way");}
    void Fail(string why)
    {
        if(Now==Phase.Done || Now==Phase.Failed)return;
        Now=Phase.Failed;Outcome=why;
        if(Brain && !Brain.Life.IsDead)Brain.enabled=true;
        failed?.Invoke(this);
        Destroy(this);
    }
    void Finish()
    {
        Now=Phase.Done;Outcome="done";
        if(Brain && !Brain.Life.IsDead)Brain.enabled=true;
        arrived?.Invoke(this);
        Destroy(this);
    }
    void Update()
    {
        if(!Brain || Brain.Life.IsDead){Fail("died on the way");return;}
        if(Time.time-Started>timeout){Fail("took too long");return;}
        switch(Now)
        {
            case Phase.Starting:
                // Its brain runs Start (motion) once before it is paused.
                if(Brain.Motion==null)return;
                {
                    string why=Way(Brain.transform.position,Goal,ignore,out corners,out var end);
                    if(why!=""){Fail(why);return;}
                    corner=1;Goal=end;
                }
                Brain.enabled=false;Now=Phase.Walking;since=Time.time;last=Brain.transform.position;
                break;
            case Phase.Walking:
            {
                if(Noticed()){Fail("saw a player on the way");return;}
                var pos=Brain.transform.position;
                while(corners!=null && corner<corners.Length-1 && Flat(corners[corner]-pos).magnitude<.35f)corner++;
                var target=corners!=null && corner<corners.Length?corners[corner]:Goal;
                var dir=Flat(target-pos);
                if(Flat(Goal-pos).magnitude<.8f){Now=Phase.Working;since=Time.time;return;}
                if(dir.sqrMagnitude<.0001f){corner++;return;}
                float speed=AmbushTuning.Live.errandSpeed;
                var step=dir.normalized*Mathf.Min(dir.magnitude,speed*Time.deltaTime);
                var next=pos+step;
                // Keep to the floor under it (stairs and slopes), never onto bodies or loose things.
                int n=Physics.RaycastNonAlloc(next+Vector3.up*.6f,Vector3.down,ground,1.6f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                float best=float.MaxValue;
                for(int i=0;i<n;i++)
                {
                    var h=ground[i];
                    if(h.distance>=best || h.normal.y<.6f || h.collider.GetComponentInParent<Health>() || h.collider.GetComponentInParent<LootItem>())continue;
                    best=h.distance;next.y=h.point.y;
                }
                Walked+=Flat(next-pos).magnitude;
                Brain.transform.position=next;
                Brain.transform.rotation=Quaternion.Slerp(Brain.transform.rotation,Quaternion.LookRotation(dir.normalized,Vector3.up),Time.deltaTime*8);
                Brain.Motion.Play("Walk",-1,speed/2.2f);
                if(Time.time-since>1.5f){if(Flat(Brain.transform.position-last).magnitude<.2f){Fail("stuck on the way");return;}since=Time.time;last=Brain.transform.position;}
                break;
            }
            case Phase.Working:
                if(Noticed()){Fail("saw a player while working");return;}
                Brain.Motion.Play("Idle");
                if(Time.time-since>=work)Finish();
                break;
        }
    }
    // A player in clear sight ends the errand: the brain sees them next frame and does what it does.
    bool Noticed()
    {
        var eye=Brain.transform.position+Vector3.up*Brain.data.height*.8f;
        foreach(var p in DungeonDirector.Party())
        {
            var to=p+Vector3.up*1.2f-eye;
            if(to.magnitude>Brain.data.sight)continue;
            if(Vector3.Angle(Brain.transform.forward,Flat(to))>Brain.data.fov*.5f+20)continue;
            if(TrapAnchors.Sight(eye,p+Vector3.up*1.2f))return true;
        }
        return false;
    }
    static Vector3 Flat(Vector3 v){v.y=0;return v;}
    public TrapMechanism ignore;
    // The way an errand would walk: "" when there is one, else why not. The group lives here and knows where the ruins'
    // live traps are: an errand never walks through one (the trap it goes to work on excepted). A tripwire it knows of
    // is stepped over; a pit, a blade or a plate is not crossed.
    public static string Way(Vector3 from,Vector3 goal,TrapMechanism ignore,out Vector3[] corners,out Vector3 end)
    {
        corners=null;end=goal;
        // A body standing a little off the mesh (on a crate, a ledge, a post in a corner) steps onto it first.
        if(!NavMesh.SamplePosition(from,out var a,2,NavMesh.AllAreas) && !NavMesh.SamplePosition(from,out a,6,NavMesh.AllAreas))return "off the walkable floor where it stands ("+from.ToString("F1")+")";
        if(!NavMesh.SamplePosition(goal,out var b,2,NavMesh.AllAreas))return "off the walkable floor at the goal ("+goal.ToString("F1")+")";
        var path=new NavMeshPath();
        if(!NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)return "no way there";
        corners=path.corners;end=b.position;
        var through=TrapOnWay(corners,ignore);
        return through?"the way passes a live trap ("+through.id+")":"";
    }
    public static string Way(Vector3 from,Vector3 goal,TrapMechanism ignore=null)=>Way(from,goal,ignore,out _,out _);
    static TrapMechanism TrapOnWay(Vector3[] way,TrapMechanism except)
    {
        if(way==null)return null;
        foreach(var t in TrapMechanism.All)
        {
            if(!t || t==except || !t.Live || t is Tripwire)continue;
            var at=t is Tripwire w?w.Mid:t.transform.position;
            for(int i=1;i<way.Length;i++)
            {
                var a=way[i-1];var b=way[i];var ab=b-a;
                float k=ab.sqrMagnitude<.0001f?0:Mathf.Clamp01(Vector3.Dot(at-a,ab)/ab.sqrMagnitude);
                var near=a+ab*k;
                if(Mathf.Abs(near.y-at.y)<3 && Flat(near-at).magnitude<1.3f)return t;
            }
        }
        return null;
    }
}
