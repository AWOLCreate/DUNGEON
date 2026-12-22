using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// The effect book. Every effect is a few layers of particles written down in Resources/Fx/FxBook.json (made by
// Art/PhaseXIII/Fx/recipes.py) and drawn by one shader (Resources/Fx/Fx.shader) from sheets baked by Art/PhaseXIII/Fx.
// A layer owns one particle system, in world space, shared by every use of it: a blow costs a few emitted particles, never a
// new object. Nothing here decides anything: no colliders, no gameplay random numbers (it keeps its own), no camera impulse.
// The Effects switch in the sound panel (AudioCuePlayer.Enabled(0)) turns it off; the Lighting setting thins it.
public static class Fx
{
    [Serializable] public sealed class Layer
    {
        public string sheet,look;
        public float[] count,life,size,speed,grow,fade,color;
        public int cell,cells,flat,max,up;   // up: a sign that is read (a rune, a cross) keeps its head up
        // spread: 180 any way at all, 90 out along the ground. lift: up, along: the way of the blow (times the speed).
        // stand: it grows out of the floor, upright, leaning no more than so many degrees.
        public float spread,lift,along,gravity,drag,tinted,gain,add,stretch,spin,jitter,delay,wander,stand;
        [NonSerialized] public Drawer drawn;
    }
    // area: Ambience, Dungeon, Character, Enemy, Weapon or Magic. at: where on a body, or in a room, it belongs (FxCast, FxAir).
    // The last line is only for the air of a place (FxAir): which places, day or night, how many a second, how near and how high.
    [Serializable] public sealed class Effect
    {
        public string name,area,at;public float[] tint;public Layer[] layers;
        public string places,when,then;public float rate,high;public float[] zone;
        public Color Tint=>tint!=null && tint.Length==3?new Color(tint[0],tint[1],tint[2]):Color.white;
    }
    // One particle system. Layers that differ only in what is given to each particle (how many, how large, how fast, what colour)
    // share it, so four hundred effects are some two hundred systems at most, made when first needed and asleep when nothing is in them.
    public sealed class Drawer{public ParticleSystem ps;public float used;public bool asleep;}
    static readonly Dictionary<string,Drawer> drawers=new();
    public static int Systems=>drawers.Count;
    public static int Awake{get{int n=0;foreach(var d in drawers.Values)if(!d.asleep)n++;return n;}}
    public static Effect Get(string name)=>Ready && name!=null && book.TryGetValue(name,out var e)?e:null;
    public static bool Has(string name)=>Get(name)!=null;
    public static IEnumerable<Effect> All=>Ready?book.Values:Array.Empty<Effect>();
    [Serializable] sealed class Book{public Effect[] effects;}

    static Dictionary<string,Effect> book;
    static Shader sprite;
    static Transform root;
    static readonly Dictionary<string,Texture2D> sheets=new();
    static readonly Dictionary<string,Material> inks=new();
    static bool failed;
    public static int Played {get;private set;}
    public static IEnumerable<string> Names=>Ready?book.Keys:Array.Empty<string>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Fresh(){book=null;sprite=null;root=null;failed=false;Played=0;sheets.Clear();inks.Clear();waiting.Clear();owed.Clear();drawers.Clear();}

    // The kit is here and this machine can draw it. When it is not, every caller falls back to what it drew before.
    public static bool Ready
    {
        get
        {
            if(book!=null)return true;
            if(failed)return false;
            sprite=Resources.Load<Shader>("Fx/Fx");
            var text=Resources.Load<TextAsset>("Fx/FxBook");
            if(!sprite || !sprite.isSupported || !text){failed=true;return false;}
            var read=JsonUtility.FromJson<Book>(text.text);
            if(read?.effects==null || read.effects.Length==0){failed=true;return false;}
            book=new();
            foreach(var e in read.effects)book[e.name]=e;
            return true;
        }
    }
    public static bool On=>AudioCuePlayer.Enabled(0) && Ready;
    // Fewer of each on the lowest lighting setting; never none.
    static float Share=>GameSettings.Lighting==0?.5f:GameSettings.Lighting==1?.75f:1;

