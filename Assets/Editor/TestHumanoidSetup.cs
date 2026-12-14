using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class TestHumanoidSetup
{
    private const string ModelPath = "Assets/TestHumanoid/Hitem3d_TestRig.fbx";
    private const string PlayerPrefabSourcePath = "Assets/Prefabs/PlayerCapsule.prefab";
    private const string PlayerHumanoidPrefabPath = "Assets/Prefabs/PlayerHumanoid.prefab";
    private const string PreviewPrefabPath = "Assets/Prefabs/HumanoidRigPreview.prefab";
    private const float VisualFloorClearance = 0.18f;
    private static readonly string[] ScenePaths =
    {
        "Assets/Scenes/CampScene.unity",
        "Assets/Scenes/DungeonScene.unity",
        "Assets/Scenes/GuildScene.unity",
    };

    [MenuItem("Tools/Test Humanoid/Generate Setup")]
    [MenuItem("Tools/Test Humanoid/Generate Setup (Original Mesh)")]
    public static void GenerateSetup()
    {
        ConfigureModelImporter();

        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (modelAsset == null)
        {
            throw new FileNotFoundException($"Unable to load model at {ModelPath}");
        }

        CreatePlayerHumanoidPrefab(modelAsset);
        CreatePreviewPrefab(modelAsset);
        UpdateMainScenes();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"Generated humanoid setup using {ModelPath}");
    }

    public static void RunFromCommandLine()
    {
        try
        {
            GenerateSetup();
        }
        catch (System.Exception exception)
        {
            Debug.LogException(exception);
            EditorApplication.Exit(1);
            return;
        }

        EditorApplication.Exit(0);
    }

    private static void ConfigureModelImporter()
    {
        ModelImporter importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
        if (importer == null)
        {
            throw new FileNotFoundException($"Unable to access importer for {ModelPath}");
        }

        bool changed = false;

        if (importer.animationType != ModelImporterAnimationType.Generic)
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            changed = true;
        }

        if (importer.avatarSetup != ModelImporterAvatarSetup.NoAvatar)
        {
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            changed = true;
        }

        if (importer.importAnimation)
        {
            importer.importAnimation = false;
            changed = true;
        }

        if (importer.optimizeGameObjects)
        {
            importer.optimizeGameObjects = false;
            changed = true;
        }

        if (!importer.bakeAxisConversion)
        {
            importer.bakeAxisConversion = true;
            changed = true;
        }

        if (changed)
        {
            importer.SaveAndReimport();
        }
    }

    private static void CreatePlayerHumanoidPrefab(GameObject modelAsset)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabSourcePath);

        try
        {
            root.name = "PlayerHumanoid";

            Transform capsule = root.transform.Find("Capsule");
            if (capsule != null)
            {
                MeshRenderer capsuleRenderer = capsule.GetComponent<MeshRenderer>();
                if (capsuleRenderer != null)
                {
                    capsuleRenderer.enabled = false;
                }
            }

            RemoveChildrenNamed(root.transform, "HumanoidVisual");
            GameObject visualRoot = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            visualRoot.name = "HumanoidVisual";
            visualRoot.transform.SetParent(root.transform, false);

            CharacterController controller = root.GetComponent<CharacterController>();
            float controllerGroundOffset = 0f;
            if (controller != null)
            {
                controllerGroundOffset = Mathf.Max(0f, (controller.height * 0.5f) - controller.center.y);
            }

            FitToPlayerCapsule(visualRoot.transform, 1.8f, controllerGroundOffset);

            HumanoidPoseDriver driver = EnsureComponent<HumanoidPoseDriver>(visualRoot);
            SerializedObject driverObject = new SerializedObject(driver);
            driverObject.FindProperty("animator").objectReferenceValue = visualRoot.GetComponent<Animator>();
            driverObject.FindProperty("skeletonRoot").objectReferenceValue = visualRoot.transform;
            driverObject.FindProperty("characterController").objectReferenceValue = root.GetComponent<CharacterController>();
            driverObject.FindProperty("firstPersonController").objectReferenceValue = root.GetComponent<StarterAssets.FirstPersonController>();

            StarterAssets.FirstPersonController firstPersonController = root.GetComponent<StarterAssets.FirstPersonController>();
            if (firstPersonController != null && firstPersonController.CinemachineCameraTarget != null)
            {
                driverObject.FindProperty("lookSource").objectReferenceValue = firstPersonController.CinemachineCameraTarget.transform;
            }

            driverObject.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PlayerHumanoidPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void CreatePreviewPrefab(GameObject modelAsset)
    {
        GameObject previewRoot = new GameObject("HumanoidRigPreview");

        try
        {
            GameObject visualRoot = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            visualRoot.name = "HumanoidVisual";
            visualRoot.transform.SetParent(previewRoot.transform, false);

            FitToPlayerCapsule(visualRoot.transform, 1.8f, 0f);

            HumanoidPoseDriver driver = EnsureComponent<HumanoidPoseDriver>(visualRoot);
            SerializedObject driverObject = new SerializedObject(driver);
            driverObject.FindProperty("animator").objectReferenceValue = visualRoot.GetComponent<Animator>();
            driverObject.FindProperty("skeletonRoot").objectReferenceValue = visualRoot.transform;
            driverObject.FindProperty("driveMode").enumValueIndex = 1;
            driverObject.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(previewRoot, PreviewPrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(previewRoot);
        }
    }

    private static void UpdateMainScenes()
    {
        GameObject replacementPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerHumanoidPrefabPath);
        if (replacementPrefab == null)
        {
            throw new FileNotFoundException($"Unable to load prefab at {PlayerHumanoidPrefabPath}");
        }

        foreach (string scenePath in ScenePaths)
        {
            if (!File.Exists(scenePath))
            {
                continue;
            }

            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            bool changed = false;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    GameObject candidate = child.gameObject;
                    if (!PrefabUtility.IsAnyPrefabInstanceRoot(candidate))
                    {
                        continue;
                    }

                    Object source = PrefabUtility.GetCorrespondingObjectFromSource(candidate);
                    if (source == null || AssetDatabase.GetAssetPath(source) != PlayerPrefabSourcePath)
                    {
                        continue;
                    }

                    var settings = new PrefabReplacingSettings
                    {
                        objectMatchMode = ObjectMatchMode.ByHierarchy,
                    };

                    PrefabUtility.ReplacePrefabAssetOfPrefabInstance(candidate, replacementPrefab, settings, InteractionMode.AutomatedAction);
                    changed = true;
                }
            }

            if (changed)
            {
                EditorSceneManager.SaveScene(scene);
            }
        }
    }

    private static void FitToPlayerCapsule(Transform visualRoot, float targetHeight, float groundOffset)
    {
        visualRoot.localPosition = Vector3.zero;
        visualRoot.localRotation = Quaternion.Euler(-90f, -180f, 0f);
        visualRoot.localScale = Vector3.one;

        Bounds bounds = CalculateLocalBounds(visualRoot);
        if (bounds.size.y <= 0.0001f)
        {
            return;
        }

        float scale = targetHeight / bounds.size.y;
        visualRoot.localScale = Vector3.one * scale;

        bounds = CalculateLocalBounds(visualRoot);
        Vector3 localPosition = visualRoot.localPosition;
        localPosition.x -= bounds.center.x;
        localPosition.z -= bounds.center.z;
        localPosition.y -= bounds.min.y;
        localPosition.y += VisualFloorClearance + groundOffset;
        visualRoot.localPosition = localPosition;
    }

    private static Bounds CalculateLocalBounds(Transform root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            return new Bounds(Vector3.zero, Vector3.one);
        }

        Matrix4x4 toRoot = root.worldToLocalMatrix;
        bool hasBounds = false;
        Bounds bounds = default;

        foreach (Renderer renderer in renderers)
        {
            Bounds rendererBounds;

            if (renderer is SkinnedMeshRenderer skinnedMeshRenderer && skinnedMeshRenderer.sharedMesh != null)
            {
                using var bakedMeshScope = new BakedMeshScope();
                skinnedMeshRenderer.BakeMesh(bakedMeshScope.Mesh);
                rendererBounds = bakedMeshScope.Mesh.bounds;
            }
            else
            {
                MeshFilter meshFilter = renderer.GetComponent<MeshFilter>();
                if (meshFilter == null || meshFilter.sharedMesh == null)
                {
                    continue;
                }

                rendererBounds = meshFilter.sharedMesh.bounds;
            }

            Matrix4x4 localToRoot = toRoot * renderer.transform.localToWorldMatrix;
            foreach (Vector3 corner in GetBoundsCorners(rendererBounds))
            {
                Vector3 point = localToRoot.MultiplyPoint3x4(corner);
                if (!hasBounds)
                {
                    bounds = new Bounds(point, Vector3.zero);
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(point);
                }
            }
        }

        return hasBounds ? bounds : new Bounds(Vector3.zero, Vector3.one);
    }

    private static Vector3[] GetBoundsCorners(Bounds bounds)
    {
        Vector3 min = bounds.min;
        Vector3 max = bounds.max;

        return new[]
        {
            new Vector3(min.x, min.y, min.z),
            new Vector3(min.x, min.y, max.z),
            new Vector3(min.x, max.y, min.z),
            new Vector3(min.x, max.y, max.z),
            new Vector3(max.x, min.y, min.z),
            new Vector3(max.x, min.y, max.z),
            new Vector3(max.x, max.y, min.z),
            new Vector3(max.x, max.y, max.z),
        };
    }

    private sealed class BakedMeshScope : System.IDisposable
    {
        public Mesh Mesh { get; } = new Mesh();

        public void Dispose()
        {
            Object.DestroyImmediate(Mesh);
        }
    }

    private static T EnsureComponent<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        if (component == null)
        {
            component = target.AddComponent<T>();
        }

        return component;
    }

    private static void RemoveChildrenNamed(Transform parent, string childName)
    {
        for (int index = parent.childCount - 1; index >= 0; index--)
        {
            Transform child = parent.GetChild(index);
            if (child.name == childName)
            {
                Object.DestroyImmediate(child.gameObject);
            }
        }
    }
}
