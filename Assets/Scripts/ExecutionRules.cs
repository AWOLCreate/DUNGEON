using System;
using System.Collections.Generic;
using UnityEngine;

// Tuning for finishing strikes, the crimson telegraph and the skull (Resources/ExecutionRules.asset; these defaults when
// the asset is missing). Decision rule 2: every starting value is editable in the Inspector. The family table starts as
// the code defaults (ExecutionVariants); an entry here replaces that family's values. Item overrides give a unique item
// its own finishing strike (R21.2) without new code.
[CreateAssetMenu(menuName="Dungeon/Execution Rules")]
public sealed class ExecutionRules : ScriptableObject
{
    [Header("Finishing strike")]
    [Tooltip("Critical multiplier of a finishing strike over the finisher's own scale, before the grip's critical and execution coefficients (GripProfile).")]
    [Min(1)] public float critical=2.2f;
    [Tooltip("Seconds a body that survived a finishing strike stays down before it gathers itself.")]
    [Min(0)] public float composure=.55f;
    [Tooltip("Scale on the staged timeline (ExecutionSequence: 1.3 s for a standard enemy at 1).")]
    [Range(.6f,1.6f)] public float sequence=1;
    [Tooltip("Strength of the view's guidance toward the execution point during the engagement (0 = never turned).")]
    [Range(0,1)] public float viewGuide=.55f;
    [Tooltip("Camera dip as the body's weight is committed, degrees of pitch.")]
    [Range(0,6)] public float viewDip=2.2f;
    [Tooltip("Seconds the surrounding sound sinks at the impact (enemy attack cues are kept).")]
    [Range(0,.4f)] public float impactDuck=.16f;
    // Share of a boss's health one execution takes where it has no phase line of its own (one phase of three).
    [Range(.1f,.6f)] public float bossPhase=.34f;
    [Header("Execution indicator")]
    [Tooltip("The mark's colour: a dark crimson, with a soft glow behind it.")]
    public Color markColor=new(.62f,.04f,.06f,1);
    public Color markGlow=new(.85f,.05f,.04f,.55f);
    [Tooltip("Seconds the skull takes to dissolve after use, timeout or loss of sight.")]
    [Min(.05f)] public float dissolve=.35f;
    [Tooltip("Furthest an opening is marked from, metres.")]
    [Min(1)] public float markRange=14;
    [Tooltip("Smallest and largest skull on a 1080p screen, pixels (scaled by screen height and HUD scale).")]
    public Vector2 markSize=new(26,64);
    [Header("Crimson telegraph (true unblockables only)")]
    public Color glowColor=new(1,.06f,.04f,1);
    [Tooltip("Rim strength at full danger.")]
    [Min(0)] public float glowStrength=1.8f;
    [Tooltip("Strength of the accent on the striking limb or weapon.")]
    [Min(0)] public float accentStrength=1.4f;
    [Tooltip("Accent size, metres.")]
    [Min(0)] public float accentSize=.2f;

    [Serializable] public sealed class FamilyTuning
    {
        public ExecutionFamily family;
        public string name;
        [Tooltip("Pose in the baked strike library (Art/PhaseVIII/finish.py).")] public string clip;
        [Tooltip("Distance kept from the body's surface at the blow, metres.")] public float standoff;
        [Tooltip("Most the step in may cover, metres.")] public float lunge;
        [Tooltip("Duration factor over the moveset's finisher.")] public float pace=1;
        [Tooltip("Share of the strike at which the blow lands.")] [Range(.1f,.9f)] public float impact=.44f;
        [Tooltip("Local hit-stop at impact, seconds.")] public float stop=.1f;
        [Tooltip("Damage factor.")] public float weight=1;
        [Tooltip("Recovery factor.")] public float recovery=1;
    }
    [Serializable] public sealed class ItemOverride
    {
        [Tooltip("ItemDefinition.id of the unique item.")] public string item;
        public bool replaceFamily;
        public ExecutionFamily family;
        [Tooltip("Own pose (empty keeps the family's).")] public string clip;
        [Tooltip("Own name (empty keeps the family's).")] public string name;
        [Tooltip("Damage factor on top of the family's.")] public float weight=1;
    }
    [Tooltip("Per family values; filled with the code defaults when the asset is made. Missing families use the defaults.")]
    public List<FamilyTuning> families=new();
    public List<ItemOverride> items=new();

    public FamilyTuning Family(ExecutionFamily f){foreach(var t in families)if(t!=null && t.family==f && !string.IsNullOrEmpty(t.clip))return t;return null;}
    public ItemOverride Item(ItemDefinition w){if(!w || string.IsNullOrEmpty(w.id))return null;foreach(var o in items)if(o!=null && o.item==w.id)return o;return null;}
    void Reset(){families=ExecutionVariants.Defaults();}
    static ExecutionRules live;
    public static ExecutionRules Live{get{if(!live){live=Resources.Load<ExecutionRules>("ExecutionRules");if(!live){live=CreateInstance<ExecutionRules>();live.hideFlags=HideFlags.DontSave;}}return live;}}
}
