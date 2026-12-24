using System;
using System.Collections.Generic;
using UnityEngine;

// What hangs loose on a creature: hair, manes, cloth, the ends of straps, hanging links, smoke. Short chains of bones (Art/Bestiary/forge/sway.py lays
// them in) that follow the body late, fall, swing on past it and are stopped by its legs and by the floor. No clip speaks of these bones, so every
// blow, antic and joining clip has it for nothing. BestiaryImport puts this on the bodies and on what the variants wear.
[DefaultExecutionOrder(30500)]
public sealed class BeastSway : MonoBehaviour
{
    [Serializable] public sealed class Chain
    {
        public float[] far={};
        public string kind="H",root="";
        public string[] bones={};
        public float firm=1;
        public int beside=-1;           // the strip of the same cloth next to this one
        public int[] hard={};           // which of the body's limbs it may not pass through, and how near it may come to each
        public float[] clear={};
    }
    [Serializable] public sealed class Limb{public string a="",b="";}
    [Serializable] public sealed class Book{public Limb[] hard={};public Chain[] chains={};}
    public Book book=new();

    // Toward the shape it was made in (at the root, at the tip), drag, weight, how much the air moves it, how far it may bend. The same figures as sway.py.
    struct Rule{public float root,tip,drag,weight,air,bend;}
    static readonly Dictionary<string,Rule> rules=new()
    {
        ["H"]=new Rule{root=.20f,tip=.09f,drag=.10f,weight=4,air=.35f,bend=75},
        ["C"]=new Rule{root=.075f,tip=.022f,drag=.07f,weight=9,air=.5f,bend=110},
        ["K"]=new Rule{root=.012f,tip=.012f,drag=.04f,weight=9.8f,air=.05f,bend=150},
        ["S"]=new Rule{root=.055f,tip=.018f,drag=.16f,weight=-1.4f,air=1.5f,bend=120}
    };
    const float Floor=.02f;                        // how far above the floor the middle of a lock or a strip stops
    const float Step=1f/60,Near=22,Leap=1.6f;      // seconds; metres beyond which nobody could tell; metres a root may go in one frame before it is a new place

    sealed class Line
    {
        public Chain told;public Rule rule;public Transform root;public Transform[] bone;public Vector3[] rest,at,was;public float[] length;
        public Vector3 from;public Quaternion turn;public float phase,reach;public Transform[] farOn;public Vector3[] far;
    }
    readonly List<Line> lines=new();
    Transform[] limbA={},limbB={};
    readonly List<Renderer> skins=new();
    Transform feet;
    bool bound,fresh=true;
    float clock;
    public int Chains=>lines.Count;

