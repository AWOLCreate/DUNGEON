using System.Collections.Generic;
using UnityEngine;

// What the eye would see of a body in its armour, worked out from the meshes alone (StarterArtCheck uses it; nothing here needs a scene).
//  - Hidden: the skin a set covers as modelled. Each triangle of the body is looked at in its middle: it is hidden when a piece lies over it
//    (within Reach, along the skin's own direction) and it can be seen from none of 26 directions.
//  - Shows: how much of that hidden skin can be seen in a pose, from the worst of eight sides, in cm2. Armour coming apart at a joint, a
//    limb coming through a plate and a sleeve sliding off all show here, and only when they would show on screen.
//  - Near: how far from the skin a point is, for armour that stands off it.
// Everything is in metres. Triangles may be wound either way: the skin's outside is taken from its normals.
public static class ArmourSight
{
    public const float Reach=.075f;
    const float Off=.001f,Far=4;

    public static bool[] Hidden(Vector3[] body,Vector3[] normals,int[] tris,List<(Vector3[] v,int[] t)> pieces)
    {
        var cover=new Tree(pieces);
        var all=new Tree(With(body,tris,pieces));
        var hidden=new bool[tris.Length/3];
        for(int i=0;i<hidden.Length;i++)
        {
            var (at,face,_)=Look(body,normals,tris,i);var from=at+face*Off;
            if(!cover.Blocks(from,face,Reach))continue;
            bool open=false;
            for(int x=-1;x<=1 && !open;x++)for(int y=-1;y<=1 && !open;y++)for(int z=-1;z<=1 && !open;z++)
            {
                if(x==0 && y==0 && z==0)continue;
                var way=new Vector3(x,y,z).normalized;
                open=Vector3.Dot(face,way)>.05f && !all.Blocks(from,way,Far);
            }
            hidden[i]=!open;
        }
        return hidden;
    }
    // ahead, up: the way the body faces and stands. side: the worst side, in eighths of a turn from the front.
    public static float Shows(bool[] hidden,Vector3[] body,Vector3[] normals,int[] tris,List<(Vector3[] v,int[] t)> pieces,Vector3 ahead,Vector3 up,out int side)
    {
        var all=new Tree(With(body,tris,pieces));
        var right=Vector3.Cross(up,ahead).normalized;ahead=Vector3.Cross(right,up).normalized;
        var seen=new float[8];
        var ways=new Vector3[8];
        for(int k=0;k<8;k++){float a=k*Mathf.PI/4,e=8*Mathf.Deg2Rad;ways[k]=(ahead*Mathf.Cos(a)+right*Mathf.Sin(a))*Mathf.Cos(e)+up*Mathf.Sin(e);}
        for(int i=0;i<hidden.Length;i++)
        {
            if(!hidden[i])continue;
            var (at,face,area)=Look(body,normals,tris,i);
            for(int k=0;k<8;k++)
            {
                float c=Vector3.Dot(face,ways[k]);
                if(c>.1f && !all.Blocks(at+face*Off,ways[k],Far))seen[k]+=area*c*10000;
            }
        }
        side=0;for(int k=1;k<8;k++)if(seen[k]>seen[side])side=k;
        return seen[side];
    }
    // The middle of triangle i of the skin, the way it faces, and its size.
    static (Vector3 at,Vector3 face,float area) Look(Vector3[] v,Vector3[] n,int[] t,int i)
    {
        int k=i*3;Vector3 a=v[t[k]],b=v[t[k+1]],c=v[t[k+2]];
        var x=Vector3.Cross(b-a,c-a);float size=x.magnitude;
        var face=size>1e-12f?x/size:Vector3.up;
        if(Vector3.Dot(face,n[t[k]]+n[t[k+1]]+n[t[k+2]])<0)face=-face;
        return ((a+b+c)/3,face,size/2);
    }
    static List<(Vector3[],int[])> With(Vector3[] v,int[] t,List<(Vector3[] v,int[] t)> more){var l=new List<(Vector3[],int[])>{(v,t)};l.AddRange(more);return l;}

