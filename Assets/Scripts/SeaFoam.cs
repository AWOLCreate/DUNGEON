using System;
using System.Collections.Generic;
using UnityEngine;

// The Drowned Cathedral's water, seen: spray, mist, rings on a pool, and the waves its bishop calls. One shared emitter for
// all the drops and one small mesh to a wave; nothing here hurts anybody, the caller asks a wave whom it has reached.
public static class SeaFoam
{
    static ParticleSystem drops,mist;static Material wet,soft;
    public static readonly Color Spray=new(.72f,.86f,.86f,.8f),Deep=new(.16f,.42f,.44f,.75f),Bile=new(.52f,.66f,.38f,.7f);
    public static int Splashes {get;private set;}
    // A soft round blot, drawn once.
    static Texture2D Blot()
    {
        const int n=32;var t=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Drop",hideFlags=HideFlags.DontSave,wrapMode=TextureWrapMode.Clamp};var px=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){float d=new Vector2((x+.5f)/n*2-1,(y+.5f)/n*2-1).magnitude;float a=Mathf.Clamp01(1-d);px[x+y*n]=new Color32(255,255,255,(byte)(a*a*(3-2*a)*255));}
        t.SetPixels32(px);t.Apply(false,true);return t;
    }
    // What every drop and wisp is drawn with: it takes its light from what is near.
    public static Material Soft
    {
        get{if(!soft){var s=Resources.Load<Shader>("Shaders/SeaMist");soft=new Material(s?s:HuntCue.Ink.shader){name="Sea spray",hideFlags=HideFlags.DontSave,mainTexture=Blot()};}return soft;}
    }
    static ParticleSystem Emitter(string name,int most,float gravity,ParticleSystemRenderMode mode)
    {
        var p=new GameObject(name).AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=p.main;main.maxParticles=most;main.simulationSpace=ParticleSystemSimulationSpace.World;main.gravityModifier=gravity;main.playOnAwake=false;
        var emission=p.emission;emission.enabled=false;var shape=p.shape;shape.enabled=false;
        var fade=p.colorOverLifetime;fade.enabled=true;var g=new Gradient();g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.8f,.4f),new GradientAlphaKey(0,1)});fade.color=g;
        var r=p.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=Soft;r.renderMode=mode;r.lengthScale=1.2f;r.velocityScale=.035f;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.maxParticleSize=3;
        p.Play();return p;
    }
    // Water thrown up from a place: how wide, how high, how much of it.
    public static void Splash(Vector3 at,float radius,float height,int count,Color? tint=null)
    {
        if(!AudioCuePlayer.Enabled(0))return;
        Splashes++;if(!drops)drops=Emitter("Sea spray",900,1,ParticleSystemRenderMode.Stretch);
        var c=tint??Spray;float up=Mathf.Sqrt(2*9.81f*Mathf.Max(.05f,height));
        for(int i=0;i<count;i++)
        {
            float a=UnityEngine.Random.value*Mathf.PI*2,k=Mathf.Sqrt(UnityEngine.Random.value);var o=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            drops.Emit(new ParticleSystem.EmitParams{position=at+o*(radius*k*.6f),velocity=o*(radius*(.5f+k))+Vector3.up*(up*UnityEngine.Random.Range(.35f,1)),startLifetime=UnityEngine.Random.Range(.5f,.9f)*Mathf.Clamp(up/5,.7f,1.6f),startSize=UnityEngine.Random.Range(.05f,.17f)*Mathf.Clamp(height*.5f,.6f,1.7f),startColor=c},1);
        }
        Mist(at,radius*.8f,Mathf.CeilToInt(count*.12f),new Color(c.r,c.g,c.b,.16f));
    }
    // What hangs in the air afterwards.
    public static void Mist(Vector3 at,float radius,int count,Color? tint=null)
    {
        if(!AudioCuePlayer.Enabled(0))return;
        if(!mist)mist=Emitter("Sea mist",220,-.01f,ParticleSystemRenderMode.Billboard);
        var c=tint??new Color(.62f,.76f,.76f,.14f);
        for(int i=0;i<count;i++)
        {
            // It stands on the water, not half in it: the surface would cut it off in a line.
            float size=radius*UnityEngine.Random.Range(.6f,1.3f);var o=UnityEngine.Random.insideUnitSphere*radius;o.y=Mathf.Abs(o.y)*.5f;
            mist.Emit(new ParticleSystem.EmitParams{position=at+o+Vector3.up*(size*.42f),velocity=new Vector3(o.x*.3f,UnityEngine.Random.Range(.15f,.6f),o.z*.3f),startLifetime=UnityEngine.Random.Range(1.2f,2.6f),startSize=size,startColor=c},1);
        }
    }
    // The transparent water the pools use, one copy for everything that moves (its own colour through a property block).
    public static Material Water()
    {
        if(wet)return wet;
        var asset=Resources.Load<Material>("World/Cathedral/Water");
        return wet=new Material(asset?asset:HuntCue.Ink){name="Moving water",hideFlags=HideFlags.DontSave};
    }
    static readonly int BaseColor=Shader.PropertyToID("_BaseColor"),PlainColor=Shader.PropertyToID("_Color");
    static MaterialPropertyBlock block;
    public static void Tint(Renderer r,Color c){if(!r)return;block??=new();block.SetColor(BaseColor,c);block.SetColor(PlainColor,c);r.SetPropertyBlock(block);}
    // A flat ring or disc lying on the water, for marks and ripples: radius 1, scaled by whoever holds it.
    static readonly Dictionary<int,Mesh> rings=new();
    public static Mesh Ring(float inner)
    {
        int key=Mathf.RoundToInt(inner*100);if(rings.TryGetValue(key,out var m) && m)return m;
        const int n=48;var v=new Vector3[n*2+2];var uv=new Vector2[v.Length];var t=new int[n*6];
        for(int i=0;i<=n;i++){float a=i*Mathf.PI*2/n;var o=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));v[i*2]=o*inner;v[i*2+1]=o;uv[i*2]=new Vector2(i/(float)n*8,0);uv[i*2+1]=new Vector2(i/(float)n*8,1);}
        for(int i=0;i<n;i++){int a=i*2,k=i*6;t[k]=a;t[k+1]=a+2;t[k+2]=a+1;t[k+3]=a+1;t[k+4]=a+2;t[k+5]=a+3;}
        m=new Mesh{name="Ring",hideFlags=HideFlags.DontSave,vertices=v,uv=uv,triangles=t};m.RecalculateNormals();m.RecalculateBounds();return rings[key]=m;
    }
    // Three arms of foam winding in to the middle, for a whirl on the water: radius 1.
    static Mesh spiral;
    public static Mesh Spiral()
    {
        if(spiral)return spiral;
        const int n=40;var v=new List<Vector3>();var t=new List<int>();
        for(int arm=0;arm<3;arm++)for(int i=0;i<=n;i++)
        {
            float k=i/(float)n,a=arm*Mathf.PI*2/3+k*Mathf.PI*2.3f,r=Mathf.Lerp(1,.08f,Mathf.Pow(k,.8f)),w=.075f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(k*.96f+.02f));
            var o=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));v.Add(o*(r-w));v.Add(o*(r+w));
            if(i==n)continue;
            int q=v.Count-2;t.Add(q);t.Add(q+1);t.Add(q+2);t.Add(q+1);t.Add(q+3);t.Add(q+2);
        }
        spiral=new Mesh{name="Whirl",hideFlags=HideFlags.DontSave};spiral.SetVertices(v);spiral.SetUVs(0,v.ConvertAll(p=>new Vector2(p.x,p.z)));spiral.SetTriangles(t,0);
        spiral.RecalculateNormals();spiral.RecalculateBounds();return spiral;
    }
    public static GameObject Mark(string name,Vector3 at,float radius,float inner,Color c,Transform parent=null)
    {
        var o=new GameObject(name);o.transform.SetParent(parent,false);o.transform.position=at;o.transform.localScale=new Vector3(radius,1,radius);
        o.AddComponent<MeshFilter>().sharedMesh=Ring(inner);var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=Water();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;Tint(r,c);return o;
    }
}

