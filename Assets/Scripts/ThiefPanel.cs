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
    CursorLockMode savedLock;bool savedVisible;
    GUIStyle label,small,smallText,title,button;
    static readonly Color Ink=new(.06f,.06f,.07f,.92f), Slate=new(.13f,.13f,.15f,.95f), Brass=new(.86f,.72f,.42f), Pale=new(.85f,.85f,.82f);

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
        if(CharacterSkills.Preset!=StartingPreset.None)ThiefLedger.Start();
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
        float s=Screen.height/1080f;
        GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
        float w=Screen.width/s;
        if(Sneaky(me))Hud(me,w);
        if(Open)Ledger(w);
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
    void Ledger(float w)
    {
        var r=new Rect(w*.5f-560,140,1120,640);
        Fill(r,Ink);
        GUI.Label(new Rect(r.x+24,r.y+14,600,34),"Talents",title);
        GUI.Label(new Rect(r.x+24,r.y+52,1072,44),$"Renown {ThiefLedger.Notoriety}. Every {ThiefLedger.Per} renown is a talent point: {ThiefLedger.Unspent} to spend. Any character may learn any talent its attributes allow. Renown comes from deeds below and from finished campaigns.",label);
        var branches=ThiefLedger.Talents.Select(t=>t.branch).Distinct().ToArray();
        tab=Mathf.Clamp(tab,0,branches.Length-1);
        for(int b=0;b<branches.Length;b++)
        {
            int ranks=ThiefLedger.Talents.Where(x=>x.branch==branches[b]).Sum(x=>ThiefLedger.Talent(x.id));
            if(GUI.Toggle(new Rect(r.x+24+b*107,r.y+100,103,30),tab==b,branches[b]+(ranks>0?$" ({ranks})":""),button))tab=b;
        }
        int n=0;
        foreach(var t in ThiefLedger.Talents.Where(x=>x.branch==branches[tab]))
        {
            var cell=new Rect(r.x+24+(n%3)*358,r.y+140+(n/3)*136,350,128);
            Fill(cell,Slate);
            int rank=ThiefLedger.Talent(t.id);
            bool able=ThiefLedger.Attribute(t.need)>=t.min;
            GUI.Label(new Rect(cell.x+10,cell.y+6,330,22),$"{t.name}   {rank}/{t.ranks}   needs {CharacterStats.Short[(int)t.need]} {t.min}"+(t.grants!=null?"   teaches "+(AbilityLibrary.Get(t.grants)?.displayName??t.grants):""),small);
            GUI.Label(new Rect(cell.x+10,cell.y+28,330,60),t.text,smallText);
            GUI.enabled=able && ThiefLedger.Unspent>0 && rank<t.ranks;
            if(GUI.Button(new Rect(cell.x+10,cell.y+92,330,28),rank>=t.ranks?"Learned":!able?$"Needs {CharacterStats.Short[(int)t.need]} {t.min} (you have {ThiefLedger.Attribute(t.need)})":"Learn rank "+(rank+1),button))
                ThiefLedger.Spend(t.id,out notice);
            GUI.enabled=true;
            n++;
        }
        var me=Me;var bag=me?me.GetComponent<Inventory>():null;
        int unknown=bag?bag.items.Count(i=>i.unknown):0;
        GUI.enabled=ThiefLedger.Has("identify") && unknown>0;
        if(GUI.Button(new Rect(r.x+24,r.y+552,300,30),unknown>0?$"Identify {unknown} unknown find(s)":"Nothing unidentified in the pack",button))
            ItemLore.IdentifyAll(bag,out notice);
        GUI.enabled=true;
        GUI.Label(new Rect(r.x+340,r.y+556,756,24),notice,small);
        GUI.Label(new Rect(r.x+24,r.y+596,1072,24),"T rob an unaware creature    B smoke bomb    Z caltrops    E with lockpicks opens locks    U or Escape closes",small);
    }
}
