using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// UI overhaul (dungeon-ui-art-director): the capture build and the interface trials.
//   -executeMethod UiCheck.Build -uiOut <folder>   a development Windows player with the UiShots driver, built outside the
//       project from a Unity copy, under its own company and product name for the length of the build (so it keeps its own
//       saves and settings apart from the person's game). Prints "UIBUILD results 1 checks, M failures".
//   Run it muted on monitor 2 only: Art\Super\screen2.ps1 -Exe <folder>\Dungeon.exe -Extra '-uishots','<out>','-uiScript','baseline'
public static partial class UiCheck
{
    static string Arg(string name,string fallback){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:fallback;}
    public static void Build()
    {
        string outDir=Arg("-uiOut","");
        int fail=1;
        string company=PlayerSettings.companyName,product=PlayerSettings.productName;
        try
        {
            if(string.IsNullOrEmpty(outDir))throw new ArgumentException("-uiOut <folder> is required");
            var full=Path.GetFullPath(outDir);
            var project=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            if(full.StartsWith(project,StringComparison.OrdinalIgnoreCase))throw new ArgumentException("the build must go outside the project folder");
            Directory.CreateDirectory(full);
            PlayerSettings.companyName="DungeonUI";PlayerSettings.productName="DungeonUiShots";
            var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
            var mode=Environment.GetCommandLineArgs().Contains("-uiRelease")?BuildOptions.None:BuildOptions.Development;
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=Path.Combine(full,"Dungeon.exe"),target=BuildTarget.StandaloneWindows64,options=mode});
            var s=report.summary;
            Debug.Log($"UIBUILD {s.result}: {s.totalErrors} errors, {s.totalWarnings} warnings, {s.totalSize/1048576f:0} MB in {s.totalTime.TotalSeconds:0} s to {full}");
            fail=s.result==BuildResult.Succeeded?0:1;
        }
        catch(Exception e){Debug.LogException(e);}
        finally{PlayerSettings.companyName=company;PlayerSettings.productName=product;AssetDatabase.SaveAssets();}
        Debug.Log($"UIBUILD results 1 checks, {fail} failures");
        EditorApplication.Exit(fail);
    }
}
