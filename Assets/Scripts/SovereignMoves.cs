using System.Collections.Generic;
using UnityEngine;

// The Last Sovereign's book of moves, as data (Resources/Kista/Sovereign/Moves.asset, editable in the Inspector).
// An action is what he decides to do: a phase, a range, a weight, a cooldown and a list of beats. A beat is one clip of
// movement with at most one blow in it. The blow's numbers (damage, wind-up, active time, recovery, armour, push) stay
// with every other creature's, in Regent.asset; the beat says which blow, how he moves, and when his aim is locked.
public enum RoyalMotion { Stand, Drag, Rush, Leap, Fracture, Stance, Feint, Cast, Channel, Shove }
public enum RoyalParry { Recoil, Rewind, Continue }
// What became of a blow: nobody was touched by it, it landed, a raised guard took it, or it was turned aside.
public enum RoyalOutcome { Any, Missed, Struck, Blocked, Parried }

[System.Serializable]
public sealed class RoyalBeat
{
    [Tooltip("Blow in Regent.asset, or empty for a harmless movement.")] public string strike="";
    [Tooltip("Clip that carries the beat.")] public string clip="";
    public RoyalMotion motion;
    [Tooltip("Degrees a second he may turn after his target before the lock.")] [Min(0)] public float track=120;
    [Tooltip("Seconds into the beat before he starts to turn after his target.")] [Min(0)] public float trackFrom;
    [Tooltip("Seconds into the beat at which his aim is fixed. After it he only follows through.")] [Min(0)] public float lockAt;
    [Tooltip("What a perfect guard does to him when it does not break his posture.")] public RoyalParry parried;
    [Tooltip("Posture pressure of a perfect guard on this blow, as a multiple of his usual.")] [Min(0)] public float pressure=1;
    [Tooltip("How far an authored step may stretch to reach the target.")] [Min(1)] public float stretch=1;
    [Tooltip("Looks for a new target before this beat (between leaps only).")] public bool retarget;
    [Tooltip("Seconds left at the end of the beat in which he is open. Zero: no opening.")] [Min(0)] public float punish;
}

[System.Serializable]
public sealed class RoyalAction
{
    public string id="",title="";
    [Tooltip("1: only enthroned. 2: only unbound. 0: both.")] [Range(0,2)] public int phase=1;
    [Min(0)] public float near,far=6,cooldown=6,weight=1;
    [Tooltip("Seconds he takes to gather himself afterwards, before he may choose again.")] [Min(0)] public float rest=.8f;
    [Tooltip("Widest angle off his facing at which he may start it.")] [Range(10,180)] public float angle=40;
    [Tooltip("Asks a question of the whole hall: never while another is still being answered.")] public bool major;
    [Tooltip("Only at or below this share of health.")] [Range(0,1)] public float below=1;
    [Tooltip("Never twice in a row.")] public bool ultimate;
    [Tooltip("Needs a clear line to the target.")] public bool sight=true;
    [Tooltip("The plain version is shown once before this one may be chosen.")] public string after="";
    public RoyalBeat[] beats={};
}

// How one movement becomes the next. While a clip runs, a link may take over from the place its blow has left the sword:
// what follows depends on what became of the blow, on where the target stands, and on the phase. A link replaces whatever
// was still to come of the action. Those for a guard or a parry answer at once, the others at their moment in the clip.
[System.Serializable]
public sealed class RoyalLink
{
    [Tooltip("The clip it grows out of.")] public string after="";
    public RoyalOutcome on;
    [Tooltip("1: only enthroned. 2: only unbound. 0: both.")] [Range(0,2)] public int phase;
    [Tooltip("Authored second of that clip at which it may take over. Zero: the instant the blow is guarded or parried.")] [Min(0)] public float at;
    [Min(0)] public float near,far=5,weight=1;
    [Tooltip("Seconds the sword takes from where it is to the first pose of what follows.")] [Min(0)] public float blend=.12f;
    [Tooltip("The azure light catches the blade and turns it.")] public bool caught;
    public RoyalBeat[] beats={};
}