    public static Transform Find(Transform t,string name)
    {
        if(t.name==name)return t;
        for(int i=0;i<t.childCount;i++){var f=Find(t.GetChild(i),name);if(f)return f;}
        return null;
    }
    void Start()=>Bind();
    void OnEnable()=>fresh=true;
    public void Bind()
    {
        if(bound)return;
        bound=true;
        var brain=GetComponentInParent<MonsterBrain>();var body=brain?brain.Figure:transform;feet=brain?brain.transform:transform;
        limbA=new Transform[book.hard.Length];limbB=new Transform[book.hard.Length];
        for(int i=0;i<book.hard.Length;i++){limbA[i]=Find(body,book.hard[i].a);limbB[i]=Find(body,book.hard[i].b);}
        foreach(var c in book.chains)
        {
            var bones=new Transform[c.bones.Length];bool whole=bones.Length>1 && rules.ContainsKey(c.kind);
            for(int i=0;i<bones.Length;i++){bones[i]=Find(transform,c.bones[i]);if(!bones[i])whole=false;}
            // A chain that is not all there keeps its place, so that its neighbours' numbers stay true.
            if(!whole){lines.Add(null);continue;}
            int n=bones.Length;var l=new Line{told=c,rule=rules[c.kind],bone=bones,root=bones[0].parent,rest=new Vector3[n],at=new Vector3[n],was=new Vector3[n],length=new float[n],phase=lines.Count};
            for(int i=0;i<n;i++)l.rest[i]=bones[i].localPosition;
            // far: which bone, then where from it (left +x, face -y, up +z), for the outermost hairs of a lock.
            int m=c.far==null?0:c.far.Length/4;l.farOn=new Transform[m];l.far=new Vector3[m];
            for(int i=0;i<m;i++){int o=i*4;l.farOn[i]=bones[Mathf.Clamp((int)c.far[o],0,n-1)];l.far[i]=new Vector3(-c.far[o+1],c.far[o+3],-c.far[o+2]);float d=l.far[i].magnitude;for(int j=1;j<n;j++)d+=l.rest[j].magnitude;l.reach=Mathf.Max(l.reach,d);}
            lines.Add(l);
        }
        foreach(var r in GetComponentsInChildren<Renderer>(true))if(r.name.EndsWith("_LOD0") || r.name.EndsWith("_LOD1"))skins.Add(r);
        // The far copy does not swing, and the bounds must hold what flies out.
        if(lines.TrueForAll(l=>l==null))enabled=false;
    }
    // Hair under a helmet: drawn in to its roots.
    public void Tuck(string bone)
    {
        Bind();
        foreach(var l in lines)if(l!=null && l.root.name==bone && l.told.kind=="H")l.bone[0].localScale=Vector3.one*.001f;
    }
    bool Seen()
    {
        var cam=Camera.main;
        if(cam && (cam.transform.position-transform.position).sqrMagnitude>Near*Near)return false;
        if(skins.Count==0)return true;
        foreach(var r in skins)if(r && r.isVisible)return true;
        return false;
    }
    void LateUpdate()
    {
        if(!bound)Bind();
        float dt=Time.deltaTime;
        if(dt<=0)return;
        if(!Seen()){if(!fresh){fresh=true;Rest();}return;}
        Swing(dt);
    }
    void Rest(){foreach(var l in lines)if(l!=null)foreach(var b in l.bone)b.localRotation=Quaternion.identity;}
    // Public so that a trial can drive it without a camera.
    public void Swing(float dt)
    {
        float scale=feet?feet.lossyScale.x:1;      // a variant may be larger than it was made
        int steps=fresh?30:Mathf.Clamp(Mathf.CeilToInt(dt/Step-.01f),1,5);
        float h=fresh?Step:Mathf.Min(dt/steps,Step*2),f=h*60;
        foreach(var l in lines)
        {
            if(l==null)continue;
            var at=l.root.TransformPoint(l.rest[0]);var turn=l.root.rotation;
            if(!fresh && (at-l.from).sqrMagnitude>Leap*Leap)Lay(l,at,turn);
            if(fresh){Lay(l,at,turn);l.from=at;}
            l.turn=turn;
        }
        float floor=feet?feet.position.y+Floor*scale:float.NegativeInfinity;
        for(int s=0;s<steps;s++)
        {
            clock+=h;
            foreach(var l in lines)
            {
                if(l==null)continue;
                var top=l.root.TransformPoint(l.rest[0]);top=Vector3.Lerp(l.from,top,(s+1f)/steps);
                l.at[0]=top;var turn=l.turn;int seg=l.bone.Length-1;float keep=Mathf.Pow(1-l.rule.drag,f),cos=Mathf.Cos(l.rule.bend*Mathf.Deg2Rad);
                var gust=new Vector3(Mathf.Sin(clock*1.7f+top.z*2+l.phase),.3f*Mathf.Sin(clock*2.3f+l.phase),Mathf.Cos(clock*1.3f+top.x*2+l.phase*.7f))*l.rule.air;
                var push=(new Vector3(0,-l.rule.weight,0)+gust)*(h*h);
                for(int j=1;j<=seg;j++)
                {
                    float firm=Mathf.Min(.9f,Mathf.Lerp(l.rule.root,l.rule.tip,(j-1f)/Mathf.Max(1,seg-1))*l.told.firm),pull=1-Mathf.Pow(1-firm,f);
                    var way=turn*(l.rest[j].normalized);var aim=way*l.length[j];var x=l.at[j];var v=(x-l.was[j])*keep;l.was[j]=x;
                    x+=v+push;x+=(l.at[j-1]+aim-x)*pull;
                    for(int k=0;k<l.told.hard.Length;k++)
                    {
                        var a=limbA[l.told.hard[k]];var b=limbB[l.told.hard[k]];if(!a || !b)continue;
                        var p=a.position;var pq=b.position-p;var o=x-p-pq*Mathf.Clamp01(Vector3.Dot(x-p,pq)/Mathf.Max(1e-6f,pq.sqrMagnitude));float d=o.magnitude,r=l.told.clear[k]*scale;
                        if(d<r)x+=o*((r-d)/Mathf.Max(d,1e-5f));
                    }
                    if(x.y<floor){x.y=floor;var w=l.was[j];w.x+=(x.x-w.x)*.5f;w.z+=(x.z-w.z)*.5f;l.was[j]=w;}
                    var dir=x-l.at[j-1];dir=dir.sqrMagnitude>1e-10f?dir.normalized:way;float c=Vector3.Dot(dir,way);
                    if(c<cos){var side=dir-way*c;side=side.sqrMagnitude>1e-8f?side.normalized:Vector3.Cross(way,Vector3.right).normalized;dir=way*cos+side*Mathf.Sin(l.rule.bend*Mathf.Deg2Rad);}
                    // The floor has the last word: hair under somebody who lies dead spreads out over it, however far it has to bend for that.
                    dir=Over(l.at[j-1],dir,l.length[j],floor);
                    l.at[j]=l.at[j-1]+dir*l.length[j];turn=Quaternion.FromToRotation(way,dir)*turn;
                }
            }
            // Strips of one cloth stay beside each other.
            foreach(var l in lines)
            {
                if(l==null || l.told.beside<0 || l.told.beside>=lines.Count)continue;
                var o=lines[l.told.beside];if(o==null)continue;
                for(int j=1;j<Mathf.Min(l.at.Length,o.at.Length);j++)
                {
                    var d=l.at[j]-o.at[j];float n=d.magnitude,w=Apart(l,o,j);if(n<1e-5f || w<=0)continue;
                    var e=d*((Mathf.Clamp(n,w*.7f,w*1.15f)-n)*.5f/n);l.at[j]+=e;o.at[j]-=e;
                }
            }
        }
        foreach(var l in lines)
        {
            if(l==null)continue;
            l.from=l.at[0];var turn=l.turn;
            for(int j=1;j<l.at.Length;j++){var d=l.at[j]-l.at[j-1];if(l.at[j].y<floor && d.sqrMagnitude>1e-10f)l.at[j]=l.at[j-1]+Over(l.at[j-1],d.normalized,d.magnitude,floor)*d.magnitude;}
            for(int j=0;j+1<l.bone.Length;j++)
            {
                var way=turn*l.rest[j+1].normalized;var d=l.at[j+1]-l.at[j];
                turn=Quaternion.FromToRotation(way,d.sqrMagnitude>1e-10f?d:way)*turn;l.bone[j].rotation=turn;
            }
            if(l.bone[0].position.y-floor<l.reach*scale)Press(l,floor);
        }
        fresh=false;
    }
    // A lock is a good deal broader than its bones. What of it would lie in the floor lifts all of it, until it lies on the floor spread out.
    static void Press(Line l,float floor)
    {
        for(int k=0;k<4;k++)
        {
            var low=Vector3.zero;float y=floor-.01f;
            for(int i=0;i<l.far.Length;i++){var p=l.farOn[i].TransformPoint(l.far[i]);if(p.y<y){y=p.y;low=p;}}
            if(y>=floor-.01f)return;
            var root=l.bone[0].position;var way=low-root;float d=way.magnitude;if(d<.01f)return;
            l.bone[0].rotation=Quaternion.FromToRotation(way,Over(root,way/d,d,floor))*l.bone[0].rotation;
        }
    }
    static Vector3 Over(Vector3 from,Vector3 dir,float length,float floor)
    {
        if(length<1e-5f || from.y+dir.y*length>=floor)return dir;
        float up=Mathf.Min(1,(floor-from.y)/length);var flat=new Vector3(dir.x,0,dir.z);flat=flat.sqrMagnitude>1e-8f?flat.normalized:Vector3.right;
        return flat*Mathf.Sqrt(1-up*up)+Vector3.up*up;
    }
    static float Apart(Line a,Line b,int j)
    {
        Vector3 x=Vector3.zero,y=Vector3.zero;for(int i=0;i<=j;i++){x+=a.rest[i];y+=b.rest[i];}
        return a.root==b.root?a.root.TransformVector(x-y).magnitude:0;
    }
    void Lay(Line l,Vector3 at,Quaternion turn)
    {
        l.at[0]=l.was[0]=l.from=at;
        for(int j=1;j<l.bone.Length;j++)
        {
            l.length[j]=l.root.TransformVector(l.rest[j]).magnitude;
            l.at[j]=l.was[j]=l.at[j-1]+turn*l.rest[j].normalized*l.length[j];
        }
    }
}
