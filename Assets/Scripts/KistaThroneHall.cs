using UnityEngine;

public sealed partial class KistaWorld
{
    // Braziers that light the great hall from end to end: seen from the door they burn as well as from the throne.
    readonly System.Collections.Generic.HashSet<Light> hallLamps=new();
    // The Last Sovereign's hall (ThroneHall, Art/ThroneHall). The solids are those the hall has always had, so everything that
    // was ever measured about the fight still holds: the walls, five piers a side, the stair, the dais, the throne and the
    // braziers; and what is new and solid to the eye is solid to the foot: the piers' halves at the ends, the portal, the feet
    // of the statues, and the body of the dais.
    void GrandHall(KistaPlan.Room r)
    {
        float x=r.width/2,z=r.length/2,h=r.height;
        Box(new(0,-.15f,0),new(r.width,.3f,r.length));
        for(int i=0;i<4;i++)
        {
            float angle=90*i,span=i%2==0?x:z,dist=i%2==0?z:x;var rot=Quaternion.Euler(0,angle,0);float gap=string.IsNullOrEmpty(r.ports[i].link)?0:4;
            for(int sign=-1;sign<=1;sign+=2)Box(rot*new Vector3(sign*(span+gap)/2,h/2,dist),new(span-gap,h,.69f),angle);
        }
        var hall=ThroneHall.Raise(group);leaves.AddRange(hall.leaves);Husk(x,z,h);
        foreach(var lamp in hall.lamps){hallLamps.Add(lamp);Box(group.InverseTransformPoint(lamp.transform.position)+Vector3.up*(.69f-ThroneHall.FlameHeight),new(.94f,1.38f,.94f));Sparks(lamp);}
        foreach(int s in new[]{-1,1})
        {
            for(int k=-2;k<=2;k++)Box(new(s*13,12,k*10),new(3.45f,24,3.45f));
            foreach(int end in new[]{-1,1})Box(new(s*13,12,end*z),new(3.45f,24,3.45f));
            Box(new(s*6.33f,5.6f,-z+.89f),new(4.46f,11.2f,1.12f));
            for(int k=-3;k<3;k++)Box(new(s*19.45f,2.8f,k*10+5),new(1.1f,5.6f,2.04f));
            Box(new(s*7.3f,4.8f,28.35f),new(2.04f,5.6f,1.92f));
        }
        // The dais and the stair, and what is under them.
        Box(new(0,1.85f,25),new(20,.3f,10));Box(new(0,.85f,25),new(20,1.7f,10));
        for(int i=0;i<12;i++)
        {
            float top=(i+1)/6f;Box(new(0,top-.15f,14.25f+i*.5f),new(12,.3f,.5f));
            if(top>.35f)Box(new(0,(top-.3f)*.5f,14.25f+i*.5f),new(12,top-.3f,.5f));
        }
        Box(new(0,3,25),new(3,2,2));
    }
    // The hall is built to be seen from within. From anywhere else (over the wall of a roofless court) it is the plain dark block
    // it always was: the outer faces of its walls and its roof, with a gap where the passage comes in. The same block a little
    // larger is turned inwards round all of it, so that a hair's breadth between two stones is dark and never a spark of sky.
    void Husk(float x,float z,float h)
    {
        var at=new System.Collections.Generic.List<Vector3>();var tris=new System.Collections.Generic.List<int>();
        void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d){int k=at.Count;at.Add(a);at.Add(b);at.Add(c);at.Add(d);tris.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
        void Block(float X,float Z,float H,float L)
        {
            Face(new(-X,H,-Z),new(-X,H,Z),new(X,H,Z),new(X,H,-Z));
            Face(new(X,L,-Z),new(X,H,-Z),new(X,H,Z),new(X,L,Z));Face(new(-X,L,Z),new(-X,H,Z),new(-X,H,-Z),new(-X,L,-Z));Face(new(X,L,Z),new(X,H,Z),new(-X,H,Z),new(-X,L,Z));
            // The door end, round the passage (its walls and roof are thicker than the edge of the gap).
            const float W=3.05f,T=6.2f;Face(new(-X,L,-Z),new(-X,H,-Z),new(-W,H,-Z),new(-W,L,-Z));Face(new(W,L,-Z),new(W,H,-Z),new(X,H,-Z),new(X,L,-Z));Face(new(-W,T,-Z),new(-W,H,-Z),new(W,H,-Z),new(W,T,-Z));
        }
        Block(x+.345f,z+.345f,h+.4f,-.45f);
        int outer=tris.Count;Block(x+1.1f,z+.42f,h+.5f,-.5f);for(int i=outer;i<tris.Count;i+=3)(tris[i+1],tris[i+2])=(tris[i+2],tris[i+1]);
        var m=new Mesh{name="Husk"};m.SetVertices(at);m.SetTriangles(tris,0);m.RecalculateNormals();m.RecalculateBounds();generated.Add(m);
        var o=new GameObject("Husk");o.transform.SetParent(group,false);o.AddComponent<MeshFilter>().sharedMesh=m;var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=kit["Vault"].GetComponentInChildren<MeshRenderer>().sharedMaterial;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    // The fire itself is one of ThroneHall's cards; the lamp flickers with every other (Update). These are the few sparks it
    // throws up.
    void Sparks(Light lamp)
    {
        var ps=lamp.gameObject.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.startLifetime=new ParticleSystem.MinMaxCurve(.9f,2.1f);main.startSpeed=new ParticleSystem.MinMaxCurve(.5f,1.5f);main.startSize=new ParticleSystem.MinMaxCurve(.007f,.015f);main.maxParticles=9;main.simulationSpace=ParticleSystemSimulationSpace.World;main.gravityModifier=-.03f;
        var emission=ps.emission;emission.rateOverTime=3.2f;
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.24f;shape.angle=9;shape.rotation=new Vector3(-90,0,0);shape.position=new Vector3(0,-.45f,0);
        var stir=ps.noise;stir.enabled=true;stir.strength=.45f;stir.frequency=.9f;
        ps.GetComponent<ParticleSystemRenderer>().renderMode=ParticleSystemRenderMode.Billboard;
        sparks[2]=Heat(ps,lamp.color,sparks[2],true);ps.GetComponent<Renderer>().sharedMaterial=sparks[2];
        ps.Play();fires.Add((lamp,ps,2));
    }
}
