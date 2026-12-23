using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// The pack (I, the Quartermaster's Chest, and the menu owner the expedition table and the party panel borrow).
// UI overhaul C01: a compact overlay over the same view the player was walking in: the pack on the left, the hands and
// the chosen item on the right, the middle of the screen left open. No dimmer, no camera, no light, no blur.
// This file holds the state, the input and the commands; InventoryPanelView.cs draws it with the guild seal language
// (UiGuild). Every command is the Inventory's own (Equip, Unequip, ToggleDraw, Split, Move, DropAny): nothing is decided
// here, and a refusal is explained from the same conditions the Inventory checks.
public enum PackAct{None,Equip,Unequip,MainHand,OffHand,Draw,Split,Move,Drop1,DropHalf,DropAll,Details}
public struct PackRow
{
    public PackAct act;
    public string label,icon,why,note;
    public bool danger;
    public float loadAfter;    // the load this would leave, or -1
}

[DefaultExecutionOrder(-150)]
public sealed partial class InventoryPanel : MonoBehaviour
{
    // The words on the panel (ExecutionProof checks these stay).
    const string Title="Expedition pack",HandsLabel="EQUIPMENT",VersusLabel="AGAINST EQUIPPED",DrawWords="Draw / sheathe",GripWords="Two hands";
    public const int PerPage=24,Columns=6;

    Inventory bag;
    CombatController combat;
    SkillsPanel skills;
    bool Elsewhere=>skills && skills.IsOpen;
    // The pack is drawn only when it is the menu that was opened. Other menus (settings, the journal, the guild boards)
    // also hold CombatController.MenuOpen, and the pack used to appear under them.
    bool open;
    public bool IsOpen=>open;
    CursorLockMode savedLock;
    bool savedVisible;
    float openedAt=-9,closedAt=-9;

    // The chosen item is kept by identity, never by a filtered index: its place is looked up each pass.
    LootItemData chosen,moving,dragged,sealedItem;
    int selected,page,zone,actionFocus;
    bool dragging,details;
    Vector2 down;
    string notice="";
    UiGuild.Tone noticeTone;
    float noticeAt=-9,sealAt=-9,refusedAt=-9,flipAt=-1;
    int refusedSlot=-1,refusedHand=-1,hoverId;
    readonly List<PackRow> rows=new();
    int rowsFor=-1;

    public int Selected=>selected;
    public int Page=>page;
    public int PageCount=>bag?Mathf.Max(1,Mathf.CeilToInt(Mathf.Max(bag.capacity,bag.items.Count)/(float)PerPage)):1;
    public bool Moving=>moving!=null;
    public bool Dragging=>dragging;
    public string Notice=>notice;
    public bool NoticeRefused=>noticeTone==UiGuild.Tone.Refused && notice.Length>0;
    public LootItemData Chosen=>chosen;

    void Awake(){bag=GetComponent<Inventory>();combat=GetComponent<CombatController>();skills=GetComponent<SkillsPanel>();useGUILayout=false;}
    void OnDisable(){Close();}
    public void Close()
    {
        if(!open || !combat || Elsewhere)return;
        open=false;
        combat.MenuOpen=false;
        dragged=null;dragging=false;
        AudioCuePlayer.UI("PackClose");
        moving=null;
        closedAt=UiGuild.Now;
        Cursor.lockState=savedLock;
        Cursor.visible=savedVisible;
    }
    public void Toggle()
    {
        if(open){Close();return;}
        if(combat.MenuOpen || !combat.TryOpenMenu())return;   // another menu is open: it closes first
        open=true;
        savedLock=Cursor.lockState;
        savedVisible=Cursor.visible;
        combat.MenuOpen=true;
        AudioCuePlayer.UI("PackOpen");
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        notice="";zone=0;details=false;dragged=null;dragging=false;moving=null;rowsFor=-1;
        openedAt=UiGuild.Now;closedAt=-9;
        glide.Reset();
        Sync();
    }
    void Update()
    {
        if(DungeonParty.Menu)return;
        if(!skills)skills=GetComponent<SkillsPanel>();
        if(Elsewhere)return;
        if(combat.Phase==CombatPhase.Disabled){Close();return;}
        if(ControlBindings.Pressed(ControlAction.Inventory))Toggle();
        if(open && !combat.MenuOpen)open=false;   // closed by its owner (the table, the party panel)
        if(open && (K(Key.Escape) || Gamepad.current!=null && GameKeys.Pressed(Gamepad.current.buttonEast)))
        {
            // Escape backs out one level: a drag or a pending move first, then the pack.
            if(dragging || dragged!=null){dragged=null;dragging=false;}
            else if(moving!=null){moving=null;Say("",UiGuild.Tone.Plain);}
            else Close();
        }
        if(open && !ExpeditionTable.Reading)Keys();
    }

