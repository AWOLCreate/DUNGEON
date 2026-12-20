using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// Section 46's further patterns, the rear guard and lookout, wounded retreat, injured prey and the "no exact route" rule,
// each through the real overnight planner (one pattern per night, the others switched off in the trial's tuning).
public static partial class AmbushCheck
{
    static readonly string[] AllKinds={"goldenbait","wire","alarm","repair","darkcorridor","barricade","pit","net","relocate","combo","falseretreat","closingjaw","falsecorpse","lootguard","stalk","funnel"};
    // The patterns added in pass 3: the older trials switch them off so their own nights stay as they were.
    static readonly string[] Pass3Kinds={"falseretreat","closingjaw","falsecorpse","lootguard","stalk","funnel"};
    static string[] Off(params string[] kinds)=>kinds.Concat(Pass3Kinds).Distinct().ToArray();
    static void Only(params string[] kinds)=>AmbushTuning.Live.disabledKinds=AllKinds.Except(kinds).ToArray();
    public static void Patterns()=>Begin("patterns");

    static AmbushCandidate Accepted(string kind)=>AmbushDirector.Live.LastNight.FirstOrDefault(c=>c.kind==kind && c.accepted);
    static string Why(string kind)=>string.Join("; ",AmbushDirector.Live.LastNight.Where(c=>c.kind==kind).Take(4).Select(c=>c.tile+": "+(c.accepted?"accepted":c.reason)));
    static AmbushPattern PatternOf(AmbushCandidate c)=>c==null?null:AmbushPattern.All.LastOrDefault(x=>x && x.id==c.note);
    static IEnumerator Until(System.Func<bool> done,float most){float t=Time.time+most;while(Time.time<t && !done())yield return null;}
    // The home group: the largest group of the ruins' own dens (chosen once a suite, so it stays the same group).
    static string homeId="";
    // A floor spot at one of the given distances from 'at' with a clear sight of 'look' from eye height, on about the same
    // level, not within 'keepOff' of 'avoid' (preferring the directions in 'prefer' first). Vector3.zero when none.
    static Vector3 ViewSpot(Vector3 at,Vector3 look,float[] dists,Vector3 prefer,Vector3 avoid,float keepOff,float level=1.2f)
    {
        var basis=Flat(prefer).sqrMagnitude>.01f?Flat(prefer).normalized:Vector3.forward;
        foreach(float d in dists)foreach(float a in new[]{0f,30f,-30f,60f,-60f,90f,-90f,135f,-135f,180f})
        {
            var s=Floor(at+Quaternion.Euler(0,a,0)*basis*d);
            if(Mathf.Abs(s.y-at.y)>level || keepOff>0 && Flat(s-avoid).magnitude<keepOff)continue;
            if(TrapAnchors.Sight(s+Vector3.up*1.6f,look) && TrapAnchors.Sight(s+Vector3.up*1.38f,look))return s;   // the camera rides a little below 1.6 m
        }
        return Vector3.zero;
    }
    static ScavGroup Home()=>ScavengerGroups.All.FirstOrDefault(x=>x.id==homeId && !x.Eliminated) ?? ScavengerGroups.All.Where(x=>x.id.StartsWith("G-r") && !x.Eliminated).OrderByDescending(x=>x.Survivors).FirstOrDefault();
    // Between trial nights the group is made whole again (a member may have run into a trap chasing the player, as the
    // natural night allows): each pattern is then tested with the members it needs, and the mending is reported.
    // Trial scaffolding: free members that wandered off in earlier trials go back to their own ground before a night
    // whose crew must walk to its places (a member rightly refuses a way past a live trap it knows, and one left on the
    // far side of the ruins' fire grate would make that night's refusals about the trial, not the pattern).
    static void SendHome()
    {
        var g=Home();if(g==null)return;var moved=new List<string>();
        foreach(var m in g.Alive.Where(x=>x.brain && !x.brain.Life.IsDead && x.role==ScavRole.None && !x.brain.GetComponent<AmbushErrand>() && !(x.brain.TryGetComponent<AmbushPost>(out var hold) && hold.Holding) && !(x.brain.TryGetComponent<AmbushPerch>(out var pc) && pc.Hidden)))
        {
            var home=m.brain.Origin;
            if(Flat(home-m.brain.transform.position).magnitude<10 || !NavMesh.SamplePosition(home,out var hit,3,NavMesh.AllAreas))continue;
            m.brain.transform.position=hit.position;moved.Add(m.id);
        }
        Physics.SyncTransforms();
        if(moved.Count>0)Data("trial: sent home before the night: "+string.Join(", ",moved));
    }
    static void Rest()
    {
        var g=Home();if(g==null)return;var mended=new List<string>();
        foreach(var m in g.Alive.Where(x=>x.brain && !x.brain.Life.IsDead))
        {
            var sb=StatusBearer.Of(m.brain,false);
            if(sb)foreach(StatusKind k in System.Enum.GetValues(typeof(StatusKind)))sb.Clear(k);
            if(m.brain.Life.CurrentHealth<m.brain.Life.maxHealth){mended.Add(m.id+" "+(m.Health01*100).ToString("F0")+"%");m.brain.Life.RestoreFullHealth();}
            if(m.role==ScavRole.Retreat){m.role=ScavRole.None;m.retreating=false;}
        }
        if(mended.Count>0)Data("trial rest: mended "+string.Join(", ",mended));
    }

