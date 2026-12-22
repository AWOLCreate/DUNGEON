using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The king's azure as the hall sees it once he is unbound: fire that stands on the floor or runs out along it, light that
// lies on the stones themselves, swords and splinters of it, threads of it. Looks only: what any of it does to whoever it
// meets is decided in RoyalHazards.cs. Everything here is made once and used again.
public static class RoyalFire
{
    public static readonly Color Azure=new(.3f,.66f,1);
    static readonly Dictionary<string,Material> made=new();
    static Material Make(string name,System.Func<Material> how){if(!made.TryGetValue(name,out var m) || !m){m=how();if(m){m.name=name;m.hideFlags=HideFlags.DontSave;}made[name]=m;}return m;}
    static Texture2D Clouds=>Resources.Load<Texture2D>("Kista/Sovereign/Royal_Crystal");
    static Material Of(string shader){var m=new Material(Resources.Load<Shader>("Shaders/"+shader));m.SetTexture("_Map",Clouds);return m;}
    public static Material Mark=>Make("Royal mark",()=>Of("RoyalMark"));
    public static Material Thread=>Make("Royal thread",()=>Of("RoyalThread"));
    public static Material Spectre=>Make("Royal spectre",()=>{var m=Of("RoyalSpectre");m.SetFloat("_Point",1);m.SetVector("_Near",new Vector4(1.1f,2.9f,0,0));return m;});
    // His dead guard and his own afterimages: less than the swords, more air.
    public static Material Ghost=>Make("Royal ghost",()=>{var m=Of("RoyalSpectre");m.SetFloat("_Veil",.42f);m.SetVector("_Near",new Vector4(.4f,1.6f,0,0));m.SetColor("_Heat",new Color(.22f,1.05f,2.7f));return m;});
    // The body of a crescent: a blade with nothing behind it.
    public static Material Sickle=>Make("Royal sickle",()=>
    {
        var m=Of("RoyalSpectre");m.SetVector("_Shown",new Vector4(3,-2,1,1));m.SetVector("_Near",new Vector4(.15f,.7f,0,0));m.SetFloat("_Veil",.55f);
        m.SetColor("_Body",new Color(.05f,.36f,1.5f));m.SetColor("_Rim",new Color(.55f,1.9f,3.4f));return m;
    });
    // What is left of the stone in his breast: small, whole, and nearly as solid as glass.
    public static Material Splinter=>Make("Royal splinter",()=>
    {
        var m=Of("RoyalSpectre");m.SetVector("_Shown",new Vector4(3,-2,1,1));m.SetVector("_Near",new Vector4(.12f,.5f,0,0));m.SetFloat("_Veil",.92f);
        m.SetColor("_Body",new Color(.010f,.085f,.52f));m.SetColor("_Rim",new Color(.20f,.85f,2.1f));return m;
    });
    // The fire of his blade without a beginning or an end: for walls of it, and for what a crescent trails.
    public static Material Wall=>Make("Royal wall",()=>
    {
        var m=new Material(Resources.Load<Material>("Kista/Sovereign/Royal Fire"));m.SetVector("_Ends",new Vector4(-9000,-8999,8999,9000));m.SetVector("_Shape",new Vector4(1.15f,1.1f,1.05f,.40f));return m;
    });
    // Licks of the braziers' own fire for the joints of his armour. Null without the hall's pieces.
    public static Material Lick=>Make("Royal lick",()=>
    {
        var kit=ThroneHallKit.Live;if(!kit || !kit.flame)return null;
        var m=new Material(Resources.Load<Shader>("Shaders/RoyalLick"));m.SetTexture("_Fire",kit.flame.GetTexture("_Fire"));return m;
    });
    // Pieces of the hall's own floor. Asked for only where the king fights: it brings the whole hall with it.
    public static Material Rubble=>Make("Royal rubble",()=>
    {
        var kit=ThroneHallKit.Live;var s=Resources.Load<Shader>("Shaders/RoyalRubble");if(!kit || !kit.stone || !s)return Resources.Load<Material>("Kista/Basalt");
        var m=new Material(s);m.SetTexture("_Grain",kit.stone.GetTexture("_Grain"));m.SetTexture("_Round",kit.stone.GetTexture("_Round"));return m;
    });
    // His own sword as a thing of light, upright on its point (SovereignImport): its steel with the signs in it, and the fire
    // along its edges.
    static Mesh phantom;
    public static Mesh Phantom=>phantom?phantom:phantom=Resources.Load<Mesh>("Kista/Sovereign/Phantom");
    public static Material Blade=>Make("Royal phantom fire",()=>{var m=new Material(Resources.Load<Material>("Kista/Sovereign/Royal Fire"));m.SetVector("_Near",Spectre.GetVector("_Near"));return m;});
}

