using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Section 46's further patterns, run on a group's real members once they have walked to their places:
//   FalseRetreat  a wounded member shows itself, then flees toward cover where others wait; the player can break off.
//   ClosingJaw    two members wait on opposite sides of a room and close in when the party reaches the middle;
//                 spotting one side early disrupts it (that side fights alone, the other falls back).
//   FalseCorpse   a member lies still beside the room's treasure; its breathing and an occasional twitch give it away.
//   LootGuard     a member keeps watch over the group's loot and goes for whoever takes it.
//   Stalk         a member waits where injured prey was seen and attacks only prey that is hurt, bleeding or alone.
// Each keeps its state in the ambush book (state and outcome), so a reload never re-arms a pattern that was resolved.
// Counterplay for each is in plain sight: the lure's wound, the guards' posts, the corpse's chest, the guard by the loot.
public sealed class AmbushPattern : MonoBehaviour
{
    public enum Kind { FalseRetreat, ClosingJaw, FalseCorpse, LootGuard, Stalk }
    public static readonly List<AmbushPattern> All=new();
    public Kind kind;
    public string id="";
    public ScavGroup group;
    public readonly List<AmbushPost> posts=new();
    public MonsterBrain actor;          // the lure; the corpse
    public Vector3 zone,lureAt,cover,lieAt;
    public float radius=3;
    public LootItem loot;
    public Vector3 lootAt;
    public int pending;                 // members still walking to their places
    public string State {get;private set;}="Walking";
    public string How {get;private set;}="";
    public Health Quarry {get;private set;}
    public readonly List<string> Log=new();
    // Observable cues, for players and trials.
    public float BreathRise {get;private set;}
    public int Twitches {get;private set;}
    public int WatchedHealthy {get;private set;}
    public float LureFled {get;private set;}
    public bool Feigned {get;private set;}
    float shownAt=-1,arrivedAt=-1,nextTwitch,twitchUntil,staredFor,nextLook;
    Quaternion lieRot,standRot;
    AmbushErrand run;bool ending;

    void OnEnable(){if(!All.Contains(this))All.Add(this);}
    void OnDisable(){All.Remove(this);}
    void OnDestroy(){if(actor && actor.Life!=null)actor.Life.Impact-=ActorStruck;}
    void Note(string s){Log.Add(s);Debug.Log($"AMBUSH pattern {id}: {s}");}
    public bool Resolved=>State!="Walking" && State!="Waiting" && State!="Fleeing" && State!="Turned";
    void Set(string state,string how)
    {
        if(State==state)return;
        State=state;How=how;Note(state+": "+how);
        var r=AmbushLedger.Find(id);if(r!=null){r.state=state;r.outcome=how;AmbushLedger.Changed();}
    }
    static List<(PlayerAttack p,Health h)> Party()
    {
        var list=new List<(PlayerAttack,Health)>();
        foreach(var p in FindObjectsByType<PlayerAttack>(FindObjectsInactive.Exclude))if(p.TryGetComponent<Health>(out var h) && !h.IsDead)list.Add((p,h));
        return list;
    }
    static Vector3 Flat(Vector3 v){v.y=0;return v;}
    static Vector3 Eye(MonsterBrain b)=>b.transform.position+Vector3.up*(b.data?b.data.height*.8f:1.1f);
    static bool Sees(MonsterBrain b,Health h,float range)
    {
        if(!b || !h)return false;
        var at=h.transform.position+Vector3.up*1.2f;
        return (at-Eye(b)).magnitude<=range && TrapAnchors.Sight(Eye(b),at);
    }
    // A player looking at a point (within the angle) from within range, with nothing in between.
    static bool Watching(PlayerAttack p,Vector3 point,float range,float angle)
    {
        var cam=p.playerCamera?p.playerCamera.transform:p.transform;
        var to=point-cam.position;
        return to.magnitude<=range && Vector3.Angle(cam.forward,to)<=angle && TrapAnchors.Sight(cam.position,point);
    }
    void WakeAll(string why,Health target){foreach(var p in posts)if(p && p.Holding && p.Encounter==id)p.Wake(why,target,target?target.transform.position:Vector3.zero);}

