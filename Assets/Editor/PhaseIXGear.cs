using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

// Phase IX M10: rarity, enchantments and what they do in the hand.
//   Unity -batchmode -executeMethod PhaseIIITest.Gear
public static partial class PhaseIIITest
{
    static IEnumerator GearRun()
    {
        foreach(var _ in Run(Arm(true)))yield return null;
        hp.ConfigureState(200,200,false);
        SenseTuning.Live.hearing=false;
        StatusTuning.Live.enabled=true;
        var rules=EnchantTuning.Live;
        IEnumerable Hold(float seconds){float until=Time.time+seconds;while(Time.time<until)yield return null;}
        var sword=c.Weapon;
        ItemDefinition Def(string key)=>Resources.Load<ItemDefinition>("Loadout/"+key);
        var plate=Def("Hauberk");var bow=Def("Longbow");var axe=Def("Battleaxe");

        // --- The table ------------------------------------------------------------------------------------------------
        bool table=rules.tiers.Length==6 && rules.tiers.Select(t=>t.name).Distinct().Count()==6 && rules.table.Select(e=>e.id).Distinct().Count()==rules.table.Length && rules.table.Length>=18 &&
            rules.table.All(e=>e.description.Length>12 && e.name!="" && e.weapon!=e.armour) && System.Enum.GetValues(typeof(EnchantKind)).Cast<EnchantKind>().Where(k=>k<EnchantKind.Poise || k==EnchantKind.Warding).All(k=>rules.table.Any(e=>e.kind==k)) && !rules.table.Any(e=>e.kind>=EnchantKind.Poise && e.kind!=EnchantKind.Warding) &&
            rules.uniques.All(u=>Def(u.item) && u.enchants.All(x=>rules.For(x)!=null)) && rules.table.Count(e=>e.Priced)>=4;
        Check(table,$"six rarities and {rules.table.Length} enchantments are data: each has an id, a name, a sentence saying what it does, and sits on weapons or on armour; every kind of effect has at least one; {rules.table.Count(e=>e.Priced)} carry a price; {rules.uniques.Length} uniques are named sets of them");

        // --- The forge ------------------------------------------------------------------------------------------------
        var made=new List<(Rarity tier,ItemDefinition d,LootItemData item)>();
        foreach(var d in new[]{sword,plate,bow,axe})
            foreach(Rarity tier in new[]{Rarity.Common,Rarity.Uncommon,Rarity.Rare,Rarity.Epic,Rarity.Legendary})
                for(int seed=0;seed<25;seed++)made.Add((tier,d,GearForge.Make(d,tier,new System.Random(seed*31+(int)tier))));
        int[] want={0,1,2,3,4};
        bool counts=made.All(m=>EnchantTuning.On(m.item).Count()==Mathf.Min(want[(int)m.tier],GearForge.Room(m.d)) && m.item.grade==(int)m.tier) && GearForge.Room(bow)==3 && GearForge.Room(sword)>=4 && GearForge.Room(plate)>=4;
        bool kinds=made.All(m=>EnchantTuning.On(m.item).Select(e=>e.kind).Distinct().Count()==EnchantTuning.On(m.item).Count());
        bool fit=made.All(m=>EnchantTuning.On(m.item).All(e=>m.d.category==ItemKind.Weapon?e.weapon:e.armour)) &&
            made.Where(m=>m.d==bow).All(m=>!EnchantTuning.On(m.item).Any(e=>e.kind==EnchantKind.Elemental || e.kind==EnchantKind.Crushing));
        bool priced=made.Where(m=>m.tier>=Rarity.Epic).All(m=>EnchantTuning.On(m.item).Count(e=>e.Priced)==1) && made.Where(m=>m.tier==Rarity.Common).All(m=>m.item.itemName==m.d.displayName && m.item.value==m.d.value);
        bool worth=made.Where(m=>m.tier>Rarity.Common).All(m=>m.item.value>m.d.value && m.item.itemName!=m.d.displayName && m.item.itemName.Contains(m.d.displayName) && Mathf.Approximately(m.item.weight,m.d.weight+EnchantTuning.On(m.item).Sum(e=>e.weight)));
        var again=GearForge.Make(axe,Rarity.Epic,new System.Random(77));var same=GearForge.Make(axe,Rarity.Epic,new System.Random(77));
        int Share(float depth,Rarity r){var rng=new System.Random(5);int n=0;for(int k=0;k<2000;k++)if(GearForge.Roll(rng,depth)==r)n++;return n;}
        int commonShallow=Share(0,Rarity.Common),commonDeep=Share(1,Rarity.Common),legendShallow=Share(0,Rarity.Legendary),legendDeep=Share(1,Rarity.Legendary),epicDeep=Share(1,Rarity.Epic);
        var named=GearForge.Make(Def("Dagger"),Rarity.Unique,new System.Random(3));
        var none=GearForge.Make(axe,Rarity.Unique,new System.Random(3));
        var sample=made.First(m=>m.tier==Rarity.Legendary && m.d==axe).item;
        Check(counts && kinds && fit && priced && worth && again.enchant==same.enchant && again.itemName==same.itemName && commonShallow>commonDeep*1.5f && legendShallow==0 && legendDeep>40 && epicDeep>legendDeep &&
            named.itemName=="Emberfang" && named.enchant=="embers,lingering,reckless" && none.grade==(int)Rarity.Legendary,
            $"500 forged items: common has none, then 1, 2, 3 and 4 enchantments, never two of a kind, weapon ones on weapons and armour ones on armour, none of the wound marks on a bow (which has room for three kinds only); epic and legendary always hold exactly one with a price; names, worth and weight follow (for one, \"{sample.itemName}\", {sample.value} gold, {sample.weight} lb). The same seed forges the same thing. Of 2000 rolls {commonShallow} are common at the gate and {commonDeep} at the bottom, legendary {legendShallow} and {legendDeep}. A unique is a named set (Emberfang)");

        // --- In the hand ----------------------------------------------------------------------------------------------
        PlacePlayer(arena);
        var post0=new GameObject("Gear target");
        post0.transform.position=arena+Vector3.forward*1.3f+Vector3.up*.96f;
        var dum=post0.AddComponent<Health>();dum.ConfigureState(9000,9000,false);
        post0.AddComponent<BoxCollider>().size=new Vector3(.72f,1.34f,.3f);
        Physics.SyncTransforms();
        int dmg=0;float post=0,cost=0;
        IEnumerable Swing()
        {
            foreach(var _ in Run(Rest()))yield return null;
            int h=dum.CurrentHealth;float s=c.Stamina,low=s,peak=0;
            c.Request(false);
            while(c.Attack!=null){low=Mathf.Min(low,c.Stamina);if(c.Phase==CombatPhase.Active)peak=Mathf.Max(peak,c.PostureScale);yield return null;}
            dmg=h-dum.CurrentHealth;post=peak;cost=s-low;
        }
        IEnumerable Take(LootItemData item,GearSlot slot)
        {
            foreach(var _ in Run(Rest()))yield return null;
            bag.items.RemoveAll(i=>!i.equipped && i.grade>0);
            if(!bag.AddItem(item))Check(false,"could not carry "+item.itemName);
            bag.Equip(bag.items.IndexOf(bag.items.Last(i=>i.definition==item.definition && i.enchant==item.enchant && !i.equipped)),slot);
            float until=Time.time+3;
            while((slot==GearSlot.MainHand && c.Weapon!=item.definition || !c.CanInteract) && Time.time<until)yield return null;
            yield return null;
        }
        foreach(var _ in Swing())yield return null;
        int plainDmg=dmg;float plainPost=post,plainCost=cost;
        bool idle=GearEffects.Of(p)==null;
        // Keen and reckless: damage adds up, and so does the price.
        foreach(var _ in Take(GearForge.With(sword,Rarity.Rare,"keen","crushing"),GearSlot.MainHand))yield return null;
        var gear=GearEffects.Of(p);
        foreach(var _ in Swing())yield return null;
        int keenDmg=dmg;float keenPost=post,keenCost=cost;
        float loud=SenseTuning.Live.loudness[(int)NoiseKind.Footstep];
        bool quietAsEver=GearEffects.Noise(c,NoiseKind.Footstep)<0;
        foreach(var _ in Take(GearForge.With(sword,Rarity.Rare,"reckless","keen"),GearSlot.MainHand))yield return null;
        foreach(var _ in Swing())yield return null;
        int rashDmg=dmg;float rashCost=cost,rashNoise=GearEffects.Noise(c,NoiseKind.Footstep);
        float cap=rules.damageCap;rules.damageCap=.1f;
        bag.Unequip(bag.items.FindIndex(i=>i.equipped && i.definition==sword));
        foreach(var _ in Take(GearForge.With(sword,Rarity.Rare,"reckless","keen"),GearSlot.MainHand))yield return null;
        foreach(var _ in Swing())yield return null;
        int cappedDmg=dmg;
        rules.damageCap=cap;
        Check(idle && gear && plainDmg>0 && keenDmg==Mathf.RoundToInt(plainDmg*1.12f) && Mathf.Abs(keenPost-plainPost*1.25f)<.01f && Mathf.Abs(keenCost-plainCost*1.1f)<.6f && quietAsEver &&
            rashDmg==Mathf.RoundToInt(plainDmg*1.37f) && rashCost>plainCost*1.1f && Mathf.Abs(rashNoise-loud*1.5f)<.01f && cappedDmg==Mathf.RoundToInt(plainDmg*1.1f),
            $"a plain sword cuts for {plainDmg} at {plainCost:F0} stamina and nothing extra is running. Keen and Crushing: {keenDmg} damage, posture x{keenPost/plainPost:F2}, {keenCost:F1} stamina. Reckless and Keen: {rashDmg} damage, {rashCost:F1} stamina, footsteps heard at {rashNoise:F0} instead of {loud:F0}. With the ceiling lowered to 10% the same sword cuts for {cappedDmg}");
        // Slayer: only against its own kind.
        foreach(var _ in Take(GearForge.With(sword,Rarity.Uncommon,"ratcatcher"),GearSlot.MainHand))yield return null;
        mob=Spawn("Scavenger",arena+Vector3.back*30,false);
        var other=Spawn("Hound",arena+Vector3.back*34,false);
        yield return null;
        int rat=GearEffects.Strike(c,mob.Life,100),dog=GearEffects.Strike(c,other.Life,100),block=GearEffects.Strike(c,dum,100);
        Object.Destroy(mob.gameObject);Object.Destroy(other.gameObject);
        // Elemental and lingering: a wound leaves the mark when the dice say so; lingering stretches it.
        System.Random Dice(bool under,double chance){for(int seed=1;;seed++){if(new System.Random(seed).NextDouble()<chance==under)return new System.Random(seed);}}
        foreach(var _ in Take(GearForge.With(sword,Rarity.Uncommon,"embers"),GearSlot.MainHand))yield return null;
        var marks=StatusBearer.Of(dum);
        gear.dice=Dice(false,.25);
        foreach(var _ in Swing())yield return null;
        bool cold=!marks.Has(StatusKind.Burning);
        gear.dice=Dice(true,.25);
        foreach(var _ in Swing())yield return null;
        bool burning=marks.Has(StatusKind.Burning);
        marks.Cleanse();marks.Clear(StatusKind.Burning);
        StatusBearer.Apply(dum,StatusKind.Burning);float usual=marks.Left(StatusKind.Burning);marks.Clear(StatusKind.Burning);
        foreach(var _ in Take(GearForge.With(sword,Rarity.Rare,"embers","lingering"),GearSlot.MainHand))yield return null;
        gear.dice=Dice(true,.25);
        foreach(var _ in Run(Rest()))yield return null;
        c.Request(false);
        float longest=0;
        while(c.Attack!=null){longest=Mathf.Max(longest,marks.Left(StatusKind.Burning));yield return null;}
        gear.dice=null;marks.Clear(StatusKind.Burning);
        Check(rat==130 && dog==100 && block==100 && cold && burning && gear.Marked==2 && usual>0 && Mathf.Abs(longest/usual-1.4f)<.08f,
            $"Ratcatcher's turns 100 into {rat} against a Scavenger and leaves a Hound's at {dog}; of Embers sets a wound burning when its dice say so and not otherwise; with Lingering the burn lasts {longest:F1}s instead of {usual:F1}s");

        // Moments: a perfect guard, a perfect dodge. The counters are the game's own; the test moves them as a guard or dodge would.
        var guardCount=typeof(CombatController).GetProperty("Deflections");var dodgeCount=typeof(CombatController).GetProperty("PerfectDodges");
        rules.For("answering").seconds=1.2f;rules.For("flow").seconds=1.2f;
        foreach(var _ in Take(GearForge.With(sword,Rarity.Uncommon,"answering"),GearSlot.MainHand))yield return null;
        foreach(var _ in Take(GearForge.With(plate,Rarity.Rare,"flow","mending"),GearSlot.Chest))yield return null;
        hp.TakeDamage(60);
        float before=GearEffects.Posture(c),effort0=GearEffects.Effort(c);int life0=hp.CurrentHealth;
        guardCount.SetValue(c,c.Deflections+1);
        yield return null;yield return null;
        float answered=GearEffects.Posture(c);bool noFlow=Mathf.Approximately(GearEffects.Effort(c),1);int life1=hp.CurrentHealth;
        dodgeCount.SetValue(c,c.PerfectDodges+1);
        yield return null;yield return null;
        float flowing=GearEffects.Effort(c);int life2=hp.CurrentHealth;
        foreach(var _ in Hold(1.4f))yield return null;
        Check(Mathf.Approximately(before,1) && Mathf.Approximately(effort0,1) && Mathf.Approximately(answered,1.6f) && noFlow && life1==life0+6 && Mathf.Approximately(flowing,.6f) && life2==life1 && gear.Mended==1 &&
            Mathf.Approximately(GearEffects.Posture(c),1) && Mathf.Approximately(GearEffects.Effort(c),1),
            $"a perfect guard: posture damage x{answered:F1} for a while and 6 health back; a perfect dodge straight after: stamina costs x{flowing:F1}, and no second mending inside its 6 seconds; both wear off");
        rules.For("answering").seconds=4;rules.For("flow").seconds=4;
        // Armour: quiet, carrying, plate, beacon, bulwark.
        float carry0=bag.MaxWeight;
        bag.Unequip(bag.items.FindIndex(i=>i.equipped && i.definition==plate));
        float carryBare=bag.MaxWeight,guardBare=bag.Defense;
        var heavy=GearForge.With(plate,Rarity.Legendary,"hushed","porter","plated","beacon");
        foreach(var _ in Take(heavy,GearSlot.Chest))yield return null;
        float step=GearEffects.Noise(c,NoiseKind.Footstep),guarded=bag.Defense;
        bool dark=!gear.Glowing;
        hp.ConfigureState(200,90,false);
        yield return null;yield return null;
        bool lit=gear.Glowing;
        hp.RestoreHealth(60);
        yield return null;yield return null;
        bool outAgain=!gear.Glowing;
        bag.Unequip(bag.items.FindIndex(i=>i.equipped && i.definition==plate));
        foreach(var _ in Take(GearForge.With(plate,Rarity.Uncommon,"bulwark"),GearSlot.Chest))yield return null;
        var me=StatusBearer.Of(p);me.Cleanse();me.Clear(StatusKind.Fortified);
        hp.TakeDamage(3);
        yield return null;
        bool tickIgnored=!me.Has(StatusKind.Fortified) && gear.Warded==0;
        hp.ReceiveHit(new CombatImpact(post0.transform,p.transform.position+Vector3.up,"test","Blow",4,0,0));
        yield return null;
        bool hardened=me.Has(StatusKind.Fortified) && gear.Warded==1;
        me.Clear(StatusKind.Fortified);
        hp.ReceiveHit(new CombatImpact(post0.transform,p.transform.position+Vector3.up,"test","Blow",4,0,0));
        yield return null;
        bool once=!me.Has(StatusKind.Fortified) && gear.Warded==1;
        Check(Mathf.Approximately(carryBare,carry0) && Mathf.Approximately(heavy.weight,plate.weight+4) && Mathf.Abs(step-loud*.6f*1.25f)<.01f && Mathf.Abs(guarded-guardBare-plate.defense-.06f)<.001f &&
            dark && lit && outAgain && tickIgnored && hardened && once,
            $"a legendary hauberk (Hushed, Porter's, Plated, of the Beacon): steps heard at {step:F1} instead of {loud:F0}, 6% more of a blow turned, 4 lb heavier, and it glows below half health and stops above it. Bulwark fortifies on a blow, not on a tick of damage, and not twice inside 12 seconds");
        float carried=0;
        bag.Unequip(bag.items.FindIndex(i=>i.equipped && i.definition==plate));
        foreach(var _ in Take(GearForge.With(plate,Rarity.Uncommon,"porter"),GearSlot.Chest))yield return null;
        carried=bag.MaxWeight;
        // Everything off: nothing lingers.
        bag.Unequip(bag.items.FindIndex(i=>i.equipped && i.definition==plate));
        bag.Unequip(bag.items.FindIndex(i=>i.equipped && i.definition==sword));
        yield return null;
        foreach(var _ in Hold(.4f))yield return null;
        Check(Mathf.Approximately(carried,carry0+10) && gear.Count==0 && Mathf.Approximately(bag.MaxWeight,carry0) && Mathf.Approximately(GearEffects.Posture(c),1) && Mathf.Approximately(GearEffects.Effort(c),1) && GearEffects.Noise(c,NoiseKind.Footstep)<0 && GearEffects.Strike(c,dum,100)==100,
            $"Porter's carries 10 lb more ({carried:F0} against {carry0:F0}); with every enchanted piece taken off, damage, posture, stamina, noise and carrying are what they were");

        // --- Out in the world -----------------------------------------------------------------------------------------
        var prize=GearForge.With(axe,Rarity.Epic,"giantsbane","storms","leaden");
        string wantEnchant=prize.enchant,wantName=prize.itemName; // the chest veils the piece itself as it sets it out
        var box=DungeonFixtures.Chest(null,"g.chest",arena+new Vector3(10,0,6),Quaternion.identity);
        box.forged.Add(prize);
        DungeonFixtures.Arm(box,new System.Random(11),new FixtureTuning{arms=1,armour=1,arrows=0},1);
        int held=box.forged.Count;
        PlacePlayer(box.transform.position+box.transform.forward*1.6f);
        yield return null;
        box.Use(p);
        yield return null;
        // Chest finds come veiled since 1b194cb (and three in ten cursed): identify it and lift any curse, then it is the same piece.
        var lying=box.Spilled.FirstOrDefault(l=>l && (l.enchant==wantEnchant || l.hiddenEnchant==wantEnchant));
        bool spilled=box.Opened && box.Spilled.Count>=3 && lying && lying.grade==(int)Rarity.Epic && (lying.itemName==wantName || lying.hiddenName==wantName);
        int slots=bag.items.Count;
        bool got=lying && bag.Collect(lying);
        var mine=bag.items.LastOrDefault();
        if(mine!=null){Professions.Lift(mine);ItemLore.Identify(mine);}
        string says=mine!=null?EnchantTuning.Describe(mine):"";
        Check(held==3 && spilled && got && bag.items.Count==slots+1 && mine.enchant==wantEnchant && mine.grade==(int)Rarity.Epic && mine.itemName==wantName && mine.value==prize.value && Mathf.Approximately(mine.weight,axe.weight+3) &&
            says.StartsWith("Epic") && says.Contains("Brutes") && says.Contains("3 lb heavier") && EnchantTuning.Colour(mine)==rules.Tier(Rarity.Epic).colour,
            $"a chest sets its enchanted things out with the rest; \"{(mine!=null?mine.itemName:"")}\" picked up from the floor is still epic with its three enchantments, its worth and its weight, and the pack describes it: {says.Replace("\n"," | ")}");
        Object.Destroy(box.gameObject);Object.Destroy(post0);
        foreach(var l in box.Spilled)if(l)Object.Destroy(l.gameObject);
        SenseTuning.Live.hearing=true;
        hp.ConfigureState(100,100,false);
    }
}
