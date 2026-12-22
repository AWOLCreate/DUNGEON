using UnityEngine;

// Section 41: a gas vent. Slots low in the wall breathe out a choking cloud when a proud flagstone is stepped on.
// Clue: the slots themselves, a crust of yellow-green residue round them, small dead things on the floor nearby.
// Counters: step round the flagstone, set it off from safety and wait for the cloud to thin (data.delay... 6 s),
// or plug the vent (Dexterity assists; Disabled). Anyone in the cloud is poisoned once per release. Re-arms
// data.rearm seconds after it vents, data.charges times. Root: floor at the flagstone; x towards the vent wall.
public sealed class GasVent : TrapVariant
{
    public override string Kind=>"gas";
    public float wall=2.6f;
    public Transform plate,vent;
    public TrapHandle plug;
    public bool Venting {get;private set;}
    const float lasts=6;
    float until=-1;
    ParticleSystem cloud;
    readonly Vector2 plateHalf=new(.55f,.55f);
    public override void Shape(System.Random rng){}
    protected override void Site(System.Random rng)
    {
        vent=new GameObject("Vent").transform;vent.SetParent(transform,false);vent.localPosition=new Vector3(wall-.02f,.35f,0);vent.localRotation=Quaternion.Euler(0,-90,0);
        for(int k=-2;k<=2;k++)Part(vent,PrimitiveType.Cube,new Vector3(k*.16f,0,0),new Vector3(.06f,.22f,.03f),"Night").name="Clue slot";
        Part(vent,PrimitiveType.Cube,new Vector3(0,0,-.012f),new Vector3(1.1f,.5f,.01f),"Jade").name="Clue residue";
        Part(transform,PrimitiveType.Cube,new Vector3(wall-.45f,.006f,0),new Vector3(.8f,.01f,1.2f),"Jade").name="Clue residue floor";
        for(int k=0;k<3;k++)Part(transform,PrimitiveType.Capsule,new Vector3(wall-.6f-(float)rng.NextDouble()*.8f,.03f,((float)rng.NextDouble()-.5f)*1.4f),new Vector3(.04f,.08f,.04f),"Chalk",false,new Vector3(90,(float)rng.NextDouble()*180,0)).name="Clue remains";
        plate=Plate(transform,Vector3.zero,plateHalf);
        var o=new GameObject("Cloud");o.transform.SetParent(transform,false);o.transform.localPosition=new Vector3(wall*.5f,.8f,0);
        cloud=o.AddComponent<ParticleSystem>();cloud.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=cloud.main;main.startLifetime=4;main.startSpeed=.4f;main.startSize=1.4f;main.maxParticles=200;main.playOnAwake=false;main.startColor=new Color(.62f,.7f,.3f,.35f);
        var em=cloud.emission;em.rateOverTime=40;var sh=cloud.shape;sh.shapeType=ParticleSystemShapeType.Sphere;sh.radius=data.radius*.6f;
        if(!FxFire.Cloud(cloud,.7f)){var m=Resources.Load<Material>("ExpeditionUnlit");if(m)o.GetComponent<ParticleSystemRenderer>().sharedMaterial=m;}
        plug=Handle(vent,new Vector3(0,.2f,.5f),"plug","Plug the vent",2);
    }
    protected override void Update()
    {
        base.Update();
        if(!Host || !plate)return;
        if(Live && Load(plate,plateHalf,out var who)>=data.threshold)Fire(who==""?"weight":who);
        if(!Venting)return;
        foreach(var h in Bodies(transform.TransformPoint(wall*.5f,1,0),new Vector3(data.radius,1.2f,data.radius),transform.rotation))
        {
            if(h.TryGetComponent<MonsterBrain>(out var mb) && Knows(mb))continue;
            if((h.transform.position-transform.TransformPoint(wall*.5f,0,0)).magnitude<=data.radius)Hit(h,h.transform.position+Vector3.up*1.4f);
        }
        if(Time.time>=until || State==TrapState.Disabled){Venting=false;cloud.Stop(true,ParticleSystemStopBehavior.StopEmitting);}
    }
    protected override void Payload(string by)
    {
        Venting=true;until=Time.time+lasts;cloud.Play();
        AudioCuePlayer.Play("Draft",vent.position,Bus.Environment,.55f);
        Stimulus.Emit(vent.position,transform,NoiseKind.Mechanism,45);
    }
    public override string Verb(TrapHandle h,PlayerAttack who)=>State==TrapState.Disabled?"Unplug the vent":"Plug the vent";
    public override void Work(TrapHandle h,PlayerAttack who)
    {
        AudioCuePlayer.Play("Cloth",h.transform.position,Bus.Environment,.45f);
        if(State==TrapState.Disabled)Repair("player",out _);else Disable("player");
    }
}
