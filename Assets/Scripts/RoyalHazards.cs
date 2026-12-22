using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

// What the Sovereign leaves in the hall beyond his own blade: the wave of a landing, the seam of the Thronebreaker,
// crescents in flight, spectral swords, rings of light, the charge of his guard and the breaking floor. Each is a
// short-lived object that shows where it will hurt before it does, hurts each player at most once, and then goes away.
// None are creatures: no health, no targeting, no colliders. Damage is decided on the host only. All are pooled.
// Whoever a hazard belongs to: where its blows come from, what they are called, and who hears that a wave struck.
public interface IHazardOwner { Transform transform {get;} string HazardKind {get;} void Waved(Health who); }
// What it is made of: the King's azure, plain broken stone, or the crimson of a blow no guard will stop.
public enum HazardTone { Azure, Stone, Crimson }
public abstract class RoyalHazard : MonoBehaviour
{
    public static readonly List<RoyalHazard> Live=new();
    public static int Count=>Live.Count;
    // Still able to hurt someone. He starts no second question of the whole hall while one of these is true.
    public abstract bool Armed {get;}
    // Holds ground (blades, knights, panels) rather than passing over it.
    public virtual bool Occupies=>true;
    public static bool Dangerous=>Live.Any(h=>h.Armed);
    protected IHazardOwner king;
    protected bool Owned=>king is UnityEngine.Object o && o;
    protected HazardTone tone;
    protected MonsterStrike strike;
    protected float born;
    protected float Age=>Time.time-born;
    protected HashSet<Health> struck=new();
    HashSet<Health> own;
    public int Hits {get;private set;}
    public int Damage=>strike!=null?strike.damage:0;
    protected virtual void OnEnable()=>Live.Add(this);
    protected virtual void OnDisable()=>Live.Remove(this);
    // ---- The pool: one stack for each kind.
    static readonly Dictionary<Type,Stack<RoyalHazard>> spare=new();
    public static int Built {get;private set;}
    protected static T Rent<T>(IHazardOwner by,MonsterStrike s,Vector3 at,Quaternion turn) where T:RoyalHazard
    {
        T h=null;
        if(spare.TryGetValue(typeof(T),out var stack))while(stack.Count>0 && !h)h=stack.Pop() as T;
        if(!h)
        {
            var o=new GameObject(typeof(T).Name);o.SetActive(false);
            h=o.AddComponent<T>();h.own=h.struck;h.Make();Built++;
        }
        h.transform.SetPositionAndRotation(at,turn);
        h.king=by;h.tone=HazardTone.Azure;h.strike=s;h.born=Time.time;h.Hits=0;h.struck=h.own;h.own.Clear();
        h.gameObject.SetActive(true);
        return h;
    }
    // Builds what it looks like, once.
    protected abstract void Make();
    protected virtual void Rest(){}
    public void Retire()
    {
        if(!this || !gameObject.activeSelf)return;
        Rest();
        gameObject.SetActive(false);
        if(!spare.TryGetValue(GetType(),out var stack))spare[GetType()]=stack=new();
        stack.Push(this);
    }
    public static IEnumerable<Health> Party()
    {
        foreach(var p in FindObjectsByType<PlayerAttack>(FindObjectsSortMode.None))
            if(p.enabled && p.TryGetComponent<Health>(out var h) && !h.IsDead)yield return h;
    }
    protected static bool Host=>!DungeonParty.Guest;
    // Guests draw what the host spawns; only the host's copies can hurt anyone.
    static string F(float v)=>v.ToString("0.###",CultureInfo.InvariantCulture);
    public static void Share(string kind,string id,Vector3 p,params float[] v)
    {
        if(!DungeonParty.Host)return;
        DungeonParty.Spectacle(kind+";"+id+";"+F(p.x)+";"+F(p.y)+";"+F(p.z)+(v.Length>0?";"+string.Join(";",v.Select(F)):""));
    }
    // The encounter is over, or he has lost his footing: nothing left in the hall may hurt anyone.
    public static void ClearAll()
    {
        foreach(var h in Live.ToArray())if(h)h.Retire();
        Live.RemoveAll(h=>!h);
        if(DungeonParty.Host)DungeonParty.Spectacle("clear;;0;0;0");
    }
    public static int Replayed {get;private set;}
    public static void Replay(string spec)
    {
        var s=spec.Split(';');
        float G(int i)=>i<s.Length?float.Parse(s[i],CultureInfo.InvariantCulture):0;
        var p=new Vector3(G(2),G(3),G(4));
        var def=Resources.Load<MonsterDefinition>("Kista/Regent");
        var strike=def?Array.Find(def.attacks,a=>a.id==s[1]):null;
        if(strike==null && s[1].StartsWith("Colossus")){def=Resources.Load<MonsterDefinition>("World/Hollowdeep/Creatures/Colossus");strike=def?Array.Find(def.attacks,a=>a.id==s[1]):null;}
        Replayed++;
        switch(s[0])
        {
            case "crescent":if(strike!=null)AzureCrescent.Fire(null,strike,p,new Vector3(G(5),0,G(6)),G(7),G(8),G(9));break;
            case "blade":if(strike!=null)FallenBlade.Drop(null,strike,p,G(5),G(6));break;
            case "ring":if(strike!=null)CoronationRing.Release(null,strike,p,G(5),G(6),G(7),G(8));break;
            case "echo":if(strike!=null)KnightEcho.Summon(null,strike,p,new Vector3(G(5),0,G(6)),G(7),G(8),G(9),null);break;
            case "erupt":if(strike!=null)ThroneEruption.Mark(null,strike,p,Quaternion.Euler(0,G(5),0),G(6),G(7));break;
            case "landing":LandingMark.Show(null,strike,p,G(5),G(6),G(7),(HazardTone)(int)G(8));break;
            case "shock":if(strike!=null)ShockRing.Spread(null,strike,p,G(5),G(6),null,G(7)>.5f);break;
            case "fracture":if(strike!=null)ThroneFracture.Run(null,strike,p,new Vector3(G(5),0,G(6)),G(7),G(8),(HazardTone)(int)G(9));break;
            case "shell":RoyalShell.Round(null,p,G(5));break;
            case "surge":KistaWorld.RoyalSurge=G(5);break;
            case "clear":foreach(var h in Live.ToArray())if(h)h.Retire();break;
            case "sea":SeaBishop.Replay(s[1],p,G);break;
            case "saint":SaintCandle.Replay(s[1],p,G);break;
        }
    }
    // One hit per player per hazard. Evasion, guards and armour are the target's own business.
    protected bool Hurt(Health h,Vector3 at,Vector3 travel,float push=1)
    {
        if(!Host || !h || h.IsDead || !Owned || !struck.Add(h))return false;
        Hits++;
        h.ReceiveHit(new CombatImpact(king.transform,at,strike.id,king.HazardKind,strike.damage,strike.stagger,strike.push*push,strike,travel));
        return true;
    }
    protected static Vector3 Flat(Vector3 v)=>Vector3.ProjectOnPlane(v,Vector3.up);
    protected static bool Grounded(Health h)
    {
        var motor=h.GetComponent<StarterAssets.FirstPersonController>();
        return !motor || motor.Grounded;
    }
    // Solid ground or masonry between two points; bodies do not count.
    protected static bool Covered(Vector3 from,Vector3 to)
    {
        var way=to-from;
        foreach(var h in Physics.RaycastAll(from,way.normalized,way.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            if(!h.collider.GetComponentInParent<Health>() && !h.collider.GetComponentInParent<CharacterController>())return true;
        return false;
    }
    // Shortest distance between two segments.
    public static float Between(Vector3 p1,Vector3 q1,Vector3 p2,Vector3 q2)
    {
        Vector3 d1=q1-p1,d2=q2-p2,r=p1-p2;
        float a=d1.sqrMagnitude,e=d2.sqrMagnitude,f=Vector3.Dot(d2,r),s=0,t=0;
        if(a>1e-6f)
        {
            float c=Vector3.Dot(d1,r),b=Vector3.Dot(d1,d2),den=a*e-b*b;
            s=den>1e-8f?Mathf.Clamp01((b*f-c*e)/den):0;t=e>1e-6f?(b*s+f)/e:0;
            if(t<0){t=0;s=Mathf.Clamp01(-c/a);}else if(t>1){t=1;s=Mathf.Clamp01((b-c)/a);}
        }
        else if(e>1e-6f)t=Mathf.Clamp01(f/e);
        return Vector3.Distance(p1+d1*s,p2+d2*t);
    }
    // ---- Shared looks: RoyalFire.cs.
    static Material stone;
    protected static Material Stone=>stone?stone:stone=Resources.Load<Material>("Kista/Basalt");
    static readonly int Seed=Shader.PropertyToID("_Seed"),Base=Shader.PropertyToID("_BaseColor");
    static MaterialPropertyBlock block;
    protected static void Strength(Renderer r,float power,int part=0,float seed=.5f){block??=new();block.Clear();block.SetColor(Base,new Color(power,power,power,1));block.SetFloat(Seed,seed);r.SetPropertyBlock(block,part);}
    protected static MeshRenderer Piece(Transform parent,Mesh mesh,Material m,Vector3 at=default,Vector3? scale=null)
    {
        var o=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));o.transform.SetParent(parent,false);
        o.transform.localPosition=at;o.transform.localScale=scale??Vector3.one;
        o.GetComponent<MeshFilter>().sharedMesh=mesh;
        var r=o.GetComponent<MeshRenderer>();r.sharedMaterial=m;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return r;
    }
    protected static LineRenderer Thread(Transform parent,float width)
    {
        var o=new GameObject("Thread");o.transform.SetParent(parent,false);
        var l=o.AddComponent<LineRenderer>();l.useWorldSpace=false;l.widthMultiplier=width;l.sharedMaterial=RoyalFire.Thread;l.alignment=LineAlignment.View;l.textureMode=LineTextureMode.Tile;
        l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;l.receiveShadows=false;return l;
    }
}

