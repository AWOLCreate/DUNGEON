using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// RR-002: the game opens on a title screen (TitleScene, first in the build list) instead of dropping into camp.
// Save overhaul (2026-12-21): companies. Continue (the company played last), New Company (name it; the character,
// preset and starting kit follow at the camp, as before), Load Company (every company with its campaign, day, quota,
// place, playtime and state; resume, rename, delete with a deliberate confirmation), Settings, Quit. Multiplayer is
// started from the camp (the muster), so the title does not offer it. A company that had to be recovered says so.
// The test harnesses (-smoke, -perf, -hudshot, -destination, batch mode) skip the title and go straight to camp.
public sealed class TitleScreen : MonoBehaviour
{
    public const string SceneName="TitleScene",FirstScene="CampScene";
    static readonly string[] HarnessArgs={"-smoke","-perf","-hudshot","-destination"};
    public static bool HasSave=>CompanyStore.List().Any(m=>!m.damaged) || File.Exists(SaveVault.LegacyPath);
    public static string SaveProblem=>SaveVault.RecoveryNote!=""?SaveVault.RecoveryNote:SaveVault.Recovered>0?"Your save was damaged, so the backup copy was loaded. The damaged file was kept beside it."
        :SaveVault.Quarantined>0?"A damaged save file was set aside (not deleted).":"";
    // Kept for older callers: nothing is set aside by New Company any more.
    public static string SetAsideTo {get;private set;}="";
    public static string Problem {get;set;}="";