    static IEnumerator PatternSuite(int seed)
    {
        var t=AmbushTuning.Live;var run=RunManager.Instance;
        var keep=(kinds:t.disabledKinds,per:t.perMember,max:t.maxBudget,cap:t.maxChangesPerNight,danger:t.localDanger,days:run.maxDays);
        try
        {
            homeId="";var load=Load(seed);while(load.MoveNext())yield return load.Current;
            homeId=Home()?.id??"";Data("home group: "+(Home()!=null?Home().ToString():"none"));
            run.currentDay=1;run.expeditionDangerLevel=0;run.maxDays=14;
            t.perMember=8;t.maxBudget=40;t.maxChangesPerNight=10;t.localDanger=40;
            var day1=DayOne(6);while(day1.MoveNext())yield return day1.Current;

            // R47.11: a room visited while no member could see it leaves no trace in what the group knows or plans.
            var g=Home();
            var seen0=new HashSet<int>(g.Known.Where(f=>f.kind=="seen" || f.kind=="fight" || f.kind=="heard").Select(f=>f.room));
            int blind=g.territory.Where(r=>r>0 && !seen0.Contains(r) && !g.dens.Contains(r)).OrderByDescending(r=>r).FirstOrDefault();
            var brains=g.Alive.Where(m=>m.brain).Select(m=>m.brain).ToList();
            foreach(var b in brains)b.gameObject.SetActive(false);
            if(blind>0){Put(Floor(W.Rooms[blind].position));foreach(var _ in Wait(3))yield return null;}
            Put(Caravan());
            foreach(var b in brains)if(b)b.gameObject.SetActive(true);
            foreach(var _ in Wait(1))yield return null;

            // Night 1 (day 2): the Golden Bait, for the rear guard and lookout fixture.
            Only("goldenbait");
            var adv=Advance();while(adv.MoveNext())yield return adv.Current;
            var known=g.Known.ToList();
            var cands=AmbushDirector.Live.LastNight;
            string blindId=blind>0?W.plan.rooms[blind].id:"";
            Ok(blind>0 && known.All(f=>f.room!=blind || f.kind!="seen" && f.kind!="heard" && f.kind!="fight") && cands.All(c=>!c.evidence.Contains("seen in "+blindId+" ") && !c.evidence.EndsWith("seen in "+blindId)),
                $"R47.11: the party walked {blindId} unobserved; the group knows nothing of it and no candidate cites it ({known.Count} facts: {string.Join(", ",known.Select(f=>f.kind+"@"+f.room).Distinct().Take(12))})");
            var gb=FindBait();
            if(gb)
            {
                var roles=RearAndLookout(gb.Site);while(roles.MoveNext())yield return roles.Current;
                var tell=InterruptTell(gb.Site);while(tell.MoveNext())yield return tell.Current;
                if(gb.Now==GoldenBait.Phase.Waiting)gb.Exposed("trial: the setup is called off",null);
            }
            else Ok(false,"no Golden Bait on night 1 for the rear guard and lookout fixture ("+Why("goldenbait")+")");
            Put(Caravan());foreach(var _ in Wait(10))yield return null; Rest();

            // Day 3: loot guard.
            Only("lootguard");
            adv=Advance();while(adv.MoveNext())yield return adv.Current;
            var lg=LootGuardTrial();while(lg.MoveNext())yield return lg.Current; Rest();
            // Days 4 and 5: closing jaw, walked into; then one side spotted early.
            // The jaw nights: other creatures hold still (a den hound fighting a side while it waits is ecology, not the pattern).
            var jawHeld=HoldStrays(Vector3.zero,1e5f);Only("closingjaw");
            adv=Advance();while(adv.MoveNext())yield return adv.Current;jawHeld.AddRange(HoldStrays(Vector3.zero,1e5f));
            var cj=JawTrial(false);while(cj.MoveNext())yield return cj.Current; Rest();Release(jawHeld);
            jawHeld=HoldStrays(Vector3.zero,1e5f);Only("closingjaw");
            adv=Advance();while(adv.MoveNext())yield return adv.Current;jawHeld.AddRange(HoldStrays(Vector3.zero,1e5f));
            cj=JawTrial(true);while(cj.MoveNext())yield return cj.Current; Rest();Release(jawHeld);
            // Days 6 and 7: false retreat; the party breaks off the pursuit, then follows and is led in.
            SendHome();Only("falseretreat");
            adv=Advance();while(adv.MoveNext())yield return adv.Current;
            var fr=FalseRetreatTrial(false);while(fr.MoveNext())yield return fr.Current; Rest();
            SendHome();Only("falseretreat");
            adv=Advance();while(adv.MoveNext())yield return adv.Current;
            fr=FalseRetreatTrial(true);while(fr.MoveNext())yield return fr.Current; Rest();
            // Day 8: false corpse by the treasure.
            Only("falsecorpse");
            adv=Advance();while(adv.MoveNext())yield return adv.Current;
            var fc=CorpseTrial();while(fc.MoveNext())yield return fc.Current; Rest();
            // Day 9: injured prey: seen limping by day, stalked by night; a healthy party passes, a hurt one is attacked.
            var pr=PreyTrial();while(pr.MoveNext())yield return pr.Current; Rest();
            // After the stalker's night (a lone body seen first would be the prey it waits for instead).
            var al=AloneTrial();while(al.MoveNext())yield return al.Current; Rest();
            // Day 10: pitfall funnel; a hound is drawn across the hidden pit.
            Only("funnel");
            adv=Advance();while(adv.MoveNext())yield return adv.Current;
            var fu=FunnelTrial();while(fu.MoveNext())yield return fu.Current; Rest();
            // A wounded member falls back to its den.
            var rt=RetreatTrial();while(rt.MoveNext())yield return rt.Current;
            // Persistence: every pattern's outcome is in the saved book; a reload neither re-arms nor repeats a night.
            var mine=AmbushLedger.Encounters.Where(e=>new[]{"FalseRetreat","ClosingJaw","FalseCorpse","LootGuard","Stalk","Funnel"}.Contains(e.kind)).Select(e=>(e.id,e.state)).ToList();
            AmbushLedger.Store();AmbushLedger.Clear();AmbushLedger.Begin(W.plan.expedition);
            var back=mine.Select(x=>(x.id,AmbushLedger.Find(x.id)?.state)).ToList();
            string again=AmbushDirector.Live.ApplyNight(W,W.plan.day,false);
            Ok(mine.Count>=6 && back.All(x=>mine.Any(m=>m.id==x.id && m.state==x.Item2)) && again=="already applied",
                $"the patterns' outcomes survive a reload of the ambush book and the night is not applied again ({again}): {string.Join(", ",back.Select(x=>x.id+" "+x.Item2))}");
        }
        finally
        {
            t.disabledKinds=keep.kinds;t.perMember=keep.per;t.maxBudget=keep.max;t.maxChangesPerNight=keep.cap;t.localDanger=keep.danger;run.maxDays=keep.days;
            hp.ConfigureState(90000,90000,false);
        }
    }