    // How far each point is from the nearest of the skin's own points; Beyond when none is that near.
    public const float Beyond=.3f;
    public static float[] Near(Vector3[] skin,Vector3[] points)
    {
        const float cell=.05f;
        var grid=new Dictionary<Vector3Int,List<Vector3>>();
        foreach(var p in skin){var k=Vector3Int.FloorToInt(p/cell);if(!grid.TryGetValue(k,out var l))grid[k]=l=new List<Vector3>();l.Add(p);}
        var far=new float[points.Length];
        for(int i=0;i<points.Length;i++)
        {
            var q=points[i];var k=Vector3Int.FloorToInt(q/cell);float best=Beyond*Beyond;
            for(int r=0;r<=6 && best>(r-1)*cell*(r-1)*cell;r++)
                for(int x=-r;x<=r;x++)for(int y=-r;y<=r;y++)for(int z=-r;z<=r;z++)
                    if((Mathf.Abs(x)==r || Mathf.Abs(y)==r || Mathf.Abs(z)==r) && grid.TryGetValue(k+new Vector3Int(x,y,z),out var l))
                        foreach(var p in l)best=Mathf.Min(best,(p-q).sqrMagnitude);
            far[i]=Mathf.Sqrt(best);
        }
        return far;
    }

    // Triangles sorted into boxes within boxes, for asking whether anything is in the way.
    sealed class Tree
    {
        readonly List<Vector3> v=new();readonly List<int> t=new();
        readonly int[] order;readonly float[] key;readonly Vector3[] mid;
        readonly List<(Vector3 lo,Vector3 hi,int from,int count,int second)> box=new();
        readonly int[] stack=new int[64];
        public Tree(List<(Vector3[] v,int[] t)> parts)
        {
            foreach(var (pv,pt) in parts){int n=v.Count;v.AddRange(pv);foreach(int i in pt)t.Add(i+n);}
            int count=t.Count/3;order=new int[count];key=new float[count];mid=new Vector3[count];
            for(int i=0;i<count;i++){order[i]=i;mid[i]=(v[t[i*3]]+v[t[i*3+1]]+v[t[i*3+2]])/3;}
            if(count>0)Sort(0,count);
        }
        int Sort(int from,int count)
        {
            Vector3 lo=Vector3.one*1e9f,hi=-lo,a=lo,b=hi;
            for(int i=from;i<from+count;i++)
            {
                int o=order[i];for(int c=0;c<3;c++){var p=v[t[o*3+c]];lo=Vector3.Min(lo,p);hi=Vector3.Max(hi,p);}
                a=Vector3.Min(a,mid[o]);b=Vector3.Max(b,mid[o]);
            }
            int at=box.Count;box.Add((lo,hi,from,count,-1));
            if(count<=4)return at;
            var s=b-a;int axis=s.x>=s.y && s.x>=s.z?0:s.y>=s.z?1:2;
            for(int i=from;i<from+count;i++)key[i]=mid[order[i]][axis];
            System.Array.Sort(key,order,from,count);
            int half=count/2;Sort(from,half);int second=Sort(from+half,count-half);
            box[at]=(lo,hi,from,0,second);
            return at;
        }
        // Whether the straight line from o along d (of length 1) meets a triangle, from either face, before far.
        public bool Blocks(Vector3 o,Vector3 d,float far)
        {
            if(box.Count==0)return false;
            int n=0;stack[n++]=0;
            while(n>0)
            {
                int at=stack[--n];var (lo,hi,from,count,second)=box[at];
                float near=0,end=far;bool miss=false;
                for(int c=0;c<3 && !miss;c++)
                {
                    if(Mathf.Abs(d[c])<1e-9f){miss=o[c]<lo[c] || o[c]>hi[c];continue;}
                    float x=(lo[c]-o[c])/d[c],y=(hi[c]-o[c])/d[c];
                    near=Mathf.Max(near,Mathf.Min(x,y));end=Mathf.Min(end,Mathf.Max(x,y));miss=near>end+1e-6f;
                }
                if(miss)continue;
                if(second>=0){stack[n++]=second;stack[n++]=at+1;continue;}
                for(int i=from;i<from+count;i++)
                {
                    int k=order[i]*3;Vector3 a=v[t[k]],p=v[t[k+1]]-a,q=v[t[k+2]]-a,h=Vector3.Cross(d,q);float det=Vector3.Dot(p,h);
                    if(Mathf.Abs(det)<1e-14f)continue;
                    var s=o-a;float u=Vector3.Dot(s,h)/det;if(u<0 || u>1)continue;
                    var w=Vector3.Cross(s,p);float r=Vector3.Dot(d,w)/det;if(r<0 || u+r>1)continue;
                    float hit=Vector3.Dot(q,w)/det;if(hit>0 && hit<far)return true;
                }
            }
            return false;
        }
    }
}