    enum Page{Main,Name,List,Delete,Rename}
    Page screen;
    bool leaving;
    int focus,row;
    string typed="",note="";
    Vector2 lastPointer;
    List<CompanyStore.CompanyMeta> companies=new();
    CompanyStore.CompanyMeta Picked=>row>=0 && row<companies.Count?companies[row]:null;
    static CompanyStore.CompanyMeta Last
    {
        get
        {
            var all=CompanyStore.List();
            return all.FirstOrDefault(m=>m.id==CompanyStore.Account.lastCompany && !m.damaged)??all.FirstOrDefault(m=>!m.damaged);
        }
    }
    string[] Choices
    {
        get
        {
            switch(screen)
            {
                case Page.Name:return new[]{"Found the company","Back"};
                case Page.Rename:return new[]{"Keep this name","Back"};
                case Page.Delete:return new[]{"Keep it","Delete company"};
                case Page.List:return Picked==null?new[]{"Back"}:Picked.damaged?new[]{"Try again","Delete","Back"}:new[]{"Resume company","Rename","Delete","Back"};
                default:
                    var c=new List<string>();
                    if(Last!=null)c.Add("Continue");
                    c.Add("New Company");
                    if(companies.Count>0)c.Add("Load Company");
                    c.Add("Settings");c.Add("Quit");
                    return c.ToArray();
            }
        }
    }
    void Refresh(){companies=CompanyStore.List();row=Mathf.Clamp(row,0,Mathf.Max(0,companies.Count-1));}
    void OnEnable()=>Refresh();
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
        Time.timeScale=1;Refresh();
        if(Harness() && !Application.isEditor){SceneManager.LoadScene(FirstScene);return;}
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }

    // ---- What the choices do (also called by the trials) ------------------------------------------------------------
    // Through the loading veil (LoadingVeil.cs): an expedition left in the middle is taken up again underground
    // (ExpeditionSave); otherwise the camp.
    public static void Continue()
    {
        // The company in play, or the one played last (a relaunch, or back from the title).
        if(SaveVault.ActiveId=="")
        {
            var last=Last;
            if(last!=null)SaveVault.Activate(last.id);
        }
        LoadingVeil.Load(ExpeditionSave.Scene(FirstScene));
    }
    public static bool Resume(string id)
    {
        if(!SaveVault.Activate(id)){Problem=SaveVault.RecoveryNote!=""?SaveVault.RecoveryNote:"That company could not be loaded.";return false;}
        LoadingVeil.Load(ExpeditionSave.Scene(FirstScene));
        return true;
    }
    // A new company beside the others (nothing is set aside or replaced any more).
    public static void NewGame()=>NewCompany(SaveVault.NextDefaultName(),"");
    public static bool NewCompany(string name,string difficulty)
    {
        SetAsideTo="";Problem="";
        if(!SaveVault.CreateCompany(name,difficulty,out var problem)){Problem=problem;return false;}
        LoadingVeil.Load(FirstScene);
        return true;
    }
    void Go(Page to){screen=to;focus=0;note="";Problem="";Refresh();}
    void Choose(string action)
    {
        if(leaving)return;
        AudioCuePlayer.UI("Select");
        switch(action)
        {
            case "Continue": leaving=true;Continue();break;
            case "New Company": typed=SaveVault.NextDefaultName();Go(Page.Name);break;
            case "Load Company": Go(Page.List);break;
            case "Settings": if(SettingsMenu.Live)SettingsMenu.Live.Show(true);break;
            case "Quit": Application.Quit();break;
            case "Found the company":
                if(NewCompany(typed,"Standard"))leaving=true;else{note=Problem;AudioCuePlayer.UI("Denied");}
                break;
            case "Resume company": case "Try again":
                if(Picked!=null && Resume(Picked.id))leaving=true;else{note=Problem;Refresh();AudioCuePlayer.UI("Denied");}
                break;
            case "Rename": typed=Picked?.name??"";screen=Page.Rename;focus=0;note="";break;
            case "Keep this name":
                {string why="That company is gone.";if(Picked!=null && SaveVault.Rename(Picked.id,typed,out why)){Go(Page.List);}else{note=why;AudioCuePlayer.UI("Denied");}}
                break;
            case "Delete": screen=Page.Delete;focus=0;break;
            case "Keep it": screen=Page.List;focus=0;break;
            case "Delete company":
                if(Picked!=null){SaveVault.DeleteCompany(Picked.id);Go(companies.Count>1?Page.List:Page.Main);}
                break;
            case "Back": Go(screen==Page.Rename || screen==Page.Delete?Page.List:Page.Main);break;
        }
    }
    void Update()
    {
        if(leaving || GameKeys.Blocked)return;
        var pad=UnityEngine.InputSystem.Gamepad.current;
        var kb=UnityEngine.InputSystem.Keyboard.current;
        bool Press(UnityEngine.InputSystem.Controls.ButtonControl b)=>GameKeys.Pressed(b);
        bool typing=screen==Page.Name || screen==Page.Rename;
        int dir=Press(kb?.downArrowKey)||Press(pad?.dpad.down)?1:Press(kb?.upArrowKey)||Press(pad?.dpad.up)?-1:0;
        if(screen==Page.List && dir!=0 && companies.Count>0){row=(row+dir+companies.Count)%companies.Count;focus=0;AudioCuePlayer.UI("Hover",.075f);}
        else if(dir!=0){var c=Choices;focus=(focus+dir+c.Length)%c.Length;AudioCuePlayer.UI("Hover",.075f);}
        int side=Press(kb?.rightArrowKey)||Press(pad?.dpad.right)?1:Press(kb?.leftArrowKey)||Press(pad?.dpad.left)?-1:0;
        if(screen==Page.List && side!=0){var c=Choices;focus=(focus+side+c.Length)%c.Length;AudioCuePlayer.UI("Hover",.075f);}
        if(screen!=Page.Main && (Press(kb?.escapeKey)||Press(pad?.buttonEast))){Choose(screen==Page.Delete?"Keep it":"Back");return;}
        if(Press(kb?.enterKey)||Press(kb?.numpadEnterKey)||(!typing && Press(pad?.buttonSouth)))Choose(Choices[Mathf.Clamp(focus,0,Choices.Length-1)]);
    }

    // ---- Drawing ----------------------------------------------------------------------------------------------------
    static string Playtime(double s){int m=(int)(s/60);return m<60?$"{m}m":$"{m/60}h {m%60:00}m";}
    static string When(string iso)=>DateTime.TryParse(iso,null,System.Globalization.DateTimeStyles.RoundtripKind,out var t)?t.ToLocalTime().ToString("MMM d, HH:mm"):"";
    GUIStyle field;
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
        bool moved=Event.current.type==EventType.Repaint && lastPointer!=Event.current.mousePosition;
        if(moved)lastPointer=Event.current.mousePosition;
        if(screen==Page.List || screen==Page.Delete || screen==Page.Rename){DrawCompanies(u,x,y,moved);return;}
        if(screen==Page.Name)
        {
            UiGuild.Text(x,y,"New Company",34*u,UiGuild.Sun,true);y+=58*u;
            UiGuild.Text(x,y,"Name your company",21*u,UiGuild.Silver);y+=34*u;
            typed=Field(new Rect(x,y,470*u,52*u),typed,u);y+=72*u;
            y+=UiGuild.Block(new Rect(x,y,520*u,120*u),"Difficulty is chosen for each expedition at the camp's expedition table, from Novice up to the tiers the guild has opened to you. Your adventurer, look and starting kit come next, at the camp.",19*u,UiGuild.Silver)+16*u;
        }
        else
        {
            var last=Last;
            if(last!=null)
            {
                UiGuild.Text(x+42*u,y+62*u,$"{last.name.ToUpperInvariant()}   Campaign {last.campaign}, Day {Mathf.Min(last.day,last.days)} of {last.days}",17*u,UiGuild.Silver);
            }
        }
        var choices=Choices;
        for(int i=0;i<choices.Length;i++,y+=75*u)
        {
            if(screen==Page.Main && i==1 && Last!=null)y+=22*u; // room for the Continue line beneath it
            var r=new Rect(x,y,370*u,60*u);
            if(moved && r.Contains(Event.current.mousePosition))focus=i;
            bool active=i==focus;
            if(active)UiGuild.Pennant(r,u);
            UiGuild.Draw(new Rect(x+9*u,y+21*u,18*u,18*u),active?"diamond_solid":"diamond",active?UiGuild.Ink:UiGuild.Sun);
            UiGuild.Text(x+42*u,y+8*u,choices[i],34*u,active?UiGuild.Ink:UiGuild.Bone,true);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none)){Choose(choices[i]);return;}
        }
        string say=note!=""?note:screen==Page.Main?SaveProblem:"";
        if(say!="")UiGuild.Block(new Rect(x,y,520*u,140*u),say,21*u,UiGuild.Bone);
        UiGuild.TextOverWorld(x,Screen.height-50*u,"V"+Application.version,17*u,UiGuild.Silver);
    }
    string Field(Rect r,string text,float u)
    {
        UiGuild.Fill(r,UiGuild.A(UiGuild.Ink,.82f));
        UiGuild.Fill(new Rect(r.x,r.yMax-3*u,r.width,3*u),UiGuild.Sun);
        field??=new GUIStyle(GUI.skin.textField);
        field.font=UiGuild.Face;field.fontSize=Mathf.RoundToInt(28*u);field.normal.textColor=field.focused.textColor=field.hover.textColor=UiGuild.Bone;
        field.normal.background=field.focused.background=field.hover.background=null;field.padding=new RectOffset(Mathf.RoundToInt(14*u),8,Mathf.RoundToInt(10*u),4);
        GUI.SetNextControlName("company-name");
        string t=GUI.TextField(r,text,CompanyStore.NameMax,field);
        if(GUI.GetNameOfFocusedControl()=="")GUI.FocusControl("company-name");
        return t;
    }
    void DrawCompanies(float u,float x,float y,bool moved)
    {
        UiGuild.Text(x,y,screen==Page.Delete?"Delete a company":screen==Page.Rename?"Rename a company":"Companies",34*u,UiGuild.Sun,true);y+=60*u;
        // The list.
        float listW=430*u,rowH=58*u;
        int first=Mathf.Clamp(row-5,0,Mathf.Max(0,companies.Count-7));
        for(int i=first;i<companies.Count && i<first+7;i++)
        {
            var m=companies[i];var r=new Rect(x,y+(i-first)*rowH,listW,rowH-6*u);
            bool on=i==row;
            UiGuild.Fill(r,UiGuild.A(on?UiGuild.Lapis:UiGuild.Ink,on?.55f:.6f));
            if(on)UiGuild.Fill(new Rect(r.x,r.y,4*u,r.height),UiGuild.Sun);
            UiGuild.Text(r.x+16*u,r.y+5*u,UiGuild.Fit(m.name,22*u,true,listW-40*u),22*u,m.damaged?UiGuild.Silver:UiGuild.Bone,true);
            UiGuild.Text(r.x+16*u,r.y+31*u,m.damaged?"Damaged save":$"Campaign {m.campaign}, Day {Mathf.Min(m.day,m.days)} of {m.days}   {m.status}",15*u,UiGuild.Silver);
            if(screen==Page.List && GUI.Button(r,GUIContent.none,GUIStyle.none)){row=i;focus=0;AudioCuePlayer.UI("Hover",.075f);}
        }
        if(companies.Count==0)UiGuild.Text(x,y,"No companies yet.",20*u,UiGuild.Silver);
        // The details.
        var p=Picked;float dx=x+listW+48*u,dy=y,dw=Mathf.Min(560*u,Screen.width-dx-60*u);
        if(p!=null)
        {
            UiGuild.Fill(new Rect(dx-20*u,dy-14*u,dw+40*u,430*u),UiGuild.A(UiGuild.Ink,.72f));
            UiGuild.Text(dx,dy,UiGuild.Fit(p.name.ToUpperInvariant(),32*u,true,dw),32*u,UiGuild.Bone,true);dy+=46*u;
            UiGuild.Rule(dx,dy,dw*.6f,u,UiGuild.Sun);dy+=18*u;
            if(p.damaged)
            {
                dy+=UiGuild.Block(new Rect(dx,dy,dw,140*u),p.damage!=""?p.damage:"This company's save could not be read.",20*u,UiGuild.Bone)+10*u;
            }
            else
            {
                void L(string a,string b){UiGuild.Text(dx,dy,a,18*u,UiGuild.Silver);UiGuild.Text(dx+190*u,dy,b,20*u,UiGuild.Bone,true);dy+=32*u;}
                UiGuild.Text(dx,dy,$"Campaign {p.campaign}  -  Day {Mathf.Min(p.day,p.days)} of {p.days}",24*u,UiGuild.Bone,true);dy+=40*u;
                L("Guild quota",$"{p.quota:N0} / {p.quotaTarget:N0}");
                L("Location",p.location);
                L("Leader",p.character);
                L("Adventurers",p.party.ToString());
                L("Playtime",Playtime(p.playtime));
                L("Highest campaign",p.highestCampaign.ToString());
                L("Last played",When(p.lastPlayed));
                dy+=8*u;
                UiGuild.Text(dx,dy,p.status.ToUpperInvariant(),20*u,p.inExpedition?UiGuild.Sun:UiGuild.Silver,true);dy+=40*u;
            }
            if(screen==Page.Delete)dy+=UiGuild.Block(new Rect(dx,dy,dw,120*u),$"Delete {p.name}? Its campaign, adventurers and history leave the company list. The files are moved to a 'deleted' folder, not erased.",19*u,UiGuild.Bone)+12*u;
            if(screen==Page.Rename){typed=Field(new Rect(dx,dy,dw,50*u),typed,u);dy+=66*u;}
        }
        // The actions, in a row beneath the details.
        var choices=Choices;float bx=p!=null?dx:x,by=Mathf.Max(dy+8*u,y+430*u);
        for(int i=0;i<choices.Length;i++)
        {
            float w=UiGuild.Width(choices[i],24*u,true)+60*u;
            var r=new Rect(bx,by,w,48*u);
            if(moved && r.Contains(Event.current.mousePosition))focus=i;
            bool active=i==focus;
            if(active)UiGuild.Pennant(r,u);
            UiGuild.Text(bx+30*u,by+8*u,choices[i],24*u,active?UiGuild.Ink:choices[i].StartsWith("Delete")?UiGuild.Hex(0xE8644A):UiGuild.Bone,true);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none)){Choose(choices[i]);return;}
            bx+=w+14*u;
        }
        if(note!="")UiGuild.Block(new Rect(p!=null?dx:x,by+64*u,560*u,100*u),note,19*u,UiGuild.Bone);
        UiGuild.TextOverWorld(x,Screen.height-50*u,"Up / Down: company     Left / Right: action     Enter: choose     Esc: back",15*u,UiGuild.Silver);
    }
}
