using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Sections 7-14 trial: grips, profiles, Magic Conduits, the resolver and the validator, on the combat lab's player.
//   Unity -batchmode -executeMethod GripCheck.Run     prints "GRIP results N checks, M failures"
// Also prints the equipment coverage ("GRIP ITEM") and spell requirement ("GRIP SPELL") tables.
[InitializeOnLoad]
public static class GripCheck
{
    const string Key="Grip.batch";
    static IEnumerator job;
    static int frame=-1,count,errors;
    static GripCheck(){EditorApplication.update+=Tick;}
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
            if(Time.time>120)throw new TimeoutException();
            job??=Steps();
            if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        SessionState.SetString(Key,"");
        Debug.Log($"GRIP results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static void Check(bool ok,string what){count++;if(!ok)errors++;Debug.Log("GRIP "+(ok?"PASS ":"FAIL ")+what);}
    static bool Near(float a,float b,float e=.001f)=>Mathf.Abs(a-b)<=e;
    static ItemDefinition Def(string path){var d=Resources.Load<ItemDefinition>(path);if(!d)throw new Exception("missing "+path);return d;}
    static float Mean(CombatMoveset m,Func<AttackDefinition,float> f)
    {
        var all=m.combo.Where(a=>a!=null).ToList();if(m.heavy!=null)all.Add(m.heavy);return all.Average(f);
    }

    static void Data()
    {
        var items=EquipmentValidator.AllItems().Where(EquipmentValidator.Handheld).OrderBy(i=>i.name).ToList();
        int bad=0,kept=0,once=0,fold=0;
        var misses=new List<string>();
        foreach(var i in items)
        {
            var rule=Grips.Rule(i);
            var one=EquipmentStats.For(i,false);var two=EquipmentStats.For(i,true);
            foreach(var h in new[]{one,two})
            {
                if(!h.supported)continue;
                var pw=EquipmentStats.ForCharacter(h);
                if(!float.IsFinite(pw.Total) || pw.Total<0 || !(h.speed>0) || !(h.stamina>0) || !(h.posture>0) || !(h.recovery>0) || !(h.reach>0) || !(h.guard>0)){bad++;misses.Add(i.name);}
            }
            // Migration: an item that could be held in one hand keeps its base numbers as its one-handed profile.
            if(rule!=HandRule.TwoHanded)
            {
                var g=WeaponScaling.Of(i);
                if(one.supported && Near(one.damage,1) && Near(one.speed,i.speed) && Near(one.stamina,i.stamina) && Near(one.posture,i.posture) && Near(one.recovery,i.recovery) &&
                   Near(one.reach,i.reach) && one.str==g.str && one.dex==g.dex && (i.category!=ItemKind.Weapon || one.moveset==i.moveset))kept++;
                else misses.Add(i.name+" 1H");
            }
            else
            {
                // Two-handed only: its designed base performance, once.
                if(!one.supported && two.supported && Near(two.damage,1) && Near(two.speed,i.speed) && Near(two.stamina,i.stamina) && two.moveset==i.moveset)once++;
                else misses.Add(i.name+" 2H-only");
            }
            // A two-handed combo set never adds a hidden bonus on top of the profile.
            if(rule==HandRule.Versatile && two.supported && two.moveset && i.moveset && two.moveset!=i.moveset)
            {
                var p=Grips.Profile(i,true);
                bool ok=Near(two.damage*Mean(two.moveset,a=>a.damageScale),p.damage*Mean(i.moveset,a=>a.damageScale),.002f) &&
                        Near(two.stamina*Mean(two.moveset,a=>a.stamina),i.stamina*p.stamina*Mean(i.moveset,a=>a.stamina),.01f) &&
                        Near(Mean(two.moveset,a=>a.duration)/two.speed,Mean(i.moveset,a=>a.duration)/(i.speed*p.attackSpeed),.002f) &&
                        Near(two.posture*Mean(two.moveset,a=>a.postureScale>0?a.postureScale:1),i.posture*p.posture*Mean(i.moveset,a=>a.postureScale>0?a.postureScale:1),.002f);
                if(ok)fold++;else misses.Add(i.name+" fold");
            }
            string Cond(bool t){var p=Grips.Profile(i,t);return !p.supported?"-":Grips.IsConduit(i)?$"{p.conductivity:P0}":"";}
            Debug.Log($"GRIP ITEM {i.name} | {i.id} | {rule}{(i.paired?" (pair)":"")} | 1H {(one.supported?$"dmg x{one.damage:0.00} spd x{one.speed:0.00} {one.moveset?.name}":"-")} | 2H {(two.supported?$"dmg x{two.damage:0.00} spd x{two.speed:0.00} sta x{two.stamina:0.00} pos x{two.posture:0.00} grd x{two.guard:0.00} {two.moveset?.name}":"-")} | {Grips.Conduit(i)} {Grips.Affinity(i)} | {Cond(false)} / {Cond(true)}");
        }
        int versatile=items.Count(i=>Grips.Rule(i)==HandRule.Versatile);
        int canOne=items.Count(i=>Grips.Rule(i)!=HandRule.TwoHanded),onlyTwo=items.Count(i=>Grips.Rule(i)==HandRule.TwoHanded);
        Check(items.Count>=30 && bad==0,$"final stats are finite and positive for every grip of all {items.Count} hand items{(bad>0?" - "+string.Join(", ",misses):"")}");
        Check(kept==canOne,$"migration: {kept}/{canOne} one-hand-capable items keep their base numbers and moveset as the one-handed profile{(kept<canOne?" - "+string.Join(", ",misses):"")}");
        Check(once==onlyTwo,$"{once}/{onlyTwo} two-handed-only items get their base performance once, no one-handed grip");
        Check(fold==versatile && versatile>=10,$"{fold}/{versatile} versatile items: the two-handed combo set's own scale, timing and stamina are folded back so only the profile's percentages apply");
        // Section 9 table on the real swords: two hands on the arming sword is +10% damage, +15% posture, +15% guard.
        var arming=Def("Armory/ArmoryIronSword");var a2=EquipmentStats.For(arming,true);var p2=Grips.Profile(arming,true);
        Check(Near(p2.damage,1.10f) && Near(p2.posture,1.15f) && Near(p2.guard,1.15f) && Near(a2.posture,arming.posture*1.15f*a2.foldPosture) && a2.moveset && a2.moveset.name=="MovesGreatsword",
            $"Iron Sword two-handed: damage x{p2.damage:0.00}, posture x{a2.posture:0.00}, guard x{p2.guard:0.00}, moves {a2.moveset?.name}");
        var w1=EquipmentStats.ForCharacter(EquipmentStats.For(arming,false));var w2=EquipmentStats.ForCharacter(a2);
        Check(Near(w1.weapon,arming.damage) && Near(w2.weapon,arming.damage*a2.damage) && Near(w2.Total-w2.weapon-w2.Attributes,0),$"one damage line: {w1} | {w2}");
        var katana=Def("Armory/ArmoryIronKatana");var longsword=Def("Armory/ArmoryIronLongsword");
        Check(!Near(Grips.Profile(katana,true).attackSpeed,Grips.Profile(longsword,true).attackSpeed) && !Near(Grips.Profile(katana,true).damage,Grips.Profile(longsword,true).damage),
            "two swords of the same family have their own two-handed profiles (katana and longsword)");
        Check(Grips.Rule(Def("Armory/ArmoryIronRapier"))==HandRule.OneHanded && Grips.Rule(Def("Loadout/Torch"))==HandRule.OneHanded && Grips.Rule(Def("Loadout/Greatsword"))==HandRule.TwoHanded && Grips.Rule(Def("Loadout/Longbow"))==HandRule.TwoHanded && Grips.Rule(Def("Loadout/Staff"))==HandRule.Versatile,
            "hand rules: rapier and torch one hand, greatsword and bow two, staff either");

        // Conductivity is applied once: base + attribute x conductivity.
        Check(Near(EquipmentStats.SpellPower(.4f,1.2f,0),1.48f) && Near(60*EquipmentStats.SpellPower(40/60f,1.2f,0),108) && Near(60*EquipmentStats.SpellPower(40/60f,.75f,0),90),
            "spell power: base 60 + 40 x 120% = 108, x 75% = 90 (the spec's worked example)");
        var staff=Def("Loadout/Staff");var appr=Def("Armory/ArmoryApprenticeStaff");
        Check(Near(Grips.Conductivity(staff,false,AbilityCategory.Arcane),.85f) && Near(Grips.Conductivity(staff,true,AbilityCategory.Arcane),1) &&
              Near(Grips.Conductivity(appr,false,AbilityCategory.Arcane),.85f) && Near(Grips.Conductivity(appr,true,AbilityCategory.Arcane),1) &&
              Near(Grips.Conductivity(Def("Loadout/Symbol"),false,AbilityCategory.Divine),1) && Grips.Conductivity(Def("Armory/ArmoryIronSword"),false,AbilityCategory.Arcane)==0,
            "section 13 table on the real items: both apprentice staffs 85/100%, seal 100%, an ordinary sword is no conduit");

        // Spell requirements.
        var spells=AbilityLibrary.All.Where(a=>a.category!=AbilityCategory.Martial).ToList();
        var dependent=spells.Where(a=>SpellConduits.Need(a)!=ConduitNeed.None).ToList();
        foreach(var a in AbilityLibrary.All)
            Debug.Log($"GRIP SPELL {a.id} | {a.category} | {a.requirement} | {SpellConduits.Need(a)} {(SpellConduits.Need(a)==ConduitNeed.Specific?string.Join("/",SpellConduits.Kinds(a)):"")} | {SpellConduits.Default(a)} | staff1H {SpellConduits.Deliver(a,staff,false).manifestation} staff2H {SpellConduits.Deliver(a,staff,true).manifestation} mace {SpellConduits.Deliver(a,Def("Loadout/Mace"),false).manifestation} seal {SpellConduits.Deliver(a,Def("Loadout/Symbol"),false).manifestation}");
        var kinds=items.Select(Grips.Conduit).Where(k=>k!=ConduitKind.None).Distinct().ToList();
        var shares=kinds.Select(k=>(k,share:dependent.Count(a=>SpellConduits.Need(a)!=ConduitNeed.Specific || SpellConduits.Kinds(a).Contains(k))/(float)dependent.Count)).ToList();
        Check(dependent.Count>0 && shares.All(s=>s.share>=.8f),"every conduit kind in the game casts 80% or more of the conduit-dependent spells: "+string.Join(", ",shares.Select(s=>$"{s.k} {s.share:P0}")));
        Check(spells.Count(a=>SpellConduits.Need(a)==ConduitNeed.None)>=4 && SpellConduits.Need(AbilityLibrary.Get("arcane_bolt"))==ConduitNeed.None && SpellConduits.Need(AbilityLibrary.Get("healing_light"))==ConduitNeed.None,
            "starting spells (Arcane Bolt, Healing Light), minor lights and utilities need no conduit");

        // Validator over every item asset.
        var found=EquipmentValidator.ValidateAll(out int n);
        foreach(var x in found)Debug.Log("GRIP VALIDATE "+x);
        Check(found.Count(x=>x.error)==0,$"validator over all {n} item assets: {found.Count(x=>x.error)} errors, {found.Count(x=>!x.error)} warnings");
        // The validator does catch what it is for.
        var broken=ScriptableObject.CreateInstance<ItemDefinition>();
        broken.name="BrokenTest";broken.id="dungeon.Staff";broken.category=ItemKind.Weapon;broken.slot=GearSlot.MainHand;broken.handRule=HandRule.TwoHanded;broken.profilesAuthored=true;
        broken.oneHand=new GripProfile();broken.twoHand=new GripProfile{damage=0,conductivity=1};
        broken.twoHand.manifestations=new[]{new ManifestationOverride{spell="no_such_spell"}};
        var caught=EquipmentValidator.Validate(broken,new HashSet<string>{"dungeon.Staff"});
        Check(caught.Any(f=>f.text.Contains("impossible grip")) && caught.Any(f=>f.text.Contains("duplicate id")) && caught.Any(f=>f.text.Contains("modifier")) &&
              caught.Any(f=>f.text.Contains("unknown spell")) && caught.Any(f=>f.text.Contains("not a Magic Conduit")) && caught.Any(f=>f.text.Contains("no equipped model")) && caught.Any(f=>f.text.Contains("no moveset")),
            "the validator reports impossible grips, duplicate ids, invalid modifiers, unknown spells, stray conductivity and missing references: "+caught.Count);
        Object.DestroyImmediate(broken);
    }

    static IEnumerator Steps()
    {
        EquipmentCasting.Install();
        Data();
        var p=Object.FindAnyObjectByType<PlayerAttack>();
        var c=p.GetComponent<CombatController>();var bag=p.GetComponent<Inventory>();var grip=HandGrip.Of(c);
        int changed=0;
        CastingContext.Changed+=a=>{if(a==c)changed++;};
        var sword=Def("Armory/ArmoryIronSword");var staff=Def("Loadout/Staff");var shield=Def("Loadout/Ward");
        var symbol=Def("Loadout/Symbol");var mace=Def("Loadout/Mace");var great=Def("Loadout/Greatsword");
        var fireball=AbilityLibrary.Get("fireball");var bolt=AbilityLibrary.Get("arcane_bolt");var heal=AbilityLibrary.Get("healing_light");var raise=AbilityLibrary.Get("resurrection");
        bag.ClearItems();
        foreach(var d in new[]{sword,staff,shield,symbol,mace,great})bag.AddItem(d.Create());
        float t;
        int Index(ItemDefinition d)=>bag.items.FindIndex(i=>i.definition==d);
        LootItemData E(ItemDefinition d)=>bag.items.First(i=>i.definition==d);
        t=0;while(!c.CanInteract && t<3){t+=Time.deltaTime;yield return null;}
        Check(bag.Equip(Index(sword),GearSlot.MainHand),"the sword goes in the main hand");
        t=0;while(!c.CanInteract && t<3){t+=Time.deltaTime;yield return null;}
        Check(bag.Equip(Index(staff),GearSlot.OffHand) && E(staff).offHand,"the staff, a main-hand conduit, is carried in the off hand beside it");
        t=0;while(grip.Busy && t<3){t+=Time.deltaTime;yield return null;}
        float weight=bag.currentWeight;int stacks=bag.items.Count;
        string State()
        {
            var h=CastingContext.HandsOf(c);
            return $"{h} | weapon {(c.Weapon?c.Weapon.displayName:"-")} {(c.Held.twoHanded?"2H":"1H")} moves {c.Style.name} | stowed {(c.Contact.StowedModel?c.Contact.StowedModel.name:"-")} offModel {(c.Contact.OffModel?c.Contact.OffModel.name:"-")}";
        }
        bool Pair()
        {
            var h=CastingContext.HandsOf(c);
            return h.main==sword && h.off==staff && !h.mainTwoHanded && !h.offTwoHanded && c.Weapon==sword && !c.Held.twoHanded && c.Style==sword.moveset &&
                   !E(staff).sheathed && !E(sword).sheathed && c.Contact.OffModel && !c.Contact.StowedModel;
        }
        bool SwordTwo()
        {
            var h=CastingContext.HandsOf(c);
            return h.main==sword && h.mainTwoHanded && h.off==null && !h.offFree && !h.mainFree && c.Weapon==sword && c.Held.twoHanded && c.Style.name=="MovesGreatsword" &&
                   E(staff).sheathed && E(staff).equipped && !c.Contact.OffModel && c.Contact.StowedModel;
        }
        bool StaffTwo()
        {
            var h=CastingContext.HandsOf(c);
            return h.off==staff && h.offTwoHanded && h.main==null && c.Weapon==staff && c.Held.twoHanded && c.Style.name=="MovesSpear" &&
                   E(sword).sheathed && E(sword).equipped && c.Contact.StowedModel;
        }
        Check(Pair(),"start: sword + staff: "+State());
        var ctx=CastingContext.For(c,fireball);
        Check(ctx.valid && ctx.conduit==staff && ctx.hand==CastHand.Off && !ctx.twoHanded && Near(ctx.conductivity,.85f) && ctx.manifestation==Manifestation.Projectile,
            $"Fireball through the one-handed staff in the off hand: {ctx.hand} {ctx.conductivity:P0} {ctx.manifestation}");
        float heldWas=c.Held.damage;int shot=0;
        System.IO.Directory.CreateDirectory("Logs/Combat/Grip");
        CombatLabCheck.Capture(p.playerCamera,"Grip/0_pair",p.transform.position+Vector3.up*1.05f+p.transform.forward*.15f,p.transform.eulerAngles.y+145,1.15f);
        // The spec's sequence: pair, two-handed sword, pair, two-handed staff, two-handed sword, pair.
        var steps=new (HandGrip.Hand hand,Func<bool> want,string name)[]{
            (HandGrip.Hand.Main,SwordTwo,"two-handed sword"),(HandGrip.Hand.Main,Pair,"original pair"),(HandGrip.Hand.Off,StaffTwo,"two-handed staff"),
            (HandGrip.Hand.Main,SwordTwo,"two-handed sword"),(HandGrip.Hand.Main,Pair,"original pair")};
        foreach(var s in steps)
        {
            bool took=grip.Request(s.hand);
            // The swap happens once, at acceptance; the body then spends the change-of-gear moment and cannot strike.
            bool switching=c.Phase==CombatPhase.Switching && !c.CanInteract;
            t=0;while(grip.Busy && t<3){t+=Time.deltaTime;yield return null;}
            // Captures of each grip from the front left (Logs/Combat/Grip in the Unity copy), after the blend has settled.
            for(int k=0;k<12;k++)yield return null;
            System.IO.Directory.CreateDirectory("Logs/Combat/Grip");
            CombatLabCheck.Capture(p.playerCamera,$"Grip/{++shot}_{s.name.Replace(' ','_')}",p.transform.position+Vector3.up*1.05f+p.transform.forward*.15f,p.transform.eulerAngles.y+145,1.15f);
            Check(took && switching && s.want(),$"{(s.hand==HandGrip.Hand.Main?"main":"off")} grip -> {s.name}: {State()}");
            if(s.name=="two-handed sword" && s.hand==HandGrip.Hand.Main && heldWas>0)
            {
                var f=CastingContext.For(c,fireball);var b=CastingContext.For(c,bolt);
                Check(!f.valid && f.reason=="The Magic Conduit is stowed" && !b.valid && b.reason=="Both hands are on the weapon",
                    $"stowed staff casts nothing ({f.reason}); a gesture spell finds no free hand ({b.reason})");
                Check(Near(c.Held.damage,Grips.Profile(sword,true).damage*c.Held.foldDamage) && c.Held.damage>heldWas,$"the two-handed profile is what combat reads (x{c.Held.damage:0.00} after the moveset fold)");
                heldWas=-1;
            }
            if(s.name=="two-handed staff")
            {
                var f=CastingContext.For(c,fireball);var dl=EquipmentCasting.Delivery(c,fireball);
                Check(f.valid && f.conduit==staff && f.twoHanded && Near(f.conductivity,1f) && f.manifestation==Manifestation.Area && Near(dl.radius,1.5f),
                    $"braced staff: Fireball at {f.conductivity:P0} as a bigger blast ({dl})");
            }
        }
        Check(Near(bag.currentWeight,weight) && bag.items.Count==stacks && bag.items.Count(i=>i.equipped)==2,$"no item gained, lost or duplicated by five switches ({bag.items.Count} stacks, {bag.currentWeight:0.#} lb)");
        Check(changed>=5,$"CastingContext.Changed raised on every switch ({changed})");

        // A request during a committed strike is never applied mid-strike: buffered, then taken once the body is free or dropped.
        t=0;while(!c.CanInteract && t<3){t+=Time.deltaTime;yield return null;}
        bool swung=c.Request(false);
        bool asked=grip.Request(HandGrip.Hand.Main);
        bool clean=true;var attack=c.Attack;
        t=0;
        while(c.Attack!=null && t<3){if(c.Held.twoHanded)clean=false;t+=Time.deltaTime;yield return null;}
        Check(swung && !asked && attack!=null && clean,"during a strike the grip is buffered, the strike runs to its end in the old grip (no recovery cancel)");
        t=0;while((grip.Busy || grip.LastResult=="Buffered") && t<1){t+=Time.deltaTime;yield return null;}
        Check(grip.Dropped>=1 || c.Held.twoHanded,$"after the strike the buffered request is taken or dropped, never both ({grip.LastResult}, dropped {grip.Dropped})");
        if(c.Held.twoHanded){grip.Request(HandGrip.Hand.Main);t=0;while(grip.Busy && t<3){t+=Time.deltaTime;yield return null;}}

        // A shield: two-handing the sword stows it and its guard goes with it.
        Check(bag.Unequip(Index(staff)) && !E(staff).offHand,"the staff is put away into the pack");
        t=0;while(!c.CanInteract && t<3){t+=Time.deltaTime;yield return null;}
        Check(bag.Equip(Index(shield),GearSlot.OffHand),"a shield on the off arm");
        t=0;while(grip.Busy && t<3){t+=Time.deltaTime;yield return null;}
        float guard=bag.BlockBonus;bool shielded=c.Shielded;
        Check(!grip.Request(HandGrip.Hand.Off) && grip.LastResult.Contains("one hand"),$"a shield cannot be taken in both hands ({grip.LastResult})");
        grip.Request(HandGrip.Hand.Main);t=0;while(grip.Busy && t<3){t+=Time.deltaTime;yield return null;}
        Check(guard>0 && shielded && bag.BlockBonus<guard-.0001f && !c.Shielded && E(shield).sheathed,$"stowed shield grants nothing: guard {guard:P0} -> {bag.BlockBonus:P0}, shielded {shielded} -> {c.Shielded}");
        // Removing the stowed item: the pair comes back with only what is still carried.
        Check(bag.Unequip(Index(shield)) && !E(shield).equipped && !E(shield).sheathed && !E(sword).twoHands && !c.Held.twoHanded,"unequipping the stowed shield leaves the sword in one hand, nothing stuck stowed");
        t=0;while(!c.CanInteract && t<3){t+=Time.deltaTime;yield return null;}

        // A mandatory two-handed item reserves both hands.
        Check(bag.Equip(Index(great),GearSlot.MainHand),"the greatsword in hand");
        t=0;while(grip.Busy && t<3){t+=Time.deltaTime;yield return null;}
        var hg=CastingContext.HandsOf(c);
        Check(hg.mainTwoHanded && !hg.offFree && !grip.Request(HandGrip.Hand.Main) && !bag.Equip(Index(symbol),GearSlot.OffHand) && E(great).equipped && !E(symbol).equipped,
            $"the greatsword always takes both hands: grip refused ({grip.LastResult}), the seal cannot go beside it");
        bag.Unequip(Index(great));t=0;while(!c.CanInteract && t<3){t+=Time.deltaTime;yield return null;}

        // Conductivity never stacks across hands: a blessed mace and a staff give the better one, not the sum.
        bag.Equip(Index(mace),GearSlot.MainHand);t=0;while(!c.CanInteract && t<3){t+=Time.deltaTime;yield return null;}
        bag.Equip(Index(staff),GearSlot.OffHand);t=0;while(grip.Busy && t<3){t+=Time.deltaTime;yield return null;}
        ctx=CastingContext.For(c,fireball);
        Check(ctx.valid && ctx.conduit==staff && Near(ctx.conductivity,.85f),$"mace + staff: Fireball takes the staff's 85%, not the mace's added on ({ctx.conductivity:P0} via {ctx.conduit?.displayName})");
        float mult=EquipmentStats.SpellPower(c,fireball,ctx,1.4f);
        Check(Near(mult,1.34f),$"spell power with attribute share 40% and 85% conductivity is x{mult:0.00}: conductivity once, the staff's old flat +20% gone");
        bag.Unequip(Index(staff));t=0;while(!c.CanInteract && t<3){t+=Time.deltaTime;yield return null;}
        ctx=CastingContext.For(c,fireball);
        Check(ctx.valid && ctx.conduit==mace && ctx.manifestation==Manifestation.Melee && Near(ctx.conductivity,.75f*Grips.OffAffinity),$"the blessed mace alone delivers Fireball as a fiery arc at {ctx.conductivity:P0} (divine conduit, arcane spell)");
        bag.Unequip(Index(mace));t=0;while(!c.CanInteract && t<3){t+=Time.deltaTime;yield return null;}

        // A seal in the off hand of an empty-handed priest.
        bag.Equip(Index(symbol),GearSlot.OffHand);t=0;while(!c.CanInteract && t<3){t+=Time.deltaTime;yield return null;}
        var f2=CastingContext.For(c,fireball);var h2=CastingContext.For(c,heal);var r2=CastingContext.For(c,raise);var dl2=EquipmentCasting.Delivery(c,fireball);
        Check(f2.valid && f2.conduit==symbol && f2.manifestation==Manifestation.Projectile && Near(dl2.speed,1.5f) && h2.valid && r2.valid && r2.conduit==symbol,
            $"seal: Fireball is a quick spark ({dl2}), healing and the resurrection rite work through it");
        bag.Unequip(Index(symbol));t=0;while(!c.CanInteract && t<3){t+=Time.deltaTime;yield return null;}
        var f3=CastingContext.For(c,fireball);var b3=CastingContext.For(c,bolt);var r3=CastingContext.For(c,raise);
        Check(!f3.valid && f3.reason=="Needs a Magic Conduit in hand" && b3.valid && Near(b3.conductivity,1) && !r3.valid && r3.reason.StartsWith("Needs"),
            $"empty hands: Arcane Bolt casts unaided, Fireball and the rite do not ({f3.reason}; {r3.reason})");
        bag.ClearItems();
    }
}
