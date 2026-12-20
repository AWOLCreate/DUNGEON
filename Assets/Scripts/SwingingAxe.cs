using UnityEngine;

// Section 41: a swinging axe across a passage. Clue: curved scrapes worn into both walls and a groove across the floor
// where the blade has passed, the pivot block in the roof, the swish of each pass. Counters: time the crossing (it
// swings on a fixed cycle; the lane is clear near either end of the swing), retreat, or jam the ratchet in the wall
// (Strength assists): the blade stops high at one side (Disabled) until the wedge is knocked out again.
// Root: on the floor at the middle of the passage; local x runs across the passage (the plane of the swing).
public sealed class SwingingAxe : TrapVariant
{
    public override string Kind=>"axe";
    public float height=5.2f,halfSpan=2.6f;
    [Range(10,80)] public float amplitude=62;
    public Transform pivot,arm,blade;
    public TrapHandle ratchet;
    public float Angle {get;private set;}
    float phase;
    readonly System.Collections.Generic.Dictionary<Health,float> lastHit=new();
    float length=>height-1.05f;
    public override void Shape(System.Random rng){}
    protected override void Site(System.Random rng)
    {
        phase=(float)rng.NextDouble()*data.cycle;
        // The blade sweeps the walkway and no further: at either end of its swing it is high and clear of the wall.
        amplitude=Mathf.Asin(Mathf.Clamp01((halfSpan-.75f)/length))*Mathf.Rad2Deg;
        pivot=new GameObject("Pivot").transform;pivot.SetParent(transform,false);pivot.localPosition=new Vector3(0,height,0);
        Part(pivot,PrimitiveType.Cube,Vector3.zero,new Vector3(.5f,.35f,.6f),"Graphite").name="Clue pivot";
        arm=new GameObject("Arm").transform;arm.SetParent(pivot,false);
        Part(arm,PrimitiveType.Cylinder,new Vector3(0,-length*.5f,0),new Vector3(.08f,length*.5f,.08f),"Graphite");
        blade=Part(arm,PrimitiveType.Cube,new Vector3(0,-length,0),new Vector3(1.2f,.75f,.06f),"Tin").transform;blade.name="Blade";
        // Scrapes: an arc of dark marks on the floor across the lane and short curved scratches on both walls.
        for(int k=-6;k<=6;k++)
        {
            float a=k/6f*amplitude*Mathf.Deg2Rad;
            var p=new Vector3(Mathf.Sin(a)*length,height-Mathf.Cos(a)*length-.37f,0);
            Part(transform,PrimitiveType.Cube,new Vector3(p.x,.003f,0),new Vector3(.32f,.004f,.05f),"Night").name="Clue groove";
        }
        foreach(int s in new[]{-1,1})
            for(int k=0;k<3;k++)
                Part(transform,PrimitiveType.Cube,new Vector3(s*(halfSpan-.01f),1.1f+k*.25f,(k-1)*.12f),new Vector3(.01f,.03f,.5f),"Night",false,new Vector3(0,0,s*20)).name="Clue scrape";
        ratchet=Handle(transform,new Vector3(-halfSpan+.4f,1,1.3f),"ratchet","Jam the ratchet",2.2f);
        Part(transform,PrimitiveType.Cylinder,new Vector3(-halfSpan+.02f,1.1f,1.3f),new Vector3(.3f,.03f,.3f),"Tin",false,new Vector3(0,0,90)).name="Clue ratchet";
        Pose(State);
    }
    // Swinging is its armed state: continuous (charges 0), on a fixed cycle (data.cycle seconds a full swing).
    protected override void Update()
    {
        base.Update();
        if(!arm)return;
        if(!Live){Angle=Mathf.MoveTowards(Angle,-amplitude,120*Time.deltaTime);arm.localRotation=Quaternion.Euler(0,0,Angle);return;}
        float t=(Time.time+phase)/Mathf.Max(.5f,data.cycle);
        float was=Angle;
        Angle=amplitude*Mathf.Sin(t*Mathf.PI*2);
        arm.localRotation=Quaternion.Euler(0,0,Angle);
        if(Mathf.Abs(Angle)<8 && Mathf.Abs(was)>=8)AudioCuePlayer.Play("AxeSwing",blade.position,Bus.Environment,.35f);
        if(!Host)return;
        foreach(var h in Bodies(blade.position,new Vector3(.62f,.45f,.3f),blade.rotation))
        {
            if(lastHit.TryGetValue(h,out float at) && Time.time-at<data.cycle*.45f)continue;
            if(h.TryGetComponent<MonsterBrain>(out var m) && Knows(m))continue;
            lastHit[h]=Time.time;struck.Clear();Events++;Fired++;
            Hit(h,blade.position);
            AudioCuePlayer.Play("Heavy",blade.position,Bus.Combat,.5f);
        }
    }
    // Whether the blade is in the lane at the moment (|x| of the blade inside the walkway).
    public bool InLane=>blade && Mathf.Abs(transform.InverseTransformPoint(blade.position).x)<halfSpan-.6f;
    protected override void Payload(string by){}
    public override string Verb(TrapHandle h,PlayerAttack who)=>State==TrapState.Disabled?"Knock the wedge out":"Jam the ratchet";
    public override void Work(TrapHandle h,PlayerAttack who)
    {
        AudioCuePlayer.Play("Metal",h.transform.position,Bus.Environment,.5f);
        if(State==TrapState.Disabled)Repair("player",out _);else Disable("player");
    }
    protected override void Pose(TrapState s){if(arm && !Live){Angle=-amplitude;arm.localRotation=Quaternion.Euler(0,0,Angle);}}
}