// Shapes used by several hazards, each built once.
public static class RoyalShapes
{
    static readonly Dictionary<string,Mesh> made=new();
    static Mesh Get(string name,Action<List<Vector3>,List<int>> build,bool facets=true)
    {
        if(made.TryGetValue(name,out var m) && m)return m;
        var v=new List<Vector3>();var t=new List<int>();build(v,t);
        if(facets){var fv=t.Select(i=>v[i]).ToList();t=Enumerable.Range(0,fv.Count).ToList();v=fv;}
        m=new Mesh{name=name,hideFlags=HideFlags.DontSave};m.SetVertices(v);m.SetTriangles(t,0);m.SetColors(Enumerable.Repeat(Color.black,v.Count).ToList());
        m.SetUVs(0,v.Select(p=>new Vector2(p.x+p.z,p.y+p.z)).ToList());m.RecalculateNormals();m.RecalculateBounds();
        return made[name]=m;
    }
    static void Prism(List<Vector3> v,List<int> t,Vector2[] section,(float y,float sx,float sz,Vector2 off)[] rings)
    {
        int b=v.Count,n=section.Length;
        foreach(var r in rings)foreach(var p in section)v.Add(new(p.x*r.sx+r.off.x,r.y,p.y*r.sz+r.off.y));
        for(int i=0;i<rings.Length-1;i++)for(int k=0;k<n;k++)
        {
            int a=b+i*n+k,c=b+i*n+(k+1)%n;
            t.AddRange(new[]{a,a+n,c,c,a+n,c+n});
        }
        for(int k=1;k<n-1;k++){t.AddRange(new[]{b,b+k,b+k+1});int e=b+(rings.Length-1)*n;t.AddRange(new[]{e,e+k+1,e+k});}
    }
    static readonly Vector2[] diamond={new(1,0),new(0,1),new(-1,0),new(0,-1)};
    // Point down at the origin, 3.2 m to the pommel.
    public static Mesh Sword=>Get("Spectral sword",(v,t)=>
    {
        Prism(v,t,diamond,new[]{(0f,.01f,.01f,default(Vector2)),(.45f,.17f,.05f,default),(2.05f,.23f,.07f,default),(2.12f,.14f,.06f,default)});
        Prism(v,t,diamond,new[]{(2.1f,.62f,.06f,default(Vector2)),(2.2f,.66f,.10f,default),(2.29f,.5f,.06f,default)});
        Prism(v,t,diamond,new[]{(2.27f,.06f,.06f,default(Vector2)),(2.95f,.05f,.05f,default)});
        Prism(v,t,diamond,new[]{(2.93f,.05f,.05f,default(Vector2)),(3.04f,.12f,.10f,default),(3.16f,.03f,.03f,default)});
    });
    // The line a crescent cuts along, from horn to horn: u from -1 to 1. It lies in XZ and travels along +Z, two metres across.
    public static Vector3 Sweep(float u){float a=u*70*Mathf.Deg2Rad;return new Vector3(Mathf.Sin(a)/Mathf.Sin(70*Mathf.Deg2Rad),0,(Mathf.Cos(a)-1)*.75f);}
    // The blade of it: thin at the horns, sharp in front, drawn out behind.
    public static Mesh Crescent=>Get("Crescent",(v,t)=>
    {
        const int n=20;
        for(int i=0;i<=n;i++)
        {
            float u=i/(float)n*2-1,a=u*70*Mathf.Deg2Rad,thick=.060f*(1-u*u)+.003f;
            // Swept back at the ends, like a cut seen from above; the blade of it is upright and thin.
            var c=new Vector3(Mathf.Sin(a)/Mathf.Sin(70*Mathf.Deg2Rad),0,(Mathf.Cos(a)-1)*.75f);
            v.Add(c+Vector3.up*thick);v.Add(c+Vector3.forward*thick*1.3f);v.Add(c-Vector3.up*thick);v.Add(c-Vector3.forward*thick*3.2f);
        }
        for(int i=0;i<n;i++)for(int k=0;k<4;k++){int a=i*4+k,b=i*4+(k+1)%4;t.AddRange(new[]{a,b,a+4,b,b+4,a+4});}
    },false);
    // What it trails: three sheets of fire from its edge backwards, one in its own plane and one leaning to either side, shorter
    // towards the horns. Two metres across; the fire is one metre long.
    static Mesh trail;
    public static Mesh Trail
    {
        get
        {
            if(trail)return trail;
            var v=new List<Vector3>();var uv=new List<Vector2>();var ink=new List<Color>();var t=new List<int>();const int n=40;
            foreach(var (tilt,weight,share) in new[]{(0f,1f,1f),(26f,.70f,.80f),(-26f,.70f,.80f),(11f,.55f,1.15f),(-11f,.55f,1.15f)})
            {
                int k=v.Count;float q=tilt*Mathf.Deg2Rad;
                for(int i=0;i<=n;i++)
                {
                    float u=i/(float)n*2-1,a=u*70*Mathf.Deg2Rad,length=(1-.62f*u*u)*share,left=weight*(1-Mathf.Pow(Mathf.Abs(u),7));
                    var c=new Vector3(Mathf.Sin(a)/Mathf.Sin(70*Mathf.Deg2Rad),0,(Mathf.Cos(a)-1)*.75f);
                    for(int r=0;r<4;r++){float b=r/3f;v.Add(c+new Vector3(u*.10f*b,Mathf.Sin(q)*b,-Mathf.Cos(q)*b)*length);uv.Add(new Vector2(u*1.3f+tilt,b));ink.Add(new Color(left,0,0));}
                }
                for(int i=0;i<n;i++)for(int r=0;r<3;r++){int a=k+i*4+r;t.AddRange(new[]{a,a+1,a+4,a+4,a+1,a+5});}
            }
            trail=new Mesh{name="Crescent trail",hideFlags=HideFlags.DontSave};trail.SetVertices(v);trail.SetUVs(0,uv);trail.SetColors(ink);trail.SetTriangles(t,0);trail.RecalculateBounds();return trail;
        }
    }
    // A broken spike of floor, its foot at the origin.
    public static Mesh Spike(int kind)=>Get("Stone spike "+kind%4,(v,t)=>
    {
        var r=new System.Random(71+kind%4);float J(float a)=>(float)(r.NextDouble()*2-1)*a;
        var five=Enumerable.Range(0,5).Select(i=>new Vector2(Mathf.Cos(i*1.2566f)*(1+J(.25f)),Mathf.Sin(i*1.2566f)*(1+J(.25f)))).ToArray();
        Prism(v,t,five,new[]{(-.4f,.36f,.34f,default(Vector2)),(.35f+J(.1f),.31f,.29f,new(J(.05f),J(.05f))),(.95f+J(.15f),.19f,.17f,new(J(.12f),J(.12f))),(1.5f+J(.2f),.03f,.03f,new(J(.22f),J(.22f)))});
    });
    // Paving broken out of the floor and the litter round its foot (Art/ThroneHall/rubble.py): upright, the worn face forward,
    // the floor at y 0.
    public static Mesh Slab(int kind)=>Broken("Slab "+kind%8);
    public static Mesh Litter(int kind)=>Broken("Litter "+kind%4);
    static Mesh Broken(string name)
    {
        if(made.TryGetValue(name,out var m) && m)return m;
        var file=Resources.Load<TextAsset>("Kista/Sovereign/Slabs");if(!file)return Spike(0);
        var b=file.bytes;int at=0;int Whole(){int v=BitConverter.ToInt32(b,at);at+=4;return v;}
        for(int n=Whole();n>0;n--)
        {
            string own=System.Text.Encoding.ASCII.GetString(b,at,16).TrimEnd('\0');at+=16;int points=Whole(),corners=Whole();var one=new Mesh{name=own,hideFlags=HideFlags.DontSave};
            one.SetVertexBufferParams(points,new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Position),new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Normal),new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Color,UnityEngine.Rendering.VertexAttributeFormat.UNorm8,4));
            one.SetVertexBufferData(b,at,0,points*28);at+=points*28;
            one.SetIndexBufferParams(corners,UnityEngine.Rendering.IndexFormat.UInt16);one.SetIndexBufferData(b,at,0,corners*2);at+=corners*2;
            one.subMeshCount=1;one.SetSubMesh(0,new UnityEngine.Rendering.SubMeshDescriptor(0,corners));one.RecalculateBounds();made[own]=one;
        }
        return made.TryGetValue(name,out m)?m:Spike(0);
    }
    public static Mesh Splinter(int kind)=>Get("Splinter "+kind%4,(v,t)=>
    {
        var r=new System.Random(17+kind%4);float J(float a)=>(float)(r.NextDouble()*2-1)*a;
        Prism(v,t,diamond,new[]{(-1f-J(.3f),.04f,.04f,default(Vector2)),(-.2f+J(.2f),.42f+J(.1f),.26f,new(J(.1f),0)),(1.1f+J(.4f),.03f,.03f,new(J(.2f),J(.1f)))});
    });
}

