using System;
using UnityEngine;

// Sections 33-36, 49 and 50: every starting value of the living dungeon in one asset.
// Inspector: Assets/Resources/Ecology/EcologyTuning.asset (Create > Dungeon > Ecology Tuning). Without the asset the
// defaults written here are used, so a build never depends on it.
public enum StimulusClass { Blood, Footsteps, Combat, Equipment, Magic, Traps, Impact, Voice }
public enum SimTier { Full, Reduced, Simple, Abstract }

// Section 34: what one species perceives and how it remembers. Base sight, hearing and memory stay on each
// MonsterDefinition (they are per creature variant); this row scales them and adds what the definition does not have.
[Serializable]
public sealed class SenseRow
{
    public Tribe tribe;
    [Tooltip("The spec archetype this species stands for.")] public string archetype="";
    [Tooltip("Multiplier on the definition's sight. 0: blind (still feels what touches it).")] [Min(0)] public float sight=1;
    [Tooltip("Multiplier on the definition's hearing.")] [Min(0)] public float hearing=1;
    [Tooltip("Weakest sound, 0-1 at the ear, that it reacts to at all.")] [Range(0,1)] public float hearingThreshold;
    [Tooltip("Metres at which it notices a fresh blood deposit. 0: no nose for it.")] [Min(0)] public float smell;
    [Tooltip("Follows a trail deposit to deposit. Off: it only goes to look at one it has smelt.")] public bool tracks;
    [Tooltip("Weakest scent strength (intensity x freshness) it will start on.")] [Min(0)] public float scentFloor=.05f;
    [Tooltip("How much it prefers scent to a sound of equal strength (a sound has to beat this to pull it off a trail).")] [Min(0)] public float scentPreference=1;
    [Tooltip("Multiplier on footfalls, landings and impacts it hears (movement or vibration).")] [Min(0)] public float vibration=1;
    [Tooltip("Multiplier on how fast suspicion builds.")] [Min(0)] public float curiosity=1;
    [Tooltip("Confidence lost per second with no fresher evidence (1 = certain).")] [Min(0)] public float confidenceLoss=.12f;
    [Tooltip("Longest it searches round the last evidence before giving up, seconds.")] [Min(0)] public float searchSeconds=10;
    [Tooltip("Multiplier on the definition's readiness to change target.")] [Min(0)] public float switching=1;
    [Tooltip("Tells its kin when it finds a trail, and they join the search.")] public bool packSearch;
    [Header("Territory (section 35)")]
    [Tooltip("Rooms from its first den it will roam to. 0: stays in its room (guardians, ambushers).")] [Min(0)] public int roamRooms;
    [Tooltip("Seconds of rest between moves, varied by half either way.")] [Min(1)] public float roamEvery=60;
    [Tooltip("Its kin near by move with it.")] public bool packRoam;
    [Tooltip("Multiplier on the definition's leash while it pursues.")] [Min(.1f)] public float pursuit=1;
    [Tooltip("Hurt and running, it makes for living kin within this many metres instead of its den. 0: never.")] [Min(0)] public float seekAllies;
    [Tooltip("Interest in each stimulus class (Blood, Footsteps, Combat, Equipment, Magic, Traps, Impact, Voice). 1 ordinary, 0 ignored.")]
    public float[] interest={1,1,1,1,1,1,1,1};
    public float Interest(StimulusClass c)=>interest!=null && (int)c<interest.Length?interest[(int)c]:1;
    public SenseRow(){}
    public SenseRow(Tribe t,string what){tribe=t;archetype=what;}
}

