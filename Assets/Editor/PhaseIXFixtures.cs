using UnityEngine;
using System.Collections;
using System.Linq;

// Phase IX, the interaction framework: gates, levers, plates, traps, chests, caches and shrines, in the lab.
public static partial class PhaseIIITest
{
    static float Hear(Vector3 from,Vector3 ear)=>Stimulus.Reach(new NoiseEvent{position=from,intensity=90,kind=NoiseKind.Voice,time=Time.time},ear,1);
    static IEnumerator FixRun()
    {
        foreach(var _ in Run(Arm(false)))yield return null;
        hp.ConfigureState(900,900,false);
        foreach(var _ in Run(Rest()))yield return null;
        SenseTuning.Live.hearing=false;
        var key=Resources.Load<ItemDefinition>("Loadout/AncientKey");
        Check(key && key.id=="ancient_key" && key.worldPrefab && key.icon && key.worldPrefab.GetComponent<LootItem>(),"the Ancient Key is a real item with a pickup and an icon");
        Check(InteractionHands.Live && Resources.Load<MonsterDefinition>("Hunt/Scavenger").opensDoors && !Resources.Load<MonsterDefinition>("Hunt/Hound").opensDoors && !Resources.Load<MonsterDefinition>("Hunt/Brute").opensDoors,
            "one interaction hand exists without being placed; of the creatures only the Scavenger works a latch");

        // --- A door ---------------------------------------------------------------------------------
        PlacePlayer(arena);
        var at=arena+Vector3.forward*2.6f;
        var door=DungeonFixtures.Gate(null,"t.door",at,Quaternion.identity,"door",false);
        yield return null;yield return null;
        var chest=arena+Vector3.up*1.2f;var beyond=arena+Vector3.forward*7+Vector3.up*1.2f;
        bool shut=Physics.Linecast(chest,beyond,out var hit) && hit.collider.GetComponentInParent<DungeonGate>()==door;
        float muffled=Hear(beyond,chest);
        bool used=door.Use(p);
        foreach(var _ in Wait(door.seconds+.3f))yield return null;
        bool open=door.IsOpen && door.Opening==1 && !Physics.Linecast(chest,beyond);
        float clear=Hear(beyond,chest);
        Check(shut && used && open && door.Uses==1,"a shut door stops a line across it; used from 2.6 m it opens and the way is clear");
        Check(muffled<clear && Mathf.Abs((clear-muffled)*90*SenseTuning.Live.metresPerPoint-SenseTuning.Live.doorLoss)<.05f,
            $"shut, it costs a voice {SenseTuning.Live.doorLoss} m of carry ({muffled:F2} against {clear:F2} through the open doorway)");
        PlacePlayer(arena+Vector3.back*3);
        bool far=door.Use(p);
        PlacePlayer(arena);
        bool again=door.Use(p);
        foreach(var _ in Wait(door.seconds+.3f))yield return null;
        Check(!far && again && !door.IsOpen && door.Opening==0 && Physics.Linecast(chest,beyond),"from 5.6 m it cannot be worked; from beside it, it shuts again and is solid");

        // --- The same door through the held key ------------------------------------------------------
        var view=p.GetComponent<ThirdPersonAnimationTest>();
        view.SetThirdPerson(false);
        PlacePlayer(arena+Vector3.forward*.4f);
        yield return null;yield return null;
        var hands=InteractionHands.Live;
        hands.Pressed=false;
        yield return null;
        bool focused=hands.Focus==door;
        int before=door.Uses;
        hands.Pressed=true;
        float until=Time.time+.2f;bool early=false;
        while(Time.time<until){yield return null;early|=door.Uses!=before;}
        foreach(var _ in Wait(2))yield return null;
        bool once=door.Uses==before+1 && door.IsOpen;
        hands.Pressed=false;
        yield return null;
        hands.Pressed=null;
        view.SetThirdPerson(true);
        Check(focused && !early && once,$"looked at from 2.2 m the door is the focus; E held for its {door.holdSeconds}s opens it, and holding on does not work it twice");
        Object.Destroy(door.gameObject);
        yield return null;

        // --- A lock and its key -------------------------------------------------------------------------
        PlacePlayer(arena);
        var locked=DungeonFixtures.Gate(null,"t.locked",at,Quaternion.identity,"door",false);
        locked.state=GateState.Locked;locked.needs=key.id;locked.consumes=true;
        yield return null;yield return null;
        bool refused=!locked.Usable(p,out var why) && why.Contains("Ancient Key") && !locked.Use(p) && locked.state==GateState.Locked;
        bag.AddItem(key.Create());
        int keys=bag.items.Count(i=>i.definition==key);
        bool turned=locked.Use(p);
        foreach(var _ in Wait(locked.seconds+.3f))yield return null;
        bool spent=bag.items.Count(i=>i.definition==key)==keys-1;
        bool shutAgain=locked.Use(p);
        Check(refused && keys==1 && turned && spent && shutAgain && locked.state==GateState.Closed,
            "a locked door refuses a hand without the key and says what it needs; the key opens it and stays in the lock; after that it is an ordinary door");
        Object.Destroy(locked.gameObject);
        yield return null;

        // --- Bars and a lever --------------------------------------------------------------------------
        var bars=DungeonFixtures.Gate(null,"t.bars",at,Quaternion.identity,"gate",true);
        bars.mechanismOnly=true;
        var lever=DungeonFixtures.Lever(null,"t.lever",arena+Vector3.right*1.5f,Quaternion.identity,"lever","Chains run to the gate");
        lever.targets.Add(bars);
        yield return null;yield return null;
        bool noHandle=!bars.Use(p) && bars.Clue!="";
        bool pulled=lever.Use(p);
        foreach(var _ in Wait(bars.seconds+.3f))yield return null;
        bool raised=bars.IsOpen && bars.Opening==1 && lever.on;
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Fix_Bars",at+Vector3.up*2,150,5f);
        // Someone stands under it when the lever is thrown back.
        PlacePlayer(at);
        lever.range=9;
        lever.Use(p);
        foreach(var _ in Wait(bars.seconds+1))yield return null;
        bool held=!bars.IsOpen && bars.Opening>.5f && hp.CurrentHealth==900;
        PlacePlayer(arena);
        foreach(var _ in Wait(bars.seconds+.4f))yield return null;
        Check(noHandle && pulled && raised && held && bars.Opening==0,"bars with no handle answer only the lever; thrown back while someone stands beneath, they wait until the way is clear and then come down");

        // --- A plate: weight holds the gate ----------------------------------------------------------------
        var plate=DungeonFixtures.Plate(null,"t.plate",arena+Vector3.left*4,Quaternion.identity);
        plate.targets.Add(bars);
        yield return null;
        PlacePlayer(plate.transform.position+Vector3.up*.1f);
        foreach(var _ in Wait(.5f))yield return null;
        bool pressed=plate.Pressed && bars.IsOpen;
        PlacePlayer(arena);
        foreach(var _ in Wait(.5f))yield return null;
        bool released=!plate.Pressed && !bars.IsOpen;
        var light=Trinket(plate.transform.position+Vector3.up*.3f);
        foreach(var _ in Wait(.8f))yield return null;
        bool ignored=!plate.Pressed;
        light.weight=8;
        foreach(var _ in Wait(.5f))yield return null;
        Check(pressed && released && ignored && plate.Pressed && bars.IsOpen,"standing on the plate opens the gate and stepping off shuts it; a 2-weight goblet does nothing, an 8-weight one holds it open for a player alone");
        Object.Destroy(light.gameObject);Object.Destroy(plate.gameObject);Object.Destroy(bars.gameObject);Object.Destroy(lever.gameObject);
        yield return null;

        // --- Creatures and a shut door -------------------------------------------------------------------
        float line=arena.z+7;
        var left=Wall(new Vector3(-12,1.5f,line),new Vector3(20,3,.4f));
        var right=Wall(new Vector3(12,1.5f,line),new Vector3(20,3,.4f));
        var way=DungeonFixtures.Gate(null,"t.way",new Vector3(0,arena.y,line),Quaternion.identity,"door",false);
        PlacePlayer(arena+Vector3.right*18+Vector3.back*6);
        yield return null;
        Random.InitState(3);
        mob=Spawn("Hound",new Vector3(0,arena.y,line+6),true);
        yield return null;yield return null;
        var kennel=mob.transform.position;
        bool sent=mob.Resettle(new Vector3(0,arena.y,line-5));
        until=Time.time+12;
        while(Time.time<until && mob.Balked==0)yield return null;
        Check(sent && mob.Balked==1 && !way.IsOpen && mob.transform.position.z>line && mob.Doorways==0 && !mob.Migrating,
            "a Hound sent through a shut door reaches it, cannot work it, worries at it for a moment and gives the journey up");
        Object.Destroy(mob.gameObject);
        yield return null;
        mob=Spawn("Scavenger",new Vector3(0,arena.y,line+6),true);
        yield return null;yield return null;
        sent=mob.Resettle(new Vector3(0,arena.y,line-5));
        until=Time.time+14;
        while(Time.time<until && mob.transform.position.z>line-1.5f)yield return null;
        Check(sent && mob.Doorways==1 && way.IsOpen && mob.transform.position.z<line && mob.Balked==0,$"a Scavenger on the same errand lifts the latch and walks through (sent {sent} doorways {mob.Doorways} open {way.IsOpen} z {mob.transform.position.z-line:F1} balked {mob.Balked} state {mob.State} target {mob.Target})");
        // Barred, it stops the Scavenger too.
        Object.Destroy(mob.gameObject);
        way.Set(false);way.state=GateState.Locked;
        yield return null;
        mob=Spawn("Scavenger",new Vector3(0,arena.y,line+6),true);
        yield return null;yield return null;
        sent=mob.Resettle(new Vector3(0,arena.y,line-5));
        until=Time.time+12;
        while(Time.time<until && mob.Balked==0)yield return null;
        Check(sent && mob.Balked==1 && way.state==GateState.Locked && mob.transform.position.z>line,"a locked door stops the Scavenger as well");
        Object.Destroy(mob.gameObject);Object.Destroy(left);Object.Destroy(right);Object.Destroy(way.gameObject);
    }

