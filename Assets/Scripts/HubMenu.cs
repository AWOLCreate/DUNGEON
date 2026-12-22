using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// The short menu of a stop (HubStop). One small panel beside what was clicked, in the same place and the same view: the
// stop's name and up to six rows with an icon, a name and one line of what is true now. A row opens the screen that
// already existed, and closing that screen comes back here. Local to each player: several can use one stop at once.
// Only one of the two (this menu, or the screen it opened) holds CombatController.MenuOpen at any time.
[DefaultExecutionOrder(-155)]
public sealed class HubMenu : MonoBehaviour
{
    public const float Reach=4.6f;
    public static HubMenu Live {get;private set;}
    // For whoever acts the visit out (the seat at the campfire).
    public static event System.Action<HubMenu,HubStop> Began,Ended;
    public static event System.Action<HubMenu,HubOption> Chose,Turned;
    public static HubMenu For(PlayerAttack p)=>p.TryGetComponent<HubMenu>(out var m)?m:p.gameObject.AddComponent<HubMenu>();

    PlayerAttack me;CombatController combat;Health life;
    HubStop stop;
    bool open,child;              // open: this panel is up; child: a screen it opened is up in its place
    int focus,askFocus,openFrame=-1;
    HubOption asking;
    float openedAt=-9,actAt=-9,stampAt=-9,returnBy,rowsAt=-9;
    CursorLockMode savedLock;bool savedVisible;
    string notice="";UiGuild.Tone tone;float noticeAt=-9;
    bool leftSide;
    Scene scene;
    Vector2 lastPointer;
    public struct RowView{public HubOption option;public string name,line,why,group;public bool head;}
    readonly List<RowView> rows=new();

    public bool IsOpen=>open;
    public bool InScreen=>child;
    public bool Visiting=>open || child;
    public HubStop Stop=>stop;
    public IReadOnlyList<RowView> Rows=>rows;
    public int Focus=>focus;
    public string Notice=>notice;
    public bool Asking=>asking!=null;

    void Awake(){me=GetComponent<PlayerAttack>();combat=GetComponent<CombatController>();life=GetComponent<Health>();if(life)life.DamageTaken+=Hurt;}
    void OnEnable()=>Live=this;
    void OnDisable(){Leave();if(Live==this)Live=null;}
    void OnDestroy(){if(life)life.DamageTaken-=Hurt;}
    void Hurt(int amount){if(amount>0)Leave();}

    public bool Open(HubStop at)
    {
        if(!at || Visiting || !combat || combat.MenuOpen || !combat.TryOpenMenu())return false;
        stop=at;scene=SceneManager.GetActiveScene();
        savedLock=Cursor.lockState;savedVisible=Cursor.visible;
        focus=0;asking=null;actAt=-9;Say("",UiGuild.Tone.Plain);
        Show();
        focus=Mathf.Max(0,rows.FindIndex(r=>r.why==""));
        AudioCuePlayer.UI("PackOpen");
        Began?.Invoke(this,stop);
        return true;
    }
    void Show()
    {
        open=true;child=false;combat.MenuOpen=true;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        openFrame=Time.frameCount;openedAt=UiGuild.Now;
        leftSide=Side();
        Refresh();
        focus=Mathf.Clamp(focus,0,Mathf.Max(0,rows.Count-1));
    }
    // The panel stands on the side of the screen the stop does not.
    bool Side()
    {
        var cam=me.playerCamera?me.playerCamera:Camera.main;
        if(!cam || !stop)return false;
        var p=cam.WorldToViewportPoint(stop.Centre);
        return p.z>0 && p.x>.52f;
    }
    // Give the hold on the menu and the cursor back, and nothing else.
    void Yield()
    {
        open=false;
        if(combat)combat.MenuOpen=false;
        Cursor.lockState=savedLock;Cursor.visible=savedVisible;
    }
    public void Close()
    {
        if(!open)return;
        Yield();
        AudioCuePlayer.UI("PackClose");
        End();
    }
    void End(){child=false;asking=null;var was=stop;stop=null;Ended?.Invoke(this,was);}
    // Everything this visit opened, at once: hurt, dead, walked off, or the scene is gone.
    public void Leave()
    {
        if(!Visiting)return;
        if(child)CloseScreens(gameObject);
        if(open)Yield();
        End();
    }
    public static void CloseScreens(GameObject who)
    {
        if(who.TryGetComponent<SkillsPanel>(out var a))a.Close();
        if(who.TryGetComponent<InventoryPanel>(out var b))b.Close();
        if(who.TryGetComponent<ContractPanel>(out var c))c.Close();
        if(who.TryGetComponent<GearShopPanel>(out var d))d.Close();
        if(who.TryGetComponent<ForgePanel>(out var e))e.Close();
        if(who.TryGetComponent<WorkbenchPanel>(out var f))f.Close();
        if(ThiefPanel.Live)ThiefPanel.Live.Close();
        if(AppearanceMirror.Live && AppearanceMirror.Live.IsOpen)AppearanceMirror.Live.Cancel();
        ExpeditionJournal.Shut();
    }
    bool Gone=>!stop || !stop.isActiveAndEnabled || !life || life.IsDead || combat.Phase==CombatPhase.Disabled || SceneManager.GetActiveScene()!=scene
        || LoadingVeil.Busy || Far;
    bool Far=>stop.Away(transform.position+Vector3.up)>Reach;

