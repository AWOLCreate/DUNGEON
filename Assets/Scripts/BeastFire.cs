using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Everything on a creature that has no body: fire in a furnace or a jaw, cold light behind a visor, smoke that comes off a shadow, sparks, the shine on a
// crystal. What burns where is written in World/Bestiary/Fires.json (Art/Bestiary/forge/fires.py). A flame hangs from its bone and is drawn out behind
// by whatever the creature does, so it streams as it runs and is thrown by a blow. One mesh and one draw for a creature (Shaders/BeastFlame.shader).
[DefaultExecutionOrder(31010)]
public sealed class BeastFire : MonoBehaviour
{
    public enum Sort{Fire,Smoke,Light,Spark,Glint}
    [Serializable] public sealed class Ribbon{public string bone="";public float[] at={};public int kind;public float width,tall,much;public float[] hue={},@out={};public int when;public bool stays;}
    [Serializable] public sealed class Spring{public string bone="";public float[] at={};public float spread,rate,life;public float[] hue={};public int when;}
    [Serializable] public sealed class Beast{public string name="";public Ribbon[] ribbons={};public Spring[] sparks={};}
    [Serializable] sealed class Book{public Beast[] beasts={};}
    static Book book;static Material ink;
    const int Rows=9;const float Wide=1.5f,Seen=30,Bend=.6f,Leap=2;
    // The figures are the workshop's: left +x, face -y, up +z.
    static Vector3 V(float[] p)=>p==null || p.Length<3?Vector3.up:new Vector3(-p[0],p[2],-p[1]);
    static Color Hue(float[] h)=>h==null || h.Length<3?Color.white:new Color(h[0],h[1],h[2],1);

    public static Beast Of(string name)
    {
        if(book==null){var t=Resources.Load<TextAsset>("World/Bestiary/Fires");book=t?JsonUtility.FromJson<Book>(t.text):new Book();}
        foreach(var b in book.beasts)if(b.name==name)return b;
        return null;
    }
    public static BeastFire Kindle(MonsterBrain brain)
    {
        if(!Application.isPlaying || !brain || !brain.data || brain.TryGetComponent<BeastFire>(out _))return null;
        var v=CreatureVariants.Of(brain.data);
        var told=v!=null?Of(v.id):null;told??=Of(brain.data.tribe.ToString().ToLowerInvariant());
        if(told==null || told.ribbons.Length+told.sparks.Length==0)return null;
        if(!ink){var s=Resources.Load<Shader>("Shaders/BeastFlame");if(!s)return null;ink=new Material(s){name="Beast flame",hideFlags=HideFlags.DontSave};}
        var f=brain.gameObject.AddComponent<BeastFire>();f.Lay(brain,told);return f;
    }

    sealed class Tongue{public Ribbon told;public Transform bone;public Vector3 at,way;public Color hue;public float seed;public Vector3[] line;public Vector3 was;}
    sealed class Fount{public Spring told;public Transform bone;public Vector3 at;public Color hue;public float owed;}
    struct Mote{public Vector3 at,way;public float age,life,seed;public Color hue;}
    readonly List<Tongue> tongues=new();readonly List<Fount> founts=new();readonly List<Mote> motes=new();
    readonly List<Vector3> places=new();readonly List<Color> hues=new();readonly List<Vector4> marks=new();readonly List<int> faces=new();
    MonsterBrain brain;Mesh sheet;MeshRenderer skin;Transform sheetAt;
    Mimic mimic;Sentinel sentinel;Burrower digger;CreatureVariant variant;
    float strike,hunt,life=1,clock;bool cold=true;Vector3 stood;
    public int Tongues=>tongues.Count;
    // Whether something of it burns all the time (what only comes with a hunt or a blow is dark for the rest), and what stays when it fades.
    public bool Steady {get;private set;}
    public int Stays {get;private set;}
    public bool Hid=>mimic && mimic.Disguised || sentinel && sentinel.Dormant || digger && digger.Now==Burrower.Phase.Under;

