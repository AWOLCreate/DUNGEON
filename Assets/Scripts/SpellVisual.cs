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
        public float ageFrom,ageTo,delay,grow=1,turn,opacity=1;
        public Quaternion rest;
    }
    readonly List<Layer> layers=new();
    float born,life,fade=.3f,endsAt=-1;
    bool held;
    Transform follow;Vector3 offset;
    // What the shape is made of while it stands: a zone keeps throwing up its own matter, a gathering draws motes in (FxMagic).
    Color air;float wide;bool gathers;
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
    static Color Lift(Color c,float by){float a=c.a;c=c.linear*by;c.a=a;return c;}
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
    void OnDestroy(){Fx.Forget(this);foreach(var l in layers)if(l.ink)Destroy(l.ink);}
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
        // The shader's colours are marked HDR, and Unity hands those over as they are: a tint picked by eye was read as linear light,
        // and every spell came out pale (measured on the review shots: fire 1/.45/.15 drew as 248/184/112). So: linear, and lifted.
        ink.SetColor("_Color",Lift(tint,1.7f));ink.SetColor("_CoreColor",Lift(Hot(tint),2.6f));ink.SetFloat("_Flip",mesh=="Shell"?1:0);ink.SetColor("_BackColor",Lift(Contrast(tint),1.3f));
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
        // A standing wall of wisps thins where it is seen edge-on, so it reads as air and not as a paper cylinder.
        if(mesh is "Tube" or "Funnel" or "Helix")m.SetFloat("_Graze",.8f);
        if(mesh!="Crescent")m.SetFloat("_Close",1.5f);
        return m;
    }
    Material Tube(bool narrowing,float radiusFrom,float radiusTo,float heightFrom,float heightTo,Color tint,float ageFrom=0,float ageTo=1,float delay=0)
        =>Wrapped(narrowing?"Funnel":"Tube",radiusFrom,radiusTo,heightFrom,heightTo,tint,ageFrom,ageTo,delay);
    void Set(Material m,string name,float value)
    {
        // Opacity is written every frame by LateUpdate, so what an effect asks for is kept on its layer (it used to be lost).
        if(name=="_Opacity"){foreach(var l in layers)if(l.ink==m)l.opacity=value;return;}
        m.SetFloat(name,value);
    }
    static void Put(Material m,string name,float x,float y,float z=0)=>m.SetVector(name,new Vector4(x,y,z,0));

    void LateUpdate()
    {
        if(follow)transform.position=follow.TransformPoint(offset);
        float now=Time.time-born;
        float t=TestAge>=0?TestAge:held?Mathf.Clamp01(now/Mathf.Max(.05f,life)):now/life;
        float gone=TestAge>=0 || endsAt<0?0:EaseIn((Time.time-endsAt)/fade);
        if(TestAge<0 && (held?gone>=1:t>=1)){Destroy(gameObject);return;}
        if(wide>0 && endsAt<0)FxMagic.Stand(this,transform.position,air,wide);else if(gathers)FxMagic.Gather(this,transform.position,air);
        foreach(var l in layers)
        {
            float local=Mathf.Clamp01((t-l.delay)/Mathf.Max(.001f,1-l.delay));
            l.shape.localScale=Vector3.LerpUnclamped(l.from,l.to,EaseOut(local))*l.grow;
            if(l.turn!=0)l.shape.localRotation=l.rest*Quaternion.Euler(0,l.turn*(held?now:EaseOut(local)),0);
            // Burn in fast, linger, then dissolve: age follows an eased curve, and a held effect dissolves when ended.
            float age=Mathf.Lerp(l.ageFrom,l.ageTo,held?EaseOut(local):EaseInOut(local));
            l.ink.SetFloat(Age,Mathf.Lerp(age,1,gone));
            l.ink.SetFloat(Clock,now);
            l.ink.SetFloat(Opacity,t<l.delay?0:l.opacity);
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
        Put(core,"_Scale",3,3);e.Set(core,"_CutStart",-.2f);e.Set(core,"_CutEnd",.95f);e.Set(core,"_Rough",.5f);e.Set(core,"_Additive",.9f);
        var shell=e.Shell(radius*.25f,radius,tint,.05f,1,.04f);
        Put(shell,"_Scale",2.6f,2.6f);e.Set(shell,"_Cells",1);e.Set(shell,"_Swirl",2.4f);e.Set(shell,"_Spin",3);e.Set(shell,"_CutStart",.12f);e.Set(shell,"_CutEnd",1.05f);e.Set(shell,"_Rough",.7f);e.Set(shell,"_Band",.2f);
        // The matter of the burst is in the particles now (FxMagic.Burst). The dome hid it, and whited out the view of whoever
        // stood near; it stays for a machine without the kit.
        if(Fx.On){e.Set(shell,"_Opacity",0);e.Set(core,"_Opacity",0);}
        var ring=e.Disc(radius*.3f,radius*1.5f,tint,0,1,.02f);
        Put(ring,"_Scale",5,5);Put(ring,"_Ring",.82f,.2f,1);e.Set(ring,"_Swirl",1.2f);e.Set(ring,"_CutStart",.1f);e.Set(ring,"_CutEnd",.75f);e.Set(ring,"_Rough",.9f);e.Set(ring,"_Additive",.75f);if(Fx.On)e.Set(ring,"_Opacity",.5f);
        FxMagic.Burst(at,tint,radius,normal);
        return e;
    }
    // A spell gathering in the hand: a small swirl that tightens as the cast completes.
    public static SpellVisual Gather(Transform owner,Vector3 worldPoint,Color tint,float seconds)
    {
        if(!Ready)return null;
        var e=Begin("Gather",worldPoint,seconds+.08f);
        if(owner)e.Follow(owner,owner.InverseTransformPoint(worldPoint));
        e.gathers=true;e.air=tint;
        var swirl=e.Shell(.22f,.09f,tint,.75f,.1f);
        Put(swirl,"_Scale",3.2f,3.2f);e.Set(swirl,"_Cells",1);e.Set(swirl,"_Swirl",5);e.Set(swirl,"_Spin",9);e.Set(swirl,"_CutStart",.05f);e.Set(swirl,"_CutEnd",.95f);e.Set(swirl,"_Rough",.6f);
        var halo=e.Disc(.34f,.12f,tint,.8f,.25f,0,0);
        Put(halo,"_Scale",4,4);Put(halo,"_Ring",.7f,.3f,1);e.Set(halo,"_Swirl",3);e.Set(halo,"_Spin",-6);e.Set(halo,"_CutStart",.05f);e.Set(halo,"_CutEnd",.8f);e.Set(halo,"_Additive",.85f);
        e.layers[^1].shape.localRotation=e.layers[^1].rest=Quaternion.Euler(90,0,0);
        if(!owner)FirstPersonViewModel.Ride(e,worldPoint);
        return e;
    }
    // A bolt in flight: a churning ball with a looser skin around it. Held until End().
    public static SpellVisual Orb(Transform parent,Color tint,float size)
    {
        if(!Ready)return null;
        var e=Begin("Orb",parent.position,.12f,true);
        e.transform.SetParent(parent,false);e.transform.localPosition=Vector3.zero;e.fade=.12f;
        var heart=e.Shell(size*.2f,size*.5f,Hot(tint),.6f,.0f);
        Put(heart,"_Scale",3,3);e.Set(heart,"_CutStart",-.3f);e.Set(heart,"_CutEnd",1);e.Set(heart,"_Spin",5);e.Set(heart,"_Additive",.9f);
        var skin=e.Shell(size*.4f,size,tint,.9f,.28f);
        Put(skin,"_Scale",2.4f,2.4f);e.Set(skin,"_Cells",1);e.Set(skin,"_Swirl",3.5f);e.Set(skin,"_Spin",-7);e.Set(skin,"_CutStart",.05f);e.Set(skin,"_CutEnd",1);e.Set(skin,"_Rough",.8f);Put(skin,"_Scroll",0,1.5f);
        return e;
    }
    // A standing area on the ground: a slow swirl inside a rim, with a low wall of rising wisps. Held until End().
    public static SpellVisual Zone(Vector3 at,Color tint,float radius,bool inward=false)
    {
        if(!Ready)return null;
        var e=Begin("Zone",at,.5f,true);e.fade=.5f;e.air=tint;e.wide=radius;
        var floor=e.Disc(radius*.3f,radius,tint,.95f,.3f);
        Put(floor,"_Scale",3.5f,3.5f);e.Set(floor,"_Cells",1);e.Set(floor,"_Swirl",inward?6:2.5f);e.Set(floor,"_Spin",inward?-1.6f:.5f);e.Set(floor,"_Radial",.35f);
        e.Set(floor,"_CutStart",.02f);e.Set(floor,"_CutEnd",.8f);e.Set(floor,"_Rough",.8f);e.Set(floor,"_Additive",.5f);e.Set(floor,"_Opacity",.8f);
        var rim=e.Disc(radius*.5f,radius*1.04f,Hot(tint),.9f,.1f,0,.07f);
        Put(rim,"_Scale",9,9);Put(rim,"_Ring",.93f,.08f,1);e.Set(rim,"_Spin",.8f);e.Set(rim,"_CutStart",.02f);e.Set(rim,"_CutEnd",.7f);e.Set(rim,"_Rough",.4f);e.Set(rim,"_Additive",.9f);
        if(inward)
        {
            var whirl=e.Wrapped("Funnel",radius*.3f,radius*.7f,.2f,Mathf.Min(2.4f,radius*.8f),Contrast(tint)*1.4f,.95f,.35f);
            e.Set(whirl,"_Cells",1);Put(whirl,"_Scroll",2.2f,1.2f);Put(whirl,"_Vertical",.6f,0);e.Set(whirl,"_CutStart",.05f);e.Set(whirl,"_CutEnd",.8f);e.Set(whirl,"_Rough",.9f);e.Set(whirl,"_Additive",.5f);if(Fx.On)e.Set(whirl,"_Opacity",.4f);
        }
        var wall=e.Tube(false,radius*.6f,radius,.1f,Mathf.Min(1.6f,radius*.5f),tint,.95f,.42f);
        Put(wall,"_Scroll",inward?.9f:.25f,-1.1f);Put(wall,"_Vertical",1,0);e.Set(wall,"_CutStart",.05f);e.Set(wall,"_CutEnd",.8f);e.Set(wall,"_Rough",.9f);e.Set(wall,"_Additive",.8f);
        if(Fx.On){e.Set(wall,"_Opacity",.38f);e.Set(floor,"_Opacity",.55f);}
        return e;
    }
    // A column that rises and thins: healing, blessing, a body raised.
    public static SpellVisual Pillar(Vector3 at,Color tint,float radius,float height,float seconds=.9f)
    {
        if(!Ready)return null;
        var e=Begin("Pillar",at,seconds);
        FxMagic.Pillar(at,tint,radius,height);
        var ribbon=e.Wrapped("Helix",radius*1.1f,radius*.8f,height*.2f,height*1.05f,Hot(tint),.05f,1);
        Put(ribbon,"_Scale",8,4);Put(ribbon,"_Scroll",-3,0);e.Set(ribbon,"_CutStart",-.05f);e.Set(ribbon,"_CutEnd",.95f);e.Set(ribbon,"_Rough",.5f);e.Set(ribbon,"_Additive",.85f);
        e.layers[^1].turn=220;
        var column=e.Tube(false,radius,radius*.7f,height*.25f,height,tint,.1f,1);
        Put(column,"_Scroll",.6f,-2.2f);Put(column,"_Vertical",1,0);e.Set(column,"_CutStart",.05f);e.Set(column,"_CutEnd",.9f);e.Set(column,"_Rough",.8f);e.Set(column,"_Additive",.8f);
        var inner=e.Tube(false,radius*.55f,radius*.3f,height*.3f,height*1.15f,Hot(tint),.2f,1,.08f);
        e.Set(inner,"_Cells",1);Put(inner,"_Scroll",-.9f,-3);Put(inner,"_Vertical",1,0);e.Set(inner,"_CutStart",.1f);e.Set(inner,"_CutEnd",.95f);e.Set(inner,"_Additive",.9f);
        var foot=e.Disc(radius*.4f,radius*1.6f,tint,.05f,1);
        Put(foot,"_Scale",4,4);Put(foot,"_Ring",.78f,.22f,1);e.Set(foot,"_Swirl",2);e.Set(foot,"_CutStart",.08f);e.Set(foot,"_CutEnd",.8f);e.Set(foot,"_Rough",.7f);e.Set(foot,"_Additive",.8f);
        // Behind the motes these are a breath of light, not walls (FxMagic.Pillar).
        if(Fx.On){e.Set(ribbon,"_Opacity",.34f);e.Set(column,"_Opacity",.20f);e.Set(inner,"_Opacity",.26f);e.Set(foot,"_Opacity",.6f);}
        return e;
    }
    // A flat arc of force thrown out along the ground from a point, for sweeps and shockwaves.
    public static SpellVisual Wave(Vector3 at,Color tint,float radius,float seconds=.5f)
    {
        if(!Ready)return null;
        var e=Begin("Wave",at,seconds);
        FxMagic.Wave(at,tint,radius);
        var ring=e.Disc(radius*.15f,radius,tint,0,1);
        Put(ring,"_Scale",6,6);Put(ring,"_Ring",.82f,.26f,1);e.Set(ring,"_Swirl",.8f);e.Set(ring,"_CutStart",.06f);e.Set(ring,"_CutEnd",.7f);e.Set(ring,"_Rough",1);e.Set(ring,"_Additive",.7f);
        var dust=e.Tube(false,radius*.15f,radius*.95f,.05f,.55f,Color.Lerp(tint,Color.white,.3f),.15f,1,.05f);
        Put(dust,"_Scroll",.3f,-1.6f);Put(dust,"_Vertical",1,0);e.Set(dust,"_CutStart",.12f);e.Set(dust,"_CutEnd",.85f);e.Set(dust,"_Rough",1);e.Set(dust,"_Additive",.6f);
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
        Put(arc,"_Scale",6,1.5f);Put(arc,"_Scroll",-7,0);e.Set(arc,"_CutStart",-.1f);e.Set(arc,"_CutEnd",1);e.Set(arc,"_Rough",.6f);e.Set(arc,"_Additive",.85f);e.Set(arc,"_Band",.3f);
        e.layers[^1].turn=sweep;
        var wake=e.Wrapped("Crescent",radius*.7f,radius*1.08f,1,1,tint,.15f,1,.06f);
        e.Set(wake,"_Cells",1);Put(wake,"_Scale",8,2);Put(wake,"_Scroll",-4,0);e.Set(wake,"_CutStart",.1f);e.Set(wake,"_CutEnd",1);e.Set(wake,"_Rough",1);e.Set(wake,"_Additive",.6f);
        e.layers[^1].turn=sweep*.8f;e.layers[^1].shape.localPosition=Vector3.down*.04f;
        var shade=e.Wrapped("Crescent",radius*.62f,radius*.95f,1,1,Contrast(tint)*1.6f,.25f,1,.1f);
        e.Set(shade,"_Cells",1);Put(shade,"_Scale",5,1.5f);Put(shade,"_Scroll",-3,0);e.Set(shade,"_CutStart",.15f);e.Set(shade,"_CutEnd",1);e.Set(shade,"_Rough",.9f);e.Set(shade,"_Additive",.25f);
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
        Put(pop,"_Scale",3,3);e.Set(pop,"_CutStart",-.3f);e.Set(pop,"_CutEnd",1);e.Set(pop,"_Rough",.4f);e.Set(pop,"_Additive",.95f);
        var star=e.Wrapped("Crown",.1f*size,.6f*size,.04f*size,.3f*size,tint,-.3f,1);
        Put(star,"_Scale",9,1.5f);e.Set(star,"_Cells",1);e.Set(star,"_CutStart",-.2f);e.Set(star,"_CutEnd",1);e.Set(star,"_Rough",.3f);e.Set(star,"_Additive",.35f);
        // The ball and its paper crown give way to a flash and sparks.
        if(Fx.Play("flash",at,tint,towardStriker.normalized*.6f,size)){e.Set(pop,"_Opacity",0);e.Set(star,"_Opacity",0);}
        e.layers[^1].turn=40;
        return e;
    }
    // Cold or stone breaking out of the ground around a point: a wave with a crown of shards that rise and crumble.
    public static SpellVisual Nova(Vector3 at,Color tint,float radius,float seconds=.8f)
    {
        if(!Ready)return null;
        var e=Begin("Nova",at,seconds);
        FxMagic.Nova(at,tint,radius);
        var ring=e.Disc(radius*.15f,radius,tint,0,1);
        Put(ring,"_Scale",6,6);e.Set(ring,"_Cells",1);Put(ring,"_Ring",.8f,.22f,1);e.Set(ring,"_Swirl",1.5f);e.Set(ring,"_CutStart",.06f);e.Set(ring,"_CutEnd",.8f);e.Set(ring,"_Rough",.8f);e.Set(ring,"_Additive",.7f);
        var crown=e.Wrapped("Crown",radius*.35f,radius*.9f,.05f,Mathf.Min(1.5f,radius*.45f),Hot(tint),-.2f,1);
        Put(crown,"_Scale",9,1.5f);Put(crown,"_Scroll",0,-.4f);e.Set(crown,"_Cells",1);e.Set(crown,"_CutStart",-.2f);e.Set(crown,"_CutEnd",1);e.Set(crown,"_Rough",.4f);e.Set(crown,"_Additive",.35f);Put(crown,"_Vertical",.5f,0);
        if(Fx.On)e.Set(crown,"_Opacity",0);   // real spikes stand there now (FxMagic.Nova)
        var floor=e.Disc(radius*.3f,radius*.85f,tint,.1f,1,.04f,.03f);
        Put(floor,"_Scale",3,3);e.Set(floor,"_Swirl",3);e.Set(floor,"_Radial",.5f);e.Set(floor,"_CutStart",.05f);e.Set(floor,"_CutEnd",.6f);e.Set(floor,"_Rough",.9f);e.Set(floor,"_Additive",.6f);e.Set(floor,"_Opacity",.7f);
        return e;
    }
}
