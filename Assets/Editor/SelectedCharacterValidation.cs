using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SelectedCharacterValidation
{
    const string Folder = "Assets/CharacterValidation";
    const string Model = Folder + "/DUNGEON_SelectedCharacter.fbx";
    [Serializable] class Report
    {
        public bool avatarValid, avatarHuman;
        public int mappedBones, vertices, triangles, maxInfluences;
        public float height, maxWeightError;
        public List<string> tests = new List<string>();
        public string limitation = "Automated import and pose smoke tests; not final artistic deformation approval or gameplay integration.";
    }
    public static void Run()
    {
        try { Validate(); EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogException(e); File.WriteAllText("Art/UniversalBody/ChibiFresh/SelectedCharacter/UnityError.txt", e.ToString()); EditorApplication.Exit(1); }
    }
    public static void Capture()
    {
        var originalPipeline=UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline;
        var originalQualityPipeline=QualitySettings.renderPipeline;
        int exitCode=0;
        try
        {
            EditorSceneManager.OpenScene(Folder+"/CharacterValidation.unity");
            UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline=null;
            QualitySettings.renderPipeline=null;
            RenderSettings.ambientLight=Color.gray;
            var animator=UnityEngine.Object.FindFirstObjectByType<Animator>();
            foreach(var skin in animator.GetComponentsInChildren<SkinnedMeshRenderer>())
                skin.sharedMaterial=new Material(Shader.Find("Standard")){color=new Color(.65f,.7f,.73f)};
            var ground=GameObject.Find("Reference Ground");
            ground.GetComponent<Renderer>().sharedMaterial=new Material(Shader.Find("Standard")){color=new Color(.25f,.26f,.28f)};
            var camera=Camera.main;camera.orthographic=true;camera.orthographicSize=1.05f;
            camera.transform.position=new Vector3(2,1.5f,3);camera.transform.LookAt(new Vector3(0,.85f,0));
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.13f,.15f);
            var rt=new RenderTexture(800,1000,24);camera.targetTexture=rt;
            var handler=new HumanPoseHandler(animator.avatar,animator.transform);
            var rest=new HumanPose();handler.GetHumanPose(ref rest);
            foreach(string test in new[]{"Neutral","Arms","Legs","Fingers"})
            {
                var pose=rest;pose.muscles=(float[])rest.muscles.Clone();
                for(int i=0;i<pose.muscles.Length;i++)
                {
                    string n=HumanTrait.MuscleName[i];
                    if(test=="Arms" && n.Contains("Arm"))pose.muscles[i]=.35f;
                    if(test=="Legs" && (n.Contains("Leg")||n.Contains("Foot")))pose.muscles[i]=.35f;
                    if(test=="Fingers" && n.Contains("Stretched"))pose.muscles[i]=-.5f;
                }
                handler.SetHumanPose(ref pose);
                animator.transform.position=Vector3.zero;
                var skin=animator.GetComponentInChildren<SkinnedMeshRenderer>();
                var baked=new Mesh();skin.BakeMesh(baked);
                Debug.Log("POSE_BOUNDS "+test+" "+baked.bounds+" root "+animator.transform.localScale);
                var preview=new GameObject("BakedPosePreview");
                preview.AddComponent<MeshFilter>().sharedMesh=baked;
                preview.AddComponent<MeshRenderer>().sharedMaterial=skin.sharedMaterial;
                preview.transform.SetPositionAndRotation(skin.transform.position,skin.transform.rotation);
                skin.enabled=false;
                var target=preview.transform.TransformPoint(baked.bounds.center);
                camera.transform.position=target+new Vector3(2,.65f,3);camera.transform.LookAt(target);
                camera.Render();
                RenderTexture.active=rt;
                var image=new Texture2D(800,1000,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,800,1000),0,0);image.Apply();
                File.WriteAllBytes("Art/UniversalBody/ChibiFresh/SelectedCharacter/Unity"+test+".png",image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(image);
                UnityEngine.Object.DestroyImmediate(preview);skin.enabled=true;
            }
            handler.Dispose();
        }
        catch(Exception e){Debug.LogException(e);exitCode=1;}
        finally
        {
            UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline=originalPipeline;
            QualitySettings.renderPipeline=originalQualityPipeline;
        }
        EditorApplication.Exit(exitCode);
    }
    static void Validate()
    {
        AssetDatabase.ImportAsset(Model, ImportAssetOptions.ForceSynchronousImport);
        var importer = (ModelImporter)AssetImporter.GetAtPath(Model);
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.isReadable = true;
        importer.importAnimation = false;
        importer.optimizeGameObjects = false;
        importer.globalScale = .5f;
        importer.SaveAndReimport();
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
        var transforms = asset.GetComponentsInChildren<Transform>(true);
        var names = new HashSet<string>(transforms.Select(t => t.name));
        var human = new List<HumanBone>();
        foreach (string h in HumanTrait.BoneName)
        {
            string n = h.Replace(" ", "");
            foreach (var pair in new[] { ("Proximal", "1"), ("Intermediate", "2"), ("Distal", "3") }) n = n.Replace(pair.Item1, pair.Item2);
            if (names.Contains(n)) human.Add(new HumanBone { humanName=h, boneName=n, limit=new HumanLimit { useDefaultValues=true } });
        }
        var desc = new HumanDescription {
            human=human.ToArray(), skeleton=transforms.Select(t=>new SkeletonBone { name=t.name, position=t.localPosition, rotation=t.localRotation, scale=t.localScale }).ToArray(),
            upperArmTwist=.5f, lowerArmTwist=.5f, upperLegTwist=.5f, lowerLegTwist=.5f, armStretch=.05f, legStretch=.05f, feetSpacing=0
        };
        importer.animationType=ModelImporterAnimationType.Human;
        importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
        importer.humanDescription=desc;
        importer.SaveAndReimport();
        asset=AssetDatabase.LoadAssetAtPath<GameObject>(Model);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go=(GameObject)PrefabUtility.InstantiatePrefab(asset);
        go.name="DUNGEON_SelectedCharacter_Validation";
        var animator=go.GetComponent<Animator>();
        var report=new Report { avatarValid=animator.avatar && animator.avatar.isValid, avatarHuman=animator.avatar && animator.avatar.isHuman, mappedBones=human.Count };
        if (!report.avatarValid || !report.avatarHuman) throw new Exception("Unity Humanoid Avatar is invalid.");
        var skins=go.GetComponentsInChildren<SkinnedMeshRenderer>();
        var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat=new Material(shader);mat.color=new Color(.65f,.70f,.73f);
        AssetDatabase.CreateAsset(mat,Folder+"/CharacterClay.mat");
        foreach (var skin in skins)
        {
            skin.sharedMaterial=mat;skin.updateWhenOffscreen=true;
            var mesh=skin.sharedMesh;report.vertices+=mesh.vertexCount;report.triangles+=mesh.triangles.Length/3;
            report.maxInfluences=Math.Max(report.maxInfluences,mesh.GetBonesPerVertex().Max(x=>(int)x));
            foreach (var w in mesh.boneWeights) report.maxWeightError=Math.Max(report.maxWeightError,Math.Abs(1-w.weight0-w.weight1-w.weight2-w.weight3));
        }
        report.height=skins[0].bounds.size.y;
        var handler=new HumanPoseHandler(animator.avatar,go.transform);
        var rest=new HumanPose();handler.GetHumanPose(ref rest);
        var original=(float[])rest.muscles.Clone();
        foreach (string test in new[]{"Neutral","Arms","Legs","Fingers"})
        {
            var pose=rest;pose.muscles=(float[])original.Clone();
            for(int i=0;i<pose.muscles.Length;i++)
            {
                string n=HumanTrait.MuscleName[i];
                if(test=="Arms" && n.Contains("Arm")) pose.muscles[i]=.35f;
                if(test=="Legs" && (n.Contains("Leg") || n.Contains("Foot"))) pose.muscles[i]=.35f;
                if(test=="Fingers" && (n.Contains("Stretched") || n.Contains("Spread"))) pose.muscles[i]=-.5f;
            }
            handler.SetHumanPose(ref pose);
            foreach(var skin in skins)
            {
                var baked=new Mesh();skin.BakeMesh(baked);
                if(baked.vertices.Any(v=>float.IsNaN(v.x)||float.IsInfinity(v.x)||float.IsNaN(v.y)||float.IsInfinity(v.y)||float.IsNaN(v.z)||float.IsInfinity(v.z))) throw new Exception(test+" has invalid vertices");
                if(baked.bounds.size.magnitude>20) throw new Exception(test+" exploded bounds");
                UnityEngine.Object.DestroyImmediate(baked);
            }
            report.tests.Add(test+": finite skinned vertices and bounded mesh");
        }
        rest.muscles=original;handler.SetHumanPose(ref rest);handler.Dispose();
        PrefabUtility.SaveAsPrefabAsset(go,Folder+"/DUNGEON_SelectedCharacter.prefab");
        var ground=GameObject.CreatePrimitive(PrimitiveType.Plane);ground.name="Reference Ground";ground.transform.localScale=Vector3.one*.5f;
        var light=new GameObject("Key Light").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.5f;light.transform.rotation=Quaternion.Euler(40,-30,0);
        var camera=new GameObject("Preview Camera").AddComponent<Camera>();camera.transform.position=new Vector3(2,1.6f,3);camera.transform.LookAt(new Vector3(0,.9f,0));camera.tag="MainCamera";
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),Folder+"/CharacterValidation.unity");
        AssetDatabase.SaveAssets();
        File.WriteAllText("Art/UniversalBody/ChibiFresh/SelectedCharacter/UnityValidation.json",JsonUtility.ToJson(report,true));
        Debug.Log("SELECTED_CHARACTER_VALIDATION_PASS "+JsonUtility.ToJson(report));
    }
}
