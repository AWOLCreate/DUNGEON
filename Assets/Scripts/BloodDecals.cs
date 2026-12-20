using System.Collections.Generic;
using UnityEngine;

// Section 32: pooled blood marks. A thin quad laid on the ground hit by a raycast, aligned to the surface normal, varied in
// size and rotation, darkening as it ages and fading before it expires. At most InjuryTuning.decalPool exist: the oldest is
// reused first. A mark whose ground is destroyed is released; one whose ground is deactivated (a kept, unloaded tile) is hidden until it
// returns. Neither touches the scent records in ScentLedger (they follow their own anchor rule).
// Marks on moving bodies (a collider with a Rigidbody) ride with them. All cosmetic: gameplay truth is ScentLedger.
public static class BloodDecals
{
    sealed class Mark
    {
        public GameObject go;public Renderer skin;public Collider ground;
        public float born,until;
    }
    static readonly List<Mark> live=new();
    static readonly Stack<Mark> idle=new();
    static Mesh quad;static Material material;static Transform root;
    static MaterialPropertyBlock block;
    public static int Live=>live.Count;
    public static int Placed {get;private set;}
    public static int Recycled {get;private set;}
    public static int Culled {get;private set;}
    public static int Hidden {get;private set;}
    public static int Shown {get;private set;}
    public static int Visible{get{int n=0;foreach(var m in live)if(m.go && m.go.activeInHierarchy)n++;return n;}}
    // The newest mark (trials: where and how big it was laid).
    public static Transform Newest=>live.Count==0?null:live[^1].go.transform;
    public static readonly Color Fresh=new(.42f,.02f,.03f,.92f),Old=new(.16f,.02f,.02f,.85f);

