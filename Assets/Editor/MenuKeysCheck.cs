using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Playtest fix: one menu at a time. The pack used to draw under any other menu (settings on Escape among them),
// because it drew whenever CombatController.MenuOpen was set.
//   -executeMethod MenuKeysCheck.Run   prints "MENUS results N checks, M failures"
[InitializeOnLoad]
public static class MenuKeysCheck
{
    const string Key="Dungeon.MenuKeysCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static MenuKeysCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("MENUS FAIL "+what);}else Debug.Log("MENUS ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);errors++;}
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"MENUS results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static IEnumerator<object> Play()
    {
        for(int i=0;i<600 && !DungeonParty.Local<InventoryPanel>();i++)yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        var pack=DungeonParty.Local<InventoryPanel>();var combat=DungeonParty.Local<CombatController>();var settings=SettingsMenu.Live;
        Ok(pack && combat && settings,"the player has a pack, and the settings menu is there");
        if(!pack || !settings)yield break;
        settings.Show(true);yield return null;
        Ok(settings.Open && combat.MenuOpen && !pack.IsOpen,"settings open: the menu is held, and the pack is not open under it");
        pack.Toggle();yield return null;
        Ok(settings.Open && !pack.IsOpen,"the pack key does nothing while settings are open");
        pack.Close();yield return null;
        Ok(settings.Open && combat.MenuOpen,"closing the pack (as Escape does) leaves settings open");
        settings.Show(false);yield return null;
        Ok(!settings.Open && !combat.MenuOpen,"settings close cleanly");
        pack.Toggle();yield return null;
        Ok(pack.IsOpen && combat.MenuOpen,"the pack opens on its own key");
        settings.Show(false);pack.Close();yield return null;
        Ok(!pack.IsOpen && !combat.MenuOpen,"and closes");
        Ok(GameSettings.AntiAliasing[GameSettings.AA]>=4 || PlayerPrefs.HasKey(GameSettings.StorageKey+".AA"),$"anti-aliasing defaults to MSAA 4x ({GameSettings.AntiAliasing[GameSettings.AA]}x)");
        Ok(Mathf.Approximately(GameSettings.RenderScale,1) || PlayerPrefs.HasKey(GameSettings.StorageKey+".RenderScale"),"render scale defaults to 100%");
    }
}
