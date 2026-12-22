using UnityEngine;

// Fire. The braziers, the campfire and the torches were built from small spheres, a still cone and round dots; they are now
// tongues that play a baked film (FxFlame), a few to a fire, each on its own frame, with embers that climb away and a thread
// of smoke. Only the look: the lamps, their names, their flicker and what play reads from them are as they were.
public static class FxFire
{
    static AnimationCurve Tongue()=>new(new Keyframe(0,.55f),new Keyframe(.22f,1),new Keyframe(1,.5f));
    static Gradient Breath(float a)
    {
        var g=new Gradient();g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(a,.18f),new GradientAlphaKey(a,.6f),new GradientAlphaKey(0,1)});return g;
    }
    static Material Flames(float gain,float add)=>Fx.Ink("flame","fire",0,64,gain,add,30,6);
    // The fire's own colour, deep enough to survive the bloom (KistaWorld.Deeper), whatever lamp it stands in.
    static Color Hue(Color c){c=KistaWorld.Deeper(c);float m=Mathf.Max(c.r,Mathf.Max(c.g,c.b));if(m>0)c/=m;c.a=1;return c;}

    // A standing fire on an emitter that already exists (KistaWorld.Heat calls this for every brazier: the dungeon's, the
    // guild's and the title's). Asked again for another colour, it only changes colour. Null when the kit is missing.
    public static Material Dress(ParticleSystem ps,Color color,float scale=1)
    {
        if(!ps || !Fx.Ready)return null;
        var ink=Flames(2.6f,.75f);
        var main=ps.main;main.startColor=Hue(color);
        if(ps.TryGetComponent<FxHearth>(out var had)){had.hue=Hue(color);return ink;}
        main.loop=true;main.prewarm=true;main.maxParticles=16;
        main.startSize3D=false;main.startLifetime=new ParticleSystem.MinMaxCurve(.5f,.9f);
        main.startSpeed=new ParticleSystem.MinMaxCurve(.10f*scale,.34f*scale);main.startSize=new ParticleSystem.MinMaxCurve(.62f*scale,1.02f*scale);
        main.startRotation=0;main.gravityModifier=0;
        var em=ps.emission;em.enabled=true;em.rateOverTime=9;
        var sh=ps.shape;sh.enabled=true;sh.shapeType=ParticleSystemShapeType.Cone;sh.radius=.17f*scale;sh.angle=5;
        var size=ps.sizeOverLifetime;size.enabled=true;size.separateAxes=false;size.size=new ParticleSystem.MinMaxCurve(1,Tongue());
        var col=ps.colorOverLifetime;col.enabled=true;col.color=Breath(.85f);
        var r=ps.GetComponent<ParticleSystemRenderer>();
        r.mesh=null;Fx.Skin(ps,ink);
        // A tongue stands up whatever way the eye is tipped, and it stands on its foot.
        r.renderMode=ParticleSystemRenderMode.VerticalBillboard;r.pivot=new Vector3(0,.34f,0);r.sortMode=ParticleSystemSortMode.YoungestInFront;
        var hearth=ps.gameObject.AddComponent<FxHearth>();hearth.hue=Hue(color);hearth.scale=scale;
        return ink;
    }
    // A fire of its own where there was only a model of one.
    public static ParticleSystem Kindle(Transform parent,Vector3 local,Color color,float scale)
    {
        if(!Fx.Ready)return null;
        var o=new GameObject("Fire");o.transform.SetParent(parent,false);o.transform.localPosition=local;o.transform.localRotation=Quaternion.Euler(-90,0,0);
        var ps=o.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        Dress(ps,color,scale);ps.Play();
        return ps;
    }
    // The torch in a hand. LightSource feeds it by hand each frame (the emitter follows the pose), so only its look is set here.
    public static bool Torch(ParticleSystem ps,Color color)
    {
        if(!Fx.Ready)return false;
        var main=ps.main;main.startColor=Hue(color);
        main.startLifetime=new ParticleSystem.MinMaxCurve(.20f,.40f);main.startSize=new ParticleSystem.MinMaxCurve(.20f,.36f);
        var col=ps.colorOverLifetime;col.enabled=true;col.color=Breath(.5f);
        var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,Tongue());
        // It is held close to the eye: whole from a hand's breadth away.
        var ink=Fx.Ink("flame","fire",0,64,2.0f,.85f,31,9);ink.SetVector("_Near",new Vector4(.06f,.22f,0,0));
        Fx.Skin(ps,ink);
        var r=ps.GetComponent<ParticleSystemRenderer>();r.renderMode=ParticleSystemRenderMode.VerticalBillboard;r.pivot=new Vector3(0,.30f,0);
        return true;
    }
    // Fire under pressure: a vent, a nozzle.
    public static bool Jet(ParticleSystem ps)
    {
        if(!Fx.Ready)return false;
        var main=ps.main;main.startSize=new ParticleSystem.MinMaxCurve(.55f,.95f);main.startLifetime=new ParticleSystem.MinMaxCurve(.45f,.75f);
        main.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f);main.startColor=Hue(new Color(1,.46f,.13f));
        var em=ps.emission;em.rateOverTime=58;
        var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.35f,1,1.7f));
        var turn=ps.rotationOverLifetime;turn.enabled=true;turn.z=new ParticleSystem.MinMaxCurve(-1.2f,1.2f);
        Fx.Skin(ps,Fx.Ink("blast","fire",0,64,4,.2f));
        return true;
    }
    // Gas, spores, smoke: soft billows in the colour the emitter was given, lit by whatever burns near by.
    public static bool Cloud(ParticleSystem ps,float thin=1)
    {
        if(!Fx.Ready)return false;
        var main=ps.main;main.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f);
        var em=ps.emission;em.rateOverTime=em.rateOverTime.constant*thin;
        var turn=ps.rotationOverLifetime;turn.enabled=true;turn.z=new ParticleSystem.MinMaxCurve(-.35f,.35f);
        var col=ps.colorOverLifetime;col.enabled=true;col.color=Breath(1);
        Fx.Skin(ps,Fx.Ink("smoke","lit",0,64,1,0,-1,1.2f));
        ps.GetComponent<ParticleSystemRenderer>().sortMode=ParticleSystemSortMode.Distance;
        FxLit.On(ps);return true;
    }
    // Grit let go by a roof: grains, not squares.
    public static bool Grit(ParticleSystem ps)
    {
        if(!Fx.Ready)return false;
        Fx.Skin(ps,Fx.Ink("bits","lit",4,4,1,0));FxLit.On(ps);
        var main=ps.main;main.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f);return true;
    }
    public static bool Glints(ParticleSystem ps,Color c)
    {
        if(!Fx.Ready)return false;
        Fx.Skin(ps,Fx.Ink("bits","glow",2,1,4,1));
        var main=ps.main;main.startColor=c;main.startSize=new ParticleSystem.MinMaxCurve(main.startSize.constantMin*3,main.startSize.constantMax*3);
        var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,0),new Keyframe(.4f,1),new Keyframe(1,0)));
        return true;
    }
}

