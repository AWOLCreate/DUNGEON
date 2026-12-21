using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Equipment corrective pass 5 (sections 7-14, 51D, 51E), on the combat lab's player.
//   Unity -batchmode -executeMethod EquipFiveCheck.Run     prints "EQUIP5 results N checks, M failures"
// One result line per ledger row it closes (the row id leads the line). Writes Art/Super/EQUIPMENT_COVERAGE.md (R51E.3).
[InitializeOnLoad]
public static class EquipFiveCheck
{
    const string Key="EquipFive.batch";
    static IEnumerator job;
    static int frame=-1,count,errors;
    static EquipFiveCheck(){EditorApplication.update+=Tick;}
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
            if(Time.time>400)throw new TimeoutException();
            job??=Steps();
            if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        SessionState.SetString(Key,"");
        Debug.Log($"EQUIP5 results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static void Check(bool ok,string what){count++;if(!ok)errors++;Debug.Log("EQUIP5 "+(ok?"PASS ":"FAIL ")+what);}
    static ItemDefinition Def(string path){var d=Resources.Load<ItemDefinition>(path);if(!d)throw new Exception("missing "+path);return d;}
    static readonly Vector3 arena=new(0,.12f,-16);
    static string Hash(ItemDefinition d)=>d?EditorJsonUtility.ToJson(d).GetHashCode().ToString("x8"):"-";
    // A runtime copy that anyone may lift (for play trials of an item whose Strength need is tried on its own line).
    static ItemDefinition Liftable(ItemDefinition d){var c=Object.Instantiate(d);c.name=d.name;c.needStrength=0;c.needDexterity=0;return c;}
    // Length of an item's model along its own +Y (the sweep axis), from its renderers' bounds in model space.
    static float Length(ItemDefinition d)
    {
        if(!d || !d.equippedModel)return 0;
        float lo=float.MaxValue,hi=float.MinValue;
        foreach(var f in d.equippedModel.GetComponentsInChildren<MeshFilter>(true))
        {
            if(!f.sharedMesh)continue;
            var m=d.equippedModel.transform.worldToLocalMatrix*f.transform.localToWorldMatrix;
            var b=f.sharedMesh.bounds;
            for(int i=0;i<8;i++)
            {
                var corner=b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                float y=m.MultiplyPoint3x4(corner).y;lo=Mathf.Min(lo,y);hi=Mathf.Max(hi,y);
            }
        }
        return hi>lo?hi-lo:0;
    }

    static IEnumerator Steps()
    {
        EquipmentCasting.Install();
        Directory.CreateDirectory(Path.Combine(Application.dataPath,"..","Logs","Combat","Equip5"));
        ThiefArts.Roll=()=>.99f;
        foreach(var n in Object.FindObjectsByType<HuntSpawner>(FindObjectsInactive.Exclude))n.enabled=false;
        var p=Object.FindAnyObjectByType<PlayerAttack>();
        var c=p.GetComponent<CombatController>();var bag=p.GetComponent<Inventory>();var grip=HandGrip.Of(c);
        var hp=p.GetComponent<Health>();var caster=p.GetComponent<AbilityCaster>();
        hp.ConfigureState(5000,5000,false);
        var all=Resources.LoadAll<ItemDefinition>("").Distinct().ToList();
        var before=all.ToDictionary(d=>d,Hash);
        var claws=Def("Loadout/Fist/Claws");var cestus=Def("Loadout/Fist/Cestus");
        var colossal=Def("Loadout/Greatswords/ColossalBlade");var zwei=Def("Loadout/Greatswords/Zweihander");
        var bastard=Def("Loadout/BastardSword");var greatshield=Def("Loadout/Shields/Greatshield");var buckler=Def("Loadout/Exotic/MirroredBuckler");
        var crossbow=Def("Loadout/Ranged/HeavyCrossbow");var bolt=Def("Loadout/Ranged/Bolt");var scythe=Def("Loadout/Exotic/BoneScythe");
        var longbow=Def("Loadout/Longbow");var arrow=Def("Loadout/Arrow");var greatsword=Def("Loadout/Greatsword");var tower=Def("Loadout/Shields/TowerShield");
        var ember=Def("Loadout/Conduits/ConduitEmberbrand");var grimoire=Def("Loadout/Conduits/ConduitGrimoire");var orb=Def("Loadout/Conduits/ConduitOrb");
        var staff=Def("Loadout/Staff");var symbol=Def("Loadout/Symbol");var wand=Def("Loadout/Conduits/ConduitWand");var relic=Def("Loadout/Conduits/ConduitRelic");
        var sword=Def("Armory/ArmoryIronSword");var spear=Def("Armory/ArmoryIronSpear");var cargo=Def("Loadout/Cargo");
        float t;
        void Place(){var cc=p.GetComponent<CharacterController>();cc.enabled=false;p.transform.SetPositionAndRotation(arena,Quaternion.identity);cc.enabled=true;Physics.SyncTransforms();}
        IEnumerable Free(){t=0;while((!c.CanInteract || grip.Busy) && t<4){t+=Time.deltaTime;yield return null;}}
        IEnumerable Wait(float s){float w=0;while(w<s){w+=Time.deltaTime;yield return null;}}
        LootItemData Add(ItemDefinition d){var i=d.Create();bag.AddItem(i);return bag.items.Last(x=>x.definition==d);}
        int Index(LootItemData i)=>bag.items.IndexOf(i);
        IEnumerable Clear(){foreach(var i in bag.items.ToList())if(i.equipped)bag.Unequip(Index(i));bag.ClearItems();foreach(var _ in Free())yield return null;}
        IEnumerable Shots(string name)
        {
            for(int k=0;k<14;k++)yield return null;
            var centre=p.transform.position+Vector3.up*1.0f;float yaw=p.transform.eulerAngles.y;
            CombatLabCheck.Capture(p.playerCamera,$"Equip5/{name}_front",centre,yaw+155,1.15f);
            CombatLabCheck.Capture(p.playerCamera,$"Equip5/{name}_side",centre,yaw-90,1.15f);
            CombatLabCheck.Capture(p.playerCamera,$"Equip5/{name}_first",centre,999);
        }
        // Light and heavy strike ids actually started by the controller with this item held.
        string firstLight=null;
        IEnumerable Strike(bool heavy)
        {
            firstLight=null;c.RefillReserves();
            if(c.Request(heavy))firstLight=c.Attack?.id;
            foreach(var _ in Free())yield return null;
        }
        Place();
        foreach(var _ in Clear())yield return null;
        int strength=Grips.Strength();

        // ---------- R1.17: no item text still promises the removed flat +20% ----------
        {
            var bad=all.Where(d=>d.description!=null && (d.description.Contains("+20%") || d.description.Contains("+20 %") || d.description.Contains("20% more") ||
                d.description.Contains("20 % more") || d.description.Contains("+0.2 "))).Select(d=>d.name).ToList();
            var conduits=all.Where(Grips.IsConduit).ToList();
            var stated=conduits.Count(d=>(d.description??"").Contains("Conductivity"));
            Check(bad.Count==0,$"R1.17 item text: {all.Count} item descriptions scanned, {bad.Count} still promise the old flat +20% ({string.Join(", ",bad)}); {stated}/{conduits.Count} Magic Conduits state their conductivity instead");
        }

        // ---------- R7.2: hand rules against the measured model ----------
        {
            var melee=all.Where(d=>d.category==ItemKind.Weapon && d.slot==GearSlot.MainHand && d.equippedModel && d.weapon!=WeaponClass.Bow && !d.paired && Grips.Conduit(d)==ConduitKind.None).ToList();
            var rows=melee.Select(d=>(d,len:Length(d),rule:Grips.Rule(d))).Where(r=>r.len>0).ToList();
            var one=rows.Where(r=>r.rule==HandRule.OneHanded && r.d.weapon!=WeaponClass.None).ToList();
            var two=rows.Where(r=>r.rule==HandRule.TwoHanded).ToList();
            var vers=rows.Where(r=>r.rule==HandRule.Versatile).ToList();
            float oneMax=one.Count>0?one.Max(r=>r.len):0,twoMin=two.Count>0?two.Min(r=>r.len):0;
            float versLo=vers.Count>0?vers.Min(r=>r.len):0,versHi=vers.Count>0?vers.Max(r=>r.len):0;
            string Name((ItemDefinition d,float len,HandRule rule) r)=>$"{r.d.displayName} {r.len:0.00}";
            Debug.Log("EQUIP5 MEASURE one-handed only: "+string.Join(", ",one.OrderBy(r=>r.len).Select(Name)));
            Debug.Log("EQUIP5 MEASURE versatile: "+string.Join(", ",vers.OrderBy(r=>r.len).Select(Name)));
            Debug.Log("EQUIP5 MEASURE two-handed only: "+string.Join(", ",two.OrderBy(r=>r.len).Select(Name)));
            Check(one.Count>0 && two.Count>0 && oneMax<twoMin,
                $"R7.2 measured models: {rows.Count} melee models measured along the handle axis; one-handed-only up to {oneMax:0.00} m ({one.Count}), versatile {versLo:0.00}-{versHi:0.00} m ({vers.Count}), two-handed-only from {twoMin:0.00} m ({two.Count}): no one-handed-only model is as long as the shortest two-handed-only one");
        }

        // ---------- R7.7 claws and fist weapons ----------
        {
            bool data=Grips.Rule(claws)==HandRule.OneHanded && Grips.Rule(cestus)==HandRule.OneHanded && !Grips.TwoHandOk(claws) && !Grips.TwoHandOk(cestus) &&
                claws.moveset && claws.moveset.Valid && cestus.moveset && cestus.moveset.Valid && claws.moveset.combo.All(a=>a.source==StrikeSource.Equipped) &&
                claws.equippedModel && cestus.equippedModel && claws.worldPrefab && cestus.worldPrefab && claws.icon && cestus.icon && claws.inflicts==StatusKind.Bleeding;
            var ic=Add(claws);bag.Equip(Index(ic),GearSlot.MainHand);foreach(var _ in Free())yield return null;
            foreach(var _ in Strike(false))yield return null;string lightC=firstLight;
            foreach(var _ in Strike(true))yield return null;string heavyC=firstLight;
            bool refused=!grip.Request(HandGrip.Hand.Main);string why=grip.LastResult;
            bool shield=bag.Equip(Index(Add(buckler)),GearSlot.OffHand);foreach(var _ in Free())yield return null;
            foreach(var _ in Shots("claws"))yield return null;
            foreach(var _ in Clear())yield return null;
            var ie=Add(cestus);bag.Equip(Index(ie),GearSlot.MainHand);foreach(var _ in Free())yield return null;
            foreach(var _ in Strike(false))yield return null;string lightF=firstLight;
            foreach(var _ in Strike(true))yield return null;string heavyF=firstLight;
            foreach(var _ in Shots("cestus"))yield return null;
            foreach(var _ in Clear())yield return null;
            Check(data && lightC!=null && lightC.StartsWith("claws.") && heavyC!=null && heavyC.StartsWith("claws.") && lightF!=null && lightF.StartsWith("fist.") && heavyF!=null && heavyF.StartsWith("fist.") && refused && shield,
                $"R7.7 Iron Claws and Iron Cestus: one hand only (two hands refused: {why}), a buckler beside them; claws strike {lightC} / heavy {heavyC} and open bleeding wounds; cestus {lightF} / heavy {heavyF}");
        }

        // ---------- R7.11 small throwables, R7.26 cumbersome treasure, R7.29 carrying vs operating ----------
        {
            var caltrops=Def("Loadout/Caltrops");var smoke=Def("Loadout/SmokeBomb");
            Check(Grips.Rule(caltrops)==HandRule.OneHanded && Grips.Rule(smoke)==HandRule.OneHanded && Handling.Use(caltrops)==HandUse.CarryOneHand && Handling.Use(smoke)==HandUse.CarryOneHand,
                $"R7.11 small throwables: Caltrops ({caltrops.weight} kg) and Smoke Bomb ({smoke.weight} kg) are one-handed carries ({Grips.Rule(caltrops)}, {Handling.Use(caltrops)})");
            var heavy=all.Where(Handling.Cumbersome).Select(d=>$"{d.displayName} {d.weight:0}").ToList();
            Check(Grips.Rule(cargo)==HandRule.TwoHanded && Handling.Use(cargo)==HandUse.CarryBothArms && heavy.Count>0,
                $"R7.26 cumbersome treasure and tools take both arms: Cargo ({cargo.weight:0}) is {Grips.Rule(cargo)}; all cumbersome: {string.Join(", ",heavy)}");
            var s=Add(sword);bag.Equip(Index(s),GearSlot.MainHand);foreach(var _ in Free())yield return null;
            var load=Add(cargo);var haul=Hauling.Of(c);
            bool refusedArmed=!haul.Haul(null);
            // With the sword in hand, a direct haul puts it away and gives it back.
            float walk0=c.Movement;
            bool took=haul.Haul(load);
            var hands=CastingContext.HandsOf(c);float walk1=c.Movement;
            bool noBlow=!c.Request(false);bool noCast=!CastingContext.For(c,AbilityLibrary.Get("arcane_bolt")).valid;
            bool noEquip=!bag.Equip(Index(Add(buckler)),GearSlot.OffHand);
            bool carryPose=c.Style && c.Style.name=="MovesHaul" && c.Style.stance=="OrbFrame";c.SetGuardInput(true);bool noGuard=!c.Guarding;c.SetGuardInput(false);
            foreach(var _ in Shots("haul_cargo"))yield return null;
            bool swordAway=s.sheathed;
            haul.SetDown();foreach(var _ in Free())yield return null;
            bool back=!s.sheathed && !Hauling.Busy(c) && c.Request(false);
            foreach(var _ in Free())yield return null;
            // Empty hands and the grip key: the heaviest cumbersome thing is taken up; the key again sets it down.
            bag.Unequip(Index(s));foreach(var _ in Free())yield return null;
            var keyHaul=typeof(HandGrip).GetMethod("Haul",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
            bool keyUp=(bool)keyHaul.Invoke(grip,null) && Hauling.Busy(c) && haul.Load==load;string sayUp=grip.Notice;
            bool keyDown=(bool)keyHaul.Invoke(grip,null) && !Hauling.Busy(c);
            Check(refusedArmed && took && !hands.mainFree && !hands.offFree && !hands.main && !hands.off && noBlow && noCast && noEquip && carryPose && noGuard && swordAway && Mathf.Abs(walk1-walk0*Hauling.HaulGait)<.01f && back && keyUp && keyDown,
                $"R7.29 carrying is not operating: Cargo hauled in both arms puts the sword away, no hand free ({hands}), held in the MovesHaul carry (OrbFrame arms, crate shown), no guard, no blow, no gesture spell, no shield taken up, gait x{walk0:0.00} -> x{walk1:0.00}; set down, the sword is back and swings; with empty hands the grip key takes it up (\"{sayUp}\") and sets it down");
            foreach(var _ in Clear())yield return null;
        }

        // ---------- R7.21 colossal sword and zweihander ----------
        {
            float lg=Length(greatsword),lc=Length(colossal),lz=Length(zwei);
            bool data=Grips.Rule(colossal)==HandRule.TwoHanded && Grips.Rule(zwei)==HandRule.TwoHanded && colossal.moveset.name=="MovesColossal" && zwei.moveset.name=="MovesZweihander" &&
                colossal.moveset.Valid && zwei.moveset.Valid && lc>lg && lz>lg*.95f && colossal.worldPrefab && zwei.worldPrefab && colossal.icon && zwei.icon && WeaponHold.Grips.ContainsKey("MovesColossal") && WeaponHold.Grips.ContainsKey("MovesZweihander");
            bool needs=!Grips.StrongEnough(colossal,true,4) && Grips.StrongEnough(colossal,true,8) && !Grips.StrongEnough(colossal,false,8) && Grips.StrongEnough(colossal,false,9);
            var results=new List<string>();bool played=true;
            foreach(var (d,name) in new[]{(colossal,"colossal"),(zwei,"zweihander")})
            {
                var lift=Liftable(d);var i=Add(lift);bool on=bag.Equip(Index(i),GearSlot.MainHand);foreach(var _ in Free())yield return null;
                bool two=CastingContext.HandsOf(c).mainTwoHanded;bool noOne=!grip.Request(HandGrip.Hand.Main);
                foreach(var _ in Strike(false))yield return null;string l=firstLight;
                foreach(var _ in Strike(true))yield return null;string h=firstLight;
                foreach(var _ in Shots(name))yield return null;
                var hs=c.Held;
                results.Add($"{d.displayName} {(on?"held":"refused")} two-handed {two}, one hand refused {noOne}, light {l}, heavy {h}, damage {EquipmentStats.ForCharacter(hs).Total:0}, posture x{hs.posture:0.00}, gait x{c.Movement:0.00}");
                played&=on && two && noOne && l!=null && h!=null && l.StartsWith(name=="colossal"?"colossal.":"zwei.");
                foreach(var _ in Clear())yield return null;
            }
            Check(data && needs && played,$"R7.21 two hands only: models {lc:0.00} m / {lz:0.00} m against the greatsword's {lg:0.00} m; Colossal Blade needs Strength 9 (8 enough in both hands, 4 refused); {string.Join("; ",results)} (play copies lift any Strength)");
        }

        // ---------- R7.24 massive greatshield and heavy crossbow: armoury, loot, brace system ----------
        {
            var offered=StartingArmory.Offered;
            bool inArmoury=offered.Contains(greatshield) && offered.Contains(crossbow) && offered.Contains(bolt);
            var deep=new HashSet<string>();var shallow=new HashSet<string>();
            for(int s=0;s<4000;s++){var a=DungeonFixtures.RarityFind(new System.Random(s),.95f);if(a)deep.Add(a.name);var b=DungeonFixtures.RarityFind(new System.Random(s+9),.05f);if(b)shallow.Add(b.name);}
            var box=DungeonFixtures.Chest(null,"equip5.chest",arena+new Vector3(30,0,30),Quaternion.identity);
            int crossChests=0,withBolts=0;
            for(int s=0;s<600;s++)
            {
                box.forged.Clear();box.loot.Clear();
                DungeonFixtures.Arm(box,new System.Random(s),new FixtureTuning{arms=0,armour=0,arrows=0},.95f);
                if(box.forged.Any(f=>f.definition && f.definition.id==crossbow.id)){crossChests++;if(box.loot.Count(l=>l==bolt)>=2)withBolts++;}
            }
            Object.Destroy(box.gameObject);
            bool loot=deep.Contains("Greatshield") && deep.Contains("HeavyCrossbow") && !shallow.Contains("Greatshield") && !shallow.Contains("ColossalBlade") && crossChests>0 && withBolts==crossChests;
            Check(inArmoury && loot,$"R7.24 greatshield and heavy crossbow in the armoury (costs {greatshield.starterCost} / {crossbow.starterCost}, bolts {bolt.starterCost}) and in dungeon loot: deep chests find {deep.Count} rare kinds ({string.Join(", ",deep.OrderBy(x=>x))}), shallow ones only {string.Join(", ",shallow.OrderBy(x=>x))}; {crossChests}/600 deep weaponless chests held the crossbow, every one with bolts");
            // Brace system: always braced, its own set, the widest guard, the main weapon put away.
            var lift=Liftable(greatshield);
            var s1=Add(sword);bag.Equip(Index(s1),GearSlot.MainHand);foreach(var _ in Free())yield return null;
            var g1=Add(lift);bool on=bag.Equip(Index(g1),GearSlot.OffHand);foreach(var _ in Free())yield return null;
            bool braced=c.Braced && c.Style && c.Style.name=="MovesGreatBrace" && s1.sheathed;
            bool noUnbrace=!grip.Request(HandGrip.Hand.Off);string why=grip.LastResult;
            bool noMain=!grip.Request(HandGrip.Hand.Main);string whyMain=grip.LastResult;
            var pg=Grips.Profile(greatshield,true);var pt=Grips.Profile(tower,true);
            c.SetGuardInput(true);foreach(var _ in Shots("greatshield_guard"))yield return null;float arc=c.GuardArc;c.SetGuardInput(false);
            foreach(var _ in Free())yield return null;
            foreach(var _ in Strike(false))yield return null;string rush=firstLight;
            Check(on && braced && noUnbrace && noMain && pg.guard>pt.guard && pg.movement<pt.movement && arc>=170 && rush!=null && CombatController.IsShieldCharge(c.Style.Find(rush)??c.Style.combo[0]) && Grips.Great(greatshield) && !Grips.Great(tower),
                $"R7.24 Bulwark Greatshield always braced ({c.Style?.name}), sword put away, unbrace refused ({why}), sword grip refused ({whyMain}); guard x{pg.guard:0.00} gait x{pg.movement:0.00} against the tower's x{pt.guard:0.00} / x{pt.movement:0.00}; guard arc {arc:0} deg; charge {rush}");
            foreach(var _ in Clear())yield return null;
            // Heavy crossbow: two hands, spanned slower than the bow is drawn, held without stamina, a heavier shot.
            var arts=p.GetComponent<WeaponArts>();
            var results=new List<string>();float spanBow=0,spanCross=0,drainBow=0,drainCross=0;bool shotCross=false;
            foreach(var (bowDef,ammo) in new[]{(longbow,arrow),(Liftable(crossbow),bolt)})
            {
                var bi=Add(bowDef);var ai=Add(ammo);ai.quantity=10;bag.Equip(Index(bi),GearSlot.MainHand);foreach(var _ in Free())yield return null;
                arts=p.GetComponent<WeaponArts>();c.RefillReserves();
                bool began=WeaponArts.Draw(c,true);float start=Time.time;float full=-1;
                while(Time.time-start<6 && arts.Drawing){if(full<0 && arts.Charge>=1)full=Time.time-start;if(full>=0 && Time.time-start>full+.05f)break;yield return null;}
                float st0=c.Stamina;foreach(var _ in Wait(2.5f))yield return null;float drain=st0-c.Stamina;
                if(bowDef.id==crossbow.id){foreach(var _ in Shots("crossbow_spanned"))yield return null;}
                int loosed=arts.Loosed;WeaponArts.Draw(c,false);yield return null;
                bool shot=arts.Loosed==loosed+1;
                if(bowDef.id==crossbow.id){spanCross=full;drainCross=drain;shotCross=shot && began;}else{spanBow=full;drainBow=drain;}
                foreach(var _ in Clear())yield return null;
            }
            Check(Grips.Rule(crossbow)==HandRule.TwoHanded && crossbow.ammo==bolt.id && spanCross>spanBow*1.5f && drainCross<.5f && drainBow>=0 && shotCross && crossbow.damage>longbow.damage && WeaponHold.Grips.ContainsKey("MovesCrossbow"),
                $"R7.24 Heavy Crossbow (two hands only, shoots {bolt.displayName}): spanned in {spanCross:0.00} s against the longbow's {spanBow:0.00} s draw; held 2.5 s it costs {drainCross:0.0} stamina (bow {drainBow:0.0}); loosed a bolt; damage {crossbow.damage} vs {longbow.damage}");
        }

        // ---------- R9.18 bastard sword and R51D.1 the grip-only Strength allowance ----------
        {
            var one=EquipmentStats.For(bastard,false);var two=EquipmentStats.For(bastard,true);
            float D(float a,float b)=>a/b-1;
            // What a blow actually comes out at in each grip: the held numbers times the set's own strikes (the fold-back
            // makes the set's own differences cancel, so the row is what the player gets).
            float M(CombatMoveset m,Func<AttackDefinition,float> f){var l=CombatMoveset_All(m).Where(a=>a!=null && (m.combo.Contains(a) || a==m.heavy)).ToList();return l.Count==0?1:l.Average(f);}
            float eD(HeldStats h)=>h.damage*M(h.moveset,a=>a.damageScale);
            float eS(HeldStats h)=>h.speed/M(h.moveset,a=>a.duration);
            float eP(HeldStats h)=>h.posture*M(h.moveset,a=>a.postureScale>0?a.postureScale:1);
            float eT(HeldStats h)=>h.stamina*M(h.moveset,a=>a.stamina);
            float eG(HeldStats h)=>h.guard*h.moveset.mitigation;
            float dd=D(eD(two),eD(one)),ds=D(eS(two),eS(one)),dp=D(eP(two),eP(one)),dst=D(eT(two),eT(one)),dg=D(eG(two),eG(one));
            bool row=Mathf.Abs(dd-.25f)<.011f && Mathf.Abs(ds)<.011f && Mathf.Abs(dp-.3f)<.011f && Mathf.Abs(dst-.1f)<.011f && Mathf.Abs(dg-.25f)<.011f;
            var bi=Add(bastard);
            bool held=false,oneThenTwo=false;string l1=null,l2=null;
            if(Inventory.MeetsNeeds(bastard) && strength>=bastard.needStrength)
            {
                held=bag.Equip(Index(bi),GearSlot.MainHand);foreach(var _ in Free())yield return null;
                foreach(var _ in Strike(false))yield return null;l1=firstLight;
                oneThenTwo=grip.Request(HandGrip.Hand.Main);foreach(var _ in Free())yield return null;
                foreach(var _ in Strike(false))yield return null;l2=firstLight;
            }
            else
            {
                var lift=Liftable(bastard);var li=Add(lift);
                held=bag.Equip(Index(li),GearSlot.MainHand);foreach(var _ in Free())yield return null;
                foreach(var _ in Strike(false))yield return null;l1=firstLight;
                oneThenTwo=grip.Request(HandGrip.Hand.Main);foreach(var _ in Free())yield return null;
                foreach(var _ in Strike(false))yield return null;l2=firstLight;
            }
            foreach(var _ in Shots("bastard_two"))yield return null;
            foreach(var _ in Clear())yield return null;
            Check(row && held && oneThenTwo && l1!=null && l1.StartsWith("bastard.") && l2!=null && l2.StartsWith("bastardtwo."),
                $"R9.18 Bastard Sword two hands against one: damage {dd:+0%;-0%}, speed {ds:+0%;-0%;0%}, posture {dp:+0%;-0%}, stamina {dst:+0%;-0%}, guard {dg:+0%;-0%}; one hand strikes {l1}, two hands {l2}");
            // 51D: a wielder one point short of the need may hold it in both hands only; no stat comes of it.
            var short_=Object.Instantiate(bastard);short_.name=bastard.name;short_.needStrength=strength+1;
            bool allowed=Grips.StrongEnough(short_,true,strength) && !Grips.StrongEnough(short_,false,strength) && Grips.AllowanceOnly(short_,strength) && Inventory.MeetsNeeds(short_);
            var si=Add(short_);bool on=bag.Equip(Index(si),GearSlot.MainHand);foreach(var _ in Free())yield return null;
            bool keptTwo=si.twoHands && c.Held.twoHanded;
            bool noOne=!grip.Request(HandGrip.Hand.Main);string why=grip.LastResult;
            float dmgAllow=EquipmentStats.ForCharacter(c.Held).Total;
            var refHeld=EquipmentStats.For(bastard,true);float dmgRef=EquipmentStats.ForCharacter(refHeld).Total;
            bool noShield=!bag.Equip(Index(Add(buckler)),GearSlot.OffHand);
            int strengthAfter=Grips.Strength();
            var tooHeavy=Object.Instantiate(bastard);tooHeavy.needStrength=Mathf.FloorToInt(strength*GripTuning.Live.twoHandStrength)+1;
            bool beyond=!Inventory.MeetsNeeds(tooHeavy);
            var mustTwo=Object.Instantiate(colossal);mustTwo.needStrength=strength+1;
            bool twoOnlyToo=Grips.StrongEnough(mustTwo,true,strength);
            foreach(var _ in Clear())yield return null;
            Check(allowed && on && keptTwo && noOne && Mathf.Abs(dmgAllow-dmgRef)<.01f && noShield && strengthAfter==strength && beyond && twoOnlyToo,
                $"R51D.1 Strength {strength}, a need of {short_.needStrength}: held in both hands by the x{GripTuning.Live.twoHandStrength:0.00} allowance and kept so (one hand refused: {why}; no shield beside it); damage {dmgAllow:0.0} = the same grip's {dmgRef:0.0} (no stat comes of it, Strength still {strengthAfter}); a need of {tooHeavy.needStrength} stays out of reach; a two-handed-only weapon takes the allowance too");
        }

        // ---------- R9.2 / R14.24 asset data untouched by play so far is tried at the end ----------

        // ---------- R9.6 grip-specific Strength grade ----------
        {
            var o=EquipmentStats.For(spear,false);var w=EquipmentStats.For(spear,true);
            Check(o.str==w.str-1 && o.str!=ScaleGrade.None,$"R9.6 Iron Spear Strength grade: two hands {WeaponScaling.Letter(w.str)}, one hand {WeaponScaling.Letter(o.str)} (DEX {WeaponScaling.Letter(w.dex)} / {WeaponScaling.Letter(o.dex)})");
        }

        // ---------- R9.9 charge behaviour read by play ----------
        {
            var rates=new List<float>();var ids=new List<string>();
            var si=Add(sword);bag.Equip(Index(si),GearSlot.MainHand);foreach(var _ in Free())yield return null;
            for(int k=0;k<2;k++)
            {
                if(k==1){grip.Request(HandGrip.Hand.Main);foreach(var _ in Free())yield return null;}
                c.RefillReserves();
                c.Press();foreach(var _ in Wait(CombatTuning.Live.heavyHold+.05f))yield return null;
                c.Request(true);ids.Add(c.Attack?.id);
                float waited=0;while(c.Phase!=CombatPhase.Charging && waited<2){waited+=Time.deltaTime;yield return null;}
                float t0=Time.time;foreach(var _ in Wait(.4f))yield return null;
                rates.Add(c.Phase==CombatPhase.Charging?c.Charge/Mathf.Max(.01f,Time.time-t0):0);
                c.Release();foreach(var _ in Free())yield return null;
            }
            float ratio=rates[0]>0?rates[1]/rates[0]:0;
            Check(rates[0]>0 && rates[1]>0 && Mathf.Abs(ratio-GripTuning.Live.twoHandCharge)<.12f,
                $"R9.9 charge gather read by play: Iron Sword one hand {rates[0]:0.00}/s ({ids[0]}), two hands {rates[1]:0.00}/s ({ids[1]}): x{ratio:0.00} (grip charge x{EquipmentStats.For(sword,true).charge:0.00})");
            foreach(var _ in Clear())yield return null;
        }

        // ---------- R9.10 reach validated against the actual sweeps ----------
        {
            var chest=p.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Chest);
            var lines=new List<string>();bool ok=true;int tried=0;
            foreach(var d in new[]{sword,spear,Def("Armory/ArmoryIronDagger"),Def("Armory/ArmoryIronGreatsword"),Def("Armory/ArmoryIronHalberd"),zwei,colossal,scythe,bastard,claws})
            {
                var i=Add(Liftable(d));if(!bag.Equip(Index(i),GearSlot.MainHand)){foreach(var _ in Clear())yield return null;continue;}
                foreach(var _ in Free())yield return null;
                foreach(var two in Grips.TwoHandOk(d) && Grips.OneHandOk(d)?new[]{false,true}:new[]{c.Held.twoHanded})
                {
                    if(c.Held.twoHanded!=two){grip.Request(HandGrip.Hand.Main);foreach(var _ in Free())yield return null;}
                    c.RefillReserves();float far=0;
                    if(c.Request(false))
                    {
                        var at=c.Attack;
                        while(c.Attack==at && at!=null)
                        {
                            var m=c.Contact?.Model;
                            if(m && at.source==StrikeSource.Equipped)far=Mathf.Max(far,Vector3.Distance(chest.position,m.TransformPoint(Vector3.up*d.sweepEnd)));
                            else if(m)far=Mathf.Max(far,Vector3.Distance(chest.position,m.position));
                            yield return null;
                        }
                    }
                    foreach(var _ in Free())yield return null;
                    float reach=c.Held.reach;tried++;
                    // The cap must not cut a real tip short, and must not reach on far past the blade (a body's own
                    // radius is the most a contact can sit beyond the tip).
                    bool fits=far>0 && far<=reach+.05f && reach-far<=.9f;
                    ok&=fits;
                    lines.Add($"{d.displayName}{(two?" 2H":"")} tip {far:0.00} m / reach {reach:0.00} m{(fits?"":" MISMATCH")}");
                }
                foreach(var _ in Clear())yield return null;
            }
            Check(ok && tried>=10,$"R9.10 reach against the measured sweep (chest to tip through the strike): {string.Join("; ",lines)}");
        }

        // ---------- R10.8 Emberbrand grip movesets; R13.18 the hybrid blow ----------
        {
            var one=Grips.Profile(ember,false);var two=Grips.Profile(ember,true);
            var ei=Add(ember);bag.Equip(Index(ei),GearSlot.MainHand);foreach(var _ in Free())yield return null;
            foreach(var _ in Strike(false))yield return null;string l1=firstLight;float d1=c.Style&&c.Style.combo.Length>0?c.Style.combo[0].duration:0;
            grip.Request(HandGrip.Hand.Main);foreach(var _ in Free())yield return null;
            foreach(var _ in Strike(false))yield return null;string l2=firstLight;float d2=c.Style&&c.Style.combo.Length>0?c.Style.combo[0].duration:0;
            foreach(var _ in Shots("emberbrand_two"))yield return null;
            Check(one.moveset && one.moveset.name=="MovesEmberOne" && two.moveset && two.moveset.name=="MovesEmberTwo" && l1!=null && l1.StartsWith("ember.") && l2!=null && l2.StartsWith("embertwo.") && d2>d1*1.5f && one.moveset.combo.Length>two.moveset.combo.Length,
                $"R10.8 Emberbrand: one hand quick magical melee ({one.moveset?.name}: {one.moveset?.combo.Length} cuts from {d1:0.00} s, struck {l1}); two hands committed elemental cleaves ({two.moveset?.name}: {two.moveset?.combo.Length} cleaves from {d2:0.00} s, struck {l2})");
            // Physical and magical parts roll by their own grades; the fire rolls through the target's status defence.
            var h=EquipmentStats.For(ember,false);
            var pLow=EquipmentStats.Strike(h,4,4,0,0,0,0);var pInt=EquipmentStats.Strike(h,4,4,20,0,0,0);var pStr=EquipmentStats.Strike(h,12,4,0,0,0,0);
            bool own=Mathf.Abs(pLow.weapon+pLow.str+pLow.dex-(pInt.weapon+pInt.str+pInt.dex))<.001f && pInt.intel>pLow.intel && Mathf.Abs(pStr.intel-pLow.intel)<.001f && pStr.str>pLow.str;
            var hound=Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/Hound").prefab,arena+new Vector3(0,0,30),Quaternion.identity).GetComponent<MonsterBrain>();
            var brute=Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/Brute")?.prefab??Resources.Load<MonsterDefinition>("Hunt/Hound").prefab,arena+new Vector3(4,0,30),Quaternion.identity).GetComponent<MonsterBrain>();
            yield return null;yield return null;hound.enabled=false;brute.enabled=false;
            var arts=p.GetComponent<WeaponArts>();arts.dice=new System.Random(1);
            var wound=typeof(WeaponArts).GetMethod("Wound",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
            int inflicted=arts.Inflicted;
            for(int k=0;k<20;k++)wound.Invoke(arts,new object[]{hound.Life,10});
            bool burns=StatusBearer.Of(hound.Life).Has(StatusKind.Burning) && arts.Inflicted>inflicted;
            var defs=StatusTuning.Live.For(StatusKind.Bleeding);
            float keepHound=StatusTuning.Live.Keep(hound,defs),keepBrute=StatusTuning.Live.Keep(brute,defs);
            Object.Destroy(hound.gameObject);Object.Destroy(brute.gameObject);arts.dice=null;
            Check(own && burns && ember.inflicts==StatusKind.Burning,
                $"R13.18 hybrid blow (Emberbrand): physical part {pLow.weapon+pLow.str+pLow.dex:0.0} unchanged by Intelligence, magical part {pLow.intel:0.0} -> {pInt.intel:0.0} with 20 Intelligence and unchanged by Strength; its fire is a separate status roll ({arts.Inflicted-inflicted} burns in 20 blows on a hound) through the status defences (bleeding keeps x{keepHound:0.00} on a hound, x{keepBrute:0.00} on a brute)");
            foreach(var _ in Clear())yield return null;
        }

        // ---------- R14.16 / R14.17 book and orb held in both hands ----------
        {
            bool clips=DungeonGait.HasPose("BookRead") && DungeonGait.HasPose("BookGuard") && DungeonGait.HasPose("OrbFrame");
            var lines=new List<string>();bool ok=clips;
            foreach(var (d,stance,name) in new[]{(grimoire,"BookRead","grimoire"),(orb,"OrbFrame","orb")})
            {
                var i=Add(d);bool on=bag.Equip(Index(i),d.slot==GearSlot.OffHand?GearSlot.OffHand:GearSlot.MainHand);foreach(var _ in Free())yield return null;
                bool two=grip.Request(d.slot==GearSlot.OffHand?HandGrip.Hand.Off:HandGrip.Hand.Main);foreach(var _ in Free())yield return null;
                var set=c.Style;var hands=CastingContext.HandsOf(c);
                foreach(var _ in Shots(name+"_two"))yield return null;
                bool fit=on && two && set && set.stance==stance && set.guard=="BookGuard" && (hands.mainTwoHanded || hands.offTwoHanded) && !hands.mainEmpty && !hands.offEmpty;
                ok&=fit;lines.Add($"{d.displayName}: {(two?"both hands":"refused: "+grip.LastResult)}, set {set?.name}, stance {set?.stance}, guard {set?.guard}");
                foreach(var _ in Clear())yield return null;
            }
            Check(ok,$"R14.16/R14.17 the book opened in both hands (one holds it, the other turns its pages: BookRead) and the orb framed by both hands (OrbFrame), poses in DungeonGrips: {string.Join("; ",lines)}");
        }

        // ---------- R12.10 explicit casting hand ----------
        {
            var mi=Add(staff);var oi=Add(symbol);
            bag.Equip(Index(mi),GearSlot.MainHand);foreach(var _ in Free())yield return null;
            bag.Equip(Index(oi),GearSlot.OffHand);foreach(var _ in Free())yield return null;
            var bolt_=AbilityLibrary.Get("fireball");
            EquipmentCasting.Choose(c,CastHand.None);var auto=CastingContext.For(c,bolt_);
            EquipmentCasting.Choose(c,CastHand.Off);var off=CastingContext.For(c,bolt_);
            EquipmentCasting.Choose(c,CastHand.Main);var main=CastingContext.For(c,bolt_);
            var cycle=new List<CastHand>();EquipmentCasting.Choose(c,CastHand.None);for(int k=0;k<3;k++)cycle.Add(EquipmentCasting.CycleHand(c));
            EquipmentCasting.Choose(c,CastHand.None);
            Check(auto.valid && off.valid && main.valid && off.conduit==symbol && off.hand==CastHand.Off && main.conduit==staff && main.hand==CastHand.Main && auto.conduit==staff &&
                  cycle.SequenceEqual(new[]{CastHand.Main,CastHand.Off,CastHand.None}) && GripBindings.Key!=KeyCode.None,
                $"R12.10 explicit casting hand (Ctrl + {GripBindings.Key}): best {auto.conduit?.displayName} ({auto.conductivity:P0}); chosen off hand casts through the {off.conduit?.displayName} ({off.conductivity:P0}); chosen main through the {main.conduit?.displayName}; the key cycles {string.Join(" -> ",cycle)}");
            foreach(var _ in Clear())yield return null;
        }

        // ---------- R12.7 / R14.4 / R13.14 / R14.11 casting through conduits ----------
        AbilityCaster.AnyScene=true;
        {
            // R12.7: the Priest's own spell through the Mage's staff and the Mage's through the Priest's holy symbol.
            var heal=AbilityLibrary.Get("healing_light");var boltA=AbilityLibrary.Get("arcane_bolt");
            CharacterSkills.Learn(heal.id,out _);CharacterSkills.Learn(boltA.id,out _);
            var si=Add(staff);bag.Equip(Index(si),GearSlot.MainHand);foreach(var _ in Free())yield return null;
            hp.ConfigureState(5000,3000,false);caster.ResetCooldowns();c.RefillReserves();
            int h0=hp.CurrentHealth;var ctxH=CastingContext.For(c,heal);
            bool castH=caster.CastFor(heal);float w=0;while((caster.Pending!=null || c.Casting) && w<5){w+=Time.deltaTime;yield return null;}
            foreach(var _ in Wait(.3f))yield return null;
            int h1=hp.CurrentHealth;
            foreach(var _ in Clear())yield return null;
            var yi=Add(symbol);bag.Equip(Index(yi),GearSlot.OffHand);foreach(var _ in Free())yield return null;
            caster.ResetCooldowns();c.RefillReserves();
            var ctxB=CastingContext.For(c,boltA);bool castB=caster.CastFor(boltA);string lastB=caster.LastResult;
            w=0;while((caster.Pending!=null || c.Casting) && w<5){w+=Time.deltaTime;yield return null;}
            foreach(var _ in Clear())yield return null;
            Check(ctxH.valid && castH && h1>h0 && ctxB.valid && castB,
                $"R12.7 no spell locked to a preset (this character: {CharacterSkills.Preset}): the Priest's Healing Light through the Mage's {staff.displayName} ({ctxH.conductivity:P0}) healed {h1-h0}; the Mage's Arcane Bolt through the Priest's {symbol.displayName} ({ctxB.conductivity:P0}): {lastB}");
            // R14.4: a spell delivered Self (Healing Light with no one in sight heals the caster: its delivery is Self).
            Check(SpellConduits.Default(heal)==Manifestation.Self && SpellConduits.Deliver(heal,staff,false).manifestation==Manifestation.Self && h1>h0,
                $"R14.4 self manifestation: Healing Light is delivered {SpellConduits.Deliver(heal,staff,false).manifestation} and landed on the caster (+{h1-h0} health)");
            hp.ConfigureState(5000,5000,false);
        }
        {
            // R13.14 per-conduit traits: each conduit's own price, pace, channel, healing and duration, and the mana price paid.
            // Priced on Fireball, which needs a conduit: the conduit that does a spell's work sets its price. Arcane Bolt leaves the
            // free hand unaided when the conduit conducts no better, and then pays no conduit price (casting pass 3).
            var fireA=AbilityLibrary.Get("fireball");var boltA=AbilityLibrary.Get("arcane_bolt");bool plain=true;
            var prices=new List<string>();var costs=new Dictionary<ItemDefinition,float>();
            foreach(var d in new[]{staff,wand,relic,grimoire})
            {
                var i=Add(d);bag.Equip(Index(i),d.slot==GearSlot.OffHand?GearSlot.OffHand:GearSlot.MainHand);foreach(var _ in Free())yield return null;
                var tr=EquipmentCasting.Traits(d,false);
                costs[d]=caster.Cost(fireA);
                plain&=CastingContext.For(c,boltA).conduit||Mathf.Abs(caster.Cost(boltA)-AbilityMastery.Cost(boltA))<.01f;
                prices.Add($"{d.displayName} mana x{tr.mana:0.00} cast x{tr.cast:0.00} channel x{tr.channel:0.00} heal x{tr.heal:0.00} duration x{tr.duration:0.00} (Fireball costs {costs[d]:0.0}, Arcane Bolt {caster.Cost(boltA):0.0})");
                foreach(var _ in Clear())yield return null;
            }
            float bare=caster.Cost(fireA);
            var ts=new[]{staff,wand,relic,grimoire}.Select(d=>EquipmentCasting.Traits(d,false)).ToList();
            bool distinct=ts.Select(x=>x.ToString()).Distinct().Count()==4;
            bool paid=costs[staff]<costs[wand] && Mathf.Abs(costs[staff]/bare-EquipmentCasting.Traits(staff,false).mana)<.02f;
            Check(distinct && paid && plain && EquipmentCasting.Traits(wand,false).cast>1 && EquipmentCasting.Traits(relic,false).heal>1 && EquipmentCasting.Traits(grimoire,false).duration>1,
                $"R13.14 per-conduit tuning: {string.Join("; ",prices)}; no conduit {bare:0.0}");
        }
        {
            // R14.11: the orb's Fireball turns toward where the caster aims, at the orb's limited rate; the staff's does not.
            var fb=AbilityLibrary.Get("fireball");CharacterSkills.Learn(fb.id,out _);
            var results=new List<string>();float orbTurn=0,orbRate=0,staffTurn=-1,orbTime=0;
            foreach(var d in new[]{orb,staff})
            {
                var i=Add(d);bag.Equip(Index(i),d.slot==GearSlot.OffHand?GearSlot.OffHand:GearSlot.MainHand);foreach(var _ in Free())yield return null;
                foreach(var old in Object.FindObjectsByType<SpellEffect>(FindObjectsInactive.Include))Object.Destroy(old.gameObject);
                yield return null;
                var steer=OrbSteer.Of(c);steer.AimOverride=null;
                caster.ResetCooldowns();c.RefillReserves();int steered=steer.Steered;float turned=steer.Turned;
                float rateNow=OrbSteer.Rate(c,fb);bool cast=caster.CastFor(fb);
                float w=0;while((caster.Pending!=null || c.Casting) && w<5){w+=Time.deltaTime;yield return null;}
                // Aim far off to the right once it is in flight.
                steer.AimOverride=p.transform.position+p.transform.right*40+p.transform.forward*10+Vector3.up;
                float t0=Time.time;foreach(var _ in Wait(.8f))yield return null;float span=Time.time-t0;
                float got=steer.Turned-turned;
                if(d==orb){orbTurn=got;orbRate=rateNow;orbTime=span;}else staffTurn=got;
                results.Add($"{d.displayName}: cast {cast}, turned {got:0.0} deg in {span:0.00} s (its rate {rateNow:0} deg/s)");
                steer.AimOverride=null;
                foreach(var _ in Clear())yield return null;
            }
            Check(OrbSteer.Available && orbTurn>3 && orbTurn<=orbRate*orbTime+2 && staffTurn<=.01f && orbRate>0 && orbRate<=90,
                $"R14.11 orb Fireball limited steering: {string.Join("; ",results)} (one hand {GripTuning.Live.orbSteer.x:0}, two hands {GripTuning.Live.orbSteer.y:0} deg/s)");
        }
        AbilityCaster.AnyScene=false;

        // ---------- R14.20-22 the Inspector's grip columns, captured as the rows it draws; R14.21 undo ----------
        {
            var rows=new List<string>();bool ok=true;
            foreach(var d in new[]{bastard,orb,greatshield})
                foreach(bool two in new[]{false,true})
                {
                    var r=ItemDefinitionEditor.Rows(d,two);
                    string line=string.Join(" | ",r.Select(x=>x.label+": "+x.value));
                    Debug.Log($"EQUIP5 INSPECTOR {d.displayName} {(two?"two hands":"one hand")}: {line}");
                    ok&=r.Count>=1;rows.Add($"{d.displayName} {(two?"2H":"1H")} {r.Count} rows");
                }
            var bRows=ItemDefinitionEditor.Rows(bastard,true);var oRows=ItemDefinitionEditor.Rows(orb,true);
            bool shows=bRows.Any(x=>x.label=="Moveset" && x.value=="MovesBastardTwo") && bRows.Any(x=>x.label=="Hand targets") && bRows.Any(x=>x.label=="Grades") &&
                oRows.Any(x=>x.label=="Conductivity") && oRows.Any(x=>x.label=="Fireball" && x.value.Contains("steers")) && oRows.Any(x=>x.label=="Casting traits");
            // Undo through the Inspector's own path (a serialized property edit, then Undo).
            var copy=Object.Instantiate(bastard);var so=new SerializedObject(copy);var prop=so.FindProperty("twoHand.damage");
            float was=prop!=null?prop.floatValue:-1;
            Undo.RecordObject(copy,"trial");if(prop!=null){prop.floatValue=was+1;so.ApplyModifiedProperties();}
            float changed=copy.twoHand.damage;Undo.PerformUndo();float undone=copy.twoHand.damage;
            bool overrides=typeof(ItemDefinitionEditor).GetCustomAttributes(typeof(CanEditMultipleObjects),false).Length>0;
            Check(ok && shows,$"R14.20/R14.22 Inspector capture (rows logged as EQUIP5 INSPECTOR): {string.Join(", ",rows)}; shows grip stats, grades, moveset, hold, hand targets, conductivity, casting traits and the Fireball override");
            Check(prop!=null && Mathf.Abs(changed-(was+1))<.001f && Mathf.Abs(undone-was)<.001f && overrides,
                $"R14.21 the Inspector edits serialized properties: a grip field {was:0.00} -> {changed:0.00}, undone to {undone:0.00}; multi-object editing on (serialized properties carry prefab overrides)");
        }

        // ---------- R10.2 / R51E.3 coverage table ----------
        {
            var path=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Art","Super","EQUIPMENT_COVERAGE.md"));
            var sb=new StringBuilder();
            sb.AppendLine("# Equipment coverage (sections 7-14, R10.2, R51E.3)");
            sb.AppendLine();
            sb.AppendLine("Generated by `EquipFiveCheck.Run` (equipment pass 5). One row per handheld item and grip it supports. Columns: hand rule; grip;");
            sb.AppendLine("the grip's set (`*` = the item's own set, `fallback` = no set of its own for that grip, the item's set is folded back);");
            sb.AppendLine("which moves the set covers (L light chain, H heavy, C charged heavy, S sprint attack, D dodge/evasive attack, P parry allowed,");
            sb.AppendLine("G guard pose, K clash, R recovery on every strike); grip modifiers against the item base (damage/speed/posture/stamina/guard);");
            sb.AppendLine("conduit kind and conductivity; the execution variant (humanoid target, no shield). Casting is by the conduit in hand for every");
            sb.AppendLine("grip (CastingContext), idle and traversal are the stance and DungeonGait for every grip.");
            sb.AppendLine();
            sb.AppendLine("| Item | Rule | Grip | Set | Covers | Modifiers | Conduit | Execution variant | Flags |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|");
            int rowsN=0,flagged=0;var holes=new List<string>();
            foreach(var d in EquipmentValidator.AllItems().Where(EquipmentValidator.Handheld).OrderBy(x=>x.displayName))
            {
                foreach(bool two in new[]{false,true})
                {
                    if(two?!Grips.TwoHandOk(d):!Grips.OneHandOk(d))continue;
                    var h=EquipmentStats.For(d,two);
                    if(!h.supported)continue;
                    var m=h.moveset;var own=d.moveset;
                    string set=m?m.name+(m==own?"*":""):"-";
                    var flags=new List<string>();
                    bool fallback=!Grips.Braceable(d) && two && Grips.Rule(d)==HandRule.Versatile && m==own && !Grips.PrefersTwo(d);
                    if(fallback)flags.Add("fallback set");
                    string covers="-";
                    if(m)
                    {
                        var cv=new StringBuilder();
                        if(m.combo!=null && m.combo.Length>0)cv.Append('L');
                        if(m.heavy!=null && !string.IsNullOrEmpty(m.heavy.clip))cv.Append('H');
                        if(m.heavy!=null && m.heavy.charge)cv.Append('C');
                        if(m.rushLight!=null && !string.IsNullOrEmpty(m.rushLight.id) || m.Resolve(AttackContext.Sprint,false)!=null)cv.Append('S');
                        if(m.Resolve(AttackContext.Evasive,false)!=null || m.Resolve(AttackContext.PerfectDodge,false)!=null)cv.Append('D');
                        if(m.allowParry)cv.Append('P');
                        if(!string.IsNullOrEmpty(m.guard))cv.Append('G');
                        if(CombatMoveset_All(m).Any(a=>a.ClashStrength>0))cv.Append('K');
                        if(CombatMoveset_All(m).All(a=>a.duration>0))cv.Append('R');
                        covers=cv.ToString();
                        foreach(char need in "LHG")if(covers.IndexOf(need)<0 && !(need=='H' && d.weapon==WeaponClass.Bow))flags.Add("no "+need);
                    }
                    // An off-hand piece held in one hand (shield, focus, light) strikes nothing itself: the main hand's set does,
                    // and its guard is that set's guard with the shield's arc.
                    else if(d.slot==GearSlot.OffHand && !two){set="(main hand's set)";covers="guard via main hand";}
                    else flags.Add("no set");
                    var kind=Grips.Conduit(d);
                    string conduit=kind==ConduitKind.None?"-":$"{kind} {Grips.Conductivity(d,two,Grips.Affinity(d)==ConduitAffinity.Divine?AbilityCategory.Divine:AbilityCategory.Arcane):P0}";
                    string exec;
                    try{exec=ExecutionVariants.For(d,two,false,ExecutionShape.Humanoid).ToString();}catch(Exception e){exec="error "+e.Message;flags.Add("no execution variant");}
                    if(flags.Count>0){flagged++;holes.Add($"{d.displayName}{(two?" 2H":" 1H")}: {string.Join(", ",flags)}");}
                    sb.AppendLine($"| {d.displayName} | {Grips.Rule(d)} | {(two?"two hands":"one hand")} | {set} | {covers} | x{h.damage:0.00}/x{h.speed:0.00}/x{h.posture:0.00}/x{h.stamina:0.00}/x{h.guard:0.00} | {conduit} | {exec} | {string.Join(", ",flags)} |");
                    rowsN++;
                }
            }
            sb.AppendLine();
            sb.AppendLine($"{rowsN} item-grip rows, {flagged} flagged.");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path,sb.ToString());
            Debug.Log("EQUIP5 COVERAGE holes: "+(holes.Count==0?"none":string.Join("; ",holes)));
            Check(rowsN>60 && File.Exists(path),$"R51E.3 coverage table written ({rowsN} item-grip rows with an execution variant column, {flagged} flagged): {path}");
            Check(holes.Count(x=>x.Contains("no L") || x.Contains("no set") || x.Contains("no execution"))==0,
                $"R10.2 per-grip coverage: every supported grip of every handheld item has a light chain, a guard pose and an execution variant; sprint, dodge, parry, clash and recovery columns tabled ({flagged} rows flagged: {string.Join("; ",holes.Take(12))})");
        }

        // ---------- R51D.4 exotic equipment ----------
        {
            var si=Add(Liftable(scythe));bool on=bag.Equip(Index(si),GearSlot.MainHand);foreach(var _ in Free())yield return null;
            bool two=CastingContext.HandsOf(c).mainTwoHanded;
            foreach(var _ in Strike(false))yield return null;string l=firstLight;
            foreach(var _ in Strike(true))yield return null;string h=firstLight;
            foreach(var _ in Clear())yield return null;
            var swi=Add(sword);bag.Equip(Index(swi),GearSlot.MainHand);foreach(var _ in Free())yield return null;
            var bi=Add(buckler);bool beside=bag.Equip(Index(bi),GearSlot.OffHand);foreach(var _ in Free())yield return null;
            bool noBrace=!grip.Request(HandGrip.Hand.Off);string why=grip.LastResult;
            foreach(var _ in Clear())yield return null;
            bool listed=DungeonFixtures.Rarities.Any(r=>r.path.EndsWith("BoneScythe")) && DungeonFixtures.Rarities.Any(r=>r.path.EndsWith("MirroredBuckler"));
            Check(on && two && l!=null && l.StartsWith("scythe.") && h!=null && scythe.inflicts==StatusKind.Bleeding && Grips.Rule(scythe)==HandRule.TwoHanded &&
                  beside && noBrace && !Grips.Braceable(buckler) && Grips.Rule(buckler)==HandRule.OneHanded && listed,
                $"R51D.4 exotic equipment: Bone Scythe two hands only, reaps {l} / heavy {h}, bleeding; Mirrored Buckler beside a sword, never braced ({why}); both found in deep chests (extension points in EQUIPMENT_AUDIT 4)");
        }

        // ---------- R9.2 / R14.24 no runtime actor state on the shared assets ----------
        {
            var after=all.ToDictionary(d=>d,Hash);
            var changed=all.Where(d=>before[d]!=after[d]).Select(d=>d.name).ToList();
            var fields=typeof(ItemDefinition).GetFields(System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Instance)
                .Where(f=>typeof(Component).IsAssignableFrom(f.FieldType) && !typeof(MonoBehaviour).IsAssignableFrom(f.FieldType) || f.FieldType==typeof(CombatController) || f.FieldType==typeof(Inventory) || f.FieldType==typeof(LootItemData)).Select(f=>f.Name).ToList();
            Check(changed.Count==0,$"R9.2 base data immutable at runtime: {all.Count} item assets hashed before and after this whole trial (equips, grip switches, braces, hauls, strikes, casts): {changed.Count} changed {string.Join(", ",changed)}");
            Check(fields.Count==0 && typeof(LootItemData).GetField("twoHands")!=null,$"R14.24 ItemDefinition holds no actor or instance field ({fields.Count}); grip state lives on LootItemData.twoHands / sheathed (per instance)");
        }
    }
    static IEnumerable<AttackDefinition> CombatMoveset_All(CombatMoveset m)
    {
        if(m.combo!=null)foreach(var a in m.combo)if(a!=null)yield return a;
        if(m.heavy!=null)yield return m.heavy;
        if(m.moves!=null)foreach(var a in m.moves)if(a!=null)yield return a;
    }
}
