using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Section 10 braced shields and section 8 switch timing, on the combat lab's player.
//   Unity -batchmode -executeMethod BraceCheck.Run     prints "BRACE results N checks, M failures"
// R7.19/R10.9: a medium and a tower shield braced in both hands (own set and poses, wider and steadier guard, slower
// gait) and the shield charge (committed rush, posture on contact, the shield covering the front while it runs).
// R8.19: a grip asked for during an execution, a stagger and a cast is buffered or refused, never applied mid-action.
// R8.16: the stats change at the single swap point and are never blended or doubled during the change of grip.
[InitializeOnLoad]
public static class BraceCheck
{
    const string Key="Brace.batch";
    static IEnumerator job;
    static int frame=-1,count,errors;
    static BraceCheck(){EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetString(Key,"run");
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(SessionState.GetString(Key,"")=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling || frame==Time.frameCount)return;
        frame=Time.frameCount;
        if(Time.time<.55f)return;
        try
        {
            Time.captureFramerate=30;
            if(Time.time>180)throw new TimeoutException();
            job??=Steps();
            if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        SessionState.SetString(Key,"");
        Debug.Log($"BRACE results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static void Check(bool ok,string what){count++;if(!ok)errors++;Debug.Log("BRACE "+(ok?"PASS ":"FAIL ")+what);}
    static ItemDefinition Def(string path){var d=Resources.Load<ItemDefinition>(path);if(!d)throw new Exception("missing "+path);return d;}
    static readonly Vector3 arena=new(0,.12f,-16);

    static IEnumerator Steps()
    {
        EquipmentCasting.Install();
        ThiefArts.Roll=()=>.99f;
        foreach(var n in Object.FindObjectsByType<HuntSpawner>(FindObjectsInactive.Exclude))n.enabled=false;
        var p=Object.FindAnyObjectByType<PlayerAttack>();
        var c=p.GetComponent<CombatController>();var bag=p.GetComponent<Inventory>();var grip=HandGrip.Of(c);
        var hp=p.GetComponent<Health>();var caster=p.GetComponent<AbilityCaster>();
        hp.ConfigureState(5000,5000,false);
        var sword=Def("Armory/ArmoryIronSword");var ward=Def("Loadout/Ward");var tower=Def("Loadout/Shields/TowerShield");var wooden=Def("Armory/ArmoryWoodenShield");
        void Place(){var cc=p.GetComponent<CharacterController>();cc.enabled=false;p.transform.SetPositionAndRotation(arena,Quaternion.identity);cc.enabled=true;Physics.SyncTransforms();}
        float t;
        IEnumerable Free(){t=0;while((!c.CanInteract || grip.Busy) && t<4){t+=Time.deltaTime;yield return null;}}
        int Index(ItemDefinition d)=>bag.items.FindIndex(i=>i.definition==d);
        LootItemData E(ItemDefinition d)=>bag.items.First(i=>i.definition==d);
        bag.ClearItems();
        foreach(var d in new[]{sword,ward,tower,wooden})bag.AddItem(d.Create());
        Place();
        foreach(var _ in Free())yield return null;
        bag.Equip(Index(sword),GearSlot.MainHand);foreach(var _ in Free())yield return null;
        bag.Equip(Index(ward),GearSlot.OffHand);foreach(var _ in Free())yield return null;

        // Data: which shields brace, their sets and profiles (GripTuning brace rows).
        Check(Grips.Braceable(ward) && Grips.Braceable(wooden) && Grips.Braceable(tower) && !Grips.Tower(ward) && Grips.Tower(tower) && !Grips.Braceable(Def("Loadout/Symbol")) &&
              Grips.Rule(ward)==HandRule.Versatile && Grips.Rule(tower)==HandRule.Versatile,
            "the Ward and the Wooden Shield are medium shields and the Iron Tower Shield a tower shield, all versatile; a holy symbol is not a shield");
        var pw=Grips.Profile(ward,true);var pt=Grips.Profile(tower,true);
        Check(pw.supported && pw.moveset && pw.moveset.name=="MovesShieldBrace" && pt.moveset && pt.moveset.name=="MovesTowerBrace" && pw.movement<1 && pt.movement<pw.movement && pt.guard>pw.guard,
            $"braced profiles: Ward guard x{pw.guard:0.00} gait x{pw.movement:0.00} ({pw.moveset?.name}); tower guard x{pt.guard:0.00} gait x{pt.movement:0.00} ({pt.moveset?.name})");
        var setW=pw.moveset;var setT=pt.moveset;
        Check(setW.Valid && setT.Valid && setW.stance=="BraceStance" && setW.guard=="BraceGuard" && DungeonGait.HasPose("BraceStance") && DungeonGait.HasPose("BraceGuard") &&
              setW.combo.All(a=>a.clip=="ShieldCharge") && setW.heavy.clip=="ShieldCharge" && DungeonGait.HasPose("ShieldCharge") && !setW.allowParry,
            "the braced sets hold their own stance and guard poses and strike with the ShieldCharge clip (DungeonGrips)");

        // Dungeon loot: weaponless chests hold Magic Conduits and the finer staffs and blades, deeper ones the rarer.
        {
            var shallow=new HashSet<string>();var deep=new HashSet<string>();int nShallow=0,nDeep=0;
            for(int s=0;s<3000;s++)
            {
                var a=DungeonFixtures.ArcanaFind(new System.Random(s),.05f);if(a){nShallow++;shallow.Add(a.name);}
                var b=DungeonFixtures.ArcanaFind(new System.Random(s+77777),.95f);if(b){nDeep++;deep.Add(b.name);}
            }
            bool allExist=DungeonFixtures.Arcana.All(x=>{var d=Resources.Load<ItemDefinition>(x.path);return d && d.worldPrefab && Grips.Conduit(d)!=ConduitKind.None;});
            var box=DungeonFixtures.Chest(null,"brace.chest",arena+new Vector3(30,0,30),Quaternion.identity);
            int boxed=0;
            for(int s=0;s<200;s++){box.forged.Clear();DungeonFixtures.Arm(box,new System.Random(s),new FixtureTuning{arms=0,armour=0,arrows=0},.9f);if(box.forged.Any(f=>DungeonFixtures.Arcana.Any(x=>x.path.EndsWith(f.definition?.name??"~"))))boxed++;}
            Object.Destroy(box.gameObject);
            Check(allExist && nDeep>nShallow*1.8f && !shallow.Contains("ConduitArchmageStaff") && !shallow.Contains("ConduitGreatstaff") && deep.Contains("ConduitArchmageStaff") && deep.Count==DungeonFixtures.Arcana.Length && boxed>0,
                $"conduits in dungeon loot: depth 0.05 finds {nShallow}/3000 ({string.Join(", ",shallow.OrderBy(x=>x))}); depth 0.95 finds {nDeep}/3000, all {deep.Count} kinds; {boxed}/200 deep weaponless chests hold one");
        }
        // Baseline in one hand: a blocked blow from the front.
        var actor=new GameObject("Brace attacker").transform;
        var refill=typeof(CombatController).GetMethod("ResetReserves",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        (int taken,float posture,float arc,float gait) Blocked()
        {
            refill.Invoke(c,null);
            c.SetGuardInput(true);
            actor.position=p.transform.position+p.transform.forward*2;
            float arc=c.GuardArc,gait=c.Movement,before=c.Posture;int was=hp.CurrentHealth;
            hp.ReceiveHit(new CombatImpact(actor,p.transform.position+Vector3.up,"brace-test","trial",30,.3f,0,null,-p.transform.forward));
            var r=(was-hp.CurrentHealth,c.Posture-before,arc,gait);
            c.SetGuardInput(false);
            return r;
        }
        float walk0=c.Movement;
        var one=Blocked();
        foreach(var _ in Free())yield return null;
        // Braced: the off-hand grip.
        bool took=grip.Request(HandGrip.Hand.Off);
        foreach(var _ in Free())yield return null;
        var hands=CastingContext.HandsOf(c);
        Check(took && c.Braced && c.BracedShield==ward && c.Style==setW && E(sword).sheathed && E(sword).equipped && !c.Weapon && hands.offTwoHanded && !hands.mainFree && !hands.offFree,
            $"Shift + grip braces the Ward: set {c.Style?.name}, sword stowed, both hands on the shield ({grip.LastResult})");
        // Captures (Logs/Combat/Brace in the Unity copy): the braced stance and guard from the front, the side and first person.
        System.IO.Directory.CreateDirectory("Logs/Combat/Brace");
        IEnumerable Shots(string name)
        {
            for(int k=0;k<14;k++)yield return null;
            var centre=p.transform.position+Vector3.up*1.0f;float yaw=p.transform.eulerAngles.y;
            CombatLabCheck.Capture(p.playerCamera,$"Brace/{name}_front",centre,yaw+155,1.1f);
            CombatLabCheck.Capture(p.playerCamera,$"Brace/{name}_side",centre,yaw-90,1.1f);
            CombatLabCheck.Capture(p.playerCamera,$"Brace/{name}_first",centre,999);
        }
        foreach(var _ in Shots("ward_stance"))yield return null;
        c.SetGuardInput(true);foreach(var _ in Shots("ward_guard"))yield return null;c.SetGuardInput(false);
        foreach(var _ in Free())yield return null;
        float walk1=c.Movement;
        var two=Blocked();
        foreach(var _ in Free())yield return null;
        Check(two.arc>one.arc && two.taken<one.taken && two.posture<one.posture && two.gait<one.gait && walk1<walk0,
            $"braced defence: arc {one.arc:0} -> {two.arc:0} deg, a 30-point blow takes {one.taken} -> {two.taken}, guard strain {one.posture:0.0} -> {two.posture:0.0}, guarded gait x{one.gait:0.00} -> x{two.gait:0.00}, walking x{walk0:0.00} -> x{walk1:0.00}");
        bool noCast=!CastingContext.For(c,AbilityLibrary.Get("arcane_bolt")).valid;
        Check(noCast,"no hand is free for a gesture spell while the shield is braced");

        // The shield charge: a short committed rush, posture on contact, light damage; the shield covers the front.
        var hound=Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/Hound").prefab,arena+new Vector3(0,0,2.4f),Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
        yield return null;yield return null;
        hound.enabled=false;hound.Life.ConfigureState(900,900,false);
        hound.transform.SetPositionAndRotation(arena+new Vector3(0,0,1.05f+hound.Size),Quaternion.Euler(0,180,0));Physics.SyncTransforms();
        refill.Invoke(c,null);
        var start=p.transform.position;float stamina=c.Stamina;float post0=hound.posture.Value;int life0=hound.Life.CurrentHealth;
        var rush=ShieldBrace.Of(c);int rushes=rush.Rushes;
        bool charged=c.Request(false);var charge=c.Attack;
        bool committed=!c.CanInteract;bool askedMid=false,keptMid=true,covered=false;int coverTaken=-1,shotStage=0;
        while(c.Attack!=null && c.Attack==charge)
        {
            if(shotStage<3 && c.Progress>new[]{.14f,.3f,.44f}[shotStage])
            {
                var centre=p.transform.position+Vector3.up*1.0f;float yaw=p.transform.eulerAngles.y;
                CombatLabCheck.Capture(p.playerCamera,$"Brace/charge_{shotStage}_side",centre+p.transform.forward*.4f,yaw-90,1.3f);
                if(shotStage==2)CombatLabCheck.Capture(p.playerCamera,"Brace/charge_2_first",centre,999);
                shotStage++;
            }
            if(!askedMid && c.Progress>.3f){askedMid=true;grip.Request(HandGrip.Hand.Off);}
            if(askedMid && !c.Braced)keptMid=false;
            if(!covered && c.Progress>.45f && c.Phase==CombatPhase.Active)
            {
                covered=true;actor.position=p.transform.position+p.transform.forward*2;int was=hp.CurrentHealth;
                hp.ReceiveHit(new CombatImpact(actor,p.transform.position+Vector3.up,"brace-test","trial",30,.1f,0,null,-p.transform.forward));
                coverTaken=was-hp.CurrentHealth;
            }
            yield return null;
        }
        float moved=Vector3.Dot(p.transform.position-start,Vector3.forward);
        float pressed=hound.posture.Value-post0;int hurt=life0-hound.Life.CurrentHealth;
        Check(charged && charge!=null && CombatController.IsShieldCharge(charge) && committed && rush.Rushes==rushes+1 && moved>.4f && c.Stamina<stamina-5,
            $"shield charge {charge?.id}: committed, one rush of {rush.LastRush.magnitude:0.0} m/s, body moved {moved:0.00} m into the hound, stamina {stamina:0} -> {c.Stamina:0}");
        Check(pressed>0 && hurt>0 && hurt<40,$"the charge lands on the hound: posture +{pressed:0.0} (broken {hound.posture.Broken}), health -{hurt}");
        Check(coverTaken>=0 && coverTaken<one.taken+1 && coverTaken<30,$"a blow from the front mid-charge meets the shield: takes {coverTaken} of 30");
        Check(askedMid && keptMid,"a grip asked for mid-charge is not applied mid-strike");
        foreach(var _ in Free())yield return null;
        Object.Destroy(hound.gameObject);
        // Back to the pair, and the tower shield.
        if(c.Braced){grip.Request(HandGrip.Hand.Off);foreach(var _ in Free())yield return null;}
        Check(!c.Braced && c.Weapon==sword && !E(sword).sheathed,"Shift + grip again: sword and shield");
        bag.Equip(Index(tower),GearSlot.OffHand);foreach(var _ in Free())yield return null;
        grip.Request(HandGrip.Hand.Off);foreach(var _ in Free())yield return null;
        c.SetGuardInput(true);foreach(var _ in Shots("tower_guard"))yield return null;c.SetGuardInput(false);
        foreach(var _ in Free())yield return null;
        var three=Blocked();float walk2=c.Movement;
        foreach(var _ in Free())yield return null;
        Check(c.Braced && c.Style==setT && three.arc>=two.arc && walk2<walk1 && three.taken<=two.taken,
            $"tower shield braced: arc {three.arc:0} deg, takes {three.taken}, walking x{walk2:0.00} ({c.Style?.name})");
        grip.Request(HandGrip.Hand.Off);foreach(var _ in Free())yield return null;
        bag.Unequip(Index(tower));foreach(var _ in Free())yield return null;

        // R8.16: one swap point. Sword in one hand -> two hands: the stats change on the accepting frame and stay put
        // through the change-of-grip moment; never between the two profiles, never both.
        {
            var h1=c.Held;var want=EquipmentStats.For(sword,true);int changed=0;
            Action<CombatController> on=a=>{if(a==c)changed++;};
            CastingContext.Changed+=on;
            bool ok=grip.Request(HandGrip.Hand.Main);
            var at=c.Held;bool same=true,switching=false;int frames=0;var seen=new List<string>();
            while(c.Phase==CombatPhase.Switching || frames<2)
            {
                if(c.Phase==CombatPhase.Switching)switching=true;
                var h=c.Held;seen.Add($"{h.damage:0.000}");
                if(!Mathf.Approximately(h.damage,want.damage) || h.twoHanded!=true || !Mathf.Approximately(h.speed,want.speed) || !Mathf.Approximately(h.posture,want.posture) || c.CanInteract && c.Phase==CombatPhase.Switching)same=false;
                frames++;if(frames>60)break;
                yield return null;
            }
            CastingContext.Changed-=on;
            Check(ok && !h1.twoHanded && at.twoHanded && Mathf.Approximately(at.damage,want.damage) && switching && same && changed==1,
                $"one swap point: x{h1.damage:0.000} (one hand) -> x{at.damage:0.000} on the accepting frame, held at x{want.damage:0.000} through {frames} frames of the change ({string.Join(" ",seen.Distinct())}); Changed raised {changed}");
            grip.Request(HandGrip.Hand.Main);foreach(var _ in Free())yield return null;
        }

        // R8.19: asked during a stagger, a cast and an execution: buffered or refused, never applied mid-action.
        bag.Unequip(Index(ward));foreach(var _ in Free())yield return null;
        IEnumerable During(string what,Func<bool> busy)
        {
            bool before=c.Held.twoHanded;
            bool accepted=grip.Request(HandGrip.Hand.Main);string said=grip.LastResult;bool moved2=false;int f=0;
            while(busy() && f<200){if(c.Held.twoHanded!=before)moved2=true;f++;yield return null;}
            Check(f>0 && !accepted && (said=="Buffered" || said=="Busy") && !moved2,$"grip asked during {what}: {said}, not applied while it lasts ({f} frames)");
            foreach(var _ in Free())yield return null;
            if(c.Held.twoHanded!=before){grip.Request(HandGrip.Hand.Main);foreach(var _ in Free())yield return null;}
        }
        // A stagger: a heavy blow from behind.
        actor.position=p.transform.position-p.transform.forward*2;
        hp.ReceiveHit(new CombatImpact(actor,p.transform.position+Vector3.up,"brace-test","trial",20,3f,0,null,p.transform.forward));
        Check(c.Phase==CombatPhase.Stagger,$"a heavy blow from behind staggers ({c.Phase})");
        foreach(var _ in During("a stagger",()=>c.Phase==CombatPhase.Stagger))yield return null;
        // A cast: a spell with a cast time that needs no conduit, from the free hand.
        AbilityCaster.AnyScene=true;
        var slow=AbilityLibrary.All.Where(a=>a.category!=AbilityCategory.Martial && SpellConduits.Need(a)==ConduitNeed.None && a.castTime>=.35f).OrderBy(a=>a.castTime).FirstOrDefault();
        if(slow!=null)CharacterSkills.Learn(slow.id,out _);
        caster.ResetCooldowns();c.RefillReserves();
        foreach(var _ in Free())yield return null;
        bool cast=slow!=null && caster.CastFor(slow);
        Check(cast && (caster.Pending!=null || c.Casting),$"{slow?.displayName} ({slow?.castTime:0.00} s) cast from the free hand ({caster.LastResult})");
        foreach(var _ in During("a cast",()=>caster.Pending!=null || c.Casting))yield return null;
        AbilityCaster.AnyScene=false;
        // An execution: a broken scavenger close in front.
        var scav=Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/Scavenger").prefab,arena+new Vector3(0,0,6),Quaternion.identity).GetComponent<MonsterBrain>();
        yield return null;yield return null;
        scav.enabled=false;scav.Life.ConfigureState(500,500,false);
        Place();
        var spot=arena+new Vector3(0,0,.55f+scav.Size);
        scav.transform.SetPositionAndRotation(spot,Quaternion.Euler(0,180,0));Physics.SyncTransforms();
        scav.posture.Add(scav.posture.maximum+1,scav.transform.position);
        yield return null;yield return null;
        bool exec=c.Execute();
        Check(exec && c.Attack!=null && c.Attack.context==AttackContext.Execution,$"an execution starts on the broken scavenger ({c.Attack?.id})");
        if(exec)foreach(var _ in During("an execution",()=>c.Attack!=null && c.Attack.context==AttackContext.Execution))yield return null;
        Object.Destroy(scav.gameObject);Object.Destroy(actor.gameObject);
        // Casting contract: CastingContext.Changed on every hand change, not only grip switches.
        {
            var storm=Def("Loadout/Conduits/ConduitStormSpear");var seal=Def("Loadout/Symbol");
            bag.ClearItems();foreach(var _ in Free())yield return null;
            foreach(var d in new[]{storm,seal,ward})bag.AddItem(d.Create());
            int changed=0;Action<CombatController> on=a=>{if(a==c)changed++;};
            CastingContext.Changed+=on;
            var log=new List<string>();
            IEnumerable Step(string what,Func<bool> act){int was=changed;bool ok=act();foreach(var _ in Free())yield return null;log.Add($"{what} {(ok?"ok":"refused")} +{changed-was}");}
            foreach(var _ in Step("equip spear",()=>bag.Equip(Index(storm),GearSlot.MainHand)))yield return null;
            bool alone=c.Held.twoHanded && c.Weapon==storm;
            foreach(var _ in Step("grip",()=>grip.Request(HandGrip.Hand.Main)))yield return null;
            bool oneHand=!c.Held.twoHanded && c.Weapon==storm;
            foreach(var _ in Step("grip",()=>grip.Request(HandGrip.Hand.Main)))yield return null;
            bool twoAgain=c.Held.twoHanded;
            foreach(var _ in Step("equip seal",()=>bag.Equip(Index(seal),GearSlot.OffHand)))yield return null;
            bool beside=!c.Held.twoHanded && !E(seal).sheathed;
            foreach(var _ in Step("grip",()=>grip.Request(HandGrip.Hand.Main)))yield return null;
            bool stowSeal=c.Held.twoHanded && E(seal).sheathed;
            foreach(var _ in Step("grip",()=>grip.Request(HandGrip.Hand.Main)))yield return null;
            foreach(var _ in Step("unequip seal",()=>bag.Unequip(Index(seal))))yield return null;
            foreach(var _ in Step("drop spear",()=>bag.DropAny(Index(storm),1,p.transform.position+p.transform.forward)))yield return null;
            CastingContext.Changed-=on;
            Debug.Log("BRACE hands log: "+string.Join("; ",log));
            Check(alone && oneHand && twoAgain && beside && stowSeal,$"Stormglass Spear: versatile, two hands alone, one hand by the grip and back, one hand beside a seal, two hands with the seal stowed ({string.Join("; ",log)})");
            Check(log.All(l=>l.Contains("ok +1")),"CastingContext.Changed is raised exactly once on every hand change: equip, grip, unequip and drop");
        }
        bag.ClearItems();
    }
}