// Section 49.1: what decides how many creatures a den holds and of which kind (DenRules).
[Serializable]
public sealed class SpawnRules
{
    [Tooltip("Off: every den is one creature of the kind its depth gives, as before these rules.")] public bool enabled=true;
    [Tooltip("Floor area (m2) from which a room is a great hall and its den keeps one more.")] [Min(0)] public float greatHall=1000;
    [Tooltip("Floor area (m2) up to which a room is a close chamber: too small for the heaviest kind.")] [Min(0)] public float closeChamber=250;
    [Tooltip("A passage at least this long (m) may hold a den of its own.")] [Min(0)] public float passageLength=20;
    [Tooltip("Share of such passages that do.")] [Range(0,1)] public float passageChance=.12f;
    [Tooltip("Creatures added to each den for every living player beyond the first (fractions by the seed).")] [Min(0)] public float perExtraPlayer=.5f;
    [Tooltip("Threat a depth band may hold before any room is counted.")] [Min(0)] public float budgetBase=2;
    [Tooltip("Threat a depth band may hold for each of its rooms.")] [Min(0)] public float budgetPerRoom=3.5f;
    [Tooltip("Share by which every further living player widens each band's budget.")] [Min(0)] public float budgetPerExtraPlayer=.5f;
    [Tooltip("Threat of one creature by kind, lightest first.")] public float[] rankThreat={1,2,4};
    [Tooltip("Habitat: a crypt keeps Skeletons (a Grave Knight over them in the deep), a chapel deep down a Grave Knight, a den Spiders, a gallery Bats. Off: every den is one of the biome's three residents.")] public bool habitats=true;
    [Tooltip("Section 51D: dens, nests, crypts and altars stand in the rooms they belong to and can be destroyed.")] public bool sites=true;
    [Tooltip("Damage a den site takes before it falls in.")] [Min(1)] public int siteHealth=70;
}
// Section 36: what keeps creature-against-creature conflict from emptying the dungeon.
[Serializable]
public sealed class ConflictRules
{
    [Tooltip("A side starts a fight only if its strength (health of itself and kin near by) is at least this share of the other side's.")] [Min(0)] public float threatRatio=.6f;
    [Tooltip("Mid-fight, a side whose strength has fallen under this share of the starting threshold (threatRatio) gives up: losses change the plan.")] [Range(0,1)] public float lossShare=.5f;
    [Tooltip("Kin and rivals within this many metres count toward the two sides.")] [Min(0)] public float sideRange=10;
    [Tooltip("An opportunist attacks only a rival at or below this share of its health, or when its side is twice as strong.")] [Range(0,1)] public float opportunity=.5f;
    [Tooltip("A fighter that is not cornered prey breaks off at this share of its health; the winner lets it go.")] [Range(0,1)] public float yieldAt=.35f;
    [Tooltip("Seconds a creature leaves others alone after a fight ends.")] [Min(0)] public float cooldown=75;
    [Tooltip("Seconds between new fights anywhere (encounter frequency).")] [Min(0)] public float spacing=10;
    [Tooltip("Share of the day's initial population that may die to other creatures; past it no new fights start and losers always yield.")] [Range(0,1)] public float casualtyShare=.2f;
    [Tooltip("At least this many such deaths are always allowed.")] [Min(0)] public int casualtyFloor=1;
    [Tooltip("A feud is dropped when the quarry is further than this multiple of the leash from the den.")] [Min(.1f)] public float pursuitShare=.6f;
}

// Section 49: simulation fidelity by distance to the nearest living player. Never by the camera.
[Serializable]
public sealed class TierRules
{
    [Tooltip("Within this many metres of any player: full simulation.")] [Min(1)] public float full=40;
    [Tooltip("Within this: full behaviour, perception at a reduced rate. Beyond: simplified movement between rooms.")] [Min(1)] public float reduced=80;
    [Tooltip("Scan interval multipliers for Reduced and Simple.")] [Min(1)] public float reducedPace=3, simplePace=6;
    [Tooltip("Seconds a creature stays at full fidelity after being hurt or fighting.")] [Min(0)] public float linger=6;
    [Tooltip("Creatures re-tiered each frame (staggered).")] [Min(1)] public int perFrame=6;
    [Tooltip("Metres between tiers before one changes back (no flicker at the edge).")] [Min(0)] public float hysteresis=4;
}

// Section 50: the replenishment experiment. OFF by default.
[Serializable]
public sealed class ReplenishRules
{
    [Tooltip("The experiment switch. Off: nothing is ever added in the day. The game ships with it off.")] public bool enabled=false;
    [Tooltip("Seconds between population evaluations (60-90).")] [Min(1)] public float evaluateEvery=75;
    [Tooltip("Seconds a region waits between reinforcements (8-12 minutes).")] [Min(0)] public float regionCooldown=600;
    [Tooltip("Smallest and largest group (1-3 ordinary creatures).")] [Min(1)] public int groupMin=1, groupMax=3;
    [Tooltip("Nearest a group may arrive to any player, metres (30-45), as well as out of sight.")] [Min(0)] public float playerDistance=38;
    [Tooltip("Seconds a region is left alone after a creature of it is killed (at least 5 minutes).")] [Min(0)] public float clearedProtection=300;
    [Tooltip("Share of the region's initial population that may be replaced in one day (20-30%).")] [Range(0,1)] public float dayBudget=.25f;
    [Tooltip("Living creatures a region may hold, as a share of the day's target (100-110%).")] [Min(0)] public float livingCap=1.05f;
    [Tooltip("The night's target as a share of the initial population: day 1, 2, 3, then 4 onward (100, 110, 120, 130%).")]
    public float[] nightTarget={1,1.1f,1.2f,1.3f};
    [Tooltip("Section 51D. Share of its target a region loses when every den site in it (den, nest, crypt, altar) has been destroyed; one site of several loses its part of that.")] [Range(0,1)] public float siteShare=.6f;
    public float Target(int day)=>nightTarget==null || nightTarget.Length==0?1:nightTarget[Mathf.Clamp(day-1,0,nightTarget.Length-1)];
}