// Light on the floor (RoyalMark.shader): a border, a line that closes on it, what burns within.
public sealed class FloorLight
{
    public enum Form{Round,Lozenge,Straight,Ring,WayOut,Seam}
    static Mesh box;
    static readonly int FormId=Shader.PropertyToID("_Form"),PowerId=Shader.PropertyToID("_Power"),MoreId=Shader.PropertyToID("_More"),FlowId=Shader.PropertyToID("_Flow"),Hot=Shader.PropertyToID("_Hot"),Body=Shader.PropertyToID("_Body");
    readonly MeshRenderer view;readonly MaterialPropertyBlock block=new();readonly float lift;
    Vector4 form,power,more,flow=new(0,1,0,0);Vector3 at;float tall=.42f;
    public FloorLight(Transform parent,Form kind,float lift=0)
    {
        if(!box)
        {
            box=new Mesh{name="Mark",hideFlags=HideFlags.DontSave};
            var v=new Vector3[8];for(int i=0;i<8;i++)v[i]=new Vector3((i&1)*2-1,(i&2)-1,(i&4)/2-1);
            box.vertices=v;box.triangles=new[]{0,2,3,0,3,1,4,5,7,4,7,6,0,1,5,0,5,4,2,6,7,2,7,3,0,4,6,0,6,2,1,3,7,1,7,5};box.RecalculateBounds();
        }
        var o=new GameObject("Floor light");o.transform.SetParent(parent,false);this.lift=lift;form.x=(int)kind;
        o.AddComponent<MeshFilter>().sharedMesh=box;view=o.AddComponent<MeshRenderer>();view.sharedMaterial=RoyalFire.Mark;view.shadowCastingMode=ShadowCastingMode.Off;view.receiveShadows=false;view.lightProbeUsage=LightProbeUsage.Off;view.reflectionProbeUsage=ReflectionProbeUsage.Off;
    }
    public bool Shown{set=>view.enabled=value;}
    // Half its width and half its length; for a way out of a ring: where it begins and where it ends.
    public FloorLight Size(float half,float length=0){form.y=half;form.z=length>0?length:half;return this;}
    public FloorLight Closing(float size,float strength){form.w=size;power.y=strength;return this;}
    public FloorLight Burn(float border,float within){power.x=border;power.z=within;return this;}
    public FloorLight Second(float radius,float strength){more.x=radius;power.w=radius>0?strength:0;return this;}
    public FloorLight Gap(float at,float wide){more.y=at*Mathf.Deg2Rad;more.z=wide*.5f*Mathf.Deg2Rad;return this;}
    public FloorLight Cracked(float share,float strength){more.w=share;flow.w=strength;return this;}
    public FloorLight At(Vector3 middle){at=middle;return this;}
    // How far above and below its middle the floor may lie.
    public FloorLight Tall(float half){tall=half;return this;}
    // For a seam: whether the floor lies level all along it, so that its light can tell how high above it a thing is.
    public FloorLight Level(bool even){more.x=even?1:0;power.w=0;return this;}
    public FloorLight Runs(float speed){flow.x=speed;return this;}
    public FloorLight Thick(float k){flow.y=k;return this;}
    public FloorLight Heart(float size){flow.z=size;return this;}
    public FloorLight Ink(HazardTone tone)
    {
        if(tone==HazardTone.Crimson){block.SetColor(Hot,new Color(3.9f,.62f,.40f));block.SetColor(Body,new Color(1.7f,.075f,.045f));}
        else if(tone==HazardTone.Stone){block.SetColor(Hot,new Color(.62f,.60f,.56f));block.SetColor(Body,new Color(.20f,.19f,.175f));}
        else{block.SetColor(Hot,new Color(1.0f,2.3f,3.3f));block.SetColor(Body,new Color(.10f,.46f,1.7f));}
        return this;
    }
    public void Show()
    {
        float far=form.x>3.5f?form.z:Mathf.Max(form.y,Mathf.Max(form.y*form.w*(power.y>0?1:0),power.w>0?more.x:0)),deep=form.x==2 || form.x==5?form.z:far;
        view.transform.localPosition=at+Vector3.up*lift;view.transform.localScale=new Vector3(far+.7f,tall,deep+.7f);
        block.SetVector(FormId,form);block.SetVector(PowerId,power);block.SetVector(MoreId,more);block.SetVector(FlowId,flow);view.SetPropertyBlock(block);
    }
}

