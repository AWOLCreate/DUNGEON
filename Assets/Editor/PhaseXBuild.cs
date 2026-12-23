using UnityEditor;
using UnityEditor.Build.Reporting;
using System.IO;

// Phase X standalone development build. Writes beside the Phase X trackers so it never replaces another phase's build.
public static class PhaseXBuild
{
    // RR-003: the release profile. No development flag (no watermark, developer keys and debug revive off, since every one of
    // them checks Debug.isDebugBuild), and the Burst debug folder that must not ship is removed. It carries the names the
    // person chose (2026-12-16): DUNGEON by Xero Studios, version 0.1.0 (shown as V0.1.0). Those names move the save folder
    // and the settings key; SaveMigration copies the old ones over on the first launch. Development builds keep the old
    // names for now, so every worker's save-safety script still guards the folder they write.
    public const string Product="DUNGEON",Company="Xero Studios",Version="0.1.0";
    public static void Release()
    {
        string product=PlayerSettings.productName,company=PlayerSettings.companyName,version=PlayerSettings.bundleVersion;
        PlayerSettings.productName=Product;PlayerSettings.companyName=Company;PlayerSettings.bundleVersion=Version;
        bool ok=false;
        try{ok=ReleaseBuild();}
        finally{PlayerSettings.productName=product;PlayerSettings.companyName=company;PlayerSettings.bundleVersion=version;AssetDatabase.SaveAssets();}
        UnityEditor.EditorApplication.Exit(ok?0:1);
    }
    // The person's own test build: the release with the cheat menu in it (Cheats.cs) and a name of its own, so that its saves and
    // settings are not the real ones. The switch is given to this build alone; nothing of it stays in the project.
    public const string CheatProduct="DUNGEON Cheats";
    public static void Cheats()
    {
        string product=PlayerSettings.productName,company=PlayerSettings.companyName,version=PlayerSettings.bundleVersion;
        PlayerSettings.productName=CheatProduct;PlayerSettings.companyName=Company;PlayerSettings.bundleVersion=Version;
        bool ok=false;
        try
        {
            MonsterPoseBake.Run();
            var path=Path.GetFullPath("Art/PhaseX/Cheats/Dungeon Cheats.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/TitleScene.unity","Assets/Scenes/CampScene.unity","Assets/Scenes/DungeonScene.unity","Assets/Scenes/GuildScene.unity"},
                locationPathName=path,target=BuildTarget.StandaloneWindows64,targetGroup=BuildTargetGroup.Standalone,options=BuildOptions.None,extraScriptingDefines=new[]{"DUNGEON_CHEATS"}});
            ok=report.summary.result==BuildResult.Succeeded;
            if(ok)foreach(var dir in Directory.GetDirectories(Path.GetDirectoryName(path),"*_DoNotShip"))Directory.Delete(dir,true);
            UnityEngine.Debug.Log((ok?"X cheats build ok ":"X cheats build failed ")+report.summary.totalSize+" at "+path);
        }
        finally{PlayerSettings.productName=product;PlayerSettings.companyName=company;PlayerSettings.bundleVersion=version;AssetDatabase.SaveAssets();}
        UnityEditor.EditorApplication.Exit(ok?0:1);
    }
    static bool ReleaseBuild()
    {
        MonsterPoseBake.Run();
        var path=Path.GetFullPath(Directory.Exists("Art/PhaseX")?"Art/PhaseX/Release/Dungeon.exe":"../Art/PhaseX/Release/Dungeon.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/TitleScene.unity","Assets/Scenes/CampScene.unity","Assets/Scenes/DungeonScene.unity","Assets/Scenes/GuildScene.unity"},
            path,BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded){UnityEngine.Debug.LogError("X release build failed "+report.summary.result);return false;}
        foreach(var dir in Directory.GetDirectories(Path.GetDirectoryName(path),"*_DoNotShip"))Directory.Delete(dir,true);
        UnityEngine.Debug.Log("X release build ok "+report.summary.totalSize+" at "+path);
        return true;
    }
    public static void Windows()
    {
        MonsterPoseBake.Run();
        // A worktree carries its own Art folder: build there, so parallel workers never overwrite each other's build.
        var path=Path.GetFullPath(Directory.Exists("Art/PhaseX")?"Art/PhaseX/Test/Dungeon.exe":"../Art/PhaseX/Test/Dungeon.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/TitleScene.unity","Assets/Scenes/CampScene.unity","Assets/Scenes/DungeonScene.unity","Assets/Scenes/GuildScene.unity"},
            path,BuildTarget.StandaloneWindows64,BuildOptions.Development);
        if(report.summary.result!=BuildResult.Succeeded){UnityEngine.Debug.LogError("X build failed "+report.summary.result);UnityEditor.EditorApplication.Exit(1);return;}
        UnityEngine.Debug.Log("X build ok "+report.summary.totalSize);
        UnityEditor.EditorApplication.Exit(0);
    }
}