    // ---- rows -----------------------------------------------------------------------------------------------------------
    void Refresh()
    {
        rows.Clear();rowsAt=UiGuild.Now;
        if(!stop)return;
        string group=null;
        foreach(var o in stop.Options)
        {
            if(!Safe(o.shown,false))continue;
            string why=Safe(o.locked,"")??"";
            rows.Add(new RowView{option=o,name=o.name,why=why,line=why==""?Safe(o.line,"")??"":"",group=o.group,head=o.group!=null && o.group!=group});
            group=o.group;
        }
    }
    static T Safe<T>(System.Func<T> f,T other){try{return f();}catch(System.Exception e){Debug.LogException(e);return other;}}
    void Say(string text,UiGuild.Tone t){notice=text??"";tone=t;noticeAt=UiGuild.Now;}

    public bool Choose(string id){Refresh();int i=rows.FindIndex(r=>r.option.id==id);if(i<0)return false;focus=i;return Choose(i);}
    public bool Choose(int i)
    {
        if(!open || asking!=null || i<0 || i>=rows.Count)return false;
        // A second press of the same click buys nothing.
        if(UiGuild.Now-actAt<.3f)return false;
        Refresh();
        if(i>=rows.Count)return false;
        focus=i;
        var row=rows[i];
        if(row.why!=""){Say(row.why,UiGuild.Tone.Refused);AudioCuePlayer.UI("Denied");return false;}
        string ask=Safe(row.option.ask,"");
        if(!string.IsNullOrEmpty(ask)){asking=row.option;askFocus=0;question=ask;AudioCuePlayer.UI("Select");return true;}
        return Act(row.option);
    }
    string question="";
    public void Answer(bool yes)
    {
        var o=asking;asking=null;
        if(o==null)return;
        if(yes && open)Act(o);else AudioCuePlayer.UI("Cancel");
    }
    bool Act(HubOption o)
    {
        actAt=UiGuild.Now;
        // The screen it opens asks for the menu itself, so this panel steps aside first.
        combat.MenuOpen=false;open=false;
        Cursor.lockState=savedLock;Cursor.visible=savedVisible;
        HubResult r=false;
        try{r=o.act(me);}catch(System.Exception e){Debug.LogException(e);r=new HubResult(false,"That did not work.");}
        if(r.ok)Chose?.Invoke(this,o);
        if(combat.MenuOpen){child=true;returnBy=-1;return true;}
        // It was done on the spot, or refused: the panel is still here, unless a journey began.
        if(r.ok && LoadingVeil.Busy){End();return true;}
        combat.MenuOpen=true;open=true;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        Refresh();
        AudioCuePlayer.UI(r.ok?"Confirm":"Denied");
        if(r.ok)stampAt=UiGuild.Now;
        Say(string.IsNullOrEmpty(r.said)?r.ok?"":"Not now.":r.said,r.ok?UiGuild.Tone.Gain:UiGuild.Tone.Refused);
        return r.ok;
    }