// A low wall of fire that stands on a line on the floor: two sheets that lean away from each other. The tongues are eaten out
// of them by the shader that burns along his blade.
public sealed class FireWall
{
    static readonly int Ink=Shader.PropertyToID("_BaseColor"),Seed=Shader.PropertyToID("_Seed");
    static readonly (float lean,float share,float weight)[] sheets={(.46f,1,1),(-.30f,.76f,.62f)};
    readonly Mesh mesh=new(){name="Fire wall",hideFlags=HideFlags.DontSave};readonly MeshRenderer view;readonly MaterialPropertyBlock block=new();
    readonly List<Vector3> at=new();readonly List<Vector2> uv=new();readonly List<Color> ink=new();readonly List<int> tris=new();readonly float seed=Random.value;int made;
    public FireWall(Transform parent)
    {
        mesh.MarkDynamic();var o=new GameObject("Fire wall");o.transform.SetParent(parent,false);
        o.AddComponent<MeshFilter>().sharedMesh=mesh;view=o.AddComponent<MeshRenderer>();view.sharedMaterial=RoyalFire.Wall;view.shadowCastingMode=ShadowCastingMode.Off;view.receiveShadows=false;view.lightProbeUsage=LightProbeUsage.Off;view.reflectionProbeUsage=ReflectionProbeUsage.Off;
    }
    public bool Shown{set=>view.enabled=value;}
    public Transform Place=>view.transform;
    void Column(Vector3 foot,Vector3 outward,float along,float tall,float weight)
    {
        for(int s=0;s<2;s++)
        {
            var (lean,share,thick)=sheets[s];
            for(int k=0;k<3;k++){float v=k*.5f;at.Add(foot+outward*(lean*tall*share*(.35f*v+.65f*v*v))+Vector3.up*(tall*share*v-.015f));uv.Add(new Vector2(along+s*3.7f,v));ink.Add(new Color(weight*thick,0,0));}
        }
    }
    void Raise(float power,float far)
    {
        int n=at.Count/6;
        if(n!=made)
        {
            made=n;tris.Clear();mesh.Clear();
            for(int i=0;i<n-1;i++)for(int s=0;s<2;s++)for(int k=0;k<2;k++){int a=i*6+s*3+k;tris.AddRange(new[]{a,a+1,a+6,a+6,a+1,a+7});}
        }
        mesh.SetVertices(at);mesh.SetUVs(0,uv);mesh.SetColors(ink);if(mesh.GetIndexCount(0)==0)mesh.SetTriangles(tris,0,false);mesh.bounds=new Bounds(Vector3.up*.5f,new Vector3(far*2+2,3,far*2+2));
        block.SetColor(Ink,new Color(power,power,power,1));block.SetFloat(Seed,seed);view.SetPropertyBlock(block);
        at.Clear();uv.Clear();ink.Clear();
    }
    // Round a circle, or round what is left of it. Degrees from forward. A ring that grows keeps the tongues it has and draws
    // them out: they are as broad as those on his blade where its radius is the one given last.
    public void Ring(float radius,float from,float sweep,float tall,float power,float even=0)
    {
        const int n=108;
        // A whole ring runs a little past its own beginning, one end growing thin over the other: no seam in the fire.
        bool whole=sweep>=359.9f;float span=(whole?378:sweep)*Mathf.Deg2Rad,start=from*Mathf.Deg2Rad,end=whole?.31f:Mathf.Min(span*.3f,.35f/Mathf.Max(.3f,radius));
        for(int i=0;i<n;i++)
        {
            float a=span*i/(n-1f);var d=new Vector3(Mathf.Sin(start+a),0,Mathf.Cos(start+a));
            Column(d*radius,d,a*(even>0?even:radius),tall,Mathf.Clamp01(Mathf.Min(a,span-a)/end));
        }
        Raise(power,radius+tall);
    }
    // From one place to another, thin at both ends.
    public void Along(Vector3 a,Vector3 b,float tall,float power)
    {
        float l=(b-a).magnitude;int n=Mathf.Clamp(Mathf.CeilToInt(l/.12f),2,40);var off=Vector3.Cross(Vector3.up,b-a).normalized;
        for(int i=0;i<n;i++){float x=l*i/(n-1f);Column(Vector3.Lerp(a,b,i/(n-1f)),off,a.z+x,tall,Mathf.Clamp01(x/1.6f)*Mathf.Clamp01((l-x)/.35f));}
        Raise(power,Mathf.Max(a.magnitude,b.magnitude)+tall);
    }
    // Along straight sides, corner to corner and back to the first.
    public void Round(Vector3[] corners,float tall,float power)
    {
        float along=0,far=0;int m=corners.Length;var mid=Vector3.zero;foreach(var c in corners)mid+=c/m;
        for(int s=0;s<m;s++)
        {
            Vector3 a=corners[s],b=corners[(s+1)%m],off=Vector3.Cross(Vector3.up,b-a).normalized;if(Vector3.Dot(off,(a+b)*.5f-mid)<0)off=-off;int n=Mathf.Clamp(Mathf.CeilToInt((b-a).magnitude/.16f),2,40);far=Mathf.Max(far,a.magnitude);
            for(int i=s==0?0:1;i<=n;i++){Column(Vector3.Lerp(a,b,i/(float)n),off,along+(b-a).magnitude*i/n,tall,1);}
            along+=(b-a).magnitude;
        }
        Raise(power,far+tall);
    }
}