    // ---- Its own dice, so that no effect ever moves a seeded roll of the dungeon.
    static uint dice=2463534242;
    public static float R01(){dice^=dice<<13;dice^=dice>>17;dice^=dice<<5;return (dice>>8)/16777216f;}
    public static float R(float a,float b)=>a+(b-a)*R01();
    public static Vector3 Any(){float z=R(-1,1),a=R(0,6.2831853f),q=Mathf.Sqrt(Mathf.Max(0,1-z*z));return new Vector3(Mathf.Cos(a)*q,z,Mathf.Sin(a)*q);}

    // ---- Light. Dust is lit once, where it is born: the ambient of the place and the lamps near by. In linear light, as the
    // renderer adds it; Lit() below gives back a colour that is right once the renderer has made it linear again.
    public static Color LightAt(Vector3 at)
    {
        var c=RenderSettings.ambientMode==AmbientMode.Trilight?(RenderSettings.ambientSkyColor.linear+RenderSettings.ambientEquatorColor.linear*1.4f)*.45f:RenderSettings.ambientLight.linear;
        var sun=RenderSettings.sun;
        if(sun && sun.isActiveAndEnabled)c+=sun.color.linear*(sun.intensity*.42f);
        foreach(var l in LightRoster.All)
        {
            if(!l || !l.enabled || l.type==LightType.Directional || l.intensity<=0)continue;
            float r=l.range,d=(l.transform.position-at).sqrMagnitude;
            if(d>=r*r)continue;
            float k=1-d*d/(r*r*r*r);k*=k;
            if(l.type==LightType.Spot && Vector3.Angle(l.transform.forward,at-l.transform.position)>l.spotAngle*.5f)continue;
            c+=l.color.linear*(l.intensity*.42f*k/Mathf.Max(.55f,d));
        }
        float top=Mathf.Max(c.r,Mathf.Max(c.g,c.b));
        if(top>1.15f)c*=1.15f/top;
        c.a=1;return c;
    }
    public static Color Lit(Color own,Color light,float least=0)
    {
        var c=own.linear;c=new Color(c.r*(least+(1-least)*light.r),c.g*(least+(1-least)*light.g),c.b*(least+(1-least)*light.b)).gamma;c.a=own.a;return c;
    }

