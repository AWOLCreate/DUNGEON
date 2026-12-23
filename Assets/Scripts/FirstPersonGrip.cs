using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// What a hand needs to know of a weapon to hold it, measured from the weapon's own mesh the first time it is taken up: where the part
// made to be held begins and ends, how thick it is there, which way its cutting edge (or its head) faces, and its surface, which the
// fingers close on. All in the model's own space: +Y toward the head or the tip.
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
        var seat=GripSeat.Of(item);core=seat.core;
        var all=new List<Vector3>();Sample(model,all,.012f,core.y);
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
        for(int i=1;i<n;i++)if(r[i]==0)r[i]=r[i-1];
        int at=Mathf.Clamp((int)((core.y-bottom)/Bin),0,n-1);
        var near=new List<float>();for(int i=Mathf.Max(0,at-4);i<=Mathf.Min(n-1,at+4);i++)near.Add(r[i]);near.Sort();
        float mean=near[near.Count/2];
        handle=held && mean<.075f && !book && !(orb && mean>.032f);
        float cap=mean*1.42f+.004f;int low=at,high=at;
        while(low>0 && r[low-1]<cap)low--;
        while(high<n-1 && r[high+1]<cap)high++;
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
        radius=mean;
        float shown=Mathf.Min(mean,most*FirstPersonArms.Broad);
        if(handle && shown<mean*.96f)
        {
            float f=shown/mean;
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
    // A point of the model after its handle is turned down: all along the held part, a little less at the pommel, not at all at the guard.
    Vector3 Turned(Vector3 p,float f)
    {
        float k;
        if(p.y>hi)k=Mathf.Lerp(f,1,Mathf.SmoothStep(0,1,(p.y-hi)/.03f));
        else if(p.y<lo)k=Mathf.Lerp(f,Mathf.Lerp(f,1,.18f),Mathf.SmoothStep(0,1,(lo-p.y)/.02f));
        else k=f;
        return new Vector3(core.x+(p.x-core.x)*k,p.y,core.z+(p.z-core.z)*k);
    }
    // Gives a copy of the model its turned-down handle.
    public void Slim(Transform copy)
    {
        if(Factor>=.96f)return;
        foreach(var f in copy.GetComponentsInChildren<MeshFilter>(true))
        {
            var m=f.sharedMesh;if(!m || !m.isReadable)continue;
            var key=(m,Mathf.RoundToInt(Factor*1000));
            if(!slim.TryGetValue(key,out var made) || !made)
            {
                var to=copy.worldToLocalMatrix*f.transform.localToWorldMatrix;var back=to.inverse;
                var v=m.vertices;
                for(int i=0;i<v.Length;i++)v[i]=back.MultiplyPoint3x4(Turned(to.MultiplyPoint3x4(v[i]),Factor));
                made=Instantiated(m);made.vertices=v;made.RecalculateBounds();
                slim[key]=made;
            }
            f.sharedMesh=made;
        }
    }
    static Mesh Instantiated(Mesh m){var c=Object.Instantiate(m);c.name=m.name;return c;}

    // The bends that close this hand on the weapon at a place along it, rolled round it by roll degrees. Worked out once for each place,
    // beside the game: until the answer comes the hand keeps the nearest one it knows. at once: waited for.
    readonly Dictionary<(int,int,int,int),float[]> closed=new();
    readonly List<((int,int,int,int) key,Task<float[]> work)> closing=new();
    static readonly float[][] latest=new float[2][];
    public float[] Fingers(FirstPersonArms arms,FirstPersonArms.Side a,float y,float slant,float roll,bool atOnce=false)
    {
        roll=Mathf.DeltaAngle(0,roll);
        var key=((int)a.s,Mathf.RoundToInt(y*50),Mathf.RoundToInt(slant/6),Mathf.RoundToInt(roll/12));
        for(int i=closing.Count-1;i>=0;i--)if(closing[i].work.IsCompleted){closed[closing[i].key]=closing[i].work.GetAwaiter().GetResult();closing.RemoveAt(i);}
        int hand=a.s<0?0:1;
        if(closed.TryGetValue(key,out var shape))return latest[hand]=shape;
        if(atOnce)return closed[key]=Closed(arms,a,y,slant,roll);
        bool asked=false;foreach(var c in closing)asked|=c.key==key;
        if(!asked && closing.Count<3)Start(key,arms.Beside(),a,y,slant,roll);
        int best=int.MaxValue;
        foreach(var k in closed)
        {
            if(k.Key.Item1!=key.Item1)continue;
            // Round the handle and back again is the same place.
            int round=Mathf.Abs(k.Key.Item4-key.Item4);round=Mathf.Min(round,30-round);
            int off=Mathf.Abs(k.Key.Item2-key.Item2)*2+Mathf.Abs(k.Key.Item3-key.Item3)+round;
            if(off<best){best=off;shape=k.Value;}
        }
        // Nothing known of this weapon yet: as the hand held the last one.
        return shape??latest[hand]??FirstPersonArms.Fist;
    }
    // On its own, so that nothing is set aside for it on the frames that start nothing.
    void Start((int,int,int,int) key,FirstPersonArms arms,FirstPersonArms.Side a,float y,float slant,float roll)=>closing.Add((key,Task.Run(()=>Closed(arms,a,y,slant,roll))));
    float[] Closed(FirstPersonArms arms,FirstPersonArms.Side a,float y,float slant,float roll)
    {
        FirstPersonArms.Handle(a,radius,slant,out var at,out var line);
        var front=Vector3.ProjectOnPlane(a.fingers,line).normalized;
        // The hand is rolled by roll from the edge, so in the hand the edge lies that far the other way.
        var turn=Quaternion.LookRotation(Quaternion.AngleAxis(-roll,line)*front,line)*Quaternion.Inverse(Quaternion.LookRotation(edge,Vector3.up));
        // Only what a fist closes on: a cross-guard beside it is not the handle.
        float reach=radius*1.45f+.004f;var here=new List<Vector3>();var from=On(y);
        foreach(var p in surface)if(Mathf.Abs(p.y-y)<.085f && new Vector2(p.x-core.x,p.z-core.z).sqrMagnitude<reach*reach)here.Add(at+turn*(p-from));
        // Thinned: about one point every five millimetres is enough for a finger.
        var cells=new HashSet<long>();var few=new List<Vector3>();
        foreach(var p in here)if(cells.Add(Cell(p,200)))few.Add(p);
        if(few.Count<12)few=Round(at,line,radius);
        return arms.Close(a,few,radius,at,line);
    }
    // A plain round handle, for what has no readable mesh, and for a fist round nothing in particular.
    public static List<Vector3> Round(Vector3 at,Vector3 line,float r)
    {
        var list=new List<Vector3>();var x=Vector3.Cross(line,Mathf.Abs(line.y)<.9f?Vector3.up:Vector3.right).normalized;var z=Vector3.Cross(line,x);
        for(float y=-.07f;y<=.07f;y+=.005f)for(int i=0;i<16;i++){float w=i*Mathf.PI/8;list.Add(at+line*y+(x*Mathf.Cos(w)+z*Mathf.Sin(w))*r);}
        return list;
    }
}
