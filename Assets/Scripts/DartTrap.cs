using UnityEngine;

// Section 41: pressure plate and wall darts. Clue: a slab standing proud of the floor with a dark gap round it, and a
// row of small dark holes in the wall at waist height. Counters: step round the slab, set it off from safety (a thrown
// or weighted thing on it), obstruct the launcher (anything solid in front of the holes stops the darts; or pack the
// holes by hand: Disabled), or time it (three volleys, three seconds between them, then it is spent).
// Root: on the floor at the plate; local +x points at the launcher wall, whose face is span away.
public sealed class DartTrap : TrapVariant
{
    public override string Kind=>"darts";
    public float span=2.6f;
    public Transform plate,launcher;
    public TrapHandle pack;
    bool pressed;
    readonly Vector2 plateHalf=new(.55f,.55f);
    public override void Shape(System.Random rng){}
    protected override void Site(System.Random rng)
    {
        plate=Plate(transform,Vector3.zero,plateHalf);
        launcher=new GameObject("Launcher").transform;launcher.SetParent(transform,false);
        launcher.localPosition=new Vector3(span-.02f,1.05f,0);launcher.localRotation=Quaternion.Euler(0,-90,0);
        for(int k=0;k<6;k++)
            Part(launcher,PrimitiveType.Cylinder,new Vector3((k%3-1)*.16f,(k/3)*.2f-.1f,0),new Vector3(.05f,.012f,.05f),"Night",false,new Vector3(90,0,0)).name="Clue hole";
        Part(launcher,PrimitiveType.Cube,new Vector3(0,0,-.01f),new Vector3(.6f,.45f,.02f),"Masonry").name="Clue odd stone";
        pack=Handle(launcher,new Vector3(0,-.3f,-.4f),"pack","Pack the holes",2);
    }
    protected override void Update()
    {
        base.Update();
        if(!Host || !plate)return;
        bool now=Load(plate,plateHalf,out var who)>=data.threshold;
        Sink(plate,now);
        if(now && !pressed && Live){pressed=true;Fire(who==""?"weight":who);}
        else if(!now)pressed=false;
    }
    protected override void Payload(string by)
    {
        Volleys++;
        AudioCuePlayer.Play("Latch",plate.position,Bus.Environment,.5f);
        AudioCuePlayer.Play("Release",launcher.position,Bus.Environment,.55f);
        Stimulus.Emit(launcher.position,transform,NoiseKind.Mechanism,50);
        foreach(Transform hole in launcher)
        {
            if(!hole.name.StartsWith("Clue hole"))continue;
            var from=hole.position+launcher.forward*.05f;var dir=launcher.forward;
            float reach=span*2+1;
            var hits=Physics.RaycastAll(from,dir,reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            float end=reach;
            foreach(var h in hits)
            {
                if(h.collider.transform.IsChildOf(transform))continue;
                var life=h.collider.GetComponentInParent<Health>();
                if(life){Hit(life,h.point);end=h.distance;break;}
                // Anything else in the way (a pack, a shield, a crate set before the holes) takes the dart.
                end=h.distance;break;
            }
            Dart(from,from+dir*end);
        }
    }
    void Dart(Vector3 a,Vector3 b)
    {
        var d=Part(transform,PrimitiveType.Cylinder,Vector3.zero,new Vector3(.015f,.09f,.015f),"Graphite");
        d.transform.SetPositionAndRotation(b,Quaternion.FromToRotation(Vector3.up,b-a));d.transform.SetParent(transform,true);d.name="Dart";
        Destroy(d,6);
        AudioCuePlayer.Play("Pierce",b,Bus.Combat,.3f);
    }
    public override string Verb(TrapHandle h,PlayerAttack who)=>State==TrapState.Disabled?"Clear the holes":"Pack the holes";
    public override bool Workable(TrapHandle h,PlayerAttack who,out string why){why="";return State!=TrapState.Destroyed;}
    public override void Work(TrapHandle h,PlayerAttack who)
    {
        AudioCuePlayer.Play("Stone",launcher.position,Bus.Environment,.4f);
        if(State==TrapState.Disabled){Repair("player",out _);return;}
        Disable("player");
    }
    protected override void Rearmed(){}
    protected override void Pose(TrapState s){}
}
