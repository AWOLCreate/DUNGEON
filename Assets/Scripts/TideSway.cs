using System;
using System.Collections.Generic;
using UnityEngine;

// Hair, beard, stole, lappets, cords, robes, weed: whatever hangs from a creature on lines of bones named Sway_<line>_<n>, with
// SwayEnd_<line> at the tip. Nothing animates those bones; this does. Each place on a line has weight: it keeps going as it
// was, falls, is drawn a little toward the way it was combed, keeps its distance from the one above it and stays out of the
// body (capsules laid between the bones Guard_<n>_a and Guard_<n>_b). Under water it stops falling: it lifts, spreads and
// goes with the current, and when the water leaves it comes down soaked and drips for a while.
// The same rules were tried and filmed outside the engine first: Art/Cathedral/Creatures/bishop/sway.py and hangs.py.
// It is only seen: nothing collides with it and it changes nothing in the fight.
[DefaultExecutionOrder(60)]
public sealed class TideSway : MonoBehaviour
{
    [Serializable] public struct Feel
    {
        [Tooltip("Lines whose names start with this.")] public string name;
        [Tooltip("How many times a second the root is drawn back to the way it was combed.")] public float root;
        [Tooltip("The same at the tip. Lower: looser.")] public float tip;
        [Tooltip("The earth's pull, times the usual.")] public float heavy;
        [Tooltip("How fast the air stills it.")] public float air;
        [Tooltip("Metres a second a second it rises under water; below nothing, it sinks.")] public float lift;
        [Tooltip("How far it stands off the body, in metres.")] public float girth;
        [Header("Cloth, and hair in curtains")]
        [Tooltip("Lines of one name (Rag0, Rag1 ...) are one cloth: how far two neighbours may part at the top and at the tip, times what they were. Nought: each hangs by itself.")] public float tieTop,tieTip;
        [Tooltip("The last of them is the first one's neighbour.")] public bool ring;
        [Tooltip("Its bones turn to where their neighbours are, so that the cloth does not twist strip by strip.")] public bool sheet;
        [Tooltip("How sharply two links may fold on one another: the least between the ends of both, of what it is when they lie straight.")] public float stiff;
        [Tooltip("How hard it beats in the wind of its own going.")] public float flap;
    }
    public Feel[] feels=
    {
        new(){name="Beard",root=30,tip=.9f,heavy=1,air=.7f,lift=2.0f,girth=.018f},
        new(){name="Fore",root=40,tip=.5f,heavy=1,air=.6f,lift=2.0f,girth=.018f},
        new(){name="Back",root=40,tip=.5f,heavy=1,air=.6f,lift=2.0f,girth=.018f},
        new(){name="Lappet",root=8,tip=.6f,heavy=1,air=1.8f,lift=2.0f,girth=.010f},
        new(){name="Stole",root=6,tip=.4f,heavy=1,air=1.8f,lift=2.0f,girth=.018f},
        new(){name="Cord",root=2,tip=.2f,heavy=1.2f,air=.6f,lift=-2.6f,girth=.021f},
        new(){name="Cross",root=2,tip=.5f,heavy=1.4f,air=.5f,lift=-2.6f,girth=.014f},
        // What the others of the Cathedral wear: robes, weed, a chain, the crab's altar cloth, and a votive's skirts and stings.
        new(){name="Hem",root=9,tip=2.4f,heavy=1,air=2.6f,lift=.5f,girth=.014f},
        new(){name="Weed",root=3,tip=.4f,heavy=1,air=1.6f,lift=2.4f,girth=.012f},
        new(){name="Chain",root=1.5f,tip=.3f,heavy=1.5f,air=.5f,lift=-4,girth=.02f},
        new(){name="Cloth",root=6,tip=.4f,heavy=1,air=1.8f,lift=2.0f,girth=.018f},
        new(){name="Lace",root=5,tip=1.2f,heavy=.25f,air=2.6f,lift=1.2f,girth=.01f},
        new(){name="Thread",root=4,tip=.7f,heavy=.2f,air=2.2f,lift=1.2f,girth=.01f},
        // What the thing in the Vigil Saint wears: grave linen round its hips and over its back, ends of it come loose, and its hair.
        new(){name="Rag",root=5,tip=.05f,heavy=1.2f,air=2.3f,lift=.6f,girth=.016f,tieTop=1.06f,tieTip=1.35f,ring=true,sheet=true,stiff=.74f,flap=.40f},
        new(){name="Shroud",root=6,tip=.05f,heavy=1.2f,air=2.2f,lift=.6f,girth=.016f,tieTop=1.05f,tieTip=1.30f,sheet=true,stiff=.74f,flap=.42f},
        new(){name="End",root=.9f,tip=.03f,heavy=1.1f,air=2.6f,lift=.8f,girth=.012f,stiff=.66f,flap=.45f},
        new(){name="Hair",root=26,tip=.06f,heavy=1.1f,air=1.3f,lift=2,girth=.016f,tieTop=1.4f,tieTip=2.2f,stiff=.62f,flap=.30f},
    };
    [Tooltip("It is long enough to lie on the floor, and does.")] public bool floors;
    [Tooltip("The capsules of the body, thickest part of each, in metres: one for every pair of Guard bones, in order.")] public float[] guards={};
    public float gravity=9.8f;
    [Tooltip("How fast the water stills it, and how fast the water itself moves, metres a second.")] public float thick=5.5f,current=.73f;
    [Tooltip("Metres a second a second of stirring air.")] public float draught=.44f;
    [Range(0,1)] [Tooltip("How much of its hold on the combed shape hair loses under water.")] public float loosened=.85f;
    [Tooltip("Farther from the camera than this it hangs still.")] public float reach=48;
    // Height of the water where he is; far below the floor when there is none.
    public Func<Vector3,float> Water;
    const float Tick=1f/90;const int Passes=3;

