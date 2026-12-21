using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Section 47.13 with ecology's mid-expedition resume (ExpeditionSave): an expedition left in the middle (the game closed
// during a night, or at any hour of a day) is taken up again with the groups' prepared ambushes standing as they were.
//
// The ambush book (AmbushLedger: nights applied, groups, encounters with their posts, sites and states, the budgets spent)
// is written to PlayerPrefs on every change and saved with the other stores; a resumed dungeon carries the saved
// expedition's name from its first day (ExpeditionSave.Adopt), so the director opens the same book. What lives only in the
// scene is set up again here, once the creatures are back (ExpeditionSave.Resumed, then CreatureSave's settle):
//   - the members of every group are bound to the bodies laid back; those dead in the book are dead, without a second
//     death cry or a second loss of morale;
//   - patterns waiting or still walking (false retreat, closing jaw, false corpse, loot guard, stalker), the Golden Bait,
//     the dark corridor: each post is taken by the member standing on it, or walked to by a free member of the group;
//   - lines strung overnight, nets and a combination's net (TrapDirector / TrapVariant) with their saved trap state, bells
//     on their lines, fires put out, barricade and funnel crates still standing;
//   - errands that were under way (a wire to string, a trap to reset, a den to move to) are taken up by a free member.
// Nothing is applied twice: night ids come back with the book, and a resolved encounter is never set up again.
public sealed partial class AmbushDirector
{
    public static int Resumes {get;private set;}
    public readonly List<string> ResumeLog=new();
    bool resumeDue;int resumeSettled,resumeFrames;

    void OnSaving(KistaWorld w)
    {
        if(!w || w.plan==null || !Authority)return;
        // Crates still standing (one the party broke is not stacked again).
        foreach(var e in AmbushLedger.Encounters)
        {
            if(e.kind!="Barricade" && e.kind!="Funnel" || e.state!="Standing")continue;
            var holder=w.transform.Find((e.kind=="Funnel"?"Funnel ":"Barricade ")+e.id);
            if(!holder)continue;
            e.spots.Clear();
            foreach(Transform cr in holder)if(cr && cr.gameObject.activeInHierarchy && !(cr.TryGetComponent<Breakable>(out var br) && br.IsBroken))e.spots.Add(cr.position);
            e.count=e.spots.Count;
        }
        AmbushLedger.Changed();
    }
    void OnResumed(KistaWorld w){resumeDue=true;resumeSettled=CreatureSave.Settled;resumeFrames=0;}
    // Called from Update once the groups are formed over the laid-back creatures; true while it is still waiting.
    bool ResumeWaiting(KistaWorld w)
    {
        if(!resumeDue)return false;
        // CreatureSave sends each body home two frames after it is laid back: the posts are taken after that.
        if(CreatureSave.Settled<=resumeSettled && resumeFrames++<30)return true;
        resumeDue=false;
        Resume(w);
        return false;
    }
    void RNote(string s){ResumeLog.Add(s);Note("AMBUSH resume: "+s);}

    public void Resume(KistaWorld w)
    {
        ResumeLog.Clear();
        ScavengerGroups.Clear();ScavengerGroups.Form(w);ScavengerGroups.Bind(w);
        int dead=0;
        foreach(var g in ScavengerGroups.All)foreach(var m in g.members)if(m.brain && m.brain.Life.IsDead && !m.dead){m.dead=true;dead++;}
        RNote($"groups bound to the creatures laid back: {string.Join("; ",ScavengerGroups.All)} ({dead} already dead)");
        var taken=new HashSet<MonsterBrain>();
        int set=0,walked=0,skipped=0;
        // Lines first (bells hang on them), then the rest.
        foreach(var e in AmbushLedger.Encounters.Where(x=>x.kind=="Wire").ToList())Wire(w,e,taken,ref set,ref walked,ref skipped);
        foreach(var e in AmbushLedger.Encounters.Where(x=>x.kind!="Wire").ToList())
        {
            try
            {
                switch(e.kind)
                {
                    case "FalseRetreat": case "ClosingJaw": case "FalseCorpse": case "LootGuard": case "Stalk": Pattern(w,e,taken,ref set,ref walked,ref skipped);break;
                    case "GoldenBait": Bait(w,e,taken,ref set,ref skipped);break;
                    case "DarkCorridor": Dark(w,e,taken,ref set,ref walked,ref skipped);break;
                    case "Net": case "Combination": Net(w,e,ref set,ref skipped);break;
                    case "AlarmLine": Bell(w,e,ref set);break;
                    case "Repair": Repair(w,e,taken,ref walked,ref skipped);break;
                    case "Barricade": case "Funnel": Crates(w,e,ref set);break;
                    case "PitCover": Renav(w);break;
                    case "Relocation": Move(w,e,ref walked);break;
                }
            }
            catch(Exception x){skipped++;RNote($"{e.id}: could not be set up again ({x.Message})");Debug.LogException(x);}
        }
        Resumes++;
        RNote($"done: {set} set up again in place, {walked} walking to their places, {skipped} left as they are");
        AmbushLedger.Changed();
    }

