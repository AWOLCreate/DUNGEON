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
        public int room;public Vector3 aim;public float radius;public int kind;   // 0 court sun, 1 entrance, 2 high window
        public Light source;public float length,density=-1;
    }
    readonly List<Shaft> shafts=new();
    KistaWorld world;int builtRooms;
    Material glowMat,shaftMat,dustMat,marchMat;
    VolumetricMarchPass march;
    // High tier: ray-marched scattering (VolumetricMarchPass) instead of glow quads and court sun cones.
    public bool Marching {get;private set;}
    bool marchHasLight;   // nothing to scatter (no light in sight, no sun): the pass is not drawn at all
    readonly Vector4[] marchPos=new Vector4[32],marchCol=new Vector4[32];
    readonly Dictionary<Light,float> marchWeight=new();
    Mesh quad,cone;
    MaterialPropertyBlock block;
    readonly List<Light> lights=new();
    float scanAt,aimAt;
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
    void Queue(ScriptableRenderContext context,Camera cam)
    {
        if(!Marching || !marchHasLight || march==null || cam!=Camera.main || cam.cameraType!=CameraType.Game)return;
        var data=cam.GetUniversalAdditionalCameraData();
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
    void LateUpdate()
    {
        var w=KistaWorld.Live;
        if(w!=world){Clear();world=w;judged.Clear();}
        int tier=VolumetricTuning.Live.Tier;
        // Soft edges where the pipeline keeps a depth texture (PC); the mobile asset has none.
        var pipe=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        bool soft=!pipe || pipe.supportsCameraDepthTexture;
        foreach(var m in new[]{glowMat,shaftMat})if(m)m.SetFloat("_Soft",soft?1:0);
        float far=VolumetricTuning.Live.viewDistance;
        foreach(var m in new[]{glowMat,shaftMat,dustMat})if(m)m.SetFloat("_FarFade",far);
        // The march needs the camera depth texture (the PC pipeline keeps one; the mobile one does not).
        Marching=tier>=3 && march!=null && soft;
        if(w && w.plan!=null && builtRooms<w.plan.rooms.Count)Build(w);
        Aim(tier);
        Glow(tier);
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
            // The entrance: daylight in through the arch the party came in by.
            if(i==0)Add(t,i,1,t.TransformPoint(new Vector3(0,.2f,-r.length*.5f+5)),1.6f,null);
            // The throne hall's high window.
            if(i==plan.boss)foreach(var l in t.GetComponentsInChildren<Light>(true))if(l.name=="High window")Add(t,i,2,t.TransformPoint(new Vector3(0,0,8)),2.6f,l);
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
    void Aim(int tier)
    {
        var key=RenderSettings.sun;
        var mood=WorldMood.Live;
        bool recast=Time.unscaledTime>=aimAt;if(recast)aimAt=Time.unscaledTime+1;
        var cam=Camera.main;Vector3 eye=cam?cam.transform.position:Vector3.zero;
        var t=VolumetricTuning.Live;
        ShaftsLit=0;
        foreach(var s in shafts)
        {
            if(!s.root)continue;
            bool show=tier>=2 && !Solo;
            Vector3 dir;Color colour;float power;
            if(s.kind==2){dir=new Vector3(0,-1,-.55f);dir=s.root.parent.TransformDirection(dir).normalized;colour=s.source?s.source.color:new Color(.8f,.88f,1);power=s.source && s.source.isActiveAndEnabled?.9f:0;}
            else
            {
                dir=key?key.transform.forward:Vector3.down;
                if(s.kind==1)dir=(s.root.parent.forward*.8f+Vector3.down*.55f).normalized;
                colour=key?key.color:Color.white;
                // Sunlight in the shaft is the hour's sun on the open sky: weak at night, none from a sun under the horizon.
                var outdoor=WorldMood.OutdoorAt(mood?mood.Hour:12);
                power=outdoor.sunPower*(dir.y<-.25f?1:0);
                WorldMood.SunAt(mood?mood.Hour:12,out bool moon);if(moon)power*=.35f;
            }
            if(s.density<0)s.density=Density(s.aim);float density=s.density;
            power*=t.scattering*density*(s.kind==2?2.2f:.6f);
            show&=power>.002f && (s.aim-eye).sqrMagnitude<(t.viewDistance+20)*(t.viewDistance+20);
            if(s.root.gameObject.activeSelf!=show)s.root.gameObject.SetActive(show);
            if(!show)continue;
            ShaftsLit++;
            // While the march draws the sun in the air, the court and entrance cones only carry their dust.
            bool cones=!Marching || s.kind==2;
            foreach(var mr in s.shells)if(mr.enabled!=cones)mr.enabled=cones;
            if(recast || s.length<=0)
            {
                // From high above the spot back along the light, down to the first stone the light meets.
                float up=s.kind==0?10:s.kind==1?4.5f:12;
                var origin=s.aim-dir*(up/Mathf.Max(.2f,-dir.y));
                float len=Vector3.Distance(origin,s.aim)+1;
                if(t.shadowQuality>0 && Physics.Raycast(origin+dir*.3f,dir,out var hit,len+6,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))len=hit.distance+.3f;
                s.length=len;
                s.root.SetPositionAndRotation(origin,Quaternion.LookRotation(dir));
                s.root.localScale=new Vector3(s.radius,s.radius,len);
            }
            block.SetColor("_Color",colour*power);
            foreach(var mr in s.shells)mr.SetPropertyBlock(block);
            Dust(s,tier,colour*power);
        }
    }
    void Dust(Shaft s,int tier,Color light)
    {
        bool want=tier>=3 && VolumetricTuning.Live.particleDensity>0;
        if(!want){if(s.dust)s.dust.gameObject.SetActive(false);return;}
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
            s.dust=ps;ps.Play();
        }
        if(!s.dust.gameObject.activeSelf){s.dust.gameObject.SetActive(true);s.dust.Play();}
        // Motes catch the shaft's own light: none in a dim shaft, a glint in a bright one.
        block.SetColor("_Color",light*4);s.dust.GetComponent<ParticleSystemRenderer>().SetPropertyBlock(block);
    }
    // Local density by how deep the place is: the open ruin, the intermediate halls, the deep chambers.
    readonly Dictionary<Light,(Vector3 at,float shade)> judged=new();
    float Density(Light l)
    {
        var at=l.transform.position;
        if(!judged.TryGetValue(l,out var j) || (j.at-at).sqrMagnitude>2.25f){j=(at,world && world.LightAt(at,out var s)?s.shade:0);judged[l]=j;}
        return Density(j.shade);
    }
    float Density(Vector3 at)=>Density(world && world.LightAt(at,out var s)?s.shade:0);
    float Density(float shade)
    {
        var d=VolumetricTuning.Live.zoneDensity;
        return shade<.5f?Mathf.Lerp(d.x,d.y,shade*2):Mathf.Lerp(d.y,d.z,(shade-.5f)*2);
    }
    // ---- Ray-marched scattering ------------------------------------------------------------------------------------
    // The lights the march may use: nearest first, only those in clear line of sight from the eye (so a fire behind a wall
    // lights no air on this side of it), each fading in and out over a quarter second so none pops.
    int MarchLights(Camera cam)
    {
        var t=VolumetricTuning.Live;var eye=cam.transform.position;
        if(Time.unscaledTime>=scanAt)
        {
            scanAt=Time.unscaledTime+1;lights.Clear();
            foreach(var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if(l.type==LightType.Point || l.type==LightType.Spot)if(l.name!="NearSight" && l.name!="Clue light")lights.Add(l);
        }
        lights.Sort((a,b)=>(a?(a.transform.position-eye).sqrMagnitude:1e9f).CompareTo(b?(b.transform.position-eye).sqrMagnitude:1e9f));
        float dt=Mathf.Min(Time.unscaledDeltaTime,.1f)*4;int n=0,max=Mathf.Min(t.participatingLights,32);float reach=t.viewDistance*t.viewDistance;
        foreach(var l in lights)
        {
            if(!l)continue;
            var at=l.transform.position;float d2=(at-eye).sqrMagnitude;
            bool want=n<max && l.isActiveAndEnabled && l.intensity>=.05f && d2<reach && (!Solo || l==Solo);
            if(want)
            {
                float d=Mathf.Sqrt(d2);
                want=!(d>.6f && Physics.Raycast(eye,(at-eye)/d,out var hit,d,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && hit.distance<d-.6f);
            }
            marchWeight.TryGetValue(l,out float wgt);
            wgt=Mathf.Clamp01(wgt+(want?dt:-dt));
            if(Solo)wgt=want?1:0;   // tests and photographs: one light, at once
            marchWeight[l]=wgt;
            if(wgt<=0 || n>=32)continue;
            marchPos[n]=new Vector4(at.x,at.y,at.z,Mathf.Max(.5f,l.range));
            var c=l.color*Mathf.Min(l.intensity,8)*wgt*Density(l);marchCol[n]=new Vector4(c.r,c.g,c.b,0);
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
        var pipe=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        float shade=mood?mood.Shade:0;
        marchHasLight=n>0 || sun.maxColorComponent>0;
        marchMat.SetVectorArray("_LightPos",marchPos);marchMat.SetVectorArray("_LightColor",marchCol);marchMat.SetInt("_LightCount",n);
        marchMat.SetVector("_SunColor",new Vector4(sun.r,sun.g,sun.b,sky>0?1:0));
        marchMat.SetVector("_SunDir",key?key.transform.forward:Vector3.down);
        marchMat.SetFloat("_Density",t.airDensity*t.scattering*Density(shade));
        marchMat.SetFloat("_Steps",t.marchSamples);marchMat.SetFloat("_MaxDistance",t.viewDistance);
        marchMat.SetFloat("_ShadowFar",pipe?pipe.shadowDistance:50);marchMat.SetFloat("_Aniso",t.anisotropy);marchMat.SetFloat("_LightScatter",t.lightScatter*.25f);marchMat.SetFloat("_Extinction",t.extinction);
        return n;
    }
    // ---- Glows -----------------------------------------------------------------------------------------------------
    // A small pool of glow quads (billboarded in the shader), one per participating light, drawn GPU-instanced.
    readonly List<MeshRenderer> pool=new();
    void Glow(int tier)
    {
        int used=0;
        var cam=Camera.main;
        var t=VolumetricTuning.Live;
        if(Marching && cam){Glows=MarchLights(cam);for(int i=0;i<pool.Count;i++)if(pool[i].gameObject.activeSelf)pool[i].gameObject.SetActive(false);return;}
        if(tier>=1 && cam && glowMat)
        {
            if(Time.unscaledTime>=scanAt)
            {
                scanAt=Time.unscaledTime+1;lights.Clear();
                foreach(var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if(l.type==LightType.Point || l.type==LightType.Spot)if(l.name!="NearSight" && l.name!="High window" && l.name!="Clue light")lights.Add(l);
            }
            var eye=cam.transform.position;float reach=t.viewDistance*t.viewDistance;
            // Nearest first, as many as take part.
            lights.Sort((a,b)=>(a?(a.transform.position-eye).sqrMagnitude:1e9f).CompareTo(b?(b.transform.position-eye).sqrMagnitude:1e9f));
            int max=Mathf.Min(t.participatingLights,64);
            foreach(var l in lights)
            {
                if(used>=max)break;
                if(!l || !l.isActiveAndEnabled || l.intensity<.05f || Solo && l!=Solo)continue;
                var at=l.transform.position;
                if((at-eye).sqrMagnitude>reach)break;
                float size=Mathf.Clamp(l.range*.16f,.35f,2.2f);
                // Light from what the player carries would fill the view: kept small and faint.
                if((at-eye).sqrMagnitude<1.5f*1.5f)size*=.4f;
                float strength=Mathf.Min(l.intensity,8)*.15f*t.scattering*Density(l);
                if(used==pool.Count)
                {
                    var g=new GameObject("Glow");g.transform.SetParent(transform,false);
                    g.AddComponent<MeshFilter>().sharedMesh=quad;
                    var mr=g.AddComponent<MeshRenderer>();mr.sharedMaterial=glowMat;mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;
                    mr.lightProbeUsage=LightProbeUsage.Off;mr.reflectionProbeUsage=ReflectionProbeUsage.Off;
                    pool.Add(mr);
                }
                var r=pool[used++];
                r.transform.SetPositionAndRotation(at,Quaternion.identity);r.transform.localScale=Vector3.one*size;
                if(!r.gameObject.activeSelf)r.gameObject.SetActive(true);
                block.Clear();block.SetColor("_Color",l.color*strength);r.SetPropertyBlock(block);
            }
        }
        Glows=used;
        for(int i=used;i<pool.Count;i++)if(pool[i].gameObject.activeSelf)pool[i].gameObject.SetActive(false);
    }
}
