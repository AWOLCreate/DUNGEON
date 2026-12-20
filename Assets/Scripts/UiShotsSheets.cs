using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class UiShots
{
    IEnumerator Sheets()
    {
        yield return new WaitForSecondsRealtime(2);
        MadeKeyboard();
        var settings=SettingsMenu.Live;
        settings.Show(true);
        for(int i=0;i<4;i++)
        {
            settings.Page=i;
            yield return Shot("settings_"+i);
        }
        float originalScale=GameSettings.Scale;
        GameSettings.Scale=1.6f;
        yield return null;
        yield return Shot("settings_large");
        GameSettings.Scale=originalScale;
        settings.Show(false);
        yield return Load("CampScene");
        var skills=Me.GetComponent<SkillsPanel>();
        if(skills && skills.IsOpen)skills.Close();
        CharacterSkills.UseStore(CharacterSkills.SandboxKey);
        CharacterSkills.ResetCharacter();
        StartingArmory.Enabled=true;
        StartingArmory.Begin();
        if(skills && skills.OpenAt(0))
        {
            yield return null;
            yield return Shot("kits");
            CharacterSkills.ChoosePreset(StartingPreset.Knight,Me.GetComponent<Inventory>(),out _);
            yield return Shot("armory");
            skills.Close();
        }
        if(AppearanceMirror.Live && AppearanceMirror.Live.Open())
        {
            yield return null;
            yield return Shot("mirror");
            AppearanceMirror.Live.Cancel();
        }
        yield return Tap(Key.F2);
        if(DungeonParty.Menu)
        {
            yield return Shot("party");
            yield return Tap(Key.F2);
        }
        if(ExpeditionTable.Current)
        {
            ExpeditionTable.Current.Open();
            yield return null;
            if(ExpeditionTable.Reading)yield return Shot("table");
            Me.GetComponent<InventoryPanel>().Close();
        }
        yield return Dungeon();
        skills=Me.GetComponent<SkillsPanel>();
        for(int i=0;i<3;i++)
        {
            if(skills && skills.OpenAt(i))yield return Shot("skills_"+i);
            else Debug.LogError("Skills page unavailable "+i);
        }
        if(skills)skills.Close();
        if(ThiefPanel.Live)
        {
            ThiefPanel.Live.Toggle();
            if(ThiefPanel.Live.Open)yield return Shot("talents");
            ThiefPanel.Live.Close();
        }
        for(int i=0;i<6;i++)
        {
            ExpeditionJournal.Show(i);
            if(ExpeditionJournal.Open)yield return Shot("journal_"+i);
            else Debug.LogError("Journal unavailable "+i);
        }
        if(ExpeditionJournal.Open)yield return Tap(Key.J);
        yield return Load("GuildScene");
        if(ExpeditionJournal.Open)yield return Tap(Key.J);
        T Get<T>() where T:Component=>Me.TryGetComponent<T>(out var t)?t:Me.gameObject.AddComponent<T>();
        var board=Get<ContractPanel>();
        var forge=Get<ForgePanel>();
        var shop=Get<GearShopPanel>();
        IEnumerator Station(string file,System.Func<bool> show,System.Action close)
        {
            if(!show()){Debug.LogError("Station unavailable "+file);yield break;}
            yield return null;
            yield return Shot(file);
            close();
            yield return null;
        }
        yield return Station("board",board.Open,board.Close);
        yield return Station("forge",forge.Open,forge.Close);
        yield return Station("shop",shop.Open,shop.Close);
        skills=Get<SkillsPanel>();
        yield return Station("spellwright",skills.OpenAtMerchant,skills.Close);
        yield return Dungeon();
        var life=Me.GetComponent<Health>();
        life.Invulnerable=false;
        life.TakeDamage(99999);
        float deadline=Time.realtimeSinceStartup+6;
        while(!DeathScreen.Showing && Time.realtimeSinceStartup<deadline)yield return null;
        if(!DeathScreen.Showing)Debug.LogError("Death screen did not open");
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Shot("death");
        InputSystem.RemoveDevice(keys);keys=null;
    }
}
