using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// What a hand needs to know of a weapon to hold it, measured from the weapon's own mesh the first time it is taken up: where the part
// made to be held begins and ends, how thick it is there, which way its cutting edge (or its head) faces, and its surface. All in the model's own space: +Y toward the head or the tip.
// Handles made for the body's broad fists are also turned down to a hand's measure for the player's own view (Slim): the same weapon,
// its handle and pommel in proportion to its blade.
public sealed class FirstPersonGrip
{
    public Vector3 core;            // a point of the handle's middle line
    public float lo,hi,radius;      // the held part along Y, and half its thickness as it is shown
    public float bottom,top;        // the whole weapon along Y
    public Vector3 edge=Vector3.forward;
    public bool handle;             // false: nothing to close a fist round (a book, an orb)
    public float wide;              // how far the head or guard stands out, for keeping it off the eye
    readonly List<Vector3> surface=new();
    public IReadOnlyList<Vector3> Surface=>surface;
    static long Cell(Vector3 p,float per)=>((long)Mathf.RoundToInt(p.x*per)&0xFFFFF)<<40|((long)Mathf.RoundToInt(p.y*per)&0xFFFFF)<<20|((long)Mathf.RoundToInt(p.z*per)&0xFFFFF);
    public Vector3 On(float y)=>new(core.x,y,core.z);
    // A model that leans in its own space, and is set upright in the hand by its seat (the relic): everything here is measured with it upright.
    Quaternion lean=Quaternion.identity;Vector3 pivot;
    Vector3 Upright(Vector3 p)=>pivot+lean*(p-pivot);
    // From what is measured here back to the model's own space, and the turn between them.
    public Vector3 Real(Vector3 p)=>pivot+Quaternion.Inverse(lean)*(p-pivot);
    public Quaternion Lean=>lean;

