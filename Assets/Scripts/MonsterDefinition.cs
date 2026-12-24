using UnityEngine;

// New kinds are added at the end: the numbers are serialized.
public enum Tribe { Scavenger, Hound, Brute, Crystalback, Burrower, Sentinel, Deepcrawler, Mimic, Colossus, Skeleton, Spider, Knight, Bat, Broodmother,
    // The Drowned Cathedral: its boss (both its bodies), the hermit crabs, the drowned, the eels, the statues and the lights.
    SeaBishop, Relicback, Penitent, SluiceEel, VigilSaint, Votive, Immured }
public enum Defense { Either, WeaponOnly, UnarmedOnly, None }

[System.Serializable]
public class MonsterStrike
{
    public string id, socket;
    public int damage;
    public float minimum, reach, startup, active, recovery, cooldown, advance, turn=35;
    public float radius, stagger, push, opening=1.2f, weight=1;
    // Strength when this blow meets a weapon. Zero never clashes: bites, shockwaves.
    public float clash;
    // While committed, hits worth less than this neither flinch nor stagger. They still hurt and still build posture.
    public float armor;
    [Range(0,1)] public float armorFrom=.35f;
    public LayerMask targets=~0;
    public Defense defense;
    public bool blockable=true;
    // Sweeps its flanks (a tail, a turning body): thrown only at someone beside or behind it, without turning to face them.
    public bool flank;
    // Which flank it can reach: 1 only its left, -1 only its right, 0 either.
    [Range(-1,1)] public int side;
    // The way it goes while it strikes, from the wind-up to the end: metres to its left and ahead, degrees turned to its left, every fifteenth of
    // a second (MonsterLively). None: straight on, by its advance.
    public Vector3[] way={};
    public bool Travels=>way!=null && way.Length>1;
    public AudioClip cue;
    public GameObject effect;
    public float Duration=>startup+active+recovery;
    // How much longer than its clip a variant rests after it (CreatureVariants). The clip keeps time with the blow until it has struck.
    [System.NonSerialized] public float drawn=1;
    float Drawn=>drawn>0?drawn:1;
    // How much of the clip passes in a second of the blow, and how much has passed after t seconds of it.
    public float Pace=>1/(startup+active+recovery/Drawn);
    public float Shown(float t)=>(t<=startup+active?t:startup+active+(t-startup-active)/Drawn)*Pace;
    public bool Eligible(bool armed)=>defense==Defense.Either || defense==(armed?Defense.WeaponOnly:Defense.UnarmedOnly);
}

// What became of a blow: nobody was touched by it, it hurt, a raised guard took it, or it was turned aside.
public enum BlowOutcome { Any, Missed, Struck, Blocked, Parried }
// How one blow grows out of another (Art/Bestiary/beasts/strings.py). What follows starts from where the last one has left the body.
[System.Serializable]
public sealed class MonsterLink
{
    [Tooltip("The blow it grows out of, or Parried: thrown back by a perfect guard, it comes again from there.")] public string after="";
    public BlowOutcome on;
    public string next="";
    [Tooltip("Seconds into the blow (or after the parry) at which it may take over.")] [Min(0)] public float at;
    [Tooltip("Seconds from there until the next one lands.")] [Min(.1f)] public float beat=.4f;
    [Min(0)] public float weight=1;
    [Tooltip("The clip that leads the body over. Empty: it is led over as it moves.")] public string clip="";
}

[System.Serializable]
public class Harvest
{
    public ItemDefinition item;
    [Min(1)] public int min=1,max=1;
    [Range(0,1)] public float chance=1;
    public int firstCycle;
    public bool guaranteed;
}

// A ball of a creature's flesh that a blade can find: on a bone, so far from it to the creature's right, up and ahead as it stands at rest.
[System.Serializable]
public struct Flesh
{
    public string bone;
    public Vector3 at;
    public float radius;
    public BodyPart part;
    // The region known by name that it takes the place of ("ShinL>FootL", "FrillL"); empty for one more.
    public string over;
}