    // ---- Setting up ------------------------------------------------------------------------------------------------------
    public static AmbushPattern Make(KistaWorld w,Kind kind,string id,ScavGroup g)
    {
        var o=new GameObject("Ambush "+kind+" "+id);o.transform.SetParent(w.transform,true);
        var p=o.AddComponent<AmbushPattern>();p.kind=kind;p.id=id;p.group=g;
        return p;
    }
    // A member has walked to its place: it holds there (a post), or lies down (the corpse), or stands visible (the lure).
    public void Arrive(MonsterBrain b,ScavRole role,Vector3 spot,Vector3 facing,bool isActor)
    {
        if(!b || b.Life.IsDead){pending--;return;}
        if(isActor)
        {
            actor=b;
            b.Life.Impact+=ActorStruck;
            if(kind==Kind.FalseCorpse)
            {
                lieAt=spot;b.transform.position=spot;
                standRot=Quaternion.LookRotation(Flat(facing).sqrMagnitude>.01f?Flat(facing).normalized:Vector3.forward);
                lieRot=standRot*Quaternion.Euler(0,0,90);
                b.transform.rotation=lieRot;
            }
            else
            {
                // The lure holds its ground where it can be seen.
                lureAt=spot;b.transform.position=spot;
                b.transform.rotation=Quaternion.LookRotation(Flat(facing).sqrMagnitude>.01f?Flat(facing).normalized:Vector3.forward);
                // A wounded member is the natural lure; a sound one feigns the limp (it runs at a hobble either way).
                Feigned=b.Life.CurrentHealth>=b.Life.maxHealth*AmbushTuning.Live.woundedAt;
            }
            b.enabled=false;
        }
        else
        {
            var post=AmbushPost.Hold(b,role,id,spot,facing);
            if(kind==Kind.Stalk)post.reach=1.8f;
            posts.Add(post);
        }
        pending--;
        if(pending<=0 && State=="Walking")Set("Waiting",$"{posts.Count} posted{(actor?", "+(kind==Kind.FalseCorpse?"one lying still":"a wounded lure in view"):"")}");
    }
    public void Failed(string why){pending--;if(State=="Walking" && pending<=0 && posts.Count==0 && !actor)Set("Abandoned",why);else if(pending<=0 && State=="Walking")Set("Waiting","short-handed: "+why);}
    void ActorStruck(CombatImpact hit)
    {
        if(Resolved || !actor || actor.Life.IsDead)return;
        var by=hit.source?hit.source.GetComponentInParent<Health>():null;
        if(kind==Kind.FalseCorpse){Rise(by,"struck where it lay");Set("Struck","the corpse was struck"+(by?" by "+by.name:"")+" and got up");}
    }

    // ---- Running -----------------------------------------------------------------------------------------------------
    void Update()
    {
        if(DungeonParty.Guest || State=="Walking" || Resolved)return;
        var party=Party();
        switch(kind)
        {
            case Kind.FalseRetreat: FalseRetreat(party);break;
            case Kind.ClosingJaw: ClosingJaw(party);break;
            case Kind.FalseCorpse: FalseCorpse(party);break;
            case Kind.LootGuard: LootGuard(party);break;
            case Kind.Stalk: Stalk(party);break;
        }
    }
    bool PostWokeAlone(out AmbushPost early){early=posts.FirstOrDefault(x=>x && !x.Holding && x.WokeBy!="" && x.WokeBy!="sprung" && x.WokeBy!="jaw" && x.WokeBy!="stand down" && x.WokeBy!="disrupted" && x.WokeBy!="prey" && x.WokeBy!="loot taken");return early;}

