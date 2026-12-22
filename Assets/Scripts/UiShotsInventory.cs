using System.Collections;
using System.Linq;
using UnityEngine;

// The scripted proofs of the overhauled surfaces (the pack first). Filled in as each surface lands.
//   -uiScript inventory : the same staircase pose as the baseline, the Knight kit, plus a stack of arrows and a spare mace
//   put in the sandbox pack so that every state has something real to show. Commands go through the panel's own entry
//   points (the ones a click or a key reaches); the pointer is staged where a person's would be.
public sealed partial class UiShots
{
    IEnumerator Scripted()
    {
        if(script=="pack2"){yield return PackStates();yield break;}
        if(script=="sheets"){yield return Sheets();yield break;}
        if(script=="phases"){yield return GamePhases();yield break;}
        if(script=="netHost" || script=="netGuest"){yield return NetworkRoute();yield break;}
        if(script=="hudperf"){yield return HudPerformance();yield break;}
        if(script=="combatperf"){yield return CombatPerformance();yield break;}
        if(script=="advanced"){yield return AdvancedStates();yield break;}
        if(script=="hud"){yield return HudStates();yield break;}
        if(script=="boss"){yield return BossBarStates();yield break;}
        if(script=="title"){yield return TitleStates();yield break;}
        if(script!="inventory"){Line("no script named "+script);yield break;}
        yield return new WaitForSecondsRealtime(4);
        yield return Dungeon();
        var me=Me;var bag=me.GetComponent<Inventory>();var pack=me.GetComponent<InventoryPanel>();var combat=me.GetComponent<CombatController>();
        var arrow=Resources.Load<ItemDefinition>("Loadout/Arrow");var mace=Resources.Load<ItemDefinition>("Loadout/Mace");
        if(arrow)bag.AddItem(arrow.Create(5));
        if(mace)bag.AddItem(mace.Create());
        Line($"pack: {string.Join(", ",bag.items.Select(i=>i.itemName+(i.quantity>1?" x"+i.quantity:"")+(i.equipped?" (equipped)":"")))}");
        Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
        yield return null;
        var lockWas=Cursor.lockState;bool shownWas=Cursor.visible;
        Line($"closed: cursor {Cursor.lockState} visible {Cursor.visible} menu {combat.MenuOpen} view {View()}");
        yield return Shot("pack_1_closed");

        pack.Toggle();
        yield return new WaitForSecondsRealtime(.05f);
        yield return Shot("pack_2_opening_50ms");
        yield return new WaitForSecondsRealtime(.8f);
        Line($"open: cursor {Cursor.lockState} visible {Cursor.visible} menu {combat.MenuOpen} view {View()}");
        yield return Shot("pack_3_open");

        int stack=bag.items.FindIndex(i=>i.definition==arrow),spare=bag.items.FindLastIndex(i=>i.definition==mace && !i.equipped);
        if(stack>=0)
        {
            pack.Select(stack);
            pack.Focus(1,pack.Rows().FindIndex(r=>r.act==PackAct.DropHalf));
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("pack_4_stack_drop_preview");
            // Hover only: nothing may change.
            int rev=bag.Revision;
            UiGuild.StagePointer(pack.Cell(0,Screen.width,Screen.height).center);
            yield return new WaitForSecondsRealtime(.5f);
            yield return Shot("pack_5_hover_slot");
            UiGuild.StagePointer(null);
            Line($"hover changed the pack: {bag.Revision!=rev}");
        }
        if(spare>=0)
        {
            pack.Select(spare);pack.Focus(0);
            pack.DragBegin(spare);
            UiGuild.StagePointer(pack.HandRect(GearSlot.OffHand).center+new Vector2(30,4));
            yield return new WaitForSecondsRealtime(.4f);
            Line($"dragging {bag.items[spare].itemName}: {pack.Dragging} view {View()}");
            yield return Shot("pack_6_dragging");
            UiGuild.StagePointer(null);
            pack.DragCancel();
        }
        if(stack>=0)
        {
            // A stack of arrows dragged onto the main hand: refused, with the reason, the selection kept.
            pack.Select(stack);pack.DragBegin(stack);
            int rev=bag.Revision;
            bool took=pack.DragOnHand(GearSlot.MainHand);
            yield return new WaitForSecondsRealtime(.12f);
            Line($"arrows onto the main hand: accepted {took}, pack changed {bag.Revision!=rev}, still chosen {pack.Chosen==bag.items[stack]}, said \"{pack.Notice}\" view {View()}");
            yield return Shot("pack_7_rejected");
            // The real drop from where the player stands (a stair): whatever the game answers is what is shown.
            pack.Focus(1,pack.Rows().FindIndex(r=>r.act==PackAct.DropHalf));
            int had=bag.items[stack].quantity;
            bool fell=pack.Do(PackAct.DropHalf);
            yield return new WaitForSecondsRealtime(.3f);
            Line($"drop half of {had} arrows on the stair: {(fell?"dropped":"refused")}, said \"{pack.Notice}\", load {bag.currentWeight:0.##}");
            yield return Shot("pack_8_drop_on_stair");
        }
        // Real pointer events through OnGUI: a click chooses, a press released elsewhere does nothing, a drag let go outside
        // every target does nothing, a click on an action does it once.
        if(spare>=0)
        {
            int W=Screen.width,H=Screen.height;
            spare=bag.items.FindLastIndex(i=>i.definition==mace && !i.equipped);
            pack.Select(0);pack.Focus(0);
            yield return Press(pack.Cell(spare,W,H).center,pack.Cell(spare,W,H).center);
            Line($"click on slot {spare}: selected {pack.Selected} ({(pack.Chosen!=null?pack.Chosen.itemName:"nothing")})");
            int rev=bag.Revision;int move=pack.Rows().FindIndex(r=>r.act==PackAct.Move);
            yield return new WaitForSecondsRealtime(.2f);
            yield return Press(pack.ActionRect(move).center,new Vector2(W*.5f,H*.5f));
            Line($"press on Move / merge released over the world: moving {pack.Moving}, pack changed {bag.Revision!=rev}");
            yield return Press(pack.Cell(spare,W,H).center,new Vector2(W*.5f,H*.6f),true);
            Line($"drag from slot {spare} released over the world: dragging {pack.Dragging}, pack changed {bag.Revision!=rev}, still chosen {pack.Chosen==bag.items[spare]}");
            yield return Press(pack.ActionRect(move).center,pack.ActionRect(move).center);
            Line($"click on Move / merge: moving {pack.Moving}, pack changed {bag.Revision!=rev}");
            yield return new WaitForSecondsRealtime(.2f);
            yield return Shot("pack_8b_moving");
            yield return Press(pack.Cell(0,W,H).center,pack.Cell(0,W,H).center);
            Line($"click on slot 0 while moving: moving {pack.Moving}, revision +{bag.Revision-rev}, the mace is now in slot {bag.items.FindIndex(i=>i.definition==mace && !i.equipped)}, chosen {(pack.Chosen!=null?pack.Chosen.itemName:"nothing")}");
        }
        pack.Close();
        yield return new WaitForSecondsRealtime(.05f);
        yield return Shot("pack_9_closing_50ms");
        int opened=0;
        for(int i=0;i<20;i++){pack.Toggle();if(pack.IsOpen)opened++;yield return null;pack.Toggle();yield return null;}
        yield return new WaitForSecondsRealtime(.5f);
        Line($"20 rapid open and close: opened {opened}, ends open {pack.IsOpen}, menu {combat.MenuOpen}, cursor {Cursor.lockState} visible {Cursor.visible} (before {lockWas} {shownWas})");
        Line($"closed again: view {View()}");
        yield return Shot("pack_10_closed_again");
    }
}