    static readonly Dictionary<string,FirstPersonGrip> known=new();
    static readonly Dictionary<(Mesh,int),Mesh> slim=new();
    public static void Forget(){known.Clear();measuring.Clear();}
    // Measuring a weapon takes several milliseconds, more than a frame can spare: its surface is gathered here and the rest is worked out
    // beside the game. False until that is done; it is asked for again each frame, and the weapon is taken up when it is.
    static readonly Dictionary<string,(FirstPersonGrip g,Task work)> measuring=new();
    static string Key(ItemDefinition item)=>item.equippedModel?item.equippedModel.name:item.name;
    static readonly Dictionary<ItemDefinition,string> keys=new();
    static string KeyOf(ItemDefinition item){if(!keys.TryGetValue(item,out var k))keys[item]=k=Key(item);return k;}
    public static bool Ready(ItemDefinition item,Transform model,Vector3 front,float most)
    {
        string key=KeyOf(item);if(known.ContainsKey(key))return true;
        if(measuring.TryGetValue(key,out var m)){if(!m.work.IsCompleted)return false;Finish(key,m);return true;}
        var g=new FirstPersonGrip();var rest=g.Measure(item,model,front,most);
        measuring[key]=(g,Task.Run(rest));return false;
    }
    static void Finish(string key,(FirstPersonGrip g,Task work) m){measuring.Remove(key);m.work.GetAwaiter().GetResult();known[key]=m.g;}
    // front: the way the knuckles of the body's own hand face on it, in the model's space.
    public static FirstPersonGrip Of(ItemDefinition item,Transform model,Vector3 front,float most)
    {
        string key=KeyOf(item);
        if(known.TryGetValue(key,out var g))return g;
        if(measuring.TryGetValue(key,out var m)){Finish(key,m);return m.g;}
        g=new FirstPersonGrip();g.Measure(item,model,front,most)();
        return known[key]=g;
    }
    // Closely about the hand (core), coarsely further off, where only the shape as a whole is asked for.
    static readonly List<Vector3> corners=new();static readonly List<int> faces=new();
    static void Sample(Transform model,List<Vector3> into,float step,float core)
    {
        foreach(var f in model.GetComponentsInChildren<MeshFilter>(true))
        {
            var m=f.sharedMesh;if(!m || !m.isReadable)continue;
            var to=model.worldToLocalMatrix*f.transform.localToWorldMatrix;
            var v=corners;m.GetVertices(v);
            for(int i=0;i<v.Count;i++)v[i]=to.MultiplyPoint3x4(v[i]);
            into.AddRange(v);
            for(int part=0;part<m.subMeshCount;part++)
            {
            var t=faces;m.GetTriangles(t,part);
            for(int i=0;i<t.Count;i+=3)
            {
                Vector3 a=v[t[i]],b=v[t[i+1]],c=v[t[i+2]];
                float far=(a-b).sqrMagnitude+(b-c).sqrMagnitude;if(far<step*step)continue;
                float most=Mathf.Sqrt(Mathf.Max((a-b).sqrMagnitude,Mathf.Max((b-c).sqrMagnitude,(c-a).sqrMagnitude)));
                int n=Mathf.Min(24,Mathf.CeilToInt(most/step));if(n<2)continue;
                if(Mathf.Min(a.y,Mathf.Min(b.y,c.y))>core+.30f || Mathf.Max(a.y,Mathf.Max(b.y,c.y))<core-.30f)n=Mathf.Min(n,3);
                for(int p=0;p<=n;p++)for(int q=0;q<=n-p;q++)
                    into.Add(a+(b-a)*(p/(float)n)+(c-a)*(q/(float)n));
            }
            }
        }
    }
    // A model whose surface cannot be read still says how big it is.
    void Bounds(Transform model)
    {
        float low=float.MaxValue,high=float.MinValue;var into=model.worldToLocalMatrix;
        foreach(var f in model.GetComponentsInChildren<MeshFilter>(true))
        {
            if(!f.sharedMesh)continue;var b=f.sharedMesh.bounds;var m=into*f.transform.localToWorldMatrix;
            for(int i=0;i<8;i++){float y=m.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3((i&1)*2-1,(i&2)-1,(i&4)*.5f-1))).y;low=Mathf.Min(low,y);high=Mathf.Max(high,y);}
        }
        if(high>low){bottom=low;top=high;}
    }
    // What only the game's own thread may read is read at once; what is returned is the rest of the work, for any thread.
    System.Action Measure(ItemDefinition item,Transform model,Vector3 front,float most)
    {
        var seat=GripSeat.Of(item);core=pivot=seat.core;
        if(seat.right>0 && Vector3.Angle(seat.turn*Vector3.up,Vector3.up)>8)lean=seat.turn;
        var all=new List<Vector3>();Sample(model,all,.012f,core.y);
        if(lean!=Quaternion.identity){for(int i=0;i<all.Count;i++)all[i]=Upright(all[i]);front=lean*front;}
        front=Vector3.ProjectOnPlane(front,Vector3.up);edge=front.sqrMagnitude>1e-4f?front.normalized:Vector3.forward;
        if(all.Count==0){lo=-.08f;hi=.08f;bottom=-.12f;top=.8f;radius=Mathf.Max(.012f,seat.right);handle=seat.right>0;Bounds(model);return ()=>{};}
        bool bow=item.weapon==WeaponClass.Bow,longbow=bow && !item.name.Contains("rossbow"),held=seat.right>0 || item.category==ItemKind.Weapon || item.light==LightKind.Torch,book=item.conduit.Equals(ConduitKind.Grimoire),orb=item.conduit.Equals(ConduitKind.Orb);
        return ()=>Measure(all,most,bow,longbow,held,book,orb);
    }
    void Measure(List<Vector3> all,float most,bool bow,bool longbow,bool held,bool book,bool orb)
    {
        bottom=float.MaxValue;top=float.MinValue;
        foreach(var p in all){bottom=Mathf.Min(bottom,p.y);top=Mathf.Max(top,p.y);}
        // The body may hold a thing beside its middle, where its short fingers need it. A hand that closes round it needs the middle.
        if(longbow)
        {
            float x0=1,x1=-1,z0=1,z1=-1;
            foreach(var p in all)if(Mathf.Abs(p.y-core.y)<.03f && new Vector2(p.x-core.x,p.z-core.z).sqrMagnitude<.0064f){x0=Mathf.Min(x0,p.x);x1=Mathf.Max(x1,p.x);z0=Mathf.Min(z0,p.z);z1=Mathf.Max(z1,p.z);}
            if(x1>x0){core.x=(x0+x1)*.5f;core.z=(z0+z1)*.5f;}
        }
        const float Bin=.01f;int n=Mathf.CeilToInt((top-bottom)/Bin)+1;var r=new float[n];
        foreach(var p in all)
        {
            int i=(int)((p.y-bottom)/Bin);float d=new Vector2(p.x-core.x,p.z-core.z).magnitude;
            if(d>r[i])r[i]=d;
        }
        // Crank, trigger and rope stand out of a crossbow's stock and say nothing of the stock itself: most of each slice counts, not its furthest point.
        if(bow && !longbow)
        {
            var slice=new List<float>[n];foreach(var p in all)(slice[(int)((p.y-bottom)/Bin)]??=new()).Add(new Vector2(p.x-core.x,p.z-core.z).magnitude);
            for(int i=0;i<n;i++)if(slice[i]!=null){slice[i].Sort();r[i]=slice[i][slice[i].Count*6/10];}
        }
        // A wide knuckle bow stands off the handle all the way along it, with air between: the handle is what is on the near side of the air.
        else if(!bow && held && !book && !orb)
        {
            int c=Mathf.Clamp((int)((core.y-bottom)/Bin),0,n-1),wideAt=0,seen=0;for(int i=Mathf.Max(0,c-4);i<=Mathf.Min(n-1,c+4);i++)if(r[i]>0){seen++;if(r[i]>.055f)wideAt++;}
            if(wideAt*2>seen)
            {
                var slice=new List<float>[n];foreach(var p in all)(slice[(int)((p.y-bottom)/Bin)]??=new()).Add(new Vector2(p.x-core.x,p.z-core.z).magnitude);
                for(int i=0;i<n;i++)if(slice[i]!=null)
                {
                    var l=slice[i];l.Sort();if(l[0]>.03f)continue;
                    for(int k=1;k<l.Count;k++)if(l[k]-l[k-1]>.012f){r[i]=l[k-1];break;}
                }
            }
        }
        for(int i=1;i<n;i++)if(r[i]==0)r[i]=r[i-1];
        int at=Mathf.Clamp((int)((core.y-bottom)/Bin),0,n-1);
        var near=new List<float>();for(int i=Mathf.Max(0,at-4);i<=Mathf.Min(n-1,at+4);i++)near.Add(r[i]);near.Sort();
        float mean=near[near.Count/2];
        // How thick it is: a knuckle bow, a ring or a ridge stands out on one side and says nothing of the handle itself.
        var round=new List<float>[16];foreach(var p in all)
        {
            if(Mathf.Abs(p.y-core.y)>.04f)continue;float x=p.x-core.x,z=p.z-core.z,d=Mathf.Sqrt(x*x+z*z);if(d>mean*1.1f)continue;
            (round[(int)((Mathf.Atan2(x,z)*Mathf.Rad2Deg+360)/22.5f)%16]??=new()).Add(d);
        }
        near.Clear();foreach(var l in round)if(l!=null){l.Sort();near.Add(l[l.Count*3/4]);}
        near.Sort();float body=near.Count>5?near[near.Count/2]:mean;
        handle=held && mean<.075f && !book && !(orb && mean>.032f);
        // A blade that rises straight from a slim guard is no wider than its handle, but it is flat: the handle ends where it begins.
        var x0s=new float[n];var x1s=new float[n];var z0s=new float[n];var z1s=new float[n];for(int i=0;i<n;i++){x0s[i]=z0s[i]=9;x1s[i]=z1s[i]=-9;}
        foreach(var p in all)
        {
            float x=p.x-core.x,z=p.z-core.z;if(x*x+z*z>mean*mean*4)continue;int i=(int)((p.y-bottom)/Bin);
            x0s[i]=Mathf.Min(x0s[i],x);x1s[i]=Mathf.Max(x1s[i],x);z0s[i]=Mathf.Min(z0s[i],z);z1s[i]=Mathf.Max(z1s[i],z);
        }
        float Thin(int i)=>x1s[i]<x0s[i]?9:Mathf.Min(x1s[i]-x0s[i],z1s[i]-z0s[i]);
        var thins=new List<float>();for(int i=Mathf.Max(0,at-4);i<=Mathf.Min(n-1,at+4);i++)thins.Add(Thin(i));thins.Sort();float flat=thins[thins.Count/2]*.5f;
        float cap=mean*1.42f+.004f;int low=at,high=at;
        while(low>0 && r[low-1]<cap)low--;
        while(high<n-1 && r[high+1]<cap && !(handle && bottom+high*Bin<core.y+.25f && Thin(high+1)<flat && Thin(Mathf.Min(n-1,high+3))<flat && Thin(Mathf.Min(n-1,high+6))<flat))high++;
        lo=bottom+low*Bin;hi=bottom+(high+1)*Bin;
        // The widest way across what is above the handle: a blade's own plane. Its edge is the side the knuckles face.
        float xx=0,xz=0,zz=0;int count=0;
        foreach(var p in all)
        {
            if(p.y<hi+.05f)continue;
            float x=p.x-core.x,z=p.z-core.z;xx+=x*x;xz+=x*z;zz+=z*z;count++;wide=Mathf.Max(wide,Mathf.Sqrt(x*x+z*z));
        }
        // A crossbow lies on its stock: its underside is turned down. A bow has no edge: its belly faces the archer.
        if(bow){if(wide>.3f)edge=Vector3.back;}
        else if(count>40)
        {
            float half=.5f*Mathf.Atan2(2*xz,xx-zz),c=Mathf.Cos(half),s=Mathf.Sin(half);
            float along=xx*c*c+2*xz*c*s+zz*s*s,across=xx*s*s-2*xz*c*s+zz*c*c;
            if(along>across*1.9f)
            {
                var way=new Vector3(c,0,s);
                edge=Vector3.Dot(way,edge)>=0?way:-way;
            }
        }
        radius=body;
        // A knuckle bow guards the knuckles: the side it stands on is the side they face, and there is room under it for them.
        var bowed=Vector2.zero;int stands=0;
        if(handle)foreach(var p in all)
        {
            if(p.y<lo+.03f || p.y>hi-.03f || Mathf.Abs(p.y-core.y)>.10f)continue;float x=p.x-core.x,z=p.z-core.z,d=Mathf.Sqrt(x*x+z*z);
            if(d>Mathf.Max(body*1.45f,.024f) && d<.09f){bowed+=new Vector2(x,z)/d;stands++;}
        }
        if(stands>12 && bowed.magnitude>stands*.75f)
        {
            Bow=new Vector3(bowed.x,0,bowed.y).normalized;if(Vector3.Dot(edge,Bow)<0)edge=-edge;
        }
        thick=body;
        float shown=Mathf.Min(body,most*FirstPersonArms.Broad);
        if(handle && (shown<body*.96f || Bow!=default))
        {
            float f=shown/body;
            for(int i=0;i<all.Count;i++)all[i]=Turned(all[i],f);
            radius=shown;Factor=f;
        }
        // Thinned once: a point every three millimetres.
        var cells=new HashSet<long>();float reach=radius*1.45f+.004f;
        foreach(var p in all)
        {
            if(p.y<lo-.12f || p.y>hi+.12f)continue;
            float x=p.x-core.x,z=p.z-core.z;
            if(x*x+z*z<reach*reach && cells.Add(Cell(p,333)))surface.Add(p);
        }
    }
    public float Factor {get;private set;}=1;
    // Which way a knuckle bow stands off the handle, if it has one.
    public Vector3 Bow {get;private set;}float thick;const float Clear=.047f;
    // A point of the model after its handle is turned down: all along the held part, a little less at the pommel, not at all at the guard.
    Vector3 Turned(Vector3 p,float f)
    {
        float k;
        if(p.y>hi)k=Mathf.Lerp(f,1,Mathf.SmoothStep(0,1,(p.y-hi)/.03f));
        else if(p.y<lo)k=Mathf.Lerp(f,Mathf.Lerp(f,1,.18f),Mathf.SmoothStep(0,1,(lo-p.y)/.02f));
        else k=f;
        if(Bow!=default && p.y>lo-.01f && p.y<hi+.01f)
        {
            // The bow keeps its own thickness and is set out over the fingers, its ends where they were.
            float x=p.x-core.x,z=p.z-core.z,d=Mathf.Sqrt(x*x+z*z),own=Mathf.InverseLerp(thick*1.2f,thick*1.5f,d);
            if(own>0){float along=Mathf.InverseLerp(lo,hi,p.y);k=Mathf.Lerp(k,1+Mathf.Max(0,Clear-d)/Mathf.Max(.005f,d)*Mathf.SmoothStep(0,1,Mathf.Min(along,1-along)/.22f),own);}
        }
        return new Vector3(core.x+(p.x-core.x)*k,p.y,core.z+(p.z-core.z)*k);
    }
    // Gives a copy of the model its turned-down handle.
    public void Slim(Transform copy)
    {
        if(Factor>=.96f && Bow==default)return;
        foreach(var f in copy.GetComponentsInChildren<MeshFilter>(true))
        {
            var m=f.sharedMesh;if(!m || !m.isReadable)continue;
            var key=(m,Mathf.RoundToInt(Factor*1000)+(Bow!=default?5000:0));
            if(!slim.TryGetValue(key,out var made) || !made)
            {
                var to=copy.worldToLocalMatrix*f.transform.localToWorldMatrix;var back=to.inverse;
                var v=m.vertices;
                for(int i=0;i<v.Length;i++)v[i]=back.MultiplyPoint3x4(Real(Turned(Upright(to.MultiplyPoint3x4(v[i])),Factor)));
                made=Instantiated(m);made.vertices=v;made.RecalculateBounds();
                slim[key]=made;
            }
            f.sharedMesh=made;
        }
    }
    static Mesh Instantiated(Mesh m){var c=Object.Instantiate(m);c.name=m.name;return c;}

    // The fist that closes on this handle when it lies across the palm at this slant, degrees. Worked out once for each, beside the game:
    // until the answer comes the hand keeps the nearest one it knows. at once: waited for.
    const int Step=3;
    readonly Dictionary<(int hand,int slant),float[]> closed=new();
    readonly List<((int hand,int slant) key,Task<float[]> work)> closing=new();
    static readonly float[][] latest=new float[2][];
    public float[] Fingers(FirstPersonArms arms,FirstPersonArms.Side a,float slant,bool atOnce=false)
    {
        int hand=a.s<0?0:1;var key=(hand,Mathf.RoundToInt(slant/Step));
        for(int i=closing.Count-1;i>=0;i--)if(closing[i].work.IsCompleted){closed[closing[i].key]=closing[i].work.GetAwaiter().GetResult();closing.RemoveAt(i);}
        if(closed.TryGetValue(key,out var shape))return latest[hand]=shape;
        if(atOnce)return closed[key]=Closed(arms,a,key.Item2*Step);
        bool asked=false;foreach(var c in closing)asked|=c.key==key;
        if(!asked && closing.Count<3)Start(key,arms,a);
        int best=int.MaxValue;
        foreach(var k in closed)
        {
            int off=Mathf.Abs(k.Key.slant-key.Item2);
            if(k.Key.hand==hand && off<best){best=off;shape=k.Value;}
        }
        // Nothing known of this weapon yet: as the hand held the last one.
        return shape??latest[hand]??FirstPersonArms.Fist;
    }
    // On its own, so that nothing is set aside for it on the frames that start nothing.
    void Start((int hand,int slant) key,FirstPersonArms arms,FirstPersonArms.Side a)=>closing.Add((key,Task.Run(()=>Closed(arms,a,key.slant*Step))));
    float[] Closed(FirstPersonArms arms,FirstPersonArms.Side a,float slant)
    {
        FirstPersonArms.Handle(a,radius,slant,out var at,out var line);
        return arms.Closed(a,radius,at,line);
    }
}
