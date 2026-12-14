using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class RestoreProjectRendering
{
    static RestoreProjectRendering()
    {
        EditorApplication.delayCall+=Restore;
        EditorApplication.playModeStateChanged+=state=>
        {
            if(state==PlayModeStateChange.ExitingEditMode)Restore();
        };
    }
    [MenuItem("Tools/DUNGEON/Restore Project Rendering")]
    public static void Restore()
    {
        var pc=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        if(!pc)return;
        bool changed=false;
        if(!GraphicsSettings.defaultRenderPipeline){GraphicsSettings.defaultRenderPipeline=pc;changed=true;}
        if(QualitySettings.names[QualitySettings.GetQualityLevel()]=="PC" && !QualitySettings.renderPipeline)
        {QualitySettings.renderPipeline=pc;changed=true;}
        if(changed)
        {
            AssetDatabase.SaveAssets();
            Debug.Log("DUNGEON: restored URP rendering settings after the preview override.");
        }
    }
}
