using System;
using System.Linq;
using UnityEngine;

// A fallen player's body: the rest of the party can search it and take what it carried.
// What a player carries stays in their own Inventory when they fall, and that inventory is what the body holds: there is
// no second list to keep in step. An item is moved in one step on the host (Inventory.TakeFrom), so it is on the body or
// in a pack, never both and never neither. Whoever took a thing keeps it. A player who gets up again, in the dungeon or back
// at camp, has what was left on them; DeathRules then applies to that.
public static class FallenBody
{
    // Added to the ordinary reach once the body has been found: the aim may be on an outstretched arm, and a guest's own
    // copy of the ragdoll can come to rest a little apart from the host's.
    const float Slack=1.5f;

    // The fallen player this collider belongs to, if `looter` could search it.
    public static PlayerAttack Of(Collider hit,PlayerAttack looter)
    {
        if(!hit || !looter)return null;
        var body=hit.GetComponentInParent<PlayerAttack>();
        return Lying(body,looter)?body:null;
    }
    public static bool Lying(PlayerAttack body,PlayerAttack looter)=>body && looter && body!=looter &&
        body.TryGetComponent<Health>(out var fallen) && fallen.IsDead && looter.TryGetComponent<Health>(out var life) && !life.IsDead;
    // Where the body lies: its hips. The player object itself stays where the player was struck down.
    public static Vector3 Where(PlayerAttack body)
    {
        foreach(var bone in body.GetComponentsInChildren<Rigidbody>())if(!bone.isKinematic)return bone.worldCenterOfMass;
        return body.transform.position;
    }
    public static bool InReach(PlayerAttack looter,PlayerAttack body)=>Lying(body,looter) &&
        (Where(body)-(looter.transform.position+Vector3.up*.9f)).magnitude<=looter.attackRange+Slack;

    // Host (or alone): moves up to `count` of one item, or with index -1 everything that is not worn, into `to`.
    // Returns how many things changed hands and says what happened.
    public static int Take(Inventory to,Inventory from,int index,int count,out string said)
    {
        said="";
        if(!to || !from || to==from)return 0;
        if(index>=0)
        {
            if(index>=from.items.Count){said="That is no longer there.";return 0;}
            var item=from.items[index];
            string name=item.itemName;
            int asked=Mathf.Clamp(count,1,item.quantity),got=to.TakeFrom(from,index,asked);
            said=got==0?Refusal(to,item):got<asked?$"Took {got} of {asked} {name}. No room for the rest.":got>1?$"Took {got} {name}.":$"Took {name}.";
            return got;
        }
        int moved=0;bool left=false;string why="";
        for(int i=0;i<from.items.Count;)
        {
            var item=from.items[i];
            if(item.equipped){i++;continue;}
            int want=item.quantity,got=to.TakeFrom(from,i,want);
            moved+=got;
            if(got==want)continue;      // the next item has slid into this place
            if(!left)why=Refusal(to,item);
            left=true;i++;
        }
        said=moved==0?left?why:"Nothing left but what they wear.":left?$"Took {moved}. No room for the rest.":$"Took {moved} item{(moved==1?"":"s")}.";
        return moved;
    }
    static string Refusal(Inventory to,LootItemData item)=>to.currentWeight+item.weight>to.MaxWeight+.0001f
        ?$"{item.itemName} is too heavy. Drop some weight first.":"No free slots. Merge or drop a stack.";
}

public sealed partial class DungeonParty
{
    static int SlotOf(PlayerAttack body)=>body.TryGetComponent<NetworkTraveller>(out var p)?p.slot:0;
    public static string NameOf(PlayerAttack body)
    {
        int slot=SlotOf(body);
        if(Host)return slot==0?Clean(live.display):live.peers.FirstOrDefault(p=>p.id==slot)?.name??"Fallen delver";
        if(Guest && live.rosterIds!=null)
        {
            var lines=(live.roster??"").Split('\n');int n=Array.IndexOf(live.rosterIds,slot);
            if(n>=0 && n<lines.Length)return lines[n].Split(new[]{Gap},StringSplitOptions.None)[0].Trim();
        }
        return "Fallen delver";
    }
    // Guest: asks the host. The host's own count of changes to the body's pack goes with the order, so an order made
    // against a list that has since changed (someone else took something) takes nothing instead of the wrong thing.
    public static bool AskToTake(PlayerAttack body,int index,int count)
    {
        int slot=SlotOf(body);
        return Guest && live.versions.TryGetValue(slot,out int seen) && Order("loot",slot,index,count,seen);
    }
    // Host: a guest takes from a body.
    void TakeFromBody(NetworkTraveller p,Command op)
    {
        var looter=p.GetComponent<PlayerAttack>();
        var body=op.a==0?local:peers.FirstOrDefault(x=>x.id==op.a)?.pawn?.GetComponent<PlayerAttack>();
        if(!FallenBody.InReach(looter,body)){p.Say("The body is out of reach.");return;}
        var from=body.GetComponent<Inventory>();
        if(op.d!=from.Revision){p.Say("What is on the body has changed. Try again.");return;}
        int got=FallenBody.Take(p.bag,from,op.b,op.c,out var said);
        p.Say(said);
        if(got==0)return;
        looter.GetComponent<LiveCharacterAnimation>()?.PlayAction("Pickup");
        TellFallen(body,p.slot==0?"":peers.FirstOrDefault(x=>x.id==p.slot)?.name,said);
    }
    // The fallen player hears what was taken from them.
    public static void TellFallen(PlayerAttack body,string who,string said)
    {
        string line=(string.IsNullOrEmpty(who)?"Your party":who)+" searched your body. "+said;
        if(body.TryGetComponent<NetworkTraveller>(out var p))p.Say(line);
        else if(RunManager.Instance)RunManager.Instance.PostNotice(line);
    }
    public static string LocalName=>live?Clean(live.display):"";
}
