using System.Collections.Generic;
using UnityEngine;

// Section 7 (R7.26/R7.29): cumbersome treasure or a heavy tool carried in both arms. Carrying is not operating: while a
// load is hauled both hands hold it, the wielded gear is put away, no blow can be started, no hand is free to cast, and the
// gait slows. The grip key sets the load down (gear comes back as it was); the grip key with both hands empty takes up the
// heaviest cumbersome thing in the pack. Runtime state only (nothing on the item's asset, nothing saved).
[DisallowMultipleComponent]
public sealed class Hauling : MonoBehaviour
{
    public const float HaulGait=.6f;
    static readonly Dictionary<CombatController,Hauling> live=new();
    CombatController combat;Inventory bag;
    readonly List<LootItemData> putAway=new();
    public LootItemData Load {get;private set;}
    public bool Active=>Load!=null;

    public static Hauling Of(Component who)
    {
        if(!who)return null;
        var h=who.GetComponent<Hauling>();
        return h?h:who.gameObject.AddComponent<Hauling>();
    }
    public static bool Busy(CombatController c)=>c && live.TryGetValue(c,out var h) && h && h.Active;
    public static float Gait(CombatController c)=>Busy(c)?HaulGait:1;
    void Awake(){combat=GetComponent<CombatController>();bag=GetComponent<Inventory>();}
    void OnDisable(){if(combat)live.Remove(combat);}

    // The heaviest cumbersome thing in the pack, or null.
    public LootItemData Heaviest()
    {
        if(!bag)return null;
        LootItemData best=null;
        foreach(var i in bag.items)if(i?.definition && !i.equipped && Handling.Cumbersome(i.definition) && (best==null || i.definition.weight>best.definition.weight))best=i;
        return best;
    }
    public bool Haul(LootItemData item)
    {
        if(Active || item==null || !item.definition || !Handling.Cumbersome(item.definition) || !bag || !bag.items.Contains(item) || !combat || !combat.CanInteract)return false;
        putAway.Clear();
        foreach(var slot in new[]{GearSlot.MainHand,GearSlot.OffHand})
        {
            var g=bag.Gear(slot);
            if(g!=null && !g.sheathed){g.sheathed=true;putAway.Add(g);}
        }
        Load=item;live[combat]=this;
        combat.SetGuardInput(false);
        CastingContext.RaiseChanged(combat);
        return true;
    }
    public void SetDown()
    {
        if(!Active)return;
        Load=null;
        foreach(var g in putAway)if(g!=null && g.equipped)g.sheathed=false;
        putAway.Clear();
        if(combat){live.Remove(combat);CastingContext.RaiseChanged(combat);}
    }
    void Update()
    {
        // Dropped, sold or stowed elsewhere: nothing is hauled any more.
        if(Active && (!bag || !bag.items.Contains(Load)))SetDown();
    }
}