    sealed class Line
    {
        public string name;public Feel feel;public Transform anchor;public Transform[] bones;
        public Vector3[] off,at,was;public Quaternion[] turn;public Vector3[] way;public float[] length,hold;public float[,] room;
        public string family;public int number;public Line before,after;public Vector3[] across;
    }
    sealed class Tie{public Line a,b;public int count;public float[] most,least;}
    readonly List<Line> lines=new();readonly List<Tie> ties=new();
    public int Ties=>ties.Count;
    Transform[] ga={},gb={};Vector3[] a0={},b0={},a1={},b1={};Vector3[] root0={},root1={};Quaternion[] aim0={},aim1={};
    float left,clock,wetness=1;Vector3 stood;bool laid;ParticleSystem drip;float dripAt;
    // For the trials: how far the deepest place lies inside him, and how fast the tips are going.
    public float Worst {get;private set;}
    public float Pace {get;private set;}
    public int Count=>lines.Count;
    public float Wet=>wetness;
    public Vector3 Tip(string line){var l=lines.Find(x=>x.name==line);return l==null?transform.position:l.at[^1];}

    // Called once, while the creature stands in the pose its bones were laid in or any other: only the lines' own rest matters.
    public void Bind(GameObject visual)
    {
        lines.Clear();var all=visual.GetComponentsInChildren<Transform>(true);var by=new Dictionary<string,Transform>();foreach(var t in all)by[t.name]=t;
        var a=new List<Transform>();var b=new List<Transform>();
        for(int i=0;by.TryGetValue($"Guard_{i}_a",out var g) && by.TryGetValue($"Guard_{i}_b",out var h);i++){a.Add(g);b.Add(h);}
        ga=a.ToArray();gb=b.ToArray();a0=new Vector3[ga.Length];b0=new Vector3[ga.Length];a1=new Vector3[ga.Length];b1=new Vector3[ga.Length];
        foreach(var t in all)
        {
            if(!t.name.StartsWith("Sway_") || !t.name.EndsWith("_0"))continue;
            string name=t.name[5..^2];if(!by.TryGetValue("SwayEnd_"+name,out var end) || !t.parent)continue;
            var bones=new List<Transform>();for(int i=0;by.TryGetValue($"Sway_{name}_{i}",out var x);i++)bones.Add(x);
            var feel=feels[0];foreach(var f in feels)if(name.StartsWith(f.name)){feel=f;break;}
            int n=bones.Count+1;var l=new Line{name=name,feel=feel,anchor=t.parent,bones=bones.ToArray(),off=new Vector3[n],at=new Vector3[n],was=new Vector3[n],turn=new Quaternion[n-1],way=new Vector3[n-1],length=new float[n-1],hold=new float[n],room=new float[n,ga.Length]};
            var inverse=Quaternion.Inverse(l.anchor.rotation);
            for(int i=0;i<n;i++)
            {
                var place=i<n-1?bones[i]:end;l.off[i]=inverse*(place.position-l.anchor.position);float k=i/(n-1f);l.hold[i]=Mathf.Exp(Mathf.Lerp(Mathf.Log(feel.root),Mathf.Log(feel.tip),k));
                if(i<n-1)l.turn[i]=inverse*bones[i].rotation;
            }
            for(int i=0;i<n-1;i++){var d=l.off[i+1]-l.off[i];l.length[i]=d.magnitude;l.way[i]=d.normalized;}
            (l.family,l.number)=Kin(name);lines.Add(l);
        }
        Weave();
        root0=new Vector3[lines.Count];root1=new Vector3[lines.Count];aim0=new Quaternion[lines.Count];aim1=new Quaternion[lines.Count];
        // He is never pushed off the way he was combed: a place that lies inside a capsule at rest makes that capsule thinner for itself.
        Read(a1,b1,root1,aim1);
        foreach(var l in lines)for(int i=0;i<l.at.Length;i++)
        {
            var p=l.anchor.position+l.anchor.rotation*l.off[i];
            for(int g=0;g<ga.Length;g++)l.room[i,g]=Mathf.Min((g<guards.Length?guards[g]:0)+l.feel.girth,Far(p,a1[g],b1[g])-.001f);
        }
        Lay();
    }
    // "Rag11" is the eleventh of the rags, "HairC" the third lock of the hair.
    static (string,int) Kin(string n)
    {
        int e=n.Length;while(e>0 && (char.IsDigit(n[e-1]) || n[e-1]=='x'))e--;
        if(e<n.Length && e>0)return (n[..e],int.TryParse(n[e..].TrimEnd('x'),out int i)?i:0);
        return n.Length>1 && char.IsUpper(n[^1])?(n[..^1],n[^1]-'A'):(n,0);
    }
    // Which lines are neighbours in one cloth, and how far they may part.
    void Weave()
    {
        ties.Clear();
        foreach(var l in lines)
        {
            if(l.feel.tieTop<=0)continue;
            var next=lines.Find(x=>x.family==l.family && x.number==l.number+1 && x.anchor==l.anchor);
            if(next==null && l.feel.ring && l.number>1)next=lines.Find(x=>x.family==l.family && x.number==0 && x.anchor==l.anchor);
            if(next==null)continue;
            int n=Mathf.Min(l.off.Length,next.off.Length);var t=new Tie{a=l,b=next,count=n,most=new float[n],least=new float[n]};
            for(int i=0;i<n;i++){float r=(l.off[i]-next.off[i]).magnitude,u=i/(n-1f);t.most[i]=r*Mathf.Lerp(l.feel.tieTop,l.feel.tieTip,u*u);t.least[i]=r*.3f;}
            ties.Add(t);if(l.feel.sheet){l.after=next;next.before=l;}
        }
        foreach(var l in lines)if(l.before!=null || l.after!=null){l.across=new Vector3[l.off.Length];for(int i=0;i<l.across.Length;i++)l.across[i]=Across(l,i,true);}
    }
    // From a place's neighbour on one side to its neighbour on the other.
    static Vector3 Across(Line l,int i,bool rest)
    {
        var a=l.before??l;var b=l.after??l;var p=rest?a.off:a.at;var q=rest?b.off:b.at;return q[Mathf.Min(i,q.Length-1)]-p[Mathf.Min(i,p.Length-1)];
    }
    static float Far(Vector3 p,Vector3 a,Vector3 b){var d=b-a;float t=Mathf.Clamp01(Vector3.Dot(p-a,d)/Mathf.Max(1e-8f,d.sqrMagnitude));return (p-a-d*t).magnitude;}
    void Read(Vector3[] a,Vector3[] b,Vector3[] r,Quaternion[] q)
    {
        for(int i=0;i<ga.Length;i++){a[i]=ga[i].position;b[i]=gb[i].position;}
        for(int i=0;i<lines.Count;i++)lines[i].anchor.GetPositionAndRotation(out r[i],out q[i]);
    }
    // Set down as he wears it: after a jump, a load, or a change of body.
    public void Lay()
    {
        if(lines.Count==0)return;
        Read(a1,b1,root1,aim1);Array.Copy(a1,a0,a1.Length);Array.Copy(b1,b0,b1.Length);Array.Copy(root1,root0,root1.Length);Array.Copy(aim1,aim0,aim1.Length);
        for(int i=0;i<lines.Count;i++){var l=lines[i];for(int j=0;j<l.at.Length;j++)l.at[j]=l.was[j]=root1[i]+aim1[i]*l.off[j];}
        stood=transform.position;laid=true;left=0;
    }
    float Surface()
    {
        if(Water!=null)return Water(transform.position);
        var foot=transform.position+Vector3.up*.05f;float d=CathedralTide.DepthAt(foot);return d>0?foot.y+d:float.NegativeInfinity;
    }
    void LateUpdate()
    {
        float dt=Time.deltaTime;if(!laid || dt<=0)return;
        if((transform.position-stood).sqrMagnitude>9){Lay();Show();return;}
        stood=transform.position;
        var eye=Camera.main;if(eye && (eye.transform.position-stood).sqrMagnitude>reach*reach)return;
        Read(a1,b1,root1,aim1);
        left=Mathf.Min(left+dt,.07f);int steps=Mathf.FloorToInt(left/Tick);left-=steps*Tick;
        if(steps==0)return;      // the bones ride on what they hang from until the next tick
        float water=Surface();float under=0;Pace=0;span=1/(steps*Tick);ground=transform.position.y+.012f;
        for(int s=0;s<steps;s++)under=Step((s+1f)/steps,water);
        Array.Copy(a1,a0,a1.Length);Array.Copy(b1,b0,b1.Length);Array.Copy(root1,root0,root1.Length);Array.Copy(aim1,aim0,aim1.Length);
        wetness=under>.15f?1:Mathf.MoveTowards(wetness,.18f,dt/26);Drip(under,dt);Show();
    }
    // One tick. Returns the share of all places that are under water.
    float span,ground;
    float Step(float part,float water)
    {
        clock+=Tick;Span<Vector3> a=stackalloc Vector3[ga.Length],d=stackalloc Vector3[ga.Length];Span<float> inv=stackalloc float[ga.Length];
        for(int g=0;g<ga.Length;g++){a[g]=Vector3.Lerp(a0[g],a1[g],part);d[g]=Vector3.Lerp(b0[g],b1[g],part)-a[g];inv[g]=1/Mathf.Max(1e-8f,d[g].sqrMagnitude);}
        int soaked=0,places=0;float deepest=0;
        for(int n=0;n<lines.Count;n++)
        {
            var l=lines[n];var f=l.feel;int m=l.at.Length;var root=Vector3.Lerp(root0[n],root1[n],part);var aim=Quaternion.Slerp(aim0[n],aim1[n],part);
            // The wind of its own going: a flag's wave, running down it from where it is held, across the way it goes.
            var going=(root1[n]-root0[n])*span;float pace=Mathf.Min(going.magnitude,7),beat=f.flap>0 && pace>.5f?f.flap*Mathf.Pow(pace,1.35f):0;var side=beat>0?Vector3.Cross(going,Vector3.up).normalized:Vector3.zero;
            for(int j=0;j<m;j++)
            {
                var p=l.at[j];var combed=root+aim*l.off[j];float wet=Mathf.Clamp01((water-p.y)/.1f);places++;if(wet>.5f)soaked++;
                float still=Mathf.Exp(-(f.air*(1-wet)+thick*wet)*Tick);var go=(p-l.was[j])*still;if(go.sqrMagnitude>.04f)go=go.normalized*.2f;
                var pull=Vector3.up*(Mathf.Lerp(-gravity*f.heavy,f.lift,wet));if(wet<1)pull+=new Vector3(Mathf.Sin(clock*1.3f+p.y*2.9f),0,Mathf.Cos(clock*.9f+p.x*4))*(draught*(1-wet));
                if(beat>0){float ph=clock*(5.5f+1.6f*pace)-j*1.25f+l.number*2.4f,a_=beat*Mathf.Pow(j/(m-1f),.7f)*(1-wet);pull+=side*(Mathf.Sin(ph)*a_)+Vector3.up*(Mathf.Cos(ph*.73f+1)*a_*.35f);}
                go+=pull*(Tick*Tick);if(wet>0)go+=Flow(p)*(wet*(1-still)*Tick);
                l.was[j]=p;p+=go;float k=1-Mathf.Exp(-l.hold[j]*(1-loosened*wet)*Tick);if(j==1)k=Mathf.Min(1,k*3);
                p+=(combed-p)*k;l.at[j]=j==0?combed:p;
            }
            for(int pass=0;pass<Passes;pass++)
            {
                for(int j=1;j<m;j++)
                {
                    var o=l.at[j]-l.at[j-1];float len=o.magnitude;if(len<1e-6f){o=aim*l.way[j-1];len=1;}
                    float want=l.length[j-1]/len;if(j>1 && len<=l.length[j-1]*1.002f)want=1+(want-1)*.8f;l.at[j]=l.at[j-1]+o*want;
                }
                if(f.stiff>0)for(int j=2;j<m;j++)
                {
                    var o=l.at[j]-l.at[j-2];float len=o.magnitude+1e-6f,least=(l.length[j-1]+l.length[j-2])*f.stiff;if(len<least)l.at[j]+=o*((least-len)/len*.6f);
                }
                for(int j=1;j<m;j++)for(int g=0;g<a.Length;g++)
                {
                    float r=l.room[j,g];if(r<=0)continue;var o=l.at[j]-a[g];float t=Mathf.Clamp01(Vector3.Dot(o,d[g])*inv[g]);o-=d[g]*t;float q=o.sqrMagnitude;if(q>=r*r || q<1e-10f)continue;
                    q=Mathf.Sqrt(q);l.at[j]+=o*((r-q)/q);l.was[j]+=(l.at[j]-l.was[j])*.06f;if(pass==Passes-1)deepest=Mathf.Max(deepest,r-q);
                }
                // What is long enough to lie on the floor lies on it, and drags.
                if(floors)for(int j=1;j<m;j++)if(l.at[j].y<ground){l.at[j].y=ground;l.was[j]+=(l.at[j]-l.was[j])*.10f;}
            }
            Pace=Mathf.Max(Pace,(l.at[m-1]-l.was[m-1]).magnitude/Tick);
        }
        foreach(var t in ties)for(int j=1;j<t.count;j++)
        {
            var o=t.b.at[j]-t.a.at[j];float len=o.magnitude+1e-6f,k=len>t.most[j]?1-t.most[j]/len:len<t.least[j]?1-t.least[j]/len:0;
            if(k!=0){o*=k*.5f;t.a.at[j]+=o;t.b.at[j]-=o;}
        }
        Worst=deepest;return places>0?soaked/(float)places:0;
    }
    // Slow turning water: enough to keep it from ever hanging quite still.
    Vector3 Flow(Vector3 p)
    {
        var q=p*1.77f;return new Vector3(Mathf.Sin(q.z*1.7f+clock*1.1f)+.6f*Mathf.Sin(q.y*2.3f-clock*.8f),.45f*Mathf.Sin(q.x*2.1f+clock*.7f)+.35f,Mathf.Cos(q.x*1.9f-clock*.9f)+.5f*Mathf.Sin(q.y*1.7f+clock*1.3f))*current;
    }
    // Turn each bone to look at the next place, with no more twist than that takes.
    void Show()
    {
        for(int n=0;n<lines.Count;n++)
        {
            var l=lines[n];var q=Quaternion.identity;var aim=l.anchor.rotation;
            if(l.across!=null)
            {
                // A piece of a cloth: it faces the way the cloth faces there.
                for(int i=0;i<l.bones.Length;i++)
                {
                    var t=l.at[i+1]-l.at[i];var up=Vector3.Cross(t,Across(l,i,false)+Across(l,i+1,false));var up0=Vector3.Cross(l.way[i],l.across[i]+l.across[i+1]);
                    if(t.sqrMagnitude>1e-10f && up.sqrMagnitude>1e-12f && up0.sqrMagnitude>1e-12f)q=Quaternion.LookRotation(t,up)*Quaternion.Inverse(Quaternion.LookRotation(l.way[i],up0));else q=aim;
                    l.bones[i].SetPositionAndRotation(l.at[i],q*l.turn[i]);
                }
                continue;
            }
            for(int i=0;i<l.bones.Length;i++)
            {
                var d=l.at[i+1]-l.at[i];if(d.sqrMagnitude>1e-10f)q=Quaternion.FromToRotation(q*(aim*l.way[i]),d)*q;
                l.bones[i].SetPositionAndRotation(l.at[i],q*(aim*l.turn[i]));
            }
        }
    }
    // Drops off the beard and the hems. Many as he comes up, then one now and again: he is never dry.
    void Drip(float under,float dt)
    {
        if(under>.5f)return;
        dripAt-=dt*Mathf.Lerp(1.2f,26,Mathf.InverseLerp(.18f,1,wetness)*wetness);if(dripAt>0)return;dripAt+=1;if(dripAt<0)dripAt=0;
        if(lines.Count==0)return;if(!drip)drip=Drops();
        var l=lines[UnityEngine.Random.Range(0,lines.Count)];if(l.feel.heavy>1.3f)return;var p=l.at[^1]+UnityEngine.Random.insideUnitSphere*.05f;
        drip.Emit(new ParticleSystem.EmitParams{position=p,velocity=(l.at[^1]-l.was[^1])/Tick*.6f+Vector3.down*.2f,startSize=UnityEngine.Random.Range(.012f,.026f),startLifetime=1.1f,startColor=new Color(.62f,.78f,.78f,.55f)},1);
    }
    static Material drops;
    ParticleSystem Drops()
    {
        var o=new GameObject("Drips");o.transform.SetParent(transform,false);var p=o.AddComponent<ParticleSystem>();var main=p.main;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.World;main.gravityModifier=1;main.maxParticles=120;
        var emission=p.emission;emission.enabled=false;var shape=p.shape;shape.enabled=false;var r=o.GetComponent<ParticleSystemRenderer>();r.renderMode=ParticleSystemRenderMode.Stretch;r.velocityScale=.035f;r.lengthScale=1;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        if(!drops){var s=Shader.Find("Universal Render Pipeline/Particles/Unlit");if(s){drops=new Material(s){name="Drip"};drops.SetFloat("_Surface",1);drops.SetFloat("_ZWrite",0);drops.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);drops.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);drops.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");drops.renderQueue=3000;}}
        if(drops)r.sharedMaterial=drops;return p;
    }
}
