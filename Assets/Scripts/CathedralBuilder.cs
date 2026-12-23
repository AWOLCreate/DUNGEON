using System.Collections.Generic;
using UnityEngine;

// Raises a CathedralShape inside the walls KistaArchitecture has already built: floors, the masonry below each drop, what
// stands on them, the fires and the light. Nothing here decides anything; the shape is the room.
public sealed partial class KistaWorld
{
    // A kit piece on something outside a room (a mechanism). Nothing where the kit has none.
    public GameObject Part(string key,Transform parent)
    {
        if(!kit.TryGetValue(key,out var prefab) || !prefab)return null;
        var o=Instantiate(prefab,parent,false);o.transform.localPosition=Vector3.zero;o.transform.localRotation=Quaternion.identity;
        ColliderStrip.StripAll(o);return o;
    }
    // One of the marble saints (MarbleStatue): false where they have not been imported.
    bool Marble(string key,Vector3 at,float yaw,float scale)
    {
        var prefab=Resources.Load<GameObject>(MarbleStatue.Folder+key);if(!prefab)return false;
        var o=Instantiate(prefab,group,false);o.name=key;o.transform.localPosition=at;o.transform.localRotation=Quaternion.Euler(0,yaw,0);o.transform.localScale*=scale;return true;
    }
    // fill: it stands for no flame, lamp or window, only for how light the place is.
    Light Glimmer(Vector3 at,Color c,float range,float power,bool fill=false)
    {
        var o=new GameObject("Glow");o.transform.SetParent(group,false);o.transform.localPosition=at;
        var l=o.AddComponent<Light>();l.type=LightType.Point;l.color=c;l.range=range;l.intensity=power;l.shadows=LightShadows.None;
        o.AddComponent<NearLight>();if(fill)ShadowBudget.Fill.Add(l);return l;
    }
    // The light behind a stained window. It looks the way its colour falls into the hall, and VolumetricShafts draws the fall.
    void Stained(Vector3 at,Vector3 way,Color c,float range,float power,float within=30){var l=Glimmer(at,c,range,power);l.name="Stained light";l.transform.localRotation=Quaternion.LookRotation(way);l.GetComponent<NearLight>().within=within;}
    void RaiseCathedral(KistaPlan.Room r,int index,int hue)
    {
        var s=CathedralPlan.Shape(plan,index);
        var dice=new System.Random(CathedralPlan.Seed(plan,index,4));
        foreach(var f in CathedralFloors.Slabs(s))Box(new(f.x,f.y-.15f,f.z),new(f.width,.3f,f.length));
        Pave(s);
        // The face of every drop too tall to be a tread, with a hull behind it so nobody walks in under a floor.
        foreach(var d in CathedralFloors.Drops(s))
        {
            var turn=Quaternion.Euler(0,d.yaw,0);
            Piece("Kerb",new(d.x,d.low,d.z),d.yaw,d.run/4,d.high-d.low+.02f);   // its lip stands just proud of the floor
            Box(new Vector3(d.x,(d.low+d.high)*.5f-.01f,d.z)+turn*Vector3.forward*.16f,new(d.run,d.high-d.low-.02f,.3f),d.yaw);
        }
        int saints=0;
        foreach(var b in s.blocks)
        {
            // The saints stand on their own feet, and bring their own hull: they can be knocked down.
            if(MarbleStatue.Is(b.key)){Marble(b.key,b.at,b.yaw,b.scale);continue;}
            if(b.key=="Saint" && Marble(MarbleStatue.Colossus,b.at,b.yaw,b.scale)){Box(b.at+Vector3.up*b.height*.5f,new(b.width,b.height,b.depth),b.yaw);continue;}
            if(b.key=="Wall")
            {
                int rows=Mathf.CeilToInt(r.height/6);
                for(int k=0;k<rows;k++)Piece("Vault",b.at+Vector3.up*(k*r.height/rows),b.yaw,b.width/4,r.height/(5*rows));
                Box(b.at+Vector3.up*r.height*.5f,new(b.width,r.height,b.depth),b.yaw);continue;
            }
            // Piers carry the roof, whatever floor they stand on.
            float rise=b.key=="Pier"?(r.height-b.at.y)/6:b.scale;
            Piece(b.key,b.at,b.yaw,b.scale,rise,b.scale);
            float tall=b.key=="Pier"?r.height-b.at.y:b.height;
            Box(b.at+Vector3.up*tall*.5f,new(b.width,tall,b.depth),b.yaw);
            // A leaded screen is seen from both sides.
            if(b.key=="Glass"){Piece(b.key,b.at,b.yaw+180);Glimmer(b.at+Quaternion.Euler(0,b.yaw,0)*Vector3.forward+Vector3.up*2.2f,Stain[dice.Next(Stain.Length)],6,1.6f,true);}
            if(b.key=="Candles")
            {
                var stand=new GameObject("Candle stand");stand.transform.SetParent(group,false);stand.transform.localPosition=b.at;stand.transform.localRotation=Quaternion.Euler(0,b.yaw,0);
                var reach=stand.AddComponent<BoxCollider>();reach.center=Vector3.up*b.height*.5f;reach.size=new Vector3(b.width+.06f,b.height,b.depth+.06f);
                stand.AddComponent<CandleStand>().Name($"{index}.{saints++}",Glimmer(b.at+Vector3.up*1.7f,new Color(1,.72f,.38f),6,1.8f));
            }
        }
        foreach(var at in s.fires)Fire(at,hue);
        // Arches spring from the walls and leave the floor clear.
        for(int k=-1;k<=1;k++)Piece("Span",new(0,0,k*s.hz*.5f),0,s.hx/2,r.height/6);
        int bay=s.rose?Rose(r,s):-1;
        if(s.glass)Windows(r,s,dice,bay);
        // Behind the high altar the whole wall is a window, and what light there is comes through it.
        if(s.module=="High Altar")for(int k=-2;k<=2;k++)
        {
            float tall=3.4f-Mathf.Abs(k)*.45f;Piece("Glass",new(k*4.6f,6.2f,s.hz-.5f),180,1.8f,tall,1);
            // It reaches the water where the Walking Chapel sleeps, and is seen from the doors.
            Stained(new(k*4.6f,6.2f+tall*2,s.hz-3),new Vector3(-k*.05f,-1,-1.45f),Stain[(k+2)%Stain.Length],16,3.6f,70);
        }
        // Three floors and a roof are gone over the crater: a pale shaft stands in it.
        if(s.module=="Fallen Belfry"){Stained(new Vector3(-.6f,r.height-.2f,-.4f),new Vector3(.10f,-1,.06f),new Color(.62f,.80f,.86f),Mathf.Min(16,r.height+1),4.4f,60);Glimmer(new Vector3(0,Mathf.Min(r.height-1.2f,5),0),new Color(.55f,.74f,.80f),Mathf.Max(s.hx,s.hz)*1.3f,6,true);}
        var tone=System.Array.Find(biome.regions,g=>g.id==r.region);
        if(tone!=null)for(int k=-1;k<=1;k+=2)
            Glimmer(new Vector3(k*s.hx*.45f,Mathf.Clamp(r.height-1.2f,2.4f,5),-k*s.hz*.3f),tone.light,Mathf.Max(s.hx,s.hz)*1.4f,r.region=="crypt"?7:8.5f,true);
    }
    // Past the first few rooms no passage of the cathedral is dry: a skin of water lies over its floor and runs the way the
    // floor falls. It slows nobody; feet sound in it, and it keeps no blood.
    bool Soaked(KistaPlan.Way w)=>CathedralPlan.Here(plan) && Mathf.Max(plan.rooms[w.a].band,plan.rooms[w.b].band)>0;
    // One length of it, tread by tread where the floor is a stair (as Lay sets them). The pattern runs along v, downhill.
    void Weep(Vector3 a,Vector3 b,Vector3 sa,Vector3 sb,int treads)
    {
        var at=new Vector3[treads*4];var uv=new Vector2[treads*4];var t=new int[treads*6];float run=Vector3.Distance(a,b)/16,wide=sa.magnitude/8;bool falls=b.y<=a.y;
        for(int k=0;k<treads;k++)for(int e=0;e<2;e++)
        {
            float u=(k+e)/(float)treads;var mid=Vector3.Lerp(a,b,u);if(treads>1)mid.y=Mathf.Lerp(a.y,b.y,(k+.51f)/treads);mid.y+=.014f;
            var side=Vector3.Lerp(sa,sb,u);int n=k*4+e*2;at[n]=mid-side;at[n+1]=mid+side;float v=(falls?u:1-u)*run;uv[n]=new Vector2(0,v);uv[n+1]=new Vector2(wide,v);
        }
        for(int k=0;k<treads;k++){int n=k*4,m=k*6;t[m]=n;t[m+1]=n+2;t[m+2]=n+1;t[m+3]=n+1;t[m+4]=n+2;t[m+5]=n+3;}
        var mesh=new Mesh{name="Skin of water",vertices=at,uv=uv,triangles=t};mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();generated.Add(mesh);
        var o=new GameObject("Skin of water");o.transform.SetParent(group,false);o.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=CathedralTide.Film();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    // The whole floor as one mesh in two stones: a metre chequer on the dry level, dark slabs below it, and the small risers.
    void Pave(CathedralShape s)
    {
        const float C=CathedralShape.Cell;
        var at=new List<Vector3>();var uv=new List<Vector2>();var pale=new List<int>();var dark=new List<int>();
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector2 u0,Vector2 u1,List<int> to)
        {
            int n=at.Count;at.Add(a);at.Add(b);at.Add(c);at.Add(d);
            uv.Add(u0);uv.Add(new(u0.x,u1.y));uv.Add(u1);uv.Add(new(u1.x,u0.y));
            to.Add(n);to.Add(n+1);to.Add(n+2);to.Add(n);to.Add(n+2);to.Add(n+3);
        }
        for(int j=0;j<s.nz;j++)for(int i=0;i<s.nx;i++)
        {
            float y=s.top[i+j*s.nx],x0=-s.hx+i*C,z0=-s.hz+j*C,x1=x0+C,z1=z0+C;
            Quad(new(x0,y,z0),new(x0,y,z1),new(x1,y,z1),new(x1,y,z0),new(x0*.5f,z0*.5f),new(x1*.5f,z1*.5f),Mathf.Abs(y)<.01f && ((i>>1)+(j>>1))%2==0?pale:dark);
            // Risers face the lower side. Taller drops are the kerbs'.
            void Riser(int a,int b,Vector3 p,Vector3 q)
            {
                if(a<0 || b<0 || a>=s.nx || b>=s.nz)return;
                float low=s.top[a+b*s.nx];if(y-low<.01f || y-low>CathedralShape.Rise+.02f)return;
                Quad(new(p.x,low,p.z),new(p.x,y,p.z),new(q.x,y,q.z),new(q.x,low,q.z),new((p.x+p.z)*.5f,low*.5f),new((q.x+q.z)*.5f,y*.5f),dark);
            }
            Riser(i,j-1,new(x0,0,z0),new(x1,0,z0));Riser(i,j+1,new(x1,0,z1),new(x0,0,z1));
            Riser(i-1,j,new(x0,0,z1),new(x0,0,z0));Riser(i+1,j,new(x1,0,z0),new(x1,0,z1));
        }
        var mesh=new Mesh{name="Cathedral floor",indexFormat=at.Count>65000?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};
        mesh.SetVertices(at);mesh.SetUVs(0,uv);mesh.subMeshCount=2;mesh.SetTriangles(pale,0);mesh.SetTriangles(dark,1);
        mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();generated.Add(mesh);
        var o=new GameObject("Paving");o.transform.SetParent(group,false);
        o.AddComponent<MeshFilter>().sharedMesh=mesh;
        var stones=kit["Flags"].GetComponent<MeshRenderer>().sharedMaterials;
        Material Stone(string name)=>System.Array.Find(stones,m=>m && m.name.StartsWith(name))??stones[0];
        o.AddComponent<MeshRenderer>().sharedMaterials=new[]{Stone("Marble"),Stone("Seaslate")};
    }
    static readonly Color[] Stain={new(.35f,.75f,1),new(.95f,.45f,.35f),new(.45f,.95f,.7f),new(.95f,.8f,.4f)};
    // Stained glass high in the side walls that have no door.
    // A rose of glass five metres across in the first wall that has no door: which wall, or -1 where every one has.
    int Rose(KistaPlan.Room r,CathedralShape s)
    {
        foreach(int i in new[]{0,2,1,3})
        {
            if(!string.IsNullOrEmpty(r.ports[i].link))continue;
            float deep=i%2==0?s.hz:s.hx,size=Mathf.Clamp((r.height-1.6f)/5.24f,.8f,1.35f),lift=Mathf.Min(1.5f,r.height-5.24f*size-.1f);var rot=Quaternion.Euler(0,90*i,0);
            Piece("Rose",rot*new Vector3(0,lift,deep-.36f),90*i+180,size,size,size);
            for(int k=0;k<3;k++)Stained(rot*new Vector3((k-1)*1.7f*size,lift+(k==1?3.9f:2.2f)*size,deep-2.2f),rot*new Vector3((1-k)*.25f,-1,-1.5f),Stain[k==1?0:k==0?1:3],15,k==1?4.2f:3,45);
            return i;
        }
        return -1;
    }
    void Windows(KistaPlan.Room r,CathedralShape s,System.Random dice,int bay=-1)
    {
        float lift=Mathf.Clamp(r.height-5.1f,1.8f,4);
        foreach(int i in new[]{1,3})
        {
            if(!string.IsNullOrEmpty(r.ports[i].link) || i==bay)continue;
            var rot=Quaternion.Euler(0,90*i,0);
            for(float u=0;u<s.hz-4;u+=5)foreach(int side in new[]{-1,1})
            {
                if(u==0 && side>0)continue;
                Piece("Glass",rot*new Vector3(side*u,lift,s.hx-.5f),90*i+180);
                if(u<6)Stained(rot*new Vector3(side*u,lift+1.6f,s.hx-2),rot*new Vector3(0,-1,-.85f),Stain[dice.Next(Stain.Length)],9,2.8f);
            }
        }
    }
}

