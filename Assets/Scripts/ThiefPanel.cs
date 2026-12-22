using System.Linq;
using UnityEngine;

// Talents and the stealth bar (Art/PhaseX/Thief/PLAN.md), for any character:
//   an eye at the bottom of the screen that says whether you are hidden, seen or hunted, with the tools in the pack;
//   U opens Talents, for every character: renown, talent points and the branches (ThiefLedger).
public sealed class ThiefPanel : MonoBehaviour
{
    public static ThiefPanel Live {get;private set;}
    public bool Open {get;private set;}
    string notice="";int tab;
    Vector2 talentScroll;
    CursorLockMode savedLock;bool savedVisible;
    GUIStyle label,small,smallText,title,button;
    static readonly Color Ink=new(.06f,.052f,.045f,.92f), Slate=new(.12f,.105f,.09f,.95f), Brass=new(.86f,.72f,.42f), Pale=new(.85f,.85f,.82f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if(Live)return;
        var go=new GameObject("ThiefPanel");
        DontDestroyOnLoad(go);
        Live=go.AddComponent<ThiefPanel>();
    }
    static PlayerAttack Me=>DungeonParty.Local<PlayerAttack>();
    static CombatController Combat=>Me?Me.GetComponent<CombatController>():null;

    // What the creatures around make of you: Hunted (something is after you), Seen (standing or lit), Hidden.
    public static string Eye(PlayerAttack me)
    {
        if(!me)return "";
        bool hunted=Object.FindObjectsByType<MonsterBrain>().Any(m=>m.Life && !m.Life.IsDead && m.Target && m.Target.transform==me.transform
            && (m.transform.position-me.transform.position).sqrMagnitude<900);
        return hunted?"Hunted":ThiefArts.Hidden(me)?"Hidden":"Seen";
    }
    public void Toggle()
    {
        var combat=Combat;
        if(!combat)return;
        if(Open){Close();return;}
        if(combat.MenuOpen || !combat.TryOpenMenu())return;
        Open=true;combat.MenuOpen=true;notice="";
        savedLock=Cursor.lockState;savedVisible=Cursor.visible;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        AudioCuePlayer.UI("PackOpen");
    }
    public void Close()
    {
        if(!Open)return;
        Open=false;
        var combat=Combat;
        if(combat)combat.MenuOpen=false;
        Cursor.lockState=savedLock;Cursor.visible=savedVisible;
        AudioCuePlayer.UI("PackClose");
    }
    void Update()
    {
        var combat=Combat;
        if(Open && (!combat || !combat.MenuOpen)){Open=false;return;}
        if(CharacterSkills.Preset!=StartingPreset.None)ThiefLedger.Start(CharacterSkills.Preset);
        var done=ItemLore.Tick(combat);
        if(done!=null){notice=done;if(combat)combat.Announce(done);}
        if(DungeonParty.Menu)return;
        if(GameKeys.Down(KeyCode.U))Toggle();
        else if(Open && GameKeys.Down(KeyCode.Escape))Close();
    }
    void Styles()
    {
        if(label!=null)return;
        label=new GUIStyle(GUI.skin.label){fontSize=15,wordWrap=true,normal={textColor=Pale}};
        small=new GUIStyle(label){fontSize=12,normal={textColor=Brass}};
        smallText=new GUIStyle(label){fontSize=11};
        title=new GUIStyle(label){fontSize=24,fontStyle=FontStyle.Bold,normal={textColor=Brass}};
        button=new GUIStyle(GUI.skin.button){fontSize=13,wordWrap=true};
    }
    static void Fill(Rect r,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
    void OnGUI()
    {
        if(SettingsMenu.Live && SettingsMenu.Live.Open)return;
        var me=Me;
        if(!me)return;
        Styles();
        var matrix=GUI.matrix;
        float s=Open?Mathf.Min(Screen.width/1160f,Screen.height/760f,GameSettings.Scale):Screen.height/1080f;
        GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
        float w=Screen.width/s;
        if(!Open && Sneaky(me) && !(me.TryGetComponent<InventoryPanel>(out var pack) && pack.IsOpen))Hud(me,w);
        if(Open)Ledger(w,Screen.height/s);
        GUI.matrix=matrix;
    }
    void Hud(PlayerAttack me,float w)
    {
        var bag=me.GetComponent<Inventory>();
        string eye=Eye(me);
        var r=new Rect(w*.5f-170,1080-150,340,30);
        Fill(r,Ink);
        Fill(new Rect(r.x,r.y,6,r.height),eye=="Hunted"?new Color(.8f,.2f,.15f):eye=="Hidden"?new Color(.3f,.45f,.75f):new Color(.75f,.65f,.3f));
        int N(string id)=>bag?bag.items.Where(i=>i.definition && i.definition.id==id).Sum(i=>i.quantity):0;
        GUI.Label(new Rect(r.x+14,r.y+5,320,22),$"{eye}   picks {N(ThiefTools.Picks)}  smoke {N(ThiefTools.Smoke)}  caltrops {N(ThiefTools.Caltrops)}",small);
    }
    // The stealth bar shows for a character with Shadowed or Light Fingers, or carrying tools.
    static bool Sneaky(PlayerAttack me)
    {
        var bag=me.GetComponent<Inventory>();
        return ThiefArts.Rank("shadow")>0 || ThiefArts.Rank("fingers")>0 || bag && bag.items.Any(i=>i.definition && i.definition.id is ThiefTools.Picks or ThiefTools.Smoke or ThiefTools.Caltrops);
    }
    // Talents and skills (spec section 44): attributes at the top, then a tab per branch. Each discovered card says
    // whether it is Locked (and what is missing), Eligible (learnable now) or Learned; undiscovered ones are only
    // counted, never shown. Below: the guild's mentors this campaign, Identify and the appraiser.
    void Ledger(float w,float height)
    {
        var r=new Rect(w*.5f-560,(height-720)*.5f,1120,720);
        GuildSheet.Frame(r);
        UiGuild.Heading(r.x+24,r.y+10,"Talents and skills",null,25,1);
        var attrs=string.Join("   ",System.Enum.GetValues(typeof(CharacterStats.Attribute)).Cast<CharacterStats.Attribute>().Select(a=>CharacterStats.Short[(int)a]+" "+ThiefLedger.Attribute(a)));
        GUI.Label(new Rect(r.x+520,r.y+20,576,22),attrs,small);
        GUI.Label(new Rect(r.x+24,r.y+50,1072,44),$"Renown {ThiefLedger.Notoriety}: {ThiefLedger.Unspent} talent point(s) to spend (one per {ThiefLedger.Per} renown, from deeds and finished campaigns). A talent must be discovered before it can be learned; attributes only make it learnable. What you have become: {ThiefLedger.Professions()}.",label);
        var branches=ThiefLedger.Talents.Select(t=>t.branch).Distinct().ToArray();
        tab=Mathf.Clamp(tab,0,branches.Length-1);
        float tw=1072f/branches.Length;
        for(int b=0;b<branches.Length;b++)
        {
            int ranks=ThiefLedger.Talents.Where(x=>x.branch==branches[b]).Sum(x=>ThiefLedger.Talent(x.id));
            if(GuildSheet.Tab(new Rect(r.x+24+b*tw,r.y+100,tw-4,34),branches[b]+(ranks>0?$" ({ranks})":""),tab==b))
            {
                if(tab!=b)talentScroll=Vector2.zero;
                tab=b;
            }
        }
        int n=0;
        var inTab=ThiefLedger.Talents.Where(x=>x.branch==branches[tab]).ToArray();
        var discovered=inTab.Where(x=>ThiefLedger.Discovered(x.id)).ToArray();
        int hidden=inTab.Length-discovered.Length;
        float contentHeight=Mathf.Max(272,Mathf.CeilToInt(discovered.Length/3f)*136+(hidden>0?34:0));
        talentScroll=GUI.BeginScrollView(new Rect(r.x+24,r.y+144,1072,272),talentScroll,new Rect(0,0,1052,contentHeight));
        foreach(var t in discovered)
        {
            var cell=new Rect((n%3)*352,(n/3)*136,344,128);
            UiGuild.Field(cell,.65f,.88f);
            UiGuild.Rule(cell.x+12,cell.y,110,.6f,UiGuild.Lapis);
            int rank=ThiefLedger.Talent(t.id);
            var state=ThiefLedger.StateOf(t.id);
            string kind=t.skill?"Skill":"Talent";
            string stateText=state switch{ThiefLedger.State.Learned=>"Learned",ThiefLedger.State.Eligible=>"Eligible",_=>"Locked: needs "+string.Join(" + ",ThiefLedger.Missing(t))};
            GUI.Label(new Rect(cell.x+10,cell.y+4,330,20),$"{t.name}  ({kind}{(t.ranks>1?$", rank {rank}/{t.ranks}":"")})",small);
            GUI.Label(new Rect(cell.x+10,cell.y+22,330,18),$"Needs {ThiefLedger.Needs(t)}"+(t.grants!=null?"   Teaches "+(AbilityLibrary.Get(t.grants)?.displayName??t.grants):""),smallText);
            GUI.Label(new Rect(cell.x+10,cell.y+40,330,50),t.text,smallText);
            GUI.enabled=state==ThiefLedger.State.Eligible && ThiefLedger.Unspent>0;
            if(GUI.Button(new Rect(cell.x+10,cell.y+92,330,28),state==ThiefLedger.State.Eligible?(ThiefLedger.Unspent>0?(rank>0?"Learn rank "+(rank+1):"Learn")+" (1 point)":"Eligible: no talent points"):stateText,button))
                ThiefLedger.Spend(t.id,out notice);
            GUI.enabled=true;
            n++;
        }
        if(hidden>0)GUI.Label(new Rect(0,((n+2)/3)*136,1052,30),$"{hidden} more in {branches[tab]} not yet discovered. Guild mentors teach a few each campaign; manuals turn up in dungeon chests.",small);
        GUI.EndScrollView();
        var me=Me;var bag=me?me.GetComponent<Inventory>():null;
        // The guild's mentors this campaign.
        int cycle=RunManager.Instance?RunManager.Instance.cycleNumber:1;
        GUI.Label(new Rect(r.x+24,r.y+430,300,30),ItemLore.AtGuild?"Guild mentors this campaign:":"Guild mentors (at the guild):",label);
        int m=0;
        foreach(var t in ThiefLedger.Mentors(cycle))
        {
            bool known=ThiefLedger.Discovered(t.id);
            GUI.enabled=ItemLore.AtGuild && !known && GuildStanding.Current>=t.rank && bag && bag.gold>=t.Price;
            if(GUI.Button(new Rect(r.x+260+m*280,r.y+428,272,32),known?t.name+" (known)":GuildStanding.Current<t.rank?$"{t.name}: from guild rank {t.rank}":$"Study {t.name}: {t.Price} gold",button))ThiefLedger.Study(t.id,bag,out notice);
            GUI.enabled=true;m++;
        }
        // Identify: a deliberate study of one find at a time.
        var unknown=bag?bag.items.Where(i=>i.unknown).Take(3).ToList():new System.Collections.Generic.List<LootItemData>();
        bool canIdentify=ThiefLedger.Has("identify");
        GUI.Label(new Rect(r.x+24,r.y+474,300,30),canIdentify?"Identify (15 mana):":"Unidentified finds:",label);
        if(ItemLore.Studying!=null)
        {
            Fill(new Rect(r.x+260,r.y+478,836,24),Slate);
            Fill(new Rect(r.x+260,r.y+478,836*ItemLore.Progress,24),new Color(.3f,.45f,.75f));
            GUI.Label(new Rect(r.x+270,r.y+480,820,22),"Studying "+ItemLore.Studying.itemName+"...",small);
        }
        else if(unknown.Count==0)GUI.Label(new Rect(r.x+260,r.y+478,836,24),"Nothing unidentified in the pack.",small);
        else for(int i=0;i<unknown.Count;i++)
        {
            var item=unknown[i];
            var at=new Rect(r.x+260+i*280,r.y+472,272,32);
            // At the guild the paid appraiser is open to everyone, Identify or not (QA L4).
            if(canIdentify && !ItemLore.AtGuild){if(GUI.Button(at,$"Study {item.itemName} ({ItemLore.Chance(item)*100:0}%)",button))ItemLore.Begin(Combat,bag,item,out notice);}
            else{GUI.enabled=ItemLore.AtGuild && bag && bag.gold>=ItemLore.GuildFee(item);
                if(GUI.Button(at,ItemLore.AtGuild?$"Appraiser: {item.itemName}, {ItemLore.GuildFee(item)} gold":item.itemName+" (appraiser at the guild)",button))ItemLore.Appraiser(bag,item,out notice);
                GUI.enabled=true;}
        }
        // Decipher a tablet and lift a known curse: skills used here.
        var tablet=bag?bag.items.FirstOrDefault(i=>i.definition && i.definition.id==Professions.Tablet):null;
        var cursed=bag?bag.items.FirstOrDefault(i=>!string.IsNullOrEmpty(i.curse) && i.curseKnown):null;
        if(tablet!=null)
        {
            bool can=ThiefLedger.Has("decipher");GUI.enabled=can && ItemLore.Studying==null;
            if(GUI.Button(new Rect(r.x+24,r.y+512,350,30),can?$"Decipher {tablet.itemName} ({Professions.DecipherChance*100:0}%, 10 mana)":"An ancient tablet: reading it takes Decipher",button))ItemLore.BeginDecipher(Combat,bag,tablet,out notice);
            GUI.enabled=true;
        }
        if(cursed!=null)
        {
            bool can=ThiefLedger.Has("uncurse");GUI.enabled=can;
            if(GUI.Button(new Rect(r.x+384,r.y+512,350,30),can?$"Lift the curse on {cursed.itemName} (25 mana)":cursed.itemName+": the chaplain at the workbench lifts curses",button))Professions.Uncurse(Combat,bag,cursed,out notice);
            GUI.enabled=true;
        }
        if(ThiefLedger.Has("appraise") && bag)GUI.Label(new Rect(r.x+744,r.y+516,352,24),$"Appraise: the pack fetches about {ItemLore.Appraise(bag)} gold",small);
        GUI.Label(new Rect(r.x+24,r.y+548,1072,48),notice,label);
        GUI.Label(new Rect(r.x+24,r.y+680,1072,24),"Learned abilities go on the hotbar from the Skills screen (K). Skills here (Identify, Appraise) are used from this screen and take no hotbar slot.    T rob    B smoke    Z caltrops    U or Escape closes",small);
    }
}
