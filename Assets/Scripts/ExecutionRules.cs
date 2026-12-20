using UnityEngine;

// Tuning for finishing strikes (Resources/ExecutionRules.asset when present; these defaults otherwise).
[CreateAssetMenu(menuName="Dungeon/Execution Rules")]
public sealed class ExecutionRules : ScriptableObject
{
    [Tooltip("Critical multiplier of a finishing strike over the finisher's own scale, before the grip's critical and execution coefficients.")]
    [Min(1)] public float critical=2.2f;
    [Tooltip("Seconds a body that survived a finishing strike stays down before it gathers itself.")]
    [Min(0)] public float composure=.55f;
    [Tooltip("Seconds the skull takes to dissolve after use, timeout or loss of sight.")]
    [Min(.05f)] public float dissolve=.35f;
    [Tooltip("Furthest an opening is marked from, metres.")]
    [Min(1)] public float markRange=14;
    static ExecutionRules live;
    public static ExecutionRules Live{get{if(!live){live=Resources.Load<ExecutionRules>("ExecutionRules");if(!live){live=CreateInstance<ExecutionRules>();live.hideFlags=HideFlags.DontSave;}}return live;}}
}
