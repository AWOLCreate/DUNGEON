using System.Collections.Generic;
using UnityEngine;

// Everything that glows on the Sovereign, on the king himself and on a guest's copy of him: the two lights behind the
// visor, the sapphire as it cracks, and after the awakening what is left of it burning in its mount, the flames in the joints
// of his armour, the azure fire along the blade with the signs in its steel, and the splinters that follow it. Looks only: it
// decides nothing.
public sealed class SovereignLight : MonoBehaviour
{
    static readonly Color Azure=new(.3f,.66f,1);
    static readonly int Emission=Shader.PropertyToID("_EmissionColor"),Base=Shader.PropertyToID("_BaseColor"),Awake=Shader.PropertyToID("_Lit");
    readonly Dictionary<string,Renderer> parts=new();
    readonly Dictionary<string,Transform> bones=new();
    Material gaze,stone,ember,fire,signs;Color gazeLit,emberLit;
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
    static Material flame;
    public static Material Flame=>flame?flame:flame=Resources.Load<Material>("Kista/Sovereign/Flame");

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
        gaze=parts["Gaze"].material;stone=parts["Sapphire"].material;ember=parts["Ember"].material;
        foreach(var m in parts["Edge"].materials)if(m.HasProperty(Emission))signs=m;else fire=m;
        gazeLit=gaze.GetColor(Emission);emberLit=ember.GetColor(Emission);
        Look();
        eyes=Lamp("Visor light","Visor",2.2f);heart=Lamp("Heart light","Core",6);heart.transform.position+=transform.forward*.35f;
        heart.enabled=false;
        // A cold sheen from above and before him, so that the armour, the arms and the blade are read in a hall this dark; and a
        // little of it on the blade itself, more as it is drawn back.
        presence=Lamp("Royal sheen","Root",9.5f);presence.transform.SetParent(transform,true);presence.color=new Color(.74f,.82f,1);
        steel=Lamp("Blade sheen","Tip",3.4f);steel.color=new Color(.86f,.92f,1);
        // For him and his blade alone: the paving takes its light from the hall (RoyalStone.shader, Lamp).
        foreach(var l in new[]{presence,steel}){if(!l.TryGetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>(out var more))more=l.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();more.renderingLayers=1u|0x40u;}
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
                l.useWorldSpace=true;l.sharedMaterial=RoyalFire.Thread;l.textureMode=LineTextureMode.Tile;l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;l.positionCount=26;
                l.widthCurve=new AnimationCurve(new Keyframe(0,.2f),new Keyframe(.5f,1),new Keyframe(1,.2f));
            }
        if(!lick){Vent("Tip",0,.24f,false);lick=vents[^1];}
        // It springs from the point.
        lick.Emit(16);RoyalHoop.Run(()=>bones["Tip"]?bones["Tip"].position:transform.position,.1f,.85f,.4f);
    }
    void Bands(Vector3 hilt,Vector3 point,Vector3 side,Vector3 lift)
    {
        if(caught<=0)return;
        caught=Mathf.MoveTowards(caught,0,Time.deltaTime/1.05f);
        float shut=Mathf.SmoothStep(0,1,(1-caught)*1.7f),fade=Mathf.Clamp01(caught*3);
        for(int i=0;i<2;i++)
        {
            var l=bands[i];if(!l)continue;
            l.enabled=caught>0;l.widthMultiplier=.30f*fade;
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
    // Steel meeting steel: for a tenth of a second the sparks light the plates around the place.
    Light spark;float flash;
    public void Struck(Vector3 at,float weight)
    {
        if(parts.Count==0)return;
        if(!spark){spark=Lamp("Struck light","Root",3.4f);spark.transform.SetParent(transform,true);spark.color=new Color(1,.86f,.66f);}
        var core=bones["Spine"].position;core.y=at.y;
        spark.transform.position=at+(at-core).normalized*.34f+Vector3.up*.06f;flash=Mathf.Lerp(.7f,1.25f,Mathf.InverseLerp(12,60,weight));
    }
    public void Tick(KistaSovereign king){if(king.Phase!="Throne" && king.Phase!="Rise")Eyes=1;}

    // Before the shattering the stone lights up from within, and a line of it runs out along each gilded blade of the breast,
    // up to the throat and down to the belt. Across, up and out from the stone, measured on the breastplate itself.
    static readonly Vector3[][] ribs=
    {
        new Vector3[]{new(0,0,.02f),new(.059f,.176f,-.036f),new(.159f,.188f,-.067f),new(.244f,.217f,-.098f),new(.318f,.259f,-.139f),new(.380f,.302f,-.189f),new(.428f,.345f,-.239f)},
        new Vector3[]{new(0,0,.02f),new(.111f,.077f,-.021f),new(.210f,.076f,-.045f),new(.302f,.091f,-.066f),new(.388f,.125f,-.100f),new(.461f,.168f,-.147f),new(.525f,.214f,-.204f)},
        new Vector3[]{new(0,0,.02f),new(.122f,-.036f,-.020f),new(.213f,-.049f,-.047f),new(.298f,-.052f,-.069f),new(.380f,-.037f,-.092f),new(.454f,-.001f,-.116f),new(.523f,.047f,-.154f)},
        new Vector3[]{new(0,0,.02f),new(0,.303f,-.101f),new(0,.364f,-.152f),new(0,.448f,-.238f),new(0,.524f,-.310f)},
        new Vector3[]{new(0,0,.02f),new(0,-.295f,-.038f),new(0,-.375f,-.060f),new(0,-.476f,-.094f),new(0,-.591f,-.122f)},
    };
    public void Crawl(float share)
    {
        stone.SetFloat(Awake,share*share);
        if(veins.Count==0)
            for(int i=0;i<8;i++)
            {
                // The stone's own frame is the breastplate's: across him, up, and out of his breast.
                var o=new GameObject("Vein").AddComponent<LineRenderer>();o.transform.SetParent(parts["Sapphire"].transform,false);
                o.useWorldSpace=false;o.widthMultiplier=.060f;o.textureMode=LineTextureMode.Tile;o.widthCurve=new AnimationCurve(new Keyframe(0,1),new Keyframe(.7f,.7f),new Keyframe(1,.12f));o.sharedMaterial=RoyalFire.Thread;o.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                veins.Add(o);
            }
        for(int i=0;i<veins.Count;i++)
        {
            // The three on each side, then the one that climbs and the one that falls.
            var path=ribs[i<6?i/2:i-3];int n=path.Length;float reach=share*(n-1),side=i%2==0?1:-1;
            int shown=Mathf.Max(2,Mathf.CeilToInt(reach)+1);
            veins[i].positionCount=Mathf.Min(n,shown);
            for(int k=0;k<veins[i].positionCount;k++)
            {
                float u=Mathf.Min(k,reach);int a=Mathf.Min(n-2,(int)u);
                var p=Vector3.Lerp(path[a],path[a+1],u-a);
                veins[i].SetPosition(k,new Vector3(p.x*side,p.y,p.z));
            }
        }
        heart.enabled=true;heart.intensity=2.4f*share;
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
            var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=RoyalFire.Splinter;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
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
        var r=ps.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=Flame;r.renderMode=ParticleSystemRenderMode.Billboard;
        // Licks of the braziers' own fire (RoyalLick.shader), standing upright on the joint; their picture leaves much of its frame empty.
        if(RoyalFire.Lick)
        {
            r.sharedMaterial=RoyalFire.Lick;r.renderMode=ParticleSystemRenderMode.VerticalBillboard;r.pivot=new Vector3(0,.32f,0);main.startRotation=0;main.startSize=new ParticleSystem.MinMaxCurve(size*1.5f,size*2.9f);main.startLifetime=new ParticleSystem.MinMaxCurve(.35f,.8f);main.startColor=Color.white;tint.enabled=false;
            over.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.45f),new Keyframe(.3f,1),new Keyframe(1,.75f)));
            r.SetActiveVertexStreams(new List<ParticleSystemVertexStream>{ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV,ParticleSystemVertexStream.StableRandomX,ParticleSystemVertexStream.AgePercent});
        }
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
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
        if(stone)stone.SetFloat(Awake,0);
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
        // The moon on the edges of him, from where the windows are. From in front it lit the side of him that has its back to them.
        var windows=ThroneHall.Live?ThroneHall.Live.transform.forward:-transform.forward;
        presence.intensity=eye*12;presence.transform.position=transform.position+windows*3.1f+Vector3.up*5.2f;
        steel.intensity=eye*(.5f+1.6f*bladeShown+3f*caught);steel.color=Color.Lerp(new Color(.86f,.92f,1),Azure,caught);
        steel.transform.position=Vector3.Lerp(bones["Guard"].position,bones["Tip"].position,.55f)+Vector3.up*.7f+transform.forward*.3f;
        if(glint>0){eyes.intensity+=glint;}
        if(spark){flash=Mathf.MoveTowards(flash,0,Time.deltaTime*8.5f);spark.intensity=15*flash*flash;spark.enabled=flash>0;}
        if(!lit)return;
        // Dead, it is only a broken stone again.
        ember.SetFloat(Awake,dead?0:1);ember.SetColor(Emission,emberLit*flicker);
        if(dead)return;
        fire.SetColor(Base,Color.white*((.55f+.75f*bladeShown+1.5f*caught)*flicker));signs.SetColor(Emission,gazeLit*((.35f+.5f*bladeShown+caught)*flicker));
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
