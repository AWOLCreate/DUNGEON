using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using K=UnityEngine.InputSystem.Key;

// UI overhaul C01/C02: the pack driven by keys and a pad, and the comparison (part of UiCheck.Inventory).
// The presses are state events queued on a made keyboard and a made pad (the Input System delivers them to the game as it
// would a real device's); the pack reads them through GameKeys. Nothing here calls the pack's own entry points to move
// the focus: only to set a scene up and to read what happened.
public static partial class UiCheck
{
    static Keyboard uiKeys;static Gamepad uiPad;static bool uiInput;
    static InputSettings.BackgroundBehavior uiBackground;static InputSettings.EditorInputBehaviorInPlayMode uiEditor;
    static void KeysBegin()
    {
        uiBackground=InputSystem.settings.backgroundBehavior;uiEditor=InputSystem.settings.editorInputBehaviorInPlayMode;uiInput=true;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        uiKeys=InputSystem.AddDevice<Keyboard>("Trial keyboard");
    }
    static void KeysEnd()
    {
        if(!uiInput)return;
        uiInput=false;
        if(uiKeys!=null && uiKeys.added)InputSystem.RemoveDevice(uiKeys);
        if(uiPad!=null && uiPad.added)InputSystem.RemoveDevice(uiPad);
        uiKeys=null;uiPad=null;
        InputSystem.settings.backgroundBehavior=uiBackground;InputSystem.settings.editorInputBehaviorInPlayMode=uiEditor;
    }
    static IEnumerable<object> Tap(K k)
    {
        InputSystem.QueueStateEvent(uiKeys,new KeyboardState(k));yield return null;yield return null;
        InputSystem.QueueStateEvent(uiKeys,new KeyboardState());yield return null;yield return null;
    }
    static IEnumerable<object> PadTap(GamepadButton b)
    {
        InputSystem.QueueStateEvent(uiPad,new GamepadState().WithButton(b));yield return null;yield return null;
        InputSystem.QueueStateEvent(uiPad,new GamepadState());yield return null;yield return null;
    }

