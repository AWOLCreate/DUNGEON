using UnityEngine;

public class LootItem : MonoBehaviour
{
    public string itemName = "Monster Part";
    public int value = 10;
    public int minValue = 8;
    public int maxValue = 12;
    public float weight = 1f;
    public ItemDefinition definition;
    [Min(1)] public int quantity=1;
    // Durability used so far. Travels with the item through drop and pick-up, so putting a blade down is not a repair.
    [Min(0)] public float wear;
    public string enchant="";
    // What an unidentified or cursed find keeps hidden (ItemLore), carried through pickup and drop.
    public bool unknown;public string hiddenEnchant="",hiddenName="",curse="";public bool curseKnown;
    public int grade;
    public bool Claimed { get; private set; }
    // Put down by a player during an expedition. Only such things interest a thief: what the dungeon laid out stays where it is.
    public bool Loose;
    public int TotalValue=>value*quantity;

    [SerializeField] private bool hasRolledValue;

    float nextSound;
    public string MaterialCue=>itemName switch
    {
        "Gold Coin Pouch"=>"Coin","Rough Gemstone"=>"Glass","Silver Goblet" or "Ornate Relic"=>"Metal",
        "Tattered Hide" or "Beast Hide" or "Thick Hide" or "Scavenger Ear"=>"Hide",
        "Ancient Idol"=>"Stone",_=>definition && definition.weapon==WeaponClass.Sword?"Metal":"Bone"
    };
    public void Feedback(bool pickup)
    {
        AudioCuePlayer.Play(MaterialCue,transform.position,Bus.World,pickup?.38f:.22f);
        if(pickup)AudioCuePlayer.UI(value>=35?"Rare":"Pickup",.26f);
        if(!pickup || !FxBody.Took(GetData(),transform.position,MaterialCue=="Coin")){if(value>=35)HuntCue.Burst(transform.position,Color.yellow,5);}
    }
    void OnCollisionEnter(Collision hit)
    {
        if(Claimed || Time.time<nextSound || hit.relativeVelocity.sqrMagnitude<.85f)return;
        nextSound=Time.time+.23f;
        AudioCuePlayer.Play(MaterialCue,transform.position,Bus.World,Mathf.Clamp(hit.relativeVelocity.magnitude*.082f,.09f,.39f),false,158);
        FxBody.Settled(hit.contactCount>0?hit.GetContact(0).point:transform.position,hit.relativeVelocity.magnitude);
    }

    private void Awake()
    {
        RollValueIfNeeded();
    }

    public LootItemData GetData()
    {
        RollValueIfNeeded();
        return new LootItemData(itemName, value, weight){definition=definition,quantity=quantity,wear=wear,enchant=enchant??"",grade=grade,unknown=unknown,hiddenEnchant=hiddenEnchant??"",hiddenName=hiddenName??"",curse=curse??"",curseKnown=curseKnown};
    }

    public void SetData(LootItemData data)
    {
        itemName = data.itemName;
        definition=data.definition;
        quantity=Mathf.Max(1,data.quantity);
        wear=Mathf.Max(0,data.wear);
        enchant=data.enchant??"";grade=data.grade;
        unknown=data.unknown;hiddenEnchant=data.hiddenEnchant??"";hiddenName=data.hiddenName??"";curse=data.curse??"";curseKnown=data.curseKnown;
        value = data.value;
        minValue = data.value;
        maxValue = data.value;
        weight = data.weight;
        hasRolledValue = true;
        Colour();
    }
    // The 47 skill shards share one crystal: each glows its ability's colour, so a Fireball shard reads apart from a Mass Heal one
    // on the floor. The crystal's material is not changed, only this copy's property block and light.
    static MaterialPropertyBlock block;
    public Color? Tint {get;private set;}
    void Colour()
    {
        if(!definition || string.IsNullOrEmpty(definition.teaches))return;
        var ability=AbilityLibrary.Get(definition.teaches);
        if(ability==null)return;
        var c=ability.tint;c.a=1;
        Tint=c;
        block??=new MaterialPropertyBlock();
        foreach(var r in GetComponentsInChildren<Renderer>(true))
        {
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor",Color.Lerp(c,Color.white,.25f));block.SetColor("_EmissionColor",c*1.6f);
            r.SetPropertyBlock(block);
        }
        foreach(var l in GetComponentsInChildren<Light>(true))l.color=c;
    }

    public void Pickup()
    {
        if(Claimed)return;
        Claimed=true;
        gameObject.SetActive(false);
        if(Debug.isDebugBuild)Debug.Log("Picked up: " + itemName);
        Destroy(gameObject);
    }

    public void IncreaseValue(int amount)
    {
        int clampedAmount = Mathf.Max(0, amount);

        if (clampedAmount <= 0)
        {
            return;
        }

        value += clampedAmount;
        minValue = value;
        maxValue = value;
        hasRolledValue = true;
    }

    private void RollValueIfNeeded()
    {
        if (hasRolledValue)
        {
            return;
        }
        if(definition){SetData(definition.Create(quantity));return;}

        int rolledMin = Mathf.Min(minValue, maxValue);
        int rolledMax = Mathf.Max(minValue, maxValue);
        value = Random.Range(rolledMin, rolledMax + 1);
        hasRolledValue = true;
    }
}