// A stone of the floor that a blow from below lifts by one edge: it lies in its bed with its worn face up, swings up about the
// far edge, stands, and falls back into its bed.
public struct PavingStone
{
    public Transform t;public Vector3 foot;public Quaternion away;public float lean,size,half,born;
    public static PavingStone Lay(MeshRenderer stone,Vector3 foot,Vector3 outward,float turn,float roll,float lean,float size)
    {
        stone.transform.localScale=Vector3.one*size;
        var p=new PavingStone{t=stone.transform,foot=foot,away=Quaternion.LookRotation(outward)*Quaternion.Euler(0,turn,0)*Quaternion.identity,lean=lean,size=size,half=stone.GetComponent<MeshFilter>().sharedMesh.bounds.max.z,born=Time.time};
        p.roll=roll;p.Swing(0);stone.enabled=true;return p;
    }
    float roll;
    // 0 in the floor, 1 as far up as it goes.
    public void Swing(float up)
    {
        var turn=away*Quaternion.Euler(-Mathf.LerpUnclamped(90,lean,up),0,0)*Quaternion.Euler(0,0,roll);
        t.SetPositionAndRotation(foot-turn*new Vector3(0,0,half*size)-Vector3.up*(.02f*(1-up)),turn);
    }
    // How far up it is so long after the blow, when it stands for so long.
    public static float Up(float after,float stands)
    {
        if(after<.11f){float k=1-after/.11f;return 1-k*k;}
        if(after<stands)return 1+.05f*Mathf.Sin((after-.11f)*38)*Mathf.Exp(-(after-.11f)*11);
        float u=(after-stands)/.42f;return Mathf.Max(0,1-u*u);
    }
}

// Where a leap will come down. Fixed from the moment he leaves the floor; it closes as he falls.
public sealed class LandingMark:RoyalHazard
{
    public override bool Armed=>true;
    public override bool Occupies=>false;
    FloorLight mark;FireWall flames;float reach,wave,wait;
    public float Remaining=>wait-Age;
    public static LandingMark Show(IHazardOwner by,MonsterStrike s,Vector3 at,float reach,float wave,float wait,HazardTone tone=HazardTone.Azure)
    {
        var m=Rent<LandingMark>(by,s,at+Vector3.up*.05f,Quaternion.identity);
        m.reach=reach;m.wave=wave;m.wait=Mathf.Max(.05f,wait);m.tone=tone;
        if(tone==HazardTone.Azure)Share("landing",s!=null?s.id:"",at,reach,wave,wait);
        else Share("landing",s!=null?s.id:"",at,reach,wave,wait,(int)tone);
        m.mark.Ink(tone).Size(reach).Heart(reach*.40f).Second(wave>reach?wave:0,.45f);m.flames.Shown=tone==HazardTone.Azure;
        m.Update();
        return m;
    }
    protected override void Make()
    {
        mark=new FloorLight(transform,FloorLight.Form.Round);flames=new FireWall(transform);
    }
    void Update()
    {
        float u=Mathf.Clamp01(Age/wait);
        mark.Burn(.65f+.65f*u,.20f+.70f*u*u).Closing(Mathf.Lerp(1.9f,.1f,u),.9f).Show();
        if(tone==HazardTone.Azure)flames.Ring(reach,0,360,.20f+.20f*u,.45f+.75f*u);
        // A guest's copy ends by itself.
        if(Age>wait+.05f && !Owned)Retire();
    }
}

