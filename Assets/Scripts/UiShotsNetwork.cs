using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed partial class UiShots
{
    IEnumerator NetworkRoute()
    {
        yield return Load("CampScene");
        StartingArmory.Enabled=false;
        CharacterSkills.ChoosePreset(StartingPreset.Knight,Me.GetComponent<Inventory>(),out _);
        var skills=Me.GetComponent<SkillsPanel>();if(skills && skills.IsOpen)skills.Close();
        var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var type=typeof(DungeonParty);
        var party=(DungeonParty)type.GetField("live",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
        bool host=script=="netHost";
        int expected=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-uiFour")>=0?3:1;
        type.GetMethod(host?"StartHost":"Join",flags).Invoke(party,null);
        float end=Time.realtimeSinceStartup+90;
        bool departed=false,sawDungeon=false,sawCamp=false,sawGuild=false;
        string previous="";
        while(Time.realtimeSinceStartup<end)
        {
            string scene=SceneManager.GetActiveScene().name;
            if(scene!=previous)
            {
                previous=scene;
                Line($"network {(host?"host":"guest")} scene {scene}");
                yield return Shot("network_"+scene);
            }
            if(scene=="CampScene" && !departed)
            {
                type.GetField("ready",flags).SetValue(party,true);
                var peers=(System.Collections.ICollection)type.GetField("peers",flags).GetValue(party);
                if(host && peers.Count>=expected && DungeonParty.CanDepart())
                {departed=true;RunManager.Instance.GoToDungeon();}
            }
            if(scene=="DungeonScene")
            {
                departed=true;sawDungeon=true;
                if(host && !LoadingVeil.Showing && Time.realtimeSinceStartup>end-70)
                    RunManager.Instance.GoToCamp();
            }
            if(sawDungeon && scene=="CampScene")
            {
                sawCamp=true;
                if(host && !LoadingVeil.Showing)RunManager.Instance.GoToGuild();
            }
            if(scene=="GuildScene"){sawGuild=true;break;}
            yield return null;
        }
        if(!sawDungeon || !sawCamp || !sawGuild)Debug.LogError($"Network route incomplete dungeon {sawDungeon} camp {sawCamp} guild {sawGuild}");
        Line($"network result dungeon {sawDungeon} camp {sawCamp} guild {sawGuild}");
        // Give the peer time to receive the last scene before the host closes.
        yield return new WaitForSecondsRealtime(host?8:1);
    }
}