[CreateAssetMenu(menuName="Dungeon/Ecology Tuning")]
public sealed class EcologyTuning : ScriptableObject
{
    public const string Path="Ecology/EcologyTuning";
    static EcologyTuning live;
    public static EcologyTuning Live
    {
        get
        {
            if(live)return live;
            live=Resources.Load<EcologyTuning>(Path);
            if(!live){live=CreateInstance<EcologyTuning>();live.name="EcologyTuning (defaults)";}
            return live;
        }
    }
    // A trial may swap in its own copy and must put the old one back.
    public static EcologyTuning Swap(EcologyTuning other){var was=Live;live=other;return was;}

    [Header("Section 34: species perception (the project's actual species)")]
    public SenseRow[] senses=Defaults();
    [Header("Section 33: tracking")]
    [Tooltip("Seconds between a tracker's looks at the scent records (each creature offsets its own).")] [Min(.05f)] public float smellEvery=.4f;
    [Tooltip("Seconds it stands over a deposit, nose down.")] [Min(0)] public float sniffSeconds=.45f;
    [Tooltip("Furthest from the deposit under its nose that it can pick out the next one, metres.")] [Min(1)] public float hop=7;
    [Tooltip("Metres round the last deposit that it casts about in.")] [Min(1)] public float castRadius=4.5f;
    [Tooltip("Share of a scent that seeps through stone or a shut door (1: walls do not matter, 0: nothing passes).")] [Range(0,1)] public float scentThroughWalls=.4f;
    [Tooltip("Seconds after a death in the next room before the neighbours think of moving in (0: they take no notice).")] [Min(0)] public float vacancyDelay=60;
    [Tooltip("How much more an emptied room draws a roamer than any other empty room.")] [Min(1)] public float vacancyPull=3;
    [Tooltip("A creature knows the traps this near its first den (its home ground) and plans its roaming round them.")] [Min(0)] public float homeGround=45;
    [Tooltip("How wide a berth a roaming route gives a trap the creature knows of, in metres.")] [Min(0)] public float trapBerth=2.5f;
    [Tooltip("Seconds between the sounds a tracking creature makes.")] [Min(.2f)] public float signEvery=2.4f;
    [Tooltip("Seconds it leaves a trail alone after losing it.")] [Min(0)] public float boredSeconds=45;
    [Header("Section 36: conflict")]
    public ConflictRules conflict=new();
    public SpawnRules spawn=new();
    [Header("Section 49: simulation tiers")]
    public TierRules tiers=new();
    [Header("Section 50: replenishment experiment (off by default)")]
    public ReplenishRules replenish=new();

