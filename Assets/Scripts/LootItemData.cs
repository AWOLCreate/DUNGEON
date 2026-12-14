using System;
using UnityEngine;

[Serializable]
public class LootItemData
{
    public ItemDefinition definition;
    public int quantity=1;
    public bool equipped, sheathed;
    // Wear taken so far, in the definition's durability points.
    public float wear;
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
        clone.wear=wear;
        clone.hasLocalTransform = hasLocalTransform;
        clone.localPosition = localPosition;
        clone.localRotation = localRotation;
        return clone;
    }
}
