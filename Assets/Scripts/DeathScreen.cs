using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// RR-001: every death is met with one clear screen (LootLostCard.cs): what is lost and what is kept by DeathRules, with the
// character's own face beside it. Alone, one button (or Enter) returns to camp; the death is already in the save
// (RunManager.BeginSoloDeath), so closing the game here does not undo it. In a party the button only puts the screen away,
// because the others play on; when no one is left standing it comes back, and the host's button brings everyone home.
public sealed class DeathScreen : MonoBehaviour
{
    static DeathScreen live;
    public static bool Showing=>live && live.shown;
    public const float Delay=1.2f;
    // away: put away by a fallen party member who watches the others.
    bool shown,away,pictured;float since;int scene;
    LootLostCard.Data recap;readonly List<(float at,string key,float gain)> cues=new();
    public static LootLostCard.Data Recap=>Showing?live.recap:null;
    // Trials only: paint the screen as it stands t seconds after the fall was shown (batch mode draws no IMGUI).
    public static void PaintTo(RenderTexture target,float t)
    {
        if(!live || live.recap==null || !target)return;
        UiGuild.Begin(target);
        GL.Clear(true,true,new Color(.12f,.11f,.1f));
        LootLostCard.Draw(t,target.width,target.height,live.recap,t>=Delay);
        UiGuild.End();
    }
    public static void Show()
    {
        if(!live){var go=new GameObject("DeathScreen");DontDestroyOnLoad(go);live=go.AddComponent<DeathScreen>();}
        live.Open(RunManager.Solo?LootLostCard.Mode.Alone:LootLostCard.Mode.Party);
    }
    void Open(LootLostCard.Mode mode)
    {
        shown=true;away=false;since=Time.unscaledTime;scene=SceneManager.GetActiveScene().handle;
        var rm=RunManager.Instance;
        var bag=DungeonParty.Local<Inventory>();
        var zone=FindAnyObjectByType<CaravanZone>();
        recap=LootLostCard.From(bag,zone?zone.CreateSnapshot():null,rm?rm.DeathLossPreview():"",mode);

        cues.Clear();
        // The game over screen's own cues, quieter: the panel, the band landing, a tick for each thing, the total.
        cues.Add((since+.05f,"GoUiSlam",.38f));cues.Add((since+.22f,"GoBandSlam",.55f));
        for(int i=0;i<recap.rows.Count;i++)cues.Add((since+LootLostCard.RowsAt+LootLostCard.RowEvery*i,"GoTick",.2f));
        cues.Add((since+LootLostCard.TotalAt(recap),"GoTick",.35f));
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }
    public static void Confirm()
    {
        if(!Showing)return;
        var mode=live.recap.mode;
        live.shown=false;live.cues.Clear();
        if(mode==LootLostCard.Mode.Party){live.away=true;return;}
        live.Drop();
        if(mode==LootLostCard.Mode.Fallen)RunManager.Instance?.GoToCamp();
        else RunManager.Instance?.ConfirmSoloDeath();
    }
    void Drop(){shown=away=pictured=false;cues.Clear();recap=null;DeathPortrait.Release();GameOverCutaway.Release();}
    void Update()
    {
        if(!shown && !away)return;
        // On their feet again, or already somewhere else: nothing to show.
        var life=DungeonParty.Local<Health>();
        if(life && !life.IsDead || SceneManager.GetActiveScene().handle!=scene){Drop();return;}
        // The last of the party has fallen: only the host can bring everyone home.
        if(recap.mode==LootLostCard.Mode.Party && DungeonParty.Host && !DungeonParty.PeerStanding){Open(LootLostCard.Mode.Fallen);return;}
        if(!shown)return;
        float now=Time.unscaledTime;
        // A few frames after the fall, when the eyes have gone out; the sky behind is there first.
        if(!pictured && now-since>=LootLostCard.FaceAt-.06f){pictured=true;DeathPortrait.Take(life?life.gameObject:null);}
        for(int i=cues.Count-1;i>=0;i--)if(now>=cues[i].at){var c=cues[i];cues.RemoveAt(i);if(AudioCuePlayer.Has(c.key))AudioCuePlayer.Play(c.key,default,Bus.UI,c.gain,false,40);}
        if(now-since>=Delay && (GameKeys.Down(KeyCode.Return) || GameKeys.Down(KeyCode.KeypadEnter) || GameKeys.Down(KeyCode.Space)))Confirm();
    }
    void OnGUI()
    {
        if(!shown || recap==null)return;
        float at=Time.unscaledTime-since;bool ready=at>=Delay;
        var old=GUI.color;var was=GUI.matrix;
        GUI.depth=-100;GUI.color=Color.white;
        // Reduced interface motion: everything in place at once, only the button waits.
        LootLostCard.Draw(UiGuild.ReducedMotion?at+10:at,Screen.width,Screen.height,recap,ready);
        GUI.matrix=was;
        if(ready && GUI.Button(LootLostCard.Measure(Screen.width,Screen.height,recap).DrawnButton,GUIContent.none,GUIStyle.none))Confirm();
        GUI.color=old;
    }
}
