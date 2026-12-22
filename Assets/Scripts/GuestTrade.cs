using UnityEngine;

// A guest's purse and pack are kept by the host, and a guest's character (what it has learned, its attributes)
// is kept on the guest's own machine. A transaction that touches both therefore happens in two halves: the
// guest asks, the host takes the gold or the shard and answers with a receipt, and only then does the guest's
// character change. Receipts start with '#' and travel in the same log as the host's plain notices.
public sealed partial class DungeonParty
{
    static int pendingKit;
    string staleReward;
    // Starting gear for a guest who has just chosen a preset: asked for until the order is accepted.
    internal static void AskForKit(StartingPreset preset){pendingKit=(int)preset;}
    void SendPendingKit(){if(pendingKit>0 && Guest && Order("kit",pendingKit))pendingKit=0;}
    internal static bool Ask(string what,int a,out string message)
    {
        bool asked=Order(what,a);
        message=asked?"Asking the guild...":"Busy, try again.";
        return asked;
    }
    // Host: one of the trade orders from a guest. Returns true when the order was one of these.
    bool Trade(NetworkTraveller p,Inventory bag,Command op)
    {
        switch(op.action)
        {
            case "learn":
            {
                var all=AbilityLibrary.All;
                if(scene!=Guild || (uint)op.a>=(uint)all.Count){p.Say("Abilities are taught at the guild.");return true;}
                var a=all[op.a];
                if(a.unavailable!=null || a.price<=0){p.Say("Not for sale.");return true;}
                p.Say(bag.SpendGold(a.price)?"#learn:"+a.id:$"Needs {a.price} gold.");
                return true;
            }
            case "respec":
                if(scene!=Guild){p.Say("Attributes are redistributed at the guild.");return true;}
                p.Say(bag.SpendGold(CharacterProgress.RespecPrice)?"#respec":$"Needs {CharacterProgress.RespecPrice} gold.");
                return true;
            case "redeem":
            case "sellshard":
            {
                if(scene!=Guild){p.Say("Shards are redeemed at the guild.");return true;}
                if(op.revision!=bag.Revision || (uint)op.a>=(uint)bag.items.Count || !SkillShards.IsShard(bag.items[op.a])){p.Say("The pack changed. Try again.");return true;}
                var def=bag.items[op.a].definition;
                if(!bag.Remove(op.a,1)){p.Say("The shard could not be taken from the pack.");return true;}
                if(op.action=="redeem")p.Say("#redeem:"+def.teaches);
                else{bag.AddGold(def.value);p.Say($"Sold the duplicate shard for {def.value} gold.");}
                return true;
            }
            case "kit":
            {
                if(p.kitted || op.a<=0 || op.a>(int)StartingPreset.Thief)return true;
                p.kitted=true;
                var got=CharacterSkills.GrantStartingGear((StartingPreset)op.a,bag);
                p.Say(got.Count>0?"Received "+string.Join(", ",got)+".":"No room for the starting gear.");
                return true;
            }
        }
        return false;
    }
    // Guest: the host's answer. A receipt completes the local half; anything else is a notice.
    void Heard(string text)
    {
        LastHeard=text;
        bool good=true;
        if(text.StartsWith("#learn:")){good=CharacterSkills.Learn(text.Substring(7),out text);}
        else if(text.StartsWith("#redeem:")){good=CharacterSkills.Learn(text.Substring(8),out text);if(good)text="The shard dissolves. "+text;}
        else if(text=="#respec"){good=CharacterSkills.RespecPaid(out text);}
        else good=text.StartsWith("Bought") || text.StartsWith("Sold") || text.StartsWith("Received") || text.StartsWith("Took");
        LastHeardResult=text;
        if(!local)return;
        if(local.TryGetComponent<BodyPanel>(out var search) && search.IsOpen)search.Hear(text,good);
        else if(local.TryGetComponent<SkillsPanel>(out var skills) && skills.IsOpen)skills.Hear(text,good);
        else if(local.TryGetComponent<GearShopPanel>(out var shop) && shop.IsOpen)shop.Hear(text);
        else if(local.TryGetComponent<AbilityCaster>(out var caster))caster.Report(text,!good);
    }
    public static string LastHeard {get;private set;}="";
    public static string LastHeardResult {get;private set;}="";
}
