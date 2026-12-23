using System.Collections.Generic;
using UnityEngine;

public class Inventory : MonoBehaviour
{
    public List<LootItemData> items = new List<LootItemData>();

    public float baseMaxWeight = 50f;
    public float bonusMaxWeight = 0f;
    // From Constitution; kept apart from the guild carry upgrade so neither overwrites the other.
    [System.NonSerialized] public float attributeMaxWeight;
    // What enchanted gear adds (GearEffects).
    [System.NonSerialized] public float gearMaxWeight;
    public float currentWeight = 0f;
    public int gold = 0;

    public float MaxWeight
    {
        get { return baseMaxWeight + bonusMaxWeight + attributeMaxWeight + gearMaxWeight + Cheats.Carry; }
    }

    private void Start()
    {
        LoadFromRunManager();
    }

    private void OnDisable()
    {
        SaveToRunManager();
    }


    [Min(1)] public int capacity=24;
    public bool persistRun=true;
    public event System.Action Changed;
    // The slot an equipped item fills: its own, or the off hand for a main-hand conduit carried there (section 8).
    public static GearSlot SlotOf(LootItemData i)=>i==null || !i.definition?GearSlot.None:i.offHand?GearSlot.OffHand:i.definition.slot;
    public LootItemData Gear(GearSlot slot) => items.Find(i=>i.equipped && i.definition && SlotOf(i)==slot);
    // The weapon actually swung: the off-hand item while it is held in both hands, otherwise the drawn main-hand one.
    public ItemDefinition ActiveWeapon
    {
        get
        {
            var off=Gear(GearSlot.OffHand);
            if(off!=null && off.twoHands && !off.sheathed && off.definition.category==ItemKind.Weapon)return off.definition;
            var hand=Gear(GearSlot.MainHand);
            return hand!=null && !hand.sheathed?hand.definition:null;
        }
    }
    // The item in the weapon hand's place (main, or the off-hand item held in both hands), with its instance data.
    public LootItemData ActiveEntry
    {
        get
        {
            var off=Gear(GearSlot.OffHand);
            if(off!=null && off.twoHands && !off.sheathed && off.definition.category==ItemKind.Weapon)return off;
            var hand=Gear(GearSlot.MainHand);
            return hand!=null && !hand.sheathed?hand:null;
        }
    }
    // A main-hand item that may be carried in the off hand instead: a one-handed or versatile Magic Conduit weapon.
    public static bool CarriesInOffHand(ItemDefinition def)=>def && def.slot==GearSlot.MainHand && def.category==ItemKind.Weapon &&
        Grips.OneHandOk(def) && Grips.IsConduit(def) && def.moveset && def.equippedModel;
    // Grip switches (HandGrip) change the flags and then commit here once: the single swap point.
    public bool GripCommit(){if(DungeonParty.Guest)return false;return Commit(null);}
    public int DamageBonus { get; private set; }
    public float Defense { get; private set; }
    public float BlockBonus { get; private set; }
    // Extra stamina each action costs for the armor worn (ItemDefinition.effort), summed.
    public float Effort { get; private set; }
    public int Revision {get;private set;}
    public void Refresh()
    {
        currentWeight=0;
        DamageBonus=0;
        Defense=BlockBonus=Effort=0;
        // Saved before the grip was recorded: a versatile two-hand-authored weapon with nothing in the other hand is in both.
        var mainEntry=Gear(GearSlot.MainHand);
        if(mainEntry!=null && !mainEntry.gripSet){mainEntry.twoHands=(Grips.PrefersTwo(mainEntry.definition) || Grips.AllowanceOnly(mainEntry.definition,Grips.Strength())) && Gear(GearSlot.OffHand)==null && !mainEntry.sheathed;mainEntry.gripSet=true;}
        foreach(var entry in items)
        {
            currentWeight+=entry.TotalWeight;
            if(!entry.equipped || entry.sheathed || !entry.definition)continue;
            float sound=Condition(entry)>0?1:CombatTuning.Live.brokenScale;
            // A weapon carried in the off hand (a staff beside a sword) adds nothing to the blows of the other.
            if(!(entry.offHand && !entry.twoHands && entry.definition.category==ItemKind.Weapon))DamageBonus+=entry.definition.bonusDamage;
            Defense+=entry.definition.defense*sound;
            BlockBonus+=entry.definition.blockBonus*sound;
            Effort+=entry.definition.effort;
        }
        GearEffects.Gear(this);
        Defense+=GearEffects.Guard(this);
        Revision++;
        Changed?.Invoke();
    }
    bool Commit(string sound=null)
    {
        float before=currentWeight;
        Refresh();
        SaveToRunManager();
        if(sound!=null)AudioCuePlayer.UI(sound);
        if(before<MaxWeight*.9f && currentWeight>=MaxWeight*.9f || before<MaxWeight && currentWeight>=MaxWeight)
        {
            AudioCuePlayer.UI("Threshold");
            PostInventoryNotice(currentWeight>=MaxWeight?"At carry limit.":"Nearly at carry limit.");
        }
        return true;
    }
    public bool CanAddItem(LootItemData item)
    {
        if(item==null || item.quantity<1 || !float.IsFinite(item.weight) || item.weight<0 ||
           currentWeight+item.TotalWeight>MaxWeight+.0001f)return false;
        long room=(long)Mathf.Max(0,capacity-items.Count)*item.Limit;
        foreach(var i in items)if(i.Matches(item))room+=i.Limit-i.quantity;
        return room>=item.quantity;
    }
    public bool AddItem(LootItemData item)
    {
        if(!CanAddItem(item))
        {
            bool heavy=item!=null && currentWeight+item.TotalWeight>MaxWeight;
            AudioCuePlayer.UI(heavy?"Full":"Denied");
            PostInventoryNotice(heavy?"Too heavy. Drop some weight first.":"No free slots. Merge or drop a stack.");
            return false;
        }
        int left=item.quantity;
        foreach(var i in items)
        {
            if(!i.Matches(item))continue;
            int add=Mathf.Min(left,i.Limit-i.quantity);
            i.quantity+=add;
            left-=add;
        }
        while(left>0)
        {
            var stack=item.Clone();
            stack.equipped=stack.sheathed=stack.hasLocalTransform=false;
            stack.quantity=Mathf.Min(left,stack.Limit);
            items.Add(stack);
            left-=stack.quantity;
        }
        return Commit();
    }
    public bool Collect(LootItem loot)
    {
        if(DungeonParty.Guest || !loot || loot.Claimed || !loot.gameObject.activeInHierarchy || !AddItem(loot.GetData()))return false;
        loot.Feedback(true);
        loot.Pickup();
        return true;
    }
    bool Valid(int i)=>i>=0 && i<items.Count;
    public bool Split(int index,int quantity)
    {
        if(DungeonParty.Guest)return DungeonParty.Order("split",index,quantity);
        if(!Valid(index)||items.Count>=capacity||quantity<1||quantity>=items[index].quantity)return false;
        var part=items[index].Clone();
        part.quantity=quantity;
        items[index].quantity-=quantity;
        items.Add(part);
        return Commit("Split");
    }
    public bool Move(int from,int to)
    {
        if(DungeonParty.Guest)return DungeonParty.Order("move",from,to);
        if(!Valid(from)||!Valid(to)||from==to)return false;
        var a=items[from];var b=items[to];
        bool merging=a.Matches(b)&&b.quantity<b.Limit;
        if(merging)
        {
            int n=Mathf.Min(a.quantity,b.Limit-b.quantity);
            b.quantity+=n;
            a.quantity-=n;
            if(a.quantity==0)items.RemoveAt(from);
        }
        else (items[from],items[to])=(b,a);
        return Commit(merging?"Merge":"Move");
    }
    bool CanSwitch()=>!TryGetComponent<CombatController>(out var c)||c.CanChangeGear;
    public bool Equip(int index,GearSlot slot)
    {
        if(DungeonParty.Guest)return DungeonParty.Order("equip",index,(int)slot);
        if(!Valid(index)||slot==GearSlot.None||!CanSwitch())return false;
        // Both arms are round a hauled load (Hauling): set it down before taking up a weapon or shield.
        if((slot==GearSlot.MainHand || slot==GearSlot.OffHand) && Hauling.Busy(GetComponent<CombatController>()))return false;
        var item=items[index];
        var def=item.definition;
        // A main-hand conduit (a staff) may be carried in the off hand beside a weapon (section 8).
        bool offWeapon=slot==GearSlot.OffHand && CarriesInOffHand(def);
        if(!def||(def.slot!=slot && !offWeapon)||item.equipped||item.quantity!=1)return false;
        if(!MeetsNeeds(def))return false;
        // A light is carried in the off hand, where a shield would be: one or the other.
        bool lamp=slot==GearSlot.OffHand && def.light!=LightKind.None && def.equippedModel;
        if(slot!=GearSlot.MainHand && def.category!=ItemKind.Armor && !lamp && !offWeapon)return false;
        if(slot==GearSlot.MainHand && (def.category!=ItemKind.Weapon||!def.moveset||!def.moveset.Valid||!def.equippedModel))return false;
        // An item that needs both hands reserves both (section 7).
        // So does one this character can only handle in both hands (section 51D, Grips.AllowanceOnly). A massive greatshield is
        // the off-hand exception: it goes on the off arm braced, the main weapon put away (Regrip).
        int strength=Grips.Strength();
        if(Grips.Reserves(def,strength) && !Grips.Braceable(def) && (slot!=GearSlot.MainHand||Gear(GearSlot.OffHand)!=null))return false;
        var main=Gear(GearSlot.MainHand);
        if(slot==GearSlot.OffHand && main!=null && Grips.Reserves(main.definition,strength))return false;
        var previous=Gear(slot);
        if(previous!=null)previous.equipped=previous.sheathed=previous.offHand=previous.twoHands=false;
        // A change of gear in either hand returns both hands to the plain pair: nothing stays stowed or two-handed.
        Regrip();
        item.equipped=true;
        item.sheathed=false;
        item.offHand=offWeapon;
        item.twoHands=false;
        Regrip();
        if(def.category==ItemKind.Armor)FxBody.Wore(this);
        return Commit("Equip");
    }
    // Starting gear is put on as it is handed over: no draw or change-of-gear wait, the slot must be free.
    // An item that asks more Strength or Dexterity than the character has cannot be equipped.
    // Requirements are attribute values (the base 4 plus points spent), as talents read them (QA L2).
    // Section 51D: Strength x GripTuning.twoHandStrength meets the need of a compatible weapon that will be held in both hands
    // (Grips.StrongEnough); it is then kept in both hands.
    public static bool MeetsNeeds(ItemDefinition def,int[] pending=null)=>!def || Cheats.AnyGear || Grips.StrongEnough(def,true,Grips.Strength(pending)) && CharacterStats.Base+CharacterStats.Points(CharacterStats.Attribute.Dexterity,pending)>=def.needDexterity;
    public bool Outfit(int index)
    {
        if(DungeonParty.Guest || !Valid(index))return false;
        var item=items[index];var def=item.definition;
        if(!def || def.slot==GearSlot.None || item.equipped || item.quantity!=1 || Gear(def.slot)!=null)return false;
        if(def.slot==GearSlot.MainHand && (def.category!=ItemKind.Weapon || !def.moveset || !def.moveset.Valid || !def.equippedModel))return false;
        if(def.slot!=GearSlot.MainHand && def.category!=ItemKind.Armor)return false;
        item.equipped=true;item.sheathed=false;item.offHand=item.twoHands=false;
        Regrip();
        return Commit();
    }
    public bool Unequip(int index)
    {
        if(DungeonParty.Guest)return DungeonParty.Order("off",index);
        if(!Valid(index)||!items[index].equipped||!CanSwitch())return false;
        var gone=items[index];
        // Whatever a grip had put away comes back into the hand it left, if it is still carried (section 8).
        if(gone.twoHands || SlotOf(gone)==GearSlot.MainHand || SlotOf(gone)==GearSlot.OffHand)Regrip();
        gone.equipped=gone.sheathed=gone.offHand=gone.twoHands=false;
        Regrip();
        return Commit("Unequip");
    }
    // Both hands back to the plain pair: nothing held in two hands, the off hand's stowed item back in it, and a weapon
    // that an off-hand two-handed grip had stowed drawn again.
    void Regrip()
    {
        var main=Gear(GearSlot.MainHand);var off=Gear(GearSlot.OffHand);
        int strength=Grips.Strength();
        if(off!=null)
        {
            // A massive greatshield stays braced; the main weapon stays put away while it is.
            bool keep=Grips.Braceable(off.definition) && Grips.Reserves(off.definition,strength);
            if(off.twoHands && main!=null && !keep)main.sheathed=false;
            off.twoHands=keep;off.sheathed=false;
            if(keep && main!=null)main.sheathed=true;
        }
        // A versatile item authored for two hands (spear, battle axe, war hammer) is taken in both while the other hand is
        // empty; one this character can only handle in both hands (the Strength allowance) always is.
        if(main!=null && !Grips.MustTwoHand(main.definition)){main.twoHands=(Grips.PrefersTwo(main.definition) || Grips.AllowanceOnly(main.definition,strength)) && off==null;main.gripSet=true;}
    }
    public bool ToggleDraw()
    {
        var hand=Gear(GearSlot.MainHand);
        if(DungeonParty.Guest)return DungeonParty.Order("draw");
        if(hand==null||!CanSwitch())return false;
        // With the off-hand item in both hands, drawing the weapon is a return to the pair.
        var off=Gear(GearSlot.OffHand);
        if(off!=null && off.twoHands){Regrip();return Commit("Draw");}
        hand.sheathed=!hand.sheathed;
        bool drawn=Commit(hand.sheathed?"Sheathe":"Draw");if(drawn)FxArms.Drawn(GetComponent<CombatController>(),hand.sheathed);
        return drawn;
    }
    // Takes from a fallen player (FallenBody): as much of the stack as this pack can hold, worn things included. One step on
    // the host, so a thing is always in exactly one of the two packs. Returns how many came over.
    public int TakeFrom(Inventory body,int index,int count)
    {
        if(DungeonParty.Guest || !body || body==this || !body.Valid(index) || count<1)return 0;
        var item=body.items[index];
        var part=item.Clone();
        part.equipped=part.sheathed=part.offHand=part.twoHands=part.gripSet=part.hasLocalTransform=false;
        for(part.quantity=Mathf.Min(count,item.quantity);part.quantity>0 && !CanAddItem(part);)part.quantity--;
        if(part.quantity<1 || !AddItem(part))return 0;
        item.quantity-=part.quantity;
        if(item.quantity<1)
        {
            bool held=item.equipped;
            body.items.RemoveAt(index);
            if(held)body.Regrip();
        }
        body.Commit();
        return part.quantity;
    }
    public bool Remove(int index,int count)
    {
        if(!Valid(index)||count<1||items[index].quantity<count||items[index].equipped)return false;
        items[index].quantity-=count;
        if(items[index].quantity==0)items.RemoveAt(index);
        return Commit();
    }

