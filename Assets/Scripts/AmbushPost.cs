using UnityEngine;

// Sections 44-46: a member holding a post for its group (a flanker beside an archway, a hider in a darkened room, a guard
// on an alarm line). Its brain is paused while it holds still in a crouch; it wakes, and its own brain takes over (its
// alert turn, then ordinary wind-ups), when:
//   - its group calls it (the ambush is sprung, the alarm rings, the setup is discovered),
//   - someone comes within reach, or
//   - it is seen: a player looking straight at it in clear sight, or light on it while a player can see it (a portable
//     light reveals a hider in the dark).
// A post never wakes from knowledge it could not have: it needs sight, reach, light or its group's call.
public sealed class AmbushPost : MonoBehaviour
{
    public MonsterBrain Brain {get;private set;}
    public ScavRole Role {get;private set;}
    public string Encounter {get;private set;}="";
    public Vector3 Spot {get;private set;}
    public Vector3 Facing {get;private set;}
    public bool Holding {get;private set;}
    public string WokeBy {get;private set;}="";
    public float reach=3.5f;
    public bool revealByLight=true;
    float spotted;
    public System.Action<AmbushPost,string> Woke;
    public static AmbushPost Hold(MonsterBrain b,ScavRole role,string encounter,Vector3 spot,Vector3 facing)
    {
        var p=b.GetComponent<AmbushPost>();if(!p)p=b.gameObject.AddComponent<AmbushPost>();
        p.Brain=b;p.Role=role;p.Encounter=encounter;p.Spot=spot;p.Facing=Vector3.ProjectOnPlane(facing,Vector3.up).normalized;p.Holding=true;p.WokeBy="";p.Alerted=false;p.Quarry=null;
        b.transform.position=spot;
        if(p.Facing.sqrMagnitude>.01f)b.transform.rotation=Quaternion.LookRotation(p.Facing,Vector3.up);
        b.Life.Impact-=p.Struck;b.Life.Impact+=p.Struck;
        return p;
    }
    void OnDestroy(){if(Brain)Brain.Life.Impact-=Struck;}
    void Struck(CombatImpact hit){var by=hit.source?hit.source.GetComponentInParent<Health>():null;Wake("struck",by,by?by.transform.position:Vector3.zero);}
    public void Wake(string why)=>Wake(why,null,Vector3.zero);
    // Woken with a quarry (the player it saw, the one dropped on, the one who tripped its bell): it goes for that player
    // through the creature's own Alert (its senses must confirm within its memory, or it loses the trail).
    public bool Alerted {get;private set;}
    public Health Quarry {get;private set;}
    public void Wake(string why,Health target,Vector3 seenAt)
    {
        if(!Holding)return;
        Holding=false;WokeBy=why;
        if(Brain && !Brain.Life.IsDead)
        {
            Brain.enabled=true;
            if(target && !target.IsDead)
            {
                Quarry=target;
                // The post is its ground now: a home left far behind would pull it off the chase at once (its leash).
                if((Brain.transform.position-Brain.Origin).magnitude>Brain.Leash*.5f && !Brain.Resettle(Brain.transform.position))Brain.Strand();
                Alerted=Brain.Alert(target.transform,seenAt==Vector3.zero?target.transform.position:seenAt);
            }
        }
        Woke?.Invoke(this,why);
    }
    void Update()
    {
        if(!Holding || !Brain)return;
        if(Brain.Life.IsDead){Holding=false;Brain.enabled=true;return;}
        transform.position=Spot;
        if(Facing.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(Facing,Vector3.up);
        if(Brain.enabled){if(Brain.Motion!=null)Brain.enabled=false;else return;}
        Brain.Motion.Play("Guard");
        var head=transform.position+Vector3.up*(Brain.data?Brain.data.height*.8f:1.1f);
        var tune=AmbushTuning.Live;
        bool seen=false;Health seer=null;
        foreach(var p in FindObjectsByType<PlayerAttack>(FindObjectsInactive.Exclude))
        {
            if(!p.TryGetComponent<Health>(out var h) || h.IsDead)continue;
            float d=Vector3.Distance(p.transform.position,transform.position);
            if(d<reach){Wake("reach",h,p.transform.position);return;}
            var cam=p.playerCamera?p.playerCamera.transform:p.transform;
            var to=head-cam.position;
            if(to.magnitude>tune.spotRange || !TrapAnchors.Sight(cam.position,head))continue;
            if(Vector3.Angle(cam.forward,to)<=tune.spotAngle){seen=true;seer=h;}
            if(revealByLight && LightProbe.At(head)>=tune.lightReveal && Vector3.Angle(cam.forward,to)<=45){seen=true;seer=h;}
        }
        spotted=seen?spotted+Time.deltaTime:Mathf.Max(0,spotted-Time.deltaTime*.5f);
        if(spotted>=tune.spotSeconds)Wake("seen",seer,seer?seer.transform.position:Vector3.zero);
    }
}
