using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random=UnityEngine.Random;

public sealed partial class SeaBishop
{
    // Where the water stands, measured from the dry aisle: the ebb, its own water while it is a crab, his while he is himself,
    // and the Drowning Hour.
    public const float EbbDepth=-CathedralHall.Deep+CathedralPlan.Clearance,ChapelDepth=-.32f,RiteDepth=-.10f,HourDepth=.38f;
    [Header("The hall")]
    [Tooltip("Seconds the hall stays drained once a wheel is turned, and before the same wheel will turn again.")] public float drainSeconds=24,wheelRest=46;
    public readonly List<Vector3> Piers=new();
    public readonly List<HallSluice> Wheels=new();
    public int Drains {get;private set;}
    public bool Drained=>Time.time<drainedUntil;
    float drainedUntil=-1,surface=EbbDepth,rate=.1f;
    CathedralShape floor;CathedralTide.Pool pool;
    public float Surface=>pool!=null?pool.surface:surface;
    float FloorAt(Vector3 local)=>floor!=null?floor.At(local.x,local.z):0;
    // Metres of water over the floor at a place.
    public float DepthAt(Vector3 at){var l=Hall.InverseTransformPoint(at);return Mathf.Max(0,Surface-FloorAt(l));}
    void RaiseHall()
    {
        floor=CathedralPlan.Shape(World.plan,World.plan.boss);
        foreach(var b in floor.blocks)if(b.key=="Pier")Piers.Add(Hall.TransformPoint(b.at));
        if(DungeonParty.Guest)return;
        foreach(int side in new[]{-1,1})
        {
            var o=new GameObject("High Altar wheel "+(side<0?"west":"east"));o.transform.SetParent(World.transform,true);
            var at=new Vector3(side*(floor.hx-1.15f),0,CathedralHall.WheelZ);o.transform.SetPositionAndRotation(Hall.TransformPoint(at),Hall.rotation*Quaternion.Euler(0,-side*90,0));
            var w=o.AddComponent<HallSluice>();w.Raise(this,World,o.name);Wheels.Add(w);
        }
    }
    // Raises or lets down the water of the whole hall.
    void Fill(float to,float metresPerSecond)
    {
        surface=to;rate=metresPerSecond;Command();
        RoyalHazard.Share("sea","level",Hall.position,to,metresPerSecond);
    }
    void Command()
    {
        pool??=CathedralTide.Live?CathedralTide.Live.Pools.Find(p=>p.room==World.plan.boss):null;
        if(pool==null)return;
        pool.hold=Drained?EbbDepth:surface;pool.rate=Drained?.16f:rate;
    }
    public bool CanDrain=>Now is Phase.Chapel or Phase.Bishop && !Undrained && !HourRunning;
    public void Drain()
    {
        Drains++;drainedUntil=Time.time+drainSeconds;Command();
        AudioCuePlayer.Play("Portcullis",Hall.position+Vector3.up*2,Bus.Environment,.8f);AudioCuePlayer.Play("HallDrain",Hall.position+Vector3.up,Bus.Environment,.8f);
        Notice("The water runs out of the hall");RoyalHazard.Share("sea","level",Hall.position,EbbDepth,.16f);
    }
    bool wasDrained;
    void HallTick()
    {
        Command();
        if(wasDrained && !Drained && InFight){Notice("The water comes back");RoyalHazard.Share("sea","level",Hall.position,surface,rate);}
        wasDrained=Drained;
    }
    void Notice(string line){foreach(var h in Party())if(World.InHall(h.transform.position,0) && h.TryGetComponent<CombatController>(out var c))c.Notice(line);}

