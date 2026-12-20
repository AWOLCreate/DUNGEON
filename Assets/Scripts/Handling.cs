using UnityEngine;

// Section 7: carrying is classified apart from operating (R7.29). An item is operated when it is wielded in a hand slot
// (a weapon, shield, conduit, light or tool used as one); it is carried when it is only being moved: small things in one
// hand (throwables before they are thrown), cumbersome treasure and heavy tools in both arms (R7.26), everything else in
// the pack. The grip rules (Grips.Rule) read the carry rule for anything that has no hand slot, and Hauling makes the
// two-armed carry a real state (both hands taken, nothing operated, a slower gait).
public enum HandUse { Packed, Operate, CarryOneHand, CarryBothArms }

public static class Handling
{
    // Weight at and above which an unwielded thing is too big to carry but in both arms.
    public const float CumbersomeWeight=8f;
    // Small throwables are thrown from one hand.
    public static bool Throwable(ItemDefinition d)
    {
        if(!d || d.slot!=GearSlot.None)return false;
        string id=(d.id??"").ToLowerInvariant();
        return d.category==ItemKind.Consumable && d.weight<=1.5f && (id.Contains("caltrop") || id.Contains("smoke") || id.Contains("bomb") || id.Contains("flask")
            || id.Contains("knife") || id.Contains("dart") || id.Contains("powder") || id.Contains("oil"));
    }
    // Cumbersome treasure or tools: heavy things with no hand slot (cargo crates, idols, furnace hearts, ore loads).
    public static bool Cumbersome(ItemDefinition d)=>d && d.slot==GearSlot.None && d.weight>=CumbersomeWeight;
    public static HandRule CarryRule(ItemDefinition d)=>Cumbersome(d)?HandRule.TwoHanded:HandRule.OneHanded;
    public static HandUse Use(ItemDefinition d)
    {
        if(!d)return HandUse.Packed;
        if(d.slot==GearSlot.MainHand || d.slot==GearSlot.OffHand)return HandUse.Operate;
        if(Cumbersome(d))return HandUse.CarryBothArms;
        if(Throwable(d))return HandUse.CarryOneHand;
        return HandUse.Packed;
    }
    public static bool Operated(ItemDefinition d)=>Use(d)==HandUse.Operate;
    public static bool Carried(ItemDefinition d)=>Use(d) is HandUse.CarryOneHand or HandUse.CarryBothArms;
}
