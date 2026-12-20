using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

// EcologyCheck, pass 2 (CombatLab): the rows the first pass left partial. -executeMethod EcologyCheck.More
//   real damage paths for the corpse rule (wraith, arrow, lit oil, caltrops), doors and interruptions on a scent trail,
//   occlusion of sight, sound and scent, what a stimulus tells about its source, the perception budget by tier,
//   target switching, no reading of hidden player state, return to post, seeking allies, plans changed by evidence and losses.
public static partial class EcologyCheck
{
    static GameObject Wall(Vector3 at,Vector3 size)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
        o.name="Eco wall";o.transform.position=at+Vector3.up*size.y*.5f;o.transform.localScale=size;
        Physics.SyncTransforms();
        return o;
    }
    static Health Bleeder(string name){var b=new GameObject(name).AddComponent<Health>();b.transform.position=Vector3.up*60;return b;}

    static IEnumerator<object> MoreRun()
    {
        foreach(var _ in FindPlayer(false))yield return null;
        Time.captureFramerate=30;
        hp.ConfigureState(9000,9000,false);
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        yield return null;
        var arena=new Vector3(0,.12f,-16);
        Vector3 At(float x,float z)=>new(x,arena.y,z);
        var eco=EcologyTuning.Live;
        bool statusWas=StatusTuning.Live.enabled,kinWas=KinTuning.Live.enabled;
        StatusTuning.Live.enabled=true;KinTuning.Live.enabled=false;
        SenseTuning.Live.hearing=false;
        var caster=p.GetComponent<AbilityCaster>();
        MonsterBrain scav=null;
        IEnumerable<object> One(Vector3 at)
        {
            Clear();ClearVeils();yield return null;
            foreach(var z in StatusZone.All.ToArray())Object.Destroy(z.gameObject);
            Put(arena,0);
            scav=Spawn("Scavenger",at,0);
            yield return null;yield return null;
            scav.Life.ConfigureState(60,60,false);
            scav.enabled=false;
        }
        IEnumerable<object> Settle(){scav.enabled=true;foreach(var _ in Wait(3.4f))yield return null;}
        string Row(string label){var r=KillCredit.Of(scav.Life);var b=scav.GetComponent<Carvable>();return $"{label}: player damage {(r?r.playerDamage:0)}, other {(r?r.otherDamage:0)}, first by '{(r?r.firstBy:"")}', ready {b.Ready}, entitled {b.Entitled}";}

        // =============================================================== Section 37 through the real damage paths
        // ---- A wraith the player summoned: its strike is dealt by the game's own WraithAlly, not by a stand-in.
        foreach(var _ in One(arena+Vector3.forward*7))yield return null;
        var wraithSpell=AbilityLibrary.All.FirstOrDefault(a=>a.id=="summon_wraith");
        if(wraithSpell==null)Ok(false,"no wraith ability definition was found");
        else
        {
            CharacterSkills.Learn(wraithSpell.id,out _);c.RestoreMana(9999);
            scav.enabled=true;                                  // a wraith only goes for a creature that is up and about
            bool cast=caster.CastFor(wraithSpell);
            for(float until=Time.time+4;Time.time<until && !caster.Wraith;)yield return null;
            string via=caster.Wraith?"cast through AbilityCaster.CastFor":$"WraithAlly.Make (the cast itself was refused: {cast}, {caster.Outcome})";
            var ally=caster.Wraith?caster.Wraith:WraithAlly.Make(caster,wraithSpell,arena+Vector3.forward*3+Vector3.up*1.6f);
            int before=scav.Life.CurrentHealth;
            for(float until=Time.time+12;Time.time<until && scav.Life.CurrentHealth==before;)yield return null;
            int wraithDealt=before-scav.Life.CurrentHealth;
            if(ally)Object.Destroy(ally.gameObject);
            if(!scav.Life.IsDead)using(KillCredit.Environment())scav.Life.TakeDamage(9999);
            foreach(var _ in Settle())yield return null;
            string row=Row($"a summoned wraith ({via}) strikes it for {wraithDealt}, the environment kills it");
            foreach(var _ in Carve(scav,arena.y))yield return null;
            Ok(wraithDealt>0 && carveBegan && carveGot>0,$"{row}: eligible, carved for {carveGot} items");
        }
        // ---- An arrow loosed by the player: the game's own Arrow in flight.
        foreach(var _ in One(arena+Vector3.forward*9))yield return null;
        {
            // Exactly what the bow does at release (BowAttack.Fire): an Arrow component loosed with the archer as its owner.
            var from=arena+Vector3.up*1.3f+Vector3.forward*.8f;var aim=(scav.Center-from).normalized;
            var shaft=new GameObject("Arrow in flight").AddComponent<Arrow>();string how="Arrow.Loose";
            shaft.Loose(p.transform,null,from,aim*40,4,null);
            int before=scav.Life.CurrentHealth;
            for(float until=Time.time+3;Time.time<until && scav.Life.CurrentHealth==before;)yield return null;
            int arrowDealt=before-scav.Life.CurrentHealth;
            if(!scav.Life.IsDead)using(KillCredit.By(Spawn("Brute",arena+Vector3.right*40).transform))scav.Life.TakeDamage(9999);
            foreach(var _ in Settle())yield return null;
            string row=Row($"the player's arrow in flight ({how}) hits it for {arrowDealt}, a Brute kills it");
            foreach(var _ in Carve(scav,arena.y))yield return null;
            Ok(arrowDealt>0 && carveBegan && carveGot>0,$"{row}: eligible, carved for {carveGot} items");
        }
        // ---- Oil lit by the player's spell: only the fire ever touches it.
        foreach(var _ in One(arena+Vector3.forward*12))yield return null;
        {
            var oil=StatusZone.Make(null,"Eco oil",scav.transform.position,ZoneKind.Oil,2.2f);
            yield return null;
            int lit=StatusZone.Kindle(scav.transform.position,1,p.transform);     // what AbilityCaster calls when a fire spell lands
            scav.enabled=true;scav.Life.ConfigureState(8,8,false);
            Put(At(20,20),0);AbilityCaster.Veil(arena,400,60);
            for(float until=Time.time+20;Time.time<until && !scav.Life.IsDead;)yield return null;
            var r=KillCredit.Of(scav.Life);
            bool burned=scav.Life.IsDead && r && r.playerDamage>0 && r.otherDamage==0 && r.playerKill;
            foreach(var _ in Wait(3.4f))yield return null;
            string row=Row($"oil the player's fire spell lit ({lit} zone, owner {(oil && oil.owner?oil.owner.name:"none")}) burns it to death with no direct hit");
            ClearVeils();if(oil)Object.Destroy(oil.gameObject);yield return null;
            foreach(var _ in Carve(scav,arena.y))yield return null;
            Ok(lit==1 && burned && carveBegan && carveGot>0,$"{row}: the burn is the player's damage, eligible, carved for {carveGot} items");
            if(oil)Object.Destroy(oil.gameObject);
        }
        // ---- The same fire with nobody's name on it (a brazier knocked over): not the player's.
        foreach(var _ in One(arena+Vector3.forward*12))yield return null;
        {
            var oil=StatusZone.Make(null,"Eco oil",scav.transform.position,ZoneKind.Oil,2.2f);
            yield return null;
            StatusZone.Kindle(scav.transform.position,1);
            scav.enabled=true;scav.Life.ConfigureState(8,8,false);
            Put(At(20,20),0);AbilityCaster.Veil(arena,400,60);
            for(float until=Time.time+20;Time.time<until && !scav.Life.IsDead;)yield return null;
            foreach(var _ in Wait(3.4f))yield return null;
            string row=Row("the same oil lit by nobody burns it to death");
            ClearVeils();if(oil)Object.Destroy(oil.gameObject);yield return null;
            foreach(var _ in Carve(scav,arena.y))yield return null;
            Ok(scav.Life.IsDead && !carveBegan && carveGot==0,$"{row}: ineligible, {carveGot} items");
            if(oil)Object.Destroy(oil.gameObject);
        }
        // ---- Caltrops the player scattered (lead decision: a player-placed tool is the player's damage).
        foreach(var _ in One(arena+Vector3.forward*8))yield return null;
        {
            ThiefTools.Forget();
            object caltrops=ThiefTools.Caltrops;
            string had="";
            if(caltrops is ItemDefinition item)bag.AddItem(item.Create(2));
            else if(caltrops is string id){var def=Resources.LoadAll<ItemDefinition>("Loadout").FirstOrDefault(d=>d.id==id);if(def)bag.AddItem(def.Create(2));had=id;}
            Put(scav.transform.position+Vector3.back*.4f,0);
            bool set=ThiefTools.SetTrap(p,out var said);
            Put(At(20,20),0);
            if(!Object.FindAnyObjectByType<ThiefTools>())new GameObject("Eco thief tools").AddComponent<ThiefTools>();
            scav.Life.ConfigureState(6,6,false);
            AbilityCaster.Veil(arena,400,60);
            scav.enabled=true;
            for(float until=Time.time+25;Time.time<until && !scav.Life.IsDead;)yield return null;
            var r=KillCredit.Of(scav.Life);
            bool bled=scav.Life.IsDead && r && r.playerDamage>0 && r.otherDamage==0;
            foreach(var _ in Wait(3.4f))yield return null;
            string row=Row($"caltrops the player scattered (set {set}: {said} {had}) bleed it to death, the player 20 m away");
            ClearVeils();
            foreach(var _ in Carve(scav,arena.y))yield return null;
            Ok(set && bled && carveBegan && carveGot>0,$"{row}: the bleeding is the player's damage, eligible, carved for {carveGot} items");
            ThiefTools.Forget();
        }

        // ======================================================================= Section 33: doors and interruptions
        Clear();ClearVeils();yield return null;
        AbilityCaster.Veil(arena,400,900);
        Put(At(21,21),0);
        var bleeder=Bleeder("Eco bleeder");
        var gateAt=At(-8,-10);
        var door=DungeonFixtures.Gate(null,"eco.door",gateAt,Quaternion.identity,"door",false);
        var wallL=Wall(gateAt+Vector3.left*8,new Vector3(12,3,.4f));var wallR=Wall(gateAt+Vector3.right*8,new Vector3(12,3,.4f));
        yield return null;yield return null;
        for(int i=0;i<=18;i++){ScentLedger.Add(bleeder,At(-8,-20+i),1,300,ScentKind.Blood,"trial");yield return null;}
        var hound=Spawn("Hound",At(-8,-22.5f),0);
        float furthest=float.MinValue;
        for(float until=Time.time+60;Time.time<until && !(hound.TrailsLost>=1 && !hound.Tracking);){furthest=Mathf.Max(furthest,hound.transform.position.z);yield return null;}
        Data($"DOOR shut: found {hound.TrailsFound}, sniffs {hound.Sniffs}, balked {hound.Balked}, lost {hound.TrailsLost}, furthest z {furthest:0.0} (the door stands at z {gateAt.z:0.0}), doorways {hound.Doorways}, gate open {door.IsOpen}");
        Ok(hound.TrailsFound>=1 && hound.Sniffs>=1 && hound.Balked>=1 && hound.TrailsLost==1 && furthest<gateAt.z && !door.IsOpen,
            $"a trail that goes under a shut door: the Hound works along it to the door, worries at it ({hound.Balked}), and drops the trail there; it never passes (stopped {gateAt.z-furthest:0.0} m short)");
        // The same trail with the door standing open.
        Put(gateAt+Vector3.back*2.4f,0);yield return null;
        bool used=door.Use(p);
        foreach(var _ in Wait(door.seconds+.5f))yield return null;
        Put(At(21,21),0);
        Object.Destroy(hound.gameObject);yield return null;
        hound=Spawn("Hound",At(-8,-22.5f),0);
        for(float until=Time.time+60;Time.time<until && !(hound.TrailsLost>=1 && !hound.Tracking);)yield return null;
        Ok(used && door.IsOpen && hound.TrailsFound>=1 && Flat(hound.Nose.position,At(-8,-2))<1.2f && hound.transform.position.z>gateAt.z+3,
            $"with the door open the same trail is followed through it to its end (door used {used}, open {door.IsOpen}, ends {Flat(hound.transform.position,At(-8,-2)):0.0} m from the last deposit)");
        Object.Destroy(door.gameObject);Object.Destroy(wallL);Object.Destroy(wallR);
        // Interrupted by a blow.
        Clear();yield return null;
        for(int i=0;i<=18;i++){ScentLedger.Add(bleeder,At(-18+i*1.5f,-10),1,300,ScentKind.Blood,"trial");yield return null;}
        hound=Spawn("Hound",At(-20,-11),90);
        for(float until=Time.time+20;Time.time<until && hound.Sniffs<3;)yield return null;
        bool onIt=hound.Tracking;
        Put(hound.transform.position+Vector3.back*3,0);
        hound.Life.ReceiveHit(Blow(p.transform,hound,1));
        foreach(var _ in Wait(.6f))yield return null;
        Ok(onIt && !hound.Tracking && hound.Target==hp,$"struck while on a trail it turns on whoever struck it: the trail is dropped for the fight (tracking {onIt} -> {hound.Tracking}, quarry {(hound.Target?hound.Target.name:"none")})");
        Put(At(21,21),0);
        // A dressing on the trail is evidence: the search after it is shorter.
        var times=new float[2];var dress=new int[2];
        for(int pass=0;pass<2;pass++)
        {
            Clear();yield return null;
            for(int i=0;i<=10;i++){ScentLedger.Add(bleeder,At(-16+i*1.5f,-14),1,300,ScentKind.Blood,"trial");yield return null;}
            if(pass==1)ScentLedger.Add(bleeder,At(-16+10*1.5f+.6f,-14),.2f,300,ScentKind.Dressing,"bandage");
            yield return null;
            hound=Spawn("Hound",At(-18,-15),90);
            float began=-1;
            for(float until=Time.time+70;Time.time<until && !(hound.TrailsLost>=1 && !hound.Tracking);)
            {
                if(began<0 && Flat(hound.transform.position,At(-1,-14))<1.5f)began=Time.time;
                yield return null;
            }
            times[pass]=began<0?-1:Time.time-began;dress[pass]=hound.DressingsFound;
        }
        Ok(dress[0]==0 && dress[1]==1 && times[0]>0 && times[1]>0 && times[1]<times[0]*.8f,
            $"evidence changes the plan: where the trail simply ends the Hound casts about for {times[0]:0.0} s; where it ends in a dressing it gives up after {times[1]:0.0} s");

        // ================================================================ Section 34: occlusion, doors, propagation
        // ---- Scent.
        Clear();ClearVeils();yield return null;
        AbilityCaster.Veil(arena,400,900);
        var houndRow=eco.Of(Tribe.Hound);
        float faint=houndRow.scentFloor*1.6f/Mathf.Max(.01f,houndRow.Interest(StimulusClass.Blood));
        var screen=Wall(At(-15,-12.5f),new Vector3(8,3,.4f));
        ScentLedger.Add(bleeder,At(-15,-10),faint,300,ScentKind.Blood,"faint");
        hound=Spawn("Hound",At(-15,-15),0);hound.enabled=true;
        foreach(var _ in Wait(4))yield return null;
        int walled=hound.TrailsFound;
        Object.Destroy(screen);yield return null;Physics.SyncTransforms();
        for(float until=Time.time+6;Time.time<until && hound.TrailsFound==0;)yield return null;
        Ok(walled==0 && hound.TrailsFound==1,$"scent carries on open air: a faint deposit 5 m off behind a wall is not picked up ({walled} found; only {eco.scentThroughWalls:P0} seeps through), and is at once when the wall is gone ({hound.TrailsFound})");
        // ---- Sound: stone and a shut door.
        Clear();ClearVeils();yield return null;
        AbilityCaster.Veil(arena,400,900);
        SenseTuning.Live.hearing=true;
        hound=Spawn("Hound",At(0,-16),0);
        yield return null;yield return null;
        var noiseAt=At(0,-6)+Vector3.up;
        var probe=new NoiseEvent{position=noiseAt,source=null,kind=NoiseKind.Drop,intensity=70,duration=.3f,time=Time.time};
        float ears=hound.data.hearing*houndRow.hearing;
        float open=Stimulus.Reach(probe,hound.EyePoint,ears);
        door=DungeonFixtures.Gate(null,"eco.door2",At(0,-11),Quaternion.identity,"door",false);
        yield return null;yield return null;Physics.SyncTransforms();
        float shut=Stimulus.Reach(probe,hound.EyePoint,ears);
        Object.Destroy(door.gameObject);yield return null;
        screen=Wall(At(0,-11),new Vector3(30,4,.5f));
        float stone=Stimulus.Reach(probe,hound.EyePoint,ears);
        int heard0=hound.Heard;
        Stimulus.Emit(noiseAt,null,NoiseKind.Drop,70);
        yield return null;
        int heardStone=hound.Heard-heard0;
        Object.Destroy(screen);yield return null;Physics.SyncTransforms();
        heard0=hound.Heard;
        Stimulus.Emit(noiseAt,null,NoiseKind.Drop,70);
        yield return null;
        int heardOpen=hound.Heard-heard0;
        Data($"SOUND a crash (70) 10 m from a Hound: reaches it at {open:0.00} in the open, {shut:0.00} through a shut door, {stone:0.00} through a stone wall with no way round; heard {heardOpen} in the open, {heardStone} through stone");
        Ok(open>0 && shut<open && stone<open && heardOpen==1 && heardStone==0,$"sound respects distance, doors and stone: {open:0.00} open, {shut:0.00} shut door, {stone:0.00} wall");
        // ---- What a stimulus tells: a place, not a person.
        var shoutAt=At(8,-8)+Vector3.up;
        heard0=hound.Heard;
        Stimulus.Emit(shoutAt,p.transform,NoiseKind.Shout);
        foreach(var _ in Wait(1))yield return null;
        bool placeOnly=hound.Heard==heard0+1 && !hound.Target && Flat(hound.HeardAt,shoutAt)<4;
        var other=Spawn("Hound",At(-14,-22),0);yield return null;yield return null;
        heard0=hound.Heard;
        Stimulus.Emit(hound.transform.position+Vector3.right*3,other.transform,NoiseKind.Shout);
        yield return null;
        Ok(placeOnly && hound.Heard==heard0,$"a sound gives a place to look, never a quarry (heard, went to look {Flat(hound.HeardAt,shoutAt):0.0} m from it, quarry {(hound.Target?"SET":"none")}); a noise its own kind makes is known for what it is and ignored");
        SenseTuning.Live.hearing=false;
        // ---- Told, not shown: the alert hook an ambush uses.
        Clear();ClearVeils();yield return null;
        {
            var told=Spawn("Brute",At(0,-8),180);
            Put(At(0,10),0);                                     // 18 m behind it
            foreach(var _ in Wait(2))yield return null;
            bool unaware=!told.Target;
            var seenAt=p.transform.position;var from=told.transform.position;
            bool took=told.Alert(p.transform,seenAt);
            bool quarry=told.Target==hp;var stateAt=told.State;
            Put(At(70,70),0);                                    // the intruder is gone before it turns round
            float stride=0,nearest=Flat(from,seenAt),lostAfter=-1,t0=Time.time;var was=told.transform.position;
            for(float until=Time.time+60;Time.time<until;)
            {
                yield return null;
                stride=Mathf.Max(stride,(told.transform.position-was).magnitude);was=told.transform.position;
                nearest=Mathf.Min(nearest,Flat(told.transform.position,seenAt));
                if(!told.Target){lostAfter=Time.time-t0;break;}
            }
            Data($"ALERT Brute 18 m off, facing away: unaware {unaware}, took the word {took}, quarry set {quarry}, state {stateAt}; walked from {Flat(from,seenAt):0.0} m to within {nearest:0.0} m of the place named, longest step {stride:0.00} m; never saw them and dropped the quarry after {lostAfter:0.0} s (memory {told.data.memory:0.0} s), state then {told.State}");
            Ok(unaware && took && quarry && told.Alerts==1 && stride<.5f && nearest<Flat(from,seenAt)-4 && lostAfter>0,
                $"MonsterBrain.Alert: told where an intruder was seen, it takes them for quarry and goes there on foot ({Flat(from,seenAt):0.0} m -> {nearest:0.0} m, longest step {stride:0.00} m); it is given no sight of them, and loses them {lostAfter:0.0} s later like any other");
            // And when they are there to be found, its own eyes take over.
            Clear();yield return null;
            told=Spawn("Brute",At(0,-8),180);Put(At(0,1),0);     // 9 m behind it
            foreach(var _ in Wait(2))yield return null;
            bool before=told.Target;told.Alert(p.transform,p.transform.position);
            for(float until=Time.time+20;Time.time<until && !told.Seen;)yield return null;
            Ok(!before && told.Seen && told.Target==hp,$"alerted with the intruder still there, it turns, sees them for itself (seen {told.Seen}) and the fight is the ordinary one");
        }
        // ---- Sight.
        Clear();ClearVeils();yield return null;
        var brute=Spawn("Brute",At(0,-8),180);
        screen=Wall(At(0,-12),new Vector3(10,3,.4f));
        Put(At(0,-16),0);
        foreach(var _ in Wait(3))yield return null;
        bool hidden=!brute.Target;
        Object.Destroy(screen);yield return null;Physics.SyncTransforms();
        // Facing where they stand (an idle creature glances about) and with them walking across its view.
        brute.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(p.transform.position-brute.transform.position,Vector3.up));
        for(int leg=0;leg<4 && !brute.Target;leg++)
            foreach(var _ in Walk(At(leg%2==0?2:-2,-16),2.5f)){if(brute.Target)break;yield return null;}
        Ok(hidden && brute.Target==hp,$"sight respects walls: 8 m away behind a wall the player is not seen ({hidden}); with the wall gone, seen ({brute.Target==hp}; it makes out a body at {brute.SightNow:0.0} m just then)");

        // ================================================================== Section 34: the perception budget, measured
        Clear();ClearVeils();yield return null;
        AbilityCaster.Veil(arena,400,900);
        Put(At(21,21),0);
        var herd=new List<MonsterBrain>();
        for(int i=0;i<24;i++)herd.Add(Spawn(i%2==0?"Hound":"Scavenger",At(-20+(i%8)*5,-22+(i/8)*8),0));
        foreach(var _ in Wait(2))yield return null;
        var budget=new List<string>();var perSecond=new Dictionary<SimTier,float>();int worst=0;
        foreach(var tier in new[]{SimTier.Full,SimTier.Reduced,SimTier.Simple})
        {
            PopulationLedger.Force=tier;
            foreach(var _ in Wait(1.5f))yield return null;
            int scans=MonsterBrain.ScanCount,smells=MonsterBrain.SmellCount,peak=0;float t0=Time.time;
            while(Time.time-t0<8)
            {
                int was=MonsterBrain.ScanCount;
                yield return null;
                peak=Mathf.Max(peak,MonsterBrain.ScanCount-was);
            }
            float span=Time.time-t0;
            perSecond[tier]=(MonsterBrain.ScanCount-scans)/(span*herd.Count);
            if(tier==SimTier.Full)worst=peak;
            budget.Add($"{tier}: {perSecond[tier]:0.00} sight scans and {(MonsterBrain.SmellCount-smells)/(span*12):0.00} scent queries per creature per second, at most {peak} scans in one frame");
        }
        PopulationLedger.Force=null;
        Data($"BUDGET 24 creatures (12 with a nose), 30 frames a second: {string.Join("; ",budget)}");
        Ok(perSecond[SimTier.Full]<=8 && perSecond[SimTier.Reduced]<perSecond[SimTier.Full]*.5f && perSecond[SimTier.Simple]<perSecond[SimTier.Reduced]*.7f,
            $"perception is paced, not per frame: {perSecond[SimTier.Full]:0.0} scans a second each at full fidelity, {perSecond[SimTier.Reduced]:0.0} reduced, {perSecond[SimTier.Simple]:0.0} simple");
        Ok(worst<=herd.Count*.6f,$"and staggered: 24 creatures never made more than {worst} scans in one frame");

        // ============================================================ Sections 34 and 36: switching, and what is never read
        Clear();ClearVeils();yield return null;
        Put(arena,0);
        scav=Spawn("Scavenger",arena+Vector3.forward*6,180);
        yield return null;yield return null;
        scav.Life.ConfigureState(900,900,false);
        scav.Life.ReceiveHit(Blow(p.transform,scav,1));
        yield return null;
        var scavRow=eco.Of(Tribe.Scavenger);float keepSwitch=scavRow.switching;
        scav.enabled=false;
        scavRow.switching=1;float hold1=scav.Appeal(hp);
        scavRow.switching=2;float hold2=scav.Appeal(hp);
        scavRow.switching=keepSwitch;
        Ok(scav.Target==hp && Mathf.Abs(hold1-hold2)>.2f,$"the species row's switching is in the choice of quarry: its hold on the one it has is {hold1:0.00} at 1 and {hold2:0.00} at 2 (Scavenger row {keepSwitch})");
        // Hidden state: weight carried, gold, health inside a band. Visible state: a wound that shows, blood.
        Clear();yield return null;
        hound=Spawn("Hound",arena+Vector3.forward*8,180);yield return null;yield return null;
        hound.enabled=false;
        var injury=InjuryState.Of(hp);
        hp.ConfigureState(9000,9000,false);foreach(var _ in Wait(.6f))yield return null;
        float a0=hound.Appeal(hp);var band0=injury.Band;
        bag.gold+=5000;
        hp.ConfigureState(9000,8700,false);foreach(var _ in Wait(.6f))yield return null;
        float a1=hound.Appeal(hp);var band1=injury.Band;
        hp.ConfigureState(9000,1500,false);foreach(var _ in Wait(1.2f))yield return null;
        float a2=hound.Appeal(hp);var band2=injury.Band;
        hp.ConfigureState(9000,9000,false);foreach(var _ in Wait(1.2f))yield return null;
        StatusBearer.Of(p).Give(StatusKind.Bleeding,10);yield return null;
        float a3=hound.Appeal(hp);
        StatusBearer.Of(p).Clear(StatusKind.Bleeding);bag.gold-=5000;
        Data($"APPEAL to a Hound (prefers the wounded {hound.data.preyOnWounded}): whole {a0:0.00} ({band0}); 300 health down and 5000 gold richer {a1:0.00} ({band1}); visibly hurt {a2:0.00} ({band2}); whole but bleeding {a3:0.00}");
        Ok(band1==band0 && Mathf.Approximately(a0,a1) && band2>band0 && a2>a0 && a3>a0,
            "a creature weighs what shows (a wound that can be seen, blood), never the health figure, the purse or the pack");

        // ====================================================================== Section 35: return, allies, losses
        Clear();ClearVeils();yield return null;
        hp.ConfigureState(9000,9000,false);
        brute=Spawn("Brute",At(0,-8),180);
        Put(At(0,-14),0);
        yield return null;yield return null;
        var post=brute.Origin;
        for(float until=Time.time+5;Time.time<until && !brute.Target;)yield return null;
        bool roused=brute.Target==hp;
        brute.Life.ReceiveHit(Blow(p.transform,brute,1));
        for(float until=Time.time+12;Time.time<until && Flat(brute.transform.position,post)<3;)yield return null;
        float chased=0;
        foreach(var _ in Walk(At(0,-23),2.2f)){chased=Mathf.Max(chased,Flat(brute.transform.position,post));yield return null;}
        AbilityCaster.Veil(arena,400,900);
        Put(At(22,22),0);
        float back=-1;float left=Time.time;
        for(float until=Time.time+60;Time.time<until && back<0;){if(!brute.Target && Flat(brute.transform.position,post)<1.5f && (brute.State==HuntState.Idle || brute.State==HuntState.Patrol))back=Time.time-left;yield return null;}
        Ok(roused && chased>2 && back>=0 && Flat(brute.Origin,post)<.1f,$"a guard returns to its post: drawn {chased:0.0} m off after the player, it loses them, searches, and is back on its ground {back:0.0} s later (post unchanged)");
        ClearVeils();
        // A wounded Scavenger makes for its kin.
        Clear();yield return null;
        Put(At(-10,-21),0);
        var friendA=Spawn("Scavenger",At(14,-2),180);var friendB=Spawn("Scavenger",At(16,-3),180);
        scav=Spawn("Scavenger",At(-10,-15),180);
        yield return null;yield return null;
        var itsDen=scav.Origin;
        for(float until=Time.time+5;Time.time<until && !scav.Target;)yield return null;
        scav.Life.ConfigureState(60,60,false);
        scav.Life.ReceiveHit(Blow(p.transform,scav,46));
        float nearKin=float.MaxValue,fromDen=0;
        for(float until=Time.time+14;Time.time<until && !scav.Life.IsDead;){nearKin=Mathf.Min(nearKin,Mathf.Min(Flat(scav.transform.position,friendA.transform.position),Flat(scav.transform.position,friendB.transform.position)));fromDen=Mathf.Max(fromDen,Flat(scav.transform.position,itsDen));yield return null;}
        Ok(scav.SoughtAllies>=1 && scav.Flights>=1 && nearKin<6 && fromDen>15,
            $"a wounded Scavenger seeks allies: at 14/60 it runs, not to its own den but to kin 27 m away (came within {nearKin:0.0} m of them, {fromDen:0.0} m from its den)");
        // Losses change the plan.
        Clear();ClearVeils();yield return null;
        AbilityCaster.Veil(arena,400,900);
        Put(At(21,21),0);
        var rules=KinTuning.Live.rules;
        KinTuning.Live.enabled=true;
        KinTuning.Live.rules=new[]{new KinRule(Tribe.Scavenger,Tribe.Brute,Relation.Hostile)};
        ClearVeils();
        brute=Spawn("Brute",At(0,-12),0);
        var gang=new List<MonsterBrain>();
        for(int i=0;i<5;i++)gang.Add(Spawn("Scavenger",At(-3+i*1.5f,-4),180));
        yield return null;yield return null;
        brute.Life.ConfigureState(400,400,false);            // it will not be the one to fall
        for(float until=Time.time+10;Time.time<until && gang.Count(g=>g.Feud)<2;)yield return null;
        int fighting=gang.Count(g=>g.Feud);
        // Four of them fall (not to the player).
        foreach(var g in gang.Take(4))using(KillCredit.Environment())g.Life.TakeDamage(99999);
        var last=gang[4];
        for(float until=Time.time+8;Time.time<until && last.Outmatched==0;)yield return null;
        Ok(fighting>=2 && last.Outmatched>=1 && !last.Feud && !last.Life.IsDead,$"losses change the plan: five dared the Brute ({fighting} were on it); with four dead the last gives it up and runs (outmatched {last.Outmatched}, alive {!last.Life.IsDead})");
        KinTuning.Live.rules=rules;
        Object.Destroy(bleeder.gameObject);
        StatusTuning.Live.enabled=statusWas;KinTuning.Live.enabled=kinWas;
    }
}
