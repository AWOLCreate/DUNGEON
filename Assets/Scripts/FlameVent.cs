using UnityEngine;

// Section 41: a flame vent. An iron grate in the floor that breathes fire on a fixed cycle. Clue: the floor scorched
// black round it, soot on the roof above, the pipe and valve where it is fed, and a hiss before each burst.
// Counters: time the crossing (data.cycle seconds between bursts, a warning of data.delay), go round, or disable the
// source: close the valve on the wall (Strength assists; Disabled) and open it again to use it on what follows.
// Each burst burns a body once. Root: floor at the grate; x towards the wall with the valve.
public sealed class FlameVent : TrapVariant
{
    public override string Kind=>"flame";
    public float wall=2.6f,ceiling=5.6f;
    public Transform grate;
    public TrapHandle valve;
    public bool Burning {get;private set;}
    const float burst=1.4f;
    float phase,lastT;
    ParticleSystem flame;Light glow;
    public override void Shape(System.Random rng){}
    protected override void Site(System.Random rng)
    {
        phase=(float)rng.NextDouble()*data.cycle;
        float r=data.radius;
        Part(transform,PrimitiveType.Cylinder,new Vector3(0,.003f,0),new Vector3(r*2.4f,.002f,r*2.4f),"Night").name="Clue scorch";
        Part(transform,PrimitiveType.Cylinder,new Vector3(0,ceiling-.01f,0),new Vector3(r*1.6f,.002f,r*1.6f),"Night").name="Clue soot";
        grate=new GameObject("Grate").transform;grate.SetParent(transform,false);
        for(int k=-2;k<=2;k++)Part(grate,PrimitiveType.Cube,new Vector3(k*.14f,.012f,0),new Vector3(.04f,.025f,.7f),"Tin").name="Clue grate";
        Part(transform,PrimitiveType.Cylinder,new Vector3(wall*.5f,.03f,0),new Vector3(.08f,wall*.5f,.08f),"Tin",false,new Vector3(0,0,90)).name="Clue pipe";
        Part(transform,PrimitiveType.Cylinder,new Vector3(wall-.12f,1.1f,0),new Vector3(.3f,.03f,.3f),"Brass",false,new Vector3(0,0,90)).name="Clue valve";
        var o=new GameObject("Flame");o.transform.SetParent(transform,false);o.transform.localPosition=Vector3.up*.05f;
        flame=o.AddComponent<ParticleSystem>();flame.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=flame.main;main.startLifetime=.7f;main.startSpeed=5;main.startSize=.5f;main.maxParticles=300;main.playOnAwake=false;main.startColor=new Color(1,.55f,.15f,.9f);
        var em=flame.emission;em.rateOverTime=160;var sh=flame.shape;sh.shapeType=ParticleSystemShapeType.Cone;sh.angle=8;sh.radius=.25f;
        o.transform.localRotation=Quaternion.Euler(-90,0,0);
        if(!FxFire.Jet(flame)){var m=Resources.Load<Material>("ExpeditionUnlit");if(m)o.GetComponent<ParticleSystemRenderer>().sharedMaterial=m;}
        glow=new GameObject("Glow").AddComponent<Light>();glow.transform.SetParent(transform,false);glow.transform.localPosition=Vector3.up*1.2f;
        glow.type=LightType.Point;glow.color=StatusZone.Flame;glow.range=6;glow.intensity=3;glow.shadows=LightShadows.None;glow.enabled=false;
        valve=Handle(transform,new Vector3(wall-.6f,1,0),"valve","Close the valve",2);
    }
    // Where in its cycle it is: bursts for 1.4 s at the start of each cycle, hisses data.delay before.
    public float Clock=>Mathf.Repeat(Time.time+phase,Mathf.Max(burst+.5f,data.cycle));
    protected override void Update()
    {
        base.Update();
        if(!grate)return;
        float t=Clock,c=Mathf.Max(burst+.5f,data.cycle);
        bool live=Live || Burning;
        if(live && !Burning && Live && t<burst && (lastT>t || lastT>=burst))Fire("cycle");
        if(Live && lastT<c-data.delay && t>=c-data.delay)AudioCuePlayer.Play("Draft",transform.position,Bus.Environment,.45f);
        lastT=t;
        if(Burning)
        {
            if(Host)foreach(var h in Bodies(transform.position+Vector3.up*1.2f,new Vector3(data.radius,1.2f,data.radius),transform.rotation))
            {
                if(h.TryGetComponent<MonsterBrain>(out var m) && Knows(m))continue;
                Hit(h,h.transform.position+Vector3.up);
            }
            if(t>=burst || State==TrapState.Disabled){Burning=false;flame.Stop(true,ParticleSystemStopBehavior.StopEmitting);glow.enabled=false;if(State==TrapState.Triggered)Set(TrapState.Reset,"cycle");}
        }
    }
    protected override void Payload(string by)
    {
        Burning=true;flame.Play();glow.enabled=true;
        AudioCuePlayer.Play("Erupt",transform.position,Bus.Environment,.55f);
        Stimulus.Emit(transform.position,transform,NoiseKind.Mechanism,55);
    }
    public override string Verb(TrapHandle h,PlayerAttack who)=>State==TrapState.Disabled?"Open the valve":"Close the valve";
    public override void Work(TrapHandle h,PlayerAttack who)
    {
        AudioCuePlayer.Play("Metal",h.transform.position,Bus.Environment,.45f);
        if(State==TrapState.Disabled)Repair("player",out _);else Disable("player");
    }
}