    // ---- Bodies --------------------------------------------------------------------------------------------------------
    ScavGroup GroupOf(AmbushLedger.Encounter e)=>ScavengerGroups.All.FirstOrDefault(g=>g.id==e.group);
    // The body standing on a post: the creature laid back where it stood (a perched one may have come down to the floor).
    static ScavMember OnSpot(ScavGroup g,Vector3 spot,HashSet<MonsterBrain> taken,float reach=2.2f)
    {
        ScavMember best=null;float near=reach;
        foreach(var m in g.Alive)
        {
            if(!m.brain || m.brain.Life.IsDead || taken.Contains(m.brain))continue;
            var d=m.brain.transform.position-spot;if(Mathf.Abs(d.y)>7)continue;
            float f=Flat(d).magnitude;if(f<near){near=f;best=m;}
        }
        return best;
    }
    static ScavMember Spare(ScavGroup g,Vector3 spot,HashSet<MonsterBrain> taken,string post,bool healthy=true)
    {
        return g.Alive.Where(m=>m.brain && !m.brain.Life.IsDead && !taken.Contains(m.brain) && m.role==ScavRole.None && !m.HeldElsewhere(post)
            && (!healthy || m.Health01>=AmbushTuning.Live.woundedAt) && !m.brain.GetComponent<AmbushErrand>() && AmbushErrand.Way(m.brain.transform.position,spot)=="")
            .OrderBy(m=>Flat(m.brain.transform.position-spot).magnitude).FirstOrDefault();
    }
    static void Take(ScavMember m,ScavRole role,string post,HashSet<MonsterBrain> taken)
    {
        m.role=role;m.post=post;taken.Add(m.brain);PopulationLedger.Reserve(m.brain,post);
    }
    static ScavRole Role(string s)=>Enum.TryParse<ScavRole>(s,out var r)?r:ScavRole.Hider;
    static LootItem LootNear(KistaWorld w,string name,Vector3 at,float reach=2.25f)
    {
        LootItem best=null;float near=reach*reach;
        foreach(var l in w.GetComponentsInChildren<LootItem>())
        {
            if(!l || l.Claimed || l.itemName!=name)continue;
            float d=(l.transform.position-at).sqrMagnitude;if(d<near){near=d;best=l;}
        }
        return best;
    }

