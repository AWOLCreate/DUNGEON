using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

// The travel command is validated by its caller. This component owns only the loading cover and arrival caption.
public sealed class LoadingVeil:MonoBehaviour
{
    static LoadingVeil live;
    bool covering;
    string destination="",place="",from="";
    float reveal=-1,caption=-1,waiting;
    public const float Fade=.65f;
    public static bool Busy=>live && live.covering;
    public static bool Showing=>live && (live.covering || live.reveal>=0 && live.reveal<Fade);
    public static bool ArrivalShowing=>live && live.caption>=0 && live.caption<3;
    public static string Destination=>live?live.destination:"";
    static bool Quiet=>Application.isBatchMode || TitleScreen.Harness() && !Application.isEditor;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if(live)return;
        live=new GameObject("Loading veil").AddComponent<LoadingVeil>();
        DontDestroyOnLoad(live);
        SceneManager.sceneLoaded+=Loaded;
    }
    static void Loaded(Scene scene,LoadSceneMode mode)
    {
        if(mode==LoadSceneMode.Single && live)live.Arrive(scene.name);
    }
    void OnDestroy(){if(live==this){SceneManager.sceneLoaded-=Loaded;live=null;}}
    public static void Load(string scene)
    {
        if(Quiet || !live){SceneManager.LoadScene(scene);return;}
        if(live.covering)return;
        live.StartCoroutine(live.Cover(scene));
    }
    IEnumerator Cover(string scene)
    {
        covering=true;caption=-1;reveal=-1;
        from=Name(SceneManager.GetActiveScene().name);
        destination=scene;place=Name(scene);
        // Let the veil render before scene generation blocks the main thread.
        yield return null;
        yield return new WaitForEndOfFrame();
        try{SceneManager.LoadScene(scene);}
        finally{if(covering){covering=false;reveal=0;}}
    }
    void Arrive(string scene)
    {
        covering=false;destination=scene;place=Name(scene);
        if(Quiet || scene==TitleScreen.SceneName){reveal=-1;caption=-1;return;}
        reveal=0;caption=-1;waiting=0;
    }
    void Update()
    {
        if(reveal<0 || covering)return;
        // A scene hitch must not consume the visual transition before it can render.
        float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
        if(reveal<Fade)
        {
            if(!DungeonParty.Local<Health>())
            {
                waiting+=dt;
                if(waiting<12)return;
            }
            reveal+=dt;
            if(reveal>=Fade)caption=0;
            return;
        }
        if(caption<0)return;
        if(GuildTravel.Active || ExpeditionJournal.Open || DeathScreen.Showing){caption=3;return;}
        if(SettingsMenu.Live && SettingsMenu.Live.Open)return;
        var keyboard=Keyboard.current;
        var pad=Gamepad.current;
        if(GameKeys.Pressed(keyboard?.backspaceKey) || GameKeys.Pressed(pad?.selectButton))caption=3;
        else caption+=dt;
    }
    static string Name(string scene)=>scene switch
    {
        "CampScene"=>"The Camp",
        "GuildScene"=>"The Guild Hall",
        "DungeonScene"=>DestinationDefinition.Active?DestinationDefinition.Active.title:"The Dungeon",
        _=>""
    };
    string Detail()
    {
        var run=RunManager.Instance;
        if(!run)return "";
        if(destination=="DungeonScene")return $"EXPEDITION    /    Day {run.currentDay} of {run.maxDays}";
        if(destination=="GuildScene")return $"GUILD    /    Contract {run.cycleNumber}    /    Turn in your finds";
        return $"CAMP    /    Contract {run.cycleNumber}    /    Day {run.currentDay} of {run.maxDays}";
    }
    void OnGUI()
    {
        if(Event.current.type!=EventType.Repaint)return;
        float u=Mathf.Min(Screen.width/1440f,Screen.height/900f);
        float mid=Screen.width*.5f;
        float keep=UiGuild.Alpha;
        GUI.depth=-1000;
        try
        {
            if(Showing)
            {
                float a=covering?1:UiGuild.ReducedMotion?1:1-Mathf.Clamp01(reveal/Fade);
                UiGuild.Alpha=keep*a;
                UiGuild.Fill(new Rect(0,0,Screen.width,Screen.height),UiGuild.Ink);
                if(place=="")return;
                float y=Screen.height*.5f;
                UiGuild.Draw(new Rect(mid-160*u,y-44*u,275*u,52*u),"slash",UiGuild.Lapis);
                UiGuild.Text(mid,y-66*u,place,46*u,UiGuild.Bone,true,0);
                UiGuild.Rule(mid-148*u,y+6*u,296*u,u,UiGuild.Sun);
                UiGuild.Text(mid,y+29*u,covering?"Traveling from "+from:"Arriving",20*u,UiGuild.Silver,false,0);
                UiGuild.Text(mid,y+61*u,Detail(),17*u,UiGuild.Bone,false,0);
            }
            else if(ArrivalShowing && place!="" && !GuildTravel.Active && !ExpeditionJournal.Open && !DeathScreen.Showing)
            {
                var owner=DungeonParty.Local<CombatController>();
                if(owner && owner.MenuOpen || SettingsMenu.Live && SettingsMenu.Live.Open)return;
                UiGuild.Alpha=keep*(UiGuild.ReducedMotion?1:Mathf.Clamp01(caption/.2f)*Mathf.Clamp01((3-caption)/.35f));
                float width=Mathf.Min(620*u,Screen.width-40*u),y=Screen.height*.16f;
                UiGuild.Field(new Rect(mid-width*.5f,y,width,112*u),u,.94f);
                UiGuild.Draw(new Rect(mid-150*u,y+12*u,255*u,33*u),"slash",UiGuild.Lapis);
                UiGuild.Text(mid,y+9*u,UiGuild.Fit(place,32*u,true,width-36*u),32*u,UiGuild.Bone,true,0);
                UiGuild.Rule(mid-width*.4f,y+54*u,width*.8f,.65f*u,UiGuild.Sun);
                UiGuild.Text(mid,y+66*u,UiGuild.Fit(Detail(),18*u,false,width-34*u),18*u,UiGuild.Bone,false,0);
                UiGuild.Text(mid,y+91*u,"Backspace / View   Skip",12*u,UiGuild.Silver,false,0);
            }
        }
        finally{UiGuild.Alpha=keep;}
    }
}