// Fire that runs out along the floor from one place, and is gone.
public sealed class RoyalBloom : MonoBehaviour
{
    static readonly Stack<RoyalBloom> spare=new();
    FireWall wall;FloorLight floor;Light lamp;float born,seconds,from,to,tall,power;
    public static void Run(Vector3 at,float from,float to,float seconds,float tall,float power=1)
    {
        RoyalBloom b=null;while(spare.Count>0 && !b)b=spare.Pop();
        if(!b)
        {
            b=new GameObject("Royal bloom").AddComponent<RoyalBloom>();b.wall=new FireWall(b.transform);b.floor=new FloorLight(b.transform,FloorLight.Form.Ring);b.floor.Ink(HazardTone.Azure);
            b.lamp=new GameObject("Bloom light").AddComponent<Light>();b.lamp.transform.SetParent(b.transform,false);b.lamp.transform.localPosition=Vector3.up*.9f;b.lamp.type=LightType.Point;b.lamp.color=RoyalFire.Azure;b.lamp.shadows=LightShadows.None;
        }
        b.transform.SetPositionAndRotation(at,Quaternion.Euler(0,Random.Range(0,360f),0));b.born=Time.time;b.seconds=seconds;b.from=from;b.to=to;b.tall=tall;b.power=power;b.lamp.range=to+3;
        b.gameObject.SetActive(true);b.Update();
    }
    void Update()
    {
        float u=(Time.time-born)/seconds;if(u>=1){gameObject.SetActive(false);spare.Push(this);return;}
        float r=Mathf.Lerp(from,to,1-(1-u)*(1-u)),left=1-u*u;
        wall.Ring(r,0,360,tall*(.30f+.70f*(1-u)),power*1.15f*left,Mathf.Max(1.2f,to*.45f));floor.Size(r).Burn(power*left,.55f*power*left).Show();lamp.intensity=5*power*left*left;
    }
}