    // ---- Patterns --------------------------------------------------------------------------------------------------------
    void Pattern(KistaWorld w,AmbushLedger.Encounter e,HashSet<MonsterBrain> taken,ref int set,ref int walked,ref int skipped)
    {
        if(e.state=="Fleeing" || e.state=="Turned"){e.state="Broken";e.outcome="the party left in the middle of the pursuit";RNote($"{e.id}: it was in the middle of a pursuit: broken off");return;}
        if(e.state!="Walking" && e.state!="Waiting")return;
        if(AmbushPattern.All.Any(p=>p && p.id==e.id))return;
        var g=GroupOf(e);
        if(g==null || e.places.Count==0){skipped++;RNote($"{e.id}: {(g==null?"its group is gone":"no posts recorded")}");return;}
        var kind=(AmbushPattern.Kind)Enum.Parse(typeof(AmbushPattern.Kind),e.kind);
        LootItem loot=null;
        if(e.loot!="")
        {
            loot=LootNear(w,e.loot,e.lootAt);
            if(!loot && kind==AmbushPattern.Kind.LootGuard){skipped++;RNote($"{e.id}: the loot it guards is no longer there");return;}
        }
        var pat=AmbushPattern.Make(w,kind,e.id,g);
        pat.zone=e.at;pat.radius=e.radius>0?e.radius:3;pat.cover=e.cover;
        if(loot){pat.loot=loot;pat.lootAt=loot.transform.position;}
        pat.pending=e.places.Count;
        var names=new List<string>();
        foreach(var pl in e.places)
        {
            var role=Role(pl.role);var spot=pl.spot;var facing=pl.facing;bool actor=pl.actor;
            var m=OnSpot(g,spot,taken);
            if(m!=null && Flat(m.brain.transform.position-spot).magnitude<1.5f)
            {
                Take(m,role,e.id,taken);pat.Arrive(m.brain,role,spot,facing,actor);set++;names.Add(m.id+" on its place");
                continue;
            }
            m??=Spare(g,spot,taken,e.id,role!=ScavRole.Baiter);
            if(m==null){pat.Failed("no one left to take "+pl.member+"'s place");names.Add(pl.member+": nobody");continue;}
            Take(m,role,e.id,taken);
            var mm=m;
            var job=AmbushErrand.Send(m.brain,spot,e.kind+" place (resumed)",.5f,x=>{pat.Arrive(x.Brain,role,spot,facing,actor);Note($"AMBUSH resume {e.id}: {mm.id} walked {x.Walked:F0} m to its place ({role})");},
                x=>{pat.Failed(mm.id+" gave up ("+x.Outcome+")");if(mm.brain)PopulationLedger.Release(mm.brain,e.id);mm.role=ScavRole.None;mm.post="";});
            if(!job){pat.Failed(m.id+" could not set out");names.Add(m.id+": could not set out");continue;}
            walked++;names.Add(m.id+" walks there");
        }
        RNote($"{e.id} ({e.kind}): {string.Join(", ",names)}");
    }

    // ---- The Golden Bait -------------------------------------------------------------------------------------------------
    void Bait(KistaWorld w,AmbushLedger.Encounter e,HashSet<MonsterBrain> taken,ref int set,ref int skipped)
    {
        if(e.state!="Waiting" || GoldenBait.All.Any(b=>b && b.id==e.id))return;
        var g=GroupOf(e);
        if(g==null){skipped++;RNote($"{e.id}: its group is gone");return;}
        var loot=e.loot!=""?LootNear(w,e.loot,e.baitAt+Vector3.up*.12f):null;
        if(!loot){skipped++;RNote($"{e.id}: the bait '{e.loot}' is no longer at the arch");return;}
        var s=new BaitSite{room=e.room,tile=e.tile,door=e.at,inward=e.inward,side=e.side,bait=e.baitAt,climbFoot=e.climbFoot,flankSpot=e.flank,fallback=e.fallback,rearSpot=e.rear,lookSpot=e.look,width=e.width,loot=loot,lootFrom=e.site};
        s.landings.AddRange(e.landings);
        foreach(var pl in e.places)
        {
            var role=Role(pl.role);
            var m=OnSpot(g,pl.spot,taken,2.6f)??Spare(g,e.at,taken,e.id);
            if(m==null)continue;
            Take(m,role,e.id,taken);s.crew.Add(m);
        }
        if(!s.crew.Any(m=>m.role==ScavRole.Hider)){foreach(var m in s.crew){PopulationLedger.Release(m.brain,e.id);m.role=ScavRole.None;m.post="";}skipped++;RNote($"{e.id}: no hider left for the beam");return;}
        // A hider needs a body on the beam: the hider first, as when it was built.
        s.crew=s.crew.Where(m=>m.role==ScavRole.Hider).Concat(s.crew.Where(m=>m.role!=ScavRole.Hider)).ToList();
        var gb=GoldenBait.Build(w,g,s,e.id,e.day);
        if(!AmbushTuning.Live.Day(e.day).fallback)gb.Fallback=Vector3.zero;
        set++;
        RNote($"{e.id} (Golden Bait at {e.tile}): bait '{loot.itemName}', {gb.hiders.Count} hider(s), {gb.flankers.Count} on the ground ({string.Join(", ",s.crew.Select(m=>m.id+" "+m.role))})");
    }