    // ---- keys and pad (all through GameKeys) ----------------------------------------------------------------------------
    // One press of a key, read as the settings menu reads Escape (the Input System's keyboard), through GameKeys so the
    // menu that owns the keyboard still silences it. The trials press these keys on a made keyboard and pad.
    static bool K(Key k){var kb=Keyboard.current;return kb!=null && GameKeys.Pressed(kb[k]);}
    void Keys()
    {
        var pad=Gamepad.current;
        bool P(UnityEngine.InputSystem.Controls.ButtonControl b)=>pad!=null && GameKeys.Pressed(b);
        int dx=(K(Key.RightArrow) || P(pad?.dpad.right)?1:0)-(K(Key.LeftArrow) || P(pad?.dpad.left)?1:0);
        int dy=(K(Key.DownArrow) || P(pad?.dpad.down)?1:0)-(K(Key.UpArrow) || P(pad?.dpad.up)?1:0);
        bool accept=K(Key.Enter) || K(Key.NumpadEnter) || K(Key.Space) || P(pad?.buttonSouth);
        bool swap=K(Key.Tab) || P(pad?.buttonNorth);
        int turn=(K(Key.PageDown) || P(pad?.rightShoulder)?1:0)-(K(Key.PageUp) || P(pad?.leftShoulder)?1:0);
        if(dx==0 && dy==0 && !accept && !swap && turn==0)return;
        Sync();
        if(turn!=0){Turn(turn);return;}
        if(swap){zone=zone==0 && Rows().Count>0?1:0;actionFocus=Mathf.Clamp(actionFocus,0,Mathf.Max(0,rows.Count-1));AudioCuePlayer.UI("Hover",.075f);return;}
        if(zone==0)
        {
            if(accept){if(moving!=null)MoveTo(selected);else if(Rows().Count>0)Do(rows[0].act);return;}
            int count=bag.items.Count;if(count==0)return;
            int col=selected%Columns;
            if(dx>0 && (col==Columns-1 || selected+1>=count) && Rows().Count>0 && moving==null){zone=1;actionFocus=0;AudioCuePlayer.UI("Hover",.075f);return;}
            int next=selected+dx+dy*Columns;
            if(next<0 || next>=count || dx!=0 && next/Columns!=selected/Columns)return;
            Select(next);AudioCuePlayer.UI("Hover",.075f);
        }
        else
        {
            Rows();
            if(dx<0){zone=0;AudioCuePlayer.UI("Hover",.075f);return;}
            if(dy!=0 && rows.Count>0){actionFocus=(actionFocus+dy+rows.Count)%rows.Count;AudioCuePlayer.UI("Hover",.075f);}
            if(accept && actionFocus<rows.Count)Do(rows[actionFocus].act);
        }
    }

