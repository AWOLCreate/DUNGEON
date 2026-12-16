using System.Collections.Generic;
using UnityEngine;

// A clear warning, heard and seen, when a creature winds up a blow that guarding will not answer:
// one that cannot be blocked at all, or one that can be blocked but not turned aside with a perfect guard.
// It only watches the creatures; it decides nothing about the fight.
public sealed class GuardWarning:MonoBehaviour
{
    public enum Kind {None,Unparryable,Unblockable}
    public static int Warned {get;private set;}     // blows that cannot be blocked
    public static int Cautioned {get;private set;}  // blows that cannot be parried
    public static Kind Current {get;private set;}
    public static string Text=>Current==Kind.Unblockable?"CANNOT BE BLOCKED    /    Move":Current==Kind.Unparryable?"Cannot be parried    /    Block or move":"";
    static GuardWarning live;
    readonly Dictionary<MonsterBrain,(MonsterStrike strike,float began)> told=new();
    Vector3 from;
    float shownUntil;
    GUIStyle face;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(live)return;
        var o=new GameObject("Guard Warning");
        DontDestroyOnLoad(o);
        live=o.AddComponent<GuardWarning>();
    }
    public static Kind Classify(MonsterStrike strike,bool armed,bool canParry)
        =>strike==null?Kind.None:!strike.blockable?Kind.Unblockable:!(canParry && strike.Eligible(armed))?Kind.Unparryable:Kind.None;
    void Update()
    {
        var who=DungeonParty.Local<PlayerAttack>();
        var combat=who?who.GetComponent<CombatController>():null;
        var life=who?who.GetComponent<Health>():null;
        var worst=Kind.None;
        if(combat && life && !life.IsDead)
            foreach(var brain in MonsterBrain.Living)
            {
                if(!brain || brain.Target!=life || brain.Strike==null || brain.State!=HuntState.Prepare && brain.State!=HuntState.Active)continue;
                var kind=Classify(brain.Strike,combat.Weapon,combat.Style && combat.Style.allowParry);
                if(kind==Kind.None)continue;
                if(kind>worst){worst=kind;from=brain.transform.position;}
                // Once for each wind-up.
                float began=Time.time-brain.AttackTime;
                if(told.TryGetValue(brain,out var last) && last.strike==brain.Strike && Mathf.Abs(last.began-began)<.05f)continue;
                told[brain]=(brain.Strike,began);
                // The creature itself sounds the alarm for a blow that cannot be guarded; the quieter caution is for one that can only be blocked.
                if(kind==Kind.Unblockable)Warned++;
                else{Cautioned++;AudioCuePlayer.Play("Warning",brain.transform.position+Vector3.up,Bus.Attacks,.3f);}
            }
        if(worst!=Kind.None){Current=worst;shownUntil=Time.time+.25f;}
        else if(Time.time>=shownUntil)Current=Kind.None;
        if(told.Count>64)told.Clear();
    }
    void OnGUI()
    {
        if(Current==Kind.None || Event.current.type!=EventType.Repaint)return;
        var who=DungeonParty.Local<PlayerAttack>();
        var combat=who?who.GetComponent<CombatController>():null;
        if(!combat || combat.MenuOpen || DungeonParty.Menu)return;
        bool grave=Current==Kind.Unblockable;
        face??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,fontSize=14};
        face.normal.textColor=grave?new Color(1,.36f,.24f):new Color(1,.74f,.34f);
        float w=grave?300:330,x=Screen.width*.5f-w*.5f,y=Screen.height*.5f+46;
        var unscaled=GUI.matrix;
        GUIUtility.ScaleAroundPivot(Vector2.one*GameSettings.HudScale,new Vector2(Screen.width*.5f,y));
        GUI.Box(new Rect(x,y,w,26),GUIContent.none);
        GUI.Label(new Rect(x,y,w,26),Text,face);
        GUI.matrix=unscaled;
        if(!grave)return;
        // A red bar on the side of the screen the blow comes from.
        var saved=GUI.color;
        Vector3 d=who.transform.InverseTransformDirection(from-who.transform.position);
        GUI.color=new Color(1,.2f,.12f,.55f+.3f*Mathf.Sin(Time.unscaledTime*22));
        bool side=Mathf.Abs(d.x)>Mathf.Abs(d.z);
        GUI.DrawTexture(side?new Rect(d.x<0?0:Screen.width-7,Screen.height*.2f,7,Screen.height*.6f):
            new Rect(Screen.width*.2f,d.z>0?0:Screen.height-7,Screen.width*.6f,7),Texture2D.whiteTexture);
        GUI.color=saved;
    }
}
