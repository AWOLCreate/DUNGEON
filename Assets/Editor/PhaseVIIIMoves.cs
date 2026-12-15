using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Phase VIII items 49 and 51, the moveset architecture: every style in the game is read and each thing a family may define
// is looked for in it. Data only; what the strikes do is measured by the combat suites.
public static partial class PhaseIIITest
{
    public static void Moves()=>Begin("ixmoves",CombatLabBuild.Scene);

    static IEnumerator MovesRun()
    {
        yield return null;
        var styles=new List<(string name,CombatMoveset m,ItemDefinition item)>();
        styles.Add(("Unarmed",Resources.Load<CombatMoveset>("Loadout/Boxing"),null));
        foreach(string key in new[]{"Wayfarer","Mace","Staff","Greatsword","Spear","Warhammer","Dagger","Battleaxe","Longbow"})
        {
            var d=Resources.Load<ItemDefinition>("Loadout/"+key);
            styles.Add((key=="Wayfarer"?"Sword":key,d?d.moveset:null,d));
        }
        Check(styles.All(s=>s.m && s.m.Valid) && styles.Select(s=>s.m).Distinct().Count()==styles.Count,
            $"{styles.Count} styles, each with a valid moveset of its own: {string.Join(", ",styles.Select(s=>s.name))}");
        IEnumerable<AttackDefinition> Every(CombatMoveset m)
        {
            foreach(var a in m.combo)yield return a;
            yield return m.heavy;
            if(m.rushLight!=null && m.rushLight.Valid)yield return m.rushLight;
            if(m.rushHeavy!=null && m.rushHeavy.Valid)yield return m.rushHeavy;
            if(m.moves!=null)foreach(var a in m.moves)if(a!=null)yield return a;
        }
        // What a family may define, and how to see that it has.
        var features=new (string name,System.Func<CombatMoveset,ItemDefinition,bool> has)[]
        {
            ("light combination",(m,d)=>m.combo.Length>=2),
            ("heavy",(m,d)=>m.heavy!=null && m.heavy.Valid),
            ("directional strikes",(m,d)=>new[]{AttackDirection.Left,AttackDirection.Right,AttackDirection.High,AttackDirection.Low}.Count(x=>m.Resolve(AttackContext.Standing,false,x)?.direction==x)>=3),
            ("rush",(m,d)=>m.Resolve(AttackContext.Sprint,false)!=null || m.Resolve(AttackContext.Sprint,true)!=null),
            ("crouched",(m,d)=>m.Resolve(AttackContext.Crouch,false)!=null || m.Resolve(AttackContext.Crouch,true)!=null),
            ("sliding",(m,d)=>m.Resolve(AttackContext.Slide,false)!=null || m.Resolve(AttackContext.Slide,true)!=null),
            ("aerial",(m,d)=>m.Resolve(AttackContext.Air,false)!=null || m.Resolve(AttackContext.Air,true)!=null),
            ("charged",(m,d)=>Every(m).Any(a=>a.charge)),
            ("clash strength",(m,d)=>Every(m).Any(a=>a.ClashStrength>0)),
            ("guard pose",(m,d)=>DungeonGait.HasPose(m.guard)),
            ("perfect guard",(m,d)=>m.allowParry && m.parryWindow>0),
            ("morphs",(m,d)=>Every(m).Any(a=>a.morphs!=null && a.morphs.Length>0)),
            ("strikes out of a step",(m,d)=>Every(m).Any(a=>a.context==AttackContext.Evasive && a.Valid)),
            ("perfect-dodge counter",(m,d)=>m.Resolve(AttackContext.PerfectDodge,false)!=null || m.Resolve(AttackContext.PerfectDodge,true)!=null),
            ("riposte",(m,d)=>m.Resolve(AttackContext.Riposte,false)!=null || m.Resolve(AttackContext.Riposte,true)!=null),
            ("execution",(m,d)=>m.Resolve(AttackContext.Execution,false)!=null || m.Resolve(AttackContext.Execution,true)!=null),
            ("stamina costs",(m,d)=>Every(m).All(a=>a.stamina>0)),
            ("momentum scaling",(m,d)=>Every(m).Any(a=>a.minSpeed>0 && (a.healthMomentum>0 || a.postureMomentum>0))),
            ("durability",(m,d)=>d==null || d.durability>0),
        };
        var missing=new List<string>();int cells=0,filled=0;
        foreach(var f in features)
        {
            var without=styles.Where(s=>!f.has(s.m,s.item)).Select(s=>s.name).ToList();
            cells+=styles.Count;filled+=styles.Count-without.Count;
            if(without.Count>0)missing.Add($"{f.name}: not {string.Join(", ",without)}");
        }
        // Feints and dodges are shared rules every style uses, not per-family data.
        bool core=features.All(f=>f.has(styles[0].m,null) && f.has(styles[1].m,styles[1].item));
        // Every gap has to be a decision, not an accident: the hammer and the bow do not parry; the staff and the daggers are quick and have no held heavy.
        var meant=new HashSet<string>{"perfect guard: not Warhammer, Longbow","charged: not Staff, Dagger"};
        var unexplained=missing.Where(x=>!meant.Contains(x)).ToList();
        Check(core,$"bare hands and the sword define all {features.Length} things a family may define");
        Check(unexplained.Count==0,
            $"across {styles.Count} styles {filled} of {cells} are defined. By design: {string.Join("; ",missing.Where(meant.Contains))}"+(unexplained.Count>0?". NOT explained: "+string.Join("; ",unexplained):""));
        // Per-family difference is real, not ten copies: each thing below takes several values across the styles.
        int combos=styles.Select(s=>string.Join(" ",s.m.combo.Select(a=>a.clip))).Distinct().Count();
        int arcs=styles.Select(s=>s.m.guardArc).Distinct().Count(),soak=styles.Select(s=>s.m.mitigation).Distinct().Count();
        int reaches=styles.Select(s=>s.m.combo[0].range).Distinct().Count(),costs=styles.Select(s=>Mathf.Round(s.m.combo[0].stamina*10)).Distinct().Count();
        Check(combos>=7 && arcs>=5 && soak>=5 && reaches>=6 && costs>=4,
            $"the families differ: {combos} different light combinations, {reaches} reaches, {costs} stamina costs for the opening strike, {arcs} guard arcs and {soak} guard strengths");
        // Item 51: what the architecture already carries for weapons to come.
        var ds=styles.Where(s=>s.item).Select(s=>s.item).ToList();
        bool two=ds.Any(d=>d.twoHanded),pair=ds.Any(d=>d.paired),shot=ds.Any(d=>!string.IsNullOrEmpty(d.ammo));
        bool left=styles.Any(s=>s.item && s.m.combo.Any(a=>a.source==StrikeSource.LeftHand));
        bool fists=styles[0].m.combo.All(a=>a.source==StrikeSource.LeftHand || a.source==StrikeSource.RightHand);
        var classes=ds.Select(d=>d.weapon).Distinct().ToList();
        Check(two && pair && shot && left && fists && classes.Count>=8,
            $"for weapons to come: {classes.Count} weapon classes in use ({string.Join(", ",classes)}); two-handed weapons, a paired weapon striking with either hand, and a weapon that needs ammunition all exist; "+
            "a gauntlet would be an item carrying a moveset of hand strikes like the unarmed one, and a polearm is the spear's class");
    }
}