    static readonly SenseRow fallback=new(Tribe.Scavenger,"default");
    public SenseRow Of(Tribe t)
    {
        if(senses!=null)foreach(var r in senses)if(r!=null && r.tribe==t)return r;
        return fallback;
    }
    // The spec's table, on the species this project has. The Skeleton, the Spider and the Undead Knight are creatures of their
    // own (Resources/Hunt); the Brute, the Sentinel and the Deepcrawler, which stood in for them, keep rows of their own.
    // Sight, hearing and vibration multipliers start at 1: each species' strength in those is already in its definition asset
    // (Hound hearing 1.7, Scavenger sight 15 m, Burrower sight 2.2 m and tremor sense 2.6, Deepcrawler tremor sense 0.6), so
    // nothing already tuned is rebalanced here; the rows add the nose, the memory and the territory.
    public static SenseRow[] Defaults()=>new[]
    {
        new SenseRow(Tribe.Hound,"Hollow Hound: strong smell and hearing, pack search, blood tracking")
            {smell=14,tracks=true,scentFloor=.03f,scentPreference=1.6f,confidenceLoss=.09f,searchSeconds=14,
             packSearch=true,roamRooms=3,roamEvery=50,packRoam=true,pursuit=1.8f,interest=new[]{1.6f,1,1,.6f,.8f,.6f,1,1}},
        new SenseRow(Tribe.Scavenger,"Scavenger: good vision, hearing, reasoning, limited direct tracking")
            {smell=3.5f,tracks=false,scentFloor=.3f,scentPreference=.5f,confidenceLoss=.14f,searchSeconds=9,
             switching=1.2f,roamRooms=2,roamEvery=75,pursuit=1.2f,seekAllies=45,interest=new[]{.6f,1,1,1.5f,1.1f,1.3f,1,1}},
        new SenseRow(Tribe.Brute,"Grave Brute: basic sight and hearing, no nose; holds its ground and returns to it")
            {confidenceLoss=.2f,searchSeconds=6,interest=new[]{0,1,1,.6f,.8f,.6f,1,1}},
        new SenseRow(Tribe.Sentinel,"Foundry Sentinel: guards its post, investigates and returns")
            {confidenceLoss=.16f,searchSeconds=8,interest=new[]{0,1,1,1,1.3f,1.2f,1,1}},
        new SenseRow(Tribe.Deepcrawler,"Deepcrawler: feels the rock, drops from above")
            {confidenceLoss=.18f,searchSeconds=6,interest=new[]{0,1,1,.5f,.5f,.8f,1,1}},
        new SenseRow(Tribe.Burrower,"Blind predator: strong sound and scent, no sight")
            {smell=9,tracks=true,scentFloor=.08f,scentPreference=1.2f,confidenceLoss=.14f,searchSeconds=8,
             interest=new[]{1.3f,1,1,.6f,.5f,.6f,1,1}},
        new SenseRow(Tribe.Crystalback,"Seam keeper: ordinary senses, feels the rock, never leaves its seam")
            {confidenceLoss=.2f,searchSeconds=5,interest=new[]{0,1,1,.6f,.8f,.5f,1,1}},
        new SenseRow(Tribe.Skeleton,"Skeleton: basic sight and hearing, no scent tracking")
            {confidenceLoss=.2f,searchSeconds=6,roamRooms=1,roamEvery=95,pursuit=1,interest=new[]{0,1,1,.6f,.8f,.6f,1,1}},
        new SenseRow(Tribe.Spider,"Spider: strong movement and vibration response")
            {sight=.8f,hearing=.7f,vibration=2.2f,curiosity=1.4f,confidenceLoss=.18f,searchSeconds=6,interest=new[]{0,1.8f,1,.4f,.4f,.8f,1.8f,.4f}},
        new SenseRow(Tribe.Knight,"Undead knight: guarded allied territory, predictable patrol and investigation")
            {confidenceLoss=.16f,searchSeconds=8,pursuit=.8f,interest=new[]{0,1,1,1,1.2f,1,1,1}},
        new SenseRow(Tribe.Bat,"Gloom Bat: keen ears, poor eyes; on the wing over anything set in the floor")
            {sight=.6f,hearing=1.4f,hearingThreshold=.02f,curiosity=1.3f,confidenceLoss=.25f,searchSeconds=4,roamRooms=1,roamEvery=45,interest=new[]{0,1,1,.5f,.8f,0,1,1.3f}},
        new SenseRow(Tribe.Broodmother,"Brood Mother (exotic): feels every tread about her nest, never leaves it, calls her brood when hurt")
            {sight=.8f,hearing=.8f,vibration=2.6f,curiosity=.8f,confidenceLoss=.15f,searchSeconds=5,roamRooms=0,pursuit=.6f,interest=new[]{0,1.8f,1,.4f,.4f,.8f,1.8f,.4f}},
        new SenseRow(Tribe.Mimic,"Mimic: waits; no interest in trails"){interest=new[]{0,1,1,1,1,.5f,1,1}},
        new SenseRow(Tribe.Colossus,"Boss: its own hall and rules"){interest=new float[]{0,1,1,1,1,1,1,1}},
    };
    public static StimulusClass ClassOf(NoiseKind k)=>k switch
    {
        NoiseKind.Sneak or NoiseKind.Footstep or NoiseKind.Sprint=>StimulusClass.Footsteps,
        NoiseKind.Whisper or NoiseKind.Voice or NoiseKind.Shout=>StimulusClass.Voice,
        NoiseKind.Drop=>StimulusClass.Equipment,
        NoiseKind.Combat=>StimulusClass.Combat,
        NoiseKind.Magic=>StimulusClass.Magic,
        NoiseKind.Mechanism=>StimulusClass.Traps,
        _=>StimulusClass.Impact,
    };
}