    // ---- R45.8: rear guard and ranged lookout ----------------------------------------------------------------------------
    static IEnumerator RearAndLookout(AmbushDirector.BaitSite s)
    {
        Ok(s.rearSpot!=Vector3.zero && s.lookSpot!=Vector3.zero,$"the arch's site has a rear-guard place ({s.rearSpot:F1}, {Flat(s.rearSpot-s.door).magnitude:F1} m from the door) and a lookout place ({s.lookSpot:F1}, {Flat(s.lookSpot-s.door).magnitude:F1} m back, in view of the passage)");
        if(s.rearSpot==Vector3.zero || s.lookSpot==Vector3.zero)yield break;
        Put(Caravan());
        var gb=FixtureRoles(s,ScavRole.Hider,ScavRole.Flanker,ScavRole.Guard,ScavRole.Observer);
        var st=Settle();while(st.MoveNext())yield return st.Current;
        var rear=gb.rearGuards.FirstOrDefault();var look=gb.lookouts.FirstOrDefault();
        Ok(rear && look && rear.Holding && look.Holding && Flat(rear.transform.position-s.rearSpot).magnitude<.6f && Flat(look.transform.position-s.lookSpot).magnitude<.6f,
            $"with four members the arch takes a hider, a flanker, a rear guard at the back and a lookout well back ({gb.hiders.Count} hider, {gb.flankers.Count-gb.rearGuards.Count-gb.lookouts.Count} flanker, {gb.rearGuards.Count} rear guard, {gb.lookouts.Count} lookout)");
        if(rear)Snap("am_rear_guard",rear.transform.position,s.door-rear.transform.position);if(look)Snap("am_lookout",look.transform.position,-s.inward);
        // The party comes up the passage: the lookout sees it first and signals; the drop follows; the rear guard joins.
        var h=gb.hiders[0];
        Put(Floor(s.door-s.inward*9));Look(s.inward);
        for(int f=0;f<30*14 && gb.Now==GoldenBait.Phase.Waiting;f++)
        {
            var to=Flat(gb.BaitSpot-p.transform.position);
            if(to.magnitude>.6f)cc.Move(to.normalized*2.2f*Time.deltaTime+Vector3.down*.05f);
            Look(to.sqrMagnitude>.01f?to:s.inward);
            yield return null;
        }
        int signals=gb.LookoutSignals;
        foreach(var _ in Wait(2))yield return null;
        Ok(signals>0 && (gb.Now==GoldenBait.Phase.Sprung || gb.Now==GoldenBait.Phase.Spent) && !rear.Holding && rear.Alerted && rear.Quarry==hp,
            $"the lookout signalled the hiders as the party came up the passage ({signals} signals); the drop came ({gb.Now}); the rear guard left its post for the player ({rear.WokeBy}, target {(rear.Brain.Target?rear.Brain.Target.name:"none")})");
        foreach(var x in gb.hiders)if(x && !x.Brain.Life.IsDead)x.Brain.Life.TakeDamage(x.Brain.Life.CurrentHealth);
        foreach(var x in gb.flankers)if(x && x.Brain && !x.Brain.Life.IsDead)x.Brain.Life.TakeDamage(x.Brain.Life.CurrentHealth);
        Put(Caravan());foreach(var _ in Wait(1))yield return null;
        // A group of two still makes a viable arch: hider and flanker, no rear guard or lookout.
        var small=FixtureRoles(s,ScavRole.Hider,ScavRole.Flanker);
        Ok(small.hiders.Count==1 && small.rearGuards.Count==0 && small.lookouts.Count==0,$"with two members the arch is a hider and a flanker (the optional rear guard and lookout are left out)");
        foreach(var x in small.hiders)if(x && !x.Brain.Life.IsDead)x.Brain.Life.TakeDamage(x.Brain.Life.CurrentHealth);
        foreach(var x in small.flankers)if(x && x.Brain && !x.Brain.Life.IsDead)x.Brain.Life.TakeDamage(x.Brain.Life.CurrentHealth);
        foreach(var _ in Wait(1))yield return null;
    }
    static GoldenBait FixtureRoles(AmbushDirector.BaitSite s,params ScavRole[] roles)
    {
        foreach(var old in GoldenBait.All.Where(x=>x && x.id.StartsWith("fixture")).ToList())
        {
            foreach(var h in old.hiders)if(h)Object.Destroy(h.gameObject);
            foreach(var f in old.flankers)if(f)Object.Destroy(f.gameObject);
            if(old.Bait)Object.Destroy(old.Bait.gameObject);
            Object.Destroy(old.gameObject);
        }
        var def=Resources.Load<MonsterDefinition>("Hunt/Scavenger");
        var g=new ScavGroup{id="G-fixture"+(++fixtures),tribe=Tribe.Scavenger};
        var site=new AmbushDirector.BaitSite{room=s.room,tile=s.tile,door=s.door,inward=s.inward,side=s.side,width=s.width,hide=s.hide,bait=s.bait,climbFoot=s.climbFoot,flankSpot=s.flankSpot,fallback=s.fallback,rearSpot=s.rearSpot,lookSpot=s.lookSpot,lootFrom="test fixture"};
        site.landings.AddRange(s.landings);
        for(int k=0;k<roles.Length;k++)
        {
            var b=CreatureVariants.Spawn(def,s.door+s.inward*.75f+Vector3.up*5.25f,Quaternion.LookRotation(s.inward));
            var m=new ScavMember{id=g.id+"/m"+k,brain=b,role=roles[k]};
            g.members.Add(m);site.crew.Add(m);
        }
        var item=Resources.LoadAll<ItemDefinition>("Loadout").FirstOrDefault(d=>d && d.worldPrefab && d.category==ItemKind.Consumable);
        var loot=Object.Instantiate(item.worldPrefab,s.bait,Quaternion.identity,W.transform);loot.name="FIXTURE bait";
        loot.GetComponent<LootItem>().SetData(item.Create());
        site.loot=loot.GetComponent<LootItem>();
        ScavengerGroups.All.Add(g);
        return GoldenBait.Build(W,g,site,"fixture:"+fixtures,W.plan.day);
    }

    // ---- R45.14: interrupting the drop during its tell ----------------------------------------------------------------
    static IEnumerator InterruptTell(AmbushDirector.BaitSite s)
    {
        var gb=Fixture(s);var h=gb.hiders[0];
        var st=Settle();while(st.MoveNext())yield return st.Current;
        Put(Floor(s.door-s.inward*5));Look(s.inward);
        int hp0=hp.CurrentHealth;
        for(int f=0;f<30*14 && h.Now!=AmbushPerch.Phase.Telling;f++)
        {
            var to=Flat(gb.BaitSpot-p.transform.position);
            if(to.magnitude>.6f && h.Waiting)cc.Move(to.normalized*3f*Time.deltaTime+Vector3.down*.05f);
            Look(to.sqrMagnitude>.01f?to:s.inward);
            yield return null;
        }
        bool telling=h.Now==AmbushPerch.Phase.Telling;
        var planned=h.Landing;
        int hiderHits=0;System.Action<CombatImpact> onHit=i=>{if(i.source && i.source.GetComponentInParent<MonsterBrain>()==h.Brain)hiderHits++;};hp.Impact+=onHit;
        if(telling)h.Brain.Life.ReceiveHit(new CombatImpact(p.transform,h.Head,"Arrow","player",5,0,0,null,Vector3.up));
        bool knocked=h.Now==AmbushPerch.Phase.Knocked;
        for(int f=0;f<30*4 && h.Now!=AmbushPerch.Phase.Released;f++)yield return null;
        float fromPlan=Flat(h.transform.position-planned).magnitude;
        hp.Impact-=onHit;
        Ok(telling && knocked && hiderHits==0,
            $"R45.14: struck during its tell, the hider is knocked off the beam instead of dropping on the player (knocked {knocked}; it came down {fromPlan:F1} m from its planned landing; no blow from it on the way down ({hiderHits}); the player took {hp0-hp.CurrentHealth} in all, the flanker included)");
        if(!h.Brain.Life.IsDead)h.Brain.Life.TakeDamage(h.Brain.Life.CurrentHealth);
        Put(Caravan());foreach(var _ in Wait(1))yield return null;
    }

    // ---- R46.9: a portable light reveals the dark corridor's hider ---------------------------------------------------
    static IEnumerator LightReveal(AmbushPost post)
    {
        var tune=AmbushTuning.Live;
        var head=post.transform.position+Vector3.up*(post.Brain.data?post.Brain.data.height*.8f:1.1f);
        // Stand where it is in view, at 30 degrees off the line of sight (too far off to notice it unlit).
        Vector3 stand=Vector3.zero;
        foreach(float d in new[]{7f,6f,8f,5f,9f})
            foreach(float a in new[]{0f,60f,-60f,120f,-120f,180f})
            {
                var at=Floor(post.transform.position+Quaternion.Euler(0,a,0)*Flat(post.Facing.sqrMagnitude>.01f?post.Facing:Vector3.forward).normalized*d);
                if(TrapAnchors.Sight(at+Vector3.up*1.6f,head)){stand=at;break;}
            }
            // (first that sees it)
        if(stand==Vector3.zero){Ok(false,"R46.9: no place in view of the dark corridor's hider");yield break;}
        Put(stand);
        var eye=stand+Vector3.up*1.6f;
        Look(Quaternion.Euler(0,30,0)*(head-eye));
        float dark=LightProbe.At(head);
        foreach(var _ in Wait(1.5f))yield return null;
        bool unseen=post.Holding;
        { var camP=p.playerCamera?p.playerCamera.transform.position:p.transform.position+Vector3.up*1.6f;Look(head-camP);PlayerShot("am_dark_corridor_unlit");Look(Quaternion.Euler(0,30,0)*(head-camP)); }   // one frame-less look for the record
        var lamp=ConjuredLight.Cast(p.transform,LightKind.Torch);
        LightProbe.Refresh();
        float lit=0;
        // The light held up from where the party stands, then carried a step nearer (still out of its reach) if it is not enough.
        float litAt=Flat(stand-post.transform.position).magnitude;
        foreach(float near in new[]{0f,4.2f})
        {
            if(!post.Holding)break;
            if(near>0 && litAt>near){var step=Floor(post.transform.position+Flat(p.transform.position-post.transform.position).normalized*near);Put(step);litAt=Flat(step-post.transform.position).magnitude;}
            for(float t0=Time.time;Time.time-t0<2.5f && post.Holding;){lit=Mathf.Max(lit,LightProbe.At(head));Look(Quaternion.Euler(0,30,0)*(head-(p.transform.position+Vector3.up*1.6f)));yield return null;}
        }
        { var cam=p.playerCamera?p.playerCamera.transform:p.transform;var to=head-cam.position;
          Data($"light reveal: cam sight {TrapAnchors.Sight(cam.position,head)}, eye sight {TrapAnchors.Sight(p.transform.position+Vector3.up*1.6f,head)}, angle {Vector3.Angle(cam.forward,to):F0}, {to.magnitude:F1} m, cam at {cam.position-p.transform.position:F2}, lamp {(lamp?lamp.name:"none")}, brain {post.Brain.enabled}"); }
        Ok(dark<tune.lightReveal && unseen && !post.Holding && post.WokeBy=="seen" && lit>=tune.lightReveal,
            $"R46.9: in the dark corridor the hider goes unnoticed (light {dark:F2} < {tune.lightReveal:F2}, still waiting after 1.5 s at {Flat(stand-post.transform.position).magnitude:F1} m, 30 degrees off); a carried light reveals it (light {lit:F2} at {litAt:F1} m, it is {(post.Holding?"still hidden":"found: "+post.WokeBy)})");
        { var camP=p.playerCamera?p.playerCamera.transform.position:p.transform.position+Vector3.up*1.6f;Look(head-camP);PlayerShot("am_dark_corridor_torch"); }
        if(lamp)Object.Destroy(lamp.gameObject);
        Put(Caravan());foreach(var _ in Wait(1))yield return null;
    }

