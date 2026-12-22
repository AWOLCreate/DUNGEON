using System.Collections.Generic;
using UnityEngine;

// Section 47: what an intelligent group can do to the ruins' lights overnight. A group may put out selected ordinary fires
// (never the royal azure braziers, which belong to the blue torch progression). A fire put out stays out: like a cold fire
// it never relights by itself. The cup keeps a thin wisp of smoke and a smear of soot for the day after, so the change is
// told by fresh evidence, not by a message.
public sealed partial class KistaWorld
{
    public int PutOut {get;private set;}
    public int LitIn(int room)
    {
        int n=0;
        foreach(var f in fires)if(f.lamp && f.hue!=2 && RoomHolds(room,f.lamp.transform.position))n++;
        return n;
    }
    public bool RoomHolds(int room,Vector3 at)
    {
        if(room<0 || room>=rooms.Count || room>=plan.rooms.Count || !rooms[room])return false;
        var r=plan.rooms[room];var p=rooms[room].InverseTransformPoint(at);
        return Mathf.Abs(p.x)<r.width*.5f+.3f && Mathf.Abs(p.z)<r.length*.5f+.3f && p.y>-3 && p.y<r.height+1;
    }
    // Puts out up to max ordinary fires in a room; returns where they stood.
    public List<Vector3> Extinguish(int room,int max,string by)
    {
        var done=new List<Vector3>();
        for(int i=fires.Count-1;i>=0 && done.Count<max;i--)
        {
            var f=fires[i];
            if(!f.lamp || f.hue==2 || !RoomHolds(room,f.lamp.transform.position))continue;
            var source=f.lamp.gameObject;var cup=source.transform.parent;
            var at=source.transform.position;
            fires.RemoveAt(i);
            if(cup)cup.name="Cold FireCup (put out by "+by+")";
            Object.Destroy(source);
            Smoulder(cup?cup:transform,at);
            done.Add(at);PutOut++;Cold++;
        }
        if(done.Count>0)LightProbe.Refresh();
        return done;
    }
    static Material soot;
    static void Smoulder(Transform cup,Vector3 at)
    {
        var o=new GameObject("Smoulder");o.transform.SetParent(cup,true);o.transform.position=at;o.transform.rotation=Quaternion.Euler(-90,0,0);
        var ps=o.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.startLifetime=3.5f;main.startSpeed=.25f;main.startSize=new ParticleSystem.MinMaxCurve(.25f,.55f);main.maxParticles=24;
        main.startColor=new Color(.32f,.3f,.28f,.35f);main.gravityModifier=-.05f;main.loop=true;main.prewarm=true;
        var em=ps.emission;em.rateOverTime=4;
        var sh=ps.shape;sh.shapeType=ParticleSystemShapeType.Cone;sh.radius=.15f;sh.angle=8;
        var grow=ps.sizeOverLifetime;grow.enabled=true;grow.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.6f,1,1.6f));
        if(!soot){var b=Resources.Load<Material>("ExpeditionUnlit");soot=b?new Material(b):null;if(soot)soot.color=new Color(.25f,.24f,.23f,.5f);}
        if(!FxFire.Cloud(ps) && soot)ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=soot;
        ps.Play();
    }
}
