using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Super-prompt section 51B (dungeon-qa): a development Windows player with the SuperPerf harness, built into a scratch folder
// from a Unity copy (never the main project). The build gets its own product and company name for the length of the build, so
// it keeps its saves and settings apart from the person's game; both names and the frame-timing switch are put back after.
//   -executeMethod SuperCheckPerf.Build -superOut <folder>     prints "PERFBUILD results 1 checks, M failures"
// Run the result muted on monitor 2 only: Art\Super\screen2.ps1 -Exe <folder>\Dungeon.exe -Extra '-superperf','<out>','-superSeed','3','-superLabel','after'
public static class SuperCheckPerf
{
    static string Arg(string name,string fallback){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:fallback;}
    // R51.4: the same scratch identity, but a NON-development player, with the define QA_SHIP_PROBE for this build only so
    // SuperShipProbe is compiled in (and nowhere else).   -executeMethod SuperCheckPerf.BuildShip -superOut <folder>
    public static void BuildShip()=>Make(false);
    public static void Build()=>Make(true);
    static void Make(bool development)
    {
        string outDir=Arg("-superOut","");
        int fail=1;
        string company=PlayerSettings.companyName,product=PlayerSettings.productName;bool timing=PlayerSettings.enableFrameTimingStats;
        try
        {
            if(string.IsNullOrEmpty(outDir))throw new ArgumentException("-superOut <folder> is required");
            var full=Path.GetFullPath(outDir);
            var project=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            if(full.StartsWith(project,StringComparison.OrdinalIgnoreCase))throw new ArgumentException("the build must go outside the project folder");
            Directory.CreateDirectory(full);
            PlayerSettings.companyName="DungeonQA";PlayerSettings.productName="DungeonSuperPerf";PlayerSettings.enableFrameTimingStats=true;
            var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=Path.Combine(full,"Dungeon.exe"),target=BuildTarget.StandaloneWindows64,options=development?BuildOptions.Development:BuildOptions.None,extraScriptingDefines=development?null:new[]{"QA_SHIP_PROBE"}});
            var s=report.summary;
            Debug.Log($"PERFBUILD {(development?"development":"non-development (QA_SHIP_PROBE)")} {s.result}: {s.totalErrors} errors, {s.totalWarnings} warnings, {s.totalSize/1048576f:0} MB in {s.totalTime.TotalSeconds:0} s to {full}; scenes {string.Join(", ",scenes)}");
            fail=s.result==BuildResult.Succeeded?0:1;
        }
        catch(Exception e){Debug.LogException(e);}
        finally{PlayerSettings.companyName=company;PlayerSettings.productName=product;PlayerSettings.enableFrameTimingStats=timing;AssetDatabase.SaveAssets();}
        Debug.Log($"PERFBUILD results 1 checks, {fail} failures");
        EditorApplication.Exit(fail);
    }
}