    // ---- selection --------------------------------------------------------------------------------------------------------
    // Which item takes the focus when the chosen one is gone: the one that slid into its place, else the one before it.
    public static int Inherit(int was,int countAfter)=>countAfter<=0?0:Mathf.Clamp(was,0,countAfter-1);
    // Looks the chosen item up again (the pack may have changed under the panel), and keeps its page in view.
    void Sync()
    {
        if(!bag)return;
        int count=bag.items.Count;
        int at=chosen!=null?bag.items.IndexOf(chosen):-1;
        if(at<0){at=Inherit(Mathf.Max(0,selected),count);chosen=count>0?bag.items[at]:null;rowsFor=-1;details=false;}
        bool elsewhere=at!=selected;
        selected=at;
        if(elsewhere && !dragging && moving==null)page=at/PerPage;
        if(moving!=null && !bag.items.Contains(moving))moving=null;
        if(dragged!=null && !bag.items.Contains(dragged)){dragged=null;dragging=false;}
        page=Mathf.Clamp(page,0,PageCount-1);
    }
    public void Select(int index)
    {
        if(!bag || index<0 || index>=bag.items.Count)return;
        if(chosen!=bag.items[index]){details=false;rowsFor=-1;}
        chosen=bag.items[index];selected=index;page=index/PerPage;
    }
    public void Turn(int by)
    {
        int to=Mathf.Clamp(page+by,0,PageCount-1);
        if(to==page)return;
        page=to;AudioCuePlayer.UI("Hover",.075f);
        // With nothing in hand the selection goes with the page; while moving or dragging, the item being moved stays chosen.
        if(moving==null && !dragging && bag.items.Count>0)
        {
            int index=Mathf.Min(page*PerPage+selected%PerPage,bag.items.Count-1);
            if(index/PerPage==page)Select(index);
        }
    }
    // Keys and pad move the focus between the grid (0) and the action list (1); a trial or a capture sets it directly.
    public void Focus(int toZone,int action=0){Sync();zone=toZone==1 && Rows().Count>0?1:0;actionFocus=Mathf.Clamp(action,0,Mathf.Max(0,rows.Count-1));}
    public int FocusZone=>zone;
    public int FocusAction=>actionFocus;
    public bool ShowsDetails=>details;
    public float OpenedAt=>openedAt;
    public float SealAt=>sealAt;
    // ---- comparison (C02): the chosen piece beside what is worn or held in its place, from the same figures the game uses --
    public struct Versus{public string label,worn,chosen;public int better;}
    readonly List<Versus> versus=new();
    LootItemData versusFor,versusWith;int versusRevision=-1;
    // What the chosen piece would replace: the equipped item of its slot (a weapon: the main hand), or null when it is
    // itself equipped, is no gear, or that place is empty.
    public LootItemData ComparedWith
    {
        get
        {
            Sync();
            if(chosen==null || chosen.equipped || !chosen.definition || chosen.definition.slot==GearSlot.None)return null;
            var other=bag.Gear(chosen.definition.slot);
            return other!=null && other!=chosen && other.definition?other:null;
        }
    }
    public IReadOnlyList<Versus> Comparison()
    {
        var other=ComparedWith;
        if(other==versusWith && chosen==versusFor && versusRevision==bag.Revision)return versus;
        versus.Clear();versusFor=chosen;versusWith=other;versusRevision=bag.Revision;
        if(other==null)return versus;
        ItemDefinition a=other.definition,b=chosen.definition;
        // higher: +1 when more is better, -1 when less is better. A row is shown only when one of the two has the figure.
        void Row(string label,float was,float now,string format,int higher,string unit="")
        {
            if(Mathf.Approximately(was,0) && Mathf.Approximately(now,0))return;
            string wa=was.ToString(format)+unit,na=now.ToString(format)+unit;
            if(wa==na)return;       // only what differs is worth the room
            versus.Add(new Versus{label=label,worn=wa,chosen=na,better=(now>was?1:-1)*higher});
        }
        if(a.category==ItemKind.Weapon || b.category==ItemKind.Weapon)
        {
            Row("Damage",a.damage>0?WeaponScaling.ForCharacter(a).Total:0,b.damage>0?WeaponScaling.ForCharacter(b).Total:0,"0.0",1);
            Row("Reach",a.reach,b.reach,"0.00",1," m");
            Row("Speed",a.speed,b.speed,"0.00",1);
        }
        Row("Defence",a.defense*100,b.defense*100,"0",1,"%");
        foreach(var t in DamageKinds.All){float Share(LootItemData i)=>DamageTuning.Live.Of(i.definition).Where(r=>r.type==t).Sum(r=>r.share)+EnchantTuning.On(i).Where(e=>e.kind==EnchantKind.Warding && e.against==t).Sum(e=>e.amount);Row("Resist "+DamageKinds.Name(t).ToLowerInvariant(),Share(other)*100,Share(chosen)*100,"0",1,"%");}
        Row("Block",a.blockBonus*100,b.blockBonus*100,"0",1,"%");
        Row("Effort",a.effort*100,b.effort*100,"0",-1,"%");
        Row("Arcane",a.arcane*100,b.arcane*100,"0",1,"%");
        Row("Divine",a.divine*100,b.divine*100,"0",1,"%");
        if(CombatTuning.Live.durability && (a.durability>0 || b.durability>0))Row("Condition",bag.Condition(other)*100,bag.Condition(chosen)*100,"0",1,"%");
        Row("Weight",other.weight,chosen.weight,"0.#",-1," lb");
        return versus;
    }