    void FalseRetreat(List<(PlayerAttack p,Health h)> party)
    {
        if(!actor || actor.Life.IsDead){WakeAll("sprung",Quarry);Set("Defeated","the lure is dead");return;}
        var tune=AmbushTuning.Live;
        if(PostWokeAlone(out var early)){WakeAll("sprung",early.Quarry?early.Quarry:Quarry);Set("Discovered",$"a waiting member was found first ({early.WokeBy})");if(run){ending=true;run.Cancel("called off");}actor.enabled=true;return;}
        if(State=="Waiting")
        {
            if(actor.Motion!=null)actor.Motion.Play("Guard");
            foreach(var (p,h) in party)
            {
                bool shown=Vector3.Distance(p.transform.position,actor.transform.position)<tune.lureShowRange && (Watching(p,Eye(actor),tune.lureShowRange,40) || Sees(actor,h,6));
                if(!shown)continue;
                Quarry=h;shownAt=Time.time;
                var from=actor.transform.position;
                AudioCuePlayer.Play(actor.data.tribe+"Hurt",Eye(actor),Bus.Voices,.4f);
                actor.enabled=true;
                run=AmbushErrand.Send(actor,cover,"lead the party to cover",0,e=>{LureFled=Flat(e.Brain.transform.position-from).magnitude;arrivedAt=Time.time;e.Brain.Alert(Quarry.transform,Quarry.transform.position);Set("Turned",$"the lure fled {LureFled:F0} m to cover and turned");},
                    e=>{if(!Resolved && !ending){actor.enabled=true;if(Quarry)actor.Alert(Quarry.transform,Quarry.transform.position);Set("Caught",$"the lure was stopped on its way ({e.Outcome})");WakeAll("sprung",Quarry);}});
                if(run){run.flee=true;run.pace=tune.lurePace;Set("Fleeing",$"the wounded lure was seen by {p.name} and runs for cover");}
                else{actor.enabled=true;actor.Alert(h.transform,h.transform.position);Set("Caught","the lure could not run");}
                break;
            }
            return;
        }
        // Fleeing or turned: the waiting ones close when the pursuer comes near them; a pursuer who keeps off is let go.
        if(Quarry && Flat(Quarry.transform.position-zone).magnitude<=radius){WakeAll("sprung",Quarry);if(run){ending=true;run.Cancel("called off");}actor.enabled=true;actor.Alert(Quarry.transform,Quarry.transform.position);Set("Sprung",$"{Quarry.name} followed the lure into the waiting members");return;}
        float since=Time.time-(arrivedAt>0?arrivedAt:shownAt);
        if(Quarry && (since>(arrivedAt>0?tune.pursuitBreakSeconds:tune.pursuitBreakSeconds*2) && Flat(Quarry.transform.position-zone).magnitude>radius*2.5f || since>tune.pursuitBreakSeconds*5))
        {
            WakeAll("stand down",null);
            if(run){ending=true;run.Cancel("called off");}
            actor.enabled=true;
            Set("Broken",$"{Quarry.name} broke off the pursuit ({Flat(Quarry.transform.position-zone).magnitude:F0} m from the cover after {since:F0} s): nobody was led in");
        }
    }

    void ClosingJaw(List<(PlayerAttack p,Health h)> party)
    {
        if(posts.All(x=>!x || x.Brain==null || x.Brain.Life.IsDead)){Set("Defeated","both sides are down");return;}
        if(PostWokeAlone(out var early))
        {
            // Found before the jaw could close: that side fights alone, the other gives up the plan and falls back.
            foreach(var x in posts)if(x && x!=early && x.Holding)
            {
                x.Wake("disrupted");
                var home=group!=null && group.dens.Count>0 && KistaWorld.Live && group.dens[0]<KistaWorld.Live.Rooms.Length?KistaWorld.Live.Rooms[group.dens[0]].position:x.transform.position;
                x.Brain.Resettle(home);
            }
            Set("Disrupted",$"one side was found early ({early.WokeBy}); the other fell back instead of closing");
            return;
        }
        foreach(var (p,h) in party)
            if(Flat(p.transform.position-zone).magnitude<=radius)
            {
                Quarry=h;WakeAll("jaw",h);
                Set("Closed",$"{p.name} reached the middle: both sides close in");
                return;
            }
    }

