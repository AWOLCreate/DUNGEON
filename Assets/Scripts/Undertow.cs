using System.Collections.Generic;
using UnityEngine;

// The Drowned Cathedral: an undertow. A drain at the bottom of a basin, shut until something wades over it: then it opens, and
// everything in the water near it is drawn down onto the grating and held under while it runs.
// Clues: under water, a slow whirl on the surface; dry, the grating itself, bones in it, and weed all combed one way.
// Counters: keep to the edge, or be gone before it takes hold (its pull is weak at the rim); a dodge out of it; let the basin
// down at the sluice: with no water over it it is only a hole. Dry, it can be wedged shut (held E, Strength); anything heavy
// enough set down on it stops it for good. Eels and hermit crabs know their own water.
// Root: the basin's floor, at the middle of the grating.
public sealed class Undertow : TrapVariant
{
    public override string Kind=>"undertow";
    public TrapHandle wedge;
    public bool Pulling {get;private set;}
    public int Bites {get;private set;}
    // Metres of water over the grating.
    public float Depth=>CathedralEcology.Depth(transform.position+Vector3.up*.04f);
    public const float Wakes=.42f,Rim=1.55f;
    float felt,until=-1,spin;Transform whirl;Renderer foam;readonly Dictionary<Health,float> bite=new();
    public override void Shape(System.Random rng){}
    protected override void Site(System.Random rng)
    {
        var w=KistaWorld.Live;var o=w?w.Part("Undertow",transform):null;
        if(o){o.transform.localRotation=Quaternion.Euler(0,rng.Next(360),0);foreach(var r in o.GetComponentsInChildren<Renderer>(true))r.name="Clue grating";}
        else for(int k=-3;k<=3;k++)Part(transform,PrimitiveType.Cube,new Vector3(k*.2f,.02f,0),new Vector3(.06f,.05f,1.4f),"Graphite").name="Clue grating";
        for(int k=0;k<5;k++){float a=(float)rng.NextDouble()*6.28f,d=.3f+(float)rng.NextDouble()*.8f;Part(transform,PrimitiveType.Capsule,new Vector3(Mathf.Cos(a)*d,.05f,Mathf.Sin(a)*d),new Vector3(.05f,.12f,.05f),"Chalk",false,new Vector3(90,rng.Next(360),0)).name="Clue bone";}
        var m=new GameObject("Clue whirl");m.transform.SetParent(transform,false);m.AddComponent<MeshFilter>().sharedMesh=SeaFoam.Spiral();
        foam=m.AddComponent<MeshRenderer>();foam.sharedMaterial=SeaFoam.Water();foam.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;whirl=m.transform;
        wedge=Handle(transform,new Vector3(0,.35f,0),"wedge","Wedge the drain shut",2.2f);
        Pose(State);
    }
    protected override void Update()
    {
        base.Update();
        if(!whirl)return;
        float depth=Depth;bool shut=State is TrapState.Disabled or TrapState.Destroyed,shown=depth>.3f && !shut;
        foam.enabled=shown;
        if(shown)
        {
            spin+=Time.deltaTime*(Pulling?430:46);float size=data.radius*(Pulling?1.15f:.62f);
            whirl.position=transform.position+Vector3.up*(depth+.075f);whirl.rotation=Quaternion.Euler(0,spin,0);
            whirl.localScale=Vector3.MoveTowards(whirl.localScale,new Vector3(size,1,size),Time.deltaTime*4);SeaFoam.Tint(foam,new Color(.82f,.93f,.9f,Pulling?.75f:.24f));
        }
        if(!Host)return;
        if(Live)
        {
            if(Weighted()){Disable("weight");return;}
            bool near=false;
            if(depth>Wakes)foreach(var h in Bodies(transform.position+Vector3.up*.9f,new Vector3(data.radius,1.1f,data.radius),Quaternion.identity))if(Takes(h) && Flat(h).magnitude<data.radius){near=true;if((felt+=Time.deltaTime)>=data.delay)Fire(TrapWeight.Name(h));break;}
            if(!near)felt=Mathf.Max(0,felt-Time.deltaTime*2);
        }
        if(Pulling){Pull();if(Time.time>=until || Depth<.15f || shut)Close();}
    }
    Vector3 Flat(Health h)=>Vector3.ProjectOnPlane(transform.position-h.transform.position,Vector3.up);
    bool Takes(Health h)=>!Boss(h) && CathedralEcology.Depth(h.transform.position)>.12f && !(h.TryGetComponent<MonsterBrain>(out var b) && (Knows(b) || CathedralEcology.AtHome(b) || b.data.aloft>.5f));
    bool Weighted()
    {
        int n=Physics.OverlapSphereNonAlloc(transform.position+Vector3.up*.2f,.75f,near,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++){var item=near[i].GetComponentInParent<LootItem>();if(item && !item.Claimed && TrapWeight.Of(item)>=data.threshold)return true;}
        return false;
    }
    protected override void Payload(string by)
    {
        Pulling=true;until=Time.time+data.holdSeconds;felt=0;bite.Clear();
        AudioCuePlayer.Play("HallDrain",transform.position+Vector3.up*.5f,Bus.Environment,.8f,false,20);
        Stimulus.Emit(transform.position+Vector3.up*.5f,transform,NoiseKind.Mechanism,40);
    }
    void Pull()
    {
        float rim=data.radius*Rim;
        foreach(var h in Bodies(transform.position+Vector3.up*.9f,new Vector3(rim,1.2f,rim),Quaternion.identity).ToArray())
        {
            if(!Takes(h))continue;
            var to=Flat(h);float d=to.magnitude;if(d>rim)continue;
            // Over the grating it holds them and goes on taking; a dodge gets out of its reach.
            if(d>.5f){SeaPush.Move(h,to/d*Mathf.Lerp(4.3f,1.3f,d/rim)*Time.deltaTime);if(d>.95f)continue;}
            if(bite.TryGetValue(h,out float at) && Time.time<at)continue;
            bite[h]=Time.time+.6f;Bites++;TrapDamage.Deal(h,data.damage,this,transform.position,.15f);StatusBearer.Apply(h,StatusKind.Wet);
            AudioCuePlayer.Play("Bubble",h.transform.position,Bus.Environment,.5f);
        }
    }
    void Close(){Pulling=false;SeaFoam.Splash(transform.position+Vector3.up*(Depth+.05f),.8f,1.3f,22);AudioCuePlayer.Play("BubblePop",transform.position+Vector3.up,Bus.Environment,.6f);}
    protected override void Spell(AbilityDefinition a,Vector3 at){}
    public override string Verb(TrapHandle h,PlayerAttack who)=>State==TrapState.Disabled?"Clear the drain":"Wedge the drain shut";
    public override bool Workable(TrapHandle h,PlayerAttack who,out string why)
    {
        why="";if(State==TrapState.Destroyed)return false;
        if(Depth>.3f){why="Not under this much water";return false;}
        return true;
    }
    public override void Work(TrapHandle h,PlayerAttack who)
    {
        AudioCuePlayer.Play("Metal",h.transform.position,Bus.Environment,.5f);
        if(State==TrapState.Disabled)Repair("player",out _);else Disable("player");
    }
    protected override void OnDisable(){base.OnDisable();Pulling=false;}
}
