using UnityEngine;

// One bounded, world-space emitter. No scene lights or camera impulses.
public static class HuntCue
{
    static ParticleSystem motes;
    static Material ink;
    public static Material Ink
    {
        get
        {
            if(!ink)ink=new Material(Shader.Find("Sprites/Default")){hideFlags=HideFlags.HideAndDontSave};
            return ink;
        }
    }
    public static void Burst(Vector3 at,Color tint,int count,Vector3 normal=default)
    {
        if(!AudioCuePlayer.Enabled(0))return;
        // The effect book draws it as what it is: stone, steel, blood, magic (Fx.Family). The flat flecks below are the fallback.
        if(Fx.Cue(at,tint,count,normal))return;
        if(!motes)
        {
            motes=new GameObject("Contact flecks").AddComponent<ParticleSystem>();
            motes.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=motes.main;
            main.maxParticles=128;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.gravityModifier=.8f;main.playOnAwake=false;
            var emission=motes.emission;emission.enabled=false;
            var shape=motes.shape;shape.enabled=false;
            var size=motes.sizeOverLifetime;size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,0));
            var r=motes.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial=Ink;r.renderMode=ParticleSystemRenderMode.Stretch;
            r.lengthScale=1;r.velocityScale=.022f;
            motes.Play();
        }
        for(int i=0;i<count;i++)
        {
            float a=i*2.4f+Time.time;
            var v=new Vector3(Mathf.Cos(a),.42f+.17f*(i%5),Mathf.Sin(a));
            motes.Emit(new ParticleSystem.EmitParams{position=at,velocity=(v+normal)*(.55f+i*.095f),
                startLifetime=.105f+.03f*(i%5),startSize=.021f+.004f*(i%3),startColor=tint},1);
        }
    }
    public static void Ring(Vector3 position,bool steel)
    {
        AudioCuePlayer.Play(steel?"Steel":"Palm",position,Bus.Combat,.83f,false,12);
        Burst(position,steel?new Color(.48f,.88f,1):new Color(1,.75f,.36f),14,Vector3.up*.35f);
        if(steel)ParrySparks(position);
        CombatFeedbackUI.ShowHitMarker();
    }
    // A perfect guard with steel throws a shower of hot sparks from where the blades met, with a brief white flash.
    static ParticleSystem sparks;
    public static int Showers {get;private set;}
    public static void ParrySparks(Vector3 at)
    {
        Showers++;
        if(!AudioCuePlayer.Enabled(0))return;
        if(Fx.Play("parry",at,Color.white,Vector3.up*.4f))return;
        if(!sparks)
        {
            sparks=new GameObject("Parry sparks").AddComponent<ParticleSystem>();
            Object.DontDestroyOnLoad(sparks.gameObject);
            sparks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=sparks.main;
            main.maxParticles=256;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.gravityModifier=1.6f;main.playOnAwake=false;
            var emission=sparks.emission;emission.enabled=false;
            var shape=sparks.shape;shape.enabled=false;
            var drag=sparks.limitVelocityOverLifetime;drag.enabled=true;drag.drag=1.2f;
            var size=sparks.sizeOverLifetime;size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,.2f));
            var fade=sparks.colorOverLifetime;fade.enabled=true;
            var g=new Gradient();
            g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(1,.78f,.35f),.25f),new GradientColorKey(new Color(1,.38f,.08f),1)},
                new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,.6f),new GradientAlphaKey(0,1)});
            fade.color=g;
            var r=sparks.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial=Ink;r.renderMode=ParticleSystemRenderMode.Stretch;
            r.lengthScale=1.5f;r.velocityScale=.035f;
            sparks.Play();
        }
        var rng=new System.Random(Showers*7919);
        float R()=>(float)rng.NextDouble();
        for(int i=0;i<42;i++)
        {
            var v=new Vector3(R()*2-1,R()*.9f+.15f,R()*2-1).normalized*(2.4f+R()*4.2f);
            sparks.Emit(new ParticleSystem.EmitParams{position=at,velocity=v,startLifetime=.25f+R()*.4f,startSize=.016f+R()*.018f,startColor=Color.white},1);
        }
        // The flash: a few large, very short-lived motes at the contact.
        for(int i=0;i<3;i++)
            sparks.Emit(new ParticleSystem.EmitParams{position=at,velocity=Vector3.zero,startLifetime=.06f,startSize=.32f-i*.08f,startColor=new Color(1,1,.92f)},1);
    }
}
