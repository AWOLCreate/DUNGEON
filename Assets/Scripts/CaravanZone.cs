using System.Collections.Generic;
using System.Collections;
using System.Linq;
using UnityEngine;

public class CaravanZone : MonoBehaviour
{
    [SerializeField] private GameObject lootPrefab;
    [SerializeField] private Vector3 spawnPadding = new Vector3(0.5f, 0.2f, 0.5f);
    [SerializeField] private Collider caravanFloorCollider;

    private readonly HashSet<LootItem> trackedLoot = new HashSet<LootItem>();
    private readonly HashSet<GameObject> trackedPlayers = new HashSet<GameObject>();
    private bool hasRestoredCargo;
    private bool canPostCargoNotices;
    private Collider zoneCollider;

    private void Awake()
    {
        zoneCollider = GetComponent<Collider>();

        if (caravanFloorCollider == null)
        {
            GameObject floorObject = GameObject.Find("CaravanFloor");

            if (floorObject != null)
            {
                caravanFloorCollider = floorObject.GetComponent<Collider>();
            }
        }
    }

    private void Start()
    {
        if (Application.isPlaying)
        {
            if(!DungeonParty.Guest)RunManager.Instance.LoadCaravanCargo(this);
            // Caravan fittings (Phase X milestone 25): racks on the wagon, and supplies packed at the guild laid in the cargo.
            if(!DungeonParty.Guest)
            {
                Racks();
                if(RunManager.Instance.currentDay<=1)foreach(var s in CaravanWorks.Unpack()){SpawnCargoItem(s);Unpacked++;}
            }
            StartCoroutine(EnableCargoNoticesAfterRestore());
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if(trackedPlayers.Add(other.gameObject))AudioCuePlayer.UI("Enter",.21f);
        }

        LootItem loot = other.GetComponent<LootItem>();

        if (loot != null && !trackedLoot.Contains(loot) && CargoWeight + (loot.GetData()?.TotalWeight ?? 0) > CaravanWorks.Capacity + .001f)
        {
            Refused++;
            PostCargoNotice($"No room in the caravan for {loot.itemName} ({CargoWeight:0}/{CaravanWorks.Capacity:0} weight). Cargo racks at the guild make more.");
            return;
        }

        if (loot != null)
        {
            trackedLoot.Add(loot);
            if(canPostCargoNotices)AudioCuePlayer.UI("Move",.2f);
            PostCargoNotice($"{loot.itemName} stowed in caravan.");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if(trackedPlayers.Remove(other.gameObject))AudioCuePlayer.UI("Leave",.21f);
        }

        LootItem loot = other.GetComponent<LootItem>();

        if (loot != null)
        {
            trackedLoot.Remove(loot);
            if(canPostCargoNotices)AudioCuePlayer.UI("Release",.15f);
            PostCargoNotice($"{loot.itemName} removed from caravan.");
        }
    }

    // Weight of what the caravan holds, against CaravanWorks.Capacity.
    public float CargoWeight{get{RefreshTrackedLoot();float w=0;foreach(var l in trackedLoot)if(l && l.GetData()!=null)w+=l.GetData().TotalWeight;return w;}}
    public static int Refused {get;private set;}
    public static int Unpacked {get;private set;}
    public int RackCount {get;private set;}
    // One rack of crates for each cargo fitting, along the wagon's side.
    void Racks()
    {
        int level=CaravanWorks.Level("cargo");
        var wagon=CaravanDressing.Dress();
        var wood=new Material(Resources.Load<Material>("ExpeditionUnlit")){color=new Color(.42f,.29f,.17f)};
        var b=zoneCollider?zoneCollider.bounds:new Bounds(transform.position,Vector3.one*4);
        for(int i=0;i<level;i++)
        {
            var rack=new GameObject("Cargo Rack "+(i+1));rack.transform.SetParent(transform,true);
            rack.transform.position=new Vector3(b.min.x-.7f,b.min.y,b.center.z+(i-1)*1.3f);
            // On the foredeck, before the headboard.
            if(wagon)rack.transform.position=wagon.transform.TransformPoint(new Vector3(2.35f,CaravanDressing.Deck,-1.18f+i*.58f));
            // Real crates, lit by the camp's light, each set a little askew (zone review: flat unlit cubes read as grey blocks).
            var model=Resources.Load<GameObject>("World/Hollowdeep/Props/Crate");
            float y=0;
            for(int k=0;k<3;k++)
            {
                GameObject crate;
                if(model)
                {
                    crate=Instantiate(model,rack.transform);
                    ColliderStrip.StripAll(crate);
                    foreach(var m in crate.GetComponentsInChildren<MonoBehaviour>())Destroy(m);
                    var size=Size(crate);float fit=size.y>0?.55f/size.y:1;
                    crate.transform.localScale=Vector3.one*fit*(k==2?.85f:1);
                    crate.transform.localRotation=Quaternion.Euler(0,(i*37+k*53)%17-8+(k==1?90:0),0);
                    crate.transform.localPosition=new Vector3(0,y,0);
                    // Its foot on the one below, wherever the model's own pivot is.
                    float foot=Bottom(crate)-rack.transform.position.y;
                    crate.transform.localPosition+=Vector3.up*(y-foot);
                    y+=size.y*fit*(k==2?.85f:1);
                }
                else
                {
                    crate=GameObject.CreatePrimitive(PrimitiveType.Cube);ColliderStrip.Strip(crate);
                    crate.transform.SetParent(rack.transform,false);
                    crate.transform.localPosition=new Vector3(0,.3f+k*.58f,0);crate.transform.localScale=new Vector3(.9f,.55f,1.1f);
                    crate.GetComponent<Renderer>().sharedMaterial=wood;
                }
                crate.name="Crate";
            }
            RackCount++;
        }
    }

