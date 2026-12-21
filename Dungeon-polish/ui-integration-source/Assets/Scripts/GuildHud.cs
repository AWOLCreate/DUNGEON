using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

// UI overhaul G01: the resting HUD, in the guild's graphic language (UiGuild). One home for each fact:
//   top left    the body: health, and stamina, mana and posture while they matter; under them the hour of the day
//   top centre  the contract: which one, the day, what the caravan holds, what tonight asks (RunManager's own line)
//               and, under it, whatever the game has just said (RunManager.NoticeRaised), one message at a time
//   top right   what is carried: gold and load (hidden while the pack is open: the pack shows both in full)
// The middle of the view is never drawn on. Every figure is read from the system that owns it; nothing is kept here.
// While this is on (Owns), the older readouts of the same facts keep working but do not draw: DayUI, WeightUI, the
// RunStatusUI line and banner, HealthBarUI's bar, DayClock's face, CombatReserves' meters and AbilityCaster's mana bar.
[DefaultExecutionOrder(-50)]
public sealed class GuildHud:MonoBehaviour
{
    public static bool Enabled=true;
    static GuildHud live;
    public static GuildHud Live=>live;
    // True while this HUD draws the facts (so the older readouts stand down).
    public static bool Owns=>Enabled && live && live.isActiveAndEnabled;
    const float Needs=1500;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(live)return;
        var o=new GameObject("Guild HUD");
        DontDestroyOnLoad(o);
        live=o.AddComponent<GuildHud>();
    }

    // ---- what the game says (one line at a time, under the contract) ---------------------------------------------------
    readonly Queue<string> pending=new();
    string said="";float saidAt=-99,saidFor;
    RunManager heard;
    public string Said=>UiGuild.Now<saidAt+saidFor?said:"";
    public int Waiting=>pending.Count;
    void Hear(string message){if(!string.IsNullOrWhiteSpace(message) && Owns)pending.Enqueue(message.Trim());}
    void OnDisable(){if(heard)heard.NoticeRaised-=Hear;heard=null;pending.Clear();}
    void Update()
    {
        var run=RunManager.Instance;
        if(run!=heard){if(heard)heard.NoticeRaised-=Hear;heard=run;if(heard)heard.NoticeRaised+=Hear;}
        if(pending.Count>0 && UiGuild.Now>=saidAt+saidFor)
        {
            said=pending.Dequeue();saidAt=UiGuild.Now;
            saidFor=.15f+Mathf.Clamp(1.8f+said.Length*.012f,2.1f,4.1f)+.35f;       // in, hold (longer for longer lines), out
        }
    }
    // The load band changed (WeightMovement): the load readout itself answers, where the fact lives.
    float loadAt=-99;int loadBand=-1;
    public static void LoadChanged(int band){if(live){live.loadAt=UiGuild.Now;live.loadBand=band;}}

    // ---- where things were last drawn (for trials and captures) --------------------------------------------------------
    public Rect Body {get;private set;}
    public Rect Contract {get;private set;}
    public Rect Carried {get;private set;}
    public Rect Word {get;private set;}
    public static bool Showing
    {
        get
        {
            if(!Owns || SceneManager.GetActiveScene().name==TitleScreen.SceneName)return false;
            return DungeonParty.Local<Health>();
        }
    }

    float refreshAt;
    int sceneHandle;
    string[] parts;
    void OnGUI()
    {
        if(Event.current.type!=EventType.Repaint || !Showing)return;
        GUI.depth=10;
        Paint(Screen.width,Screen.height);
    }

    static readonly Regex Gaps=new(@"\s{2,}");
    public void Paint(float w,float h)
    {
        var life=DungeonParty.Local<Health>();
        if(!life)return;
        var combat=life.GetComponent<CombatController>();var bag=life.GetComponent<Inventory>();
        var pack=life.GetComponent<InventoryPanel>();
        if(DeathScreen.Showing || ExpeditionJournal.Open || DungeonParty.Menu || ExpeditionTable.Reading ||
           SettingsMenu.Live && SettingsMenu.Live.Open || combat && combat.MenuOpen && !(pack && pack.IsOpen))return;
        float u=UiGuild.Unit(w,h,Needs);
        float tN=Mathf.Max(13,18*u),tL=Mathf.Max(10,12*u),tS=Mathf.Max(12,15*u);
        float edge=24*u,top=18*u;

        // ------------------------------------------------------------------ the body (top left)
        float pw=340*u,pad=13*u,labelW=94*u,numW=84*u;
        var rows=new List<(string label,float value,float max,Color ink,string figure,bool alarm,float tall)>();
        float part=life.maxHealth>0?Mathf.Clamp01(life.CurrentHealth/(float)life.maxHealth):0;
        bool hurt=part<=.45f,critical=part<=.2f;
        rows.Add((critical?"CRITICAL":hurt?"HURT":"HEALTH",life.CurrentHealth,life.maxHealth,hurt?UiGuild.Ember:UiGuild.Malachite,$"{life.CurrentHealth} / {life.maxHealth}",hurt,13));
        if(combat && combat.Phase!=CombatPhase.Disabled)
        {
            if(combat.Stamina<combat.MaxStamina-.01f)rows.Add(("STAMINA",combat.Stamina,combat.MaxStamina,UiGuild.Bone,Mathf.CeilToInt(combat.Stamina).ToString(),false,7));
            bool casts=false;
            for(int i=0;i<CharacterSkills.Slots && !casts;i++)casts=AbilityLibrary.Get(CharacterSkills.Slot(i))!=null;
            if(casts || combat.Mana<combat.MaxMana-.01f)
                rows.Add(("MANA",combat.Mana,combat.MaxMana,UiGuild.Lapis,Mathf.FloorToInt(combat.Mana).ToString(),false,7));
            if(combat.Posture>0 || combat.Broken)rows.Add((combat.Broken?"GUARD BROKEN":"POSTURE",combat.Posture,100,UiGuild.Ember,Mathf.CeilToInt(combat.Posture).ToString(),combat.Broken,7));
        }
        var notes=new List<(string text,Color ink)>();
        if(combat && combat.Barrier>0)notes.Add(($"Barrier {Mathf.CeilToInt(combat.Barrier)}",UiGuild.Bone));
        if(combat && combat.Fortified)notes.Add(("Fortified",UiGuild.Bone));
        bool clock=DayClock.Running && !DungeonParty.Guest && RunManager.Instance;
        string mods=KistaWorld.Live?ExpeditionModifiers.Banner:"";
        float rowH=22*u,headH=26*u;
        float bh=pad+headH+(rows.Count-1)*rowH+(notes.Count>0?UiGuild.LineHeight(tS):0)+(clock?12*u+UiGuild.LineHeight(tN):0)+(mods!=""?UiGuild.LineHeight(tS)+2*u:0)+pad;
        var B=Body=UiGuild.Snap(new Rect(edge,top,pw,bh));
        UiGuild.Field(B,u,.8f);
        float x=B.x+pad,y=B.y+pad,mw=pw-pad*2-labelW-numW;
        for(int i=0;i<rows.Count;i++)
        {
            var r=rows[i];float rh=i==0?headH:rowH,size=i==0?tN:tS;
            // Word and colour together: a hurt body says so in letters, a critical one also breathes (not with reduced motion).
            float beat=r.alarm && critical && i==0 && !UiGuild.ReducedMotion?.72f+.28f*Mathf.Abs(Mathf.Sin(UiGuild.Now*3.2f)):1;
            UiGuild.Label(x,y+(rh-UiGuild.LineHeight(tL))*.5f,UiGuild.Fit(r.label,tL,true,labelW*.86f),tL,r.alarm?UiGuild.A(UiGuild.Ember,beat):UiGuild.A(UiGuild.Silver,.85f));
            float mh=r.tall*u;
            UiGuild.Meter(new Rect(x+labelW,y+(rh-mh)*.5f,mw,mh),r.max>0?r.value/r.max:0,UiGuild.A(r.ink,beat),u);
            UiGuild.Text(B.xMax-pad,y+(rh-UiGuild.LineHeight(size))*.5f,r.figure,size,r.alarm?UiGuild.Ember:UiGuild.Bone,i==0,1);
            y+=rh;
        }
        if(notes.Count>0)
        {
            float nx=x+labelW;
            foreach(var n in notes)nx+=UiGuild.Text(nx,y,n.text,tS,n.ink)+14*u;
            y+=UiGuild.LineHeight(tS);
        }
        if(clock)
        {
            y+=4*u;
            UiGuild.Fill(new Rect(x,y,pw-pad*2,Mathf.Max(1,Mathf.Round(u))),UiGuild.A(UiGuild.Silver,.22f));
            y+=8*u;
            float hour=DayClock.Hour;
            bool night=hour>=DayClock.Nightfall,dusk=hour>=20;
            string state=night?(DayClock.Underground?"Night, underground":"Night"):dusk?"Dusk":"";
            var ink=night?UiGuild.Ember:UiGuild.Bone;
            float tw=UiGuild.Text(x,y,DayClock.Reading(hour),tN,ink,true);
            float sw=state!=""?UiGuild.Text(x+tw+10*u,y+(UiGuild.LineHeight(tN)-UiGuild.LineHeight(tS))*.5f,state,tS,ink):0;
            // The day as a measure: dawn at the left, nightfall at the right, dusk marked.
            float dx=x+Mathf.Max(labelW+34*u,tw+(sw>0?sw+22*u:12*u)),dw=B.xMax-pad-dx;
            if(dw>40*u)UiGuild.Meter(new Rect(dx,y+(UiGuild.LineHeight(tN)-6*u)*.5f,dw,6*u),Mathf.InverseLerp(DayClock.Dawn,DayClock.Nightfall,hour),ink,u,-1,DuskMark);
            y+=UiGuild.LineHeight(tN);
        }
        if(mods!=""){y+=2*u;UiGuild.Text(x,y,UiGuild.Fit(mods,tS,false,pw-pad*2),tS,UiGuild.Silver);}

        // ------------------------------------------------------------------ the contract (top centre)
        var run=RunManager.Instance;
        int scene=SceneManager.GetActiveScene().handle;
        if(sceneHandle!=scene || UiGuild.Now>=refreshAt)
        {
            sceneHandle=scene;
            refreshAt=UiGuild.Now+.25f;
            string line=run?run.GetCurrentObjectiveText():"";
            parts=string.IsNullOrWhiteSpace(line)?null:Gaps.Split(line.Trim());
        }
        float cx=w*.5f,roomW=w-2*(edge+pw+20*u);
        float cy=top;
        Contract=default;
        if(parts!=null && roomW>200*u)
        {

            float tC=Mathf.Max(13,19*u),gap=30*u,total=-gap;
            foreach(var p in parts)total+=UiGuild.Width(p,tC,p==parts[0])+gap;
            // Too long for the room between the corners: the line is cut at its end, never run under them.
            float lh=UiGuild.LineHeight(tC),fw=Mathf.Min(total,roomW-36*u)+36*u;
            var C=Contract=UiGuild.Snap(new Rect(cx-fw*.5f,cy,fw,lh+16*u));
            UiGuild.Field(C,u,.8f);
            float at=C.x+18*u,end=C.xMax-18*u;
            for(int i=0;i<parts.Length && at<end;i++)
            {
                if(i>0){UiGuild.Draw(UiGuild.Snap(new Rect(at-gap*.5f-4*u,C.y+8*u+lh*.5f-4*u,8*u,8*u)),"diamond_solid",UiGuild.A(UiGuild.Sun,.9f));}
                string s=UiGuild.Fit(parts[i],tC,i==0,end-at);
                at+=UiGuild.Text(at,C.y+8*u,s,tC,i==0?UiGuild.Bone:UiGuild.A(UiGuild.Bone,.88f),i==0)+gap;
            }
            cy=C.yMax+10*u;
        }
        // What the game just said: the one line under the contract (the pack keeps its own refusals to itself).
        Word=default;
        string word=GuildTravel.Active || LoadingVeil.ArrivalShowing?"":Said;
        if(word!="")
        {
            float tW=Mathf.Max(13,19*u),age=UiGuild.Now-saidAt;
            float a=Mathf.Clamp01(age/.15f)*Mathf.Clamp01((saidFor-age)/.35f);
            if(UiGuild.ReducedMotion)a=1;
            var lines=UiGuild.Lines(word,tW,false,Mathf.Min(760*u,w-2*edge-40*u),3);
            float ww=0;foreach(var l in lines)ww=Mathf.Max(ww,UiGuild.Width(l,tW));
            var W=Word=UiGuild.Snap(new Rect(cx-ww*.5f-20*u,cy,ww+40*u,lines.Count*UiGuild.LineHeight(tW)+16*u));
            float keep=UiGuild.Alpha;UiGuild.Alpha=keep*a;
            UiGuild.Field(W,u,.86f);
            for(int i=0;i<lines.Count;i++)UiGuild.Text(cx,W.y+8*u+i*UiGuild.LineHeight(tW),lines[i],tW,UiGuild.Bone,false,0);
            UiGuild.Alpha=keep;
        }

        // ------------------------------------------------------------------ what is carried (top right)
        Carried=default;
        if(bag && !(pack && pack.IsOpen))
        {
            float rw=250*u,max=Mathf.Max(.01f,bag.MaxWeight),share=bag.currentWeight/max;
            int band=InjuryRules.LoadBand(share);
            var feet=bag.GetComponent<WeightMovement>();
            float speed=InjuryRules.Voluntary(InjuryTuning.Live.loadMove[band],feet?feet.InjuryFactor:1);
            bool slowed=speed<.999f;
            string bandLine=band>0 || slowed?InjuryRules.LoadNames[band]+(slowed?$", speed {speed:P0}":""):"";
            float lhN=UiGuild.LineHeight(tN);
            float rh=pad+lhN+6*u+lhN+(bandLine!=""?UiGuild.LineHeight(tS):0)+pad;
            var R=Carried=UiGuild.Snap(new Rect(w-edge-rw,top,rw,rh));
            UiGuild.Field(R,u,.8f);
            float ry=R.y+pad,rx=R.x+pad,rr=R.xMax-pad;
            UiGuild.Label(rx,ry+(lhN-UiGuild.LineHeight(tL))*.5f,"GOLD",tL,UiGuild.A(UiGuild.Silver,.85f));
            UiGuild.Price(rr,ry,bag.gold,tN,u,false,1);
            ry+=lhN+6*u;
            bool heavy=band>=2,full=bag.currentWeight>=max-.0001f;
            var ink=heavy || full?UiGuild.Ember:UiGuild.Bone;
            // The band just changed: the figure answers where it stands (a brief swell), in place of a banner.
            float swell=UiGuild.ReducedMotion?0:1-UiGuild.EaseOut(UiGuild.Go(loadAt,.5f));
            UiGuild.Draw(UiGuild.Snap(new Rect(rx,ry+2*u,20*u,20*u)),"icon_load",ink);
            string figure=$"{bag.currentWeight:0.#} / {bag.MaxWeight:0.#} lb";
            float fw=UiGuild.Text(rr,ry,figure,tN,ink,true,1);
            float lx=rx+28*u,lw=rr-fw-12*u-lx;
            if(lw>24*u)UiGuild.Meter(new Rect(lx,ry+(lhN-(7+3*swell)*u)*.5f,lw,(7+3*swell)*u),share,ink,u,-1,NearLimit);
            ry+=lhN;
            if(bandLine!="")UiGuild.Text(rr,ry,bandLine,tS,heavy?UiGuild.Ember:UiGuild.Silver,false,1);
        }
    }
    static readonly float[] NearLimit={.9f};
    static readonly float[] DuskMark={(20-DayClock.Dawn)/(DayClock.Nightfall-DayClock.Dawn)};
}
