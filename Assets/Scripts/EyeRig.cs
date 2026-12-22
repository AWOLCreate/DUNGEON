using System.Collections.Generic;
using UnityEngine;

// A reaction: how far the face is moved from its own resting look, never a look of its own. All zero is the chosen type at rest.
// look: -1..1 across and up the eye. size: added to the pupil. lid, squint: added to how far the lids are closed.
// browLift in eye radii, browTurn in degrees (inner ends down is positive). tint: how far the pupils take colour (a cast).
public struct EyePose
{
    public Vector2 look;public float size,lid,squint,browLift,browTurn,blink,tint;public Color colour;public bool crossed;
}

// The chosen eyes and brows (the mirror). Each type owns its resting look; reactions are added to it.
public struct EyeStyle
{
    public int eyes,brow,pupil;
    public const int Round=0,Tall=1,Sleepy=2,Sharp=3,Wide=4,Dots=5;
    public const int Worried=0,Straight=1,Angry=2,Raised=3,Thin=4,Bushy=5,NoBrow=6;
    public Vector2 Open=>eyes==Tall?new Vector2(.84f,1.12f):eyes==Wide?new Vector2(1.13f,1.13f):eyes==Sharp?new Vector2(1.06f,.94f):eyes==Dots?new Vector2(.62f,.62f):Vector2.one;
    // Bigger eyes sit further out, so their outline is not lost in the head; dots sit down on the skin.
    public float Seat=>eyes==Wide?.17f:eyes==Tall?.12f:eyes==Sharp?.07f:eyes==Dots?-.15f:0;
    public float Lid=>eyes==Sleepy?.38f:eyes==Sharp?.2f:0;
    public float LidTilt=>eyes==Sharp?.42f:eyes==Sleepy?-.08f:0;
    public float Pupil=>(eyes==Wide?.82f:1)*(pupil==1?.72f:pupil==2?1.22f:1);
    // Small eyes have less to move, and sleepy ones do not hurry.
    public float Gain=>eyes==Dots?.6f:eyes==Sleepy?.75f:1;
    public float BrowTurn=>brow==Worried?0:brow==Angry?40:brow==Raised?10:brow==Thin?14:brow==Bushy?26:22;
    public float BrowLift=>(brow==Angry?-.24f:brow==Raised?.3f:brow==Bushy?-.1f:brow==Straight?-.04f:0)+Mathf.Max(0,Open.y-1);
    public float BrowTall=>brow==Thin?.45f:brow==Bushy?1.45f:1;
}

// The drawn face, rebuilt every frame from Face_Drawn: whites, outlines, pupils, glints, lids and brows laid on two spheres.
// It finds each eye from the modelled face itself, so it does not depend on how the model was turned on import.
// Geometry only: EyeActor decides what the eyes do.
public sealed class EyeRig
{
    public struct Eye{public Vector3 centre,forward,right,up;public float sphere,radius;public int side;}
    public readonly Eye[] eyes=new Eye[2];
    readonly Vector3[][] brows=new Vector3[2][];readonly int[][] browTris=new int[2][];readonly Vector3[] browMid=new Vector3[2];
    public const int White=0,Ink=1,Iris=2,Glint=3,Lid=4,Brow=5,Parts=6;
    public readonly List<Vector3> vertices=new List<Vector3>();
    public readonly List<int>[] triangles=new List<int>[Parts];
    bool flip;Eye eye;Vector2 open;

