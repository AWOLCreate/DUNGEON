using System.Collections.Generic;
using UnityEngine;

// Everything that glows on the Sovereign, on the king himself and on a guest's copy of him: the two lights behind the
// visor, the cracked sapphire, and after the awakening the open socket, the flames in the joints of his armour, the longer
// spectral edge over the steel and the broken sapphire's pieces that follow the blade. Looks only: it decides nothing.
public sealed class SovereignLight : MonoBehaviour
{
    static readonly Color Azure=new(.3f,.66f,1);
    static readonly int Emission=Shader.PropertyToID("_EmissionColor"),Base=Shader.PropertyToID("_BaseColor");
    readonly Dictionary<string,Renderer> parts=new();
    readonly Dictionary<string,Transform> bones=new();
    Material gaze,ember,edge;Color gazeLit;
    Light heart,eyes,presence,steel;
    GameObject aura;
    readonly List<ParticleSystem> vents=new();
    readonly List<Transform> pieces=new();
    readonly List<LineRenderer> veins=new();
    float eye,blade,bladeShown,glint,scatter=1;
    bool lit,dead;
    public bool Unbound=>lit && !dead;
    public float Eyes{get=>eye;set=>eye=Mathf.Clamp01(value);}
    public GameObject Aura=>aura;
    public int Vents=>vents.Count;
    static Material flame,veil,shard;
    public static Material Flame=>flame?flame:flame=Resources.Load<Material>("Kista/Sovereign/Flame");
    public static Material Veil=>veil?veil:veil=Resources.Load<Material>("Kista/Sovereign/Veil");
    public static Material Shard=>shard?shard:shard=Resources.Load<Material>("Kista/Sovereign/Shard");

    public static SovereignLight On(GameObject figure)
    {
        if(!figure.TryGetComponent<SovereignLight>(out var l))l=figure.AddComponent<SovereignLight>();
        l.Find();
        return l;
    }
    void Find()
    {
        if(parts.Count>0)return;
        foreach(var t in GetComponentsInChildren<Transform>(true))
        {
            bones[t.name]=t;
            if(t.TryGetComponent<Renderer>(out var r))parts[t.name]=r;
        }
        gaze=parts["Gaze"].material;ember=parts["Ember"].material;edge=parts["Edge"].material;
        gazeLit=gaze.GetColor(Emission);
        Look();
        eyes=Lamp("Visor light","Visor",2.2f);heart=Lamp("Heart light","Core",6);
        heart.enabled=false;
        // A cold sheen from above and before him, so that the armour, the arms and the blade are read in a hall this dark; and a
        // little of it on the blade itself, more as it is drawn back.
        presence=Lamp("Royal sheen","Root",9.5f);presence.transform.SetParent(transform,true);presence.color=new Color(.74f,.82f,1);
        steel=Lamp("Blade sheen","Tip",3.4f);steel.color=new Color(.86f,.92f,1);
        LateUpdate();
    }
    Light Lamp(string name,string bone,float range)
    {
        var l=new GameObject(name).AddComponent<Light>();l.transform.SetParent(bones[bone],false);
        l.transform.position=bones[bone].position+transform.forward*.25f;
        l.type=LightType.Point;l.color=Azure;l.range=range;l.intensity=0;l.shadows=LightShadows.None;
        return l;
    }
    void Look()
    {
        bool open=lit;
        parts["Sapphire"].enabled=!open;parts["Socket"].enabled=parts["Ember"].enabled=open;parts["Edge"].enabled=open && !dead;
    }
    public void Blade(float level)=>blade=Mathf.Clamp01(level);
    // The azure light takes hold of the steel at the end of a swing: two bands of it close round the blade from the point to
    // the hilt, the edge burns, and the flame it throws off goes with the blade while it hangs there and is turned.
    float caught;readonly LineRenderer[] bands=new LineRenderer[2];ParticleSystem lick;
    public bool Caught=>caught>0;
    public void Catch()
    {
        if(!lit || dead)return;
        caught=1;
        for(int i=0;i<2;i++)
            if(!bands[i])
            {
                var l=bands[i]=new GameObject("Azure band").AddComponent<LineRenderer>();l.transform.SetParent(aura.transform,false);
                l.useWorldSpace=true;l.numCapVertices=2;l.sharedMaterial=Bright;l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;l.positionCount=26;
                l.widthCurve=new AnimationCurve(new Keyframe(0,.2f),new Keyframe(.5f,1),new Keyframe(1,.2f));
            }
        if(!lick){Vent("Tip",0,.24f,false);lick=vents[^1];}
        SpellVisual.Wave(bones["Tip"].position,Azure,1.1f,.35f);
    }
    void Bands(Vector3 hilt,Vector3 point,Vector3 side,Vector3 lift)
    {
        if(caught<=0)return;
        caught=Mathf.MoveTowards(caught,0,Time.deltaTime/1.05f);
        float shut=Mathf.SmoothStep(0,1,(1-caught)*1.7f),fade=Mathf.Clamp01(caught*3);
        for(int i=0;i<2;i++)
        {
            var l=bands[i];if(!l)continue;
            l.enabled=caught>0;l.widthMultiplier=.12f*fade;
            for(int k=0;k<26;k++)
            {
                float u=k/25f,at=Mathf.Lerp(1.02f,.06f,u*Mathf.Max(.05f,Mathf.Clamp01(shut*1.6f)));
                float turn=u*13+i*Mathf.PI+Time.time*9,r=Mathf.Lerp(.42f,.12f,shut)*(1-.5f*u);
                l.SetPosition(k,Vector3.Lerp(hilt,point,at)+(side*Mathf.Cos(turn)+lift*Mathf.Sin(turn))*r);
            }
        }
        if(lick)for(int i=0;i<2;i++)lick.Emit(new ParticleSystem.EmitParams{position=Vector3.Lerp(hilt,point,Random.value),applyShapeToPosition=true},1);
    }
    public void Glint(float level)=>glint=Mathf.Clamp01(level);
    public void Tick(KistaSovereign king){if(king.Phase!="Throne" && king.Phase!="Rise")Eyes=1;}

