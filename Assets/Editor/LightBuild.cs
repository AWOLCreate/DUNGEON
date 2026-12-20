using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Sections 24-25 (sp-lighting): a development Windows player for the lighting measurements (LightCost, LightPerf), built
// outside the project from a Unity copy (never the main project). For the length of the build it has its own company and
// product name, so its saves and settings live apart from the person's game; both are put back afterwards.
//   -executeMethod LightBuild.Build -lightOut <folder>     prints "LIGHTBUILD results 1 checks, M failures"
// Run it muted on monitor 2 only: Art\Super\screen2.ps1 -Exe <folder>\Dungeon.exe -Extra '-lightcost','<out>','-lightSeed','3'
public static class LightBuild
{
    static string Arg(string name,string fallback){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:fallback;}
    public static void Build()
    {
        string outDir=Arg("-lightOut","");
        int fail=1;
        string company=PlayerSettings.companyName,product=PlayerSettings.productName;bool timing=PlayerSettings.enableFrameTimingStats;
        try
        {
            if(string.IsNullOrEmpty(outDir))throw new ArgumentException("-lightOut <folder> is required");
            var full=Path.GetFullPath(outDir);
            var project=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            if(full.StartsWith(project,StringComparison.OrdinalIgnoreCase))throw new ArgumentException("the build must go outside the project folder");
            Directory.CreateDirectory(full);
            PlayerSettings.companyName="DungeonLight";PlayerSettings.productName="DungeonLightPerf";PlayerSettings.enableFrameTimingStats=true;
            var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=Path.Combine(full,"Dungeon.exe"),target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
            var s=report.summary;
            Debug.Log($"LIGHTBUILD {s.result}: {s.totalErrors} errors, {s.totalWarnings} warnings, {s.totalSize/1048576f:0} MB in {s.totalTime.TotalSeconds:0} s to {full}; scenes {string.Join(", ",scenes)}");
            fail=s.result==BuildResult.Succeeded?0:1;
        }
        catch(Exception e){Debug.LogException(e);}
        finally{PlayerSettings.companyName=company;PlayerSettings.productName=product;PlayerSettings.enableFrameTimingStats=timing;AssetDatabase.SaveAssets();}
        Debug.Log($"LIGHTBUILD results 1 checks, {fail} failures");
        EditorApplication.Exit(fail);
    }
}