    // verts/white/hair: the mesh of Face_Drawn, and the triangles of its EyeWhite and Hair (brow) materials.
    public bool Read(Vector3[] verts,int[] white,int[] hair)
    {
        for(int i=0;i<Parts;i++)triangles[i]=new List<int>();
        var balls=Largest(verts,white);var bars=Largest(verts,hair);
        if(balls==null || bars==null)return false;
        for(int i=0;i<2;i++)eyes[i]=Fit(verts,balls[i]);
        // Across the face from one eye to the other; up is toward the brows.
        var across=(eyes[1].centre-eyes[0].centre).normalized;
        var brow=(Mean(verts,bars[0])+Mean(verts,bars[1]))*.5f;
        for(int i=0;i<2;i++)
        {
            var e=eyes[i];
            e.right=(across-e.forward*Vector3.Dot(across,e.forward)).normalized;
            e.up=Vector3.Cross(e.forward,e.right).normalized;
            if(Vector3.Dot(e.up,brow-(eyes[0].centre+eyes[1].centre)*.5f)<0)e.up=e.up*-1f;
            e.side=i==0?-1:1;eyes[i]=e;
            // the brow above this eye
            int k=Vector3.Dot(Mean(verts,bars[0])-brow,across)*e.side>0?0:1;
            browMid[i]=Mean(verts,bars[k]);Pack(verts,hair,bars[k],out brows[i],out browTris[i]);
        }
        flip=Vector3.Dot(Vector3.Cross(eyes[0].right,eyes[0].up),eyes[0].forward)<0;
        return true;
    }
    public void Build(EyePose p,EyeStyle s)
    {
        vertices.Clear();foreach(var t in triangles)t.Clear();
        for(int i=0;i<2;i++)
        {
            eye=eyes[i];open=s.Open*eye.radius;eye.centre+=eye.forward*(eye.radius*s.Seat);
            bool dots=s.eyes==EyeStyle.Dots;
            // The type at rest, plus the reaction. Only a blink may close an eye the whole way.
            float lid=Mathf.Lerp(Mathf.Clamp(s.Lid+p.lid*s.Gain,s.Lid*.65f,.75f),1,p.blink),low=Mathf.Clamp01(p.squint*s.Gain);
            float turn=s.BrowTurn+p.browTurn,r=eye.radius,size=Mathf.Clamp(s.Pupil*(1+p.size*s.Gain),.3f,1.6f),pupil=r*.565f*size;
            if(!dots)pupil=Mathf.Min(pupil,Mathf.Min(open.x,open.y)-r*.18f);     // always a ring of white
            else
            {
                // No white to look across and no lids: the whole dot moves, grows and squashes, and a blink is a dash.
                Slide(p.look);float flat=p.crossed?0:Mathf.Clamp01(p.blink+Mathf.Max(0,p.lid)*.8f+low*.25f);
                open=s.Open*(r*size);float big=open.x*open.x/(r*r)-.384f;eye.centre+=eye.forward*(r*big*(big>0?.4f:.1f));       // a bigger dot sits higher, clear of the skin
                open=new Vector2(open.x*(1+.12f*flat),Mathf.Lerp(open.y,r*.07f,flat));
            }
            var room=dots?Vector2.zero:new Vector2(Mathf.Max(0,open.x-pupil*.82f),Mathf.Max(0,open.y-pupil*.82f));
            var at=new Vector2(Mathf.Clamp(p.look.x,-1,1)*room.x,Mathf.Clamp(p.look.y,-1,1)*room.y);
            bool shut=lid>.97f && !p.crossed;float close=p.crossed?0:Smooth(.72f,1,lid);
            if(!dots)
            {
                if(!shut)Disc(White,Vector2.zero,open,0,0,5,36);
                Socket(shut?Lid:Ink,r*.3f);Rim(Ink,r*.1f,1,1-close);
            }
            if(p.crossed){float up=r*(dots?.07f:.03f);Bar(r*.62f,r*.13f,up,true);Bar(r*.62f,r*.13f,up,false);}
            else if(dots)
            {
                bool dash=open.y<r*.2f;
                Disc(dash?Ink:Iris,at,open,r*.018f,r*.12f,3,28);
                if(!dash){Disc(Ink,at,open*.7f,r*.03f,0,2,24);Disc(Glint,new Vector2(open.x*.27f,open.y*.3f),new Vector2(open.x*.3f,open.y*.22f),r*.05f,0,1,12);}
            }
            else if(!shut)
            {
                Disc(Iris,at,new Vector2(pupil,pupil),r*.018f,0,3,28);
                Disc(Ink,at,new Vector2(pupil,pupil)*.62f,r*.03f,0,2,24);
                Disc(Glint,at*.92f+new Vector2(r*.17f,r*.18f),new Vector2(r*.2f,r*.145f)*Mathf.Lerp(.8f,1.1f,size-.5f),r*.05f,0,1,12);
            }
            if(!p.crossed && !dots)
            {
                Shade(1,lid,s.LidTilt+Mathf.Clamp(p.browTurn*.006f,-.08f,.08f));if(!shut)Shade(-1,low*.5f,0);
            }
            if(s.brow!=EyeStyle.NoBrow)Bristle(i,turn,s.BrowLift+p.browLift-.06f*p.blink,s.BrowTall);
        }
    }

