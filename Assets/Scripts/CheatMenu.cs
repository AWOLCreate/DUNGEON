#if DUNGEON_CHEATS || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The cheat menu of the test build (Cheats.cs). F1 opens it; the game waits behind it. The keys work without it:
//   F1 menu   F3 cannot die   F4 heal and rest   F5 next night   F6 go where I look   F7 fell what is near   F8 to the boss's door
public sealed class CheatMenu : MonoBehaviour
{
    public static CheatMenu Live {get;private set;}
    static readonly string[] Pages={"Travel","You","Gear","Creatures","World"};
    int page;Vector2 scroll;string find="";int kind=-1;
    CombatController owner;CursorLockMode lockWas;bool sightWas,paused;float paceWas=1,asked=-1;
    GUIStyle label,small,title,button,on,field;
    const float W=1180,H=860;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install(){if(Cheats.On)Raise();}
    public static void Raise()
    {
        if(Live)return;
        var o=new GameObject("Cheat menu");DontDestroyOnLoad(o);Live=o.AddComponent<CheatMenu>();
    }
    void Update()
    {
        bool settings=SettingsMenu.Live && SettingsMenu.Live.Open;
        if(Input.GetKeyDown(KeyCode.F1) && !settings){if(Cheats.MenuShown)Show(false);else asked=Time.unscaledTime;}
        else if(Cheats.MenuShown && Input.GetKeyDown(KeyCode.Escape))Show(false);
        // In the middle of a blow the hands are not free: the menu comes as soon as they are, and after half a second anyway.
        if(asked>=0)
        {
            var me=CheatDeeds.Mine<CombatController>();
            if(me && me.MenuOpen){asked=-1;CheatDeeds.Say("Close the other menu first.");}
            else if(!me || me.TryOpenMenu() || Time.unscaledTime>asked+.5f){asked=-1;Show(true);}
        }
        if(!Cheats.MenuShown && !settings && CheatDeeds.Me)Keys();
        CheatDeeds.Hold();
    }
    static void Keys()
    {
        if(Input.GetKeyDown(KeyCode.F3)){Cheats.God=!Cheats.God;CheatDeeds.Say(Cheats.God?"You cannot be hurt.":"You can be hurt again.");}
        if(CheatDeeds.Busy)return;
        if(Input.GetKeyDown(KeyCode.F4))CheatDeeds.Say(CheatDeeds.Mend());
        if(Input.GetKeyDown(KeyCode.F5))CheatDeeds.Say(CheatDeeds.NextNight());
        if(Input.GetKeyDown(KeyCode.F6))CheatDeeds.Say(CheatDeeds.ToLook());
        if(Input.GetKeyDown(KeyCode.F7))CheatDeeds.Say(CheatDeeds.Slay(20));
        if(Input.GetKeyDown(KeyCode.F8))CheatDeeds.Say(CheatDeeds.BossDoor());
    }
    public void Show(bool open,int at=-1)
    {
        if(at>=0){page=at;scroll=default;}
        if(open==Cheats.MenuShown)return;
        if(open)
        {
            owner=CheatDeeds.Mine<CombatController>();if(owner)owner.MenuOpen=true;
            lockWas=Cursor.lockState;sightWas=Cursor.visible;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            if(!DungeonParty.Guest && !DungeonParty.Host){paceWas=Time.timeScale;Time.timeScale=0;paused=true;}
        }
        else
        {
            if(owner)owner.MenuOpen=false;
            if(paused){Time.timeScale=paceWas;paused=false;}
            Cursor.lockState=lockWas;Cursor.visible=sightWas;GUIUtility.keyboardControl=0;
            GameKeys.SettingsClosed();
        }
        Cheats.MenuShown=open;
    }
    void OnDestroy(){if(Live==this){Show(false);Live=null;}}

