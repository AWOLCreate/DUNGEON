using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class RenderPipelineValidation
{
    public static void Run()
    {
        try
        {
            var pipeline=QualitySettings.renderPipeline ?? GraphicsSettings.defaultRenderPipeline;
            if(!(pipeline is UniversalRenderPipelineAsset))throw new Exception("Active pipeline is not URP");
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/CharacterValidation/CharacterClay.mat");
            if(!material || !material.shader || material.shader.name!="Universal Render Pipeline/Lit")
                throw new Exception("Character material does not use URP Lit");
            Debug.Log("PASS: Active pipeline "+pipeline.name+"; character shader "+material.shader.name);
            EditorApplication.Exit(0);
        }
        catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