    static float Smooth(float a,float b,float v){v=Mathf.Clamp01((v-a)/(b-a));return v*v*(3-2*v);}
    void Slide(Vector2 look)
    {
        eye.forward=(eye.forward+eye.right*(Mathf.Clamp(look.x,-1,1)*.13f)+eye.up*(Mathf.Clamp(look.y,-1,1)*.11f)).normalized;
        eye.right=(eye.right-eye.forward*Vector3.Dot(eye.right,eye.forward)).normalized;
        eye.up=(eye.up-eye.forward*Vector3.Dot(eye.up,eye.forward)-eye.right*Vector3.Dot(eye.up,eye.right)).normalized;
    }
    // A point on the eye at (x, y) from its middle, held inside the eye's own outline.
    Vector3 On(float x,float y,float lift,bool hold=true)
    {
        if(hold)
        {
            float e=x*x/(open.x*open.x)+y*y/(open.y*open.y);
            if(e>.98f){float k=Mathf.Sqrt(.98f/e);x*=k;y*=k;}
        }
        float R=eye.sphere+lift;
        return eye.centre+eye.right*x+eye.up*y+eye.forward*Mathf.Sqrt(Mathf.Max(0,R*R-x*x-y*y));
    }
    void Tri(int part,int a,int b,int c){var t=triangles[part];t.Add(a);t.Add(flip?c:b);t.Add(flip?b:c);}
    void Quad(int part,int a,int b,int c,int d){Tri(part,a,b,c);Tri(part,a,c,d);}
    // Rings from the middle outward; skirt carries the edge back into the head so no gap shows from the side.
    void Disc(int part,Vector2 at,Vector2 r,float lift,float skirt,int rings,int segs)
    {
        int first=vertices.Count;vertices.Add(On(at.x,at.y,lift,part!=White));
        for(int k=1;k<=rings+(skirt>0?1:0);k++)for(int j=0;j<segs;j++)
        {
            float a=Mathf.PI*2*j/segs,q=Mathf.Min(1,k/(float)rings);
            var v=On(at.x+Mathf.Cos(a)*r.x*q,at.y+Mathf.Sin(a)*r.y*q,lift,part!=White);
            vertices.Add(k>rings?v-eye.forward*skirt:v);
        }
        for(int j=0;j<segs;j++)Tri(part,first,first+1+j,first+1+(j+1)%segs);
        for(int k=0;k<rings-1+(skirt>0?1:0);k++)for(int j=0;j<segs;j++)
        {
            int a=first+1+k*segs+j,b=first+1+k*segs+(j+1)%segs;
            Quad(part,a,a+segs,b+segs,b);
        }
    }
    // The outline: a cord round the eye, with its own thickness for the lower and upper half. The upper half thins away as the
    // lid closes, so a shut eye is one curved line.
    void Rim(int part,float full,float below,float above)
    {
        const int segs=36,round=6;int first=vertices.Count;
        for(int j=0;j<segs;j++)
        {
            float a=Mathf.PI*2*j/segs,t=full*Mathf.Lerp(below,above,.5f+Mathf.Sin(a)*1.7f);var o=(eye.right*Mathf.Cos(a)*open.x+eye.up*Mathf.Sin(a)*open.y);
            var c=On(Mathf.Cos(a)*open.x,Mathf.Sin(a)*open.y,0,false);o=o.normalized;
            for(int k=0;k<round;k++){float b=Mathf.PI*2*k/round;vertices.Add(c+o*(Mathf.Cos(b)*t)+eye.forward*(Mathf.Sin(b)*t*1.4f));}
        }
        for(int j=0;j<segs;j++)for(int k=0;k<round;k++)
        {
            int n=(j+1)%segs,m=(k+1)%round;
            Quad(part,first+j*round+k,first+n*round+k,first+n*round+m,first+j*round+m);
        }
    }
    // From the outline back to the head, so no gap or white edge shows from the side: more outline, or skin when shut.
    void Socket(int part,float back)
    {
        const int segs=36;int first=vertices.Count;
        for(int j=0;j<segs;j++)
        {
            float a=Mathf.PI*2*j/segs,x=Mathf.Cos(a)*open.x,y=Mathf.Sin(a)*open.y;
            var v=On(x,y,0,false);vertices.Add(v);vertices.Add(v+(eye.right*x+eye.up*y)*.03f-eye.forward*back);
        }
        for(int j=0;j<segs;j++){int a=first+j*2,b=first+(j+1)%segs*2;Quad(part,a,a+1,b+1,b);}
    }
    // How far a lid stands off the ball: clear of the pupil in the middle, tucked under the outline at the edge.
    // It reaches a hair past the white, so none shows round a closing lid.
    Vector3 OnLid(float x,float y,float over)
    {
        float edge=Smooth(.9f,1,Mathf.Sqrt(x*x/(open.x*open.x)+y*y/(open.y*open.y))),k=1+.025f*edge;
        return On(x*k,y*k,eye.radius*(.012f+.063f*(1-edge)+over),false);
    }
    static readonly float[] LineRows={0,.05f,.1f,.2f,9};
    // A lid comes down (way 1) or up (way -1) over the eye, with an inked edge. When the lid has hardly moved, ink fills the
    // strip above it: a heavier outline and not two lines side by side.
    void Shade(int way,float amount,float tilt)
    {
        if(amount<.02f)return;
        float slope=tilt*eye.side*(1-amount),h=eye.radius*.05f;
        float Top(float x)=>open.y*Mathf.Sqrt(Mathf.Max(0,1-x*x/(open.x*open.x)));
        float Raw(float x)=>way*Mathf.Lerp(open.y,-open.y*(way>0?1:.0f),amount)+slope*x-way*open.y*.10f*(x/open.x)*(x/open.x)*(1-amount);
        // Where the edge crosses the eye, and how deep the lid is at its deepest.
        float from=2,to=-2,wide=0;const int scan=64;
        for(int c=0;c<=scan;c++)
        {
            float q=-1+2f*c/scan,x=q*open.x;if(Mathf.Abs(Raw(x))>Top(x))continue;
            from=Mathf.Min(from,q);to=Mathf.Max(to,q);wide=Mathf.Max(wide,way*(way*Top(x)-Raw(x))/open.y);
        }
        bool line=to-from>=.1f;if(!line){from=-1;to=1;}
        // The lid and its line share their columns, so neither shows through the other: ends, crossing, ends.
        const int side=3,mid=20,cols=mid+2*side;
        float Col(int c)=>open.x*(c<side?Mathf.Lerp(-1,from,1-Mathf.Cos(Mathf.PI*.5f*c/side)):c>side+mid?Mathf.Lerp(to,1,Mathf.Sin(Mathf.PI*.5f*(c-side-mid)/side)):(from+to)*.5f-(to-from)*.5f*Mathf.Cos(Mathf.PI*(c-side)/mid));
        const int down=12;int first=vertices.Count,rows=down+1;
        for(int c=0;c<=cols;c++)
        {
            float x=Col(c),top=Top(x),e=Mathf.Clamp(Raw(x),-top,top);
            for(int r=0;r<=down;r++){float y=way*Mathf.Max(way*e,top*Mathf.Cos(Mathf.PI*r/down));vertices.Add(OnLid(x,y,0));}      // closest together at both edges
        }
        for(int c=0;c<cols;c++)for(int r=0;r<rows-1;r++)
        {
            int a=first+c*rows+r,b=a+rows;
            if(way>0)Quad(Lid,a,a+1,b+1,b);else Quad(Lid,a,b,b+1,a+1);
        }
        if(!line)return;
        float fill=1-Smooth(.16f,.34f,wide);first=vertices.Count;rows=LineRows.Length;
        for(int c=side;c<=side+mid;c++)
        {
            float x=Col(c),top=Top(x),e=Raw(x),far=way*Mathf.Min(top,Mathf.Lerp(way*e+h,top,fill)),near=e-way*h;
            foreach(float d in LineRows){float y=way*Mathf.Max(way*near,way*far-d*open.y);vertices.Add(OnLid(x,y,.02f));}
        }
        for(int c=0;c<mid;c++)for(int r=0;r<rows-1;r++)
        {
            int a=first+c*rows+r,b=a+rows;
            if(way>0)Quad(Ink,a,a+1,b+1,b);else Quad(Ink,a,b,b+1,a+1);
        }
    }
    void Bar(float reach,float half,float up,bool upright)
    {
        int first=vertices.Count;const int n=6;
        for(int i=0;i<=n;i++)
        {
            float a=Mathf.Lerp(-reach,reach,i/(float)n);
            if(upright){vertices.Add(On(-half,a,up));vertices.Add(On(half,a,up));}
            else{vertices.Add(On(a,half,up));vertices.Add(On(a,-half,up));}
        }
        for(int i=0;i<n;i++)Quad(Ink,first+i*2,first+i*2+1,first+i*2+3,first+i*2+2);
    }
    // How far the forehead lies forward of the brow's middle, x outward and y up, all in eye radii. Fitted to the Halfway head
    // this face was made for; refit it if the head changes (fit_head.py).
    static float Head(float x,float y)
    {
        x=Mathf.Clamp(x,-1.6f,1.6f);y=Mathf.Clamp(y,-1.1f,1.1f);
        return y*(-.4653f+y*(-.153f+y*(-.0297f-y*.0099f)))+x*(-.1732f+y*(-.0206f+y*(-.0266f-y*.0115f))+x*(-.1649f+y*(-.04f-y*.023f)+x*(-.0231f-y*.0125f-x*.0083f)));
    }
    // The modelled brow, turned about its own middle, slid up or down and laid back on the forehead; tall makes it thin or
    // bushy. It is lifted as far as it must be to stay clear of the eye's outline.
    void Bristle(int i,float turn,float lift,float tall)
    {
        int first=vertices.Count;float r=eyes[i].radius,a=turn*Mathf.Deg2Rad*eye.side,ca=Mathf.Cos(a),sa=Mathf.Sin(a),up=lift*r,need=0;
        var e=eyes[i];var from=browMid[i]-e.centre;float fx=Vector3.Dot(from,e.right),fy=Vector3.Dot(from,e.up),ox=open.x+r*.17f,oy=open.y+r*.17f;
        float b=-22*Mathf.Deg2Rad*e.side,cb=Mathf.Cos(b),sb=Mathf.Sin(b);
        foreach(var v in brows[i])
        {
            var d=v-browMid[i];float x=Vector3.Dot(d,e.right),y=Vector3.Dot(d,e.up),z=Vector3.Dot(d,e.forward)-r*Head(x*e.side/r,y/r);
            // the bar's own slope is about 22 degrees; thin or thicken it across that line
            float along=x*cb+y*sb,over=(-x*sb+y*cb)*tall;
            x=along*cb-over*sb;y=along*sb+over*cb;
            var q=new Vector3(x*ca-y*sa,x*sa+y*ca+up,z);float ex=(q.x+fx)/ox;
            if(ex*ex<1)need=Mathf.Max(need,oy*Mathf.Sqrt(1-ex*ex)-q.y-fy);
            vertices.Add(q);
        }
        for(int k=first;k<vertices.Count;k++)
        {
            var q=vertices[k];q.y+=need;
            vertices[k]=browMid[i]+e.right*q.x+e.up*q.y+e.forward*(q.z+r*Head(q.x*e.side/r,q.y/r));
        }
        foreach(int t in browTris[i])triangles[Brow].Add(first+t);
    }

