using UnityEngine;

// Sections 44-48, Decision rule 2: every starting value of the intelligent ambushes and the nightly preparation in one
// asset, tunable in the Inspector (Assets/Resources/Ambush/AmbushTuning.asset). Without the asset the same defaults are used.
// The trap component costs (wire, hiding place, bait, barricade, net, pit) live in TrapTuning so there is one price list.
[CreateAssetMenu(menuName="Dungeon/Ambush Tuning",fileName="AmbushTuning")]
public sealed class AmbushTuning : ScriptableObject
{
    static AmbushTuning live;
    public static AmbushTuning Live{get{if(!live){live=Resources.Load<AmbushTuning>("Ambush/AmbushTuning");if(!live)live=CreateInstance<AmbushTuning>();}return live;}set=>live=value;}
    public bool enabled=true;

    [Header("Who plans (section 44)")]
    [Tooltip("Tribes that think as a group: shared knowledge, reserved roles, nightly preparation. Every other creature keeps its own simple triggers.")]
    public Tribe[] thinkers={Tribe.Scavenger};
    [Tooltip("Dens this many rooms apart (or closer) belong to one group.")]
    [Min(0)] public int groupHops=2;
    [Tooltip("Rooms a group knows and can prepare: this many rooms from any of its dens.")]
    [Min(0)] public int territoryHops=3;
    [Tooltip("Members share what they know only within this range, and only with a clear line between them or in the same room.")]
    [Min(0)] public float commRange=14;
    [Tooltip("Seconds between knowledge samples (what each member saw and heard).")]
    [Min(.1f)] public float sampleEvery=.5f;
    [Tooltip("A member below this share of its health takes the Retreat role; a group whose average falls below it does not attack.")]
    [Range(0,1)] public float woundedAt=.5f;
    [Tooltip("Morale lost by the group for each member killed.")]
    [Range(0,1)] public float lossMorale=.25f;
    [Header("Errands on foot (section 44)")]
    [Tooltip("Walking speed of a member on an errand (laying a wire, looking at a body, answering a bell, moving den).")]
    [Min(.5f)] public float errandSpeed=2.2f;
    [Tooltip("An errand not finished in this many seconds is given up.")]
    [Min(5)] public float errandTimeout=90;
    [Tooltip("A survivor that hears an ally die goes to look at the body.")]
    public bool investigateLosses=true;
    [Tooltip("At nightfall, how long the planner waits for members still chasing a party that has left to stand down.")]
    [Min(0)] public float standDownSeconds=8;
    [Tooltip("From this expedition day (section 47: day 5 onward) a group may combine tactics in one place: a bell on a line into a room and a net over that room's floor, so the bell draws the party's pursuers while the net holds whoever runs in.")]
    [Min(2)] public int comboFromDay=5;
    [Header("Section 46 patterns")]
    [Tooltip("A wounded member (under woundedAt) walks back to its den.")] public bool retreatWounded=true;
    [Min(1)] public float lureShowRange=14,lurePace=2.6f,pursuitBreakSeconds=12;
    [Min(.5f)] public float breathPeriod=3.2f;[Min(0)] public float breathRise=.03f,twitchEvery=7,corpseReach=1.7f,corpseStareRange=6,corpseStareSeconds=1.2f;
    [Min(1)] public float stalkSight=18,preyAlone=15;[Range(0,1)] public float preyHealth=.5f;
    [Tooltip("Tactics switched off (designers, trials): candidates of these kinds are listed but rejected.")]
    public string[] disabledKinds=new string[0];

    [Header("Preparation budget (section 48)")]
    [Tooltip("Points per surviving member, before intelligence.")]
    [Min(0)] public float perMember=2;
    [Tooltip("Intelligence multiplier for a thinking tribe.")]
    [Min(0)] public float intelligence=1;
    [Tooltip("Points for a night's work (time): the whole night at the caravan, or the rest of it after a midnight carry-out.")]
    [Min(0)] public int nightTime=1, carriedOutTime=0;
    [Tooltip("Point for reaching more than one room of its territory (access).")]
    [Min(0)] public int access=1;
    [Tooltip("Point for loose things to work with in its territory (local resources: a stash, dropped gear, spoils).")]
    [Min(0)] public int resources=1;
    [Tooltip("Point when its territory already holds a trap of its own or a wire site (infrastructure).")]
    [Min(0)] public int infrastructure=1;
    [Min(0)] public int maxBudget=12;
    [Tooltip("Extinguishing selected lights (the trap costs are in TrapTuning).")]
    public int lightsCost=2;
    [Tooltip("An alarm on a line that is already paid for (a bell cord): components are paid once.")]
    public int alarmCost=1;
    [Tooltip("Most changes all groups together make in one night, and most danger points spent in one room.")]
    [Min(0)] public int maxChangesPerNight=5, localDanger=7;

