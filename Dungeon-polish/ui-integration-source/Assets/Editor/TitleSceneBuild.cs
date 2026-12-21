using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// RR-002: writes Assets/Scenes/TitleScene.unity (a dark backdrop, the TitleScreen) and puts it first in the build list.
//   -executeMethod TitleSceneBuild.Run
public static class TitleSceneBuild
{
    public const string Path="Assets/Scenes/TitleScene.unity";
    public static void Run(){Ensure(true);if(Application.isBatchMode)EditorApplication.Exit(0);}
    // Writes the scene when it is missing (or always, when asked) and keeps it first in the build list.
    public static void Ensure(bool rewrite=false)
    {
        if(!rewrite && System.IO.File.Exists(Path) && EditorBuildSettings.scenes.Length>0 && EditorBuildSettings.scenes[0].path==Path)return;
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var cam=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));
        cam.tag="MainCamera";
        var c=cam.GetComponent<Camera>();c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.045f,.035f,.03f);
        new GameObject("Title",typeof(TitleScreen));
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=Color.black;
        EditorSceneManager.SaveScene(scene,Path);
        var list=EditorBuildSettings.scenes.Where(s=>s.path!=Path).Select(s=>new EditorBuildSettingsScene(s.path,s.enabled && !s.path.EndsWith("SampleScene.unity"))).ToList();
        list.Insert(0,new EditorBuildSettingsScene(Path,true));
        EditorBuildSettings.scenes=list.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("TITLE scene written; build list: "+string.Join(", ",EditorBuildSettings.scenes.Select(s=>System.IO.Path.GetFileNameWithoutExtension(s.path)+(s.enabled?"":" (off)"))));
    }
}