    // ---- Shelter: water and sound both stop at a pier (and at what is left of the crab) ----
    public bool Solid(Vector3 at,float slack=0)
    {
        foreach(var p in Piers)if(Flat(p-at).sqrMagnitude<Sq(CathedralHall.PierRadius+slack))return true;
        return husk && husk.Stands && Flat(husk.transform.position-at).sqrMagnitude<Sq(2.1f+slack);
    }
    static float Sq(float v)=>v*v;
    bool Dry(Vector3 at)
    {
        var l=Hall.InverseTransformPoint(at);
        return Mathf.Abs(l.x)<floor.hx-.3f && Mathf.Abs(l.z)<floor.hz-.3f && FloorAt(l)<.9f;
    }
    bool Lets(Vector3 from,Vector3 to)=>!Solid(to) && Dry(to);
    // Whether a pier stands between two places.
    public bool Sheltered(Vector3 from,Vector3 to)
    {
        var a=Flat(from);var b=Flat(to);var d=b-a;float n=Mathf.Max(1e-4f,d.sqrMagnitude);
        foreach(var p in Piers)
        {
            var q=Flat(p);float t=Vector3.Dot(q-a,d)/n;if(t<=0 || t>=1)continue;
            if((a+d*t-q).sqrMagnitude<Sq(CathedralHall.PierRadius+.12f))return true;
        }
        return false;
    }
    public Vector3? NearPier(Vector3 at,float within)
    {
        Vector3? best=null;float near=within*within;
        foreach(var p in Piers){float d=Flat(p-at).sqrMagnitude;if(d<near){near=d;best=p;}}
        return best;
    }
    // It keeps to the open floor: never up the altar steps, never into the walls.
    void Confine()
    {
        if(!Hall || Now is Phase.Dormant or Phase.Molting or Phase.Fallen || under)return;
        var l=Hall.InverseTransformPoint(transform.position);float side=Now==Phase.Chapel?floor.hx-3.6f:floor.hx-1.4f;
        var c=new Vector3(Mathf.Clamp(l.x,-side,side),l.y,Mathf.Clamp(l.z,-floor.hz+3.4f,floor.hz-CathedralHall.Dais-(Now==Phase.Chapel?2.6f:.4f)));
        if((c-l).sqrMagnitude>1e-6f)transform.position=Hall.TransformPoint(c);
    }
    // A place on the floor of the hall, inside its walls and clear of the piers.
    Vector3 Reachable(Vector3 at,float margin=1.2f)
    {
        var l=Hall.InverseTransformPoint(at);l.x=Mathf.Clamp(l.x,-floor.hx+margin,floor.hx-margin);l.z=Mathf.Clamp(l.z,-floor.hz+margin,floor.hz-margin);
        at=Hall.TransformPoint(l);
        foreach(var p in Piers){var d=Flat(at-p);float r=CathedralHall.PierRadius+.5f;if(d.sqrMagnitude<r*r)at=p+(d.sqrMagnitude>.01f?d.normalized:transform.right)*r;}
        return Ground(at);
    }
    // The top of the water, or of the floor where it is dry.
    public Vector3 Skin(Vector3 at){at=Ground(at);at.y+=DepthAt(at)+.035f;return at;}
    void Ripple(Vector3 at,float radius,float seconds)=>SeaRing.Send(Skin(at),radius/Mathf.Max(.1f,seconds),radius,.05f,new Color(.7f,.9f,.88f,.35f));
    SeaWave Wave(MonsterStrike rule,Vector3 from,Vector3 way,float width,float height,float speed,float reach,float bend)
    {
        var w=SeaWave.Send(Skin(from)-Vector3.up*.04f,way,width,height,speed,reach,bend);w.Open=Lets;
        w.Hit=(h,_)=>{if(!DungeonParty.Guest){Deal(h,rule,h.transform.position-way.normalized,h.transform.position+Vector3.up*.6f);StatusBearer.Apply(h,StatusKind.Wet);if(Gilded)StatusBearer.Apply(h,StatusKind.Shocked);}};
        AudioCuePlayer.Play("SeaWave",from+Vector3.up,Bus.Attacks,Mathf.Clamp(width*.05f,.45f,.95f),false,24);
        RoyalHazard.Share("sea","wave",from,way.x,way.z,width,height,speed,reach,bend);return w;
    }
    // Something is about to come up through the floor here.
    SeaMark Mark(Vector3 at,float radius,float delay,MonsterStrike rule,float height=2.6f,Action<Vector3> also=null)
    {
        at=Skin(at);RoyalHazard.Share("sea","mark",at,radius,delay,height);
        return SeaMark.Show(at,radius,delay,height,p=>
        {
            also?.Invoke(p);if(DungeonParty.Guest)return;
            foreach(var h in Players().ToArray())if(Flat(h.transform.position-p).magnitude<radius+.2f && Mathf.Abs(h.transform.position.y-p.y)<1.9f){Deal(h,rule,p,h.transform.position+Vector3.up*.5f);StatusBearer.Apply(h,StatusKind.Wet);}
        });
    }
    // What a guest is told of the fight (RoyalHazard.Replay): seen there, never felt.
    public static void Replay(string kind,Vector3 at,Func<int,float> G)
    {
        switch(kind)
        {
            case "level":{var w=KistaWorld.Live;var p=w && CathedralTide.Live?CathedralTide.Live.Pools.Find(x=>x.room==w.plan.boss):null;if(p!=null){p.hold=G(5);p.rate=G(6);}break;}
            case "wave":SeaWave.Send(at,new Vector3(G(5),0,G(6)),G(7),G(8),G(9),G(10),G(11));break;
            case "mark":SeaMark.Show(at,G(5),G(6),G(7),null);break;
            case "ring":SeaRing.Send(at,G(5),G(6),G(7),G(8)>.5f?SeaRing.Sound:SeaFoam.Spray);break;
        }
    }
}

