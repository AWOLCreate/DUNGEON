using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public sealed partial class UiShots
{
    IEnumerator GamePhases()
    {
        yield return Load("CampScene");
        MadeKeyboard();
        var skills=Me.GetComponent<SkillsPanel>();
        if(skills && skills.IsOpen)skills.Close();
        StartingArmory.Enabled=false;
        CharacterSkills.ChoosePreset(StartingPreset.Knight,Me.GetComponent<Inventory>(),out _);
        var run=RunManager.Instance;
        IEnumerator Arrive(string scene,string shot)
        {
            float until=Time.realtimeSinceStartup+35;
            while(SceneManager.GetActiveScene().name!=scene && Time.realtimeSinceStartup<until)yield return null;
            while(LoadingVeil.Showing && Time.realtimeSinceStartup<until)yield return null;
            yield return new WaitForSecondsRealtime(.35f);
            if(SceneManager.GetActiveScene().name!=scene)Debug.LogError("Travel failed "+scene);
            if(scene!="CampScene" && !LoadingVeil.ArrivalShowing)Debug.LogError("Arrival caption missing "+scene);
            Line($"arrived {scene}, cover {LoadingVeil.Showing}, caption {LoadingVeil.ArrivalShowing}, health {Me.GetComponent<Health>().CurrentHealth}");
            yield return Shot(shot);
        }
        run.GoToDungeon();
        Line($"camp to dungeon command cover {LoadingVeil.Busy}");
        yield return Shot("phase_dungeon_loading");
        yield return Arrive("DungeonScene","phase_dungeon");
        int day=run.currentDay;
        run.GoToGuild();
        if(LoadingVeil.Busy || SceneManager.GetActiveScene().name!="DungeonScene" || run.currentDay!=day)
            Debug.LogError("Invalid dungeon to guild travel changed state");
        Line("direct dungeon to guild refused");
        var deck=GameObject.Find("CaravanFloor");
        if(deck)Pose(deck.transform.position,0,0);
        run.SelectCaravanDecision(CaravanDecisionAction.ReturnToCamp);
        bool returned=run.ExecuteSelectedCaravanDecision(out var reason);
        if(!returned){Debug.LogError("Return refused "+reason);yield break;}
        yield return Arrive("CampScene","phase_camp_return");
        yield return new WaitForSecondsRealtime(4);
        if(ExpeditionJournal.Open)yield return Tap(Key.J);
        run.GoToGuild();
        yield return Shot("phase_guild_loading");
        yield return Arrive("GuildScene","phase_guild");
        yield return new WaitForSecondsRealtime(3);
        run.GoToCamp();
        yield return Shot("phase_camp_loading");
        yield return Arrive("CampScene","phase_camp");
        yield return Tap(Key.Backspace);
        if(LoadingVeil.ArrivalShowing)Debug.LogError("Arrival skip failed");
        Line($"arrival skip caption {LoadingVeil.ArrivalShowing}, cover {LoadingVeil.Showing}");
        GameSettings.ReducedMotion=true;
        run.currentDay=2;
        run.GoToGuild();
        yield return Arrive("GuildScene","phase_guild_reduced");
        yield return Tap(Key.Backspace);
        if(LoadingVeil.ArrivalShowing || LoadingVeil.Showing)Debug.LogError("Reduced transition skip failed");
        GameSettings.ReducedMotion=false;
        InputSystem.RemoveDevice(keys);keys=null;
    }
}
