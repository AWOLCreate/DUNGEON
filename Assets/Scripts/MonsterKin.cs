using System;
using UnityEngine;
using UnityEngine.AI;
using Random=UnityEngine.Random;

// Phase IX: what creatures are to one another, where they live, and lying in wait.
// Creature-against-creature blows go through the same Health and strike sweep as blows on players.
// A creature killed by another keeps its corpse; it gives a harvest only if a player's damage took health from it in that
// life (section 37: HarvestRight, enforced by Carvable).
// Section 36: the seven relations, and the bounds that keep creatures from emptying the dungeon among themselves
// (EcologyTuning.conflict: threat and group size, a casualty budget, spacing, a cooldown, yielding, a pursuit limit).
// Prey is the spec's "fearful toward its hunter": it runs from one that is coming for it. Fearful runs from the sight of the
// other kind whether hunted or not. Opportunistic attacks only a rival that is already hurt or badly outnumbered.
// New values are added at the end: the numbers are serialized.
public enum Relation { Neutral, Allied, Territorial, Hostile, Predator, Prey, Fearful, Opportunistic }

[Serializable]
public struct KinRule
{
    public Tribe from,to;
    public Relation how;
    public KinRule(Tribe a,Tribe b,Relation r){from=a;to=b;how=r;}
}

[Serializable]
public sealed class KinTuning
{
    public static KinTuning Live=new();
    public bool enabled=true;
    // How the first tribe treats the second. Its own kind is always allied; anything not listed is left alone.
    public KinRule[] rules=
    {
        new(Tribe.Hound,Tribe.Scavenger,Relation.Predator),
        new(Tribe.Scavenger,Tribe.Hound,Relation.Prey),
        new(Tribe.Brute,Tribe.Scavenger,Relation.Territorial),
        new(Tribe.Brute,Tribe.Hound,Relation.Territorial),
        // Phase X: a Crystalback drives anything off its seam.
        new(Tribe.Crystalback,Tribe.Scavenger,Relation.Territorial),
        new(Tribe.Crystalback,Tribe.Hound,Relation.Territorial),
        new(Tribe.Crystalback,Tribe.Brute,Relation.Territorial),
        // Phase X: a Burrower takes whatever small thing it feels above it, and keeps out of a Crystalback's way.
        new(Tribe.Burrower,Tribe.Scavenger,Relation.Predator),
        new(Tribe.Crystalback,Tribe.Burrower,Relation.Territorial),
        // Phase X: a Deepcrawler drops on anything small enough to carry off.
        new(Tribe.Deepcrawler,Tribe.Scavenger,Relation.Predator),
        new(Tribe.Deepcrawler,Tribe.Burrower,Relation.Predator),
        // Section 36: a Scavenger finishes off a Burrower that something has already brought low, and wants no part of a
        // Crystalback; a Burrower gives a Crystalback's seam a wide berth.
        new(Tribe.Scavenger,Tribe.Burrower,Relation.Opportunistic),
        new(Tribe.Scavenger,Tribe.Crystalback,Relation.Fearful),
        new(Tribe.Burrower,Tribe.Crystalback,Relation.Fearful),
        // Section 34: the dead stand together (a Knight answers a Skeleton's call, and the other way about); a Knight drives the
        // living off the ground it guards; a Spider takes a Bat that comes within reach, and Bats keep clear of Spiders.
        new(Tribe.Skeleton,Tribe.Knight,Relation.Allied),
        new(Tribe.Knight,Tribe.Skeleton,Relation.Allied),
        new(Tribe.Knight,Tribe.Scavenger,Relation.Territorial),
        new(Tribe.Knight,Tribe.Hound,Relation.Territorial),
        new(Tribe.Spider,Tribe.Bat,Relation.Predator),
        new(Tribe.Bat,Tribe.Spider,Relation.Prey),
        // Section 51D.4, the Brood: a Brood Mother and her Spiders are one side; she drives Scavengers off her nest and takes Bats.
        new(Tribe.Broodmother,Tribe.Spider,Relation.Allied),
        new(Tribe.Spider,Tribe.Broodmother,Relation.Allied),
        new(Tribe.Broodmother,Tribe.Scavenger,Relation.Territorial),
        new(Tribe.Broodmother,Tribe.Bat,Relation.Predator),
        new(Tribe.Bat,Tribe.Broodmother,Relation.Prey),
    };
    // A predator takes prey it sees within this range, and is sated for a while after a kill.
    [Min(0)] public float preyRange=9, sated=120;
    // Prey that sees its hunter coming gives ground for this long, from this far.
    [Min(0)] public float shySeconds=3.5f, shyRange=7;
    public Relation Of(Tribe a,Tribe b)
    {
        if(a==b)return Relation.Allied;
        if(enabled)foreach(var r in rules)if(r.from==a && r.to==b)return r.how;
        return Relation.Neutral;
    }
}