// A shape's floor as the fewest rectangles, and the drops between them. Plain arithmetic, shared with the trials.
public static class CathedralFloors
{
    public struct Slab{public float x,z,width,length,y;}
    // The foot of a drop: its middle, the way the high side lies (yaw), how long it runs, and its two heights.
    public struct Drop{public float x,z,yaw,run,low,high;}
    public static List<Slab> Slabs(CathedralShape s)
    {
        var done=new bool[s.top.Length];var list=new List<Slab>();const float C=CathedralShape.Cell;
        bool Same(int i,int j,float y)=>!done[i+j*s.nx] && Mathf.Abs(s.top[i+j*s.nx]-y)<.001f;
        for(int j=0;j<s.nz;j++)for(int i=0;i<s.nx;i++)
        {
            if(done[i+j*s.nx])continue;
            float y=s.top[i+j*s.nx];int best=0,bw=1,bl=1;
            // The largest rectangle with its corner here.
            int most=s.nx-i;
            for(int l=1;j+l<=s.nz && most>0;l++)
            {
                int w=0;while(w<most && Same(i+w,j+l-1,y))w++;
                most=w;if(w*l>best){best=w*l;bw=w;bl=l;}
            }
            for(int b=0;b<bl;b++)for(int a=0;a<bw;a++)done[i+a+(j+b)*s.nx]=true;
            list.Add(new Slab{x=-s.hx+(i+bw*.5f)*C,z=-s.hz+(j+bl*.5f)*C,width=bw*C,length=bl*C,y=y});
        }
        return list;
    }
    public static List<Drop> Drops(CathedralShape s)
    {
        var list=new List<Drop>();const float C=CathedralShape.Cell;
        // Outside the floor stand the room's walls, founded at the doors' level.
        float H(int i,int j)=>i<0 || j<0 || i>=s.nx || j>=s.nz?0:s.top[i+j*s.nx];
        void Line(int count,System.Func<int,(float lo,float hi,bool ahead)> edge,System.Action<float,float,float,float,bool> add)
        {
            int from=0;(float lo,float hi,bool ahead) run=default;
            for(int k=0;k<=count;k++)
            {
                var e=k<count?edge(k):(0,0,false);
                if(k>0 && e==run)continue;
                if(k>0 && run.hi-run.lo>CathedralShape.Rise+.02f)add((from+k)*.5f*C,(k-from)*C,run.lo,run.hi,run.ahead);
                from=k;run=e;
            }
        }
        (float,float,bool) Edge(float a,float b)=>a<b?(a,b,true):(b,a,false);
        for(int i=0;i<=s.nx;i++){int g=i;Line(s.nz,k=>Edge(H(g-1,k),H(g,k)),(mid,run,lo,hi,east)=>list.Add(new Drop{x=-s.hx+g*C,z=-s.hz+mid,yaw=east?90:-90,run=run,low=lo,high=hi}));}
        for(int j=0;j<=s.nz;j++){int g=j;Line(s.nx,k=>Edge(H(k,g-1),H(k,g)),(mid,run,lo,hi,north)=>list.Add(new Drop{x=-s.hx+mid,z=-s.hz+g*C,yaw=north?0:180,run=run,low=lo,high=hi}));}
        return list;
    }
}