// A wall of water going somewhere: a curved front, foam along its lip. It dies at 'reach', sinks as it goes and asks 'open'
// about every metre of its length whether the way is clear, so whoever stands behind a pier stays dry.
public sealed class SeaWave : MonoBehaviour
{
    public float speed,reach,width,height,thick=1.1f,bend;
    public Action<Health,SeaWave> Hit;
    // Whether water may pass from one place on the floor to another. Null: nothing stops it.
    public Func<Vector3,Vector3,bool> Open;
    public float Gone {get;private set;}
    public int Reached {get;private set;}
    public Vector3 Direction=>transform.forward;
    readonly HashSet<Health> struck=new();
    const int Across=21;
    Mesh mesh;Vector3[] at;Vector3[] rest;float[] tall;bool[] stopped;Vector3 from;float born;Renderer skin;
    public static readonly List<SeaWave> Live=new();
    // from: on the floor, the middle of the front. bend: how far its ends hang back (metres), so a crescent opens forward or back.
    public static SeaWave Send(Vector3 from,Vector3 way,float width,float height,float speed,float reach,float bend=0,float thick=1.1f)
    {
        way.y=0;var o=new GameObject("Wave");o.transform.SetPositionAndRotation(from,Quaternion.LookRotation(way.sqrMagnitude>.001f?way.normalized:Vector3.forward));
        var w=o.AddComponent<SeaWave>();w.width=width;w.height=height;w.speed=speed;w.reach=reach;w.bend=bend;w.thick=thick;w.Raise();return w;
    }
    void Raise()
    {
        from=transform.position;born=Time.time;stopped=new bool[Across];tall=new float[Across];
        // Five points to a section, back to front: a long back, a lip that leans over, a steep face.
        at=new Vector3[Across*5];rest=new Vector3[at.Length];var uv=new Vector2[at.Length];var t=new List<int>();
        for(int i=0;i<Across;i++)
        {
            float u=i/(Across-1f)*2-1,x=u*width*.5f,z=-bend*u*u,h=height*Mathf.Pow(Mathf.Clamp01(1-Mathf.Abs(u)),.35f);tall[i]=h;
            var p=new[]{new Vector3(x,0,z-thick*1.6f),new Vector3(x,h*.55f,z-thick*.7f),new Vector3(x,h,z-thick*.05f),new Vector3(x,h*.80f,z+thick*.32f),new Vector3(x,0,z+thick*.18f)};
            for(int k=0;k<5;k++){rest[i*5+k]=p[k];uv[i*5+k]=new Vector2(u*width*.25f,k*.25f);}
        }
        for(int i=0;i<Across-1;i++)for(int k=0;k<4;k++){int a=i*5+k,b=a+5;t.Add(a);t.Add(a+1);t.Add(b);t.Add(b);t.Add(a+1);t.Add(b+1);}
        Array.Copy(rest,at,at.Length);mesh=new Mesh{name="Wave",vertices=at,uv=uv};mesh.SetTriangles(t,0);mesh.MarkDynamic();mesh.RecalculateNormals();mesh.RecalculateBounds();
        gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;skin=gameObject.AddComponent<MeshRenderer>();skin.sharedMaterial=SeaFoam.Water();skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;SeaFoam.Tint(skin,new Color(.24f,.50f,.50f,.82f));
        Live.Add(this);Shape(0);
    }
    void OnDestroy(){Live.Remove(this);if(mesh)Destroy(mesh);}
    // How high the water stands at a share of its life: it rears, holds and sinks away.
    float Swell(float k)=>Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.time-born)/.25f))*(1-Mathf.SmoothStep(.78f,1,k));
    void Shape(float k)
    {
        float s=Swell(k);
        for(int i=0;i<Across;i++)
        {
            float sink=stopped[i]?0:1;float flutter=1+.07f*Mathf.Sin(Time.time*9+i*1.7f);
            for(int j=0;j<5;j++){int n=i*5+j;var p=rest[n];p.y=Mathf.MoveTowards(at[n].y,p.y*s*sink*flutter,stopped[i]?Time.deltaTime*6:99);at[n]=p;}
        }
        mesh.vertices=at;mesh.RecalculateNormals();mesh.RecalculateBounds();
    }
    void Update()
    {
        float step=speed*Time.deltaTime;var was=transform.position;Gone+=step;transform.position=was+transform.forward*step;
        float k=Gone/Mathf.Max(.1f,reach);
        // Each metre of the front stops for good at the first thing that will not let it by.
        if(Open!=null)for(int i=0;i<Across;i++)
        {
            if(stopped[i])continue;
            var lip=transform.TransformPoint(rest[i*5+4]);lip.y=from.y;var back=lip-transform.forward*Mathf.Max(step,.4f);
            if(Open(back,lip))continue;
            stopped[i]=true;SeaFoam.Splash(lip+Vector3.up*height*.5f,.5f,height*1.4f,5);
        }
        Shape(k);
        if(UnityEngine.Random.value<Time.deltaTime*26){int i=UnityEngine.Random.Range(1,Across-1);if(!stopped[i])SeaFoam.Splash(transform.TransformPoint(at[i*5+2]),.35f,.5f,3);}
        if(k<.97f)foreach(var h in RoyalHazard.Party())
        {
            if(!h || h.IsDead || struck.Contains(h) || !Over(h.transform.position))continue;
            struck.Add(h);Reached++;Hit?.Invoke(h,this);
        }
        if(k>=1)Destroy(gameObject);
    }
    // Whether the front stands on somebody at these feet: jumped over, stopped short of or already past, it does not.
    public bool Over(Vector3 feet)
    {
        var p=transform.InverseTransformPoint(feet);float u=p.x/(width*.5f);if(Mathf.Abs(u)>.96f)return false;
        float z=p.z+bend*u*u;if(z<-thick*.9f || z>thick*.45f)return false;
        int i=Mathf.Clamp(Mathf.RoundToInt((u+1)*.5f*(Across-1)),0,Across-1);if(stopped[i])return false;
        return p.y<tall[i]*Swell(Gone/Mathf.Max(.1f,reach))*.72f && p.y>-1.6f;
    }
}
