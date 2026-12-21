using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

// AmbushCheck, pass 2: errands on foot (section 44), the bell waking allies, split parties at the archway, tactics forced
// by tuning on a suitable night, an absent boss brought in by the overnight extension, days 4 and 5, and editor-camera
// captures of the archway (batch rendering, no window).
public static partial class AmbushCheck
{
    // ---- Captures --------------------------------------------------------------------------------------------------------
    static string ShotDir=>Arg("-ambushShots",Path.GetFullPath(Path.Combine(Application.dataPath,"..","..","..","Dungeon-logs","AM-captures")));
    static float Shot(string name,Vector3 from,Vector3 look,float fov=55,bool fill=false)
    {
        const int W=800,H=500;
        var cam=new GameObject("Ambush capture").AddComponent<Camera>();
        cam.enabled=false;cam.fieldOfView=fov;cam.nearClipPlane=.05f;cam.farClipPlane=200;
        cam.transform.SetPositionAndRotation(from,Quaternion.LookRotation(look-from));
        Light lamp=null;
        if(fill){lamp=new GameObject("Capture fill (test light)").AddComponent<Light>();lamp.type=LightType.Point;lamp.range=18;lamp.intensity=2.5f;lamp.transform.position=from+Vector3.up*.3f;}
        var rt=RenderTexture.GetTemporary(W,H,24);var last=RenderTexture.active;
        var tex=new Texture2D(W,H,TextureFormat.RGB24,false);
        float mean=0;
        try
        {
            // The ruins switch off what lies over 110 m from the player (KistaWorld sectors); the capture camera stands elsewhere,
            // so for its one frame everything is drawn, and put back as it was.
            var culled=KistaWorld.Live?KistaWorld.Live.GetComponentsInChildren<Renderer>(true).Where(x=>x.forceRenderingOff).ToList():new List<Renderer>();
            foreach(var x in culled)x.forceRenderingOff=false;
            cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
            foreach(var x in culled)if(x)x.forceRenderingOff=true;tex.ReadPixels(new Rect(0,0,W,H),0,0);tex.Apply();
            var px=tex.GetPixels32();foreach(var c in px)mean+=(c.r+c.g+c.b)/3f;mean/=px.Length;
            Directory.CreateDirectory(ShotDir);
            File.WriteAllBytes(Path.Combine(ShotDir,name+".png"),tex.EncodeToPNG());
        }
        finally{RenderTexture.active=last;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(cam.gameObject);if(lamp)Object.DestroyImmediate(lamp.gameObject);Object.DestroyImmediate(tex);}
        Data($"capture {name}.png: from {from:F1} at {look:F1}, fov {fov}, mean brightness {mean:F0}/255{(fill?" (test fill light at the camera)":"")}");
        return mean;
    }
    // What the player's own camera shows (its post-processing and the depth darkness of sections 24-25 included).
    static float PlayerShot(string name)
    {
        const int SW=800,SH=500;
        var cam=p.playerCamera;if(!cam)return -1;
        var rt=RenderTexture.GetTemporary(SW,SH,24);var last=RenderTexture.active;var was=cam.targetTexture;
        var tex=new Texture2D(SW,SH,TextureFormat.RGB24,false);float mean=0;
        try
        {
            cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,SW,SH),0,0);tex.Apply();
            var px=tex.GetPixels32();foreach(var c in px)mean+=(c.r+c.g+c.b)/3f;mean/=px.Length;
            Directory.CreateDirectory(ShotDir);File.WriteAllBytes(Path.Combine(ShotDir,name+".png"),tex.EncodeToPNG());
        }
        finally{cam.targetTexture=was;RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);}
        Data($"capture {name}.png: the player's own camera at {cam.transform.position:F1}, mean brightness {mean:F0}/255");
        return mean;
    }
    static IEnumerator Captures(GoldenBait gb,AmbushPerch h)
    {
        var s=gb.Site;
        var room=Floor(s.door+s.inward*7)+Vector3.up*1.6f;
        var passage=Floor(s.door-s.inward*3)+Vector3.up*1.6f;
        var bait=gb.Bait?gb.Bait.transform.position:gb.BaitSpot;
        // The ruins draw only sectors near the player (KistaWorld culls the rest); the player waits at the caravan so the
        // ambush is undisturbed, so the capture switches every surface on for its own frame and restores it after.
        var culled=W.GetComponentsInChildren<Renderer>(true).Where(r=>r.forceRenderingOff).ToList();
        foreach(bool fill in new[]{false,true})
        {
            string tag=fill?"_fill":"";
            foreach(var r in culled)r.forceRenderingOff=false;
            Shot("am_hider_on_beam_from_room"+tag,room,h.Head,50,fill);
            Shot("am_foot_from_passage"+tag,passage,h.Foot,50,fill);
            Shot("am_bait_glint"+tag,bait-s.inward*1.4f+Vector3.up*1.2f,bait,45,fill);
            foreach(var r in culled)if(r)r.forceRenderingOff=true;
            h.Grit(40);
            foreach(var _ in Frames(12))yield return null;
            foreach(var r in culled)if(r)r.forceRenderingOff=false;
            Shot("am_falling_dust"+tag,h.Perch-Vector3.up*1.7f+s.inward*1.5f,h.Perch-Vector3.up*.45f+s.inward*.2f,50,fill);
            foreach(var r in culled)if(r)r.forceRenderingOff=true;
        }
        Data($"captures written to {ShotDir} ({culled.Count} culled surfaces drawn for the shots)");
    }

    // ---- The bell wakes allies -------------------------------------------------------------------------------------------
    static IEnumerator Bell()
    {
        var bell=Object.FindObjectsByType<AlarmBell>(FindObjectsInactive.Exclude).FirstOrDefault(b=>b && b.wire && b.wire.Live && b.group!=null);
        if(!bell)
        {
            // The night's bell may already have rung (a creature crossing its line): hang one on a live line of theirs.
            var grp=ScavengerGroups.All.FirstOrDefault(x=>!x.id.StartsWith("G-fixture") && !x.Eliminated);
            var line=TrapMechanism.All.OfType<Tripwire>().Where(t=>t && t.Live && !t.GetComponent<AlarmBell>()).OrderByDescending(t=>t.owner=="Scavenger").ThenBy(t=>t.id).FirstOrDefault();
            var rang=Object.FindObjectsByType<AlarmBell>(FindObjectsInactive.Exclude).Where(b=>b && b.Rings>0).Select(b=>b.wire?b.wire.id+" rang "+b.Rings+"x, heard by "+b.Heard:"").ToList();
            if(grp==null || !line){Ok(false,"no armed alarm line to ring");yield break;}
            bell=AlarmBell.Hang(line,grp,"test:bell");
            Data($"the night's bell already rang ({string.Join(", ",rang)}); test bell hung on {line.id} for {grp.id}");
        }
        Put(Caravan());
        var def=Resources.Load<MonsterDefinition>("Hunt/Scavenger");
        var wire=bell.wire;
        var spot=Floor(wire.Slack.transform.position+wire.Normal*3.5f);
        if(!MonsterBrain.Fits(def,spot,out var at))at=Floor(wire.Slack.transform.position-wire.Normal*3.5f);
        var guard=CreatureVariants.Spawn(def,at,Quaternion.LookRotation(Flat(wire.Mid-at).normalized+Vector3.forward*.001f));
        foreach(var _ in Frames(4))yield return null;
        var member=new ScavMember{id=bell.group.id+"/bell-guard",brain=guard,role=ScavRole.Guard};
        bell.group.members.Add(member);
        var post=AmbushPost.Hold(guard,ScavRole.Guard,"test:bell-guard",at,wire.Mid-at);
        foreach(var _ in Wait(.5f))yield return null;
        int rings=bell.Rings,heard=bell.Heard;bool held=post.Holding;
        wire.Trip("a stone thrown across it");
        foreach(var _ in Wait(1.5f))yield return null;
        var fact=bell.group.Known.LastOrDefault(f=>f.kind=="alarm");
        Ok(held && bell.Rings==rings+1 && bell.Heard>heard && !post.Holding && post.WokeBy=="alarm" && fact!=null && fact.knownBy.Contains(member.id),
            $"the alarm bell wakes allies: a stone across {wire.id} rings it ({bell.Rings} rings); the posted guard {Vector3.Distance(at,wire.Slack.transform.position):F1} m away heard it ({bell.Heard} heard), left its post ({post.WokeBy}) and the group knows where ({fact})");
        guard.Life.TakeDamage(guard.Life.CurrentHealth);
        foreach(var _ in Wait(.6f))yield return null;
        // Rung by the player: a second guard posted by the line is woken and goes for that player.
        {
            wire.Repair(bell.group.id,out var rwhy); foreach(var _ in Wait(.3f))yield return null;
            if(!wire.Live){Ok(false,$"{wire.id} could not be reset for the player trip ({wire.State}: {rwhy})");yield break;}
            var at2=Floor(wire.Slack.transform.position+wire.Normal*4f);
            if(!MonsterBrain.Fits(def,at2,out at2))at2=at;
            var g2=CreatureVariants.Spawn(def,at2,Quaternion.LookRotation(Flat(wire.Mid-at2).normalized+Vector3.forward*.001f));
            foreach(var _ in Frames(4))yield return null;
            bell.group.members.Add(new ScavMember{id=bell.group.id+"/bell-guard2",brain=g2,role=ScavRole.Guard});
            var post2=AmbushPost.Hold(g2,ScavRole.Guard,"test:bell-guard2",at2,wire.Mid-at2);
            // The player stands on the far side of the line, out of the guard's reach, and the line is crossed by a player.
            Put(Floor(wire.Mid-wire.Normal*2.5f));
            foreach(var _ in Wait(.5f))yield return null;
            float d0=Flat(g2.transform.position-p.transform.position).magnitude;
            wire.Trip("player");
            foreach(var _ in Wait(2f))yield return null;
            float d1=Flat(g2.transform.position-p.transform.position).magnitude;
            Ok(!post2.Holding && post2.WokeBy=="alarm" && post2.Alerted && post2.Quarry==hp && (g2.Target==hp || d1<d0-.3f),
                $"rung by the player, the woken guard goes for that player through Alert (target {(g2.Target?g2.Target.name:"none")}; {d0:F1} m -> {d1:F1} m in 2 s)");
            g2.Life.TakeDamage(g2.Life.CurrentHealth);
            Put(Caravan());
            foreach(var _ in Wait(.6f))yield return null;
        }
    }

    // ---- Errands on foot -------------------------------------------------------------------------------------------------
    static IEnumerator ErrandFixtures(KistaWorld w)
    {
        Put(Caravan());
        var def=Resources.Load<MonsterDefinition>("Hunt/Scavenger");
        var plan=w.plan;
        // A plain room the party is not in, wide enough for two members apart.
        int r=Enumerable.Range(1,w.Rooms.Length-1).Where(i=>!plan.rooms[i].azure && plan.rooms[i].width>=10 && plan.rooms[i].length>=10 && plan.boss!=i)
            .OrderBy(i=>GoldenBait.All.Any(g=>g && g.tile==plan.rooms[i].id)?1:0).ThenBy(i=>i).FirstOrDefault();
        if(r<=0){Ok(false,"no room for the errand fixtures");yield break;}
        var room=w.Rooms[r];
        var aAt=Floor(room.position+room.right*3.2f);var bAt=Floor(room.position-room.right*3.2f-room.forward*2.5f);
        var a=CreatureVariants.Spawn(def,aAt,Quaternion.LookRotation(room.forward));
        var b=CreatureVariants.Spawn(def,bAt,Quaternion.LookRotation(-room.forward));
        var g=new ScavGroup{id="G-errand",tribe=Tribe.Scavenger};
        g.members.Add(new ScavMember{id="G-errand/a",brain=a});g.members.Add(new ScavMember{id="G-errand/b",brain=b});
        g.territory.Add(r);g.dens.Add(r);
        ScavengerGroups.All.Add(g);
        foreach(var _ in Wait(1))yield return null;
        int inv0=AmbushDirector.Live.Investigations;
        var bStart=b.transform.position;
        var deathAt=a.transform.position;
        a.Life.TakeDamage(a.Life.CurrentHealth);
        bool sawErrand=false;
        for(int f=0;f<30*30 && AmbushDirector.Live.Investigations==inv0;f++){if(b.GetComponent<AmbushErrand>())sawErrand=true;yield return null;}
        var found=g.Known.FirstOrDefault(x=>x.kind=="casualty" && x.about.Contains("found by"));
        float walked=Flat(b.transform.position-bStart).magnitude,left=Flat(b.transform.position-deathAt).magnitude;
        Ok(AmbushDirector.Live.Investigations>inv0 && sawErrand && walked>2 && left<2.5f && found!=null,
            $"a survivor that hears an ally die walks over to look at the body ({walked:F1} m walked, ends {left:F1} m from it; {found}) [{AmbushDirector.Live.Summary.LastOrDefault(l=>l.StartsWith("AMBUSH investigate"))}]");
        // Killed on the way: the errand ends, its work is never done.
        var far=Floor(room.position-room.right*3.5f+room.forward*3.5f);
        bool arrived=false;string failed="";
        var job=AmbushErrand.Send(b,far,"test errand",1,e=>arrived=true,e=>failed=e.Outcome);
        foreach(var _ in Wait(1.5f))yield return null;
        float on=job?job.Walked:0;
        b.Life.TakeDamage(b.Life.CurrentHealth);
        foreach(var _ in Wait(.5f))yield return null;
        Ok(on>.5f && !arrived && failed!="",$"a member killed on its errand never finishes it ({on:F1} m walked, then: {failed}); a wire placer cut down on the way lays no wire");
        ScavengerGroups.All.Remove(g);
    }

    // ---- Split parties at the archway ------------------------------------------------------------------------------------
    // A second party member as the host's world holds one (NetworkTraveller.Spawn: body, health, inventory; no network is
    // run). Multiplayer is on hold: this checks the archway's choices with two bodies, not network play.
    static NetworkTraveller Partner(Vector3 at,Vector3 facing)
    {
        var spawn=typeof(NetworkTraveller).GetMethod("Spawn",BindingFlags.NonPublic|BindingFlags.Static);
        var t=spawn?.Invoke(null,new object[]{90,p,at}) as NetworkTraveller;
        if(t){t.transform.rotation=Quaternion.LookRotation(Flat(facing).normalized);t.yaw=t.transform.eulerAngles.y;Physics.SyncTransforms();}
        return t;
    }
    static IEnumerator SplitParty(AmbushDirector.BaitSite s)
    {
        var tune=AmbushTuning.Live;
        // One goes in for the glint while the other waits back in the passage, looking down it: the drop takes the one
        // under the arch and lands clear of both.
        var gb=Fixture(s);var h=gb.hiders[0];
        var st=Settle();while(st.MoveNext())yield return st.Current;
        var back=Partner(Floor(s.door-s.inward*7.5f),-s.inward);
        if(!back){Ok(false,"could not make a second party body");yield break;}
        var walk=WalkIn(gb,h,false);while(walk.MoveNext())yield return walk.Current;
        string dropLine=gb.log.LastOrDefault(l=>l.Contains("drops on"))??"";
        float toBack=Flat(h.Landing-back.transform.position).magnitude,toWalker=landGap;
        Ok(gb.Drops>=1 && dropLine.Contains(p.name) && toBack>=tune.landMin && toWalker>=tune.landMin-.05f,
            $"split party, one at the bait and one back in the passage: it drops on the one under the arch ({dropLine}) and lands {toWalker:F1} m from them, {toBack:F1} m from the partner");
        Object.Destroy(back.gameObject);
        foreach(var x in gb.hiders)if(x && !x.Brain.Life.IsDead)x.Brain.Life.TakeDamage(x.Brain.Life.CurrentHealth);
        foreach(var _ in Wait(1))yield return null;
        // One crosses the room and covers the arch from the far side while the other comes down the passage: the partner
        // sees the hider in plain view and the setup is blown before anyone is under it.
        gb=Fixture(s);h=gb.hiders[0];
        st=Settle();while(st.MoveNext())yield return st.Current;
        var cover=Partner(Floor(s.door+s.inward*10),-s.inward);
        Put(Floor(s.door-s.inward*6));Look(s.inward);
        for(int f=0;f<30*4 && gb.Now==GoldenBait.Phase.Waiting;f++)
        {
            var to=Flat(gb.BaitSpot-p.transform.position);Look(to.sqrMagnitude>.01f?to:s.inward);
            if(to.magnitude>4.5f)cc.Move(to.normalized*1.5f*Time.deltaTime+Vector3.down*.05f);
            yield return null;
        }
        Ok(gb.Now==GoldenBait.Phase.Exposed && gb.Drops==0 && gb.SpottedBy==cover.name,
            $"split party, one covering the far side: the partner spots it ({gb.ExposedHow}, by {gb.SpottedBy}) and nobody is dropped on ({gb.Drops})");
        Object.Destroy(cover.gameObject);
        foreach(var x in gb.hiders)if(x && !x.Brain.Life.IsDead)x.Brain.Life.TakeDamage(x.Brain.Life.CurrentHealth);
        foreach(var _ in Wait(1))yield return null;
    }

    // ---- Forced tactics, an absent boss, days 4 and 5 --------------------------------------------------------------------
    static IEnumerator Advance()
    {
        var run=RunManager.Instance;
        foreach(var _ in Wait(2.5f))yield return null;   // the rest of the day passes (the director keeps its dusk snapshot)
        int before=AmbushDirector.Live.NightsApplied;
        bool grew=run.StayOvernightAtCaravan();
        // The ruins stop growing after day 3 (KistaWorld.Grow); a longer campaign's night is the same night without new
        // rooms: the run day, danger and the world's day advance and the once-per-night chain runs as usual.
        if(!grew){run.currentDay++;run.expeditionDangerLevel++;W.plan.day++;}
        for(float t0=Time.time;Time.time-t0<25 && AmbushDirector.Live.NightsApplied==before;)yield return null;
        foreach(var _ in Frames(5))yield return null;
        var errands=Errands();while(errands.MoveNext())yield return errands.Current;
        Data($"night to day {W.plan.day}: {(grew?"the ruins grew":"no growth after day 3 (trial advances the day)")}");
    }
    static void Dump(AmbushLedger.Night rec,string label)
    {
        if(rec==null){Data(label+": no night record");return;}
        Data($"{label} before: {rec.before}");Data($"{label} after:  {rec.after}");
        foreach(var l in rec.lines.Where(l=>l.Contains("ACCEPT")))Data(l);
        foreach(var l in rec.lines.Where(l=>l.Contains("REJECT")).Take(14))Data(l);
    }
    static List<string> barricadeReloaded=new();
    static IEnumerator Forced(int seed)
    {
        var t=AmbushTuning.Live;var run=RunManager.Instance;
        var keep=(kinds:t.disabledKinds,per:t.perMember,max:t.maxBudget,cap:t.maxChangesPerNight,danger:t.localDanger,days:run.maxDays);
        var d3=t.Day(3);var keep3=(d3.changes,d3.coordination);
        try
        {
            // An absent boss: no throne on day one; the trial forces the throne lottery for day two (Kista.Force, the
            // generator's own test switch), as a natural roll would on some nights.
            SessionState.SetInt("Kista.Force",2);
            var load=Load(seed);while(load.MoveNext())yield return load.Current;
            run.currentDay=1;run.expeditionDangerLevel=0;
            int boss0=W.plan.boss;
            var day1=DayOne(6);while(day1.MoveNext())yield return day1.Current;
            // Night 1 without the bait (tuning), so both members are free: the night spends its points on new lines.
            t.disabledKinds=Off("goldenbait");
            var night=Overnight();while(night.MoveNext())yield return night.Current;
            SessionState.EraseInt("Kista.Force");
            int boss1=W.plan.boss;
            var rec1=AmbushLedger.Nights.LastOrDefault();
            Ok(boss0<0 && boss1>=0 && rec1!=null && rec1.day==2 && AmbushLedger.Nights.Count(n=>n.id==rec1.id)==1,
                $"an absent boss is brought in by the overnight extension (none on day 1, {(boss1>=0?W.plan.rooms[boss1].id+" ("+W.plan.rooms[boss1].theme+")":"none")} on day 2) and the night applies once ({rec1?.id})");
            Dump(rec1,"forced night 1");
            var lines1=AmbushLedger.Encounters.Where(e=>e.kind=="Wire" && e.day==2).ToList();
            var fresh=lines1.Select(e=>TrapMechanism.All.OfType<Tripwire>().FirstOrDefault(x=>x && x.id==e.tile+".wire")).Where(x=>x).Select(x=>W.GetComponentsInChildren<Transform>(true).Count(o=>(o.name=="Sign track" || o.name=="Sign fibre") && Vector3.Distance(o.position,x.Mid)<4)).ToList();
            Ok(lines1.Count>0 && lines1.All(e=>e.state=="Armed" && e.outcome.Contains("after walking")) && lines1.All(e=>TrapMechanism.All.Any(x=>x && x.id==e.tile+".wire" && x.Live && x.owner=="Scavenger")) && fresh.All(n=>n>0),
                $"sections 44/46: night 1's overnight tripwires are real armed lines owned by the Scavengers, strung by wire placers who walked there, with fresh tracks and fibres ({string.Join("; ",lines1.Select(e=>e.id+": "+e.outcome))}; signs near each: {string.Join(",",fresh)})");

            // Night 2 (day 3) with tuning that leaves room for the other patterns: the bait and new lines are switched off,
            // the budget and caps raised. The player made one of their lines safe (a repair to do).
            t.disabledKinds=Off("goldenbait","wire","alarm","net","pit","relocate");t.perMember=8;t.maxBudget=40;t.maxChangesPerNight=10;t.localDanger=40;d3.changes=10;d3.coordination=1;
            string fixLine="";barricadeReloaded=new();
            var theirs=TrapMechanism.All.OfType<Tripwire>().Where(x=>x && x.Live && x.owner=="Scavenger").OrderBy(x=>x.id).FirstOrDefault();
            if(theirs){theirs.Worked(theirs.Slack,p);if(theirs.State==TrapState.Disabled)fixLine=theirs.id;}
            Put(Caravan());
            int putOut0=W.PutOut;
            int crates0=W.GetComponentsInChildren<Transform>(true).Count(x=>x.name=="Crate (barricade)");
            // Night 2 is walked through by hand: while its errands are still out the barricade waits in the book
            // ("Building"); the book is saved and reloaded then, and the crates must still go up afterwards.
            string midWait="no errand was out when the night was applied";
            {
                int before=AmbushDirector.Live.NightsApplied;
                if(run.currentDay>=run.maxDays)run.currentDay=run.maxDays-1;
                bool ok2=run.StayOvernightAtCaravan();
                for(float t0=Time.time;Time.time-t0<25 && AmbushDirector.Live.NightsApplied==before;)yield return null;
                yield return null;
                var pend=AmbushLedger.Encounters.Where(e=>e.kind=="Barricade" && e.state=="Building").Select(e=>e.id).ToList();
                int out2=Object.FindObjectsByType<AmbushErrand>(FindObjectsInactive.Exclude).Length;
                if(pend.Count>0 && out2>0)
                {
                    AmbushLedger.Store();AmbushLedger.Clear();AmbushLedger.Begin(W.plan.expedition);
                    var back=AmbushLedger.Encounters.Where(e=>e.kind=="Barricade" && e.state=="Building").ToList();
                    midWait=$"{pend.Count} barricade(s) waiting behind {out2} errand(s) when the book was saved and reloaded; after the reload {back.Count} still Building ({string.Join(", ",back.Select(e=>e.id+" x"+e.count+" facing "+e.facing.ToString("F1")))})";
                    barricadeReloaded=pend;
                }
                else if(pend.Count==0)midWait=$"no barricade was pending ({out2} errands out)";
                foreach(var _ in Frames(5))yield return null;
                var errands=Errands();while(errands.MoveNext())yield return errands.Current;
                if(!ok2)Ok(false,"the caravan's overnight choice was refused");
            }
            var rec2=AmbushLedger.Nights.LastOrDefault();
            Dump(rec2,"forced night 2");
            var cands=AmbushDirector.Live.LastNight;
            string Why(string kind)=>string.Join("; ",cands.Where(c=>c.kind==kind).Take(3).Select(c=>c.ToString()));
            var bar=cands.FirstOrDefault(c=>c.kind=="barricade" && c.accepted);
            int crates=W.GetComponentsInChildren<Transform>(true).Count(x=>x.name=="Crate (barricade)");
            Ok(bar!=null && crates>crates0,$"forced on day 3: a barricade of breakable crates across a doorway of a room with another way out ({(bar!=null?bar.ToString():Why("barricade"))}; {crates-crates0} crates)");
            var stood=barricadeReloaded.Select(id=>AmbushLedger.Find(id)).Where(e=>e!=null).ToList();
            Ok(barricadeReloaded.Count>0 && stood.Count==barricadeReloaded.Count && stood.All(e=>e.state=="Standing" && W.transform.Find("Barricade "+e.id) && W.transform.Find("Barricade "+e.id).childCount>0),
                $"a barricade pending when the book is reloaded mid-wait is still stacked ({midWait}; now {string.Join(", ",stood.Select(e=>e.id+" "+e.state+" "+e.outcome))})");
            var dark=cands.Where(c=>c.kind=="darkcorridor" && c.accepted).OrderByDescending(c=>AmbushLedger.Find(c.note)?.state=="Waiting").FirstOrDefault();
            var darkEnc=dark!=null?AmbushLedger.Find(dark.note):null;
            var darkPost=dark!=null?Object.FindObjectsByType<AmbushPost>(FindObjectsInactive.Exclude).FirstOrDefault(x=>x.Encounter==dark.note):null;
            Ok(dark!=null && W.PutOut>putOut0 && darkEnc!=null && darkEnc.state=="Waiting" && darkPost && darkPost.Holding,
                $"forced on day 3: a dark corridor, fires put out ({W.PutOut-putOut0}) and a hider walked to its corner and waits ({(dark!=null?dark.ToString():Why("darkcorridor"))}; {darkEnc?.state}: {darkEnc?.outcome})");
            if(darkPost && darkPost.Holding){var lr=LightReveal(darkPost);while(lr.MoveNext())yield return lr.Current;}else Ok(false,"R46.9: no waiting dark-corridor hider to light up");
            var rep=cands.FirstOrDefault(c=>c.kind=="repair" && c.accepted);
            var fixedTrap=TrapMechanism.All.FirstOrDefault(x=>x && x.id==fixLine);
            var repEnc=rep!=null?AmbushLedger.Find(rep.note):null;
            Ok(fixLine!="" && rep!=null && fixedTrap && repEnc!=null && repEnc.outcome.Contains("repaired by") && fixedTrap.History.Contains(TrapState.Reset),$"forced on day 3: their line made safe by the player is repaired ({fixLine}: {(rep!=null?rep.ToString():Why("repair"))}; {repEnc?.outcome}; now {(fixedTrap?fixedTrap.State.ToString():"gone")}, history {(fixedTrap?string.Join(">",fixedTrap.History):"")})");
            Ok(rec2!=null && rec2.spent<=AmbushPlanner.Budget(new AmbushPlanner.Means{members=99})*99 && cands.Where(c=>c.accepted).GroupBy(c=>c.group).All(x=>x.Sum(c=>c.paid)<=t.maxBudget),
                $"forced night 2 stays within each group's budget ({rec2?.spent} spent; {string.Join(", ",cands.Where(c=>c.accepted).Select(c=>c.kind+" "+c.paid))})");

            // Days 4 and 5: the campaign length raised in the trial only.
            run.maxDays=6;
            t.disabledKinds=Off("wire","alarm","barricade","darkcorridor","relocate","repair");
            var adv=Advance();while(adv.MoveNext())yield return adv.Current;
            var rec4=AmbushLedger.Nights.LastOrDefault();
            Dump(rec4,"day 4 night");
            var c4=AmbushDirector.Live.LastNight;
            var net=c4.FirstOrDefault(c=>c.kind=="net" && c.accepted);
            var nets=TrapMechanism.All.OfType<NetTrap>().Where(x=>x && x.owner=="Scavenger").ToList();
            Ok(rec4!=null && rec4.day==4 && t.Day(4).secondary && net!=null && nets.Count>0 && nets.All(x=>x.Live),
                $"day 4 (secondary traps): the group rigs a net for 4 points ({(net!=null?net.ToString():string.Join("; ",c4.Where(c=>c.kind=="net").Take(3)))}; nets {string.Join(", ",nets.Select(x=>x.id+" "+x.State))})");
            var bait4=GoldenBait.All.FirstOrDefault(x=>x && !x.id.StartsWith("fixture") && AmbushLedger.Find(x.id)!=null && AmbushLedger.Find(x.id).day==4);
            Data($"day 4 golden bait: {(bait4?bait4.id+" fallback "+bait4.Fallback.ToString("F1"):"none: "+string.Join("; ",c4.Where(c=>c.kind=="goldenbait").Take(2)))}");
            bool popAgain=PopulationLedger.Night(W);string again=AmbushDirector.Live.ApplyNight(W,W.plan.day,false);
            Ok(!popAgain && again=="already applied" && AmbushLedger.Nights.Count(n=>n.id==rec4?.id)==1,$"day 4's night ({rec4?.id}) is refused a second time ({again})");
            // Day 5's daylight: the party is seen at the group's den again (fresh evidence for a move), then leaves.
            var home=ScavengerGroups.All.FirstOrDefault(x=>!x.id.StartsWith("G-fixture") && x.id!="G-errand" && x.id!="G-walls" && !x.Eliminated);
            if(home!=null && home.dens.Count>0)
            {
                var denRoom=W.Rooms[home.dens[0]];
                Put(Floor(denRoom.position-denRoom.forward*3));Look(denRoom.forward);
                foreach(var _ in Wait(3))yield return null;
                Put(Caravan());foreach(var _ in Wait(8))yield return null;
            }
            // Day 5: everything but relocation switched off. Survivors free of posts walk to a new den (or did so on an
            // earlier night: day 2's rule already relocates patrols).
            // Day 5 onward also allows a combination in one place (a bell on a line into a room plus a net over its floor):
            // left switched on with relocation, the raised trial budget (perMember 8, cap 40) pays for it.
                        t.disabledKinds=Off("goldenbait","wire","alarm","barricade","darkcorridor","repair","net","pit");
            adv=Advance();while(adv.MoveNext())yield return adv.Current;
            var rec5=AmbushLedger.Nights.LastOrDefault();
            Dump(rec5,"day 5 night");
            var r5=t.Day(5);
            Ok(rec5!=null && rec5.day==5 && rec5.accepted<=Mathf.Min(t.maxChangesPerNight,r5.changes) && t.Day(9)==r5,
                $"day 5 ({r5.label}): {rec5?.accepted} changes within the cap {Mathf.Min(t.maxChangesPerNight,r5.changes)}; later days reuse the capped rule");
            var c5=AmbushDirector.Live.LastNight;
            var combo=c5.FirstOrDefault(c=>c.kind=="combo" && c.accepted);
            var comboEnc=combo!=null?AmbushLedger.Find(combo.note):null;
            var comboNet=combo!=null?TrapMechanism.All.OfType<NetTrap>().FirstOrDefault(x=>x && x.id==combo.tile+".net2."+combo.group):null;
            var comboBell=combo!=null?Object.FindObjectsByType<AlarmBell>(FindObjectsInactive.Exclude).FirstOrDefault(b=>b.encounter.StartsWith(combo.note)):null;
            Ok(combo!=null && comboEnc!=null && comboEnc.kind=="Combination" && comboNet && (comboNet.Live || comboNet.State==TrapState.Triggered) && (comboBell && comboBell.wire && comboBell.wire.Live && comboBell.wire.owner=="Scavenger" && combo.paid>=AmbushPlanner.Net+AmbushPlanner.Alarm || comboEnc.outcome.Contains("fires put out") && combo.paid==AmbushPlanner.Net+AmbushPlanner.Lights && W.LitIn(System.Array.IndexOf(W.plan.rooms.Select(r=>r.id).ToArray(),combo.tile))==0),
                $"day 5 accepts a sophisticated combination, a net over a room's floor with a bell on a line into it or with the room put in darkness, {combo?.paid} points ({(combo!=null?combo.ToString():string.Join("; ",c5.Where(c=>c.kind=="combo").Take(6).Select(c=>c.tile+": "+c.reason)))}; {comboEnc?.outcome}; net {(comboNet?comboNet.State.ToString()+(comboNet.Live?"":" by "+comboNet.LastBy):"none")}, bell on {(comboBell&&comboBell.wire?comboBell.wire.id:"none")})");
            var relLine=AmbushLedger.Nights.Where(n=>n.expedition==W.plan.expedition).SelectMany(n=>n.lines).LastOrDefault(l=>l.Contains("ACCEPT") && l.Contains(" relocate "));
            var relEnc=AmbushLedger.Encounters.LastOrDefault(e=>e.kind=="Relocation" && e.state=="Moved");
            var walkedTo=AmbushDirector.Live.Summary.LastOrDefault(l=>l.StartsWith("AMBUSH relocate") && l.Contains(" walked "));
            Ok(relLine!=null && relEnc!=null && walkedTo!=null,$"the survivors relocate on foot ({relLine?.Replace("AMBUSH NIGHT ","")}; {relEnc?.state} on day {relEnc?.day}: {relEnc?.outcome}) [{walkedTo}]; other relocations: {string.Join(" | ",AmbushDirector.Live.Summary.Where(l=>l.StartsWith("AMBUSH relocate")).TakeLast(4))}");
        }
        finally
        {
            SessionState.EraseInt("Kista.Force");
            t.disabledKinds=keep.kinds;t.perMember=keep.per;t.maxBudget=keep.max;t.maxChangesPerNight=keep.cap;t.localDanger=keep.danger;run.maxDays=keep.days;
            d3.changes=keep3.Item1;d3.coordination=keep3.Item2;
        }
    }
}