// How a clip was authored (Art/Sovereign/moves.py), copied in by the importer. Not tuning: change the clip instead.
[System.Serializable]
public sealed class RoyalClip
{
    public string name;
    public float length,startup,active,recovery,lift;
    public bool loop;
    public RoyalStep[] steps={};
    [Tooltip("Where the point of the sword is as the blow lands, in his own space.")] public Vector3 plant;
    [Tooltip("What is heard of it, measured from the clip by the importer.")] public RoyalHeard[] heard={};
}
// A moment of a clip that makes a sound of its own: the blade at its fastest (force: metres a second; thrust: how much of it
// is along the blade), or its point meeting the floor.
[System.Serializable] public sealed class RoyalHeard { public float at,force,thrust; public bool floor; }
[System.Serializable] public sealed class RoyalStep { public float start,end,forward,right; }

[CreateAssetMenu(menuName="Dungeon/Sovereign moves")]
public sealed class SovereignMoves : ScriptableObject
{
    [Header("Pace")]
    [Min(0)] public float marchSpeed=3f,strideSpeed=4.5f,sideSpeed=1.7f,backSpeed=1.6f;
    [Tooltip("Distance he likes to keep while he waits.")] public float standNear=2.6f,standFar=4.2f;
    [Tooltip("Actions in a row before a longer breath, and how long it is, by phase.")] public int burstOne=2,burstTwo=4;
    public float breathOne=1.7f,breathTwo=1.5f;
    [Header("The King's Awakening")]
    [Range(.1f,.9f)] public float awakening=.5f;
    [Header("Descent and Falling Kingdom")]
    public float leapHeight=3.6f,waveSpeed=9f,waveNearPush=1.25f,waveFarPush=.45f;
    [Header("Thronebreaker")]
    public float seamSpeed=15f,seamLead=.65f;
    [Header("King's Advance")]
    [Tooltip("Least and most of his full health one finishing strike takes, by the weapon's power.")] public Vector2 finishShare=new(.13f,.24f);
    [Tooltip("How far off he sets himself for the thrust of the Phantom Procession.")] public float thrustFrom=3.9f;
    [Tooltip("No step of an attack brings him nearer than this to the player before him.")] public float bodyRoom=1.7f;
    public float rushSpeed=9f,rushStop=3.1f,rushLane=15f;
    [Header("Royal Reprisal")]
    public float guardFrom=.35f,guardTo=1.2f,guardArc=70f,guardReach=5f,bind=.3f;
    [Range(0,1)] public float guardLeak=.25f;
    [Header("Azure Judgment")]
    public float crescentSpeed=13f;
    [Header("Blades of the Fallen")]
    public int bladesSolo=3,bladesMost=6;
    public float bladeWarning=1.25f,bladeGap=.28f,bladeLinger=1.7f;
    [Header("The Final Coronation")]
    public float ringSpeed=6.5f,ringGap=62f;
    public float[] ringOffsets={0,1.25f,3.15f};
    public float gutter=2.1f;
    [Header("Echoes of Kista")]
    public float echoWarning=1.3f,echoSpeed=11f,echoLane=15f;
    [Header("Shattered Throne")]
    public int panels=7;
    public float panelWarning=1.15f,panelGap=.34f,panelStand=1.1f;
    [Header("Posture")]
    public float breakSeconds=4.6f,heavyInRecovery=1.6f;
    [Header("From one movement to the next")]
    [Tooltip("Most blows in one unbroken string, by phase. The last always plays out its recovery.")] public int stringOne=3,stringTwo=5;
    [Tooltip("Weight of not going on, against the weights of the links, by phase.")] public float restraintOne=1,restraintTwo=.6f;
    [Tooltip("How near a man must be for the shoulder to reach him.")] public float shoveReach=2.35f;
    public RoyalLink[] links={};
    [HideInInspector] public int laid;
    public RoyalAction[] actions={};
    [HideInInspector] public RoyalClip[] clips={};

    Dictionary<string,RoyalClip> byName;
    public RoyalClip Clip(string name)
    {
        if(byName==null || byName.Count!=clips.Length){byName=new();foreach(var c in clips)byName[c.name]=c;}
        return byName.TryGetValue(name,out var found)?found:null;
    }
    public RoyalAction Action(string id)=>System.Array.Find(actions,a=>a.id==id);
    static SovereignMoves live;
    public static SovereignMoves Live=>live?live:live=Resources.Load<SovereignMoves>("Kista/Sovereign/Moves");
}
