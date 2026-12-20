using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// RR-001: a solo death ends the expedition with a clear screen. Shown a second after the fall; it says what is lost and
// what is kept, and one button (or Enter) returns to camp. The death is already in the save (RunManager.BeginSoloDeath),
// so closing the game here does not undo it.
public sealed class DeathScreen : MonoBehaviour
{
    static DeathScreen live;
    public static bool Showing=>live && live.shown;
    public const float Delay=1.2f;
    bool shown;float since;string lost="",kept="";
    GUIStyle body,button;
    public static void Show()
    {
        if(!live){var go=new GameObject("DeathScreen");DontDestroyOnLoad(go);live=go.AddComponent<DeathScreen>();}
        live.Open();
    }
    void Open()
    {
        shown=true;since=Time.unscaledTime;
        var rm=RunManager.Instance;
        string bonuses=rm?rm.DeathLossPreview():"";
        var bag=DungeonParty.Local<Inventory>();
        Lines(bonuses,bag,out lost,out kept);
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }
    // What the screen lists follows DeathRules, the same rules the return to camp applies.
    public static void Lines(string bonuses,Inventory bag,out string lost,out string kept)
    {
        int worn=bag?bag.items.Count(i=>i!=null && i.equipped):0,carried=bag?bag.items.Count(i=>i!=null && !i.equipped):0;
        string Pieces(int n,string one)=>$"{n} {one}{(n==1?"":"s")}";
        var gone=new List<string>();var stay=new List<string>();
        if(DeathRules.purchasedBonuses==OnDeath.Lost)gone.Add(string.IsNullOrWhiteSpace(bonuses)?"Purchased stat bonuses (none were active)":"Purchased stat bonuses: "+bonuses);
        else stay.Add("Purchased stat bonuses");
        (DeathRules.equipment==OnDeath.Lost?gone:stay).Add("What you wear ("+Pieces(worn,"piece")+")");
        (DeathRules.carriedLoot==OnDeath.Lost?gone:stay).Add("What you carry ("+Pieces(carried,"item")+")");
        if(bag)stay.Add(bag.gold+" gold");
        gone.Add("The day");
        lost=string.Join(". ",gone)+".";
        kept=string.Join(". ",stay)+". You wake at camp at full health.";
    }
    public static void Confirm()
    {
        if(!Showing)return;
        live.shown=false;
        RunManager.Instance?.ConfirmSoloDeath();
    }
    void Update()
    {
        if(!shown)return;
        // Revived (development builds) or already away from the dungeon: nothing to show.
        var life=DungeonParty.Local<Health>();
        if(life && !life.IsDead || SceneManager.GetActiveScene().name!="DungeonScene"){shown=false;return;}
        if(Time.unscaledTime-since>=Delay && (GameKeys.Down(KeyCode.Return) || GameKeys.Down(KeyCode.KeypadEnter) || GameKeys.Down(KeyCode.Space)))Confirm();
    }
    void OnGUI()
    {
        if(!shown)return;
        float t=Mathf.Clamp01((Time.unscaledTime-since)/Delay);
        var old=GUI.color;
        GUI.color=new Color(0,0,0,.85f*t);
        GUI.depth=-100;
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
        GUI.color=new Color(1,1,1,t);
        float s=Screen.height/1080f;
        var matrix=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
        float w=Screen.width/s;
        body??=new GUIStyle(GUI.skin.label){fontSize=22,wordWrap=true,alignment=TextAnchor.UpperCenter,normal={textColor=new Color(.9f,.88f,.84f)}};
        button??=new GUIStyle(GUI.skin.button){fontSize=24};
        UiGuild.Field(new Rect(w*.5f-470,270,940,515),1,.94f);
        UiGuild.Draw(new Rect(w*.5f-185,314,340,53),"slash",UiGuild.Ember);
        UiGuild.Text(w*.5f,300,"You died",56,UiGuild.Bone,true,0);
        UiGuild.Rule(w*.5f-205,384,410,1,UiGuild.Sun);
        GUI.Label(new Rect(w*.5f-420,400,840,40),"Alone in the dark, the expedition is over.",body);
        GUI.Label(new Rect(w*.5f-420,470,840,30),"Lost",new GUIStyle(body){fontStyle=FontStyle.Bold});
        GUI.Label(new Rect(w*.5f-420,502,840,60),lost,body);
        GUI.Label(new Rect(w*.5f-420,570,840,30),"Kept",new GUIStyle(body){fontStyle=FontStyle.Bold});
        GUI.Label(new Rect(w*.5f-420,602,840,60),kept,body);
        GUI.enabled=t>=1;
        if(GUI.Button(new Rect(w*.5f-160,700,320,56),"Return to camp   [Enter]",button))Confirm();
        GUI.enabled=true;
        GUI.matrix=matrix;GUI.color=old;
    }
}