public sealed partial class MonsterBrain
{
    // Its quarry is another creature.
    public bool Feud=>Target && Target==feudWith;
    public int Feuds {get;private set;}
    public int Prey {get;private set;}
    public int Moves {get;private set;}
    public int Ambushes {get;private set;}
    public int Sprung {get;private set;}
    public bool Migrating=>migrating;
    public float Side=>side;
    Health feudWith,bitBy;
    float nextRival,satedUntil,shyUntil,migrateBy,lurkBy,lurkLife;
    Vector3 shyFrom,hide;
    bool migrating,ambushed;
    MonsterBrain Rival()
    {
        var rules=KinTuning.Live;
        foreach(var other in group)
        {
            if(other==this || other.Life.IsDead || !other.isActiveAndEnabled)continue;
            var how=rules.Of(data.tribe,other.data.tribe);
            if(how==Relation.Allied || how==Relation.Neutral)continue;
            float d=Flat(other.Pos-Pos).magnitude;
            if(how==Relation.Fearful)
            {
                if(d<rules.shyRange && d>Size+other.Size+1 && Visible(other.Life,false)){shyUntil=Time.time+rules.shySeconds;shyFrom=other.Pos;}
                continue;
            }
            if(how==Relation.Prey)
            {
                // It only runs from a hunter that is coming for it.
                if(other.Target==Life && d<rules.shyRange && d>Size+other.Size+1 && Visible(other.Life,false)){shyUntil=Time.time+rules.shySeconds;shyFrom=other.Pos;}
                continue;
            }
            if(how==Relation.Territorial && (data.territory<=0 || Flat(other.Pos-Origin).magnitude>data.territory))continue;
            if(how==Relation.Predator && (Time.time<satedUntil || d>rules.preyRange))continue;
            if(!Dares(other,how))continue;
            if(Visible(other.Life,false) && PopulationLedger.FeudBegins())return other;
        }
        return null;
    }
    // Every frame, after it has looked about.
    void Kin()
    {
        // Met something on the road: it makes its stand where it is.
        if(migrating && Target){migrating=false;Origin=Pos;}
        Doors();
        if(!Feud)return;
        if(Target.IsDead)
        {
            Prey++;satedUntil=Time.time+KinTuning.Live.sated;
            // A rest after a kill, except for one holding its own ground: home range is what limits that.
            if(!Target.TryGetComponent<MonsterBrain>(out var slain) || KinTuning.Live.Of(data.tribe,slain.data.tribe)!=Relation.Territorial)feudRest=Time.time+EcologyTuning.Live.conflict.cooldown;
            return;
        }
        if(Committed)return;
        if(Time.time>=nextRival)
        {
            nextRival=Time.time+.3f;
            // An adventurer in view matters more than a squabble.
            Health best=null;float top=float.MinValue;
            foreach(var p in LivingPlayers.Bodies)
            {
                if(!p.TryGetComponent<Health>(out var h) || h.IsDead || !Visible(h,false))continue;
                float s=Appeal(h);
                if(s>top){top=s;best=h;}
            }
            if(best)
            {
                Calm();
                Choose(best,1.1f);Seen=true;
                Enter(HuntState.Alert);Call();
                return;
            }
        }
        if(Bounded())return;
        // An intruder that has left its ground, and never hurt it, is let go.
        if(KinTuning.Live.Of(data.tribe,Target.GetComponent<MonsterBrain>().data.tribe)==Relation.Territorial && Target!=bitBy &&
            Flat(Target.transform.position-Origin).magnitude>data.territory*1.15f)
        {
            Target=null;Seen=false;Calm();Enter(HuntState.Return);
        }
    }
    // Struck by another creature: whatever it was doing, it defends itself, unless an adventurer already has its attention.
    void Bitten(CombatImpact hit)
    {
        if(!hit.source || Life.IsDead || !hit.source.TryGetComponent<MonsterBrain>(out var foe) || foe==this)return;
        bitBy=foe.Life;
        // Beaten and running: it does not turn round for one more blow.
        if(Time.time<yieldUntil)return;
        if(Target && !Feud || Target==foe.Life)return;
        if(migrating){migrating=false;Origin=Pos;}
        feudWith=foe.Life;Feuds++;
        Choose(foe.Life,1.5f);
    }
    // Without a target: rivals, hunters and the road to a new den come before idle wandering.
    bool Quarrel()
    {
        if(DungeonParty.Guest)return false;
        if(Time.time>=nextRival && KinTuning.Live.enabled && Time.time>=feudRest && Tier<SimTier.Simple)
        {
            nextRival=Time.time+.4f;
            var rival=Rival();
            if(rival)
            {
                feudWith=rival.Life;Feuds++;
                Choose(rival.Life,2);Seen=true;
                Enter(HuntState.Alert);
                return true;
            }
        }
        if(Time.time<shyUntil)
        {
            var away=Flat(Pos-shyFrom);
            if(State!=HuntState.Flee)Enter(HuntState.Flee);
            Go(Pos+(away.sqrMagnitude>.01f?away.normalized:-transform.forward)*3,data.speed);
            return true;
        }
        if(State==HuntState.Flee)Enter(HuntState.Idle);
        if(!migrating){if(State==HuntState.Migrate)Enter(HuntState.Idle);return false;}
        // Something to listen to or pick up comes first; the road is taken up again afterwards.
        if(State!=HuntState.Idle && State!=HuntState.Patrol && State!=HuntState.Migrate)return false;
        if(Flat(Origin-Pos).magnitude<1 || Time.time>migrateBy || Stalled())
        {
            // Too long on the road: it settles where it has got to.
            if(Flat(Origin-Pos).magnitude>=1)Origin=Pos;
            migrating=false;
            Enter(HuntState.Idle);
            return false;
        }
        if(State!=HuntState.Migrate)Enter(HuntState.Migrate);
        Go(Origin,data.speed*.5f);
        return true;
    }
    public static bool Fits(MonsterDefinition kind,Vector3 at,out Vector3 spot)=>HuntSpawner.Space(at,kind.radius,kind.height,out spot);
    // A living, unoccupied creature takes a new den and walks there. Nothing is created and nothing dead moves.
    public bool Resettle(Vector3 den,float within=150)
    {
        if(Life.IsDead || Target || Committed || migrating || DungeonParty.Guest || !isActiveAndEnabled)return false;
        if(State==HuntState.Flinch || State==HuntState.Stagger)return false;
        if(!Fits(data,den,out var spot))return false;
        // Where there is a walkable mesh, the whole way has to be on it.
        if(NavMesh.SamplePosition(Pos,out var a,1.5f,NavMesh.AllAreas))
        {
            var way=new NavMeshPath();
            if(!NavMesh.SamplePosition(spot,out var b,1.5f,NavMesh.AllAreas) || !TrapPaths.Path(this,a.position,b.position,way) ||
                way.status!=NavMeshPathStatus.PathComplete)return false;
        }
        if(Carrying)Fumble();
        wanted=null;
        Origin=spot;migrating=true;migrateBy=Time.time+within;Moves++;stallAt=0;
        return true;
    }
    // First sight of a quarry that is not on top of it: slip behind something solid and wait for it to come close.
    bool Ambush(Vector3 diff,float range)
    {
        if(data.ambush<=0 || ambushed || Feud || Committed || Fled || State!=HuntState.Alert && State!=HuntState.Pursue)return false;
        ambushed=true;
        if(range<data.ambush+2)return false;
        // Stared at from near by, hiding fools nobody.
        if(range<9 && Vector3.Dot(Flat(Target.transform.forward).normalized,-diff.normalized)>.6f)return false;
        var chest=Target.transform.position+Vector3.up*1.2f;
        float best=float.MaxValue;bool found=false;
        for(int ring=0;ring<3;ring++)
            for(int i=0;i<10;i++)
            {
                var probe=Pos+Quaternion.Euler(0,i*36+ring*18,0)*Vector3.forward*(2.2f+ring*1.6f);
                if(!Fits(data,probe,out var spot) || Flat(spot-probe).magnitude>.9f || Mathf.Abs(spot.y-Pos.y)>1)continue;
                if(Flat(spot-Target.transform.position).magnitude<data.ambush*.6f)continue;
                var eye=spot+Vector3.up*data.height*.73f;
                if(!Hidden(eye,chest) || !Hidden(spot+Vector3.up*.3f,chest))continue;
                float cost=Flat(spot-Pos).magnitude;
                if(cost>=best)continue;
                best=cost;hide=spot;found=true;
            }
        if(!found)return false;
        Ambushes++;
        lurkBy=Time.time+data.ambushSeconds;lurkLife=Life.CurrentHealth;
        Enter(HuntState.Ambush);
        return true;
    }
    bool Hidden(Vector3 from,Vector3 to)
    {
        int n=Physics.RaycastNonAlloc(from,to-from,obstacles,(to-from).magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)
        {
            var c=obstacles[i].collider;
            if(!c.GetComponentInParent<Health>() && !c.GetComponentInParent<LootItem>())return true;
        }
        return false;
    }
    // Behind its cover. It knows only where it last saw or heard them; it springs when that place is close.
    bool Lurk()
    {
        if(Rallying())return true;
        if(State!=HuntState.Ambush)return false;
        lost=Mathf.Max(lost,Time.time+1);
        bool hurt=Life.CurrentHealth<lurkLife;
        if(hurt || Flat(last-Pos).magnitude<data.ambush)
        {
            if(!hurt){Sprung++;Voice("Alert",.5f);}
            Provoked=true;
            Enter(HuntState.Pursue);
            return false;
        }
        if(Time.time>lurkBy){Enter(HuntState.Position);return false;}
        if(Flat(hide-Pos).magnitude>.4f)Go(hide,data.speed*.85f);
        else{Turn(Flat(last-Pos),data.turnSpeed*.5f);Go(Pos,0,false);}
        return true;
    }
}