    // ---- every frame ------------------------------------------------------------------------------------------------------
    void Update()
    {
        if(!Visiting)return;
        if(Gone){Leave();return;}
        Return();
        if(open && Time.frameCount!=openFrame)Keys();
    }
    void LateUpdate(){if(Visiting && !Gone)Return();}
    // The screen was closed: back to the stop's menu.
    void Return()
    {
        if(!child || combat.MenuOpen)return;
        if(returnBy<0)returnBy=Time.unscaledTime+.6f;
        if(combat.TryOpenMenu()){Say("",UiGuild.Tone.Plain);Show();}
        else if(Time.unscaledTime>returnBy)End();
    }
    static bool K(Key k){var kb=Keyboard.current;return kb!=null && GameKeys.Pressed(kb[k]);}
    void Keys()
    {
        if(DungeonParty.Menu)return;
        var pad=Gamepad.current;
        bool P(UnityEngine.InputSystem.Controls.ButtonControl b)=>pad!=null && GameKeys.Pressed(b);
        bool back=K(Key.Escape) || P(pad?.buttonEast),yes=K(Key.Enter) || K(Key.NumpadEnter) || K(Key.Space) || P(pad?.buttonSouth);
        int dy=(K(Key.DownArrow) || P(pad?.dpad.down) || P(pad?.leftStick.down)?1:0)-(K(Key.UpArrow) || P(pad?.dpad.up) || P(pad?.leftStick.up)?1:0);
        if(asking!=null)
        {
            if(back)Answer(false);
            else if(yes)Answer(askFocus==1);
            else if(dy!=0){askFocus=Mathf.Clamp(askFocus+dy,0,1);AudioCuePlayer.UI("Hover",.075f);}
            return;
        }
        if(back){Close();return;}
        if(rows.Count==0)return;
        if(dy!=0){Step((focus+dy+rows.Count)%rows.Count);return;}
        for(int i=0;i<rows.Count && i<6;i++)if(K(Key.Digit1+i)){Choose(i);return;}
        if(yes)Choose(focus);
    }
    void Step(int to)
    {
        if(to==focus)return;
        focus=to;AudioCuePlayer.UI("Hover",.075f);
        Turned?.Invoke(this,rows[focus].option);
    }

