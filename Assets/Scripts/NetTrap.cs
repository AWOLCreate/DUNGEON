using System.Collections.Generic;
using UnityEngine;

// Section 41: a net. A weighted net bundled under the roof, its rope running down to a cleat on the wall; a proud
// flagstone under it lets it go. Clue: the rope overhead, the bundle if one looks up, the cleat. It does no damage: it
// holds whoever it falls on (a creature tears free after data.holdSeconds; a player cuts their way out, Dexterity
// assists) and the noise of it carries. Counters: look up and go round, cut the rope at the cleat while nobody is
// under it (it falls on nothing: spent), or set it off from safety. Root: floor under the bundle; x towards the cleat.
public sealed class NetTrap : TrapVariant
{
    public override string Kind=>"net";
    public float ceiling=5.6f,wall=2.6f;
    public Transform bundle,net,rope,plate;
    public TrapHandle cleat,cut;
    public readonly List<Health> held=new();
    float dropAt=-1;
    readonly Vector2 plateHalf=new(.6f,.6f);
    public override void Shape(System.Random rng){}
    protected override void Site(System.Random rng)
    {
        float r=data.radius;
        bundle=Part(transform,PrimitiveType.Sphere,new Vector3(0,ceiling-.35f,0),new Vector3(1.1f,.5f,1.1f),"Sand").transform;bundle.name="Clue bundle";
        var top=new Vector3(.45f,ceiling-.4f,0);var low=new Vector3(wall-.06f,1.4f,data.radius+1.4f);
        rope=Part(transform,PrimitiveType.Cylinder,(top+low)*.5f,new Vector3(.03f,(top-low).magnitude*.5f,.03f),"Sand").transform;rope.name="Clue rope";
        rope.localRotation=Quaternion.FromToRotation(Vector3.up,top-low);
        Part(transform,PrimitiveType.Cube,low,new Vector3(.08f,.25f,.12f),"Tin").name="Clue cleat";
        net=new GameObject("Net").transform;net.SetParent(transform,false);net.localPosition=new Vector3(0,ceiling-.4f,0);
        for(int k=-4;k<=4;k++)
        {
            Part(net,PrimitiveType.Cube,new Vector3(k*r/4,0,0),new Vector3(.02f,.02f,r*2),"Sand");
            Part(net,PrimitiveType.Cube,new Vector3(0,0,k*r/4),new Vector3(r*2,.02f,.02f),"Sand");
        }
        net.gameObject.SetActive(false);
        plate=Plate(transform,Vector3.zero,plateHalf);
        cleat=Handle(transform,low+new Vector3(-.5f,-.6f,0),"cleat","Cut the rope",2);
        cut=Handle(transform,new Vector3(0,.5f,0),"free","Cut your way out",r+.6f);
        // Whoever is under the net looks down at it: the whole net on the floor is the point to work.
        Destroy(cut.GetComponent<Collider>());var spread=cut.gameObject.AddComponent<BoxCollider>();spread.isTrigger=true;spread.center=new Vector3(0,-.45f,0);spread.size=new Vector3(r*2,.1f,r*2);
        Pose(State);
    }
    protected override void Update()
    {
        base.Update();
        if(!Host || !plate)return;
        if(Live && Load(plate,plateHalf,out var who)>=data.threshold)Fire(who==""?"weight":who);
        if(dropAt>=0)
        {
            float t=Time.time-dropAt,fall=.5f*9.81f*t*t,h=ceiling-.45f;
            net.localPosition=new Vector3(0,Mathf.Max(.05f,ceiling-.4f-fall),0);
            if(fall>=h)
            {
                dropAt=-1;
                AudioCuePlayer.Play("Lash",transform.position,Bus.Environment,.5f);
                foreach(var b in Bodies(transform.position+Vector3.up,new Vector3(data.radius,1,data.radius),transform.rotation))
                {
                    if(Boss(b) || !struck.Add(b))continue;
                    bool player=b.GetComponent<PlayerAttack>();
                    TrapHold.Grip(b,this,player?-1:data.holdSeconds);held.Add(b);
                }
            }
        }
        held.RemoveAll(h=>!h || !TrapHold.Held(h));
    }
    protected override void Payload(string by)
    {
        if(bundle)bundle.gameObject.SetActive(false);
        net.gameObject.SetActive(true);dropAt=Time.time+data.delay;
        AudioCuePlayer.Play("Release",transform.position+Vector3.up*ceiling,Bus.Environment,.55f);
        Stimulus.Emit(transform.position,transform,NoiseKind.Mechanism,70,1);
    }
    public override string Verb(TrapHandle h,PlayerAttack who)=>h.role=="free"?"Cut your way out":"Cut the rope";
    public override bool Workable(TrapHandle h,PlayerAttack who,out string why)
    {
        why="";
        if(h.role=="free")return who && held.Exists(x=>x && x.gameObject==who.gameObject);
        return Live;
    }
    public override void Work(TrapHandle h,PlayerAttack who)
    {
        AudioCuePlayer.Play("Lash",h.transform.position,Bus.Environment,.45f);
        if(h.role=="free"){TrapHold.Free(who);held.RemoveAll(x=>!x || x.gameObject==who.gameObject);return;}
        Learn();Fire("cut");
    }
    protected override void Pose(TrapState s)
    {
        bool down=s!=TrapState.Armed && s!=TrapState.Reset && s!=TrapState.Disabled;
        if(net){net.gameObject.SetActive(down);net.localPosition=new Vector3(0,down?.05f:ceiling-.4f,0);}
        if(bundle)bundle.gameObject.SetActive(!down);
    }
    protected override void Rearmed(){Pose(TrapState.Reset);}
}
