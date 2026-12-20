using UnityEngine;

// Section 41: an explosion. Powder kegs set in a niche of the wall, a fuse run along the floor to a proud flagstone.
// Clue: a trail of black grains along the wall base (the fuse), scorch marks on the niche, the kegs if one looks.
// Stepping on the flagstone, a heavy blow to the kegs, or fire nearby lights the fuse; data.delay seconds later the
// kegs go off (one blow per body, less the further away, and burning). Counters: step round the flagstone, set it off
// from safety and get clear, or cut the fuse (Dexterity assists) — before it is lit (Disabled) or even while the spark
// runs along it, if one is quick. Spent once it has gone off (Destroyed). Root: floor at the flagstone; x to the wall.
public sealed class PowderCharge : TrapVariant
{
    public override string Kind=>"charge";
    public float wall=2.6f,along=2.4f;
    public Transform plate,kegs,spark;
    public TrapHandle fuse;
    public bool Lit {get;private set;}
    float litAt=-1;
    readonly Vector2 plateHalf=new(.55f,.55f);
    Vector3 FuseA=>new(.6f,.02f,0);
    Vector3 FuseB=>new(wall-.3f,.02f,along);
    public override void Shape(System.Random rng){}
    protected override void Site(System.Random rng)
    {
        kegs=new GameObject("Kegs").transform;kegs.SetParent(transform,false);kegs.localPosition=new Vector3(wall-.35f,0,along);
        for(int k=0;k<3;k++)
        {
            var at=new Vector3(0,.3f+(k==2?.55f:0),(k==2?0:(k-.5f)*.5f));
            Part(kegs,PrimitiveType.Cylinder,at,new Vector3(.42f,.28f,.42f),"Bark",true).name="Keg";
            Part(kegs,PrimitiveType.Cylinder,at,new Vector3(.44f,.03f,.44f),"Night").name="Clue band";
        }
        Part(kegs,PrimitiveType.Cube,new Vector3(.3f,.9f,0),new Vector3(.02f,1.4f,1.4f),"Night").name="Clue scorch";
        // The fuse: a trail of black grains from the flagstone along the floor to the kegs.
        var a=FuseA;var b=FuseB;int n=Mathf.CeilToInt((b-a).magnitude/.25f);
        for(int k=0;k<=n;k++)Part(transform,PrimitiveType.Cube,Vector3.Lerp(a,b,(float)k/n)+new Vector3(((float)rng.NextDouble()-.5f)*.03f,0,0),new Vector3(.05f,.01f,.12f),"Night",false,new Vector3(0,Mathf.Atan2(b.x-a.x,b.z-a.z)*Mathf.Rad2Deg,0)).name="Clue powder";
        spark=Part(transform,PrimitiveType.Sphere,a,Vector3.one*.08f,"Ember").transform;spark.name="Spark";spark.gameObject.SetActive(false);
        plate=Plate(transform,Vector3.zero,plateHalf);
        fuse=Handle(transform,(a+b)*.5f+Vector3.up*.3f,"fuse","Cut the fuse",2.2f);
        Pose(State);
    }
    protected override void Update()
    {
        base.Update();
        if(!Host || !plate)return;
        if(Live)
        {
            if(Load(plate,plateHalf,out var who)>=data.threshold)Fire(who==""?"weight":who);
            else if(kegs && Struck(kegs.position+Vector3.up*.5f,out bool heavy,out _) && heavy)Fire("strike");
        }
        if(!Lit)return;
        float u=Mathf.Clamp01((Time.time-litAt)/Mathf.Max(.3f,data.delay));
        spark.localPosition=Vector3.Lerp(FuseA,FuseB,u);
        if(u>=1)Blast();
    }
    protected override void Spell(AbilityDefinition a,Vector3 at)
    {
        if(Live && Fiery(a) && (at-kegs.position).magnitude<6)Fire("fire");
    }
    protected override void Payload(string by)
    {
        Lit=true;litAt=Time.time;spark.gameObject.SetActive(true);
        AudioCuePlayer.Play("Draft",transform.TransformPoint(FuseA),Bus.Environment,.5f);
    }
    void Blast()
    {
        Lit=false;spark.gameObject.SetActive(false);
        var at=kegs.position+Vector3.up*.5f;
        AudioCuePlayer.Play("Crash",at,Bus.Environment,.8f);AudioCuePlayer.Play("Collapse",at,Bus.Environment,.6f);
        HuntCue.Burst(at,new Color(1,.6f,.2f),30,Vector3.up);
        Stimulus.Emit(at,transform,NoiseKind.Landing,100,1.5f);
        foreach(var h in Bodies(at,Vector3.one*data.radius,Quaternion.identity))
        {
            float d=(h.transform.position+Vector3.up-at).magnitude;
            if(d>data.radius)continue;
            if(Physics.Linecast(at,h.transform.position+Vector3.up,out var cover,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && !cover.collider.transform.IsChildOf(h.transform) && !cover.collider.transform.IsChildOf(transform))continue;
            Hit(h,h.transform.position+Vector3.up,Mathf.Lerp(1,.4f,d/data.radius));
        }
        Break("blast");
        Pose(State);
    }
    public override string Verb(TrapHandle h,PlayerAttack who)=>"Cut the fuse";
    public override bool Workable(TrapHandle h,PlayerAttack who,out string why){why="";return Live || Lit;}
    public override void Work(TrapHandle h,PlayerAttack who)
    {
        AudioCuePlayer.Play("Cut",h.transform.position,Bus.Environment,.45f);
        if(Lit){Lit=false;spark.gameObject.SetActive(false);}
        Disable("player");
    }
    protected override void Pose(TrapState s)
    {
        if(kegs)kegs.gameObject.SetActive(s!=TrapState.Destroyed);
        if(s==TrapState.Destroyed)foreach(Transform c in transform)if(c.name=="Clue powder")c.gameObject.SetActive(false);
    }
}
