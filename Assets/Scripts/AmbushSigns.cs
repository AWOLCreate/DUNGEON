using UnityEngine;

// Section 47: overnight changes are told through fresh evidence on the ground, never by a message. Small, cheap marks built
// from primitives with no colliders: scrapes on a wall where claws climbed, scuffed tracks on the floor, rope fibres and a
// hanging rope, a beam laid over an arch. Every mark is named "Sign ..." so trials and the debug summary can count them.
public static class AmbushSigns
{
    static Material mud,rope,wood;
    static Material Paint(ref Material m,Color c,string baseName="ExpeditionUnlit")
    {
        if(m)return m;
        var b=Resources.Load<Material>(baseName);
        m=b?new Material(b):new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        m.color=c;if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);
        return m;
    }
    public static Material Mud=>Paint(ref mud,new Color(.13f,.1f,.08f));
    public static Material Rope=>Paint(ref rope,new Color(.52f,.42f,.27f));
    public static Material Wood=>wood?wood:wood=Resources.Load<Material>("Art/Materials/DarkWood")??Paint(ref wood,new Color(.28f,.19f,.12f));
    static GameObject Prim(PrimitiveType t,string name,Transform parent,Vector3 at,Quaternion rot,Vector3 scale,Material m,bool solid=false)
    {
        var o=GameObject.CreatePrimitive(t);o.name="Sign "+name;
        if(!solid)Object.Destroy(o.GetComponent<Collider>());
        o.transform.SetParent(parent,true);o.transform.SetPositionAndRotation(at,rot);o.transform.localScale=scale;
        var r=o.GetComponent<Renderer>();r.sharedMaterial=m;r.shadowCastingMode=solid?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.Off;
        return o;
    }
    // Claw scrapes up a wall: thin dark strokes from knee height to the top of the climb.
    public static void Scrapes(Transform parent,Vector3 foot,Vector3 wallNormal,float height,int seed)
    {
        var rng=new System.Random(seed);
        var n=wallNormal.normalized;var side=Vector3.Cross(Vector3.up,n).normalized;
        for(int k=0;k<6;k++)
        {
            float y=.5f+(float)rng.NextDouble()*Mathf.Max(.5f,height-.8f);
            var at=foot+Vector3.up*y+side*((float)rng.NextDouble()-.5f)*.5f+n*.015f;
            Prim(PrimitiveType.Quad,"scrape",parent,at,Quaternion.LookRotation(-n,Vector3.up)*Quaternion.Euler(0,0,70+(float)rng.NextDouble()*40),new Vector3(.32f,.025f,1),Mud);
        }
    }
    // Scuffed tracks: small dark smudges in a line.
    public static void Tracks(Transform parent,Vector3 from,Vector3 to,int seed)
    {
        var rng=new System.Random(seed);
        float d=Vector3.Distance(from,to);int n=Mathf.Clamp(Mathf.RoundToInt(d/.45f),2,14);
        var dir=Vector3.ProjectOnPlane(to-from,Vector3.up).normalized;if(dir.sqrMagnitude<.01f)dir=Vector3.forward;
        var side=Vector3.Cross(Vector3.up,dir);
        for(int k=0;k<n;k++)
        {
            var at=Vector3.Lerp(from,to,(k+.5f)/n)+side*((k%2==0?1:-1)*.12f)+Vector3.up*.012f;
            if(Physics.Raycast(at+Vector3.up*.5f,Vector3.down,out var h,1.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))at=h.point+Vector3.up*.012f;
            Prim(PrimitiveType.Quad,"track",parent,at,Quaternion.LookRotation(Vector3.down,dir)*Quaternion.Euler(0,0,(float)rng.NextDouble()*20-10),new Vector3(.13f,.22f,1),Mud);
        }
    }
    // A rope from a point down to the floor (rope fibres where it rubs, a climb line).
    public static GameObject Line(Transform parent,Vector3 top,Vector3 bottom)
    {
        var mid=(top+bottom)*.5f;float len=Vector3.Distance(top,bottom);
        return Prim(PrimitiveType.Cylinder,"rope",parent,mid,Quaternion.FromToRotation(Vector3.up,top-bottom),new Vector3(.035f,len*.5f,.035f),Rope);
    }
    public static void Fibres(Transform parent,Vector3 at,int seed)
    {
        var rng=new System.Random(seed);
        for(int k=0;k<4;k++)
            Prim(PrimitiveType.Cube,"fibre",parent,at+new Vector3((float)rng.NextDouble()-.5f,.01f,(float)rng.NextDouble()-.5f)*.4f,Quaternion.Euler(0,(float)rng.NextDouble()*180,0),new Vector3(.12f,.006f,.008f),Rope);
    }
    // A beam over an arch: something to crouch on and grip, a solid shelf against the wall (it casts a shadow).
    public static GameObject Beam(Transform parent,Vector3 centre,Vector3 along,Vector3 inward,float length,float depth=.6f)
    {
        var rot=Quaternion.LookRotation(inward.normalized,Vector3.up);

        return Prim(PrimitiveType.Cube,"beam",parent,centre,rot,new Vector3(length,.26f,depth),Wood,true);
    }
    // The hide (section 48, "hide 2"): lashed boards and sacking on the passage edge of the beam. It screens the crouching
    // hider from anyone coming through the passage and is open toward the room, where the hider sits in plain view.
    public static GameObject Screen(Transform parent,Vector3 bottomCentre,Vector3 along,Vector3 inward,float length,float height)
    {
        var rot=Quaternion.LookRotation(inward.normalized,Vector3.up);
        var o=Prim(PrimitiveType.Cube,"hide screen",parent,bottomCentre+Vector3.up*height*.5f,rot,new Vector3(length,height,.07f),Wood,true);
        for(int k=0;k<3;k++)Prim(PrimitiveType.Cube,"hide sacking",parent,bottomCentre+Vector3.up*(height*(.25f+.25f*k))+inward.normalized*.045f+along.normalized*((k-1)*length*.28f),rot*Quaternion.Euler(0,0,(k-1)*6),new Vector3(length*.3f,height*.3f,.02f),Rope);
        return o;
    }
    // A cheap dust puff (falling grit): a few grey particles that fall and fade.
    static Material grit;
    public static ParticleSystem Dust(Transform parent,Vector3 at)
    {
        var o=new GameObject("Sign dust");o.transform.SetParent(parent,true);o.transform.position=at;
        var ps=o.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.startLifetime=1.6f;main.startSpeed=.05f;main.startSize=new ParticleSystem.MinMaxCurve(.02f,.05f);main.maxParticles=40;
        main.gravityModifier=.35f;main.loop=false;main.playOnAwake=false;main.startColor=new Color(.62f,.58f,.5f,.8f);
        var em=ps.emission;em.rateOverTime=0;
        var sh=ps.shape;sh.shapeType=ParticleSystemShapeType.Box;sh.scale=new Vector3(.6f,.05f,.3f);
        var r=ps.GetComponent<ParticleSystemRenderer>();

        r.sharedMaterial=Paint(ref grit,new Color(.62f,.58f,.5f));
        return ps;
    }
}
