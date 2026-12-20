using System.Collections.Generic;
using UnityEngine;

// Starting values of the casting rules, as tuning proposals to be changed in the Inspector
// (Assets/Resources/Loadout/CastTuning.asset). CastRules reads everything from here.
[CreateAssetMenu(menuName="Dungeon/Cast Tuning",fileName="CastTuning")]
public sealed class CastTuning : ScriptableObject
{
    static CastTuning live;
    public static CastTuning Live
    {
        get
        {
            if(!live)live=Resources.Load<CastTuning>("Loadout/CastTuning");
            if(!live)live=CreateInstance<CastTuning>();
            return live;
        }
    }
    [Tooltip("One short buffer for the whole ability path: a press in the tail of a recovery, another cast or a cooldown is kept this long. Section 17 asks for 0.12 to 0.20 s.")]
    [Range(.05f,.3f)] public float buffer=.15f;
    [Tooltip("A wind-up this long or longer is vulnerable: any blow that lands breaks it. Shorter ones ride out a light blow.")]
    [Min(0)] public float fragileFrom=.5f;
    [Tooltip("Seconds an ability waits after its effect found nowhere to be (the cost is paid back) or its hands stopped fitting at commitment.")]
    [Min(0)] public float failWait=.5f;
    [Tooltip("Seconds an ability waits after its wind-up was interrupted.")]
    [Min(0)] public float interruptWait=1;
    [Tooltip("Least seconds between two refusal sounds.")]
    [Min(0)] public float denySoundEvery=.45f;
    [Tooltip("Abilities that are not a plain Press. Anything not listed is Press, vulnerable only by the length of its wind-up.")]
    public List<CastRule> rules=new()
    {
        // A drain is a channel: the first pull is the whole spell, and it keeps pulling for as long as the key is held.
        new CastRule{id="soul_drain",mode=CastMode.Hold,drain=16,tick=.5f,pulse=.5f},
        // Magical light is a toggle: lit once, it feeds on mana until it is let go or the mana is gone.
        new CastRule{id="mage_light",mode=CastMode.Toggle,drain=.25f},
        // The two slow, committed blows can be held past their wind-up for more weight.
        new CastRule{id="power_strike",mode=CastMode.Charge,chargeTime=1,chargeBonus=.5f},
        new CastRule{id="divine_smite",mode=CastMode.Charge,chargeTime=1,chargeBonus=.5f,fragile=true},
    };
}