// The wave of a landing: a low ring of broken floor and dust that runs outward. It strikes whoever it passes on the
// ground, less the further it has gone; those the blade struck are left alone.
public sealed class ShockRing:RoyalHazard
{
    public override bool Armed=>true;
    public override bool Occupies=>false;
    float radius,start,speed,dust;bool azure;FloorLight ring;FireWall crest;
    public float Radius=>radius;
    public static ShockRing Spread(IHazardOwner by,MonsterStrike s,Vector3 centre,float from,float speed,HashSet<Health> spared,bool azure)
    {
        var r=Rent<ShockRing>(by,s,centre,Quaternion.identity);
        r.radius=r.start=from*.55f;r.speed=speed;r.azure=azure;r.dust=0;
        if(spared!=null)foreach(var h in spared)r.struck.Add(h);
        Share("shock",s.id,centre,from,speed,azure?1:0);
        // In his first life it is only dust and shaken stone (SovereignDust); unbound, the azure runs in it.
        r.ring.Ink(azure?HazardTone.Azure:HazardTone.Stone);r.crest.Shown=azure;r.Draw(1);
        return r;
    }
    protected override void Make(){ring=new FloorLight(transform,FloorLight.Form.Ring);crest=new FireWall(transform);}
    void Draw(float left)
    {
        ring.Size(radius).Burn((azure?1.1f:.40f)*(.35f+.65f*left),(azure?.75f:.34f)*left).Show();
        if(azure)crest.Ring(radius,0,360,.32f+.42f*left,.55f+.85f*left,3.5f);
    }
    void Update()
    {
        float before=radius;radius+=speed*Time.deltaTime;
        float left=1-Mathf.InverseLerp(start,strike.reach,radius);
        Draw(left);
        if(Age>=dust)
        {
            dust=Age+.045f;
            for(int i=0;i<4;i++){var d=Quaternion.Euler(0,UnityEngine.Random.Range(0,360f),0)*Vector3.forward;HuntCue.Burst(transform.position+d*radius+Vector3.up*.08f,new(.52f,.48f,.43f),2,d*1.4f+Vector3.up*.5f);}
            SovereignDust.Wake(transform.position,radius,speed,azure?4:7,azure?new Color(.10f,.36f,.95f):default);
        }
        foreach(var h in Party())
        {
            var way=Flat(h.transform.position-transform.position);float d=way.magnitude;
            if(d<before-.3f || d>radius+.3f || d>strike.reach || !Grounded(h) || Mathf.Abs(h.transform.position.y-transform.position.y)>1f)continue;
            if(Covered(transform.position+Vector3.up*.7f,h.transform.position+Vector3.up*.7f))continue;
            var book=SovereignMoves.Live;
            if(Hurt(h,h.transform.position+Vector3.up*.6f,way,Mathf.Lerp(book.waveNearPush,book.waveFarPush,Mathf.InverseLerp(start,strike.reach,d))))king.Waved(h);
        }
        if(radius>=strike.reach)Retire();
    }
}

