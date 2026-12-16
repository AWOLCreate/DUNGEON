using UnityEngine;
using UnityEngine.SceneManagement;

// Title and loading look (visual only): behind the title menu, Kista's gate at dusk, built at runtime from the Kista kit.
// Two braziers burn either side of a dark arch with a faint azure glow deep inside; low mist, statues, rubble, a slowly
// drifting camera. The menu itself (TitleScreen.cs) is untouched; a soft dark band is drawn behind it for legibility.
// Built only in TitleScene and never for the test harnesses, which skip the title anyway.
public sealed class TitleBackdrop : MonoBehaviour
{
    public static TitleBackdrop Live {get;private set;}
    // Counted for the review tool: pieces placed and flames lit.
    public int Pieces {get;private set;}
    public int Flames {get;private set;}
    Camera view;Vector3 home;Quaternion homeTurn;
    readonly System.Collections.Generic.List<Light> lamps=new();
    Texture2D band;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;
        Loaded(SceneManager.GetActiveScene(),LoadSceneMode.Single);
    }
    static void Loaded(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!=TitleScreen.SceneName || TitleScreen.Harness() && !Application.isEditor || Live)return;
        new GameObject("Title backdrop").AddComponent<TitleBackdrop>();
    }
    void Awake(){Live=this;}
    void OnDestroy(){if(Live==this)Live=null;if(band)Destroy(band);}

    GameObject Kit(string key)=>Resources.Load<GameObject>("Kista/"+key);
    // A kit piece stood on the ground at a spot, scaled so its height is the given one (0 keeps its own size).
    GameObject Put(string key,Vector3 at,float yaw,float height=0,Vector3? stretch=null)
    {
        var prefab=Kit(key);if(!prefab)return null;
        var o=Instantiate(prefab,transform,false);
        foreach(var c in o.GetComponentsInChildren<Collider>())Destroy(c);
        o.transform.localRotation=Quaternion.Euler(0,yaw,0);
        var rs=o.GetComponentsInChildren<Renderer>();
        if(rs.Length==0){Destroy(o);return null;}
        var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
        float k=height>0 && b.size.y>1e-3f?height/b.size.y:1;
        var s=stretch??Vector3.one;
        o.transform.localScale=new Vector3(k*s.x,k*s.y,k*s.z);
        b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
        o.transform.localPosition=new Vector3(at.x-b.center.x,at.y-b.min.y,at.z-b.center.z);
        Pieces++;return o;
    }
    void Start()
    {
        view=Camera.main;
        if(!view){Destroy(gameObject);return;}
        // Dusk: a low warm sun behind the gate, a dim violet sky, mist between us and the wall.
        var sky=new Material(Shader.Find("Skybox/Procedural"));
        sky.SetFloat("_SunSize",.05f);sky.SetFloat("_AtmosphereThickness",1.6f);
        sky.SetColor("_SkyTint",new Color(.42f,.36f,.5f));sky.SetColor("_GroundColor",new Color(.12f,.1f,.1f));sky.SetFloat("_Exposure",.38f);
        RenderSettings.skybox=sky;
        view.clearFlags=CameraClearFlags.Skybox;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.2f,.18f,.24f);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogDensity=.035f;RenderSettings.fogColor=new Color(.24f,.2f,.26f);
        var sun=new GameObject("Dusk sun").AddComponent<Light>();sun.transform.SetParent(transform,false);
        sun.type=LightType.Directional;sun.color=new Color(1,.62f,.4f);sun.intensity=.55f;sun.shadows=LightShadows.Soft;
        sun.transform.rotation=Quaternion.Euler(12,160,0);
        RenderSettings.sun=sun;

        // The ground: flagstones near, rough earth beyond.
        var ground=GameObject.CreatePrimitive(PrimitiveType.Plane);ground.name="Ground";ground.transform.SetParent(transform,false);
        Destroy(ground.GetComponent<Collider>());
        ground.transform.localScale=new Vector3(12,1,12);
        var earth=new Material(Shader.Find("Universal Render Pipeline/Lit"));earth.SetColor("_BaseColor",new Color(.2f,.17f,.15f));earth.SetFloat("_Smoothness",.05f);
        ground.GetComponent<Renderer>().sharedMaterial=earth;
        for(int x=-3;x<=3;x++)for(int z=-6;z<=0;z++)Put("Flags",new Vector3(x*4,0,z*4-2),0,0,new Vector3(1,1,1));

        // The wall: the arch in the middle, a wing of court wall either side, piers at the joints.
        Put("Rib",new Vector3(0,0,0),0,7.2f,new Vector3(1.1f,1,1.4f));
        foreach(int s in new[]{-1,1})
        {
            for(int i=0;i<3;i++)Put("Court",new Vector3(s*(6+i*4.2f),0,.6f+i*.9f),s*-8,6+(i==1?.8f:0));
            Put("Pier",new Vector3(s*3.9f,0,-.2f),0,7.6f);
            Put("Saint",new Vector3(s*5.4f,0,-3.2f),180+s*-14,4.2f);
            Put("Vines",new Vector3(s*7.5f,0,.1f),0,5.5f);
            Brazier(new Vector3(s*2.7f,0,-2.4f));
            Put("Talus",new Vector3(s*(9+s*1.2f),0,-5.5f),s*40,1.3f);
            Put("Talus",new Vector3(s*4.2f,0,-8.5f),s*110,.7f);
            Put("Sedge",new Vector3(s*6.8f,0,-6.8f),s*60,1.1f);
            Put("Sedge",new Vector3(s*2.2f,0,-11f),s*20,.8f);
        }
        // The dark beyond the arch, and something azure far inside it.
        var deep=GameObject.CreatePrimitive(PrimitiveType.Quad);deep.name="Beyond";deep.transform.SetParent(transform,false);
        Destroy(deep.GetComponent<Collider>());
        deep.transform.localPosition=new Vector3(0,3,1.6f);deep.transform.localScale=new Vector3(6,6.5f,1);
        var dark=new Material(Shader.Find("Universal Render Pipeline/Lit"));dark.SetColor("_BaseColor",new Color(.05f,.06f,.08f));dark.SetFloat("_Smoothness",.2f);
        deep.GetComponent<Renderer>().sharedMaterial=dark;
        var azure=new GameObject("Azure").AddComponent<Light>();azure.transform.SetParent(transform,false);azure.transform.localPosition=new Vector3(0,1.2f,1.1f);
        azure.type=LightType.Point;azure.color=new Color(.35f,.7f,1);azure.range=4;azure.intensity=3f;azure.shadows=LightShadows.None;lamps.Add(azure);

        // The camera stands back on the approach, a little low, looking up at the gate.
        home=new Vector3(0,1.7f,-15.5f);homeTurn=Quaternion.LookRotation(new Vector3(0,3.4f,0)-home);
        view.transform.SetPositionAndRotation(home,homeTurn);
        view.fieldOfView=48;view.nearClipPlane=.1f;view.farClipPlane=200;
        var data=view.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        if(data)data.renderPostProcessing=true;
        band=new Texture2D(64,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        for(int x=0;x<64;x++)for(int y=0;y<64;y++)
        {
            float u=Mathf.Abs(x/63f*2-1),v=Mathf.Abs(y/63f*2-1);
            band.SetPixel(x,y,new Color(0,0,0,.6f*(1-u*u)*(1-v*v*v*v)));
        }
        band.Apply();
    }
    void Brazier(Vector3 at)
    {
        var cup=Put("FireCup",at,0,1.4f);if(!cup)return;
        var source=new GameObject("Flame");source.transform.SetParent(cup.transform,false);
        var top=cup.GetComponentInChildren<Renderer>().bounds.max.y;
        source.transform.position=new Vector3(cup.transform.position.x,top+.05f,cup.transform.position.z);
        source.transform.rotation=Quaternion.Euler(-90,0,0);
        var lamp=source.AddComponent<Light>();lamp.type=LightType.Point;lamp.color=new Color(1,.55f,.25f);lamp.range=9;lamp.intensity=2.4f;lamp.shadows=LightShadows.None;
        lamps.Add(lamp);
        var ps=source.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.startLifetime=.66f;main.startSpeed=1.43f;main.maxParticles=40;
        main.startSize3D=true;main.startSizeX=.27f;main.startSizeY=.54f;main.startSizeZ=.25f;main.startRotation=new ParticleSystem.MinMaxCurve(-.4f,.4f);
        var emission=ps.emission;emission.rateOverTime=34;
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.21f;shape.angle=6;
        var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));
        var render=ps.GetComponent<ParticleSystemRenderer>();render.renderMode=ParticleSystemRenderMode.Mesh;render.mesh=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        // Close to the camera the fire's 2.4x lift burned pale yellow in the build: deeper colour, gentler lift.
        var fire=KistaWorld.Heat(ps,new Color(1,.48f,.14f));
        if(fire.HasProperty("_BaseColor"))fire.SetColor("_BaseColor",Color.white*1.9f);
        render.sharedMaterial=fire;
        ps.Play();Flames++;
    }
    void LateUpdate()
    {
        if(!view)return;
        float t=Time.unscaledTime;
        // A slow drift, as if standing and breathing on the approach.
        view.transform.SetPositionAndRotation(home+new Vector3(Mathf.Sin(t*.07f)*.9f,Mathf.Sin(t*.11f)*.08f,Mathf.Sin(t*.05f)*.4f),
            homeTurn*Quaternion.Euler(Mathf.Sin(t*.09f)*.6f,Mathf.Sin(t*.06f)*1.4f,0));
        for(int i=0;i<lamps.Count;i++)if(lamps[i])
            lamps[i].intensity=(i==lamps.Count-1 && lamps[i].color.b>.9f?3f:2.4f)*(1+.12f*Mathf.Sin(t*9.1f+i*2.3f)*Mathf.Sin(t*3.7f+i));
    }
    // Drawn behind the menu (a higher GUI.depth is further back): a soft dark band where the title and buttons sit.
    void OnGUI()
    {
        if(!band)return;
        GUI.depth=10;
        float h=Screen.height;
        GUI.DrawTexture(new Rect(Screen.width*.25f,h*.12f,Screen.width*.5f,h*.8f),band,ScaleMode.StretchToFill);
    }
}
