using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public static class DungeonGenerationDirector
{
    private sealed class BuildContext
    {
        public Transform Root;
        public Material FloorMaterial;
        public Material ExteriorFloorMaterial;
        public Material WallMaterial;
        public Material PillarMaterial;
        public Vector3 Origin;
        public float TileSize;
        public Vector3 CaravanWorldPosition;
        public Vector3 OuterDoorWorldPosition;
    }

    private const string GeneratedRootName = "__GeneratedDungeon";
    private const float TileSize = 5.5f;
    private const float FloorHeight = 0.06f;
    private const int ExteriorFieldHalfWidth = 12;
    private const int ExteriorFieldBackDepth = 8;
    private const int ExteriorFieldForwardDepth = 10;
    private const int InnerDungeonNorthOffsetCells = 80;
    private const float InnerDungeonHeightOffset = 260f;
    private const float DungeonDoorFrameHeight = 3.5f;
    private const float DungeonDoorFrameWidth = 4.2f;
    private const float DungeonDoorFrameThickness = 0.35f;

    public static void EnsureDungeonGenerated()
    {
        if (GameObject.Find(GeneratedRootName) != null)
        {
            return;
        }

        GenerateDungeonInternal();
    }

    public static void RegenerateDungeon()
    {
        GameObject existingRoot = GameObject.Find(GeneratedRootName);

        if (existingRoot != null)
        {
            // Destroy waits for the end of the frame: switched off first, the old dungeon's colliders are not there while
            // the new one is built (room clutter, breakables and trap sites would otherwise differ from a first build).
            existingRoot.SetActive(false);
            Object.Destroy(existingRoot);
        }

        GenerateDungeonInternal();
    }

    private static void GenerateDungeonInternal()
    {
        GameObject caravanFloor = GameObject.Find("CaravanFloor");
        GameObject plane = GameObject.Find("Plane");

        if (caravanFloor == null)
        {
            return;
        }

        DisableLegacyBoxes();

        if (plane != null)
        {
            Renderer planeRenderer = plane.GetComponent<Renderer>();
            Collider planeCollider = plane.GetComponent<Collider>();

            if (planeRenderer != null)
            {
                planeRenderer.enabled = false;
            }

            if (planeCollider != null)
            {
                planeCollider.enabled = false;
            }
        }

        GameObject rootObject = new GameObject(GeneratedRootName);
        BuildContext context = new BuildContext
        {
            Root = rootObject.transform,
            TileSize = TileSize,
            CaravanWorldPosition = caravanFloor.transform.position,
            Origin = caravanFloor.transform.position + new Vector3(0f, InnerDungeonHeightOffset, TileSize * InnerDungeonNorthOffsetCells),
            FloorMaterial = CreateMaterial(new Color(0.25f, 0.27f, 0.31f, 1f), "DungeonFloorRuntime"),
            ExteriorFloorMaterial = KistaApproach.Ground(),
            WallMaterial = CreateMaterial(new Color(0.16f, 0.17f, 0.2f, 1f), "DungeonWallRuntime"),
            PillarMaterial = CreateMaterial(new Color(0.28f, 0.29f, 0.33f, 1f), "DungeonPillarRuntime")
        };

        var route=DestinationDefinition.Active;
        if(route && route.biome && route.biome.kit.Length>0)
        {
            BuildExteriorCaravanArea(context);
            var ruins=KistaWorld.Create(context.Root,context.Origin,route);
            ruins.Gatehouse(context.OuterDoorWorldPosition);
            var inner=context.Origin-Vector3.forward*(ruins.plan.rooms[0].length*.5f);
            var outer=CreateDungeonDoor(context,"OuterDungeonDoor",context.OuterDoorWorldPosition,Vector3.forward,context.ExteriorFloorMaterial,context.WallMaterial);
            var door=CreateDungeonDoor(context,"InnerDungeonDoor",inner,Vector3.forward,context.FloorMaterial,context.WallMaterial);
            foreach(var portal in new[]{outer,door})
                foreach(var part in portal.transform.parent.GetComponentsInChildren<Renderer>())part.enabled=false;
            outer.Configure("Enter "+route.title,inner+new Vector3(0,1.15f,3),Vector3.forward,door);
            door.Configure("Return Outside",context.OuterDoorWorldPosition+new Vector3(0,1.15f,-2.3f),Vector3.back,outer);
            return;
        }
        // The first game's module generator stood here (rooms and hallways on a grid, its own traps and enemies). It was
        // retired in the ecology pass 7: nothing in play could reach it, and its dungeon had no NavMesh under it. Every
        // destination that can be chosen is built from a biome kit; one that is not is a broken asset, said out loud.
        Debug.LogError("No dungeon can be built: the destination "+(route?route.id:"(none)")+" has no biome kit.");
        Object.Destroy(rootObject);
    }

    public static void SnapPlayerToDungeonCaravanSpawn()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        GameObject caravanFloor = GameObject.Find("CaravanFloor");

        if (player == null || caravanFloor == null)
        {
            return;
        }

        Vector3 spawnPosition = caravanFloor.transform.position + new Vector3(0f, 1.2f, -0.85f);
        CharacterController characterController = player.GetComponent<CharacterController>();

        if (characterController != null)
        {
            bool wasEnabled = characterController.enabled;
            characterController.enabled = false;
            player.transform.position = spawnPosition;
            characterController.enabled = wasEnabled;
        }
        else
        {
            player.transform.position = spawnPosition;
        }
    }

    private static void BuildExteriorCaravanArea(BuildContext context)
    {
        context.OuterDoorWorldPosition = context.CaravanWorldPosition + new Vector3(0f, 0f, context.TileSize * (ExteriorFieldForwardDepth - 1));

        for (int x = -ExteriorFieldHalfWidth; x <= ExteriorFieldHalfWidth; x++)
        {
            for (int z = -ExteriorFieldBackDepth; z <= ExteriorFieldForwardDepth; z++)
            {
                Vector3 tilePosition = context.CaravanWorldPosition + new Vector3(x * context.TileSize, 0f, z * context.TileSize);
                GameObject floorTile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floorTile.name = $"Exterior_{x}_{z}";
                floorTile.transform.SetParent(context.Root, false);
                floorTile.transform.position = tilePosition + new Vector3(0f, FloorHeight * 0.5f, 0f);
                floorTile.transform.localScale = new Vector3(context.TileSize, FloorHeight, context.TileSize);
                floorTile.GetComponent<Renderer>().sharedMaterial = context.ExteriorFloorMaterial;
            }
        }

        for (int i = 0; i < 12; i++)
        {
            float xOffset = Random.Range(-ExteriorFieldHalfWidth * context.TileSize * 0.75f, ExteriorFieldHalfWidth * context.TileSize * 0.75f);
            float zOffset = Random.Range(-ExteriorFieldBackDepth * context.TileSize * 0.65f, ExteriorFieldForwardDepth * context.TileSize * 0.65f);
            CreatePillar(context, context.CaravanWorldPosition + new Vector3(xOffset, 0f, zOffset), new Vector3(Random.Range(0.7f, 1.2f), Random.Range(1.4f, 2.8f), Random.Range(0.7f, 1.2f)));
        }

        for (int i = 0; i < 8; i++)
        {
            Vector3 rockPosition = context.CaravanWorldPosition + new Vector3(
                Random.Range(-ExteriorFieldHalfWidth * context.TileSize * 0.9f, ExteriorFieldHalfWidth * context.TileSize * 0.9f),
                0f,
                Random.Range(-ExteriorFieldBackDepth * context.TileSize * 0.8f, ExteriorFieldForwardDepth * context.TileSize * 0.9f));

            CreatePillar(context, rockPosition, new Vector3(Random.Range(1.2f, 2.2f), Random.Range(0.7f, 1.6f), Random.Range(1.1f, 2.1f)));
        }

        BuildExteriorSetDressing(context);
    }

    private static void BuildExteriorSetDressing(BuildContext context)
    {
        // RR-006: ground, forest, hills and stones in place of flat grass tiles and sphere trees (KistaApproach).
        float front = (ExteriorFieldForwardDepth + 0.5f) * context.TileSize;
        float back = (ExteriorFieldBackDepth + 0.5f) * context.TileSize;
        Vector3 centre = context.CaravanWorldPosition + new Vector3(0f, 0f, (front - back) * 0.5f);
        Vector2 half = new Vector2((ExteriorFieldHalfWidth + 0.5f) * context.TileSize, (front + back) * 0.5f);
        KistaApproach.Weather(context.Root, centre, half);
        KistaApproach.Dress(context.Root, centre, half, context.CaravanWorldPosition.y + FloorHeight, context.OuterDoorWorldPosition, Random.Range(0, int.MaxValue));
        KistaApproach.Grain(centre, half);
    }

    private static DungeonDoorInteractable CreateDungeonDoor(BuildContext context, string doorName, Vector3 center, Vector3 forward, Material baseMaterial, Material frameMaterial)
    {
        GameObject root = new GameObject(doorName);
        root.transform.SetParent(context.Root, false);
        root.transform.position = center;
        if (forward.sqrMagnitude > 0.01f)
        {
            root.transform.rotation = Quaternion.LookRotation(new Vector3(forward.x, 0f, forward.z).normalized, Vector3.up);
        }

        CreatePrimitiveChild(root.transform, "DoorLeftFrame", PrimitiveType.Cube, new Vector3(-DungeonDoorFrameWidth * 0.5f, DungeonDoorFrameHeight * 0.5f, 0f), new Vector3(DungeonDoorFrameThickness, DungeonDoorFrameHeight, DungeonDoorFrameThickness), frameMaterial);
        CreatePrimitiveChild(root.transform, "DoorRightFrame", PrimitiveType.Cube, new Vector3(DungeonDoorFrameWidth * 0.5f, DungeonDoorFrameHeight * 0.5f, 0f), new Vector3(DungeonDoorFrameThickness, DungeonDoorFrameHeight, DungeonDoorFrameThickness), frameMaterial);
        CreatePrimitiveChild(root.transform, "DoorTopFrame", PrimitiveType.Cube, new Vector3(0f, DungeonDoorFrameHeight, 0f), new Vector3(DungeonDoorFrameWidth + DungeonDoorFrameThickness, DungeonDoorFrameThickness, DungeonDoorFrameThickness), frameMaterial);

        GameObject doorway = GameObject.CreatePrimitive(PrimitiveType.Cube);
        doorway.name = "Doorway";
        doorway.transform.SetParent(root.transform, false);
        doorway.transform.localPosition = new Vector3(0f, 1.5f, 0f);
        doorway.transform.localScale = new Vector3(DungeonDoorFrameWidth - 0.4f, 3f, 0.45f);

        Renderer renderer = doorway.GetComponent<Renderer>();
        Material doorMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        doorMaterial.name = $"{doorName}_DoorMaterial";
        doorMaterial.color = new Color(baseMaterial.color.r * 0.7f, baseMaterial.color.g * 0.7f, baseMaterial.color.b * 0.78f, 0.58f);
        doorMaterial.SetFloat("_Surface", 1f);
        doorMaterial.SetFloat("_Blend", 0f);
        doorMaterial.SetFloat("_ZWrite", 0f);
        doorMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        doorMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        renderer.sharedMaterial = doorMaterial;

        DungeonDoorInteractable door = doorway.AddComponent<DungeonDoorInteractable>();
        return door;
    }

    private static void CreatePillar(BuildContext context, Vector3 position, Vector3 scale)
    {
        if (!TryGetSolidFloorSupportY(context, position, out float supportY))
        {
            return;
        }

        float topY = position.y + scale.y;
        float totalHeight = Mathf.Max(0.5f, topY - supportY);
        GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pillar.name = "Pillar";
        pillar.transform.SetParent(context.Root, false);
        pillar.transform.position = new Vector3(position.x, supportY + totalHeight * 0.5f, position.z);
        pillar.transform.localScale = new Vector3(scale.x, totalHeight, scale.z);
        pillar.GetComponent<Renderer>().sharedMaterial = context.PillarMaterial;

        NavMeshObstacle obstacle = pillar.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.carving = true;
    }

    private static bool TryGetSolidFloorSupportY(BuildContext context, Vector3 position, out float supportY)
    {
        supportY = position.y;
        RaycastHit[] hits = Physics.RaycastAll(position + Vector3.up * 6f, Vector3.down, 16f, ~0, QueryTriggerInteraction.Ignore);

        if (hits.Length == 0)
        {
            return false;
        }

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null || hit.collider.isTrigger)
            {
                continue;
            }

            string colliderName = hit.collider.gameObject.name;
            if (colliderName.StartsWith("Floor_") || colliderName == "CaravanFloor")
            {
                supportY = hit.point.y - 0.03f;
                return true;
            }

            return false;
        }

        return false;
    }

    private static void CreatePrimitiveChild(Transform parent, string name, PrimitiveType primitiveType, Vector3 localPosition, Vector3 localScale, Material material, bool removeCollider = false)
    {
        GameObject child = GameObject.CreatePrimitive(primitiveType);
        child.name = name;
        child.transform.SetParent(parent, false);
        child.transform.localPosition = localPosition;
        child.transform.localScale = localScale;
        child.GetComponent<Renderer>().sharedMaterial = material;

        if (removeCollider)
        {
            ColliderStrip.Strip(child);
        }
    }

    private static Material CreateMaterial(Color color, string materialName)
    {
        Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.name = materialName;
        material.color = color;
        return material;
    }

    private static void DisableLegacyBoxes()
    {
        string[] legacyNames = { "Box", "Box 2", "Box 3" };

        foreach (string legacyName in legacyNames)
        {
            GameObject legacy = GameObject.Find(legacyName);

            if (legacy != null)
            {
                legacy.SetActive(false);
            }
        }
    }
}
