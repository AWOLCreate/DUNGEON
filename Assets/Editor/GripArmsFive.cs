using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

// Pass 5 (sp/equipment5): the remaining section 7 classes, the bastard sword, the enchanted sword's grip movesets, the
// book and orb held in both hands, and the 51D exotic pieces. Run: GripArmsBuild.BuildFive (batch). Builds, in
// Resources/Loadout:
//  - Fist/: Iron Claws (one claw, one hand only) and Iron Cestus (a fist weapon, one hand only), each with its own set;
//  - Greatswords/: Colossal Blade and Zweihander (two hands only), each with its own set;
//  - BastardSword (versatile: one-handed and two-handed sets, the section 9 bastard row);
//  - Shields/Greatshield (Bulwark Greatshield: two hands only, always braced, its own braced set) and Exotic/MirroredBuckler
//    (a buckler: one hand only, never braced);
//  - Ranged/HeavyCrossbow (two hands only) and Ranged/Bolt (its ammunition);
//  - Exotic/BoneScythe (a reaping polearm, two hands only);
//  - movesets MovesEmberOne/MovesEmberTwo (Emberbrand), MovesBastard/MovesBastardTwo, MovesGrimoireTwo/MovesOrbTwo (the
//    BookRead / BookGuard / OrbFrame holds of Art/PhaseVIII/grips.py), MovesClaws, MovesFist, MovesColossal,
//    MovesZweihander, MovesGreatBrace, MovesCrossbow, MovesScythe.
// The already-authored profiles of the Emberbrand, the Bound Grimoire and the Crystal Orb get their new sets (and the orb its
// steering) written into the grip that uses them; nothing else on those assets changes. Existing ids and GUIDs are kept.
public static partial class GripArmsBuild
{
    static ItemDefinition Def(string path)=>AssetDatabase.LoadAssetAtPath<ItemDefinition>(path)??throw new Exception(path+" missing");
    static void Folder(string sub){if(!AssetDatabase.IsValidFolder((Dir+sub).TrimEnd('/')))AssetDatabase.CreateFolder(Dir.TrimEnd('/'),sub.TrimEnd('/'));}
    // A set copied whole under new strike ids (prefix kept where a system reads it), then adjusted.
    static CombatMoveset Rename(string name,CombatMoveset source,Func<string,string> id,Action<AttackDefinition> each,Action<CombatMoveset> set)
    {
        var m=Asset<CombatMoveset>(Dir+name+".asset");
        EditorUtility.CopySerialized(source,m);m.name=name;
        // Unused contextual strikes come back from serialization as empty entries: they stay unused.
        if(m.rushLight!=null && string.IsNullOrEmpty(m.rushLight.id))m.rushLight=null;
        if(m.rushHeavy!=null && string.IsNullOrEmpty(m.rushHeavy.id))m.rushHeavy=null;
        if(m.moves!=null)m.moves=m.moves.Where(a=>a!=null && !string.IsNullOrEmpty(a.id)).ToArray();
        var map=new Dictionary<string,string>();
        foreach(var a in All(m)){string was=a.id;a.id=id(a.id);map[was]=a.id;}
        foreach(var a in All(m))if(a.morphs!=null)a.morphs=a.morphs.Select(x=>map.TryGetValue(x,out var y)?y:x).ToArray();
        foreach(var a in All(m))each?.Invoke(a);
        set?.Invoke(m);
        m.Normalize();EditorUtility.SetDirty(m);
        var bad=All(m).Where(a=>!a.Valid).Select(a=>a.id+"("+a.clip+")").ToArray();
        if(!m.Valid || bad.Length>0)throw new Exception($"Moveset {name} is not valid: {string.Join(", ",bad)}");
        Debug.Log($"GRIPARMS moveset {name}: copied from {source.name}, {All(m).Count()} strikes");
        return m;
    }
    static void BuildFiveSets()
    {
        var boxing=Load("Boxing");var sword=Load("Sword");var great=Load("MovesGreatsword");var swordTwo=Load("MovesSwordTwo");
        var longTwo=Load("MovesLongswordTwo");var tower=Load("MovesTowerBrace");var bow=Load("MovesLongbow");
        // Claws and fist weapons ride the boxing clips; the right hand's blows sweep the weapon (claw blades, studded knuckles).
        // (A set's own strikes are copied from the boxing jab, a left-hand blow; they are all right-hand clips here.)
        var right=new HashSet<string>{"Cross","Uppercut","RightHook","Overhand"};
        void Fist(AttackDefinition a){if(a.source==StrikeSource.RightHand || right.Contains(a.clip))a.source=StrikeSource.Equipped;}
        Moves("MovesClaws",boxing,"claws.",new[]{new S("Rake","Cross",.42f,1,6,.3f,.55f),new S("Rake2","RightHook",.44f,1.05f,6,.3f,.55f),
            new S("Gouge","Uppercut",.5f,1.2f,7,.32f,.56f)},new S("Pounce","Overhand",.72f,1.8f,14,.36f,.6f,true),
            a=>{Fist(a);a.radius=Mathf.Max(a.radius,.13f);a.postureScale=P(a)*.8f;a.knockback*=.7f;a.movement=Mathf.Min(1,a.movement*1.1f);},
            m=>{m.mitigation=.3f;m.guardArc=80;},"DaggerSlash","DaggerHeavy");
        Moves("MovesFist",boxing,"fist.",new[]{new S("Cross","Cross",.45f,1,7,.3f,.55f),new S("Hook","RightHook",.5f,1.1f,8,.32f,.56f),
            new S("Uppercut","Uppercut",.55f,1.25f,9,.33f,.57f)},new S("Haymaker","Overhand",.76f,1.9f,16,.38f,.6f,true),
            a=>{Fist(a);a.postureScale=P(a)*1.25f;a.knockback*=1.2f;},m=>{m.mitigation=.35f;m.guardArc=90;});
        // Colossal sword: enormous, slow, committed sweeps that carry the body; the heaviest posture in the game.
        Moves("MovesColossal",great,"colossal.",new[]{new S("Sweep","Sweep",1.1f,1,18,.42f,.62f),new S("Return","ReturnCut",1.05f,1.1f,18,.42f,.62f),
            new S("Cleave","Cleave",1.25f,1.35f,22,.44f,.64f)},new S("Crush","Chop",1.45f,2.1f,32,.46f,.66f,true),
            a=>{a.range*=1.2f;a.radius*=1.4f;a.postureScale=P(a)*1.45f;a.knockback*=1.4f;a.movement*=.7f;a.rotation*=.8f;},
            m=>{m.mitigation=Mathf.Min(.92f,m.mitigation*1.15f);m.guardArc+=15;},"GreatswordSwing","GreatswordHeavy");
        // Zweihander: long, controlled cuts and a thrust from the half-sword, a rising finish; better parrying (its hooks).
        Moves("MovesZweihander",great,"zwei.",new[]{new S("Cut","SlashR",.82f,1,13,.38f,.6f),new S("Return","SlashL",.82f,1.05f,13,.38f,.6f),
            new S("Thrust","Stab",.78f,1.15f,12,.36f,.58f)},new S("Rise","Undercut",1.05f,1.8f,22,.42f,.62f,true),
            a=>{a.range*=1.2f;a.postureScale=P(a)*1.15f;},m=>{m.parryWindow*=1.15f;},"GreatswordSwing","GreatswordHeavy");
        // Bastard sword in one hand: broad cuts and a chop; in two hands: the longsword's two-handed cuts, heavier.
        Moves("MovesBastard",sword,"bastard.",new[]{new S("Cut","SlashR",.62f,1,10,.36f,.6f),new S("Reverse","SlashL",.64f,1.05f,10,.36f,.6f),
            new S("Chop","Chop",.7f,1.2f,11,.38f,.6f)},new S("Rise","RisingCut",.86f,1.7f,18,.4f,.62f,true),null,null);
        Moves("MovesBastardTwo",longTwo,"bastardtwo.",new[]{new S("Diagonal","TwoDiagonal",.76f,1,12,.38f,.58f),new S("Rising","TwoRising",.72f,1.05f,12,.37f,.57f),
            new S("Overhead","TwoOverhead",.92f,1.4f,16,.4f,.6f)},new S("Crown","TwoOverhead",1.04f,2,25,.42f,.62f,true),
            a=>{a.postureScale=P(a)*1.1f;},null,"GreatswordSwing","GreatswordHeavy");
        // Enchanted sword (section 10): quick magical melee combinations in one hand; committed elemental cleaves in two.
        Moves("MovesEmberOne",sword,"ember.",new[]{new S("Flick","Cut",.46f,.95f,6,.3f,.55f),new S("Return","ReturnCut",.48f,1,6,.31f,.56f),
            new S("Lance","Stab",.44f,1.05f,6,.3f,.54f),new S("Arc","Sweep",.52f,1.15f,7,.32f,.57f)},new S("Flare","RisingCut",.7f,1.5f,12,.34f,.58f,true),
            a=>{a.movement=Mathf.Min(1,a.movement*1.15f);a.postureScale=P(a)*.9f;},m=>{m.parryWindow*=1.1f;});
        Moves("MovesEmberTwo",swordTwo,"embertwo.",new[]{new S("Cleave","TwoDiagonal",.9f,1.15f,13,.4f,.6f),new S("Rend","TwoOverhead",1.0f,1.35f,15,.42f,.62f)},
            new S("Pyre","TwoPlunge",1.15f,2.1f,26,.44f,.64f,true),
            a=>{a.radius*=1.6f;a.postureScale=P(a)*1.3f;a.knockback*=1.3f;a.movement*=.75f;a.commit=Mathf.Max(a.commit,.2f);},
            m=>{m.mitigation=Mathf.Min(.9f,m.mitigation*1.1f);},"GreatswordSwing","GreatswordHeavy");
        // The book opened in both hands (one holds it, the other turns its pages) and the orb framed by both hands: the
        // holds are the sets' stance; a blow with either is still a punch with the free hand.
        foreach(var (name,stance,prefix) in new[]{("MovesGrimoireTwo","BookRead","booktwo."),("MovesOrbTwo","OrbFrame","orbtwo.")})
            Moves(name,boxing,prefix,new[]{new S("Jab","Jab",.45f,.9f,5,.3f,.55f),new S("Cross","Cross",.5f,1,6,.32f,.56f)},new S("Heavy",null,0,0,0,0,0),
                null,m=>{m.stance=stance;m.guard="BookGuard";m.mitigation=.3f;m.guardArc=90;});
        // Carrying a cumbersome load in both arms (Hauling): the arms held round it at the chest (the OrbFrame hold), no parry;
        // its strikes are never started (CombatController refuses blows while hauling).
        Rename("MovesHaul",Load("MovesOrbTwo"),id=>"haul."+id.Substring(id.IndexOf('.')+1),null,m=>{m.stance="OrbFrame";m.guard="OrbFrame";m.allowParry=false;});
        // Massive greatshield, always braced: the tower's braced set, wider, steadier and slower, a crushing charge.
        Rename("MovesGreatBrace",tower,id=>id.StartsWith("brace.")?"brace.great."+id.Substring(6):"brace.great."+id,
            a=>{a.duration*=1.12f;a.radius=Mathf.Max(a.radius,.48f);a.postureScale=P(a)*1.2f;a.knockback*=1.15f;},
            m=>{m.guardArc=180;m.mitigation=Mathf.Min(.9f,m.mitigation*1.1f);m.blockEffort*=.8f;m.blockPressure*=.8f;});
        // Heavy crossbow: the bow's set (the bash) under its own ids, heavier.
        Rename("MovesCrossbow",bow,id=>"crossbow."+id.Substring(id.IndexOf('.')+1),a=>{a.postureScale=P(a)*1.3f;a.duration*=1.1f;},null);
        // Bone scythe: wide reaping sweeps, a hooking return, a low reap and a harvesting cleave.
        Moves("MovesScythe",great,"scythe.",new[]{new S("Reap","Sweep",.95f,1,15,.4f,.62f),new S("Hook","ReturnCut",.9f,1.05f,15,.4f,.62f),
            new S("Low","LowSweep",1.0f,1.15f,16,.4f,.62f)},new S("Harvest","Cleave",1.2f,1.9f,24,.44f,.64f,true),
            a=>{a.range*=1.3f;a.radius*=1.2f;},null,"GreatswordSwing","GreatswordHeavy");
    }