    // ---- R44.1: the loot guard ---------------------------------------------------------------------------------------------
    static IEnumerator LootGuardTrial()
    {
        var c=Accepted("lootguard");var pat=PatternOf(c);
        Ok(c!=null && pat && pat.State=="Waiting" && pat.posts.Count==1 && pat.posts[0].Holding && pat.loot,
            $"R44.1: a member guards the group's loot ({(c!=null?c.ToString():Why("lootguard"))}; {(pat?pat.State+", loot '"+(pat.loot?pat.loot.name:"none")+"'":"no pattern")})");
        if(!pat || pat.posts.Count==0 || !pat.loot)yield break;
        Snap("am_loot_guard",pat.posts[0].transform.position,pat.loot.transform.position-pat.posts[0].transform.position);
        var guard=pat.posts[0];
        // Taken from behind it (out of its view, out of reach): the guard turns on the thief.
        var away=Flat(pat.lootAt-guard.transform.position).normalized;
        Put(Floor(pat.lootAt+away*3.5f));Look(away);
        foreach(var _ in Wait(.5f))yield return null;
        bool held=guard.Holding;
        pat.loot.transform.position=p.transform.position+Vector3.up*.5f;
        var u=Until(()=>pat.State!="Waiting",2);while(u.MoveNext())yield return u.Current;
        Ok(held && pat.State=="Robbed" && guard.Alerted && guard.Quarry==hp,$"taking the guarded loot sets the guard on the thief ({pat.State}: {pat.How}; target {(guard.Brain.Target?guard.Brain.Target.name:"none")})");
        Put(Caravan());foreach(var _ in Wait(8))yield return null;
    }

    // ---- R46.4: false retreat ----------------------------------------------------------------------------------------------
    static IEnumerator FalseRetreatTrial(bool follow)
    {
        var c=Accepted("falseretreat");var pat=PatternOf(c);
        Ok(c!=null && pat && pat.State=="Waiting" && pat.actor && !pat.actor.enabled && pat.posts.Count>=1 && pat.posts.All(x=>x.Holding),
            $"R46.4: false retreat set up: a lure in view ({(pat&&pat.Feigned?"feigning a wound":"wounded")}), {pat?.posts.Count} waiting past the doorway, {c?.paid} points ({(c!=null?c.ToString():Why("falseretreat"))}; lure {(pat&&pat.actor?pat.actor.Life.CurrentHealth+"/"+pat.actor.Life.maxHealth:"none")})");
        if(!pat || !pat.actor || pat.State!="Waiting")yield break;
        Snap("am_false_retreat_lure"+(follow?"_2":""),pat.actor.transform.position,pat.actor.transform.forward);foreach(var sp in pat.posts)if(sp)Snap("am_false_retreat_hider"+(follow?"_2":"")+"_"+pat.posts.IndexOf(sp),sp.transform.position,-sp.Facing);
        // The party sees the lure from across its room.
        var lure=pat.actor.transform.position;
        var dir=Flat(lure-pat.cover).normalized;
        Put(Floor(lure+dir*8));Look(lure+Vector3.up*1.1f-(p.transform.position+Vector3.up*1.6f));
        var u=Until(()=>pat.State!="Waiting",3);while(u.MoveNext())yield return u.Current;
        bool fled=pat.State=="Fleeing";
        if(!follow)
        {
            // The party stays where it is: nobody is led in, the waiting ones stand down.
            u=Until(()=>pat.Resolved,AmbushTuning.Live.pursuitBreakSeconds*2+20);while(u.MoveNext())yield return u.Current;
            Ok(fled && pat.State=="Broken" && pat.posts.All(x=>!x.Holding && x.WokeBy=="stand down"),$"breaking off the pursuit: the lure ran ({pat.LureFled:F0} m) but nobody followed; {pat.State}: {pat.How}");
        }
        else
        {
            // The party gives chase and runs into the waiting members.
            for(float t0=Time.time;Time.time-t0<12 && !pat.Resolved;)
            {
                var to=Flat(pat.zone-p.transform.position);
                if(to.magnitude>.5f)cc.Move(to.normalized*4f*Time.deltaTime+Vector3.down*.05f);
                // Eyes on the fleeing lure, as a chaser's are (not searching the corners for anyone waiting).
                var lureAt=pat.actor?pat.actor.transform.position+Vector3.up*1.1f:pat.zone;
                var look=lureAt-(p.transform.position+Vector3.up*1.6f);Look(look.sqrMagnitude>.01f?look:dir);
                yield return null;
            }
            Ok(fled && pat.State=="Sprung" && pat.posts.All(x=>!x.Holding && x.Alerted && x.Quarry==hp),$"following the lure leads into the waiting members, who go for the player ({pat.State}: {pat.How})");
        }
        Put(Caravan());foreach(var _ in Wait(8))yield return null;
    }

