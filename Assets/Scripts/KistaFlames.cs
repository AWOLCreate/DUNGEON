using System.Collections.Generic;
using UnityEngine;

// Every fire of Kista burns as those of the throne hall do: a real fire, simulated (Art/ThroneHall/flame.py), on a card that
// turns to the eye, in the fire's own colour and as high as the fire stands; a few sparks rise from it. Without the hall's
// pieces the old tongues of flame are kept.
public sealed partial class KistaWorld
{
    readonly Dictionary<Light,(MeshRenderer fire,MeshRenderer coals)> blazes=new();
    static Material blaze,ember;static Mesh card,heap;
    // foot: how far below the lamp the coals lie. Null when there is no such flame to be had.
    public static MeshRenderer Blaze(Transform source,float foot,float wide,float tall)
    {
        var kit=ThroneHallKit.Live;if(!kit || !kit.flame)return null;
        if(!blaze){blaze=new Material(kit.flame){name="Fire",hideFlags=HideFlags.DontSave};blaze.SetFloat("_Own",1);}
        if(!card)
        {
            // Three tongues, each at another moment of the same fire: a tall one and two lower beside it.
            var foot_=new List<Vector3>();var corner=new List<Vector2>();var make=new List<Vector4>();var tris=new List<int>();
            foreach(var (at_,size,when) in new[]{(new Vector3(0,0,0),new Vector2(1,1),0f),(new Vector3(.13f,0,.07f),new Vector2(.86f,.74f),.37f),(new Vector3(-.12f,0,-.06f),new Vector2(.80f,.62f),.69f)})
            {
                int k=foot_.Count;tris.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3});for(int c=0;c<4;c++){foot_.Add(at_);corner.Add(new Vector2(c&1,c>>1));make.Add(new Vector4(size.x,size.y,when,0));}
            }
            card=new Mesh{name="Fire",hideFlags=HideFlags.DontSave};card.SetVertices(foot_);card.SetUVs(0,corner);card.SetUVs(1,make);card.SetTriangles(tris,0);card.bounds=new Bounds(new Vector3(0,.9f,0),new Vector3(2.2f,2.4f,2.2f));
        }
        var o=new GameObject("Fire");o.transform.SetParent(source,false);var at=source.position-Vector3.up*foot;o.transform.SetPositionAndRotation(at,Quaternion.Euler(0,(at.x*37+at.z*91)%360,0));
        // The size of the card is the size of its object: the shader reads it there.
        var s=source.lossyScale;o.transform.localScale=new Vector3(wide/Mathf.Max(.01f,s.x),tall/Mathf.Max(.01f,s.y),wide/Mathf.Max(.01f,s.z));
        o.AddComponent<MeshFilter>().sharedMesh=card;var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=blaze;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;return r;
    }
    // What it burns on: a heap of broken coals, highest in the middle.
    static MeshRenderer Coals(Transform source,float foot)
    {
        if(!ember){var s=Resources.Load<Shader>("Shaders/Coals");if(!s)return null;ember=new Material(s){name="Coals",hideFlags=HideFlags.DontSave};}
        if(!heap)
        {
            var dice=new System.Random(11);float D(float a,float b)=>a+(b-a)*(float)dice.NextDouble();var at=new List<Vector3>();var up=new List<Vector3>();var ink=new List<Color>();var tris=new List<int>();
            for(int i=0;i<26;i++)
            {
                float r=.44f*Mathf.Sqrt((i+.5f)/26),a=i*2.4f+D(-.3f,.3f),size=D(.060f,.092f),lone=D(0,1);var o=new Vector3(r*Mathf.Cos(a),.012f+.115f*(1-r*r/.2f)+D(-.012f,.012f),r*Mathf.Sin(a));var turn=Quaternion.Euler(D(0,360),D(0,360),D(0,360));
                // A lump: a box whose corners were knocked about.
                var c=new Vector3[8];for(int k=0;k<8;k++)c[k]=o+turn*(new Vector3((k&1)*2-1,(k&2)-1,(k&4)/2-1)*size*.62f+new Vector3(D(-1,1),D(-1,1),D(-1,1))*size*.24f);
                foreach(var f in new[]{new[]{0,2,3,1},new[]{4,5,7,6},new[]{0,1,5,4},new[]{2,6,7,3},new[]{0,4,6,2},new[]{1,3,7,5}})
                    foreach(var (p,q,s) in new[]{(f[0],f[1],f[2]),(f[0],f[2],f[3])})
                    {
                        Vector3 A=c[p],B=c[q],C=c[s],n=Vector3.Cross(B-A,C-A).normalized;bool good=Vector3.Dot(n,(A+B+C)/3-o)>0;if(!good){n=-n;(B,C)=(C,B);}
                        foreach(var v in new[]{A,B,C}){tris.Add(at.Count);at.Add(v);up.Add(n);ink.Add(new Color(lone,Mathf.Clamp01((v.y-o.y)/size*.6f+.5f),0));}
                    }
            }
            heap=new Mesh{name="Coals",hideFlags=HideFlags.DontSave};heap.SetVertices(at);heap.SetNormals(up);heap.SetColors(ink);heap.SetTriangles(tris,0);heap.RecalculateBounds();
        }
        var g=new GameObject("Coals");g.transform.SetParent(source,false);var stand=source.position-Vector3.up*foot;g.transform.SetPositionAndRotation(stand,Quaternion.Euler(0,(stand.x*53+stand.z*29)%360,0));
        g.AddComponent<MeshFilter>().sharedMesh=heap;var m=g.AddComponent<MeshRenderer>();m.sharedMaterial=ember;m.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;return m;
    }
    // How it burns now: its colour, and how high it stands (0 embers, 1 as ever, up to 1.5 when the royal fires flare).
    public static void Burn(MeshRenderer fire,Color ink,float high)
    {
        uint Byte(float v)=>(uint)Mathf.Clamp(Mathf.RoundToInt(v*255),0,255);
        fire.SetShaderUserValue(Byte(ink.r)|Byte(ink.g)<<8|Byte(ink.b)<<16|Byte(high/1.5f)<<24);
    }
    // Turns the tongues of flame of a brazier into the sparks of a real fire.
    void Kindle(Light lamp,ParticleSystem ps)
    {
        var fire=Blaze(lamp.transform,.21f,1.30f,2.0f);if(!fire)return;
        var coals=Coals(lamp.transform,.225f);blazes[lamp]=(fire,coals);Burn(fire,lamp.color,1);if(coals)Burn(coals,lamp.color,1);
        var main=ps.main;main.startSize3D=false;main.startRotation=0;main.startLifetime=new ParticleSystem.MinMaxCurve(.9f,2.1f);main.startSpeed=new ParticleSystem.MinMaxCurve(.5f,1.5f);main.startSize=new ParticleSystem.MinMaxCurve(.006f,.013f);main.maxParticles=7;main.simulationSpace=ParticleSystemSimulationSpace.World;main.gravityModifier=-.03f;
        var emission=ps.emission;emission.rateOverTime=2.4f;
        var shape=ps.shape;shape.radius=.2f;shape.angle=9;shape.position=new Vector3(0,0,-.2f);
        var stir=ps.noise;stir.enabled=true;stir.strength=.45f;stir.frequency=.9f;
        ps.GetComponent<ParticleSystemRenderer>().renderMode=ParticleSystemRenderMode.Billboard;
    }
}
