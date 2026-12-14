using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

public static class DungeonGenerationDirector
{
    private enum ModuleKind
    {
        Room,
        Hallway
    }

    private enum Side
    {
        North,
        East,
        South,
        West
    }

    private enum EncounterType
    {
        BruteSkitterAmbush,
        SkitterPairFlanking,
        BruteGuardingLoot,
        EnemyNearCaravanReturnPath
    }

    private sealed class ModuleTemplate
    {
        public string Name;
        public ModuleKind Kind;
        public HashSet<Vector2Int> Cells;
        public List<ConnectorDefinition> Connectors;
    }

    private sealed class ConnectorDefinition
    {
        public Vector2Int Cell;
        public Side Side;

        public ConnectorDefinition(int x, int z, Side side)
        {
            Cell = new Vector2Int(x, z);
            Side = side;
        }
    }

    private sealed class PlacedConnector
    {
        public PlacedModule Module;
        public Vector2Int Cell;
        public Side Side;
        public bool Used;
    }

    private sealed class PlacedModule
    {
        public ModuleTemplate Template;
        public ModuleKind Kind;
        public int RotationSteps;
        public Vector2Int Offset;
        public List<Vector2Int> GlobalCells = new List<Vector2Int>();
        public List<PlacedConnector> Connectors = new List<PlacedConnector>();

        public Vector2 AverageCell
        {
            get
            {
                if (GlobalCells.Count == 0)
                {
                    return Vector2.zero;
                }

                float x = 0f;
                float z = 0f;

                foreach (Vector2Int cell in GlobalCells)
                {
                    x += cell.x;
                    z += cell.y;
                }

                return new Vector2(x / GlobalCells.Count, z / GlobalCells.Count);
            }
        }
    }

    private sealed class BuildContext
    {
        public bool PlacedWayfarer;
        public Transform Root;
        public Material FloorMaterial;
        public Material ExteriorFloorMaterial;
        public Material WallMaterial;
        public Material PillarMaterial;
        public Material TrapPlateMaterial;
        public Material SpikeMaterial;
        public Material TripwireMaterial;
        public Material PitMaterial;
        public Vector3 Origin;
        public float TileSize;
        public HashSet<Vector2Int> OccupiedCells = new HashSet<Vector2Int>();
        public HashSet<Vector2Int> ExteriorCells = new HashSet<Vector2Int>();
        public HashSet<string> BuiltWallKeys = new HashSet<string>();
        public Dictionary<Vector2Int, GameObject> FloorTiles = new Dictionary<Vector2Int, GameObject>();
        public List<PlacedModule> PlacedModules = new List<PlacedModule>();
        public PlacedModule EntryHall;
        public Vector2Int CaravanSpawnCell;
        public Vector3 CaravanWorldPosition;
        public Vector3 OuterDoorWorldPosition;
        public Vector3 InnerDoorWorldPosition;
        public HashSet<Vector2Int> PitCells = new HashSet<Vector2Int>();
    }

    private const string GeneratedRootName = "__GeneratedDungeon";
    private const float TileSize = 5.5f;
    private const float FloorHeight = 0.06f;
    private const float WallHeight = 3.9f;
    private const float WallThickness = 0.48f;
    private const float PillarHeight = 3f;
    private const int TargetRoomCount = 14;
    private const int TargetHallwayCount = 12;
    private const int SafeEntryRadiusCells = 6;
    private const int ExteriorFieldHalfWidth = 12;
    private const int ExteriorFieldBackDepth = 8;
    private const int ExteriorFieldForwardDepth = 10;
    private const int InnerDungeonNorthOffsetCells = 80;
    private const float InnerDungeonHeightOffset = 260f;
    private const int InnerDoorProtectedDepthCells = 5;
    private const int InnerDoorProtectedHalfWidthCells = 2;
    private const float DungeonDoorFrameHeight = 3.5f;
    private const float DungeonDoorFrameWidth = 4.2f;
    private const float DungeonDoorFrameThickness = 0.35f;
    private const string DecorResourceRoot = "Decor/";

    private static readonly List<ModuleTemplate> RoomTemplates = BuildRoomTemplates();
    private static readonly List<ModuleTemplate> HallwayTemplates = BuildHallwayTemplates();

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
            Object.Destroy(existingRoot);
        }

        GenerateDungeonInternal();
    }

    private static void GenerateDungeonInternal()
    {
        EnemyAI baseEnemy = Object.FindAnyObjectByType<EnemyAI>(FindObjectsInactive.Include);
        GameObject caravanFloor = GameObject.Find("CaravanFloor");
        GameObject plane = GameObject.Find("Plane");

        if (baseEnemy == null || caravanFloor == null)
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
            ExteriorFloorMaterial = CreateMaterial(new Color(0.41f, 0.38f, 0.32f, 1f), "DungeonExteriorFloorRuntime"),
            WallMaterial = CreateMaterial(new Color(0.16f, 0.17f, 0.2f, 1f), "DungeonWallRuntime"),
            PillarMaterial = CreateMaterial(new Color(0.28f, 0.29f, 0.33f, 1f), "DungeonPillarRuntime"),
            TrapPlateMaterial = CreateMaterial(new Color(0.31f, 0.2f, 0.19f, 0.96f), "DungeonTrapRuntime"),
            SpikeMaterial = CreateMaterial(new Color(0.62f, 0.64f, 0.69f, 1f), "DungeonSpikeRuntime"),
            TripwireMaterial = CreateMaterial(new Color(0.78f, 0.12f, 0.12f, 0.96f), "DungeonTripwireRuntime"),
            PitMaterial = CreateMaterial(new Color(0.04f, 0.04f, 0.05f, 1f), "DungeonPitRuntime")
        };

        var route=DestinationDefinition.Active;
#if UNITY_EDITOR
        if(Application.isBatchMode && UnityEditor.SessionState.GetBool("Kista.Legacy",false))route=null;
