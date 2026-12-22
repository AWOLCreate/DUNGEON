using UnityEngine;

// A body whose own component plays its clips and moves its root (the Iron Colossus). While Owned is set this brain keeps
// the quarry, the sight, the state of a committed blow, posture and staggers, and leaves the walk, the turn, the choice of
// blow, the contacts and the pose to that component, so that exactly one of them plays a clip in a frame.
public sealed partial class MonsterBrain
{
    [System.NonSerialized] public bool Owned;
    // The quarry is held for a whole string.
    [System.NonSerialized] public bool KeepTarget;
    // What a perfect guard does to a blow: whether it stops it, and what it is worth.
    internal System.Func<MonsterStrike,(bool stops,float worth)> Answer;
    // How long it still reels, and how it came to.
    public float ReelLeft=>resume-Time.time;
    public bool ReelHeavy=>heavy && !parried;
    void OwnedUpdate()
    {
        knock=Vector3.zero;
        if(Committed){Attack();return;}
        if(State==HuntState.Flinch || State==HuntState.Stagger){if(Time.time>=resume)Enter(Target?HuntState.Position:HuntState.Idle);return;}
        if(Target && Target.IsDead){Target=null;Seen=false;}
        if(!KeepTarget && Time.time>=nextScan)Scan();
        var want=Target?HuntState.Position:HuntState.Idle;
        if(State!=want)Enter(want);
    }
    internal bool Throw(MonsterStrike m){reuse.Remove(m);return Commit(m);}
    // The weapon's path this frame, and whether another weapon met it.
    internal void OwnedContact()
    {
        if(!Committed)return;
        var at=motion.Point(Strike.socket);
        if(State==HuntState.Active && Target && Target.TryGetComponent<CombatController>(out var foe))CombatController.Meet(foe,this);
        previous=at;
    }
    internal void Take(Health who)=>resolved.Add(who);
    // One blow delivered by the owner, under the same rules as this brain's own: once for each victim.
    internal bool Land(Health h,Vector3 at,Vector3 travel,MonsterStrike m,float push=1)
    {
        if(!h || h.IsDead || !resolved.Add(h))return false;
        contacts++;
        int weight=h==overpowered?Mathf.Max(1,Mathf.RoundToInt(m.damage*carry)):m.damage;
        weight=Mathf.Max(1,Mathf.RoundToInt(weight*StatusBearer.DealtBy(this)*RageDamageFactor));
        h.ReceiveHit(new CombatImpact(transform,at,m.id,data.tribe.ToString(),weight,m.stagger,m.push*push,m,travel));
        return true;
    }
    // Solid ground under a point, as this brain's own step finds it.
    internal bool Ground(Vector3 at,out Vector3 floor)
    {
        floor=at;float best=float.MaxValue;
        int n=Physics.RaycastNonAlloc(at+Vector3.up*.35f,Vector3.down,groundHits,.8f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)
        {
            var g=groundHits[i];
            if(g.distance>=best || g.normal.y<=.65f || Parented<Health>.Has(g.collider) || Parented<LootItem>.Has(g.collider))continue;
            best=g.distance;floor=g.point;
        }
        return best<float.MaxValue;
    }
    // The last solid thing his path met.
    public Collider Met {get;private set;}
    // Masonry met by a capsule carried along dir: bodies, players and pickups do not count. Distance is how far it went.
    internal bool Masonry(Vector3 a,Vector3 b,float radius,Vector3 dir,float length,out float distance)
    {
        distance=length;bool met=false;
        int n=Physics.CapsuleCastNonAlloc(a,b,radius,dir,obstacles,length+.01f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)
        {
            var h=obstacles[i];
            if(h.transform.IsChildOf(transform) || Parented<Health>.Has(h.collider) || Parented<LootItem>.Has(h.collider) || h.collider is CharacterController)continue;
            // Already overlapping: only a step further in is refused.
            if(h.distance<=0){if(OutOf(h.collider,dir))continue;}
            else if(h.normal.y>.64f)continue;
            met=true;Met=h.collider;distance=Mathf.Min(distance,h.distance);
        }
        return met;
    }
}
