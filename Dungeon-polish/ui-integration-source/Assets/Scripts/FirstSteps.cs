using UnityEngine;
using UnityEngine.SceneManagement;

// RR-004: a new character's first minutes. On the first arrival at camp with no starting kit chosen, the setup runs:
// the mirror (appearance), then the starting kits (the presets, which only suggest), then the Starting Armory. After
// that one line at the top of the screen names the next step of the first loop: choose a kit, set out from the
// expedition table, carve and loot in Kista, extract, turn in at the guild. It hides after the first turn-in and can
// be turned off in Settings (Accessibility). Progress is kept beside the character.
public sealed class FirstSteps : MonoBehaviour
{
    public enum Stage{Kit,Armory,SetOut,Carve,Extract,Guild,Done}
    static string Key=>CharacterSkills.StorageKey+".FirstSteps";
    public static Stage Reached {get=>(Stage)PlayerPrefs.GetInt(Key,0);private set{if(value<=Reached)return;PlayerPrefs.SetInt(Key,(int)value);PlayerPrefs.Save();}}
    public static void Reset(){PlayerPrefs.DeleteKey(Key);setupDone=false;}
    // Test runs skip the automatic setup unless a trial asks for it.
    public static bool ForceSetup;
    static bool setupDone;
    static FirstSteps live;
    int pickedAtEntry=-1;bool mirrorShown;
    GUIStyle line,small;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if(live)return;
        var go=new GameObject("First steps");DontDestroyOnLoad(go);live=go.AddComponent<FirstSteps>();
        SceneManager.sceneLoaded+=(s,m)=>Arrived(s.name);
        Carvable.CarvedOne+=(c,d,l)=>{if(Reached>=Stage.SetOut)Reached=Stage.Extract;};
        Arrived(SceneManager.GetActiveScene().name);
    }
    static void Arrived(string scene)
    {
        if(DungeonParty.Guest)return;
        if(scene=="DungeonScene" && Reached>=Stage.SetOut){Reached=Stage.Carve;if(live)live.pickedAtEntry=-1;}
        else if((scene=="CampScene" || scene=="GuildScene") && Reached>=Stage.Carve && Reached<Stage.Guild)Reached=Stage.Guild;
    }
    // RunManager.CommitGuildTurnIn: the first loop is complete.
    public static void TurnedIn(){if(Reached>=Stage.SetOut)Reached=Stage.Done;}
    // What the line says now, or "" when nothing is shown.
    public static string Objective()
    {
        if(!GameSettings.Objectives || DungeonParty.Guest || SceneManager.GetActiveScene().name==TitleScreen.SceneName)return "";
        if(CharacterSkills.Preset==StartingPreset.None)return "Choose a starting kit: press K";
        if(StartingArmory.Enabled && !StartingArmory.Claimed)return "Pick your gear in the Starting Armory: press K";
        if(Reached<Stage.SetOut)
        {
            // A character who already has a campaign behind them (made before this line existed) is not walked through it.
            bool veteran=PlayerPrefs.GetInt(GuildStanding.StorageKey+".Reputation",0)>0 || RunManager.Instance && RunManager.Instance.cycleNumber>1;
            Reached=veteran?Stage.Done:Stage.SetOut;
            if(veteran)return "";
        }
        string scene=SceneManager.GetActiveScene().name;
        return Reached switch
        {
            Stage.SetOut=>"Go to the expedition table and set out for Kista",
            Stage.Carve=>"Fell a creature, carve it (E) and take what you find",
            Stage.Extract=>scene=="DungeonScene"?"Find the way out and extract to camp":"Set out again, or bring your finds to the guild",
            Stage.Guild=>scene=="GuildScene"?"Turn in your finds at the guild counter":RunManager.Instance && RunManager.Instance.currentDay<=1?"Rest, then go to the guild tomorrow to turn in your finds":"Go to the guild and turn in your finds",
            _=>""
        };
    }
    public static bool Showing=>Objective()!="";
    // RR-004: the controls the next step needs, under the objective, so a new player never has to open the controls list.
    public static string Hint()
    {
        string text=Objective();
        if(text=="")return "";
        if(text.EndsWith("press K"))return "K opens Skills & Magic. Its Controls tab lists every key.";
        string scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        string dodge=CombatTuning.Live?CombatTuning.Live.dodgeKey switch{KeyCode.LeftAlt=>"Left Alt",KeyCode.Space=>"Space",var k=>k.ToString()}:"Left Alt";
        return Reached switch
        {
            Stage.SetOut=>"W A S D to move, Left Shift to sprint. Look at the expedition table and click Plan expedition.",
            Stage.Carve=>$"Left mouse attacks, right mouse guards, {dodge} dodges. Press E on a fallen creature to carve it; F picks things up.",
            Stage.Extract=>scene=="DungeonScene"?"Walk back out the way you came. At the caravan, look at Return to Camp and click.":"I opens your pack.",
            _=>""
        };
    }
    void Update()
    {
        if(DungeonParty.Guest)return;
        string scene=SceneManager.GetActiveScene().name;
        // In the dungeon, picking anything up counts as looting.
        if(scene=="DungeonScene" && Reached==Stage.Carve)
        {
            var bag=DungeonParty.Local<Inventory>();
            if(bag){if(pickedAtEntry<0)pickedAtEntry=bag.items.Count;else if(bag.items.Count>pickedAtEntry)Reached=Stage.Extract;}
        }
        if(scene=="CampScene" && !setupDone && Time.timeSinceLevelLoad>1.5f && CharacterSkills.Preset==StartingPreset.None && (ForceSetup || !TitleScreen.Harness()))Setup();
    }
    // Appearance first, then the kits and the Armory in the Skills menu (one after the other, as each closes).
    void Setup()
    {
        var skills=DungeonParty.Local<SkillsPanel>();
        if(!skills)return;
        var mirror=AppearanceMirror.Live;
        if(!mirrorShown && mirror){if(mirror.IsOpen){mirrorShown=true;return;}if(mirror.Open()){mirrorShown=true;return;}}
        if(mirror && mirror.IsOpen)return;
        mirrorShown=true;
        if(!skills.IsOpen && skills.OpenAt(0))setupDone=true;
    }
    void OnGUI()
    {
        if(GuildTravel.Active || GuildHud.Showing && GuildHud.Live.Said!="")return;
        string text=Objective();
        if(text=="")return;
        var me=DungeonParty.Local<CombatController>();
        if(me && me.MenuOpen)return;
        if(SettingsMenu.Live && SettingsMenu.Live.Open || DeathScreen.Showing)return;
        float s=GameSettings.Scale;
        line??=new GUIStyle(GUI.skin.box){fontSize=15,alignment=TextAnchor.MiddleCenter,wordWrap=false,normal={textColor=new Color(.98f,.86f,.6f)}};
        line.fontSize=Mathf.RoundToInt(15*s);
        float w=line.CalcSize(new GUIContent(text)).x+40;
        var goal=new Rect(Screen.width*.5f-w*.5f,Screen.height*.085f,w,28*s);
        UiGuild.Field(goal,.62f*s,.92f);
        UiGuild.Draw(new Rect(goal.x+8,goal.center.y-4,8,8),"diamond_solid",UiGuild.Sun);
        GUI.Label(goal,text,line);
        string hint=Hint();
        if(hint=="")return;
        small??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,wordWrap=false,normal={textColor=new Color(.9f,.88f,.82f)}};
        small.fontSize=Mathf.RoundToInt(13*s);
        float hw=small.CalcSize(new GUIContent(hint)).x+24;
        var shade=GUI.color;GUI.color=new Color(0,0,0,.55f);
        GUI.DrawTexture(new Rect(Screen.width*.5f-hw*.5f,Screen.height*.085f+29*s,hw,22*s),Texture2D.whiteTexture);
        GUI.color=shade;
        GUI.Label(new Rect(Screen.width*.5f-hw*.5f,Screen.height*.085f+29*s,hw,22*s),hint,small);
    }
}
