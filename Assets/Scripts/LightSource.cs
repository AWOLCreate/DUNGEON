using UnityEngine;
using System;
using System.Collections.Generic;

// Phase IX: light a player makes. One component for every kind, so creatures and tests have one thing to ask.
// Orange and red belong to Kista's fires and blue to its boss halls; what players conjure is white-gold or sea-green, never that blue.
public enum LightKind { None, Torch, Lantern, Glowstone, MageLight, DivineLight }

[Serializable]
public sealed class LightRule
{
    public LightKind kind;
    public Color color=Color.white;
    [Min(0)] public float range=8,intensity=2;
    // How much the flame wavers, 0 steady.
    [Range(0,1)] public float flicker;
    // Seconds it lasts once lit. Zero: until put out.
    [Min(0)] public float seconds;
    public bool flame;
}

public sealed class LightTuning
{
    public static LightTuning Live=new();
    // Fuel is off to begin with: an ordinary torch and lantern burn for as long as they are carried.
    public bool fuel;
    public LightRule[] rules=
    {
        new(){kind=LightKind.Torch,color=new Color(1,.62f,.28f),range=9,intensity=1.5f,flicker=.35f,flame=true},
        new(){kind=LightKind.Lantern,color=new Color(1,.80f,.52f),range=11,intensity=1.3f,flicker=.06f},
        new(){kind=LightKind.Glowstone,color=new Color(.50f,.96f,.86f),range=7,intensity=1.7f,seconds=90},
        new(){kind=LightKind.MageLight,color=new Color(.93f,.90f,1f),range=10,intensity=2.2f,seconds=60},
        new(){kind=LightKind.DivineLight,color=new Color(1,.93f,.70f),range=12,intensity=2.6f,seconds=20},
    };
    public LightRule For(LightKind kind){foreach(var r in rules)if(r.kind==kind)return r;return null;}
    // The architectural colours a player's light must never be mistaken for.
    public static readonly Color Ruin=new(1,.55f,.2f),Crimson=new(.9f,.12f,.1f),Boss=new(.25f,.5f,1f);
    public static bool ReadsAsBoss(Color c)=>c.b>c.r*1.25f && c.b>c.g*1.1f;
}