    static IEnumerator TrapRun()
    {
        foreach(var _ in Run(Arm(false)))yield return null;
        hp.ConfigureState(900,900,false);
        foreach(var _ in Run(Rest()))yield return null;
        SenseTuning.Live.hearing=false;
        // The traps are measured by their own damage here; what they leave behind (a curse, a bleed) is checked at the end.
        StatusTuning.Live.enabled=false;
        var key=Resources.Load<ItemDefinition>("Loadout/AncientKey");

        // --- A rune -------------------------------------------------------------------------------------
        var spot=arena+Vector3.forward*6;
        PlacePlayer(arena);
        var rune=DungeonFixtures.Rune(null,"t.rune",spot);
        rune.rearm=2.5f;
        yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Fix_Rune",spot+Vector3.up*.3f,150,3f);
        Check(rune.Armed && rune.Bursts==0 && rune.Warnings==0 && rune.glow.enabled && rune.glow.intensity>.3f && rune.glow.color.r>rune.glow.color.b*.6f,
            "an armed rune glows violet on the floor where anyone can see it, and does nothing to someone 6 m away");
        PlacePlayer(spot);
        foreach(var _ in Wait(.45f))yield return null;
        bool warned=rune.Warnings==1 && rune.Charge>0 && rune.Charge<1;
        PlacePlayer(arena);
        foreach(var _ in Wait(1.4f))yield return null;
        Check(warned && rune.Bursts==0 && hp.CurrentHealth==900 && rune.Armed,$"stepped into, it hums for 0.9 s first; stepping out in that time costs nothing (warnings {rune.Warnings} bursts {rune.Bursts} armed {rune.Armed} hp {hp.CurrentHealth})");
        PlacePlayer(spot);
        foreach(var _ in Wait(rune.warn+.3f))yield return null;
        int after=hp.CurrentHealth;
        foreach(var _ in Wait(1.2f))yield return null;
        bool once=rune.Bursts==1 && after<900 && after>=900-rune.damage && hp.CurrentHealth==after && !rune.Armed;
        foreach(var _ in Wait(rune.rearm+rune.warn))yield return null;
        Check(once && rune.Bursts==2 && hp.CurrentHealth<after,$"standing in it takes one burst ({900-after} of {rune.damage} health), then it lies dark; {rune.rearm}s later it has re-armed and bursts again");
        rune.Drive(true);
        int quiet=hp.CurrentHealth;
        foreach(var _ in Wait(rune.rearm+rune.warn+.6f))yield return null;
        Check(rune.Disabled && rune.Bursts==2 && hp.CurrentHealth==quiet && rune.glow.intensity<.3f,"driven by a mechanism it is put out: dark, and harmless to stand on");
        Object.Destroy(rune.gameObject);
        yield return null;

        // --- A blade on a chain --------------------------------------------------------------------------
        hp.ConfigureState(900,900,false);
        PlacePlayer(arena);
        var floor=arena+Vector3.forward*6;
        var blade=DungeonFixtures.Blade(null,"t.blade",floor,Quaternion.identity);
        yield return null;
        float low=0,high=0;
        float until=Time.time+blade.period;
        while(Time.time<until){low=Mathf.Min(low,blade.Angle);high=Mathf.Max(high,blade.Angle);yield return null;}
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Fix_Blade",floor+Vector3.up*2,150,5f);
        bool swings=high>blade.arc-3 && low<-blade.arc+3 && blade.Cuts==0 && hp.CurrentHealth==900;
        PlacePlayer(floor);
        until=Time.time+blade.period;
        while(Time.time<until)yield return null;
        int cut=900-hp.CurrentHealth;
        Check(swings && blade.Cuts>=1 && blade.Cuts<=3 && cut>0 && cut<=blade.damage*3,$"the blade swings {blade.arc} degrees each way every {blade.period}s for all to see; standing in its path for one full swing is cut {blade.Cuts} time(s) for {cut}");
        blade.Drive(true);
        foreach(var _ in Wait(2.5f))yield return null;
        int rest=hp.CurrentHealth;
        foreach(var _ in Wait(1.5f))yield return null;
        Check(blade.Stopped && Mathf.Abs(blade.Angle)<1 && hp.CurrentHealth==rest,"stopped by a mechanism it hangs still and cuts nobody");
        Object.Destroy(blade.gameObject);
        yield return null;

        // --- A chest ----------------------------------------------------------------------------------------
        hp.ConfigureState(900,900,false);
        PlacePlayer(arena);
        var spoils=DestinationDefinition.Active.biome.spoils;
        var box=DungeonFixtures.Chest(null,"t.chest",arena+Vector3.forward*2,Quaternion.Euler(0,180,0));
        box.loot.Add(spoils[0]);box.loot.Add(spoils[1]);
        box.needs=key.id;box.consumes=true;
        yield return null;
        bool refused=!box.Use(p) && !box.Opened && box.Clue.Contains("lock");
        bag.AddItem(key.Create());
        bool opened=box.Use(p);
        foreach(var _ in Wait(.8f))yield return null;
        // About one chest in four also holds an ancient tablet (Professions); this chest's name may be one of them.
        var held=box.Spilled.Where(x=>!(x && x.definition && x.definition.id==Professions.Tablet)).ToList();int spilt=box.Spilled.Count;
        bool two=held.Count==2 && spilt-held.Count<=1 && held.All(x=>x && !x.Claimed && x.definition) && held[0].definition==spoils[0] && held[1].definition==spoils[1];
        bool gone=!bag.items.Any(i=>i.definition==key);
        bool empty=!box.Use(p) && box.Spilled.Count==spilt;
        int packed=bag.items.Count;
        bool took=two && bag.Collect(held[0]) && bag.items.Count==packed+1;
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Fix_Chest",box.transform.position+Vector3.up*.5f,150,2.2f);
        Check(refused && opened && two && gone && empty && took,"a locked chest wants its key; opened, it sets out exactly what it held, once, as ordinary pickups, and is empty afterwards"+$" (refused {refused}, opened {opened}, two {two}: {box.Spilled.Count} {string.Join("+",box.Spilled.Select(x=>x && x.definition?x.definition.name:"none"))}, key gone {gone}, empty {empty}, took {took}, clue {box.Clue})");
        var other=DungeonFixtures.Chest(null,"t.chest2",arena+Vector3.right*3,Quaternion.identity);
        other.loot.Add(spoils[0]);
        other.Restore(1);
        yield return null;
        Check(other.Opened && !other.Use(p) && other.Spilled.Count==0 && other.loot.Count==0,"a chest remembered as opened earlier in the expedition stands open and gives nothing a second time");
        foreach(var x in box.Spilled)if(x)Object.Destroy(x.gameObject);
        Object.Destroy(box.gameObject);Object.Destroy(other.gameObject);
        yield return null;

        // --- A loose stone ----------------------------------------------------------------------------------
        var cache=DungeonFixtures.Cache(null,"t.cache",arena+Vector3.forward*2,Quaternion.Euler(0,180,0));
        cache.loot.Add(spoils[2]);
        yield return null;
        var rested=cache.stone.localPosition;
        bool clue=cache.Clue.Length>10 && cache.holdSeconds>=2;
        bool pried=cache.Use(p);
        foreach(var _ in Wait(1.5f))yield return null;
        Check(clue && pried && cache.Found && Vector3.Distance(cache.stone.localPosition,rested)>.6f && cache.Spilled.Count==1 && !cache.Use(p) && cache.Spilled.Count==1,
            "a loose stone says what gives it away; worked free it slides aside and what lay behind it is there to take, once");
        foreach(var x in cache.Spilled)if(x)Object.Destroy(x.gameObject);
        Object.Destroy(cache.gameObject);
        yield return null;

        // --- Shrines ---------------------------------------------------------------------------------------
        var place=arena+Vector3.forward*2;
        var mend=DungeonFixtures.Altar(null,"t.mend",place,Quaternion.Euler(0,180,0),ShrineKind.Mending,0,1);
        yield return null;
        hp.ConfigureState(900,300,false);
        string words=mend.Clue;
        bool knelt=mend.Use(p);
        Check(words.Contains("closes wounds") && words.Contains("whole") && knelt && hp.CurrentHealth==750 && mend.Outcome==1 && mend.Spent && !mend.Use(p) && hp.CurrentHealth==750,
            "a whole shrine of mending says what it does, gives back half of full health (300 to 750) and then falls silent");
        Object.Destroy(mend.gameObject);
        var cruel=DungeonFixtures.Altar(null,"t.cruel",place,Quaternion.Euler(0,180,0),ShrineKind.Mending,1,1);
        yield return null;
        hp.ConfigureState(900,500,false);
        string warning=cruel.Clue;
        cruel.Use(p);
        int bled=hp.CurrentHealth;
        Object.Destroy(cruel.gameObject);
        var last=DungeonFixtures.Altar(null,"t.last",place,Quaternion.Euler(0,180,0),ShrineKind.Mending,1,1);
        yield return null;
        hp.ConfigureState(900,1,false);
        last.Use(p);
        Check(warning.Contains("split") && bled==400 && last.Outcome==-1 && hp.CurrentHealth==1 && !hp.IsDead,
            "a split and stained shrine warns in words; when it takes, it takes a fifth of what the kneeler has (500 to 400) and never the last point");
        Object.Destroy(last.gameObject);
        hp.ConfigureState(900,900,false);
        var vigour=DungeonFixtures.Altar(null,"t.vigour",place,Quaternion.Euler(0,180,0),ShrineKind.Vigour,0,1);
        yield return null;
        c.SpendStamina(40);c.SpendMana(20);
        float tired=c.Stamina,drained=c.Mana;
        vigour.Use(p);
        Check(tired<c.MaxStamina && drained<c.MaxMana && c.Stamina==c.MaxStamina && c.Mana==c.MaxMana,$"a shrine of vigour restores stamina ({tired:F0} to {c.Stamina:F0}) and mana ({drained:F0} to {c.Mana:F0})");
        Object.Destroy(vigour.gameObject);
        var fortune=DungeonFixtures.Altar(null,"t.fortune",place,Quaternion.Euler(0,180,0),ShrineKind.Fortune,0,1);
        fortune.gift=spoils[3];
        yield return null;
        fortune.Use(p);
        yield return null;
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Fix_Shrine",place+Vector3.up*.8f,150,2.6f);
        bool gave=fortune.Given && fortune.Given.definition==spoils[3] && !fortune.Given.Claimed;
        var a=DungeonFixtures.Altar(null,"t.a",place+Vector3.right*4,Quaternion.identity,ShrineKind.Mending,.5f,77);
        var b=DungeonFixtures.Altar(null,"t.b",place+Vector3.right*4,Quaternion.identity,ShrineKind.Mending,.5f,77);
        yield return null;
        PlacePlayer(place+Vector3.right*4+Vector3.forward*1.5f);
        a.Use(p);b.Use(p);
        Check(gave && a.Outcome!=0 && a.Outcome==b.Outcome,"a shrine of fortune gives up a real item; a risky shrine's answer is fixed by the expedition's seed, not by when it is asked");
        // What they leave on whoever they catch.
        StatusTuning.Live.enabled=true;
        hp.ConfigureState(900,900,false);
        var mark=arena+new Vector3(-14,0,8);
        var curse=DungeonFixtures.Rune(null,"t.curse",mark);curse.warn=.2f;
        PlacePlayer(mark);
        foreach(var _ in Wait(1))yield return null;
        var carried=StatusBearer.Of(p);
        bool cursed=curse.Bursts==1 && carried.Has(StatusKind.Cursed);
        Object.Destroy(curse.gameObject);
        var edge=DungeonFixtures.Blade(null,"t.edge",mark+Vector3.right*8,Quaternion.identity);
        PlacePlayer(mark+Vector3.right*8);
        foreach(var _ in Wait(3.4f))yield return null;
        bool bleeds=edge.Cuts>=1 && carried.Has(StatusKind.Bleeding);
        Object.Destroy(edge.gameObject);
        carried.Cleanse();
        Check(cursed && bleeds,"with statuses on, a rune's burst leaves a curse and a blade's cut leaves a bleed");
    }
}
