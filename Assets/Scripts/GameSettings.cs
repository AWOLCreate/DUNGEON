using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;
using System.Linq;

// Phase X sections 185-186: settings that change the game, saved per machine (not per campaign).
// Escape opens them when no other menu is open. Every option does something:
//   Graphics      resolution, display mode, frame-rate limit, vertical sync, texture quality, shadow quality, render
//                 scale, lighting quality (lights per object), anti-aliasing.
//   Audio         master, combat, creatures, world and ambience, interface (the existing mixer buses).
//   Controls      mouse and controller look sensitivity (ability keys are rebound in the Skills panel).
//   Accessibility hit-stop on or off, captions for warning sounds (what and from which side), larger interface text
//                 on the panels that draw through GameSettings.Scale.
// The camera stays stable whatever is chosen (no shake or bob is added anywhere).
public static class GameSettings
{
    public static string StorageKey="Dungeon.Settings";
    // RR-010: settings are read every frame (look speed, brightness, captions): values are cached so reading them makes
    // no garbage. Writing goes through SetI/SetF; ResetAll and a change of StorageKey drop the cache.
    static readonly System.Collections.Generic.Dictionary<string,int> ints=new();
    static readonly System.Collections.Generic.Dictionary<string,float> floats=new();
    static string cachedFor;
    static void Fresh(){if(cachedFor!=StorageKey){ints.Clear();floats.Clear();cachedFor=StorageKey;}}
    static int I(string k,int d){Fresh();if(!ints.TryGetValue(k,out int v))ints[k]=v=PlayerPrefs.GetInt(StorageKey+"."+k,d);return v;}
    static float F(string k,float d){Fresh();if(!floats.TryGetValue(k,out float v))floats[k]=v=PlayerPrefs.GetFloat(StorageKey+"."+k,d);return v;}
    static void SetI(string k,int v){Fresh();ints[k]=v;PlayerPrefs.SetInt(StorageKey+"."+k,v);PlayerPrefs.Save();Apply();}
    static void SetF(string k,float v){Fresh();floats[k]=v;PlayerPrefs.SetFloat(StorageKey+"."+k,v);PlayerPrefs.Save();Apply();}
    public static void Forget(){ints.Clear();floats.Clear();}

    public static readonly int[] FrameLimits={30,60,90,120,144,0};
    public static readonly string[] ShadowNames={"Off","Low","Medium","High"};
    public static readonly string[] TextureNames={"Full","Half","Quarter"};
    public static readonly string[] LightingNames={"Low","Medium","High"};
    public static readonly int[] AntiAliasing={1,2,4,8};
    public static readonly FullScreenMode[] Modes={FullScreenMode.FullScreenWindow,FullScreenMode.ExclusiveFullScreen,FullScreenMode.Windowed};

