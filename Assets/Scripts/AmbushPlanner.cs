using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Section 48: what a surviving group can afford to prepare in one night, and which of its ideas it carries out.
//
// Budget   from its numbers (surviving members x perMember x intelligence), the time it has (a whole night, or the rest of
//          one after a midnight carry-out), access (more than one room of territory), local resources (loose things to work
//          with) and infrastructure (a trap of its own or a wire site in its territory), capped. An eliminated group has none.
// Costs    wire 2, hiding place 2, bait 3, barricade 4, net 4, concealed pit 6 (TrapTuning); extinguishing selected lights 2
//          and an alarm on a line already paid for 1 (AmbushTuning). A candidate lists its components by key and a component
//          a group has already bought this night is not paid again (an alarm on tonight's wire costs only the alarm).
// Choice   candidates are scored from the group's own knowledge (what its survivors saw, heard and found), filtered by what
//          the expedition day allows (AmbushTuning.days), and accepted in score order while the group's budget, the night's
//          total-change cap and each room's local danger cap allow, and while no other group holds the tile or the roles
//          cannot be filled. A candidate that cannot fit is simplified (optional roles and components dropped) or rejected
//          with its reason. Nothing is forced: no quota, and a candidate that fails when carried out is refunded and logged.
public sealed class AmbushCandidate
{
    public string group,kind,tile,note="",evidence="",reason="";
    public float score;
    public readonly List<(string key,int cost)> parts=new();
    public readonly List<(string key,int cost)> optional=new();
    public ScavRole[] roles=new ScavRole[0],optionalRoles=new ScavRole[0];
    public bool accepted,simplified;
    public int paid;
    public object site;          // what the director needs to build it
    public List<ScavMember> crew=new();
    public int Cost(ICollection<string> bought,bool withOptional)=>parts.Concat(withOptional?optional:new List<(string key,int cost)>()).Where(p=>!bought.Contains(p.key)).Sum(p=>p.cost);
    public string Parts=>string.Join("+",parts.Select(p=>$"{p.key.Split('@')[0]} {p.cost}"))+(optional.Count>0?" (+"+string.Join("+",optional.Select(p=>$"{p.key.Split('@')[0]} {p.cost}"))+" optional)":"");
    public override string ToString()=>$"{(accepted?"ACCEPT":"REJECT")} {group} {kind} {tile} cost {paid}{(simplified?" simplified":"")} [{Parts}] score {score:F1}{(evidence!=""?" evidence: "+evidence:"")}{(note!=""?" ("+note+")":"")}{(accepted?"":": "+reason)}";
}

public static class AmbushPlanner
{
    // Costs, from the single price lists.
    public static int Wire=>TrapTuning.Live.wireCost;
    public static int Hide=>TrapTuning.Live.hideCost;
    public static int Bait=>TrapTuning.Live.baitCost;
    public static int Barricade=>TrapTuning.Live.barricadeCost;
    public static int Net=>TrapTuning.Live.netCost;
    public static int Pit=>TrapTuning.Live.pitCost;
    public static int Lights=>AmbushTuning.Live.lightsCost;
    public static int Alarm=>AmbushTuning.Live.alarmCost;

    public sealed class Means{public int members;public bool access,resources,infrastructure,carriedOut;public override string ToString()=>$"{members} survivors, access {access}, resources {resources}, infrastructure {infrastructure}, {(carriedOut?"carried out at midnight":"a whole night")}";}
    public static int Budget(Means m)
    {
        if(m==null || m.members<=0)return 0;   // an eliminated group prepares nothing
        var t=AmbushTuning.Live;
        float points=m.members*t.perMember*t.intelligence+(m.carriedOut?t.carriedOutTime:t.nightTime)+(m.access?t.access:0)+(m.resources?t.resources:0)+(m.infrastructure?t.infrastructure:0);
        return Mathf.Clamp(Mathf.RoundToInt(points),0,t.maxBudget);
    }

