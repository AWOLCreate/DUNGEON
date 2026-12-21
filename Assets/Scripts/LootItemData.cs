using System;
using UnityEngine;

[Serializable]
public class LootItemData
{
    public ItemDefinition definition;
    public int quantity=1;
    public bool equipped, sheathed;
    // Sections 7-8: carried in the off hand although its slot is the main hand (a staff beside a sword), and held in
    // both hands. A sheathed off-hand item was stowed by a grip switch: it weighs what it weighs and does nothing.
    public bool offHand, twoHands;
    // Set once the grip has been chosen for this entry (saves made before spears, axes and hammers became versatile lack it).
    public bool gripSet;
    // Wear taken so far, in the definition's durability points.
    public float wear;
    // Enchantment ids, comma separated, and the rarity tier (Rarity) they make it. Empty and 0 for ordinary things.
    public string enchant="";
    // A rare find not yet identified (ItemLore): its enchantment is kept hidden here and does nothing.
    public bool unknown;
    public string hiddenEnchant="",hiddenName="";
    // A curse (ItemLore): "dull", "frail" or "leaden"; curseKnown once someone has seen it.
    public string curse="";public bool curseKnown;
    public int grade;
    // Build queue item 1: carried out alive from a high-stakes expedition, and already valued up for it (once per item).
    public bool staked;
    public int Limit => definition ? (definition.slot==GearSlot.None?Mathf.Max(1,definition.stackLimit):1) : 20;
    public int TotalValue => value*quantity;
    public float TotalWeight => weight*quantity;
    public bool Matches(LootItemData other) => other!=null && definition==other.definition &&
        itemName==other.itemName && weight==other.weight && value==other.value && Limit>1;
    public string itemName;
    public int value;
    public float weight;
    public bool hasLocalTransform;
    public Vector3 localPosition;
    public Quaternion localRotation;

    public LootItemData(string name, int val, float wt)
    {
        itemName = name;
        value = val;
        weight = wt;
        hasLocalTransform = false;
        localPosition = Vector3.zero;
        localRotation = Quaternion.identity;
    }

    public LootItemData Clone()
    {
        LootItemData clone = new LootItemData(itemName, value, weight);
        clone.definition=definition;
        clone.quantity=quantity;
        clone.equipped=equipped;
        clone.sheathed=sheathed;
        clone.offHand=offHand;clone.twoHands=twoHands;clone.gripSet=gripSet;
        clone.wear=wear;
        clone.enchant=enchant;clone.grade=grade;clone.staked=staked;
        clone.unknown=unknown;clone.hiddenEnchant=hiddenEnchant;clone.hiddenName=hiddenName;clone.curse=curse;clone.curseKnown=curseKnown;
        clone.hasLocalTransform = hasLocalTransform;
        clone.localPosition = localPosition;
        clone.localRotation = localRotation;
        return clone;
    }
}
