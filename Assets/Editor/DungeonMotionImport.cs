using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Explicit offline rebuild only. Do not touch scene objects or graphics settings.
public static class DungeonMotionImport
{
    const string Folder = "Assets/CharacterValidation/";
    const string Model = Folder + "DungeonMotion.fbx";
    public static void Build()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(Model);
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.importAnimation = false;
        importer.importCameras = importer.importLights = false;
        importer.optimizeGameObjects = false;
        importer.meshCompression = ModelImporterMeshCompression.Off;
        importer.globalScale = .5f;
        importer.isReadable = true;
        importer.SaveAndReimport();
        var skeleton = AssetDatabase.LoadAssetAtPath<GameObject>(Model).GetComponentsInChildren<Transform>(true);
        var human = HumanTrait.BoneName.Select(h => new HumanBone {
            humanName=h, boneName=h.Replace(" ","").Replace("Proximal","1").Replace("Intermediate","2").Replace("Distal","3"),
            limit=new HumanLimit { useDefaultValues=true }
        }).Where(h => skeleton.Any(t=>t.name==h.boneName)).ToArray();
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.humanDescription = new HumanDescription {
            human=human, skeleton=skeleton.Select(t=>new SkeletonBone { name=t.name, position=t.localPosition, rotation=t.localRotation, scale=t.localScale }).ToArray(),
            upperArmTwist=.5f,lowerArmTwist=.5f,upperLegTwist=.5f,lowerLegTwist=.5f,armStretch=0,legStretch=0
        };
        importer.SaveAndReimport();
        var model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
        try
        {
            var anim = model.GetComponent<Animator>();
            if (!anim || !anim.isHuman || !anim.avatar.isValid || human.Length!=51) throw new Exception("Invalid character mapping: "+human.Length);
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Folder+"Animations/DUNGEON_Actions.controller");
            anim.applyRootMotion=false;
            anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            var skin=model.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Folder+"CharacterClay.mat");
            skin.updateWhenOffscreen=true;
            var mesh=skin.sharedMesh;
            float error=mesh.boneWeights.Max(w=>Mathf.Abs(1-w.weight0-w.weight1-w.weight2-w.weight3));
            int influences=mesh.GetBonesPerVertex().Max(v=>(int)v);
            if (!anim.runtimeAnimatorController || !skin.sharedMaterial || influences>4 || error>.0001f) throw new Exception("Bad skin or dependencies");
            Debug.Log($"MOTION Avatar: {human.Length} mapped, {mesh.vertexCount} vertices, {influences} weights, max error {error}");
            // Keeps the joints full: turns the helper bones each frame and lets the collarbones go with the arms.
            if(!skin.bones.Any(b=>b && b.name=="LeftElbowHelp")) throw new Exception("The body has no helper bones: this is not the converted model");
            model.AddComponent<JointFollow>();
            model.name="DungeonAnimatedCharacter";
            PrefabUtility.SaveAsPrefabAsset(model,"Assets/Resources/DungeonAnimatedCharacter.prefab",out bool ok);
            if(!ok) throw new Exception("Failed to save resource");
        }
        finally { UnityEngine.Object.DestroyImmediate(model); }
    }
}
