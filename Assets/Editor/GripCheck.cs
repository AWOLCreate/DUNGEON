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
        int bad=0,kept=0,once=0,fold=0,folds=0,prefer=0;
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
            if(Grips.PrefersTwo(i))
            {
                // Authored for two hands, now versatile: two hands is the base, once; one hand is the table row taken back off.
                var row=GripTuning.Live.Find(i);var p1=Grips.Profile(i,false);
                if(two.supported && Near(two.damage,1) && Near(two.speed,i.speed) && two.moveset==i.moveset && one.supported && row!=null &&
                   Near(p1.damage*(1+row.damage),1) && Near(p1.posture*(1+row.posture),1) && one.moveset && one.moveset!=i.moveset)prefer++;
                else misses.Add(i.name+" prefer-two");
            }
            // Migration: an item that could be held in one hand keeps its base numbers as its one-handed profile (its own
            // one-handed move list where it has one, folded back to the same averages).
            else if(rule!=HandRule.TwoHanded)
            {
                var g=WeaponScaling.Of(i);
                if(one.supported && Near(one.damage,one.foldDamage) && Near(one.speed,i.speed*one.foldSpeed) && Near(one.stamina,i.stamina*one.foldStamina) && Near(one.recovery,i.recovery) &&
                   Near(one.reach,i.reach) && one.str==g.str && one.dex==g.dex && (i.category!=ItemKind.Weapon || one.moveset==i.moveset || one.moveset==Grips.Moves(Grips.OneHandMoveset(i))))kept++;
                else misses.Add(i.name+" 1H");
            }
            else
            {
                // Two-handed only: its designed base performance, once.
                // A massive greatshield (two hands only) is always braced: its one grip is the braced profile and set, not its
                // base numbers (pass 5, R7.24).
                if(Grips.Great(i)){if(!one.supported && two.supported && two.moveset && two.moveset.name=="MovesGreatBrace")once++;else misses.Add(i.name+" 2H-only brace");}
                else if(!one.supported && two.supported && Near(two.damage,1) && Near(two.speed,i.speed) && Near(two.stamina,i.stamina) && two.moveset==i.moveset)once++;
                else misses.Add(i.name+" 2H-only");
            }
            // A grip's own combo set never adds a hidden bonus on top of the profile.
            foreach(bool t2 in new[]{false,true})
            {
                var h=t2?two:one;
                if(!h.supported || !h.moveset || !i.moveset || h.moveset==i.moveset)continue;
                folds++;
                var p=Grips.Profile(i,t2);
                bool ok=Near(h.damage*Mean(h.moveset,a=>a.damageScale),p.damage*Mean(i.moveset,a=>a.damageScale),.002f) &&
                        Near(h.stamina*Mean(h.moveset,a=>a.stamina),i.stamina*p.stamina*Mean(i.moveset,a=>a.stamina),.01f) &&
                        Near(Mean(h.moveset,a=>a.duration)/h.speed,Mean(i.moveset,a=>a.duration)/(i.speed*p.attackSpeed),.002f) &&
                        Near(h.posture*Mean(h.moveset,a=>a.postureScale>0?a.postureScale:1),i.posture*p.posture*Mean(i.moveset,a=>a.postureScale>0?a.postureScale:1),.002f);
                if(ok)fold++;else misses.Add(i.name+(t2?" 2H":" 1H")+" fold");
            }
            string Cond(bool t){var p=Grips.Profile(i,t);return !p.supported?"-":Grips.IsConduit(i)?$"{p.conductivity:P0}":"";}
            Debug.Log($"GRIP ITEM {i.name} | {i.id} | {rule}{(i.paired?" (pair)":"")} | 1H {(one.supported?$"dmg x{one.damage:0.00} spd x{one.speed:0.00} {one.moveset?.name}":"-")} | 2H {(two.supported?$"dmg x{two.damage:0.00} spd x{two.speed:0.00} sta x{two.stamina:0.00} pos x{two.posture:0.00} grd x{two.guard:0.00} {two.moveset?.name}":"-")} | {Grips.Conduit(i)} {Grips.Affinity(i)} | {Cond(false)} / {Cond(true)} | stow {Stows.Point(i)}");
        }
        int versatile=items.Count(i=>Grips.Rule(i)==HandRule.Versatile);
        int canOne=items.Count(i=>Grips.Rule(i)!=HandRule.TwoHanded && !Grips.PrefersTwo(i)),onlyTwo=items.Count(i=>Grips.Rule(i)==HandRule.TwoHanded);
        int preferTwo=items.Count(Grips.PrefersTwo);
        Check(items.Count>=40 && bad==0,$"final stats are finite and positive for every grip of all {items.Count} hand items{(bad>0?" - "+string.Join(", ",misses):"")}");
        Check(kept==canOne,$"migration: {kept}/{canOne} one-hand-capable items keep their base numbers as the one-handed profile{(kept<canOne?" - "+string.Join(", ",misses):"")}");
        Check(once==onlyTwo,$"{once}/{onlyTwo} two-handed-only items get their base performance once, no one-handed grip{(once<onlyTwo?" - "+string.Join(", ",misses):"")}");
        Check(prefer==preferTwo && preferTwo>=7,$"{prefer}/{preferTwo} spears, battle axes and war hammers are versatile: two hands is their base, one hand is the section 9 row taken back off, with a one-handed move list{(prefer<preferTwo?" - "+string.Join(", ",misses):"")}");
        Check(fold==folds && versatile>=20,$"{fold}/{folds} grip combo sets of {versatile} versatile items: each set's own scale, timing, stamina and posture are folded back so only the profile's percentages apply");
        // Section 9 table on the real swords: two hands on the arming sword is +10% damage, +15% posture, +15% guard.
        var arming=Def("Armory/ArmoryIronSword");var a2=EquipmentStats.For(arming,true);var p2=Grips.Profile(arming,true);
        Check(Near(p2.damage,1.10f) && Near(p2.posture,1.15f) && Near(p2.guard,1.15f) && Near(a2.posture,arming.posture*1.15f*a2.foldPosture) && a2.moveset && a2.moveset.name=="MovesSwordTwo",
            $"Iron Sword two-handed: damage x{p2.damage:0.00}, posture x{a2.posture:0.00}, guard x{p2.guard:0.00}, moves {a2.moveset?.name}");
        var w1=EquipmentStats.ForCharacter(EquipmentStats.For(arming,false));var w2=EquipmentStats.ForCharacter(a2);
        Check(Near(w1.weapon,arming.damage) && Near(w2.weapon,arming.damage*a2.damage) && Near(w2.Total-w2.weapon-w2.Attributes,0),$"one damage line: {w1} | {w2}");
        var katana=Def("Armory/ArmoryIronKatana");var longsword=Def("Armory/ArmoryIronLongsword");
        Check(!Near(Grips.Profile(katana,true).attackSpeed,Grips.Profile(longsword,true).attackSpeed) && !Near(Grips.Profile(katana,true).damage,Grips.Profile(longsword,true).damage),
            "two swords of the same family have their own two-handed profiles (katana and longsword)");
        Check(Grips.Rule(Def("Armory/ArmoryIronRapier"))==HandRule.OneHanded && Grips.Rule(Def("Loadout/Torch"))==HandRule.OneHanded && Grips.Rule(Def("Loadout/Greatsword"))==HandRule.TwoHanded && Grips.Rule(Def("Loadout/Longbow"))==HandRule.TwoHanded && Grips.Rule(Def("Loadout/Staff"))==HandRule.Versatile,
            "hand rules: rapier and torch one hand, greatsword and bow two, staff either");
        // Section 7 decisions: spears, battle axes, war hammers versatile; a single dagger one-handed beside the pair.
        Check(new[]{"Loadout/Spear","Loadout/Battleaxe","Loadout/Warhammer","Armory/ArmoryIronSpear","Armory/ArmoryIronBattleaxe","Armory/ArmoryIronWarhammer"}.All(x=>Grips.Rule(Def(x))==HandRule.Versatile)
              && Grips.Rule(Def("Armory/ArmoryIronGlaive"))==HandRule.TwoHanded && Grips.Rule(Def("Armory/ArmoryIronHalberd"))==HandRule.TwoHanded && Grips.Rule(Def("Armory/ArmoryIronGreataxe"))==HandRule.TwoHanded,
            "spears, battle axes and war hammers are versatile; glaive, halberd and greataxe stay two-handed");
        Check(Grips.Rule(Def("Loadout/Dirk"))==HandRule.OneHanded && Grips.Rule(Def("Loadout/Dagger"))==HandRule.TwoHanded && Def("Loadout/Dagger").paired,
            "the Iron Dirk is a single one-handed dagger; the Twin Fangs stay a pair");
        // Section 9 rows on the weapons that now have both grips: two hands over one hand is the row, exactly.
        foreach(var (path,d,s,po,st,g) in new[]{("Loadout/Battleaxe",.20f,-.05f,.30f,.15f,.15f),("Loadout/Warhammer",.25f,-.10f,.40f,.20f,.25f),("Loadout/Spear",.12f,.05f,.20f,-.05f,.15f)})
        {
            var it=Def(path);var q1=Grips.Profile(it,false);var q2=Grips.Profile(it,true);
            Check(Near(q2.damage/q1.damage,1+d) && Near(q2.attackSpeed/q1.attackSpeed,1+s) && Near(q2.posture/q1.posture,1+po) && Near(q2.stamina/q1.stamina,1+st) && Near(q2.guard/q1.guard,1+g),
                $"{it.displayName}: two hands over one hand is +{d:P0} damage, {s:+0%;-0%} speed, +{po:P0} posture, {st:+0%;-0%} stamina, +{g:P0} guard");
        }
        // Section 10: each grip its own move list, on new two-handed clips (Art/PhaseVIII/grips.py).
        CombatMoveset M(string n)=>Grips.Moves(n);
        string List(CombatMoveset m)=>string.Join(" ",m.combo.Select(a=>a.id.Substring(a.id.IndexOf('.')+1)))+" / "+m.heavy.id.Substring(m.heavy.id.IndexOf('.')+1);
        var sets=new[]{"MovesSwordTwo","MovesLongsword","MovesLongswordTwo","MovesKatana","MovesKatanaTwo","MovesMaceTwo","MovesStaffTwo","MovesSpearOne","MovesAxeOne","MovesHammerOne","MovesDaggerOne"};
        Check(sets.All(n=>M(n) && M(n).Valid),"grip move lists exist and are valid: "+string.Join(", ",sets.Select(n=>M(n)?$"{n} [{List(M(n))}]":n+" missing")));
        var twoSets=new[]{"MovesSwordTwo","MovesLongswordTwo","MovesKatanaTwo","MovesMaceTwo","MovesStaffTwo"};
        Check(twoSets.All(n=>M(n).combo.Concat(new[]{M(n).heavy}).All(a=>a.clip.StartsWith("Two") || a.clip.StartsWith("Staff"))),
            "every two-handed set's light chain and heavy are newly authored two-handed clips (DungeonGrips.bytes), none borrowed from a one-handed or great weapon");
        var ls1=M("MovesLongsword");var ls2=M("MovesLongswordTwo");var sw1=Grips.Moves("Sword");
        Check(List(ls1).StartsWith("Cut Reverse Thrust") && ls1.parryWindow>sw1.parryWindow && List(ls2).StartsWith("Diagonal Rising Overhead") && ls2.mitigation>ls1.mitigation,
            $"longsword: one hand horizontal cut, reverse cut, thrust, a precise parry ({ls1.parryWindow:0.00}s); two hands descending diagonal, rising cut, overhead finish, reinforced deflection (guard {ls1.mitigation:P0} -> {ls2.mitigation:P0})");
        var ka1=M("MovesKatana");var ka2=M("MovesKatanaTwo");
        Check(ka1.combo[0].clip=="Cut" && ka1.combo[0].duration<sw1.combo[0].duration && ka2.combo[0].clip=="TwoFlow" && Mean(ka2,a=>a.postureScale>0?a.postureScale:1)>Mean(ka1,a=>a.postureScale>0?a.postureScale:1),
            "katana: one hand a quick drawing cut and precise cuts; two hands flowing cuts with stronger posture pressure");
        Check(Grips.Profile(Def("Armory/ArmoryIronLongsword"),false).moveset==ls1 && Grips.Profile(Def("Armory/ArmoryIronLongsword"),true).moveset==ls2 &&
              Grips.Profile(Def("Armory/ArmoryIronKatana"),false).moveset==ka1 && Grips.Profile(Def("Armory/ArmoryIronKatana"),true).moveset==ka2,
            "the longsword and the katana read their own move lists in each grip");
        Check(M("MovesSpearOne").combo.All(a=>a.clip=="Stab" || a.clip=="LungeThrust") && M("MovesAxeOne").combo.Length==3 && M("MovesMaceTwo").heavy.clip=="TwoCrush" && M("MovesStaffTwo").combo.Length==3,
            "spear one hand: guarded thrusts; axe and hammer one hand: compact strikes; mace two hands: rotational cleaves and a crushing blow; staff two hands: quarterstaff combination");
        // Decision rule 2: the starting tables are data. Changing the tuning asset changes a derived profile.
        var tune=GripTuning.Live;var armingRow=tune.Find(arming);float was=armingRow.damage;
        var probe=ScriptableObject.Instantiate(arming);probe.profilesAuthored=false;
        armingRow.damage=.3f;float tuned=Grips.Profile(probe,true).damage;armingRow.damage=was;float back=Grips.Profile(probe,true).damage;
        Object.DestroyImmediate(probe);
        Check(Near(tuned,1.3f) && Near(back,1+was) && Resources.Load<GripTuning>("GripTuning"),$"the section 9 and 13 starting values live in Resources/GripTuning.asset: a row edited to +30% gives x{tuned:0.00}, restored x{back:0.00}");
        // Section 13 table on the new Magic Conduits.
        var table=new[]{("Conduits/ConduitWand",1f,0f),("Conduits/ConduitGrimoire",1f,1.15f),("Conduits/ConduitOrb",.95f,1.15f),("Conduits/ConduitGreatstaff",0f,1.45f),
            ("Conduits/ConduitChime",1f,0f),("Conduits/ConduitTalisman",.9f,0f),("Conduits/ConduitRelic",1.05f,0f),("Conduits/ConduitGauntlet",.85f,0f),("Conduits/ConduitStormSpear",.8f,.9f),
            ("Conduits/ConduitStaff",1f,1.2f),("Conduits/ConduitArchmageStaff",1.15f,1.4f),("Conduits/ConduitEmberbrand",.75f,.85f)};
        var wrong=table.Where(x=>{var it=Def("Loadout/"+x.Item1);var sc=it.divine>it.arcane?AbilityCategory.Divine:AbilityCategory.Arcane;
            return !Near(Grips.Conductivity(it,false,sc),x.Item2) || !Near(Grips.Conductivity(it,true,sc),x.Item3);}).Select(x=>x.Item1).ToList();
        Check(wrong.Count==0,"section 13 on the new conduits: wand 100/-, grimoire 100/115, orb 95/115, greatstaff -/145, chime 100, talisman 90, relic 105, Runic Gauntlet 85, enchanted spear 80/90, standard staff 100/120, archmage staff 115/140, enchanted sword 75/85"+(wrong.Count>0?" - wrong: "+string.Join(", ",wrong):""));
        // Every Specific requirement can be met by an item that exists.
        var specific=AbilityLibrary.All.Where(a=>a.category!=AbilityCategory.Martial && SpellConduits.Need(a)==ConduitNeed.Specific).ToList();
        var have=items.Select(Grips.Conduit).Distinct().ToList();
        var unmet=specific.Where(a=>!SpellConduits.Kinds(a).Any(have.Contains)).Select(a=>a.id).ToList();
        Check(specific.Count>=3 && unmet.Count==0 && have.Contains(ConduitKind.Grimoire) && have.Contains(ConduitKind.Orb) && have.Contains(ConduitKind.Greatstaff) && have.Contains(ConduitKind.Relic),
            "every Specific Magic Conduit requirement can be met by an item in the game: "+string.Join("; ",specific.Select(a=>a.id+" <- "+string.Join("/",SpellConduits.Kinds(a).Where(have.Contains)))));
        // Section 14: Fireball delivered differently through each kind.
        var fb=AbilityLibrary.Get("fireball");
        var wand=SpellConduits.Deliver(fb,Def("Loadout/Conduits/ConduitWand"),false);var book=SpellConduits.Deliver(fb,Def("Loadout/Conduits/ConduitGrimoire"),true);
        var orb=SpellConduits.Deliver(fb,Def("Loadout/Conduits/ConduitOrb"),false);var fist=SpellConduits.Deliver(fb,Def("Loadout/Conduits/ConduitGauntlet"),false);
        var great=SpellConduits.Deliver(fb,Def("Loadout/Conduits/ConduitGreatstaff"),true);
        Check(wand.manifestation==Manifestation.Projectile && wand.speed>1.4f && book.manifestation==Manifestation.Sustained && book.linger>0 && orb.speed<1 && orb.range>1 &&
              fist.manifestation==Manifestation.Melee && fist.range<.5f && great.manifestation==Manifestation.Area && great.radius>1.5f,
            $"Fireball: wand {wand}; grimoire {book}; orb {orb}; gauntlet {fist}; greatstaff {great}");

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
        // Section 8: the grip key is rebindable, refuses keys in use, and a chord never fires both hands.
        // The player's own saved bindings are put back afterwards.
        bool hadKey=PlayerPrefs.HasKey("Dungeon.Controls.Grip"),hadPad=PlayerPrefs.HasKey("Dungeon.Controls.GripPad");int oldKey=PlayerPrefs.GetInt("Dungeon.Controls.Grip"),oldPad=PlayerPrefs.GetInt("Dungeon.Controls.GripPad");
        var spare=new[]{KeyCode.B,KeyCode.X,KeyCode.Z,KeyCode.T,KeyCode.U,KeyCode.P,KeyCode.L}.FirstOrDefault(k=>GripBindings.Free(k)==null);bool vUsed=GripBindings.Free(KeyCode.V)!=null;
        bool okV=spare!=KeyCode.None && GripBindings.Rebind(spare,out _);bool isV=GripBindings.Key==spare && vUsed && !GripBindings.Rebind(KeyCode.V,out _);
        bool noShift=!GripBindings.Rebind(KeyCode.LeftShift,out var m2);bool noAbility=!GripBindings.Rebind(AbilityBindings.Key(0),out var m3);
        GripBindings.ResetDefault();bool backKey=GripBindings.Key==GripBindings.Default;
        Check(okV && isV && noShift && noAbility && backKey,$"grip key rebinds to {spare} and back to {GripBindings.Default}; refuses V (the view key), Shift ({m2}) and an ability key ({m3})");
        Check(HandGrip.Route(true,false,false,false)==HandGrip.Hand.Main && HandGrip.Route(true,true,false,false)==HandGrip.Hand.Off && HandGrip.Route(false,false,true,true)==HandGrip.Hand.Off &&
              HandGrip.Route(false,false,false,false)==null && HandGrip.Route(false,true,false,false)==null && HandGrip.Route(false,false,true,false)==HandGrip.Hand.Main,
            "one press, one grip: key = main hand, Shift+key = off hand only, Shift alone nothing, both pad buttons at once = off hand only");
        GripBindings.RebindPad(GripBindings.PadPair.LeftRight);string pm=GripBindings.PadName(false),po=GripBindings.PadName(true);GripBindings.ResetDefault();
        Check(pm=="D-pad left" && po=="D-pad right" && GripBindings.PadName(false)=="D-pad up" && GripBindings.PadName(true)=="D-pad down",
            $"gamepad grip buttons: D-pad up / down by default, turned to {pm} / {po} and back");
        if(hadKey)PlayerPrefs.SetInt("Dungeon.Controls.Grip",oldKey);if(hadPad)PlayerPrefs.SetInt("Dungeon.Controls.GripPad",oldPad);PlayerPrefs.Save();
        var anim=p.GetComponentInChildren<Animator>();
        var handR=anim.GetBoneTransform(HumanBodyBones.RightHand);var handL=anim.GetBoneTransform(HumanBodyBones.LeftHand);var chest=anim.GetBoneTransform(HumanBodyBones.Chest);
        void Shot(string name,float yaw,float pitch=16f)
        {
            System.IO.Directory.CreateDirectory("Logs/Combat/Grip");
            var cam=new GameObject("Grip shot").AddComponent<Camera>();cam.enabled=false;cam.orthographic=true;cam.orthographicSize=1.05f;
            var center=p.transform.position+Vector3.up*1.0f;
            cam.transform.rotation=Quaternion.Euler(pitch,p.transform.eulerAngles.y+yaw,0);cam.transform.position=center-cam.transform.forward*4;
            var rt=RenderTexture.GetTemporary(720,480,24);var tex=new Texture2D(720,480,TextureFormat.RGB24,false);var last=RenderTexture.active;
            cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,720,480),0,0);tex.Apply();
            System.IO.File.WriteAllBytes("Logs/Combat/Grip/"+name+".png",tex.EncodeToPNG());
            RenderTexture.active=last;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.Destroy(tex);Object.Destroy(cam.gameObject);
        }
        // How a held model sits on the hands: the two hands' distances from its length, and where they are along it.
        string OnHaft(Transform model,out float far,out bool inside)
        {
            var rs=model.GetComponentsInChildren<Renderer>();
            float lo=float.MaxValue,hi=float.MinValue;
            foreach(var r in rs){var b=r.bounds;for(int k=0;k<8;k++){var corner=b.center+Vector3.Scale(b.extents,new Vector3((k&1)==0?-1:1,(k&2)==0?-1:1,(k&4)==0?-1:1));float s=Vector3.Dot(corner-model.position,model.up);lo=Mathf.Min(lo,s);hi=Mathf.Max(hi,s);}}
            float Off(Transform h)=>Vector3.ProjectOnPlane(h.position-model.position,model.up).magnitude;
            float Along(Transform h)=>Vector3.Dot(h.position-model.position,model.up);
            far=Mathf.Max(Off(handR),Off(handL));
            inside=Along(handR)>lo-.05f && Along(handR)<hi && Along(handL)>lo-.05f && Along(handL)<hi;
            return $"hands {Off(handR):0.00}/{Off(handL):0.00} m off the length, at {Along(handR):0.00}/{Along(handL):0.00} m along it ({lo:0.00} to {hi:0.00})";
        }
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
            return h.main==sword && h.mainTwoHanded && h.off==null && !h.offFree && !h.mainFree && c.Weapon==sword && c.Held.twoHanded && c.Style.name=="MovesSwordTwo" &&
                   E(staff).sheathed && E(staff).equipped && !c.Contact.OffModel && c.Contact.StowedModel;
        }
        bool StaffTwo()
        {
            var h=CastingContext.HandsOf(c);
            return h.off==staff && h.offTwoHanded && h.main==null && c.Weapon==staff && c.Held.twoHanded && c.Style.name=="MovesStaffTwo" &&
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
                var stowed=c.Contact.StowedModel;
                float behind=stowed?Vector3.Dot(stowed.GetComponentsInChildren<Renderer>().First().bounds.center-chest.position,p.transform.forward):0;
                Check(stowed && stowed.parent && stowed.parent.name=="BackCarry" && behind< -.04f,
                    $"the stowed staff is slung across the back, not at the hip: {stowed?.parent?.name}, {behind:0.00} m behind the chest");
                Shot("sword_two_front",160);Shot("sword_two_back",-20,10);
                heldWas=-1;
            }
            if(s.name=="two-handed staff")
            {
                var f=CastingContext.For(c,fireball);var dl=EquipmentCasting.Delivery(c,fireball);
                Check(f.valid && f.conduit==staff && f.twoHanded && Near(f.conductivity,1f) && f.manifestation==Manifestation.Area && Near(dl.radius,1.5f),
                    $"braced staff: Fireball at {f.conductivity:P0} as a bigger blast ({dl})");
                // The braced staff is in the hands and seen: its model is on the weapon hand, drawn, both hands on its length.
                var model=c.Contact.Model;var hold=c.GetComponent<WeaponHold>();
                bool seen=model && model.gameObject.activeInHierarchy && model.GetComponentsInChildren<Renderer>().Any(r=>r.enabled && r.gameObject.activeInHierarchy) && model.IsChildOf(handR);
                float far=1;bool inside=false;string where=model?OnHaft(model,out far,out inside):"no model";
                Check(seen && hold && hold.Path!=null && hold.OffGap<.05f && far<.12f && inside,
                    $"the braced staff is visible in both hands: {model?.name} on the weapon hand, hold {hold?.Path}, off-hand gap {hold?.OffGap:0.000} m, {where}");
                Shot("staff_two_front",160);Shot("staff_two_side",90,10);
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

        // Section 10: a two-handed blow measured: wind-up, arc, both hands on the grip, the blade clear of the body and the floor.
        t=0;while(!c.CanInteract && t<3){t+=Time.deltaTime;yield return null;}
        grip.Request(HandGrip.Hand.Main);t=0;while(grip.Busy && t<3){t+=Time.deltaTime;yield return null;}
        {
            var hold2=c.GetComponent<WeaponHold>();
            float oneWind=sword.moveset.combo[0].duration*sword.moveset.combo[0].active.x/(sword.speed);
            bool begun=c.Request(false);var blow=c.Attack;float start=Time.time,windup=-1,maxGap=0,minTip=9,minChest=9;
            Vector3 dirA=Vector3.zero,dirB=Vector3.zero;string pathName="";float feet=p.transform.position.y;int shots=0;
            while(c.Attack!=null && Time.time-start<3)
            {
                var m=c.Contact.Model;
                if(m && blow!=null)
                {
                    float prog=c.PoseProgress;
                    if(windup<0 && prog>=blow.active.x){windup=Time.time-start;dirA=m.up;}
                    if(windup>=0 && prog<=blow.active.y)dirB=m.up;
                    if(hold2 && hold2.Path!=null && hold2.Path!="stance"){maxGap=Mathf.Max(maxGap,hold2.OffGap);pathName=hold2.Path;}
                    minTip=Mathf.Min(minTip,m.TransformPoint(Vector3.up*sword.sweepEnd).y-feet);
                    for(int k=1;k<=4;k++)minChest=Mathf.Min(minChest,Vector3.Distance(m.TransformPoint(Vector3.up*Mathf.Lerp(sword.sweepStart,sword.sweepEnd,k/4f)),chest.position));
                    if(shots==0 && prog>.27f){Shot("blow_1_windup",150);shots++;}
                    else if(shots==1 && prog>.46f){Shot("blow_2_contact",150);shots++;}
                    else if(shots==2 && prog>.66f){Shot("blow_3_follow",150);shots++;}
                }
                yield return null;
            }
            float arc=Vector3.Angle(dirA,dirB);
            Check(begun && blow!=null && blow.id=="swordtwo.Diagonal" && windup>oneWind && arc>40 && maxGap<.06f && minTip>.1f && minChest>.1f && pathName==blow.id,
                $"two-handed descending diagonal: wind-up {windup:0.00}s (one-handed cut {oneWind:0.00}s), arc {arc:0} deg through the active window, off hand within {maxGap:0.000} m of the grip, tip at least {minTip:0.00} m above the floor, blade at least {minChest:0.00} m from the chest (path {pathName})");
        }
        // Switching never refills stamina, heals, resets cooldowns or grants invulnerability.
        {
            var life=p.GetComponent<Health>();var caster=p.GetComponent<AbilityCaster>();
            t=0;while(!c.CanInteract && t<3){t+=Time.deltaTime;yield return null;}
            int hp=life.CurrentHealth;float mana=c.Mana;float cds=AbilityLibrary.All.Sum(a=>caster?caster.Cooldown(a):0);
            float tA=Time.time,sA=c.Stamina;t=0;while(t<.7f){t+=Time.deltaTime;yield return null;}
            float rate0=(c.Stamina-sA)/(Time.time-tA);
            float tB=Time.time,sB=c.Stamina;bool inv=false;int took=0;
            for(int k=0;k<2;k++)
            {
                if(grip.Request(HandGrip.Hand.Main))took++;
                t=0;while(t<.35f){if(life.Invulnerable)inv=true;t+=Time.deltaTime;yield return null;}
            }
            float rate1=(c.Stamina-sB)/(Time.time-tB);float cds2=AbilityLibrary.All.Sum(a=>caster?caster.Cooldown(a):0);
            Check(took==2 && rate1<=rate0+.5f && !inv && life.CurrentHealth==hp && c.Mana<=mana+.01f && cds2>=cds-(Time.time-tA)*AbilityLibrary.All.Count()-.01f,
                $"two switches gain nothing: stamina {rate0:0.0}/s without, {rate1:0.0}/s with; health {hp} -> {life.CurrentHealth}; mana {mana:0} -> {c.Mana:0}; never invulnerable; cooldowns {cds:0.0} -> {cds2:0.0}");
        }
        // A switch is accepted on the move and does not stop the walk.
        {
            var input=p.GetComponent<StarterAssets.StarterAssetsInputs>();var cc=p.GetComponent<CharacterController>();
            float Speed()=>Vector3.ProjectOnPlane(cc.velocity,Vector3.up).magnitude;
            bool was=c.Held.twoHanded;
            // Walk the way with the most open floor (the lab has ledges close in front).
            var ways=new[]{Vector2.up,Vector2.down,Vector2.left,Vector2.right};
            float Open(Vector2 w){var d=p.transform.TransformDirection(new Vector3(w.x,0,w.y));return Physics.Raycast(p.transform.position+Vector3.up*.6f,d,out var hit,20,~0,QueryTriggerInteraction.Ignore)?hit.distance:20;}
            var way=ways.OrderByDescending(Open).First();float room=Open(way);
            input.MoveInput(way);t=0;while(Speed()<1 && t<2){t+=Time.deltaTime;yield return null;}
            float v0=Speed();bool tookMove=grip.Request(HandGrip.Hand.Main);
            t=0;float vMin=9;var trace=new List<string>();while(t<.45f){vMin=Mathf.Min(vMin,Speed());trace.Add($"{Speed():0.0}{(c.Phase==CombatPhase.Switching?"s":"")}");t+=Time.deltaTime;yield return null;}
            input.MoveInput(Vector2.zero);
            Check(input && v0>1 && tookMove && c.Held.twoHanded!=was && vMin>.5f,$"grip switched while walking at {v0:0.0} m/s ({room:0.0} m of open floor ahead); the walk never dropped below {vMin:0.0} m/s ({grip.LastResult}; {string.Join(" ",trace)})");
            t=0;while(Speed()>.1f && t<2){t+=Time.deltaTime;yield return null;}
            if(c.Held.twoHanded){grip.Request(HandGrip.Hand.Main);t=0;while(grip.Busy && t<3){t+=Time.deltaTime;yield return null;}}
        }
        // A shield: two-handing the sword stows it and its guard goes with it.
        Check(bag.Unequip(Index(staff)) && !E(staff).offHand,"the staff is put away into the pack");
        t=0;while(!c.CanInteract && t<3){t+=Time.deltaTime;yield return null;}
        Check(bag.Equip(Index(shield),GearSlot.OffHand),"a shield on the off arm");
        t=0;while(grip.Busy && t<3){t+=Time.deltaTime;yield return null;}
        float guard=bag.BlockBonus;bool shielded=c.Shielded;
        // A medium shield braces in both hands (section 10): the sword is stowed, the braced set takes over; again, the pair.
        bool braced=grip.Request(HandGrip.Hand.Off);t=0;while(grip.Busy && t<3){t+=Time.deltaTime;yield return null;}
        bool bracedState=c.Braced && c.BracedShield==shield && E(sword).sheathed && c.Style && c.Style.name=="MovesShieldBrace" && !c.Weapon;
        bool back=grip.Request(HandGrip.Hand.Off);t=0;while(grip.Busy && t<3){t+=Time.deltaTime;yield return null;}
        Check(braced && bracedState && back && !c.Braced && !E(sword).sheathed && c.Weapon==sword,$"the Ward braces in both hands and back to sword and shield ({grip.LastResult})");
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