// What climbs off a standing fire. Quiet when nobody is near.
public sealed class FxHearth : MonoBehaviour
{
    [System.NonSerialized] public Color hue=new(1,.46f,.13f);
    [System.NonSerialized] public float scale=1;
    float embers,smoke;
    void Update()
    {
        if(!Fx.On)return;
        var cam=Camera.main;if(!cam)return;
        var at=transform.position;float d=(cam.transform.position-at).sqrMagnitude;
        if(d>900)return;
        embers+=Time.deltaTime*3.2f*scale;
        while(embers>1){embers-=1+Fx.R01();Fx.Play("ember",at+new Vector3(Fx.R(-.16f,.16f),Fx.R(.1f,.5f),Fx.R(-.16f,.16f))*scale,hue);}
        if(d>400)return;
        smoke+=Time.deltaTime*.8f*scale;
        if(smoke>1){smoke=0;Fx.Play("plume",at+Vector3.up*.75f*scale,Color.white,default,scale);}
    }
}

// Keeps the matter of a standing emitter in the light of the place, twice a second.
public sealed class FxLit : MonoBehaviour
{
    ParticleSystem ps;Color own;float next;
    public static void On(ParticleSystem ps)
    {
        if(ps.TryGetComponent<FxLit>(out _))return;
        var f=ps.gameObject.AddComponent<FxLit>();f.ps=ps;f.own=ps.main.startColor.color;
    }
    void Update()
    {
        if(!ps || Time.time<next || !ps.IsAlive(false))return;
        next=Time.time+.5f;
        var main=ps.main;main.startColor=Fx.Lit(own,Fx.LightAt(transform.position));
    }
}