// One of the two wheels of the High Altar. It lets the hall's water out for a while; then the sea finds its way back.
public sealed class HallSluice : Interactable
{
    SeaBishop boss;Transform wheel;float restUntil=-1,turnTo;
    public override string Verb(PlayerAttack who)=>"Turn the wheel";
    public override string Clue=>!boss?"":boss.Undrained?"Grown shut. This water does not leave":Time.time<restUntil?"The gate below has not settled yet":"It lets the water out of the whole hall for a while";
    public void Raise(SeaBishop of,KistaWorld world,string key)
    {
        boss=of;id=key;title="hall sluice";holdSeconds=1.1f;range=2.8f;
        gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild=true;
        wheel=new GameObject("Wheel").transform;wheel.SetParent(transform,false);wheel.localPosition=new Vector3(0,1.15f,.16f);
        world.Part("SluiceBase",transform);world.Part("SluiceWheel",wheel);
        var box=gameObject.AddComponent<BoxCollider>();box.center=new Vector3(0,.8f,0);box.size=new Vector3(.9f,1.6f,.6f);
    }
    public override bool Usable(PlayerAttack who,out string why)
    {
        if(!base.Usable(who,out why))return false;
        if(!boss || !boss.CanDrain){why=boss && boss.Undrained?"Seized":"It turns on nothing";return false;}
        if(Time.time<restUntil){why=$"Settling, {Mathf.CeilToInt(restUntil-Time.time)} s";return false;}
        return true;
    }
    protected override void Act(PlayerAttack who)
    {
        restUntil=Time.time+boss.wheelRest;turnTo+=200;boss.Drain();
        AudioCuePlayer.Play("Lever",transform.position+Vector3.up,Bus.Environment,.7f);
        Stimulus.Emit(transform.position+Vector3.up,transform,NoiseKind.Mechanism,36);
    }
    void Update(){if(wheel)wheel.localRotation=Quaternion.RotateTowards(wheel.localRotation,Quaternion.Euler(0,0,turnTo%360),Time.deltaTime*150);}
}

