using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// -uiScript pack2 : the pack's remaining states in the real player. Keys and pad presses are state events queued on a made
// keyboard and a made pad (the game reads them as it reads a real one); pointer events are delivered inside a real OnGUI
// pass with the pointer staged (the person's own mouse and keyboard are never touched).
public sealed partial class UiShots
{
    Keyboard keys;Gamepad pad;
    IEnumerator Tap(Key k)
    {
        InputSystem.QueueStateEvent(keys,new KeyboardState(k));yield return null;yield return null;
        InputSystem.QueueStateEvent(keys,new KeyboardState());yield return null;yield return null;
    }
    IEnumerator PadTap(GamepadButton b)
    {
        InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(b));yield return null;yield return null;
        InputSystem.QueueStateEvent(pad,new GamepadState());yield return null;yield return null;
    }
    void MadeKeyboard()
    {
        if(keys!=null)return;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        keys=InputSystem.AddDevice<Keyboard>("Capture keyboard");
    }

    IEnumerator PackStates()
    {
        yield return new WaitForSecondsRealtime(4);
        yield return Dungeon();
        var me=Me;var bag=me.GetComponent<Inventory>();var pack=me.GetComponent<InventoryPanel>();var combat=me.GetComponent<CombatController>();
        ItemDefinition arrow=Resources.Load<ItemDefinition>("Loadout/Arrow"),mace=Resources.Load<ItemDefinition>("Loadout/Mace"),great=Resources.Load<ItemDefinition>("Loadout/Greatsword");
        bag.capacity=48;bag.baseMaxWeight=999;
        if(arrow)bag.AddItem(arrow.Create(5));
        if(mace)bag.AddItem(mace.Create());
        if(great)bag.AddItem(great.Create());
        var chest=bag.Gear(GearSlot.Chest);
        var spareChest=Resources.LoadAll<ItemDefinition>("Armory").FirstOrDefault(d=>d.slot==GearSlot.Chest && (chest==null || d!=chest.definition));
        if(spareChest)bag.AddItem(spareChest.Create());
        Line($"pack: {string.Join(", ",bag.items.Select(i=>i.itemName+(i.quantity>1?" x"+i.quantity:"")+(i.equipped?" (equipped)":"")))}");
        Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
        MadeKeyboard();
        yield return null;
        int W=Screen.width,H=Screen.height;
        GameSettings.ReducedMotion=false;

        // ---- keys ---------------------------------------------------------------------------------------------------------
        yield return Tap(Key.I);
        Line($"I key: open {pack.IsOpen} menu {combat.MenuOpen} cursor {Cursor.lockState} visible {Cursor.visible} view {View()}");
        yield return Tap(Key.RightArrow);int r1=pack.Selected;
        yield return Tap(Key.DownArrow);int r2=pack.Selected;
        yield return Tap(Key.UpArrow);yield return Tap(Key.LeftArrow);
        Line($"arrows: right {r1}, down {r2}, up and left back to {pack.Selected}");
        yield return Tap(Key.Tab);yield return Tap(Key.DownArrow);
        Line($"Tab then down: zone {pack.FocusZone} action {pack.FocusAction} of {pack.Rows().Count} ({(pack.FocusAction<pack.Rows().Count?pack.Rows()[pack.FocusAction].label:"")})");
        yield return new WaitForSecondsRealtime(.4f);
        yield return Shot("pack2_01_keys_action_focus");
        yield return Tap(Key.Tab);

        // ---- Escape and the other mouse button let go of a pending move; Escape then closes --------------------------------
        int spare=bag.items.FindLastIndex(i=>i.definition==mace && !i.equipped);
        pack.Select(spare);pack.Focus(1,pack.Rows().FindIndex(r=>r.act==PackAct.Move));
        int rev=bag.Revision;
        yield return Tap(Key.Enter);
        bool m1=pack.Moving;
        yield return Tap(Key.Escape);
        Line($"Enter on Move / merge: moving {m1}; Escape: moving {pack.Moving}, open {pack.IsOpen}, pack changed {bag.Revision!=rev}");
        pack.Focus(1,pack.Rows().FindIndex(r=>r.act==PackAct.Move));
        yield return Tap(Key.Enter);
        bool m2=pack.Moving;
        Mouse(EventType.MouseDown,pack.Cell(0,W,H).center,1);yield return null;yield return null;
        Mouse(EventType.MouseUp,pack.Cell(0,W,H).center,1);yield return null;yield return null;
        Line($"Move again: moving {m2}; right mouse button over slot 0: moving {pack.Moving}, open {pack.IsOpen}, pack changed {bag.Revision!=rev}, still chosen {pack.Chosen==bag.items[spare]}");
        pack.DragBegin(spare);
        UiGuild.StagePointer(pack.Cell(2,W,H).center);
        yield return null;
        bool d1=pack.Dragging;
        Mouse(EventType.MouseDown,pack.Cell(2,W,H).center,1);yield return null;yield return null;
        UiGuild.StagePointer(null);
        Line($"dragging {d1}; right mouse button: dragging {pack.Dragging}, pack changed {bag.Revision!=rev}");
        yield return Tap(Key.Escape);
        Line($"Escape with nothing in hand: open {pack.IsOpen} menu {combat.MenuOpen} cursor {Cursor.lockState} visible {Cursor.visible}");

        // ---- a frame part way through opening, and the same moment with reduced motion ------------------------------------
        pack.Toggle();
        while(UiGuild.Now-pack.OpenedAt<UiGuild.OpenTime*.4f)yield return null;
        float part=UiGuild.Now-pack.OpenedAt;
        UiGuild.FreezeClock(UiGuild.Now);
        Line($"mid-open: {part*1000:0} ms after the command of a {UiGuild.OpenTime*1000:0} ms opening; selected {pack.Selected}, open {pack.IsOpen}");
        yield return Shot("pack2_02_mid_open");
        UiGuild.ThawClock();
        pack.Close();
        yield return new WaitForSecondsRealtime(.4f);
        GameSettings.ReducedMotion=true;
        pack.Toggle();
        yield return null;
        UiGuild.FreezeClock(UiGuild.Now);
        Line($"reduced motion: {(UiGuild.Now-pack.OpenedAt)*1000:0} ms after the command (one frame)");
        yield return Shot("pack2_03_reduced_motion_first_frame");
        UiGuild.ThawClock();
        GameSettings.ReducedMotion=false;
        yield return new WaitForSecondsRealtime(.4f);

        // ---- stowed ---------------------------------------------------------------------------------------------------------
        var main=bag.Gear(GearSlot.MainHand);
        if(main!=null)
        {
            pack.Select(bag.items.IndexOf(main));
            for(int i=0;i<200 && !combat.CanChangeGear;i++)yield return null;
            bool did=pack.Do(PackAct.Draw);
            yield return new WaitForSecondsRealtime(1.2f);
            Line($"sheathe {main.itemName}: done {did}, sheathed {main.sheathed}, equipped {main.equipped}");
            yield return Shot("pack2_04_stowed");
            for(int i=0;i<200 && !combat.CanChangeGear;i++)yield return null;
            pack.Do(PackAct.Draw);
            yield return new WaitForSecondsRealtime(1.2f);
            Line($"draw again: sheathed {main.sheathed}");
        }

        // ---- a hand that will not take what is carried, before it is let go ------------------------------------------------
        int stack=bag.items.FindIndex(i=>i.definition==arrow);
        pack.Select(stack);pack.DragBegin(stack);
        UiGuild.StagePointer(pack.HandRect(GearSlot.MainHand).center+new Vector2(40,2));
        yield return new WaitForSecondsRealtime(.4f);
        Line($"arrows carried over the main hand: dragging {pack.Dragging}, fits {pack.Fits(bag.items[stack],GearSlot.MainHand)}");
        yield return Shot("pack2_05_invalid_hand_hover");
        UiGuild.StagePointer(null);pack.DragCancel();

        // ---- comparison -------------------------------------------------------------------------------------------------------
        int gs=bag.items.FindIndex(i=>i.definition==great && !i.equipped);
        if(gs>=0)
        {
            pack.Select(gs);pack.Focus(0);
            yield return new WaitForSecondsRealtime(.3f);
            Line($"compare {bag.items[gs].itemName} with {(pack.ComparedWith!=null?pack.ComparedWith.itemName:"nothing")}: {string.Join("; ",pack.Comparison().Select(r=>$"{r.label} {r.worn} -> {r.chosen} ({r.better})"))}");
            yield return Shot("pack2_06_compare_weapon");
        }
        int sc=spareChest?bag.items.FindIndex(i=>i.definition==spareChest && !i.equipped):-1;
        if(sc>=0)
        {
            pack.Select(sc);
            yield return new WaitForSecondsRealtime(.3f);
            Line($"compare {bag.items[sc].itemName} with {(pack.ComparedWith!=null?pack.ComparedWith.itemName:"nothing")}: {string.Join("; ",pack.Comparison().Select(r=>$"{r.label} {r.worn} -> {r.chosen} ({r.better})"))}");
            yield return Shot("pack2_07_compare_armour");
        }

        // ---- a long name, worn and broken ---------------------------------------------------------------------------------
        spare=bag.items.FindLastIndex(i=>i.definition==mace && !i.equipped);
        bag.items[spare].itemName="Oathkeeper's Reforged Sovereign Mace of the Azure Depths";
        if(mace.durability>0)bag.items[spare].wear=mace.durability*.85f;
        if(chest!=null && chest.definition.durability>0)chest.wear=chest.definition.durability;
        bag.Refresh();
        pack.Select(spare);
        yield return new WaitForSecondsRealtime(.3f);
        Line($"long name, worn: {bag.items[spare].itemName} condition {bag.Condition(bag.items[spare]):P0}");
        yield return Shot("pack2_08_long_name_worn");
        if(chest!=null)
        {
            pack.Select(bag.items.IndexOf(chest));
            yield return new WaitForSecondsRealtime(.3f);
            Line($"broken: {chest.itemName} condition {bag.Condition(chest):P0}");
            yield return Shot("pack2_09_broken");
        }

        // ---- a second page, by key; then carrying an item onto the page arrow turns the page under it ----------------------
        var filler=Resources.LoadAll<ItemDefinition>("").Where(d=>d.icon && d.slot==GearSlot.None && d.worldPrefab).OrderBy(d=>d.name).ToList();
        for(int i=0;i<filler.Count && bag.items.Count<31;i++)bag.AddItem(filler[i].Create());
        pack.Select(0);
        yield return new WaitForSecondsRealtime(.35f);
        yield return Shot("pack2_full");
        yield return Tap(Key.PageDown);
        yield return new WaitForSecondsRealtime(.3f);
        Line($"{bag.items.Count} items, {pack.PageCount} pages; Page Down: page {pack.Page+1}, selected {pack.Selected}");
        yield return Shot("pack2_10_second_page");
        yield return Tap(Key.PageUp);
        pack.Select(1);pack.DragBegin(1);
        var carried=bag.items[1];
        UiGuild.StagePointer(pack.Cell(3,W,H).center);
        yield return new WaitForSecondsRealtime(.3f);
        int pageBefore=pack.Page;
        UiGuild.StagePointer(pack.PagerRect(true).center);
        float t0=Time.realtimeSinceStartup;
        while(pack.Page==pageBefore && Time.realtimeSinceStartup<t0+2)yield return null;
        float took=Time.realtimeSinceStartup-t0;
        Line($"carrying {carried.itemName} and resting on the next-page arrow: page {pageBefore+1} -> {pack.Page+1} after {took:0.00} s, still carrying {pack.Dragging}, still chosen {pack.Chosen==carried}");
        UiGuild.StagePointer(pack.Cell(2,W,H).center);
        yield return new WaitForSecondsRealtime(.3f);
        yield return Shot("pack2_11_dwell_turned_page");
        rev=bag.Revision;
        var real=pack.Cell(2,W,H).center;
        Mouse(EventType.MouseUp,real);yield return null;yield return null;
        UiGuild.StagePointer(null);
        Line($"let go over slot 3 of page 2: dragging {pack.Dragging}, revision +{bag.Revision-rev}, {carried.itemName} now in slot {bag.items.IndexOf(carried)}");

        // ---- pad -------------------------------------------------------------------------------------------------------------
        pad=InputSystem.AddDevice<Gamepad>("Capture pad");
        yield return null;
        pack.Select(0);pack.Focus(0);
        yield return PadTap(GamepadButton.DpadRight);int p1=pack.Selected;
        yield return PadTap(GamepadButton.DpadDown);int p2=pack.Selected;
        yield return PadTap(GamepadButton.North);int pz=pack.FocusZone;
        yield return PadTap(GamepadButton.DpadDown);
        Line($"pad: right {p1}, down {p2}, top button zone {pz}, down action {pack.FocusAction}");
        yield return new WaitForSecondsRealtime(.4f);
        yield return Shot("pack2_12_pad_action_focus");
        yield return PadTap(GamepadButton.RightShoulder);int pp=pack.Page;
        yield return PadTap(GamepadButton.LeftShoulder);
        Line($"pad shoulders: page {pp+1} then {pack.Page+1}");
        yield return PadTap(GamepadButton.East);
        Line($"pad right button: open {pack.IsOpen} menu {combat.MenuOpen} cursor {Cursor.lockState} visible {Cursor.visible} view {View()}");
        InputSystem.RemoveDevice(pad);pad=null;
        yield return new WaitForSecondsRealtime(.3f);
        yield return Shot("pack2_13_closed");
        for(float end=Time.realtimeSinceStartup+3;!pack.IsOpen && Time.realtimeSinceStartup<end;)
        {
            pack.Toggle();
            yield return null;
        }
        bag.ClearItems();
        yield return new WaitForSecondsRealtime(.35f);
        if(!pack.IsOpen)Debug.LogError("Empty pack failed to open");
        yield return Shot("pack2_14_empty");
        bag.items.Add(new LootItemData("Unidentified waterlogged reliquary fragment",40,3.5f){quantity=3});
        bag.Refresh();
        pack.Select(0);
        yield return null;
        if(!pack.IsOpen)Debug.LogError("Pack closed during item refresh");
        yield return Shot("pack2_15_unknown");
        pack.Close();
        InputSystem.RemoveDevice(keys);keys=null;
    }
}
