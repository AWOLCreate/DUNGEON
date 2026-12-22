using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// Development builds only: "Dungeon.exe -hudshot <folder>" photographs the screen, HUD included, at camp and in the
// dungeon (by day, and at dusk with a wounded player), then quits. OnGUI is not drawn in the editor's batch mode,
// so this is how the HUD is reviewed by eye.
public sealed class HudShotRuntime:MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(!Debug.isDebugBuild || Application.isEditor)return;
        var args=Environment.GetCommandLineArgs();
        int at=Array.IndexOf(args,"-hudshot");
        if(at<0 || at+1>=args.Length)return;
        var o=new GameObject("HUD shot");
        DontDestroyOnLoad(o);
        o.AddComponent<HudShotRuntime>().folder=args[at+1];
    }
    string folder;
    IEnumerator Shot(string name)
    {
        string path=Path.Combine(folder,name+".png");
        if(File.Exists(path))File.Delete(path);
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(path);
        for(float end=Time.realtimeSinceStartup+6;Time.realtimeSinceStartup<end && !File.Exists(path);)yield return null;
        Debug.Log("HUD shot "+name+" "+(File.Exists(path)?"saved":"missing"));
    }
    IEnumerator Start()
    {
        Directory.CreateDirectory(folder);
        yield return new WaitForSecondsRealtime(6);
        yield return Shot("Hud"+SceneManager.GetActiveScene().name);
        // "-panels" also photographs the menus at camp (spec 183: one look across the interface).
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-panels")>=0 && DungeonParty.Local<PlayerAttack>() is PlayerAttack me)
        {
            var skills=me.GetComponent<SkillsPanel>();
            for(int page=0;skills && page<2;page++)
            {
                skills.OpenAt(page);yield return new WaitForSecondsRealtime(.6f);
                yield return Shot("Panel"+(page==0?"Skills":"Character"));
                skills.Close();yield return new WaitForSecondsRealtime(.3f);
            }
            if(me.GetComponent<InventoryPanel>() is InventoryPanel bag)
            {
                bag.Toggle();yield return new WaitForSecondsRealtime(.6f);
                yield return Shot("PanelInventory");
                bag.Close();yield return new WaitForSecondsRealtime(.3f);
            }
            if(FindAnyObjectByType<SettingsMenu>() is SettingsMenu settings)
            {
                settings.Show(true);yield return new WaitForSecondsRealtime(.6f);
                yield return Shot("PanelSettings");
                settings.Show(false);yield return new WaitForSecondsRealtime(.3f);
            }
        }
        if(SceneManager.GetActiveScene().name!="DungeonScene")
        {
            SceneManager.LoadScene("DungeonScene");
            for(float end=Time.realtimeSinceStartup+40;Time.realtimeSinceStartup<end && (!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>());)yield return null;
            yield return new WaitForSecondsRealtime(5);
        }
        var who=DungeonParty.Local<PlayerAttack>();
        // "-deathshot": only the death screen, in the window as a player sees it (the lettering is drawn otherwise in a trial).
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-deathshot")>=0 && who)
        {
            CharacterSkills.UseStore(CharacterSkills.SandboxKey);CharacterSkills.ResetCharacter();StartingArmory.Enabled=false;
            var pack=who.GetComponent<Inventory>();
            CharacterSkills.ChoosePreset(StartingPreset.Knight,pack,out _);
            pack.items.Add(new LootItemData("Gold idol",310,1));pack.items.Add(new LootItemData("Hound pelt",22,1){quantity=5});pack.gold=42;pack.Refresh();
            yield return new WaitForSecondsRealtime(1);
            who.GetComponent<Health>().Invulnerable=false;who.GetComponent<Health>().TakeDamage(99999);
            yield return new WaitForSecondsRealtime(3);
            yield return Shot("Death");
            DeathScreen.Confirm();
            yield return new WaitForSecondsRealtime(12);
            yield return Shot("DeathCamp");
            CharacterSkills.ResetCharacter();
            Debug.Log("HUD shot done");Application.Quit();yield break;
        }
        yield return Shot("HudDay");
        DayClock.SetHour(21.4f);DayClock.Rate=40;
        if(who)who.GetComponent<Health>().TakeDamage(35);
        yield return new WaitForSecondsRealtime(1.5f);
        DayClock.Rate=1;
        yield return Shot("HudDusk");
        // An armed character in a fight, on the test character so the real one is untouched.
        if(who)
        {
            CharacterSkills.UseStore(CharacterSkills.SandboxKey);
            CharacterSkills.ResetCharacter();
            DayClock.SetHour(13);
            StartingArmory.Enabled=false; // the screenshots show the Knight kit
            CharacterSkills.ChoosePreset(StartingPreset.Knight,who.GetComponent<Inventory>(),out _);
            foreach(string id in new[]{"arcane_bolt","healing_light","whirlwind"})CharacterSkills.Learn(id,out _);
            var kind=Resources.Load<MonsterDefinition>("Hunt/Scavenger");
            if(kind && kind.prefab)
            {
                var at=who.transform.position+who.transform.forward*3.2f;
                if(UnityEngine.AI.NavMesh.SamplePosition(at,out var ground,4,UnityEngine.AI.NavMesh.AllAreas))at=ground.position;
                var foe=Instantiate(kind.prefab,at,Quaternion.LookRotation(-who.transform.forward));
                yield return new WaitForSecondsRealtime(.6f);
                if(foe && foe.GetComponent<Health>())foe.GetComponent<Health>().TakeDamage(12);
            }
            who.GetComponent<CombatController>().SpendStamina(45);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot("HudCombat");
            CharacterSkills.ResetCharacter();
        }
        Debug.Log("HUD shot done");
        Application.Quit();
    }
}
