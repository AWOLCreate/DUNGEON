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
            case "shell":{var z=SpellVisual.Zone(p+Vector3.up*.03f,new Color(.09f,.22f,.42f),2.1f);if(z)Destroy(z.gameObject,G(5));break;}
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
    // ---- Shared looks. Bright: hot azure light. Veil: soft light that can be seen through. Stone: the hall's own floor.
    static Material stone;
    protected static Material Bright=>SovereignLight.Bright;
    protected static Material Veil=>SovereignLight.Veil;
    protected static Material Stone=>stone?stone:stone=Resources.Load<Material>("Kista/Basalt")??Bright;
    static readonly int Base=Shader.PropertyToID("_BaseColor");
    static MaterialPropertyBlock block;
    protected static void Tint(Renderer r,Color c){block??=new();block.Clear();block.SetColor(Base,c);r.SetPropertyBlock(block);}
    protected static MeshRenderer Piece(Transform parent,Mesh mesh,Material m,Vector3 at=default,Vector3? scale=null)
    {
        var o=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));o.transform.SetParent(parent,false);
        o.transform.localPosition=at;o.transform.localScale=scale??Vector3.one;
        o.GetComponent<MeshFilter>().sharedMesh=mesh;
        var r=o.GetComponent<MeshRenderer>();r.sharedMaterial=m;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return r;
    }
    protected static LineRenderer Line(Transform parent,float width,Material m)
    {
        var o=new GameObject("Line");o.transform.SetParent(parent,false);
        var l=o.AddComponent<LineRenderer>();l.useWorldSpace=false;l.widthMultiplier=width;l.sharedMaterial=m;l.alignment=LineAlignment.TransformZ;
        o.transform.localRotation=Quaternion.Euler(90,0,0);
        l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;l.receiveShadows=false;
        return l;
    }
    // A flat ring or part of one, lying on the floor. Angles in degrees from forward.
    protected static void Arc(LineRenderer l,float radius,float from=0,float sweep=360)
    {
        int n=Mathf.Clamp(Mathf.CeilToInt(sweep/6),6,64);
        l.loop=sweep>=360;l.positionCount=n;
        for(int i=0;i<n;i++)
        {
            float a=(from+sweep*i/(l.loop?n:n-1))*Mathf.Deg2Rad;
            l.SetPosition(i,new(Mathf.Sin(a)*radius,Mathf.Cos(a)*radius,0));
        }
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
        m=new Mesh{name=name,hideFlags=HideFlags.DontSave};m.SetVertices(v);m.SetTriangles(t,0);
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
    // An upright crescent of light in the XY plane, travelling along +Z, 2 m across and thin at the horns.
    public static Mesh Crescent=>Get("Crescent",(v,t)=>
    {
        const int n=20;
        for(int i=0;i<=n;i++)
        {
            float u=i/(float)n*2-1,a=u*70*Mathf.Deg2Rad,thick=.20f*(1-u*u)+.004f;
            // Swept back at the ends, like a cut seen from above; the blade of it is upright and thin.
            var c=new Vector3(Mathf.Sin(a)/Mathf.Sin(70*Mathf.Deg2Rad),0,(Mathf.Cos(a)-1)*.75f);
            v.Add(c+Vector3.up*thick);v.Add(c+Vector3.forward*thick*.9f);v.Add(c-Vector3.up*thick);v.Add(c-Vector3.forward*thick*1.6f);
        }
        for(int i=0;i<n;i++)for(int k=0;k<4;k++){int a=i*4+k,b=i*4+(k+1)%4;t.AddRange(new[]{a,b,a+4,b,b+4,a+4});}
    },false);
    // A broken spike of floor, its foot at the origin.
    public static Mesh Spike(int kind)=>Get("Stone spike "+kind%4,(v,t)=>
    {
        var r=new System.Random(71+kind%4);float J(float a)=>(float)(r.NextDouble()*2-1)*a;
        var five=Enumerable.Range(0,5).Select(i=>new Vector2(Mathf.Cos(i*1.2566f)*(1+J(.25f)),Mathf.Sin(i*1.2566f)*(1+J(.25f)))).ToArray();
        Prism(v,t,five,new[]{(-.4f,.36f,.34f,default(Vector2)),(.35f+J(.1f),.31f,.29f,new(J(.05f),J(.05f))),(.95f+J(.15f),.19f,.17f,new(J(.12f),J(.12f))),(1.5f+J(.2f),.03f,.03f,new(J(.22f),J(.22f)))});
    });
    public static Mesh Splinter(int kind)=>Get("Splinter "+kind%4,(v,t)=>
    {
        var r=new System.Random(17+kind%4);float J(float a)=>(float)(r.NextDouble()*2-1)*a;
        Prism(v,t,diamond,new[]{(-1f-J(.3f),.04f,.04f,default(Vector2)),(-.2f+J(.2f),.42f+J(.1f),.26f,new(J(.1f),0)),(1.1f+J(.4f),.03f,.03f,new(J(.2f),J(.1f)))});
    });
    // Lying flat, facing up, one unit in radius. Sides 4: a diamond.
    public static Mesh Disc(int sides)=>Get("Disc "+sides,(v,t)=>
    {
        v.Add(Vector3.zero);
        for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides;v.Add(new(Mathf.Sin(a),0,Mathf.Cos(a)));}
        for(int i=0;i<sides;i++)t.AddRange(new[]{0,1+i,1+(i+1)%sides});
    },false);
    // A flat strip one metre wide and one long, from the origin forward.
    public static Mesh Strip=>Get("Strip",(v,t)=>{v.AddRange(new Vector3[]{new(-.5f,0,0),new(-.5f,0,1),new(.5f,0,1),new(.5f,0,0)});t.AddRange(new[]{0,1,2,0,2,3});},false);
    // A square slab of floor, cracked across, one unit from centre to edge.
    public static Mesh Panel=>Get("Panel",(v,t)=>{v.AddRange(new Vector3[]{new(-1,0,-1),new(-1,0,1),new(1,0,1),new(1,0,-1)});t.AddRange(new[]{0,1,2,0,2,3});},false);
}

