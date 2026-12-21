using System.Collections;
using System.Reflection;
using UnityEngine;

public sealed partial class UiShots
{
    IEnumerator HudStates()
    {
        yield return Load("CampScene");
        yield return Shot("camp_hud");
        yield return Load("DungeonScene");
        var run=RunManager.Instance;
        run.currentDay=1;
        run.SelectCaravanDecision(CaravanDecisionAction.StayOvernight);
        bool stayed=run.ExecuteSelectedCaravanDecision(out var reason);
        Line($"overnight {stayed}, day {run.currentDay}, {reason}");
        yield return WaitForCaption(true);
        yield return Shot("overnight");
        yield return new WaitForSecondsRealtime(1);
        if(GuildTravel.Active)yield return Shot("overnight_hold");
        yield return new WaitForSecondsRealtime(3.6f);
        run.SelectCaravanDecision(CaravanDecisionAction.ReturnToCamp);
        bool returned=run.ExecuteSelectedCaravanDecision(out reason);
        Line($"return {returned}, {reason}");
        yield return WaitForCaption(false);
        int arrivalDay=run.currentDay;
        yield return Shot("return");
        yield return new WaitForSecondsRealtime(.6f);
        if(GuildTravel.Active)yield return Shot("return_hold");
        MadeKeyboard();
        yield return Tap(UnityEngine.InputSystem.Key.Backspace);
        yield return null;
        if(GuildTravel.Active || !ExpeditionJournal.Open || run.currentDay!=arrivalDay)Debug.LogError("Skip failed");
        Line($"skip: caption {GuildTravel.Active}, journal {ExpeditionJournal.Open}, day unchanged {run.currentDay==arrivalDay}");
        UnityEngine.InputSystem.InputSystem.RemoveDevice(keys);keys=null;
        yield return Dungeon();
        yield return Shot("dungeon_hud");
    }
    IEnumerator WaitForCaption(bool overnight)
    {
        float deadline=Time.realtimeSinceStartup+12;
        while(!GuildTravel.Presented(overnight) && Time.realtimeSinceStartup<deadline)yield return null;
        Line($"caption visible {GuildTravel.Presented(overnight)}, journal {ExpeditionJournal.Open}");
    }
    IEnumerator TitleStates()
    {
        yield return new WaitForSecondsRealtime(2);
        yield return Shot("title_gate");
        var title=FindAnyObjectByType<TitleScreen>();
        if(!title){Debug.LogError("Title fixture has no live title screen");yield break;}
        const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
        const BindingFlags counters=BindingFlags.Static|BindingFlags.NonPublic;
        var confirmation=typeof(TitleScreen).GetField("confirming",fields);
        var saved=typeof(TitleScreen).GetField("save",fields);
        var recovered=typeof(SaveVault).GetField("<Recovered>k__BackingField",counters);
        var quarantined=typeof(SaveVault).GetField("<Quarantined>k__BackingField",counters);
        object oldConfirm=confirmation.GetValue(title),oldSave=saved.GetValue(title);
        object oldRecovered=recovered.GetValue(null),oldQuarantined=quarantined.GetValue(null);
        try
        {
            // Presentation fixtures only. Do not invoke NewGame or touch any save file.
            saved.SetValue(title,true);confirmation.SetValue(title,true);
            yield return null;yield return Shot("title_replace_confirmation");
            confirmation.SetValue(title,false);recovered.SetValue(null,1);quarantined.SetValue(null,0);
            yield return null;
            if(TitleScreen.SaveProblem=="")Debug.LogError("Recovered-save warning is missing");
            yield return Shot("title_recovered_save");
            recovered.SetValue(null,0);quarantined.SetValue(null,1);saved.SetValue(title,false);
            yield return null;
            if(TitleScreen.SaveProblem=="")Debug.LogError("Unreadable-save warning is missing");
            yield return Shot("title_unreadable_save");
        }
        finally
        {
            confirmation.SetValue(title,oldConfirm);saved.SetValue(title,oldSave);
            recovered.SetValue(null,oldRecovered);quarantined.SetValue(null,oldQuarantined);
        }
    }
}
