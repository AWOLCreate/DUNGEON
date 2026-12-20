using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// RR-002: the game opens on a title screen (TitleScene, first in the build list) instead of dropping into camp.
// Continue (only when a save exists), New Game (asks before replacing a save; the old file is set aside, never deleted),
// Settings (the Escape settings panel), Quit. A save that could not be read says so here. The test harnesses
// (-smoke, -perf, -hudshot, -destination, batch mode) skip the title and go straight to camp, as before.
public sealed class TitleScreen : MonoBehaviour
{
    public const string SceneName="TitleScene",FirstScene="CampScene";
    static readonly string[] HarnessArgs={"-smoke","-perf","-hudshot","-destination"};
    public static bool HasSave=>File.Exists(SaveVault.MainPath) || File.Exists(SaveVault.BackupPath);
    public static string SaveProblem=>SaveVault.Recovered>0?"Your save was damaged, so the backup copy was loaded. The damaged file was kept beside it."
        :SaveVault.Quarantined>0?"Your save could not be read and was set aside (not deleted). Starting without it.":"";
    // Set by the last New Game: where the replaced save went.
    public static string SetAsideTo {get;private set;}="";
    bool confirming,leaving,save;
    int focus;
    Vector2 lastPointer;
    static readonly string[] Fresh={"New Game","Settings","Quit"},Resume={"Continue","New Game","Settings","Quit"},Replace={"Back","Start new game"};
    string[] Choices=>confirming?Replace:save?Resume:Fresh;
    void OnEnable()=>save=HasSave;
    public static bool Harness()
    {
        if(Application.isBatchMode)return true;
        var args=Environment.GetCommandLineArgs();
        if(!Debug.isDebugBuild)return false; // a release build has no test harnesses (RR-003)
        foreach(var a in HarnessArgs)if(Array.IndexOf(args,a)>=0)return true;
        return false;
    }
    void Start()
    {
        Time.timeScale=1;save=HasSave;
        if(Harness() && !Application.isEditor){SceneManager.LoadScene(FirstScene);return;}
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }
    // Through the loading veil (LoadingVeil.cs, phase-x, visual only): the veil shows before the load freezes the frame.
    // An expedition left in the middle is taken up again underground (ExpeditionSave); otherwise the camp.
    public static void Continue()=>LoadingVeil.Load(ExpeditionSave.Scene(FirstScene));
    public static void NewGame()
    {
        SetAside();
        // Every store the save carries, then each store's cached copy. Settings, key bindings and audio levels stay.
        foreach(var (key,_) in SaveVault.Stores())PlayerPrefs.DeleteKey(key);
        CharacterSkills.ResetCharacter();ThiefLedger.Reset();StartingArmory.Forget();
        GuildStanding.ResetStanding();GuildContracts.Forget();CaravanWorks.ResetCaravan();
        CampWorks.ResetCamp();CampWorks.Reload();BossVariants.Records.Forget();ExpeditionJournal.ResetJournal();
        ExpeditionModifiers.ForgetDiscoveries();Appearance.ResetAppearance();FirstSteps.Reset();
        PlayerPrefs.Save();
        // The campaign starts over from the camp scene's own RunManager, as on a first install.
        var rm=FindAnyObjectByType<RunManager>();
        if(rm)DestroyImmediate(rm.gameObject);
        Continue();
    }
    static void SetAside()
    {
        SetAsideTo="";
        string stamp=DateTime.Now.ToString("yyyyMMdd-HHmmss");
        foreach(var path in new[]{SaveVault.MainPath,SaveVault.BackupPath})
        {
            if(!File.Exists(path))continue;
            try{string aside=path+".replaced-"+stamp;File.Move(path,aside);if(SetAsideTo=="")SetAsideTo=aside;}
            catch(Exception e){Debug.LogWarning("Title: could not set aside "+path+": "+e.Message);}
        }
    }
    void Choose(string action)
    {
        if(leaving)return;
        AudioCuePlayer.UI("Select");
        focus=0;
        switch(action)
        {
            case "Continue": leaving=true;Continue();break;
            case "Back": confirming=false;break;
            case "New Game" when HasSave: confirming=true;break;
            case "New Game": case "Start new game": leaving=true;NewGame();break;
            case "Settings": if(SettingsMenu.Live)SettingsMenu.Live.Show(true);break;
            case "Quit": Application.Quit();break;
        }
    }
    void Update()
    {
        if(leaving || GameKeys.Blocked)return;
        var pad=UnityEngine.InputSystem.Gamepad.current;
        var kb=UnityEngine.InputSystem.Keyboard.current;
        bool Press(UnityEngine.InputSystem.Controls.ButtonControl b)=>GameKeys.Pressed(b);
        int dir=Press(kb?.downArrowKey)||Press(pad?.dpad.down)?1:Press(kb?.upArrowKey)||Press(pad?.dpad.up)?-1:0;
        if(dir!=0){focus=(focus+dir+Choices.Length)%Choices.Length;AudioCuePlayer.UI("Hover",.075f);}
        if(confirming && Press(pad?.buttonEast))Choose("Back");
        else if(Press(kb?.enterKey)||Press(kb?.numpadEnterKey)||Press(pad?.buttonSouth))Choose(Choices[focus]);
    }
    void OnGUI()
    {
        if(leaving || SettingsMenu.Live && SettingsMenu.Live.Open)return;
        GUI.depth=0;
        float u=Mathf.Min(Screen.height/900f,Screen.width/1440f);
        float x=88*u,y=Screen.height*.5f-255*u;
        float size=Mathf.Min(100*u,540*u/UiGuild.Width("DUNGEON",100,true)*100);
        UiGuild.Draw(new Rect(x-30*u,y+65*u,350*u,68*u),"slash",UiGuild.Lapis);
        UiGuild.TextOverWorld(x,y,"DUNGEON",size,UiGuild.Bone,true);
        UiGuild.Rule(x,y+135*u,430*u,u,UiGuild.Sun);
        y+=173*u;
        if(confirming)
        {
            UiGuild.Block(new Rect(x,y,490*u,130*u),"Replace your character and campaign? Your previous save will be kept as a separate file.",24*u,UiGuild.Bone);
            y+=116*u;
        }
        var choices=Choices;
        bool moved=Event.current.type==EventType.Repaint && lastPointer!=Event.current.mousePosition;
        if(moved)lastPointer=Event.current.mousePosition;
        for(int i=0;i<choices.Length;i++,y+=75*u)
        {
            var r=new Rect(x,y,350*u,60*u);
            if(moved && r.Contains(Event.current.mousePosition))focus=i;
            bool active=i==focus;
            if(active)UiGuild.Pennant(r,u);
            UiGuild.Draw(new Rect(x+9*u,y+21*u,18*u,18*u),active?"diamond_solid":"diamond",active?UiGuild.Ink:UiGuild.Sun);
            UiGuild.Text(x+42*u,y+8*u,choices[i],34*u,active?UiGuild.Ink:UiGuild.Bone,true);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none)){Choose(choices[i]);return;}
        }
        if(!confirming && SaveProblem!="")UiGuild.Block(new Rect(x,y,510*u,140*u),SaveProblem,21*u,UiGuild.Bone);
        UiGuild.TextOverWorld(x,Screen.height-50*u,"V"+Application.version,17*u,UiGuild.Silver);
    }
}