    // Before the shattering: a line of light from the crack, out along the gilded ribs.
    static readonly Vector2[][] ribs=
    {
        new Vector2[]{new(0,0),new(.12f,.10f),new(.30f,.14f),new(.48f,.10f),new(.60f,.0f)},
        new Vector2[]{new(0,0),new(-.10f,.12f),new(-.28f,.15f),new(-.47f,.12f),new(-.60f,.02f)},
        new Vector2[]{new(0,0),new(.10f,-.12f),new(.27f,-.20f),new(.44f,-.22f),new(.55f,-.32f)},
        new Vector2[]{new(0,0),new(-.12f,-.10f),new(-.28f,-.19f),new(-.45f,-.21f),new(-.56f,-.30f)},
        new Vector2[]{new(0,0),new(.03f,.20f),new(-.02f,.34f),new(.02f,.50f)},
        new Vector2[]{new(0,0),new(-.03f,-.18f),new(.03f,-.34f),new(0,-.55f)},
    };
    public void Crawl(float share)
    {
        if(veins.Count==0)
            foreach(var path in ribs)
            {
                var o=new GameObject("Vein").AddComponent<LineRenderer>();o.transform.SetParent(bones["Core"],false);
                o.useWorldSpace=true;o.widthMultiplier=.035f;o.numCapVertices=2;o.sharedMaterial=Bright;o.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                veins.Add(o);
            }
        var core=bones["Core"];var chest=core.parent;
        // The breastplate's own frame, whichever way he is bent: from the core up to the crown, and across the shoulders.
        var up=(bones["Mask"].position-chest.position).normalized;
        var across=Vector3.ProjectOnPlane(bones["PauldR"].position-bones["PauldL"].position,up).normalized;
        var front=Vector3.Cross(across,up);
        if(Vector3.Dot(front,core.position-chest.position)<0)front=-front;
        for(int i=0;i<veins.Count;i++)
        {
            var path=ribs[i];int n=path.Length;float reach=share*(n-1);
            int shown=Mathf.Max(2,Mathf.CeilToInt(reach)+1);
            veins[i].positionCount=Mathf.Min(n,shown);
            for(int k=0;k<veins[i].positionCount;k++)
            {
                float u=Mathf.Min(k,reach);int a=Mathf.Min(n-2,(int)u);
                var p=Vector2.Lerp(path[a],path[a+1],u-a);
                veins[i].SetPosition(k,core.position+across*p.x+up*p.y+front*(.09f-.30f*p.x*p.x));
            }
        }
        heart.enabled=true;heart.intensity=2.4f*share;
    }
    static Material bright;
    public static Material Bright
    {
        get
        {
            if(bright)return bright;
            var source=Resources.Load<Material>("ExpeditionUnlit");
            bright=source?new Material(source):new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            bright.color=new Color(.35f,.75f,1)*2.4f;
            return bright;
        }
    }
    // The stone goes; what was behind it stays open for the rest of the fight.
    public GameObject Ignite(bool burst)
    {
        if(lit)return aura;
        lit=true;dead=false;eye=1;scatter=burst?1:0;
        foreach(var v in veins)if(v)Destroy(v.gameObject);
        veins.Clear();
        aura=new GameObject("Unbound aura");aura.transform.SetParent(transform,false);
        foreach(var (bone,rate,size) in new[]{("Core",26f,.30f),("Visor",12f,.16f),("ForeL",12f,.2f),("ForeR",12f,.2f),("ArmL",10f,.22f),("ArmR",10f,.22f),("ShinL",8f,.18f),("ShinR",8f,.18f)})Vent(bone,rate,size,burst);
        for(int i=0;i<12;i++)
        {
            var o=new GameObject("Sapphire piece "+i);o.transform.SetParent(aura.transform,false);
            o.AddComponent<MeshFilter>().sharedMesh=RoyalShapes.Splinter(i%4);
            var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=Shard;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            o.transform.position=bones["Core"].position;o.transform.localScale=Vector3.one*(.09f+.015f*(i%5));
            pieces.Add(o.transform);
        }
        heart.enabled=true;Look();
        return aura;
    }
    void Vent(string bone,float rate,float size,bool burst)
    {
        var o=new GameObject("Vent "+bone);o.transform.SetParent(aura.transform,false);
        var ps=o.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=48;main.startLifetime=new ParticleSystem.MinMaxCurve(.28f,.6f);
        main.startSpeed=new ParticleSystem.MinMaxCurve(.3f,.9f);main.startSize=new ParticleSystem.MinMaxCurve(size*.6f,size*1.3f);main.startRotation=new ParticleSystem.MinMaxCurve(-.5f,.5f);
        main.startColor=new Color(.42f,.74f,1,.85f);
        var em=ps.emission;em.rateOverTime=rate;
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=size*.35f;
        var push=ps.velocityOverLifetime;push.enabled=true;push.space=ParticleSystemSimulationSpace.World;push.x=0;push.z=0;push.y=new ParticleSystem.MinMaxCurve(.9f);
        var over=ps.sizeOverLifetime;over.enabled=true;over.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.35f),new Keyframe(.25f,1),new Keyframe(1,.05f)));
        var tint=ps.colorOverLifetime;tint.enabled=true;var g=new Gradient();
        g.SetKeys(new[]{new GradientColorKey(new Color(.85f,.97f,1),0),new GradientColorKey(new Color(.3f,.62f,1),.35f),new GradientColorKey(new Color(.08f,.2f,.8f),1)},
            new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.9f,.15f),new GradientAlphaKey(0,1)});tint.color=g;
        var r=ps.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=Flame;r.renderMode=ParticleSystemRenderMode.Billboard;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        o.name="Vent "+bone;vents.Add(ps);
        ps.Play();if(burst)ps.Emit(20);
    }
    // The fires go out: at his death, and when he is found already dead.
    public void Out()
    {
        dead=true;eye=0;
        foreach(var v in vents)if(v)v.Stop(true,ParticleSystemStopBehavior.StopEmitting);
        foreach(var v in veins)if(v)Destroy(v.gameObject);
        veins.Clear();
        foreach(var p in pieces)if(p)Destroy(p.gameObject);
        pieces.Clear();
        if(parts.Count>0)Look();
        if(heart)heart.enabled=false;
    }
    public void Fade(float left)
    {
        foreach(var v in vents)if(v){var em=v.emission;em.rateOverTimeMultiplier=10*left;}
        if(heart)heart.intensity=3*left*(Random.value>.25f?1:.4f);
        eye=Mathf.Min(eye,left);
    }
    // Back on the throne, whole again.
    public void Restore()
    {
        if(aura)Destroy(aura);
        aura=null;vents.Clear();pieces.Clear();lit=dead=false;eye=0;blade=glint=caught=0;lick=null;
        foreach(var v in veins)if(v)Destroy(v.gameObject);
        veins.Clear();
        if(heart)heart.enabled=false;
        Look();
    }
    void LateUpdate()
    {
        if(!gaze)return;
        // A copy's aura was taken away by its owner.
        if(lit && !dead && !aura){Restore();return;}
        float flicker=1+.12f*Mathf.PerlinNoise(Time.time*7,3)-.06f;
        gaze.SetColor(Emission,gazeLit*(eye*eye*flicker*(lit?1.5f:1)));gaze.SetColor(Base,Color.Lerp(new Color(.01f,.012f,.02f),Azure,eye));
        eyes.intensity=eye*.9f*flicker;eyes.enabled=eye>.02f;
        bladeShown=Mathf.MoveTowards(bladeShown,blade,Time.deltaTime*6);
        presence.enabled=steel.enabled=eye>.02f;
        presence.intensity=eye*7;presence.transform.position=transform.position+transform.forward*3.1f+transform.right*1.4f+Vector3.up*5.4f;
        steel.intensity=eye*(.5f+1.6f*bladeShown+3f*caught);steel.color=Color.Lerp(new Color(.86f,.92f,1),Azure,caught);
        steel.transform.position=Vector3.Lerp(bones["Guard"].position,bones["Tip"].position,.55f)+Vector3.up*.7f+transform.forward*.3f;
        if(glint>0){eyes.intensity+=glint;}
        if(!lit)return;
        ember.SetColor(Emission,gazeLit*(dead?.04f:.8f*flicker));
        if(dead)return;
        edge.SetColor(Base,new Color(.2f,.5f,1,1)*(.42f+.75f*bladeShown+1.6f*caught)*flicker);
        if(heart.enabled)heart.intensity=(2.5f+Mathf.PingPong(Time.time*1.5f,1.1f));
        foreach(var v in vents)if(v && bones.TryGetValue(v.name.Substring(5),out var b))v.transform.position=b.position+(v.name=="Vent Core"?transform.forward*.12f:v.name=="Vent Visor"?transform.forward*.18f:Vector3.zero);
        scatter=Mathf.MoveTowards(scatter,0,Time.deltaTime*.95f);
        Vector3 hilt=bones["Guard"].position,point=bones["Tip"].position,line=(point-hilt).normalized;
        var side=Vector3.Cross(line,Vector3.up);if(side.sqrMagnitude<.01f)side=Vector3.right;side.Normalize();var lift=Vector3.Cross(side,line);
        Bands(hilt,point,side,lift);
        for(int i=0;i<pieces.Count;i++)
        {
            var p=pieces[i];if(!p)continue;
            float u=(i+.5f)/pieces.Count,turn=Time.time*(1.1f+.13f*i)+i*2.4f,out_=.27f+.07f*Mathf.Sin(Time.time*1.7f+i);
            var home=Vector3.Lerp(hilt,point,.08f+u*.86f)+(side*Mathf.Cos(turn)+lift*Mathf.Sin(turn))*out_;
            if(scatter>0)
            {
                // Thrown out of the socket, then drawn to the steel.
                var away=bones["Core"].position+(Quaternion.Euler(i*47,i*30-165,0)*transform.forward)*(1.7f*Mathf.Sin(Mathf.Clamp01((1-scatter)*1.6f)*Mathf.PI*.5f));
                home=Vector3.Lerp(home,away,Mathf.SmoothStep(0,1,scatter*1.5f));
            }
            p.position=Vector3.Lerp(p.position,home,1-Mathf.Exp(-14*Time.deltaTime));
            p.rotation=Quaternion.LookRotation(line,side)*Quaternion.Euler(turn*57,i*40,0);
        }
    }
}
