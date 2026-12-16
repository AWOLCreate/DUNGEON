using UnityEditor;
using UnityEditor.Build.Reporting;
using System.IO;

// Phase X standalone development build. Writes beside the Phase X trackers so it never replaces another phase's build.
public static class PhaseXBuild
{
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