    [Header("Nights (section 47): what each expedition day may add. Index 0 is day 2 (the first night), the last repeats.")]
    public DayRule[] days=
    {
        new DayRule{label="Day 2: extra wires, relocated patrols, bait, simple coordination",wires=1,relocate=true,bait=true,coordination=1,lights=false,barricade=false,secondary=false,fallback=false,changes=3},
        new DayRule{label="Day 3: group ambushes, reinforced chokepoints, more active tracking",wires=2,relocate=true,bait=true,coordination=2,lights=true,barricade=true,secondary=false,fallback=false,changes=4,tracking=true},
        new DayRule{label="Day 4: secondary traps and fallback positions",wires=2,relocate=true,bait=true,coordination=2,lights=true,barricade=true,secondary=true,fallback=true,changes=5,tracking=true},
        new DayRule{label="Day 5 onward: capped, more sophisticated combinations",wires=2,relocate=true,bait=true,coordination=3,lights=true,barricade=true,secondary=true,fallback=true,changes=5,tracking=true},
    };
    public DayRule Day(int day)=>days==null || days.Length==0?new DayRule():days[Mathf.Clamp(day-2,0,days.Length-1)];

    [Header("Golden Bait archway (section 45)")]
    [Tooltip("Smallest value of a spoil worth laying out as bait.")]
    [Min(0)] public int shinyValue=10;
    [Tooltip("Horizontal reach from the landing zone at which a waiting Scavenger will drop on someone.")]
    [Min(.5f)] public float dropRadius=2.4f;
    [Tooltip("A target looking within this angle of the hider is watching it: no drop unless it is looting.")]
    [Range(5,90)] public float watchedAngle=35;
    [Tooltip("Looking within this angle, in range and in clear sight, for this long exposes the hider.")]
    [Range(2,45)] public float spotAngle=16;
    [Min(0)] public float spotSeconds=.5f, spotRange=16;
    [Tooltip("Light at the hider above this level (LightProbe 0-1), with someone in sight of it, exposes it.")]
    [Range(0,1)] public float lightReveal=.55f;
    [Tooltip("Readable release: the hider shifts, grunts and drops dust for this long before it lets go.")]
    [Min(0)] public float releaseTell=.45f;
    [Tooltip("After landing it gathers itself this long before its brain takes over (then its own alert turn and wind-up).")]
    [Min(0)] public float landRecover=.6f;
    [Tooltip("Seconds between two hiders letting go, so their blows never stack unavoidably.")]
    [Min(0)] public float dropStagger=.8f;
    [Tooltip("Closest and farthest a landing may be from the target (never on top of anyone).")]
    [Min(0)] public float landMin=1.0f, landMax=2.6f;
    [Tooltip("A noise this far from every player and within this range of the hider draws its eye for these seconds (a thrown distraction).")]
    [Min(0)] public float distractRange=12, distractSeconds=2.5f;
    [Tooltip("A hider shot or struck loses its grip: fall damage and stunned seconds on the floor.")]
    [Min(0)] public int knockedFall=8;
    [Min(0)] public float knockedStun=1.6f;
    [Tooltip("Seconds between the waiting clues (dust, a shift of weight, a whisper) while someone is near.")]
    [Min(.5f)] public float clueEvery=4.5f;
    [Min(0)] public float clueRange=14;
}

[System.Serializable]
public sealed class DayRule
{
    public string label="";
    [Min(0)] public int wires;
    public bool relocate,bait;
    [Tooltip("How many coordinated ambushes (Golden Bait, alarm line, dark corridor) all groups may set up this night.")]
    [Min(0)] public int coordination;
    public bool lights,barricade;
    [Tooltip("Secondary traps: re-covering an existing pit cavity, a second line behind the first.")]
    public bool secondary;
    [Tooltip("Fallback positions: survivors keep a place to retreat to near their ambush.")]
    public bool fallback;
    public bool tracking;
    [Min(0)] public int changes;
}
