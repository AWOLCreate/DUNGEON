using UnityEditor;
using UnityEditor.Build.Reporting;
using System.IO;

// Phase X standalone development build. Writes beside the Phase X trackers so it never replaces another phase's build.
public static class PhaseXBuild
{
    // RR-003: the release profile. No development flag (no watermark, developer keys and debug revive off, since every one of
    // them checks Debug.isDebugBuild), and the Burst debug folder that must not ship is removed. Product and company names
    // are left as they are until the person chooses them (a company rename moves the save folder: it needs a migration).
    public static void Release()
    {
        MonsterPoseBake.Run();
        var path=Path.GetFullPath(Directory.Exists("Art/PhaseX")?"Art/PhaseX/Release/Dungeon.exe":"../Art/PhaseX/Release/Dungeon.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/TitleScene.unity","Assets/Scenes/CampScene.unity","Assets/Scenes/DungeonScene.unity","Assets/Scenes/GuildScene.unity"},
            path,BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded){UnityEngine.Debug.LogError("X release build failed "+report.summary.result);UnityEditor.EditorApplication.Exit(1);return;}
        foreach(var dir in Directory.GetDirectories(Path.GetDirectoryName(path),"*_DoNotShip"))Directory.Delete(dir,true);
        UnityEngine.Debug.Log("X release build ok "+report.summary.totalSize+" at "+path);
        UnityEditor.EditorApplication.Exit(0);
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
