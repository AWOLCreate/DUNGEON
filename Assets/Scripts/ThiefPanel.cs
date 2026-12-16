using System.Linq;
using UnityEngine;

// The Thief's own screen (Art/PhaseX/Thief/PLAN.md), for a character who began as a Thief:
//   an eye at the bottom of the screen that says whether you are hidden, seen or hunted, with the tools in the pack;
//   U opens the Thief's Ledger: notoriety, talent points and the three talent branches.
public sealed class ThiefPanel : MonoBehaviour
{
    public static ThiefPanel Live {get;private set;}
    public bool Open {get;private set;}
    string notice="";
    CursorLockMode savedLock;bool savedVisible;
    GUIStyle label,small,title,button;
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
        if(!ThiefArts.Active || combat.MenuOpen || !combat.TryOpenMenu())return;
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
        if(Open && (!combat || !combat.MenuOpen || !ThiefArts.Active)){Open=false;return;}
        if(!ThiefArts.Active || DungeonParty.Menu)return;
        if(GameKeys.Down(KeyCode.U))Toggle();
        else if(Open && GameKeys.Down(KeyCode.Escape))Close();
    }
    void Styles()
    {
        if(label!=null)return;
        label=new GUIStyle(GUI.skin.label){fontSize=15,wordWrap=true,normal={textColor=Pale}};
        small=new GUIStyle(label){fontSize=12,normal={textColor=Brass}};
        title=new GUIStyle(label){fontSize=24,fontStyle=FontStyle.Bold,normal={textColor=Brass}};
        button=new GUIStyle(GUI.skin.button){fontSize=13,wordWrap=true};
    }
    static void Fill(Rect r,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
    void OnGUI()
    {
        if(!ThiefArts.Active || SettingsMenu.Live && SettingsMenu.Live.Open)return;
        var me=Me;
        if(!me)return;
        Styles();
        var matrix=GUI.matrix;
        float s=Screen.height/1080f;
        GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
        float w=Screen.width/s;
        Hud(me,w);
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
    void Ledger(float w)
    {
        var r=new Rect(w*.5f-430,170,860,560);
        Fill(r,Ink);
        GUI.Label(new Rect(r.x+24,r.y+16,600,34),"The Thief's Ledger",title);
        GUI.Label(new Rect(r.x+24,r.y+56,812,44),$"Notoriety {ThiefLedger.Notoriety}. Every {ThiefLedger.Per} earns a talent point: {ThiefLedger.Unspent} to spend. Backstabs, picked pockets, opened locks and sprung traps all count.",label);
        var branches=ThiefLedger.Talents.Select(t=>t.branch).Distinct().ToArray();
        for(int b=0;b<branches.Length;b++)
        {
            var col=new Rect(r.x+24+b*278,r.y+112,266,360);
            Fill(col,Slate);
            GUI.Label(new Rect(col.x+12,col.y+8,240,28),branches[b],title);
            int row=0;
            foreach(var t in ThiefLedger.Talents.Where(x=>x.branch==branches[b]))
            {
                var cell=new Rect(col.x+12,col.y+48+row*150,242,140);
                int rank=ThiefLedger.Talent(t.id);
                GUI.Label(new Rect(cell.x,cell.y,242,22),$"{t.name}  {rank}/{ThiefLedger.Ranks}",small);
                GUI.Label(new Rect(cell.x,cell.y+24,242,70),t.text,label);
                GUI.enabled=ThiefLedger.Unspent>0 && rank<ThiefLedger.Ranks;
                if(GUI.Button(new Rect(cell.x,cell.y+98,242,32),rank>=ThiefLedger.Ranks?"Mastered":"Learn rank "+(rank+1),button))
                    ThiefLedger.Spend(t.id,out notice);
                GUI.enabled=true;
                row++;
            }
        }
        GUI.Label(new Rect(r.x+24,r.y+484,812,24),notice,small);
        GUI.Label(new Rect(r.x+24,r.y+514,812,24),"T rob an unaware creature    B smoke bomb    Z caltrops    picks open locks    U or Escape closes",small);
    }
}