// Doors. One that can work a latch lets itself through an ordinary shut door; the rest worry at it and give up.
public sealed partial class MonsterBrain
{
    public int Doorways {get;private set;}
    public int Balked {get;private set;}
    float nextDoor,doorSince=-1;
    // Its voice, for an event that wants the party to hear it coming.
    public void Bay(){Voice("Alert",.7f);FxBeast.Howl(this);}
    void Doors()
    {
        if(Time.time<nextDoor || DungeonGate.Gates.Count==0 || DungeonParty.Guest)return;
        nextDoor=Time.time+.2f;
        if(Committed || State==HuntState.Idle || State==HuntState.Patrol || State==HuntState.Listen || State==HuntState.Warn || State==HuntState.Ambush){doorSince=-1;return;}
        DungeonGate ahead=null;
        var want=Flat(Goal-Pos);
        foreach(var gate in DungeonGate.Gates)
        {
            if(gate.IsOpen || gate.Opening>.6f)continue;
            var local=gate.transform.InverseTransformPoint(Pos);
            if(Mathf.Abs(local.x)>gate.size.x*.5f+.3f || Mathf.Abs(local.z)>Size+1.3f || local.y<-1 || local.y>gate.size.y)continue;
            // It has to be in the way of where it is going.
            var to=Flat(gate.transform.position-Pos);
            var through=Flat(gate.transform.forward)*-Mathf.Sign(local.z);
            if(want.sqrMagnitude<.01f || Vector3.Dot(want.normalized,through)<.25f)continue;
            ahead=gate;break;
        }
        if(!ahead){doorSince=-1;return;}
        if(ahead.Admit(this)){Doorways++;doorSince=-1;return;}
        if(doorSince<0){doorSince=Time.time;return;}
        if(Time.time-doorSince<2.5f)return;
        // It cannot get through, and what it wanted is on the other side.
        doorSince=-1;Balked++;
        if(migrating){migrating=false;Origin=Pos;}
        Target=null;Seen=false;Calm();Suspicion=0;
        Enter(HuntState.Return);
    }
}

