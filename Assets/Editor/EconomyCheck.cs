using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

// Phase VIII item 133, economy balance: gold has several real uses, every use can be reached after an expedition or two,
// nobody can buy everything quickly, and no single kind of purchase swallows the rest. Arithmetic over the game's own
// definitions; it is not a playtest.
//   Unity -batchmode -executeMethod EconomyCheck.Run    prints "ECON results N checks, M failures"
public static class EconomyCheck
{
    static int checks,fails;
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("ECON FAIL "+what);}else Debug.Log("ECON ok "+what);}
    public static void Run()
    {
        checks=fails=0;
        try{Audit();}
        catch(System.Exception e){Debug.LogException(e);fails++;}
        Debug.Log($"ECON results {checks} checks, {fails} failures");
        if(Application.isBatchMode)EditorApplication.Exit(fails>0?1:0);
    }
    static void Audit()
    {
        var rules=CombatTuning.Live;
        // What an expedition brings in. The contract pays on meeting the quota; what is carried out sells at the guild.
        var run=Object.FindAnyObjectByType<RunManager>();
        int payout=60;
        var ruins=Resources.Load<DestinationDefinition>("Kista/Ruins");
        var spoils=Resources.LoadAll<BiomeDefinition>("Kista").SelectMany(b=>b.spoils??new ItemDefinition[0]).Where(d=>d).Distinct().ToList();
        float spoil=spoils.Count>0?(float)spoils.Average(d=>d.value):0;
        // A night's dungeon holds about 7 new rooms with two spoils each (Strata: 21 rooms over three nights); a party carries out
        // perhaps half. Low: the contract alone. High: the contract and half of every spoil of a three-night expedition.
        int low=payout,high=payout+Mathf.RoundToInt(21*2*spoil*.5f);
        Debug.Log($"ECON income per expedition: {low} g (contract only) to {high} g (contract and half the spoils; mean spoil {spoil:F0} g)");

        var stock=GearShop.Stock;
        var sinks=new Dictionary<string,List<(string name,int price)>>
        {
            ["weapons"]=stock.Where(d=>d.category==ItemKind.Weapon).Select(d=>(d.displayName,GearShop.Price(d))).ToList(),
            ["armour and shields"]=stock.Where(d=>d.category==ItemKind.Armor).Select(d=>(d.displayName,GearShop.Price(d))).ToList(),
            ["lights"]=stock.Where(d=>d.category==ItemKind.Light).Select(d=>(d.displayName,GearShop.Price(d))).ToList(),
            ["consumables"]=stock.Where(d=>d.category==ItemKind.Consumable).Select(d=>(d.displayName,GearShop.Price(d))).ToList(),
            ["abilities"]=AbilityLibrary.All.Where(a=>a.unavailable==null && a.price>0).Select(a=>(a.displayName,a.price)).ToList(),
            ["repairs (full wear on each weapon)"]=stock.Where(d=>d.durability>0).Select(d=>(d.displayName,Mathf.Max(1,Mathf.CeilToInt(d.value*rules.repairRate)))).ToList(),
            ["respecialization"]=new List<(string,int)>{("Redistribute attributes",CharacterProgress.RespecPrice)},
        };
        foreach(var s in sinks)Debug.Log($"ECON sink {s.Key}: {s.Value.Count} at {(s.Value.Count>0?s.Value.Min(v=>v.price)+" to "+s.Value.Max(v=>v.price):"-")} g");
        var used=sinks.Where(s=>s.Value.Count>0).ToList();
        Ok(used.Count>=6,$"gold has {used.Count} separate uses ({string.Join(", ",used.Select(s=>s.Key))})");
        Ok(used.All(s=>s.Value.Min(v=>v.price)<=high),$"something in every use can be bought after one good expedition ({high} g)");
        var dear=used.Where(s=>s.Value.Min(v=>v.price)>low).Select(s=>s.Key).ToList();
        Ok(dear.Count>0 && dear.Count<used.Count,$"the contract alone ({low} g) buys some kinds of thing but not others (not on it alone: {string.Join(", ",dear)})");
        int buyAll=used.Where(s=>!s.Key.StartsWith("repairs") && !s.Key.StartsWith("respec")).Sum(s=>s.Value.Sum(v=>v.price));
        Ok(buyAll>=high*4,$"buying every weapon, armour, light, consumable and ability once costs {buyAll} g, {buyAll/(float)high:F1} good expeditions: the player has to choose");
        var share=used.Where(s=>!s.Key.StartsWith("repairs") && !s.Key.StartsWith("respec")).Select(s=>(s.Key,s.Value.Sum(v=>v.price)/(float)buyAll)).OrderByDescending(x=>x.Item2).ToList();
        Debug.Log("ECON share of the buy-everything total: "+string.Join(", ",share.Select(x=>x.Key+" "+x.Item2.ToString("P0")))+" (follows how many things each kind holds)");
        // The three big kinds of purchase overlap in price, so none is always the cheap way, or the dear way, to grow stronger.
        var big=new[]{"weapons","armour and shields","abilities"}.Select(k=>sinks[k]).ToList();
        bool overlap=big.All(x=>big.All(y=>x==y || x.Min(v=>v.price)<=y.Max(v=>v.price) && y.Min(v=>v.price)<=x.Max(v=>v.price)));
        Ok(overlap,"weapon, armour and ability prices overlap: no kind is always cheaper or always dearer than the others");
        // A weapon bought new and one repaired: mending must be the cheaper way to keep a weapon, but not free.
        var bought=stock.Where(d=>d.category==ItemKind.Weapon && d.durability>0).ToList();
        Ok(bought.Count>0 && bought.All(d=>{int fix=Mathf.CeilToInt(d.value*rules.repairRate);return fix>0 && fix<GearShop.Price(d);}),$"repairing a worn-out weapon costs {rules.repairRate:P0} of its value: cheaper than a new one ({rules.shopMarkup:F1}x value), never free");
        // Selling back what was bought never makes money.
        Ok(stock.All(d=>d.value<GearShop.Price(d)),"anything bought sells back for less than it cost");
        // Prices live in data the designer can change without code.
        Ok(rules.shopMarkup>=1 && rules.respecPrice>0 && rules.repairRate>0 && AbilityLibrary.All.Where(a=>a.unavailable==null).All(a=>a.price>=0) && stock.All(d=>d.value>0),
            "prices are data: item values, ability prices, and the markup, repair rate and respecialization price in CombatTuning");
        Debug.Log("ECON note: a second preset is refused and gives nothing (SkillsCheck.Presets), so starting gear cannot be farmed by switching");
    }
}
