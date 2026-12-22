using System.Collections.Generic;
using UnityEngine;

// The Drowned Cathedral: shatterglass. A stained pane, sprung from its leading, leans against the wall and waits for a sound. Every
// noise near it goes into the glass; when it has had more than it can hold it bursts into the room before it.
// Clues: it trembles and hums as the strain builds, its colours lie on the floor where its pieces will, its leading is split.
// Counters: go by quietly (a walk is safe, a run is not, a fight never); keep out of the fan before it; burst it from the side, or with
// a noise from further off, when something else stands there; ease it down (held E, Dexterity). What is left on the floor
// crunches under every quick step, whoever's it is.
// Root: floor at the pane's foot; +z is the way it bursts.
public sealed class Shatterglass : TrapVariant
{
    public override string Kind=>"shatterglass";
    public Transform pane;
    public TrapHandle leading;
    public float Strain {get;private set;}
    public const float Fan=48,Litter=2.7f;
    GameObject whole,broken;Light stain;float burstAt=-1,nextHum,nextCrunch;string roused="";
    public override void Shape(System.Random rng){}
    protected override void Site(System.Random rng)
    {
        var w=KistaWorld.Live;pane=new GameObject("Pane").transform;pane.SetParent(transform,false);
        whole=w?w.Part("Screen",pane):null;if(!whole)whole=Part(pane,PrimitiveType.Cube,new Vector3(0,1.3f,0),new Vector3(1.6f,2.6f,.05f),"Jade");
        foreach(var r in whole.GetComponentsInChildren<Renderer>(true))r.name="Clue pane";
        broken=w?w.Part("ScreenBroken",pane):null;
        var l=new GameObject("Clue stain");l.transform.SetParent(transform,false);l.transform.localPosition=new Vector3(0,1.7f,.9f);stain=l.AddComponent<Light>();stain.type=LightType.Point;stain.range=4.6f;stain.intensity=1.1f;stain.shadows=LightShadows.None;ShadowBudget.Fill.Add(stain);
        stain.color=new[]{new Color(.35f,.75f,1),new Color(.95f,.45f,.35f),new Color(.45f,.95f,.7f),new Color(.95f,.8f,.4f)}[rng.Next(4)];l.AddComponent<NearLight>();
        // What has fallen out of it already lies on the floor, where the rest of it will.
        Chips(rng);foreach(var r in pane.GetComponentsInChildren<Renderer>(true))Dim(r,.22f);
        var box=pane.gameObject.AddComponent<BoxCollider>();box.center=new Vector3(0,1.3f,-.05f);box.size=new Vector3(1.6f,2.6f,.22f);
        leading=Handle(transform,new Vector3(.95f,1.05f,.25f),"leading","Ease the pane down",2.2f);
        Pose(State);
    }
    // No daylight behind this one: it glows only a little of itself.
    static readonly int glow=Shader.PropertyToID("_EmissionColor");static MaterialPropertyBlock block;
    static void Dim(Renderer r,float share)
    {
        block??=new MaterialPropertyBlock();var own=r.sharedMaterials;
        for(int i=0;i<own.Length;i++)if(own[i] && own[i].HasProperty(glow)){r.GetPropertyBlock(block,i);block.SetColor(glow,own[i].GetColor(glow)*share);r.SetPropertyBlock(block,i);}
    }
    // Splinters lying flat in the fan before it, thickest at its foot.
    void Chips(System.Random rng)
    {
        const int count=40;var v=new Vector3[count*3];var n=new Vector3[count*3];var tris=new List<int>[4];for(int k=0;k<4;k++)tris[k]=new List<int>();
        float R(float a,float b)=>a+(float)rng.NextDouble()*(b-a);
        for(int i=0;i<count;i++)
        {
            float a=R(-.8f,.8f)*Fan*Mathf.Deg2Rad,d=.35f+3.1f*Mathf.Pow(R(0,1),1.5f),size=R(.03f,.10f),turn=R(0,Mathf.PI*2);var at=new Vector3(Mathf.Sin(a)*d+R(-.5f,.5f)*(d<1?1:0),.006f+i*.0002f,Mathf.Cos(a)*d);
            for(int c=0;c<3;c++){float t=turn-c*Mathf.PI*2/3+R(-.5f,.5f),s=size*R(.6f,1.5f);v[i*3+c]=at+new Vector3(Mathf.Cos(t)*s,0,Mathf.Sin(t)*s);n[i*3+c]=(Vector3.up+new Vector3(R(-.2f,.2f),0,R(-.2f,.2f))).normalized;tris[i%4].Add(i*3+c);}
        }
        var mesh=new Mesh{name="Splinters",vertices=v,normals=n,subMeshCount=4};for(int k=0;k<4;k++)mesh.SetTriangles(tris[k],k);mesh.RecalculateBounds();
        var o=new GameObject("Clue colour");o.transform.SetParent(transform,false);o.AddComponent<MeshFilter>().sharedMesh=mesh;var r=o.AddComponent<MeshRenderer>();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var m=new Material[4];for(int k=0;k<4;k++){m[k]=Resources.Load<Material>("World/Cathedral/"+Glass[k]);if(!m[k])m[k]=Resources.Load<Material>("Hunt/Jade");}
        r.sharedMaterials=m;Dim(r,.12f);chips=mesh;
    }
    Mesh chips;void OnDestroy(){if(chips)Destroy(chips);}
    public static readonly string[] Glass={"GlassBlue","GlassRed","GlassGreen","GlassGold"};
    protected override void OnEnable(){base.OnEnable();Stimulus.Raised+=Heard;}
    protected override void OnDisable(){base.OnDisable();Stimulus.Raised-=Heard;}
    // What a sound is worth here: loud ones count for far more than quiet ones, near ones for more than far.
    void Heard(NoiseEvent e)
    {
        if(!Host || !Live || !pane || e.source==transform)return;
        float ear=Stimulus.Reach(e,transform.position+Vector3.up*1.3f,1);if(ear<=.05f)return;
        Strain+=ear*Mathf.Pow(e.intensity/100,1.5f)*1.1f;roused=e.source && e.source.GetComponentInParent<Health>() is {} h?TrapWeight.Name(h):"noise";
    }
    protected override void Update()
    {
        base.Update();
        if(!pane)return;
        if(Live)
        {
            Strain=Mathf.Max(0,Strain-Time.deltaTime*.22f);
            float s=Mathf.Clamp01(Strain);pane.localRotation=Quaternion.Euler(-7+Mathf.Sin(Time.time*61)*.7f*s,Mathf.Sin(Time.time*47)*.35f*s,0);
            stain.intensity=1.1f*(1+s*(.5f+.8f*Mathf.PerlinNoise(Time.time*18,0)));
            if(s>.3f && Time.time>=nextHum){nextHum=Time.time+Mathf.Lerp(1.1f,.35f,s);AudioCuePlayer.Play("GlassHum",pane.position+Vector3.up*1.3f,Bus.Environment,.25f+.5f*s);}
            if(!Host)return;
            if(Strain>=1)Fire(roused==""?"noise":roused);
            else if(Struck(transform.TransformPoint(0,1.2f,.1f),out _,out _))Fire("strike");
            return;
        }
        if(!Host)return;
        if(burstAt>=0 && Time.time>=burstAt){burstAt=-1;Burst();}
        if(State==TrapState.Triggered || State==TrapState.Destroyed)Crunch();
    }
    protected override void Payload(string by){burstAt=Time.time+data.delay;AudioCuePlayer.Play("GlassHum",pane.position+Vector3.up,Bus.Environment,.9f);}
    void Burst()
    {
        Shown(false);var at=transform.position+Vector3.up*1.2f;
        AudioCuePlayer.Play("GlassBurst",at,Bus.Environment,.95f);GlassShards.Throw(transform.TransformPoint(0,1.4f,.1f),transform.forward,transform.position.y,data.radius,54,seed);
        foreach(var h in Bodies(at+transform.forward*data.radius*.5f,new Vector3(data.radius,1.3f,data.radius*.5f+.4f),transform.rotation).ToArray())
        {
            var to=Vector3.ProjectOnPlane(h.transform.position-transform.position,Vector3.up);
            if(to.magnitude>data.radius || Vector3.Angle(to,transform.forward)>Fan || !TrapAnchors.Sight(at+transform.forward*.3f,h.transform.position+Vector3.up))continue;
            Hit(h,at,Mathf.Lerp(1,.5f,to.magnitude/data.radius));
        }
        Break(LastBy);Stimulus.Emit(at,transform,NoiseKind.Mechanism,88);
    }
    // Quick feet on broken glass are heard.
    void Crunch()
    {
        if(Time.time<nextCrunch)return;nextCrunch=Time.time+.42f;
        foreach(var h in Bodies(transform.TransformPoint(0,.5f,Litter*.6f),new Vector3(Litter*.7f,.6f,Litter*.6f),transform.rotation))
        {
            bool quick=h.TryGetComponent<CharacterController>(out var c)?Vector3.ProjectOnPlane(c.velocity,Vector3.up).magnitude>2.4f:h.TryGetComponent<MonsterBrain>(out var b) && b.data.aloft<.5f && b.State is HuntState.Pursue or HuntState.Patrol or HuntState.Investigate;
            if(!quick)continue;
            AudioCuePlayer.Play("GlassStep",h.transform.position,Bus.Environment,.5f);Stimulus.Emit(h.transform.position,h.transform,NoiseKind.Drop,38);break;
        }
    }
    void Shown(bool on){if(whole)whole.SetActive(on);if(broken)broken.SetActive(!on);if(stain)stain.enabled=on;if(pane.TryGetComponent<Collider>(out var c))c.enabled=on;}
    public override string Verb(TrapHandle h,PlayerAttack who)=>State==TrapState.Disabled?"Stand the pane up":"Ease the pane down";
    public override void Work(TrapHandle h,PlayerAttack who)
    {
        AudioCuePlayer.Play("GlassHum",h.transform.position,Bus.Environment,.4f);
        if(State==TrapState.Disabled)Repair("player",out _);else{Disable("player");Pose(State);}
    }
    protected override void Rearmed(){Strain=0;Pose(TrapState.Reset);}
    protected override void Pose(TrapState s)
    {
        if(!pane)return;
        Shown(s is not (TrapState.Destroyed or TrapState.Triggered));
        // Laid down it lies along the foot of the wall.
        bool down=s==TrapState.Disabled;pane.localRotation=down?Quaternion.Euler(-88,0,0):Quaternion.Euler(-7,0,0);pane.localPosition=down?new Vector3(0,.1f,2.2f):Vector3.zero;if(down && pane.TryGetComponent<Collider>(out var c))c.enabled=false;
    }
}

