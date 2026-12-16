using System.Collections.Generic;
using UnityEngine;

// Stylised effects for abilities and impacts. The meshes (VfxKit.fbx) and the noise masks (VfxMasks.png) are
// authored in Blender by Art/PhaseVIII/vfx.py. Each effect is built from a few simple layers of the Dungeon/StylizedVfx
// surface: hard noise masks that burn in and dissolve with age, swirls that turn faster toward the centre,
// mapping that slides for motion, and a contrasting colour inside. Timing is eased, never linear.
// Effects are looks only: they have no colliders and decide nothing.
public sealed class SpellVisual : MonoBehaviour
{
    sealed class Layer
    {
        public Transform shape;public Material ink;
        public Vector3 from,to;
        public float ageFrom,ageTo,delay,grow=1,turn;
        public Quaternion rest;
    }
    readonly List<Layer> layers=new();
    float born,life,fade=.3f,endsAt=-1;
    bool held;
    Transform follow;Vector3 offset;
    public static int Alive {get;private set;}
    public static int Made {get;private set;}
    // Review tool: when 0..1, every effect shows that moment and none expires.
    public static float TestAge=-1;
    static Shader surface;
    static Texture masks;
    static Dictionary<string,Mesh> kit;
    static readonly int Age=Shader.PropertyToID("_Age"),Clock=Shader.PropertyToID("_Clock"),Opacity=Shader.PropertyToID("_Opacity");

    public static bool Ready
    {
        get
        {
            if(surface && kit!=null && masks)return true;
            surface=Resources.Load<Shader>("Vfx/StylizedVfx");
            masks=Resources.Load<Texture2D>("Vfx/VfxMasks");
            kit=new();
            foreach(var m in Resources.LoadAll<Mesh>("Vfx/VfxKit"))kit[m.name]=m;
            return surface && masks && kit.Count>=7;
        }
    }
    public static IEnumerable<string> KitMeshes=>Ready?kit.Keys:System.Array.Empty<string>();
    static float EaseOut(float t){t=1-Mathf.Clamp01(t);return 1-t*t*t;}
    static float EaseIn(float t){t=Mathf.Clamp01(t);return t*t*t;}
    static float EaseInOut(float t){t=Mathf.Clamp01(t);return t*t*(3-2*t);}
    // The colour used inside and behind: the same family, deeper and more saturated, nudged toward a warmer or a
    // colder neighbour (fire to blood red, frost to deep blue), so a ramp runs white core, colour, deep shade. A hue
    // from across the wheel muddied every effect (fire showed indigo blotches).
    public static Color Contrast(Color c)
    {
        Color.RGBToHSV(c,out float h,out float s,out float v);
        float warm=h<.17f || h>.8f?-1:1;   // reds and oranges lean redder; greens, blues and violets lean deeper blue
        return Color.HSVToRGB(Mathf.Repeat(h+warm*.045f,1),Mathf.Clamp01(s*1.1f+.2f),Mathf.Clamp01(v*.42f));
    }
    public static Color Hot(Color c)=>Color.Lerp(c,Color.white,.38f);

    static SpellVisual Begin(string name,Vector3 at,float seconds,bool hold=false)
    {
        var e=new GameObject(name).AddComponent<SpellVisual>();
        e.transform.position=at;e.born=Time.time;e.life=Mathf.Max(.05f,seconds);e.held=hold;
        Made++;
        return e;
    }
    void OnEnable(){Alive++;}
    void OnDisable(){Alive--;}
    void OnDestroy(){foreach(var l in layers)if(l.ink)Destroy(l.ink);}
    public SpellVisual Follow(Transform target,Vector3 local){follow=target;offset=local;return this;}
    // A held effect (an orb in flight, a standing zone) stays until told to end, then dissolves.
    public void End(){if(endsAt<0)endsAt=Time.time;}
    public int Layers=>layers.Count;

