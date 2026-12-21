using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Sections 19-20: anything a finishing strike can be aimed at. A creature (MonsterBrain) and the Sovereign implement it.
public interface IExecutable
{
    // The least and most of its full health one finishing strike may take, by the weapon's own power. Nought: no rule of its own
    // (a boss then loses a whole phase, CombatExecution.Land).
    Vector2 FinishShare=>Vector2.zero;
    Health Life {get;}
    Transform Root {get;}
    // Vulnerable right now: posture broken, alive, marked executable, not in a scripted invulnerable moment.
    bool Open {get;}
    // When the opening closes on its own (Time.time).
    float OpenUntil {get;}
    // The core the opening is shown over and the finishing blow is delivered to (chest or equivalent).
    Vector3 Core {get;}
    float Radius {get;}
    float Height {get;}
    ExecutionShape Physique {get;}
    // How far the finishing strike may be offered from, as a share of the weapon's reach (MonsterDefinition.finishGap).
    float Gap {get;}
    bool BareHanded {get;}
    // Nothing solid between this point and the body.
    bool InSight(Vector3 from,Transform viewer);
    // AI lock: keep the opening (and the stagger) for up to seconds, once per break. Unhold gives back what was held:
    // landed = the blow arrived and the body gathers itself; otherwise the original recovery is restored.
    void Hold(float seconds);
    void Unhold(bool landed);
    // Boss phase rule: the most a finishing blow may take from this body now. Regular bodies return amount.
    int Cap(int amount);
}

// Nonhumanoid: bodies with no torso of a person or a beast to aim at (crystal hides, burrowers, crawlers, mimics);
// they are finished at their own core joint. Appended last so serialized values keep their meaning.
// Flier: a body carried on wings above the floor it travels (the Gloom Bat): finished upward, never into the ground.
public enum ExecutionShape { Humanoid, Low, Large, Quadruped, Nonhumanoid, Flier }
// Why a finishing strike ended. Completed means it reached its impact and played out.
public enum ExecutionEnd { Completed, Replaced, Disabled, Died, TargetLost, Misaligned, Scene, Disconnected }

// The single authority for execution reservations (host side): one claimant per target. Two players asking for the same
// body in the same frame are settled here: the first reservation wins and the second is refused. Every exit frees it.
// Events are published for presentation (the rig, audio, the skull marker); nothing listening can change the outcome.
public static class ExecutionLedger
{
    // Whether a body still exists: an interface reference to a destroyed component is not null to C#.
    public static bool Exists(IExecutable t)=>t is UnityEngine.Object o?o:t!=null;
    static readonly Dictionary<Health,UnityEngine.Object> holders=new();
    // A player committed to a finishing strike: immunity begins this frame.
    public static event Action<CombatController,IExecutable,ExecutionVariant> Committed;
    // The blow arrived: damage dealt (after the boss phase cap) and whether it killed.
    public static event Action<CombatController,IExecutable,int,bool> Impacted;
    // The finishing strike is over for whatever reason; immunity, reservation and AI lock are already released.
    public static event Action<CombatController,IExecutable,ExecutionEnd> Ended;
    public static int Refused {get;private set;}
    public static int Held=>holders.Count;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Boot()
    {
        holders.Clear();Refused=0;SceneManager.sceneUnloaded-=Unloaded;SceneManager.sceneUnloaded+=Unloaded;
        // Section 26 hook (HitReaction, injury owner): no hit reaction or stagger inside protected execution frames,
        // from commitment to completion or any exit (CombatController.ExecutionImmune).
        HitReaction.Protected=Protected;
    }
    static bool Protected(Component c)=>c && c.TryGetComponent<CombatController>(out var who) && who.ExecutionImmune;
    static void Unloaded(Scene s)
    {
        // A body that went with its scene keeps nothing reserved.
        var gone=new List<Health>();
        foreach(var kv in holders)if(!kv.Key || !kv.Value)gone.Add(kv.Key);
        foreach(var h in gone)holders.Remove(h);
    }
    public static UnityEngine.Object Holder(IExecutable t)
    {
        if(t==null || !t.Life)return null;
        if(holders.TryGetValue(t.Life,out var who))
        {
            if(who)return who;
            holders.Remove(t.Life);   // a destroyed claimant holds nothing
        }
        return null;
    }
    public static bool FreeFor(IExecutable t,UnityEngine.Object who){var h=Holder(t);return !h || h==who;}
    public static bool Reserve(IExecutable t,UnityEngine.Object who)
    {
        if(t==null || !t.Life || !who)return false;
        var h=Holder(t);
        if(h && h!=who){Refused++;return false;}
        holders[t.Life]=who;
        return true;
    }
    public static void Free(IExecutable t,UnityEngine.Object who)
    {
        if(t==null || !t.Life)return;
        if(holders.TryGetValue(t.Life,out var h) && (h==who || !h))holders.Remove(t.Life);
    }
    // Everything a claimant holds (disconnect, death, scene change).
    public static void FreeAll(UnityEngine.Object who)
    {
        var mine=new List<Health>();
        foreach(var kv in holders)if(kv.Value==who || !kv.Value || !kv.Key)mine.Add(kv.Key);
        foreach(var h in mine)holders.Remove(h);
    }
    // Every body that could be finished: creatures and bosses with hurt volumes.
    public static void Candidates(List<IExecutable> into)
    {
        into.Clear();
        foreach(var v in MonsterVolumes.Active)
        {
            if(!v)continue;
            if(v.Brain){into.Add(v.Brain);continue;}
            if(v.TryGetComponent<KistaSovereign>(out var king))into.Add(king);
        }
    }
    public static IExecutable Of(Health h)
    {
        if(!h)return null;
        if(h.TryGetComponent<MonsterBrain>(out var m))return m;
        if(h.TryGetComponent<KistaSovereign>(out var k))return k;
        return null;
    }
    internal static void RaiseCommitted(CombatController c,IExecutable t,ExecutionVariant v)=>Committed?.Invoke(c,t,v);
    internal static void RaiseImpacted(CombatController c,IExecutable t,int amount,bool killed)=>Impacted?.Invoke(c,t,amount,killed);
    internal static void RaiseEnded(CombatController c,IExecutable t,ExecutionEnd why)=>Ended?.Invoke(c,t,why);
}
