#if QA_SHIP_PROBE
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Super-prompt R51.4 (dungeon-qa): debug controls stay out of shipping gameplay. This file compiles ONLY into the scratch
// non-development player that SuperCheckPerf.BuildShip makes (scripting define QA_SHIP_PROBE, given to that one build and
// to nothing else), so no shipping build carries it. Started with
//   Dungeon.exe -superShip <folder> -perf x -smoke x -hudshot x -superperf x -destination kista -panels
// it lets the title and camp come up, then writes SuperShip.txt: whether this is a development build, whether any developer
// tool installed itself (developer console, skill panel, build perf and smoke harnesses, HUD shots, SuperPerf) although its
// command-line switch was given, whether the title screen admits test harnesses, whether the guild rank was waived by the
// destination switch, and the developer views' states. Prints "SHIP results N checks, M failures".
public sealed class SuperShipProbe : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        var args=Environment.GetCommandLineArgs();
        int at=Array.IndexOf(args,"-superShip");
        if(at<0 || at+1>=args.Length || Application.isEditor)return;
        var o=new GameObject("Super ship probe");DontDestroyOnLoad(o);
        o.AddComponent<SuperShipProbe>().folder=args[at+1];
    }
    string folder;int checks,fails;readonly List<string> lines=new();
    void Ok(bool ok,string what){checks++;if(!ok)fails++;lines.Add((ok?"SHIP ok   ":"SHIP FAIL ")+what);Debug.Log(lines[^1]);}
    static int Live(string type)
    {
        var t=typeof(SuperShipProbe).Assembly.GetType(type);
        return t==null?-1:FindObjectsByType(t,FindObjectsInactive.Include,FindObjectsSortMode.None).Length;
    }
    IEnumerator Start()
    {
        Directory.CreateDirectory(folder);
        yield return new WaitForSecondsRealtime(6);
        lines.Add($"SHIP scene {SceneManager.GetActiveScene().name}, build {Application.version}, Unity {Application.unityVersion}, args {string.Join(" ",Environment.GetCommandLineArgs().Skip(1))}");
        Ok(!Debug.isDebugBuild,$"the player is not a development build (Debug.isDebugBuild {Debug.isDebugBuild})");
        Ok(!DevConsole.Allowed && Live("DevConsole")==0,$"no developer console (Allowed {DevConsole.Allowed}, live {Live("DevConsole")})");
        Ok(!SkillDebugPanel.Allowed && Live("SkillDebugPanel")==0,$"no skill debug panel (Allowed {SkillDebugPanel.Allowed}, live {Live("SkillDebugPanel")})");
        foreach(var t in new[]{"BuildPerf","BuildSmoke","HudShotRuntime","SuperPerf"})
            Ok(Live(t)<=0,$"{t} did not install although its switch was given (live {Live(t)})");
        Ok(!TitleScreen.Harness(),$"the title screen admits no test harness from the command line (Harness {TitleScreen.Harness()})");
        Ok(!DestinationDefinition.IgnoreRank,$"the -destination switch did not waive the guild rank (IgnoreRank {DestinationDefinition.IgnoreRank})");
        var combat=FindObjectsByType<CombatController>(FindObjectsSortMode.None);
        Ok(combat.All(c=>!c.DebugView),$"no combat debug view on ({combat.Length} combat controllers)");
        var rm=RunManager.Instance;
        var hot=rm?typeof(RunManager).GetField("enableDebugHotkeys",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic):null;
        lines.Add($"SHIP data RunManager present {(bool)rm}, enableDebugHotkeys field {(hot!=null?hot.GetValue(rm):"n/a")} (the hotkeys also require Debug.isDebugBuild)");
        lines.Add($"SHIP results {checks} checks, {fails} failures");
        Debug.Log(lines[^1]);
        File.WriteAllLines(Path.Combine(folder,"SuperShip.txt"),lines);
        yield return new WaitForSecondsRealtime(.5f);
        Application.Quit(fails);
    }
}
#endif