    public static int Resolution {get=>I("Resolution",-1);set=>SetI("Resolution",value);}
    public static int DisplayMode {get=>I("Display",0);set=>SetI("Display",Mathf.Clamp(value,0,Modes.Length-1));}
    public static int FrameLimit {get=>I("FrameLimit",1);set=>SetI("FrameLimit",Mathf.Clamp(value,0,FrameLimits.Length-1));}
    public static bool VSync {get=>I("VSync",1)==1;set=>SetI("VSync",value?1:0);}
    public static int Textures {get=>I("Textures",0);set=>SetI("Textures",Mathf.Clamp(value,0,2));}
    public static int Shadows {get=>I("Shadows",2);set=>SetI("Shadows",Mathf.Clamp(value,0,3));}
    public static float RenderScale {get=>F("RenderScale",1);set=>SetF("RenderScale",Mathf.Clamp(value,.5f,1.5f));}
    public static int Lighting {get=>I("Lighting",2);set=>SetI("Lighting",Mathf.Clamp(value,0,2));}
    public static int AA {get=>I("AA",2);set=>SetI("AA",Mathf.Clamp(value,0,AntiAliasing.Length-1));}
    public static float MouseLook {get=>F("Mouse",1);set=>SetF("Mouse",Mathf.Clamp(value,.2f,3));}
    public static float PadLook {get=>F("Pad",1);set=>SetF("Pad",Mathf.Clamp(value,.2f,3));}
    public static bool HitStop {get=>I("HitStop",1)==1;set=>SetI("HitStop",value?1:0);}
    // Atmosphere: bloom, colour grade and vignette from WorldMood. Fog and the day's light stay either way.
    public static bool Atmosphere {get=>I("Atmosphere",1)==1;set=>SetI("Atmosphere",value?1:0);}
    // Brightness: 0 to 1, how dark the deep is (WorldMood.Darkness). Half by default; never bright underground.
    public static float Brightness {get=>F("Brightness",.5f);set=>SetF("Brightness",Mathf.Clamp01(Mathf.Round(value*10)/10f));}
    public static bool Captions {get=>I("Captions",0)==1;set=>SetI("Captions",value?1:0);}
    public static bool Objectives {get=>I("Objectives",1)==1;set=>SetI("Objectives",value?1:0);}
    // Sections 28-29: the low-health crimson edge (0 off .. 1 full), how much of its heartbeat pulse is removed (0 none ..
    // 1 steady), and the heartbeat's own volume (0 silent .. 1). All saved per machine.
    public static float InjuryRed {get=>F("InjuryRed",.8f);set=>SetF("InjuryRed",Mathf.Clamp01(Mathf.Round(value*10)/10f));}
    public static float PulseReduction {get=>F("PulseReduction",0);set=>SetF("PulseReduction",Mathf.Clamp01(Mathf.Round(value*10)/10f));}
    // UI overhaul: menus and marks arrive without travelling (a short fade keeps the same information). Presentation only.
    public static bool ReducedMotion {get=>I("ReducedMotion",0)==1;set=>SetI("ReducedMotion",value?1:0);}
    public static float HeartbeatVolume {get=>F("Heartbeat",.8f);set=>SetF("Heartbeat",Mathf.Clamp01(Mathf.Round(value*20)/20f));}
    // RR-010: Low, Medium and High set shadows, render scale, light count, anti-aliasing and textures together; any other
    // combination shows as Custom. Low is the setting for the proposed minimum machine.
    public static readonly string[] PresetNames={"Low","Medium","High","Custom"};
    static readonly int[,] Presets={{1,1,0,0,75},{2,0,2,2,100},{3,0,2,3,100}}; // Medium is the default set // shadows, textures, lighting, AA, render scale %
    public static int Preset
    {
        get{for(int i=0;i<3;i++)if(Shadows==Presets[i,0] && Textures==Presets[i,1] && Lighting==Presets[i,2] && AA==Presets[i,3] && Mathf.RoundToInt(RenderScale*100)==Presets[i,4])return i;return 3;}
        set{int i=Mathf.Clamp(value,0,2);Fresh();ints["Shadows"]=Presets[i,0];ints["Textures"]=Presets[i,1];ints["Lighting"]=Presets[i,2];ints["AA"]=Presets[i,3];floats["RenderScale"]=Presets[i,4]/100f;
            foreach(var k in new[]{"Shadows","Textures","Lighting","AA"})PlayerPrefs.SetInt(StorageKey+"."+k,ints[k]);PlayerPrefs.SetFloat(StorageKey+".RenderScale",floats["RenderScale"]);PlayerPrefs.Save();Apply();}
    }
    public static float Scale {get=>F("TextScale",1);set=>SetF("TextScale",Mathf.Clamp(value,1,1.6f));}
    // Text drawn straight to the screen (warnings, captions, nameplates) grows with the screen above 1080 lines and with
    // the text size setting, as the canvas HUD already grows with the screen.
    public static float HudScale=>Mathf.Max(1,Screen.height/1080f)*Scale;
    // The Audio page: every bus a player hears on its own, so a level left at zero (by the F9 mix board, an old build or
    // a mistake) is visible and can be raised again. Environment and SFX are not listed; the reset covers them too.
    public static readonly (Bus bus,string label)[] AudioRows={(Bus.Master,"Master"),(Bus.Combat,"Combat"),(Bus.Attacks,"Attacks"),(Bus.Monsters,"Creatures"),(Bus.Voices,"Creature voices"),
        (Bus.World,"World"),(Bus.Ambience,"Ambience"),(Bus.Movement,"Movement (your gear)"),(Bus.Footfalls,"Footfalls"),(Bus.UI,"Interface")};
    public static float DefaultLevel(Bus b)=>b==Bus.Master?.8f:1;
    // Every bus back to its default (Master 80%, the rest 100%), through the cue player so the mixer follows at once.
    public static void ResetAudioLevels(){foreach(Bus b in System.Enum.GetValues(typeof(Bus)))AudioCuePlayer.Level(b,DefaultLevel(b));AudioCuePlayer.MusicLevel=1;}
    public static void ResetAll(){foreach(var k in new[]{"Resolution","Display","FrameLimit","VSync","Textures","Shadows","RenderScale","Lighting","AA","Mouse","Pad","HitStop","Atmosphere","Brightness","Captions","TextScale","InjuryRed","PulseReduction","Heartbeat","ReducedMotion"})PlayerPrefs.DeleteKey(StorageKey+"."+k);PlayerPrefs.DeleteKey(StorageKey+".Objectives");Forget();Apply();}

