using UnityEngine;
using UnityEngine.AI;

// The way out of a boss's hall. Once the boss has fallen, a stone arch with an azure light in it rises in the hall: Use, held,
// takes whoever does it to the front of the dungeon, just inside the door that leads outside. Whichever boss, whichever hall:
// it follows the shared plan (KistaWorld.WayOut, below), so a boss killed before a save was made has his arch standing too.
public sealed class BossWaygate : Interactable
{
    public const string Name="Boss waygate";
    const float RiseTime=1.8f,Sunk=3.7f;
    // Where the curve of the arch begins, and the middle of its light.
    const float Spring=1.75f,Middle=1.45f;
    static readonly Color Azure=RoyalFire.Azure;
    static Texture2D swirl;static Material veil;
    Transform arch;readonly Transform[] panes=new Transform[2];readonly Mesh[] sheets=new Mesh[2];readonly Vector2[] spin=new Vector2[128];Light lamp;Collider hand;NavMeshObstacle[] legs;
    float born;bool up;
    public KistaWorld World {get;private set;}
    public bool Standing=>up;
    public override string Verb(PlayerAttack who)=>title;
    public override string Clue=>"The light smells of open air.";
    public static BossWaygate Raise(KistaWorld world,Transform hall,Vector3 floor,Quaternion facing,bool atOnce)
    {
        var o=new GameObject(Name);
        o.transform.SetParent(hall,true);o.transform.SetPositionAndRotation(floor,facing);
        o.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild=true;
        var g=o.AddComponent<BossWaygate>();
        g.World=world;g.id="boss.waygate";g.title="Return to the entrance";g.range=2.8f;g.holdSeconds=1;
        g.Build();
        g.born=atOnce?-99:Time.time;
        if(!atOnce)
        {
            AudioCuePlayer.Play("Heavy",floor,Bus.World,.6f);
            Tremor.Emit(floor,14,o.transform);
            HuntCue.Burst(floor+Vector3.up*.3f,new Color(.5f,.48f,.45f),26,Vector3.up*1.4f);
        }
        g.Update();
        return g;
    }
    void Build()
    {
        arch=new GameObject("Arch").transform;arch.SetParent(transform,false);
        Block(arch,PrimitiveType.Cylinder,new Vector3(0,.03f,0),new Vector3(3.3f,.03f,3.3f),"Masonry");
        Block(arch,PrimitiveType.Cylinder,new Vector3(0,.08f,0),new Vector3(2.5f,.03f,2.5f),"Masonry");
        legs=new NavMeshObstacle[2];
        for(int s=0;s<2;s++)
        {
            float x=s==0?-1.2f:1.2f;
            // A plinth, the leg, and the stone the curve springs from.
            var foot=Block(arch,PrimitiveType.Cube,new Vector3(x,.3f,0),new Vector3(.6f,.6f,.74f),"Masonry",true);
            Block(arch,PrimitiveType.Cube,new Vector3(x,1.1f,0),new Vector3(.44f,1.1f,.54f),"Masonry",true);
            Block(arch,PrimitiveType.Cube,new Vector3(x,Spring-.09f,0),new Vector3(.58f,.2f,.68f),"Masonry",true);
            legs[s]=foot.AddComponent<NavMeshObstacle>();legs[s].carving=true;legs[s].enabled=false;
        }
        // The head of the arch: nine stones on a half circle, the key stone proud of the rest.
        for(int i=0;i<9;i++)
        {
            float a=Mathf.Lerp(-80,80,i/8f);bool key=i==4;
            var stone=Block(arch,PrimitiveType.Cube,new Vector3(Mathf.Sin(a*Mathf.Deg2Rad)*1.2f,Spring+Mathf.Cos(a*Mathf.Deg2Rad)*1.2f,0),key?new Vector3(.42f,.62f,.7f):new Vector3(.45f,.44f,i%2==0?.52f:.56f),"Masonry");
            stone.transform.localRotation=Quaternion.Euler(0,0,-a);
        }
        for(int i=0;i<2;i++)
        {
            var o=new GameObject("Light "+i);o.transform.SetParent(arch,false);o.transform.localPosition=new Vector3(0,Middle,i==0?-.05f:.05f);
            sheets[i]=Pane();o.AddComponent<MeshFilter>().sharedMesh=sheets[i];
            var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=Veil();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
            panes[i]=o.transform;
        }
        lamp=new GameObject("Lamp").AddComponent<Light>();lamp.transform.SetParent(arch,false);lamp.transform.localPosition=new Vector3(0,1.5f,0);
        lamp.type=LightType.Point;lamp.color=Azure;lamp.range=9;lamp.intensity=0;lamp.shadows=LightShadows.None;
        var reach=gameObject.AddComponent<BoxCollider>();reach.isTrigger=true;reach.center=new Vector3(0,1.4f,0);reach.size=new Vector3(1.8f,2.8f,.5f);hand=reach;
        hand.enabled=false;
    }
    // The opening itself, filled from its middle: straight sides, a half circle above. Brighter toward the stone.
    static Vector3[] edge,laid;
    static Mesh Pane()
    {
        if(edge==null)
        {
            var e=new System.Collections.Generic.List<Vector3>();
            const float w=1.02f;
            for(int i=0;i<=6;i++)e.Add(new Vector3(w,Mathf.Lerp(.09f,Spring,i/6f)-Middle,0));
            for(int i=1;i<=16;i++)e.Add(new Vector3(Mathf.Cos(i*Mathf.PI/16)*w,Spring+Mathf.Sin(i*Mathf.PI/16)*w-Middle,0));
            for(int i=1;i<=6;i++)e.Add(new Vector3(-w,Mathf.Lerp(Spring,.09f,i/6f)-Middle,0));
            edge=e.ToArray();
        }
        int n=edge.Length;var v=new Vector3[n*2+1];var c=new Color[n*2+1];var t=new int[n*9];
        c[0]=new Color(1,1,1,.62f);
        for(int i=0;i<n;i++)
        {
            int j=(i+1)%n;
            v[1+i]=edge[i]*.8f;v[1+n+i]=edge[i];c[1+i]=new Color(1,1,1,.72f);c[1+n+i]=Color.white;
            int k=i*9;t[k]=0;t[k+1]=1+i;t[k+2]=1+j;t[k+3]=1+i;t[k+4]=1+n+i;t[k+5]=1+n+j;t[k+6]=1+i;t[k+7]=1+n+j;t[k+8]=1+j;
        }
        var mesh=new Mesh{name="Waygate light",hideFlags=HideFlags.DontSave,vertices=v,colors=c,uv=new Vector2[v.Length],triangles=t};
        laid=v;mesh.MarkDynamic();mesh.RecalculateBounds();
        return mesh;
    }
    // The whirl turns by its picture, so that the edge stays where the stone is.
    void Turn(int i,float angle)
    {
        var at=laid;float s=Mathf.Sin(angle),c=Mathf.Cos(angle);
        for(int k=0;k<at.Length;k++)spin[k]=new Vector2(.5f+(at[k].x*c-at[k].y*s)/3.6f,.5f+(at[k].x*s+at[k].y*c)/3.6f);
        sheets[i].SetUVs(0,spin,0,at.Length);
    }
    void OnDestroy(){foreach(var m in sheets)if(m)Destroy(m);}
    static Material Veil()
    {
        if(veil)return veil;
        // A slow whirl of light: three arms wound about the middle.
        const int n=128;
        swirl=new Texture2D(n,n,TextureFormat.RGBA32,true){name="Waygate whirl",wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
        var px=new Color[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float u=(x+.5f)/n*2-1,v=(y+.5f)/n*2-1,r=Mathf.Sqrt(u*u+v*v),a=Mathf.Atan2(v,u);
            float arm=.5f+.5f*Mathf.Sin(3*a+r*8);
            float power=Mathf.Clamp01(.22f+.55f*arm*arm*Mathf.SmoothStep(0,1,r*4)+.35f*Mathf.Exp(-r*r*14));
            px[y*n+x]=new Color(Mathf.Lerp(.35f,.9f,power*power),Mathf.Lerp(.6f,.95f,power*power),1,power);
        }
        swirl.SetPixels(px);swirl.Apply(true,true);
        veil=new Material(Shader.Find("Sprites/Default")){name="Waygate light",hideFlags=HideFlags.DontSave,mainTexture=swirl,color=new Color(Azure.r*1.7f,Azure.g*1.7f,Azure.b*1.7f,.92f)};
        return veil;
    }
    void Update()
    {
        float t=(Time.time-born)/RiseTime,k=1-Mathf.Pow(1-Mathf.Clamp01(t),3);
        if(!up)
        {
            arch.localPosition=Vector3.down*Sunk*(1-k);
            if(t>=1)
            {
                up=true;hand.enabled=true;foreach(var l in legs)l.enabled=true;
                if(born>0){AudioCuePlayer.Play("Toll",transform.position+Vector3.up,Bus.World,.45f);FxWorks.Travelled(transform.position,Vector3.zero);}
            }
        }
        // The light opens once the stones stand.
        float open=Mathf.SmoothStep(0,1,(Time.time-born-RiseTime)/.8f);
        for(int i=0;i<2;i++)
        {
            panes[i].localScale=new Vector3(open,open,1);Turn(i,Time.time*(i==0?.45f:-.3f)+i);
        }
        lamp.intensity=open*(3.4f+.35f*Mathf.Sin(Time.time*2.3f));
    }
    public override bool Usable(PlayerAttack who,out string why)=>base.Usable(who,out why) && up;
    protected override void Act(PlayerAttack who)
    {
        var to=World.Threshold(out var facing);
        AudioCuePlayer.Play("Door",who.transform.position,Bus.Environment);
        var motor=who.GetComponent<CharacterController>();
        bool on=motor && motor.enabled;
        if(motor)motor.enabled=false;
        who.transform.SetPositionAndRotation(to,Quaternion.LookRotation(facing,Vector3.up));
        if(motor)motor.enabled=on;
        Physics.SyncTransforms();
        if(who.TryGetComponent<NetworkTraveller>(out var n))n.Moved();
        FxWorks.Travelled(to,facing);
        if(who.TryGetComponent<CombatController>(out var c))c.Notice("Back at the entrance");
    }
}

public sealed partial class KistaWorld
{
    BossWaygate waygate;
    bool wayFought;float wayAt=-1;
    public BossWaygate Waygate=>waygate;
    // Just inside the front door, looking at it: where coming in puts you, turned about.
    public Vector3 Threshold(out Vector3 facing)
    {
        facing=Vector3.back;
        return transform.position+new Vector3(0,1.15f,3-plan.rooms[0].length*.5f);
    }
    // Every frame, on every machine: the arch rises a little after a boss is seen to fall, and already stands where he fell before.
    void WayOut()
    {
        if(plan==null || plan.boss<0 || plan.boss>=rooms.Count)return;
        wayFought|=plan.awake;
        if(!plan.defeated){wayAt=-1;if(waygate)Destroy(waygate.gameObject);return;}
        if(waygate)return;
        if(wayAt<0)wayAt=Time.time+(wayFought?5:.5f);
        if(Time.time<wayAt)return;
        WaySite(out var at,out var facing);
        waygate=BossWaygate.Raise(this,HallRoom,at,facing,!wayFought);
    }
    // Open floor near the middle of the hall that can be walked to: clear of the body, of what he left, of the doorways and of
    // anyone standing there. The demands are let go one after another, so that there is always an arch.
    void WaySite(out Vector3 at,out Quaternion facing)
    {
        var r=HallPlan;var hall=HallRoom;
        bool deep=r.length>=r.width;
        facing=hall.rotation*Quaternion.Euler(0,deep?0:90,0);
        var body=Colossus?Colossus.transform:Bishop?Bishop.transform:King?King.transform:null;
        var loot=FindObjectsByType<LootItem>(FindObjectsSortMode.None);
        for(int ease=0;ease<4;ease++)
        {
            float best=float.MaxValue;at=default;
            for(float x=-r.width/2+2.2f;x<=r.width/2-2.2f;x+=.8f)
                for(float z=-r.length/2+2.2f;z<=r.length/2-2.2f;z+=.8f)
                {
                    var p=hall.TransformPoint(new Vector3(x,0,z));
                    float far=x*x+z*z;
                    if(far>=best)continue;
                    if(!NavMesh.SamplePosition(p,out var g,ease<2?.5f:1.5f,NavMesh.AllAreas) || !InHall(g.position,1.5f))continue;
                    p=g.position;
                    if(!TrapAnchors.Support(p,out float y))continue;
                    p.y=y;
                    if(ease<3 && !TrapAnchors.Clear(p+Vector3.up*1.75f,new Vector3(1.7f,1.55f,ease<2?1.6f:.6f),facing,out _))continue;
                    if(ease<2)
                    {
                        // The whole of its floor is level.
                        bool level=true;
                        for(int k=0;k<8 && level;k++)level=TrapAnchors.Support(p+Quaternion.Euler(0,k*45,0)*Vector3.forward*1.55f,out float e) && Mathf.Abs(e-y)<.08f;
                        if(!level)continue;
                    }
                    if(body && Flat(body.position,p)<(ease==0?5:3))continue;
                    if(Beside(loot,p,ease==0?2.2f:1.2f))continue;
                    bool door=false;for(int d=0;d<HallDoors;d++)door|=Flat(HallDoor(d,0),p)<(ease==0?5:3);
                    if(door)continue;
                    bool stood=false;foreach(var h in RoyalHazard.Party())stood|=h && Flat(h.transform.position,p)<2.4f;
                    if(stood || ease<3 && !TrapAnchors.Walk(p,rooms[0].position,2))continue;
                    best=far;at=p;
                }
            if(best<float.MaxValue)return;
        }
        at=HallDoors>0?HallDoor(0,-3):hall.position;
        if(TrapAnchors.Support(at,out float floor))at.y=floor;
        Debug.LogWarning($"No clear floor for the waygate in seed {plan.seed}: it stands at the doorway");
    }
    static bool Beside(LootItem[] all,Vector3 p,float near){foreach(var l in all)if(l && !l.Claimed && Flat(l.transform.position,p)<near && Mathf.Abs(l.transform.position.y-p.y)<2)return true;return false;}
}
