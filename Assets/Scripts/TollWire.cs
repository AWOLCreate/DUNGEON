using UnityEngine;

// The Drowned Cathedral: a toll wire. A wire at the shin across a narrow walk, made fast to a small bell. It hurts nobody. The bell
// is heard through every wall near it, and the sea answers: whatever the hour, this room's basin fills, and stays full for
// data.holdSeconds.
// Clues: the wire and the weed caught on it, the bell on its post.
// Counters: step over it or jump it; still the bell and cut the wire (held E, Dexterity). A blade through the wire drops the
// bell, which is as loud. What is baited over it brings the water on its own head: eels come with it.
// Root: floor under the middle of the wire, which runs along x.
public sealed class TollWire : TrapVariant
{
    public override string Kind=>"tollwire";
    public float half=1.5f;
    public Transform wire,bell;
    public TrapHandle clapper;
    public bool Flooding {get;private set;}
    public int Tolls {get;private set;}
    public const float Height=.36f;
    float until=-1,nextToll=-1,swing;int left;CathedralTide.Pool pool;
    public override void Shape(System.Random rng){}
    protected override void Site(System.Random rng)
    {
        var w=KistaWorld.Live;
        foreach(int s in new[]{-1,1})
        {
            var post=w?w.Part("TollPost",transform):null;
            if(post){post.transform.localPosition=new Vector3(s*half,0,0);post.transform.localRotation=Quaternion.Euler(0,s>0?180:0,0);if(s<0)foreach(var a in post.GetComponentsInChildren<Renderer>(true))a.name="Clue post";}
            else Part(transform,PrimitiveType.Cylinder,new Vector3(s*half,.75f,0),new Vector3(.09f,.75f,.09f),"Graphite").name="Clue post";
        }
        bell=new GameObject("Bell").transform;bell.SetParent(transform,false);bell.localPosition=new Vector3(half-.34f,1.52f,0);
        var cup=w?w.Part("TollBell",bell):null;if(!cup)cup=Part(bell,PrimitiveType.Sphere,new Vector3(0,-.14f,0),new Vector3(.22f,.28f,.22f),"Tin");
        foreach(var a in cup.GetComponentsInChildren<Renderer>(true))a.name="Clue bell";
        wire=new GameObject("Wire").transform;wire.SetParent(transform,false);
        Part(wire,PrimitiveType.Cylinder,new Vector3(0,Height,0),new Vector3(.018f,half-.05f,.018f),"Tin",false,new Vector3(0,0,90)).name="Clue wire";
        Part(wire,PrimitiveType.Cylinder,new Vector3(half-.17f,(Height+1.3f)*.5f,0),new Vector3(.014f,(1.3f-Height)*.5f,.014f),"Tin",false,new Vector3(0,0,20)).name="Clue cord";
        // The last tide hung its weed on it.
        for(int k=0;k<3;k++){float x=((float)rng.NextDouble()-.5f)*half*1.5f,l=.10f+(float)rng.NextDouble()*.12f;Part(wire,PrimitiveType.Cube,new Vector3(x,Height-l*.5f,0),new Vector3(.035f,l,.012f),"Jade",false,new Vector3(0,rng.Next(60)-30,rng.Next(16)-8)).name="Clue weed";}
        clapper=Handle(transform,new Vector3(half-.4f,1.1f,0),"clapper","Still the bell and cut the wire",2.1f);
        Pose(State);
    }
    protected override void Update()
    {
        base.Update();
        if(!bell)return;
        swing=Mathf.MoveTowards(swing,0,Time.deltaTime*.18f);bell.localRotation=Quaternion.Euler(0,0,Mathf.Sin(Time.time*7.5f)*34*swing);
        if(!Host)return;
        if(Live)
        {
            int n=Physics.OverlapBoxNonAlloc(transform.TransformPoint(0,Height,0),new Vector3(half-.12f,.04f,.05f),near,transform.rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n && Live;i++)
            {
                if(near[i].transform.IsChildOf(transform))continue;
                var h=near[i].GetComponentInParent<Health>();
                if(h){if(!h.IsDead && !Boss(h) && !(h.TryGetComponent<MonsterBrain>(out var mb) && (Knows(mb) || mb.data.aloft>.5f)))Fire(TrapWeight.Name(h));continue;}
                var item=near[i].GetComponentInParent<LootItem>();if(item && !item.Claimed)Fire("item");
            }
            if(Live && Struck(transform.TransformPoint(0,Height,0),out _,out _))Fire("strike");
        }
        if(left>0 && Time.time>=nextToll){left--;nextToll=Time.time+1.25f;Toll();}
        if(Flooding && Time.time>=until)Let();
    }
    protected override void Payload(string by)
    {
        wire.gameObject.SetActive(false);left=3;nextToll=Time.time;
        pool??=CathedralEcology.PoolOf(transform.position);
        if(pool!=null){Flooding=true;until=Time.time+data.holdSeconds;pool.hold=-CathedralPlan.Clearance;pool.rate=.17f;}
        DayClock.Warn(pool!=null?"The bell calls the water.":"A drowned bell.");
        AudioCuePlayer.Play("HallFlood",transform.position,Bus.Environment,.75f);
    }
    void Toll()
    {
        Tolls++;swing=1;AudioCuePlayer.Play("Toll",bell.position,Bus.Environment,.7f);
        Stimulus.Emit(bell.position,transform,NoiseKind.Mechanism,95);
        SeaRing.Send(new Vector3(bell.position.x,transform.position.y+.06f,bell.position.z),14,9,.05f,SeaRing.Sound);
    }
    // The sea goes back to its own hours.
    void Let(){Flooding=false;if(pool!=null){pool.hold=null;pool=null;}}
    public override string Verb(TrapHandle h,PlayerAttack who)=>State==TrapState.Disabled?"String the wire again":"Still the bell and cut the wire";
    public override bool Workable(TrapHandle h,PlayerAttack who,out string why){why="";if(State==TrapState.Triggered){why="It has rung";return false;}return State!=TrapState.Destroyed;}
    public override void Work(TrapHandle h,PlayerAttack who)
    {
        AudioCuePlayer.Play("Cloth",h.transform.position,Bus.Environment,.4f);
        if(State==TrapState.Disabled)Repair("player",out _);else{Disable("player");Pose(State);}
    }
    protected override void Rearmed(){if(wire)wire.gameObject.SetActive(true);}
    protected override void Pose(TrapState s){if(wire)wire.gameObject.SetActive(s is TrapState.Armed or TrapState.Reset);}
    protected override void OnDisable(){base.OnDisable();Let();left=0;}
}