    public void IncreaseWeightLimit(float amount)
    {
        bonusMaxWeight += amount;
        Debug.Log("Weight limit increased. New max: " + MaxWeight);
        PostInventoryNotice($"Carry limit increased by {amount:0.#}. New max {MaxWeight:0.#}.");

        SaveToRunManager();
    }

    public void AddGold(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        gold += amount;
        if(Debug.isDebugBuild)Debug.Log("Gold added: " + amount + ", total " + gold);

        SaveToRunManager();
    }

    public bool SpendGold(int amount)
    {
        if (amount <= 0)
        {
            return true;
        }

        if (gold < amount)
        {
            PostInventoryNotice($"Need {amount - gold} more gold.");
            return false;
        }

        gold -= amount;
        if(Debug.isDebugBuild)Debug.Log("Gold spent: " + amount + ", total " + gold);
        SaveToRunManager();
        return true;
    }

    public void ClearItems()
    {
        items.Clear();
        Commit();
    }


    public GameObject lootPrefab; // assign in Inspector


    public void DropLastItem(Vector3 position)=>Drop(items.FindLastIndex(item=>!item.equipped),1,position);
    // Section 30: quick drop of anything carried, equipped or not. An equipped item is unequipped through the normal path
    // first (grip, Magic Conduit, gear stats and speed are recomputed by Commit), then dropped like any other.
    public bool DropAny(int index,int count,Vector3 position)
    {
        if(!Valid(index))return false;
        var item=items[index];
        bool wasEquipped=item.equipped;
        if(item.equipped && !Unequip(index))return false;
        // R30.19: hands changed: CombatController.NoteHands (CombatShield.cs) raises CastingContext.Changed exactly once from the
        // gear refresh that Unequip goes through, so nothing is raised here (a second raise would double-notify casts).
        if(DungeonParty.Guest)return true;
        index=items.IndexOf(item);
        return index>=0 && Drop(index,Mathf.Min(count,item.quantity),position);
    }
    public bool Drop(int index,int count,Vector3 position)
    {
        if(DungeonParty.Guest)return DungeonParty.Order("drop",index,count);
        return DropHost(index,count,position);
    }
    bool DropHost(int index,int count,Vector3 position)
    {
        if(!Valid(index)||count<1||items[index].quantity<count||items[index].equipped)return false;
        var data=items[index].Clone();
        data.quantity=count;
        var prefab=data.definition && data.definition.worldPrefab?data.definition.worldPrefab:lootPrefab;
        if(!prefab||!prefab.TryGetComponent<LootItem>(out _)||!prefab.TryGetComponent<Collider>(out _))return false;
        Vector3 origin=transform.position+Vector3.up*.95f;
        Vector3 delta=position-origin;
        if(delta.magnitude>2.5f)return false;
        var obj=Instantiate(prefab,position,Quaternion.identity);
        var box=obj.GetComponent<Collider>().bounds;
        // Section 30: onto reachable ground (the asked-for spot, else around the dropper), resting on it, never in a wall.
        if(!DropPlacement.Find(transform,position,box.extents,obj.transform,out var placed))
        {
            obj.SetActive(false);
            Destroy(obj);
            PostInventoryNotice("Make room to drop this item.");
            return false;
        }
        obj.transform.position=placed+(obj.transform.position-box.center);
        position=placed;
        obj.GetComponent<LootItem>().SetData(data);
        obj.GetComponent<LootItem>().Loose=true;
        // A light a player puts down burns where it lies.
        if(obj.TryGetComponent<LightSource>(out var glow))glow.Set(true);
        var rb=obj.GetComponent<Rigidbody>()??obj.AddComponent<Rigidbody>();
        rb.isKinematic=false;
        rb.useGravity=true;
        rb.linearVelocity=Vector3.zero;
        rb.angularVelocity=Vector3.zero;
        if(!Remove(index,count))return false;
        if(data.definition && data.definition.thrown)
        {
            var aim=TryGetComponent<PlayerAttack>(out var body) && body.playerCamera?body.playerCamera.transform.forward:transform.forward;
            rb.linearVelocity=aim*7.5f+Vector3.up*2;
            FirstPersonViewModel.Of(this)?.Act("Throw");
        }
        AudioCuePlayer.Play("Drop",position);
        // Heavy things land loudly; a coin does not.
        Stimulus.Emit(position,transform,NoiseKind.Drop,Mathf.Clamp(12+data.weight*5,12,SenseTuning.Live.loudness[(int)NoiseKind.Drop]));
        return true;
    }

