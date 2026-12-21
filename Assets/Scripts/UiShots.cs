using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

// UI overhaul evidence (dungeon-ui-art-director). Inert unless a DEVELOPMENT build is started with
//   Dungeon.exe -uishots <folder> [-uiScript baseline|inventory] [-uiSeed 3]
// OnGUI and uGUI are not drawn in the editor's batch mode, so the interface is photographed in a real player: the same
// fixed Kista seed, the same hour and the same pose half way up a staircase for every capture, so before and after can be
// laid side by side. It never saves (SaveVault off) and plays on the sandbox character; the build has its own product
// name (UiCheck.Build), so the person's save is never opened for writing.
public sealed partial class UiShots : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(!Debug.isDebugBuild || Application.isEditor)return;
        var args=Environment.GetCommandLineArgs();
        int at=Array.IndexOf(args,"-uishots");
        if(at<0 || at+1>=args.Length)return;
        var o=new GameObject("UI shots");DontDestroyOnLoad(o);
        var s=o.AddComponent<UiShots>();s.folder=args[at+1];
        int k=Array.IndexOf(args,"-uiScript");if(k>=0 && k+1<args.Length)s.script=args[k+1];
        k=Array.IndexOf(args,"-uiSeed");if(k>=0 && k+1<args.Length)int.TryParse(args[k+1],out s.seed);
    }
    string folder,script="baseline";int seed=3,errors;
    void OnEnable()=>Application.logMessageReceived+=Heard;
    void OnDisable()=>Application.logMessageReceived-=Heard;
    void Update(){Debug.developerConsoleVisible=false;}
    void Heard(string text,string stack,LogType type){if(type==LogType.Error || type==LogType.Exception)errors++;}
    void Line(string s){Debug.Log("UISHOTS "+s);File.AppendAllText(Path.Combine(folder,"UiShots-"+script+".txt"),s+"\n");}
    PlayerAttack Me=>DungeonParty.Local<PlayerAttack>();
    // Pointer events for the pack, delivered inside a real OnGUI pass exactly as the panel's own pass would receive them
    // (the person's mouse is never moved). They prove the press, drag and release code, not the operating system's delivery.
    readonly System.Collections.Generic.Queue<(EventType type,Vector2 at,int button)> fake=new();
    void Mouse(EventType type,Vector2 at,int button=0)=>fake.Enqueue((type,at,button));
    void OnGUI()
    {
        if(fake.Count==0 || Event.current.type!=EventType.Repaint)return;
        var me=Me;var pack=me?me.GetComponent<InventoryPanel>():null;
        var real=Event.current;
        try
        {
            while(fake.Count>0)
            {
                var (type,at,button)=fake.Dequeue();
                // A made event does not keep a position of its own in the player (it reads 0,0): the pointer is staged with it.
                var ev=new Event(real){type=type,button=button};Event.current=ev;UiGuild.StagePointer(at);
                if(pack && pack.IsOpen)pack.Paint(Screen.width,Screen.height);
                Line($"  pointer {type} at {at.x:0},{at.y:0}: selected {(pack?pack.Selected:-1)} dragging {(pack && pack.Dragging)} moving {(pack && pack.Moving)}");
            }
        }
        finally{Event.current=real;UiGuild.StagePointer(null);}
    }
    IEnumerator Press(Vector2 down,Vector2 up,bool drag=false)
    {
        Mouse(EventType.MouseDown,down);yield return null;yield return null;
        if(drag){for(int i=1;i<=4;i++){Mouse(EventType.MouseDrag,Vector2.Lerp(down,up,i/4f));yield return null;}yield return null;}
        Mouse(EventType.MouseUp,up);yield return null;yield return null;
    }
    IEnumerator Shot(string name)
    {
        string path=Path.Combine(folder,name+".png");
        if(File.Exists(path))File.Delete(path);
        yield return new WaitForEndOfFrame();
        var frame=ScreenCapture.CaptureScreenshotAsTexture();
        if(frame)
        {
            var first=frame.GetPixel(0,0);
            bool varied=false;
            for(int y=0;y<frame.height && !varied;y+=Mathf.Max(1,frame.height/16))
                for(int x=0;x<frame.width && !varied;x+=Mathf.Max(1,frame.width/16))
                    varied=frame.GetPixel(x,y)!=first;
            if(!varied)Debug.LogError("Blank capture rejected: "+name);
            File.WriteAllBytes(path,frame.EncodeToPNG());
            Destroy(frame);
        }
        else Debug.LogError("Capture did not return a framebuffer: "+name);
        yield return null;
        Line($"shot {name} {(File.Exists(path)?"saved":"MISSING")} {Screen.width}x{Screen.height}");
    }
    IEnumerator Load(string scene)
    {
        float t0=Time.realtimeSinceStartup;var old=KistaWorld.Live;
        SceneManager.LoadScene(scene);
        yield return null;
        while(old && KistaWorld.Live==old && Time.realtimeSinceStartup<t0+10)yield return null;
        while((SceneManager.GetActiveScene().name!=scene || !Me || scene=="DungeonScene" && (!KistaWorld.Live || KistaWorld.Live.Rooms.Length==0)) && Time.realtimeSinceStartup<t0+120)yield return null;
        yield return new WaitForSecondsRealtime(3);
        Still();
        Line($"scene {scene} ready in {Time.realtimeSinceStartup-t0:0.0} s");
    }
    // The person's mouse must not turn the view during a capture run: the look input is switched off, nothing else.
    void Still()
    {
        var me=Me;if(!me)return;
        var input=me.GetComponent<StarterAssets.StarterAssetsInputs>();
        if(input){input.cursorInputForLook=false;input.look=Vector2.zero;}
    }
    void Pose(Vector3 at,float yaw,float pitch)
    {
        var me=Me;if(!me)return;var cc=me.GetComponent<CharacterController>();
        cc.enabled=false;me.transform.SetPositionAndRotation(at+Vector3.up*.05f,Quaternion.Euler(0,yaw,0));cc.enabled=true;
        var fp=me.GetComponent<StarterAssets.FirstPersonController>();
        if(fp)
        {
            typeof(StarterAssets.FirstPersonController).GetField("_cinemachineTargetPitch",BindingFlags.NonPublic|BindingFlags.Instance)?.SetValue(fp,pitch);
            if(fp.CinemachineCameraTarget)fp.CinemachineCameraTarget.transform.localRotation=Quaternion.Euler(pitch,0,0);
        }
    }
    string View()
    {
        var cam=Camera.main;if(!cam)return "no camera";
        var p=cam.transform.position;var e=cam.transform.eulerAngles;
        return $"pos {p.x:0.000},{p.y:0.000},{p.z:0.000} rot {e.x:0.00},{e.y:0.00},{e.z:0.00} fov {cam.fieldOfView:0.0}";
    }
    // Half way up a staircase of the fixed seed, looking up it. Falls back to the first passage, then the first room.
    bool Staircase(out Vector3 at,out float yaw)
    {
        var w=KistaWorld.Live;at=w.Rooms[0].position;yaw=0;
        var way=w.plan.ways.FirstOrDefault(x=>x.style=="Stairs" && x.steps!=null && x.steps.Length>2)??w.plan.ways.FirstOrDefault(x=>x.steps!=null && x.steps.Length>2);
        if(way==null)return false;
        int mid=way.steps.Length/2;
        var a=w.transform.TransformPoint(way.steps[mid]);var b=w.transform.TransformPoint(way.steps[Mathf.Min(mid+1,way.steps.Length-1)]);var c=w.transform.TransformPoint(way.steps[mid-1]);
        var up=b.y>=c.y?b:c;
        if(UnityEngine.AI.NavMesh.SamplePosition(a,out var hit,3,UnityEngine.AI.NavMesh.AllAreas))a=hit.position;
        var dir=Vector3.ProjectOnPlane(up-a,Vector3.up);
        at=a;yaw=dir.sqrMagnitude>.01f?Quaternion.LookRotation(dir).eulerAngles.y:0;
        Line($"staircase pose: way {way.id} style {way.style} step {mid}/{way.steps.Length} at {a.x:0.0},{a.y:0.0},{a.z:0.0} yaw {yaw:0}");
        return way.style=="Stairs";
    }
    void Quiet()
    {
        // Leave the den hierarchy active so explicit overnight spawns receive Awake.
        foreach(var s in FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))s.enabled=false;
        foreach(var m in MonsterBrain.Living.ToArray())if(m)m.gameObject.SetActive(false);
        // A boulder trap resting at the head of the stair fills the whole view: put aside for the capture pose only.
        int hid=0;foreach(var b in FindObjectsByType<RollingBoulder>(FindObjectsInactive.Include,FindObjectsSortMode.None)){if(b.gameObject.activeSelf)hid++;b.gameObject.SetActive(false);}
        foreach(var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))if(t.name=="Clue boulder" && t.gameObject.activeInHierarchy){t.gameObject.SetActive(false);hid++;}
        Line($"capture pose: {hid} boulder object(s) put aside");
    }
    IEnumerator Dungeon()
    {
        var kista=DestinationDefinition.All().FirstOrDefault(d=>d.id=="kista");
        if(kista && kista.biome && kista.biome.generation)kista.biome.generation.seedOverride=seed;
        DestinationDefinition.Selected=kista;
        yield return Load("DungeonScene");
        var me=Me;var life=me?me.GetComponent<Health>():null;if(life)life.Invulnerable=true;
        Quiet();
        DayClock.SetHour(13);DayClock.Rate=.01f;
        CharacterSkills.UseStore(CharacterSkills.SandboxKey);CharacterSkills.ResetCharacter();
        StartingArmory.Enabled=false;
        CharacterSkills.ChoosePreset(StartingPreset.Knight,me.GetComponent<Inventory>(),out _);
        bool stairs=Staircase(out var at,out float yaw);
        Pose(at,yaw,stairs?-8:0);
        yield return new WaitForSecondsRealtime(2.5f);
        Quiet();Pose(at,yaw,stairs?-8:0);
        yield return new WaitForSecondsRealtime(1);
    }
    IEnumerator Baseline()
    {
        yield return new WaitForSecondsRealtime(6);
        yield return Shot("title");
        yield return Load("CampScene");
        yield return Shot("camp");
        yield return Load("GuildScene");
        yield return Shot("guild");
        yield return Dungeon();
        var me=Me;
        Line("view closed: "+View());
        yield return Shot("corridor_closed");
        var pack=me.GetComponent<InventoryPanel>();
        pack.Toggle();
        yield return new WaitForSecondsRealtime(.8f);
        Line("view open: "+View());
        yield return Shot("corridor_inventory");
        pack.Close();
        yield return new WaitForSecondsRealtime(.5f);
        Line("view closed again: "+View());
        // The combat HUD: one Scavenger in front, some stamina spent, a little damage taken.
        foreach(string id in new[]{"arcane_bolt","healing_light","whirlwind"})CharacterSkills.Learn(id,out _);
        var kind=Resources.Load<MonsterDefinition>("Hunt/Scavenger");
        if(kind && kind.prefab)
        {
            var spot=me.transform.position+me.transform.forward*3f;
            if(UnityEngine.AI.NavMesh.SamplePosition(spot,out var ground,4,UnityEngine.AI.NavMesh.AllAreas))spot=ground.position;
            var foe=Instantiate(kind.prefab,spot,Quaternion.LookRotation(-me.transform.forward));
            yield return new WaitForSecondsRealtime(.6f);
            if(foe && foe.GetComponent<Health>())foe.GetComponent<Health>().TakeDamage(12);
        }
        var life=me.GetComponent<Health>();life.Invulnerable=false;life.TakeDamage(30);life.Invulnerable=true;
        me.GetComponent<CombatController>().SpendStamina(45);
        yield return new WaitForSecondsRealtime(1.2f);
        yield return Shot("corridor_combat");
        CharacterSkills.ResetCharacter();
    }
    IEnumerator Start()
    {
        Directory.CreateDirectory(folder);
        Application.runInBackground=true;
        var captureArgs=Environment.GetCommandLineArgs();
        if(Array.IndexOf(captureArgs,"-uiWaitForWindow")>=0)yield return new WaitForSecondsRealtime(3);
        int widthArg=Array.IndexOf(captureArgs,"-screen-width"),heightArg=Array.IndexOf(captureArgs,"-screen-height");
        if(widthArg>=0 && heightArg>=0 && widthArg+1<captureArgs.Length && heightArg+1<captureArgs.Length &&
           int.TryParse(captureArgs[widthArg+1],out int captureWidth) && int.TryParse(captureArgs[heightArg+1],out int captureHeight))
        {
            if(GameSettings.DisplayMode!=2)GameSettings.DisplayMode=2;
            if(GameSettings.Resolution!=-1)GameSettings.Resolution=-1;
            if(Screen.width!=captureWidth || Screen.height!=captureHeight)
                Screen.SetResolution(captureWidth,captureHeight,FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(.5f);
            if(Screen.width!=captureWidth || Screen.height!=captureHeight)
                Debug.LogError($"Capture resolution refused: requested {captureWidth}x{captureHeight}, actual {Screen.width}x{Screen.height}");
        }
        // Unity's own development console (it opens on any logged error) is not the game's interface.
        Debug.developerConsoleEnabled=false;Debug.developerConsoleVisible=false;
        SaveVault.Enabled=false;NoviceGrace.Enabled=false;
        if(RunManager.Instance)RunManager.Instance.currentDay=1;
        Line($"UiShots script '{script}', seed {seed}, {Screen.width}x{Screen.height}, Unity {Application.unityVersion}, development {Debug.isDebugBuild}, product {Application.productName}");
        if(script=="baseline")yield return Baseline();
        else yield return Scripted();
        Line($"errors and exceptions logged: {errors}");
        Line("UISHOTS done");
        yield return new WaitForSecondsRealtime(.5f);
        Application.Quit(errors>0?1:0);
    }
}