    Material Add(string mesh,Vector3 from,Vector3 to,Quaternion turn,Color tint,float ageFrom=0,float ageTo=1,float delay=0)
    {
        var go=new GameObject("Layer "+layers.Count+" "+mesh);
        go.AddComponent<MeshFilter>().sharedMesh=kit[mesh];
        go.transform.SetParent(transform,false);
        go.transform.localRotation=turn;go.transform.localScale=from;
        var ink=new Material(surface);
        ink.SetTexture("_Masks",masks);
        ink.SetColor("_Color",tint);ink.SetColor("_CoreColor",Hot(tint)*1.15f);ink.SetFloat("_Flip",mesh=="Shell"?1:0);ink.SetColor("_BackColor",Contrast(tint));
        var r=go.AddComponent<MeshRenderer>();
        r.sharedMaterial=ink;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
        r.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
        layers.Add(new Layer{shape=go.transform,ink=ink,from=from,to=to,ageFrom=ageFrom,ageTo=ageTo,delay=delay,rest=turn});
        return ink;
    }
    Material Disc(float from,float to,Color tint,float ageFrom=0,float ageTo=1,float delay=0,float lift=.05f)
    {
        var m=Add("Disc",Vector3.one*from,Vector3.one*to,Quaternion.identity,tint,ageFrom,ageTo,delay);
        layers[^1].shape.localPosition=Vector3.up*lift;
        return m;
    }
    Material Shell(float from,float to,Color tint,float ageFrom=0,float ageTo=1,float delay=0)
        =>Add("Shell",Vector3.one*from,Vector3.one*to,Quaternion.identity,tint,ageFrom,ageTo,delay);
    // Tube, Funnel, Helix, Crown and Crescent carry U along or around themselves, so their pattern is not centred.
    Material Wrapped(string mesh,float radiusFrom,float radiusTo,float heightFrom,float heightTo,Color tint,float ageFrom=0,float ageTo=1,float delay=0)
    {
        var m=Add(mesh,new Vector3(radiusFrom,heightFrom,radiusFrom),new Vector3(radiusTo,heightTo,radiusTo),Quaternion.identity,tint,ageFrom,ageTo,delay);
        m.SetFloat("_Wrapped",1);m.SetVector("_Scale",new Vector4(8,2,0,0));
        return m;
    }
    Material Tube(bool narrowing,float radiusFrom,float radiusTo,float heightFrom,float heightTo,Color tint,float ageFrom=0,float ageTo=1,float delay=0)
        =>Wrapped(narrowing?"Funnel":"Tube",radiusFrom,radiusTo,heightFrom,heightTo,tint,ageFrom,ageTo,delay);
    static void Set(Material m,string name,float value)=>m.SetFloat(name,value);
    static void Set(Material m,string name,float x,float y,float z=0)=>m.SetVector(name,new Vector4(x,y,z,0));

    void LateUpdate()
    {
        if(follow)transform.position=follow.TransformPoint(offset);
        float now=Time.time-born;
        float t=TestAge>=0?TestAge:held?Mathf.Clamp01(now/Mathf.Max(.05f,life)):now/life;
        float gone=TestAge>=0 || endsAt<0?0:EaseIn((Time.time-endsAt)/fade);
        if(TestAge<0 && (held?gone>=1:t>=1)){Destroy(gameObject);return;}
        foreach(var l in layers)
        {
            float local=Mathf.Clamp01((t-l.delay)/Mathf.Max(.001f,1-l.delay));
            l.shape.localScale=Vector3.LerpUnclamped(l.from,l.to,EaseOut(local))*l.grow;
            if(l.turn!=0)l.shape.localRotation=l.rest*Quaternion.Euler(0,l.turn*(held?now:EaseOut(local)),0);
            // Burn in fast, linger, then dissolve: age follows an eased curve, and a held effect dissolves when ended.
            float age=Mathf.Lerp(l.ageFrom,l.ageTo,held?EaseOut(local):EaseInOut(local));
            l.ink.SetFloat(Age,Mathf.Lerp(age,1,gone));
            l.ink.SetFloat(Clock,now);
            l.ink.SetFloat(Opacity,t<l.delay?0:1);
        }
    }

    // ---- The effects.