// A place that will erupt: a ring at its full size from the start, and a pale disc that fills it as the moment comes.
public sealed class SeaMark : MonoBehaviour
{
    public static readonly List<SeaMark> Live=new();
    public static int Burst {get;private set;}
    float born,delay,radius,height;Action<Vector3> then;Transform fill;Renderer edge,inner;bool gone;
    public static SeaMark Show(Vector3 at,float radius,float delay,float height,Action<Vector3> then)
    {
        var o=new GameObject("Sea mark");o.transform.position=at;var m=o.AddComponent<SeaMark>();
        m.born=Time.time;m.delay=Mathf.Max(.1f,delay);m.radius=radius;m.height=height;m.then=then;
        m.edge=SeaFoam.Mark("Edge",at,radius,.90f,new Color(.55f,1,.92f,.85f),o.transform).GetComponent<Renderer>();
        var f=SeaFoam.Mark("Fill",at+Vector3.up*.01f,.05f,0,new Color(.35f,.85f,.78f,.30f),o.transform);m.fill=f.transform;m.inner=f.GetComponent<Renderer>();
        Live.Add(m);return m;
    }
    void OnDestroy()=>Live.Remove(this);
    void Update()
    {
        float k=Mathf.Clamp01((Time.time-born)/delay);
        if(gone)return;
        float r=radius*.9f*k*k;fill.localScale=new Vector3(r,1,r);SeaFoam.Tint(inner,new Color(.45f,.95f,.88f,.18f+.42f*k));
        SeaFoam.Tint(edge,new Color(.55f,1,.92f,.55f+.45f*Mathf.Abs(Mathf.Sin(k*k*14))));
        // The water lifts before it goes.
        if(Random.value<Time.deltaTime*(6+40*k))SeaFoam.Splash(transform.position+Quaternion.Euler(0,Random.value*360,0)*Vector3.forward*radius*Random.value,.12f,.25f+.5f*k,1);
        if(k<1)return;
        gone=true;Burst++;SeaFoam.Splash(transform.position,radius*.75f,height,Mathf.RoundToInt(18+height*16));
        AudioCuePlayer.Play("Geyser",transform.position+Vector3.up,Bus.Attacks,.55f,false,40);
        then?.Invoke(transform.position);Destroy(gameObject);
    }
}

// A ring going out along the floor: a wash of water to be jumped, or a sound to be seen coming.
public sealed class SeaRing : MonoBehaviour
{
    public static readonly Color Sound=new(.85f,.95f,.70f,.40f);
    public Action<Health,SeaRing> Hit;public float Radius {get;private set;}
    float speed,reach,height;bool sound;readonly HashSet<Health> struck=new();Renderer skin;Color tint;
    // height: how much of a wash it is; 0.05 or less is only seen. A sound passes over anything that is jumped.
    public static SeaRing Send(Vector3 at,float speed,float reach,float height,Color tint)
    {
        var o=SeaFoam.Mark("Ring",at,.1f,.93f,tint);var r=o.AddComponent<SeaRing>();r.speed=speed;r.reach=reach;r.height=height;r.tint=tint;r.skin=o.GetComponent<Renderer>();r.sound=tint==Sound;return r;
    }
    void Update()
    {
        Radius+=speed*Time.deltaTime;float k=Radius/Mathf.Max(.1f,reach);transform.localScale=new Vector3(Radius,1,Radius);
        SeaFoam.Tint(skin,new Color(tint.r,tint.g,tint.b,tint.a*(1-k*k)));
        if(!sound && height>.1f)for(int i=0;i<3;i++)SeaFoam.Splash(transform.position+Quaternion.Euler(0,Random.value*360,0)*Vector3.forward*Radius,.25f,height,2);
        if(Hit!=null)foreach(var h in RoyalHazard.Party())
        {
            if(!h || h.IsDead || struck.Contains(h))continue;
            var d=h.transform.position-transform.position;float flat=new Vector2(d.x,d.z).magnitude;
            if(Mathf.Abs(flat-Radius)>Mathf.Max(.45f,speed*Time.deltaTime) || !sound && (d.y>height*.8f || d.y<-1.6f))continue;
            struck.Add(h);Hit(h,this);
        }
        if(k>=1)Destroy(gameObject);
    }
}
