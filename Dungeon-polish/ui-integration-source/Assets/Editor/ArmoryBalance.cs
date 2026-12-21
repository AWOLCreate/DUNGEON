using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Progression spec sections 56 to 58: a measured comparison of the twenty starter weapons for four builds, from the
// same numbers combat uses (WeaponScaling, the moveset's opening strike, the item's speed, recovery, stamina and
// posture). Writes Art/PhaseXI/BALANCE.md and fails when one weapon is at least as good as another in every respect.
//   Unity -batchmode -executeMethod ArmoryBalance.Report     prints "BALANCE results N weapons, M dominated"
public static class ArmoryBalance
{
    public sealed class Row
    {
        public ItemDefinition item;public float hit,str12,dex12,hybrid,seconds,dps,stamina,perStamina,posture,posturePerSecond,reach,weight;public int cost;
    }
    static float Dmg(ItemDefinition d,int str,int dex)=>WeaponScaling.Damage(d,CharacterStats.PhysicalDamage(str),CharacterStats.FinesseDamage(dex),0,0,d.damage).Total;
    public static List<Row> Measure()
    {
        var rows=new List<Row>();
        foreach(var d in Resources.LoadAll<ItemDefinition>("Armory").Where(d=>d.category==ItemKind.Weapon).OrderBy(d=>d.starterCost).ThenBy(d=>d.displayName))
        {
            var a=d.moveset.combo[0];
            // The strike's length at this weapon's speed, with the part after the blow quickened or slowed by its recovery.
            float length=a.duration/Mathf.Clamp(d.speed,.2f,3);
            float seconds=length*(a.active.y+(1-a.active.y)/Mathf.Clamp(d.recovery,.4f,2.5f));
            float scale=a.damageScale>0?a.damageScale:1;
            float stamina=a.stamina*d.stamina*(1f);
            var r=new Row{item=d,seconds=seconds,stamina=stamina,reach=d.reach,weight=d.weight,cost=d.starterCost,
                hit=Dmg(d,0,0)*scale,str12=Dmg(d,12,0)*scale,dex12=Dmg(d,0,12)*scale,hybrid=Dmg(d,6,6)*scale,
                posture=(a.postureScale>0?a.postureScale:1)*d.posture};
            float best=Mathf.Max(r.str12,r.dex12,r.hybrid);
            r.dps=best/seconds;r.perStamina=stamina>0?best/stamina:best;r.posturePerSecond=r.posture/seconds;
            rows.Add(r);
        }
        return rows;
    }
    // A dominates B when it is at least as good in every respect and better in one.
    static float[] Scores(Row r)=>new[]{r.dps,Mathf.Max(r.str12,r.dex12,r.hybrid),r.perStamina,r.posturePerSecond,r.reach,-r.weight,-r.cost,r.item.blockBonus,
        r.item.arcane+r.item.divine,r.item.twoHanded?0:1,r.item.weapon==WeaponClass.Bow?1:0};
    public static List<(Row a,Row b)> Dominated(List<Row> rows)
    {
        var found=new List<(Row,Row)>();
        foreach(var a in rows)foreach(var b in rows)
        {
            if(a==b)continue;
            var x=Scores(a);var y=Scores(b);
            bool all=true,any=false;
            for(int i=0;i<x.Length;i++){if(x[i]<y[i]-1e-4f)all=false;if(x[i]>y[i]+1e-4f)any=true;}
            if(all && any)found.Add((a,b));
        }
        return found;
    }
    public static void Report()
    {
        var rows=Measure();var dom=Dominated(rows);
        var s=new StringBuilder();
        s.Append("# Starter weapon balance\n\nMeasured by `ArmoryBalance.Report` from the game's own numbers: the opening light strike of each weapon's moveset, the item's speed, recovery, stamina and posture, and the scaling formula (`WeaponScaling`). Builds spend 12 points: all Strength, all Dexterity, or 6 and 6.\n\n");
        s.Append("| Weapon | Cost | lb | Grades | Hit (none) | STR 12 | DEX 12 | 6/6 | Strike s | Best DPS | Stamina/hit | Dmg per stamina | Posture/hit | Posture/s | Reach |\n|---|---:|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|\n");
        foreach(var r in rows)
            s.Append($"| {r.item.displayName} | {r.cost} | {r.weight:0.#} | {WeaponScaling.Of(r.item)} | {r.hit:0.0} | {r.str12:0.0} | {r.dex12:0.0} | {r.hybrid:0.0} | {r.seconds:0.00} | {r.dps:0.0} | {r.stamina:0.0} | {r.perStamina:0.0} | {r.posture:0.00} | {r.posturePerSecond:0.00} | {r.reach:0.0} |\n");
        Row Top(System.Func<Row,float> f)=>rows.OrderByDescending(f).First();
        s.Append("\n## What each is best at\n\n");
        s.Append($"- Most damage per second: {Top(r=>r.dps).item.displayName}.\n- Hardest single blow: {Top(r=>Mathf.Max(r.str12,r.dex12,r.hybrid)).item.displayName}.\n");
        s.Append($"- Most damage per point of stamina: {Top(r=>r.perStamina).item.displayName}.\n- Fastest posture break: {Top(r=>r.posturePerSecond).item.displayName}.\n");
        s.Append($"- Longest reach (melee): {rows.Where(r=>r.item.weapon!=WeaponClass.Bow).OrderByDescending(r=>r.reach).First().item.displayName}.\n- Lightest: {rows.OrderBy(r=>r.weight).First().item.displayName}.\n");
        s.Append("\n## Dominance\n\nA weapon is dominated when another is at least as good in damage per second, best hit, damage per stamina, posture per second, reach, weight, cost, guard, ability bonus, hands and range, and better in one.\n\n");
        s.Append(dom.Count==0?"No starter weapon is dominated: each has something it does better than every other.\n":string.Join("\n",dom.Select(p=>$"- {p.b.item.displayName} is dominated by {p.a.item.displayName}"))+"\n");
        var split=rows.Where(r=>{var g=WeaponScaling.Of(r.item);return g.str!=g.dex && g.str!=ScaleGrade.None && g.dex!=ScaleGrade.None && r.hybrid>Mathf.Max(r.str12,r.dex12)+.05f;}).Select(r=>r.item.displayName).ToList();
        s.Append("\n## Finding: splitting points\n\n");
        string names=string.Join(", ",split);
        s.Append(split.Count==0?"No weapon with unequal grades rewards an even split over its main attribute.\n":$"Because each attribute bonus grows more slowly the more points it has (CharacterStats), an even 6 and 6 split gives more damage than 12 in the main attribute on {split.Count} weapons with unequal grades: {names}. A specialist still wins with a specialised weapon (a pure Strength or pure Dexterity one), so hybrids do not beat specialists outright, but the softer curve means points spread across Strength and Dexterity are rarely wasted. If focus should pay more, the attribute curve (Agent 1) is the place to change it; the grades here would not need to move.\n");
        s.Append("\nNot measured here: enemy behaviour, critical hits (Agent 1's talents), mobility while attacking, and the feel of the strikes in play. Those need a playtest.\n");
        Directory.CreateDirectory("Art/PhaseXI");
        File.WriteAllText("Art/PhaseXI/BALANCE.md",s.ToString());
        foreach(var p in dom)Debug.LogError($"BALANCE FAIL {p.b.item.displayName} is dominated by {p.a.item.displayName}");
        Debug.Log($"BALANCE results {rows.Count} weapons, {dom.Count} dominated");
        if(Application.isBatchMode)EditorApplication.Exit(dom.Count>0?1:0);
    }
}