    void Say(string text,UiGuild.Tone tone){notice=text??"";noticeTone=tone;noticeAt=UiGuild.Now;}
    void Result(bool ok,string why)
    {
        rowsFor=-1;
        if(ok){Say("",UiGuild.Tone.Plain);return;}
        AudioCuePlayer.UI("Denied");
        Say(string.IsNullOrEmpty(why)?"That cannot be done right now.":why,UiGuild.Tone.Refused);
    }

    // ---- why not: the same conditions Inventory checks, in the same order, said in words ---------------------------------
    static string SlotWords(GearSlot s)=>s switch{GearSlot.MainHand=>"main hand",GearSlot.OffHand=>"off hand",GearSlot.Head=>"head",GearSlot.Chest=>"chest",GearSlot.Legs=>"legs",
        GearSlot.Hands=>"hands",GearSlot.Feet=>"feet",_=>"accessory"};
    string Busy()=>combat && !combat.CanChangeGear?"Finish the current action first.":null;
    public string WhyNotEquip(int index,GearSlot slot)
    {
        if(DungeonParty.Guest)return null;      // the host decides and answers
        if(index<0 || index>=bag.items.Count)return "Nothing is chosen.";
        var item=bag.items[index];var def=item.definition;
        if(!def || def.slot==GearSlot.None || slot==GearSlot.None)return $"{item.itemName} cannot be worn or wielded.";
        if(Busy()!=null)return Busy();
        if((slot==GearSlot.MainHand || slot==GearSlot.OffHand) && Hauling.Busy(combat))return "Set down the load you are hauling first.";
        bool offWeapon=slot==GearSlot.OffHand && Inventory.CarriesInOffHand(def);
        if(def.slot!=slot && !offWeapon)return $"{item.itemName} goes on the {SlotWords(def.slot)}, not the {SlotWords(slot)}.";
        if(item.equipped)return "Already equipped.";
        if(item.quantity!=1)return "Split one from the stack first.";
        if(!Inventory.MeetsNeeds(def))
        {
            int str=Grips.Strength(),dex=CharacterStats.Base+CharacterStats.Points(CharacterStats.Attribute.Dexterity);
            if(!Grips.StrongEnough(def,true,str))return $"Needs Strength {def.needStrength}. You have {str}.";
            return $"Needs Dexterity {def.needDexterity}. You have {dex}.";
        }
        bool lamp=slot==GearSlot.OffHand && def.light!=LightKind.None && def.equippedModel;
        if(slot!=GearSlot.MainHand && def.category!=ItemKind.Armor && !lamp && !offWeapon)return $"{item.itemName} cannot be held in the off hand.";
        if(slot==GearSlot.MainHand && (def.category!=ItemKind.Weapon || !def.moveset || !def.moveset.Valid || !def.equippedModel))return $"{item.itemName} cannot be wielded as a weapon.";
        int strength=Grips.Strength();
        var off=bag.Gear(GearSlot.OffHand);var main=bag.Gear(GearSlot.MainHand);
        if(Grips.Reserves(def,strength) && !Grips.Braceable(def) && (slot!=GearSlot.MainHand || off!=null))
            return slot!=GearSlot.MainHand?$"{item.itemName} needs both hands: it goes in the main hand.":$"{item.itemName} needs both hands. Unequip {off.itemName} first.";
        if(slot==GearSlot.OffHand && main!=null && Grips.Reserves(main.definition,strength))return $"{main.itemName} needs both hands. Unequip it first.";
        return null;
    }
    public string WhyNotSplit(int index)
    {
        if(DungeonParty.Guest)return null;
        if(index<0 || index>=bag.items.Count || bag.items[index].quantity<2)return "There is only one.";
        if(bag.items.Count>=bag.capacity)return "No free slot to split into. Merge or drop a stack first.";
        return null;
    }
    public string WhyNotDrop(int index)
    {
        if(DungeonParty.Guest)return null;
        if(index<0 || index>=bag.items.Count)return "Nothing is chosen.";
        var item=bag.items[index];
        if(item.equipped && Busy()!=null)return Busy();
        var prefab=item.definition && item.definition.worldPrefab?item.definition.worldPrefab:bag.lootPrefab;
        // Inventory.DropHost: the thing needs a body in the world to become (a loot prefab with a collider).
        if(!prefab || !prefab.TryGetComponent<LootItem>(out _) || !prefab.TryGetComponent<Collider>(out _))return $"{item.itemName} cannot be put down.";
        return null;
    }