// The braziers' own fire, breaking out of the floor or out of a wall for a moment.
public sealed class RoyalPyre : MonoBehaviour
{
    static readonly Stack<RoyalPyre> spare=new();
    MeshRenderer fire;Light lamp;float born,seconds,wide,tall;
    public static void Rise(Vector3 at,float wide,float tall,float seconds)
    {
        RoyalPyre p=null;while(spare.Count>0 && !p)p=spare.Pop();
        if(!p)
        {
            p=new GameObject("Royal pyre").AddComponent<RoyalPyre>();p.fire=KistaWorld.Blaze(p.transform,0,1,1);
            p.lamp=new GameObject("Pyre light").AddComponent<Light>();p.lamp.transform.SetParent(p.transform,false);p.lamp.type=LightType.Point;p.lamp.color=RoyalFire.Azure;p.lamp.shadows=LightShadows.None;
        }
        p.transform.position=at;p.born=Time.time;p.seconds=seconds;p.wide=wide;p.tall=tall;p.lamp.range=tall*2+2;p.lamp.transform.localPosition=Vector3.up*tall*.3f;
        p.gameObject.SetActive(true);p.Update();
    }
    void Update()
    {
        float u=(Time.time-born)/seconds;if(u>=1){gameObject.SetActive(false);spare.Push(this);return;}
        float up=Mathf.SmoothStep(0,1,u/.16f),down=1-Mathf.SmoothStep(0,1,(u-.30f)/.70f);
        if(fire){fire.transform.localScale=new Vector3(wide*(.6f+.4f*up)*(.55f+.45f*down),tall*up*(.15f+.85f*down),wide);KistaWorld.Burn(fire,RoyalFire.Azure,1.35f*down);}
        lamp.intensity=6*up*down;
    }
}

// The light that keeps everybody from him while he kneels and the stone in his breast breaks.
public sealed class RoyalShell : MonoBehaviour
{
    const float Wide=2.1f;
    FloorLight floor;FireWall wall;Transform who;float born,ends=float.MaxValue;
    public static RoyalShell Round(Transform who,Vector3 at,float seconds=0)
    {
        var s=new GameObject("Royal shell").AddComponent<RoyalShell>();s.transform.position=at;s.who=who;s.born=Time.time;if(seconds>0)s.ends=Time.time+seconds;
        s.floor=new FloorLight(s.transform,FloorLight.Form.Round);s.floor.Ink(HazardTone.Azure).Size(Wide);s.wall=new FireWall(s.transform);s.Update();return s;
    }
    public void End()=>ends=Mathf.Min(ends,Time.time+.5f);
    void Update()
    {
        float left=Mathf.Clamp01((ends-Time.time)/.5f)*Mathf.Clamp01((Time.time-born)/.6f);if(Time.time>=ends){Destroy(gameObject);return;}
        if(who)transform.position=who.position;
        floor.Burn(.75f*left,.34f*left).Show();wall.Ring(Wide,Time.time*9,360,.52f*(.5f+.5f*left),.9f*left);
    }
}

// A thread of light drawn into a ring that closes on a place, or springs away from it.
public sealed class RoyalHoop : MonoBehaviour
{
    static readonly Stack<RoyalHoop> spare=new();
    LineRenderer line;MaterialPropertyBlock block;System.Func<Vector3> where;float born,seconds,from,to;
    public static void Run(System.Func<Vector3> where,float from,float to,float seconds)
    {
        RoyalHoop h=null;while(spare.Count>0 && !h)h=spare.Pop();
        if(!h)
        {
            h=new GameObject("Royal hoop").AddComponent<RoyalHoop>();h.block=new();var l=h.line=h.gameObject.AddComponent<LineRenderer>();l.useWorldSpace=false;l.loop=true;l.positionCount=56;l.sharedMaterial=RoyalFire.Thread;l.alignment=LineAlignment.View;l.textureMode=LineTextureMode.Tile;
            l.shadowCastingMode=ShadowCastingMode.Off;l.receiveShadows=false;for(int i=0;i<56;i++){float a=i*Mathf.PI*2/56;l.SetPosition(i,new Vector3(Mathf.Sin(a),0,Mathf.Cos(a)));}
        }
        h.where=where;h.born=Time.time;h.seconds=seconds;h.from=from;h.to=to;h.gameObject.SetActive(true);h.LateUpdate();
    }
    void LateUpdate()
    {
        float u=(Time.time-born)/seconds;if(u>=1){gameObject.SetActive(false);spare.Push(this);return;}
        float r=Mathf.Lerp(from,to,u*u*(3-2*u)),p=Mathf.Min(1,u*6)*(1-Mathf.SmoothStep(0,1,(u-.6f)/.4f));
        transform.position=where();transform.localScale=Vector3.one*r;line.widthMultiplier=.30f;block.SetColor("_BaseColor",new Color(p,p,p,1));line.SetPropertyBlock(block);
    }
}