    // ---- Applying ---------------------------------------------------------------------------------------------------------
    static UniversalRenderPipelineAsset own;
    // The pipeline asset is copied once, so settings never write into the project's own asset.
    public static UniversalRenderPipelineAsset Pipeline
    {
        get
        {
            if(own)return own;
            var source=(QualitySettings.renderPipeline??GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
            if(!source)return null;
            own=Object.Instantiate(source);own.name=source.name+" (settings)";
            QualitySettings.renderPipeline=own;
            return own;
        }
    }
    public static Resolution[] Resolutions=>Screen.resolutions.GroupBy(r=>(r.width,r.height)).Select(g=>g.Last()).ToArray();
    public static void Apply()
    {
        QualitySettings.vSyncCount=VSync?1:0;
        Application.targetFrameRate=VSync?-1:FrameLimits[FrameLimit]==0?-1:FrameLimits[FrameLimit];
        QualitySettings.globalTextureMipmapLimit=Textures;
        var p=Pipeline;
        if(p)
        {
            p.renderScale=RenderScale;
            p.msaaSampleCount=AntiAliasing[AA];
            p.shadowDistance=new[]{0f,25,50,80}[Shadows];
            p.shadowCascadeCount=new[]{1,1,2,4}[Shadows];
            p.maxAdditionalLightsCount=new[]{2,4,8}[Lighting];
            p.additionalLightsShadowmapResolution=ShadowBudget.Atlas[Shadows]; // RR-010: the budget's lights always fit
        }
        if(!Application.isEditor)
        {
            var rs=Resolutions;
            var mode=Modes[DisplayMode];
            if(Resolution>=0 && Resolution<rs.Length)Screen.SetResolution(rs[Resolution].width,rs[Resolution].height,mode);
            // No resolution chosen: the display's own. Unity otherwise reuses the last window size it saved, which can be
            // small (a test run left 1424 x 714), and stretched across the screen that looks blurred.
            else if(!CommandLineSize)
            {
                int w=Display.main.systemWidth,h=Display.main.systemHeight;
                if(w>0 && h>0 && (Screen.width!=w || Screen.height!=h || Screen.fullScreenMode!=mode))Screen.SetResolution(w,h,mode);
            }
            else Screen.fullScreenMode=mode;
        }
        Applied++;
    }
    public static int Applied {get;private set;}
    static bool CommandLineSize=>System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-screen-width")>=0;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        Apply();
        var go=new GameObject("Settings");Object.DontDestroyOnLoad(go);go.AddComponent<SettingsMenu>();
    }
}

