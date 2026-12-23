using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// Phase X milestone 22 (Part S): equipment sets. A set is a table entry, never a script: the pieces that belong to it
// (ItemDefinition.set), how many must be worn for each bonus, and the bonuses themselves. A bonus is an ordinary
// enchantment (EnchantDefinition) that GearEffects adds to the ones the bearer already wears, so a set bonus is
// summed, capped and triggered by exactly the same rules as an enchantment, and two sets can be mixed.
//
// Modifier order, for every number a bonus touches (Part S, section 104):
//   1. The ability's or weapon's own figure (damage, cost, posture, status length).
//   2. Character attributes (CharacterStats.Power for abilities).
//   3. Equipment properties on the definition (a staff's arcane, a symbol's divine).
//   4. Ability mastery (AbilityMastery.Damage, Heal, Cost).
//   5. Enchantments and set bonuses, pooled: each kind is added into one pool and the pool is capped
//      (EnchantTuning damageCap, postureCap ... and the set caps below) before it is applied once.
//   6. Status effects on the bearer or the target (Weakened, Fortified ...), applied by the status code itself.
// Safeguards:
//   - Nothing in a set restores a resource: mana and stamina bonuses only make things cheaper, with a floor.
//   - A triggered bonus never triggers another (GearEffects.busy) and each has its own cooldown.
//   - Nothing changes attack speed.
//   - The defensive bonus lasts less time than its cooldown, so it can never be kept up.
//   - All damage bonuses share one pool and one cap.
public enum EquipmentSetId { None, Sovereign, Hollowdeep, HollowHunter, Tidewarden }

[System.Serializable]
public class SetBonus
{
    public int pieces;
    public string text;
    public EnchantDefinition effect;
}
[System.Serializable]
public class SetDefinition
{
    public string id,name,description,sources,look;
    public SetBonus[] bonuses;
    // Where its pieces drop: the destination whose caches hold them, and whether the boss of that place drops one.
    public string home;public bool boss;
}

[System.Serializable]
public class SetTuning
{
    public static SetTuning Live=new();
    public bool enabled=true;
    // Caps on what only sets add (the enchantment caps still hold for the rest).
    public float poiseCap=.5f,riposteCap=.5f,catalystCap=.3f,schoolCap=.3f,effortFloor=.4f;
    public float wadeCap=.8f,knellCap=40,undertowCap=.25f;
    // How far the Tidewarden's bell carries.
    public float knellReach=5;
    // Chances that a secret cache or a felled boss of the set's home holds one piece.
    public float cacheChance=.22f,bossChance=.5f;
    // How close an enemy's posture break must be for Resolve to answer it.
    public float resolveReach=14;
}

public static class EquipmentSets
{
    static EnchantDefinition E(string id,string name,EnchantKind kind,float amount,float seconds=0,float cooldown=0,string text="")=>
        new(){id=id,name=name,kind=kind,amount=amount,seconds=seconds,cooldown=cooldown,description=text,weapon=true,armour=true};
    public static readonly SetDefinition[] All=
    {
        new(){id="sovereign",name="Sovereign",home="kista",boss=true,
            description="Royal plate of fallen Kista: blackened steel, gold trim and a restrained azure seam. It rewards a guard held at the right moment.",
            sources="The Sovereign of Kista and the secret caches of its ruins.",
            look="Blackened steel, brass trim, azure seam",
            bonuses=new[]{
                new SetBonus{pieces=2,text="A perfect guard presses the attacker's posture a quarter harder for 4 s.",effect=E("set.sovereign.2","Sovereign's Answer",EnchantKind.Answering,.25f,4)},
                new SetBonus{pieces=3,text="After a perfect guard, stamina costs 30% less for 4 s.",effect=E("set.sovereign.3","Sovereign's Poise",EnchantKind.Poise,.3f,4)},
                new SetBonus{pieces=4,text="Breaking an enemy's posture nearby fortifies you (once every 20 s).",effect=E("set.sovereign.4","Sovereign's Resolve",EnchantKind.Resolve,1,0,20)}}},
        new(){id="hollowdeep",name="Hollowdeep",home="hollowdeep",boss=false,
            description="Mine-forged iron set with blue crystal catalysts. It feeds on the mana of whoever wears it, and spends it well.",
            sources="The secret caches of the Hollowdeep.",
            look="Riveted iron, dark leather, blue crystal catalysts",
            bonuses=new[]{
                new SetBonus{pieces=2,text="Abilities that use mana cost 12% less.",effect=E("set.hollowdeep.2","Crystal Catalyst",EnchantKind.Catalyst,.12f)},
                new SetBonus{pieces=3,text="Arcana, Cryomancy and Gravity Magic are 15% stronger.",effect=E("set.hollowdeep.3","Deep Attunement",EnchantKind.Attunement,.15f)},
                new SetBonus{pieces=4,text="Statuses you leave last a quarter longer; weapon wounds may frostbite.",effect=E("set.hollowdeep.4","Mineral Resonance",EnchantKind.Lingering,.25f)}}},
        new(){id="hollowhunter",name="Hollow Hunter",home="",boss=false,
            description="Light hide and hound-leather harness for those who hunt the things below. Quiet, and quick to answer a miss.",
            sources="Secret caches anywhere but the Hollowdeep.",
            look="Dark hide, bone toggles, hound leather",
            bonuses=new[]{
                new SetBonus{pieces=2,text="Your steps are 20% quieter.",effect=E("set.hunter.2","Hunter's Hush",EnchantKind.Hushed,.2f)},
                new SetBonus{pieces=3,text="The first blow within 3 s of a perfect dodge deals 30% more.",effect=E("set.hunter.3","Hunter's Riposte",EnchantKind.Riposte,.3f,3)},
                new SetBonus{pieces=4,text="After a perfect dodge, stamina costs 30% less for 4 s.",effect=E("set.hunter.4","Hunter's Flow",EnchantKind.Flow,.3f,4)}}},
        new(){id="tidewarden",name="Tidewarden",home="cathedral",boss=true,
            description="Harness of the order that kept the cathedral's sluices: sea-green bronze fluted like a shell, rose glass and black pearl. It was made to be worn in the water.",
            sources="The drowned and floating reliquaries of the Drowned Cathedral, its caches, its belfry and its bishop. The guild forge can make it from bronze, rose glass and pearl.",
            look="Fluted verdigris bronze, rose glass, black pearl, dark wet cloth",
            bonuses=new[]{
                new SetBonus{pieces=2,text="Water slows you 60% less.",effect=E("set.tidewarden.2","Tidewarden's Stride",EnchantKind.Tideborn,.6f)},
                new SetBonus{pieces=3,text="A perfect guard rings like a bell: enemies within 5 m are drenched and lose posture (once every 8 s).",effect=E("set.tidewarden.3","Tidewarden's Knell",EnchantKind.Knell,22,0,8)},
                new SetBonus{pieces=4,text="You deal 15% more to anything wet.",effect=E("set.tidewarden.4","Undertow",EnchantKind.Undertow,.15f)}}},
    };
    // The fourth Hollowdeep bonus also marks wounds; it is a second effect under the same threshold.
    public static readonly EnchantDefinition Frost=new(){id="set.hollowdeep.4b",name="Mineral Resonance",kind=EnchantKind.Elemental,amount=.12f,status=StatusKind.Frostbite,weapon=true,armour=true};