    // ---- Drawing
    public static Texture2D Sheet(string name)
    {
        if(sheets.TryGetValue(name,out var t) && t)return t;
        return sheets[name]=Resources.Load<Texture2D>("Fx/Fx"+char.ToUpperInvariant(name[0])+name.Substring(1));
    }
    static readonly string[] looks={"lit","glow","fire","ice","wet","aura"};
    // film: 1 the sheet plays once over a life; above 1 so many frames a second, round and round; 0 one shape held.
    public static Material Ink(string sheet,string look,int cell,int cells,float gain,float add,float film=-1,float soft=3,float crisp=-1)
    {
        string key=$"{sheet} {look} {cell} {cells} {gain} {add} {film} {soft}";
        if(inks.TryGetValue(key,out var m) && m)return m;
        bool signs=sheet=="signs",bits=sheet=="bits" || signs;
        m=new Material(sprite){name="Fx "+key,hideFlags=HideFlags.DontSave};
        m.SetTexture("_Sheet",Sheet(sheet));
        m.SetVector("_Grid",signs?new Vector4(8,8,cell,cells):bits?new Vector4(4,4,cell,cells):new Vector4(8,8,0,64));
        m.SetFloat("_Look",Mathf.Max(0,Array.IndexOf(looks,look)));
        m.SetFloat("_Film",film>=0?film:bits?0:sheet=="flame"?30:1);
        m.SetFloat("_Gain",gain);m.SetFloat("_Add",add);m.SetFloat("_Soft",soft!=3?soft:bits?8:soft);
        m.SetFloat("_Crisp",crisp>0?crisp:sheet=="flame"?1.5f:1);
        return inks[key]=m;
    }
    static readonly List<ParticleSystemVertexStream> streams=new(){ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV,ParticleSystemVertexStream.AgePercent,ParticleSystemVertexStream.StableRandomX};
    // Gives any particle system of the game a skin from the kit: the shape it lacked, soft edges, frames that move.
    public static bool Skin(ParticleSystem ps,Material ink)
    {
        if(!ps || !ink)return false;
        var r=ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial=ink;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;r.maxParticleSize=3;
        r.lightProbeUsage=LightProbeUsage.Off;r.enableGPUInstancing=false;r.applyActiveColorSpace=true;
        r.SetActiveVertexStreams(streams);
        return true;
    }
    static string Key(Layer l)=>$"{l.sheet} {l.look} {l.cell} {l.cells} {l.flat} {l.gain} {l.add} {l.gravity} {l.drag} {l.stretch} {l.spin} {l.wander} {l.stand>0} {l.grow[0]} {l.grow[1]} {l.fade[0]} {l.fade[1]}";
    static Drawer System(string name,Layer l)
    {
        if(l.drawn!=null && l.drawn.ps)return l.drawn;
        string key=Key(l);
        if(drawers.TryGetValue(key,out var d) && d.ps)
        {
            // Another layer has the same one: room for both.
            var shared=d.ps.main;shared.maxParticles=Mathf.Min(640,shared.maxParticles+Mathf.Max(8,l.max/4));
            return l.drawn=d;
        }
        if(!root)
        {
            root=new GameObject("Fx").transform;
            if(Application.isPlaying)UnityEngine.Object.DontDestroyOnLoad(root.gameObject);
            root.gameObject.AddComponent<FxClock>();
        }
        var go=new GameObject(name+" "+l.look);go.transform.SetParent(root,false);
        var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.playOnAwake=false;main.loop=true;main.maxParticles=Mathf.Max(8,l.max);main.startSpeed=0;
        main.simulationSpace=ParticleSystemSimulationSpace.World;main.gravityModifier=l.gravity;
        var em=ps.emission;em.enabled=false;var sh=ps.shape;sh.enabled=false;
        var size=ps.sizeOverLifetime;size.enabled=true;
        // It opens fast and then slows, as a puff does.
        size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,l.grow[0],0,(l.grow[1]-l.grow[0])*2.4f),new Keyframe(1,l.grow[1],(l.grow[1]-l.grow[0])*.2f,0)));
        var col=ps.colorOverLifetime;col.enabled=true;
        var g=new Gradient();const float a=1;float rise=Mathf.Clamp(l.fade[0],0,.98f),hold=Mathf.Clamp(l.fade[1],rise+.01f,.99f);
        g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            rise<=0?new[]{new GradientAlphaKey(a,0),new GradientAlphaKey(a,hold),new GradientAlphaKey(0,1)}
                :new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(a,rise),new GradientAlphaKey(a,hold),new GradientAlphaKey(0,1)});
        col.color=g;
        if(l.drag>0){var slow=ps.limitVelocityOverLifetime;slow.enabled=true;slow.limit=1000;slow.drag=l.drag;slow.multiplyDragByParticleSize=false;slow.multiplyDragByParticleVelocity=false;}
        if(l.wander>0){var n=ps.noise;n.enabled=true;n.strength=l.wander;n.frequency=.7f;n.scrollSpeed=.35f;n.octaveCount=1;n.quality=ParticleSystemNoiseQuality.Medium;}
        if(l.spin!=0){var spin=ps.rotationOverLifetime;spin.enabled=true;float s=l.spin*Mathf.Deg2Rad;spin.z=new ParticleSystem.MinMaxCurve(-s,s);}
        // What lies on the floor would fade against it: it is a hand's breadth above and says so.
        Skin(ps,Ink(l.sheet,l.look,l.cell,l.cells,l.gain,l.add,-1,l.flat!=0?60:3));
        var r=ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode=l.flat!=0?ParticleSystemRenderMode.HorizontalBillboard:l.stretch>0?ParticleSystemRenderMode.Stretch:ParticleSystemRenderMode.Billboard;
        if(l.stretch>0){r.lengthScale=1.3f;r.velocityScale=l.stretch;}
        if(l.stand>0){r.renderMode=ParticleSystemRenderMode.VerticalBillboard;r.pivot=new Vector3(0,.40f,0);}
        if(l.look is "lit" or "wet" && l.sheet!="bits")r.sortMode=ParticleSystemSortMode.Distance;
        ps.Play();
        return drawers[key]=l.drawn=new Drawer{ps=ps};
    }
    // Empty for some seconds: it sleeps and costs nothing. The next use wakes it.
    internal static void Rest()
    {
        foreach(var d in drawers.Values)
            if(!d.asleep && d.ps && Time.time>d.used+3 && d.ps.particleCount==0){d.asleep=true;d.ps.gameObject.SetActive(false);}
    }
    static Vector3 lastLit;static float litAt=-1;static Color lastLight;static int litFrame=-1;
    static Color Lamps(Vector3 at)
    {
        // Many layers of one blow, at one point, in one frame: the lamps are asked once.
        if(litFrame==Time.frameCount && Time.unscaledTime-litAt<.1f && (lastLit-at).sqrMagnitude<.25f)return lastLight;
        litFrame=Time.frameCount;litAt=Time.unscaledTime;lastLit=at;return lastLight=LightAt(at);
    }
    // name: an effect of the book. toward: the way what caused it was going, or the face of what was struck (its length counts).
    // size scales the shapes and how far they are thrown, power how many.
    public static bool Play(string name,Vector3 at,Color tint,Vector3 toward=default,float size=1,float power=1)
    {
        if(!On || !book.TryGetValue(name,out var e))return false;
        // Nobody sees a puff at eighty metres.
        var cam=Camera.main;
        if(cam && (cam.transform.position-at).sqrMagnitude>6400)return true;
        Played++;
        foreach(var l in e.layers)
            if(l.delay>0)waiting.Add(new Later{at=Time.time+l.delay,name=name,layer=l,where=at,tint=tint,toward=toward,size=size,power=power});
            else Emit(name,l,at,tint,toward,size,power);
        return true;
    }
    static void Emit(string name,Layer l,Vector3 at,Color tint,Vector3 toward,float size,float power)
    {
        float many=R(l.count[0],l.count[1]+.999f);
        int n=l.count[1]<=1.5f?(int)many:Mathf.Max(1,Mathf.RoundToInt(many*power*Share));
        if(n<=0)return;
        var drawer=System(name,l);var ps=drawer.ps;drawer.used=Time.time;
        if(drawer.asleep){drawer.asleep=false;ps.gameObject.SetActive(true);ps.Play();}
        var own=new Color(l.color[0],l.color[1],l.color[2]);
        var c=Color.Lerp(own,new Color(own.r*tint.r,own.g*tint.g,own.b*tint.b),l.tinted);
        if(l.look is "lit" or "wet" or "ice")c=Lit(c,Lamps(at),l.look=="ice"?.45f:l.look=="wet"?.5f:.10f);
        c.a=(tint.a<=0?1:Mathf.Clamp01(tint.a))*l.fade[2];   // how solid a layer is belongs to each particle, not to the system
        float reach=Mathf.Sqrt(Mathf.Max(.05f,size));
        bool upright=l.sheet=="flame" || l.up!=0,turned=l.stretch<=0 && !upright && !(l.sheet=="bits" && l.cell<=3);
        for(int i=0;i<n;i++)
        {
            Vector3 way=l.spread>=170?Any():Ground();
            float speed=R(l.speed[0],l.speed[1])*reach;
            float out01=l.speed[0]<0?R(.8f,1):Mathf.Sqrt(R01());
            var v=way*speed+toward*(l.along*Mathf.Abs(speed)*R(.5f,1.1f));v.y+=l.lift*R(.5f,1.2f)*reach;
            float shade=l.look is "lit" or "wet"?R(.82f,1.12f):1;
            ps.Emit(new ParticleSystem.EmitParams{position=at+way*(l.jitter*size*out01),velocity=v,startLifetime=R(l.life[0],l.life[1]),startSize=R(l.size[0],l.size[1])*size,
                startColor=new Color(c.r*shade,c.g*shade,c.b*shade,c.a),rotation=l.stand>0?R(-l.stand,l.stand):turned?R(0,360):0,applyShapeToPosition=false},1);
        }
        static Vector3 Ground(){float a=R(0,6.2831853f);return new Vector3(Mathf.Cos(a),R(0,.18f),Mathf.Sin(a));}
    }

    // ---- What happens in a moment, and what happens so many times a second.
    struct Later{public float at,size,power;public string name;public Layer layer;public Vector3 where,toward;public Color tint;}
    static readonly List<Later> waiting=new();
    public static void After(float seconds,string name,Vector3 at,Color tint,float size=1,float power=1)
    {
        if(On && book.ContainsKey(name))waiting.Add(new Later{at=Time.time+seconds,name=name,where=at,tint=tint,size=size,power=power});
    }
    internal static void Tick()
    {
        for(int i=waiting.Count-1;i>=0;i--)
        {
            var w=waiting[i];if(Time.time<w.at)continue;
            waiting.RemoveAt(i);
            if(w.layer!=null)Emit(w.name,w.layer,w.where,w.tint,w.toward,w.size,w.power);else Play(w.name,w.where,w.tint,default,w.size,w.power);
        }
    }
    internal static void Clear(){waiting.Clear();owed.Clear();}
    // How many are owed this frame at so many a second, kept for each asker.
    static readonly Dictionary<object,float> owed=new();
    public static int Owed(object who,float rate,int most=4)
    {
        owed.TryGetValue(who,out float o);o+=rate*Time.deltaTime;int n=Mathf.Min(most,(int)o);owed[who]=o-(int)o;return n;
    }
    public static void Forget(object who)=>owed.Remove(who);

    // ---- What a colour means. The game asks for a burst by colour alone (HuntCue.Burst, some hundred places): grey and brown is
    // stone, pale steel is steel, orange throws sparks, dark red is blood, and anything clear and cold is magic.
    public static string Family(Color c)
    {
        Color.RGBToHSV(c,out float h,out float s,out float v);
        if(s<.10f && v>.93f)return "flash";
        if((h<.03f || h>.94f) && s>.7f && v<.85f)return "gore";
        if(v<.34f && s<.5f)return "dust";
        if(s<.30f && v<.80f && (h<.2f || s<.12f))return "dust";
        if(h>.5f && h<.68f && s<.17f)return "metal";
        if(h<.13f || h>.96f)return s>.5f || v>.95f && s>.3f?"hot":"dust";
        if(h<.18f)return s>.8f?"kill":"glint";
        // The teal of the hollows' crystal: a ridge that breaks, a seam that is ground.
        if(h>.465f && h<.505f && s>.3f && s<.55f)return "crystal";
        return "mote";
    }
    // Everything HuntCue.Burst used to draw as little flat squares.
    public static bool Cue(Vector3 at,Color tint,int count,Vector3 toward)
    {
        if(!On)return false;
        string name=Family(tint);
        // Twelve was an ordinary burst; two or three a frame are a stream.
        float many=Mathf.Clamp(count/12f,.12f,2.6f);
        // A long normal was a hard throw.
        float hard=toward.magnitude;var way=hard>1?toward/hard*Mathf.Min(hard,3):toward;
        if(count<=3)
        {
            if(name is "hot" or "metal")return Play("ember",at,tint,way,1.1f,1);
            if(name=="dust")return Play("step",at,tint,way);
            if(name!="gore")return Play("tail_magic",at,tint,way);
        }
        return Play(name,at,tint,way,Mathf.Lerp(.75f,1.35f,Mathf.InverseLerp(5,30,count)),many);
    }
}

// Keeps the time of the effects that come a moment later, and lets them go with the scene they belonged to.
public sealed class FxClock : MonoBehaviour
{
    void OnEnable(){SceneManager.sceneUnloaded+=Gone;}
    void OnDisable(){SceneManager.sceneUnloaded-=Gone;}
    void Gone(Scene s){Fx.Clear();foreach(var p in GetComponentsInChildren<ParticleSystem>(true))p.Clear(false);}
    float rest;
    void Update(){Fx.Tick();if(Time.time>rest){rest=Time.time+1;Fx.Rest();}}
}