public sealed class SettingsMenu:MonoBehaviour
{
    public static SettingsMenu Live {get;private set;}
    public bool Open {get;private set;}
    bool paused;float pausedFrom=1;
    int page;bool menuLastFrame;CombatController owner;CursorLockMode savedLock;bool savedVisible;
    readonly Dictionary<StarterAssets.FirstPersonController,float> baseSpeed=new();
    readonly List<(string text,float until)> captions=new();
    void Awake(){Live=this;AudioCuePlayer.Played+=Heard;}
    void OnDestroy(){AudioCuePlayer.Played-=Heard;}
    void Update()
    {
        var me=DungeonParty.Local<CombatController>();
        bool menu=me && me.MenuOpen;
        var kb=UnityEngine.InputSystem.Keyboard.current;
        if(kb!=null && kb.escapeKey.wasPressedThisFrame)
        {
            if(Open)Show(false);
            else if(!menu && !menuLastFrame)Show(true);
        }
        menuLastFrame=menu && !Open;
        Look();
    }
    public void Show(bool open)
    {
        if(open==Open)return;
        abandonAsked=false;
        if(open)
        {
            owner=DungeonParty.Local<CombatController>();
            if(owner && !owner.TryOpenMenu())return;
            if(owner)owner.MenuOpen=true;
            savedLock=Cursor.lockState;savedVisible=Cursor.visible;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            // The game pauses behind the menu (not for a guest in someone else's session, whose host keeps playing).
            if(!DungeonParty.Guest){pausedFrom=Time.timeScale;Time.timeScale=0;paused=true;}
        }
        else
        {
            if(owner)owner.MenuOpen=false;
            if(paused){Time.timeScale=pausedFrom;paused=false;}
            GameKeys.SettingsClosed();
            Cursor.lockState=savedLock;Cursor.visible=savedVisible;
        }
        Open=open;AudioCuePlayer.UI(open?"PackOpen":"PackClose");
    }
    // Look sensitivity on top of each controller's own speed, by the device in use.
    void Look()
    {
        if(Time.unscaledTime>=nextLook){nextLook=Time.unscaledTime+.5f;controllers=FindObjectsByType<StarterAssets.FirstPersonController>(FindObjectsSortMode.None);}
        foreach(var c in controllers)
        {
            if(!c)continue;
            if(!baseSpeed.TryGetValue(c,out float b))baseSpeed[c]=b=c.RotationSpeed;
            var input=c.GetComponent<UnityEngine.InputSystem.PlayerInput>();
            bool pad=input && input.currentControlScheme!=null && input.currentControlScheme!="KeyboardMouse";
            c.RotationSpeed=b*(pad?GameSettings.PadLook:GameSettings.MouseLook);
        }
    }
    // Save overhaul (spec 9): leaving saves first and leaves only once the save was written and checked. A failed save
    // keeps the player here with a plain message; pressing the button again tries again. Nothing resolves the expedition:
    // it is suspended, and Continue takes it up where it stood.
    public string LeaveProblem {get;private set;}="";
    bool abandonAsked;
    static string AbandonNotice()
    {
        var rm=RunManager.Instance;string lost=rm?rm.DeathLossPreview():"";
        // By the same rules the return to camp applies: a high-stakes expedition also takes the pack.
        var bag=DungeonParty.Local<Inventory>();int carried=0;
        if(bag && DeathRules.carriedLoot==OnDeath.Lost)foreach(var i in bag.items)if(i!=null && !i.equipped)carried+=Mathf.Max(1,i.quantity);
        if(carried>0)lost+=(lost!=""?", ":"")+"your whole pack ("+carried+(carried==1?" item)":" items)");
        return "Abandoning ends this expedition as a fall in the dungeon: you wake at camp and the day is spent"+(lost!=""?". Lost: "+lost:"")+". Press again to confirm.";
    }
    // The Abandon Expedition button: the first press asks (AbandonWarning says what it costs), the second does it.
    public string AbandonWarning=>abandonAsked?AbandonNotice():"";
    public static bool CanAbandon
    {
        get{var run=RunManager.Instance;return UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="DungeonScene" && RunManager.Solo && run && !run.SoloDeathPending && !LoadingVeil.Busy;}
    }
    public bool PressAbandon()
    {
        if(!CanAbandon){abandonAsked=false;return false;}
        if(!abandonAsked){abandonAsked=true;LeaveProblem="";return false;}
        abandonAsked=false;Show(false);
        return RunManager.Instance.AbandonExpedition();
    }
    public bool SaveForLeaving(string why)
    {
        LeaveProblem="";
        if(DungeonParty.Guest || !SaveVault.Enabled)return true;
        SaveVault.Gather();
        if(SaveVault.Save(why))return true;
        LeaveProblem=SaveVault.LastFault==CompanyStore.Fault.Storage?"Could not save: the disk is full. Free some space and try again.":"Could not save. Press the button again to retry.";
        return false;
    }
    public void QuitToTitle()
    {
        if(!SaveForLeaving("save and return to title"))return;
        Show(false);
        SaveVault.Suspend();
        UnityEngine.SceneManagement.SceneManager.LoadScene(TitleScreen.SceneName);
    }
    public void QuitToDesktop()
    {
        bool atTitle=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name==TitleScreen.SceneName;
        if(!atTitle && !SaveForLeaving("save and quit"))return;
        Application.Quit();
    }
    float nextLook;StarterAssets.FirstPersonController[] controllers=new StarterAssets.FirstPersonController[0];
    public float Speed(StarterAssets.FirstPersonController c)=>c.RotationSpeed;
    // Captions: warnings and creature sounds near the party, with the side they come from.
    public IReadOnlyList<(string text,float until)> Captions=>captions;
    void Heard(string key,Bus bus,AudioSource source)
    {
        if(!GameSettings.Captions || !source)return;
        string word=SoundCaptions.Describe(key,bus);if(word==null)return;
        var cam=Camera.main;if(!cam)return;
        Vector3 to=source.transform.position-cam.transform.position;
        if(to.sqrMagnitude>30*30)return;
        float side=Vector3.Dot(cam.transform.right,to.normalized),ahead=Vector3.Dot(cam.transform.forward,to.normalized);
        string where=to.sqrMagnitude<9?"close":ahead>.7f?"ahead":ahead<-.7f?"behind":side>0?"right":"left";
        string text=$"[{word}, {where}]";
        captions.RemoveAll(c=>c.until<Time.unscaledTime || c.text==text);
        captions.Add((text,Time.unscaledTime+2.5f));
        if(captions.Count>4)captions.RemoveAt(0);
    }
    void OnGUI()
    {
        float s=GameSettings.Scale;
        if(GameSettings.Captions && captions.Count>0)
        {
            s=GameSettings.HudScale;
            var st=new GUIStyle(GUI.skin.box){fontSize=Mathf.RoundToInt(16*s),alignment=TextAnchor.MiddleCenter};
            float y=Screen.height-160*s;
            foreach(var c in captions.Where(c=>c.until>Time.unscaledTime)){GUI.Box(new Rect(Screen.width*.5f-180*s,y,360*s,28*s),c.text,st);y-=32*s;}
            s=GameSettings.Scale;
        }
        if(!Open)return;
        DrawMenu(s);
    }
    public int Page {get=>page;set=>page=Mathf.Clamp(value,0,3);}
    // The menu itself, apart from OnGUI so a review trial can draw a page into a picture.
    public void DrawMenu(float s,float screenW=0,float screenH=0)
    {
        s=Mathf.Min(s,(screenW>0?screenW:Screen.width)/652f,(screenH>0?screenH:Screen.height)/616f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
        float w=(screenW>0?screenW:Screen.width)/s,h=(screenH>0?screenH:Screen.height)/s;
        var box=new Rect(w*.5f-310,h*.5f-248,620,540);
        GuildSheet.Header(new Rect(box.x,box.y-44,box.width,box.height+44),"Settings","Esc   Close");
        var head=new GUIStyle(GUI.skin.label){fontSize=18,fontStyle=FontStyle.Bold};
        var body=new GUIStyle(GUI.skin.label){fontSize=14};
        string[] pages={"Graphics","Audio","Controls","Accessibility"};
        for(int i=0;i<pages.Length;i++)if(GuildSheet.Tab(new Rect(box.x+16+i*148,box.y+9,140,32),pages[i],page==i))page=i;
        float y0=box.y+56;var r=new Rect(box.x+24,y0,box.width-48,box.height-150);
        float row=0;
        void Line(string label,string value,System.Action less,System.Action more)
        {
            float y=r.y+row*31;row++;
            GuildSheet.Stripe(new Rect(r.x-6,y-1,r.width+12,29),(int)row);
            GUI.Label(new Rect(r.x,y,220,26),label,body);
            if(GUI.Button(new Rect(r.x+230,y,30,26),"<"))less();
            GUI.Label(new Rect(r.x+266,y,230,26),value,new GUIStyle(body){alignment=TextAnchor.MiddleCenter});
            if(GUI.Button(new Rect(r.x+502,y,30,26),">"))more();
        }
        if(page==0)
        {
            var rs=GameSettings.Resolutions;int ri=GameSettings.Resolution;
            Line("Resolution",ri>=0 && ri<rs.Length?$"{rs[ri].width} x {rs[ri].height}":$"{Screen.width} x {Screen.height} (current)",()=>GameSettings.Resolution=Mathf.Max(-1,ri-1),()=>GameSettings.Resolution=Mathf.Min(rs.Length-1,ri+1));
            Line("Display mode",new[]{"Borderless","Fullscreen","Windowed"}[GameSettings.DisplayMode],()=>GameSettings.DisplayMode--,()=>GameSettings.DisplayMode++);
            Line("Vertical sync",GameSettings.VSync?"On":"Off",()=>GameSettings.VSync=!GameSettings.VSync,()=>GameSettings.VSync=!GameSettings.VSync);
            Line("Frame-rate limit",GameSettings.VSync?"(vertical sync)":GameSettings.FrameLimits[GameSettings.FrameLimit]==0?"Unlimited":GameSettings.FrameLimits[GameSettings.FrameLimit]+" fps",()=>GameSettings.FrameLimit--,()=>GameSettings.FrameLimit++);
            Line("Graphics preset",GameSettings.PresetNames[GameSettings.Preset],()=>GameSettings.Preset=Mathf.Max(0,(GameSettings.Preset==3?2:GameSettings.Preset)-1),()=>GameSettings.Preset=GameSettings.Preset==3?2:GameSettings.Preset+1);
            Line("Texture quality",GameSettings.TextureNames[GameSettings.Textures],()=>GameSettings.Textures++,()=>GameSettings.Textures--);
            Line("Shadow quality",GameSettings.ShadowNames[GameSettings.Shadows],()=>GameSettings.Shadows--,()=>GameSettings.Shadows++);
            Line("Lighting quality",GameSettings.LightingNames[GameSettings.Lighting],()=>GameSettings.Lighting--,()=>GameSettings.Lighting++);
            Line("Render scale",$"{GameSettings.RenderScale:P0}",()=>GameSettings.RenderScale-=.1f,()=>GameSettings.RenderScale+=.1f);
            Line("Anti-aliasing",GameSettings.AntiAliasing[GameSettings.AA]==1?"Off":$"MSAA {GameSettings.AntiAliasing[GameSettings.AA]}x",()=>GameSettings.AA--,()=>GameSettings.AA++);
            Line("Brightness",$"{GameSettings.Brightness:P0}",()=>GameSettings.Brightness-=.1f,()=>GameSettings.Brightness+=.1f);
            Line("Atmosphere effects",GameSettings.Atmosphere?"On":"Off",()=>GameSettings.Atmosphere=!GameSettings.Atmosphere,()=>GameSettings.Atmosphere=!GameSettings.Atmosphere);
        }
        else if(page==1)
        {
            foreach(var (bus,label) in GameSettings.AudioRows)
            {
                var b=bus;float v=AudioCuePlayer.Level(b);
                Line(label,v<=.001f?"0%  (silent)":$"{v:P0}",()=>AudioCuePlayer.Level(b,v-.05f),()=>AudioCuePlayer.Level(b,v+.05f));
            }
            Line("Music (title screen)",$"{AudioCuePlayer.MusicLevel:P0}",()=>AudioCuePlayer.MusicLevel-=.05f,()=>AudioCuePlayer.MusicLevel+=.05f);
            Line("Heartbeat (low health)",$"{GameSettings.HeartbeatVolume:P0}",()=>GameSettings.HeartbeatVolume-=.05f,()=>GameSettings.HeartbeatVolume+=.05f);
            GUI.Label(new Rect(r.x,r.y+row*31+6,r.width,40),"There is no voice chat, so there is no voice-chat volume.",body);
        }
        else if(page==2)
        {
            Line("Mouse look",$"{GameSettings.MouseLook:0.0}x",()=>GameSettings.MouseLook-=.1f,()=>GameSettings.MouseLook+=.1f);
            Line("Controller look",$"{GameSettings.PadLook:0.0}x",()=>GameSettings.PadLook-=.1f,()=>GameSettings.PadLook+=.1f);
            GUI.Label(new Rect(r.x,r.y+row*31+6,r.width,60),$"Every control can be rebound on the Controls tab of the Skills panel ({ControlBindings.Label(ControlAction.Skills)}). The camera stays steady: nothing here adds shake or sway.",new GUIStyle(body){wordWrap=true});
        }
        else
        {
            Line("Hit-stop",GameSettings.HitStop?"On":"Off",()=>GameSettings.HitStop=!GameSettings.HitStop,()=>GameSettings.HitStop=!GameSettings.HitStop);
            Line("Captions for sounds",GameSettings.Captions?"On":"Off",()=>GameSettings.Captions=!GameSettings.Captions,()=>GameSettings.Captions=!GameSettings.Captions);
            Line("First-expedition objective line",GameSettings.Objectives?"On":"Off",()=>GameSettings.Objectives=!GameSettings.Objectives,()=>GameSettings.Objectives=!GameSettings.Objectives);
            Line("Text size",$"{GameSettings.Scale:P0}",()=>GameSettings.Scale-=.1f,()=>GameSettings.Scale+=.1f);
            Line("Low-health red edge",$"{GameSettings.InjuryRed:P0}",()=>GameSettings.InjuryRed-=.1f,()=>GameSettings.InjuryRed+=.1f);
            Line("Heartbeat pulse reduction",$"{GameSettings.PulseReduction:P0}",()=>GameSettings.PulseReduction-=.1f,()=>GameSettings.PulseReduction+=.1f);
            Line("Reduced interface motion",GameSettings.ReducedMotion?"On":"Off",()=>GameSettings.ReducedMotion=!GameSettings.ReducedMotion,()=>GameSettings.ReducedMotion=!GameSettings.ReducedMotion);
        }
        // RR-002: leave the game from here. To the title only when playing alone (a party session has its own way out).
        bool atTitle=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name==TitleScreen.SceneName;
        if(!atTitle && !DungeonParty.Guest && !DungeonParty.Host && GUI.Button(new Rect(box.x+24,box.yMax-84,180,30),"Save & Return to Title"))QuitToTitle();
        if(GUI.Button(new Rect(box.x+214,box.yMax-84,180,30),atTitle||DungeonParty.Guest?"Quit to Desktop":"Save & Quit to Desktop"))QuitToDesktop();
        // Save overhaul: abandon the expedition (solo, in the dungeon). It ends as a fall in the dungeon does, by the same
        // DeathRules, and is written at once; a second press confirms.
        if(CanAbandon)
        {
            if(GUI.Button(new Rect(box.x+404,box.yMax-84,192,30),abandonAsked?"Confirm: Abandon":"Abandon Expedition"))PressAbandon();
        }
        else abandonAsked=false;
        string notice=abandonAsked?AbandonWarning:LeaveProblem;
        if(notice!="")GUI.Label(new Rect(box.x+24,box.yMax-122,box.width-48,36),notice,new GUIStyle(GUI.skin.label){fontSize=13,wordWrap=true,normal={textColor=new Color(1f,.55f,.45f)}});
        if(GUI.Button(new Rect(box.x+24,box.yMax-44,160,30),"Restore defaults"))GameSettings.ResetAll();
        if(page==1 && GUI.Button(new Rect(box.x+194,box.yMax-44,180,30),"Reset audio levels"))GameSettings.ResetAudioLevels();
        if(GUI.Button(new Rect(box.xMax-174,box.yMax-44,150,30),atTitle?"Back":"Resume"))Show(false);
        GUI.matrix=Matrix4x4.identity;
    }
}
