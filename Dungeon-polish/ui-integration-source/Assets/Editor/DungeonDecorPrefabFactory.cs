using System.IO;
using UnityEditor;
using UnityEngine;

public static class DungeonDecorPrefabFactory
{
    private const string DecorRoot = "Assets/Resources/Decor";
    private const string MaterialRoot = "Assets/Resources/Decor/Materials";

    [InitializeOnLoadMethod]
    private static void EnsureGeneratedOnLoad()
    {
        EditorApplication.delayCall += EnsureGeneratedIfMissing;
    }

    [MenuItem("Tools/Dungeon/Generate Decoration Prefabs")]
    public static void GenerateAll()
    {
        EnsureFolder("Assets/Resources");
        EnsureFolder(DecorRoot);
        EnsureFolder(MaterialRoot);

        Material stone = GetOrCreateLitMaterial("DungeonDecor_Stone.mat", new Color(0.28f, 0.29f, 0.33f));
        Material darkStone = GetOrCreateLitMaterial("DungeonDecor_DarkStone.mat", new Color(0.17f, 0.18f, 0.21f));
        Material metal = GetOrCreateLitMaterial("DungeonDecor_Metal.mat", new Color(0.43f, 0.42f, 0.39f));
        Material wood = GetOrCreateLitMaterial("DungeonDecor_Wood.mat", new Color(0.29f, 0.2f, 0.12f));
        Material cloth = GetOrCreateLitMaterial("DungeonDecor_Cloth.mat", new Color(0.36f, 0.18f, 0.14f));
        Material rope = GetOrCreateLitMaterial("DungeonDecor_Rope.mat", new Color(0.35f, 0.29f, 0.19f));
        Material ember = GetOrCreateEmissiveMaterial("DungeonDecor_Ember.mat", new Color(0.95f, 0.68f, 0.2f), new Color(3.6f, 1.5f, 0.25f));
        Material flame = GetOrCreateEmissiveMaterial("DungeonDecor_Flame.mat", new Color(1f, 0.82f, 0.48f), new Color(6.5f, 3.6f, 0.6f));
        Material bone = GetOrCreateLitMaterial("DungeonDecor_Bone.mat", new Color(0.66f, 0.63f, 0.55f));

        CreateWallTorchPrefab(stone, metal, wood, flame);
        CreateBannerPrefab(wood, cloth, rope);
        CreateUrnPrefab(stone, darkStone, metal);
        CreateCrateStackPrefab(wood, rope);
        CreateRubblePilePrefab(darkStone, stone, bone);
        CreateFloorBrazierPrefab(metal, stone, ember, flame);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static void EnsureGeneratedIfMissing()
    {
        string[] requiredPrefabs =
        {
            Path.Combine(DecorRoot, "DungeonWallTorch.prefab"),
            Path.Combine(DecorRoot, "DungeonBanner.prefab"),
            Path.Combine(DecorRoot, "DungeonUrn.prefab"),
            Path.Combine(DecorRoot, "DungeonCrateStack.prefab"),
            Path.Combine(DecorRoot, "DungeonRubblePile.prefab"),
            Path.Combine(DecorRoot, "DungeonFloorBrazier.prefab")
        };

        foreach (string prefabPath in requiredPrefabs)
        {
            if (!File.Exists(prefabPath))
            {
                GenerateAll();
                return;
            }
        }
    }

    private static void CreateWallTorchPrefab(Material stone, Material metal, Material wood, Material flame)
    {
        CreatePrefab("DungeonWallTorch", root =>
        {
            CreatePart(root.transform, "Backplate", PrimitiveType.Cube, new Vector3(0f, 1.55f, -0.04f), new Vector3(0.28f, 0.56f, 0.08f), stone);
            CreatePart(root.transform, "Bracket", PrimitiveType.Cube, new Vector3(0f, 1.54f, 0.12f), new Vector3(0.14f, 0.12f, 0.34f), wood);
            CreatePart(root.transform, "TorchPole", PrimitiveType.Cube, new Vector3(0f, 1.72f, 0.24f), new Vector3(0.09f, 0.62f, 0.09f), wood);
            CreatePart(root.transform, "TorchCup", PrimitiveType.Sphere, new Vector3(0f, 2.01f, 0.24f), new Vector3(0.2f, 0.16f, 0.2f), metal);
            CreatePart(root.transform, "FlameCore", PrimitiveType.Sphere, new Vector3(0f, 2.21f, 0.24f), new Vector3(0.18f, 0.28f, 0.18f), flame, true);
            CreatePart(root.transform, "FlameGlow", PrimitiveType.Sphere, new Vector3(0f, 2.27f, 0.24f), new Vector3(0.28f, 0.18f, 0.28f), flame, true);

            Light light = root.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 7.5f;
            light.intensity = 4.2f;
            light.color = new Color(1f, 0.74f, 0.42f);
            light.shadows = LightShadows.Soft;
            light.transform.localPosition = new Vector3(0f, 2.18f, 0.24f);
        });
    }

    private static void CreateBannerPrefab(Material wood, Material cloth, Material rope)
    {
        CreatePrefab("DungeonBanner", root =>
        {
            CreatePart(root.transform, "TopBeam", PrimitiveType.Cube, new Vector3(0f, 2.32f, -0.02f), new Vector3(0.86f, 0.08f, 0.08f), wood);
            CreatePart(root.transform, "RopeLeft", PrimitiveType.Cube, new Vector3(-0.28f, 1.82f, 0f), new Vector3(0.03f, 0.96f, 0.03f), rope, true);
            CreatePart(root.transform, "RopeRight", PrimitiveType.Cube, new Vector3(0.28f, 1.82f, 0f), new Vector3(0.03f, 0.96f, 0.03f), rope, true);
            CreatePart(root.transform, "ClothMain", PrimitiveType.Cube, new Vector3(0f, 1.72f, 0.02f), new Vector3(0.7f, 0.9f, 0.03f), cloth, true);
            CreatePart(root.transform, "ClothTailLeft", PrimitiveType.Cube, new Vector3(-0.17f, 1.1f, 0.02f), new Vector3(0.18f, 0.38f, 0.03f), cloth, true);
            CreatePart(root.transform, "ClothTailRight", PrimitiveType.Cube, new Vector3(0.17f, 1.1f, 0.02f), new Vector3(0.18f, 0.38f, 0.03f), cloth, true);
        });
    }

    private static void CreateUrnPrefab(Material stone, Material darkStone, Material metal)
    {
        CreatePrefab("DungeonUrn", root =>
        {
            CreatePart(root.transform, "Body", PrimitiveType.Cylinder, new Vector3(0f, 0.5f, 0f), new Vector3(0.34f, 0.52f, 0.34f), stone);
            CreatePart(root.transform, "Neck", PrimitiveType.Cylinder, new Vector3(0f, 0.98f, 0f), new Vector3(0.18f, 0.16f, 0.18f), darkStone);
            CreatePart(root.transform, "Lid", PrimitiveType.Sphere, new Vector3(0f, 1.2f, 0f), new Vector3(0.24f, 0.1f, 0.24f), darkStone, true);
            CreatePart(root.transform, "Band", PrimitiveType.Cube, new Vector3(0f, 0.72f, 0f), new Vector3(0.46f, 0.05f, 0.46f), metal, true);
        });
    }

    private static void CreateCrateStackPrefab(Material wood, Material rope)
    {
        CreatePrefab("DungeonCrateStack", root =>
        {
            CreatePart(root.transform, "CrateBase", PrimitiveType.Cube, new Vector3(-0.08f, 0.32f, 0f), new Vector3(0.72f, 0.64f, 0.72f), wood);
            CreatePart(root.transform, "CrateTop", PrimitiveType.Cube, new Vector3(0.22f, 0.86f, -0.05f), new Vector3(0.54f, 0.52f, 0.54f), wood);
            CreatePart(root.transform, "RopeWrapA", PrimitiveType.Cube, new Vector3(-0.08f, 0.32f, 0f), new Vector3(0.78f, 0.04f, 0.04f), rope, true);
            CreatePart(root.transform, "RopeWrapB", PrimitiveType.Cube, new Vector3(-0.08f, 0.32f, 0f), new Vector3(0.04f, 0.04f, 0.78f), rope, true);
            CreatePart(root.transform, "RopeWrapTop", PrimitiveType.Cube, new Vector3(0.22f, 0.86f, -0.05f), new Vector3(0.6f, 0.04f, 0.04f), rope, true);
        });
    }

    private static void CreateRubblePilePrefab(Material darkStone, Material stone, Material bone)
    {
        CreatePrefab("DungeonRubblePile", root =>
        {
            CreatePart(root.transform, "ChunkA", PrimitiveType.Cube, new Vector3(-0.18f, 0.14f, 0.04f), new Vector3(0.42f, 0.28f, 0.36f), darkStone);
            CreatePart(root.transform, "ChunkB", PrimitiveType.Cube, new Vector3(0.13f, 0.09f, -0.15f), new Vector3(0.28f, 0.18f, 0.32f), stone);
            CreatePart(root.transform, "ChunkC", PrimitiveType.Cube, new Vector3(0.08f, 0.22f, 0.18f), new Vector3(0.24f, 0.26f, 0.2f), darkStone);
            CreatePart(root.transform, "BoneShardA", PrimitiveType.Cylinder, new Vector3(-0.04f, 0.12f, -0.09f), new Vector3(0.04f, 0.22f, 0.04f), bone, true).transform.localEulerAngles = new Vector3(82f, 10f, 28f);
            CreatePart(root.transform, "BoneShardB", PrimitiveType.Cylinder, new Vector3(0.18f, 0.1f, 0.02f), new Vector3(0.03f, 0.16f, 0.03f), bone, true).transform.localEulerAngles = new Vector3(74f, -20f, -32f);
        });
    }

    private static void CreateFloorBrazierPrefab(Material metal, Material stone, Material ember, Material flame)
    {
        CreatePrefab("DungeonFloorBrazier", root =>
        {
            CreatePart(root.transform, "Base", PrimitiveType.Cylinder, new Vector3(0f, 0.12f, 0f), new Vector3(0.34f, 0.12f, 0.34f), stone);
            CreatePart(root.transform, "Stem", PrimitiveType.Cylinder, new Vector3(0f, 0.44f, 0f), new Vector3(0.09f, 0.34f, 0.09f), metal);
            CreatePart(root.transform, "Bowl", PrimitiveType.Sphere, new Vector3(0f, 0.88f, 0f), new Vector3(0.5f, 0.18f, 0.5f), metal);
            CreatePart(root.transform, "EmberBed", PrimitiveType.Cube, new Vector3(0f, 0.88f, 0f), new Vector3(0.42f, 0.08f, 0.42f), ember, true);
            GameObject flameA = CreatePart(root.transform, "FlameA", PrimitiveType.Sphere, new Vector3(0f, 1.1f, 0f), new Vector3(0.26f, 0.36f, 0.26f), flame, true);
            CreatePart(root.transform, "FlameB", PrimitiveType.Sphere, new Vector3(0.1f, 1.18f, -0.04f), new Vector3(0.16f, 0.22f, 0.16f), flame, true);

            Light light = flameA.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 8.5f;
            light.intensity = 4.8f;
            light.color = new Color(1f, 0.63f, 0.3f);
            light.shadows = LightShadows.Soft;
            light.transform.localPosition = Vector3.zero;
        });
    }

    private static Material GetOrCreateLitMaterial(string fileName, Color color)
    {
        string path = Path.Combine(MaterialRoot, fileName).Replace("\\", "/");
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.color = color;
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Material GetOrCreateEmissiveMaterial(string fileName, Color baseColor, Color emissionColor)
    {
        string path = Path.Combine(MaterialRoot, fileName).Replace("\\", "/");
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.color = baseColor;
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", emissionColor);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void CreatePrefab(string prefabName, System.Action<GameObject> builder)
    {
        string prefabPath = Path.Combine(DecorRoot, $"{prefabName}.prefab").Replace("\\", "/");
        GameObject root = new GameObject(prefabName);
        builder(root);
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
    }

    private static GameObject CreatePart(Transform parent, string name, PrimitiveType primitiveType, Vector3 localPosition, Vector3 localScale, Material material, bool removeCollider = false)
    {
        GameObject part = GameObject.CreatePrimitive(primitiveType);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;

        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
        }

        Collider collider = part.GetComponent<Collider>();
        if (collider != null && removeCollider)
        {
            Object.DestroyImmediate(collider);
        }
        else if (collider != null)
        {
            Object.DestroyImmediate(collider);
        }

        return part;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
        {
            return;
        }

        string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
        string leaf = Path.GetFileName(path);

        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
        {
            EnsureFolder(parent);
        }

        AssetDatabase.CreateFolder(parent, leaf);
    }
}