// The Thronebreaker's lane: a thin seam of light runs out ahead, and the floor breaks along it a moment behind. It stops at
// masonry, at a drop and at a step too high to run up; crossing its edge is enough to be clear of it.
public sealed class ThroneFracture:RoyalHazard
{
    public override bool Armed=>seam<length || front<length;
    public override bool Occupies=>false;
    const float Pace=.75f;
    readonly List<Vector3> path=new();
    readonly List<(Transform t,float at)> spikes=new();
    FloorLight line;readonly List<MeshRenderer> stones=new(),litter=new();readonly List<PavingStone> beds=new();readonly List<(Transform t,float at,float y)> strewn=new();FireWall flames;Light lamp;
    float seam,front,length,speed,lead,gone;int broken,lit,settled;bool paved,flat,torn;float middle;Vector3 heading;RoyalVoice rip;
    public float Length=>length;
    public float Seam=>seam;
    public float Front=>front;
    public Vector3 Heading=>heading;
    public Vector3 Origin=>transform.position;
    public static ThroneFracture Run(IHazardOwner by,MonsterStrike s,Vector3 origin,Vector3 heading,float speed,float lead,HazardTone tone=HazardTone.Azure)
    {
        heading=Flat(heading).normalized;
        var f=Rent<ThroneFracture>(by,s,origin,Quaternion.LookRotation(heading));
        f.speed=speed;f.lead=lead;f.heading=heading;f.seam=f.front=0;f.broken=f.lit=f.settled=0;f.gone=0;f.tone=tone;f.torn=false;f.rip=default;
        f.line.Ink(tone).Runs(speed*.5f);
        // What breaks is the floor they stand on: the paving of the hall for the king, rough rock for the Colossus.
        bool paved=tone==HazardTone.Azure;
        if(f.paved!=paved){f.paved=paved;for(int i=0;i<f.stones.Count;i++){f.stones[i].GetComponent<MeshFilter>().sharedMesh=paved?RoyalShapes.Slab(i):RoyalShapes.Spike(i);f.stones[i].sharedMaterial=paved?RoyalFire.Rubble:Stone;}}
        if(paved && f.litter.Count==0)f.Furnish();
        if(tone==HazardTone.Azure)Share("fracture",s.id,origin,heading.x,heading.z,speed,lead);
        else Share("fracture",s.id,origin,heading.x,heading.z,speed,lead,(int)tone);
        f.Survey();
        if(f.flames!=null){f.flames.Shown=false;f.lamp.enabled=false;}
        return f;
    }
    // Follows the floor out from the sword until there is none to follow.
    void Survey()
    {
        path.Clear();path.Add(transform.position);
        for(float d=Pace;d<=strike.reach+.01f;d+=Pace)
        {
            var last=path[^1];
            if(!NavMesh.SamplePosition(transform.position+heading*d+Vector3.up*(last.y-transform.position.y),out var g,.6f,NavMesh.AllAreas))break;
            if(Flat(g.position-(transform.position+heading*d)).magnitude>.35f || Mathf.Abs(g.position.y-last.y)>.42f)break;
            if(Covered(last+Vector3.up*.55f,g.position+Vector3.up*.55f))break;
            path.Add(g.position);
        }
        length=(path.Count-1)*Pace;
        float low=path.Min(p=>p.y),high=path.Max(p=>p.y);middle=(low+high)*.5f-transform.position.y;flat=high-low<.12f;line.Level(flat).Tall(flat?1.2f:(high-low)*.5f+.42f);
    }
    protected override void Make()
    {
        line=new FloorLight(transform,FloorLight.Form.Seam);line.Thick(1.25f);
        for(int i=0;i<40;i++){var r=Piece(transform,RoyalShapes.Spike(i),Stone);r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;r.enabled=false;stones.Add(r);}
    }
    // What only the hall's floor has: litter, and the fire that runs along the break with the front of the blow.
    void Furnish()
    {
        for(int i=0;i<16;i++){var r=Piece(transform,RoyalShapes.Litter(i),RoyalFire.Rubble);r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;r.enabled=false;litter.Add(r);}
        flames=new FireWall(transform);lamp=new GameObject("Break light").AddComponent<Light>();lamp.transform.SetParent(transform,false);lamp.type=LightType.Point;lamp.color=RoyalFire.Azure;lamp.range=5.5f;lamp.shadows=LightShadows.None;
    }
    protected override void Rest()
    {
        foreach(var s in stones)s.enabled=false;foreach(var s in litter)s.enabled=false;spikes.Clear();beds.Clear();strewn.Clear();
        if(flames!=null){flames.Shown=false;lamp.enabled=false;}
        rip.Leave(.25f);
    }
    Vector3 At(float d)
    {
        if(path.Count<2)return transform.position;
        float u=Mathf.Clamp(d/Pace,0,path.Count-1);int i=Mathf.Min((int)u,path.Count-2);
        return Vector3.Lerp(path[i],path[i+1],u-i);
    }
    void Update()
    {
        seam=Mathf.Min(length,Age*speed);
        var side=Vector3.Cross(Vector3.up,heading);
        // A break in the stone with light in it, that runs out ahead of him; what it splits off on either side glows for a moment.
        float glow=front>=length?Mathf.Clamp01(1-gone/.8f):1;line.Size(.014f,Mathf.Max(.05f,seam*.5f)).At(new Vector3(0,middle,seam*.5f)).Burn(1.5f*glow,0).Cracked(1,.55f*glow).Show();
        while(lit*Pace<seam){HuntCue.Burst(At(lit*Pace)+Vector3.up*.05f,new(.6f,.62f,.62f),3,Vector3.up*.6f);lit++;}
        float before=front;front=Mathf.Clamp((Age-lead)*speed,0,length);
        // The hall floor tears from end to end, and the tear is heard where it has come to.
        if(paved && Age>=lead && length>0){if(!torn){torn=true;rip=RoyalVoice.Say("KingShatter",At(0),1,Bus.Attacks,16);}rip.At(At(front));}
        while(broken<length/Pace*1.6f && broken*Pace/1.6f<front)
        {
            float d=broken*Pace/1.6f;var at=At(d);
            if(broken%5==0 && !paved)AudioCuePlayer.Play("Break",at,Bus.Attacks,.75f);
            else if(paved && broken%5==4)RoyalVoice.Say("KingSlab",at,.5f,Bus.Attacks,45,.06f);
            if(broken<stones.Count)
            {
                var s=stones[broken];s.enabled=true;
                float lean=(broken%2==0?1:-1);
                if(paved)
                {
                    // The paving on either side is lifted at the break and stands against its neighbour across it.
                    float N(float at,float row)=>Mathf.Clamp01(Mathf.PerlinNoise(at,row)*1.5f-.25f);
                    beds.Add(PavingStone.Lay(s,at+side*(lean*(.40f+.24f*N(broken*.7f,2)))+heading*(.22f*(N(broken*1.9f,8)-.5f)),side*lean,(N(broken*1.3f,5)-.5f)*62,(N(broken*1.7f,3)-.5f)*26,Mathf.Lerp(12,40,N(broken*2.3f,9)),.70f+.40f*N(broken*.9f,7)));
                    if(broken%2==0 && broken/2<litter.Count)
                    {
                        var l=litter[broken/2];l.enabled=true;l.transform.SetPositionAndRotation(at+side*(.5f*(N(broken*.37f,4)-.5f)),Quaternion.Euler(0,broken*97,0));l.transform.localScale=Vector3.one*(.85f+.35f*N(broken*.61f,6));
                        strewn.Add((l.transform,Time.time,at.y));
                    }
                }
                else
                {
                s.transform.SetPositionAndRotation(at+side*(lean*(.18f+.4f*Mathf.PerlinNoise(broken*.7f,2)))-Vector3.up*1.2f,Quaternion.LookRotation(heading)*Quaternion.Euler(12,broken*67,-lean*24));
                s.transform.localScale=Vector3.one*(.72f+.35f*Mathf.PerlinNoise(broken*.9f,7));
                spikes.Add((s.transform,Time.time));
                }
            }
            HuntCue.Burst(at+Vector3.up*.2f,new(.52f,.48f,.43f),4,Vector3.up*1.4f);
            broken++;
        }
        for(int i=0;i<spikes.Count;i++)
        {
            float t=Time.time-spikes[i].at;
            float up=t<.09f?t/.09f:t<.75f?1:Mathf.Max(0,1-(t-.75f)/.5f);
            var p=spikes[i].t.position;p.y=At(i*Pace/1.6f).y-1.2f+1.2f*up;spikes[i].t.position=p;
        }
        foreach(var b in beds)b.Swing(PavingStone.Up(Time.time-b.born,.80f));
        // Every tenth stone is heard as it falls back.
        if(settled<beds.Count && Time.time-beds[settled].born>=.86f){RoyalVoice.Say("KingSettle",beds[settled].foot,.4f,Bus.Attacks,90);settled+=10;}
        foreach(var (t,at,y) in strewn)
        {
            // Thrown up a hand's breadth, down again, and in the end taken in by the dust.
            float since=Time.time-at,hop=since<.30f?.62f*(since/.30f)*(1-since/.30f):0,sink=Mathf.Clamp01((since-.95f)/.5f);var p=t.position;p.y=y-.12f*Mathf.Clamp01(1-since/.05f)+hop-.32f*sink*sink;t.position=p;
        }
        if(paved && flames!=null)
        {
            bool runs=flat && front>.2f && glow>0;flames.Shown=lamp.enabled=runs;
            if(runs){float lift=At(front).y-transform.position.y;flames.Along(new Vector3(0,lift,Mathf.Max(0,front-3.4f)),new Vector3(0,lift,front),.62f*(.4f+.6f*glow),1.1f*glow);lamp.transform.localPosition=new Vector3(0,lift+.4f,front-.5f);lamp.intensity=5*glow*glow;}
        }
        if(front>before)
            foreach(var h in Party())
            {
                var local=Quaternion.Inverse(Quaternion.LookRotation(heading))*(h.transform.position-transform.position);
                if(local.z<before-.45f || local.z>front+.35f || Mathf.Abs(local.x)>strike.radius+.3f || Mathf.Abs(h.transform.position.y-At(local.z).y)>1.1f)continue;
                Hurt(h,h.transform.position+Vector3.up,heading+Vector3.up);
            }
        if(front>=length && Age>lead){gone+=Time.deltaTime;if(gone>1.5f)Retire();}
    }
}

