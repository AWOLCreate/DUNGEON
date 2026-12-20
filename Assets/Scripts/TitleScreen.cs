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
    bool confirming;GUIStyle title,body,button,note;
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
        Time.timeScale=1;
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
    void OnGUI()
    {
        if(SettingsMenu.Live && SettingsMenu.Live.Open)return;
        float s=Screen.height/1080f;
        GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
        float w=Screen.width/s;
        title??=new GUIStyle(GUI.skin.label){fontSize=96,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,normal={textColor=new Color(.86f,.78f,.6f)}};
        body??=new GUIStyle(GUI.skin.label){fontSize=22,wordWrap=true,alignment=TextAnchor.MiddleCenter,normal={textColor=new Color(.85f,.84f,.8f)}};
        note??=new GUIStyle(body){fontSize=18,normal={textColor=new Color(.95f,.6f,.45f)}};
        button??=new GUIStyle(GUI.skin.button){fontSize=26};
        GUI.Label(new Rect(0,220,w,130),Application.productName,title);
        float x=w*.5f-170,y=470;
        if(confirming)
        {
            GUI.Label(new Rect(w*.5f-360,y-20,720,80),"Start a new game? Your current character and campaign will be replaced. The old save is kept beside the new one, not deleted.",body);
            if(GUI.Button(new Rect(x,y+80,340,56),"Start new game",button)){confirming=false;NewGame();}
            if(GUI.Button(new Rect(x,y+150,340,56),"Back",button))confirming=false;
        }
        else
        {
            bool save=HasSave;
            if(save && GUI.Button(new Rect(x,y,340,56),"Continue",button))Continue();
            if(save)y+=70;
            if(GUI.Button(new Rect(x,y,340,56),"New Game",button)){if(save)confirming=true;else NewGame();}
            if(GUI.Button(new Rect(x,y+70,340,56),"Settings",button) && SettingsMenu.Live)SettingsMenu.Live.Show(true);
            if(GUI.Button(new Rect(x,y+140,340,56),"Quit",button))Application.Quit();
            if(SaveProblem!="")GUI.Label(new Rect(w*.5f-420,y+230,840,60),SaveProblem,note);
        }
        GUI.Label(new Rect(w-260,1080-44,240,30),"V"+Application.version,new GUIStyle(body){fontSize=14,alignment=TextAnchor.MiddleRight});
        GUI.matrix=Matrix4x4.identity;
    }
}