// Section 36: bounded conflict. Who dares start a fight, when the loser gives up, and when the winner lets it go.
public sealed partial class MonsterBrain
{
    public int Yields {get;private set;}
    public int Spared {get;private set;}
    public int Declined {get;private set;}
    public bool Yielding=>Time.time<yieldUntil;
    float feudRest,yieldUntil;
    // Section 36.2: seconds this creature still leaves others alone after its last fight (ConflictRules.cooldown).
    public float FeudRest=>Mathf.Max(0,feudRest-Time.time);
    // The health of a creature and of its kin standing with it.
    float SideStrength(float range)
    {
        float sum=0;
        foreach(var peer in group)
            if(!peer.Life.IsDead && peer.data.tribe==data.tribe && (peer==this || (peer.Pos-Pos).sqrMagnitude<=range*range))sum+=peer.Life.CurrentHealth;
        return sum;
    }
    // Threat and group size: it does not start what it expects to lose, an opportunist wants a rival already brought low,
    // and once the day's casualty budget is spent nothing new starts at all.
    bool Dares(MonsterBrain other,Relation how)
    {
        var c=EcologyTuning.Live.conflict;
        if(!PopulationLedger.CasualtiesLeft){Declined++;return false;}
        float mine=SideStrength(c.sideRange),theirs=other.SideStrength(c.sideRange);
        // Its own ground is defended whatever the odds (home range is the limit there); anything else is weighed.
        if(how!=Relation.Territorial && mine<theirs*c.threatRatio){Declined++;return false;}
        if(how==Relation.Opportunistic && other.Life.CurrentHealth>other.Life.maxHealth*c.opportunity && mine<theirs*2){Declined++;return false;}
        return true;
    }
    // In a fight with another creature. True when the fight was ended here.
    public int Outmatched {get;private set;}
    bool Bounded()
    {
        var c=EcologyTuning.Live.conflict;
        if(!Target.TryGetComponent<MonsterBrain>(out var foe))return false;
        var how=KinTuning.Live.Of(data.tribe,foe.data.tribe);
        bool spent=!PopulationLedger.CasualtiesLeft;
        // Retreat: brought low by a rival that is still on it, it breaks off (a hunter does not run from its own prey).
        if(how!=Relation.Predator && foe.Target==Life && Life.CurrentHealth<=Life.maxHealth*c.yieldAt)
        {
            Yields++;
            yieldUntil=feudRest=Time.time+c.cooldown;
            shyUntil=Time.time+KinTuning.Live.shySeconds*2;shyFrom=foe.Pos;
            Target=null;Seen=false;Calm();
            return true;
        }
        // Losses change the plan (section 36): what it dared with its pack about, it gives up when the pack is gone.
        // Not prey at bay: what is being hunted has no fight to give up, and fights back as it always did.
        if(how!=Relation.Predator && how!=Relation.Territorial && KinTuning.Live.Of(foe.data.tribe,data.tribe)!=Relation.Predator && SideStrength(c.sideRange)<foe.SideStrength(c.sideRange)*c.threatRatio*c.lossShare)
        {
            Yields++;Outmatched++;
            yieldUntil=feudRest=Time.time+c.cooldown;
            shyUntil=Time.time+KinTuning.Live.shySeconds*2;shyFrom=foe.Pos;
            Target=null;Seen=false;Calm();
            return true;
        }
        // The winner lets a beaten rival go. A predator keeps after its meal unless the budget is spent.
        // Pursuit limit: nobody follows a squabble far from its own den, unless it was the one bitten.
        // A hunter that has its prey bleeding (under half its health) follows to the end of its leash, not the squabble's share of it.
        bool blooded=how==Relation.Predator && foe.Life.CurrentHealth<foe.Life.maxHealth*.5f;
        bool far=Target!=bitBy && Flat(Target.transform.position-Origin).magnitude>Leash*(blooded?1:c.pursuitShare);
        if(foe.Yielding && (how!=Relation.Predator || spent) || far)
        {
            Spared++;
            feudRest=Time.time+c.cooldown;
            Target=null;Seen=false;Calm();Enter(HuntState.Return);
            return true;
        }
        return false;
    }
}
