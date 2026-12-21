using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Build queue item 2 (December 20, 2026): game over on a missed quota.
// RunManager writes the loss to the save, then Play stages it in a scene of its own: every player in the party, each on
// a guillotine of their own, the blades held raised. The blades drop, and a hard cut to black comes while every blade is
// still CutMargin above the highest point of any player in its path (measured from the posed bodies): the cut is decided in Update from where the blade would be this frame, before that frame
// is drawn, so no frame rate shows a blade any lower. Nothing past the cut is shown. Then the Game Over screen.
// Screen goes straight to that screen (a relaunch, or a skip after the scene has been seen once).
// The stage renders into a texture drawn in front of every other interface, so no HUD shows over it.
// The 2D cutaway (December 21, 2026; GameOverCutaway.cs draws it): before the stage, two Ember Silhouette shots, the walk
// out of the guild and the blade/headsman/face panels, then a hard cut into the 3D stage. At the cut, the last frame
// shown is tinted lapis and shattered, and a slanted GAME OVER band slams across it. The Game Over screen
// follows in that look. The cut itself is unchanged: decided before the frame is drawn, at CutLine.
public sealed class GameOver : MonoBehaviour
{
    static GameOver live;
    public static bool Running=>live;
    public static bool Staging=>live && live.phase<Phase.Screen;
    public static bool ScreenShowing=>live && live.phase==Phase.Screen;
    public const string SeenKey="Dungeon.GameOver.Seen";
    // Skippable once the scene has been watched to the end (kept like a setting: a fresh profile does not forget it).
    public static bool SkipAllowed=>PlayerPrefs.GetInt(SeenKey,0)==1;
    // FadeIn: no fade any more (shot 2 cuts hard into the stage); the caption waits this long. Black: the cut-in's length.
    public const float FadeIn=.3f,Hold=3.6f,DropHeight=1.9f,Gravity=9.81f,CutMargin=.25f,Black=.95f,NeckY=.95f,NeckRadius=.07f,BladeZ=-.05f;
    public const float Intro=GameOverCutaway.Length;
    public enum Phase{Intro,Hold,Drop,Black,Screen}

    // Read by the trial.
    public static float LowestShown=float.MaxValue;
    // The highest point of any player within the blades' path; the cut comes CutMargin above it.
    public static float ContactTop {get;private set;}=NeckY+NeckRadius;
    public static float CutLine=>ContactTop+CutMargin;
    public static int Figures,Guillotines;
    public static bool Cut;
    public static Phase Now=>live?live.phase:Phase.Screen;
    public static RenderTexture StageTexture=>live?live.rt:null;
    public static Camera StageCamera=>live?live.cam:null;
    // Trials only: show the stage again after the cut, as it stood, to photograph it.
    public static void Reveal(){if(live && live.stage)live.stage.gameObject.SetActive(true);}
    // The cut-in: the frame it shattered (null when no 3D frame had been shown, as after a skip in the 2D shots) and where
    // the blades stood in it. Read by the trial.
    public static bool Shattered=>live && live.shatter!=null;
    public static float ShatteredBlade=>live?live.frozenBlade:float.MaxValue;
    public static int ArtLoaded {get;private set;}
    public static float StartedAt=>live?live.started:0;
    public static float StageAt=>live?live.stageAt:0;
    public static float CutAt=>live?live.cutAt:0;
    public static float ShownAt=>live?live.shownAt:0;
    // Trials only: what Enter does, without a keyboard.
    public static void RequestSkip(){skipRequested=true;}
    static bool skipRequested;
    // Trials only: paint the scene as it stands at time `at` into a texture (batch mode draws no IMGUI).
    public static void PaintTo(RenderTexture target,float at)
    {
        if(!live || !target)return;
        UiGuild.Begin(target);
        GL.Clear(true,true,Color.black);
        live.Paint(at,target.width,target.height);
        UiGuild.End();
    }

