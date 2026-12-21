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
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<InventoryPanel>(),90f))yield return null;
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
        Ok(GameKeys.Blocked && Time.timeScale==0,"with the Escape menu open every other key is ignored and the game is paused");
        float t0=Time.time;foreach(var _ in Wait(.3f))yield return null;
        Ok(Mathf.Approximately(Time.time,t0),"no game time passes behind it");
        settings.Show(false);
        Ok(GameKeys.Blocked,"the Escape that closes it reaches nothing else that frame");
        yield return null;
        Ok(!settings.Open && !combat.MenuOpen && !GameKeys.Blocked && Time.timeScale==1,"settings close cleanly, keys answer again and the game runs");
        // Every key the game reads goes through GameKeys (the settings menu itself reads Escape directly).
        var raw=new List<string>();
        foreach(var path in System.IO.Directory.GetFiles("Assets/Scripts","*.cs"))
        {
            var name=System.IO.Path.GetFileName(path);if(name is "GameKeys.cs" or "GameSettings.cs")continue;
            var text=System.IO.File.ReadAllText(path);
            if(System.Text.RegularExpressions.Regex.IsMatch(text,@"Input\.Get(Key|MouseButton|Button)(Down|Up)?\(|\.wasPressedThisFrame|\.wasReleasedThisFrame|\.isPressed\b"))raw.Add(name);
        }
        Ok(raw.Count==0,$"no script reads a key around the Escape menu ({string.Join(", ",raw)})");
        pack.Toggle();yield return null;
        Ok(pack.IsOpen && combat.MenuOpen,"the pack opens on its own key");
        settings.Show(false);pack.Close();yield return null;
        Ok(!pack.IsOpen && !combat.MenuOpen,"and closes");
        Ok(GameSettings.AntiAliasing[GameSettings.AA]>=4 || PlayerPrefs.HasKey(GameSettings.StorageKey+".AA"),$"anti-aliasing defaults to MSAA 4x ({GameSettings.AntiAliasing[GameSettings.AA]}x)");
        Ok(Mathf.Approximately(GameSettings.RenderScale,1) || PlayerPrefs.HasKey(GameSettings.StorageKey+".RenderScale"),"render scale defaults to 100%");
    }
}