// Azure Judgment: a crescent of light that leaves the blade, travels in a straight line and breaks on stone. The level one
// is guarded or stepped around, the low one is jumped, the slanted one covers a narrower lane.
public sealed class AzureCrescent:RoyalHazard
{
    public override bool Armed=>true;
    public override bool Occupies=>false;
    Vector3 heading;float speed,travelled;MeshRenderer core,wake;LineRenderer edge;Light glow;RoyalVoice hum;
    public static AzureCrescent Fire(KistaSovereign by,MonsterStrike s,Vector3 origin,Vector3 dir,float height,float roll,float speed)
    {
        dir=Flat(dir).normalized;
        var c=Rent<AzureCrescent>(by,s,origin+Vector3.up*height,Quaternion.LookRotation(dir)*Quaternion.Euler(0,0,roll));
        c.heading=dir;c.speed=speed;c.travelled=0;
        bool low=s.id=="WaveLow";c.core.transform.localScale=new(s.radius,low?1.5f:1,1.1f);c.wake.transform.localScale=new(s.radius*1.03f,low?1.5f:1.15f,1.6f);c.edge.transform.localScale=new(s.radius,1,1.1f);
        Share("crescent",s.id,origin,dir.x,dir.z,height,roll,speed);
        c.hum=RoyalVoice.Say("KingCrescent",c.transform.position,.9f,Bus.Attacks,22);
        return c;
    }
    protected override void Rest()=>hum.Leave(.25f);
    protected override void Make()
    {
        core=Piece(transform,RoyalShapes.Crescent,RoyalFire.Sickle);
        edge=Thread(transform,.17f);edge.positionCount=33;edge.widthCurve=new AnimationCurve(new Keyframe(0,.05f),new Keyframe(.5f,1),new Keyframe(1,.05f));for(int i=0;i<33;i++){float u=i/16f-1;edge.SetPosition(i,RoyalShapes.Sweep(u)+Vector3.forward*(.06f*(1-u*u)));}
        wake=Piece(transform,RoyalShapes.Trail,RoyalFire.Wall,Vector3.back*.015f);Strength(wake,1.35f,0,UnityEngine.Random.value);
        glow=new GameObject("Glow").AddComponent<Light>();glow.transform.SetParent(transform,false);glow.type=LightType.Point;glow.color=new(.35f,.7f,1);glow.range=5;glow.intensity=2.6f;glow.shadows=LightShadows.None;
    }
    void Update()
    {
        float step=speed*Time.deltaTime;
        var from=transform.position;
        foreach(var wall in Physics.SphereCastAll(from,.12f,heading,step+.25f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
        {
            if(wall.collider.GetComponentInParent<Health>() || wall.collider.GetComponentInParent<CharacterController>())continue;
            var at=wall.distance>0?wall.point:from;
            HuntCue.Burst(at,new(.4f,.75f,1),12,wall.normal);RoyalPyre.Rise(at+wall.normal*.25f-Vector3.up*.35f,1.7f,1.7f,.55f);
            RoyalVoice.Say("KingMark",at,.6f,Bus.Attacks,40);
            Retire();return;
        }
        transform.position+=heading*step;travelled+=step;hum.At(transform.position);
        var half=new Vector2(strike.radius,.24f);
        foreach(var h in Party())
        {
            // The body as a line from shin to crown, against the crescent's own flat shape.
            var turn=Quaternion.Inverse(transform.rotation);var mid=from+heading*step*.5f;
            Vector3 low=turn*(h.transform.position+Vector3.up*.08f-mid),high=turn*(h.transform.position+Vector3.up*1.65f-mid);
            bool met=false;
            for(int i=0;i<=6 && !met;i++)
            {
                var p=Vector3.Lerp(low,high,i/6f);
                float swept=(Mathf.Cos(Mathf.Asin(Mathf.Clamp(p.x/half.x*.94f,-1,1)))-1)*.8f;
                met=Mathf.Abs(p.x)<half.x+.18f && Mathf.Abs(p.y)<half.y+.12f && Mathf.Abs(p.z-swept)<step*.5f+.34f;
            }
            if(met)Hurt(h,h.transform.position+Vector3.up,Quaternion.Euler(0,90,0)*heading+Vector3.up*(strike.id=="WaveRise"?.9f:0));
        }
        if(travelled>=strike.reach){RoyalPyre.Rise(transform.position-Vector3.up*.3f,1.5f,1.1f,.45f);Retire();}
    }
}

// Blades of the Fallen: a sword hangs point down over a diamond on the floor, comes down on its turn, and stands a while.
public sealed class FallenBlade:RoyalHazard
{
    public override bool Armed=>Age<delay+linger;
    const float High=3.4f,Dissolve=.7f;
    static readonly int Shown=Shader.PropertyToID("_Shown");static MaterialPropertyBlock look;
    float fallen,seed;bool burns;
    // It forms from the hilt to the point, and burns away in flakes.
    void Show(float formed,float gone,float level)
    {
        look??=new();look.Clear();look.SetVector(Shown,new Vector4(formed,gone,3.3f,1));steel.SetPropertyBlock(look,0);
        if(burns)Strength(steel,level*level*(landed?.75f:.95f),1,seed);
    }
    RoyalVoice gathering;bool gathers,falls;
    float delay,linger,tick;bool landed;Transform sword;MeshRenderer steel;LineRenderer streak;FloorLight mark;FireWall flames;Light glow;readonly Vector3[] corners=new Vector3[4];
    public bool Landed=>landed;
    public float Delay=>delay;
    public static FallenBlade Drop(KistaSovereign by,MonsterStrike s,Vector3 at,float delay,float linger)
    {
        var b=Rent<FallenBlade>(by,s,at,Quaternion.identity);
        b.delay=delay;b.linger=linger;b.landed=b.gathers=b.falls=false;b.tick=0;b.gathering=default;
        Share("blade",s.id,at,delay,linger);
        float r=s.reach*1.18f;b.corners[0]=Vector3.forward*r;b.corners[1]=Vector3.right*r;b.corners[2]=Vector3.back*r;b.corners[3]=Vector3.left*r;
        b.mark.Size(r).Closing(2,.9f).Cracked(0,0);b.flames.Shown=true;b.streak.enabled=false;b.sword.gameObject.SetActive(true);
        b.Update();
        return b;
    }
    protected override void Make()
    {
        mark=new FloorLight(transform,FloorLight.Form.Lozenge);mark.Ink(HazardTone.Azure);flames=new FireWall(transform);
        sword=new GameObject("Spectral sword").transform;sword.SetParent(transform,false);
        // His own sword, or, where that is missing, a plain one.
        burns=RoyalFire.Phantom;seed=UnityEngine.Random.value;
        steel=Piece(sword,burns?RoyalFire.Phantom:RoyalShapes.Sword,RoyalFire.Spectre);if(burns)steel.sharedMaterials=new[]{RoyalFire.Spectre,RoyalFire.Blade};
        streak=Thread(sword,1);streak.widthCurve=new AnimationCurve(new Keyframe(0,.30f),new Keyframe(.35f,.75f),new Keyframe(1,0));streak.positionCount=6;for(int i=0;i<6;i++)streak.SetPosition(i,Vector3.up*(.4f+i*1.15f));
        glow=new GameObject("Blade light").AddComponent<Light>();glow.transform.SetParent(sword,false);glow.transform.localPosition=Vector3.up*1.2f;
        glow.type=LightType.Point;glow.color=new Color(.4f,.75f,1);glow.range=4;glow.shadows=LightShadows.None;
    }
    void Update()
    {
        // Heard as it draws together, whole just before its turn comes, and then as it falls.
        if(!gathers && Age>=delay-1.3f){gathers=true;gathering=RoyalVoice.Say("KingForm",transform.position+Vector3.up*2.4f,.5f,Bus.Attacks,60);}
        if(!falls && Age>=delay-.16f){falls=true;RoyalVoice.Say("KingFall",transform.position,.9f,Bus.Attacks,28);}
        float show=Mathf.Clamp01(Age/.3f),gone=Mathf.Clamp01((Age-delay-linger)/Dissolve),level=show*(1-gone);
        Show(show,gone,level);glow.intensity=2.6f*level;
        if(!landed)
        {
            float u=Mathf.Clamp01(Age/delay),fall=Mathf.Clamp01((Age-delay+.16f)/.16f);
            mark.Burn(.7f+.6f*u,.22f+.85f*u*u).Closing(Mathf.Lerp(1.7f,.1f,u),.9f).Show();flames.Round(corners,.16f+.16f*u,.45f+.7f*u);
            if(fall>0 && !streak.enabled){streak.enabled=true;Strength(streak,.9f);}
            // Its turn is coming: it lifts a little, then falls.
            float lift=High+.5f*Mathf.SmoothStep(0,1,(Age-delay+.6f)/.4f);
            sword.localPosition=Vector3.up*(lift*(1-fall*fall)-.25f*fall);
            sword.localRotation=Quaternion.Euler(0,45+Age*22*(1-fall),0);
            if(Age<delay)return;
            landed=true;tick=Age+.55f;
            flames.Shown=false;fallen=Time.time;
            HuntCue.Burst(transform.position+Vector3.up*.2f,new(.4f,.75f,1),12,Vector3.up);RoyalBloom.Run(transform.position+Vector3.up*.03f,.2f,strike.reach*1.2f,.5f,.85f,1.1f);SovereignDust.Stir(transform.position,7,1.1f);
            foreach(var h in Party())
                if(Flat(h.transform.position-transform.position).magnitude<strike.reach && Mathf.Abs(h.transform.position.y-transform.position.y)<1.6f)
                    Hurt(h,h.transform.position+Vector3.up,Vector3.down);
            return;
        }
        // The floor is cracked where it stands, and lit from below as long as it does.
        float since=Time.time-fallen;mark.Burn(0,0).Closing(1,0).Cracked(Mathf.Clamp01(.35f+since*4),(1-gone)*(.45f+1.1f*Mathf.Exp(-since*3.5f))).Show();
        if(streak.enabled){float trace=1-since/.28f;if(trace<=0)streak.enabled=false;else Strength(streak,.9f*trace*trace);}
        // Standing: whoever walks into the blade itself is stung, only while it is still whole.
        if(gone<=0 && Age>=tick && Host && Owned)
        {
            tick=Age+.7f;
            foreach(var h in Party())
                if(Flat(h.transform.position-transform.position).magnitude<.6f && Mathf.Abs(h.transform.position.y-transform.position.y)<1.6f)
                    h.ReceiveHit(new CombatImpact(king.transform,h.transform.position+Vector3.up,strike.id,"Sovereign",5,0,1.5f,strike,Vector3.zero));
        }
        if(gone>=1)Retire();
    }
    protected override void Rest(){if(!landed)gathering.Leave(.2f);}
}

// The Final Coronation: a ring of light that runs out across the floor with one break in it, over a lit sector that shows
// where the break will pass.
public sealed class CoronationRing:RoyalHazard
{
    public override bool Armed=>true;
    public override bool Occupies=>false;
    float delay,radius,speed,gapAt,gapWidth;FloorLight ring,way;FireWall wall;RoyalVoice hum;bool rung;
    public float Radius=>radius;
    public float GapAt=>gapAt;
    public float GapWidth=>gapWidth;
    public bool Released=>Age>=delay;
    public Vector3 Centre=>transform.position-Vector3.up*.3f;
    public static CoronationRing Release(KistaSovereign by,MonsterStrike s,Vector3 centre,float delay,float gapAt,float gapWidth,float speed)
    {
        var r=Rent<CoronationRing>(by,s,centre+Vector3.up*.3f,Quaternion.identity);
        r.delay=delay;r.gapAt=gapAt;r.gapWidth=gapWidth;r.speed=speed;r.radius=.8f;r.rung=false;r.hum=default;
        Share("ring",s.id,centre,delay,gapAt,gapWidth,speed);
        r.ring.Shown=r.wall.Shown=r.way.Shown=false;r.ring.Gap(gapAt,gapWidth);r.way.Size(1.4f,Mathf.Min(s.reach,15)).Gap(gapAt,gapWidth);
        return r;
    }
    protected override void Make()
    {
        ring=new FloorLight(transform,FloorLight.Form.Ring,-.3f);way=new FloorLight(transform,FloorLight.Form.WayOut,-.3f);ring.Ink(HazardTone.Azure);way.Ink(HazardTone.Azure);wall=new FireWall(transform);wall.Place.localPosition=Vector3.down*.3f;
    }
    Vector3 Nearest()
    {
        var ear=Camera.main;var way=ear?Flat(ear.transform.position-transform.position):Vector3.forward;
        return transform.position+Vector3.up*.4f+(way.sqrMagnitude>.01f?way.normalized:Vector3.forward)*radius;
    }
    protected override void Rest()=>hum.Leave(.3f);
    public bool InGap(Vector3 point)
    {
        var d=Flat(point-transform.position);
        return Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,gapAt))<gapWidth*.5f;
    }
    void Update()
    {
        // Its open way lights up on the floor a second before the ring goes out, and stays until it has passed.
        float show=Mathf.Clamp01((Age-delay+1.1f)/.35f)*Mathf.Clamp01((strike.reach-radius)/3);
        way.Shown=show>0;if(show>0)way.Burn(show*.9f,.26f*show).Show();
        if(Age<delay)return;
        ring.Shown=wall.Shown=true;
        float before=radius;radius+=speed*Time.deltaTime;
        // It comes at whoever listens: heard from the nearest of it.
        if(!rung){rung=true;hum=RoyalVoice.Say("KingRing",Nearest(),1,Bus.Attacks,18);}hum.At(Nearest());
        ring.Size(radius).Burn(1.3f,.85f).Show();wall.Ring(radius,gapAt+gapWidth*.5f,360-gapWidth,.78f,1.45f,6);
        foreach(var h in Party())
        {
            float d=Flat(h.transform.position-transform.position).magnitude;
            // It hurts as its line passes the body, once: short enough for a dodge's protection to cover, and never wider
            // than what is drawn. A jump that clears it clears it.
            if(d>before-.3f && d<=radius+.3f && !InGap(h.transform.position) && h.transform.position.y-Centre.y<.55f && h.transform.position.y-Centre.y>-1.6f)
                Hurt(h,h.transform.position+Vector3.up,Flat(h.transform.position-transform.position).normalized);
        }
        if(radius>=strike.reach)Retire();
    }
}