    static float Bottom(GameObject o){var rs=o.GetComponentsInChildren<Renderer>();float m=float.MaxValue;foreach(var r in rs)m=Mathf.Min(m,r.bounds.min.y);return rs.Length>0?m:o.transform.position.y;}
    static Vector3 Size(GameObject o)
    {
        var rs=o.GetComponentsInChildren<Renderer>();if(rs.Length==0)return Vector3.one;
        var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b.size;
    }

    public int CurrentCargoValue
    {
        get
        {
            RefreshTrackedLoot();

            int totalValue = 0;

            foreach (LootItem loot in trackedLoot)
            {
                totalValue += loot.TotalValue;
            }

            return totalValue;
        }
    }

    public List<LootItemData> CreateSnapshot()
    {
        RefreshTrackedLoot();
        List<LootItemData> snapshot = new List<LootItemData>();

        foreach (LootItem loot in trackedLoot)
        {
            if (loot != null)
            {
                LootItemData data = loot.GetData();
                data.hasLocalTransform = true;
                data.localPosition = transform.InverseTransformPoint(loot.transform.position);
                data.localRotation = Quaternion.Inverse(transform.rotation) * loot.transform.rotation;
                snapshot.Add(data);
            }
        }

        Debug.Log($"CaravanZone snapshot created with {snapshot.Count} item(s) in scene {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
        return snapshot;
    }

    public bool IsPlayerInside(GameObject player = null)
    {
        GameObject resolvedPlayer = player != null ? player : GameObject.FindGameObjectWithTag("Player");

        if (resolvedPlayer == null || zoneCollider == null)
        {
            return false;
        }

        if (trackedPlayers.Contains(resolvedPlayer))
        {
            return true;
        }

        Collider playerCollider = resolvedPlayer.GetComponent<Collider>();

        if (playerCollider != null)
        {
            return zoneCollider.bounds.Intersects(playerCollider.bounds);
        }

        return zoneCollider.bounds.Contains(resolvedPlayer.transform.position);
    }

    public bool ContainsLoot(LootItem loot)
    {
        if (loot == null || zoneCollider == null)
        {
            return false;
        }

        Collider lootCollider = loot.GetComponent<Collider>();

        if (lootCollider != null)
        {
            return zoneCollider.bounds.Intersects(lootCollider.bounds);
        }

        return zoneCollider.bounds.Contains(loot.transform.position);
    }

    public void RestoreCargo(List<LootItemData> cargoItems)
    {
        if (hasRestoredCargo)
        {
            return;
        }

        hasRestoredCargo = true;

        if (cargoItems == null || cargoItems.Count == 0 || lootPrefab == null)
        {
            Debug.Log($"CaravanZone restore skipped in scene {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}. Items: {(cargoItems == null ? 0 : cargoItems.Count)}, Loot Prefab assigned: {lootPrefab != null}");
            return;
        }

        Debug.Log($"CaravanZone restoring {cargoItems.Count} item(s) in scene {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
        foreach (LootItemData cargoItem in cargoItems)
        {
            SpawnCargoItem(cargoItem);
        }
    }

    private void SpawnCargoItem(LootItemData cargoItem)
    {
        Vector3 spawnPosition = cargoItem.hasLocalTransform
            ? transform.TransformPoint(cargoItem.localPosition)
            : GetSpawnPosition();

        Quaternion spawnRotation = cargoItem.hasLocalTransform
            ? transform.rotation * cargoItem.localRotation
            : Quaternion.identity;

        var source=cargoItem.definition && cargoItem.definition.worldPrefab ? cargoItem.definition.worldPrefab : lootPrefab;
        GameObject spawnedLoot = Instantiate(source, spawnPosition, spawnRotation);

        LootItem loot = spawnedLoot.GetComponent<LootItem>();

        if (loot != null)
        {
            loot.SetData(cargoItem);
            trackedLoot.Add(loot);
        }

        spawnPosition = AdjustSpawnHeight(spawnedLoot, spawnPosition);
        spawnedLoot.transform.position = spawnPosition;

        Rigidbody rb = spawnedLoot.GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();
            StartCoroutine(FinalizeCargoSpawn(rb, cargoItem.hasLocalTransform));
        }
    }

    private Vector3 GetSpawnPosition()
    {
        if (zoneCollider == null)
        {
            return transform.position + Vector3.up * 0.25f;
        }

        Bounds bounds = zoneCollider.bounds;
        float minX = bounds.min.x + spawnPadding.x;
        float maxX = bounds.max.x - spawnPadding.x;
        float minZ = bounds.min.z + spawnPadding.z;
        float maxZ = bounds.max.z - spawnPadding.z;
        float x = minX <= maxX ? Random.Range(minX, maxX) : bounds.center.x;
        float z = minZ <= maxZ ? Random.Range(minZ, maxZ) : bounds.center.z;
        float y = bounds.max.y + spawnPadding.y;
        return new Vector3(x, y, z);
    }

    private Vector3 AdjustSpawnHeight(GameObject spawnedLoot, Vector3 desiredPosition)
    {
        if (zoneCollider == null || spawnedLoot == null)
        {
            return desiredPosition;
        }

        Collider lootCollider = spawnedLoot.GetComponent<Collider>();

        if (lootCollider == null)
        {
            return desiredPosition;
        }

        Bounds zoneBounds = zoneCollider.bounds;
        Bounds lootBounds = lootCollider.bounds;
        float lootHalfHeight = lootBounds.extents.y;
        float minimumY = zoneBounds.min.y + lootHalfHeight + 0.02f;

        if (caravanFloorCollider != null)
        {
            float floorTopY = caravanFloorCollider.bounds.max.y;
            minimumY = Mathf.Max(minimumY, floorTopY + lootHalfHeight + 0.02f);
        }

        if (desiredPosition.y < minimumY)
        {
            desiredPosition.y = minimumY;
        }

        return desiredPosition;
    }

    private void CleanupTrackedLoot()
    {
        trackedLoot.RemoveWhere(loot => loot == null || loot.Claimed);
    }

    private void RefreshTrackedLoot()
    {
        CleanupTrackedLoot();

        if (zoneCollider == null)
        {
            return;
        }

        var before=new HashSet<LootItem>(trackedLoot);
        trackedLoot.Clear();

        LootItem[] allLoot = FindObjectsByType<LootItem>(FindObjectsInactive.Exclude);
        Bounds zoneBounds = zoneCollider.bounds;

        foreach (LootItem loot in allLoot)
        {
            if (loot == null)
            {
                continue;
            }

            Collider lootCollider = loot.GetComponent<Collider>();

            if (lootCollider != null)
            {
                if (zoneBounds.Intersects(lootCollider.bounds))
                {
                    trackedLoot.Add(loot);
                }
                continue;
            }

            if (zoneBounds.Contains(loot.transform.position))
            {
                trackedLoot.Add(loot);
            }
        }
        // Over the caravan's capacity: what came in last is not cargo (it stays where it lies, but is not carried home).
        float weight=0;foreach(var l in trackedLoot)weight+=l.GetData()?.TotalWeight??0;
        foreach(var l in trackedLoot.Where(l=>!before.Contains(l)).Concat(trackedLoot.Where(before.Contains)).ToList())
        {
            if(weight<=CaravanWorks.Capacity+.001f)break;
            weight-=l.GetData()?.TotalWeight??0;trackedLoot.Remove(l);
        }
    }

    private IEnumerator FinalizeCargoSpawn(Rigidbody rb, bool preserveLayout)
    {
        yield return new WaitForFixedUpdate();

        if (rb == null)
        {
            yield break;
        }

        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        if (!preserveLayout)
        {
            rb.AddForce(new Vector3(Random.Range(-0.1f, 0.1f), 0.35f, Random.Range(-0.1f, 0.1f)), ForceMode.Impulse);
        }
    }

    private IEnumerator EnableCargoNoticesAfterRestore()
    {
        yield return null;
        yield return new WaitForSeconds(0.35f);
        canPostCargoNotices = true;
    }

    private void PostCargoNotice(string actionMessage)
    {
        if (!canPostCargoNotices || !Application.isPlaying || RunManager.Instance == null)
        {
            return;
        }

        int currentCargoValue = CurrentCargoValue;
        int projectedQuota = RunManager.Instance.CurrentQuotaValue + currentCargoValue;
        int remaining = Mathf.Max(0, RunManager.Instance.quotaTarget - projectedQuota);
        string summary = remaining <= 0
            ? $"{actionMessage} Caravan haul now clears quota. {currentCargoValue} value loaded."
            : $"{actionMessage} Caravan haul {currentCargoValue} value. Need {remaining} more to clear quota.";
        RunManager.Instance.PostNotice(summary);
    }
}