// Where a leap will come down. Fixed from the moment he leaves the floor; it closes as he falls.
public sealed class LandingMark:RoyalHazard
{
    public override bool Armed=>true;
    public override bool Occupies=>false;
    MeshRenderer disc,cross;LineRenderer rim,closing,outer;float reach,wave,wait;
    public float Remaining=>wait-Age;
    public static LandingMark Show(IHazardOwner by,MonsterStrike s,Vector3 at,float reach,float wave,float wait,HazardTone tone=HazardTone.Azure)
    {
        var m=Rent<LandingMark>(by,s,at+Vector3.up*.05f,Quaternion.identity);
        m.reach=reach;m.wave=wave;m.wait=Mathf.Max(.05f,wait);m.tone=tone;
        if(tone==HazardTone.Azure)Share("landing",s!=null?s.id:"",at,reach,wave,wait);
        else Share("landing",s!=null?s.id:"",at,reach,wave,wait,(int)tone);
        m.disc.transform.localScale=Vector3.one*reach;m.cross.transform.localScale=Vector3.one*reach*.45f;
        Arc(m.rim,reach);m.outer.enabled=wave>reach;if(wave>reach)Arc(m.outer,wave);
        m.Update();
        return m;
    }
    protected override void Make()
    {
        disc=Piece(transform,RoyalShapes.Disc(40),Veil);cross=Piece(transform,RoyalShapes.Disc(4),Veil,Vector3.up*.01f);
        rim=Line(transform,.11f,Bright);closing=Line(transform,.07f,Bright);outer=Line(transform,.05f,Bright);
    }
    void Update()
    {
        float u=Mathf.Clamp01(Age/wait);
        Tint(disc,new Color(.16f,.4f,.9f)*(.25f+.55f*u*u));Tint(cross,new Color(.4f,.75f,1)*(.35f+.65f*u));
        Arc(closing,Mathf.Lerp(reach*1.9f,reach*.1f,u));
        Color dim=new Color(.35f,.75f,1)*(.35f+.3f*u);
        if(tone!=HazardTone.Azure)
        {
            var hot=tone==HazardTone.Crimson?new Color(1,.1f,.08f):new Color(.7f,.64f,.55f);
            Tint(disc,hot*(.2f+.5f*u*u));Tint(cross,hot*(.35f+.65f*u));Tint(rim,hot*1.6f);Tint(closing,hot*1.6f);dim=hot*(.35f+.3f*u);
        }
        else{rim.SetPropertyBlock(null);closing.SetPropertyBlock(null);}
        Tint(outer,dim);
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
    float radius,start,speed,dust;bool azure;LineRenderer ring,crest;
    public float Radius=>radius;
    public static ShockRing Spread(IHazardOwner by,MonsterStrike s,Vector3 centre,float from,float speed,HashSet<Health> spared,bool azure)
    {
        var r=Rent<ShockRing>(by,s,centre,Quaternion.identity);
        r.radius=r.start=from*.55f;r.speed=speed;r.azure=azure;r.dust=0;
        if(spared!=null)foreach(var h in spared)r.struck.Add(h);
        Share("shock",s.id,centre,from,speed,azure?1:0);
        // In his first life it is only dust and shaken stone (SovereignDust); unbound, the azure runs in it.
        if(azure)SpellVisual.Wave(centre+Vector3.up*.04f,new Color(.35f,.7f,1),s.reach,s.reach/speed*1.15f);
        return r;
    }
    protected override void Make(){ring=Line(transform,.42f,Veil);ring.transform.localPosition=Vector3.up*.06f;crest=Line(transform,.09f,Bright);crest.transform.localPosition=Vector3.up*.16f;}
    void Update()
    {
        float before=radius;radius+=speed*Time.deltaTime;
        float left=1-Mathf.InverseLerp(start,strike.reach,radius);
        Arc(ring,radius);Arc(crest,radius);
        Tint(ring,(azure?new Color(.25f,.6f,1):new Color(.16f,.17f,.19f))*(.25f+.6f*left));Tint(crest,(azure?new Color(.4f,.8f,1):new Color(.44f,.45f,.47f))*(.3f+left));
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
    LineRenderer line;readonly List<MeshRenderer> stones=new();
    float seam,front,length,speed,lead,gone;int broken,lit;Vector3 heading;
    public float Length=>length;
    public float Seam=>seam;
    public float Front=>front;
    public Vector3 Heading=>heading;
    public Vector3 Origin=>transform.position;
    public static ThroneFracture Run(IHazardOwner by,MonsterStrike s,Vector3 origin,Vector3 heading,float speed,float lead,HazardTone tone=HazardTone.Azure)
    {
        heading=Flat(heading).normalized;
        var f=Rent<ThroneFracture>(by,s,origin,Quaternion.LookRotation(heading));
        f.speed=speed;f.lead=lead;f.heading=heading;f.seam=f.front=0;f.broken=f.lit=0;f.gone=0;f.tone=tone;
        if(tone==HazardTone.Azure)f.line.SetPropertyBlock(null);else Tint(f.line,new Color(.62f,.56f,.48f)*.8f);
        if(tone==HazardTone.Azure)Share("fracture",s.id,origin,heading.x,heading.z,speed,lead);
        else Share("fracture",s.id,origin,heading.x,heading.z,speed,lead,(int)tone);
        f.Survey();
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
    }
    protected override void Make()
    {
        line=Line(transform,.1f,Bright);line.useWorldSpace=true;line.alignment=LineAlignment.View;line.numCapVertices=2;
        for(int i=0;i<40;i++){var r=Piece(transform,RoyalShapes.Spike(i),Stone);r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;r.enabled=false;stones.Add(r);}
    }
    protected override void Rest(){foreach(var s in stones)s.enabled=false;spikes.Clear();line.positionCount=0;}
    Vector3 At(float d)
    {
        if(path.Count<2)return transform.position;
        float u=Mathf.Clamp(d/Pace,0,path.Count-1);int i=Mathf.Min((int)u,path.Count-2);
        return Vector3.Lerp(path[i],path[i+1],u-i);
    }
    void Update()
    {
        seam=Mathf.Min(length,Age*speed);
        int n=Mathf.Max(2,Mathf.CeilToInt(seam/.4f)+1);line.positionCount=n;
        var side=Vector3.Cross(Vector3.up,heading);
        for(int i=0;i<n;i++){float d=Mathf.Min(seam,i*.4f);line.SetPosition(i,At(d)+Vector3.up*.05f+side*(Mathf.Sin(i*2.7f)*.09f));}
        line.widthMultiplier=.1f*(front>=length?Mathf.Clamp01(1-gone/.8f):1);
        while(lit*Pace<seam){HuntCue.Burst(At(lit*Pace)+Vector3.up*.05f,new(.6f,.62f,.62f),3,Vector3.up*.6f);lit++;}
        float before=front;front=Mathf.Clamp((Age-lead)*speed,0,length);
        while(broken<length/Pace*1.6f && broken*Pace/1.6f<front)
        {
            float d=broken*Pace/1.6f;var at=At(d);
            if(broken%5==0)AudioCuePlayer.Play("Break",at,Bus.Attacks,.75f);
            if(broken<stones.Count)
            {
                var s=stones[broken];s.enabled=true;
                float lean=(broken%2==0?1:-1);
                s.transform.SetPositionAndRotation(at+side*(lean*(.18f+.4f*Mathf.PerlinNoise(broken*.7f,2)))-Vector3.up*1.2f,Quaternion.LookRotation(heading)*Quaternion.Euler(12,broken*67,-lean*24));
                s.transform.localScale=Vector3.one*(.72f+.35f*Mathf.PerlinNoise(broken*.9f,7));
                spikes.Add((s.transform,Time.time));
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
    Vector3 heading;float speed,travelled;MeshRenderer core,wake,trail;Light glow;
    public static AzureCrescent Fire(KistaSovereign by,MonsterStrike s,Vector3 origin,Vector3 dir,float height,float roll,float speed)
    {
        dir=Flat(dir).normalized;
        var c=Rent<AzureCrescent>(by,s,origin+Vector3.up*height,Quaternion.LookRotation(dir)*Quaternion.Euler(0,0,roll));
        c.heading=dir;c.speed=speed;c.travelled=0;
        c.core.transform.localScale=new(s.radius,s.id=="WaveLow"?1.5f:1,1.1f);c.wake.transform.localScale=new(s.radius*1.05f,s.id=="WaveLow"?2.6f:1.9f,2.1f);
        c.trail.transform.localScale=new(s.radius*.92f,1.2f,3.4f);
        Share("crescent",s.id,origin,dir.x,dir.z,height,roll,speed);
        return c;
    }
    protected override void Make()
    {
        core=Piece(transform,RoyalShapes.Crescent,Bright);wake=Piece(transform,RoyalShapes.Crescent,Veil,Vector3.back*.15f);trail=Piece(transform,RoyalShapes.Crescent,Veil,Vector3.back*.55f);
        Tint(wake,new Color(.2f,.5f,1)*.55f);Tint(trail,new Color(.12f,.34f,.95f)*.3f);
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
            HuntCue.Burst(at,new(.4f,.75f,1),12,wall.normal);SpellVisual.Burst(at+wall.normal*.05f,new Color(.4f,.75f,1),1.3f,.4f,wall.normal);
            AudioCuePlayer.Play("Fracture",at,Bus.Attacks,.4f);
            Retire();return;
        }
        transform.position+=heading*step;travelled+=step;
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
        if(travelled>=strike.reach){SpellVisual.Burst(transform.position,new Color(.3f,.6f,1),.9f,.3f);Retire();}
    }
}

// Blades of the Fallen: a sword hangs point down over a diamond on the floor, comes down on its turn, and stands a while.
public sealed class FallenBlade:RoyalHazard
{
    public override bool Armed=>Age<delay+linger;
    const float High=3.4f,Dissolve=.55f;
    float delay,linger,tick;bool landed;Transform sword;MeshRenderer steel,halo,fill;LineRenderer rim,closing;Light glow;
    public bool Landed=>landed;
    public float Delay=>delay;
    public static FallenBlade Drop(KistaSovereign by,MonsterStrike s,Vector3 at,float delay,float linger)
    {
        var b=Rent<FallenBlade>(by,s,at,Quaternion.identity);
        b.delay=delay;b.linger=linger;b.landed=false;b.tick=0;
        Share("blade",s.id,at,delay,linger);
        b.fill.transform.localScale=Vector3.one*s.reach*1.18f;Diamond(b.rim,s.reach*1.18f);
        b.rim.enabled=b.closing.enabled=b.fill.enabled=true;b.sword.gameObject.SetActive(true);
        b.Update();
        return b;
    }
    static void Diamond(LineRenderer l,float r){l.loop=true;l.positionCount=4;l.SetPosition(0,new(0,r));l.SetPosition(1,new(r,0));l.SetPosition(2,new(0,-r));l.SetPosition(3,new(-r,0));}
    protected override void Make()
    {
        fill=Piece(transform,RoyalShapes.Disc(4),Veil,Vector3.up*.04f);
        rim=Line(transform,.08f,Bright);rim.transform.localPosition=Vector3.up*.06f;closing=Line(transform,.05f,Bright);closing.transform.localPosition=Vector3.up*.06f;
        sword=new GameObject("Spectral sword").transform;sword.SetParent(transform,false);
        steel=Piece(sword,RoyalShapes.Sword,Veil);halo=Piece(sword,RoyalShapes.Sword,Veil,Vector3.down*.06f,new Vector3(1.35f,1.04f,2.2f));
        glow=new GameObject("Blade light").AddComponent<Light>();glow.transform.SetParent(sword,false);glow.transform.localPosition=Vector3.up*1.2f;
        glow.type=LightType.Point;glow.color=new Color(.4f,.75f,1);glow.range=4;glow.shadows=LightShadows.None;
    }
    void Update()
    {
        float show=Mathf.Clamp01(Age/.3f),gone=Mathf.Clamp01((Age-delay-linger)/Dissolve),level=show*(1-gone);
        Tint(steel,new Color(.45f,.8f,1)*(1.1f*level));Tint(halo,new Color(.15f,.4f,1)*(.55f*level));glow.intensity=2.4f*level;
        if(!landed)
        {
            float u=Mathf.Clamp01(Age/delay),fall=Mathf.Clamp01((Age-delay+.16f)/.16f);
            Tint(fill,new Color(.16f,.42f,.95f)*(.3f+.6f*u*u));Diamond(closing,strike.reach*Mathf.Lerp(2f,.12f,u));
            // Its turn is coming: it lifts a little, then falls.
            float lift=High+.5f*Mathf.SmoothStep(0,1,(Age-delay+.6f)/.4f);
            sword.localPosition=Vector3.up*(lift*(1-fall*fall)-.25f*fall);
            sword.localRotation=Quaternion.Euler(0,45+Age*22*(1-fall),0);
            if(Age<delay)return;
            landed=true;tick=Age+.55f;
            closing.enabled=rim.enabled=fill.enabled=false;
            AudioCuePlayer.Play("Break",transform.position,Bus.Attacks,.75f);
            HuntCue.Burst(transform.position+Vector3.up*.2f,new(.4f,.75f,1),12,Vector3.up);SpellVisual.Burst(transform.position+Vector3.up*.05f,new Color(.4f,.75f,1),strike.reach,.45f,Vector3.up);
            foreach(var h in Party())
                if(Flat(h.transform.position-transform.position).magnitude<strike.reach && Mathf.Abs(h.transform.position.y-transform.position.y)<1.6f)
                    Hurt(h,h.transform.position+Vector3.up,Vector3.down);
            return;
        }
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
}

// The Final Coronation: a ring of light that runs out across the floor with one break in it, over a lit sector that shows
// where the break will pass.
public sealed class CoronationRing:RoyalHazard
{
    public override bool Armed=>true;
    public override bool Occupies=>false;
    float delay,radius,speed,gapAt,gapWidth;LineRenderer ring,veil,left,right;
    public float Radius=>radius;
    public float GapAt=>gapAt;
    public float GapWidth=>gapWidth;
    public bool Released=>Age>=delay;
    public Vector3 Centre=>transform.position-Vector3.up*.3f;
    public static CoronationRing Release(KistaSovereign by,MonsterStrike s,Vector3 centre,float delay,float gapAt,float gapWidth,float speed)
    {
        var r=Rent<CoronationRing>(by,s,centre+Vector3.up*.3f,Quaternion.identity);
        r.delay=delay;r.gapAt=gapAt;r.gapWidth=gapWidth;r.speed=speed;r.radius=.8f;
        Share("ring",s.id,centre,delay,gapAt,gapWidth,speed);
        r.ring.enabled=r.veil.enabled=false;
        foreach(var (l,side) in new[]{(r.left,-1),(r.right,1)})
        {
            float a=(gapAt+side*gapWidth*.5f)*Mathf.Deg2Rad;var d=new Vector3(Mathf.Sin(a),Mathf.Cos(a),0);
            l.positionCount=2;l.SetPosition(0,d*1.4f);l.SetPosition(1,d*Mathf.Min(s.reach,15));l.enabled=false;
        }
        return r;
    }
    protected override void Make()
    {
        ring=Line(transform,.32f,Bright);veil=Line(transform,1f,Veil);veil.transform.localPosition=Vector3.up*.02f;Tint(veil,new Color(.2f,.5f,1)*.5f);
        left=Line(transform,.16f,Veil);right=Line(transform,.16f,Veil);left.transform.localPosition=right.transform.localPosition=Vector3.down*.24f;
    }
    public bool InGap(Vector3 point)
    {
        var d=Flat(point-transform.position);
        return Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,gapAt))<gapWidth*.5f;
    }
    void Update()
    {
        // Its open way lights up on the floor a second before the ring goes out, and stays until it has passed.
        float show=Mathf.Clamp01((Age-delay+1.1f)/.35f)*Mathf.Clamp01((strike.reach-radius)/3);
        left.enabled=right.enabled=show>0;Tint(left,new Color(.55f,.9f,1)*show);Tint(right,new Color(.55f,.9f,1)*show);
        if(Age<delay)return;
        ring.enabled=veil.enabled=true;
        float before=radius;radius+=speed*Time.deltaTime;
        Arc(ring,radius,gapAt+gapWidth*.5f,360-gapWidth);Arc(veil,Mathf.Max(.2f,radius-.45f),gapAt+gapWidth*.5f,360-gapWidth);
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
    float wait,speed,length,run;Vector3 heading;RoyalShade knight;LineRenderer left,right;MeshRenderer lane;float hoof;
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
        e.heading=heading;e.length=length;e.wait=wait;e.speed=speed;e.run=0;e.hoof=0;
        if(shared!=null)e.struck=shared;
        Share("echo",s.id,from,heading.x,heading.z,length,wait,speed);
        e.knight=RoyalShade.Stand(true,from,Quaternion.LookRotation(heading),.35f,2.2f);
        e.lane.transform.localScale=new(s.radius*2,1,length);
        foreach(var (l,side) in new[]{(e.left,-1),(e.right,1)}){l.positionCount=2;l.SetPosition(0,new(side*s.radius,0,0));l.SetPosition(1,new(side*s.radius,length,0));}
        SpellVisual.Pillar(from,new Color(.4f,.8f,1),.55f,3,.8f);
        return e;
    }
    protected override void Make()
    {
        lane=Piece(transform,RoyalShapes.Strip,Veil,Vector3.up*.04f);
        left=Line(transform,.07f,Bright);right=Line(transform,.07f,Bright);left.transform.localPosition=right.transform.localPosition=Vector3.up*.06f;
    }
    protected override void Rest(){if(knight)knight.Fade(.4f);knight=null;}
    void Update()
    {
        float u=Mathf.Clamp01(Age/wait),over=Mathf.Clamp01((Age-wait)*speed/length);
        Tint(lane,new Color(.16f,.42f,.9f)*((.12f+.5f*u*u)*(1-over)));
        if(Age<wait){if(knight)knight.Pose("LanceReady",u);return;}
        if(run==0)AudioCuePlayer.Play("Arise",transform.position,Bus.Attacks,.45f);
        float before=run;run=Mathf.Min(length,(Age-wait)*speed);
        var at=transform.position+heading*run;
        if(NavMesh.SamplePosition(at,out var g,.8f,NavMesh.AllAreas))at.y=g.position.y;
        if(knight){knight.transform.position=at;knight.Play("LanceCharge",speed/(8*.62f)*.62f);}
        if(Age>=hoof){hoof=Age+.19f;AudioCuePlayer.Play("SovereignPlate",at,Bus.Footfalls,.55f);}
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
    float delay,stand;bool burst;MeshRenderer panel;LineRenderer rim,inner;readonly List<MeshRenderer> stones=new();readonly List<LineRenderer> cracks=new();
    public bool Erupted=>burst;
    public float Delay=>delay;
    public static ThroneEruption Mark(KistaSovereign by,MonsterStrike s,Vector3 at,Quaternion turn,float delay,float stand)
    {
        var e=Rent<ThroneEruption>(by,s,at,turn);
        e.delay=delay;e.stand=stand;e.burst=false;
        Share("erupt",s.id,at,turn.eulerAngles.y,delay,stand);
        e.panel.transform.localScale=new(s.reach,1,s.reach);Square(e.rim,s.reach);
        foreach(var x in e.stones)x.enabled=false;
        e.Update();
        return e;
    }
    static void Square(LineRenderer l,float r){l.loop=true;l.positionCount=4;l.SetPosition(0,new(-r,-r));l.SetPosition(1,new(-r,r));l.SetPosition(2,new(r,r));l.SetPosition(3,new(r,-r));}
    protected override void Make()
    {
        panel=Piece(transform,RoyalShapes.Panel,Veil,Vector3.up*.04f);
        rim=Line(transform,.08f,Bright);inner=Line(transform,.05f,Bright);rim.transform.localPosition=inner.transform.localPosition=Vector3.up*.06f;
        for(int i=0;i<4;i++)
        {
            var c=Line(transform,.05f,Bright);c.transform.localPosition=Vector3.up*.07f;c.positionCount=4;
            float a=i*90+37;for(int k=0;k<4;k++){float r=k*.4f,b=(a+(k%2==0?-14:14))*Mathf.Deg2Rad;c.SetPosition(k,new(Mathf.Sin(b)*r,Mathf.Cos(b)*r,0));}
            cracks.Add(c);
        }
        for(int i=0;i<9;i++){var s=Piece(transform,RoyalShapes.Spike(i),Stone);s.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;stones.Add(s);}
    }
    void Update()
    {
        float u=Mathf.Clamp01(Age/delay),after=Age-delay;
        float glow=burst?Mathf.Clamp01(1-after/stand):.3f+.7f*u*u;
        Tint(panel,new Color(.15f,.4f,.95f)*(burst?.5f*glow:.18f+.7f*u*u));
        Square(inner,strike.reach*(burst?.96f:Mathf.Lerp(.05f,1,u)));
        rim.enabled=inner.enabled=!burst;
        foreach(var c in cracks)c.widthMultiplier=.05f*(u>.35f?1:0)*(burst?glow*2:1);
        if(!burst && Age>=delay)
        {
            burst=true;
            AudioCuePlayer.Play("Break",transform.position,Bus.Attacks,.8f);
            HuntCue.Burst(transform.position+Vector3.up*.3f,new(.55f,.52f,.48f),18,Vector3.up*1.5f);
            SpellVisual.Pillar(transform.position,new Color(.4f,.75f,1),strike.reach*.55f,3.2f,.7f);
            for(int i=0;i<stones.Count;i++)
            {
                float a=i*40+UnityEngine.Random.Range(-14f,14f),r=i==0?0:strike.reach*UnityEngine.Random.Range(.35f,.85f);
                var d=Quaternion.Euler(0,a,0)*Vector3.forward;
                stones[i].enabled=true;stones[i].transform.localPosition=d*r-Vector3.up*1.7f;
                stones[i].transform.localRotation=Quaternion.LookRotation(i==0?Vector3.forward:d)*Quaternion.Euler(i==0?0:26,i*50,0);
                stones[i].transform.localScale=Vector3.one*UnityEngine.Random.Range(.75f,1.15f);
            }
            foreach(var h in Party())
            {
                var local=Quaternion.Inverse(transform.rotation)*(h.transform.position-transform.position);
                if(Mathf.Abs(local.x)<strike.reach && Mathf.Abs(local.z)<strike.reach && Mathf.Abs(local.y)<1.6f)Hurt(h,h.transform.position+Vector3.up,Vector3.up);
            }
        }
        if(!burst)return;
        float rise=after<.1f?after/.1f:after<stand?1:Mathf.Max(0,1-(after-stand)/.45f);
        foreach(var s in stones){var p=s.transform.localPosition;p.y=-1.7f+1.6f*rise;s.transform.localPosition=p;}
        if(after>stand+.5f)Retire();
    }
}