    Phase phase;float started,stageAt,dropAt,cutAt,shownAt;
    string summary="";
    Camera cam;RenderTexture rt;
    Transform stage;
    readonly List<Transform> blades=new();
    readonly List<Light> torches=new();
    bool skipped;
    int framesShown;float frozenBlade=float.MaxValue;
    GameOverCutaway.Shatter shatter;

    // Who stands in the party now: this machine's player and every other player's body.
    public static List<GameObject> Party()
    {
        var list=new List<GameObject>();
        var me=DungeonParty.Local<PlayerAttack>();
        if(me)list.Add(me.gameObject);
        foreach(var n in FindObjectsByType<NetworkTraveller>(FindObjectsInactive.Exclude))if(n && !list.Contains(n.gameObject))list.Add(n.gameObject);
        return list;
    }

    public static void Play(IList<GameObject> people,string summary)
    {
        if(live)return;
        var visuals=(people??new List<GameObject>()).Where(p=>p).Select(p=>p.transform.Find("CharacterGroundOffset/AnimatedCharacterVisual")).ToList();
        if(visuals.Count==0)visuals.Add(null); // nobody found (a test scene): the scene still has its one place
        var g=Open(summary);
        g.Build(visuals);
        g.IntroSound();
        if(SkipAllowed && Skipping())g.CutNow(true);
    }
    public static void Screen(string summary)
    {
        if(live){live.summary=summary;if(live.phase<Phase.Black)live.CutNow(true);return;}
        var g=Open(summary);
        g.phase=Phase.Screen;g.shownAt=g.cutAt=Time.unscaledTime;
        g.ScreenSound(true);
    }
    static GameOver Open(string summary)
    {
        // A scene of its own; every other scene goes (the objects kept across loads stay, under the black).
        var scene=SceneManager.CreateScene("GameOver "+Time.frameCount);
        var before=Enumerable.Range(0,SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Where(s=>s!=scene).ToList();
        SceneManager.SetActiveScene(scene);
        var go=new GameObject("Game over");
        live=go.AddComponent<GameOver>();
        live.summary=summary??"";live.started=Time.unscaledTime;live.phase=Phase.Intro;
        ArtLoaded=GameOverCutaway.Preload();
        foreach(var s in before)if(s.isLoaded)SceneManager.UnloadSceneAsync(s);
        LowestShown=float.MaxValue;Cut=false;Figures=Guillotines=0;ContactTop=NeckY+NeckRadius;
        Time.timeScale=1;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=false;
        return live;
    }
    void OnDestroy()
    {
        if(live==this)live=null;
        Hush(ref walkOut);Hush(ref stageBed);Hush(ref bladeRush);Hush(ref drone);
        if(rt){rt.Release();Destroy(rt);}
        if(shatter!=null && shatter.frame)Destroy(shatter.frame);
        GameOverCutaway.Release();
    }

    // ---- The stage ------------------------------------------------------------------------------------------------------
    const float Spacing=1.7f;
    void Build(List<Transform> visuals)
    {
        stage=new GameObject("Stage").transform;
        int n=visuals.Count;
        float width=(n-1)*Spacing;
        var wood=Mat(new Color(.23f,.15f,.09f),.18f,0);var dark=Mat(new Color(.12f,.08f,.05f),.12f,0);
        var iron=Mat(new Color(.42f,.43f,.45f),.62f,.85f);var stone=Mat(new Color(.16f,.16f,.18f),.1f,0);
        // The scaffold: planks over a raised frame, a stone wall behind, steps down in front.
        for(float x=-2.2f;x<=width+2.2f;x+=.31f)Box("Plank",new(x,-.04f,-.9f),new(.29f,.08f,4.6f),(Mathf.RoundToInt(x/.31f)%3==0)?dark:wood);
        Box("Frame",new(width*.5f,-.55f,-.9f),new(width+4.6f,.95f,4.4f),dark);
        Box("Wall",new(width*.5f,2.5f,-4.2f),new(width+14,6,.6f),stone);
        Box("Ground",new(width*.5f,-1.05f,0),new(width+30,.1f,30),stone);
        for(int i=0;i<n;i++)Guillotine(i*Spacing,wood,dark,iron,visuals[i]);
        // Light: a cold night from above, a torch on each side of the scaffold, a faint fill on the faces.
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.05f,.06f,.08f);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.06f;RenderSettings.fogColor=new Color(.02f,.025f,.035f);
        var moon=new GameObject("Moon").AddComponent<Light>();moon.transform.SetParent(stage);moon.type=LightType.Directional;
        moon.transform.rotation=Quaternion.Euler(52,160,0);moon.color=new Color(.55f,.65f,.85f);moon.intensity=.5f;moon.shadows=LightShadows.Soft;
        foreach(var x in new[]{-1.3f,width+1.3f})
        {
            Box("Torch post",new(x,.8f,.6f),new(.08f,1.7f,.08f),dark);
            var t=new GameObject("Torch").AddComponent<Light>();t.transform.SetParent(stage);t.transform.position=new(x,1.75f,.6f);
            t.type=LightType.Point;t.color=new Color(1,.55f,.22f);t.range=7;t.intensity=2.6f;t.shadows=LightShadows.Soft;torches.Add(t);
        }
        var fill=new GameObject("Fill").AddComponent<Light>();fill.transform.SetParent(stage);fill.transform.position=new(width*.5f,1.4f,2.6f);
        fill.type=LightType.Point;fill.color=new Color(.7f,.75f,.9f);fill.range=6;fill.intensity=.6f;
        // The camera, in front and a little below the blades, drawn into a texture shown above every interface.
        cam=new GameObject("Camera").AddComponent<Camera>();cam.transform.SetParent(stage);
        float back=3.6f+width*.75f;
        cam.transform.position=new(width*.5f,1.55f,back);cam.transform.LookAt(new Vector3(width*.5f,1.55f,-.4f));
        cam.fieldOfView=42;cam.nearClipPlane=.05f;cam.farClipPlane=60;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;
        rt=new RenderTexture(Mathf.Max(64,UnityEngine.Screen.width),Mathf.Max(64,UnityEngine.Screen.height),24){name="Game over",antiAliasing=4};
        cam.targetTexture=rt;
        cam.enabled=false; // the 2D shots play first; the stage is drawn from the first frame after them
    }
    void Guillotine(float x,Material wood,Material dark,Material iron,Transform visual)
    {
        Guillotines++;
        var root=new GameObject("Guillotine").transform;root.SetParent(stage);root.position=new(x,0,0);
        Part(root,"Upright",new(-.36f,1.8f,0),new(.13f,3.6f,.16f),wood);
        Part(root,"Upright",new(.36f,1.8f,0),new(.13f,3.6f,.16f),wood);
        Part(root,"Crossbeam",new(0,3.66f,0),new(1.02f,.16f,.2f),wood);
        Part(root,"Brace",new(-.62f,.5f,-.32f),new(.08f,1.2f,.08f),dark).localRotation=Quaternion.Euler(-35,0,-28);
        Part(root,"Brace",new(.62f,.5f,-.32f),new(.08f,1.2f,.08f),dark).localRotation=Quaternion.Euler(-35,0,28);
        // The lunette: two boards closed around the neck.
        Part(root,"Lunette",new(0,NeckY-.34f,.04f),new(.6f,.5f,.07f),wood);
        Part(root,"Lunette",new(0,NeckY+.17f,.04f),new(.6f,.16f,.07f),wood);
        Part(root,"Bench",new(0,NeckY-.24f,-.95f),new(.42f,.06f,1.75f),dark);
        Part(root,"Bench leg",new(0,(NeckY-.27f)*.5f,-1.6f),new(.08f,NeckY-.27f,.08f),dark);
        Part(root,"Basket",new(0,.18f,.5f),new(.5f,.36f,.42f),dark);
        // The blade and its weight, held raised. Its lowest point is the blade's own position.
        var blade=new GameObject("Blade").transform;blade.SetParent(root,false);blade.localPosition=new(0,NeckY+DropHeight,BladeZ);
        var edge=new GameObject("Edge");edge.transform.SetParent(blade,false);
        edge.AddComponent<MeshFilter>().sharedMesh=BladeMesh();edge.AddComponent<MeshRenderer>().sharedMaterial=iron;
        Part(blade,"Weight",new(0,.47f,0),new(.66f,.24f,.1f),dark);
        blades.Add(blade);
        if(visual)Figure(visual,new Vector3(x,NeckY,-.02f));
        else Stand(new Vector3(x,NeckY,-.02f),dark);
    }
    // The prisoner lies face down on the bench, the neck in the lunette: a copy of the player's own body, held still.
    void Figure(Transform visual,Vector3 neckAt)
    {
        var hold=new GameObject("Holding");hold.SetActive(false);hold.transform.SetParent(stage);
        var clone=Instantiate(visual.gameObject,hold.transform,false).transform;
        // Bones are found through the live player's animator and then by path in the copy (the copy never wakes up).
        var anim=visual.GetComponentInChildren<Animator>();
        Transform Bone(HumanBodyBones b)
        {
            var t=anim && anim.isHuman?anim.GetBoneTransform(b):null;
            if(!t)return null;
            string path=Path(t,visual);
            return path==null?null:clone.Find(path);
        }
        var neck=Bone(HumanBodyBones.Neck)??Bone(HumanBodyBones.Head);
        foreach(var c in clone.GetComponentsInChildren<Component>(true).Reverse())
            if(c is MonoBehaviour || c is Animator || c is Collider || c is Rigidbody || c is AudioSource || c is Light || c is CharacterJoint)DestroyImmediate(c);
        foreach(var p in clone.GetComponentsInChildren<ParticleSystem>(true))p.gameObject.SetActive(false);
        foreach(var t in clone.GetComponentsInChildren<Transform>(true).Where(t=>t && t.name=="Cut trace").ToList())DestroyImmediate(t.gameObject);
        foreach(var t in clone.GetComponentsInChildren<Transform>(true).Where(t=>t && (t.name=="RightGrip"||t.name=="LeftGrip"||t.name=="HipCarry")).ToList())
            foreach(Transform c in t.Cast<Transform>().ToList())DestroyImmediate(c.gameObject);
        foreach(var r in clone.GetComponentsInChildren<Renderer>(true)){r.forceRenderingOff=false;r.enabled=true;r.gameObject.layer=0;}
        foreach(var t in clone.GetComponentsInChildren<Transform>(true))t.gameObject.layer=0;
        clone.SetParent(stage,true);
        clone.position=Vector3.zero;
        // Standing faces +z; laid forward a quarter turn the head points +z through the lunette and the face down.
        clone.rotation=Quaternion.Euler(90,0,0);
        Vector3 at=neck?neck.position:clone.TransformPoint(0,1.5f,0);
        clone.position+=neckAt-at;
        // How high the body reaches inside the blade's path (a slab around its plane, the guillotine's width): the cut line.
        foreach(var skin in clone.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if(!skin.sharedMesh)continue;
            var baked=new Mesh();skin.BakeMesh(baked,true);
            var toWorld=Matrix4x4.TRS(skin.transform.position,skin.transform.rotation,Vector3.one);
            foreach(var v in baked.vertices)
            {
                var w=toWorld.MultiplyPoint3x4(v);
                if(Mathf.Abs(w.z-BladeZ)<=.05f && Mathf.Abs(w.x-neckAt.x)<=.36f)ContactTop=Mathf.Max(ContactTop,w.y);
            }
            Destroy(baked);
        }
        Destroy(hold);
        Figures++;
    }
    // Without a body to copy (a trial with no player): a plain stand-in in the same place.
    void Stand(Vector3 neckAt,Material m)
    {
        var body=GameObject.CreatePrimitive(PrimitiveType.Capsule);DestroyImmediate(body.GetComponent<Collider>());
        body.transform.SetParent(stage);body.transform.position=neckAt+new Vector3(0,-.05f,-.85f);body.transform.rotation=Quaternion.Euler(90,0,0);
        body.transform.localScale=new(.42f,.75f,.3f);body.GetComponent<Renderer>().sharedMaterial=m;
        var head=GameObject.CreatePrimitive(PrimitiveType.Sphere);DestroyImmediate(head.GetComponent<Collider>());
        head.transform.SetParent(stage);head.transform.position=neckAt+new Vector3(0,-.02f,.14f);head.transform.localScale=Vector3.one*.22f;head.GetComponent<Renderer>().sharedMaterial=m;
        Figures++;
    }
    static string Path(Transform t,Transform root)
    {
        var names=new List<string>();
        for(var c=t;c && c!=root;c=c.parent)names.Insert(0,c.name);
        return t==root?"":(t.IsChildOf(root)?string.Join("/",names):null);
    }
    Transform Box(string name,Vector3 at,Vector3 size,Material m)=>Part(stage,name,at,size,m);
    static Transform Part(Transform parent,string name,Vector3 at,Vector3 size,Material m)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(parent,false);g.transform.localPosition=at;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=m;
        return g.transform;
    }
    // A slanted blade, 62 cm wide: its lowest corner is at the origin, the edge rising 18 cm across, the back 42 cm up.
    static Mesh BladeMesh()
    {
        float w=.31f,t=.012f;
        var front=new[]{new Vector3(-w,0,t),new Vector3(w,.18f,t),new Vector3(w,.42f,t),new Vector3(-w,.42f,t)};
        var v=new List<Vector3>();var tri=new List<int>();
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){int i=v.Count;v.AddRange(new[]{a,b,c,d});tri.AddRange(new[]{i,i+2,i+1,i,i+3,i+2});}
        Vector3 Back(Vector3 p)=>new(p.x,p.y,-t);
        Quad(front[0],front[1],front[2],front[3]);
        Quad(Back(front[1]),Back(front[0]),Back(front[3]),Back(front[2]));
        for(int i=0;i<4;i++){var a=front[i];var b=front[(i+1)%4];Quad(Back(a),Back(b),b,a);}
        var m=new Mesh{name="Blade"};m.SetVertices(v);m.SetTriangles(tri,0);m.RecalculateNormals();m.RecalculateBounds();
        return m;
    }
    static Material Mat(Color c,float smooth,float metal)
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");
        var m=new Material(shader){color=c};
        if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);
        if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",smooth);
        if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",smooth);
        if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metal);
        return m;
    }

    // ---- Time -----------------------------------------------------------------------------------------------------------
    static bool Skipping(){if(skipRequested){skipRequested=false;return true;}return GameKeys.Down(KeyCode.Return) || GameKeys.Down(KeyCode.KeypadEnter) || GameKeys.Down(KeyCode.Space) || GameKeys.Down(KeyCode.Escape);}
    public float BladeBottom=>blades.Count>0?blades[0].position.y:float.MaxValue;
    void CutNow(bool skip)
    {
        if(phase>=Phase.Black)return;
        skipped|=skip;
        // The frame to shatter is the one already on the screen: the stage texture still holds it, because this frame's
        // render never happens (the camera goes off here, in Update, before anything is drawn). Its blades stood above the cut
        // line, or the cut would have come a frame sooner. No 3D frame shown yet (a skip during the 2D shots): no shatter.
        if(framesShown>0 && rt && shatter==null)
        {
            var frame=GameOverCutaway.Duotone(rt);
            if(frame){shatter=new GameOverCutaway.Shatter(frame);frozenBlade=LowestShown;}
        }
        phase=Phase.Black;cutAt=Time.unscaledTime;Cut=true;
        if(cam)cam.enabled=false;
        if(stage)stage.gameObject.SetActive(false);
        CutSound();
    }
    void Update()
    {
        float now=Time.unscaledTime,t=now-started;
        FireCues(now);
        if(phase<Phase.Black && SkipAllowed && t>.2f && Skipping()){CutNow(true);return;}
        switch(phase)
        {
            case Phase.Intro:
                // Shot 2 cuts hard into the stage: no black between them.
                if(t>=Intro){phase=Phase.Hold;stageAt=now;if(cam)cam.enabled=true;Hush(ref walkOut);stageBed=Sound("GoStageBed",.45f);}
                break;
            case Phase.Hold:
                if(cam)cam.transform.position+=cam.transform.forward*(.08f*Time.unscaledDeltaTime);
                if(now-stageAt>=FadeIn+Hold){phase=Phase.Drop;dropAt=now;bladeRush=Sound("GoBladeRelease",.6f);}
                break;
            case Phase.Drop:
            {
                float d=.5f*Gravity*(now-dropAt)*(now-dropAt);
                float y=NeckY+DropHeight-d;
                // The cut comes before this frame is drawn whenever the blade would reach the cut line in it.
                if(y<=CutLine){CutNow(false);break;}
                foreach(var b in blades){var p=b.localPosition;p.y=y;b.localPosition=p;}
                break;
            }
            case Phase.Black:
                if(now-cutAt>=(skipped?.25f:Black))
                {
                    phase=Phase.Screen;shownAt=now;ScreenSound(false);
                    if(!skipped){PlayerPrefs.SetInt(SeenKey,1);PlayerPrefs.Save();}
                    Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
                }
                break;
            case Phase.Screen:
                Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
                if(GameKeys.Down(KeyCode.LeftArrow)||GameKeys.Down(KeyCode.RightArrow)||GameKeys.Down(KeyCode.UpArrow)||GameKeys.Down(KeyCode.DownArrow)||GameKeys.Down(KeyCode.Tab)||GameKeys.Down(KeyCode.A)||GameKeys.Down(KeyCode.D)){focus=1-focus;Sound("GoTick",.25f);}
                if(now-shownAt>1.2f && (GameKeys.Down(KeyCode.Return) || GameKeys.Down(KeyCode.KeypadEnter)))Choose();
                break;
        }
        foreach(var l in torches)if(l)l.intensity=2.4f+.35f*Mathf.PerlinNoise(now*3.1f,l.transform.position.x);
    }
    // What the camera is about to draw this frame: the trial reads the lowest blade ever shown.
    void LateUpdate()
    {
        if(cam && cam.enabled && stage && stage.gameObject.activeInHierarchy){LowestShown=Mathf.Min(LowestShown,BladeBottom);framesShown++;}
    }
    // A fresh profile, as New Game makes one: the save is set aside (never deleted) and play begins again at camp.
    public static void StartOver()
    {
        if(!ScreenShowing)return;
        live.phase=Phase.Screen;live.enabled=false;
        // Save overhaul: the company is kept; a failed campaign begins a new attempt (CampaignRules, Save/RunManagerCompany.cs).
        if(RunManager.Instance)RunManager.Instance.BeginNewAttempt();else TitleScreen.NewGame();
    }

    // ---- Sound ----------------------------------------------------------------------------------------------------------
    // MOSS-SoundEffect cues (Assets/Resources/Resonance/GameOver, made by Art/Sound/moss_gameover.py), all on the interface
    // bus. Each bed stops dead on the hard cut that ends its shot; the blade's rush stops dead at the cut line.
    readonly List<(float at,string key,float gain)> cues=new();
    AudioSource walkOut,stageBed,bladeRush,drone;
    void Cue(float at,string key,float gain)=>cues.Add((at,key,gain));
    static AudioSource Sound(string key,float gain,bool loop=false)=>AudioCuePlayer.Has(key)?AudioCuePlayer.Play(key,default,Bus.UI,gain,loop,40):null;
    // Only a voice still playing this scene's clip is stopped (the pool may have handed it to another sound since).
    static void Hush(ref AudioSource s){if(s && s.isPlaying && s.clip && s.clip.name.StartsWith("Go"))s.Stop();s=null;}
    void FireCues(float now){for(int i=cues.Count-1;i>=0;i--)if(now>=cues[i].at){var c=cues[i];cues.RemoveAt(i);Sound(c.key,c.gain);}}
    void IntroSound()
    {
        walkOut=Sound("GoWalkOut",.5f);
        float shot2=started+GameOverCutaway.Shot1;
        foreach(var at in GameOverCutaway.PanelAt)Cue(shot2+at+.05f,"GoPanelSlam",.6f);
        Cue(shot2+GameOverCutaway.PanelAt[1]+.02f,"GoHeadsmanCreak",.42f);
    }
    void CutSound()
    {
        cues.Clear();
        Hush(ref walkOut);Hush(ref stageBed);Hush(ref bladeRush);
        if(shatter!=null)Sound("GoShatter",.7f);
        Cue(cutAt+.17f,"GoBandSlam",.75f); // as GAME OVER lands on the band
    }
    void ScreenSound(bool direct)
    {
        float at=Time.unscaledTime;
        if(direct)Cue(at+.17f,"GoBandSlam",.75f);
        Sound("GoUiSlam",.45f);
        Cue(at+.25f,"GoTick",.35f);Cue(at+.31f,"GoTick",.35f);
        drone=Sound("GoDrone",.28f,true);
    }

    // ---- Drawing --------------------------------------------------------------------------------------------------------
    void OnGUI()
    {
        GUI.depth=-1000;
        var old=GUI.color;var matrix=GUI.matrix;
        GUI.color=Color.white;
        Paint(Time.unscaledTime,UnityEngine.Screen.width,UnityEngine.Screen.height);
        GUI.matrix=matrix;GUI.color=old;
    }
    // Everything the player sees, in either of UiGuild's backends. Sizes are pixels of a 1080-high reference times u.
    void Paint(float now,float W,float H)
    {
        float u=H/1080f;
        var full=new Rect(0,0,W,H);
        if(phase==Phase.Intro)
        {
            float t=now-started;
            if(t<GameOverCutaway.Shot1)GameOverCutaway.DrawShot1(t,W,H);
            else GameOverCutaway.DrawShot2(t-GameOverCutaway.Shot1,W,H);
            SkipHint(W,H,u);
            return;
        }
        if(phase<Phase.Black)
        {
            UiGuild.Fill(full,Color.black);
            if(rt)
            {
                float a=(float)rt.width/rt.height,w=W,h=W/a;if(h<H){h=H;w=H*a;}
                UiGuild.Draw(new Rect((W-w)*.5f,(H-h)*.5f,w,h),rt,new Rect(0,0,1,1),Color.white);
            }
            float k=GameOverCutaway.Slam(now-stageAt-FadeIn,.1f);
            if(k>=0 && phase==Phase.Hold)
            {
                float size=Mathf.Round(30*u);
                UiGuild.TextOverWorld(W*.5f-(1-k)*W*.5f,H-130*u,"By order of the guild.",size,UiGuild.Bone,false,0);
            }
            SkipHint(W,H,u);
            return;
        }
        // The cut-in, then the screen in its look.
        UiGuild.Fill(full,Color.black);
        float tc=now-cutAt;
        // The band lands 0.14 s after the cut: from there the shattered frame sits dimmed under the lettering.
        const float bandAt=.04f;
        bool landed=tc>=bandAt+.14f;
        shatter?.Draw(tc,W,H,landed?.62f:1);
        var L=GameOverCutaway.Measure(W,H,summary);
        if(landed)GameOverCutaway.DrawWall(tc,L);
        GameOverCutaway.DrawBand(tc-bandAt,L);
        // A pale flash on the break, two or three frames.
        if(shatter!=null && tc<.07f)UiGuild.Fill(full,UiGuild.A(UiGuild.Bone,.55f*(1-tc/.07f)));
        if(phase!=Phase.Screen)return;
        float ts=now-shownAt;
        // The info panel: black, a lapis stripe on its leading edge, what was owed and the save note.
        float k0=GameOverCutaway.Slam(ts,.08f);
        if(k0>=0)
        {
            float dx=(1-k0)*W*.7f;
            UiGuild.Fill(new Rect(L.panel.x+dx,L.panel.y,L.panel.width,L.panel.height),UiGuild.A(Color.black,.9f));
            UiGuild.Fill(new Rect(L.panel.x+dx,L.panel.y,L.stripe,L.panel.height),GameOverCutaway.Lapis);
        }
        float k1=GameOverCutaway.Slam(ts-.03f);
        if(k1>=0)
        {
            float lh=UiGuild.LineHeight(L.summarySize),dx=(1-k1)*W*.6f;
            for(int i=0;i<L.summaryLines.Count;i++)UiGuild.Text(L.summary.x+dx,L.summary.y+i*lh,L.summaryLines[i],L.summarySize,UiGuild.Bone,true);
        }
        float k2=GameOverCutaway.Slam(ts-.08f);
        if(k2>=0)
        {
            float lh=UiGuild.LineHeight(L.noteSize),dx=(1-k2)*W*.6f;
            for(int i=0;i<L.noteLines.Count;i++)UiGuild.Text(L.note.x+dx,L.note.y+i*lh,L.noteLines[i],L.noteSize,UiGuild.Silver);
        }
        bool ready=ts>=1.2f;
        // Mouse: hovering a choice focuses it (only when the pointer moves, so the keys keep their choice).
        if(!UiGuild.Offscreen && Event.current!=null && Event.current.type==EventType.MouseMove)
        {
            var m=Event.current.mousePosition;
            if(L.Drawn(L.start).Contains(m))focus=0;else if(L.Drawn(L.quit).Contains(m))focus=1;
        }
        float k3=GameOverCutaway.Slam(ts-.16f),k4=GameOverCutaway.Slam(ts-.22f);
        if(k3>=0)GameOverCutaway.Plate(new Rect(L.start.x+(1-k3)*W*.6f,L.start.y,L.start.width,L.start.height),focus==0,ready,GameOverCutaway.StartLabel,L.buttonSize);
        if(k4>=0)GameOverCutaway.Plate(new Rect(L.quit.x+(1-k4)*W*.6f,L.quit.y,L.quit.width,L.quit.height),focus==1,ready,GameOverCutaway.QuitLabel,L.buttonSize);
        if(GameOverCutaway.Slam(ts-.3f)>=0)UiGuild.Text(L.hint.x,L.hint.y,GameOverCutaway.Hint,L.hintSize,UiGuild.A(UiGuild.Silver,ready?.75f:.35f));
        if(!UiGuild.Offscreen && ready)
        {
            if(GUI.Button(L.Drawn(L.start),GUIContent.none,GUIStyle.none)){focus=0;Choose();}
            if(GUI.Button(L.Drawn(L.quit),GUIContent.none,GUIStyle.none)){focus=1;Choose();}
        }
    }
    // The focused choice: 0 start over (the default), 1 quit. Keys and mouse share it.
    int focus;
    public static int Focus=>live?live.focus:-1;
    void Choose()
    {
        Sound("GoTick",.4f);
        if(focus==0)StartOver();else Application.Quit();
    }
    void SkipHint(float W,float H,float u)
    {
        if(!SkipAllowed)return;
        float size=Mathf.Round(18*u);
        UiGuild.Text(W-28*u,H-44*u,"Enter  skip",size,UiGuild.A(UiGuild.Silver,.7f),false,1);
    }
}
