using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Progression spec sections 31 to 36: the starter weapon and armor catalogue, checked against the spec's own tables
// (copied here, not read from the builder) and then held and worn in play.
//   Unity -batchmode -executeMethod PhaseIIITest.Catalog     prints "III results N checks, M failures"
public static partial class PhaseIIITest
{
    public static void Catalog()=>Begin("catalog",CombatLabBuild.Scene);
    // Section 31 grades (STR DEX INT FTH) and section 35 costs (-1 where the spec gives none).
    static readonly (string name,string grades,int cost)[] SpecWeapons={
        ("Iron Sword","ADNN",20),("Iron Broadsword","AENN",25),("Iron Longsword","BBNN",30),("Iron Greatsword","SNNN",40),
        ("Iron Shortsword","CANN",-1),("Iron Katana","DANN",30),("Iron Scimitar","EANN",25),("Iron Rapier","NSNN",25),
        ("Iron Daggers","EANN",10),("Iron Sabre","DANN",-1),("Iron Battleaxe","ADNN",30),("Iron Greataxe","SNNN",-1),
        ("Iron Warhammer","SNNN",40),("Iron Mace","AENN",-1),("Iron Spear","CANN",20),("Iron Halberd","ADNN",-1),
        ("Iron Glaive","BBNN",-1),("Wooden Bow","EANN",25),("Apprentice Staff","NNAN",20),("Pilgrim's Scepter","NNNA",20)};
    // Section 33 weights and section 35 prices, by outfit.
    static readonly (string outfit,ArmorClass kind,float weight,int cost)[] SpecOutfits={
        ("Traveler",ArmorClass.Unarmored,3,0),("Apprentice",ArmorClass.Unarmored,4,5),("Leather",ArmorClass.Light,8,20),
        ("Padded",ArmorClass.Light,12,15),("Chainmail",ArmorClass.Medium,20,35),("IronPlate",ArmorClass.Heavy,30,50)};
    static string Code(ItemDefinition d){var g=WeaponScaling.Of(d);string L(ScaleGrade x)=>x==ScaleGrade.None?"N":x.ToString();return L(g.str)+L(g.dex)+L(g.intel)+L(g.faith);}