    static Vector3 Mean(Vector3[] v,List<int> set){var m=Vector3.zero;foreach(int i in set)m+=v[i];return m/set.Count;}
    // The two biggest joined pieces of a set of triangles, as vertex lists.
    static List<int>[] Largest(Vector3[] v,int[] tris)
    {
        var up=new Dictionary<int,int>();var same=new Dictionary<Vector3,int>();
        int Root(int i){while(up[i]!=i)i=up[i]=up[up[i]];return i;}
        foreach(int i in tris)
        {
            if(up.ContainsKey(i))continue;
            up[i]=i;if(same.TryGetValue(v[i],out int j))up[i]=j;else same[v[i]]=i;     // corners split by normals
        }
        for(int t=0;t<tris.Length;t+=3)for(int k=1;k<3;k++)up[Root(tris[t+k])]=Root(tris[t]);
        var sets=new Dictionary<int,List<int>>();
        foreach(int i in new List<int>(up.Keys)){int r=Root(i);if(!sets.TryGetValue(r,out var l))sets[r]=l=new List<int>();l.Add(i);}
        if(sets.Count<2)return null;
        // biggest by extent, not by vertex count
        var all=new List<List<int>>(sets.Values);
        float Size(List<int> l){var m=Mean(v,l);float d=0;foreach(int i in l)d=Mathf.Max(d,(v[i]-m).sqrMagnitude);return d;}
        all.Sort((a,b)=>Size(b).CompareTo(Size(a)));
        return new[]{all[0],all[1]};
    }
    static void Pack(Vector3[] v,int[] tris,List<int> set,out Vector3[] verts,out int[] outTris)
    {
        var map=new Dictionary<int,int>();var vs=new List<Vector3>();var ts=new List<int>();
        foreach(int i in set){map[i]=vs.Count;vs.Add(v[i]);}
        for(int t=0;t<tris.Length;t+=3)if(map.ContainsKey(tris[t]))for(int k=0;k<3;k++)ts.Add(map[tris[t+k]]);
        verts=vs.ToArray();outTris=ts.ToArray();
    }
    // The sphere through a lens of points: least squares on |p|^2 = 2 c.p + k.
    static Eye Fit(Vector3[] v,List<int> set)
    {
        var mean=Mean(v,set);var m=new double[4,5];float size=0;
        foreach(int i in set)size=Mathf.Max(size,(v[i]-mean).magnitude);
        foreach(int i in set)
        {
            var p=(v[i]-mean)/size;var row=new double[]{p.x,p.y,p.z,1,p.x*p.x+p.y*p.y+p.z*p.z};
            for(int a=0;a<4;a++)for(int b=0;b<5;b++)m[a,b]+=row[a]*row[b];
        }
        for(int c=0;c<4;c++)
        {
            int best=c;for(int r=c+1;r<4;r++)if(System.Math.Abs(m[r,c])>System.Math.Abs(m[best,c]))best=r;
            for(int k=0;k<5;k++){double t=m[c,k];m[c,k]=m[best,k];m[best,k]=t;}
            for(int r=0;r<4;r++)if(r!=c){double f=m[r,c]/m[c,c];for(int k=c;k<5;k++)m[r,k]-=f*m[c,k];}
        }
        double x=m[0,4]/m[0,0]/2,y=m[1,4]/m[1,1]/2,z=m[2,4]/m[2,2]/2,w=m[3,4]/m[3,3];
        var local=new Vector3((float)x,(float)y,(float)z);
        var e=new Eye{centre=mean+local*size,sphere=(float)System.Math.Sqrt(System.Math.Max(1e-9,w+x*x+y*y+z*z))*size};
        e.forward=(local*-1f).normalized;
        float reach=0;foreach(int i in set){var d=v[i]-e.centre;d-=e.forward*Vector3.Dot(d,e.forward);reach=Mathf.Max(reach,d.magnitude);}
        e.radius=reach;return e;
    }
}
