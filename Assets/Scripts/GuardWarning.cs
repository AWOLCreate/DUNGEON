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
    // Section 22: no words. The creature's crimson glow (UnblockableGlow) and its own alarm carry the warning; kept for callers.
    public static string Text=>"";
    static GuardWarning live;
    readonly Dictionary<MonsterBrain,(MonsterStrike strike,float began)> told=new();
    Vector3 from;
    float shownUntil;
    MonsterBrain source;
    MonsterStrike shown;
    // Where the worst current wind-up comes from (secondary cues such as audio may read it).
    public static Vector3 Source=>live?live.from:default;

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
                if(kind>worst){worst=kind;from=brain.transform.position;source=brain;shown=brain.Strike;}
                // Once for each wind-up.
                float began=Time.time-brain.AttackTime;
                if(told.TryGetValue(brain,out var last) && last.strike==brain.Strike && Mathf.Abs(last.began-began)<.05f)continue;
                told[brain]=(brain.Strike,began);
                // The creature itself sounds the alarm for a blow that cannot be guarded; the quieter caution is for one that can only be blocked.
                if(kind==Kind.Unblockable)Warned++;
                else{Cautioned++;AudioCuePlayer.Play("Warning",brain.transform.position+Vector3.up,Bus.Attacks,.3f);}
            }
        if(worst!=Kind.None){Current=worst;shownUntil=Time.time+.25f;}
        // It lingers a moment, but not into the next blow of the same creature: one that grows out of the last leaves no pause between.
        else if(Time.time>=shownUntil || source && source.Strike!=null && source.Strike!=shown)Current=Kind.None;
        if(told.Count>64)told.Clear();
    }
}
