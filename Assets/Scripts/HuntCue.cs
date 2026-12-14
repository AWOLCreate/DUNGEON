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
        CombatFeedbackUI.ShowHitMarker();
    }
}