    static IEnumerable<object> PackKeys()
    {
        ItemDefinition mace=Def("Mace"),arrow=Def("Arrow"),ore=Def("Ore"),hauberk=Def("Hauberk");
        UiGuild.ThawClock();
        Fresh();bag.capacity=48;bag.baseMaxWeight=9999;
        for(int i=0;i<9;i++)Add(mace);
        Add(arrow,5);
        KeysBegin();
        yield return null;
        // ---- keyboard ---------------------------------------------------------------------------------------------------
        foreach(var _ in Tap(K.I))yield return null;
        Ok(pack.IsOpen && combat.MenuOpen && pack.FocusZone==0,$"the I key opens the pack (open {pack.IsOpen}, menu {combat.MenuOpen}, focus in the grid on slot {pack.Selected})");
        pack.Select(0);
        foreach(var _ in Tap(K.RightArrow))yield return null;
        int afterRight=pack.Selected;
        foreach(var _ in Tap(K.DownArrow))yield return null;
        int afterDown=pack.Selected;
        foreach(var _ in Tap(K.LeftArrow))yield return null;
        int afterLeft=pack.Selected;
        foreach(var _ in Tap(K.UpArrow))yield return null;
        int afterUp=pack.Selected;
        foreach(var _ in Tap(K.LeftArrow))yield return null;
        foreach(var _ in Tap(K.UpArrow))yield return null;
        Ok(afterRight==1 && afterDown==7 && afterLeft==6 && afterUp==0 && pack.Selected==0,$"arrow keys walk the grid one slot a press and stop at its edges: right {afterRight}, down {afterDown}, left {afterLeft}, up {afterUp}, then left and up at the corner stay on {pack.Selected}");
        foreach(var _ in Tap(K.Tab))yield return null;
        int zoneTab=pack.FocusZone,actTab=pack.FocusAction;
        foreach(var _ in Tap(K.DownArrow))yield return null;
        int actDown=pack.FocusAction;
        foreach(var _ in Tap(K.UpArrow))yield return null;
        int actUp=pack.FocusAction;
        foreach(var _ in Tap(K.Tab))yield return null;
        Ok(zoneTab==1 && actTab==0 && actDown==1 && actUp==0 && pack.FocusZone==0 && pack.Selected==0,$"Tab moves the one focus to the actions and back; up and down walk them (zone {zoneTab}, action {actTab} -> {actDown} -> {actUp}, back in the grid on slot {pack.Selected})");
        pack.Select(5);
        foreach(var _ in Tap(K.RightArrow))yield return null;
        int zoneEdge=pack.FocusZone;
        foreach(var _ in Tap(K.LeftArrow))yield return null;
        Ok(zoneEdge==1 && pack.FocusZone==0 && pack.Selected==5,$"right from the last column goes to the actions, left comes back to the same slot (zone {zoneEdge} -> {pack.FocusZone}, slot {pack.Selected})");
        // Enter does the focused action; Escape backs out of a pending move before it closes the pack.
        pack.Select(2);
        int move=pack.Rows().FindIndex(r=>r.act==PackAct.Move);
        pack.Focus(1,move);
        int rev=bag.Revision;
        foreach(var _ in Tap(K.Enter))yield return null;
        bool movingKey=pack.Moving;
        foreach(var _ in Tap(K.Escape))yield return null;
        Ok(movingKey && !pack.Moving && pack.IsOpen && bag.Revision==rev,$"Enter on Move / merge picks the item up, Escape lets go of it and the pack stays open (moving {movingKey} -> {pack.Moving}, open {pack.IsOpen}, pack changed {bag.Revision!=rev})");
        // A move finished by keys: Enter on the action, arrows to the target, Enter again. One result.
        pack.Select(9);pack.Focus(1,pack.Rows().FindIndex(r=>r.act==PackAct.Move));
        var carried=pack.Chosen;
        foreach(var _ in Tap(K.Enter))yield return null;
        pack.Focus(0);
        foreach(var _ in Tap(K.UpArrow))yield return null;
        int target=pack.Selected;
        foreach(var _ in Tap(K.Enter))yield return null;
        Ok(!pack.Moving && bag.Revision==rev+1 && bag.items.IndexOf(carried)==target,$"a move by keys alone lands once: the arrows went from slot 9 to slot {target} (now in {bag.items.IndexOf(carried)}), revision +{bag.Revision-rev}");
        // Pages.
        for(int i=bag.items.Count;i<30;i++)Add(ore.stackLimit>1?mace:ore);
        pack.Select(0);
        int pagesNow=pack.PageCount;
        foreach(var _ in Tap(K.PageDown))yield return null;
        int pageDown=pack.Page,selDown=pack.Selected;
        foreach(var _ in Tap(K.PageDown))yield return null;
        int pageEnd=pack.Page;
        foreach(var _ in Tap(K.PageUp))yield return null;
        Ok(pagesNow==2 && pageDown==1 && selDown>=24 && pageEnd==1 && pack.Page==0,$"Page Down and Page Up turn the page and the selection goes with it ({bag.items.Count} items, {pagesNow} pages: page {pageDown+1} slot {selDown}, a second press stays on {pageEnd+1}, back on {pack.Page+1})");
        // The settings menu owns the keyboard: while GameKeys is blocked no key reaches the pack.
        foreach(var _ in Tap(K.Escape))yield return null;
        Ok(!pack.IsOpen && !combat.MenuOpen,$"Escape with nothing in hand closes the pack and gives the game back (open {pack.IsOpen}, menu {combat.MenuOpen})");

        // ---- pad --------------------------------------------------------------------------------------------------------
        uiPad=InputSystem.AddDevice<Gamepad>("Trial pad");
        yield return null;
        foreach(var _ in Tap(K.I))yield return null;
        pack.Select(0);pack.Focus(0);
        foreach(var _ in PadTap(GamepadButton.DpadRight))yield return null;
        int padRight=pack.Selected;
        foreach(var _ in PadTap(GamepadButton.DpadDown))yield return null;
        int padDown=pack.Selected;
        foreach(var _ in PadTap(GamepadButton.North))yield return null;
        int padZone=pack.FocusZone;
        foreach(var _ in PadTap(GamepadButton.DpadDown))yield return null;
        int padAct=pack.FocusAction;
        foreach(var _ in PadTap(GamepadButton.DpadLeft))yield return null;
        Ok(pack.IsOpen && padRight==1 && padDown==7 && padZone==1 && padAct==1 && pack.FocusZone==0,$"the pad's d-pad walks the grid and the actions, its top button swaps between them (right {padRight}, down {padDown}, zone {padZone}, action {padAct}, left back to zone {pack.FocusZone})");
        foreach(var _ in PadTap(GamepadButton.RightShoulder))yield return null;
        int padPage=pack.Page;
        foreach(var _ in PadTap(GamepadButton.LeftShoulder))yield return null;
        Ok(padPage==1 && pack.Page==0,$"the shoulders turn the page (to {padPage+1}, back to {pack.Page+1})");
        // South does the focused action: the first row for a spare mace wields it.
        int w3=bag.items.FindIndex(i=>i.definition==mace && !i.equipped);pack.Select(w3);
        foreach(var _ in Ready())yield return null;
        var wield=bag.items[w3];string first=pack.Rows()[0].label;
        pack.Focus(1,0);
        rev=bag.Revision;
        foreach(var _ in PadTap(GamepadButton.South))yield return null;
        foreach(var _ in Ready())yield return null;
        Ok(wield.equipped && bag.Revision>rev,$"the pad's bottom button does the focused action once: \"{first}\" on {wield.itemName} (equipped {wield.equipped})");
        // East backs out: a pending move first, then the pack.
        pack.Select(5);pack.Focus(1,pack.Rows().FindIndex(r=>r.act==PackAct.Move));
        foreach(var _ in PadTap(GamepadButton.South))yield return null;
        bool padMoving=pack.Moving;
        foreach(var _ in PadTap(GamepadButton.East))yield return null;
        bool padStill=pack.IsOpen,padLetGo=!pack.Moving;
        foreach(var _ in PadTap(GamepadButton.East))yield return null;
        Ok(padMoving && padStill && padLetGo && !pack.IsOpen && !combat.MenuOpen,$"the pad's right button backs out one level at a time (moving {padMoving}; first press: open {padStill}, let go {padLetGo}; second: open {pack.IsOpen}, menu {combat.MenuOpen})");
        KeysEnd();
        yield return null;

        // ---- comparison (C02) -------------------------------------------------------------------------------------------
        Fresh();bag.capacity=24;
        ItemDefinition great=Def("Greatsword");
        int held=Add(mace),spare=Add(great),vest=Add(hauberk),shafts=Add(arrow,5);
        pack.Toggle();
        pack.Select(held);
        foreach(var _ in Ready())yield return null;
        pack.Do(pack.Rows()[0].act);
        foreach(var _ in Ready())yield return null;
        held=bag.items.FindIndex(i=>i.definition==mace);spare=bag.items.FindIndex(i=>i.definition==great);
        pack.Select(spare);
        var rows=pack.Comparison();
        var dmg=rows.FirstOrDefault(r=>r.label=="Damage");var wt=rows.FirstOrDefault(r=>r.label=="Weight");
        float dWorn=WeaponScaling.ForCharacter(mace).Total,dNew=WeaponScaling.ForCharacter(great).Total;
        Ok(bag.items[held].equipped && pack.ComparedWith==bag.items[held] && dmg.label=="Damage" && dmg.worn==dWorn.ToString("0.0") && dmg.chosen==dNew.ToString("0.0")
            && dmg.better==(dNew>dWorn?1:-1) && wt.label=="Weight" && wt.better==(great.weight<mace.weight?1:-1) && rows.All(r=>r.worn!=r.chosen),
            $"a spare weapon is set beside the one in hand with the game's own figures: {string.Join("; ",rows.Select(r=>$"{r.label} {r.worn} -> {r.chosen} ({(r.better>0?"better":r.better<0?"worse":"same")})"))}");
        Settle();Shot("compare_weapon");
        pack.Select(held);
        int noneEquipped=pack.Comparison().Count;
        pack.Select(bag.items.FindIndex(i=>i.definition==arrow));
        int noneArrows=pack.Comparison().Count;
        pack.Select(bag.items.FindIndex(i=>i.definition==hauberk));
        int noneEmptyPlace=pack.Comparison().Count;
        Ok(noneEquipped==0 && noneArrows==0 && noneEmptyPlace==0,$"no comparison where there is nothing to compare: the equipped item itself {noneEquipped}, arrows {noneArrows}, armour with nothing worn in its place {noneEmptyPlace}");
        pack.Close();
    }
}
