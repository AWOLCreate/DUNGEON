using System.Collections.Generic;
using UnityEngine;

// Section 21: one finishing strike per weapon family and grip, built on the moveset's own finisher (cost, contact
// shape, sounds) and varied in pose, timing, approach, delivery height and recovery. The target's build adapts it:
// a low or four-legged body is finished downward, a large one upward at its core.
// Curved: katana and other curved swords (R21.10). Wand, Tome, Gauntlet: the wand, grimoire and runic gauntlet conduits
// (R21.15, R21.16). New families are appended last so serialized values keep their meaning.
public enum ExecutionFamily { Unarmed, Shield, Blade, Longblade, Greatblade, Dagger, Paired, Spear, Polearm, Axe, Greataxe, Mace, Hammer, Focus, Bow, Curved, Wand, Tome, Gauntlet }

public readonly struct ExecutionVariant
{
    public readonly ExecutionFamily family;
    public readonly ExecutionShape shape;
    public readonly bool twoHanded;
    public readonly string name, clip;
    // Gap from the target's surface the approach settles at, longest alignment step, duration multiplier,
    // where in the strike the blow lands (normalized), hit-stop, damage weight, recovery multiplier, core height share.
    public readonly float standoff, lunge, pace, impact, stop, weight, recovery, aim;
    public ExecutionVariant(ExecutionFamily f,ExecutionShape s,bool two,string n,string c,float standoff,float lunge,float pace,float impact,float stop,float weight,float recovery,float aim)
    {family=f;shape=s;twoHanded=two;name=n;clip=c;this.standoff=standoff;this.lunge=lunge;this.pace=pace;this.impact=impact;this.stop=stop;this.weight=weight;this.recovery=recovery;this.aim=aim;}
    // The same variant with another pose and name (ExecutionStyles: how the body was broken refines the weapon's finish).
    public ExecutionVariant With(string c,string n)=>new(family,shape,twoHanded,string.IsNullOrEmpty(n)?name:n,string.IsNullOrEmpty(c)?clip:c,standoff,lunge,pace,impact,stop,weight,recovery,aim);
    public override string ToString()=>$"{name} ({family}{(twoHanded?" 2H":"")}, {shape})";
}