    // ---- the actions offered for the chosen item (only the ones that apply) -----------------------------------------------
    public List<PackRow> Rows()
    {
        if(!bag)return rows;
        int stamp=bag.Revision*8+(moving!=null?1:0)+(details?2:0)+(combat && combat.CanChangeGear?4:0);
        if(rowsFor==stamp && rows.Count>0 && rowsItem==chosen)return rows;
        rowsFor=stamp;rowsItem=chosen;rows.Clear();
        if(chosen==null || selected>=bag.items.Count)return rows;
        var item=chosen;var def=item.definition;int i=selected;
        if(def && !item.equipped && Inventory.CarriesInOffHand(def))
        {
            rows.Add(new PackRow{act=PackAct.MainHand,label="Main hand",icon="icon_main",why=WhyNotEquip(i,GearSlot.MainHand),loadAfter=-1});
            rows.Add(new PackRow{act=PackAct.OffHand,label="Off hand",icon="icon_off",why=WhyNotEquip(i,GearSlot.OffHand),loadAfter=-1});
        }
        else if(def && def.slot!=GearSlot.None)
            rows.Add(item.equipped?new PackRow{act=PackAct.Unequip,label="Unequip",icon="mark_stowed",why=Busy(),loadAfter=-1}
                :new PackRow{act=PackAct.Equip,label="Equip",icon=def.slot==GearSlot.OffHand?"icon_off":def.slot==GearSlot.MainHand?"icon_main":"mark_equipped",why=WhyNotEquip(i,def.slot),loadAfter=-1});
        // Draw / sheathe: the main-hand weapon, as Q does with the pack closed.
        if(item.equipped && bag.Gear(GearSlot.MainHand)==item)
        {
            var off=bag.Gear(GearSlot.OffHand);
            rows.Add(new PackRow{act=PackAct.Draw,label=item.sheathed || off!=null && off.twoHands?"Draw":"Sheathe",icon="icon_main",why=Busy(),loadAfter=-1});
        }
        if(item.quantity>1)rows.Add(new PackRow{act=PackAct.Split,label="Split half",icon="act_split",note=$"{item.quantity-item.quantity/2} + {item.quantity/2}",why=WhyNotSplit(i),loadAfter=-1});
        if(bag.items.Count>1 || moving!=null)rows.Add(new PackRow{act=PackAct.Move,label=moving==null?"Move / merge":"Cancel move",icon="act_merge",loadAfter=-1});
        string drop=WhyNotDrop(i);
        float After(int n)=>bag.currentWeight-item.weight*n;
        if(item.quantity>1)
        {
            int half=Mathf.Max(1,item.quantity/2);
            rows.Add(new PackRow{act=PackAct.Drop1,label="Drop one",icon="act_drop",danger=true,why=drop,loadAfter=After(1)});
            rows.Add(new PackRow{act=PackAct.DropHalf,label="Drop half",icon="act_drop",danger=true,note=half.ToString(),why=drop,loadAfter=After(half)});
            rows.Add(new PackRow{act=PackAct.DropAll,label="Drop stack",icon="act_drop",danger=true,note=item.quantity.ToString(),why=drop,loadAfter=After(item.quantity)});
        }
        else rows.Add(new PackRow{act=PackAct.DropAll,label=item.equipped?"Unequip and drop":"Drop",icon="act_drop",danger=true,why=drop,loadAfter=After(1)});
        return rows;
    }
    LootItemData rowsItem;

