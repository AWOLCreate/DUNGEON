using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Phase X milestone 34. Development builds only: "Dungeon.exe -smoke <folder>" plays the standalone build solo through
// the camp, the guild and a dungeon: each scene must load with a player, run without errors or exceptions at a
// playable frame rate, and its own systems must work (the guild mirror dresses the body; the dungeon has rooms, props
// and creatures). One photograph per scene and Smoke.txt ("SMOKE results N checks, M failures") go in the folder.
public sealed class BuildSmoke : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(!Debug.isDebugBuild || Application.isEditor)return;
        var args=Environment.GetCommandLineArgs();
        int at=Array.IndexOf(args,"-smoke");
        if(at<0 || at+1>=args.Length)return;
        var o=new GameObject("Build smoke");DontDestroyOnLoad(o);
        o.AddComponent<BuildSmoke>().folder=args[at+1];
    }
    string folder;
    int checks,fails,errors;
    readonly List<string> report=new();
    readonly List<string> errorLines=new();
    void OnEnable()=>Application.logMessageReceived+=Heard;
    void OnDisable()=>Application.logMessageReceived-=Heard;
    void Heard(string text,string stack,LogType type)
    {
        if(type!=LogType.Error && type!=LogType.Exception && type!=LogType.Assert)return;
        if(text.StartsWith("SMOKE"))return;
        errors++;if(errorLines.Count<20)errorLines.Add(type+": "+text.Split('\n')[0]);
    }
    void Ok(bool pass,string what)
    {
        checks++;if(!pass)fails++;
        string line=(pass?"SMOKE ok ":"SMOKE FAIL ")+what;
        report.Add(line);
        if(pass)Debug.Log(line);else Debug.LogWarning(line);
    }
    IEnumerator Shot(string name)
    {
        string path=Path.Combine(folder,name+".png");
        if(File.Exists(path))File.Delete(path);
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(path);
        for(float end=Time.realtimeSinceStartup+6;Time.realtimeSinceStartup<end && !File.Exists(path);)yield return null;
    }
    IEnumerator Visit(string scene)
    {
        if(SceneManager.GetActiveScene().name!=scene)SceneManager.LoadScene(scene);
        float limit=Time.realtimeSinceStartup+60;
        while((SceneManager.GetActiveScene().name!=scene || !DungeonParty.Local<PlayerAttack>()) && Time.realtimeSinceStartup<limit)yield return null;
        Ok(SceneManager.GetActiveScene().name==scene && DungeonParty.Local<PlayerAttack>(),scene+" loads with a player");
        int before=errors;
        yield return new WaitForSecondsRealtime(3);
        // Frame rate over five seconds of play.
        int frames=0;float start=Time.realtimeSinceStartup;
        while(Time.realtimeSinceStartup<start+5){frames++;yield return null;}
        float fps=frames/(Time.realtimeSinceStartup-start);
        Ok(fps>=20,$"{scene} runs at a playable rate ({fps:0} frames a second)");
        Ok(errors==before,$"{scene} runs without errors ({errors-before})");
        yield return Shot("Smoke"+scene);
    }
    IEnumerator Start()
    {
        Directory.CreateDirectory(folder);
        report.Add($"Build {Application.version}, Unity {Application.unityVersion}, {SystemInfo.graphicsDeviceName}, {Screen.width}x{Screen.height}");
        Ok(errors==0,$"start-up without errors ({errors})");
        yield return Visit("CampScene");
        yield return Visit("GuildScene");
        // The guild mirror dresses the real body in the build too.
        var me=DungeonParty.Local<PlayerAttack>();
        var worn=me?me.GetComponent<WornLook>():null;
        Ok(worn && AppearanceParts.Set,"the player wears looks (WornLook and the appearance model are in the build)");
        if(worn)
        {
            Appearance.Preview(new Appearance.Look{hair="Hair_Topknot",face="Face_Brows",cloak="Cloak_Short",hairColour=3,dye=2});
            yield return null;yield return null;
            Ok(worn.Worn.Count==3,$"a look shows on the body ({worn.Worn.Count} pieces)");
            // The wearer's own camera never draws the look: photograph it in the mirror.
            var mirror=AppearanceMirror.Live;
            // A player still settling after the scene load (landing, a swing, a menu closing) cannot open a menu that frame:
            // try for three seconds, and say why if it never opens.
            bool opened=false;
            for(float until=Time.realtimeSinceStartup+3;mirror && !(opened=mirror.Open()) && Time.realtimeSinceStartup<until;)yield return null;
            var cc=me?me.GetComponent<CombatController>():null;
            Ok(opened,"the guild mirror opens"+(opened?"":$" (mirror {(mirror?"present":"missing")}, menu open {cc && cc.MenuOpen}, phase {(cc?cc.Phase.ToString():"none")})"));
            if(mirror && mirror.IsOpen)
            {
                mirror.Choose(new Appearance.Look{hair="Hair_Topknot",face="Face_Brows",cloak="Cloak_Short",hairColour=3,dye=2});
                mirror.Zoom=.2f;mirror.Turn=150;
                yield return new WaitForSecondsRealtime(.5f);
                var rt=mirror.Preview.targetTexture;mirror.Preview.Render();
                var prev=RenderTexture.active;RenderTexture.active=rt;
                var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();
                RenderTexture.active=prev;
                File.WriteAllBytes(Path.Combine(folder,"SmokeGuildLook.png"),t.EncodeToPNG());
                mirror.Cancel();
            }
            Appearance.EndPreview();
        }
        yield return Visit("DungeonScene");
        var w=KistaWorld.Live;
        Ok(w && w.Rooms.Length>3,$"the dungeon is generated ({(w?w.Rooms.Length:0)} rooms)");
        Ok(Breakable.All.Count>0,$"breakable props are placed ({Breakable.All.Count})");
        Ok(FindObjectsByType<MonsterBrain>().Length>0 || FindObjectsByType<HuntSpawner>().Length>0,"the dungeon has creatures or dens");
        report.Add($"Errors heard: {errors}");report.AddRange(errorLines);
        report.Add($"SMOKE results {checks} checks, {fails} failures");
        File.WriteAllLines(Path.Combine(folder,"Smoke.txt"),report);
        Debug.Log($"SMOKE results {checks} checks, {fails} failures");
        Application.Quit(fails>0?1:0);
    }
}
