using UnityEngine;

public enum ItemKind { Material, Loot, Weapon, Armor, Consumable, Quest, Craft, Valuable, Light }
public enum GearSlot { None, MainHand, OffHand, Head, Chest, Legs, Hands, Feet, Accessory1, Accessory2 }
// New classes are appended: the number is what saved definitions hold.
public enum WeaponClass { None, Sword, Dagger, Greatsword, Mace, Polearm, Hammer, Axe, Bow }

[CreateAssetMenu(menuName="Dungeon/Item")]
public class ItemDefinition : ScriptableObject
{
    public string id, displayName, description, rarity;
    public Texture2D icon;
    public ItemKind category;
    public GearSlot slot;
    public GameObject worldPrefab, equippedModel;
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
    // Added to the power of arcane or divine abilities while the item is equipped (0.2 = +20%).
    [Range(0,1)] public float arcane, divine;
    public AudioClip sound;
    public GameObject impact;
    public LootItemData Create(int count=1) => new LootItemData(displayName,value,weight){definition=this,quantity=count};
}