    void Lay(MonsterBrain b,Beast told)
    {
        brain=b;var body=b.Figure;clock=(GetInstanceID()&1023)*.37f;
        int n=0;
        foreach(var r in told.ribbons)
        {
            var bone=BeastSway.Find(body,r.bone);float seed=n++*.618f+.13f;seed-=Mathf.Floor(seed);
            if(bone)tongues.Add(new Tongue{told=r,bone=bone,at=V(r.at),way=V(r.@out).normalized,hue=Hue(r.hue),seed=seed,line=r.kind<2?new Vector3[Rows]:null});
        }
        foreach(var g in tongues){if(g.told.when==0 && g.told.kind!=(int)Sort.Glint)Steady=true;if(g.told.stays)Stays++;}
        foreach(var s in told.sparks){var bone=BeastSway.Find(body,s.bone);if(bone)founts.Add(new Fount{told=s,bone=bone,at=V(s.at),hue=Hue(s.hue)});}
        var o=new GameObject("Beast flame"){layer=gameObject.layer};sheetAt=o.transform;sheetAt.SetParent(transform,false);
        sheet=new Mesh{name="Beast flame",hideFlags=HideFlags.DontSave};sheet.MarkDynamic();o.AddComponent<MeshFilter>().sharedMesh=sheet;
        skin=o.AddComponent<MeshRenderer>();skin.sharedMaterial=ink;skin.shadowCastingMode=ShadowCastingMode.Off;skin.receiveShadows=false;skin.lightProbeUsage=LightProbeUsage.Off;skin.reflectionProbeUsage=ReflectionProbeUsage.Off;
        TryGetComponent(out mimic);TryGetComponent(out sentinel);TryGetComponent(out digger);TryGetComponent(out variant);
    }
    void OnDestroy(){if(sheet)Destroy(sheet);}
    void OnDisable(){if(skin)skin.enabled=false;}
    static float Toward(float a,float b,float k)=>a+(b-a)*(1-Mathf.Exp(-k*Time.deltaTime));
    float When(int w)=>w switch{0=>1,1=>hunt,_=>strike};
    void LateUpdate()
    {
        // Time stands still (a hit that is held, a pause): what burns stays as it is.
        if(Time.deltaTime<=0)return;
        var cam=Camera.main;float dt=Mathf.Min(Time.deltaTime,.05f);
        bool gone=brain.Life.IsDead,hid=Hid;
        life=Toward(life,gone || hid?0:1,gone?1.1f:5);
        if(!cam || life<.02f || (cam.transform.position-transform.position).sqrMagnitude>Seen*Seen){if(skin.enabled)skin.enabled=false;cold=true;motes.Clear();return;}
        var s=brain.State;bool strikes=s==HuntState.Active || s==HuntState.Prepare && brain.Strike!=null && brain.AttackTime>brain.Strike.startup*.5f;
        strike=Toward(strike,strikes?1:0,12);hunt=Toward(hunt,brain.Target && s is not (HuntState.Stalk or HuntState.Ambush)?1:0,5);
        clock+=dt;
        // A stalker in the dark keeps its fire as low as itself, all but its eyes.
        float all=life*(brain.Enraged?1.25f:1),low=variant && variant.rule!=null && variant.rule.fade>0?Mathf.Clamp01((variant.Shown-.1f)/.9f):1;
        Draw(cam.transform,dt,all,low);
        cold=false;skin.enabled=places.Count>0;
    }
    void Draw(Transform eye,float dt,float all,float low)
    {
        places.Clear();hues.Clear();marks.Clear();faces.Clear();
        // Set down somewhere else at once (a blink, a new place in the hall): nothing is drawn out across the room.
        if((transform.position-stood).sqrMagnitude>Leap*Leap){cold=true;motes.Clear();}stood=transform.position;
        float scale=transform.lossyScale.x;Vector3 seen=eye.position,right=eye.right,over=eye.up;
        for(int i=0;i<tongues.Count;i++)
        {
            var g=tongues[i];if(!g.bone)continue;
            var at=g.bone.TransformPoint(g.at);var r=g.told;float much=r.much*When(r.when)*all*(r.stays?1:low)*(.86f+.14f*Mathf.Sin(clock*9+i*2.4f)*Mathf.Sin(clock*5.3f+i));
            if(r.kind==(int)Sort.Glint)much*=Mathf.Pow(Mathf.Max(0,Mathf.Sin(clock*1.3f+g.seed*20)),10);
            if(r.kind>1){if(much>.02f)Card(at,right*(r.width*.5f*scale),over*(r.tall*.5f*scale),g.hue,much,g.seed,r.kind);continue;}
            var p=g.line;float seg=r.tall*scale/(Rows-1),most=Mathf.Min(Bend,1.8f*seg/Mathf.Max(1e-4f,r.width*Wide*scale));var way=g.bone.TransformDirection(g.way);
            // A leap takes the flame along: most of it at the root, less towards the tip, so that it streams behind and is not torn off.
            var went=cold?Vector3.zero:at-g.was;g.was=at;for(int j=1;j<Rows;j++)p[j]+=went*(1-.45f*j/(Rows-1f));p[0]=at;
            for(int k=0,turns=cold?20:1;k<turns;k++)
                for(int j=1;j<Rows;j++)
                {
                    if(cold && k==0)p[j]=at;
                    float u=j/(Rows-1f),up=Mathf.SmoothStep(0,1,u/.7f);var d=Vector3.Lerp(way,Vector3.up,up);d=d.sqrMagnitude>1e-6f?d.normalized:Vector3.up;
                    p[j]+=(p[j-1]+d*seg-p[j])*(1-Mathf.Exp(-dt*(30-17*u)));var e=p[j]-p[j-1];float l=Mathf.Min(e.magnitude,seg);
                    // It bends, it does not fold: each piece leaves the one before it by no more than so much, and a broad one by less, or its inner
                    // edge would run back over itself and show as dark straight rays.
                    var on=j>1?p[j-1]-p[j-2]:way;if(e.sqrMagnitude>1e-10f && on.sqrMagnitude>1e-10f)p[j]=p[j-1]+Vector3.RotateTowards(on.normalized,e.normalized,j>1?most:2*most,0)*l;
                }
            if(much<.02f)continue;
            int first=places.Count;float half=r.width*.5f*Wide*scale;var hue=g.hue;hue.a=much;float what=r.kind+Mathf.Clamp(r.tall/Mathf.Max(.01f,r.width),0,99)*.01f;var last=Vector3.zero;
            for(int j=0;j<Rows;j++)
            {
                var t=p[Mathf.Min(j+1,Rows-1)]-p[Mathf.Max(j-1,0)];var side=Vector3.Cross(t,p[j]-seen);side=side.sqrMagnitude>1e-10f?side.normalized*half:right*half;if(Vector3.Dot(side,last)<0)side=-side;
                // From row to row the edge turns by less than would carry it back over itself, however the smoke is bent and from wherever it is seen.
                if(j>0)side=Vector3.RotateTowards(last,side,.85f*(p[j]-p[j-1]).magnitude/Mathf.Max(1e-4f,half),0);last=side;
                Add(p[j]-side,hue,new Vector4(-Wide,j/(Rows-1f),g.seed,what));Add(p[j]+side,hue,new Vector4(Wide,j/(Rows-1f),g.seed,what));
                if(j<Rows-1){int a=first+j*2;faces.Add(a);faces.Add(a+1);faces.Add(a+3);faces.Add(a);faces.Add(a+3);faces.Add(a+2);}
            }
        }
        foreach(var f in founts)
        {
            if(!f.bone)continue;
            f.owed=Mathf.Min(6,f.owed+f.told.rate*When(f.told.when)*life*low*dt);
            for(;f.owed>=1;f.owed--)if(motes.Count<60)
                motes.Add(new Mote{at=f.bone.TransformPoint(f.at)+UnityEngine.Random.insideUnitSphere*(f.told.spread*scale),way=new Vector3(UnityEngine.Random.Range(-.3f,.3f),UnityEngine.Random.Range(.25f,.8f),UnityEngine.Random.Range(-.3f,.3f)),life=f.told.life*UnityEngine.Random.Range(.6f,1.2f),seed=UnityEngine.Random.value,hue=f.hue});
        }
        for(int i=motes.Count-1;i>=0;i--)
        {
            var m=motes[i];m.age+=dt;if(m.age>=m.life){motes[i]=motes[^1];motes.RemoveAt(motes.Count-1);continue;}
            m.way=m.way*(1-dt*.8f)+new Vector3(Mathf.Sin(clock*3+m.seed*40),.3f,Mathf.Cos(clock*2.6f+m.seed*30))*(dt*.7f);m.at+=m.way*dt;motes[i]=m;
            var up=m.way.normalized;var side=Vector3.Cross(up,m.at-seen).normalized;Card(m.at,side*.007f,up*.014f,m.hue,(1-m.age/m.life)*1.2f,m.seed,(int)Sort.Spark);
        }
        // The points are where they are in the world; the sheet itself stays at nought.
        sheetAt.SetPositionAndRotation(Vector3.zero,Quaternion.identity);var by=sheetAt.parent.lossyScale;sheetAt.localScale=new Vector3(1/by.x,1/by.y,1/by.z);
        sheet.Clear();if(places.Count==0)return;
        sheet.SetVertices(places);sheet.SetColors(hues);sheet.SetUVs(0,marks);sheet.SetTriangles(faces,0,true);
    }
    void Add(Vector3 p,Color hue,Vector4 mark){places.Add(p);hues.Add(hue);marks.Add(mark);}
    void Card(Vector3 at,Vector3 side,Vector3 up,Color hue,float much,float seed,int kind)
    {
        int a=places.Count;hue.a=much;
        Add(at-side-up,hue,new Vector4(-1,0,seed,kind+.01f));Add(at+side-up,hue,new Vector4(1,0,seed,kind+.01f));Add(at+side+up,hue,new Vector4(1,1,seed,kind+.01f));Add(at-side+up,hue,new Vector4(-1,1,seed,kind+.01f));
        faces.Add(a);faces.Add(a+1);faces.Add(a+2);faces.Add(a);faces.Add(a+2);faces.Add(a+3);
    }
}