    // A character of its own with 7 Strength and 7 Dexterity (base 4 and 3 points each), so every weapon's requirement is met.
    static IEnumerator CatalogRun()
    {
        string was=CharacterSkills.StorageKey;
        CharacterSkills.UseStore("Dungeon.CatalogCheck.Character");CharacterSkills.ResetCharacter();
        CharacterSkills.AwardCampaign("catalog-check",6,out _);
        var add=new int[CharacterStats.Count];add[(int)CharacterStats.Attribute.Strength]=3;add[(int)CharacterStats.Attribute.Dexterity]=3;CharacterSkills.Allocate(add,out _);
        try{var run=CatalogSteps();while(run.MoveNext())yield return run.Current;}
        finally{CharacterSkills.ResetCharacter();CharacterSkills.UseStore(was);}
    }
    static IEnumerator CatalogSteps()
    {
        var armory=Resources.LoadAll<ItemDefinition>("Armory");
        var weapons=armory.Where(d=>d.category==ItemKind.Weapon).ToArray();
        Check(weapons.Length==20,$"twenty starter weapons ({weapons.Length})");
        var wrong=new List<string>();
        foreach(var (name,grades,cost) in SpecWeapons)
        {
            var d=weapons.FirstOrDefault(w=>w.displayName==name);
            if(!d){wrong.Add(name+" missing");continue;}
            if(Code(d)!=grades)wrong.Add($"{name} grades {Code(d)} not {grades}");
            if(cost>=0 && d.starterCost!=cost)wrong.Add($"{name} costs {d.starterCost} not {cost}");
            if(d.starterCost<0 || d.rarity!="Common" || !d.moveset || !d.moveset.Valid || !d.equippedModel || d.durability<=0 || d.weight<=0)wrong.Add(name+" incomplete");
        }
        Check(wrong.Count==0,"every weapon has the spec's grades and price, a moveset, a model, durability and weight"+(wrong.Count>0?": "+string.Join("; ",wrong):""));
        // Section 32: no weapon is a copy of another's behaviour.
        string Feel(ItemDefinition d)=>$"{d.damage}/{d.speed}/{d.recovery}/{d.reach}/{d.stamina}/{d.posture}/{d.clash}/{d.moveset?.name}/{Code(d)}";
        var twins=weapons.GroupBy(Feel).Where(g=>g.Count()>1).Select(g=>string.Join(" = ",g.Select(d=>d.displayName))).ToList();
        Check(twins.Count==0,"no two starter weapons handle alike"+(twins.Count>0?": "+string.Join("; ",twins):""));
        var dagger=weapons.First(w=>w.displayName=="Iron Daggers");var hammer=weapons.First(w=>w.displayName=="Iron Warhammer");
        var rapier=weapons.First(w=>w.displayName=="Iron Rapier");var katana=weapons.First(w=>w.displayName=="Iron Katana");
        var greataxe=weapons.First(w=>w.displayName=="Iron Greataxe");var spear=weapons.First(w=>w.displayName=="Iron Spear");
        var sword=weapons.First(w=>w.displayName=="Iron Sword");var halberd=weapons.First(w=>w.displayName=="Iron Halberd");
        Check(dagger.speed>=weapons.Max(w=>w.speed) && dagger.reach<=weapons.Where(w=>w.weapon!=WeaponClass.Bow).Min(w=>w.reach) && dagger.posture<=.6f,"the daggers are the quickest, shortest and lightest on posture");
        Check(hammer.posture>=weapons.Max(w=>w.posture) && hammer.clash>=weapons.Max(w=>w.clash),"the warhammer deals the most posture damage and stagger");
        Check(katana.recovery>=weapons.Where(w=>w.weapon==WeaponClass.Sword).Max(w=>w.recovery) && rapier.dexScale==ScaleGrade.S && rapier.posture<sword.posture,"the katana recovers fastest of the swords; the rapier is pure Dexterity and light on posture");
        Check(greataxe.damage>sword.damage+8 && greataxe.recovery<1 && halberd.reach>spear.reach && spear.reach>sword.reach+1,"the greataxe hits hardest with a slow recovery; the polearms reach farthest");
        var staff=weapons.First(w=>w.displayName=="Apprentice Staff");var scepter=weapons.First(w=>w.displayName=="Pilgrim's Scepter");
        Check(staff.arcane>0 && scepter.divine>0 && staff.divine==0 && scepter.arcane==0,"the staff strengthens arcane abilities and the scepter divine ones");

        var shield=armory.FirstOrDefault(d=>d.displayName=="Wooden Shield");
        Check(shield && shield.slot==GearSlot.OffHand && shield.blockBonus>0 && shield.starterCost==15,"a Wooden Shield for the off hand, 15 credits");
        var arrow=Resources.Load<ItemDefinition>("Loadout/Arrow");var bow=weapons.First(w=>w.weapon==WeaponClass.Bow);
        Check(arrow && arrow.InArmory && bow.ammo==arrow.id,"arrows are offered and the bow looses them");

        // Sections 33 and 34: six outfits of five separate pieces.
        var outfitsWrong=new List<string>();
        float lastDefense=-1;
        foreach(var (key,kind,weight,cost) in SpecOutfits)
        {
            var pieces=armory.Where(d=>d.outfit==key).ToArray();
            var slots=pieces.Select(p=>p.slot).Distinct().Count();
            float w=pieces.Sum(p=>p.weight),def=pieces.Sum(p=>p.defense),eff=pieces.Sum(p=>p.effort);int price=pieces.Sum(p=>p.starterCost);
            int expect=key=="Traveler" || key=="Apprentice"?4:5;
            if(pieces.Length!=expect || slots!=expect)outfitsWrong.Add($"{key} has {pieces.Length} pieces in {slots} slots");
            if(Mathf.Abs(w-weight)>.06f)outfitsWrong.Add($"{key} weighs {w:0.##} not {weight}");
            if(price!=cost)outfitsWrong.Add($"{key} costs {price} not {cost}");
            if(pieces.Any(p=>p.armorClass!=kind || p.category!=ItemKind.Armor || p.durability<=0 || !string.IsNullOrEmpty(p.set)))outfitsWrong.Add(key+" pieces are not plain "+kind+" armor");
            if(def<lastDefense-.011f)outfitsWrong.Add(key+" protects less than a lighter outfit");
            if(kind==ArmorClass.Unarmored && eff>0)outfitsWrong.Add(key+" costs stamina");
            lastDefense=def;
            Debug.Log($"III outfit {key}: {w:0.##} lb, {def:P0} protection, +{eff:P0} stamina, {price} credits; leaves {50-w:0.#} lb of 50");
        }
        Check(outfitsWrong.Count==0,"six outfits of head (none for Traveler and Apprentice), chest, hands, legs and feet, with the spec's weights and prices, protection rising with weight"+(outfitsWrong.Count>0?": "+string.Join("; ",outfitsWrong):""));
        var plate=armory.Where(d=>d.outfit=="IronPlate").ToArray();var leather=armory.Where(d=>d.outfit=="Leather").ToArray();
        Check(plate.Sum(p=>p.effort)>leather.Sum(p=>p.effort) && plate.Sum(p=>p.effort)<=.15f,$"plate costs more stamina than leather, and only a little (+{plate.Sum(p=>p.effort):P0})");
        // Saves find items by asset name, so no starter item may share a name or id with another item.
        var all=Resources.LoadAll<ItemDefinition>("");
        var clashes=all.GroupBy(d=>d.name).Where(g=>g.Count()>1).Select(g=>g.Key).Concat(all.Where(d=>!string.IsNullOrEmpty(d.id)).GroupBy(d=>d.id).Where(g=>g.Count()>1).Select(g=>g.Key)).ToList();
        Check(clashes.Count==0,"every item name and id is unique, so saves find the right item"+(clashes.Count>0?": "+string.Join(", ",clashes):""));

        // In play: every weapon can be held, hand rules hold, and handling numbers reach combat.
        // The whole catalogue weighs far more than one character carries; this test lifts the limit.
        bag.bonusMaxWeight+=500;
        var cant=new List<string>();
        foreach(var w in weapons)
        {
            bool held=false;
            if(!bag.items.Any(i=>i.definition==w))bag.AddItem(w.Create());
            int at=bag.items.FindIndex(i=>i.definition==w);
            for(float until=Time.time+4;!held && Time.time<until;){held=bag.Equip(at,GearSlot.MainHand);if(!held)yield return null;}
            if(!held)cant.Add(w.displayName);
        }
        Check(cant.Count==0,"every starter weapon can be held"+(cant.Count>0?": "+string.Join(", ",cant):""));
        IEnumerator Hold(ItemDefinition w){int at=bag.items.FindIndex(i=>i.definition==w);for(float until=Time.time+4;c.Weapon!=w && Time.time<until;){bag.Equip(at,GearSlot.MainHand);yield return null;}}
        bag.AddItem(shield.Create());
        var r=Hold(sword);while(r.MoveNext())yield return r.Current;
        int si=bag.items.FindIndex(i=>i.definition==shield);
        bool withSword=false;for(float until=Time.time+4;!withSword && Time.time<until;){withSword=bag.Equip(si,GearSlot.OffHand);if(!withSword)yield return null;}
        r=Hold(greataxe);while(r.MoveNext())yield return r.Current;
        Check(withSword && c.Weapon!=greataxe,"the shield goes with a one-handed sword, and a two-handed axe is refused while it is held");
        for(float until=Time.time+4;bag.items[si].equipped && Time.time<until;){bag.Unequip(si);yield return null;}

        // Stamina and posture for one light strike with each weapon.
        float Cost(ItemDefinition w,out float posture)
        {
            posture=0;
            float before=c.Stamina;
            if(!c.Request(false))return -1;
            posture=c.PostureScale;
            return before-c.Stamina;
        }
        var spend=new Dictionary<ItemDefinition,(float stamina,float posture)>();
        foreach(var w in new[]{dagger,sword,greataxe,hammer,rapier})
        {
            r=Hold(w);while(r.MoveNext())yield return r.Current;
            for(float until=Time.time+3;(c.Attack!=null || c.Stamina<99) && Time.time<until;)yield return null;
            float s=-1,p=0;for(float until=Time.time+4;s<0 && Time.time<until;){s=Cost(w,out p);if(s<0)yield return null;}spend[w]=(s,p);
            Debug.Log($"III strike {w.displayName}: {s:0.0} stamina, posture x{p:0.00}");
            for(float until=Time.time+3;c.Attack!=null && Time.time<until;)yield return null;
        }
        Check(spend[dagger].stamina>0 && spend[dagger].stamina<spend[sword].stamina && spend[sword].stamina<spend[greataxe].stamina,
            $"a strike costs more stamina with heavier weapons (daggers {spend[dagger].stamina:0.0}, sword {spend[sword].stamina:0.0}, greataxe {spend[greataxe].stamina:0.0})");
        Check(spend[hammer].posture>spend[sword].posture && spend[sword].posture>spend[rapier].posture,
            $"the warhammer breaks posture faster than the sword, and the sword faster than the rapier (x{spend[hammer].posture:0.00}, x{spend[sword].posture:0.00}, x{spend[rapier].posture:0.00})");

        // Make room in the pack: the spare weapons go.
        for(int i=bag.items.Count-1;i>=0;i--)if(!bag.items[i].equipped && bag.items[i].definition && bag.items[i].definition.category==ItemKind.Weapon)bag.Remove(i,bag.items[i].quantity);
        // Armor effort reaches every action.
        foreach(var p in plate){bag.AddItem(p.Create());int at=bag.items.FindIndex(i=>i.definition==p);for(float until=Time.time+3;!bag.items[at].equipped && Time.time<until;){bag.Equip(at,p.slot);yield return null;}}
        Check(Mathf.Abs(bag.Effort-plate.Sum(p=>p.effort))<.001f && bag.Defense>=plate.Sum(p=>p.defense)-.001f,$"a full suit of plate is worn: +{bag.Effort:P0} stamina, {bag.Defense:P0} protection");
        // Every piece is worn on the body (Agent 3's fitted models through WornArmor), outfit by outfit.
        var unworn=new List<string>();
        foreach(var (key,_,_,_) in SpecOutfits)
        {
            for(int i=bag.items.Count-1;i>=0;i--)if(!bag.items[i].equipped && bag.items[i].definition && bag.items[i].definition.category==ItemKind.Armor)bag.Remove(i,bag.items[i].quantity);
            foreach(var p in armory.Where(d=>d.outfit==key))
            {
                if(!WornArmor.Piece(p)){unworn.Add(p.name+" has no fitted model");continue;}
                int at=bag.items.FindIndex(i=>i.definition==p);
                if(at<0){bag.AddItem(p.Create());at=bag.items.FindIndex(i=>i.definition==p);}
                for(float until=Time.time+3;at>=0 && !bag.items[at].equipped && Time.time<until;){bag.Equip(at,p.slot);yield return null;}
            }
            yield return null;yield return null;
            var worn=p.GetComponentInChildren<WornArmor>();
            foreach(var piece in armory.Where(d=>d.outfit==key))
                if(!worn || !worn.Worn.TryGetValue(piece.slot,out var skin) || !skin || !skin.enabled || !skin.gameObject.activeInHierarchy)unworn.Add(piece.name+" is not shown on the body");
        }
        Check(unworn.Count==0,"every Armory armor piece shows on the body when worn"+(unworn.Count>0?": "+string.Join("; ",unworn):""));
    }
}