    // One command, exactly as a click on its row: one result, and a refusal that names its reason and keeps the selection.
    public bool Do(PackAct act)
    {
        Sync();
        if(chosen==null && act!=PackAct.Details)return false;
        int i=selected;var item=chosen;
        // Where a dropped thing is put: in front of the player, as before.
        var at=transform.position+Vector3.up*.72f+transform.forward*1.05f;
        bool ok;string why=null;
        switch(act)
        {
            case PackAct.Equip:why=WhyNotEquip(i,item.definition?item.definition.slot:GearSlot.None);ok=why==null && bag.Equip(i,item.definition.slot);if(ok)Seal(item);break;
            case PackAct.MainHand:why=WhyNotEquip(i,GearSlot.MainHand);ok=why==null && bag.Equip(i,GearSlot.MainHand);if(ok)Seal(item);break;
            case PackAct.OffHand:why=WhyNotEquip(i,GearSlot.OffHand);ok=why==null && bag.Equip(i,GearSlot.OffHand);if(ok)Seal(item);break;
            case PackAct.Unequip:why=Busy();ok=why==null && bag.Unequip(i);break;
            case PackAct.Draw:why=Busy();ok=why==null && bag.ToggleDraw();break;
            case PackAct.Split:why=WhyNotSplit(i);ok=why==null && bag.Split(i,item.quantity/2);break;
            case PackAct.Move:
                if(moving!=null){moving=null;Say("",UiGuild.Tone.Plain);}
                else{moving=item;zone=0;Say("Choose another item to swap places, or a like stack to merge.",UiGuild.Tone.Plain);}
                rowsFor=-1;return true;
            case PackAct.Drop1:moving=null;why=WhyNotDrop(i);ok=why==null && bag.DropAny(i,1,at);if(!ok)why??=NoRoom;break;
            case PackAct.DropHalf:moving=null;why=WhyNotDrop(i);ok=why==null && bag.DropAny(i,Mathf.Max(1,item.quantity/2),at);if(!ok)why??=NoRoom;break;
            case PackAct.DropAll:moving=null;why=WhyNotDrop(i);ok=why==null && bag.DropAny(i,item.quantity,at);if(!ok)why??=NoRoom;break;
            case PackAct.Details:details=!details;rowsFor=-1;return true;
            default:return false;
        }
        Result(ok,why);
        Sync();
        if(zone==1)actionFocus=Mathf.Clamp(actionFocus,0,Mathf.Max(0,Rows().Count-1));
        if(bag.items.Count==0)zone=0;
        return ok;
    }
    const string NoRoom="No room to put it down here. Step into the open and try again.";
    void Seal(LootItemData item){sealedItem=item;sealAt=UiGuild.Now;}

    // Swap or merge the stack being moved with the one at `to`.
    public bool MoveTo(int to)
    {
        if(moving==null)return false;
        int from=bag.items.IndexOf(moving);
        return Carry(from,to,true);
    }
    bool Carry(int from,int to,bool click)
    {
        var item=from>=0 && from<bag.items.Count?bag.items[from]:null;
        moving=null;rowsFor=-1;
        if(item==null)return false;
        if(to==from){Say("",UiGuild.Tone.Plain);return false;}      // set back where it was: nothing happens
        if(to<0 || to>=bag.items.Count)
        {
            // An empty slot is not a place of its own: the pack keeps its items together. Not a failure, so no knock.
            Say("Items stay packed together. Choose another item to swap places, or a like stack to merge.",UiGuild.Tone.Plain);
            return false;
        }
        bool ok=bag.Move(from,to);
        Result(ok,"Those two cannot change places.");
        if(!ok){refusedSlot=to;refusedAt=UiGuild.Now;}
        // The moved item stays chosen and in view, whichever page it went to (a merged stack leaves the target chosen).
        if(ok){chosen=bag.items.Contains(item)?item:bag.items[Mathf.Min(to>from?to-1:to,bag.items.Count-1)];selected=-1;Sync();page=selected/PerPage;}
        return ok;
    }