// Echoes of Kista: one of his dead guard takes a place at the side of the hall, lowers a lance along two pale lines, and
// charges once down the lane between them. The pair share one count of who they have struck.
public sealed class KnightEcho:RoyalHazard
{
    public override bool Armed=>Age<wait+length/speed;
    float wait,speed,length,run;Vector3 heading;RoyalShade knight;FloorLight lane;FireWall flames;readonly Vector3[] corners=new Vector3[4];bool heard;RoyalVoice ranks;
    public Vector3 Heading=>heading;
    public float Length=>length;
    public bool Charging=>Age>=wait;
    public Vector3 Where=>transform.position+heading*run;
    // The longest clear run through a point along a direction: where it starts, and how far it goes.
    public static (Vector3 from,Vector3 heading,float length) Lane(Vector3 through,Vector3 way,float most)
    {
        way=Flat(way).normalized;
        Vector3 End(Vector3 d){var to=through+d*most*.5f;return NavMesh.Raycast(through,to,out var edge,NavMesh.AllAreas)?edge.position-d*.6f:to;}
        if(!NavMesh.SamplePosition(through,out var g,1.5f,NavMesh.AllAreas))return (through,way,0);
        through=g.position;
        Vector3 a=End(-way),b=End(way);
        return (a,way,Mathf.Max(0,Vector3.Dot(b-a,way)));
    }
    public static KnightEcho Summon(KistaSovereign by,MonsterStrike s,Vector3 from,Vector3 heading,float length,float wait,float speed,HashSet<Health> shared)
    {
        var e=Rent<KnightEcho>(by,s,from,Quaternion.LookRotation(heading));
        e.heading=heading;e.length=length;e.wait=wait;e.speed=speed;e.run=0;e.heard=false;e.ranks=default;
        if(shared!=null)e.struck=shared;
        Share("echo",s.id,from,heading.x,heading.z,length,wait,speed);
        e.knight=RoyalShade.Stand(true,from,Quaternion.LookRotation(heading),.35f,2.2f);
        e.lane.Size(s.radius,length*.5f).At(Vector3.forward*length*.5f);
        float r=s.radius;e.corners[0]=new(-r,0,0);e.corners[1]=new(-r,0,length);e.corners[2]=new(r,0,length);e.corners[3]=new(r,0,0);
        RoyalPyre.Rise(from,1.7f,3.3f,.95f);RoyalVoice.Say("KingMark",from,.45f,Bus.Attacks,45);
        return e;
    }
    protected override void Make()
    {
        lane=new FloorLight(transform,FloorLight.Form.Straight);lane.Ink(HazardTone.Azure);flames=new FireWall(transform);
    }
    protected override void Rest(){if(knight)knight.Fade(.4f);knight=null;if(Age<wait+length/speed)ranks.Leave(.25f);}
    // Hooves and mail that come up, pass and are gone: loudest as he goes by whoever listens.
    void Pass()
    {
        if(heard)return;
        var ear=Camera.main;float along=ear?Mathf.Clamp(Vector3.Dot(ear.transform.position-transform.position,heading),length*.2f,length):length*.5f;
        if(Age<wait+along/speed-RoyalVoice.Lead("KingRanks"))return;
        heard=true;ranks=RoyalVoice.Say("KingRanks",transform.position+heading*along+Vector3.up,.9f,Bus.Attacks,24);
    }
    void Update()
    {
        Pass();
        float u=Mathf.Clamp01(Age/wait),over=Mathf.Clamp01((Age-wait)*speed/length);
        lane.Runs(1.5f+5*u*u).Burn((.6f+.4f*u)*(1-over*.7f),(.22f+.85f*u*u)*(1-over)).Show();flames.Round(corners,.14f+.16f*u,(.4f+.7f*u)*(1-over));
        if(Age<wait){if(knight)knight.Pose("LanceReady",u);return;}
        float before=run;run=Mathf.Min(length,(Age-wait)*speed);
        var at=transform.position+heading*run;
        if(NavMesh.SamplePosition(at,out var g,.8f,NavMesh.AllAreas))at.y=g.position.y;
        if(knight){knight.transform.position=at;knight.Play("LanceCharge",speed/(8*.62f)*.62f);}
        // The lance goes before him: what is struck is the lane from his breast to its point.
        foreach(var h in Party())
        {
            var local=Quaternion.Inverse(transform.rotation)*(h.transform.position-transform.position);
            if(local.z>before-.3f && local.z<Mathf.Min(length,run+1.9f)+.2f && Mathf.Abs(local.x)<strike.radius+.2f && Mathf.Abs(h.transform.position.y-at.y)<1.8f)
                Hurt(h,h.transform.position+Vector3.up,heading);
        }
        if(run>=length)Retire();
    }
}