    // ---- Dark corridor, nets, bells, lines, crates, errands -----------------------------------------------------------
    void Dark(KistaWorld w,AmbushLedger.Encounter e,HashSet<MonsterBrain> taken,ref int set,ref int walked,ref int skipped)
    {
        var g=GroupOf(e);
        // The fires were put out when it was prepared, whatever became of the hider.
        int put=e.room>=0 && e.count>0?w.Extinguish(e.room,e.count,e.group).Count:0;
        string fires=$"{put} of {e.count} fires put out again";
        if(e.state!="Walking" && e.state!="Waiting" || e.places.Count==0){RNote($"{e.id} (dark corridor, {e.state}): {fires}");return;}
        if(g==null){skipped++;RNote($"{e.id}: {fires}; its group is gone");return;}
        var pl=e.places[0];
        void Post(MonsterBrain body)
        {
            var post=AmbushPost.Hold(body,ScavRole.Hider,e.id,pl.spot,pl.facing);post.reach=3f;
            var r=AmbushLedger.Find(e.id);if(r!=null){r.state="Waiting";AmbushLedger.Changed();}
            post.Woke+=(x,why)=>{var r2=AmbushLedger.Find(e.id);if(r2!=null){r2.state="Sprung";r2.outcome+="; woke: "+why;AmbushLedger.Changed();}};
        }
        var m=OnSpot(g,pl.spot,taken);
        if(m!=null && Flat(m.brain.transform.position-pl.spot).magnitude<1.5f){Take(m,ScavRole.Hider,e.id,taken);Post(m.brain);set++;RNote($"{e.id} (dark corridor): {fires}; {m.id} holds its corner");return;}
        m??=Spare(g,pl.spot,taken,e.id);
        if(m==null){skipped++;RNote($"{e.id} (dark corridor): {fires}; nobody to wait in the dark");return;}
        Take(m,ScavRole.Hider,e.id,taken);
        if(AmbushErrand.Send(m.brain,pl.spot,"wait in the dark (resumed)",.5f,x=>Post(x.Brain),x=>{var r=AmbushLedger.Find(e.id);if(r!=null){r.state="Abandoned";r.outcome+="; hider gave up: "+x.Outcome;}g.ClearRoles(e.id);AmbushLedger.Changed();})){walked++;RNote($"{e.id} (dark corridor): {fires}; {m.id} walks to the corner");}
        else{Post(m.brain);set++;}
    }
    void Net(KistaWorld w,AmbushLedger.Encounter e,ref int set,ref int skipped)
    {
        var g=GroupOf(e);
        string extra="";
        if(e.kind=="Combination" && e.count>0 && e.room>=0)extra=$"; {w.Extinguish(e.room,e.count,e.group).Count} fires put out again";
        if(e.site=="" || e.room<0 || e.room>=w.Rooms.Length){if(extra!="")RNote(e.id+extra);return;}
        var t=TrapMechanism.All.FirstOrDefault(x=>x && x.id==e.site);
        if(!t)
        {
            var net=TrapVariant.Spawn<NetTrap>(w.Rooms[e.room],e.site,e.tile,e.at,e.rot,unchecked(w.plan.seed*31+e.day*7+e.room),g!=null?g.tribe.ToString():"Scavenger",x=>{x.wall=e.wall-.01f;x.ceiling=e.ceiling;});
            if(!net){skipped++;RNote($"{e.id}: the net {e.site} could not be rigged again");return;}
            if(TrapDirector.Live)TrapDirector.Live.Placed.Add(net);Physics.SyncTransforms();
            if(TrapLedger.Get(net.id)!=null)net.Recall();
            AmbushSigns.Fibres(w.transform,e.at+e.rot*Vector3.right*(e.wall-.4f),e.site.GetHashCode());
            t=net;set++;
        }
        // A combination's bell on one of the dungeon's own lines.
        if(e.kind=="Combination" && e.loot!="" && g!=null)
        {
            var line=TrapMechanism.All.OfType<Tripwire>().FirstOrDefault(x=>x && x.id==e.loot);
            if(line && line.Live && !line.GetComponentInChildren<AlarmBell>()){AlarmBell.Hang(line,g,e.id);extra+=$"; bell on {line.id}";}
        }
        RNote($"{e.id} ({e.kind}): net {e.site} {t.State}{extra}");
    }
    void Bell(KistaWorld w,AmbushLedger.Encounter e,ref int set)
    {
        var g=GroupOf(e);if(g==null || e.site=="")return;
        var line=TrapMechanism.All.OfType<Tripwire>().FirstOrDefault(x=>x && x.id==e.site);
        if(e.state=="Armed")
        {
            if(line && !line.GetComponentInChildren<AlarmBell>()){AlarmBell.Hang(line,g,e.id);set++;RNote($"{e.id}: bell on {line.id} ({line.State})");}
            return;
        }
        if(e.state=="Waiting")
        {
            // Its line is still to be strung or mended (taken up again by Wire / Repair): the bell goes on when it is.
            string key=e.site.EndsWith(".wire")?e.site[..^5]:e.tile;
            if(line && line.Live){AlarmBell.Hang(line,g,e.id);e.state="Armed";e.at=line.Mid;set++;RNote($"{e.id}: bell on {line.id}");}
            else{pendingBells[key]=(g,e.id);RNote($"{e.id}: the bell waits for {e.site}");}
        }
    }
    void Wire(KistaWorld w,AmbushLedger.Encounter e,HashSet<MonsterBrain> taken,ref int set,ref int walked,ref int skipped)
    {
        if(e.site=="" || !TrapDirector.Live)return;
        string way=e.site;
        var standing=TrapMechanism.All.OfType<Tripwire>().FirstOrDefault(t=>t && t.id==way+".wire");
        if(e.state=="Laying")
        {
            if(standing){e.state="Armed";return;}
            var g=GroupOf(e);
            var m=g!=null?Spare(g,e.at,taken,e.id):null;
            if(m==null){e.state="Abandoned";e.outcome="nobody left to string it";skipped++;RNote($"{e.id}: nobody left to string {way}");return;}
            Take(m,ScavRole.WirePlacer,e.id,taken);
            pendingLines.Add(way);
            var mm=m;
            var job=AmbushErrand.Send(m.brain,e.at,"lay a wire on "+way+" (resumed)",2.5f,x=>
            {
                pendingLines.Remove(way);
                Tripwire wire=null;string why="no trap director";
                if(TrapDirector.Live && TrapDirector.Live.PlaceWire(way,g.tribe.ToString(),out wire,out why))
                {
                    Fresh(w,wire.a,wire.b,e.id);e.state="Armed";e.at=wire.Mid;e.outcome=$"laid by {mm.id} after walking {x.Walked:F0} m (resumed)";
                    if(pendingBells.TryGetValue(way,out var bell)){pendingBells.Remove(way);AlarmBell.Hang(wire,bell.g,bell.id);var br=AmbushLedger.Find(bell.id);if(br!=null){br.state="Armed";br.at=wire.Mid;}}
                }
                else{e.state="Abandoned";e.outcome="could not string it: "+why;}
                g.ClearRoles(e.id);AmbushLedger.Changed();
            },x=>{pendingLines.Remove(way);e.state="Abandoned";e.outcome=x.Outcome;g.ClearRoles(e.id);AmbushLedger.Changed();});
            if(!job){pendingLines.Remove(way);e.state="Abandoned";skipped++;return;}
            walked++;RNote($"{e.id}: {m.id} walks out again to string {way}");
            return;
        }
        if(e.state=="Abandoned" || standing)return;
        // Strung before the save: it is strung again, in the state the trap book kept for it (sprung, cut, made safe).
        var gg=GroupOf(e);
        if(TrapDirector.Live.PlaceWire(way,gg!=null?gg.tribe.ToString():"Scavenger",out var again,out var why2))
        {
            if(TrapLedger.Get(again.id)!=null)again.Recall();
            set++;RNote($"{e.id}: {again.id} strung again ({again.State})");
        }
        else{skipped++;RNote($"{e.id}: {way}.wire could not be strung again ({why2})");}
    }
    void Repair(KistaWorld w,AmbushLedger.Encounter e,HashSet<MonsterBrain> taken,ref int walked,ref int skipped)
    {
        if(e.state!="Walking")return;
        var t=TrapMechanism.All.FirstOrDefault(x=>x && x.id==e.site);
        var g=GroupOf(e);
        if(!t || g==null){e.state="Abandoned";e.outcome="the trap or its group is gone";skipped++;return;}
        var m=Spare(g,e.at,taken,e.id);
        if(m==null){e.state="Abandoned";e.outcome="nobody left to reset it";skipped++;RNote($"{e.id}: nobody left to reset {t.id}");return;}
        Take(m,ScavRole.WirePlacer,e.id,taken);
        var mm=m;
        var job=AmbushErrand.Send(m.brain,e.at,"repair "+t.id+" (resumed)",2.5f,x=>
        {
            string why="the trap is gone";
            if(t && t.Repair(g.tribe.ToString(),out why))
            {
                e.state=t.State.ToString();e.outcome=$"repaired by {mm.id} after walking {x.Walked:F0} m (resumed)";
                if(t is Tripwire rw && pendingBells.TryGetValue(rw.tile,out var bell)){pendingBells.Remove(rw.tile);AlarmBell.Hang(rw,bell.g,bell.id);var br=AmbushLedger.Find(bell.id);if(br!=null){br.state="Armed";br.at=rw.Mid;}}
            }
            else{e.state="Abandoned";e.outcome="could not repair: "+why;}
            g.ClearRoles(e.id);AmbushLedger.Changed();
        },x=>{e.state="Abandoned";e.outcome=x.Outcome;g.ClearRoles(e.id);AmbushLedger.Changed();});
        if(!job){e.state="Abandoned";skipped++;return;}
        job.ignore=t;walked++;RNote($"{e.id}: {m.id} walks out again to reset {t.id}");
    }
    void Crates(KistaWorld w,AmbushLedger.Encounter e,ref int set)
    {
        if(e.state!="Standing")return;   // one still Building is stacked by StackBarricades as usual
        string name=(e.kind=="Funnel"?"Funnel ":"Barricade ")+e.id;
        if(w.transform.Find(name))return;
        if(e.spots.Count==0){e.state="Building";RNote($"{e.id}: its crates are stacked again");return;}
        var prefab=Resources.Load<GameObject>("Breakables/Crate");if(!prefab)return;
        var holder=new GameObject(name).transform;holder.SetParent(w.transform,true);
        var face=e.facing.sqrMagnitude>.01f?e.facing:Vector3.forward;
        foreach(var at in e.spots)Instantiate(prefab,at,Quaternion.LookRotation(Flat(face).sqrMagnitude>.01f?Flat(face):Vector3.forward),holder).name=e.kind=="Funnel"?"Crate (funnel)":"Crate (barricade)";
        if(e.kind=="Funnel")Renav(w);
        set++;RNote($"{e.id}: {holder.childCount} crate(s) standing again ({e.kind})");
    }
    void Move(KistaWorld w,AmbushLedger.Encounter e,ref int walked)
    {
        if(e.state!="Walking" || e.room<0 || e.room>=w.Rooms.Length)return;
        var g=GroupOf(e);if(g==null)return;
        var den=w.Rooms[e.room].position;int n=0;
        foreach(var m in g.Alive.ToList())
        {
            if(!m.brain || m.brain.Life.IsDead || m.role!=ScavRole.None)continue;
            if(Flat(m.brain.Origin-den).magnitude<6)continue;
            if(Mover(w,g,m,e.room,e.id,e.tile)==""){n++;walked++;}
        }
        if(n==0){e.state="Moved";e.outcome+="; (resumed: nobody left to walk)";}
        RNote($"{e.id}: {n} member(s) take up the walk to {e.tile} again");
    }
}