    // ---- dragging (the mouse drives these from the view; a trial calls them directly) -------------------------------------
    public void DragBegin(int index)
    {
        if(index<0 || index>=bag.items.Count)return;
        dragged=bag.items[index];dragging=true;moving=null;
        Say("Release on an item to swap or merge, on a hand to equip. Release anywhere else to cancel.",UiGuild.Tone.Plain);
    }
    public void DragCancel(){dragged=null;dragging=false;if(noticeTone==UiGuild.Tone.Plain)notice="";}
    public bool DragOnSlot(int index)
    {
        int from=dragged!=null?bag.items.IndexOf(dragged):-1;
        dragged=null;dragging=false;
        if(from<0)return false;
        Select(from);
        return Carry(from,index,false);
    }
    public bool DragOnHand(GearSlot slot)
    {
        int from=dragged!=null?bag.items.IndexOf(dragged):-1;
        var item=dragged;
        dragged=null;dragging=false;
        if(from<0)return false;
        Select(from);
        if(item.equipped && Inventory.SlotOf(item)==slot){Say("",UiGuild.Tone.Plain);return false;}   // already there
        string why=WhyNotEquip(from,slot);
        bool ok=why==null && bag.Equip(from,slot);
        Result(ok,why);
        if(ok)Seal(item);else{refusedHand=(int)slot;refusedAt=UiGuild.Now;}
        Sync();
        return ok;
    }
    // Whether the hand would take the item (for showing valid targets while dragging; the command decides again).
    public bool Fits(LootItemData item,GearSlot slot)
    {
        if(item==null || !item.definition)return false;
        int index=bag.items.IndexOf(item);
        return index>=0 && !(item.equipped && Inventory.SlotOf(item)==slot) && WhyNotEquip(index,slot)==null;
    }

    void OnGUI()
    {
        if(!combat || !bag)return;
        if(combat.DebugView)
        {
            var a=combat.Attack;
            GUI.Box(new Rect(12,Screen.height-186,560,115),
                $"{GetComponent<LiveCharacterAnimation>()?.DebugPose}   {combat.Weapon?.weapon.ToString()??"Boxing"}   {GetComponent<StarterAssets.FirstPersonController>()?.PostureName}\n"+
                $"{combat.Phase}    {combat.Weapon?.displayName??"Unarmed"}    {a?.id}   #{combat.ComboIndex+1}  {combat.Progress:P0}\n"+
                $"Active {a?.active}   Buffer {a?.buffer}   Queued {combat.Buffered}   Targets {combat.Contact?.Count}\n"+
                $"Bag {bag.items.Count}   {bag.currentWeight:0.#}/{bag.MaxWeight} lb    Gear +{bag.DamageBonus} damage  {bag.Defense:P0} defense\n"+
                "Scene: velocity blue / request green / trajectory yellow / contact cyan");
        }
        bool shown=open && combat.MenuOpen && !Elsewhere && !DungeonParty.Menu && !ExpeditionTable.Reading;
        // A closed pack answers nothing; it only finishes leaving (90-150 ms).
        bool leaving=!open && UiGuild.Now-closedAt<UiGuild.CloseTime && !UiGuild.ReducedMotion && !combat.MenuOpen;
        if(!shown && !leaving)return;
        GUI.depth=-200;
        UiGuild.Passive=leaving;
        try{Paint(Screen.width,Screen.height);}
        finally{UiGuild.Passive=false;UiGuild.Alpha=1;}
    }
}
