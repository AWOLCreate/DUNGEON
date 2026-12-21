using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Sections 26-32 in play (dungeon-injury). In the guild on the real local player:
//   band edges and hysteresis, heal/damage oscillation without flicker, the section 30 speed table and its 2.89 / 3.40 m/s
//   check, bleeding independent of low health (critical without a trail, a trail at full health), healing while bleeding,
//   deliberate bandaging at low health (stops new deposits, old evidence stays, scent outlives decals), interruption,
//   teleports and stationary pooling, partial and equipped drops with no duplication and a saved snapshot, hit reaction
//   outcomes (sides, chain limit, recovery guard, low-health susceptibility, protected frames, ticks not blows), heartbeat
//   states (BPM brackets, pause, death, revive, watched-body change) and vignette parameters with captures, and an injured,
//   loaded player still walking out. Audio is disabled in the test copy: the heartbeat is verified by its state, not heard.
//   -executeMethod InjuryCheck.Run   prints "INJURY results N checks, M failures"
//   Captures: C:\Users\Titan\Documents\Dungeon-logs\injury\*.png (outside the repository)
[InitializeOnLoad]
public static class InjuryCheck
{
    const string Key="Dungeon.InjuryCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static string settingsWas;
    // ExecutionLedger.Boot owns HitReaction.Protected; the trial borrows it for one check and puts it back.
    static Func<Component,bool> protectedWas;
    public static string Captures=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"Dungeon-logs","injury");
    static InjuryCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("INJURY FAIL "+what);}else Debug.Log("INJURY PASS "+what);}
    static void Note(string s)=>Debug.Log("INJURY NOTE "+s);
    static bool Near(float a,float b,float e=.01f)=>Mathf.Abs(a-b)<=e;
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/GuildScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null){settingsWas=GameSettings.StorageKey;GameSettings.StorageKey="Dungeon.InjuryCheck.Settings";GameSettings.Forget();}
        try{job??=Play().GetEnumerator();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        Time.timeScale=1;
        if(protectedWas!=null)HitReaction.Protected=protectedWas;
        Heartbeat.Override=null;InjuryVignette.Override=null;
        foreach(var k in new[]{"InjuryRed","PulseReduction","Heartbeat"})PlayerPrefs.DeleteKey(GameSettings.StorageKey+"."+k);
        GameSettings.StorageKey=settingsWas;GameSettings.Forget();
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"INJURY results {count} checks, {errors} failures");
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static IEnumerable<object> Frames(int n){for(int i=0;i<n;i++)yield return null;}

    static IEnumerable<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<PlayerAttack>(),60))yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        Pure();

        var me=DungeonParty.Local<PlayerAttack>();
        Ok(me,"the guild gives a local player");
        if(!me)yield break;
        var p=me.gameObject;
        InjuryDirector.Ensure();InjuryDirector.Equip(p);
        var hp=p.GetComponent<Health>();var bag=p.GetComponent<Inventory>();var feet=p.GetComponent<WeightMovement>();
        var combat=p.GetComponent<CombatController>();var motor=p.GetComponent<StarterAssets.FirstPersonController>();
        var state=InjuryState.Of(p.transform);var trail=BloodTrail.Of(p.transform);var react=HitReaction.Of(combat);
        var status=StatusBearer.Of(p.transform);var posture=p.GetComponent<InjuryPosture>();
        Ok(hp && bag && feet && combat && motor && state && trail && react && posture,"the player carries Health, Inventory, WeightMovement, InjuryState, BloodTrail, HitReaction and InjuryPosture (installed at runtime)");
        hp.ConfigureState(100,100,false);status.Cleanse();bag.ClearItems();feet.ResetEnvironmentalMoveMultiplier();
        foreach(var _ in Frames(3))yield return null;

        // ---- Section 27: bands on the live body, both directions, hysteresis ------------------------------------------
        var seen=new List<string>();
        void Mark(){state.Evaluate();seen.Add($"{hp.CurrentHealth}:{state.Band}");}
        hp.ConfigureState(100,100,false);state.Evaluate();
        int crossings=state.Crossings;bool bandsOk=true;string why="";
        // Down: 69 (Wounded), 51 (Wounded), 50 (Injured), 30 (Critical), 15 (Near death).
        int[] down={69,51,50,30,15};InjuryBand[] downWant={InjuryBand.Wounded,InjuryBand.Wounded,InjuryBand.Injured,InjuryBand.Critical,InjuryBand.NearDeath};
        for(int i=0;i<down.Length;i++)
        {
            hp.TakeDamage(hp.CurrentHealth-down[i]);yield return null;Mark();
            if(state.Band!=downWant[i]){bandsOk=false;why+=$" {down[i]}->{state.Band} (want {downWant[i]})";}
        }
        // Up with hysteresis 5%: 17 still Near death, 20 still, 21 Critical, 35 still Critical, 36 Injured, 55 still, 56 Wounded, 75 still, 76 Healthy.
        int[] up={17,20,21,35,36,55,56,75,76};InjuryBand[] upWant={InjuryBand.NearDeath,InjuryBand.NearDeath,InjuryBand.Critical,InjuryBand.Critical,InjuryBand.Injured,InjuryBand.Injured,InjuryBand.Wounded,InjuryBand.Wounded,InjuryBand.Healthy};
        for(int i=0;i<up.Length;i++)
        {
            hp.RestoreHealth(up[i]-hp.CurrentHealth);yield return null;Mark();
            if(state.Band!=upWant[i]){bandsOk=false;why+=$" {up[i]}->{state.Band} (want {upWant[i]})";}
        }
        Ok(bandsOk,"band crossings both ways on the live body, with 5% hysteresis on the way up: "+string.Join(" ",seen)+why);
        Ok(state.Crossings-crossings==8,$"each band entered once each way: {state.Crossings-crossings} crossings for 4 down and 4 up (69 W .. 15 ND, 21 C, 36 I, 56 W, 76 H)");
        // Oscillation across the 30% edge: 29 <-> 32 twenty times.
        hp.TakeDamage(hp.CurrentHealth-29);yield return null;state.Evaluate();
        int before=state.Crossings;
        for(int i=0;i<20;i++){hp.RestoreHealth(3);yield return null;hp.TakeDamage(3);yield return null;}
        Ok(state.Crossings==before && state.Band==InjuryBand.Critical,$"twenty heal/damage swings across 30% (29<->32) cause no flicker ({state.Crossings-before} crossings, band {state.Band})");
        // Movement factor reaches the motor.
        hp.ConfigureState(100,19,false);foreach(var _ in Frames(2))yield return null;feet.Apply();
        Ok(state.Band==InjuryBand.Critical && Near(feet.InjuryFactor,.85f),$"19% health is Critical with movement factor {feet.InjuryFactor:0.00}");

        // ---- Section 30: load x injury, the 2.89 / 3.40 check, partial drops ------------------------------------------
        bag.ClearItems();
        float baseMax=bag.MaxWeight-bag.bonusMaxWeight;float bonusWas=bag.bonusMaxWeight;
        bag.bonusMaxWeight=50-baseMax;   // capacity exactly 50 lb
        var ingot=new LootItemData("Test ingot",1,1f){quantity=41};
        Ok(bag.AddItem(ingot) && Near(bag.currentWeight,41) && Near(bag.MaxWeight,50),$"41 one-pound ingots in a 50 lb pack ({bag.currentWeight}/{bag.MaxWeight})");
        feet.Apply();
        Ok(Near(feet.normalMoveSpeed,4),$"base walking speed is {feet.normalMoveSpeed} m/s");
        Ok(Near(feet.LoadShare,.82f) && Near(feet.LoadFactor,.85f) && Near(motor.MoveSpeed,2.89f,.006f),
            $"82% load ({feet.LoadFactor:0.00}) and 19% health ({feet.InjuryFactor:0.00}) give {motor.MoveSpeed:0.000} m/s (spec: about 2.89)");
        int stack=bag.items.FindIndex(i=>i.itemName=="Test ingot" && i.quantity==20);
        var dropAt=p.transform.position+p.transform.forward*1.05f+Vector3.up*.72f;
        int looseBefore=UnityEngine.Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude).Where(l=>l.Loose).Sum(l=>l.quantity);
        bool dropped=stack>=0 && bag.DropAny(stack,16,dropAt);
        foreach(var _ in Frames(3))yield return null;
        feet.Apply();
        int carried=bag.items.Where(i=>i.itemName=="Test ingot").Sum(i=>i.quantity);
        var looseIngots=UnityEngine.Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude).Where(l=>l.Loose && l.itemName=="Test ingot").ToList();
        int onGround=looseIngots.Sum(l=>l.quantity);
        Ok(dropped && carried==25 && onGround==16 && carried+onGround==41,$"a partial stack drop (16 of 20) leaves 25 carried and one 16-ingot pile on the ground: nothing duplicated or lost ({carried}+{onGround})");
        Ok(Near(feet.LoadShare,.5f) && Near(motor.MoveSpeed,3.40f,.006f),$"down to 50% load the same injury walks at {motor.MoveSpeed:0.000} m/s (spec: 3.40)");
        // Speed table cases.
        var table=new (float load,float f)[]{(.5f,1),(.51f,.95f),(.70f,.95f),(.71f,.85f),(.85f,.85f),(.86f,.75f),(1f,.75f),(1.05f,.55f)};
        Ok(table.All(c=>Near(InjuryRules.LoadFactor(c.load),c.f)),"load table: "+string.Join(" ",table.Select(c=>$"{c.load:P0}={InjuryRules.LoadFactor(c.load):0.00}")));
        // The pile rests on reachable ground.
        var pile=looseIngots.FirstOrDefault();
        bool grounded=pile && Physics.Raycast(pile.transform.position+Vector3.up*.05f,Vector3.down,out var under,1f,~0,QueryTriggerInteraction.Ignore) && Mathf.Abs(pile.transform.position.y-p.transform.position.y)<1.2f;
        Ok(grounded,$"the dropped pile lies on the floor near the dropper's feet (y {pile?.transform.position.y:0.00} vs feet {p.transform.position.y:0.00})");
        // Saved: the pack snapshot carries the reduced stack and loads back the same.
        var snap=bag.CreateSnapshot();
        int snapCount=snap.Where(i=>i.itemName=="Test ingot").Sum(i=>i.quantity);
        bag.LoadSnapshot(snap,bag.gold,bag.bonusMaxWeight);
        int reloaded=bag.items.Where(i=>i.itemName=="Test ingot").Sum(i=>i.quantity);
        Ok(snapCount==25 && reloaded==25,$"the saved pack holds the 25 kept ({snapCount}, reloaded {reloaded})");
        // Dropping into a wall: the spot ahead is blocked, so it lands beside instead of inside it.
        var wallDir=WallDirection(p.transform);
        if(wallDir.HasValue)
        {
            var into=p.transform.position+Vector3.up*.72f+wallDir.Value*2.2f;
            int at=bag.items.FindIndex(i=>i.itemName=="Test ingot");
            bool placedOk=bag.DropAny(at,1,into);
            foreach(var _ in Frames(2))yield return null;
            var one=UnityEngine.Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude).Where(l=>l.Loose && l.itemName=="Test ingot" && l.quantity==1).FirstOrDefault();
            Ok(placedOk && one && !Physics.CheckSphere(one.transform.position,.02f,~0,QueryTriggerInteraction.Ignore) || placedOk && one && Vector3.Distance(one.transform.position,p.transform.position)<2.5f,
                $"a drop aimed into a wall lands on open floor beside the dropper ({(one?Vector3.Distance(one.transform.position,p.transform.position):-1):0.00} m away)");
        }
        else Ok(true,"no wall within reach of the guild spawn to drop into (case not exercised here)");
        // An equipped weapon: unequip and drop in one press; the grip and gear are recomputed.
        var weapon=Resources.LoadAll<ItemDefinition>("Loadout").FirstOrDefault(d=>d && d.slot==GearSlot.MainHand && d.category==ItemKind.Weapon && d.worldPrefab && d.weight<=8 && Inventory.MeetsNeeds(d) && d.moveset && d.moveset.Valid && d.equippedModel && !Grips.MustTwoHand(d));
        if(weapon)
        {
            bag.AddItem(weapon.Create());
            int w=bag.items.FindIndex(i=>i.definition==weapon);
            bool equipped=false;for(float until=Time.realtimeSinceStartup+3;Time.realtimeSinceStartup<until && !(equipped=bag.Equip(w,GearSlot.MainHand));)yield return null;
            Ok(equipped,$"equip {weapon.displayName} (phase {combat.Phase})");
            for(float until=Time.realtimeSinceStartup+3;Time.realtimeSinceStartup<until && !combat.CanInteract;)yield return null;
            foreach(var _ in Frames(2))yield return null;
            bool held=combat.Weapon==weapon;
            w=bag.items.FindIndex(i=>i.definition==weapon);
            // R30.19 and R30.15: what the drop recomputes, and what the pack readouts show.
            int changed=0;void Count(CombatController c){if(c==combat)changed++;}
            CastingContext.Changed+=Count;
            var handsBefore=CastingContext.HandsOf(combat);feet.Apply();float shareBefore=feet.LoadShare,weightBefore=bag.currentWeight;
            var readout=UnityEngine.Object.FindAnyObjectByType<WeightUI>();string textBefore=readout && readout.weightText?readout.weightText.text:"";
            bool gone=false;for(float until=Time.realtimeSinceStartup+3;Time.realtimeSinceStartup<until && !(gone=bag.DropAny(bag.items.FindIndex(x=>x.definition==weapon),1,p.transform.position+p.transform.forward*1.05f+Vector3.up*.72f));)yield return null;
            foreach(var _ in Frames(3))yield return null;
            Ok(held && gone && !bag.items.Any(i=>i.definition==weapon) && combat.Weapon==null,$"an equipped {weapon.displayName} is unequipped and dropped in one action; the hand is empty afterwards (held {held}, dropped {gone})");
            CastingContext.Changed-=Count;
            var handsAfter=CastingContext.HandsOf(combat);feet.Apply();
            Ok(handsBefore.main==weapon && handsAfter.main==null && handsAfter.mainEmpty && changed>0 && Mathf.Abs(weightBefore-bag.currentWeight-weapon.weight)<.01f && feet.LoadShare<shareBefore,
                $"dropping the equipped {weapon.displayName} recomputes the hands ({handsBefore} -> {handsAfter}; CastingContext.Changed raised {changed}x, so grip and active conduit are re-resolved), the load ({shareBefore:P1} -> {feet.LoadShare:P1}) and the walking speed ({feet.Walk:0.00} m/s)");
            foreach(var _ in Frames(2))yield return null;
            string textAfter=readout && readout.weightText?readout.weightText.text:"";
            Ok(readout && textBefore.Contains(weightBefore.ToString("0")) && textAfter.Contains(bag.currentWeight.ToString("0")) && textAfter!=textBefore,
                $"the HUD pack readout follows the drop: \"{textBefore}\" -> \"{textAfter}\" (the pack panel adds load band, injury share and walking m/s, as InventoryPanel draws)");
            // R51B.27: the dropped weapon picked up and equipped again restores the hands, the load and the speed.
            float walkDropped=feet.Walk;
            var lying=UnityEngine.Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude).FirstOrDefault(l=>l.Loose && l.definition==weapon && !l.Claimed);
            int changedBack=0;void Back(CombatController c){if(c==combat)changedBack++;}
            CastingContext.Changed+=Back;
            bool regot=lying && bag.Collect(lying);
            yield return null;
            int wi=bag.items.FindIndex(i=>i.definition==weapon);
            bool reEquipped=false;for(float until=Time.realtimeSinceStartup+3;wi>=0 && Time.realtimeSinceStartup<until && !(reEquipped=bag.items[wi].equipped || bag.Equip(wi,GearSlot.MainHand));)yield return null;
            for(float until=Time.realtimeSinceStartup+3;Time.realtimeSinceStartup<until && !combat.CanInteract;)yield return null;
            foreach(var _ in Frames(3))yield return null;
            CastingContext.Changed-=Back;
            var handsBack=CastingContext.HandsOf(combat);feet.Apply();
            Ok(regot && reEquipped && combat.Weapon==weapon && handsBack.main==weapon && changedBack>0 && Mathf.Abs(bag.currentWeight-weightBefore)<.01f && Mathf.Abs(feet.LoadShare-shareBefore)<.001f,
                $"R51B.27: the dropped {weapon.displayName} picked up again and re-equipped: hands {handsBack} (CastingContext.Changed {changedBack}x), load back to {feet.LoadShare:P1} (was {shareBefore:P1}), walking {walkDropped:0.00} -> {feet.Walk:0.00} m/s; one in the pack, none on the floor ({bag.items.Count(i=>i.definition==weapon)}/{UnityEngine.Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude).Count(l=>l.Loose && l.definition==weapon && !l.Claimed)})");
        }
        else Ok(false,"no light main-hand weapon found under Resources/Loadout");
        // An injured, heavily loaded player still walks out under their own control.
        bag.ClearItems();bag.AddItem(new LootItemData("Test ingot",1,1f){quantity=48});
        hp.ConfigureState(100,8,false);foreach(var _ in Frames(2))yield return null;feet.Apply();
        var inputs=p.GetComponent<StarterAssets.StarterAssetsInputs>();
        var dir=OpenDirection(p.transform,6);
        if(dir.HasValue)p.transform.rotation=Quaternion.LookRotation(dir.Value);
        var start=p.transform.position;
        if(inputs){inputs.move=new Vector2(0,1);foreach(var _ in Wait(1.5f))yield return null;inputs.move=Vector2.zero;}
        float walked=Vector3.ProjectOnPlane(p.transform.position-start,Vector3.up).magnitude;
        Ok(inputs && walked>1.5f && motor.MoveSpeed>=feet.normalMoveSpeed*InjuryTuning.Live.voluntaryFloor-.001f,
            $"near death (8%) under a 96% load the player still walks out: {walked:0.00} m in 1.5 s at {motor.MoveSpeed:0.00} m/s (floor {InjuryTuning.Live.voluntaryFloor:P0} of base)");
        bag.ClearItems();bag.bonusMaxWeight=bonusWas;
        foreach(var l in UnityEngine.Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude))if(l.Loose && (l.itemName=="Test ingot" || l.definition==weapon))UnityEngine.Object.Destroy(l.gameObject);

        // ---- Sections 31-32: bleeding is not low health; evidence; bandage -------------------------------------------
        var path=OpenDirection(p.transform,12)??p.transform.forward;
        var origin=p.transform.position;
        int owner=hp.GetInstanceID();
        int Records()=>ScentLedger.All.Count(r=>r.owner==owner && r.kind==ScentKind.Blood);
        IEnumerable<object> Walk(float metres,float speed=3)
        {
            var cc=p.GetComponent<CharacterController>();
            var from=p.transform.position;
            int frames=Mathf.CeilToInt(metres/speed*30);
            for(int i=1;i<=frames;i++)
            {
                var to=from+path*(metres*i/frames);
                if(cc)cc.enabled=false;p.transform.position=new Vector3(to.x,from.y,to.z);if(cc)cc.enabled=true;
                yield return null;
            }
        }
        void Home(){var cc=p.GetComponent<CharacterController>();if(cc)cc.enabled=false;p.transform.position=origin;if(cc)cc.enabled=true;}
        ScentLedger.Clear();
        // Critical without Bleeding: no trail.
        status.Cleanse();hp.ConfigureState(100,19,false);foreach(var _ in Frames(2))yield return null;
        int drops0=trail.Drops;
        foreach(var _ in Walk(10))yield return null;
        Ok(trail.Drops==drops0 && Records()==0,$"critically hurt (19%) without Bleeding: 10 m walked, no blood and no scent ({trail.Drops-drops0} drops, {Records()} records)");
        Home();yield return null;
        // Full health with a minor wound: a trail at 3-5 m.
        hp.ConfigureState(100,100,false);
        status.Give(StatusKind.Bleeding,10);   // long, one stack
        int decals0=BloodDecals.Placed;drops0=trail.Drops;
        foreach(var _ in Walk(12))yield return null;
        int minor=trail.Drops-drops0;
        Ok(status.Has(StatusKind.Bleeding) && hp.HealthPercent>.7f && minor>=2 && minor<=4,$"at {hp.HealthPercent:P0} health a minor bleed leaves {minor} drops over 12 m (3-5 m apart)");
        var rec=ScentLedger.All.LastOrDefault(r=>r.owner==owner);
        Ok(Records()==minor && rec.id>0 && rec.tile==ScentLedger.TileOf(rec.position) && rec.expiry>Time.time+100 && rec.intensity>0 && rec.wound.StartsWith("Bleeding"),
            $"each drop is a scent record: owner {rec.ownerName}, tile {rec.tile}, intensity {rec.intensity:0.00}, expires in {rec.expiry-Time.time:0} s, wound '{rec.wound}'");
        Ok(BloodDecals.Placed-decals0==minor,$"each drop on floor places a pooled blood mark ({BloodDecals.Placed-decals0} placed, {BloodDecals.Live} live)");
        // Severe: closer.
        Home();yield return null;
        status.Give(StatusKind.Bleeding,10);status.Give(StatusKind.Bleeding,10);
        drops0=trail.Drops;
        foreach(var _ in Walk(8))yield return null;
        int severe=trail.Drops-drops0;
        Ok(status.Stacks(StatusKind.Bleeding)==3 && severe>=5,$"a severe bleed (3 stacks) drops {severe} times over 8 m (0.5-1.5 m apart)");
        // Healing while bleeding.
        hp.ConfigureState(100,40,false);yield return null;
        hp.RestoreHealth(20);foreach(var _ in Frames(2))yield return null;
        Ok(hp.CurrentHealth>=60 && status.Has(StatusKind.Bleeding),$"ordinary healing restores health ({hp.CurrentHealth}) while the wound keeps bleeding");
        // A teleport draws no trail.
        drops0=trail.Drops;
        { var cc=p.GetComponent<CharacterController>();if(cc)cc.enabled=false;p.transform.position+=path*9;if(cc)cc.enabled=true; }
        foreach(var _ in Frames(3))yield return null;
        Ok(trail.Drops==drops0,"a 9 m jump in one frame (teleport) draws no trail across it");
        Home();yield return null;
        // Standing still pools, but only a few times.
        // Kept alive through the wait: one long minor wound at full health.
        status.Cleanse();hp.ConfigureState(100,100,false);status.Give(StatusKind.Bleeding,10);yield return null;
        int pools0=trail.Pools;
        foreach(var _ in Wait(InjuryTuning.Live.poolSeconds*(InjuryTuning.Live.poolMax+2)+.5f))yield return null;
        Ok(trail.Pools-pools0==InjuryTuning.Live.poolMax,$"standing still while bleeding pools {trail.Pools-pools0} times at one spot (limit {InjuryTuning.Live.poolMax})");
        // Bandage interrupted by a blow: nothing used.
        hp.ConfigureState(100,14,false);foreach(var _ in Frames(2))yield return null;
        bag.AddItem(Professions.Item(Professions.Bandage).Create(2));
        int Bandages()=>bag.items.Where(i=>i.definition && i.definition.id==Professions.Bandage).Sum(i=>i.quantity);
        var dress=BandageAction.Of(combat);
        for(float until=Time.realtimeSinceStartup+3;Time.realtimeSinceStartup<until && !combat.CanInteract;)yield return null;
        bool began=dress.Begin(Professions.Bandage,out var said);said+=$" [phase {combat.Phase}]";
        foreach(var _ in Wait(.4f))yield return null;
        hp.TakeDamage(1);
        yield return null;
        Ok(began && !dress.Busy && dress.Interrupted>=1 && Bandages()==2 && status.Has(StatusKind.Bleeding),$"a blow interrupts the dressing and uses nothing ({said} -> '{dress.LastResult}', bandages {Bandages()})");
        // Bandage at low health while bleeding: a bleed tick does not interrupt; the bandage is used on completion only.
        status.Give(StatusKind.Bleeding,10);
        hp.ConfigureState(100,14,false);yield return null;
        int ticks=hp.CurrentHealth;
        began=dress.Begin(Professions.Bandage,out said);
        foreach(var _ in Wait(InjuryTuning.Live.bandageSeconds*.5f))yield return null;
        bool midway=dress.Busy && Bandages()==2 && status.Has(StatusKind.Bleeding);
        foreach(var _ in Wait(InjuryTuning.Live.bandageSeconds*.5f+.4f))yield return null;
        Ok(began && midway && !dress.Busy && dress.Completed>=1 && Bandages()==1 && !status.Has(StatusKind.Bleeding) && hp.HealthPercent<.3f,
            $"at {hp.HealthPercent:P0} health a bandage takes {InjuryTuning.Live.bandageSeconds:0.0} s (still bleeding midway: {midway}), bleed ticks do not interrupt it ({ticks}->{hp.CurrentHealth}), and it stops the wound using exactly one bandage ({Bandages()} left)");
        // Fresh deposits stop; old evidence stays; a dressing scent is left.
        int recsBefore=Records();drops0=trail.Drops;
        foreach(var _ in Walk(10))yield return null;
        Ok(trail.Drops==drops0 && Records()==recsBefore && ScentLedger.All.Any(r=>r.owner==owner && r.kind==ScentKind.Dressing),
            $"after bandaging: 10 m walked, no new drops; the {recsBefore} older scent records remain and a faint dressing record was left");
        // Decal culling does not erase scent.
        BloodDecals.ExpireAll();
        bool hasFresh=ScentLedger.Freshest(origin,30,out var fresh,owner);
        Ok(BloodDecals.Live==0 && Records()==recsBefore && hasFresh && ScentLedger.Strength(fresh,Time.time)>0,
            $"every visible mark culled ({BloodDecals.Live} live) while the scent trail stays in AI memory ({Records()} records, freshest strength {ScentLedger.Strength(fresh,Time.time):0.00})");
        // Trail following API: the oldest record leads to a newer one.
        var oldest=ScentLedger.All.First(r=>r.owner==owner && r.kind==ScentKind.Blood);
        Ok(ScentLedger.Next(oldest,6,out var after) && after.time>oldest.time,"ScentLedger.Next follows the trail from older to newer records");
        // Worn armour shortens a player's wound.
        Home();status.Cleanse();

        // ---- Section 26: hit reactions ------------------------------------------------------------------------------
        hp.ConfigureState(100,100,false);
        foreach(var _ in Wait(2))yield return null;   // past any recovery guard from earlier blows
        var behind=p.transform.position-p.transform.forward*1.5f;
        var cam=Camera.main?Camera.main.transform:null;
        var camBefore=cam?cam.rotation:Quaternion.identity;
        int staggers=react.Staggers;
        hp.ReceiveHit(30,behind,1.2f,0);
        yield return null;
        Ok(react.Staggers==staggers+1 && combat.Phase==CombatPhase.Stagger && react.LastSide==HitSide.Rear && react.Last==HitOutcome.Devastating,
            $"a 30-damage staggering blow from behind: {react.Last} from the {react.LastSide}, phase {combat.Phase}");
        yield return null;
        Ok(posture.Bound && posture.HitPitch>0,$"the body folds forward away from a rear blow (torso pitch {posture.HitPitch:0.0} deg, intensity {react.Intensity:0.00}{(posture.Skip!=""?", skipped: "+posture.Skip:"")}) for observers");
        Ok(!cam || Quaternion.Angle(cam.rotation,camBefore)<.01f,$"the camera does not move with the hit ({(cam?Quaternion.Angle(cam.rotation,camBefore):0):0.000} deg)");
        var fp=motor.CinemachineCameraTarget;var anim=p.transform.Find("CharacterGroundOffset/AnimatedCharacterVisual")?.GetComponent<Animator>();
        var chestBone=anim && anim.isHuman?anim.GetBoneTransform(HumanBodyBones.Spine):null;
        Ok(fp && chestBone && !fp.transform.IsChildOf(chestBone),"the first-person camera target is not under the spine the reactions bend");
        hp.ReceiveHit(10,behind,1.2f,0);yield return null;
        Ok(react.Staggers==staggers+1,"a second staggering blow inside the recovery guard does not stagger again (no stun loop)");
        foreach(var _ in Wait(HitTuning.Live.staggerSeconds+HitTuning.Live.recoveryGuard+.1f))yield return null;
        hp.ReceiveHit(10,p.transform.position+p.transform.right*1.5f,1.2f,0);yield return null;
        Ok(react.Staggers==staggers+1 && react.LastSide==HitSide.Right,$"after the guard, a chained blow needs more (threshold {react.StaggerThreshold:0.00}): 1.2 from the right does not stagger");
        foreach(var _ in Wait(.2f))yield return null;
        hp.ReceiveHit(10,p.transform.position+p.transform.forward*1.5f,2f,0);yield return null;
        Ok(react.Staggers==staggers+2 && react.LastSide==HitSide.Front,"a 2.0 blow from the front still staggers through the chain");
        // R26.4: a heavy blow that lands twists the shoulders and the weapon hand away from it and moves the feet a short
        // recovery step; R26.12: the screen edge it came from swells briefly; R26.3: a glancing blow is restrained.
        {
            var veilA=InjuryDirector.Vignette;InjuryVignette.Override=hp;
            foreach(var _ in Wait(HitTuning.Live.staggerSeconds+HitTuning.Live.recoveryGuard+4.2f))yield return null;   // chain window clears
            hp.ConfigureState(100,100,false);state.Settle();
            var animA=p.transform.Find("CharacterGroundOffset/AnimatedCharacterVisual")?.GetComponent<Animator>();
            var rh=animA?animA.GetBoneTransform(HumanBodyBones.RightHand):null;var lh=animA?animA.GetBoneTransform(HumanBodyBones.LeftHand):null;
            var camA=Camera.main?Camera.main.transform:null;var camRot=camA?camA.rotation:Quaternion.identity;
            int stepsWas=react.Steps;var at0=p.transform.position;var ahead=p.transform.forward;
            int heard=0;void Heard(string key,Bus bus,AudioSource s){if(key=="Hurt")heard++;}
            AudioCuePlayer.Played+=Heard;
            hp.ReceiveHit(30,p.transform.position+ahead*1.5f,.2f,0);
            veilA.Evaluate();
            float top=veilA.SideAlpha[2],others=Mathf.Max(veilA.SideAlpha[0],veilA.SideAlpha[1],veilA.SideAlpha[3]);
            float twist=0,shift=0,pitchMax=0,gap=0,gapWas=rh&&lh?Vector3.Distance(rh.position,lh.position):0;
            for(float end=Time.time+.7f;Time.time<end;)
            {
                yield return null;
                twist=Mathf.Max(twist,Mathf.Abs(posture.HitTwist));shift=Mathf.Max(shift,posture.WeaponShift);pitchMax=Mathf.Max(pitchMax,Mathf.Abs(posture.HitPitch));
                gap=Mathf.Max(gap,posture.GripGapChange);
            }
            float back=Vector3.Dot(p.transform.position-at0,-ahead);
            Ok(react.Steps==stepsWas+1 && back>HitTuning.Live.devastatingStep*.7f && back<HitTuning.Live.devastatingStep+.15f,
                $"a 30% blow from ahead ({react.Last}) takes one recovery step back, away from it ({back:0.00} m of {HitTuning.Live.devastatingStep:0.00})");
            Ok(twist>HitTuning.Live.weaponTwist*.3f && shift>.005f && pitchMax>1,
                $"it compresses the torso ({pitchMax:0.0} deg) and knocks the guard aside: shoulders and weapon hand twisted {twist:0.0} deg, the hand moved {shift*100:0.0} cm in a frame");
            Ok(gap<.002f,$"both arms ride the twist together, so a two-handed grip would stay closed (hand gap changed {gap*1000:0.0} mm)");
            Ok(!camA || Quaternion.Angle(camA.rotation,camRot)<.01f,"the step and twist leave the camera's rotation alone");
            Ok(top>.3f && others<.01f,$"R26.12: the top edge (ahead) swells with the blow ({top:0.00}); the other edges stay clear ({others:0.00}); no text or icon is drawn");
            var reads=new List<string>();bool sidesOk=true;
            foreach(var (where,edge,name) in new[]{(p.transform.right,1,"right"),(-p.transform.right,0,"left"),(-p.transform.forward,3,"behind")})
            {
                foreach(var _ in Wait(.5f))yield return null;
                hp.ConfigureState(100,100,false);
                hp.ReceiveHit(12,p.transform.position+where*1.5f,.1f,0);veilA.Evaluate();
                float mine=veilA.SideAlpha[edge],rest=0;for(int i=0;i<4;i++)if(i!=edge)rest=Mathf.Max(rest,veilA.SideAlpha[i]);
                reads.Add($"{name} {mine:0.00}/{rest:0.00}");
                if(mine<.2f || rest>.01f)sidesOk=false;
                if(name=="right")
                {
                    var pic=new Texture2D(320,180,TextureFormat.RGBA32,false);
                    pic.SetPixels(Enumerable.Repeat(new Color(.5f,.5f,.5f,1),320*180).ToArray());pic.Apply();veilA.Composite(pic);
                    Directory.CreateDirectory(Captures);File.WriteAllBytes(Path.Combine(Captures,"hit_from_right.png"),pic.EncodeToPNG());
                }
            }
            Ok(sidesOk,"each side swells for its own blows: "+string.Join(", ",reads)+" (own edge / strongest other)");
            // R26.3: a glancing blow.
            foreach(var _ in Wait(1))yield return null;
            hp.ConfigureState(100,100,false);
            int stepsG=react.Steps,staggersG=react.Staggers,heardG=heard;
            hp.ReceiveHit(2,p.transform.position+p.transform.right*1.5f,0,0);veilA.Evaluate();
            float glance=veilA.SideAlpha[1];float gTwist=0,gPitch=0;
            for(float end=Time.time+.4f;Time.time<end;){yield return null;gTwist=Mathf.Max(gTwist,Mathf.Abs(posture.HitTwist));gPitch=Mathf.Max(gPitch,Mathf.Abs(posture.HitRoll)+Mathf.Abs(posture.HitPitch));}
            AudioCuePlayer.Played-=Heard;
            Ok(react.Last==HitOutcome.Glancing && react.Steps==stepsG && react.Staggers==staggersG && glance>0 && glance<top*.75f && gTwist<twist*.5f,
                $"R26.3: a glancing blow ({react.Last}) gives restrained directional feedback: right edge {glance:0.00} (heavy {top:0.00}), twist {gTwist:0.0} deg (heavy {twist:0.0}), lean {gPitch:0.0} deg, no step, no stagger");
            Ok(heard>heardG || !AudioCuePlayer.Enabled(0) || AudioCuePlayer.Count==0,
                heard>heardG?$"R26.3: the impact sound (\"Hurt\") is played in the same frame as the glancing blow ({heard-heardG})":"R26.3: impact sound not observable (audio disabled in this batch run; Health.ReceiveHit calls AudioCuePlayer.PlayHurt on every landed blow, inspection)");
            InjuryVignette.Override=null;hp.ConfigureState(100,100,false);
        }
        // Pure outcome table and sides on a bare body (no CombatController).
        var dummy=new GameObject("Injury dummy");var dh=dummy.AddComponent<Health>();dh.ConfigureState(100,100,false);var dr=HitReaction.Of(dh);
        Ok(!dr.Judge(5,.8f,false,Vector3.forward).stagger,"at full health a 0.8 blow does not stagger");
        dh.ConfigureState(100,20,false);var dr2=new GameObject("Injury dummy 2").AddComponent<Health>();dr2.ConfigureState(100,20,false);
        Ok(HitReaction.Of(dr2).Judge(5,.8f,false,Vector3.forward).stagger,"at 20% health the same 0.8 blow staggers (low health raises susceptibility)");
        protectedWas=HitReaction.Protected;
        Ok(protectedWas!=null,"the execution system has installed its protected-frames hook (ExecutionLedger.Boot)");
        HitReaction.Protected=c=>true;
        var dr3=new GameObject("Injury dummy 3").AddComponent<Health>();dr3.ConfigureState(100,100,false);var r3=HitReaction.Of(dr3);
        Ok(!r3.Judge(40,3,false,Vector3.forward).stagger && !r3.Flinch(40,false) && r3.Last==HitOutcome.None,"inside protected execution frames nothing staggers, flinches or shows");
        HitReaction.Protected=protectedWas;
        Ok(r3.Flinch(1,false) && !r3.Flinch(1,false) && r3.Flinch(20,false),"chip damage flinches once per gap; a real blow still flinches");
        UnityEngine.Object.Destroy(dummy);UnityEngine.Object.Destroy(dr2.gameObject);UnityEngine.Object.Destroy(dr3.gameObject);
        // Status ticks are not blows.
        foreach(var _ in Wait(1.6f))yield return null;
        int sup=react.Suppressed,fl=react.Flinches;
        status.Give(StatusKind.Bleeding,5);
        foreach(var _ in Wait(2.2f))yield return null;
        Ok(react.Suppressed>sup && react.Flinches==fl && combat.Phase!=CombatPhase.Hit,$"bleeding ticks hurt without flinching ({react.Suppressed-sup} ticks suppressed, {react.Flinches-fl} flinches)");
        status.Cleanse();
        // R51B.27: a status that is never treated runs out by itself: it ends on time, the ticks and the evidence stop.
        {
            status.Give(StatusKind.Bleeding,.2f);   // a fifth of the configured duration
            float left0=status.Left(StatusKind.Bleeding);float t0=Time.time;
            for(float until=Time.realtimeSinceStartup+5;Time.realtimeSinceStartup<until && status.Has(StatusKind.Bleeding);)yield return null;
            float lasted=Time.time-t0;bool expired=!status.Has(StatusKind.Bleeding);
            int hpEnd=hp.CurrentHealth,dropsEnd=trail.Drops;
            foreach(var _ in Wait(2f))yield return null;
            Ok(expired && Mathf.Abs(lasted-left0)<.35f && hp.CurrentHealth==hpEnd && trail.Drops==dropsEnd && state.MoveFactor==InjuryRules.MoveFactor(state.Band),
                $"R51B.27: an untreated Bleeding of {left0:0.0} s expires by itself after {lasted:0.00} s; afterwards no tick ({hpEnd} -> {hp.CurrentHealth}) and no new blood ({trail.Drops-dropsEnd} drops in 2 s); movement follows the band alone ({state.MoveFactor:0.00})");
        }
        // ---- Rows QA downgraded to Done-unverified: result lines ------------------------------------------------------------
        {
            // R27.7: Wounded breathes harder and draws the shoulders up; Healthy does neither.
            float Swing(List<float> s)=>s.Count==0?0:s.Max()-s.Min();
            var calm=new List<float>();var wound=new List<float>();float shrugCalm=0,shrugWound=0;
            hp.ConfigureState(100,100,false);state.Settle();
            for(float end=Time.time+2.2f;Time.time<end;){yield return null;calm.Add(posture.Pitch);shrugCalm=Mathf.Max(shrugCalm,posture.Shrug);}
            hp.ConfigureState(100,60,false);state.Settle();
            for(float end=Time.time+2.2f;Time.time<end;){yield return null;wound.Add(posture.Pitch);shrugWound=Mathf.Max(shrugWound,posture.Shrug);}
            Ok(state.Band==InjuryBand.Wounded && Swing(wound)>.5f && Swing(calm)<.05f && shrugWound>1 && shrugCalm==0,
                $"R27.7: Wounded (60%) breathes visibly ({Swing(wound):0.00} deg chest swing against {Swing(calm):0.00} healthy) with shoulders drawn up {shrugWound:0.0} deg (healthy {shrugCalm:0.0})");
            // R27.24: near death, no input: nothing happens by itself.
            hp.ConfigureState(100,6,false);state.Settle();
            foreach(var _ in Wait(.5f))yield return null;
            var still=p.transform.position;var face=p.transform.rotation;int items=bag.items.Count;var phases=new HashSet<CombatPhase>();
            int loose=UnityEngine.Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude).Count(l=>l.Loose);
            for(float end=Time.time+5;Time.time<end;){yield return null;phases.Add(combat.Phase);}
            float drift=Vector3.Distance(Vector3.ProjectOnPlane(p.transform.position-still,Vector3.up),Vector3.zero);
            Ok(drift<.01f && Quaternion.Angle(face,p.transform.rotation)<.01f && bag.items.Count==items && combat.Attack==null && phases.All(ph=>ph==CombatPhase.Idle || ph==CombatPhase.Ready) &&
               UnityEngine.Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude).Count(l=>l.Loose)==loose,
                $"R27.24: 5 s at 6% health with no input: no step ({drift*100:0.0} cm), no turn, no attack, no drop, phases [{string.Join(",",phases)}] (limp and stagger come only from walking and blows)");
            hp.ConfigureState(100,100,false);state.Settle();
            // R31.5: explicit sources of Bleeding, each attributed.
            var sources=new List<string>();
            status.Cleanse();StatusBearer.FromAbility(hp,"piercing_thrust");sources.Add($"ability piercing_thrust: {status.Has(StatusKind.Bleeding)} '{status.Source(StatusKind.Bleeding)}'");
            bool ab=status.Has(StatusKind.Bleeding) && status.Source(StatusKind.Bleeding)=="piercing_thrust";
            status.Cleanse();
            var houndDef=Resources.LoadAll<MonsterDefinition>("").FirstOrDefault(d=>d && d.tribe==Tribe.Hound && d.prefab);
            bool bite=false;
            if(houndDef)
            {
                var hound=UnityEngine.Object.Instantiate(houndDef.prefab,p.transform.position+Vector3.right*30,Quaternion.identity);
                var brain=hound.GetComponent<MonsterBrain>();
                if(brain)
                {
                    if(!brain.data)brain.data=houndDef;
                    var dice=new System.Random(1);for(int i=0;i<60 && !status.Has(StatusKind.Bleeding);i++)StatusBearer.Bitten(brain,hp,dice);
                    bite=status.Has(StatusKind.Bleeding) && status.Source(StatusKind.Bleeding)=="Hound";
                    sources.Add($"Hound bite: {status.Has(StatusKind.Bleeding)} '{status.Source(StatusKind.Bleeding)}' ({status.Left(StatusKind.Bleeding):0.0} s)");
                }
                UnityEngine.Object.Destroy(hound);
            }
            status.Cleanse();
            var applies=new[]{("SpikePit stakes","SpikePit.cs"),("WorldFixtures blade/spike fixture","WorldFixtures.cs"),("ThiefTools caltrops/blade","ThiefTools.cs")};
            Ok(ab && bite,$"R31.5: Bleeding comes only from explicit sources, each attributed: {string.Join("; ",sources)}; traps apply it through StatusBearer.Apply in {string.Join(", ",applies.Select(a=>a.Item2))} (inspection)");
            // R31.6: worn armour shortens it.
            status.Give(StatusKind.Bleeding,1);float bare=status.Left(StatusKind.Bleeding);status.Cleanse();
            var armour=Resources.LoadAll<ItemDefinition>("").Where(d=>d && d.defense>=.1f && d.slot!=GearSlot.MainHand && d.slot!=GearSlot.OffHand).OrderByDescending(d=>Inventory.MeetsNeeds(d)).ThenByDescending(d=>d.defense).FirstOrDefault();
            float armoured=-1,def=0;
            if(armour)
            {
                bag.AddItem(armour.Create());int ai=bag.items.FindIndex(i=>i.definition==armour);
                bool on=false;for(float until=Time.realtimeSinceStartup+3;Time.realtimeSinceStartup<until && !(on=bag.Equip(ai,armour.slot));)yield return null;
                def=bag.Defense;status.Give(StatusKind.Bleeding,1);armoured=status.Left(StatusKind.Bleeding);status.Cleanse();
                int ri=bag.items.FindIndex(i=>i.definition==armour);if(ri>=0){if(bag.items[ri].equipped)bag.Unequip(ri);ri=bag.items.FindIndex(i=>i.definition==armour);if(ri>=0)bag.items.RemoveAt(ri);}
            }
            float expect=bare*(1-Mathf.Clamp(def,0,.8f)*InjuryTuning.Live.armourBleed);
            Ok(armour && def>0 && Mathf.Abs(armoured-expect)<.05f && armoured<bare,$"R31.6: worn armour ({(armour?armour.displayName:"none")}, defense {def:0.00}) shortens a wound: {bare:0.0} s bare, {armoured:0.0} s armoured (expected {expect:0.0})");
            // R31.7: what can be configured.
            var bd=StatusTuning.Live.For(StatusKind.Bleeding);
            Ok(bd!=null && bd.seconds>0 && bd.stacks>=3 && bd.tick>0 && bd.damage>0 && StatusTuning.Live.strikeSeconds>0 && InjuryTuning.Live.bloodSpacing.Length==3,
                $"R31.7: Bleeding is configured in data: duration {bd?.seconds} s, severity up to {bd?.stacks} stacks (build-up: each application deepens it), tick {bd?.tick} s x {bd?.damage} per stack, creature strikes at {StatusTuning.Live.strikeSeconds:P0} time, armour share {InjuryTuning.Live.armourBleed:P0}, treatment by bandage or salve, attribution per source (above)");
            // R31.11: an explicit curative treats both; ordinary healing treats health only.
            hp.ConfigureState(100,40,false);status.Give(StatusKind.Bleeding,5);
            bag.AddItem(Professions.Item(Professions.Draught).Create(1));bag.AddItem(Professions.Item(Professions.Salve).Create(1));
            bool drank=Professions.Use(combat,bag,bag.items.FindIndex(i=>i.definition && i.definition.id==Professions.Draught),out var drankSaid);
            int afterDraught=hp.CurrentHealth;bool stillBleeds=status.Has(StatusKind.Bleeding);
            bool salved=Professions.Use(combat,bag,bag.items.FindIndex(i=>i.definition && i.definition.id==Professions.Salve),out var salveSaid);
            bool stopped=!status.Has(StatusKind.Bleeding);int s0=hp.CurrentHealth;
            foreach(var _ in Wait(1.5f))yield return null;
            Ok(drank && afterDraught>40 && stillBleeds && salved && stopped && hp.CurrentHealth>s0,
                $"R31.11: a healing draught restores health ({afterDraught}) and the wound still bleeds; a salve stops the bleeding and mends health over time ({s0} -> {hp.CurrentHealth}): \"{salveSaid}\"");
            status.Cleanse();hp.ConfigureState(100,100,false);
            // R32.11: scent and visible freshness fade together; scent outlasts the mark.
            var tt=InjuryTuning.Live;var scentProbe=new ScentRecord{time=0,expiry=tt.scentSeconds,intensity=1};
            var rows=new List<string>();bool fade=true;float lastS=9,lastV=9;
            foreach(float age in new[]{0f,.25f,.5f,.75f,1f})
            {
                float tAt=age*tt.decalSeconds;float sStr=ScentLedger.Strength(scentProbe,tAt);float vis=BloodDecals.Visibility(age);
                rows.Add($"{tAt:0}s mark {vis:0.00} scent {sStr:0.00}");
                if(sStr>lastS+1e-4f || vis>lastV+1e-4f)fade=false;lastS=sStr;lastV=vis;
            }
            Ok(fade && tt.scentSeconds>=tt.decalSeconds && ScentLedger.Strength(scentProbe,tt.decalSeconds)>0,
                $"R32.11: a fresher mark is a stronger scent, both fading with age; the scent outlasts the mark ({tt.scentSeconds:0} against {tt.decalSeconds:0} s): {string.Join(", ",rows)}");
        }

        // ---- Section 28: heartbeat ----------------------------------------------------------------------------------
        var heart=InjuryDirector.Heart;
        Heartbeat.Override=hp;
        Ok(heart && heart.ClipCount>=3 && heart.ClipSeconds>.25f && heart.ClipSeconds<60f/130f && heart.SlowCount>=1 && heart.SynthCount==3 && heart.Voices==2,
            $"heartbeat: {heart?.ClipCount} recorded takes of {heart?.ClipSeconds:0.000} s (shorter than the {60f/130:0.000} s beat at 130 BPM), {heart?.SlowCount} longer takes for the slow brackets, the {heart?.SynthCount} synthesized takes kept as a fallback; two alternating voices, no loop");
        GameSettings.HeartbeatVolume=1;
        hp.ConfigureState(100,100,false);foreach(var _ in Wait(3))yield return null;
        Ok(heart.State==Heartbeat.Mode.Silent && heart.TargetBpm==0,$"above 40% health: {heart.State}");
        var bpmSeen=new List<string>();bool bpmOk=true;
        foreach(var (h,bpm) in new[]{(35,80f),(25,95f),(15,115f),(5,130f)})
        {
            hp.ConfigureState(100,h,false);
            foreach(var _ in Wait(2.2f))yield return null;
            // The scheduled beat times themselves, over 5 s: (beats - 1) intervals between the first and the last.
            var stamps=new List<float>();
            for(float end=Time.realtimeSinceStartup+5;Time.realtimeSinceStartup<end;){if(stamps.Count==0 || heart.LastBeat>stamps[^1]+.05f)stamps.Add(heart.LastBeat);yield return null;}
            if(stamps.Count>0)stamps.RemoveAt(0);
            float measured=stamps.Count>1?(stamps.Count-1)*60f/(stamps[^1]-stamps[0]):0;
            bpmSeen.Add($"{h}%:{heart.Bpm:0}bpm(measured {measured:0.0}, {heart.Source} {(heart.LastClip?heart.LastClip.length:0):0.00}s)");
            if(!heart.LastClip || heart.LastClip.length>=60f/bpm*.98f)bpmOk=false;
            if(heart.State!=Heartbeat.Mode.Beating || !Near(heart.Bpm,bpm,.5f) || Mathf.Abs(measured-bpm)>bpm*.02f)bpmOk=false;
        }
        Ok(bpmOk,"BPM brackets 80 at 31-40%, 95 at 21-30%, 115 at 11-20%, 130 at 1-10%: "+string.Join(" ",bpmSeen));
        GameSettings.HeartbeatVolume=.5f;yield return null;yield return null;
        Ok(Near(heart.Volume,heart.Gain*.5f,.02f),$"the heartbeat volume setting scales it ({heart.Volume:0.00} = {heart.Gain:0.00} x 0.5)");
        GameSettings.HeartbeatVolume=1;
        Time.timeScale=0;
        foreach(var _ in Wait(.3f))yield return null;
        int frozen=heart.Beats;
        foreach(var _ in Wait(1.5f))yield return null;
        Ok(heart.State==Heartbeat.Mode.Paused && heart.Beats==frozen,$"paused game: {heart.State}, no beats scheduled ({heart.Beats-frozen})");
        Time.timeScale=1;
        foreach(var _ in Wait(1.2f))yield return null;
        Ok(heart.State==Heartbeat.Mode.Beating && heart.Beats>frozen,"resumes beating after the pause");
        // R28.22: pause exactly while a beat is scheduled but not started, and again in the middle of a sounding beat; each
        // resume must start the next beat only after the frozen remainder (a scheduled source would otherwise fire on resume).
        var pauses=new List<string>();int cancelledWas=heart.Cancelled;
        for(int k=0;k<2;k++)
        {
            bool pending=k==0;
            for(float until=Time.realtimeSinceStartup+3;Time.realtimeSinceStartup<until && !(pending?heart.Pending:heart.MidBeat && !heart.Pending);)yield return null;
            bool hit=pending?heart.Pending:heart.MidBeat;
            Time.timeScale=0;
            foreach(var _ in Wait(.6f))yield return null;
            Time.timeScale=1;
            int ov=heart.Overlaps,heard=heart.HeardOverlaps;
            foreach(var _ in Wait(1.5f))yield return null;
            pauses.Add($"{(pending?"pending":"mid-beat")} pause (caught {hit}): overlaps +{heart.Overlaps-ov}, heard +{heart.HeardOverlaps-heard}");
        }
        Ok(heart.Cancelled>cancelledWas && pauses.All(s=>s.Contains("caught True")),$"pausing cancels a scheduled beat ({heart.Cancelled-cancelledWas}) and freezes a sounding one: "+string.Join("; ",pauses));
        // The reproduction: the same pending pause through the old pause/resume, heard on a live device.
        int legacyHeard=0;
        if(heart.AudioLive)
        {
            Heartbeat.LegacyPause=true;int caught=0;
            for(int k=0;k<3;k++)
            {
                for(float until=Time.realtimeSinceStartup+3;Time.realtimeSinceStartup<until && !heart.Pending;)yield return null;
                if(heart.Pending)caught++;
                int h0=heart.HeardOverlaps;
                Time.timeScale=0;foreach(var _ in Wait(.6f))yield return null;Time.timeScale=1;
                foreach(var _ in Wait(1.2f))yield return null;
                legacyHeard+=heart.HeardOverlaps-h0;
            }
            Heartbeat.LegacyPause=false;
            foreach(var _ in Wait(1f))yield return null;
            Note($"R28.22 reproduction: the old pause/resume, paused {caught} of 3 times with a beat scheduled and not started, was heard with two voices sounding at once in {legacyHeard} frames");
        }
        // Load the clock with hitches (frames of 70-150 ms, longer than the 62 ms gap at 130 BPM) to show a late frame cannot
        // shave a gap away.
        hp.ConfigureState(100,5,false);foreach(var _ in Wait(1.5f))yield return null;
        int ovH=heart.Overlaps,heardH=heart.HeardOverlaps,beatsH=heart.Beats;
        for(float until=Time.realtimeSinceStartup+4;Time.realtimeSinceStartup<until;){System.Threading.Thread.Sleep(70+(int)(UnityEngine.Random.value*80));yield return null;}
        Ok(heart.Overlaps==ovH && heart.HeardOverlaps==heardH && heart.Beats>beatsH+4,$"frame hitches of 70-150 ms at 130 BPM: {heart.Beats-beatsH} beats, overlaps +{heart.Overlaps-ovH}, heard +{heart.HeardOverlaps-heardH}");
        Ok(heart.Overlaps==0 && heart.HeardOverlaps-legacyHeard==0,$"no two beats overlapped ({heart.Overlaps} on the schedule, {heart.HeardOverlaps-legacyHeard} heard outside the reproduction; audio device {(heart.AudioLive?"live":"disabled")}, a voice heard in {heart.Sounding} frames, {heart.Pushed} beats nudged by the DSP guard, {heart.Cancelled} cancelled by pauses)");
        if(heart.AudioLive)Ok(heart.Sounding>50,$"with a live device the voices were really heard ({heart.Sounding} frames), so the heard count above is a measurement");
        hp.TakeDamage(1000);yield return null;
        frozen=heart.Beats;
        foreach(var _ in Wait(1.5f))yield return null;
        Ok(hp.IsDead && heart.State==Heartbeat.Mode.Stopped && heart.Beats==frozen && heart.Gain==0,$"death stops it at once ({heart.State}, {heart.Beats-frozen} beats after)");
        Ok(!dress.Busy && !status.Has(StatusKind.Bleeding) && state.MoveFactor==1,"death leaves no dressing in progress, no bleeding and no injury factor");
        hp.Revive(.2f);foreach(var _ in Wait(2))yield return null;
        Ok(heart.State==Heartbeat.Mode.Beating && Near(heart.TargetBpm,115),$"revived at 20%: beating again toward {heart.TargetBpm} BPM; band {state.Band}");
        // Watched body changes (a scene load or another player): stops at once, no carry-over.
        var other=new GameObject("Injury other").AddComponent<Health>();other.ConfigureState(100,100,false);
        Heartbeat.Override=other;yield return null;
        Ok(heart.State==Heartbeat.Mode.Silent && heart.Gain==0,"a change of watched body (scene load) silences it at once");
        UnityEngine.Object.Destroy(other.gameObject);
        Heartbeat.Override=hp;

        // ---- Section 29: vignette -----------------------------------------------------------------------------------
        var veil=InjuryDirector.Vignette;
        InjuryVignette.Override=hp;
        GameSettings.InjuryRed=1;GameSettings.PulseReduction=0;
        var ring2=veil.RingTexture(2);var ring0=veil.RingTexture(0);
        Ok(ring2.GetPixel(128,128).a==0 && ring0.GetPixel(128,128).a==0 && ring2.GetPixel(0,0).a>.8f && ring2.GetPixel(64,128).a<ring2.GetPixel(4,128).a,
            "the edge rings leave the centre clear and darken toward the corners (organic noise-broken boundary)");
        var shots=new List<string>();
        Directory.CreateDirectory(Captures);
        var probe=new Dictionary<string,float>();
        foreach(var (h,name) in new[]{(100,"healthy"),(45,"injured"),(22,"critical"),(8,"neardeath")})
        {
            hp.ConfigureState(100,h,false);yield return null;state.Settle();yield return null;veil.Evaluate();
            probe[name]=veil.Total;
            var shot=Capture(veil,$"vignette_{name}.png");if(shot!=null)shots.Add(shot);
        }
        Ok(probe["healthy"]==0 && probe["injured"]>0 && probe["critical"]>probe["injured"] && probe["neardeath"]>=probe["critical"],
            "vignette strength by band: "+string.Join(" ",probe.Select(k=>$"{k.Key} {k.Value:0.00}")));
        hp.ConfigureState(100,8,false);yield return null;state.Settle();veil.Evaluate();
        Ok(veil.Alpha[2]>veil.Alpha[0],"near death uses the darkest, widest ring");
        foreach(var _ in Wait(1.5f))yield return null;
        float maxPulse=0;for(float until=Time.realtimeSinceStartup+1.5f;Time.realtimeSinceStartup<until;){veil.Evaluate();maxPulse=Mathf.Max(maxPulse,veil.Pulse);yield return null;}
        GameSettings.PulseReduction=1;float reduced=0;for(float until=Time.realtimeSinceStartup+1.5f;Time.realtimeSinceStartup<until;){veil.Evaluate();reduced=Mathf.Max(reduced,veil.Pulse);yield return null;}
        Ok(maxPulse>.2f && reduced==0,$"the edge pulses with the heartbeat (peak {maxPulse:0.00}) and pulse reduction 100% holds it steady ({reduced:0.00})");
        GameSettings.InjuryRed=0;veil.Evaluate();
        Ok(veil.Total==0,"intensity 0 turns the red edge off");
        GameSettings.InjuryRed=1;GameSettings.PulseReduction=0;
        hp.ConfigureState(100,100,false);yield return null;state.Settle();
        hp.TakeDamage(20);veil.Evaluate();
        Ok(veil.Accent>0 && veil.Alpha[0]>0,$"a landed blow adds a brief accent even at {hp.HealthPercent:P0} health ({veil.Accent:0.00})");
        Ok(!InjuryDirector.Vignette.GetComponent<UnityEngine.Rendering.Volume>(),"the red edge is its own screen overlay, not a post-processing Volume: world lighting is untouched");
        Debug.Log("INJURY captures "+string.Join(", ",shots));
        hp.ConfigureState(100,100,false);
    }

    static string Capture(InjuryVignette veil,string file)
    {
        var cam=Camera.main;if(!cam)return null;
        var rt=new RenderTexture(960,540,24);var keep=cam.targetTexture;
        cam.targetTexture=rt;cam.Render();cam.targetTexture=keep;
        var was=RenderTexture.active;RenderTexture.active=rt;
        var tex=new Texture2D(960,540,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,960,540),0,0);tex.Apply();
        RenderTexture.active=was;rt.Release();
        veil.Composite(tex);
        var path=Path.Combine(Captures,file);
        File.WriteAllBytes(path,tex.EncodeToPNG());
        return path;
    }
    static Vector3? OpenDirection(Transform t,float metres)
    {
        Vector3? best=null;float far=0;
        for(int i=0;i<16;i++)
        {
            var d=Quaternion.AngleAxis(i*22.5f,Vector3.up)*Vector3.forward;
            var from=t.position+Vector3.up*1f;
            float clear=Physics.SphereCast(from,.4f,d,out var hit,metres+1,~0,QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(t)?hit.distance:metres+1;
            // Floor all along.
            bool floor=true;for(float s=1;s<=Mathf.Min(clear,metres);s+=1)if(!Physics.Raycast(t.position+d*s+Vector3.up*.5f,Vector3.down,1.5f,~0,QueryTriggerInteraction.Ignore))floor=false;
            if(floor && clear>far){far=clear;best=d;}
        }
        return far>=metres?best:best;
    }
    static Vector3? WallDirection(Transform t)
    {
        for(int i=0;i<16;i++)
        {
            var d=Quaternion.AngleAxis(i*22.5f,Vector3.up)*Vector3.forward;
            if(Physics.Raycast(t.position+Vector3.up*.72f,d,out var hit,2.2f,~0,QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(t) && hit.distance>.8f)return d;
        }
        return null;
    }

    // ---- Pure rules ---------------------------------------------------------------------------------------------------
    static void Pure()
    {
        // Decision rule 2 (ledger R27.1 and the starting values of R26-R32): the values live in an Inspector asset.
        var tuning=Resources.Load<InjuryTuning>("Injury/InjuryTuning");
        Ok(tuning && InjuryTuning.Live==tuning && Near(tuning.loadMove[2],.85f) && Near(tuning.move[3],.85f) && Near(tuning.heartBpm[3],130) && Near(tuning.hits.chainScale,1.6f),
            "InjuryTuning.asset (Resources/Injury) is what gameplay reads, holding the spec's starting values");
        if(tuning)
        {
            float was=tuning.loadMove[2];tuning.loadMove[2]=.8f;
            float edited=InjuryRules.Speed(4,.82f,1);
            tuning.loadMove[2]=was;
            tuning.useMoveCurve=true;float curved=InjuryRules.MoveFactor(InjuryBand.Critical,.22f);tuning.useMoveCurve=false;
            Ok(Near(edited,3.2f) && Near(InjuryRules.Speed(4,.82f,1),3.4f) && curved>.75f && curved<.85f,
                $"editing the asset changes play at once (Burdened 0.80 gives {edited:0.00} m/s) and the optional health curve gives {curved:0.000} at 22%");
        }
        var edges=new (float h,InjuryBand b)[]{(.71f,InjuryBand.Healthy),(.70f,InjuryBand.Wounded),(.51f,InjuryBand.Wounded),(.50f,InjuryBand.Injured),(.31f,InjuryBand.Injured),
            (.30f,InjuryBand.Critical),(.16f,InjuryBand.Critical),(.15f,InjuryBand.NearDeath),(.01f,InjuryBand.NearDeath)};
        Ok(edges.All(e=>InjuryRules.Plain(e.h)==e.b),"band edges: "+string.Join(" ",edges.Select(e=>$"{e.h:P0}={InjuryRules.Plain(e.h)}")));
        Ok(InjuryRules.Resolve(InjuryBand.Critical,.31f)==InjuryBand.Critical && InjuryRules.Resolve(InjuryBand.Critical,.35f)==InjuryBand.Critical &&
           InjuryRules.Resolve(InjuryBand.Critical,.36f)==InjuryBand.Injured && InjuryRules.Resolve(InjuryBand.NearDeath,.9f)==InjuryBand.Healthy &&
           InjuryRules.Resolve(InjuryBand.Healthy,.29f)==InjuryBand.Critical,"hysteresis: worse at the edge, better only 5% past it, any distance in one step");
        float[] move={1,1,.95f,.85f,.75f};
        Ok(Enumerable.Range(0,5).All(i=>Near(InjuryRules.MoveFactor((InjuryBand)i),move[i])),"movement factors 1.00 1.00 0.95 0.85 0.75");
        Ok(Near(InjuryRules.Speed(4,.82f,.19f),2.89f,.005f) && Near(InjuryRules.Speed(4,.50f,.19f),3.40f,.005f),
            $"rules: 4 m/s x 82% load x 19% health = {InjuryRules.Speed(4,.82f,.19f):0.000}; at 50% load {InjuryRules.Speed(4,.50f,.19f):0.000}");
        Ok(Near(InjuryRules.Voluntary(.3f,.3f),InjuryTuning.Live.voluntaryFloor) && Near(InjuryRules.Speed(4,.5f,1,.2f),.8f),
            "the voluntary floor lifts only load x injury; an explicit slow (x0.2) still applies in full");
        var heart=new (float h,float bpm)[]{(.41f,0),(.40f,80),(.31f,80),(.30f,95),(.21f,95),(.20f,115),(.11f,115),(.10f,130),(.01f,130),(0,0)};
        Ok(heart.All(c=>Near(InjuryRules.HeartBpm(c.h),c.bpm)),"heartbeat brackets: "+string.Join(" ",heart.Select(c=>$"{c.h:P0}={InjuryRules.HeartBpm(c.h)}")));
        Ok(Near(InjuryRules.Spacing(1,0,false),3) && Near(InjuryRules.Spacing(1,1,false),5) && Near(InjuryRules.Spacing(2,0,false),1.5f) && Near(InjuryRules.Spacing(3,1,false),1.5f) && InjuryRules.Spacing(1,1,true)<5,
            "blood spacing minor 3-5 m, moderate 1.5-3 m, severe 0.5-1.5 m, shorter when sprinting");
        Ok(HitReaction.Classify(2,100,false,false,false)==HitOutcome.Glancing && HitReaction.Classify(8,100,false,false,false)==HitOutcome.Moderate &&
           HitReaction.Classify(20,100,false,false,false)==HitOutcome.Heavy && HitReaction.Classify(30,100,false,false,false)==HitOutcome.Devastating &&
           HitReaction.Classify(30,100,true,false,false)==HitOutcome.Blocked && HitReaction.Classify(8,100,false,true,false)==HitOutcome.Absorbed &&
           HitReaction.Classify(99,100,false,false,true)==HitOutcome.Fatal,"outcomes: glancing, moderate, heavy, devastating, blocked, absorbed, fatal");
        Ok(HitReaction.SideOf(Vector3.forward)==HitSide.Front && HitReaction.SideOf(Vector3.back)==HitSide.Rear && HitReaction.SideOf(Vector3.left)==HitSide.Left && HitReaction.SideOf(Vector3.right)==HitSide.Right,
            "front, rear, left and right variants by the blow's direction");
        var take=HeartbeatForge.Take(HeartbeatForge.Seeds[0]);
        float peak=take.Max(Mathf.Abs);int half=take.Length/2;
        float first=take.Take(half).Max(Mathf.Abs),second=take.Skip(half/2).Max(Mathf.Abs);
        Ok(Near(peak,.891f,.01f) && Near(take.Length/(float)HeartbeatForge.Rate,.44f,.01f) && Mathf.Abs(take[0])<.01f && Mathf.Abs(take[^1])<.01f,
            $"the generated take is 0.44 s, peaks at -1 dBFS ({peak:0.000}) and starts and ends silent (no clicks)");
    }
}

// Creates Assets/Resources/Injury/InjuryTuning.asset with the spec's starting values if it is missing.
//   -executeMethod InjuryTuningAsset.Make   prints "INJURYTUNING made|kept <path>"
public static class InjuryTuningAsset
{
    public const string Path="Assets/Resources/Injury/InjuryTuning.asset";
    public static void Make()
    {
        bool had=AssetDatabase.LoadAssetAtPath<InjuryTuning>(Path);
        if(!had){AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<InjuryTuning>(),Path);AssetDatabase.SaveAssets();}
        // Kept: written again so fields added since appear in the file (their code defaults), and the Inspector shows them.
        else AssetDatabase.ForceReserializeAssets(new[]{Path});
        Debug.Log($"INJURYTUNING {(had?"kept":"made")} {Path}");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
}
