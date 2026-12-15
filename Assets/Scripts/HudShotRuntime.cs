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
        if(SceneManager.GetActiveScene().name!="DungeonScene")
        {
            SceneManager.LoadScene("DungeonScene");
            for(float end=Time.realtimeSinceStartup+40;Time.realtimeSinceStartup<end && (!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>());)yield return null;
            yield return new WaitForSecondsRealtime(5);
        }
        yield return Shot("HudDay");
        var who=DungeonParty.Local<PlayerAttack>();
        DayClock.SetHour(21.4f);DayClock.Rate=40;
        if(who)who.GetComponent<Health>().TakeDamage(35);
        yield return new WaitForSecondsRealtime(1.5f);
        DayClock.Rate=1;
        yield return Shot("HudDusk");
        Debug.Log("HUD shot done");
        Application.Quit();
    }
}