    static void Ready()
    {
        if(!root)
        {
            // The scene that owned the old root is gone: so are its marks.
            live.Clear();idle.Clear();
            root=new GameObject("Blood").transform;
        }
        if(!quad)
        {
            quad=new Mesh{name="BloodQuad"};
            quad.vertices=new[]{new Vector3(-.5f,0,-.5f),new Vector3(-.5f,0,.5f),new Vector3(.5f,0,.5f),new Vector3(.5f,0,-.5f)};
            quad.uv=new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)};
            quad.triangles=new[]{0,1,2,0,2,3};
            quad.RecalculateNormals();quad.RecalculateBounds();
        }
        if(!material)
        {
            // Sprites/Default is always included and draws in URP without lighting: the colours are kept dark so it reads as
            // blood in a torch's light and does not glow in the dark.
            material=new Material(Shader.Find("Sprites/Default")){name="Blood",mainTexture=Splat(7),renderQueue=2460};
        }
        block??=new MaterialPropertyBlock();
    }
    // A blot with an uneven edge and a few satellite drops (seeded: the same every run).
    public static Texture2D Splat(int seed)
    {
        const int n=64;
        var t=new Texture2D(n,n,TextureFormat.RGBA32,false){name="BloodSplat",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var rng=new System.Random(seed);
        var drops=new List<Vector3>();
        for(int i=0;i<6;i++){float a=(float)rng.NextDouble()*6.283f,d=.55f+(float)rng.NextDouble()*.35f;drops.Add(new Vector3(.5f+Mathf.Cos(a)*d*.5f,.5f+Mathf.Sin(a)*d*.5f,.03f+(float)rng.NextDouble()*.05f));}
        float ox=(float)rng.NextDouble()*50,oy=(float)rng.NextDouble()*50;
        var px=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float u=(x+.5f)/n,v=(y+.5f)/n,dx=u-.5f,dy=v-.5f;
            float r=Mathf.Sqrt(dx*dx+dy*dy)*2,ang=Mathf.Atan2(dy,dx);
            float edge=.62f+.22f*Mathf.PerlinNoise(ox+Mathf.Cos(ang)*1.7f,oy+Mathf.Sin(ang)*1.7f);
            float a=Mathf.Clamp01((edge-r)*14);
            foreach(var d in drops){float dd=Vector2.Distance(new Vector2(u,v),new Vector2(d.x,d.y));a=Mathf.Max(a,Mathf.Clamp01((d.z-dd)*60));}
            float pool=.75f+.25f*Mathf.PerlinNoise(ox+u*6,oy+v*6);
            byte b=(byte)(255*pool);
            px[y*n+x]=new Color32(b,b,b,(byte)(255*a));
        }
        t.SetPixels32(px);t.Apply(false,true);
        return t;
    }
    public static bool Place(Vector3 point,Vector3 normal,Collider ground,float size,float seconds,float turn)
    {
        Ready();
        Mark m=null;
        while(idle.Count>0 && (m==null || !m.go))m=idle.Pop();
        if((m==null || !m.go) && live.Count>=Mathf.Max(8,InjuryTuning.Live.decalPool)){m=live[0];live.RemoveAt(0);Recycled++;}
        if(m==null || !m.go)
        {
            var go=new GameObject("Blood Mark");
            go.AddComponent<MeshFilter>().sharedMesh=quad;
            var r=go.AddComponent<MeshRenderer>();
            r.sharedMaterial=material;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
            m=new Mark{go=go,skin=r};
        }
        var t=m.go.transform;
        var parent=ground && ground.attachedRigidbody?ground.attachedRigidbody.transform:root;
        t.SetParent(parent,false);
        var up=normal.sqrMagnitude>.01f?normal.normalized:Vector3.up;
        t.SetPositionAndRotation(point+up*.012f,Quaternion.FromToRotation(Vector3.up,up)*Quaternion.AngleAxis(turn,Vector3.up));
        var lossy=parent?parent.lossyScale:Vector3.one;
        t.localScale=new Vector3(size/Mathf.Max(.001f,lossy.x),1,size/Mathf.Max(.001f,lossy.z));
        m.ground=ground;m.born=Time.time;m.until=Time.time+seconds;
        m.go.SetActive(true);
        Tint(m,0);
        live.Add(m);Placed++;
        return true;
    }
    // How fresh a mark looks at this share of its life (1 new, 0 gone): its red times its opacity, against a new mark.
    public static float Visibility(float age01){var c=Colour(age01);return c.r*c.a/(Fresh.r*Fresh.a);}
    static Color Colour(float age01)
    {
        age01=Mathf.Clamp01(age01);
        var c=Color.Lerp(Fresh,Old,Mathf.SmoothStep(0,1,age01));
        if(age01>.8f)c.a*=1-(age01-.8f)/.2f;
        return c;
    }
    static void Tint(Mark m,float age01)
    {
        var c=Colour(age01);
        block.SetColor("_Color",c);
        m.skin.SetPropertyBlock(block);
    }
    // Ages, fades and releases marks. Called by InjuryDirector every frame.
    public static void Tick()
    {
        if(live.Count==0)return;
        if(!root){live.Clear();idle.Clear();return;}
        float now=Time.time;
        for(int i=live.Count-1;i>=0;i--)
        {
            var m=live[i];
            if(!m.go){live.RemoveAt(i);continue;}
            // Ground destroyed (an unloaded tile that is not kept): the mark goes. Ground only deactivated (a tile kept while
            // unloaded): the mark is hidden and keeps ageing, and shows again if its ground returns before it expires.
            bool gone=m.ground==null;
            if(now>=m.until || gone){if(gone)Culled++;Release(m);live.RemoveAt(i);continue;}
            bool away=!m.ground.gameObject.activeInHierarchy;
            if(away && m.go.activeSelf){m.go.SetActive(false);Hidden++;}
            else if(!away && !m.go.activeSelf){m.go.SetActive(true);Shown++;}
            if(away)continue;
            Tint(m,(now-m.born)/Mathf.Max(.01f,m.until-m.born));
        }
    }
    static void Release(Mark m){if(!m.go)return;m.go.SetActive(false);if(root)m.go.transform.SetParent(root,false);idle.Push(m);}
    // Ages a mark artificially (trials).
    public static void ExpireAll(){foreach(var m in live)m.until=Time.time;Tick();}
    public static float NewestAge=>live.Count==0?-1:Time.time-live[live.Count-1].born;
}
