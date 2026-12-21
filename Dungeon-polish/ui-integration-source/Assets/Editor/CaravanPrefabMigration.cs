using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CaravanPrefabMigration
{
    private const string MigrationSessionKey = "Dungeon.CaravanPrefabMigrationRan";
    private const string PrefabFolder = "Assets/Prefabs/Caravans";

    private sealed class SceneCaravanDefinition
    {
        public string ScenePath;
        public string RootName;
        public string PrefabName;
        public string[] ChildNames;
    }

    [InitializeOnLoadMethod]
    private static void ScheduleMigration()
    {
        EditorApplication.delayCall += TryRunMigration;
    }

    private static void TryRunMigration()
    {
        if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        if (SessionState.GetBool(MigrationSessionKey, false))
        {
            return;
        }

        SessionState.SetBool(MigrationSessionKey, true);
        RunMigration();
    }

    private static void RunMigration()
    {
        EnsurePrefabFolderExists();

        Scene sceneBefore = SceneManager.GetActiveScene();
        string sceneBeforePath = sceneBefore.IsValid() ? sceneBefore.path : string.Empty;

        List<SceneCaravanDefinition> definitions = new List<SceneCaravanDefinition>
        {
            new SceneCaravanDefinition
            {
                ScenePath = "Assets/Scenes/CampScene.unity",
                RootName = "CampCaravan",
                PrefabName = "CampCaravan.prefab",
                ChildNames = new[] { "CaravanFloor", "CaravanZone", "TravelToDungeonButton", "TravelToGuildButton" }
            },
            new SceneCaravanDefinition
            {
                ScenePath = "Assets/Scenes/DungeonScene.unity",
                RootName = "DungeonCaravan",
                PrefabName = "DungeonCaravan.prefab",
                ChildNames = new[] { "CaravanFloor", "CaravanZone", "TraveltoCampButton", "StayOvernightButton" }
            },
            new SceneCaravanDefinition
            {
                ScenePath = "Assets/Scenes/GuildScene.unity",
                RootName = "GuildCaravan",
                PrefabName = "GuildCaravan.prefab",
                ChildNames = new[] { "CaravanFloor", "CaravanZone", "TravelToCampButton" }
            }
        };

        foreach (SceneCaravanDefinition definition in definitions)
        {
            MigrateScene(definition);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (!string.IsNullOrWhiteSpace(sceneBeforePath) && File.Exists(sceneBeforePath))
        {
            EditorSceneManager.OpenScene(sceneBeforePath, OpenSceneMode.Single);
        }
    }

    private static void MigrateScene(SceneCaravanDefinition definition)
    {
        if (!File.Exists(definition.ScenePath))
        {
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(definition.ScenePath, OpenSceneMode.Single);
        GameObject existingRoot = GameObject.Find(definition.RootName);

        if (existingRoot != null && PrefabUtility.GetCorrespondingObjectFromSource(existingRoot) != null)
        {
            return;
        }

        List<GameObject> children = new List<GameObject>();

        foreach (string childName in definition.ChildNames)
        {
            GameObject child = GameObject.Find(childName);

            if (child != null)
            {
                children.Add(child);
            }
        }

        if (children.Count == 0)
        {
            return;
        }

        GameObject root = existingRoot ?? new GameObject(definition.RootName);

        foreach (GameObject child in children)
        {
            child.transform.SetParent(root.transform, true);
        }

        string prefabPath = Path.Combine(PrefabFolder, definition.PrefabName).Replace("\\", "/");
        PrefabUtility.SaveAsPrefabAssetAndConnect(root, prefabPath, InteractionMode.AutomatedAction);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void EnsurePrefabFolderExists()
    {
        if (AssetDatabase.IsValidFolder(PrefabFolder))
        {
            return;
        }

        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
        {
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        }

        AssetDatabase.CreateFolder("Assets/Prefabs", "Caravans");
    }
}