    // ---- Drawing -----------------------------------------------------------------------------------------------------------
    static Texture2D Ink(Color c){var t=new Texture2D(1,1){hideFlags=HideFlags.HideAndDontSave};t.SetPixel(0,0,c);t.Apply();return t;}
    void Styles()
    {
        if(label!=null)return;
        var f=UiGuild.Face;
        label=new GUIStyle(GUI.skin.label){font=f,fontSize=19,wordWrap=true,alignment=TextAnchor.MiddleLeft};label.normal.textColor=UiGuild.Bone;
        small=new GUIStyle(label){fontSize=16};small.normal.textColor=UiGuild.Silver;
        title=new GUIStyle(label){fontSize=24,fontStyle=FontStyle.Bold,wordWrap=false};title.normal.textColor=UiGuild.Sun;
        button=new GUIStyle(GUI.skin.button){font=f,fontSize=18,wordWrap=true,padding=new RectOffset(10,10,5,5),margin=new RectOffset(4,4,4,4),border=new RectOffset(0,0,0,0)};
        void Face(GUIStyle s,Color back,Color over,Color text)
        {
            s.normal.background=s.focused.background=Ink(back);s.hover.background=s.active.background=Ink(over);
            s.normal.textColor=s.hover.textColor=s.active.textColor=s.focused.textColor=text;
        }
        Face(button,UiGuild.Hex(0x2A3046),UiGuild.Hex(0x1555F5),UiGuild.Bone);
        on=new GUIStyle(button);Face(on,UiGuild.Hex(0xFFCC12),UiGuild.Hex(0xFFDD55),UiGuild.Ink);
        field=new GUIStyle(GUI.skin.textField){font=f,fontSize=19,padding=new RectOffset(10,10,6,6),alignment=TextAnchor.MiddleLeft};
        Face(field,UiGuild.Hex(0x080A12),UiGuild.Hex(0x080A12),UiGuild.Bone);
    }
    bool Do(string name,float width=0)=>GUILayout.Button(name,button,GUILayout.Height(36),width>0?GUILayout.Width(width):GUILayout.ExpandWidth(true));
    bool Flip(string name,bool value,float width=0)
        =>GUILayout.Button((value?"ON   ":"off   ")+name,value?on:button,GUILayout.Height(36),width>0?GUILayout.Width(width):GUILayout.ExpandWidth(true))?!value:value;
    void Head(string text,string why=""){GUILayout.Space(8);GUILayout.Label(text,title);if(why!="")GUILayout.Label(why,small);}
    void Row(Action inside){GUILayout.BeginHorizontal();inside();GUILayout.EndHorizontal();}
    // Several to a line, all of one width.
    void Many<T>(IReadOnlyList<T> all,int across,Func<T,string> name,Action<T> chosen,Func<T,bool> lit=null)
    {
        float width=(W-60)/across-8;
        for(int i=0;i<all.Count;i+=across)
        {
            GUILayout.BeginHorizontal();
            for(int k=i;k<i+across && k<all.Count;k++)if(GUILayout.Button(name(all[k]),lit!=null && lit(all[k])?on:button,GUILayout.Width(width),GUILayout.Height(36)))chosen(all[k]);
            GUILayout.EndHorizontal();
        }
    }
    static void Leave(Action go){Live.Show(false);go();}

