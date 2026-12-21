using UnityEngine;

// Sections 38-43, Decision rule 2: every starting value of the physical traps in one asset, tunable in the Inspector
// (Assets/Resources/Traps/TrapTuning.asset). Without the asset the same defaults are used.
[CreateAssetMenu(menuName="Dungeon/Trap Tuning",fileName="TrapTuning")]
public sealed class TrapTuning : ScriptableObject
{
    static TrapTuning live;
    public static TrapTuning Live{get{if(!live){live=Resources.Load<TrapTuning>("Traps/TrapTuning");if(!live)live=CreateInstance<TrapTuning>();}return live;}set=>live=value;}
    public bool generate=true;
    [Header("Density (each roll on the trap's own stream; caps per night of growth)")]
    [Range(0,1)] public float pitChance=.4f;
    [Range(0,1)] public float wireChance=.45f;
    [Min(0)] public int maxPitsPerDay=3, maxWiresPerDay=3;
    [Tooltip("When no roll succeeds but a valid site exists, place one anyway (never an invalid one).")]
    public bool atLeastOne=true;
    [Header("Spike pit")]
    [Min(1)] public float pitDepth=2.2f;
    [Min(0)] public int fallDamage=10, spikeDamage=18;
    [Tooltip("Kilograms a weak cover holds (a Scavenger is 32) and a sturdy one (a player is 75 plus the pack).")]
    [Min(1)] public float weakCover=30, sturdyCover=70;
    [Range(0,1)] public float sturdyShare=.35f;
    [Tooltip("Seconds a cover creaks before it goes: quick and slow variants.")]
    [Min(0)] public float quickCrack=.12f, slowCrack=.85f;
    [Range(0,1)] public float quickShare=.5f;
    [Tooltip("Bodies this heavy snap the stakes when they land.")]
    [Min(1)] public float stakesSnap=150;
    [Header("Tripwire")]
    [Min(.05f)] public float wireHeight=.22f;
    [Min(0)] public float wireClearance=.12f;
    [Min(0)] public int deadfallDamage=18;
    [Min(0)] public float deadfallCreak=.35f;
    [Range(0,1)] public float alarmShare=.4f;
    [Range(0,100)] public float alarmLoudness=90;
    [Tooltip("Dexterity at which a tensioned cord can be eased off its peg without releasing it.")]
    [Min(0)] public int easeDexterity=6;
    [Header("Section 41 variants (per kind: Resources/Traps/Variants/<kind>.asset, TrapVariantData)")]
    [Range(0,1)] public float passageVariantChance=.35f, roomVariantChance=.3f;
    [Min(0)] public int maxVariantsPerDay=4;
    [Tooltip("Share of spike pits laid as a plank bridge, with a former expedition's remains, or with a hidden chamber off the cavity.")]
    [Range(0,1)] public float bridgeShare=.2f, remainsShare=.25f, chamberShare=.2f;
    [Tooltip("Metres kept between any two traps.")]
    [Min(0)] public float trapSpacing=6;
    [Tooltip("Chance a passage with rare ground (a long level straight run, a falling grade) gets a variant, and how much more the kinds needing that ground weigh there (crushing walls, net, powder, boulder).")]
    [Range(0,1)] public float rareGroundChance=.7f;
    [Min(1)] public float rareGroundBoost=10;
    [Tooltip("Path cost a creature puts on the floor of a trap its own group laid or knows (NavMesh area \"Trap <tribe>\"; 1 = no detour). Unknown traps cost what plain floor costs, so unaware creatures walk into them.")]
    [Min(1)] public float knownTrapCost=30;
    [Tooltip("Metres from where a creature settled within which it knows the traps (besides those in its whole home room).")]
    [Min(0)] public float homeKnownRadius=8;
    [Header("Protected space")]
    [Min(0)] public float doorClear=4.5f;
    [Tooltip("Half width of the clear lanes kept through a room's middle, door to door.")]
    [Min(0)] public float laneHalf=2.3f;
    [Min(0)] public float passageEndClear=4f;
    [Header("Preparation costs (section 48)")]
    public int wireCost=2, hideCost=2, baitCost=3, barricadeCost=4, netCost=4, pitCost=6;
}