#endif
        if(route && route.biome && route.biome.kit.Length>0)
        {
            baseEnemy.name="Legacy hunt template";
            baseEnemy.gameObject.SetActive(false);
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
        GenerateModuleGraph(context);
        FillSmallVoids(context);
        BuildGeometry(context);
        BuildExteriorCaravanArea(context);
        BuildPropsAndTraps(context);
        RebuildDungeonNavMesh();
        PopulateEncounters(context, baseEnemy);
        RegroundAllEnemies();
        CreateDungeonDoorPair(context);
        ValidateModulesAndMarkIssues(context);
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

    private static void GenerateModuleGraph(BuildContext context)
    {
        ModuleTemplate entryTemplate = HallwayTemplates[0];
        context.EntryHall = PlaceModule(context, entryTemplate, 0, Vector2Int.zero, null, null);

        if (context.EntryHall == null)
        {
            return;
        }

        context.CaravanSpawnCell = context.EntryHall.GlobalCells.OrderBy(cell => cell.y).First();

        PlacedConnector northEntry = context.EntryHall.Connectors.FirstOrDefault(c => c.Side == Side.North);

        if (northEntry == null)
        {
            return;
        }

        int roomCount = 0;
        int hallwayCount = 1;
        PlaceFirstRoom(context, northEntry, ref roomCount);

        List<PlacedConnector> frontier = GetAvailableConnectors(context);
        int safety = 0;

        while (frontier.Count > 0 && safety < 320 && (roomCount < TargetRoomCount || hallwayCount < TargetHallwayCount))
        {
            safety++;
            frontier = frontier
                .OrderByDescending(connector => connector.Module.Kind == ModuleKind.Room ? 1 : 0)
                .ThenByDescending(connector => connector.Module.Connectors.Count(candidate => !candidate.Used))
                .ThenBy(_ => Random.value)
                .ToList();
            bool placedAnything = false;

            foreach (PlacedConnector openConnector in frontier)
            {
                ModuleKind nextKind = ChooseNextKind(openConnector.Module.Kind, roomCount, hallwayCount);
                List<ModuleTemplate> candidateTemplates = nextKind == ModuleKind.Room ? RoomTemplates.OrderBy(_ => Random.value).ToList() : HallwayTemplates.OrderBy(_ => Random.value).ToList();

                if (TryPlaceConnectedModule(context, openConnector, candidateTemplates, ref roomCount, ref hallwayCount))
                {
                    placedAnything = true;
                    break;
                }
            }

            if (!placedAnything)
            {
                break;
            }

            frontier = GetAvailableConnectors(context);
        }
    }

    private static void PlaceFirstRoom(BuildContext context, PlacedConnector attachConnector, ref int roomCount)
    {
        List<ModuleTemplate> templates = RoomTemplates.OrderBy(_ => Random.value).ToList();

        foreach (ModuleTemplate template in templates)
        {
            if (TryPlaceSpecificTemplate(context, attachConnector, template, ref roomCount))
            {
                return;
            }
        }
    }

    private static bool TryPlaceConnectedModule(BuildContext context, PlacedConnector attachConnector, List<ModuleTemplate> candidateTemplates, ref int roomCount, ref int hallwayCount)
    {
        foreach (ModuleTemplate template in candidateTemplates)
        {
            int roomsBefore = roomCount;
            int hallsBefore = hallwayCount;

            if (TryPlaceSpecificTemplate(context, attachConnector, template, ref roomCount, ref hallwayCount))
            {
                return true;
            }

            roomCount = roomsBefore;
            hallwayCount = hallsBefore;
        }

        return false;
    }

    private static bool TryPlaceSpecificTemplate(BuildContext context, PlacedConnector attachConnector, ModuleTemplate template, ref int roomCount)
    {
        int ignoredHallwayCount = 0;
        return TryPlaceSpecificTemplate(context, attachConnector, template, ref roomCount, ref ignoredHallwayCount, false);
    }

    private static bool TryPlaceSpecificTemplate(BuildContext context, PlacedConnector attachConnector, ModuleTemplate template, ref int roomCount, ref int hallwayCount)
    {
        return TryPlaceSpecificTemplate(context, attachConnector, template, ref roomCount, ref hallwayCount, true);
    }

    private static bool TryPlaceSpecificTemplate(BuildContext context, PlacedConnector attachConnector, ModuleTemplate template, ref int roomCount, ref int hallwayCount, bool countHallway)
    {
        List<int> rotations = new List<int> { 0, 1, 2, 3 }.OrderBy(_ => Random.value).ToList();

        foreach (int rotation in rotations)
        {
            foreach (ConnectorDefinition connector in template.Connectors.OrderBy(_ => Random.value))
            {
                Side rotatedSide = RotateSide(connector.Side, rotation);

                if (rotatedSide != GetOpposite(attachConnector.Side))
                {
                    continue;
                }

                Vector2Int rotatedConnectorCell = RotateCell(connector.Cell, rotation);
                Vector2Int offset = attachConnector.Cell + GetDirectionVector(attachConnector.Side) - rotatedConnectorCell;

                if (!CanPlaceTemplate(context, template, rotation, offset))
                {
                    continue;
                }

                PlacedModule placedModule = PlaceModule(context, template, rotation, offset, attachConnector, connector);

                if (placedModule == null)
                {
                    continue;
                }

                if (template.Kind == ModuleKind.Room)
                {
                    roomCount++;
                }
                else if (countHallway)
                {
                    hallwayCount++;
                }

                return true;
            }
        }

        return false;
    }

    private static PlacedModule PlaceModule(BuildContext context, ModuleTemplate template, int rotationSteps, Vector2Int offset, PlacedConnector attachConnector, ConnectorDefinition attachedDefinition)
    {
        PlacedModule placedModule = new PlacedModule
        {
            Template = template,
            Kind = template.Kind,
            RotationSteps = rotationSteps,
            Offset = offset
        };

        foreach (Vector2Int localCell in template.Cells)
        {
            Vector2Int globalCell = RotateCell(localCell, rotationSteps) + offset;
            placedModule.GlobalCells.Add(globalCell);
            context.OccupiedCells.Add(globalCell);
        }

        foreach (ConnectorDefinition connector in template.Connectors)
        {
            Vector2Int globalCell = RotateCell(connector.Cell, rotationSteps) + offset;
            Side globalSide = RotateSide(connector.Side, rotationSteps);
            bool isConnected = attachConnector != null && connector == attachedDefinition;

            PlacedConnector placedConnector = new PlacedConnector
            {
                Module = placedModule,
                Cell = globalCell,
                Side = globalSide,
                Used = isConnected
            };

            placedModule.Connectors.Add(placedConnector);

            if (isConnected)
            {
                attachConnector.Used = true;
            }
        }

        context.PlacedModules.Add(placedModule);
        return placedModule;
    }

    private static bool CanPlaceTemplate(BuildContext context, ModuleTemplate template, int rotationSteps, Vector2Int offset)
    {
        foreach (Vector2Int localCell in template.Cells)
        {
            Vector2Int globalCell = RotateCell(localCell, rotationSteps) + offset;

            if (context.OccupiedCells.Contains(globalCell))
            {
                return false;
            }
        }

        foreach (Vector2Int localCell in template.Cells)
        {
            Vector2Int globalCell = RotateCell(localCell, rotationSteps) + offset;

            foreach (Side side in new[] { Side.North, Side.East, Side.South, Side.West })
            {
                Vector2Int neighborCell = globalCell + GetDirectionVector(side);

                if (!context.OccupiedCells.Contains(neighborCell))
                {
                    continue;
                }

                if (template.Cells.Contains(RotateCellBack(neighborCell - offset, rotationSteps)))
                {
                    continue;
                }

                bool candidateHasConnector = HasPlacedConnector(template, rotationSteps, offset, globalCell, side);
                bool existingHasConnector = HasExistingConnector(context, neighborCell, GetOpposite(side));

                if (!candidateHasConnector || !existingHasConnector)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool HasPlacedConnector(ModuleTemplate template, int rotationSteps, Vector2Int offset, Vector2Int globalCell, Side side)
    {
        foreach (ConnectorDefinition connector in template.Connectors)
        {
            Vector2Int connectorCell = RotateCell(connector.Cell, rotationSteps) + offset;
            Side connectorSide = RotateSide(connector.Side, rotationSteps);

            if (connectorCell == globalCell && connectorSide == side)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasExistingConnector(BuildContext context, Vector2Int globalCell, Side side)
    {
        foreach (PlacedModule placedModule in context.PlacedModules)
        {
            foreach (PlacedConnector connector in placedModule.Connectors)
            {
                if (connector.Cell == globalCell && connector.Side == side)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static ModuleKind ChooseNextKind(ModuleKind previousKind, int roomCount, int hallwayCount)
    {
        if (roomCount == 0)
        {
            return ModuleKind.Room;
        }

        if (roomCount >= TargetRoomCount)
        {
            return ModuleKind.Hallway;
        }

        if (hallwayCount >= TargetHallwayCount)
        {
            return ModuleKind.Room;
        }

        if (previousKind == ModuleKind.Hallway)
        {
            return Random.value < 0.82f ? ModuleKind.Room : ModuleKind.Hallway;
        }

        return Random.value < 0.78f ? ModuleKind.Hallway : ModuleKind.Room;
    }

    private static List<PlacedConnector> GetAvailableConnectors(BuildContext context)
    {
        return context.PlacedModules
            .SelectMany(module => module.Connectors)
            .Where(connector => !connector.Used)
            .ToList();
    }

    private static void FillSmallVoids(BuildContext context)
    {
        if (context.OccupiedCells.Count == 0)
        {
            return;
        }

        int minX = context.OccupiedCells.Min(cell => cell.x) - 1;
        int maxX = context.OccupiedCells.Max(cell => cell.x) + 1;
        int minZ = context.OccupiedCells.Min(cell => cell.y) - 1;
        int maxZ = context.OccupiedCells.Max(cell => cell.y) + 1;

        List<Vector2Int> cellsToFill = new List<Vector2Int>();

        for (int x = minX; x <= maxX; x++)
        {
            for (int z = minZ; z <= maxZ; z++)
            {
                Vector2Int candidate = new Vector2Int(x, z);

                if (context.OccupiedCells.Contains(candidate) || context.ExteriorCells.Contains(candidate))
                {
                    continue;
                }

                int occupiedNeighbors = 0;

                foreach (Vector2Int direction in new[] { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left })
                {
                    if (context.OccupiedCells.Contains(candidate + direction))
                    {
                        occupiedNeighbors++;
                    }
                }

                if (occupiedNeighbors >= 3)
                {
                    cellsToFill.Add(candidate);
                }
            }
        }

        foreach (Vector2Int cell in cellsToFill)
        {
            context.OccupiedCells.Add(cell);
        }
    }

    private static void PruneModulesNearInnerDoor(BuildContext context)
    {
        if (context.EntryHall == null)
        {
            return;
        }

        List<PlacedModule> blockedModules = context.PlacedModules
            .Where(module => module != context.EntryHall)
            .Where(module => module.GlobalCells.Any(IsCellInsideInnerDoorProtectedZone))
            .ToList();

        if (blockedModules.Count == 0)
        {
            return;
        }

        foreach (PlacedModule module in blockedModules)
        {
            context.PlacedModules.Remove(module);

            foreach (Vector2Int cell in module.GlobalCells)
            {
                context.OccupiedCells.Remove(cell);
            }
        }

        foreach (PlacedModule module in context.PlacedModules)
        {
            foreach (PlacedConnector connector in module.Connectors)
            {
                connector.Used = false;
            }
        }

        foreach (PlacedModule module in context.PlacedModules)
        {
            foreach (PlacedConnector connector in module.Connectors)
            {
                if (context.PlacedModules.Any(other =>
                    other != module &&
                    other.Connectors.Any(otherConnector =>
                        otherConnector.Cell == connector.Cell + GetDirectionVector(connector.Side) &&
                        otherConnector.Side == GetOpposite(connector.Side))))
                {
                    connector.Used = true;
                }
            }
        }
    }

    private static void PruneUnreachableModules(BuildContext context)
    {
        if (context.EntryHall == null || context.EntryHall.GlobalCells.Count == 0)
        {
            return;
        }

        Vector2Int startCell = context.EntryHall.GlobalCells[0];
        HashSet<Vector2Int> reachableCells = new HashSet<Vector2Int>();
        Queue<Vector2Int> frontier = new Queue<Vector2Int>();
        frontier.Enqueue(startCell);
        reachableCells.Add(startCell);

        while (frontier.Count > 0)
        {
            Vector2Int current = frontier.Dequeue();

            foreach (Vector2Int direction in new[] { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left })
            {
                Vector2Int neighbor = current + direction;

                if (!context.OccupiedCells.Contains(neighbor) || reachableCells.Contains(neighbor))
                {
                    continue;
                }

                reachableCells.Add(neighbor);
                frontier.Enqueue(neighbor);
            }
        }

        List<PlacedModule> unreachableModules = context.PlacedModules
            .Where(module => module.GlobalCells.All(cell => !reachableCells.Contains(cell)))
            .ToList();

        foreach (PlacedModule module in unreachableModules)
        {
            context.PlacedModules.Remove(module);
        }

        context.OccupiedCells.RemoveWhere(cell => !reachableCells.Contains(cell));

        foreach (PlacedModule module in context.PlacedModules)
        {
            module.GlobalCells = module.GlobalCells.Where(reachableCells.Contains).ToList();
            module.Connectors = module.Connectors
                .Where(connector => reachableCells.Contains(connector.Cell) && reachableCells.Contains(connector.Cell + GetDirectionVector(connector.Side)))
                .ToList();
        }
    }

    private static bool IsCellInsideInnerDoorProtectedZone(Vector2Int cell)
    {
        return cell.y <= InnerDoorProtectedDepthCells && Mathf.Abs(cell.x) > 0 && Mathf.Abs(cell.x) <= InnerDoorProtectedHalfWidthCells;
    }

    private static void BuildGeometry(BuildContext context)
    {
        foreach (Vector2Int cell in context.OccupiedCells)
        {
            CreateFloorTile(context, cell);
        }

        BuildWalls(context);
        SealMissingDungeonWalls(context);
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
        Material grassMaterial = CreateMaterial(new Color(0.24f, 0.45f, 0.2f, 1f), "DungeonExteriorGrassRuntime");
        Material trunkMaterial = CreateMaterial(new Color(0.3f, 0.22f, 0.14f, 1f), "DungeonExteriorTrunkRuntime");
        Material leavesMaterial = CreateMaterial(new Color(0.18f, 0.36f, 0.18f, 1f), "DungeonExteriorLeavesRuntime");

        for (int i = 0; i < 42; i++)
        {
            Vector3 patchPosition = context.CaravanWorldPosition + new Vector3(
                Random.Range(-ExteriorFieldHalfWidth * context.TileSize * 0.95f, ExteriorFieldHalfWidth * context.TileSize * 0.95f),
                0f,
                Random.Range(-ExteriorFieldBackDepth * context.TileSize * 0.95f, ExteriorFieldForwardDepth * context.TileSize * 0.95f));

            if ((patchPosition - context.OuterDoorWorldPosition).sqrMagnitude < context.TileSize * context.TileSize * 2.2f)
            {
                continue;
            }

            CreatePrimitiveChild(context.Root, "GrassPatch", PrimitiveType.Cube, patchPosition + new Vector3(0f, 0.05f, 0f), new Vector3(Random.Range(1.2f, 2.8f), 0.06f, Random.Range(1.2f, 2.8f)), grassMaterial, true);
        }

        for (int i = 0; i < 12; i++)
        {
            Vector3 treePosition = context.CaravanWorldPosition + new Vector3(
                Random.Range(-ExteriorFieldHalfWidth * context.TileSize * 0.92f, ExteriorFieldHalfWidth * context.TileSize * 0.92f),
                0f,
                Random.Range(-ExteriorFieldBackDepth * context.TileSize * 0.92f, ExteriorFieldForwardDepth * context.TileSize * 0.92f));

            if ((treePosition - context.CaravanWorldPosition).sqrMagnitude < context.TileSize * context.TileSize * 3.5f ||
                (treePosition - context.OuterDoorWorldPosition).sqrMagnitude < context.TileSize * context.TileSize * 3f)
            {
                continue;
            }

            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trunk.name = "TreeTrunk";
            trunk.transform.SetParent(context.Root, false);
            trunk.transform.position = treePosition + new Vector3(0f, 1.2f, 0f);
            trunk.transform.localScale = new Vector3(0.65f, 2.4f, 0.65f);
            trunk.GetComponent<Renderer>().sharedMaterial = trunkMaterial;

            CreatePrimitiveChild(trunk.transform, "TreeLeavesA", PrimitiveType.Sphere, new Vector3(0f, 1.25f, 0f), new Vector3(2.6f, 2.1f, 2.6f), leavesMaterial, true);
            CreatePrimitiveChild(trunk.transform, "TreeLeavesB", PrimitiveType.Sphere, new Vector3(0.4f, 1.7f, -0.25f), new Vector3(1.7f, 1.4f, 1.7f), leavesMaterial, true);
            CreatePrimitiveChild(trunk.transform, "TreeLeavesC", PrimitiveType.Sphere, new Vector3(-0.35f, 1.55f, 0.35f), new Vector3(1.55f, 1.3f, 1.55f), leavesMaterial, true);
        }
    }

    private static void RebuildDungeonNavMesh()
    {
        NavMeshSurface surface = Object.FindAnyObjectByType<NavMeshSurface>();

        if (surface == null)
        {
            return;
        }

        Bounds bakeBounds;
        if (!TryGetDungeonNavMeshBounds(out bakeBounds))
        {
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.collectObjects = CollectObjects.All;
            surface.BuildNavMesh();
            return;
        }

        Vector3 padding = new Vector3(6f, 8f, 6f);
        bakeBounds.Expand(padding);
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.collectObjects = CollectObjects.Volume;
        surface.center = surface.transform.InverseTransformPoint(bakeBounds.center);
        surface.size = bakeBounds.size;
        surface.BuildNavMesh();
    }

    private static bool TryGetDungeonNavMeshBounds(out Bounds bakeBounds)
    {
        bakeBounds = default;
        GameObject generatedRoot = GameObject.Find(GeneratedRootName);
        GameObject caravanFloor = GameObject.Find("CaravanFloor");
        bool initialized = false;

        if (generatedRoot != null)
        {
            foreach (Collider collider in generatedRoot.GetComponentsInChildren<Collider>(true))
            {
                if (collider == null || !collider.enabled || collider.isTrigger)
                {
                    continue;
                }

                if (!initialized)
                {
                    bakeBounds = collider.bounds;
                    initialized = true;
                }
                else
                {
                    bakeBounds.Encapsulate(collider.bounds);
                }
            }
        }

        if (caravanFloor != null)
        {
            Collider caravanCollider = caravanFloor.GetComponent<Collider>();
            if (caravanCollider != null && caravanCollider.enabled && !caravanCollider.isTrigger)
            {
                if (!initialized)
                {
                    bakeBounds = caravanCollider.bounds;
                    initialized = true;
                }
                else
                {
                    bakeBounds.Encapsulate(caravanCollider.bounds);
                }
            }
        }

        return initialized;
    }

    private static void CreateDungeonDoorPair(BuildContext context)
    {
        Vector2Int innerDoorCell = GetInnerDoorCell(context);
        Vector2Int corridorDirection2D = GetSingleNeighborDirection(context, innerDoorCell);

        if (corridorDirection2D == Vector2Int.zero)
        {
            corridorDirection2D = Vector2Int.up;
        }

        Vector3 corridorForward = new Vector3(corridorDirection2D.x, 0f, corridorDirection2D.y).normalized;
        Vector3 innerCellCenter = GetCellCenter(context, innerDoorCell);
        context.InnerDoorWorldPosition = innerCellCenter - corridorForward * (context.TileSize * 0.5f - DungeonDoorFrameThickness * 0.5f);

        DungeonDoorInteractable outerDoor = CreateDungeonDoor(context, "OuterDungeonDoor", context.OuterDoorWorldPosition, Vector3.forward, context.ExteriorFloorMaterial, context.WallMaterial);
        DungeonDoorInteractable innerDoor = CreateDungeonDoor(context, "InnerDungeonDoor", context.InnerDoorWorldPosition, corridorForward, context.FloorMaterial, context.WallMaterial);

        if (outerDoor != null && innerDoor != null)
        {
            Vector3 outerArrival = context.OuterDoorWorldPosition + new Vector3(0f, 1.15f, -2.3f);
            Vector3 innerArrival = innerCellCenter + new Vector3(0f, 1.15f, 0f) + corridorForward * 0.85f;

            outerDoor.Configure("Enter Dungeon", innerArrival, corridorForward, innerDoor);
            innerDoor.Configure("Return Outside", outerArrival, Vector3.back, outerDoor);
        }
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

    private static void BuildWalls(BuildContext context)
    {
        Vector2Int[] directions =
        {
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right
        };

        foreach (Vector2Int cell in context.OccupiedCells)
        {
            foreach (Vector2Int direction in directions)
            {
                if (context.OccupiedCells.Contains(cell + direction))
                {
                    continue;
                }

                if (context.ExteriorCells.Contains(cell))
                {
                    continue;
                }

                context.BuiltWallKeys.Add(CreateWallKey(cell, direction));
                CreateWallSegment(context, cell, direction);
            }
        }
    }

    private static void BuildPropsAndTraps(BuildContext context)
    {
        List<PlacedModule> rooms = context.PlacedModules.Where(module => module.Kind == ModuleKind.Room).ToList();
        List<PlacedModule> hallways = context.PlacedModules.Where(module => module.Kind == ModuleKind.Hallway && module != context.EntryHall).ToList();

        foreach (PlacedModule room in rooms)
        {
            if (room.GlobalCells.Count >= 8 && !IsModuleInsideCaravanSafeRadius(context, room))
            {
                CreateRoomPillars(context, room);
            }
        }

        foreach (PlacedModule hallway in hallways)
        {
            if (!IsModuleInsideCaravanSafeRadius(context, hallway))
            {
                CreateHallwayTrap(context, hallway);
            }
        }

        if (rooms.Count > 0)
        {
            PlacedModule deepestRoom = rooms
                .Where(module => !IsModuleInsideCaravanSafeRadius(context, module))
                .OrderByDescending(module => module.AverageCell.y)
                .FirstOrDefault();

            if (deepestRoom != null)
            {
                CreatePitTrap(context, GetModuleCenter(context, deepestRoom), new Vector3(3.1f, 1.45f, 3.1f), "DepthPit");
            }
        }

        BuildDungeonDecorations(context, rooms, hallways);
    }

    private static void ValidateModulesAndMarkIssues(BuildContext context)
    {
        Dictionary<PlacedModule, HashSet<string>> moduleIssues = new Dictionary<PlacedModule, HashSet<string>>();
        Vector2Int[] directions =
        {
            Vector2Int.up,
            Vector2Int.right,
            Vector2Int.down,
            Vector2Int.left
        };

        foreach (PlacedModule module in context.PlacedModules)
        {
            foreach (Vector2Int cell in module.GlobalCells)
            {
                foreach (Vector2Int direction in directions)
                {
                    Vector2Int neighbor = cell + direction;
                    Side side = DirectionToSide(direction);

                    if (context.OccupiedCells.Contains(neighbor))
                    {
                        PlacedModule otherModule = GetModuleAtCell(context, neighbor);

                        if (otherModule == null || otherModule == module)
                        {
                            continue;
                        }

                        bool thisHasConnector = ModuleHasConnectorAt(module, cell, side);
                        bool otherHasConnector = ModuleHasConnectorAt(otherModule, neighbor, GetOpposite(side));

                        if (!(thisHasConnector && otherHasConnector))
                        {
                            AddModuleIssue(moduleIssues, module, $"Illegal {side} contact");
                        }

                        continue;
                    }

                    if (context.ExteriorCells.Contains(cell))
                    {
                        continue;
                    }

                    if (!context.BuiltWallKeys.Contains(CreateWallKey(cell, direction)))
                    {
                        AddModuleIssue(moduleIssues, module, $"Missing {side} wall");
                    }
                }
            }
        }

        foreach (KeyValuePair<PlacedModule, HashSet<string>> pair in moduleIssues)
        {
            if (pair.Value.Count == 0)
            {
                continue;
            }

            CreateModuleIssueMarker(context, pair.Key, string.Join("\n", pair.Value.Take(3)));
        }
    }

    private static void AddModuleIssue(Dictionary<PlacedModule, HashSet<string>> moduleIssues, PlacedModule module, string issue)
    {
        if (!moduleIssues.TryGetValue(module, out HashSet<string> issues))
        {
            issues = new HashSet<string>();
            moduleIssues[module] = issues;
        }

        issues.Add(issue);
    }

    private static void PopulateEncounters(BuildContext context, EnemyAI baseEnemy)
    {
        bool hunt=Resources.Load<MonsterDefinition>("Hunt/Scavenger") && Resources.Load<MonsterDefinition>("Hunt/Hound") && Resources.Load<MonsterDefinition>("Hunt/Brute");
        if (!hunt && RunManager.Instance != null && RunManager.Instance.EnemiesTemporarilyDisabled)
        {
            if (baseEnemy != null)
            {
                baseEnemy.gameObject.SetActive(false);
            }

            return;
        }

        List<PlacedModule> rooms = context.PlacedModules
            .Where(module => module.Kind == ModuleKind.Room && !IsModuleInsideCaravanSafeRadius(context, module))
            .OrderBy(module => module.AverageCell.y)
            .ToList();
        List<PlacedModule> nonEntryHallways = context.PlacedModules
            .Where(module => module.Kind == ModuleKind.Hallway && module != context.EntryHall && !IsModuleInsideCaravanSafeRadius(context, module))
            .OrderBy(module => module.AverageCell.y)
            .ToList();

        if (rooms.Count == 0)
        {
            return;
        }

        PlacedModule earlyRoom = rooms[Mathf.Clamp(0, 0, rooms.Count - 1)];
        PlacedModule midRoom = rooms[Mathf.Clamp(rooms.Count / 2, 0, rooms.Count - 1)];
        PlacedModule deepRoom = rooms[rooms.Count - 1];
        PlacedModule altRoom = rooms[Mathf.Clamp(rooms.Count - 2, 0, rooms.Count - 1)];
        PlacedModule pathModule = nonEntryHallways.Count > 0 ? nonEntryHallways[0] : earlyRoom;

        if(hunt)
        {
            baseEnemy.name="Legacy hunt template";
            baseEnemy.gameObject.SetActive(false);
            HuntSpawner.Place(Tribe.Scavenger,GetModuleCenter(context,pathModule),context.Root);
            HuntSpawner.Place(Tribe.Hound,GetRightPoint(context,midRoom),context.Root);
            HuntSpawner.Place(Tribe.Scavenger,GetLeftPoint(context,midRoom),context.Root);
            if(altRoom!=midRoom)HuntSpawner.Place(Tribe.Hound,GetRightPoint(context,altRoom),context.Root);
            HuntSpawner.Place(Tribe.Brute,GetLeftPoint(context,deepRoom),context.Root);
            SpawnGuardLoot(context,GetBackPoint(context,earlyRoom));
            Physics.SyncTransforms();
            string[] treasure={"Pouch","Goblet","Gem","Idol","Relic"};
            for(int i=0;i<rooms.Count;i++)
            {
                var item=Resources.Load<ItemDefinition>("Hunt/"+treasure[Random.Range(0,treasure.Length)]);
                if(item && HuntSpawner.Space(GetRightPoint(context,rooms[i]),.25f,.6f,out var at))
                    Object.Instantiate(item.worldPrefab,at+Vector3.up*.4f,Quaternion.identity,context.Root);
            }
            return;
        }

        if (pathModule != null)
        {
            ApplyEncounter(baseEnemy, EncounterType.EnemyNearCaravanReturnPath, context, pathModule);
        }
        ApplyEncounter(baseEnemy, EncounterType.BruteSkitterAmbush, context, midRoom);
        ApplyEncounter(baseEnemy, EncounterType.SkitterPairFlanking, context, altRoom);
        ApplyEncounter(baseEnemy, EncounterType.BruteGuardingLoot, context, deepRoom);
    }

    private static void ApplyEncounter(EnemyAI baseEnemy, EncounterType encounterType, BuildContext context, PlacedModule module)
    {
        Vector3 center = GetModuleCenter(context, module);
        Vector3 left = GetLeftPoint(context, module);
        Vector3 right = GetRightPoint(context, module);
        Vector3 back = GetBackPoint(context, module);

        switch (encounterType)
        {
            case EncounterType.BruteSkitterAmbush:
                SpawnEnemy(baseEnemy, EnemyAI.EnemyArchetype.Brute, center, "BruteAmbush");
                SpawnEnemy(baseEnemy, EnemyAI.EnemyArchetype.Skitter, right, "SkitterAmbush");
                break;

            case EncounterType.SkitterPairFlanking:
                SpawnEnemy(baseEnemy, EnemyAI.EnemyArchetype.Skitter, left, "SkitterFlankA");
                SpawnEnemy(baseEnemy, EnemyAI.EnemyArchetype.Skitter, right, "SkitterFlankB");
                break;

            case EncounterType.BruteGuardingLoot:
                SpawnEnemy(baseEnemy, EnemyAI.EnemyArchetype.Brute, center, "BruteGuard");
                SpawnGuardLoot(context, back);
                break;

            default:
                SpawnEnemy(baseEnemy, EnemyAI.EnemyArchetype.Brute, center, "PathBrute");
                if (module.Kind == ModuleKind.Hallway)
                {
                    SpawnEnemy(baseEnemy, EnemyAI.EnemyArchetype.Skitter, back, "PathSkitter");
                }
                break;
        }
    }

    private static void SpawnEnemy(EnemyAI baseEnemy, EnemyAI.EnemyArchetype archetype, Vector3 position, string enemyName)
    {
        Vector3 spawnPosition = GetSupportedSpawnPosition(position);
        EnemyAI targetEnemy;

        if (baseEnemy != null && baseEnemy.name == "Enemy")
        {
            targetEnemy = baseEnemy;
            targetEnemy.transform.position = spawnPosition;
            targetEnemy.transform.rotation = Quaternion.identity;
        }
        else
        {
            GameObject clone = Object.Instantiate(baseEnemy.gameObject, spawnPosition, Quaternion.identity, GameObject.Find(GeneratedRootName).transform);
            targetEnemy = clone.GetComponent<EnemyAI>();
        }

        if (targetEnemy == null)
        {
            return;
        }

        targetEnemy.name = enemyName;
        targetEnemy.ConfigureArchetype(archetype);
        targetEnemy.player = GameObject.FindGameObjectWithTag("Player")?.transform;
        targetEnemy.transform.SetParent(GameObject.Find(GeneratedRootName).transform, true);

        NavMeshAgent agent = targetEnemy.GetComponent<NavMeshAgent>();

        if (agent != null && agent.enabled)
        {
            agent.radius = Mathf.Max(0.18f, agent.radius * 0.8f);
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
            agent.Warp(spawnPosition);
        }

        SnapEnemyAboveFloor(targetEnemy, spawnPosition);
        IgnoreEnemyCollisions(targetEnemy);
    }

    private static void SpawnGuardLoot(BuildContext context, Vector3 position)
    {
        if (!context.PlacedWayfarer && Resources.Load<GameObject>("Loadout/WayfarerPickup") is GameObject sword)
        {
            Object.Instantiate(sword, position + Vector3.up * .88f, Quaternion.identity, context.Root);
            context.PlacedWayfarer = true;
        }
        Inventory inventory = Object.FindAnyObjectByType<Inventory>();

        if (inventory == null || inventory.lootPrefab == null)
        {
            return;
        }

        for (int index = 0; index < 2; index++)
        {
            Vector3 spawnPosition = position + new Vector3(index * 0.8f - 0.4f, 0.45f, 0f);
            GameObject lootObject = Object.Instantiate(inventory.lootPrefab, spawnPosition, Quaternion.identity, context.Root);
            LootItem loot = lootObject.GetComponent<LootItem>();

            if (loot != null)
            {
                loot.SetData(new LootItemData("Guarded Part", Random.Range(11, 17), 1f));
            }
        }
    }

    private static void CreateRoomPillars(BuildContext context, PlacedModule room)
    {
        Vector3 center = GetModuleCenter(context, room);
        Vector3 a = center + new Vector3(-1.3f, 0f, -1.1f);
        Vector3 b = center + new Vector3(1.3f, 0f, 1.1f);
        if (!IsNearPit(context, a))
        {
            CreatePillar(context, a, new Vector3(0.95f, PillarHeight, 0.95f));
        }
        if (!IsNearPit(context, b))
        {
            CreatePillar(context, b, new Vector3(0.95f, PillarHeight, 0.95f));
        }
    }

    private static void BuildDungeonDecorations(BuildContext context, List<PlacedModule> rooms, List<PlacedModule> hallways)
    {
        foreach (PlacedModule room in rooms.Where(module => !IsModuleInsideCaravanSafeRadius(context, module)))
        {
            DecorateModuleWalls(context, room, 1, 3, true);
            DecorateModuleFloor(context, room, Random.Range(1, 4));
        }

        foreach (PlacedModule hallway in hallways.Where(module => !IsModuleInsideCaravanSafeRadius(context, module)))
        {
            DecorateModuleWalls(context, hallway, 0, 2, false);

            if (Random.value < 0.55f)
            {
                DecorateModuleFloor(context, hallway, 1);
            }
        }
    }

    private static void DecorateModuleWalls(BuildContext context, PlacedModule module, int minimumTorches, int maximumTorches, bool allowBanner)
    {
        List<(Vector3 position, Quaternion rotation)> wallAnchors = GetWallDecorationAnchors(context, module);

        if (wallAnchors.Count == 0)
        {
            return;
        }

        Shuffle(wallAnchors);
        int torchCount = Mathf.Clamp(Random.Range(minimumTorches, maximumTorches + 1), 0, wallAnchors.Count);

        for (int i = 0; i < torchCount; i++)
        {
            InstantiateDecorationPrefab(context, "DungeonWallTorch", wallAnchors[i].position, wallAnchors[i].rotation);
        }

        if (allowBanner && wallAnchors.Count > torchCount && Random.value < 0.65f)
        {
            int bannerIndex = Mathf.Clamp(torchCount, 0, wallAnchors.Count - 1);
            InstantiateDecorationPrefab(context, "DungeonBanner", wallAnchors[bannerIndex].position + new Vector3(0f, -0.2f, 0f), wallAnchors[bannerIndex].rotation);
        }
    }

    private static void DecorateModuleFloor(BuildContext context, PlacedModule module, int clutterCount)
    {
        string[] options =
        {
            "DungeonCrateStack",
            "DungeonRubblePile"
        };

        List<Vector2Int> candidateCells = module.GlobalCells
            .Where(cell => CountOccupiedNeighbors(context, cell) >= 2)
            .Where(cell => context.FloorTiles.ContainsKey(cell))
            .Where(cell => !context.PitCells.Contains(cell))
            .OrderBy(_ => Random.value)
            .ToList();

        int placed = 0;

        foreach (Vector2Int cell in candidateCells)
        {
            if (placed >= clutterCount)
            {
                break;
            }

            Vector3 position = GetCellCenter(context, cell) + new Vector3(Random.Range(-0.75f, 0.75f), 0f, Random.Range(-0.75f, 0.75f));

            if (Vector3.Distance(position, context.InnerDoorWorldPosition) < context.TileSize * 1.6f)
            {
                continue;
            }

            if (IsNearPit(context, position) || !TryGetSolidFloorSupportY(context, position, out _))
            {
                continue;
            }

            InstantiateDecorationPrefab(context, options[Random.Range(0, options.Length)], position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            placed++;
        }
    }

    private static List<(Vector3 position, Quaternion rotation)> GetWallDecorationAnchors(BuildContext context, PlacedModule module)
    {
        List<(Vector3 position, Quaternion rotation)> anchors = new List<(Vector3 position, Quaternion rotation)>();
        Vector2Int[] directions =
        {
            Vector2Int.up,
            Vector2Int.right,
            Vector2Int.down,
            Vector2Int.left
        };

        foreach (Vector2Int cell in module.GlobalCells.OrderBy(_ => Random.value))
        {
            foreach (Vector2Int direction in directions.OrderBy(_ => Random.value))
            {
                Vector2Int neighbor = cell + direction;

                if (context.OccupiedCells.Contains(neighbor) || context.ExteriorCells.Contains(cell))
                {
                    continue;
                }

                Vector3 inward = new Vector3(-direction.x, 0f, -direction.y);
                Vector3 wallPosition = GetCellCenter(context, cell) + new Vector3(direction.x * context.TileSize * 0.5f, 0f, direction.y * context.TileSize * 0.5f);
                wallPosition += inward * 0.14f;
                anchors.Add((wallPosition, Quaternion.LookRotation(inward)));
            }
        }

        return anchors;
    }

    private static GameObject InstantiateDecorationPrefab(BuildContext context, string prefabName, Vector3 position, Quaternion rotation)
    {
        GameObject prefab = Resources.Load<GameObject>(DecorResourceRoot + prefabName);

        GameObject instance;

        if (prefab == null)
        {
            instance = CreateFallbackDecoration(context, prefabName, position, rotation);
        }
        else
        {
            instance = Object.Instantiate(prefab, position, rotation, context.Root);
        }

        EnsureDecorationLighting(instance, prefabName);
        return instance;
    }

    private static GameObject CreateFallbackDecoration(BuildContext context, string prefabName, Vector3 position, Quaternion rotation)
    {
        GameObject root = new GameObject(prefabName);
        root.transform.SetParent(context.Root, false);
        root.transform.position = position;
        root.transform.rotation = rotation;

        Material woodMaterial = CreateMaterial(new Color(0.29f, 0.2f, 0.12f, 1f), $"{prefabName}_WoodRuntime");
        Material metalMaterial = CreateMaterial(new Color(0.43f, 0.42f, 0.39f, 1f), $"{prefabName}_MetalRuntime");
        Material clothMaterial = CreateMaterial(new Color(0.36f, 0.18f, 0.14f, 1f), $"{prefabName}_ClothRuntime");
        Material flameMaterial = CreateMaterial(new Color(1f, 0.78f, 0.42f, 1f), $"{prefabName}_FlameRuntime");

        switch (prefabName)
        {
            case "DungeonWallTorch":
                CreatePrimitiveChild(root.transform, "Backplate", PrimitiveType.Cube, new Vector3(0f, 1.55f, -0.04f), new Vector3(0.28f, 0.56f, 0.08f), context.WallMaterial, true);
                CreatePrimitiveChild(root.transform, "Bracket", PrimitiveType.Cube, new Vector3(0f, 1.54f, 0.12f), new Vector3(0.14f, 0.12f, 0.34f), woodMaterial, true);
                CreatePrimitiveChild(root.transform, "Cup", PrimitiveType.Sphere, new Vector3(0f, 2.01f, 0.24f), new Vector3(0.2f, 0.16f, 0.2f), metalMaterial, true);
                CreatePrimitiveChild(root.transform, "Flame", PrimitiveType.Sphere, new Vector3(0f, 2.22f, 0.24f), new Vector3(0.2f, 0.28f, 0.2f), flameMaterial, true);
                Light torchLight = root.AddComponent<Light>();
                torchLight.type = LightType.Point;
                torchLight.range = 7.5f;
                torchLight.intensity = 4.2f;
                torchLight.color = new Color(1f, 0.74f, 0.42f);
                torchLight.shadows = LightShadows.None;
                torchLight.transform.localPosition = new Vector3(0f, 2.18f, 0.24f);
                break;

            case "DungeonBanner":
                CreatePrimitiveChild(root.transform, "Beam", PrimitiveType.Cube, new Vector3(0f, 2.32f, -0.02f), new Vector3(0.86f, 0.08f, 0.08f), woodMaterial, true);
                CreatePrimitiveChild(root.transform, "Cloth", PrimitiveType.Cube, new Vector3(0f, 1.72f, 0.02f), new Vector3(0.7f, 0.9f, 0.03f), clothMaterial, true);
                break;

            case "DungeonUrn":
                CreatePrimitiveChild(root.transform, "Body", PrimitiveType.Cylinder, new Vector3(0f, 0.5f, 0f), new Vector3(0.34f, 0.52f, 0.34f), context.PillarMaterial, true);
                CreatePrimitiveChild(root.transform, "Lid", PrimitiveType.Sphere, new Vector3(0f, 1.18f, 0f), new Vector3(0.24f, 0.1f, 0.24f), metalMaterial, true);
                break;

            case "DungeonCrateStack":
                CreatePrimitiveChild(root.transform, "CrateBase", PrimitiveType.Cube, new Vector3(-0.08f, 0.32f, 0f), new Vector3(0.72f, 0.64f, 0.72f), woodMaterial, true);
                CreatePrimitiveChild(root.transform, "CrateTop", PrimitiveType.Cube, new Vector3(0.22f, 0.86f, -0.05f), new Vector3(0.54f, 0.52f, 0.54f), woodMaterial, true);
                break;

            case "DungeonFloorBrazier":
                CreatePrimitiveChild(root.transform, "Base", PrimitiveType.Cylinder, new Vector3(0f, 0.12f, 0f), new Vector3(0.34f, 0.12f, 0.34f), context.PillarMaterial, true);
                CreatePrimitiveChild(root.transform, "Bowl", PrimitiveType.Sphere, new Vector3(0f, 0.88f, 0f), new Vector3(0.5f, 0.18f, 0.5f), metalMaterial, true);
                CreatePrimitiveChild(root.transform, "Flame", PrimitiveType.Sphere, new Vector3(0f, 1.1f, 0f), new Vector3(0.26f, 0.36f, 0.26f), flameMaterial, true);
                Light brazierLight = root.AddComponent<Light>();
                brazierLight.type = LightType.Point;
                brazierLight.range = 8.5f;
                brazierLight.intensity = 4.8f;
                brazierLight.color = new Color(1f, 0.63f, 0.3f);
                brazierLight.shadows = LightShadows.None;
                brazierLight.transform.localPosition = new Vector3(0f, 1.08f, 0f);
                break;

            default:
                CreatePrimitiveChild(root.transform, "RubbleA", PrimitiveType.Cube, new Vector3(-0.12f, 0.14f, 0.04f), new Vector3(0.42f, 0.28f, 0.36f), context.WallMaterial, true);
                CreatePrimitiveChild(root.transform, "RubbleB", PrimitiveType.Cube, new Vector3(0.13f, 0.09f, -0.15f), new Vector3(0.28f, 0.18f, 0.32f), context.PillarMaterial, true);
                break;
        }

        return root;
    }

    private static void CreateHallwayTrap(BuildContext context, PlacedModule hallway)
    {
        Vector3 center = GetModuleCenter(context, hallway);
        if (Random.value < 0.5f)
        {
            CreateTripwireTrap(context, hallway, center, !IsHallwayWiderOnX(hallway), $"Tripwire_{hallway.Template.Name}");
        }
        else
        {
            CreatePitTrap(context, center, new Vector3(2.7f, 1.3f, 2.1f), $"PitTrap_{hallway.Template.Name}");
        }
    }

    private static void CreateFloorTile(BuildContext context, Vector2Int cell)
    {
        GameObject floorTile = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floorTile.name = $"Floor_{cell.x}_{cell.y}";
        floorTile.transform.SetParent(context.Root, false);
        floorTile.transform.position = GetCellCenter(context, cell) + new Vector3(0f, FloorHeight * 0.5f, 0f);
        floorTile.transform.localScale = new Vector3(context.TileSize, FloorHeight, context.TileSize);
        floorTile.GetComponent<Renderer>().sharedMaterial = context.ExteriorCells.Contains(cell) ? context.ExteriorFloorMaterial : context.FloorMaterial;
        context.FloorTiles[cell] = floorTile;
    }

    private static void CreateWallSegment(BuildContext context, Vector2Int cell, Vector2Int direction)
    {
        Vector3 center = GetCellCenter(context, cell);
        Vector3 offset;
        Vector3 scale;

        if (direction == Vector2Int.up || direction == Vector2Int.down)
        {
            offset = new Vector3(0f, WallHeight * 0.5f, direction.y * context.TileSize * 0.5f);
            scale = new Vector3(context.TileSize, WallHeight, WallThickness);
        }
        else
        {
            offset = new Vector3(direction.x * context.TileSize * 0.5f, WallHeight * 0.5f, 0f);
            scale = new Vector3(WallThickness, WallHeight, context.TileSize);
        }

        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = $"Wall_{cell.x}_{cell.y}_{direction.x}_{direction.y}";
        wall.transform.SetParent(context.Root, false);
        wall.transform.position = center + offset;
        wall.transform.localScale = scale;
        wall.GetComponent<Renderer>().sharedMaterial = context.WallMaterial;

        NavMeshObstacle obstacle = wall.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.carving = true;
    }

    private static void CreatePillar(BuildContext context, Vector3 position, Vector3 scale)
    {
        if (IsNearPit(context, position) || !TryGetSolidFloorSupportY(context, position, out float supportY))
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

    private static void SealMissingDungeonWalls(BuildContext context)
    {
        Vector2Int[] directions =
        {
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right
        };

        foreach (PlacedModule module in context.PlacedModules)
        {
            foreach (Vector2Int cell in module.GlobalCells)
            {
                foreach (Vector2Int direction in directions)
                {
                    if (context.OccupiedCells.Contains(cell + direction))
                    {
                        continue;
                    }

                    if (context.ExteriorCells.Contains(cell))
                    {
                        continue;
                    }

                    string key = CreateWallKey(cell, direction);
                    if (context.BuiltWallKeys.Contains(key))
                    {
                        continue;
                    }

                    context.BuiltWallKeys.Add(key);
                    CreateWallSegment(context, cell, direction);
                }
            }
        }
    }

    private static void CreateSpikeTrap(BuildContext context, Vector3 center, Vector3 plateScale, string trapName)
    {
        GameObject plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        plate.name = trapName;
        plate.transform.SetParent(context.Root, false);
        plate.transform.position = center + new Vector3(0f, 0.018f, 0f);
        plate.transform.localScale = new Vector3(plateScale.x, 0.03f, plateScale.z);
        plate.GetComponent<Renderer>().sharedMaterial = context.FloorMaterial;
        plate.GetComponent<BoxCollider>().isTrigger = true;

        CreatePrimitiveChild(plate.transform, "SpikeWell", PrimitiveType.Cube, new Vector3(0f, -0.045f, 0f), new Vector3(plateScale.x * 0.88f, 0.08f, plateScale.z * 0.78f), context.PitMaterial, true);
        CreatePrimitiveChild(plate.transform, "FrameNorth", PrimitiveType.Cube, new Vector3(0f, -0.004f, plateScale.z * 0.41f), new Vector3(plateScale.x * 0.98f, 0.03f, 0.08f), context.WallMaterial, true);
        CreatePrimitiveChild(plate.transform, "FrameSouth", PrimitiveType.Cube, new Vector3(0f, -0.004f, -plateScale.z * 0.41f), new Vector3(plateScale.x * 0.98f, 0.03f, 0.08f), context.WallMaterial, true);
        CreatePrimitiveChild(plate.transform, "FrameEast", PrimitiveType.Cube, new Vector3(plateScale.x * 0.43f, -0.004f, 0f), new Vector3(0.08f, 0.03f, plateScale.z * 0.78f), context.WallMaterial, true);
        CreatePrimitiveChild(plate.transform, "FrameWest", PrimitiveType.Cube, new Vector3(-plateScale.x * 0.43f, -0.004f, 0f), new Vector3(0.08f, 0.03f, plateScale.z * 0.78f), context.WallMaterial, true);

        DungeonTrap trap = plate.AddComponent<DungeonTrap>();
        trap.Configure(DungeonTrap.TrapType.Spike, 12, 0.9f, "Spikes tore into you.");

        Vector3[] spikePositions =
        {
            new Vector3(-0.82f, 0.015f, -0.38f),
            new Vector3(0f, 0.03f, -0.05f),
            new Vector3(0.82f, 0.015f, 0.34f),
            new Vector3(-0.24f, 0.025f, 0.5f),
            new Vector3(0.38f, 0.02f, -0.55f)
        };

        foreach (Vector3 spikePosition in spikePositions)
        {
            CreateSpikeVisual(
                plate.transform,
                spikePosition,
                new Vector3(0.18f, 0.8f, 0.18f),
                context.SpikeMaterial);
        }
    }

    private static void CreateTripwireTrap(BuildContext context, PlacedModule hallway, Vector3 center, bool alongX, string trapName)
    {
        GameObject root = new GameObject(trapName);
        root.transform.SetParent(context.Root, false);
        root.transform.position = center;

        float wireHeight = 0.42f;
        Vector3 axis = alongX ? Vector3.right : Vector3.forward;
        Vector3 sampleOrigin = center + new Vector3(0f, wireHeight, 0f);
        float negativeDistance;
        float positiveDistance;
        Vector3 localCenterOffset = Vector3.zero;

        if (!TryMeasureWallSpan(sampleOrigin, axis, context.TileSize * 6f, out negativeDistance, out positiveDistance))
        {
            negativeDistance = alongX ? context.TileSize * 0.48f : context.TileSize * 0.12f;
            positiveDistance = alongX ? context.TileSize * 0.48f : context.TileSize * 0.12f;
        }

        localCenterOffset = axis * ((positiveDistance - negativeDistance) * 0.5f);
        float span = Mathf.Max(0.5f, negativeDistance + positiveDistance);
        Vector3 wireScale = alongX
            ? new Vector3(span, 0.02f, 0.02f)
            : new Vector3(0.02f, 0.02f, span);
        CreatePrimitiveChild(root.transform, "TripwireVisual", PrimitiveType.Cube, localCenterOffset + new Vector3(0f, wireHeight, 0f), wireScale, context.TripwireMaterial, true);

        GameObject trigger = GameObject.CreatePrimitive(PrimitiveType.Cube);
        trigger.name = "TripwireTrigger";
        trigger.transform.SetParent(root.transform, false);
        trigger.transform.localPosition = localCenterOffset + new Vector3(0f, 0.55f, 0f);
        trigger.transform.localScale = alongX
            ? new Vector3(Mathf.Max(0.75f, span), 1f, 0.38f)
            : new Vector3(0.38f, 1f, Mathf.Max(0.75f, span));
        trigger.GetComponent<BoxCollider>().isTrigger = true;
        trigger.GetComponent<Renderer>().enabled = false;

        DungeonTrap trap = trigger.AddComponent<DungeonTrap>();
        trap.Configure(DungeonTrap.TrapType.Tripwire, 10, 1.3f, "Tripwire snapped underfoot.");
    }

    private static void CreatePitTrap(BuildContext context, Vector3 center, Vector3 size, string trapName)
    {
        List<Vector2Int> carvedCells = RemoveFloorTilesOverlappingArea(context, center, size);

        if (carvedCells.Count == 0)
        {
            Vector2Int nearestCell = context.OccupiedCells
                .OrderBy(cell => Vector3.Distance(GetCellCenter(context, cell), center))
                .FirstOrDefault();

            carvedCells.Add(nearestCell);
            if (context.FloorTiles.TryGetValue(nearestCell, out GameObject nearestFloor) && nearestFloor != null)
            {
                Object.Destroy(nearestFloor);
                context.FloorTiles.Remove(nearestCell);
            }
        }

        int minX = carvedCells.Min(cell => cell.x);
        int maxX = carvedCells.Max(cell => cell.x);
        int minZ = carvedCells.Min(cell => cell.y);
        int maxZ = carvedCells.Max(cell => cell.y);
        foreach (Vector2Int cell in carvedCells)
        {
            context.PitCells.Add(cell);
        }
        Vector3 holeCenter = context.Origin + new Vector3((minX + maxX) * 0.5f * context.TileSize, 0f, (minZ + maxZ) * 0.5f * context.TileSize);
        Vector3 holeSize = new Vector3((maxX - minX + 1) * context.TileSize, size.y, (maxZ - minZ + 1) * context.TileSize);

        GameObject root = new GameObject(trapName);
        root.transform.SetParent(context.Root, false);
        root.transform.position = holeCenter;

        GameObject pitBottom = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pitBottom.name = "PitBottom";
        pitBottom.transform.SetParent(root.transform, false);
        pitBottom.transform.localPosition = new Vector3(0f, -2.6f, 0f);
        pitBottom.transform.localScale = new Vector3(holeSize.x, 0.3f, holeSize.z);
        pitBottom.GetComponent<Renderer>().sharedMaterial = context.PitMaterial;

        CreatePrimitiveChild(root.transform, "PitNorthWall", PrimitiveType.Cube, new Vector3(0f, -1.25f, holeSize.z * 0.5f), new Vector3(holeSize.x, 2.6f, 0.2f), context.WallMaterial);
        CreatePrimitiveChild(root.transform, "PitSouthWall", PrimitiveType.Cube, new Vector3(0f, -1.25f, -holeSize.z * 0.5f), new Vector3(holeSize.x, 2.6f, 0.2f), context.WallMaterial);
        CreatePrimitiveChild(root.transform, "PitEastWall", PrimitiveType.Cube, new Vector3(holeSize.x * 0.5f, -1.25f, 0f), new Vector3(0.2f, 2.6f, holeSize.z), context.WallMaterial);
        CreatePrimitiveChild(root.transform, "PitWestWall", PrimitiveType.Cube, new Vector3(-holeSize.x * 0.5f, -1.25f, 0f), new Vector3(0.2f, 2.6f, holeSize.z), context.WallMaterial);

        GameObject trigger = GameObject.CreatePrimitive(PrimitiveType.Cube);
        trigger.name = "PitTrigger";
        trigger.transform.SetParent(root.transform, false);
        trigger.transform.localPosition = new Vector3(0f, -1.15f, 0f);
        trigger.transform.localScale = new Vector3(holeSize.x * 0.84f, 2.4f, holeSize.z * 0.84f);
        trigger.GetComponent<BoxCollider>().isTrigger = true;
        trigger.GetComponent<Renderer>().enabled = false;

        DungeonTrap trap = trigger.AddComponent<DungeonTrap>();
        trap.Configure(DungeonTrap.TrapType.Pit, 18, 1f, "You slipped into a pit.");

        CreatePitFalseFloor(root.transform, context, holeSize);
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

    private static bool IsNearPit(BuildContext context, Vector3 position)
    {
        if (context.PitCells.Count == 0)
        {
            return false;
        }

        float threshold = context.TileSize * 0.7f;
        float thresholdSqr = threshold * threshold;

        foreach (Vector2Int pitCell in context.PitCells)
        {
            Vector3 pitCenter = GetCellCenter(context, pitCell);
            Vector2 delta = new Vector2(position.x - pitCenter.x, position.z - pitCenter.z);
            if (delta.sqrMagnitude <= thresholdSqr)
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryMeasureWallSpan(Vector3 center, Vector3 axis, float maxDistance, out float negativeDistance, out float positiveDistance)
    {
        negativeDistance = MeasureWallDistance(center, -axis, maxDistance);
        positiveDistance = MeasureWallDistance(center, axis, maxDistance);
        return negativeDistance > 0f && positiveDistance > 0f;
    }

    private static float MeasureWallDistance(Vector3 origin, Vector3 direction, float maxDistance)
    {
        RaycastHit[] hits = Physics.RaycastAll(origin, direction, maxDistance, ~0, QueryTriggerInteraction.Ignore);
        if (hits.Length == 0)
        {
            return -1f;
        }

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null || hit.collider.isTrigger)
            {
                continue;
            }

            string name = hit.collider.gameObject.name;
            if (name.Contains("Wall"))
            {
                return Mathf.Max(0.25f, hit.distance - WallThickness * 0.5f);
            }
        }

        return -1f;
    }

    private static void CreatePitFalseFloor(Transform pitRoot, BuildContext context, Vector3 holeSize)
    {
        GameObject fakeFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        fakeFloor.name = "FakePitFloor";
        fakeFloor.transform.SetParent(pitRoot, false);
        float coverThickness = FloorHeight;
        fakeFloor.transform.localPosition = new Vector3(0f, coverThickness * 0.5f, 0f);
        fakeFloor.transform.localScale = new Vector3(holeSize.x * 0.992f, coverThickness, holeSize.z * 0.992f);
        fakeFloor.GetComponent<Renderer>().sharedMaterial = context.FloorMaterial;

        CollapsingFloorCover collapsingFloor = fakeFloor.AddComponent<CollapsingFloorCover>();
        collapsingFloor.Configure(0.1f, 0.25f);
    }

    private static List<Vector2Int> RemoveFloorTilesOverlappingArea(BuildContext context, Vector3 center, Vector3 size)
    {
        List<Vector2Int> cellsToRemove = new List<Vector2Int>();
        Bounds pitBounds = new Bounds(center + new Vector3(0f, FloorHeight * 0.5f, 0f), new Vector3(size.x * 1.06f, 1f, size.z * 1.06f));

        foreach (KeyValuePair<Vector2Int, GameObject> pair in context.FloorTiles)
        {
            if (pair.Value == null)
            {
                cellsToRemove.Add(pair.Key);
                continue;
            }

            Collider collider = pair.Value.GetComponent<Collider>();
            Bounds floorBounds = collider != null
                ? collider.bounds
                : new Bounds(pair.Value.transform.position, pair.Value.transform.localScale);

            if (pitBounds.Intersects(floorBounds))
            {
                Object.Destroy(pair.Value);
                cellsToRemove.Add(pair.Key);
            }
        }

        foreach (Vector2Int cell in cellsToRemove)
        {
            context.FloorTiles.Remove(cell);
        }

        return cellsToRemove;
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
            Object.Destroy(child.GetComponent<Collider>());
        }
    }

    private static void CreateModuleIssueMarker(BuildContext context, PlacedModule module, string issueText)
    {
        Vector3 center = GetModuleCenter(context, module);
        GameObject markerRoot = new GameObject($"Issue_{module.Template.Name}");
        markerRoot.transform.SetParent(context.Root, false);
        markerRoot.transform.position = center + new Vector3(0f, 0.1f, 0f);

        GameObject beacon = GameObject.CreatePrimitive(PrimitiveType.Cube);
        beacon.name = "IssueBeacon";
        beacon.transform.SetParent(markerRoot.transform, false);
        beacon.transform.localPosition = new Vector3(0f, 2.2f, 0f);
        beacon.transform.localScale = new Vector3(0.26f, 4.4f, 0.26f);
        beacon.GetComponent<Renderer>().sharedMaterial = CreateMaterial(new Color(0.82f, 0.08f, 0.08f, 1f), "DungeonIssueBeaconRuntime");
        Object.Destroy(beacon.GetComponent<Collider>());

        GameObject labelObject = new GameObject("IssueLabel");
        labelObject.transform.SetParent(markerRoot.transform, false);
        labelObject.transform.localPosition = new Vector3(0f, 4.75f, 0f);
        TextMeshPro label = labelObject.AddComponent<TextMeshPro>();
        label.text = $"{module.Template.Name}\n{issueText}";
        label.fontSize = 3.2f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(1f, 0.35f, 0.35f, 1f);
        label.outlineWidth = 0.18f;
        label.outlineColor = Color.black;
        label.transform.localScale = Vector3.one * 0.45f;
        label.textWrappingMode = TextWrappingModes.NoWrap;
    }

    private static string CreateWallKey(Vector2Int cell, Vector2Int direction)
    {
        return $"{cell.x},{cell.y}:{direction.x},{direction.y}";
    }

    private static PlacedModule GetModuleAtCell(BuildContext context, Vector2Int cell)
    {
        return context.PlacedModules.FirstOrDefault(module => module.GlobalCells.Contains(cell));
    }

    private static bool ModuleHasConnectorAt(PlacedModule module, Vector2Int cell, Side side)
    {
        return module.Connectors.Any(connector => connector.Cell == cell && connector.Side == side);
    }

    private static Side DirectionToSide(Vector2Int direction)
    {
        if (direction == Vector2Int.up)
        {
            return Side.North;
        }

        if (direction == Vector2Int.right)
        {
            return Side.East;
        }

        if (direction == Vector2Int.down)
        {
            return Side.South;
        }

        return Side.West;
    }

    private static void CreateSpikeVisual(Transform parent, Vector3 localPosition, Vector3 localScale, Material material)
    {
        GameObject spike = new GameObject("Spike");
        spike.transform.SetParent(parent, false);
        spike.transform.localPosition = localPosition;
        spike.transform.localScale = localScale;

        MeshFilter meshFilter = spike.AddComponent<MeshFilter>();
        meshFilter.sharedMesh = CreatePyramidMesh();

        MeshRenderer meshRenderer = spike.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = material;
    }

    private static Mesh CreatePyramidMesh()
    {
        Mesh mesh = new Mesh
        {
            name = "DungeonSpikePyramid"
        };

        Vector3[] vertices =
        {
            new Vector3(0f, 1f, 0f),
            new Vector3(-0.5f, 0f, -0.5f),
            new Vector3(0.5f, 0f, -0.5f),
            new Vector3(0.5f, 0f, 0.5f),
            new Vector3(-0.5f, 0f, 0.5f)
        };

        int[] triangles =
        {
            0, 1, 2,
            0, 2, 3,
            0, 3, 4,
            0, 4, 1,
            1, 4, 3,
            1, 3, 2
        };

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void EnsureDecorationLighting(GameObject instance, string prefabName)
    {
        if (instance == null)
        {
            return;
        }

        if (prefabName == "DungeonWallTorch")
        {
            Vector3 lightPosition = new Vector3(0f, 2.18f, 0.24f);
            Transform flame = instance.transform.Find("FlameCore");
            if (flame != null)
            {
                lightPosition = instance.transform.InverseTransformPoint(flame.position);
            }

            EnsurePointLight(instance, lightPosition, 7.5f, 4.2f, new Color(1f, 0.74f, 0.42f));
        }
        else if (prefabName == "DungeonFloorBrazier")
        {
            Vector3 lightPosition = new Vector3(0f, 1.1f, 0f);
            Transform flame = instance.transform.Find("FlameA");
            if (flame == null)
            {
                flame = instance.transform.Find("Flame");
            }

            if (flame != null)
            {
                lightPosition = instance.transform.InverseTransformPoint(flame.position);
            }

            EnsurePointLight(instance, lightPosition, 8.5f, 4.8f, new Color(1f, 0.63f, 0.3f));
        }
    }

    private static void EnsurePointLight(GameObject root, Vector3 localPosition, float range, float intensity, Color color)
    {
        Light existingLight = root.GetComponentInChildren<Light>();

        if (existingLight == null)
        {
            GameObject lightRoot = new GameObject("RuntimeLight");
            lightRoot.transform.SetParent(root.transform, false);
            lightRoot.transform.localPosition = localPosition;
            existingLight = lightRoot.AddComponent<Light>();
        }

        existingLight.type = LightType.Point;
        existingLight.range = range;
        existingLight.intensity = intensity;
        existingLight.color = color;
        existingLight.shadows = LightShadows.None;
    }

    private static void Shuffle<T>(IList<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int swapIndex = Random.Range(0, i + 1);
            (list[i], list[swapIndex]) = (list[swapIndex], list[i]);
        }
    }

    private static Vector3 GetModuleCenter(BuildContext context, PlacedModule module)
    {
        Vector2 average = module.AverageCell;
        return context.Origin + new Vector3(average.x * context.TileSize, 0.2f, average.y * context.TileSize);
    }

    private static Vector3 GetLeftPoint(BuildContext context, PlacedModule module)
    {
        Vector2Int leftCell = module.GlobalCells.OrderBy(cell => cell.x).ThenByDescending(cell => cell.y).First();
        return GetCellCenter(context, leftCell) + new Vector3(-0.75f, 0.2f, 0f);
    }

    private static Vector3 GetRightPoint(BuildContext context, PlacedModule module)
    {
        Vector2Int rightCell = module.GlobalCells.OrderByDescending(cell => cell.x).ThenByDescending(cell => cell.y).First();
        return GetCellCenter(context, rightCell) + new Vector3(0.75f, 0.2f, 0f);
    }

    private static Vector3 GetBackPoint(BuildContext context, PlacedModule module)
    {
        Vector2Int backCell = module.GlobalCells.OrderByDescending(cell => cell.y).ThenBy(cell => cell.x).First();
        return GetCellCenter(context, backCell) + new Vector3(0f, 0.2f, 0.9f);
    }

    private static bool IsHallwayWiderOnX(PlacedModule hallway)
    {
        int minX = hallway.GlobalCells.Min(cell => cell.x);
        int maxX = hallway.GlobalCells.Max(cell => cell.x);
        int minZ = hallway.GlobalCells.Min(cell => cell.y);
        int maxZ = hallway.GlobalCells.Max(cell => cell.y);
        return (maxX - minX) >= (maxZ - minZ);
    }

    private static Vector2Int RotateCell(Vector2Int cell, int steps)
    {
        return steps switch
        {
            1 => new Vector2Int(-cell.y, cell.x),
            2 => new Vector2Int(-cell.x, -cell.y),
            3 => new Vector2Int(cell.y, -cell.x),
            _ => cell
        };
    }

    private static Vector2Int RotateCellBack(Vector2Int cell, int steps)
    {
        int inverseSteps = (4 - (steps % 4)) % 4;
        return RotateCell(cell, inverseSteps);
    }

    private static Side RotateSide(Side side, int steps)
    {
        int rotated = ((int)side + steps) % 4;
        return (Side)rotated;
    }

    private static Side GetOpposite(Side side)
    {
        return side switch
        {
            Side.North => Side.South,
            Side.East => Side.West,
            Side.South => Side.North,
            _ => Side.East
        };
    }

    private static Vector2Int GetDirectionVector(Side side)
    {
        return side switch
        {
            Side.North => Vector2Int.up,
            Side.East => Vector2Int.right,
            Side.South => Vector2Int.down,
            _ => Vector2Int.left
        };
    }

    private static Vector3 GetCellCenter(BuildContext context, Vector2Int cell)
    {
        return context.Origin + new Vector3(cell.x * context.TileSize, 0f, cell.y * context.TileSize);
    }

    private static Vector2Int GetDungeonSpawnCell(BuildContext context)
    {
        List<Vector2Int> deadEnds = context.OccupiedCells
            .Where(cell => CountOccupiedNeighbors(context, cell) == 1)
            .ToList();

        if (deadEnds.Count == 0)
        {
            return context.OccupiedCells.OrderBy(cell => cell.y).ThenBy(cell => Mathf.Abs(cell.x)).First();
        }

        List<Vector2Int> northFacingDeadEnds = deadEnds
            .Where(cell => GetSingleNeighborDirection(context, cell) == Vector2Int.up)
            .OrderBy(cell => cell.y)
            .ThenBy(cell => Mathf.Abs(cell.x))
            .ToList();

        if (northFacingDeadEnds.Count > 0)
        {
            return northFacingDeadEnds[0];
        }

        return deadEnds
            .OrderBy(cell => cell.y)
            .ThenBy(cell => Mathf.Abs(cell.x))
            .First();
    }

    private static Vector2Int GetInnerDoorCell(BuildContext context)
    {
        List<Vector2Int> deadEnds = context.OccupiedCells
            .Where(cell => CountOccupiedNeighbors(context, cell) == 1)
            .Where(cell => !context.ExteriorCells.Contains(cell))
            .Where(cell => (cell - context.CaravanSpawnCell).sqrMagnitude > SafeEntryRadiusCells * SafeEntryRadiusCells)
            .ToList();

        if (deadEnds.Count == 0)
        {
            return GetDungeonSpawnCell(context);
        }

        return deadEnds
            .OrderByDescending(cell => (cell - context.CaravanSpawnCell).sqrMagnitude)
            .ThenByDescending(cell => cell.y)
            .First();
    }

    private static void ExpandExteriorCaravanYard(BuildContext context, Vector2Int spawnCell)
    {
        for (int x = -ExteriorFieldHalfWidth; x <= ExteriorFieldHalfWidth; x++)
        {
            for (int z = -ExteriorFieldBackDepth; z <= ExteriorFieldForwardDepth; z++)
            {
                Vector2Int yardCell = spawnCell + new Vector2Int(x, z);
                context.OccupiedCells.Add(yardCell);
                context.ExteriorCells.Add(yardCell);
            }
        }
    }

    private static bool IsModuleInsideCaravanSafeRadius(BuildContext context, PlacedModule module)
    {
        foreach (Vector2Int cell in module.GlobalCells)
        {
            if ((cell - context.CaravanSpawnCell).sqrMagnitude <= SafeEntryRadiusCells * SafeEntryRadiusCells)
            {
                return true;
            }
        }

        return false;
    }

    private static int CountOccupiedNeighbors(BuildContext context, Vector2Int cell)
    {
        int count = 0;

        foreach (Vector2Int direction in new[] { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left })
        {
            if (context.OccupiedCells.Contains(cell + direction))
            {
                count++;
            }
        }

        return count;
    }

    private static Vector2Int GetSingleNeighborDirection(BuildContext context, Vector2Int cell)
    {
        foreach (Vector2Int direction in new[] { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left })
        {
            if (context.OccupiedCells.Contains(cell + direction))
            {
                return direction;
            }
        }

        return Vector2Int.zero;
    }

    private static void MoveNamedObjectWithFloorOffset(string objectName, Vector3 oldFloorPosition, Vector3 targetFloorPosition)
    {
        GameObject targetObject = GameObject.Find(objectName);

        if (targetObject != null)
        {
            MoveObjectWithFloorOffset(targetObject, oldFloorPosition, targetFloorPosition);
        }
    }

    private static void MoveObjectWithFloorOffset(GameObject targetObject, Vector3 oldFloorPosition, Vector3 targetFloorPosition)
    {
        if (targetObject == null)
        {
            return;
        }

        Vector3 offset = targetObject.transform.position - oldFloorPosition;
        targetObject.transform.position = targetFloorPosition + offset;
    }

    private static List<Vector2Int> GetCellsWithinArea(BuildContext context, Vector3 center, Vector3 size)
    {
        List<Vector2Int> cells = new List<Vector2Int>();
        float halfX = size.x * 0.5f;
        float halfZ = size.z * 0.5f;

        foreach (Vector2Int cell in context.OccupiedCells)
        {
            Vector3 cellCenter = GetCellCenter(context, cell);

            if (Mathf.Abs(cellCenter.x - center.x) <= halfX && Mathf.Abs(cellCenter.z - center.z) <= halfZ)
            {
                cells.Add(cell);
            }
        }

        return cells;
    }

    private static Vector3 GetSupportedSpawnPosition(Vector3 desiredPosition)
    {
        Vector3 rayOrigin = desiredPosition + Vector3.up * 8f;

        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 20f))
        {
            desiredPosition.y = hit.point.y;
        }
        else
        {
            desiredPosition.y = 0f;
        }

        return desiredPosition;
    }

    private static void SnapEnemyAboveFloor(EnemyAI enemy, Vector3 referencePosition)
    {
        if (enemy == null)
        {
            return;
        }

        Vector3 rayOrigin = new Vector3(referencePosition.x, referencePosition.y + 8f, referencePosition.z);
        float groundY = Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 20f) ? hit.point.y : referencePosition.y;
        float visibleMinY = GetEnemyVisibleMinY(enemy);
        float delta = (groundY + 0.03f) - visibleMinY;
        NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();

        if (Mathf.Abs(delta) > 0.0001f)
        {
            enemy.transform.position += new Vector3(0f, delta, 0f);
        }

        if (agent != null && agent.enabled)
        {
            agent.baseOffset = Mathf.Max(0.02f, agent.baseOffset + delta);
            agent.Warp(enemy.transform.position);
        }
    }

    private static float GetEnemyVisibleMinY(EnemyAI enemy)
    {
        Renderer[] renderers = enemy.GetComponentsInChildren<Renderer>(true);
        bool foundRenderer = false;
        float minY = float.MaxValue;

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null)
            {
                continue;
            }

            minY = Mathf.Min(minY, renderer.bounds.min.y);
            foundRenderer = true;
        }

        if (foundRenderer)
        {
            return minY;
        }

        Collider enemyCollider = enemy.GetComponent<Collider>();
        return enemyCollider != null ? enemyCollider.bounds.min.y : enemy.transform.position.y;
    }

    private static void RegroundAllEnemies()
    {
        EnemyAI[] enemies = Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Exclude);

        foreach (EnemyAI enemy in enemies)
        {
            if (enemy == null || !enemy.gameObject.activeInHierarchy)
            {
                continue;
            }

            SnapEnemyAboveFloor(enemy, enemy.transform.position);
        }
    }

    private static void IgnoreEnemyCollisions(EnemyAI enemy)
    {
        if (enemy == null)
        {
            return;
        }

        Collider[] ownColliders = enemy.GetComponentsInChildren<Collider>();
        EnemyAI[] existingEnemies = Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Exclude);

        foreach (EnemyAI otherEnemy in existingEnemies)
        {
            if (otherEnemy == null || otherEnemy == enemy)
            {
                continue;
            }

            Collider[] otherColliders = otherEnemy.GetComponentsInChildren<Collider>();

            foreach (Collider ownCollider in ownColliders)
            {
                if (ownCollider == null || ownCollider.isTrigger)
                {
                    continue;
                }

                foreach (Collider otherCollider in otherColliders)
                {
                    if (otherCollider == null || otherCollider.isTrigger)
                    {
                        continue;
                    }

                    Physics.IgnoreCollision(ownCollider, otherCollider, true);
                }
            }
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

    private static List<ModuleTemplate> BuildHallwayTemplates()
    {
        return new List<ModuleTemplate>
        {
            MakeTemplate(
                "EntrySpine",
                ModuleKind.Hallway,
                new[] { "#", "#", "#" },
                new ConnectorDefinition(0, 0, Side.South),
                new ConnectorDefinition(0, 2, Side.North)),

            MakeTemplate(
                "StraightLong",
                ModuleKind.Hallway,
                new[] { "#", "#", "#", "#", "#" },
                new ConnectorDefinition(0, 0, Side.South),
                new ConnectorDefinition(0, 4, Side.North)),

            MakeTemplate(
                "BentHall",
                ModuleKind.Hallway,
                new[] { "#..", "#..", "###" },
                new ConnectorDefinition(0, 0, Side.South),
                new ConnectorDefinition(2, 2, Side.East)),

            MakeTemplate(
                "Dogleg",
                ModuleKind.Hallway,
                new[] { "##.", ".#.", ".##" },
                new ConnectorDefinition(0, 0, Side.South),
                new ConnectorDefinition(2, 2, Side.East)),

            MakeTemplate(
                "WideTee",
                ModuleKind.Hallway,
                new[] { ".#.", "###", ".#.", ".#." },
                new ConnectorDefinition(1, 0, Side.South),
                new ConnectorDefinition(0, 2, Side.West),
                new ConnectorDefinition(2, 2, Side.East),
                new ConnectorDefinition(1, 3, Side.North)),

            MakeTemplate(
                "ZigPass",
                ModuleKind.Hallway,
                new[] { "#..", "##.", ".##", "..#" },
                new ConnectorDefinition(0, 0, Side.South),
                new ConnectorDefinition(2, 3, Side.North))
        };
    }

    private static List<ModuleTemplate> BuildRoomTemplates()
    {
        return new List<ModuleTemplate>
        {
            MakeTemplate("GuardSquare", ModuleKind.Room, new[] { "###", "###", "###" },
                new ConnectorDefinition(1, 0, Side.South), new ConnectorDefinition(1, 2, Side.North),
                new ConnectorDefinition(0, 1, Side.West), new ConnectorDefinition(2, 1, Side.East)),

            MakeTemplate("LongGallery", ModuleKind.Room, new[] { "####", "####" },
                new ConnectorDefinition(1, 0, Side.South), new ConnectorDefinition(2, 1, Side.North),
                new ConnectorDefinition(0, 0, Side.West), new ConnectorDefinition(3, 1, Side.East)),

            MakeTemplate("CrossCourt", ModuleKind.Room, new[] { ".#.", "###", ".#." },
                new ConnectorDefinition(1, 0, Side.South), new ConnectorDefinition(1, 2, Side.North),
                new ConnectorDefinition(0, 1, Side.West), new ConnectorDefinition(2, 1, Side.East)),

            MakeTemplate("TwinAlcove", ModuleKind.Room, new[] { ".#.", "###", "###", ".#." },
                new ConnectorDefinition(1, 0, Side.South), new ConnectorDefinition(1, 3, Side.North),
                new ConnectorDefinition(0, 2, Side.West), new ConnectorDefinition(2, 2, Side.East)),

            MakeTemplate("OffsetCourt", ModuleKind.Room, new[] { "###.", "####", ".###" },
                new ConnectorDefinition(1, 0, Side.South), new ConnectorDefinition(2, 2, Side.North),
                new ConnectorDefinition(0, 1, Side.West), new ConnectorDefinition(3, 1, Side.East)),

            MakeTemplate("ShrineHall", ModuleKind.Room, new[] { "#####", ".###.", ".###." },
                new ConnectorDefinition(2, 0, Side.South), new ConnectorDefinition(2, 2, Side.North),
                new ConnectorDefinition(1, 1, Side.West), new ConnectorDefinition(3, 1, Side.East)),

            MakeTemplate("CornerStore", ModuleKind.Room, new[] { "##.", "###", ".##" },
                new ConnectorDefinition(1, 0, Side.South), new ConnectorDefinition(2, 2, Side.North),
                new ConnectorDefinition(0, 1, Side.West), new ConnectorDefinition(2, 1, Side.East)),

            MakeTemplate("FourPillarCourt", ModuleKind.Room, new[] { "####", "####", "####", "####" },
                new ConnectorDefinition(1, 0, Side.South), new ConnectorDefinition(2, 3, Side.North),
                new ConnectorDefinition(0, 1, Side.West), new ConnectorDefinition(3, 2, Side.East)),

            MakeTemplate("SplitForum", ModuleKind.Room, new[] { "##.##", "#####", "##.##" },
                new ConnectorDefinition(2, 0, Side.South), new ConnectorDefinition(2, 2, Side.North),
                new ConnectorDefinition(0, 1, Side.West), new ConnectorDefinition(4, 1, Side.East)),

            MakeTemplate("BentCourt", ModuleKind.Room, new[] { "###", "#..", "###", "..#" },
                new ConnectorDefinition(1, 0, Side.South), new ConnectorDefinition(2, 3, Side.North),
                new ConnectorDefinition(0, 2, Side.West), new ConnectorDefinition(2, 2, Side.East)),

            MakeTemplate("SideVault", ModuleKind.Room, new[] { "####", ".##.", ".##." },
                new ConnectorDefinition(1, 0, Side.South), new ConnectorDefinition(2, 2, Side.North),
                new ConnectorDefinition(1, 2, Side.West), new ConnectorDefinition(2, 2, Side.East)),

            MakeTemplate("DeepSanctum", ModuleKind.Room, new[] { "###", "###", "###", "###", ".#." },
                new ConnectorDefinition(1, 0, Side.South), new ConnectorDefinition(1, 4, Side.North),
                new ConnectorDefinition(0, 2, Side.West), new ConnectorDefinition(2, 2, Side.East)),

            MakeTemplate("BrokenCross", ModuleKind.Room, new[] { ".#.", "###", "##.", ".#." },
                new ConnectorDefinition(1, 0, Side.South), new ConnectorDefinition(1, 3, Side.North),
                new ConnectorDefinition(0, 1, Side.West), new ConnectorDefinition(2, 1, Side.East)),

            MakeTemplate("WatchPost", ModuleKind.Room, new[] { "###", "###", ".#." },
                new ConnectorDefinition(1, 0, Side.South), new ConnectorDefinition(1, 2, Side.North),
                new ConnectorDefinition(0, 1, Side.West), new ConnectorDefinition(2, 1, Side.East)),

            MakeTemplate("OuterRing", ModuleKind.Room, new[] { "####", "#..#", "#..#", "####" },
                new ConnectorDefinition(1, 0, Side.South), new ConnectorDefinition(2, 3, Side.North),
                new ConnectorDefinition(0, 1, Side.West), new ConnectorDefinition(3, 2, Side.East)),

            MakeTemplate("JaggedHall", ModuleKind.Room, new[] { "##..", ".###", "###.", ".##." },
                new ConnectorDefinition(1, 0, Side.South), new ConnectorDefinition(1, 3, Side.North),
                new ConnectorDefinition(0, 2, Side.West), new ConnectorDefinition(3, 1, Side.East)),

            MakeTemplate("ForkRoom", ModuleKind.Room, new[] { ".#.", "###", ".#.", "###" },
                new ConnectorDefinition(1, 0, Side.South), new ConnectorDefinition(0, 3, Side.West),
                new ConnectorDefinition(2, 3, Side.East), new ConnectorDefinition(1, 3, Side.North)),

            MakeTemplate("LongNave", ModuleKind.Room, new[] { "#####", "#####", ".###." },
                new ConnectorDefinition(2, 0, Side.South), new ConnectorDefinition(2, 2, Side.North),
                new ConnectorDefinition(0, 1, Side.West), new ConnectorDefinition(4, 1, Side.East)),

            MakeTemplate("BentVault", ModuleKind.Room, new[] { "##.", "##.", "###", ".##" },
                new ConnectorDefinition(1, 0, Side.South), new ConnectorDefinition(2, 3, Side.North),
                new ConnectorDefinition(0, 1, Side.West), new ConnectorDefinition(2, 2, Side.East)),

            MakeTemplate("HiddenAnnex", ModuleKind.Room, new[] { "###.", "####", ".###", ".##." },
                new ConnectorDefinition(1, 0, Side.South), new ConnectorDefinition(2, 3, Side.North),
                new ConnectorDefinition(0, 1, Side.West), new ConnectorDefinition(3, 2, Side.East))
        };
    }

    private static ModuleTemplate MakeTemplate(string name, ModuleKind kind, string[] rowsBottomToTop, params ConnectorDefinition[] connectors)
    {
        HashSet<Vector2Int> cells = new HashSet<Vector2Int>();

        for (int z = 0; z < rowsBottomToTop.Length; z++)
        {
            string row = rowsBottomToTop[z];

            for (int x = 0; x < row.Length; x++)
            {
                if (row[x] == '#')
                {
                    cells.Add(new Vector2Int(x, z));
                }
            }
        }

        return new ModuleTemplate
        {
            Name = name,
            Kind = kind,
            Cells = cells,
            Connectors = connectors.ToList()
        };
    }
}
