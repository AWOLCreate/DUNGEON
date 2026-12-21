using UnityEngine;
using UnityEngine.SceneManagement;

// Save overhaul, spec section 21: the guild seal in the bottom-right corner while the company is written. A dim seal fades
// in, gold engraving fills it from the bottom while the write runs, it glows once when the save was checked on disk, then
// fades away. No text during ordinary play. A failed write is the exception: one plain line beside the seal, until the
// next save succeeds (the game keeps trying). Nothing is shown on the title screen or while the Game Over plays.
public sealed class SaveIndicator : MonoBehaviour
{
    static SaveIndicator live;
    float began=-10,done=-10,shownUntil=-10;bool ok=true,busy;
    public static string Failure {get;private set;}="";
    public static int Shown {get;private set;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if(live)return;
        var go=new GameObject("Save seal");go.hideFlags=HideFlags.HideInHierarchy;DontDestroyOnLoad(go);live=go.AddComponent<SaveIndicator>();
    }
    void OnEnable(){SaveVault.Writing+=Begin;SaveVault.Written+=End;}
    void OnDisable(){SaveVault.Writing-=Begin;SaveVault.Written-=End;}
    void Begin(){if(!busy){began=Time.unscaledTime;busy=true;}}
    void End(bool success)
    {
        busy=false;done=Mathf.Max(Time.unscaledTime,began+.6f);ok=success;Shown++; // the engraving always gets its 0.6 s
        shownUntil=done+(success?1.1f:6f);
        if(success)Failure="";
        else Failure=SaveVault.LastFault==CompanyStore.Fault.Storage?"Not saved: the disk is full. Free some space; the game will try again."
            :"Not saved. Your progress is safe in play; the game will try again shortly.";
    }
    void OnGUI()
    {
        if(Event.current.type!=EventType.Repaint)return;
        if(SceneManager.GetActiveScene().name==TitleScreen.SceneName || GameOver.Running)return;
        float now=Time.unscaledTime;
        bool showing=busy || now<shownUntil || Failure!="";
        if(!showing)return;
        float u=Mathf.Min(Screen.height/900f,Screen.width/1440f);
        float size=46*u;
        var r=new Rect(Screen.width-size-34*u,Screen.height-size-30*u,size,size);
        // Fade in over a fifth of a second, out over half a second after the hold.
        float a=Mathf.Clamp01((now-began)/.2f);
        if(!busy)a=Mathf.Min(a,Mathf.Clamp01((shownUntil-now)/.5f));
        if(Failure!="")a=Mathf.Max(a,.85f);
        // The engraving: gold rises through the seal while writing (eased), full once done.
        float fill=Mathf.Lerp(.12f,1f,1-Mathf.Pow(1-Mathf.Clamp01((now-began)/.6f),2));
        UiGuild.Draw(r,"seal",UiGuild.A(UiGuild.Ink,.55f*a));
        UiGuild.Draw(new Rect(r.x+2*u,r.y+2*u,r.width-4*u,r.height-4*u),"seal",UiGuild.A(UiGuild.Silver,.35f*a));
        var tex=UiGuild.Mark("seal");
        var part=new Rect(r.x+2*u,r.y+2*u+(r.height-4*u)*(1-fill),r.width-4*u,(r.height-4*u)*fill);
        Color gold=ok?UiGuild.Sun:UiGuild.Hex(0xE8644A);
        UiGuild.Draw(part,tex,new Rect(0,0,1,fill),UiGuild.A(gold,.9f*a));
        // The acknowledgement: one soft glow as the save is confirmed.
        float glow=Mathf.Clamp01(1-(now-done)/.45f);
        if(!busy && ok && now>=done && glow>0)UiGuild.Draw(new Rect(r.x-6*u*glow,r.y-6*u*glow,r.width+12*u*glow,r.height+12*u*glow),"seal",UiGuild.A(UiGuild.Sun,.35f*glow*a));
        if(Failure!="")UiGuild.Text(r.x-12*u,r.y+r.height*.5f-10*u,Failure,17*u,UiGuild.Bone,false,1);
    }
}
