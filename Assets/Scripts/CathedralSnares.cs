using System;
using System.Collections.Generic;
using UnityEngine;

// Where the Drowned Cathedral's own five traps may lie in one of its rooms. Plain arithmetic on the room's shape and its doors,
// so the trials can go over thousands of rooms without a scene. TrapDirector.Drowned tests each place once more against the
// masonry that was really built.
//   floodgate     a clear dry lane that starts at a wall
//   tollwire      across a narrow dry walk, in a room with a basin to fill
//   undertow      on the deepest floor of a basin
//   censer        across the way in from a door, under a roof high enough to swing from
//   shatterglass  against a wall, with an open floor before it
public static class CathedralSnares
{
    public static readonly string[] Kinds={"floodgate","tollwire","undertow","censer","shatterglass"};
    // Room-local: the trap's root on the floor and the way it faces. reach: how far a flood runs. half: half its width, or half a wire's or a swing's span.
    public struct Site{public string kind;public Vector3 at;public float yaw,half,reach;}
    internal static bool Door(KistaPlan.Room r,int k)=>r.ports!=null && k<r.ports.Length && !string.IsNullOrEmpty(r.ports[k].link);
    internal static Vector3 Turn(int k,float x,float z)=>k switch{0=>new Vector3(x,0,z),1=>new Vector3(z,0,-x),2=>new Vector3(-x,0,-z),_=>new Vector3(-z,0,x)};
    // Whether something stands within 'margin' of a point on the floor.
    internal static bool Taken(CathedralShape s,float x,float z,float margin)
    {
        foreach(var b in s.blocks)
        {
            float a=b.yaw*Mathf.Deg2Rad,dx=x-b.at.x,dz=z-b.at.z,c=Mathf.Cos(a),n=Mathf.Sin(a);
            if(Mathf.Abs(dx*c-dz*n)<b.width*.5f+margin && Mathf.Abs(dx*n+dz*c)<b.depth*.5f+margin)return true;
        }
        return false;
    }
    // A rectangle of floor all at one height, with nothing on it. Its middle, its two half sides, and the way its long side lies.
    internal static bool Open(CathedralShape s,Vector3 at,Vector3 along,float halfAlong,float halfAcross,float height,float margin)
    {
        var side=new Vector3(along.z,0,-along.x);
        for(float a=-halfAlong;a<=halfAlong+.01f;a+=.5f)for(float b=-halfAcross;b<=halfAcross+.01f;b+=.5f)
        {
            var p=at+along*Mathf.Min(a,halfAlong)+side*Mathf.Min(b,halfAcross);
            if(Mathf.Abs(p.x)>s.hx-.05f || Mathf.Abs(p.z)>s.hz-.05f || Mathf.Abs(s.At(p.x,p.z)-height)>.01f || Taken(s,p.x,p.z,margin))return false;
        }
        return true;
    }
    // Clear of the wheel, the fires, the chest and the middle, where the den and the spoils lie.
    internal static bool Quiet(CathedralShape s,Vector3 at,float margin,float middle)
    {
        bool Near(Vector3 p,float d)=>(p.x-at.x)*(p.x-at.x)+(p.z-at.z)*(p.z-at.z)<d*d;
        if(Near(Vector3.zero,middle) || s.wheel is Vector3 w && Near(w,margin) || s.chest is Vector3 c && Near(c,margin))return false;
        foreach(var f in s.fires)if(Near(f,margin))return false;
        return true;
    }
    internal static float FromDoors(CathedralShape s,KistaPlan.Room r,Vector3 at)
    {
        float near=99;
        for(int k=0;k<4;k++)if(Door(r,k)){var d=Turn(k,0,k%2==0?s.hz:s.hx);near=Mathf.Min(near,Mathf.Sqrt((d.x-at.x)*(d.x-at.x)+(d.z-at.z)*(d.z-at.z)));}
        return near;
    }
    // Every place in the room that would do, for every kind.
    public static List<Site> Sites(CathedralShape s,KistaPlan.Room r)
    {
        var found=new List<Site>();
        for(int k=0;k<4;k++)
        {
            float deep=k%2==0?s.hz:s.hx,wide=k%2==0?s.hx:s.hz;bool door=Door(r,k);var inward=Turn(k,0,-1);float yaw=90*k+180;
            // The stained windows are in the side walls that have no door.
            if(!(s.glass && k%2==1 && !door))for(float u=-wide+2;u<=wide-2+.01f;u+=.5f)
            {
                var foot=Turn(k,u,deep);
                if(door && Mathf.Abs(u)<4.4f)continue;
                float run=0;
                for(float d=12;d>=7;d-=.5f)if(d<deep*2-1 && Open(s,foot+inward*(d*.5f+.15f),inward,d*.5f-.15f,1.25f,0,.1f)){run=d;break;}
                if(run>0)
                {
                    var plate=foot+inward*(run*.55f);
                    if(Quiet(s,foot+inward*.8f,1.7f,0) && Quiet(s,plate,1.6f,2) && FromDoors(s,r,plate)>3.2f)found.Add(new Site{kind="floodgate",at=foot,yaw=yaw,reach=run,half=1.25f});
                }
                var pane=foot+inward*.55f;
                if(Open(s,foot+inward*2.1f,inward,1.9f,1.25f,0,.05f) && Quiet(s,pane,1.5f,0) && FromDoors(s,r,pane)>3.6f)found.Add(new Site{kind="shatterglass",at=pane,yaw=yaw,half=.85f,reach=4.2f});
            }
            if(door && r.height>=5)for(float d=4.5f;d<=8.01f;d+=.5f)
            {
                var at=Turn(k,0,deep)+inward*d;
                if(!Open(s,at,Turn(k,1,0),2.5f,.75f,0,.05f) || !Quiet(s,at,1.8f,2.2f) || FromDoors(s,r,at)<4.4f)continue;
                // The stand its chain is made fast to: off one end of the swing.
                var stand=at+Turn(k,2.9f,.9f);if(!Open(s,stand,inward,.4f,.4f,0,.1f))continue;
                found.Add(new Site{kind="censer",at=at,yaw=yaw+180,half=2.2f});
            }
        }
        if(s.cut>.4f)
        {
            // A walk: a run of dry cells with a drop, a wall or something solid at both ends, that goes on before and behind.
            void Walks(int lines,int cells,Func<int,int,Vector3> at,float yaw)
            {
                bool Free(int l,int c){if(l<0 || c<0 || l>=lines || c>=cells)return false;var p=at(l,c);return Mathf.Abs(s.At(p.x,p.z))<.01f && !Taken(s,p.x,p.z,.02f);}
                for(int l=2;l<lines-2;l+=2)for(int c=0;c<cells;)
                {
                    if(!Free(l,c)){c++;continue;}
                    int from=c;while(c<cells && Free(l,c))c++;
                    int n=c-from;if(n<5 || n>10)continue;
                    var a=at(l,from);var b=at(l,c-1);var mid=(a+b)*.5f;int m=(from+c)/2;bool on=true;
                    for(int k=-3;k<=3;k++)if(!Free(l+k,m)){on=false;break;}
                    if(!on || FromDoors(s,r,mid)<3 || !Quiet(s,mid,1.6f,2.2f))continue;
                    found.Add(new Site{kind="tollwire",at=mid,yaw=yaw,half=n*CathedralShape.Cell*.5f-.18f});
                }
            }
            Walks(s.nz,s.nx,(l,c)=>new Vector3(-s.hx+(c+.5f)*CathedralShape.Cell,0,-s.hz+(l+.5f)*CathedralShape.Cell),0);
            Walks(s.nx,s.nz,(l,c)=>new Vector3(-s.hx+(l+.5f)*CathedralShape.Cell,0,-s.hz+(c+.5f)*CathedralShape.Cell),90);
        }
        if(s.cut>.6f)
            for(float z=-s.hz+1.5f;z<=s.hz-1.5f;z+=.5f)for(float x=-s.hx+1.5f;x<=s.hx-1.5f;x+=.5f)
            {
                var at=new Vector3(x,-s.cut,z);
                if(Open(s,at,Vector3.forward,1.25f,1.25f,-s.cut,.1f) && Quiet(s,at,1.7f,2.2f))found.Add(new Site{kind="undertow",at=at,yaw=0,half=.8f});
            }
        return found;
    }
    // How many of its own traps a room is to have, by how deep it lies and how large it is, and in what order to try the
    // kinds. A kind seen less often so far goes first, so one dungeon shows all five before it repeats itself.
    public static int Wanted(KistaPlan plan,int i,float ease=1)
    {
        var r=plan.rooms[i];if(i==0 || i==plan.boss || r.module is "Procession" or "High Altar")return 0;
        var rng=new System.Random(CathedralPlan.Seed(plan,i,11));
        if(rng.NextDouble()>=(.24f+.26f*r.depth)*ease)return 0;
        return r.depth>.4f && r.width*r.length>560 && rng.NextDouble()<.3?2:1;
    }
    public static List<Site> Order(KistaPlan plan,int i,IDictionary<string,int> seen)
    {
        var rng=new System.Random(CathedralPlan.Seed(plan,i,12));
        var all=Sites(CathedralPlan.Shape(plan,i),plan.rooms[i]);var kinds=new List<(string kind,double key)>();
        foreach(var k in Kinds){seen.TryGetValue(k,out int n);kinds.Add((k,n+rng.NextDouble()*.99));}
        kinds.Sort((a,b)=>a.key.CompareTo(b.key));
        var order=new List<Site>();
        // Up to six places of each kind, in case the first turn out to be spoken for.
        foreach(var (kind,_) in kinds){var mine=all.FindAll(x=>x.kind==kind);for(int n=0;n<6 && mine.Count>0;n++){int p=rng.Next(mine.Count);order.Add(mine[p]);mine.RemoveAt(p);}}
        return order;
    }
}