    // A blow or a spell landing: a hot core that pops, a shell that swells and burns away, a ring across the surface.
    public static SpellVisual Burst(Vector3 at,Color tint,float radius,float seconds=.45f,Vector3? normal=null)
    {
        if(!Ready)return null;
        var e=Begin("Burst",at,seconds);
        if(normal.HasValue && normal.Value.sqrMagnitude>.01f)e.transform.rotation=Quaternion.FromToRotation(Vector3.up,normal.Value);
        var core=e.Shell(radius*.15f,radius*.42f,Hot(tint),0,1);
        Set(core,"_Scale",3,3);Set(core,"_CutStart",-.2f);Set(core,"_CutEnd",.95f);Set(core,"_Rough",.5f);Set(core,"_Additive",.9f);
        var shell=e.Shell(radius*.25f,radius,tint,.05f,1,.04f);
        Set(shell,"_Scale",2.6f,2.6f);Set(shell,"_Cells",1);Set(shell,"_Swirl",2.4f);Set(shell,"_Spin",3);Set(shell,"_CutStart",.12f);Set(shell,"_CutEnd",1.05f);Set(shell,"_Rough",.7f);Set(shell,"_Band",.2f);
        var ring=e.Disc(radius*.3f,radius*1.5f,tint,0,1,.02f);
        Set(ring,"_Scale",5,5);Set(ring,"_Ring",.82f,.2f,1);Set(ring,"_Swirl",1.2f);Set(ring,"_CutStart",.1f);Set(ring,"_CutEnd",.75f);Set(ring,"_Rough",.9f);Set(ring,"_Additive",.75f);
        return e;
    }
    // A spell gathering in the hand: a small swirl that tightens as the cast completes.
    public static SpellVisual Gather(Transform owner,Vector3 worldPoint,Color tint,float seconds)
    {
        if(!Ready)return null;
        var e=Begin("Gather",worldPoint,seconds+.08f);
        if(owner)e.Follow(owner,owner.InverseTransformPoint(worldPoint));
        var swirl=e.Shell(.22f,.09f,tint,.75f,.1f);
        Set(swirl,"_Scale",3.2f,3.2f);Set(swirl,"_Cells",1);Set(swirl,"_Swirl",5);Set(swirl,"_Spin",9);Set(swirl,"_CutStart",.05f);Set(swirl,"_CutEnd",.95f);Set(swirl,"_Rough",.6f);
        var halo=e.Disc(.34f,.12f,tint,.8f,.25f,0,0);
        Set(halo,"_Scale",4,4);Set(halo,"_Ring",.7f,.3f,1);Set(halo,"_Swirl",3);Set(halo,"_Spin",-6);Set(halo,"_CutStart",.05f);Set(halo,"_CutEnd",.8f);Set(halo,"_Additive",.85f);
        e.layers[^1].shape.localRotation=e.layers[^1].rest=Quaternion.Euler(90,0,0);
        return e;
    }
    // A bolt in flight: a churning ball with a looser skin around it. Held until End().
    public static SpellVisual Orb(Transform parent,Color tint,float size)
    {
        if(!Ready)return null;
        var e=Begin("Orb",parent.position,.12f,true);
        e.transform.SetParent(parent,false);e.transform.localPosition=Vector3.zero;e.fade=.12f;
        var heart=e.Shell(size*.2f,size*.5f,Hot(tint),.6f,.0f);
        Set(heart,"_Scale",3,3);Set(heart,"_CutStart",-.3f);Set(heart,"_CutEnd",1);Set(heart,"_Spin",5);Set(heart,"_Additive",.9f);
        var skin=e.Shell(size*.4f,size,tint,.9f,.28f);
        Set(skin,"_Scale",2.4f,2.4f);Set(skin,"_Cells",1);Set(skin,"_Swirl",3.5f);Set(skin,"_Spin",-7);Set(skin,"_CutStart",.05f);Set(skin,"_CutEnd",1);Set(skin,"_Rough",.8f);Set(skin,"_Scroll",0,1.5f);
        return e;
    }
    // A standing area on the ground: a slow swirl inside a rim, with a low wall of rising wisps. Held until End().
    public static SpellVisual Zone(Vector3 at,Color tint,float radius,bool inward=false)
    {
        if(!Ready)return null;
        var e=Begin("Zone",at,.5f,true);e.fade=.5f;
        var floor=e.Disc(radius*.3f,radius,tint,.95f,.3f);
        Set(floor,"_Scale",3.5f,3.5f);Set(floor,"_Cells",1);Set(floor,"_Swirl",inward?6:2.5f);Set(floor,"_Spin",inward?-1.6f:.5f);Set(floor,"_Radial",.35f);
        Set(floor,"_CutStart",.02f);Set(floor,"_CutEnd",.8f);Set(floor,"_Rough",.8f);Set(floor,"_Additive",.5f);Set(floor,"_Opacity",.8f);
        var rim=e.Disc(radius*.5f,radius*1.04f,Hot(tint),.9f,.1f,0,.07f);
        Set(rim,"_Scale",9,9);Set(rim,"_Ring",.93f,.08f,1);Set(rim,"_Spin",.8f);Set(rim,"_CutStart",.02f);Set(rim,"_CutEnd",.7f);Set(rim,"_Rough",.4f);Set(rim,"_Additive",.9f);
        if(inward)
        {
            var whirl=e.Wrapped("Funnel",radius*.3f,radius*.7f,.2f,Mathf.Min(2.4f,radius*.8f),Contrast(tint)*1.4f,.95f,.35f);
            Set(whirl,"_Cells",1);Set(whirl,"_Scroll",2.2f,1.2f);Set(whirl,"_Vertical",.6f,0);Set(whirl,"_CutStart",.05f);Set(whirl,"_CutEnd",.8f);Set(whirl,"_Rough",.9f);Set(whirl,"_Additive",.5f);
        }
        var wall=e.Tube(false,radius*.6f,radius,.1f,Mathf.Min(1.6f,radius*.5f),tint,.95f,.42f);
        Set(wall,"_Scroll",inward?.9f:.25f,-1.1f);Set(wall,"_Vertical",1,0);Set(wall,"_CutStart",.05f);Set(wall,"_CutEnd",.8f);Set(wall,"_Rough",.9f);Set(wall,"_Additive",.8f);
        return e;
    }
    // A column that rises and thins: healing, blessing, a body raised.
    public static SpellVisual Pillar(Vector3 at,Color tint,float radius,float height,float seconds=.9f)
    {
        if(!Ready)return null;
        var e=Begin("Pillar",at,seconds);
        var ribbon=e.Wrapped("Helix",radius*1.1f,radius*.8f,height*.2f,height*1.05f,Hot(tint),.05f,1);
        Set(ribbon,"_Scale",8,4);Set(ribbon,"_Scroll",-3,0);Set(ribbon,"_CutStart",-.05f);Set(ribbon,"_CutEnd",.95f);Set(ribbon,"_Rough",.5f);Set(ribbon,"_Additive",.85f);
        e.layers[^1].turn=220;
        var column=e.Tube(false,radius,radius*.7f,height*.25f,height,tint,.1f,1);
        Set(column,"_Scroll",.6f,-2.2f);Set(column,"_Vertical",1,0);Set(column,"_CutStart",.05f);Set(column,"_CutEnd",.9f);Set(column,"_Rough",.8f);Set(column,"_Additive",.8f);
        var inner=e.Tube(false,radius*.55f,radius*.3f,height*.3f,height*1.15f,Hot(tint),.2f,1,.08f);
        Set(inner,"_Cells",1);Set(inner,"_Scroll",-.9f,-3);Set(inner,"_Vertical",1,0);Set(inner,"_CutStart",.1f);Set(inner,"_CutEnd",.95f);Set(inner,"_Additive",.9f);
        var foot=e.Disc(radius*.4f,radius*1.6f,tint,.05f,1);
        Set(foot,"_Scale",4,4);Set(foot,"_Ring",.78f,.22f,1);Set(foot,"_Swirl",2);Set(foot,"_CutStart",.08f);Set(foot,"_CutEnd",.8f);Set(foot,"_Rough",.7f);Set(foot,"_Additive",.8f);
        return e;
    }
    // A flat arc of force thrown out along the ground from a point, for sweeps and shockwaves.
    public static SpellVisual Wave(Vector3 at,Color tint,float radius,float seconds=.5f)
    {
        if(!Ready)return null;
        var e=Begin("Wave",at,seconds);
        var ring=e.Disc(radius*.15f,radius,tint,0,1);
        Set(ring,"_Scale",6,6);Set(ring,"_Ring",.82f,.26f,1);Set(ring,"_Swirl",.8f);Set(ring,"_CutStart",.06f);Set(ring,"_CutEnd",.7f);Set(ring,"_Rough",1);Set(ring,"_Additive",.7f);
        var dust=e.Tube(false,radius*.15f,radius*.95f,.05f,.55f,Color.Lerp(tint,Color.white,.3f),.15f,1,.05f);
        Set(dust,"_Scroll",.3f,-1.6f);Set(dust,"_Vertical",1,0);Set(dust,"_CutStart",.12f);Set(dust,"_CutEnd",.85f);Set(dust,"_Rough",1);Set(dust,"_Additive",.6f);
        return e;
    }
    // A blade's arc hanging in the air for a moment: a crescent that sweeps and burns away from its tail.
    static int cuts;
    public static SpellVisual Slash(Vector3 at,Vector3 forward,Color tint,float radius,float sweep=110,float seconds=.32f)
    {
        if(!Ready)return null;
        var e=Begin("Slash",at,seconds);
        forward.y=0;
        // The arc lies along the swing, tilted off the ground plane, so it is never seen edge-on as a hairline from eye
        // height; successive cuts tilt the other way, like a forehand and a backhand. A full spin tilts less.
        float roll=(sweep>250?14:32)*(++cuts%2==0?1:-1);
        e.transform.rotation=Quaternion.LookRotation(forward.sqrMagnitude>.001f?forward.normalized:Vector3.forward)*Quaternion.Euler(0,0,roll)*Quaternion.Euler(0,-sweep*.5f,0);
        var arc=e.Wrapped("Crescent",radius*.8f,radius,1,1,Hot(tint),0,1);
        Set(arc,"_Scale",6,1.5f);Set(arc,"_Scroll",-7,0);Set(arc,"_CutStart",-.1f);Set(arc,"_CutEnd",1);Set(arc,"_Rough",.6f);Set(arc,"_Additive",.85f);Set(arc,"_Band",.3f);
        e.layers[^1].turn=sweep;
        var wake=e.Wrapped("Crescent",radius*.7f,radius*1.08f,1,1,tint,.15f,1,.06f);
        Set(wake,"_Cells",1);Set(wake,"_Scale",8,2);Set(wake,"_Scroll",-4,0);Set(wake,"_CutStart",.1f);Set(wake,"_CutEnd",1);Set(wake,"_Rough",1);Set(wake,"_Additive",.6f);
        e.layers[^1].turn=sweep*.8f;e.layers[^1].shape.localPosition=Vector3.down*.04f;
        var shade=e.Wrapped("Crescent",radius*.62f,radius*.95f,1,1,Contrast(tint)*1.6f,.25f,1,.1f);
        Set(shade,"_Cells",1);Set(shade,"_Scale",5,1.5f);Set(shade,"_Scroll",-3,0);Set(shade,"_CutStart",.15f);Set(shade,"_CutEnd",1);Set(shade,"_Rough",.9f);Set(shade,"_Additive",.25f);
        e.layers[^1].turn=sweep*.65f;e.layers[^1].shape.localPosition=Vector3.down*.08f;
        return e;
    }
    // A weapon landing: over in a blink. A hot pop, and a small crown of shards thrown back toward the striker, so the
    // hit reads as a star from where they stand. Heavier blows are larger.
    public static SpellVisual Impact(Vector3 at,Vector3 towardStriker,Color tint,float size=1)
    {
        if(!Ready)return null;
        var e=Begin("Impact",at,.2f+.05f*size);
        if(towardStriker.sqrMagnitude>.01f)e.transform.rotation=Quaternion.FromToRotation(Vector3.up,towardStriker.normalized);
        var pop=e.Shell(.06f*size,.2f*size,Hot(tint),0,1);
        Set(pop,"_Scale",3,3);Set(pop,"_CutStart",-.3f);Set(pop,"_CutEnd",1);Set(pop,"_Rough",.4f);Set(pop,"_Additive",.95f);
        var star=e.Wrapped("Crown",.1f*size,.6f*size,.04f*size,.3f*size,tint,-.3f,1);
        Set(star,"_Scale",9,1.5f);Set(star,"_Cells",1);Set(star,"_CutStart",-.2f);Set(star,"_CutEnd",1);Set(star,"_Rough",.3f);Set(star,"_Additive",.35f);
        e.layers[^1].turn=40;
        return e;
    }
    // Cold or stone breaking out of the ground around a point: a wave with a crown of shards that rise and crumble.
    public static SpellVisual Nova(Vector3 at,Color tint,float radius,float seconds=.8f)
    {
        if(!Ready)return null;
        var e=Begin("Nova",at,seconds);
        var ring=e.Disc(radius*.15f,radius,tint,0,1);
        Set(ring,"_Scale",6,6);Set(ring,"_Cells",1);Set(ring,"_Ring",.8f,.22f,1);Set(ring,"_Swirl",1.5f);Set(ring,"_CutStart",.06f);Set(ring,"_CutEnd",.8f);Set(ring,"_Rough",.8f);Set(ring,"_Additive",.7f);
        var crown=e.Wrapped("Crown",radius*.35f,radius*.9f,.05f,Mathf.Min(1.5f,radius*.45f),Hot(tint),-.2f,1);
        Set(crown,"_Scale",9,1.5f);Set(crown,"_Scroll",0,-.4f);Set(crown,"_Cells",1);Set(crown,"_CutStart",-.2f);Set(crown,"_CutEnd",1);Set(crown,"_Rough",.4f);Set(crown,"_Additive",.35f);Set(crown,"_Vertical",.5f,0);
        var floor=e.Disc(radius*.3f,radius*.85f,tint,.1f,1,.04f,.03f);
        Set(floor,"_Scale",3,3);Set(floor,"_Swirl",3);Set(floor,"_Radial",.5f);Set(floor,"_CutStart",.05f);Set(floor,"_CutEnd",.6f);Set(floor,"_Rough",.9f);Set(floor,"_Additive",.6f);Set(floor,"_Opacity",.7f);
        return e;
    }
}