// Shattered Throne: a marked panel of the floor that splits upward on its turn, stands broken for a breath and sinks back.
// The stones have no colliders: the floor is never closed off and never changed.
public sealed class ThroneEruption:RoyalHazard
{
    public override bool Armed=>Age<delay+.2f;
    float delay,stand;bool burst,rises,fell;FloorLight panel;FireWall flames;readonly List<MeshRenderer> stones=new(),litter=new();readonly List<PavingStone> beds=new();readonly Vector3[] corners=new Vector3[4];
    public bool Erupted=>burst;
    public float Delay=>delay;
    public static ThroneEruption Mark(KistaSovereign by,MonsterStrike s,Vector3 at,Quaternion turn,float delay,float stand)
    {
        var e=Rent<ThroneEruption>(by,s,at,turn);
        e.delay=delay;e.stand=stand;e.burst=e.rises=e.fell=false;
        Share("erupt",s.id,at,turn.eulerAngles.y,delay,stand);
        float r=s.reach;e.corners[0]=new(-r,0,-r);e.corners[1]=new(-r,0,r);e.corners[2]=new(r,0,r);e.corners[3]=new(r,0,-r);e.panel.Size(r);e.flames.Shown=true;
        foreach(var x in e.stones)x.enabled=false;foreach(var x in e.litter)x.enabled=false;e.beds.Clear();
        // The marks appear together: two of them are heard for all.
        if(delay<SovereignMoves.Live.panelWarning+SovereignMoves.Live.panelGap*1.5f)RoyalVoice.Say("KingMark",at,.3f,Bus.Attacks,60);
        e.Update();
        return e;
    }
    protected override void Make()
    {
        panel=new FloorLight(transform,FloorLight.Form.Straight);panel.Ink(HazardTone.Azure);flames=new FireWall(transform);
        for(int i=0;i<9;i++){var s=Piece(transform,RoyalShapes.Slab(i),RoyalFire.Rubble);s.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;stones.Add(s);}
        for(int i=0;i<4;i++){var s=Piece(transform,RoyalShapes.Litter(i),RoyalFire.Rubble);s.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;litter.Add(s);}
    }
    void Update()
    {
        float u=Mathf.Clamp01(Age/delay),after=Age-delay;
        if(!rises && after>=-RoyalVoice.Lead("KingSlab")){rises=true;RoyalVoice.Say("KingSlab",transform.position,.9f,Bus.Attacks,26);}
        if(!fell && after>=stand+.07f){fell=true;RoyalVoice.Say("KingSettle",transform.position,.4f,Bus.Attacks,90);}
        float glow=burst?Mathf.Clamp01(1-after/stand):.3f+.7f*u*u;
        // Before: the light gathers in the panel and works its way out through the stone. After: it dies in the breaks.
        if(burst)panel.Burn(.55f*glow,.40f*glow).Closing(1,0).Cracked(1,1.1f*glow).Show();
        else{panel.Burn(.7f+.6f*u,.16f+.75f*u*u).Closing(Mathf.Lerp(.05f,1,u),.8f).Cracked(Mathf.InverseLerp(.25f,1,u),.30f+.9f*u).Show();flames.Round(corners,.15f+.15f*u,.4f+.7f*u);}
        if(!burst && Age>=delay)
        {
            burst=true;flames.Shown=false;
            HuntCue.Burst(transform.position+Vector3.up*.3f,new(.55f,.52f,.48f),18,Vector3.up*1.5f);
            RoyalPyre.Rise(transform.position,strike.reach*2.1f,3.6f,.85f);SovereignDust.Stir(transform.position,12,1.8f);
            for(int i=0;i<stones.Count;i++)
            {
                // Lifted at the middle, where the light breaks through: they stand round it like a broken crown.
                float a=i*45+UnityEngine.Random.Range(-14f,14f),r=i==0?.25f:strike.reach*UnityEngine.Random.Range(.52f,.90f);
                var d=transform.rotation*Quaternion.Euler(0,a,0)*Vector3.forward;
                beds.Add(PavingStone.Lay(stones[i],transform.position+d*r,d,UnityEngine.Random.Range(-24f,24f),UnityEngine.Random.Range(-14f,14f),UnityEngine.Random.Range(8f,38f),UnityEngine.Random.Range(.78f,1.15f)));
            }
            for(int i=0;i<litter.Count;i++)
            {
                litter[i].enabled=true;litter[i].transform.localRotation=Quaternion.Euler(0,i*90+UnityEngine.Random.Range(-30f,30f),0);litter[i].transform.localPosition=Quaternion.Euler(0,i*90,0)*Vector3.forward*(strike.reach*.52f);litter[i].transform.localScale=Vector3.one*UnityEngine.Random.Range(.9f,1.25f);
            }
            foreach(var h in Party())
            {
                var local=Quaternion.Inverse(transform.rotation)*(h.transform.position-transform.position);
                if(Mathf.Abs(local.x)<strike.reach && Mathf.Abs(local.z)<strike.reach && Mathf.Abs(local.y)<1.6f)Hurt(h,h.transform.position+Vector3.up,Vector3.up);
            }
        }
        if(!burst)return;
        foreach(var b in beds)b.Swing(PavingStone.Up(after,stand));
        float hop=after<.34f?.8f*(after/.34f)*(1-after/.34f):0,sink=Mathf.Clamp01((after-stand)/.45f);
        foreach(var s in litter){var p=s.transform.localPosition;p.y=-.12f*Mathf.Clamp01(1-after/.05f)+hop-.32f*sink*sink;s.transform.localPosition=p;}
        if(after>stand+.5f)Retire();
    }
}