// The pieces of a burst pane: thrown, tumbling, and then lying where they fell for a while. One mesh to each colour of glass.
public sealed class GlassShards : MonoBehaviour
{
    struct Shard{public Vector3 at,go,a,b,c;public Quaternion turn;public Vector3 spin;public bool down;}
    Shard[] shards;Mesh mesh;Vector3[] v;float floor,born;const float Lies=22;
    public static GlassShards Throw(Vector3 from,Vector3 way,float floor,float reach,int count,int seed)
    {
        var o=new GameObject("Glass");o.transform.position=Vector3.zero;var g=o.AddComponent<GlassShards>();g.floor=floor;g.born=Time.time;g.Raise(from,way,reach,count,new System.Random(seed));return g;
    }
    void Raise(Vector3 from,Vector3 way,float reach,int count,System.Random rng)
    {
        float R(float a,float b)=>a+(float)rng.NextDouble()*(b-a);
        shards=new Shard[count];v=new Vector3[count*6];var tris=new List<int>[4];for(int k=0;k<4;k++)tris[k]=new List<int>();
        var right=Vector3.Cross(Vector3.up,way);
        for(int i=0;i<count;i++)
        {
            float a=R(-1,1),size=R(.05f,.17f);var dir=(way+right*a*.95f).normalized;
            shards[i]=new Shard{at=from+right*R(-.7f,.7f)+Vector3.up*R(-1.1f,1.1f),go=dir*R(.35f,1)*reach*1.9f+Vector3.up*R(.2f,2.6f),turn=Quaternion.Euler(R(0,360),R(0,360),R(0,360)),spin=new Vector3(R(-700,700),R(-700,700),R(-700,700)),
                a=new Vector3(-size,-size*R(.4f,.9f),0),b=new Vector3(size*R(.5f,1),-size*R(.2f,.8f),0),c=new Vector3(R(-.4f,.4f)*size,size*R(.7f,1.3f),0)};
            var t=tris[i%4];int n=i*6;t.Add(n);t.Add(n+1);t.Add(n+2);t.Add(n+5);t.Add(n+4);t.Add(n+3);
        }
        Place();mesh=new Mesh{name="Shards",vertices=v,subMeshCount=4};for(int k=0;k<4;k++)mesh.SetTriangles(tris[k],k);mesh.MarkDynamic();mesh.RecalculateNormals();mesh.bounds=new Bounds(from,Vector3.one*reach*4);
        gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var r=gameObject.AddComponent<MeshRenderer>();var m=new Material[4];
        for(int k=0;k<4;k++){m[k]=Resources.Load<Material>("World/Cathedral/"+Shatterglass.Glass[k]);if(!m[k])m[k]=Resources.Load<Material>("Hunt/Jade");}
        r.sharedMaterials=m;
    }
    void Place(){for(int i=0;i<shards.Length;i++){ref var s=ref shards[i];int n=i*6;v[n]=v[n+3]=s.at+s.turn*s.a;v[n+1]=v[n+4]=s.at+s.turn*s.b;v[n+2]=v[n+5]=s.at+s.turn*s.c;}}
    void Update()
    {
        float age=Time.time-born;if(age>Lies){Destroy(gameObject);return;}
        bool moving=false;float dt=Mathf.Min(.05f,Time.deltaTime);
        for(int i=0;i<shards.Length;i++)
        {
            ref var s=ref shards[i];if(s.down)continue;moving=true;
            s.go+=Vector3.down*9.81f*dt;s.at+=s.go*dt;s.turn=Quaternion.Euler(s.spin*dt)*s.turn;
            if(s.at.y>floor+.02f)continue;
            // One hop, then it lies flat.
            if(s.go.y<-2.2f){s.at.y=floor+.03f;s.go=new Vector3(s.go.x*.4f,-s.go.y*.22f,s.go.z*.4f);s.spin*=.5f;continue;}
            s.at.y=floor+.012f;s.down=true;s.turn=Quaternion.Euler(90,s.turn.eulerAngles.y,0);
        }
        if(!moving)return;
        Place();mesh.vertices=v;mesh.RecalculateNormals();
    }
    void OnDestroy(){if(mesh)Destroy(mesh);}
}