    public static SetDefinition For(string id)=>string.IsNullOrEmpty(id)?null:System.Array.Find(All,s=>s.id==id);
    public static SetDefinition Of(ItemDefinition d)=>d?For(d.set):null;
    public static IEnumerable<ItemDefinition> Pieces(SetDefinition s)=>s==null?Enumerable.Empty<ItemDefinition>():
        Resources.LoadAll<ItemDefinition>("Loadout/Sets").Where(d=>d.set==s.id).OrderBy(d=>d.slot);
    // Pieces worn and counting: equipped, not sheathed, not broken. Each slot counts once, so two of a kind never do.
    public static int Worn(Inventory bag,SetDefinition s)
    {
        if(!bag || s==null)return 0;
        return bag.items.Where(i=>i.equipped && !i.sheathed && i.definition && i.definition.set==s.id && bag.Condition(i)>0)
            .Select(i=>i.definition.slot).Distinct().Count();
    }
    public static bool Any(Inventory bag)=>SetTuning.Live.enabled && bag && bag.items.Any(i=>i.equipped && i.definition && !string.IsNullOrEmpty(i.definition.set));
    // The bonuses a bearer has earned, in threshold order.
    public static IEnumerable<EnchantDefinition> Active(Inventory bag)
    {
        if(!SetTuning.Live.enabled || !bag)yield break;
        foreach(var s in All)
        {
            int n=Worn(bag,s);
            if(n<2)continue;
            foreach(var b in s.bonuses)if(n>=b.pieces)
            {
                yield return b.effect;
                if(b.effect.id=="set.hollowdeep.4")yield return Frost;
            }
        }
    }
    // One or two short lines for the inventory: the set, how much of it is worn, and the next bonus.
    public static string Line(Inventory bag,ItemDefinition d)
    {
        var s=Of(d);
        if(s==null)return "";
        int n=Worn(bag,s);
        var got=s.bonuses.Where(b=>n>=b.pieces).Select(b=>b.text).ToArray();
        var next=s.bonuses.FirstOrDefault(b=>n<b.pieces);
        string line=$"\n{s.name} set, {n} of 4 worn.";
        if(got.Length>0)line+=" "+got[got.Length-1];
        else if(next!=null)line+=$" At {next.pieces}: {next.text}";
        return line;
    }
    // Loot. Each source keeps its own dice, so a set piece never moves another roll.
    public static ItemDefinition Cache(System.Random rng,string destination)
    {
        return Piece(rng,destination,SetTuning.Live.cacheChance);
    }
    // The same roll at odds of the caller's own.
    public static ItemDefinition Piece(System.Random rng,string destination,float chance)
    {
        double roll=rng.NextDouble();int pick=rng.Next(1000);
        if(!SetTuning.Live.enabled || roll>=chance)return null;
        var s=destination=="hollowdeep"?For("hollowdeep"):destination=="cathedral"?For("tidewarden"):For("hollowhunter");
        var pieces=Pieces(s).Where(d=>d.worldPrefab).ToArray();
        return pieces.Length==0?null:pieces[pick%pieces.Length];
    }
    public static ItemDefinition Boss(System.Random rng,string destination)
    {
        double roll=rng.NextDouble();int pick=rng.Next(1000);
        var s=All.FirstOrDefault(x=>x.boss && x.home==destination);
        if(!SetTuning.Live.enabled || s==null || roll>=SetTuning.Live.bossChance)return null;
        var pieces=Pieces(s).Where(d=>d.worldPrefab).ToArray();
        return pieces.Length==0?null:pieces[pick%pieces.Length];
    }
}