public static class ExecutionVariants
{
    // family -> (motion, clip, standoff, lunge, pace, impact, stop, weight, recovery)
    static readonly Dictionary<ExecutionFamily,(string name,string clip,float standoff,float lunge,float pace,float impact,float stop,float weight,float recovery)> table=new()
    {
        // Arming sword, rapier: displacement into a precision thrust.
        {ExecutionFamily.Blade,     ("Displacing thrust","FinishThrust",.55f,1.1f,.95f,.42f,.10f,1.00f,1.00f)},
        // Longsword in both hands: committed planted overhead.
        {ExecutionFamily.Longblade, ("Planted overhead","FinishOverhead",.6f,.9f,1.05f,.46f,.13f,1.10f,1.05f)},
        // Greatsword: committed rotational finish.
        {ExecutionFamily.Greatblade,("Rotational finish","FinishRotation",.7f,.8f,1.12f,.5f,.15f,1.20f,1.15f)},
        // Dagger: close precision sequence.
        {ExecutionFamily.Dagger,    ("Close precision","FinishStab",.3f,1.25f,.85f,.4f,.08f,.95f,.9f)},
        // Dual daggers: crossing finish.
        {ExecutionFamily.Paired,    ("Crossing finish","FinishCross",.32f,1.2f,.9f,.44f,.09f,1.00f,.9f)},
        // Spear one-handed: step-in extension.
        {ExecutionFamily.Spear,     ("Step-in extension","FinishExtend",.95f,.8f,1.0f,.42f,.10f,1.00f,1.0f)},
        // Polearm in both hands: shaft rotation into a sweep.
        {ExecutionFamily.Polearm,   ("Shaft sweep","FinishShaft",.9f,.8f,1.08f,.5f,.12f,1.10f,1.1f)},
        // Hand axe: compact cleave.
        {ExecutionFamily.Axe,       ("Compact cleave","FinishCleave",.5f,1.0f,1.0f,.44f,.12f,1.05f,1.0f)},
        // Greataxe / battleaxe in both hands: weighted rotational arc.
        {ExecutionFamily.Greataxe,  ("Weighted arc","FinishArc",.65f,.85f,1.12f,.5f,.15f,1.20f,1.15f)},
        // Mace: planted crushing strike.
        {ExecutionFamily.Mace,      ("Planted crush","FinishCrush",.5f,1.0f,1.02f,.46f,.14f,1.05f,1.1f)},
        // Warhammer: planted crushing strike with its own long recovery.
        {ExecutionFamily.Hammer,    ("Hammer crush","FinishHammer",.6f,.85f,1.1f,.5f,.16f,1.20f,1.3f)},
        // Staff, wand, tome: concentrated discharge into the core.
        {ExecutionFamily.Focus,     ("Concentrated discharge","FinishDischarge",.7f,.9f,1.0f,.45f,.10f,1.00f,1.0f)},
        // Bow: a stave strike and a point-blank loose are not authored; the stave drives the body open.
        {ExecutionFamily.Bow,       ("Stave drive","FinishStave",.55f,1.0f,1.0f,.44f,.10f,.85f,1.0f)},
        // Unarmed: guard displacement into a combination.
        {ExecutionFamily.Unarmed,   ("Displacing combination","FinishCombination",.35f,1.2f,.95f,.44f,.10f,1.00f,.95f)},
        // Shield on the arm, one-handed weapon or none: shield-driven follow-up.
        {ExecutionFamily.Shield,    ("Shield drive","FinishShield",.45f,1.1f,1.0f,.44f,.12f,1.05f,1.0f)},
        // Katana, curved sword: a quick drawing cut, the blade carried round in one fluid rotation.
        {ExecutionFamily.Curved,    ("Drawing cut","FinishDraw",.6f,1.05f,.88f,.4f,.10f,1.05f,.95f)},
        // Wand: drawn up by the ear and its point snapped into the heart, a focused burst at touching range.
        {ExecutionFamily.Wand,      ("Focused burst","FinishBurst",.45f,1.15f,.85f,.42f,.09f,.95f,.9f)},
        // Tome: tucked to the chest, then its open face pressed into the body, a sealing construct.
        {ExecutionFamily.Tome,      ("Sealing page","FinishSeal",.5f,1.05f,1.0f,.46f,.12f,1.00f,1.05f)},
        // Runic gauntlet: the fist chambered at the hip, the hips turned through a straight cross into the chest.
        {ExecutionFamily.Gauntlet,  ("Runic cross","FinishRune",.38f,1.2f,.92f,.44f,.11f,1.05f,.95f)},
    };
    // Target adaptations by build. Low and four-legged bodies are finished downward, large bodies upward, and bodies with
    // no person's or beast's torso (crystal hides, burrowers, mimics) are driven straight into their core joint: blades
    // and shafts by a full extension, heavy heads by a planted crush, a focus by its discharge, bare hands by the shield
    // drive's shoulder.
    static string Adapt(ExecutionFamily f,ExecutionShape s,string clip)
    {
        if(s==ExecutionShape.Low || s==ExecutionShape.Quadruped)
            return f switch{ExecutionFamily.Unarmed or ExecutionFamily.Shield or ExecutionFamily.Gauntlet=>"FinishStomp",
                ExecutionFamily.Axe or ExecutionFamily.Greataxe or ExecutionFamily.Mace or ExecutionFamily.Hammer or ExecutionFamily.Focus or ExecutionFamily.Wand or ExecutionFamily.Tome=>"FinishDrop",_=>"FinishPlunge"};
        // A flier hangs at head height or above: a weapon is driven up into it from a crouch, bare hands (a shield arm, a
        // gauntlet) reach up and seize it out of the air; a focus, wand, tome or bow keeps its own aimed finish.
        if(s==ExecutionShape.Flier)
            return f switch{ExecutionFamily.Unarmed or ExecutionFamily.Shield or ExecutionFamily.Gauntlet=>"FinishSnatch",
                ExecutionFamily.Focus or ExecutionFamily.Wand or ExecutionFamily.Tome or ExecutionFamily.Bow=>clip,_=>"FinishRise"};
        if(s==ExecutionShape.Large)
            return f switch{ExecutionFamily.Unarmed or ExecutionFamily.Shield or ExecutionFamily.Bow or ExecutionFamily.Gauntlet or ExecutionFamily.Wand or ExecutionFamily.Tome=>clip,_=>"FinishRise"};
        if(s==ExecutionShape.Nonhumanoid)
            return f switch{ExecutionFamily.Axe or ExecutionFamily.Greataxe or ExecutionFamily.Mace or ExecutionFamily.Hammer=>"FinishCrush",
                ExecutionFamily.Focus=>"FinishDischarge",ExecutionFamily.Wand or ExecutionFamily.Tome or ExecutionFamily.Gauntlet=>clip,
                ExecutionFamily.Bow=>"FinishStave",ExecutionFamily.Unarmed or ExecutionFamily.Shield=>"FinishShield",_=>"FinishExtend"};
        return clip;
    }
    // Katana, scimitar, sabre and other curved swords, by item id (they share WeaponClass.Sword).
    public static bool Curved(ItemDefinition w)
    {
        string id=(w && w.id!=null?w.id:"").ToLowerInvariant();
        return id.Contains("katana") || id.Contains("scimitar") || id.Contains("sabre") || id.Contains("saber") || id.Contains("curved");
    }
    public static ExecutionFamily Family(ItemDefinition w,bool twoHanded,bool shielded)
    {
        if(!w)return shielded?ExecutionFamily.Shield:ExecutionFamily.Unarmed;
        if(w.conduit!=ConduitKind.None && w.weapon==WeaponClass.None)return w.conduit switch
            {ConduitKind.Wand=>ExecutionFamily.Wand,ConduitKind.Grimoire=>ExecutionFamily.Tome,ConduitKind.RunicGauntlet=>ExecutionFamily.Gauntlet,_=>ExecutionFamily.Focus};
        return w.weapon switch
        {
            WeaponClass.Sword=>Curved(w)?ExecutionFamily.Curved:twoHanded?ExecutionFamily.Longblade:shielded?ExecutionFamily.Shield:ExecutionFamily.Blade,
            WeaponClass.Greatsword=>ExecutionFamily.Greatblade,
            WeaponClass.Dagger=>w.paired?ExecutionFamily.Paired:ExecutionFamily.Dagger,
            WeaponClass.Polearm=>twoHanded?ExecutionFamily.Polearm:ExecutionFamily.Spear,
            WeaponClass.Axe=>twoHanded?ExecutionFamily.Greataxe:ExecutionFamily.Axe,
            WeaponClass.Mace=>twoHanded?ExecutionFamily.Hammer:shielded?ExecutionFamily.Shield:ExecutionFamily.Mace,
            WeaponClass.Hammer=>ExecutionFamily.Hammer,
            WeaponClass.Bow=>ExecutionFamily.Bow,
            _=>w.conduit!=ConduitKind.None?ExecutionFamily.Focus:ExecutionFamily.Blade
        };
    }
    public static ExecutionShape ShapeOf(float height,float radius,bool quadruped)=>ShapeOf(height,radius,quadruped,false);
    public static ExecutionShape ShapeOf(float height,float radius,bool quadruped,bool nonhumanoid)
    {
        if(height<1.05f)return quadruped?ExecutionShape.Quadruped:ExecutionShape.Low;
        if(height>2.35f || radius>.9f)return ExecutionShape.Large;
        return quadruped?ExecutionShape.Quadruped:nonhumanoid?ExecutionShape.Nonhumanoid:ExecutionShape.Humanoid;
    }
    // The code defaults, as Inspector rows (ExecutionRules.families).
    public static List<ExecutionRules.FamilyTuning> Defaults()
    {
        var list=new List<ExecutionRules.FamilyTuning>();
        foreach(var kv in table)list.Add(new ExecutionRules.FamilyTuning{family=kv.Key,name=kv.Value.name,clip=kv.Value.clip,standoff=kv.Value.standoff,
            lunge=kv.Value.lunge,pace=kv.Value.pace,impact=kv.Value.impact,stop=kv.Value.stop,weight=kv.Value.weight,recovery=kv.Value.recovery});
        return list;
    }
    public static ExecutionVariant For(ItemDefinition w,bool twoHanded,bool shielded,ExecutionShape shape)
    {
        var rules=ExecutionRules.Live;
        var unique=rules.Item(w);
        var f=unique!=null && unique.replaceFamily?unique.family:Family(w,twoHanded,shielded);
        var r=table[f];
        if(rules.Family(f) is {} t)r=(t.name,t.clip,t.standoff,t.lunge,t.pace,t.impact,t.stop,t.weight,t.recovery);
        if(unique!=null)
        {
            if(!string.IsNullOrEmpty(unique.clip))r.clip=unique.clip;
            if(!string.IsNullOrEmpty(unique.name))r.name=unique.name;
            r.weight*=Mathf.Max(0,unique.weight);
        }
        float aim=shape switch{ExecutionShape.Low=>.55f,ExecutionShape.Quadruped=>.6f,ExecutionShape.Large=>.58f,ExecutionShape.Nonhumanoid=>.5f,ExecutionShape.Flier=>.5f,_=>.66f};
        // A downward finish lands a touch later (the drop), an upward one on a large body needs a longer step in.
        float pace=r.pace*(shape==ExecutionShape.Low || shape==ExecutionShape.Quadruped?1.05f:1);
        float standoff=r.standoff*(shape==ExecutionShape.Large?1.15f:shape==ExecutionShape.Low?.85f:shape==ExecutionShape.Nonhumanoid?1.1f:1);
        return new ExecutionVariant(f,shape,twoHanded,r.name+(shape==ExecutionShape.Humanoid?"":" ("+shape.ToString().ToLowerInvariant()+")"),
            Adapt(f,shape,r.clip),standoff,r.lunge,pace,r.impact,r.stop,r.weight,r.recovery,aim);
    }
    public static IEnumerable<ExecutionFamily> Families=>table.Keys;
    public static IEnumerable<string> Clips
    {
        get
        {
            var seen=new HashSet<string>();
            foreach(var r in table.Values)if(seen.Add(r.clip))yield return r.clip;
            foreach(var c in new[]{"FinishPlunge","FinishDrop","FinishStomp","FinishRise","FinishSnatch"})if(seen.Add(c))yield return c;
        }
    }

