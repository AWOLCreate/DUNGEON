using System.Collections.Generic;
using UnityEngine;

// The dust of the throne hall. Nobody has swept its floor since the kingdom fell: it rolls away from where the Sovereign
// lands, hangs in the wake of his wave, and runs off his mantle when he rises. HallDust.shader draws it.
public static class SovereignDust
{
    const int Most=360;
    static ParticleSystem cloud;static readonly List<Light> lamps=new();static float asked=-99;
    static bool Ready()
    {
        if(cloud)return true;
        var kit=ThroneHallKit.Live;if(!kit || !kit.dust)return false;
        cloud=new GameObject("Dust of the hall").AddComponent<ParticleSystem>();cloud.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=cloud.main;main.maxParticles=Most;main.simulationSpace=ParticleSystemSimulationSpace.World;main.playOnAwake=false;main.gravityModifier=0;
        var emission=cloud.emission;emission.enabled=false;var shape=cloud.shape;shape.enabled=false;
        // Thrown out hard, it is stopped by the air at once and then only drifts, spreads and thins.
        var air=cloud.limitVelocityOverLifetime;air.enabled=true;air.limit=99;air.dampen=0;air.drag=3.4f;air.multiplyDragByParticleSize=false;air.multiplyDragByParticleVelocity=false;
        var size=cloud.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.45f,2.6f,2.6f),new Keyframe(.35f,.86f,.6f,.6f),new Keyframe(1,1.15f,.25f,.25f)));
        var ink=cloud.colorOverLifetime;ink.enabled=true;var g=new Gradient();
        g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.07f),new GradientAlphaKey(.62f,.45f),new GradientAlphaKey(0,1)});ink.color=g;
        var r=cloud.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=kit.dust;r.renderMode=ParticleSystemRenderMode.Billboard;r.maxParticleSize=1.6f;r.sortMode=ParticleSystemSortMode.Distance;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
        r.SetActiveVertexStreams(new List<ParticleSystemVertexStream>{ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV,ParticleSystemVertexStream.StableRandomX,ParticleSystemVertexStream.AgePercent,ParticleSystemVertexStream.Rotation});
        cloud.Play();return true;
    }
    // What the fires near a puff give it.
    static Color Lit(Vector3 at,Color more)
    {
        if(Time.time-asked>6 || Time.time<asked)
        {
            asked=Time.time;lamps.Clear();
            foreach(var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))if(l.type==LightType.Point && l.range>3)lamps.Add(l);
        }
        var sum=more;
        foreach(var l in lamps)
        {
            if(!l || !l.isActiveAndEnabled)continue;
            float d2=(l.transform.position-at).sqrMagnitude,r=l.range,k=1-d2*d2/(r*r*r*r);if(k<=0)continue;
            sum+=l.color.linear*(l.intensity*k*k/Mathf.Max(d2,.6f)*.45f);
        }
        return new Color(Mathf.Min(1,sum.r*.5f),Mathf.Min(1,sum.g*.5f),Mathf.Min(1,sum.b*.5f),1);
    }
    static void Puff(Vector3 at,Vector3 way,float size,float seconds,float thick,Color more=default)
    {
        var c=Lit(at,more);c.a=thick;
        // The vertex colour is carried as it is: the shader wants light, not a picture's colour.
        cloud.Emit(new ParticleSystem.EmitParams{position=at,velocity=way,startSize=size,startLifetime=seconds,startColor=c,rotation=Random.Range(0,360f),angularVelocity=Random.Range(-14f,14f)},1);
    }
    static Vector3 Round(float turn)=>new(Mathf.Cos(turn),0,Mathf.Sin(turn));
    // Where he comes down: a ring that is flung out along the floor, and a little that goes up.
    public static void Land(Vector3 at,float reach)
    {
        if(!Ready())return;
        for(int i=0;i<56;i++)
        {
            float a=(i+Random.value)*Mathf.PI/28;var d=Round(a);float size=Random.Range(1.1f,2.4f),fling=Random.Range(.5f,1)*reach*2.6f;
            Puff(at+d*Random.Range(.3f,.8f)+Vector3.up*size*.18f,d*fling+Vector3.up*Random.Range(.1f,.7f),size,Random.Range(1.3f,2.8f),Random.Range(.55f,.95f));
        }
        for(int i=0;i<12;i++)Puff(at+Round(i*.7f)*.35f+Vector3.up*.3f,Round(i*.7f)*1.1f+Vector3.up*Random.Range(1.2f,4.2f),Random.Range(1f,1.9f),Random.Range(1.2f,2.4f),.62f);
    }
    // What a wave leaves behind it, here and now: called as it runs. more: the light of the wave itself.
    public static void Wake(Vector3 at,float radius,float speed,int count,Color more=default)
    {
        if(!Ready())return;
        for(int i=0;i<count;i++){var d=Round(Random.value*Mathf.PI*2);float size=Random.Range(1f,2f);Puff(at+d*(radius-.25f)+Vector3.up*size*.16f,d*speed*Random.Range(.25f,.6f)+Vector3.up*Random.Range(.1f,.5f),size,Random.Range(1f,2.1f),Random.Range(.45f,.80f),more);}
    }
    // A tread, a blade in the floor, or what falls from his shoulders as he stands up.
    public static void Stir(Vector3 at,int count,float lift)
    {
        if(!Ready())return;
        for(int i=0;i<count;i++){var d=Round(Random.value*Mathf.PI*2);float size=Random.Range(.5f,1.05f);Puff(at+d*.22f+Vector3.up*size*.15f,d*Random.Range(.5f,1.7f)+Vector3.up*Random.Range(.1f,.6f)*lift,size,Random.Range(1f,2.1f),Random.Range(.28f,.50f));}
    }
}