public sealed class LightSource : MonoBehaviour
{
    public static readonly List<LightSource> Active=new();
    // A light that was not there a moment ago: something for a curious creature to look at.
    public static event Action<LightSource> Appeared;
    public LightKind kind=LightKind.Torch;
    public bool startLit=true;
    public Transform flamePoint;
    public bool Lit {get;private set;}
    public float Left {get;private set;}
    public float Range=>rule!=null?rule.range:0;
    public Light Lamp {get;private set;}
    public Vector3 Point=>flamePoint?flamePoint.position:transform.position;
    LightRule rule;
    ParticleSystem flame;
    float seed,owed;
    // In a hand: whoever poses the hand says when the flame may be fed.
    [System.NonSerialized] public bool carried;
    void Awake()
    {
        rule=LightTuning.Live.For(kind);
        seed=UnityEngine.Random.value*50;
        display=Display;
        // A copy made of a live light brings that light's lamp and flame with it; this one makes its own.
        var from=flamePoint?flamePoint:transform;
        for(int i=from.childCount-1;i>=0;i--)if(from.GetChild(i).name=="Glow")DestroyImmediate(from.GetChild(i).gameObject);
        var holder=new GameObject("Glow");
        holder.transform.SetParent(flamePoint?flamePoint:transform,false);
        Lamp=holder.AddComponent<Light>();
        Lamp.type=LightType.Point;
        Lamp.shadows=LightShadows.Soft;
        Lamp.enabled=false;
        if(rule!=null){Lamp.color=rule.color;Lamp.range=rule.range;Lamp.intensity=rule.intensity;}
        if(rule!=null && rule.flame)flame=Flame(holder.transform,rule.color);
        if(display && flame){var m=flame.main;m.startSizeMultiplier*=.61f;}
    }
    // Set while the bearer's own first-person copy of a held light is made: that copy shows the object and its flame only.
    // It casts no light, is no light to any creature, and announces nothing.
    public static bool Display;
    bool display;
    void OnEnable(){if(startLit)Set(true);}
    void OnDisable(){Set(false);}
    public void Set(bool lit)
    {
        if(rule==null || lit==Lit)return;
        Lit=lit;
        if(display){if(flame && lit)flame.Play();return;}
        Lamp.enabled=lit;
        if(flame && lit)flame.Play();
        LightProbe.Refresh();
        if(lit)
        {
            if(!Active.Contains(this))Active.Add(this);
            if(Left<=0)Left=rule.seconds;
            if(!DungeonParty.Guest)Appeared?.Invoke(this);
            if(kind==LightKind.Torch)FxWorks.Lit(Point,rule.color);
        }
        else Active.Remove(this);
    }
    void Update()
    {
        if(!Lit || display)return;
        if(rule.flicker>0)
        {
            float wave=Mathf.PerlinNoise(seed,Time.time*7)-.5f;
            Lamp.intensity=rule.intensity*(1+wave*rule.flicker);
        }
        bool timed=rule.seconds>0 && (kind!=LightKind.Torch && kind!=LightKind.Lantern || LightTuning.Live.fuel);
        if(!timed)return;
        Left-=Time.deltaTime;
        // It fades over its last few seconds instead of going out like a switch.
        if(Left<4){Lamp.intensity=rule.intensity*Mathf.Clamp01(Left/4);if(kind==LightKind.Torch)FxWorks.Gutters(this,Point,Lamp.color);}
        if(Left<=0){if(kind==LightKind.Torch)FxWorks.Dies(Point);Set(false);}
    }
    // A light that is being fed (a toggled Mage's Light) does not run down: called each frame by whoever feeds it.
    public void Sustain(){if(rule!=null && rule.seconds>0 && Lit)Left=rule.seconds;}
    void LateUpdate(){if(!carried)Feed();}
    static readonly ParticleSystem.Particle[] burning=new ParticleSystem.Particle[64];
    // Adds this frame's share of flame where the head is now. carry: how far what is burning is taken along: seen from behind the hand that
    // carries it, a flame left where it was lit is behind the eye before it is seen.
    public void Feed(Vector3 carry=default)
    {
        if(!flame || !Lit)return;
        if(carry!=default)
        {
            int n=flame.GetParticles(burning);
            for(int i=0;i<n;i++)burning[i].position+=carry;
            flame.SetParticles(burning,n);
        }
        owed+=Time.deltaTime*32;
        var at=Point;
        while(owed>=1)
        {
            owed-=1;
            var spread=UnityEngine.Random.insideUnitCircle*.14f;
            float k=display?.61f:1;
            flame.Emit(new ParticleSystem.EmitParams{position=at+new Vector3(spread.x,0,spread.y)*.2f*k,
                velocity=new Vector3(spread.x,UnityEngine.Random.Range(.35f,.7f),spread.y)*k},1);
        }
    }
    // The brightest player-made light reaching a point, 0-1. Walls are respected by LightProbe; this is only "is one near".
    public static LightSource Nearest(Vector3 at,float within)
    {
        LightSource best=null;float d=within*within;
        foreach(var s in Active)
        {
            if(!s || !s.Lit)continue;
            float sq=(s.Point-at).sqrMagnitude;
            if(sq<d && sq<s.Range*s.Range){d=sq;best=s;}
        }
        return best;
    }
    static Material ember;
    // One soft, additive mote shared by every flame: a round falloff drawn once, so no texture has to ship.
    static Material Ember()
    {
        if(ember)return ember;
        const int n=32;
        var dot=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,name="Ember"};
        for(int y=0;y<n;y++)
            for(int x=0;x<n;x++)
            {
                float d=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(n*.5f,n*.5f))/(n*.5f);
                float a=Mathf.Clamp01(1-d);
                dot.SetPixel(x,y,new Color(1,1,1,a));
            }
        dot.Apply();
        var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit")??Shader.Find("Particles/Standard Unlit")??Shader.Find("Sprites/Default");
        ember=new Material(shader){name="Ember"};
        ember.mainTexture=dot;
        if(ember.HasProperty("_BaseMap"))ember.SetTexture("_BaseMap",dot);
        // Transparent, additive, no depth write: light on light.
        ember.SetFloat("_Surface",1);ember.SetFloat("_Blend",2);
        ember.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        ember.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.One);
        ember.SetInt("_ZWrite",0);
        ember.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        ember.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent;
        return ember;
    }
    static ParticleSystem Flame(Transform parent,Color color)
    {
        var o=new GameObject("Flame");
        o.transform.SetParent(parent,false);
        o.transform.localRotation=Quaternion.Euler(-90,0,0);
        var ps=o.AddComponent<ParticleSystem>();
        ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;
        main.playOnAwake=false;
        main.startLifetime=new ParticleSystem.MinMaxCurve(.28f,.5f);
        main.startSpeed=new ParticleSystem.MinMaxCurve(.35f,.7f);
        main.startSize=new ParticleSystem.MinMaxCurve(.13f,.22f);
        main.startColor=new ParticleSystem.MinMaxGradient(color,new Color(1,.9f,.55f));
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        // Sparks are placed by hand (Feed): the engine moves particles before a carried torch has its pose for the frame.
        main.maxParticles=48;
        var emission=ps.emission;emission.enabled=false;
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=9;shape.radius=.025f;
        var fade=ps.colorOverLifetime;fade.enabled=true;
        var g=new Gradient();
        g.SetKeys(new[]{new GradientColorKey(new Color(1,.92f,.6f),0),new GradientColorKey(color,.45f),new GradientColorKey(new Color(.5f,.12f,.03f),1)},
            new[]{new GradientAlphaKey(.95f,0),new GradientAlphaKey(.7f,.5f),new GradientAlphaKey(0,1)});
        fade.color=g;
        var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,.2f));
        var draw=o.GetComponent<ParticleSystemRenderer>();
        if(!FxFire.Torch(ps,color))draw.material=Ember();
        return ps;
    }
}
