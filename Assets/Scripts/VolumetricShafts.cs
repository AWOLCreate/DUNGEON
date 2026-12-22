using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Section 25: volumetric light for URP, which has none of its own. Evaluated: a reduced-resolution ray-marched Renderer
// Feature would need shadowed point lights to keep scattering from passing through walls (every Kista fire casts no
// shadow, and shadowing them is the larger cost), and a render-graph pass per camera. Chosen instead, cheaper and
// occluded by the depth buffer itself:
//   glows    a camera-facing scattering glow around each lit point light near the camera (fires, magic, spell and carried
//            lights alike, whoever owns them); one instanced draw for all of them
//   shafts   soft open cones where light really enters: down through the roofless ruined courts along the sun, in through
//            the entrance arch from outside, and down from the throne hall's high window. A ray from the source cuts each
//            shaft where it meets stone (its cast shadow). Enclosed halls and passages get none.
//   dust     a few slow motes inside each shaft (high quality only)
// All of it is depth-tested additive geometry (Resources/Lighting/Volumetric.shader), so a wall in front hides it, and
// it fades near the camera, with distance and in fog. VolumetricTuning holds every exposed parameter; tiers come from
// the Lighting setting and it is all off with Atmosphere effects off.
public sealed class VolumetricShafts : MonoBehaviour
{
    public static VolumetricShafts Live {get;private set;}
    sealed class Shaft
    {
        public Transform root;public MeshRenderer[] shells;public ParticleSystem dust;
        public int room;public Vector3 aim;public float radius;public int kind;   // 0 court sun, 1 entrance, 2 high window, 3 fallen roof, 4 stained window
        public Light source;public float length,density=-1;
        // What was last set on it, so a frame in which nothing changed touches no renderer.
        public bool shown=true,cones=true,dustOn,hasDir;public Vector3 dir;public Color lit=new(-1,-1,-1),dustLit=new(-1,-1,-1);public ParticleSystemRenderer dustRender;
    }
    static readonly Unity.Profiling.ProfilerMarker Marker=new("Light.Volumetric"),PickMarker=new("Light.Volumetric.Pick");
    static readonly int IdSoft=Shader.PropertyToID("_Soft"),IdFar=Shader.PropertyToID("_FarFade"),IdColor=Shader.PropertyToID("_Color"),
        IdLightPos=Shader.PropertyToID("_LightPos"),IdLightColor=Shader.PropertyToID("_LightColor"),IdLightCount=Shader.PropertyToID("_LightCount"),
        IdSunColor=Shader.PropertyToID("_SunColor"),IdSunDir=Shader.PropertyToID("_SunDir"),IdDensity=Shader.PropertyToID("_Density"),IdSteps=Shader.PropertyToID("_Steps"),
        IdMaxDistance=Shader.PropertyToID("_MaxDistance"),IdShadowFar=Shader.PropertyToID("_ShadowFar"),IdAniso=Shader.PropertyToID("_Aniso"),
        IdLightScatter=Shader.PropertyToID("_LightScatter"),IdExtinction=Shader.PropertyToID("_Extinction"),IdDepthAware=Shader.PropertyToID("_DepthAware"),IdSunHaze=Shader.PropertyToID("_SunHaze");
    // A colour counts as changed past a quarter of a percent (the hour's sun creeps every frame; a 1/255 step is 0.4%).
    static bool Changed(Color a,Color b)
    {
        float d=Mathf.Max(Mathf.Abs(a.r-b.r),Mathf.Max(Mathf.Abs(a.g-b.g),Mathf.Abs(a.b-b.b)));
        return d>Mathf.Max(1e-5f,Mathf.Max(a.maxColorComponent,b.maxColorComponent)*.0025f);
    }
    readonly List<Shaft> shafts=new();
    KistaWorld world;int builtRooms;
    Material glowMat,shaftMat,dustMat,marchMat;
    VolumetricMarchPass march;
    // High tier: ray-marched scattering (VolumetricMarchPass) instead of glow quads, over the same shaft cones.
    public bool Marching {get;private set;}
    bool marchHasLight;   // nothing to scatter (no light in sight, no sun): the pass is not drawn at all
    readonly Vector4[] marchPos=new Vector4[32],marchCol=new Vector4[32];
    Mesh quad,cone;
    MaterialPropertyBlock block;
    readonly List<Light> lights=new();
    float aimAt;
    public int Glows {get;private set;}
    // Tests and photographs: when set, only this light glows and no shaft shows.
    public Light Solo;
    public int Shafts=>shafts.Count;
    public int ShaftsLit {get;private set;}
    // For tests and the report: each lit shaft as kind (0 court sun, 1 entrance, 2 high window), length and opening.
    public IEnumerable<(int kind,float length,Vector3 origin)> Lit(){foreach(var s in shafts)if(s.root && s.root.gameObject.activeInHierarchy)yield return (s.kind,s.length,s.root.position);}

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(Live)return;
        var o=new GameObject("Volumetric light");DontDestroyOnLoad(o);Live=o.AddComponent<VolumetricShafts>();
    }
    // Inspector tuning (select "Volumetric light" under DontDestroyOnLoad while playing): the live zone table of section 24
    // and the volumetric parameters of section 25. These are the same objects the game reads.
    [Tooltip("Section 24: light depth from the entrance and the zone table.")]
    public DepthLightTuning depthLight;
    [Tooltip("Section 25: volumetric light parameters and quality tier.")]
    public VolumetricTuning volumetric;
    void OnValidate(){if(depthLight!=null)DepthLightTuning.Live=depthLight;if(volumetric!=null)VolumetricTuning.Live=volumetric;}
    void Awake()
    {
        depthLight=DepthLightTuning.Live;volumetric=VolumetricTuning.Live;
        var shader=Resources.Load<Shader>("Lighting/Volumetric");
        if(!shader || !shader.isSupported){enabled=false;return;}
        glowMat=new Material(shader){name="Volumetric glow",enableInstancing=true};glowMat.SetFloat("_Mode",0);glowMat.SetFloat("_NearFade",.8f);glowMat.SetFloat("_SoftRange",.5f);
        shaftMat=new Material(shader){name="Volumetric shaft"};shaftMat.SetFloat("_Mode",1);shaftMat.SetFloat("_NearFade",1.6f);shaftMat.SetFloat("_SoftRange",.8f);
        dustMat=new Material(shader){name="Volumetric dust"};dustMat.SetFloat("_Mode",0);dustMat.SetFloat("_NearFade",.3f);dustMat.SetFloat("_Soft",0);
        quad=Quad();cone=Cone(VolumetricTuning.Live.segments);
        var marchShader=Resources.Load<Shader>("Lighting/VolumetricMarch");
        if(marchShader && marchShader.isSupported){marchMat=new Material(marchShader){name="Volumetric march"};march=new VolumetricMarchPass(marchMat);}
        block=new MaterialPropertyBlock();
    }
    void OnEnable()=>RenderPipelineManager.beginCameraRendering+=Queue;
    void OnDisable()=>RenderPipelineManager.beginCameraRendering-=Queue;
    Camera queueCam;UniversalAdditionalCameraData queueData;
    void Queue(ScriptableRenderContext context,Camera cam)
    {
        if(!Marching || !marchHasLight || march==null || cam.cameraType!=CameraType.Game || cam!=Camera.main)return;
        if(cam!=queueCam || !queueData){queueCam=cam;queueData=cam.GetUniversalAdditionalCameraData();}
        var data=queueData;
        if(data && data.scriptableRenderer!=null){march.downsample=VolumetricTuning.Live.resolution;data.scriptableRenderer.EnqueuePass(march);}
    }
    void OnDestroy(){foreach(var m in new[]{glowMat,shaftMat,dustMat,marchMat})if(m)Destroy(m);if(quad)Destroy(quad);if(cone)Destroy(cone);}
    static Mesh Quad()
    {
        var m=new Mesh{name="Glow quad"};
        m.vertices=new[]{new Vector3(-1,-1),new Vector3(1,-1),new Vector3(1,1),new Vector3(-1,1)};
        m.uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)};
        m.normals=new[]{Vector3.back,Vector3.back,Vector3.back,Vector3.back};
        m.colors=new[]{Color.white,Color.white,Color.white,Color.white};
        m.triangles=new[]{0,2,1,0,3,2};
        m.bounds=new Bounds(Vector3.zero,Vector3.one*4);
        return m;
    }
    // An open cone along +Z from radius 1 at z 0 to radius 1.35 at z 1; uv.y runs along it.
    static Mesh Cone(int sides)
    {
        sides=Mathf.Clamp(sides,4,24);int rings=4;
        var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var c=new List<Color>();var t=new List<int>();
        for(int r=0;r<=rings;r++)
        {
            float z=r/(float)rings,rad=Mathf.Lerp(1,1.35f,z);
            for(int s=0;s<=sides;s++)
            {
                float a=s/(float)sides*Mathf.PI*2;var dir=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                v.Add(dir*rad+Vector3.forward*z);n.Add(new Vector3(dir.x,dir.y,-.35f).normalized);uv.Add(new Vector2(s/(float)sides,z));c.Add(Color.white);
            }
        }
        for(int r=0;r<rings;r++)for(int s=0;s<sides;s++)
        {
            int a=r*(sides+1)+s,b=a+sides+1;
            t.AddRange(new[]{a,b,a+1,a+1,b,b+1});
        }
        var m=new Mesh{name="Shaft cone"};m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.SetColors(c);m.SetTriangles(t,0);m.RecalculateBounds();
        return m;
    }
    void Clear()
    {
        foreach(var s in shafts)if(s.root)Destroy(s.root.gameObject);
        shafts.Clear();builtRooms=0;
    }
    float softSet=-1,farSet=-1;
    void LateUpdate()
    {
        using var marker=Marker.Auto();
        var w=KistaWorld.Live;
        if(w!=world){Clear();world=w;taking.Clear();takingOf.Clear();kinds.Clear();rosterStamp=-1;}
        int tier=VolumetricTuning.Live.Tier;
        // Soft edges where the pipeline keeps a depth texture (PC); the mobile asset has none.
        var pipe=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        bool soft=!pipe || pipe.supportsCameraDepthTexture;
        float softNow=soft?1:0,far=VolumetricTuning.Live.viewDistance;
        if(softNow!=softSet){softSet=softNow;if(glowMat)glowMat.SetFloat(IdSoft,softNow);if(shaftMat)shaftMat.SetFloat(IdSoft,softNow);}
        if(far!=farSet){farSet=far;if(glowMat)glowMat.SetFloat(IdFar,far);if(shaftMat)shaftMat.SetFloat(IdFar,far);if(dustMat)dustMat.SetFloat(IdFar,far);}
        // The march needs the camera depth texture (the PC pipeline keeps one; the mobile one does not).
        Marching=tier>=3 && march!=null && soft;
        if(w && w.plan!=null && builtRooms<w.plan.rooms.Count)Build(w);
        var cam=Camera.main;
        Aim(tier,cam);
        Glow(tier,cam,pipe);
    }
    // ---- Shafts --------------------------------------------------------------------------------------------------
    void Build(KistaWorld w)
    {
        var plan=w.plan;var rooms=w.Rooms;
        bool own=w.Biome && !string.IsNullOrEmpty(w.Biome.architecture);
        for(int i=builtRooms;i<plan.rooms.Count && i<rooms.Length;i++)
        {
            var r=plan.rooms[i];var t=rooms[i];if(!t)continue;
            var rng=plan.Stream(7700+i);
            // A ruined court stands open to the sky (KistaArchitecture: no roof where the room is shallow).
            bool court=!own && r.depth<.3f && r.theme!="Throne";
            if(court)
            {
                int n=2+rng.Next(2);
                for(int k=0;k<n;k++)
                {
                    var spot=new Vector3(((float)rng.NextDouble()-.5f)*r.width*.6f,0,((float)rng.NextDouble()-.5f)*r.length*.6f);
                    Add(t,i,0,t.TransformPoint(spot),.8f+(float)rng.NextDouble()*.6f,null);
                }
            }
            // A roofed hall whose ceiling has fallen in (KistaWorld.RoofBreach): daylight down through the breach.
            if(KistaWorld.RoofBreach(plan,i,own,out var hole,out var gap))Add(t,i,3,t.TransformPoint(hole+Vector3.up*.3f),Mathf.Min(gap.x,gap.y)*.7f,null);
            // The entrance: daylight in through the arch the party came in by.
            if(i==0)Add(t,i,1,t.TransformPoint(new Vector3(0,.2f,-r.length*.5f+5)),1.6f,null);
            // The Drowned Cathedral: every stained window throws its colour down across the hall. The lamp behind the glass looks
            // the way it falls (KistaWorld.Stained).
            if(own)foreach(var l in t.GetComponentsInChildren<Light>(true))if(l.name=="Stained light")Add(t,i,4,l.transform.position-l.transform.forward*1.3f,l.range>12?2.3f:1.15f,l);
            // The throne hall's high window.
            // (The Last Sovereign's hall draws its own: ThroneHall.)
            if(i==plan.boss && !t.GetComponent<ThroneHall>())foreach(var l in t.GetComponentsInChildren<Light>(true))if(l.name=="High window")Add(t,i,2,t.TransformPoint(new Vector3(0,0,8)),2.6f,l);
        }
        builtRooms=plan.rooms.Count;
    }
    void Add(Transform room,int index,int kind,Vector3 aim,float radius,Light source)
    {
        var root=new GameObject("Shaft").transform;root.SetParent(room,true);
        int samples=VolumetricTuning.Live.samples;
        var shells=new MeshRenderer[samples];
        for(int k=0;k<samples;k++)
        {
            var g=new GameObject("Shell"+k);g.transform.SetParent(root,false);
            float scale=Mathf.Lerp(1,.55f,k/(float)Mathf.Max(1,samples));
            g.transform.localScale=new Vector3(scale,scale,1);
            g.AddComponent<MeshFilter>().sharedMesh=cone;
            var mr=g.AddComponent<MeshRenderer>();mr.sharedMaterial=shaftMat;mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;
            mr.lightProbeUsage=LightProbeUsage.Off;mr.reflectionProbeUsage=ReflectionProbeUsage.Off;
            shells[k]=mr;
        }
        var s=new Shaft{root=root,shells=shells,room=index,aim=aim,radius=radius,kind=kind,source=source};
        shafts.Add(s);
    }
    void Aim(int tier,Camera cam)
    {
        var key=RenderSettings.sun;
        var mood=WorldMood.Live;
        bool recast=Time.unscaledTime>=aimAt;if(recast)aimAt=Time.unscaledTime+1;
        Vector3 eye=cam?cam.transform.position:Vector3.zero;
        var t=VolumetricTuning.Live;
        ShaftsLit=0;
        if(shafts.Count==0)return;
        // Sunlight in a shaft is the hour's sun on the open sky: weak at night, none from a sun under the horizon. Read once
        // for every shaft.
        float hour=mood?mood.Hour:12,sunPower=WorldMood.OutdoorAt(hour).sunPower;
        WorldMood.SunAt(hour,out bool moon);if(moon)sunPower*=.35f;
        Vector3 sunDir=key?key.transform.forward:Vector3.down;Color sunColour=key?key.color:Color.white;
        float reach=(t.viewDistance+20)*(t.viewDistance+20);
        foreach(var s in shafts)
        {
            if(!s.root)continue;
            bool show=tier>=2 && !Solo;
            Vector3 dir;Color colour;float power;
            // The entrance arch and the high window keep their own fixed direction (rooms do not turn).
            if((s.kind==1 || s.kind==2) && !s.hasDir)
            {
                s.hasDir=true;
                s.dir=s.kind==2?s.root.parent.TransformDirection(new Vector3(0,-1,-.55f)).normalized:(s.root.parent.forward*.8f+Vector3.down*.55f).normalized;
            }
            if(s.kind==2){dir=s.dir;colour=s.source?s.source.color:new Color(.8f,.88f,1);power=s.source && s.source.isActiveAndEnabled?.9f:0;}
            else if(s.kind==4){dir=s.source?s.source.transform.forward:Vector3.down;colour=s.source?s.source.color:Color.white;power=s.source && s.source.isActiveAndEnabled?.9f:0;}
            else
            {
                dir=s.kind==1?s.dir:sunDir;
                colour=sunColour;
                power=sunPower*(dir.y<-.25f?1:0);
            }
            if(s.density<0)s.density=Density(s.aim);float density=s.density;
            power*=t.scattering*density*(s.kind==2?2.2f:s.kind==3?.5f:s.kind==4?(s.radius>2?1.8f:1.1f):.6f);
            show&=power>.002f && (s.aim-eye).sqrMagnitude<reach;
            if(s.shown!=show){s.shown=show;s.root.gameObject.SetActive(show);}
            if(!show)continue;
            ShaftsLit++;
            // The cones stay under the march: it adds the scattering of fires and spells and the edge of every cast shadow in
            // the air, while the cones are the shafts themselves (the march alone left an open court an even grey haze).
            bool cones=true;
            if(s.cones!=cones){s.cones=cones;foreach(var mr in s.shells)mr.enabled=cones;}
            if(recast || s.length<=0)
            {
                // From high above the spot back along the light, down to the first stone the light meets.
                float up=s.kind==0?10:s.kind==1?4.5f:12;
                // A roof breach is where its light comes in, as a window is: the shaft starts there and follows it down.
                bool here=s.kind is 3 or 4;var origin=here?s.aim:s.aim-dir*(up/Mathf.Max(.2f,-dir.y));
                float len=here?(s.kind==4?26:14):Vector3.Distance(origin,s.aim)+1;
                if(t.shadowQuality>0 && Physics.Raycast(origin+dir*.3f,dir,out var hit,len+6,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))len=hit.distance+.3f;
                s.length=len;
                s.root.SetPositionAndRotation(origin,Quaternion.LookRotation(dir));
                s.root.localScale=new Vector3(s.radius,s.radius,len);
            }
            var lit=colour*power;
            if(Changed(lit,s.lit))
            {
                s.lit=lit;block.Clear();block.SetColor(IdColor,lit);
                foreach(var mr in s.shells)mr.SetPropertyBlock(block);
            }
            Dust(s,tier,lit);
        }
    }
    void Dust(Shaft s,int tier,Color light)
    {
        bool want=tier>=3 && VolumetricTuning.Live.particleDensity>0;
        if(!want){if(s.dustOn && s.dust){s.dustOn=false;s.dust.gameObject.SetActive(false);}return;}
        if(!s.dust)
        {
            var g=new GameObject("Dust");g.transform.SetParent(s.root,false);
            var ps=g.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;main.loop=true;main.prewarm=true;main.startLifetime=9;main.startSpeed=0;main.startSize=new ParticleSystem.MinMaxCurve(.015f,.04f);
            main.maxParticles=VolumetricTuning.Live.particleDensity;main.simulationSpace=ParticleSystemSimulationSpace.World;main.scalingMode=ParticleSystemScalingMode.Hierarchy;
            var em=ps.emission;em.rateOverTime=VolumetricTuning.Live.particleDensity/9f;
            var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(1.4f,1.4f,1);shape.position=new Vector3(0,0,.5f);
            var vel=ps.velocityOverLifetime;vel.enabled=true;vel.space=ParticleSystemSimulationSpace.World;
            vel.x=new ParticleSystem.MinMaxCurve(-.03f,.03f);vel.y=new ParticleSystem.MinMaxCurve(-.04f,.01f);vel.z=new ParticleSystem.MinMaxCurve(-.03f,.03f);
            var col=ps.colorOverLifetime;col.enabled=true;var grad=new Gradient();
            grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.3f),new GradientAlphaKey(1,.7f),new GradientAlphaKey(0,1)});
            col.color=grad;
            var pr=ps.GetComponent<ParticleSystemRenderer>();pr.sharedMaterial=dustMat;pr.renderMode=ParticleSystemRenderMode.Billboard;pr.mesh=null;
            pr.shadowCastingMode=ShadowCastingMode.Off;pr.receiveShadows=false;
            s.dust=ps;s.dustRender=pr;s.dustOn=true;ps.Play();
        }
        if(!s.dustOn){s.dustOn=true;s.dust.gameObject.SetActive(true);s.dust.Play();}
        // Motes catch the shaft's own light: none in a dim shaft, a glint in a bright one.
        var glint=light*4;
        if(Changed(glint,s.dustLit)){s.dustLit=glint;block.Clear();block.SetColor(IdColor,glint);s.dustRender.SetPropertyBlock(block);}
    }
    // Local density by how deep the place is: the open ruin, the intermediate halls, the deep chambers.
    float Density(Taking e,Vector3 at)
    {
        if(e.shade<0 || (e.judged-at).sqrMagnitude>2.25f){e.judged=at;e.shade=world && world.LightAt(at,out var s)?s.shade:0;}
        return Density(e.shade);
    }
    float Density(Vector3 at)=>Density(world && world.LightAt(at,out var s)?s.shade:0);
    float Density(float shade)
    {
        var d=VolumetricTuning.Live.zoneDensity;
        return shade<.5f?Mathf.Lerp(d.x,d.y,shade*2):Mathf.Lerp(d.y,d.z,(shade-.5f)*2);
    }
    // ---- The lights that take part -----------------------------------------------------------------------------------
    // Chosen four times a second from the shared roster: the nearest lit point and spot lights within the viewing distance.
    // (This used to sort every light in the scene by distance every frame, reading each one's position in the comparison,
    // and cast a ray at each of the nearest every frame: most of what the volumetric light cost on the main thread.)
    sealed class Taking{public Light l;public Vector3 at,judged;public float weight,shade=-1,sightAt;public bool want,sight=true;}
    readonly List<Taking> taking=new();
    readonly Dictionary<Light,Taking> takingOf=new();
    // 0 takes part; 1 never (the player's near sight, clue lights); 2 the high window (the march only: it has its own shaft).
    readonly Dictionary<Light,byte> kinds=new();
    readonly List<(float d2,Light l,Vector3 at)> nearest=new();
    int rosterStamp=-1;float pickAt;Light soloWas;bool marchWas;int maxWas;
    void Pick(Vector3 eye,bool forMarch,int max)
    {
        var roster=LightRoster.All;
        if(LightRoster.Stamp!=rosterStamp)
        {
            rosterStamp=LightRoster.Stamp;lights.Clear();
            if(kinds.Count>4096)kinds.Clear();
            foreach(var l in roster)
            {
                if(!l || l.type!=LightType.Point && l.type!=LightType.Spot)continue;
                if(!kinds.TryGetValue(l,out byte kind)){var name=l.name;kind=(byte)(name=="NearSight" || name=="Clue light"?1:name=="High window"?2:0);kinds[l]=kind;}
                if(kind!=1)lights.Add(l);
            }
            pickAt=0;
        }
        if(Time.unscaledTime<pickAt && Solo==soloWas && forMarch==marchWas && max==maxWas)return;
        using var marker=PickMarker.Auto();
        pickAt=Time.unscaledTime+.25f;soloWas=Solo;marchWas=forMarch;maxWas=max;
        float reach=VolumetricTuning.Live.viewDistance*VolumetricTuning.Live.viewDistance;
        nearest.Clear();
        if(max>0)foreach(var l in lights)
        {
            if(!l || !l.isActiveAndEnabled || l.intensity<.05f || Solo && l!=Solo)continue;
            if(!forMarch && kinds.TryGetValue(l,out byte kind) && kind==2)continue;
            var at=l.transform.position;float d2=(at-eye).sqrMagnitude;
            if(d2>reach)continue;
            int i=nearest.Count;
            if(i>=max){if(d2>=nearest[i-1].d2)continue;nearest.RemoveAt(--i);}
            while(i>0 && nearest[i-1].d2>d2)i--;
            nearest.Insert(i,(d2,l,at));
        }
        foreach(var e in taking)e.want=false;
        foreach(var (_,l,at) in nearest)
        {
            if(!takingOf.TryGetValue(l,out var e)){e=new Taking{l=l};takingOf[l]=e;taking.Add(e);}
            e.want=true;e.at=at;
        }
    }
    // ---- Ray-marched scattering ------------------------------------------------------------------------------------
    // The lights the march may use: only those in clear line of sight from the eye (so a fire behind a wall lights no air
    // on this side of it; each light's line is tried again about five times a second, not every frame), each fading in and
    // out over a quarter second so none pops.
    int MarchLights(Camera cam,UniversalRenderPipelineAsset pipe)
    {
        var t=VolumetricTuning.Live;var eye=cam.transform.position;
        Pick(eye,true,Mathf.Min(t.participatingLights,32));
        float now=Time.unscaledTime,dt=Mathf.Min(Time.unscaledDeltaTime,.1f)*4;int n=0;
        for(int i=taking.Count-1;i>=0;i--)
        {
            var e=taking[i];var l=e.l;
            if(!l){taking.RemoveAt(i);takingOf.Remove(l);continue;}
            bool want=e.want && l.isActiveAndEnabled && l.intensity>=.05f;
            var at=e.at;
            if(want || e.weight>0)at=e.at=l.transform.position;
            if(want)
            {
                if(Solo || now>=e.sightAt)
                {
                    e.sightAt=now+.15f+(i&7)*.0125f;
                    float d=Vector3.Distance(at,eye);
                    e.sight=!(d>.6f && Physics.Raycast(eye,(at-eye)/d,out var hit,d,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && hit.distance<d-.6f);
                }
                want=e.sight;
            }
            e.weight=Solo?(want?1:0):Mathf.Clamp01(e.weight+(want?dt:-dt));   // tests and photographs: one light, at once
            if(e.weight<=0){if(!e.want){taking.RemoveAt(i);takingOf.Remove(l);}continue;}
            if(n>=32)continue;
            marchPos[n]=new Vector4(at.x,at.y,at.z,Mathf.Max(.5f,l.range));
            var c=l.color*Mathf.Min(l.intensity,8)*e.weight*Density(e,at);marchCol[n]=new Vector4(c.r,c.g,c.b,0);
            n++;
        }
        var key=RenderSettings.sun;var mood=WorldMood.Live;
        float sky=mood?mood.Sky:0;
        // The hour's sun on the open sky, as the geometry shafts take it: weak by moonlight, none from under the horizon.
        Color sun=Color.black;
        if(key && key.isActiveAndEnabled && !Solo && sky>0)
        {
            float hour=mood?mood.Hour:12;var dir=key.transform.forward;
            float power=WorldMood.OutdoorAt(hour).sunPower*(dir.y<-.25f?1:0);
            WorldMood.SunAt(hour,out bool moon);if(moon)power*=.35f;
            sun=key.color*power*sky*t.sunScatter;
        }
        float shade=mood?mood.Shade:0;
        marchHasLight=n>0 || sun.maxColorComponent>0;
        if(!marchHasLight)return n;   // the pass is not queued: nothing to upload
        marchMat.SetVectorArray(IdLightPos,marchPos);marchMat.SetVectorArray(IdLightColor,marchCol);marchMat.SetInt(IdLightCount,n);
        marchMat.SetVector(IdSunColor,new Vector4(sun.r,sun.g,sun.b,sky>0?1:0));
        marchMat.SetVector(IdSunDir,key?key.transform.forward:Vector3.down);
        marchMat.SetFloat(IdDensity,t.airDensity*t.scattering*Density(shade));
        marchMat.SetFloat(IdSteps,t.marchSamples);marchMat.SetFloat(IdMaxDistance,t.viewDistance);
        marchMat.SetFloat(IdShadowFar,pipe?pipe.shadowDistance:50);marchMat.SetFloat(IdAniso,t.anisotropy);marchMat.SetFloat(IdLightScatter,t.lightScatter*.25f);marchMat.SetFloat(IdExtinction,t.extinction);marchMat.SetFloat(IdDepthAware,t.depthAware?1:0);marchMat.SetFloat(IdSunHaze,t.sunHaze);
        return n;
    }
    // ---- Glows -----------------------------------------------------------------------------------------------------
    // A small pool of glow quads (billboarded in the shader), one per participating light, drawn GPU-instanced.
    readonly List<MeshRenderer> pool=new();
    int glowsShown;
    void Glow(int tier,Camera cam,UniversalRenderPipelineAsset pipe)
    {
        int used=0;
        var t=VolumetricTuning.Live;
        if(Marching && cam)Glows=MarchLights(cam,pipe);
        else
        {
            if(tier>=1 && cam && glowMat)
            {
                var eye=cam.transform.position;
                Pick(eye,false,Mathf.Min(t.participatingLights,64));
                for(int i=taking.Count-1;i>=0;i--)
                {
                    var e=taking[i];var l=e.l;
                    if(!l || !e.want){taking.RemoveAt(i);takingOf.Remove(l);continue;}
                    if(!l.isActiveAndEnabled || l.intensity<.05f)continue;
                    var at=e.at=l.transform.position;
                    float size=Mathf.Clamp(l.range*.16f,.35f,2.2f);
                    // Light from what the player carries would fill the view: kept small and faint.
                    if((at-eye).sqrMagnitude<1.5f*1.5f)size*=.4f;
                    float strength=Mathf.Min(l.intensity,8)*.15f*t.scattering*Density(e,at);
                    if(used==pool.Count)
                    {
                        var g=new GameObject("Glow");g.transform.SetParent(transform,false);
                        g.AddComponent<MeshFilter>().sharedMesh=quad;
                        var mr=g.AddComponent<MeshRenderer>();mr.sharedMaterial=glowMat;mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;
                        mr.lightProbeUsage=LightProbeUsage.Off;mr.reflectionProbeUsage=ReflectionProbeUsage.Off;
                        g.SetActive(false);
                        pool.Add(mr);
                    }
                    var r=pool[used++];
                    r.transform.SetPositionAndRotation(at,Quaternion.identity);r.transform.localScale=Vector3.one*size;
                    block.Clear();block.SetColor(IdColor,l.color*strength);r.SetPropertyBlock(block);
                }
            }
            Glows=used;
        }
        // Only the quads in use are active: the first 'used' of the pool.
        for(int i=glowsShown;i<used;i++)pool[i].gameObject.SetActive(true);
        for(int i=used;i<glowsShown;i++)pool[i].gameObject.SetActive(false);
        glowsShown=used;
    }
}