    // The authored poses: a variant's clip is only used once it exists in the baked strike library; until then the
    // moveset's own finisher pose plays (the timing, approach and delivery still vary). DungeonClash.bytes holds them.
    public static bool Authored(string clip)=>DungeonGait.HasPose(clip);

    // One copy of the moveset's finisher per variant, made once and kept: never per frame.
    static readonly Dictionary<(AttackDefinition,string,float),AttackDefinition> made=new();
    public static AttackDefinition Strike(AttackDefinition basis,in ExecutionVariant v)
    {
        if(basis==null)return null;
        var key=(basis,v.clip,v.pace);
        if(made.TryGetValue(key,out var a))return a;
        a=JsonUtility.FromJson<AttackDefinition>(JsonUtility.ToJson(basis));
        if(Authored(v.clip))a.clip=v.clip;
        a.duration=basis.duration*v.pace;
        float at=Mathf.Clamp(v.impact,.2f,.8f);
        // The blow lands at the variant's impact; the contact window brackets it.
        a.active=new Vector2(at,Mathf.Min(.95f,at+.18f));
        a.buffer=new Vector2(Mathf.Min(a.buffer.x,at*.5f),Mathf.Max(a.buffer.y,at+.25f));
        a.hitStop=v.stop;
        made[key]=a;
        return a;
    }
}