    // --- Condition ---------------------------------------------------------------
    public float Condition(LootItemData item)=>item!=null && item.definition && item.definition.durability>0 && CombatTuning.Live.durability?
        Mathf.Clamp01(1-item.wear/item.definition.durability):1;
    public bool Broken(GearSlot slot)=>Condition(Gear(slot))<=0;
    public string Tag(LootItemData item)
    {
        string state=item.equipped?"Equipped":"x"+item.quantity;
        if(!item.definition || item.definition.durability<=0 || !CombatTuning.Live.durability || item.wear<=0)return state;
        float c=Condition(item);
        return c<=0?"BROKEN":(item.equipped?"Eq. ":"")+Mathf.CeilToInt(c*100)+"%";
    }
    public bool Wear(GearSlot slot,float points)=>Wear(Gear(slot),points);
    // Armour shares what gets through between the pieces worn.
    public void WearArmor(float points)
    {
        int pieces=0;
        foreach(var i in items)if(i.equipped && i.definition && i.definition.category==ItemKind.Armor && i.definition.durability>0)pieces++;
        if(pieces==0)return;
        foreach(var i in items.ToArray())
            if(i.equipped && i.definition && i.definition.category==ItemKind.Armor)Wear(i,points/pieces);
    }
    bool Wear(LootItemData item,float points)
    {
        var rules=CombatTuning.Live;
        if(!rules.durability || DungeonParty.Guest || item==null || !item.definition || item.definition.durability<=0 || !(points>0))return false;
        float before=Condition(item);
        if(before<=0)return false;
        item.wear=Mathf.Min(item.definition.durability,item.wear+points*Professions.Wear(this));
        float after=Condition(item);
        bool mine=!GetComponent<NetworkTraveller>();
        // Guests and the saved run hear of it a whole percent at a time, not every swing.
        if(Mathf.CeilToInt(before*100)!=Mathf.CeilToInt(after*100)){Revision++;SaveToRunManager();}
        if(after<=0)
        {
            // Never removed, never dropped: it stays equipped at reduced strength until a smith sees it.
            Refresh();
            SaveToRunManager();
            if(item.definition.category==ItemKind.Weapon)FxArms.Snapped(this);
            if(mine){PostInventoryNotice(item.itemName+" is broken. It still works at half strength. The guild smith can mend it.");AudioCuePlayer.UI("Denied");}
        }
        else if(mine && before>rules.failingAt && after<=rules.failingAt)
        {
            PostInventoryNotice($"{item.itemName} is close to breaking ({Mathf.CeilToInt(after*100)}%).");
            AudioCuePlayer.UI("Threshold");
        }
        else if(mine && before>rules.wornAt && after<=rules.wornAt)
        {
            PostInventoryNotice($"{item.itemName} is worn ({Mathf.CeilToInt(after*100)}%). The guild smith can mend it.");
            AudioCuePlayer.UI("Threshold");
        }
        return true;
    }
    public int RepairCost(LootItemData item)=>item==null || !item.definition || item.definition.durability<=0 || item.wear<=0?0:
        Mathf.Max(1,Mathf.CeilToInt(item.definition.value*CombatTuning.Live.repairRate*Professions.RepairRate(this)*Mathf.Clamp01(item.wear/item.definition.durability)));
    public int RepairCost()
    {
        int total=0;
        foreach(var i in items)total+=RepairCost(i);
        return total;
    }
    // Everything carried is mended in one visit, or nothing is.
    public bool Repair(out string message)
    {
        int cost=RepairCost();
        if(cost<=0){message="Nothing here needs mending.";return false;}
        if(gold<cost){message=$"Mending costs {cost}g. You have {gold}g.";return false;}
        if(!SpendGold(cost)){message=$"Mending costs {cost}g.";return false;}
        int mended=0;
        foreach(var i in items)if(RepairCost(i)>0 || i.wear>0){i.wear=0;mended++;}
        Commit("Equip");
        message=$"Mended {mended} item{(mended==1?"":"s")} for {cost}g.";
        return true;
    }
    // Worn equipment, bottom left: weapon, shield and the most worn piece of armour. Hidden while all is sound.
    // Every state is written out as well as coloured.
    public void DrawCondition()
    {
        if(GuildTravel.Active || DeathScreen.Showing || SettingsMenu.Live && SettingsMenu.Live.Open ||
           TryGetComponent<CombatController>(out var owner) && owner.MenuOpen)return;
        var rules=CombatTuning.Live;
        if(!rules.durability)return;
        var shown=new List<LootItemData>();
        foreach(var slot in new[]{GearSlot.MainHand,GearSlot.OffHand})
        {
            var g=Gear(slot);
            if(g!=null && g.wear>0 && g.definition && g.definition.durability>0)shown.Add(g);
        }
        LootItemData armour=null;
        foreach(var i in items)
            if(i.equipped && i.wear>0 && i.definition && i.definition.durability>0 && i.definition.slot>=GearSlot.Head && i.definition.slot<=GearSlot.Feet
               && (armour==null || Condition(i)<Condition(armour)))armour=i;
        if(armour!=null)shown.Add(armour);
        var saved=GUI.color;
        for(int n=0;n<shown.Count;n++)
        {
            float c=Condition(shown[n]);
            string state=c<=0?"BROKEN":c<=rules.wornAt?"Worn "+Mathf.CeilToInt(c*100)+"%":Mathf.CeilToInt(c*100)+"%";
            GUI.color=c<=0?new Color(1,.35f,.25f):c<=rules.wornAt?new Color(1,.7f,.24f):new Color(.82f,.82f,.78f);
            GUI.Label(new Rect(22,Screen.height-34-n*20,360,22),shown[n].itemName+"   "+state);
        }
        GUI.color=saved;
    }

    public List<LootItemData> CreateSnapshot()
    {
        List<LootItemData> snapshot = new List<LootItemData>(items.Count);

        foreach (LootItemData item in items)
        {
            snapshot.Add(item.Clone());
        }

        return snapshot;
    }

    public void LoadSnapshot(List<LootItemData> savedItems, int savedGold, float savedBonusMaxWeight)
    {
        items.Clear();

        if (savedItems != null)
        {
            foreach (LootItemData item in savedItems)
            {
                var copy=item.Clone();
                copy.quantity=Mathf.Max(1,copy.quantity);
                items.Add(copy);
            }
        }

        gold = savedGold;
        bonusMaxWeight = savedBonusMaxWeight;
        Refresh();
    }

    private void LoadFromRunManager()
    {
        if (!persistRun || !Application.isPlaying)
        {
            return;
        }

        RunManager.Instance.LoadInventory(this);
    }

    private void SaveToRunManager()
    {
        if (!persistRun || !Application.isPlaying)
        {
            return;
        }

        RunManager.Instance.SaveInventory(this);
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="DungeonScene")SaveVault.Soon("gold");
    }

    private void PostInventoryNotice(string message)
    {
        if (!Application.isPlaying || string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        RunManager.Instance.PostNotice(message);
    }
}