    // The choice itself, independent of the scene so it can be checked on its own.
    //   budgets         per group id
    //   reserveRoles    fills the candidate's roles (required, then optional) for its group; null to skip roles
    //   tileHolder      which group already holds a tile (another group's tile is refused)
    public static List<AmbushCandidate> Choose(List<AmbushCandidate> candidates,Dictionary<string,int> budgets,DayRule rule,int maxChanges,int localDanger,
        System.Func<AmbushCandidate,bool,string> reserveRoles=null,Dictionary<string,string> tileHolder=null,System.Func<AmbushCandidate,string> build=null,System.Action<AmbushCandidate> unreserve=null)
    {
        var accepted=new List<AmbushCandidate>();
        var bought=new Dictionary<string,HashSet<string>>();
        var left=new Dictionary<string,int>(budgets);
        var danger=new Dictionary<string,int>();
        tileHolder??=new Dictionary<string,string>();
        int changes=0,coordinated=0,wires=0;
        foreach(var c in candidates.OrderByDescending(c=>c.score).ThenBy(c=>c.kind).ThenBy(c=>c.tile))
        {
            if(c.reason!=""){c.accepted=false;continue;}   // refused while it was drawn up (no cavity, no mechanism, no loot...)
            if(!bought.TryGetValue(c.group,out var mine))bought[c.group]=mine=new HashSet<string>();
            if(!budgets.TryGetValue(c.group,out int start) || start<=0){c.reason="group has no preparation budget (eliminated or no means)";continue;}
            int budget=left[c.group];
            if(budget<=0){c.reason=$"over budget (spent all {start} points tonight)";continue;}
            if(System.Array.IndexOf(AmbushTuning.Live.disabledKinds??new string[0],c.kind)>=0){c.reason="switched off in AmbushTuning";continue;}
            string ruleWhy=Allowed(c.kind,rule,coordinated,wires);
            if(ruleWhy!=""){c.reason=ruleWhy;continue;}
            if(OncePerNight(c.kind) && accepted.Any(a=>a.group==c.group && a.kind==c.kind)){c.reason="one "+c.kind+" per group a night";continue;}
            if(changes>=maxChanges){c.reason=$"night change cap reached ({maxChanges})";continue;}
            if(tileHolder.TryGetValue(c.tile,out var holder) && holder!=c.group){c.reason="tile reserved by "+holder;continue;}
            bool full=true;
            int cost=c.Cost(mine,true);
            // Too dear with every optional part: the last ones (the least important) are dropped first, then all of them.
            while(c.optional.Count>0 && (cost>budget || danger.GetValueOrDefault(c.tile)+cost>localDanger))
            {
                bool paired=c.optionalRoles.Length==c.optional.Count;
                c.optional.RemoveAt(c.optional.Count-1);c.simplified=true;
                if(paired)c.optionalRoles=c.optionalRoles.Take(c.optional.Count).ToArray();
                cost=c.Cost(mine,true);
            }
            if(cost>budget || danger.GetValueOrDefault(c.tile)+cost>localDanger){full=false;cost=c.Cost(mine,false);}
            if(cost>budget){c.reason=$"over budget ({cost} needed, {budget} left)";continue;}
            if(danger.GetValueOrDefault(c.tile)+cost>localDanger){c.reason=$"local danger cap in {c.tile} ({danger.GetValueOrDefault(c.tile)}+{cost} > {localDanger})";continue;}
            if(reserveRoles!=null)
            {
                string why=reserveRoles(c,full);
                if(why!="" && full){full=false;cost=c.Cost(mine,false);why=reserveRoles(c,false);}
                else if(why=="" && full)cost=c.Cost(mine,true);   // optional parts nobody could fill are not paid for
                if(why!=""){c.reason=why;continue;}
            }
            if(!full && (c.optional.Count>0 || c.optionalRoles.Length>0))c.simplified=true;
            // Carried out at once: a tactic that cannot be built costs nothing and takes no change from the night.
            if(build!=null){c.paid=cost;string fail=build(c);if(fail!=""){c.reason="failed when carried out: "+fail;c.simplified=false;c.paid=0;unreserve?.Invoke(c);continue;}}
            foreach(var p in c.parts)mine.Add(p.key);
            if(full)foreach(var p in c.optional)mine.Add(p.key);
            c.paid=cost;left[c.group]=budget-cost;danger[c.tile]=danger.GetValueOrDefault(c.tile)+cost;
            tileHolder[c.tile]=c.group;
            c.accepted=true;changes++;
            if(Coordinated(c.kind))coordinated++;
            if(c.kind=="wire")wires++;
            accepted.Add(c);
        }
        return accepted;
    }
    // One of each of these a night for a group: they are one member's or one squad's whole night.
    public static bool OncePerNight(string kind)=>kind=="falseretreat" || kind=="closingjaw" || kind=="falsecorpse" || kind=="lootguard" || kind=="stalk" || kind=="funnel";
    public static bool Coordinated(string kind)=>kind=="goldenbait" || kind=="darkcorridor" || kind=="combo" || kind=="falseretreat" || kind=="closingjaw";
    // What the expedition day lets a group add (section 47's table).
    public static string Allowed(string kind,DayRule rule,int coordinated,int wires)
    {
        if(rule==null)return "no rule for this day";
        switch(kind)
        {
            case "wire": return wires<rule.wires?"":$"day allows {rule.wires} new wires";
            case "repair": return rule.secondary || rule.barricade?"":"repairs come from day 3";
            case "relocate": return rule.relocate?"":"no relocation on this day";
            case "goldenbait": return !rule.bait?"no bait on this day":coordinated<rule.coordination?"":$"day allows {rule.coordination} coordinated ambushes";
            case "alarm": return "";
            case "darkcorridor": return !rule.lights?"lights are put out from day 3":coordinated<rule.coordination?"":$"day allows {rule.coordination} coordinated ambushes";
            case "barricade": return rule.barricade?"":"chokepoints are reinforced from day 3";
            case "pit": case "net": return rule.secondary?"":"secondary traps come from day 4";
            case "falseretreat": case "closingjaw": return !rule.barricade?"group ambushes come from day 3":coordinated<rule.coordination?"":$"day allows {rule.coordination} coordinated ambushes";
            case "funnel": return rule.barricade?"":"chokepoints are worked from day 3";
            case "stalk": return rule.tracking?"":"active tracking comes from day 3";
            case "falsecorpse": return rule.bait?"":"no bait on this day";
            case "lootguard": return "";
            case "combo": return !rule.secondary?"combinations come from day 5":coordinated<rule.coordination?"":$"day allows {rule.coordination} coordinated ambushes";
            default: return "";
        }
    }
}
