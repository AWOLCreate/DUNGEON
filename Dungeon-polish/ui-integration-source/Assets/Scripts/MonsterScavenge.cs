using UnityEngine;
using System.Collections.Generic;

// Phase IX: opportunism. A creature marked as a thief picks up valuables nobody is standing over and carries them to its den;
// one marked as a coward breaks off when badly hurt; one that calls brings its kin to look, not to know.
// A carried item is always the same world object. It is never destroyed: it falls where its carrier is staggered or killed,
// and otherwise lies at the den to be taken back.
public sealed partial class MonsterBrain
{
    public LootItem Carrying {get;private set;}
    public int Thefts {get;private set;}
    public int Calls {get;private set;}
    public int Flights {get;private set;}
    public bool Fled {get;private set;}
    LootItem wanted;
    float nextForage,fleeUntil,reachedFor;
    static readonly HashSet<LootItem> stashed=new();
    Vector3 HoldPoint=>Pos+transform.forward*(Size+.12f)+Vector3.up*(data.height*.55f);
    static bool Attended(Vector3 at,float radius)
    {
        foreach(var p in LivingPlayers.Bodies)
            if(p.TryGetComponent<Health>(out var h) && !h.IsDead && (p.transform.position-at).sqrMagnitude<radius*radius)return true;
        return false;
    }
    static LootItem[] lootSeen;static float lootNext;
    LootItem Spot()
    {
        LootItem best=null;
        float nearest=data.greed*data.greed;
        // One look at what lies about, shared by every forager for half a second (section 49.10).
        if(Time.time>=lootNext || lootSeen==null || Time.time<lootNext-1){lootSeen=FindObjectsByType<LootItem>(FindObjectsInactive.Exclude);lootNext=Time.time+.5f;}
        foreach(var item in lootSeen)
        {
            if(!item || !item.isActiveAndEnabled || !item.Loose || item.Claimed || stashed.Contains(item) || item.transform.parent && item.transform.parent.GetComponentInParent<MonsterBrain>())continue;
            var at=item.transform.position;
            float d=(at-Pos).sqrMagnitude;
            if(d>=nearest || Mathf.Abs(at.y-Pos.y)>1.2f || Flat(at-Origin).magnitude>data.leash || !Clear(at+Vector3.up*.15f,item.transform) || Attended(at,4))continue;
            bool taken=false;
            foreach(var peer in group)taken|=peer!=this && (peer.wanted==item || peer.Carrying==item);
            if(taken)continue;
            nearest=d;best=item;
        }
        return best;
    }
    // Without a target and with nothing to listen to.
    bool Forage()
    {
        if(!data.thief || DungeonParty.Guest)return false;
        if(State==HuntState.Carry)
        {
            if(!Carrying){Enter(HuntState.Idle);return false;}
            Hold();
            if(Flat(Origin-Pos).magnitude>.5f && Age<25){Go(Origin,data.speed*.6f);return true;}
            Stash();
            Enter(HuntState.Idle);
            return true;
        }
        if(State==HuntState.Forage)
        {
            if(!wanted || wanted.Claimed || Attended(wanted.transform.position,2.2f) || Age>14){wanted=null;nextForage=Time.time+3;Enter(HuntState.Idle);return false;}
            var to=Flat(wanted.transform.position-Pos);
            if(to.magnitude>Size+.45f){Go(wanted.transform.position,data.speed*.55f);reachedFor=Time.time;return true;}
            // Stoops for it.
            Turn(to,data.turnSpeed);
            if(Time.time-reachedFor<.55f)return true;
            Take(wanted);
            return true;
        }
        if(State!=HuntState.Idle && State!=HuntState.Patrol || Time.time<nextForage)return false;
        nextForage=Time.time+1.1f;
        wanted=Spot();
        if(!wanted)return false;
        reachedFor=Time.time;
        Enter(HuntState.Forage);
        return true;
    }
    void Take(LootItem item)
    {
        wanted=null;
        Carrying=item;
        Thefts++;
        foreach(var body in item.GetComponentsInChildren<Rigidbody>()){body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;body.isKinematic=true;}
        foreach(var shell in item.GetComponentsInChildren<Collider>())shell.enabled=false;
        item.Feedback(false);
        Hold();
        Enter(HuntState.Carry);
    }
    void Hold()
    {
        if(Carrying)Carrying.transform.position=HoldPoint;
    }
    void Release(Vector3 at,bool stash)
    {
        var item=Carrying;
        if(!item)return;
        Carrying=null;
        item.transform.position=at;
        foreach(var shell in item.GetComponentsInChildren<Collider>())shell.enabled=true;
        foreach(var body in item.GetComponentsInChildren<Rigidbody>())body.isKinematic=false;
        Physics.SyncTransforms();
        if(stash)stashed.Add(item);
        else stashed.Remove(item);
        item.Feedback(false);
    }
    void Stash()=>Release(Origin+Quaternion.Euler(0,Thefts*97,0)*Vector3.forward*.45f+Vector3.up*.25f,true);
    // Knocked out of its hands: it lies where it fell, for anyone.
    void Fumble()=>Release(HoldPoint,false);
    // First sight of an intruder: kin within earshot learn where, and come to look for themselves.
    void Call()
    {
        if(data.callRange<=0 || !Target)return;
        Calls++;
        Stimulus.Emit(Eye,transform,NoiseKind.Shout);
        foreach(var peer in group)
        {
            if(peer==this || peer.Life.IsDead || peer.Target || !(peer.data.tribe==data.tribe || KinTuning.Live.Of(peer.data.tribe,data.tribe)==Relation.Allied) || (peer.Pos-Pos).sqrMagnitude>data.callRange*data.callRange)continue;
            if(peer.State==HuntState.Flinch || peer.State==HuntState.Stagger || peer.Committed)continue;
            if(peer.Carrying)peer.Fumble();
            peer.wanted=null;
            peer.HeardAt=Target.transform.position;peer.HeardTime=Time.time;peer.HeardKind=NoiseKind.Shout;
            peer.Suspicion=1;
            peer.Enter(HuntState.Investigate);
        }
    }
    // Badly hurt and not cornered: it runs for its den, once.
    bool Flee(Vector3 toTarget,float range)
    {
        if(State==HuntState.Flee)
        {
            if(Rallying())return true;
            if(Time.time>fleeUntil || range<Size+1.1f || Flat(Origin-Pos).magnitude<.8f && range>6 && Time.time>routUntil){Enter(HuntState.Position);return false;}
            var home=Flat(Origin-Pos);
            // Away from the threat; toward the den when that is not through it.
            var way=home.magnitude>1.5f && Vector3.Dot(home.normalized,toTarget.normalized)<.5f?home.normalized:-toTarget.normalized;
            Go(Pos+way*3,data.speed*1.05f);
            return true;
        }
        if(Fled || data.fleeAt<=0 || Committed || Life.CurrentHealth>Life.maxHealth*data.fleeAt || range<Size+1.1f)return false;
        Fled=true;Flights++;
        fleeUntil=Time.time+data.fleeSeconds;
        SeekAllies();
        Voice("Hurt");
        Enter(HuntState.Flee);
        return true;
    }
}
