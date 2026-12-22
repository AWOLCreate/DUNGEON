using UnityEngine;

// Section 51D.4: an exotic hazard, the hushcap. A cluster of pale fungus caps grows at the foot of a wall in the deep,
// damp ruins. Shaken (a body treading close, a blow, a weighted thing landing on it) the caps burst after a shiver and
// breathe out a cloud of grey spores: everyone in it coughs (a little harm), is hushed (Silenced: no spell can be shaped
// through the cough) and weakened, and whoever is hauling a load doubles over and sets it down (Hauling.SetDown).
// Clues, no text: the caps swell and sag as if breathing, a fan of grey spore dust on the floor before them, and the
// husks of small dead things in the dust. Counters: keep a wall's width away from it; burst it from safety (something
// thrown or dropped on it, a spell, an arrow) and wait for the cloud to settle; burn it (any fiery spell close by: the
// caps char and never burst, Destroyed); purifying light withers them (Disabled); or pinch the caps off by hand, slowly
// (held E, Dexterity assists: Disabled). The caps grow back data.rearm seconds after they burst, data.charges times.
// Creatures that do not know of it burst it like anyone (their harm is the trap's, never a player's: TrapDamage);
// residents walking their own ground step round it (TrapMechanism.Knows).
// Root: floor before the cluster; local +x towards the wall, which stands `wall` metres away.
public sealed class Hushcap : TrapVariant
{
    public override string Kind=>"hushcap";
    public float wall=1.1f;
    public Transform cluster;
    public TrapHandle hands;
    public bool Puffing {get;private set;}
    public const float CloudRadius=2.4f,Lasts=5;
    float puffAt=-1,until=-1;
    ParticleSystem cloud;
    readonly System.Collections.Generic.List<(Transform cap,Vector3 size,float phase)> caps=new();
    Vector3 Centre=>transform.TransformPoint(wall-.35f,0,0);
    public override void Shape(System.Random rng){}
    protected override void Site(System.Random rng)
    {
        cluster=new GameObject("Cluster").transform;cluster.SetParent(transform,false);cluster.localPosition=new Vector3(wall-.35f,0,0);
        caps.Clear();
        int n=5+rng.Next(3);
        for(int k=0;k<n;k++)
        {
            var at=new Vector3(((float)rng.NextDouble()-.3f)*.5f,0,((float)rng.NextDouble()-.5f)*.9f);
            float tall=.08f+(float)rng.NextDouble()*.14f,wide=.1f+(float)rng.NextDouble()*.12f;
            var stalk=new GameObject("Cap").transform;stalk.SetParent(cluster,false);stalk.localPosition=at;
            Part(stalk,PrimitiveType.Cylinder,new Vector3(0,tall*.5f,0),new Vector3(.035f,tall*.5f,.035f),"Chalk").name="Stalk";
            var cap=Part(stalk,PrimitiveType.Sphere,new Vector3(0,tall,0),new Vector3(wide*2,wide*.9f,wide*2),"Chalk").transform;cap.name="Clue cap";
            caps.Add((cap,cap.localScale,(float)rng.NextDouble()*6.28f));
        }
        // The fan of spore dust before it, and husks in the dust.
        Part(transform,PrimitiveType.Cylinder,new Vector3(wall-.75f,.004f,0),new Vector3(1.5f,.004f,1.6f),"Ash").name="Clue dust";
        for(int k=0;k<4;k++)Part(transform,PrimitiveType.Capsule,new Vector3(wall-.4f-(float)rng.NextDouble()*.9f,.02f,((float)rng.NextDouble()-.5f)*1.2f),new Vector3(.03f,.05f,.03f),"Graphite",false,new Vector3(90,(float)rng.NextDouble()*180,0)).name="Clue husk";
        var o=new GameObject("Spores");o.transform.SetParent(transform,false);o.transform.localPosition=new Vector3(wall-.6f,.9f,0);
        cloud=o.AddComponent<ParticleSystem>();cloud.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=cloud.main;main.startLifetime=3.5f;main.startSpeed=.6f;main.startSize=1.3f;main.maxParticles=220;main.playOnAwake=false;main.startColor=new Color(.72f,.72f,.68f,.35f);
        var em=cloud.emission;em.rateOverTime=55;var sh=cloud.shape;sh.shapeType=ParticleSystemShapeType.Sphere;sh.radius=CloudRadius*.55f;
        if(!FxFire.Cloud(cloud,.7f)){var m=Resources.Load<Material>("ExpeditionUnlit");if(m)o.GetComponent<ParticleSystemRenderer>().sharedMaterial=m;}
        hands=Handle(cluster,new Vector3(0,.25f,0),"hands","Pinch off the caps",1.9f);
        Pose(State);
    }
    protected override void Update()
    {
        base.Update();
        if(!Host || !cluster)return;
        if(Live)
        {
            // The caps breathe: a slow swell and sag that shows they are full.
            float t=Time.time;
            foreach(var (cap,size,phase) in caps)if(cap)cap.localScale=new Vector3(size.x*(1+.08f*Mathf.Sin(t*1.3f+phase)),size.y*(1+.14f*Mathf.Sin(t*1.3f+phase)),size.z*(1+.08f*Mathf.Sin(t*1.3f+phase)));
            int n=Physics.OverlapSphereNonAlloc(Centre+Vector3.up*.4f,data.radius+.6f,near,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n && Live;i++)
            {
                if(near[i].transform.IsChildOf(transform))continue;
                var h=near[i].GetComponentInParent<Health>();
                if(h)
                {
                    if(h.IsDead || Boss(h) || TrapWeight.Feet(h)-transform.position.y>.4f)continue;
                    if(Vector3.ProjectOnPlane(h.transform.position-Centre,Vector3.up).magnitude>data.radius)continue;
                    if(h.TryGetComponent<MonsterBrain>(out var mb) && Knows(mb))continue;
                    Fire(TrapWeight.Name(h));break;
                }
                var item=near[i].GetComponentInParent<LootItem>();
                if(item && !item.Claimed && TrapWeight.Of(item)>=data.threshold && Vector3.ProjectOnPlane(item.transform.position-Centre,Vector3.up).magnitude<=data.radius){Fire("item");break;}
            }
            if(Live && Struck(Centre+Vector3.up*.15f,out _,out _))Fire("strike");
        }
        if(puffAt>=0 && Time.time>=puffAt){puffAt=-1;Puff();}
        if(!Puffing)return;
        foreach(var h in Bodies(Centre+Vector3.up*1.1f,new Vector3(CloudRadius,1.3f,CloudRadius),transform.rotation))
        {
            if(h.TryGetComponent<MonsterBrain>(out var mb) && Knows(mb))continue;
            if(Vector3.ProjectOnPlane(h.transform.position-Centre,Vector3.up).magnitude>CloudRadius)continue;
            if(!Hit(h,h.transform.position+Vector3.up*1.4f))continue;
            if(!h.IsDead)StatusBearer.Apply(h,StatusKind.Weakened,.6f);
            var load=h.GetComponent<Hauling>();
            if(load && load.Active){load.SetDown();Dropped++;}
        }
        if(Time.time>=until){Puffing=false;cloud.Stop(true,ParticleSystemStopBehavior.StopEmitting);}
    }
    public int Dropped {get;private set;}
    // Shaken: the caps shiver (the warning), then burst.
    protected override void Payload(string by)
    {
        puffAt=Time.time+data.delay;
        foreach(var (cap,size,_) in caps)if(cap)cap.localScale=new Vector3(size.x*1.2f,size.y*.7f,size.z*1.2f);
        AudioCuePlayer.Play("Cloth",Centre,Bus.Environment,.35f);
    }
    void Puff()
    {
        Puffing=true;until=Time.time+Lasts;struck.Clear();cloud.Play();
        Caps(false);
        AudioCuePlayer.Play("Draft",Centre,Bus.Environment,.5f);
        Stimulus.Emit(Centre,transform,NoiseKind.Mechanism,25);
    }
    void Caps(bool on){if(cluster)foreach(Transform c in cluster)if(c.name=="Cap")c.gameObject.SetActive(on);}
    void Char(){foreach(var (cap,_,_) in caps)if(cap && cap.TryGetComponent<Renderer>(out var r)){var ash=Hunt("Night");if(ash)r.sharedMaterial=ash;}}
    protected override void Spell(AbilityDefinition a,Vector3 at)
    {
        if(!Live || (at-Centre).magnitude>3.5f)return;
        if(Fiery(a)){Char();Break("fire");return;}
        if(Purifying(a)){Caps(false);Disable("light");return;}
        // Any other spell's force bursts it where it is.
        Fire("spell");
    }
    public override string Verb(TrapHandle h,PlayerAttack who)=>"Pinch off the caps";
    public override bool Workable(TrapHandle h,PlayerAttack who,out string why){why=Live?"":"nothing left to pinch";return Live;}
    public override void Work(TrapHandle h,PlayerAttack who)
    {
        if(!Live)return;
        Caps(false);Disable("player");
        AudioCuePlayer.Play("Cloth",Centre,Bus.Environment,.35f);
    }
    protected override void Rearmed(){Caps(true);}
    protected override void Pose(TrapState s){Caps(s==TrapState.Armed || s==TrapState.Reset || s==TrapState.Destroyed);if(s==TrapState.Destroyed)Char();}
}