    void OnGUI()
    {
        Styles();
        var was=GUI.matrix;GUI.depth=-900;
        float u=Mathf.Min(Screen.height/1080f,Screen.width/1280f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(u,u,1));
        float w=Screen.width/u,h=Screen.height/u;
        if(!Cheats.MenuShown){if(Event.current.type==EventType.Repaint)Corner(w);GUI.matrix=was;return;}
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        var box=new Rect((w-W)/2,(h-H)/2,W,H);
        UiGuild.Fill(new Rect(0,0,w,h),new Color(0,0,0,.35f));UiGuild.Fill(box,UiGuild.A(UiGuild.Ink,.97f));UiGuild.Fill(new Rect(box.x,box.y,W,4),UiGuild.Sun);
        GUILayout.BeginArea(new Rect(box.x+20,box.y+14,W-40,H-28));
        Row(()=>
        {
            GUILayout.Label("CHEATS",title,GUILayout.Width(130));
            for(int i=0;i<Pages.Length;i++)if(GUILayout.Button(Pages[i],i==page?on:button,GUILayout.Height(38),GUILayout.Width(150))){page=i;scroll=default;GUIUtility.keyboardControl=0;}
            GUILayout.FlexibleSpace();if(Do("Close (F1)",130))Show(false);
        });
        if(!Cheats.MenuShown){GUILayout.EndArea();GUI.matrix=was;return;}
        if(!CheatDeeds.Me)GUILayout.Label("Found or continue a company first. This test build has saves of its own: your real companies are not here and cannot be changed from here.",label);
        else if(page==2)Gear();
        else
        {
            scroll=GUILayout.BeginScrollView(scroll,GUILayout.Height(H-150));
            if(page==0)Travel();else if(page==1)You();else if(page==3)Beasts();else World();
            GUILayout.EndScrollView();
        }
        GUILayout.FlexibleSpace();
        GUILayout.Label(CheatDeeds.Said,label,GUILayout.Height(28));
        GUILayout.Label("F3 cannot die     F4 heal and rest     F5 next night     F6 go where you look     F7 fell what is near     F8 to the boss's door",small);
        GUILayout.EndArea();
        GUI.matrix=was;
    }
    // What is on, and what the last key did, small in the corner.
    void Corner(float w)
    {
        var parts=new List<string>{"F1 cheats"};
        if(Cheats.God)parts.Add("cannot die");if(Cheats.Endless)parts.Add("endless stamina and mana");if(Cheats.Power>1)parts.Add("blows x"+Cheats.Power);if(Cheats.Swift)parts.Add("swift");
        string line=string.Join("   ",parts);
        if(Time.unscaledTime<CheatDeeds.SaidAt+4 && CheatDeeds.Said!="")line+="\n"+CheatDeeds.Said;
        small.alignment=TextAnchor.UpperRight;
        var r=new Rect(w-820,6,808,70);var ink=small.normal.textColor;
        small.normal.textColor=new Color(0,0,0,.8f);GUI.Label(new Rect(r.x+1,r.y+1,r.width,r.height),line,small);
        small.normal.textColor=ink;GUI.Label(r,line,small);small.alignment=TextAnchor.MiddleLeft;
    }
    void Travel()
    {
        Head("A new expedition","Leaves whatever you were doing. No day is spent and nothing you carry is lost.");
        foreach(var p in CheatDeeds.Places)
            Row(()=>
            {
                GUILayout.Label(p.name,label,GUILayout.Width(270),GUILayout.Height(36));
                for(int day=1;day<=3;day++){int d=day;if(Do("Day "+d,110))Leave(()=>CheatDeeds.Expedition(p.id,d,false));}
                if(Do("To "+p.boss+"'s door"))Leave(()=>CheatDeeds.Expedition(p.id,2,true));
            });
        Head("Which form the boss takes","For the next boss you travel to.");
        Row(()=>
        {
            if(GUILayout.Button("By the usual odds",Cheats.Variant==null?on:button,GUILayout.Height(36)))Cheats.Variant=null;
            if(GUILayout.Button("Its ordinary self",Cheats.Variant=="standard"?on:button,GUILayout.Height(36)))Cheats.Variant="standard";
        });
        Many(BossVariants.All,4,v=>v.name,v=>Cheats.Variant=v.id,v=>Cheats.Variant==v.id);
        Head("Elsewhere");
        Row(()=>{if(Do("Camp"))Leave(()=>CheatDeeds.Go(CheatDeeds.Camp));if(Do("Guild"))Leave(()=>CheatDeeds.Go(CheatDeeds.Guild));});
        Row(()=>
        {
            Cheats.OpenRoads=Flip("Every destination open at the camp's table",Cheats.OpenRoads);
            for(int day=1;day<=3;day++)if(Do("Campaign day "+day,170))CheatDeeds.Say(CheatDeeds.CampaignDay(day));
            if(Do("Meet the quota",170))CheatDeeds.Say(CheatDeeds.Quota());
        });
        if(!CheatDeeds.Below)return;
        var w=KistaWorld.Live;
        Head($"This dungeon: day {w.plan.day}, {w.Rooms.Length} rooms");
        Row(()=>
        {
            if(Do("Entrance"))Leave(()=>CheatDeeds.Say(CheatDeeds.Entrance()));
            if(Do("The boss's door (F8)"))Leave(()=>CheatDeeds.Say(CheatDeeds.BossDoor()));
            if(Do("Next night (F5)"))Leave(()=>CheatDeeds.Say(CheatDeeds.NextNight()));
        });
        Many(Enumerable.Range(0,Mathf.Min(w.Rooms.Length,w.plan.rooms.Count)).ToList(),5,i=>(i+1)+". "+CheatDeeds.RoomName(i),i=>Leave(()=>CheatDeeds.Say(CheatDeeds.ToRoom(i))));
    }
    void You()
    {
        Head("Stays on until you turn it off");
        Row(()=>{Cheats.God=Flip("Cannot die (F3)",Cheats.God);Cheats.Endless=Flip("Endless stamina, mana and abilities",Cheats.Endless);Cheats.Swift=Flip("Run very fast",Cheats.Swift);});
        Row(()=>
        {
            GUILayout.Label("Your blows are worth",label,GUILayout.Width(200),GUILayout.Height(36));
            foreach(int n in new[]{1,3,10,1000})if(GUILayout.Button(n==1?"as usual":n==1000?"enough for anything":"x"+n,Cheats.Power==n?on:button,GUILayout.Height(36)))Cheats.Power=n;
        });
        Head("At once");
        Row(()=>{if(Do("Heal and rest (F4)"))CheatDeeds.Say(CheatDeeds.Mend());if(Do("+1,000 gold"))CheatDeeds.Say(CheatDeeds.Gold(1000));if(Do("+10,000 gold"))CheatDeeds.Say(CheatDeeds.Gold(10000));});
        Head("Your character");
        Row(()=>{if(Do("+10 attribute points"))CheatDeeds.Say(CheatDeeds.AttributePoints(10));if(Do("+10 talent points"))CheatDeeds.Say(CheatDeeds.Renown());if(Do("Highest guild rank"))CheatDeeds.Say(CheatDeeds.Rank());});
        Row(()=>{if(Do("Learn every ability"))CheatDeeds.Say(CheatDeeds.Learn());});
    }
    static readonly (string name,Func<ItemDefinition,bool> of)[] Kinds=
    {
        ("Weapons",d=>d.category==ItemKind.Weapon),("Armour",d=>d.category==ItemKind.Armor && string.IsNullOrEmpty(d.set)),("Sets",d=>!string.IsNullOrEmpty(d.set)),
        ("Potions, tools",d=>d.category==ItemKind.Consumable || d.category==ItemKind.Light || d.category==ItemKind.Quest),("Materials",d=>d.category==ItemKind.Material || d.category==ItemKind.Craft),
        ("Treasure",d=>d.category==ItemKind.Loot || d.category==ItemKind.Valuable),
    };
    void Gear()
    {
        GUILayout.Space(8);
        Row(()=>
        {
            bool pack=Flip("Bottomless pack",Cheats.LightPack);if(pack!=Cheats.LightPack)CheatDeeds.Say(CheatDeeds.Pack(pack));
            Cheats.NoNeeds=Flip("Wear anything, whatever it asks",Cheats.NoNeeds);
            if(Do("Mend everything I carry"))CheatDeeds.Say(CheatDeeds.Mended());
        });
        Row(()=>
        {
            GUILayout.Label("Wear a whole set",label,GUILayout.Width(170),GUILayout.Height(36));
            foreach(var s in EquipmentSets.All)if(Do(s.name))CheatDeeds.Say(CheatDeeds.WearSet(s.id));
        });
        Row(()=>
        {
            GUILayout.Label("Find",label,GUILayout.Width(50),GUILayout.Height(36));find=GUILayout.TextField(find,40,field,GUILayout.Height(36),GUILayout.Width(220));
            if(GUILayout.Button("All",kind<0?on:button,GUILayout.Height(36),GUILayout.Width(60))){kind=-1;scroll=default;}
            for(int i=0;i<Kinds.Length;i++)if(GUILayout.Button(Kinds[i].name,kind==i?on:button,GUILayout.Height(36))){kind=i;scroll=default;}
        });
        var list=CheatDeeds.Things.Where(d=>(kind<0 || Kinds[kind].of(d)) && (find=="" || (d.displayName+" "+d.name).IndexOf(find,StringComparison.OrdinalIgnoreCase)>=0)).ToList();
        // Only the lines in sight are drawn: there are a few hundred things.
        const float line=46;float high=H-330;
        var view=GUILayoutUtility.GetRect(W-40,high);
        scroll=GUI.BeginScrollView(view,scroll,new Rect(0,0,view.width-24,list.Count*line));
        for(int i=Mathf.Max(0,(int)(scroll.y/line));i<list.Count && i*line<scroll.y+high;i++)
        {
            var d=list[i];float y=i*line;
            if(i%2==0)UiGuild.Fill(new Rect(0,y,view.width-24,line),new Color(1,1,1,.035f));
            var face=UiGuild.Picture(d);if(face)GUI.DrawTexture(new Rect(6,y+3,40,40),face,ScaleMode.ScaleToFit);
            GUI.Label(new Rect(56,y,430,line),d.displayName,label);
            GUI.Label(new Rect(490,y,280,line),(string.IsNullOrEmpty(d.rarity)?"":d.rarity+"   ")+(d.damage>0?"damage "+d.damage:d.defense>0?"defence "+d.defense.ToString("P0"):d.category.ToString()),small);
            if(CheatDeeds.Wearable(d)){if(GUI.Button(new Rect(view.width-300,y+4,130,38),"Put on",button))CheatDeeds.Say(CheatDeeds.Wear(d));}
            else if(d.stackLimit>1 && GUI.Button(new Rect(view.width-300,y+4,130,38),"Give 10",button))CheatDeeds.Say(CheatDeeds.Give(d,10));
            if(GUI.Button(new Rect(view.width-160,y+4,130,38),"Give",button))CheatDeeds.Say(CheatDeeds.Give(d));
        }
        GUI.EndScrollView();
    }
    void Beasts()
    {
        Head("The boss of this dungeon","Walk into its hall first. It goes through its phases as in any fight.");
        Row(()=>
        {
            if(Do("To three quarters"))CheatDeeds.Say(CheatDeeds.BossTo(.75f));if(Do("To half"))CheatDeeds.Say(CheatDeeds.BossTo(.5f));
            if(Do("To a tenth"))CheatDeeds.Say(CheatDeeds.BossTo(.1f));if(Do("Fell it"))CheatDeeds.Say(CheatDeeds.BossTo(0));
        });
        var king=KistaWorld.Live?KistaWorld.Live.King:null;
        if(king)
        {
            GUILayout.Label("The Sovereign's attacks, one at a time",small);
            Many(king.AttackIds.ToList(),6,id=>id,id=>{DevConsole.Do("Ability: "+id,out var why);CheatDeeds.Say(why==""?id+".":"Not now: "+why+".");});
        }
        Head("Bring a creature","It appears a few steps in front of you, as many as you like.");
        Many(CheatDeeds.Kinds,4,k=>k.name,k=>CheatDeeds.Say(CheatDeeds.Bring(k)));
        Row(()=>
        {
            if(Do("Fell what is near (F7)"))CheatDeeds.Say(CheatDeeds.Slay(20));if(Do("Fell every creature"))CheatDeeds.Say(CheatDeeds.Slay(9999));
            bool gone=RunManager.Instance.enemiesTemporarilyDisabled;if(Flip("No creatures at all",gone)!=gone)CheatDeeds.Say(CheatDeeds.Empty());
        });
    }
    void World()
    {
        Head("The hour","In a dungeon and at the camp.");
        Many(new[]{6f,9,12,17,19,21.75f,22.5f,23.75f},8,DayClock.Reading,h=>CheatDeeds.Say(CheatDeeds.Hour(h)));
        bool still=DayClock.Rate==0;if(Flip("The clock stands still",still)!=still)DayClock.Rate=still?1:0;
        Head("The tide","The Drowned Cathedral: gates and floating reliquaries open and shut with it.");
        Row(()=>
        {
            void At(string name,float level){if(GUILayout.Button(name,CathedralTide.Force==level?on:button,GUILayout.Height(36)))CheatDeeds.Say(CheatDeeds.Tide(level));}
            At("By the clock",-1);At("Out",0);At("Half",.5f);At("In",1);
        });
        Head("Something happens");
        Many(EventTuning.Live.events,4,e=>e.title,e=>CheatDeeds.Say(CheatDeeds.Happen(e.kind)));
        if(HollowdeepWorks.Live)
        {
            Head("The mines");
            Many(DevPages.All[0].controls(),4,c=>c.name,c=>CheatDeeds.Say(c.run()));
        }
    }
}
#endif