    // Trial scaffolding: other creatures near a set-piece hold still for its few seconds (a den hound wandering into the
    // closing jaw fights a side, which is the ecology at work, not the pattern under test). Returns them to restore.
    static List<MonsterBrain> HoldStrays(Vector3 at,float r)
    {
        var g=Home();var held=new List<MonsterBrain>();
        foreach(var mb in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))
        {
            if(!mb.enabled || mb.Life.IsDead || g!=null && g.members.Any(x=>x.brain==mb))continue;
            if(Flat(mb.transform.position-at).magnitude>r)continue;
            mb.enabled=false;held.Add(mb);
        }
        if(held.Count>0)Data($"trial: {held.Count} other creature(s) within {r:F0} m hold still: {string.Join(", ",held.Select(x=>x.name))}");
        return held;
    }
    static void Release(List<MonsterBrain> held){foreach(var mb in held)if(mb && !mb.Life.IsDead)mb.enabled=true;}
    // ---- R46.6: closing jaw ------------------------------------------------------------------------------------------------
    static IEnumerator JawTrial(bool early)
    {
        var c=Accepted("closingjaw");var pat=PatternOf(c);
        Ok(c!=null && pat && pat.State=="Waiting" && pat.posts.Count==2 && pat.posts.All(x=>x.Holding),$"R46.6: closing jaw set: two members beside two doorways of {c?.tile}, {c?.paid} points ({(c!=null?c.ToString():Why("closingjaw"))}; {pat?.State}, posts {(pat?string.Join(", ",pat.posts.Select(x=>x?(x.Holding?"holding":"woke by "+x.WokeBy):"gone")):"")})");
        if(!pat || pat.posts.Count<2 || pat.State!="Waiting")yield break;
        var a=pat.posts[0];var b=pat.posts[1];
        var strays=HoldStrays(pat.zone,25);
        Snap("am_jaw_side_a"+(early?"_early":""),a.transform.position,pat.zone-a.transform.position);Snap("am_jaw_side_b"+(early?"_early":""),b.transform.position,pat.zone-b.transform.position);
        if(!early)
        {
            Put(Floor(pat.zone));Look(Flat(a.transform.position-pat.zone)+Vector3.down*3);   // looking at the floor, at neither side
            var u=Until(()=>pat.Resolved,2);while(u.MoveNext())yield return u.Current;
            Ok(pat.State=="Closed" && a.Alerted && b.Alerted && a.Quarry==hp && b.Quarry==hp,$"reaching the middle, both sides close in on the player ({pat.State}: {pat.How}; sides {string.Join(", ",new[]{a,b}.Select(x=>$"alerted {x.Alerted}, quarry {(x.Quarry?x.Quarry.name:"none")}, target {(x.Brain.Target?x.Brain.Target.name:"none")}, {x.Brain.State}"))})");
        }
        else
        {
            // Spotted early from the doorway: that side fights, the other falls back.
            var head=a.transform.position+Vector3.up*1.1f;
            var eye=ViewSpot(a.transform.position,head,new[]{5f,6f,4.5f,7f},a.transform.position-pat.zone,pat.zone,pat.radius+1.5f);
            if(eye==Vector3.zero){Release(strays);Ok(false,"no place to spot one side of the jaw from outside its middle");yield break;}
            Put(eye);Look(a.transform.position+Vector3.up*1.1f-(eye+Vector3.up*1.6f));
            var u=Until(()=>pat.Resolved,3);while(u.MoveNext())yield return u.Current;
            Ok(pat.State=="Disrupted" && !a.Holding && a.WokeBy=="seen" && !b.Holding && b.WokeBy=="disrupted" && !b.Alerted && b.Brain.Migrating,
                $"spotting one side early disrupts the jaw: it fights alone ({a.WokeBy}) and the other side falls back instead of closing ({b.WokeBy}, heading home {b.Brain.Migrating}); {pat.How}");
        }
        Release(strays);
        Put(Caravan());foreach(var _ in Wait(8))yield return null;
    }

    // ---- R46.10: false corpse by the treasure ------------------------------------------------------------------------------
    static IEnumerator CorpseTrial()
    {
        var c=Accepted("falsecorpse");var pat=PatternOf(c);
        Ok(c!=null && pat && pat.State=="Waiting" && pat.actor && !pat.actor.enabled && pat.loot,$"R46.10: false corpse: a member lies still beside the treasure ({(c!=null?c.ToString():Why("falsecorpse"))}; '{(pat&&pat.loot?pat.loot.name:"none")}')");
        if(!pat || !pat.actor || pat.State!="Waiting")yield break;
        Snap("am_false_corpse",pat.actor.transform.position,pat.loot?pat.loot.transform.position-pat.actor.transform.position:pat.actor.transform.forward);
        foreach(var _ in Wait(9))yield return null;
        Ok(pat.BreathRise>.01f && pat.Twitches>0 && pat.State=="Waiting",$"its breathing ({pat.BreathRise*100:F1} cm rise) and twitches ({pat.Twitches} in 9 s) are there to be noticed; nobody near, it keeps still");
        // A player who watches it closely sees it breathing: it knows it is found and gets up.
        var lie=pat.actor.transform.position;
        var at=ViewSpot(lie,lie+Vector3.up*.3f,new[]{4f,3.5f,5f,4.5f,3f,5.5f,2.8f},lie-pat.loot.transform.position,lie,AmbushTuning.Live.corpseReach+.8f,2.2f);
        Data(at==Vector3.zero?"corpse watch: no clear view found; from behind it":"corpse watch: a clear view found");
        if(at==Vector3.zero)at=Floor(lie+Flat(pat.loot.transform.position-lie).normalized*-4f);
        Put(at);Look(lie+Vector3.up*.3f-(at+Vector3.up*1.6f));yield return null;yield return null;
        // Checked from the real camera once there; if something low is in the way, the next clear spot round it.
        foreach(float d in new[]{4f,3.5f,5f,3f,4.5f,5.5f})foreach(float ang in new[]{0f,45f,-45f,90f,-90f,135f,-135f,180f})
        {
            var cam0=p.playerCamera?p.playerCamera.transform:p.transform;
            if(TrapAnchors.Sight(cam0.position,lie+Vector3.up*.3f))break;
            var basis=Flat(lie-pat.loot.transform.position).sqrMagnitude>.01f?Flat(lie-pat.loot.transform.position).normalized:Vector3.forward;
            var s2=Floor(lie+Quaternion.Euler(0,ang,0)*basis*d);if(Mathf.Abs(s2.y-lie.y)>2.2f)continue;
            at=s2;Put(at);Look(lie+Vector3.up*.3f-(cam0.position));yield return null;
        }
        { var cam1=p.playerCamera?p.playerCamera.transform:p.transform;Look(lie+Vector3.up*.3f-cam1.position); }
        var u=Until(()=>pat.Resolved,3);while(u.MoveNext())yield return u.Current;
        { var cam=p.playerCamera?p.playerCamera.transform:p.transform;var pt=pat.actor.transform.position+Vector3.up*.3f;var to=pt-cam.position;
          Data($"corpse watch: from {Flat(at-lie).magnitude:F1} m, cam {to.magnitude:F1} m, angle {Vector3.Angle(cam.forward,to):F0}, sight {TrapAnchors.Sight(cam.position,pt)}, eye-height sight {TrapAnchors.Sight(at+Vector3.up*1.6f,lie+Vector3.up*.3f)}, lies at {lie:F1} vs actor {pat.actor.transform.position:F1}"); }
        Ok(pat.State=="SeenThrough" && pat.actor.enabled && pat.actor.Target==hp,$"watched closely, it is seen breathing and rises to fight ({pat.State}: {pat.How}; target {(pat.actor.Target?pat.actor.Target.name:"none")})");
        Put(Caravan());foreach(var _ in Wait(8))yield return null;
    }

    // A capture of a prepared post for the record (Dungeon-logs/AM-captures): from a clear floor spot a few metres off, on the
    // side 'prefer' points to, with a test fill light at the camera (the ruins are dark).
    static void Snap(string name,Vector3 target,Vector3 prefer,bool fill=true)
    {
        var look=target+Vector3.up*.7f;
        var at=ViewSpot(target,look,new[]{4.5f,3.5f,6f,3f},prefer,target,2f,2f);
        if(at==Vector3.zero)at=Floor(target+(Flat(prefer).sqrMagnitude>.01f?Flat(prefer).normalized:Vector3.forward)*4);
        Shot(name,at+Vector3.up*1.55f,look,60,fill);
    }
    // ---- R46.12: injured or isolated prey ----------------------------------------------------------------------------------
    // R46.12, the third sign: a body alone. A party of two is built (a second member as the host's world holds one,
    // NetworkTraveller.Spawn: no network is run; network play stays unverified): side by side and healthy it is no prey;
    // once the partner is far off, the one left alone is, and a member that sees it remembers it so.
    // The party keeps in a watcher's eye while it looks about (it may turn or step to investigate): when its view of
    // the party's chest is lost, the party steps to a spot it does see (any bearing within its view cone, 1.5-6 m),
    // until done() or most seconds. Reports what blocked the view when no spot could be found.
    static IEnumerator KeepInEye(ScavMember watcher,float most,System.Func<bool> done)
    {
        float t0=Time.time;int moves=0,lost=0;string blocked="";
        while(Time.time-t0<most && !done())
        {
            var wb=watcher.brain.transform;var eye=watcher.Eye;var fwd=Flat(wb.forward).normalized;
            var to=Flat(p.transform.position-wb.position);
            bool inSight=to.magnitude<7 && Vector3.Angle(fwd,to)<35 && TrapAnchors.Sight(eye,p.transform.position+Vector3.up*1.2f);
            if(!inSight)
            {
                bool found=false;
                foreach(float d in new[]{3f,2f,4f,1.5f,5f,6f}){foreach(float a in new[]{0f,20f,-20f,35f,-35f}){var at=Floor(wb.position+Quaternion.Euler(0,a,0)*fwd*d);if(Mathf.Abs(at.y-wb.position.y)<1 && TrapAnchors.Sight(eye,at+Vector3.up*1.2f)){Put(at);Look(eye-(at+Vector3.up*1.6f));found=true;moves++;break;}}if(found)break;}
                if(!found){lost++;var hit=Physics.RaycastAll(eye,fwd,3,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance).FirstOrDefault();if(hit.collider)blocked=$"{hit.collider.name} at {hit.distance:F1} m";}
            }
            yield return null;
        }
        Data($"kept in {watcher.id}'s eye for {Time.time-t0:F1} s: {moves} step(s), {lost} frame(s) with no spot in view{(blocked!=""?" (blocked by "+blocked+")":"")}");
    }
    static IEnumerator AloneTrial()
    {
        var g=Home();
        var watcher=g.Alive.FirstOrDefault(m=>m.brain && !m.brain.Life.IsDead && !(m.brain.TryGetComponent<AmbushPost>(out var hold) && hold.Holding) && !m.brain.GetComponent<AmbushErrand>() && !(m.brain.TryGetComponent<AmbushPerch>(out var pc) && pc.Hidden));   // not a hider up on a beam (its brain is off while it waits)
        if(watcher==null){Ok(false,"R46.12 alone: no free member to see the party");yield break;}
        if(!watcher.brain.enabled)watcher.brain.enabled=true;
        hp.ConfigureState(90000,90000,false);
        var wpos=watcher.brain.transform.position;var fwd=Flat(watcher.brain.transform.forward).normalized;
        Vector3 inView=Floor(wpos+fwd*5);
        foreach(float d in new[]{4f,5f,3f,6f}){bool found=false;foreach(float a in new[]{0f,25f,-25f,50f,-50f}){var at=Floor(wpos+Quaternion.Euler(0,a,0)*fwd*d);if(Mathf.Abs(at.y-wpos.y)<1 && TrapAnchors.Sight(watcher.Eye,at+Vector3.up*1.2f)){inView=at;found=true;break;}}if(found)break;}
        var side=Vector3.Cross(Vector3.up,Flat(inView-wpos).normalized);
        Put(inView);Look(watcher.Eye-(inView+Vector3.up*1.6f));
        var mate=Partner(Floor(inView+side*1.2f),wpos-inView);
        foreach(var _ in Frames(3))yield return null;
        List<(PlayerAttack,Health)> Party(){var l=new List<(PlayerAttack,Health)>();foreach(var pa in Object.FindObjectsByType<PlayerAttack>(FindObjectsSortMode.None))if(pa.TryGetComponent<Health>(out var h) && !h.IsDead)l.Add((pa,h));return l;}
        int size=Party().Count;
        string together=AmbushPattern.Prey(hp,Party());
        // The partner walks off (far beyond the distance that counts as company).
        if(mate){mate.transform.position=Caravan();Physics.SyncTransforms();}
        foreach(var _ in Frames(2))yield return null;
        string apart=AmbushPattern.Prey(hp,Party());
        var torch=ConjuredLight.Cast(p.transform,LightKind.Torch);LightProbe.Refresh();
        watcher.brain.Alert(p.transform,p.transform.position);   // it has the lone body in its eye (as the limp trial does), not wandering off in the wait
        int before=g.Known.Count(f=>f.kind=="prey" && f.about.Contains("alone"));
        float t0=Time.time;
        var keep=KeepInEye(watcher,AmbushTuning.Live.sampleEvery*3.5f,()=>g.Known.Any(f=>f.kind=="prey" && f.about.Contains("alone") && f.time>=t0));while(keep.MoveNext())yield return keep.Current;
        var fact=g.Known.LastOrDefault(f=>f.kind=="prey" && f.about.Contains("alone"));
        Data($"alone watcher {watcher.id}: enabled {watcher.brain.enabled}, state {watcher.brain.State}, target {(watcher.brain.Target?watcher.brain.Target.name:"none")}, {Flat(p.transform.position-watcher.brain.transform.position).magnitude:F1} m, {Vector3.Angle(watcher.brain.transform.forward,Flat(p.transform.position-watcher.brain.transform.position)):F0} deg off its face, sight {TrapAnchors.Sight(watcher.Eye,p.transform.position+Vector3.up*1.2f)}; facts {string.Join(",",g.Known.Select(f=>f.kind+"@"+f.room))}");
        if(torch)Object.Destroy(torch.gameObject);
        Ok(size==2 && mate && together=="" && apart.Contains("alone") && fact!=null && fact.time>=t0,   // seen during the wait (a fact seen again is refreshed, not added)
            $"R46.12: a party of two ({size} bodies): side by side and healthy it is no prey ('{together}'); with the partner {(mate?Flat(mate.transform.position-p.transform.position).magnitude:-1):F0} m off, the one left is ('{apart}'), and {watcher.id} remembers it ({fact?.about} in room {fact?.room})");
        if(mate)Object.Destroy(mate.gameObject);
        Put(Caravan());foreach(var _ in Wait(2))yield return null;
    }
    static IEnumerator PreyTrial()
    {
        var g=Home();
        var watcher=g.Alive.FirstOrDefault(m=>m.brain && !m.brain.Life.IsDead && !(m.brain.TryGetComponent<AmbushPost>(out var hold) && hold.Holding) && !m.brain.GetComponent<AmbushErrand>() && !(m.brain.TryGetComponent<AmbushPerch>(out var pc) && pc.Hidden));
        if(watcher!=null && !watcher.brain.enabled)watcher.brain.enabled=true;
        if(watcher==null){Ok(false,"R46.12: no free member to see the injured party");yield break;}
        // By day: the party limps and bleeds in a member's sight.
        hp.ConfigureState(90000,30000,false);
        var wpos=watcher.brain.transform.position;
        // In its plain view: in front of it, on the floor, with nothing between its eyes and the party.
        Vector3 inView=Floor(wpos+watcher.brain.transform.forward*5);
        foreach(float d in new[]{3f,4f,5f,2.5f}){bool found=false;foreach(float a in new[]{0f,25f,-25f,50f,-50f}){var at=Floor(wpos+Quaternion.Euler(0,a,0)*watcher.brain.transform.forward*d);if(Mathf.Abs(at.y-wpos.y)<1 && TrapAnchors.Sight(watcher.Eye,at+Vector3.up*1.2f)){inView=at;found=true;break;}}if(found)break;}
        Put(inView);
        var torch=ConjuredLight.Cast(p.transform,LightKind.Torch);LightProbe.Refresh();   // the party carries its light, as it would in the dark
        bool alerted=watcher.brain.Alert(p.transform,p.transform.position);
        { float t1=Time.time;var keep=KeepInEye(watcher,AmbushTuning.Live.sampleEvery*3.5f,()=>g.Known.Any(f=>f.kind=="prey" && f.about.Contains("limping") && f.time>=t1));while(keep.MoveNext())yield return keep.Current; }
        var fact=g.Known.LastOrDefault(f=>f.kind=="prey");
        Data($"prey watcher {watcher.id}: hp {hp.CurrentHealth}/{hp.maxHealth}, prey \"{AmbushPattern.Prey(hp,new List<(PlayerAttack,Health)>{(p,hp)})}\", facts {string.Join(",",g.Known.Select(f=>f.kind).Distinct())}, alerted {alerted}, target {(watcher.brain.Target?watcher.brain.Target.name:"none")}, seen {watcher.brain.Seen}, enabled {watcher.brain.enabled}, {Flat(watcher.brain.transform.position-p.transform.position).magnitude:F1} m");
        if(torch)Object.Destroy(torch.gameObject);
        Ok(fact!=null && fact.about.Contains("limping"),$"a member that sees the party limping remembers it as prey ({fact?.about} in room {fact?.room})");
        // Blood is the other sign: an unhurt but bleeding party reads as prey too, and a clean, healthy one does not.
        hp.ConfigureState(90000,90000,false);
        var solo=new List<(PlayerAttack,Health)>{(p,hp)};
        string clean=AmbushPattern.Prey(hp,solo);
        StatusBearer.Apply(hp,StatusKind.Bleeding);
        string bled=AmbushPattern.Prey(hp,solo);
        StatusBearer.Of(hp,false)?.Clear(StatusKind.Bleeding);hp.ConfigureState(90000,90000,false);
        Ok(clean=="" && bled.Contains("bleeding"),$"R46.12: blood marks prey as well as a limp (healthy and clean: '{clean}'; bleeding: '{bled}')");
        hp.ConfigureState(90000,90000,false);
        Put(Caravan());foreach(var _ in Wait(8))yield return null;
        Only("stalk");
        var adv=Advance();while(adv.MoveNext())yield return adv.Current;
        var c=Accepted("stalk");var pat=PatternOf(c);
        Ok(c!=null && pat && pat.State=="Waiting" && pat.posts.Count==1 && pat.posts[0].Holding,$"by night a stalker waits where the prey was seen ({(c!=null?c.ToString():Why("stalk"))})");
        if(!pat || pat.posts.Count==0 || pat.State!="Waiting")yield break;
        Snap("am_stalker",pat.posts[0].transform.position,pat.posts[0].Facing);
        var post=pat.posts[0];
        var head=post.transform.position+Vector3.up*1.1f;
        Vector3 stand=Vector3.zero;
        foreach(float d in new[]{9f,7f,11f,6f})foreach(float a in new[]{0f,90f,-90f,45f,-45f,180f})
        {
            var at=Floor(post.transform.position+Quaternion.Euler(0,a,0)*Flat(post.Facing.sqrMagnitude>.01f?post.Facing:Vector3.forward).normalized*d);
            if(stand==Vector3.zero && TrapAnchors.Sight(head,at+Vector3.up*1.2f))stand=at;
        }
        if(stand==Vector3.zero)stand=ViewSpot(post.transform.position,head,new[]{9f,7f,11f,6f,5f,8f,13f},post.Facing,post.transform.position,4.5f);
        if(stand==Vector3.zero){Ok(false,"R46.12: no place in the stalker's view");yield break;}
        // Healthy, looking away: it lets the party pass.
        Put(stand);Look(Flat(stand-post.transform.position));
        foreach(var _ in Wait(2))yield return null;
        bool spared=post.Holding && pat.WatchedHealthy>0;
        // Hurt: it attacks.
        hp.ConfigureState(90000,30000,false);
        var u=Until(()=>pat.Resolved,2);while(u.MoveNext())yield return u.Current;
        Ok(spared && pat.State=="Pounced" && post.Alerted && post.Quarry==hp,$"the stalker lets a healthy party pass ({pat.WatchedHealthy} looks) and attacks the same party once it limps ({pat.State}: {pat.How})");
        hp.ConfigureState(90000,90000,false);
        Put(Caravan());foreach(var _ in Wait(8))yield return null;
    }

    // ---- R46.11: pitfall funnel --------------------------------------------------------------------------------------------
    static IEnumerator FunnelTrial()
    {
        var c=Accepted("funnel");
        if(c==null)Data("pits: "+string.Join(", ",TrapMechanism.All.OfType<SpikePit>().Where(x=>x).Select(x=>x.id+" "+x.State+(x.Discovered?" found":"")+" room "+DungeonDirector.RoomOf(W,W.Rooms,x.transform.position))));
        var s=c?.site as AmbushDirector.PatternSite;
        var holder=c!=null?W.transform.Find("Funnel "+c.note):null;
        var e=c!=null?AmbushLedger.Find(c.note):null;
        Ok(c!=null && s!=null && s.pit && holder && holder.childCount>=2 && e!=null && e.state=="Standing" && c.paid>=AmbushPlanner.Barricade,
            $"R46.11: pitfall funnel: crates either side of the hidden pit leave the open way across it ({(c!=null?c.ToString():Why("funnel"))}; {(holder?holder.childCount:0)} crates; {e?.state})");
        if(s==null || !s.pit)yield break;
        // A creature that does not know the pit is drawn across it after the player.
        var pit=s.pit;
        {
            // From a clear spot a little above head height off to one side, so the crates and the gap over the pit both show.
            var ax=Flat(s.facing).sqrMagnitude>.01f?Flat(s.facing).normalized:Vector3.forward;Vector3 from=Vector3.zero;
            foreach(float d in new[]{6f,7.5f,5f,9f})foreach(float a in new[]{0f,35f,-35f,70f,-70f,180f,145f,-145f}){if(from!=Vector3.zero)break;var sp=Floor(pit.transform.position-Quaternion.Euler(0,a,0)*ax*d);if(Mathf.Abs(sp.y-pit.transform.position.y)<1.5f && TrapAnchors.Sight(sp+Vector3.up*3f,pit.transform.position+Vector3.up*.3f) && TrapAnchors.Sight(sp+Vector3.up*1.6f,sp+Vector3.up*3f))from=sp+Vector3.up*3f;}
            if(from==Vector3.zero)from=pit.transform.position-ax*6+Vector3.up*2.2f;
            Shot("am_funnel_crates",from,pit.transform.position,60,true);
            Shot("am_funnel_crates_above",pit.transform.position-ax*2.5f+Vector3.up*7.5f,pit.transform.position,60,true);   // the rooms are open to the sky: from overhead nothing stands between
        }
        var axis=s.facing.sqrMagnitude>.01f?Flat(s.facing).normalized:Vector3.forward;
        var far=Floor(pit.transform.position+axis*(Mathf.Max(pit.half.x,pit.half.y)+3));
        var near=Floor(pit.transform.position-axis*(Mathf.Max(pit.half.x,pit.half.y)+3.5f));
        Put(far);
        for(float t1=Time.time;TrapPaths.Busy && Time.time-t1<5;)yield return null;
        var way=new NavMeshPath();bool pathed=NavMesh.CalculatePath(near,far,TrapPaths.Filter("Hound"),way);
        float overPit=99;foreach(var q in way.corners)overPit=Mathf.Min(overPit,Flat(q-pit.transform.position).magnitude);
        for(int k=1;k<way.corners.Length;k++){var a=way.corners[k-1];var b=way.corners[k];var ab=Flat(b-a);float tt=ab.sqrMagnitude>0?Mathf.Clamp01(Vector3.Dot(Flat(pit.transform.position-a),ab)/ab.sqrMagnitude):0;overPit=Mathf.Min(overPit,Flat(a+ab*tt-pit.transform.position).magnitude);}
        Data($"funnel way: {pathed} {way.status}, {way.corners.Length} corners, passes {overPit:F1} m from the pit centre (rebuilds {TrapPaths.Rebuilds}); floor on the cover {(NavMesh.SamplePosition(pit.transform.position,out var onCover,.4f,NavMesh.AllAreas)?"walkable, area "+onCover.mask:"none")}, cover hull {pit.coverHull.enabled}, carve {pit.carve.enabled}");
        // The crates are solid to a chaser's plan: each carves its footprint out of the navigation mesh, so a way past one
        // goes round it (or between the crates, over the pit), never through it.
        {
            int carved=0,round=0,n=0;var notes=new List<string>();
            if(holder)foreach(Transform cr in holder)
            {
                if(!cr)continue;n++;
                var ob=cr.GetComponent<NavMeshObstacle>();
                bool hole=!(NavMesh.SamplePosition(cr.position,out var on,.6f,NavMesh.AllAreas) && Flat(on.position-cr.position).magnitude<.3f);
                if(ob && ob.enabled && ob.carving && hole)carved++;
                var a0=Floor(cr.position-axis*1.6f);var b0=Floor(cr.position+axis*1.6f);
                var wp=new NavMeshPath();bool okp=NavMesh.CalculatePath(a0,b0,TrapPaths.Filter("Hound"),wp);
                float minD=99;for(int k=1;k<wp.corners.Length;k++){var a=wp.corners[k-1];var b=wp.corners[k];var ab=Flat(b-a);float tt=ab.sqrMagnitude>0?Mathf.Clamp01(Vector3.Dot(Flat(cr.position-a),ab)/ab.sqrMagnitude):0;minD=Mathf.Min(minD,Flat(a+ab*tt-cr.position).magnitude);}
                if(!okp || wp.status!=NavMeshPathStatus.PathComplete || minD>=.35f)round++;
                notes.Add($"{(ob?(ob.enabled?(ob.carving?"carves":"no carve"):"off"):"no obstacle")}, hole {hole}, past it {(okp?wp.status.ToString():"none")} {minD:F2} m");
            }
            Ok(n>=2 && carved==n && round==n,$"R46.11: the funnel's crates are solid to a chaser's plan: each carves its footprint and a way past it goes round ({carved}/{n} carved, {round}/{n} gone round: {string.Join("; ",notes)})");
        }
        // The creature drawn in: a hound where the cover gives under its weight, else a brute (the cover holds lighter feet).
        var kind=pit.threshold<=48?"Hunt/Hound":"Hunt/Brute";
        var hound=CreatureVariants.Spawn(Resources.Load<MonsterDefinition>(kind),near,Quaternion.LookRotation(axis));
        foreach(var _ in Frames(4))yield return null;
        hound.Alert(p.transform,p.transform.position);
        var was=pit.State;
        float closest=99;var start=hound.transform.position;
        float load=0,feetAt=99;
        for(float t0=Time.time;Time.time-t0<12 && pit.State==was && hound && !hound.Life.IsDead;)
        {
            float d=Flat(hound.transform.position-pit.transform.position).magnitude;
            if(d<closest){closest=d;feetAt=TrapWeight.Feet(hound.Life)-pit.FloorY;}
            load=Mathf.Max(load,pit.Load);
            // The player keeps backing off along the far side, so the chase runs straight over the funnel.
            if(hound.Target==hp && Flat(p.transform.position-hound.transform.position).magnitude<2.5f)Put(Floor(p.transform.position+axis*1.5f));
            yield return null;
        }
        Data($"funnel load: most {load:F0} kg on the cover, feet {feetAt:F2} m from the cover at the closest pass");
        Data($"funnel hound: from {Flat(start-pit.transform.position).magnitude:F1} m, closest {closest:F1} m to the pit centre (half {pit.half}), now {(hound?Flat(hound.transform.position-pit.transform.position).magnitude:-1):F1} m, state {(hound?hound.State.ToString():"gone")}, target {(hound&&hound.Target?hound.Target.name:"none")}");
        Ok(pit.State!=was && (pit.LastBy=="Hound" || pit.LastBy=="Brute"),$"a {kind.Substring(5).ToLower()} chasing the player across the funnel falls into the hidden pit (cover gives at {pit.threshold:F0} kg) ({was} -> {pit.State}, by {pit.LastBy})");
        if(hound && !hound.Life.IsDead)hound.Life.TakeDamage(hound.Life.CurrentHealth);
        Put(Caravan());foreach(var _ in Wait(2))yield return null;
    }

    // ---- R44.6: a wounded member falls back --------------------------------------------------------------------------------
    static IEnumerator RetreatTrial()
    {
        var g=Home();
        // One that can walk home: a member shut in past a trap it knows (a passage watch behind a blade) stays put, rightly.
        bool HomeWay(ScavMember x){var at=x.brain.transform.position;var den=g.dens.Select(d=>W.Rooms[d].position).OrderBy(d=>Flat(d-at).magnitude).First();return AmbushErrand.Way(at,den)=="";}
        var m=g.Alive.FirstOrDefault(x=>x.brain && x.brain.enabled && !x.brain.Life.IsDead && x.role==ScavRole.None && !(x.brain.TryGetComponent<AmbushPost>(out var hold) && hold.Holding) && !x.brain.GetComponent<AmbushErrand>() && g.dens.Count>0 && g.dens.All(d=>Flat(x.brain.transform.position-W.Rooms[d].position).magnitude>8) && HomeWay(x));
        if(m==null)
        {
            // Everyone is at home: send one out first so it has somewhere to fall back from.
            m=g.Alive.FirstOrDefault(x=>x.brain && x.brain.enabled && !x.brain.Life.IsDead && x.role==ScavRole.None);
            if(m!=null){var away=W.Rooms[g.territory.Where(r=>r>0 && !g.dens.Contains(r)).DefaultIfEmpty(1).Last()].position;m.brain.transform.position=Floor(away);Physics.SyncTransforms();}
        }
        if(m==null || g.dens.Count==0){Ok(false,"R44.6: no free member to wound");yield break;}
        var den=W.Rooms[g.dens[0]].position;
        // How far it still has to walk to the den it falls back to (by the floor, not as the crow flies).
        float Walk(Vector3 from,Vector3 to){var path=new NavMeshPath();if(!NavMesh.SamplePosition(from,out var a,3,NavMesh.AllAreas) || !NavMesh.SamplePosition(to,out var b,3,NavMesh.AllAreas) || !NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path))return -1;float l=0;for(int i=1;i<path.corners.Length;i++)l+=Vector3.Distance(path.corners[i-1],path.corners[i]);return l;}
        m.brain.Life.TakeDamage(Mathf.RoundToInt(m.brain.Life.CurrentHealth*.7f));
        var u=Until(()=>m.retreating,AmbushTuning.Live.sampleEvery*3);while(u.MoveNext())yield return u.Current;
        var job=m.brain.GetComponent<AmbushErrand>();
        var goal=job?job.Goal:den;bool hadJob=job;string jobName=job?job.name:"no errand";
        float d0=Walk(m.brain.transform.position,goal);
        // A way round a known trap may first lead away: up to 12 s for it to be measurably nearer by the floor (or home).
        float d1=d0;for(float t0=Time.time;Time.time-t0<12 && m.brain && !m.brain.Life.IsDead;){yield return null;if(Time.frameCount%10!=0)continue;d1=Walk(m.brain.transform.position,goal);if(d1>=0 && d1<d0-2)break;if(!m.brain.GetComponent<AmbushErrand>() && !m.retreating){d1=Walk(m.brain.transform.position,goal);break;}}
        Ok(m.role==ScavRole.Retreat && hadJob && d0>0 && d1>=0 && d1<d0-2,$"R44.6: a wounded member ({m.Health01*100:F0}% health) takes the Retreat role and falls back toward its den ({d0:F0} m -> {d1:F0} m to walk, {jobName})");
    }
}
