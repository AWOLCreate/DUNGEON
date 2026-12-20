using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Section 41: a rolling boulder down a sloping passage. Clue: the boulder itself, chocked in a niche at the top, and
// two long grooves worn down the middle of the floor where it has rolled before. A proud flagstone a few metres below
// lets it go. Counters: keep to the side of the passage (it rolls down the middle), retreat, set it off from safety,
// lash the chock (Strength assists: Disabled), or knock a lashed chock out from beside the boulder to send it down at
// whatever is below. It rolls once (spent) and comes to rest broken at the bottom, leaving nothing in the way.
// Root: at the top of the run on the floor. path: the floor line, top to bottom, in world space.
public sealed class RollingBoulder : TrapVariant
{
    public override string Kind=>"boulder";
    public Vector3[] path=new Vector3[0];
    public Transform ball,plate,chock;
    public TrapHandle lash;
    // Resting at the top it stands in the passage: the navmesh is cut round it (creatures and the way-finding go by the
    // side, as the counter says); rolling or broken it cuts nothing.
    public NavMeshObstacle carve;
    public float Travelled {get;private set;}
    public bool Rolling {get;private set;}
    float total,startAt=-1;
    readonly Vector2 plateHalf=new(1.1f,.5f);
    public float PlateAt=4.5f;
    public override void Shape(System.Random rng){}
    protected override void Site(System.Random rng)
    {
        total=0;for(int k=1;k<path.Length;k++)total+=Vector3.Distance(path[k-1],path[k]);
        float r=data.radius;
        ball=Part(transform,PrimitiveType.Sphere,Vector3.zero,Vector3.one*r*2,"Masonry",true).transform;ball.name="Clue boulder";
        Moving(ball.gameObject);
        carve=ball.gameObject.AddComponent<NavMeshObstacle>();carve.shape=NavMeshObstacleShape.Capsule;carve.radius=.5f;carve.height=1;carve.carving=true;carve.carveOnlyStationary=true;
        chock=Part(transform,PrimitiveType.Cube,Vector3.zero,new Vector3(1.2f,.28f,.35f),"Bark").transform;chock.name="Clue chock";
        // Grooves down the middle, both sides of the line it takes.
        for(float d=0;d<total;d+=1.2f)
        {
            var p=At(d);var dir=Dir(d);var side=Vector3.Cross(Vector3.up,dir);
            foreach(int s in new[]{-1,1})
            {
                var g=Part(transform,PrimitiveType.Cube,Vector3.zero,new Vector3(.05f,.004f,1.1f),"Night");g.name="Clue groove";
                g.transform.SetPositionAndRotation(p+side*s*.35f+Vector3.up*.004f,Quaternion.LookRotation(dir));g.transform.SetParent(transform,true);
            }
        }
        var pp=At(PlateAt);
        plate=Plate(transform,Vector3.zero,plateHalf);plate.SetPositionAndRotation(pp,Quaternion.LookRotation(At(PlateAt+.6f)-At(PlateAt-.6f)));
        lash=Handle(transform,Vector3.zero,"chock","Lash the chock",2.4f);
        Pose(State);
    }
    public Vector3 At(float d)
    {
        d=Mathf.Clamp(d,0,total);
        for(int k=1;k<path.Length;k++){float l=Vector3.Distance(path[k-1],path[k]);if(d<=l || k==path.Length-1)return Vector3.Lerp(path[k-1],path[k],l>0?Mathf.Clamp01(d/l):0);d-=l;}
        return path.Length>0?path[0]:transform.position;
    }
    Vector3 Dir(float d){var v=Vector3.ProjectOnPlane(At(d+.6f)-At(d-.6f),Vector3.up);return v.sqrMagnitude>1e-4f?v.normalized:transform.forward;}
    void Rest(float d)
    {
        Travelled=d;
        var dir=Dir(d);
        ball.position=At(d)+Vector3.up*data.radius;
        chock.SetPositionAndRotation(At(0)+dir*(data.radius+.2f)+Vector3.up*.14f,Quaternion.LookRotation(dir));
        lash.transform.position=At(0)+Vector3.Cross(Vector3.up,dir)*1.6f+dir*.4f+Vector3.up*.6f;
    }
    protected override void Update()
    {
        base.Update();
        if(!Host || !ball)return;
        if(Live && Load(plate,plateHalf,out var who)>=data.threshold)Fire(who==""?"weight":who);
        if(!Rolling || Time.time<startAt)return;
        float t=Time.time-startAt,speed=Mathf.Min(7,2+4.5f*t);
        float d=Mathf.Min(total,Travelled+speed*Time.deltaTime);
        var dir=Dir(d);
        ball.position=At(d)+Vector3.up*data.radius;
        ball.Rotate(Vector3.Cross(Vector3.up,dir),speed*Time.deltaTime/data.radius*Mathf.Rad2Deg,Space.World);
        Travelled=d;
        foreach(var h in Bodies(ball.position,Vector3.one*data.radius,Quaternion.identity))
            if((h.transform.position+Vector3.up*.9f-ball.position).magnitude<data.radius+.55f && Hit(h,ball.position))
                AudioCuePlayer.Play("Heavy",ball.position,Bus.Combat,.6f);
        if(d>=total-.01f)
        {
            Rolling=false;
            AudioCuePlayer.Play("Collapse",ball.position,Bus.Environment,.6f);
            HuntCue.Burst(ball.position,new Color(.5f,.48f,.44f),20,Vector3.up);
            Stimulus.Emit(ball.position,transform,NoiseKind.Landing,85);
            Broken();
        }
    }
    // At the bottom it breaks: no collider left in the passage.
    void Broken(){if(carve)carve.enabled=false;if(ball.TryGetComponent<Collider>(out var c))c.enabled=false;ball.localScale=new Vector3(data.radius*2,data.radius*1.1f,data.radius*2);ball.position=At(total)+Vector3.up*data.radius*.5f;}
    protected override void Payload(string by)
    {
        Rolling=true;startAt=Time.time+data.delay;Travelled=0;
        if(carve)carve.enabled=false;
        AudioCuePlayer.Play("Release",chock.position,Bus.Environment,.6f);
        AudioCuePlayer.Play("Groan",ball.position,Bus.Environment,.55f);
        Stimulus.Emit(ball.position,transform,NoiseKind.Mechanism,70);
        chock.position+=Vector3.down*.1f+chock.right*.6f;
    }
    public override string Verb(TrapHandle h,PlayerAttack who)=>State==TrapState.Disabled?"Knock the chock out":"Lash the chock";
    public override bool Workable(TrapHandle h,PlayerAttack who,out string why){why="";return State==TrapState.Disabled || Live;}
    public override void Work(TrapHandle h,PlayerAttack who)
    {
        AudioCuePlayer.Play("Lash",chock.position,Bus.Environment,.45f);
        if(State==TrapState.Disabled){Repair("player",out _);Fire("player");}
        else Disable("player");
    }
    protected override void Rearmed(){if(!ball)return;Rolling=false;if(carve)carve.enabled=true;if(ball.TryGetComponent<Collider>(out var c))c.enabled=true;ball.localScale=Vector3.one*data.radius*2;Rest(0);}
    protected override void Pose(TrapState s)
    {
        if(!ball)return;
        bool spent=s==TrapState.Triggered || s==TrapState.Destroyed || s==TrapState.Exposed;
        Rest(spent?total:0);
        if(spent)Broken();
    }
}