    static void BuildFiveItems()
    {
        Folder("Fist/");Folder("Greatswords/");Folder("Ranged/");Folder("Exotic/");Folder("Shields/");
        var dagger=Def("Assets/Resources/Armory/ArmoryIronDagger.asset");var gauntlet=Def(Conduits+"ConduitGauntlet.asset");
        var greatsword=Def(Dir+"Greatsword.asset");var longsword=Def("Assets/Resources/Armory/ArmoryIronLongsword.asset");
        var towerShield=Def(Dir+"Shields/TowerShield.asset");var ward=Def(Dir+"Ward.asset");var longbow=Def(Dir+"Longbow.asset");var arrow=Def(Dir+"Arrow.asset");
        var made=new List<string>();
        ItemDefinition Like(string path,ItemDefinition like,GameObject model)
        {
            var d=Asset<ItemDefinition>(path);string keep=d.name;
            EditorUtility.CopySerialized(like,d);d.name=keep;
            d.equippedModel=model;d.handRule=HandRule.Auto;d.profilesAuthored=false;d.oneHand=new GripProfile();d.twoHand=new GripProfile();d.stow=StowPoint.Auto;
            d.starterCost=-1;d.outfit="";d.set="";d.teaches="";d.rarity="";d.conduit=ConduitKind.None;d.arcane=d.divine=0;d.inflictChance=0;d.needStrength=d.needDexterity=0;
            return d;
        }
        void Done(ItemDefinition d,string dir,string key,GameObject model)
        {
            d.icon=Icon(dir+key+"Icon.asset",model);
            d.worldPrefab=Pickup(dir+key+"Pickup.prefab",model,d);
            EditorUtility.SetDirty(d);made.Add(d.displayName);
        }
        // --- One hand only: an individual claw and a fist weapon (section 7) ---
        {
            var m=new GameObject();
            // In the right hand's own frame: +Y along the hand, +X out of its back, Z across the knuckles (the little finger at +Z). A round
            // cuff at the wrist, a plate on the back of the hand and the blades side by side over the knuckles.
            Part(m,PrimitiveType.Cylinder,new(.002f,.012f,.006f),new(.118f,.052f,.152f),Vector3.zero,"Leather");
            Part(m,PrimitiveType.Cube,new(.036f,.085f,.012f),new(.024f,.05f,.14f),Vector3.zero,"Iron");
            foreach(float z in new[]{-.034f,.012f,.058f})Part(m,PrimitiveType.Cube,new(.044f,.2f,z),new(.018f,.22f,.007f),new((z-.012f)*60,0,5),"Iron");
            var model=Save(m,Dir+"Fist/","Claws");
            var d=Like(Dir+"Fist/Claws.asset",gauntlet,model);
            d.id="dungeon.fist.claws";d.displayName="Iron Claws";d.handRule=HandRule.OneHanded;d.weapon=WeaponClass.None;d.twoHanded=d.paired=false;
            d.description="A single iron claw strapped over the knuckles: one hand only, quick raking blows that open bleeding wounds. The other hand stays free for a shield, a light or a Magic Conduit.";
            d.moveset=Load("MovesClaws");d.damage=11;d.speed=1.25f;d.reach=1.05f;d.weight=1.2f;d.durability=140;d.value=70;d.clash=.5f;
            d.inflicts=StatusKind.Bleeding;d.inflictChance=.25f;d.sweepStart=.08f;d.sweepEnd=.3f;d.scaled=true;
            Done(d,Dir+"Fist/","Claws",model);
        }
        {
            var m=new GameObject();
            // A round cuff at the wrist and a band across the knuckles, a stud before each (the hand's frame as for the claws).
            Part(m,PrimitiveType.Cylinder,new(.002f,.012f,.006f),new(.118f,.052f,.152f),Vector3.zero,"Leather");
            Part(m,PrimitiveType.Cube,new(.01f,.112f,.0125f),new(.064f,.046f,.178f),Vector3.zero,"Iron");
            foreach(float z in new[]{-.05f,-.008f,.034f,.076f})Part(m,PrimitiveType.Sphere,new(.006f,.136f,z),new(.026f,.022f,.026f),Vector3.zero,"Brass");
            var model=Save(m,Dir+"Fist/","Cestus");
            var d=Like(Dir+"Fist/Cestus.asset",gauntlet,model);
            d.id="dungeon.fist.cestus";d.displayName="Iron Cestus";d.handRule=HandRule.OneHanded;d.weapon=WeaponClass.None;d.twoHanded=d.paired=false;
            d.description="A fist weapon: leather wraps under a studded iron knuckle band. One hand only; heavy punches that break guards.";
            d.moveset=Load("MovesFist");d.damage=12;d.speed=1.1f;d.reach=1;d.weight=1.4f;d.durability=220;d.value=65;d.clash=.6f;d.sweepStart=0;d.sweepEnd=.1f;d.scaled=true;
            Done(d,Dir+"Fist/","Cestus",model);
        }
        // --- Two hands only: a colossal sword and a zweihander ---
        {
            var m=FromModel(greatsword.equippedModel,new(1.7f,1.3f,1.5f));
            var model=Save(m,Dir+"Greatswords/","ColossalBlade");
            var d=Like(Dir+"Greatswords/ColossalBlade.asset",greatsword,model);
            d.id="dungeon.colossal.blade";d.displayName="Colossal Blade";d.handRule=HandRule.TwoHanded;d.weapon=WeaponClass.Greatsword;d.twoHanded=true;
            d.description="A colossal sword, a slab of iron nearly the bearer's height. Two hands only: enormous, slow sweeps that carry the body, the heaviest posture damage of any blade. Strength 9 (7 is enough in both hands).";
            d.moveset=Load("MovesColossal");d.damage=46;d.speed=.62f;d.reach=greatsword.reach*1.2f;d.weight=16;d.durability=320;d.value=260;d.clash=1.4f;
            d.sweepStart=greatsword.sweepStart*1.3f;d.sweepEnd=greatsword.sweepEnd*1.3f;d.needStrength=9;
            Done(d,Dir+"Greatswords/","ColossalBlade",model);
        }
        {
            var m=FromModel(greatsword.equippedModel,new(.8f,1.22f,.8f));
            Part(m,PrimitiveType.Cube,new(0,greatsword.sweepStart*1.22f+.2f,0),new(.16f,.022f,.022f),Vector3.zero,"Iron");
            var model=Save(m,Dir+"Greatswords/","Zweihander");
            var d=Like(Dir+"Greatswords/Zweihander.asset",greatsword,model);
            d.id="dungeon.zweihander";d.displayName="Zweihander";d.handRule=HandRule.TwoHanded;d.weapon=WeaponClass.Greatsword;d.twoHanded=true;
            d.description="A zweihander: a long two-handed sword with parrying hooks below a long ricasso. Two hands only: long controlled cuts, a half-sword thrust, better parries.";
            d.moveset=Load("MovesZweihander");d.damage=36;d.speed=.82f;d.reach=greatsword.reach*1.15f;d.weight=8;d.durability=240;d.value=190;
            d.sweepStart=greatsword.sweepStart*1.22f;d.sweepEnd=greatsword.sweepEnd*1.22f;d.needStrength=7;
            Done(d,Dir+"Greatswords/","Zweihander",model);
        }
        // --- Versatile: the bastard sword (section 9 row: +25% damage, 0 speed, +30% posture, +10% stamina, +25% guard) ---
        {
            var m=FromModel(longsword.equippedModel,new(1.05f,1.1f,1.05f));
            var model=Save(m,Dir,"BastardSword");
            var d=Like(Dir+"BastardSword.asset",longsword,model);
            d.id="dungeon.sword.bastard";d.displayName="Bastard Sword";d.handRule=HandRule.Versatile;d.weapon=WeaponClass.Sword;d.twoHanded=false;
            d.description="A hand-and-a-half sword. In one hand: broad cuts and a chop beside a shield. In both hands: heavier two-handed cuts, +25% damage, +30% posture, +25% guard, +10% stamina. Strength 5 (in both hands 4 is enough).";
            d.moveset=Load("MovesBastard");d.damage=27;d.speed=.95f;d.weight=4;d.durability=200;d.value=140;d.needStrength=5;
            d.sweepStart=longsword.sweepStart*1.1f;d.sweepEnd=longsword.sweepEnd*1.1f;
            Done(d,Dir,"BastardSword",model);
        }
        // --- Two hands only: a massive greatshield, always braced; and a buckler, one hand only, never braced ---
        {
            var m=FromModel(towerShield.equippedModel,new(1.35f,1.2f,1.25f));
            var model=Save(m,Dir+"Shields/","Greatshield");
            var d=Like(Dir+"Shields/Greatshield.asset",towerShield,model);
            d.id="dungeon.shield.greatshield";d.displayName="Bulwark Greatshield";d.handRule=HandRule.TwoHanded;
            d.description="A massive greatshield, a wall of iron-bound oak. Two hands only: always braced, it covers nearly everything in front, at a crawl, and its charge is crushing. The main weapon is put away while it is carried. Strength 7 (6 is enough in both hands).";
            d.blockBonus=.32f;d.defense=Mathf.Max(towerShield.defense,.1f);d.weight=15;d.value=230;d.durability=Mathf.Max(towerShield.durability,320);d.needStrength=7;d.starterCost=70;
            Done(d,Dir+"Shields/","Greatshield",model);
        }
        {
            var m=new GameObject();
            Part(m,PrimitiveType.Cylinder,new(0,0,.06f),new(.32f,.012f,.32f),new(90,0,0),"Iron");
            Part(m,PrimitiveType.Cylinder,new(0,0,.068f),new(.24f,.006f,.24f),new(90,0,0),"Crystal");
            Part(m,PrimitiveType.Sphere,new(0,0,.075f),new(.07f,.07f,.04f),Vector3.zero,"Brass");
            Part(m,PrimitiveType.Cube,new(0,0,.03f),new(.12f,.03f,.012f),Vector3.zero,"Leather");
            var model=Save(m,Dir+"Exotic/","MirroredBuckler");
            var d=Like(Dir+"Exotic/MirroredBuckler.asset",ward,model);
            d.id="dungeon.exotic.buckler";d.displayName="Mirrored Buckler";d.handRule=HandRule.OneHanded;
            d.description="An exotic buckler, a fist-sized iron disc faced with polished crystal. One hand only and never braced: a small guard for quick parries beside any one-handed weapon.";
            d.blockBonus=.05f;d.weight=1.5f;d.value=150;d.durability=160;
            Done(d,Dir+"Exotic/","MirroredBuckler",model);
        }
        // --- Two hands only: a heavy crossbow and its bolts ---
        ItemDefinition bolt;
        {
            var m=FromModel(arrow.equippedModel,new(1.4f,.62f,1.4f));
            var model=Save(m,Dir+"Ranged/","Bolt");
            bolt=Like(Dir+"Ranged/Bolt.asset",arrow,model);
            bolt.id="dungeon.Bolt";bolt.displayName="Crossbow Bolt";bolt.description="A short, heavy crossbow bolt with an iron head.";
            bolt.value=3;bolt.weight=.08f;bolt.starterCost=6;
            Done(bolt,Dir+"Ranged/","Bolt",model);
        }
        {
            var m=new GameObject();
            // Laid like every other weapon: its length along +Y with the shot, the right hand's place at the origin, the prod across X and
            // its top to +Z. The stock is slim enough for a hand to close on; the left hand goes under it behind the prod (WeaponHold).
            // The prod first (WeaponArts reads the first mesh for its cord; a prod lying flat gives it none, so the crossbow
            // carries its own spanned string).
            Part(m,PrimitiveType.Cube,new(0,.33f,0),new(.78f,.045f,.045f),Vector3.zero,"Iron");
            Part(m,PrimitiveType.Cube,new(0,.11f,0),new(.036f,.46f,.046f),Vector3.zero,"DarkWood");
            Part(m,PrimitiveType.Cube,new(0,-.13f,-.02f),new(.05f,.12f,.12f),Vector3.zero,"DarkWood");
            Part(m,PrimitiveType.Cube,new(0,.38f,0),new(.08f,.012f,.1f),Vector3.zero,"Iron");
            Part(m,PrimitiveType.Cube,new(0,.195f,.026f),new(.016f,.27f,.012f),Vector3.zero,"Iron");
            // The string across the prod's tips, drawn back to the latch (a spanned crossbow holds it there).
            Part(m,PrimitiveType.Cube,new(.2f,.24f,.018f),new(.42f,.008f,.008f),new(0,0,25),"Rope");
            Part(m,PrimitiveType.Cube,new(-.2f,.24f,.018f),new(.42f,.008f,.008f),new(0,0,-25),"Rope");
            var model=Save(m,Dir+"Ranged/","HeavyCrossbow");
            var d=Like(Dir+"Ranged/HeavyCrossbow.asset",longbow,model);
            d.id="dungeon.crossbow.heavy";d.displayName="Heavy Crossbow";d.handRule=HandRule.TwoHanded;d.weapon=WeaponClass.Bow;d.twoHanded=true;
            d.description="A heavy crossbow spanned with a crank. Two hands only: slow to span, but it holds the bolt without effort and hits far harder than a bow. Shoots crossbow bolts. Strength 6 (5 is enough in both hands).";
            d.gripOffset=new(-.029f,.082f,.003f);d.gripRoll=0; /* its top up when it points ahead */
            d.moveset=Load("MovesCrossbow");d.ammo=bolt.id;d.damage=40;d.speed=.45f;d.weight=7;d.durability=200;d.value=210;d.needStrength=6;d.starterCost=60;
            Done(d,Dir+"Ranged/","HeavyCrossbow",model);
        }
        // --- Exotic: a bone scythe (two hands only, reaping sweeps that open wounds) ---
        {
            var m=new GameObject();
            Part(m,PrimitiveType.Cylinder,new(0,.7f,0),new(.035f,.85f,.035f),Vector3.zero,"DarkWood");
            Part(m,PrimitiveType.Cube,new(.2f,1.5f,0),new(.5f,.07f,.015f),new(0,0,-14),"CarvedStone");
            Part(m,PrimitiveType.Cylinder,new(0,1.52f,0),new(.05f,.03f,.05f),Vector3.zero,"Iron");
            var model=Save(m,Dir+"Exotic/","BoneScythe");
            var d=Like(Dir+"Exotic/BoneScythe.asset",greatsword,model);
            d.id="dungeon.exotic.bonescythe";d.displayName="Bone Scythe";d.handRule=HandRule.TwoHanded;d.weapon=WeaponClass.Polearm;d.twoHanded=true;
            d.description="An exotic reaping scythe, a blade of carved bone on a long black haft. Two hands only: wide sweeps that hook behind a guard and leave bleeding wounds.";
            d.moveset=Load("MovesScythe");d.damage=33;d.speed=.8f;d.reach=2.4f;d.weight=6;d.durability=180;d.value=240;d.inflicts=StatusKind.Bleeding;d.inflictChance=.3f;
            d.sweepStart=1.2f;d.sweepEnd=1.62f;
            Done(d,Dir+"Exotic/","BoneScythe",model);
        }
        // --- Authored profiles that get the pass 5 sets ---
        {
            var e=Def(Conduits+"ConduitEmberbrand.asset");
            e.oneHand.moveset=Load("MovesEmberOne");e.oneHand.animation="MovesEmberOne";
            e.twoHand.moveset=Load("MovesEmberTwo");e.twoHand.animation="MovesEmberTwo";
            e.inflicts=StatusKind.Burning;e.inflictChance=.2f;
            EditorUtility.SetDirty(e);made.Add("Emberbrand (grip sets, burning edge)");
            var g=Def(Conduits+"ConduitGrimoire.asset");
            g.twoHand.moveset=Load("MovesGrimoireTwo");g.twoHand.animation="MovesGrimoireTwo";EditorUtility.SetDirty(g);made.Add("Bound Grimoire (opened in both hands)");
            var o=Def(Conduits+"ConduitOrb.asset");
            o.twoHand.moveset=Load("MovesOrbTwo");o.twoHand.animation="MovesOrbTwo";
            foreach(var (p,two) in new[]{(o.oneHand,false),(o.twoHand,true)})
                if(p.manifestations!=null)foreach(var x in p.manifestations)if(x!=null && x.manifestation==Manifestation.Projectile)x.steer=two?GripTuning.Live.orbSteer.y:GripTuning.Live.orbSteer.x;
            EditorUtility.SetDirty(o);made.Add("Crystal Orb (framed in both hands, steering)");
        }
        // Section 13 per-conduit traits (R13.14) into every authored conduit profile that still has none.
        int traits=0;
        int charged=0;
        foreach(var guid in AssetDatabase.FindAssets("t:ItemDefinition",new[]{"Assets/Resources"}))
        {
            var d=AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            if(!d || !d.profilesAuthored)continue;
            // R9.9: a versatile weapon held in both hands gathers a charged blow faster (the default's GripTuning.twoHandCharge).
            if(d.category==ItemKind.Weapon && Grips.Rule(d)==HandRule.Versatile && !Grips.PrefersTwo(d) && d.twoHand!=null && d.twoHand.supported && d.twoHand.charge==1)
            {d.twoHand.charge=GripTuning.Live.twoHandCharge;EditorUtility.SetDirty(d);charged++;}
            var kind=Grips.Conduit(d);if(kind==ConduitKind.None)continue;
            bool any=false;
            foreach(var (p,two) in new[]{(d.oneHand,false),(d.twoHand,true)})
            {
                if(p==null || !p.supported || p.conductivity<=0)continue;
                if(p.manaCost==1 && p.castSpeed==1 && p.channel==1 && p.healing==1 && p.duration==1){Grips.ApplyTraits(p,kind,two);any=true;}
            }
            if(any){EditorUtility.SetDirty(d);traits++;}
        }
        Debug.Log($"GRIPARMS five items {made.Count}: {string.Join(", ",made)}; conduit traits written into {traits} authored conduits; two-hand charge rate written into {charged} authored versatile weapons");
    }
    public static void BuildFive()
    {
        AssetDatabase.Refresh();
        BuildTuning();
        BuildFiveSets();
        AssetDatabase.SaveAssets();
        BuildFiveItems();
        AssetDatabase.SaveAssets();
        Debug.Log("GRIPARMS five built");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
}
