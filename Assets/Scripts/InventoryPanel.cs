using UnityEngine;

[DefaultExecutionOrder(-150)]
public sealed class InventoryPanel : MonoBehaviour
{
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
    Rect hovered;
    int drag=-1;
    Vector2 down;
    bool dragging;
    int selected,moveFrom=-1;
    string notice="";
    GUIStyle title,label,small;
    static readonly Color Brass=new(.98f,.78f,.44f);
    static readonly Color Slate=new(.12f,.105f,.09f);
    static void Fill(Rect r,Color c)
    {
        var old=GUI.color;
        GUI.color=c;
        GUI.DrawTexture(r,Texture2D.whiteTexture);
        GUI.color=old;
    }
    void Awake(){bag=GetComponent<Inventory>();combat=GetComponent<CombatController>();skills=GetComponent<SkillsPanel>();}
    void OnDisable(){Close();}
    public void Close()
    {
        if(!open || !combat || Elsewhere)return;
        open=false;
        combat.MenuOpen=false;
        drag=-1;dragging=false;
        AudioCuePlayer.UI("PackClose");
        moveFrom=-1;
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
        notice="";
    }
    void Update()
    {
        if(DungeonParty.Menu)return;
        if(!skills)skills=GetComponent<SkillsPanel>();
        if(Elsewhere)return;
        if(combat.Phase==CombatPhase.Disabled){Close();return;}
        if(GameKeys.Down(KeyCode.I))Toggle();
        if(open && !combat.MenuOpen)open=false;   // closed by its owner (the table, the party panel)
        if(open && GameKeys.Down(KeyCode.Escape))Close();
    }
    bool Button(Rect rect,string text,bool active=false)
    {
        Fill(rect,active?new Color(.3f,.235f,.13f):rect.Contains(Event.current.mousePosition)?new Color(.2f,.165f,.12f):Slate);
        GUI.Label(new Rect(rect.x+8,rect.center.y-10,rect.width-12,22),text,label);
        if(Event.current.type==EventType.Repaint && rect.Contains(Event.current.mousePosition) && hovered!=rect)
        {
            hovered=rect;
            AudioCuePlayer.UI("Hover",.075f);
        }
        bool clicked=GUI.Button(rect,"",GUIStyle.none);
        if(clicked && text.Length==0 && moveFrom<0)AudioCuePlayer.UI("Select",.18f);
        return clicked;
    }
    void Result(bool ok){if(!ok)AudioCuePlayer.UI("Denied");notice=ok?"":"Can't do that now. Check space, load or equipment.";}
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
        if(!open || !combat.MenuOpen || Elsewhere || DungeonParty.Menu || ExpeditionTable.Reading)return;
        title??=new GUIStyle(GUI.skin.label){fontSize=25,fontStyle=FontStyle.Bold,normal={textColor=Brass}};
        label??=new GUIStyle(GUI.skin.label){fontSize=14,clipping=TextClipping.Clip,normal={textColor=Color.white}};
        small??=new GUIStyle(label){fontSize=12,normal={textColor=Brass}};
        GUI.depth=-200;
        Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.012f,.01f,.008f,.78f));
        var matrix=GUI.matrix;
        float scale=Mathf.Min(Screen.width/920f,Screen.height/610f,1.35f);
        GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.width/2f-442*scale,Screen.height/2f-282*scale,0),Quaternion.identity,Vector3.one*scale);
        Fill(new Rect(0,0,884,564),new Color(.06f,.052f,.045f));
        Fill(new Rect(0,0,884,3),Brass);
        GUI.Label(new Rect(24,17,350,40),"Expedition pack",title);
        GUI.Label(new Rect(300,26,400,24),$"{bag.currentWeight:0.#} / {bag.MaxWeight:0.#} lb     {bag.gold} gold     {bag.items.Count}/{bag.capacity} slots",label);
        // Section 30: what the load and any injury leave of walking speed, updated as items are dropped.
        if(TryGetComponent<WeightMovement>(out var feet))
        {
            feet.Apply();
            GUI.Label(new Rect(300,50,460,22),$"Load {feet.LoadShare:P0} {InjuryRules.LoadNames[feet.LoadBand].ToLowerInvariant()} ({feet.LoadFactor:P0})"+
                (feet.InjuryFactor<1?$"   injury {feet.InjuryFactor:P0}":"")+$"   walking {feet.Walk:0.00} m/s",small);
        }
        if(Button(new Rect(763,19,96,32),"Close   [I]"))Close();
        selected=Mathf.Clamp(selected,0,Mathf.Max(0,bag.items.Count-1));
        int page=selected/24;
        for(int k=0;k<24;k++)
        {
            int i=k+page*24;
            var rect=new Rect(24+k%6*90,82+k/6*95,84,89);
            var item=i<bag.items.Count?bag.items[i]:null;
            var evt=Event.current;
            if(item!=null && evt.type==EventType.MouseDown && evt.button==0 && rect.Contains(evt.mousePosition))
            {
                drag=i;down=evt.mousePosition;dragging=false;
            }
            if(drag==i && evt.type==EventType.MouseDrag && (down-evt.mousePosition).sqrMagnitude>36)dragging=true;
            if(Button(rect,"",item!=null && selected==i) && item!=null)
            {
                if(moveFrom>=0){Result(bag.Move(moveFrom,i));moveFrom=-1;}
                selected=i;
            }
            if(dragging && rect.Contains(evt.mousePosition))Fill(rect,new Color(.92f,.73f,.34f,.21f));
            if(item==null)continue;
            if(item.definition && item.definition.icon)
                GUI.DrawTexture(new Rect(rect.x+17,rect.y+4,48,48),item.definition.icon);
            else GUI.Label(new Rect(rect.x+30,rect.y+10,30,40),item.itemName.Substring(0,1),title);
            GUI.Label(new Rect(rect.x+5,rect.y+48,75,20),item.itemName,small);
            GUI.Label(new Rect(rect.x+6,rect.y+66,73,20),bag.Tag(item),label);
        }
        if(page>0 && Button(new Rect(24,465,88,30),"Previous"))selected-=24;
        if(bag.items.Count>(page+1)*24 && Button(new Rect(125,465,88,30),"Next"))selected=(page+1)*24;
        GUI.Label(new Rect(24,509,540,28),moveFrom>=0?"Select another stack to swap or merge.":notice,small);
        GUI.Label(new Rect(581,78,250,22),"EQUIPMENT",small);
        foreach(var slot in new[]{GearSlot.MainHand,GearSlot.OffHand})
        {
            var item=bag.Gear(slot);
            int source=dragging?drag:selected;
            bool fits=source>=0 && source<bag.items.Count && bag.items[source].definition && (bag.items[source].definition.slot==slot || slot==GearSlot.OffHand && Inventory.CarriesInOffHand(bag.items[source].definition));
            if(Button(new Rect(581,104+((int)slot-1)*40,278,35),slot+"    "+(item?.itemName??"Empty")+(item?.sheathed==true?" (stowed)":item?.twoHands==true || item!=null && Grips.MustTwoHand(item.definition) && !item.definition.paired?" (two hands)":""),fits) && item!=null)
                selected=bag.items.IndexOf(item);
        }
        if(selected<bag.items.Count)
        {
            var item=bag.items[selected];
            var def=item.definition;
            var plain=title.normal.textColor;
            if(item.grade>0)title.normal.textColor=EnchantTuning.Colour(item);
            GUI.Label(new Rect(581,203,278,36),item.itemName,title);
            title.normal.textColor=plain;
            GUI.Label(new Rect(581,245,278,25),$"{item.quantity} units     {item.TotalWeight:0.#} lb     {item.TotalValue} gold",label);
            // An enchanted thing says what its enchantments do in place of the long description.
            // Weapons show the damage the character would deal with them now, and every worn thing its condition (WeaponScaling.Brief).
            string brief=WeaponScaling.Brief(item,bag);
            GUI.Label(new Rect(581,274,278,86),(item.grade>0?EnchantTuning.Describe(item):def?def.description:"Dungeon salvage")+(brief!=""?"\n"+brief:"")+EquipmentSets.Line(bag,def),label);
            // A Magic Conduit weapon (a staff) can go in either hand: beside a sword it is carried in the off hand.
            if(def && !item.equipped && Inventory.CarriesInOffHand(def))
            {
                if(Button(new Rect(581,363,136,36),"Main hand",true))Result(bag.Equip(selected,GearSlot.MainHand));
                if(Button(new Rect(723,363,136,36),"Off hand",true))Result(bag.Equip(selected,GearSlot.OffHand));
            }
            else if(def && def.slot!=GearSlot.None && Button(new Rect(581,363,278,36),item.equipped?"Unequip":"Equip",true))
                Result(item.equipped?bag.Unequip(selected):bag.Equip(selected,def.slot));
            if(item.quantity>1 && Button(new Rect(581,404,134,36),"Split half"))Result(bag.Split(selected,item.quantity/2));
            if(Button(new Rect(721,404,138,36),moveFrom<0?"Move / merge":"Cancel"))moveFrom=moveFrom<0?selected:-1;
            // Section 30: quick drop of one, half or all of a stack; an equipped item is unequipped and dropped in one press.
            var at=transform.position+Vector3.up*.72f+transform.forward*1.05f;
            if(item.quantity>1)
            {
                if(Button(new Rect(581,445,88,36),"Drop 1")){moveFrom=-1;Result(bag.DropAny(selected,1,at));}
                if(Button(new Rect(676,445,88,36),"Drop half")){moveFrom=-1;Result(bag.DropAny(selected,Mathf.Max(1,item.quantity/2),at));}
                if(Button(new Rect(771,445,88,36),"Drop all")){moveFrom=-1;Result(bag.DropAny(selected,item.quantity,at));}
            }
            else if(Button(new Rect(581,445,278,36),item.equipped?"Unequip and drop":"Drop"))
            {
                moveFrom=-1;
                Result(bag.DropAny(selected,item.quantity,at));
            }
        }
        GUI.Label(new Rect(581,510,280,25),$"Q  Draw / sheathe   G  Drop one   {GripBindings.Key}  Two hands (Shift: off hand)",small);
        if(UnityEngine.InputSystem.Gamepad.current!=null)GUI.Label(new Rect(581,528,280,22),$"Pad: {GripBindings.PadName(false)} two hands, {GripBindings.PadName(true)} off hand",small);
        if(dragging && drag>=0 && drag<bag.items.Count)
        {
            var mouse=Event.current.mousePosition;
            GUI.Box(new Rect(mouse.x+12,mouse.y+7,146,28),bag.items[drag].itemName);
            if(Event.current.rawType==EventType.MouseUp)
            {
                moveFrom=-1;
                for(int k=0;k<24;k++)
                    if(new Rect(24+k%6*90,82+k/6*95,84,89).Contains(mouse) && k+page*24!=drag)
                        Result(bag.Move(drag,k+page*24));
                foreach(var slot in new[]{GearSlot.MainHand,GearSlot.OffHand})
                    if(new Rect(581,104+((int)slot-1)*40,278,35).Contains(mouse))Result(bag.Equip(drag,slot));
            }
        }
        if(Event.current.rawType==EventType.MouseUp){drag=-1;dragging=false;}
        GUI.matrix=matrix;
    }
}
