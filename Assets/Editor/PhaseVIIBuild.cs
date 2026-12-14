using UnityEditor;
using UnityEditor.Build.Reporting;
using System.IO;

public static class PhaseVIIBuild
{
    public static void Windows()=>Build("PhaseVII");
    public static void GuardBuild()=>Build("PhaseVIII");
    static void Build(string phase)
    {
        MonsterPoseBake.Run();
        var path=Path.GetFullPath("../Art/"+phase+"/Test/Dungeon.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/CampScene.unity","Assets/Scenes/DungeonScene.unity","Assets/Scenes/GuildScene.unity"},path,BuildTarget.StandaloneWindows64,BuildOptions.Development);
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception(report.summary.result.ToString());
    }
}
