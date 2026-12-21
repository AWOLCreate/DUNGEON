using UnityEngine;
using UnityEngine.AI;

// Phase IX: hearing, light-dependent sight, limited memory and investigation, shared by every creature.
// A creature is never handed a player's position: it gets what it saw, what it heard and how long ago.
public sealed partial class MonsterBrain
{
    public int Heard {get;private set;}
    public int Searches {get;private set;}
    // 0 calm to 1 certain something is there.
    public float Suspicion {get;private set;}
    public Vector3 HeardAt {get;private set;}
    public float HeardTime {get;private set;}=float.NegativeInfinity;
    public NoiseKind HeardKind {get;private set;}
    public Vector3 LastKnown=>last;
    // Told of an intruder by something that saw them (an ambush springing, a lookout): it takes them for its quarry as if it had
    // glimpsed them at that spot, and goes there on its own feet through the ordinary pursuit. Nothing else is granted: it has not
    // seen them yet, so if its own senses do not pick them up before its memory runs out it loses them and searches like any other.
    // False when it cannot take the word (dead, mid-blow, reeling, a guest's copy, or already on a living quarry of its own).
    public int Alerts {get;private set;}
    public bool Alert(Transform target,Vector3 seenAt)
    {
        if(!target || Life.IsDead || DungeonParty.Guest || Committed || State==HuntState.Flinch || State==HuntState.Stagger || State==HuntState.Dead)return false;
        var h=target.GetComponentInParent<Health>();
        if(!h || h.IsDead || h==Life)return false;
        if(Target && Target!=h && !Target.IsDead)return false;
        bool fresh=Target!=h;
        Target=h;last=seenAt;lost=Time.time+data.memory;
        if(fresh){Seen=false;migrating=false;Alerts++;Enter(HuntState.Alert);}
        return true;
    }
    public float SightNow {get;private set;}
    Vector3 searchFrom,searchGoal;
    int searchLeft;
    float lookUntil,nextLook;
    void Listening(bool on)
    {
        Stimulus.Raised-=Hear;
        LightSource.Appeared-=Glimpse;
        if(on){Stimulus.Raised+=Hear;LightSource.Appeared+=Glimpse;}
    }
    void Hear(NoiseEvent e)
    {
        if(!this || Life==null || Life.IsDead || !isActiveAndEnabled || data.hearing<=0)return;
        // Its own kind's noise is the background it lives in.
        if(e.source && (e.source==transform || e.source.GetComponent<MonsterBrain>()))return;
        // Section 34: the species row scales its ears, its feel for movement, and what kind of thing interests it at all.
        var row=Senses;var what=EcologyTuning.ClassOf(e.kind);
        float interest=row.Interest(what);
        if(interest<=0)return;
        float ears=data.hearing*row.hearing*(what==StimulusClass.Footsteps || what==StimulusClass.Impact?row.vibration:1);
        float strength=Stimulus.Reach(e,Eye,ears*(State==HuntState.Search || State==HuntState.Investigate?1.15f:1));
        // On edge, it takes less to make it look.
        strength=Mathf.Clamp01(strength*Mathf.Max(1,DungeonDirector.Activity));
        if(strength<=0 || strength<row.hearingThreshold)return;
        Heard++;
        HeardKind=e.kind;HeardTime=Time.time;
        Suspicion=Mathf.Clamp01(Suspicion+strength*interest*row.curiosity*(e.intensity>=60?.7f:e.intensity>=30?.45f:.28f));
        // A faint sound is placed only roughly.
        var blur=Random.insideUnitCircle*((1-strength)*2.5f);
        var where=e.position+new Vector3(blur.x,0,blur.y);
        if(Target)
        {
            // Chasing something it can no longer see: a sound from that quarry renews the trail, nothing more.
            if(!Seen && e.source==Target.transform){last=where;lost=Mathf.Max(lost,Time.time+data.memory*.5f);}
            return;
        }
        if(Committed || State==HuntState.Flinch || State==HuntState.Stagger || State==HuntState.Alert)return;
        // On a trail, a sound has to be worth more than the scent to pull it off (a distraction).
        if(Tracking){if(strength*interest<.35f*row.scentPreference)return;EndTrack();}
        HeardAt=where;
        var rules=SenseTuning.Live;
        bool inside=Flat(where-Origin).magnitude<=data.leash*data.reachOut;
        if(Suspicion<rules.curious || !inside)
        {
            if(State==HuntState.Idle || State==HuntState.Patrol || State==HuntState.Return || State==HuntState.Migrate)Enter(HuntState.Listen);
        }
        else if(State!=HuntState.Investigate)
        {
            if(State==HuntState.Listen && Age<rules.listenSeconds*.5f)return;
            Enter(State==HuntState.Search?HuntState.Investigate:HuntState.Listen);
        }
    }
    public int Glimpses {get;private set;}
    // A light that was not there before, in view: the curious go and look, the rest only note it.
    void Glimpse(LightSource lamp)
    {
        if(!this || Life==null || Life.IsDead || !isActiveAndEnabled || data.lightCuriosity<=0 || Target || Committed)return;
        if(State==HuntState.Flinch || State==HuntState.Stagger || State==HuntState.Alert || State==HuntState.Carry)return;
        var to=lamp.Point-Eye;
        // Light is seen further than a body is, and out of the corner of the eye.
        if(to.magnitude>data.sight*1.5f || Vector3.Angle(transform.forward,Flat(to))>data.fov*.5f+data.peripheral || !Clear(lamp.Point,lamp.transform))return;
        if(Flat(lamp.Point-Origin).magnitude>data.leash*data.reachOut)return;
        Glimpses++;
        HeardAt=lamp.Point;HeardTime=Time.time;HeardKind=NoiseKind.Mechanism;
        Suspicion=Mathf.Clamp01(Suspicion+data.lightCuriosity);
        if(Suspicion>=SenseTuning.Live.curious)Enter(HuntState.Listen);
    }
    // Without a target: listening, walking to where the sound was, looking around, giving up.
    bool Sense()
    {
        // Section 33: blood near by comes before idle listening (a sound strong enough still interrupts it: Hear).
        if(Smell())return true;
        var rules=SenseTuning.Live;
        if(State==HuntState.Listen)
        {
            Turn(Flat(HeardAt-Pos),data.turnSpeed*.6f);
            if(Age<rules.listenSeconds*(data.tribe==Tribe.Hound?.7f:1))return true;
            if(Suspicion>=rules.curious && Flat(HeardAt-Origin).magnitude<=data.leash*data.reachOut){Enter(HuntState.Investigate);return true;}
            Suspicion=Mathf.Max(0,Suspicion-.1f);
            Enter(HuntState.Idle);
            return false;
        }
        if(State==HuntState.Investigate)
        {
            if(Flat(HeardAt-Pos).magnitude>.6f && Age<14){Go(HeardAt,data.speed*Mathf.Lerp(.45f,.7f,Suspicion));return true;}
            searchFrom=HeardAt;
            searchLeft=1+Mathf.RoundToInt(Suspicion*3);
            lookUntil=Time.time+rules.lookSeconds;
            searchGoal=Pos;
            Searches++;
            Enter(HuntState.Search);
            return true;
        }
        if(State==HuntState.Search)
        {
            if(Flat(searchGoal-Pos).magnitude>.45f && Time.time<nextLook){Go(searchGoal,data.speed*.5f);lookUntil=Time.time+rules.lookSeconds;return true;}
            // Standing at a spot, looking about.
            Turn(Quaternion.Euler(0,side*70,0)*transform.forward,data.turnSpeed*.35f);
            if(Time.time<lookUntil)return true;
            if(searchLeft--<=0)
            {
                // Nothing found. It goes home, and stays a little on edge.
                Suspicion*=.4f;
                Enter(HuntState.Return);
                return true;
            }
            var spot=Random.insideUnitCircle.normalized*Random.Range(rules.searchRadius*.45f,rules.searchRadius);
            searchGoal=NavMesh.SamplePosition(searchFrom+new Vector3(spot.x,0,spot.y),out var hit,2,NavMesh.AllAreas)?hit.position:searchFrom;
            nextLook=Time.time+5;
            side=-side;
            return true;
        }
        Suspicion=Mathf.Max(0,Suspicion-rules.calm*Time.deltaTime);
        return false;
    }
    // Lost sight of something it was chasing: walk to where it last was, then look around that place until memory runs out.
    void Trail()
    {
        Enter(HuntState.Investigate);
        if(Flat(last-Pos).magnitude>.45f){Go(last,data.speed*.65f);nextLook=Time.time+SenseTuning.Live.lookSeconds;return;}
        Turn(Quaternion.Euler(0,side*70,0)*transform.forward,data.turnSpeed*.35f);
        if(Time.time<nextLook)return;
        var spot=Random.insideUnitCircle.normalized*Random.Range(1.5f,SenseTuning.Live.searchRadius*.8f);
        if(NavMesh.SamplePosition(last+new Vector3(spot.x,0,spot.y),out var hit,2,NavMesh.AllAreas))last=hit.position;
        side=-side;
        nextLook=Time.time+SenseTuning.Live.lookSeconds+4;
    }
    // How far this creature can make out this body right now.
    float SightFor(Health h,bool known,float angle)
    {
        var rules=SenseTuning.Live;
        float range=data.sight*Senses.sight*(known?1.22f:1);
        long l0=Mark();if(rules.lightMatters)range*=Mathf.Lerp(data.darkSight,1,LightProbe.At(h.transform.position+Vector3.up));l0=Mark(7,l0);
        if(h.TryGetComponent<CombatController>(out var body))
        {
            float speed=body.GroundSpeed;
            range*=body.Low?(speed<.3f?rules.crouched*rules.still:rules.crouched):speed<.3f?rules.still:speed>4.6f?rules.running:1;
        }
        l0=Mark();range*=AbilityCaster.Veiled(h.transform.position);Mark(8,l0);
        if(Suspicion>.5f)range*=1.15f;
        if(!known && angle>data.fov*.5f)range*=rules.peripheral;
        SightNow=range;
        return range;
    }
}