[CreateAssetMenu(menuName="Dungeon/Monster")]
public sealed class MonsterDefinition : ScriptableObject
{
    public Tribe tribe;
    // A kind that wears another kind's body (its rig, hit regions, gait and voice): the Skeleton wears the Scavenger's.
    public bool borrowed;
    public Tribe frame;
    public Tribe Body=>borrowed?frame:tribe;
    // Carried this far above the floor on wings: its body is really up there, so plates, cords and covers never feel it.
    [Min(0)] public float aloft;
    // Whose baked poses it moves by, when not its own name's: a variant is a copy with a name of its own and its origin's body.
    [HideInInspector] public string motion="";
    // What the regions MonsterVolumes knows by name leave uncovered of this body (Art/Bestiary/forge/hits.py).
    public Flesh[] flesh={};
    // Its voice, as a multiple of the pitch of the body it wears.
    [Min(.1f)] public float pitch=1;
    // Whose voice and footfall it has, when not its body's own (a cue prefix: "Burrower").
    public string voice="";
    // Its own kind's, once there are sounds under that name (Art/Sound/Beasts): then it borrows nobody's, and needs no pitch to tell it apart.
    public bool OwnVoice=>AudioCuePlayer.Has((kindName??=tribe.ToString())+"Alert") && AudioCuePlayer.Has(kindName+"Step");
    public float VoicePitch=>OwnVoice?1:pitch;
    public string Voice=>OwnVoice?kindName:string.IsNullOrEmpty(voice)?(bodyName??=Body.ToString()):voice;
    [System.NonSerialized] string bodyName,kindName;
    public string title;
    public GameObject prefab;
    public AnimationClip[] clips;
    public int hp, concurrent=1;
    public float height,radius,speed,poise,poiseDecay=6,resist,carveSeconds;
    public float sight=15, fov=135, memory=4, leash=26, patrol=3, turnSpeed=240;
    // Ears: 0 deaf, 1 ordinary. Share of sight kept in the dark. Extra angle seen only close by.
    // How far beyond its leash a sound may draw it, as a multiple.
    [Min(0)] public float hearing=1;
    [Range(0,1)] public float darkSight=.6f;
    // Phase X: feet that read the rock. 0 feels nothing; 1 feels a tremor as far as it carries (see GroundShake).
    [Min(0)] public float groundSense;
    [Range(0,120)] public float peripheral=35;
    [Min(0)] public float reachOut=1;
    // Picks up unattended valuables within this many metres and carries them to its den. Zero: no interest.
    public bool thief;
    [Min(0)] public float greed=9;
    // Kin within this range are told where an intruder was seen.
    [Min(0)] public float callRange;
    // Breaks off once when its health falls to this share, for this long.
    [Range(0,1)] public float fleeAt;
    [Min(0)] public float fleeSeconds=5;
    // Shadows a quarry at this distance before committing, for at most this long. Zero: goes straight in.
    [Min(0)] public float stalk;
    [Min(0)] public float stalkSeconds=5;
    // Holds this radius round its den: warns an intruder first, and does not follow one out of it. Zero: no ground of its own.
    [Min(0)] public float territory;
    [Min(0)] public float warnSeconds=2.5f,warnRange=7;
    // How near it cares to come before it strikes, in metres from its middle. Zero: arm's length for its size.
    [Min(0)] public float standoff;
    // Slips behind cover at first sight and springs once the quarry is known to be within this many metres. Zero: never lies in wait.
    [Min(0)] public float ambush;
    [Min(0)] public float ambushSeconds=10;
    // Works the latch of an ordinary shut door. Barred and mechanism-driven gates stop everything.
    public bool opensDoors;
    // A light that appears in view draws it this strongly (0: indifferent). Added to suspicion like a sound.
    [Range(0,1)] public float lightCuriosity;
    // Dislike of standing in light, 0-1: a stalker keeps this much further off a lit quarry and will not use a turned back while lit itself.
    [Range(0,1)] public float lightShy;
    // Share of a finishing strike's usual reach that still lands on this body, and whether bare hands can finish it at all.
    [Range(0,1.5f)] public float finishGap=1;
    public bool finishUnarmed=true;
    public bool showHealth=true;
    // Chance to give ground on seeing a strike wound up within reach. Zero never reacts.
    [Range(0,1)] public float caution;
    // How readily it turns to a different player: 0 keeps its first target until it is lost, 2 chases every opening.
    [Range(0,2)] public float fickle=1;
    // Extra pull toward a wounded player, per missing fraction of their health.
    [Min(0)] public float preyOnWounded;
    // May be ended by a finishing strike when broken and nearly dead.
    public bool executable=true;
    // What a hit to each region is worth. Empty uses the tribe's anatomy.
    public PartRule[] parts;
    static readonly PartRule[] scavenger={new(BodyPart.Head,1.5f,1.3f,1.5f),new(BodyPart.Limb,.75f,.8f,.8f)};
    static readonly PartRule[] hound={new(BodyPart.Head,1.4f,1.3f,1.4f),new(BodyPart.Shoulder,1,1.25f,1),new(BodyPart.Hind,.85f,1.1f,1.2f),new(BodyPart.Limb,.75f,.8f,.8f)};
    static readonly PartRule[] brute={new(BodyPart.Head,1.35f,1.25f,1.2f),new(BodyPart.Joint,1.25f,1.4f,1.3f),new(BodyPart.Plate,.6f,.7f,.5f),new(BodyPart.Limb,.8f,.9f,.8f)};
    public PartRule Rule(BodyPart part)
    {
        var rules=parts!=null && parts.Length>0?parts:Body==Tribe.Hound?hound:Body==Tribe.Brute?brute:scavenger;
        foreach(var r in rules)if(r.part==part)return r;
        return PartRule.Even;
    }
    // Seconds a beast holds its nerve after giving ground once, so pressure is never answered by endless retreat.
    [Min(0)] public float nerve=3;
    public MonsterStrike[] attacks;
    // From one blow into the next: which may follow which, how many in one string, the weight of leaving it there against the weights of
    // the links, and how much longer it rests for every blow of a string after the first. No links: one blow at a time.
    public MonsterLink[] links={};
    [Min(1)] public int longest=1;
    [Min(0)] public float restraint=1,breath=.4f;
    // What it does between blows, how far it strays from the straight line as it comes on (metres), and how fast its sideways and backward
    // steps carry it when they are played at their own speed (nought: it has none, and turns to walk).
    public MonsterAntic[] antics={};
    [Min(0)] public float weave,sidePace,backPace;
    // How many times as fast as its clips were made for it goes over the ground: a variant is quicker than its origin, or larger.
    [Min(.1f)] public float tread=1;
    public Harvest[] harvest;
}

public readonly struct CombatImpact
{
    public readonly Transform source;
    public readonly Vector3 point, direction;
    public readonly string id, kind;
    public readonly MonsterStrike strike;
    public readonly int damage;
    public readonly float stagger,push;
    // Region struck and how much of the usual posture pressure the hit carries.
    public readonly BodyPart part;
    public readonly float pressure;
    public CombatImpact(Transform actor,Vector3 contact,string attack,string type,int amount,float stun,float impulse,MonsterStrike monster=null,Vector3 travel=default,
        BodyPart region=BodyPart.Body,float posture=1)
    {
        part=region;pressure=posture;
        source=actor; point=contact; direction=travel.sqrMagnitude>.00001f?travel.normalized:(contact-actor.position).normalized;
        id=attack; kind=type; damage=amount; stagger=stun; push=impulse; strike=monster;
    }
}
