using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// RR-006: the open ground in front of a dungeon's gate, made into a place. Ground that reads as earth and grass
// and runs on past the playable field into the fog, a forest standing round the field, low hills behind it, and
// weathered stones instead of grey boxes. The field itself is unchanged (the caravan, the gate, navigation); an
// invisible fence at its edge keeps the player inside, where the forest stands.
//
// Everything outside the field is drawn as a handful of combined meshes without colliders, so the whole surround
// costs a few draw calls.
public static class KistaApproach
{
    static Material ground,far,bark,leaves,darkLeaves,stone;
    static Mesh sphere,lump,cylinder;

    // Earth with grass through it: a tiling texture, so the ground has grain at any distance.
    public static Material Ground()
    {
        if(ground)return ground;
        ground=Lit("ApproachGround",Color.white);
        ground.mainTexture=Soil(256,7);
        ground.SetFloat("_Smoothness",.08f);
        return ground;
    }

    static Material Lit(string name,Color c)
    {
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,color=c};
        m.SetFloat("_Smoothness",.12f);
        return m;
    }

    // Periodic value noise, so the texture tiles without a seam.
    static float Noise(float x,float y,int period,int seed)
    {
        int x0=Mathf.FloorToInt(x),y0=Mathf.FloorToInt(y);
        float fx=x-x0,fy=y-y0;
        fx=fx*fx*(3-2*fx);fy=fy*fy*(3-2*fy);
        float H(int i,int j)
        {
            i=((i%period)+period)%period;j=((j%period)+period)%period;
            uint h=(uint)(i*374761393+j*668265263+seed*144665);
            h=(h^(h>>13))*1274126177;h^=h>>16;
            return (h&0xffff)/65535f;
        }
        float a=Mathf.Lerp(H(x0,y0),H(x0+1,y0),fx),b=Mathf.Lerp(H(x0,y0+1),H(x0+1,y0+1),fx);
        return Mathf.Lerp(a,b,fy);
    }

    static Texture2D Soil(int size,int seed)
    {
        var t=new Texture2D(size,size,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear,anisoLevel=4,name="ApproachSoil"};
        var earth=new Color(.33f,.27f,.19f);
        var dry=new Color(.42f,.37f,.24f);
        var grass=new Color(.25f,.33f,.15f);
        var deep=new Color(.17f,.25f,.11f);
        var px=new Color[size*size];
        for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float u=x/(float)size,v=y/(float)size;
                float patch=Noise(u*4,v*4,4,seed)*.6f+Noise(u*8,v*8,8,seed+1)*.4f;
                float fine=Noise(u*32,v*32,32,seed+2)*.5f+Noise(u*64,v*64,64,seed+3)*.5f;
                float blade=Noise(u*128,v*128,128,seed+4);
                var soil=Color.Lerp(earth,dry,Noise(u*16,v*16,16,seed+5));
                var green=Color.Lerp(deep,grass,blade);
                var c=Color.Lerp(soil,green,Mathf.SmoothStep(.35f,.62f,patch+(fine-.5f)*.25f));
                c*=.85f+.3f*fine;
                c.a=1;
                px[y*size+x]=c;
            }
        t.SetPixels(px);t.Apply(true);
        return t;
    }

    static void Shapes()
    {
        if(sphere)return;
        // Low-poly shapes: they suit the game's faceted look, and hundreds of trees stay cheap
        // (an icosphere of 42 vertices against Unity's sphere of 515).
        sphere=Ico(2);lump=Ico(1);
        var c=GameObject.CreatePrimitive(PrimitiveType.Cylinder);cylinder=c.GetComponent<MeshFilter>().sharedMesh;Object.Destroy(c);
        far=Lit("ApproachFarGround",new Color(.62f,.66f,.58f));far.mainTexture=Ground().mainTexture;
        bark=Lit("ApproachBark",new Color(.25f,.19f,.13f));
        leaves=Lit("ApproachLeaves",new Color(.2f,.31f,.15f));
        darkLeaves=Lit("ApproachLeavesDark",new Color(.13f,.22f,.12f));
        stone=Lit("ApproachStone",new Color(.46f,.44f,.4f));stone.mainTexture=Ground().mainTexture;stone.mainTextureScale=new Vector2(.35f,.35f);
    }

    // A unit-diameter icosphere, flat shaded (each face its own vertices).
    static Mesh Ico(int subdivisions)
    {
        float t=(1+Mathf.Sqrt(5))/2;
        var v=new List<Vector3>{new(-1,t,0),new(1,t,0),new(-1,-t,0),new(1,-t,0),new(0,-1,t),new(0,1,t),new(0,-1,-t),new(0,1,-t),new(t,0,-1),new(t,0,1),new(-t,0,-1),new(-t,0,1)};
        for(int i=0;i<v.Count;i++)v[i]=v[i].normalized*.5f;
        var f=new List<int>{0,11,5,0,5,1,0,1,7,0,7,10,0,10,11,1,5,9,5,11,4,11,10,2,10,7,6,7,1,8,3,9,4,3,4,2,3,2,6,3,6,8,3,8,9,4,9,5,2,4,11,6,2,10,8,6,7,9,8,1};
        for(int s=0;s<subdivisions;s++)
        {
            var cache=new Dictionary<long,int>();
            int Mid(int a,int b)
            {
                long key=a<b?((long)a<<32)|(uint)b:((long)b<<32)|(uint)a;
                if(cache.TryGetValue(key,out int m))return m;
                v.Add(((v[a]+v[b])*.5f).normalized*.5f);return cache[key]=v.Count-1;
            }
            var g=new List<int>();
            for(int i=0;i<f.Count;i+=3)
            {
                int a=f[i],b=f[i+1],c=f[i+2],ab=Mid(a,b),bc=Mid(b,c),ca=Mid(c,a);
                g.AddRange(new[]{a,ab,ca,b,bc,ab,c,ca,bc,ab,bc,ca});
            }
            f=g;
        }
        var pos=new Vector3[f.Count];var uv=new Vector2[f.Count];var tri=new int[f.Count];
        for(int i=0;i<f.Count;i++){pos[i]=v[f[i]];uv[i]=new Vector2(pos[i].x+pos[i].z,pos[i].y)+Vector2.one*.5f;tri[i]=i;}
        var mesh=new Mesh{name="Ico"+subdivisions,vertices=pos,uv=uv,triangles=tri};
        mesh.RecalculateNormals();mesh.RecalculateBounds();
        return mesh;
    }

    sealed class Batch
    {
        public readonly List<CombineInstance> parts=new();
        public void Add(Mesh mesh,Vector3 at,Quaternion turn,Vector3 size)=>parts.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(at,turn,size)});
        public void Build(Transform root,string name,Material mat,bool shadows)
        {
            if(parts.Count==0)return;
            var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};
            mesh.CombineMeshes(parts.ToArray(),true,true);
            mesh.RecalculateBounds();
            var o=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            o.transform.SetParent(root,false);
            o.GetComponent<MeshFilter>().sharedMesh=mesh;
            var r=o.GetComponent<MeshRenderer>();r.sharedMaterial=mat;
            r.shadowCastingMode=shadows?ShadowCastingMode.On:ShadowCastingMode.Off;
        }
    }

    // centre: the field's centre at ground level; half: half its size (x, z); gate: the gate's position (kept clear).
    public static void Dress(Transform root,Vector3 centre,Vector2 half,float groundTop,Vector3 gate,int seed)
    {
        Shapes();
        var rng=new System.Random(seed);
        float R(float a,float b)=>a+(float)rng.NextDouble()*(b-a);
        var holder=new GameObject("Kista approach surround").transform;
        holder.SetParent(root,false);

        // Ground past the field, into the fog. A little lower than the field tiles so the two never fight.
        var outer=GameObject.CreatePrimitive(PrimitiveType.Cube);
        outer.name="Outer ground";
        Object.Destroy(outer.GetComponent<Collider>());
        outer.transform.SetParent(holder,false);
        outer.transform.position=new Vector3(centre.x,groundTop-.08f,centre.z);
        outer.transform.localScale=new Vector3(900,.1f,900);
        var outerMat=new Material(far){name="ApproachOuterGround"};
        outerMat.mainTextureScale=new Vector2(900/6f,900/6f);
        outer.GetComponent<Renderer>().sharedMaterial=outerMat;
        outer.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;

        // An invisible fence at the edge of the field: the forest starts here.
        void Fence(Vector3 at,Vector3 size)
        {
            var f=new GameObject("Approach edge",typeof(BoxCollider));
            f.transform.SetParent(holder,false);f.transform.position=at;
            f.GetComponent<BoxCollider>().size=size;
        }
        Fence(centre+new Vector3(-half.x-1,3,0),new Vector3(2,6,half.y*2+4));
        Fence(centre+new Vector3(half.x+1,3,0),new Vector3(2,6,half.y*2+4));
        Fence(centre+new Vector3(0,3,-half.y-1),new Vector3(half.x*2+4,6,2));
        Fence(centre+new Vector3(0,3,half.y+1),new Vector3(half.x*2+4,6,2));

        var trunks=new Batch();var crowns=new Batch();var darkCrowns=new Batch();var hills=new Batch();var stones=new Batch();
        void Tree(Vector3 at,float scale)
        {
            float h=R(3.2f,5.5f)*scale;
            var turn=Quaternion.Euler(0,R(0,360),0);
            trunks.Add(cylinder,at+Vector3.up*h*.5f,turn,new Vector3(.32f*scale,h*.5f,.32f*scale));
            bool conifer=rng.NextDouble()<.45;
            var into=rng.NextDouble()<.5?crowns:darkCrowns;
            if(conifer)
            {
                // A spruce-like stack, narrowing upward.
                for(int k=0;k<4;k++)
                {
                    float w=(2.6f-k*.55f)*scale,y=h*.55f+k*1.05f*scale;
                    into.Add(lump,at+Vector3.up*y,turn,new Vector3(w,1.5f*scale,w));
                }
            }
            else
            {
                // A broad, lumpy crown.
                for(int k=0;k<5;k++)
                {
                    var off=new Vector3(R(-1,1),R(-.3f,.6f),R(-1,1))*1.1f*scale;
                    float w=R(2.2f,3.4f)*scale;
                    into.Add(lump,at+Vector3.up*(h+.6f*scale)+off,turn,new Vector3(w,w*R(.7f,.9f),w));
                }
            }
        }
        bool Clear(Vector3 p)=>Mathf.Abs(p.x-centre.x)>half.x+1.5f || Mathf.Abs(p.z-centre.z)>half.y+1.5f;
        // The forest: thick from the edge of the field outward, thinning with distance.
        for(int i=0;i<440;i++)
        {
            float a=R(0,Mathf.PI*2);
            float band=Mathf.Pow(R(0,1),1.6f)*55;
            var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            // Distance from the centre to the field's rectangle along this direction, then out into the forest.
            float edge=Mathf.Min(Mathf.Abs(dir.x)>1e-3f?(half.x+2)/Mathf.Abs(dir.x):1e6f,Mathf.Abs(dir.z)>1e-3f?(half.y+2)/Mathf.Abs(dir.z):1e6f);
            var p=centre+dir*(edge+band);
            p.y=groundTop;
            // The gate's wall is behind the gate; keep the trees off the facade.
            if(!Clear(p) || (p-gate).sqrMagnitude<20*20)continue;
            Tree(p,R(.85f,1.35f));
        }
        // A few trees inside the field, away from the caravan, the gate and the road between them.
        for(int i=0;i<10;i++)
        {
            var p=centre+new Vector3(R(-half.x*.92f,half.x*.92f),0,R(-half.y*.92f,half.y*.92f));
            p.y=groundTop;
            if((p-centre).sqrMagnitude<16*16 || (p-gate).sqrMagnitude<18*18 || Mathf.Abs(p.x-gate.x)<9)continue;
            Tree(p,R(.9f,1.2f));
            var c=new GameObject("Tree",typeof(CapsuleCollider));
            c.transform.SetParent(holder,false);c.transform.position=p+Vector3.up*2;
            var cap=c.GetComponent<CapsuleCollider>();cap.radius=.45f;cap.height=4;
        }
        // Low hills behind the forest, so the horizon has a shape before the fog takes it.
        for(int i=0;i<26;i++)
        {
            float a=i/26f*Mathf.PI*2+R(-.08f,.08f),d=R(150,230);
            var p=centre+new Vector3(Mathf.Cos(a)*d,groundTop-R(4,10),Mathf.Sin(a)*d);
            float w=R(70,120);
            hills.Add(sphere,p,Quaternion.Euler(0,R(0,360),0),new Vector3(w,R(26,48),w*R(.7f,1.1f)));
        }
        // Weathered stones half sunk in the grass, inside the field and along the forest edge.
        for(int i=0;i<40;i++)
        {
            Vector3 p=i<14
                ?centre+new Vector3(R(-half.x*.95f,half.x*.95f),0,R(-half.y*.95f,half.y*.95f))
                :centre+new Vector3(R(-half.x-8,half.x+8),0,R(-half.y-8,half.y+8));
            if((p-centre).sqrMagnitude<12*12 || (p-gate).sqrMagnitude<14*14)continue;
            p.y=groundTop-.15f;
            float s=R(.5f,1.6f);
            stones.Add(lump,p,Quaternion.Euler(R(-12,12),R(0,360),R(-12,12)),new Vector3(s*R(1,1.6f),s*R(.45f,.8f),s*R(.9f,1.4f)));
        }
        trunks.Build(holder,"Approach trunks",bark,true);
        crowns.Build(holder,"Approach crowns",leaves,true);
        darkCrowns.Build(holder,"Approach crowns, dark",darkLeaves,true);
        hills.Build(holder,"Approach hills",far,false);
        stones.Build(holder,"Approach stones",stone,true);
    }

    // The field's grey boxes (old pillars and boulders) become stones of the same footprint, so the paths and
    // the navigation around them stay as they are.
    public static void Weather(Transform root,Vector3 centre,Vector2 half)
    {
        Shapes();
        foreach(Transform t in root)
        {
            if(t.name!="Pillar")continue;
            var p=t.position;
            if(Mathf.Abs(p.y-centre.y)>6 || Mathf.Abs(p.x-centre.x)>half.x+1 || Mathf.Abs(p.z-centre.z)>half.y+1)continue;
            var mf=t.GetComponent<MeshFilter>();
            if(mf)mf.sharedMesh=sphere;
            var r=t.GetComponent<Renderer>();
            if(r)r.sharedMaterial=stone;
            var box=t.GetComponent<BoxCollider>();
            // A sphere fills less of the box than the cube did; widen the stone a little so it still fills it.
            t.localScale=Vector3.Scale(t.localScale,new Vector3(1.15f,1.1f,1.15f));
            if(box)box.size=new Vector3(1/1.15f,1/1.1f,1/1.15f);
            t.rotation=Quaternion.Euler(0,(p.x*37+p.z*11)%360,0);
        }
    }

    // The caravan's own furniture (its floor, the decision posts, the services' signs) was flat colour. Each keeps
    // its colour, which the posts use to show their state, and gains grain: a light wood texture that the colour
    // multiplies. Only untextured lit materials within the field are touched.
    static Texture2D grain;
    // Outside the dungeon (camp, guild hall) the caravan's deck and the controls on it kept Unity's default grey:
    // the same planks and grained wood as in the field, and the guild's selling ground becomes a red rug.
    public static void Planks()
    {
        var plank=Resources.Load<Material>("Breakables/Plank");
        if(!plank)return;
        GrainTexture();
        void Dress(Renderer r,Vector3 size,string name)
        {
            if(!r || r.sharedMaterial && r.sharedMaterial.mainTexture)return;
            var m=new Material(plank){name=name,mainTexture=grain};
            m.mainTextureScale=new Vector2(Mathf.Max(1,Mathf.Round(Mathf.Max(size.x,size.z)/1.2f)),1);
            m.SetFloat("_Smoothness",.15f);
            r.sharedMaterial=m;
        }
        var deck=GameObject.Find("CaravanFloor");
        if(deck)
        {
            var size=deck.transform.lossyScale;
            Dress(deck.GetComponent<Renderer>(),size,"CaravanDeck");
            // Boards about 30 cm wide running the deck's length, not one board stretched over it.
            if(deck.TryGetComponent<Renderer>(out var dr) && dr.sharedMaterial && dr.sharedMaterial.name=="CaravanDeck")
                dr.sharedMaterial.mainTextureScale=new Vector2(Mathf.Max(1,size.x/2.4f),Mathf.Max(1,size.z/1.2f));
        }
        foreach(var b in Object.FindObjectsByType<TravelButton>(FindObjectsSortMode.None))Dress(b.GetComponent<Renderer>(),b.transform.lossyScale,"ControlWood");
        foreach(var b in Object.FindObjectsByType<SellButton>(FindObjectsSortMode.None))Dress(b.GetComponent<Renderer>(),b.transform.lossyScale,"ControlWood");
        var sell=Object.FindAnyObjectByType<SellZone>();
        if(sell && sell.TryGetComponent<Renderer>(out var rug) && !(rug.sharedMaterial && rug.sharedMaterial.mainTexture))
        {
            var m=Lit("SellRug",new Color(.46f,.13f,.1f));
            m.mainTexture=grain;m.mainTextureScale=new Vector2(14,1);m.SetFloat("_Smoothness",0);
            rug.sharedMaterial=m;
        }
    }
    static void GrainTexture()
    {
        if(!grain)
        {
            const int n=128;
            grain=new Texture2D(n,n,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Repeat,name="ApproachGrain",anisoLevel=4};
            var px=new Color[n*n];
            for(int y=0;y<n;y++)
                for(int x=0;x<n;x++)
                {
                    float u=x/(float)n,v=y/(float)n;
                    // Long streaks along u, with knots and a little cross-grain.
                    float streak=Noise(u*2,v*24,24,31)*.6f+Noise(u*4,v*48,48,32)*.4f;
                    float knot=Noise(u*6,v*6,6,33);
                    float k=.78f+.22f*streak-(knot>.8f?(knot-.8f)*1.2f:0);
                    // Four boards to a tile, with a dark seam between them, so a deck reads as planks at a distance.
                    float seam=Mathf.Abs(v*4-Mathf.Round(v*4));
                    if(seam<.035f)k*=.45f+.55f*seam/.035f;
                    px[y*n+x]=new Color(k,k*.97f,k*.93f,1);
                }
            grain.SetPixels(px);grain.Apply(true);
        }
    }
    public static void Grain(Vector3 centre,Vector2 half)
    {
        GrainTexture();
        // The caravan's deck: planks.
        var deck=GameObject.Find("CaravanFloor");
        var plank=Resources.Load<Material>("Breakables/Plank");
        if(deck && plank && deck.TryGetComponent<Renderer>(out var dr))
        {
            var m=new Material(plank){name="CaravanDeck"};
            var size=deck.transform.lossyScale;
            m.mainTextureScale=new Vector2(Mathf.Max(1,size.x/1.5f),Mathf.Max(1,size.z/1.5f));
            dr.sharedMaterial=m;
        }
        var lit=Shader.Find("Universal Render Pipeline/Lit");
        foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            var p=r.transform.position;
            if(Mathf.Abs(p.y-centre.y)>8 || Mathf.Abs(p.x-centre.x)>half.x+2 || Mathf.Abs(p.z-centre.z)>half.y+2)continue;
            if(r.GetComponent<TextMesh>())continue;
            foreach(var m in r.sharedMaterials)
            {
                // Only materials made at run time (negative ids); a project asset such as a breakable's must not change.
                if(!m || m.GetInstanceID()>0 || m.shader!=lit || m.mainTexture)continue;
                m.mainTexture=grain;
                var size=r.transform.lossyScale;
                m.mainTextureScale=new Vector2(Mathf.Max(1,Mathf.Round(Mathf.Max(size.x,size.z)/1.2f)),1);
                m.SetFloat("_Smoothness",.15f);
            }
        }
    }
}
