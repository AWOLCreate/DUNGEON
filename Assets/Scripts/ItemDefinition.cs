using UnityEngine;

public enum ItemKind { Material, Loot, Weapon, Armor, Consumable, Quest, Craft, Valuable, Light }
public enum GearSlot { None, MainHand, OffHand, Head, Chest, Legs, Hands, Feet, Accessory1, Accessory2 }
// New classes are appended: the number is what saved definitions hold.
public enum WeaponClass { None, Sword, Dagger, Greatsword, Mace, Polearm, Hammer, Axe, Bow }
public enum ArmorClass { Unarmored, Light, Medium, Heavy }

[CreateAssetMenu(menuName="Dungeon/Item")]
public class ItemDefinition : ScriptableObject
{
    public string id, displayName, description, rarity;
    public Texture2D icon;
    public ItemKind category;
    public GearSlot slot;
    public GameObject worldPrefab, equippedModel;
    // What is worn on the fist is worn on both: its left-hand model, or none.
    public GameObject equippedLeft;
    [Min(0)] public float weight;
    [Min(0)] public int value;
    [Min(1)] public int stackLimit=1;
    public WeaponClass weapon;
    public bool twoHanded;
    // One of a pair: its twin is carried in the other hand and strikes of its own (source LeftHand).
    public bool paired;
    // What a ranged weapon looses, by item id; empty for everything else.
    public string ammo;
    // What a wound from this weapon may leave, and how often.
    public StatusKind inflicts;
    [Range(0,1)] public float inflictChance;
    public CombatMoveset moveset;
    public int damage,bonusDamage;
    // Attribute scaling (WeaponScaling). Unset (scaled false) follows the weapon family's guideline.
    public bool scaled;
    public ScaleGrade strScale,dexScale,intScale,faithScale;
    [Min(.1f)] public float speed=1,reach=1.5f;
    [Range(0,.8f)] public float defense,blockBonus;
    // Points of wear the item takes before it is broken. Zero never wears.
    [Min(0)] public int durability;
    // How well the weapon holds its line when it meets another.
    [Min(0)] public float clash=1;
    public Vector3 gripOffset=new(-.029f,.082f,.003f), gripEuler=new(77,180,0);
    [Tooltip("Roll after socket alignment, about the model's local length (+Y).")]
    public float gripRoll;
    public float sweepStart=.095f,sweepEnd=.87f;
    // What kind of light it gives when held in the off hand or lying where a player put it.
    public LightKind light;
    // Leaves the hand with some force when dropped.
    public bool thrown;
    // A Skill Shard: the ability it teaches once carried out of the dungeon and redeemed at the guild.
    public string teaches;
    // The equipment set this piece belongs to (EquipmentSets), or empty.
    public string set;
    // Added to the power of arcane or divine abilities while the item is equipped (0.2 = +20%). On a Magic Conduit held in
    // the hand this is no longer a flat bonus: the conduit's conductivity per grip replaces it (section 13) and these
    // values only say which magic it channels best (Grips.Affinity). Worn pieces (robes) keep the flat bonus.
    [Range(0,1)] public float arcane, divine;
    public AudioClip sound;
    public GameObject impact;

    // Handling of a weapon beyond its moveset (1 = as the moveset is authored): stamina each strike costs,
    // posture each blow deals, and how fast the recovery after the blow passes (above 1 is quicker).
    [Min(.1f)] public float stamina=1, posture=1, recovery=1;
    // Armor: its class, and extra stamina each action costs while it is worn (.02 = +2%). Never blocks abilities.
    public ArmorClass armorClass;
    [Range(0,.5f)] public float effort;
    // Attribute points (above the base) the item asks before it can be equipped; zero asks nothing.
    [Min(0)] public int needStrength, needDexterity;
    // What the item costs in the Starting Armory; below zero, it is not offered there. Credits are not gold.
    public int starterCost=-1;
    // The starter outfit (StartingArmory) a piece belongs to, offered as a bundle; empty for anything else.
    public string outfit;
    // Sections 7, 9, 11 and 13 (GripProfile.cs). Hand rule Auto derives it from the family (Grips.Rule); twoHanded above
    // stays as saved data and is read by the derivation. Until profilesAuthored is set the two profiles and the conduit
    // are derived (Grips.Default), which keeps every item doing what it did before profiles existed.
    // Base data above is never written at runtime: a grip only chooses which profile is read.
    public HandRule handRule;
    public bool profilesAuthored;
    public GripProfile oneHand=new(), twoHand=new();
    [Tooltip("Magic Conduit kind. Only explicit conduit data lets an item channel spells.")]
    public ConduitKind conduit;
    [Tooltip("Where the item is carried when a grip switch or a sheath puts it away. Auto: by its kind (long arms on the back, small ones at the belt, blades at the hip).")]
    public StowPoint stow;
    public bool InArmory=>starterCost>=0;
    public LootItemData Create(int count=1) => new LootItemData(displayName,value,weight){definition=this,quantity=count};
}