    // ---- the panel --------------------------------------------------------------------------------------------------------
    static readonly Dictionary<string,Texture2D> glyphs=new();
    static void Icon(Rect r,string name,Color c)
    {
        if(!name.StartsWith("Guide/")){UiGuild.Draw(r,name,c);return;}
        if(!glyphs.TryGetValue(name,out var t) || !t)glyphs[name]=t=Resources.Load<Texture2D>("UI/"+name);
        if(t)UiGuild.Draw(r,t,new Rect(0,0,1,1),c);
    }
    UiGuild.Glide glide;
    void OnGUI()
    {
        if(!open || DungeonParty.Menu)return;
        GUI.depth=-190;
        try{Paint(Screen.width,Screen.height);}
        finally{UiGuild.Alpha=1;UiGuild.Release();}
    }
    // The same drawing goes to the screen and, for a trial, to an image.
    public void Paint(float sw,float sh)
    {
        if(!stop)return;
        if(UiGuild.Now-rowsAt>.25f || UiGuild.Now<rowsAt)Refresh();
        const float W=500,RowH=60,Head=74,GroupH=26,Foot=78;
        float units=Head+Foot+rows.Count*RowH+rows.Count(r=>r.head)*GroupH;
        float u=Mathf.Min(UiGuild.Unit(sw,sh,W*2),sh*.94f/units);
        float k=UiGuild.EaseOut(UiGuild.Go(openedAt,UiGuild.OpenTime));
        UiGuild.Alpha=k;
        float w=W*u,h=units*u,edge=sw*.045f;
        float x=(leftSide?edge:sw-edge-w)+(leftSide?-1:1)*(1-k)*18*u,y=(sh-h)*.5f;
        var box=new Rect(x,y,w,h);
        UiGuild.Field(box,u,.94f);
        // Heading: the stop's own glyph, then its name.
        float gx=x+22*u;
        UiGuild.Rule(gx-4*u,y+58*u,w-40*u,u,UiGuild.A(UiGuild.Silver,.5f));
        UiGuild.Heading(gx+44*u,y+15*u,UiGuild.Fit(stop.Title,28*u,true,w-96*u),null,28*u,u);
        Icon(new Rect(gx,y+14*u,36*u,36*u),stop.Glyph,UiGuild.Sun);
        float ry=y+Head*u;
        int chosen=-1;
        bool moved=(UiGuild.Pointer-lastPointer).sqrMagnitude>4;lastPointer=UiGuild.Pointer;
        for(int i=0;i<rows.Count;i++)
        {
            var row=rows[i];
            if(row.head){UiGuild.Label(x+24*u,ry+5*u,row.group.ToUpperInvariant(),12*u,UiGuild.Silver);ry+=GroupH*u;}
            var r=new Rect(x+18*u,ry,w-36*u,(RowH-4)*u);
            if(moved && asking==null && UiGuild.Over(r) && focus!=i)Step(i);
            bool on=focus==i,off=row.why!="";
            if(on)UiGuild.Pennant(new Rect(r.x-46*u,r.y-3*u,r.width+30*u,r.height+6*u),u,UiGuild.Squeeze(7700+i),off?UiGuild.A(UiGuild.Silver,.55f):UiGuild.Sun);
            if(on)UiGuild.Fill(new Rect(r.x+8*u,r.y+7*u,r.width*.62f,r.height-14*u),off?UiGuild.A(UiGuild.Silver,.3f):UiGuild.Sun);
            var word=on?UiGuild.Ink:off?UiGuild.A(UiGuild.Silver,.7f):UiGuild.Bone;
            string icon=row.option.icon;
            Icon(new Rect(r.x+12*u,r.y+12*u,32*u,32*u),off?"icon_locked":icon,word);
            float tx=r.x+56*u,tw=r.width-72*u;
            UiGuild.Text(tx,r.y+6*u,UiGuild.Fit(row.name,20*u,true,tw),20*u,word,true);
            UiGuild.Text(tx,r.y+31*u,UiGuild.Fit(off?row.why:row.line,14.5f*u,false,tw),14.5f*u,on?UiGuild.Ink:off?UiGuild.A(UiGuild.Ember,.9f):UiGuild.Silver);
            if(asking==null && UiGuild.Click(7700+i,r))chosen=i;
            ry+=RowH*u;
        }
        // One line for what just happened, then the keys.
        float ny=y+h-(Foot-8)*u;
        if(notice!="")UiGuild.Notice(new Rect(x+24*u,ny,w-48*u,34*u),notice,tone,noticeAt,14.5f*u,u);
        bool pad=Gamepad.current!=null && Gamepad.current.wasUpdatedThisFrame;
        float kx=x+24*u,ky=y+h-28*u;
        kx+=UiGuild.Key(kx,ky,pad?"A":"Enter","choose",13*u,u)+16*u;
        UiGuild.Key(kx,ky,pad?"B":"Esc",child?"back":"leave",13*u,u);
        UiGuild.Stamp(new Vector2(x+w-52*u,y+h-46*u),70*u,stampAt,UiGuild.Sun);
        if(asking!=null)
        {
            float cw=w-20*u,ch=UiGuild.ConfirmHeight(question,cw,19*u,u);
            int a=UiGuild.Confirm(7790,new Rect(x+10*u,y+(h-ch)*.5f,cw,ch),asking.name+"?",question,"Not yet",asking.name,askFocus,19*u,u);
            if(a==1)Answer(false);else if(a==2)Answer(true);
        }
        if(chosen>=0)Choose(chosen);
    }
}