    void FalseCorpse(List<(PlayerAttack p,Health h)> party)
    {
        if(!actor || actor.Life.IsDead){Set("Defeated","the waiting attacker is dead");return;}
        var tune=AmbushTuning.Live;
        // Breathing: the chest rises and falls; now and then a twitch, and a breath the player may hear.
        float breath=Mathf.Sin(Time.time*Mathf.PI*2/tune.breathPeriod)*tune.breathRise;
        BreathRise=Mathf.Max(BreathRise,breath);
        actor.transform.position=lieAt+Vector3.up*(tune.breathRise+breath);
        if(Time.time>=nextTwitch)
        {
            nextTwitch=Time.time+Random.Range(tune.twitchEvery*.7f,tune.twitchEvery*1.3f);twitchUntil=Time.time+.25f;Twitches++;
            AudioCuePlayer.Play(actor.data.tribe+"Idle",Eye(actor),Bus.Voices,.06f);
        }
        actor.transform.rotation=Time.time<twitchUntil?lieRot*Quaternion.Euler(0,6,0):lieRot;
        foreach(var (p,h) in party)
        {
            float d=Flat(p.transform.position-lieAt).magnitude;
            if(d<=tune.corpseReach){Rise(h,"close enough");Set("Sprung",$"{p.name} came within {d:F1} m: it springs up");return;}
        }
        if(loot && (loot.Claimed || Flat(loot.transform.position-lootAt).magnitude>.8f))
        {
            var taker=party.OrderBy(x=>Flat(x.p.transform.position-lootAt).magnitude).FirstOrDefault();
            Rise(taker.h,"the treasure was taken");Set("Sprung",$"the treasure beside it was taken{(taker.p?" by "+taker.p.name:"")}: it springs up");return;
        }
        // Seen through: a player who watches it closely for a moment sees it breathing, and it knows it is found.
        bool stared=party.Any(x=>Watching(x.p,actor.transform.position+Vector3.up*.3f,tune.corpseStareRange,12));
        staredFor=stared?staredFor+Time.deltaTime:Mathf.Max(0,staredFor-Time.deltaTime);
        if(staredFor>=tune.corpseStareSeconds)
        {
            var who=party.Where(x=>Watching(x.p,actor.transform.position+Vector3.up*.3f,tune.corpseStareRange,12)).Select(x=>x.h).FirstOrDefault();
            Rise(who,"seen breathing");Set("SeenThrough",$"watched for {staredFor:F1} s, its breathing gave it away");
        }
    }
    void Rise(Health target,string why)
    {
        if(!actor)return;
        actor.transform.rotation=standRot;actor.transform.position=lieAt+Vector3.up*.05f;
        actor.enabled=true;
        if(target)actor.Alert(target.transform,target.transform.position);
        Quarry=target;Note("it rises: "+why);
    }

    void LootGuard(List<(PlayerAttack p,Health h)> party)
    {
        var post=posts.FirstOrDefault();
        if(!post || !post.Brain || post.Brain.Life.IsDead){Set("Defeated","the guard is dead");return;}
        if(!post.Holding && post.WokeBy!="loot taken"){Set("Alerted",$"the guard woke ({post.WokeBy})");return;}
        if(loot==null || loot.Claimed || Flat(loot.transform.position-lootAt).magnitude>1.2f)
        {
            var taker=party.OrderBy(x=>Flat(x.p.transform.position-lootAt).magnitude).FirstOrDefault();
            post.Wake("loot taken",taker.h,taker.p?taker.p.transform.position:lootAt);
            Quarry=taker.h;
            Set("Robbed",$"the loot was taken{(taker.p?" by "+taker.p.name:"")}: the guard goes for them");
        }
    }

    void Stalk(List<(PlayerAttack p,Health h)> party)
    {
        var post=posts.FirstOrDefault();
        if(!post || !post.Brain || post.Brain.Life.IsDead){Set("Defeated","the stalker is dead");return;}
        if(!post.Holding){Set("Discovered",$"the stalker was found ({post.WokeBy})");return;}
        if(Time.time<nextLook)return;
        nextLook=Time.time+.25f;
        var tune=AmbushTuning.Live;
        foreach(var (p,h) in party)
        {
            if(!Sees(post.Brain,h,tune.stalkSight))continue;
            string why=Prey(h,party);
            if(why!="")
            {
                post.Wake("prey",h,h.transform.position);Quarry=h;
                if(group!=null)group.Learn("prey",h.transform.position,-1,KistaWorld.Live?KistaWorld.Live.plan.day:0,why,null);
                Set("Pounced",$"{p.name} is {why}: it attacks");
                return;
            }
            if(WatchedHealthy==0)Note($"{p.name} passed healthy and in company: it stays hidden");
            WatchedHealthy++;
        }
    }
    // What a watcher can see for itself: a limp (hurt badly), blood, or a body alone.
    public static string Prey(Health h,List<(PlayerAttack p,Health h)> party)
    {
        var tune=AmbushTuning.Live;
        float frac=h.CurrentHealth/(float)Mathf.Max(1,h.maxHealth);
        int blood=BloodTrail.Severity(h.GetComponent<StatusBearer>());
        var why=new List<string>();
        if(frac<tune.preyHealth)why.Add($"limping ({frac*100:F0}% health)");
        if(blood>0)why.Add($"bleeding ({blood})");
        if(party.Count>1 && party.All(x=>x.h==h || Vector3.Distance(x.p.transform.position,h.transform.position)>tune.preyAlone))why.Add("alone");
        return string.Join(", ",why);
    }
}
