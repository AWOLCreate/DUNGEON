using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Section 33: predators follow evidence. A creature with a nose (EcologyTuning senses: the Hollow Hound, the blind Burrower;
// a Scavenger only goes to look) notices a blood deposit near it, walks to it, sniffs, finds the fresher deposit of the same
// bleeder it can reach, and works along the trail that way. Sight and hearing run all the while and take over the moment
// they find someone. At the last deposit it casts about, loses confidence and gives up.
//
// What it replaces: the Phase IX "crumb" trail, which stored the quarry's own position every 0.4 s and walked that path
// 2.5 s behind. That read live coordinates whether or not anything was bleeding. Nothing in this file reads a quarry's
// transform: every goal is the position of a ScentLedger record (or a point cast round one), and TrailGoal reports each goal
// with the record it came from so a trial can hold it to that.
public sealed partial class MonsterBrain
{
    // Trials switch the nose off to measure the rest.
    public static bool Scenting=true;
    // Frames spent walking a trail, all creatures.
    public static int ScentSteps;
    // Every goal the tracking code walks to: the creature, the goal, and the scent record it is (-1: a cast round the last one).
    public static event Action<MonsterBrain,Vector3,int> TrailGoal;
    // Raised each time a tracking creature makes its sign (the bay on finding a trail, the snuffling while on it).
    public static event Action<MonsterBrain> TrackSign;
    SenseRow senses;
    public SenseRow Senses=>senses??=EcologyTuning.Live.Of(data.tribe);
    public bool Tracking {get;private set;}
    // 1 certain to 0 given up, while tracking.
    public float Confidence {get;private set;}
    // The bleeder whose trail it chose (ScentRecord.owner), kept until the trail is lost: crossing trails do not swap it.
    public int TrailOwner {get;private set;}
    public int Sniffs {get;private set;}
    public int TrailsFound {get;private set;}
    public int TrailsLost {get;private set;}
    public int TrackSigns {get;private set;}
    // The deposit it is on or walking to.
    public ScentRecord Nose=>nose;
    // How sure it still is of a quarry it cannot see: 1 in view, running down over its memory.
    public float TargetConfidence=>!Target?0:Seen?1:Mathf.Clamp01((lost-Time.time)/Mathf.Max(.1f,data.memory));
    ScentRecord nose;
    bool atNose,casting;
    float nextSmell,sniffUntil,nextSign,castUntil,castStep,scentFrom=-1,boredUntil;
    int boredOwner,balkedAt;
    Vector3 castGoal,sniffed;
    static readonly List<ScentRecord> smelt=new();
    static NavMeshPath sniffPath;

    // Each frame of the hunt: a quarry in view ends the tracking (it has what it was looking for).
    void Crumb(){if(Tracking && Target && Seen)EndTrack();}
    void EndTrack(){Tracking=false;casting=false;}
    void LoseTrail()
    {
        Tracking=false;casting=false;TrailsLost++;Confidence=0;
        boredOwner=TrailOwner;boredUntil=Time.time+EcologyTuning.Live.boredSeconds;
        if(!Target){Suspicion*=.4f;Enter(HuntState.Return);}
    }
    // A way on foot from where it stands. Where there is no mesh at all (an open test floor) everything in the open counts.
    static readonly RaycastHit[] between=new RaycastHit[8];
    bool Blocked(Vector3 deposit)
    {
        var from=Eye;var line=deposit+Vector3.up*.25f-from;float far=line.magnitude;
        if(far<.5f)return false;
        int n=Physics.RaycastNonAlloc(from,line/far,between,far-.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)
        {
            var c=between[i].collider;
            if(c.transform.IsChildOf(transform) || c.GetComponentInParent<Health>() || c.GetComponentInParent<LootItem>())continue;
            // Low things (a kerb, a body, a step) do not stop a smell; a wall or a door leaf does.
            if(c.bounds.max.y<from.y+.3f)continue;
            return true;
        }
        return false;
    }
    bool Walkable(Vector3 to)
    {
        if(!NavMesh.SamplePosition(Pos,out var a,1.5f,NavMesh.AllAreas))return true;
        if(!NavMesh.SamplePosition(to,out var b,2,NavMesh.AllAreas))return false;
        sniffPath??=new NavMeshPath();
        return NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,sniffPath) && sniffPath.status==NavMeshPathStatus.PathComplete;
    }
    // The strongest deposit within reach of its nose that it can walk to; of one bleeder if it has chosen one.
    bool Whiff(int owner,Vector3 around,float radius,out ScentRecord best)
    {
        best=default;bool found=false;float top=0,now=Time.time;
        var row=Senses;
        ScentLedger.Near(around,radius,smelt,owner);SmellCount++;
        foreach(var r in smelt)
        {
            if(r.owner==boredOwner && now<boredUntil || r.owner==Life.GetInstanceID())continue;
            float s=ScentLedger.Strength(r,now)*row.Interest(StimulusClass.Blood);
            if(s<row.scentFloor || s<=top)continue;
            // Propagation: scent carries on open air. Through stone or a shut door only a trace seeps (section 34).
            if(Blocked(r.position)){s*=EcologyTuning.Live.scentThroughWalls;if(s<row.scentFloor || s<=top)continue;}
            if(!Walkable(r.position))continue;
            top=s;best=r;found=true;
        }
        return found;
    }
    // The freshest deposit of the same bleeder, newer than the one under its nose, close enough to pick out and walkable.
    bool Fresher(out ScentRecord next)
    {
        next=default;bool found=false;float newest=nose.time;
        float hop=EcologyTuning.Live.hop;
        ScentLedger.Near(nose.position,hop,smelt,TrailOwner);
        foreach(var r in smelt)
        {
            if(r.time<=newest || !Walkable(r.position))continue;
            newest=r.time;next=r;found=true;
        }
        if(found || !casting)return found;
        // Casting about, it may come on the trail again further along.
        ScentLedger.Near(Pos,Senses.smell*.5f,smelt,TrailOwner);
        foreach(var r in smelt)
        {
            if(r.time<=newest || !Walkable(r.position))continue;
            newest=r.time;next=r;found=true;
        }
        return found;
    }
    void BeginTrail(ScentRecord rec,bool caller)
    {
        Tracking=true;TrailOwner=rec.owner;nose=rec;atNose=casting=false;
        Confidence=Mathf.Clamp01(.45f+ScentLedger.Strength(rec,Time.time));
        TrailsFound++;balkedAt=Balked;
        Sign(true);
        if(!caller || !Senses.packSearch || data.callRange<=0)return;
        // Pack search: kin in earshot with nothing better to do take up the same trail.
        foreach(var peer in group)
        {
            if(peer==this || peer.Life.IsDead || peer.Target || peer.Tracking || peer.data.tribe!=data.tribe || peer.Committed)continue;
            if((peer.Pos-Pos).sqrMagnitude>data.callRange*data.callRange)continue;
            if(peer.State!=HuntState.Idle && peer.State!=HuntState.Patrol && peer.State!=HuntState.Return && peer.State!=HuntState.Migrate)continue;
            if(peer.Carrying)peer.Fumble();
            peer.BeginTrail(rec,false);
        }
    }
    // Section 33: the player is told. A bay when the trail is found, a snuffle every couple of seconds on it, and the
    // blood it noses is disturbed where it stands.
    void Sign(bool found)
    {
        nextSign=Time.time+EcologyTuning.Live.signEvery*(found?1:1+Mathf.Repeat(GetInstanceID()*.37f,.5f));
        TrackSigns++;
        if(found)Voice("Alert",.5f);
        else
        {
            var snuffle=AudioCuePlayer.Play(data.tribe+"Idle",Eye,Bus.Voices,.34f,false,70);
            if(snuffle)snuffle.pitch*=1.35f*voicePitch;
        }
        TrackSign?.Invoke(this);
    }
    // Without a quarry: something bled near here.
    bool Smell()
    {
        var row=Senses;
        if(!Scenting || row.smell<=0 || DungeonParty.Guest)return false;
        if(!Tracking)
        {
            if(Time.time<nextSmell)return false;
            if(State!=HuntState.Idle && State!=HuntState.Patrol && State!=HuntState.Return && State!=HuntState.Migrate)return false;
            // Each creature looks on its own beat.
            nextSmell=Time.time+EcologyTuning.Live.smellEvery*ScanPace*(1+Mathf.Repeat(GetInstanceID()*.61f,.5f));
            if(!Whiff(0,Pos,row.smell,out var rec))return false;
            if(migrating){migrating=false;Origin=Pos;}
            BeginTrail(rec,true);
        }
        return Follow();
    }
    // Chasing something it can no longer see: its blood, if it left any, is better than the place it was last seen.
    bool Scent()
    {
        var row=Senses;
        if(!Scenting || row.smell<=0 || !row.tracks || !Target)return false;
        // Identity only: which bleeder's records to read. Never where the quarry is.
        int owner=Target.GetInstanceID();
        if(!Tracking || TrailOwner!=owner)
        {
            if(Time.time<nextSmell)return false;
            nextSmell=Time.time+EcologyTuning.Live.smellEvery;
            if(!Whiff(owner,Pos,row.smell,out var rec) && !Whiff(owner,last,EcologyTuning.Live.hop,out rec))return false;
            BeginTrail(rec,true);
        }
        if(!Follow())return false;
        // What it knows of the quarry is the evidence, and the evidence keeps the hunt alive a little longer.
        last=nose.position;lost=Mathf.Max(lost,Time.time+1);
        return true;
    }
    public int DressingsFound {get;private set;}
    bool Follow()
    {
        var rules=EcologyTuning.Live;var row=Senses;float now=Time.time;
        // A door it could not pass (Doors) or evidence beyond the ground it will cover: the trail is dropped.
        if(Balked!=balkedAt || Flat(nose.position-Origin).magnitude>Leash*Mathf.Max(1,data.reachOut)*1.5f){LoseTrail();return false;}
        if(now>=nextSign)Sign(false);
        // Nose down over a deposit.
        if(now<sniffUntil){Turn(Flat(nose.position-Pos),data.turnSpeed*.5f);return true;}
        if(!atNose)
        {
            if(Flat(nose.position-Pos).magnitude>.7f)
            {
                if(State!=HuntState.Investigate)Enter(HuntState.Investigate);
                // Stuck on the way to it for a long while: it was not reachable after all.
                if(Age>25){LoseTrail();return false;}
                TrailGoal?.Invoke(this,nose.position,nose.id);
                Go(nose.position,data.speed*.8f);
                ScentSteps++;
                return true;
            }
            // A deposit a stride from the last needs no second sniff: it is already on the line.
            bool close=Sniffs>0 && (nose.position-sniffed).sqrMagnitude<2.5f*2.5f;
            atNose=true;Sniffs++;sniffed=nose.position;
            // Evidence changes the plan (section 36): a dressing on the trail says the bleeding was stopped here. It expects little beyond.
            if(nose.kind==ScentKind.Dressing){Confidence*=.4f;DressingsFound++;close=false;}
            sniffUntil=close?now:now+rules.sniffSeconds;
            nextSmell=0;
            HuntCue.Burst(nose.position+Vector3.up*.08f,new Color(.45f,.05f,.04f),4,Vector3.up*.4f);
            if(!close)return true;
        }
        if(row.tracks && now>=nextSmell)
        {
            nextSmell=now+rules.smellEvery*.5f;
            if(Fresher(out var next))
            {
                nose=next;atNose=casting=false;
                Confidence=Mathf.Min(1,Confidence+.2f);
                if(State!=HuntState.Investigate)Enter(HuntState.Investigate);
                return true;
            }
        }
        // The last reliable evidence. It casts about, a little less sure every second.
        Confidence-=row.confidenceLoss*Time.deltaTime;
        if(!casting)
        {
            casting=true;castUntil=now+row.searchSeconds;Searches++;castGoal=Pos;castStep=0;
            Enter(HuntState.Search);
        }
        if(Confidence<=0 || now>castUntil){LoseTrail();return false;}
        if(Flat(castGoal-Pos).magnitude<=.5f)castStep=Mathf.Min(castStep,now);
        if(Flat(castGoal-Pos).magnitude>.5f && now<castStep)
        {
            TrailGoal?.Invoke(this,castGoal,-1);
            Go(castGoal,data.speed*.5f);
            return true;
        }
        Turn(Quaternion.Euler(0,side*70,0)*transform.forward,data.turnSpeed*.35f);
        if(now<castStep+SenseTuning.Live.lookSeconds)return true;
        var spot=UnityEngine.Random.insideUnitCircle.normalized*UnityEngine.Random.Range(rules.castRadius*.4f,rules.castRadius);
        var at=nose.position+new Vector3(spot.x,0,spot.y);
        castGoal=NavMesh.SamplePosition(at,out var hit,2,NavMesh.AllAreas)?hit.position:at;
        castStep=now+4;side=-side;
        return true;
    }
}
