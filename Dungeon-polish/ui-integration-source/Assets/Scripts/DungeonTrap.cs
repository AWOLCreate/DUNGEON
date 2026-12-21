using System.Collections.Generic;
using System.Collections;
using UnityEngine;

public class DungeonTrap : MonoBehaviour
{
    public enum TrapType
    {
        Spike,
        Tripwire,
        Pit
    }

    [SerializeField] private TrapType trapType = TrapType.Spike;
    [SerializeField] private int damage = 14;
    [SerializeField] private float cooldown = 1.2f;
    [SerializeField] private string noticeText = "Trap triggered";
    [SerializeField] private int tripwireBoulderCount = 6;
    [SerializeField] private float tripwireBoulderDropHeight = 3.4f;
    [SerializeField] private float tripwireBoulderLifetime = 3.2f;
    [SerializeField] private float tripwireBoulderFadeDuration = 1.1f;

    private readonly Dictionary<Health, float> nextDamageTimes = new Dictionary<Health, float>();
    private static Material sharedBoulderMaterial;

    private void OnTriggerEnter(Collider other)
    {
        TryDamage(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryDamage(other);
    }

    private void TryDamage(Collider other)
    {
        if (other == null || !other.CompareTag("Player"))
        {
            return;
        }

        Health health = other.GetComponent<Health>();

        if (health == null || health.IsDead)
        {
            return;
        }

        float nextDamageTime;

        if (nextDamageTimes.TryGetValue(health, out nextDamageTime) && Time.time < nextDamageTime)
        {
            return;
        }

        nextDamageTimes[health] = Time.time + cooldown;

        if (trapType == TrapType.Tripwire)
        {
            SpawnTripwireBoulders();
        }
        else if (trapType == TrapType.Pit)
        {
            health.TakeDamage(Mathf.Max(health.CurrentHealth, 1));
        }
        else
        {
            health.TakeDamage(damage);
        }

        if (RunManager.Instance != null)
        {
            RunManager.Instance.PostNotice(noticeText);
        }

        switch (trapType)
        {
            case TrapType.Tripwire:
                AudioCuePlayer.PlayTelegraph(transform.position);
                break;
            case TrapType.Pit:
                AudioCuePlayer.PlayHurt(transform.position);
                break;
            default:
                AudioCuePlayer.PlayHit(transform.position);
                break;
        }
    }

    public void Configure(TrapType newTrapType, int newDamage, float newCooldown, string newNoticeText)
    {
        trapType = newTrapType;
        damage = Mathf.Max(1, newDamage);
        cooldown = Mathf.Max(0.1f, newCooldown);
        noticeText = string.IsNullOrWhiteSpace(newNoticeText) ? "Trap triggered" : newNoticeText;
    }

    private void SpawnTripwireBoulders()
    {
        Bounds bounds = GetComponent<Collider>() != null ? GetComponent<Collider>().bounds : new Bounds(transform.position, Vector3.one);
        Vector3 center = bounds.center;
        GameObject root = new GameObject("TripwireBoulderPile");
        root.transform.position = center;

        Transform parent = transform.root != null ? transform.root : null;

        if (parent != null)
        {
            root.transform.SetParent(parent, true);
        }

        float spreadX = Mathf.Max(0.8f, bounds.size.x * 0.35f);
        float spreadZ = Mathf.Max(0.8f, bounds.size.z * 0.35f);

        for (int i = 0; i < tripwireBoulderCount; i++)
        {
            GameObject boulder = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            boulder.name = $"Boulder_{i + 1}";
            boulder.transform.SetParent(root.transform, true);

            float radiusScale = Random.Range(0.45f, 0.9f);
            Vector3 spawnOffset = new Vector3(
                Random.Range(-spreadX, spreadX),
                tripwireBoulderDropHeight + Random.Range(0f, 0.8f),
                Random.Range(-spreadZ, spreadZ));

            boulder.transform.position = center + spawnOffset;
            boulder.transform.localScale = Vector3.one * radiusScale;

            Renderer renderer = boulder.GetComponent<Renderer>();
            renderer.sharedMaterial = GetBoulderMaterial();

            Rigidbody rigidbody = boulder.AddComponent<Rigidbody>();
            rigidbody.mass = 1.2f * radiusScale;
            rigidbody.angularDamping = 0.25f;
            rigidbody.linearDamping = 0.05f;

            FallingBoulderHazard hazard = boulder.AddComponent<FallingBoulderHazard>();
            hazard.Configure(Mathf.Max(1, Mathf.RoundToInt(damage * 0.9f)), tripwireBoulderLifetime, tripwireBoulderFadeDuration);
        }
    }

    private static Material GetBoulderMaterial()
    {
        if (sharedBoulderMaterial != null)
        {
            return sharedBoulderMaterial;
        }

        sharedBoulderMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        sharedBoulderMaterial.name = "RuntimeBoulderMaterial";
        sharedBoulderMaterial.color = new Color(0.36f, 0.36f, 0.39f, 1f);
        sharedBoulderMaterial.SetFloat("_Surface", 1f);
        sharedBoulderMaterial.SetFloat("_Blend", 0f);
        sharedBoulderMaterial.SetFloat("_ZWrite", 0f);
        sharedBoulderMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        sharedBoulderMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return sharedBoulderMaterial;
    }
}

public class FallingBoulderHazard : MonoBehaviour
{
    private int damage = 10;
    private float lifetime = 3f;
    private float fadeDuration = 1f;
    private bool isFading;
    private readonly HashSet<Health> damagedTargets = new HashSet<Health>();
    private Renderer cachedRenderer;
    private Material runtimeMaterial;
    private Color baseColor;

    public void Configure(int newDamage, float newLifetime, float newFadeDuration)
    {
        damage = Mathf.Max(1, newDamage);
        lifetime = Mathf.Max(0.5f, newLifetime);
        fadeDuration = Mathf.Max(0.15f, newFadeDuration);
    }

    private void Awake()
    {
        cachedRenderer = GetComponent<Renderer>();

        if (cachedRenderer != null)
        {
            runtimeMaterial = cachedRenderer.material;
            baseColor = runtimeMaterial.HasProperty("_BaseColor") ? runtimeMaterial.GetColor("_BaseColor") : runtimeMaterial.color;
        }

        StartCoroutine(FadeAndDestroyRoutine());
    }

    private void OnCollisionEnter(Collision collision)
    {
        TryDamage(collision.collider);
    }

    private void OnCollisionStay(Collision collision)
    {
        TryDamage(collision.collider);
    }

    private void TryDamage(Collider other)
    {
        if (isFading || other == null || !other.CompareTag("Player"))
        {
            return;
        }

        Health health = other.GetComponent<Health>();

        if (health == null || health.IsDead || damagedTargets.Contains(health))
        {
            return;
        }

        damagedTargets.Add(health);
        health.TakeDamage(damage);
        AudioCuePlayer.PlayHit(transform.position);
    }

    private IEnumerator FadeAndDestroyRoutine()
    {
        yield return new WaitForSeconds(Mathf.Max(0f, lifetime - fadeDuration));
        isFading = true;

        Vector3 startScale = transform.localScale;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);

            if (runtimeMaterial != null)
            {
                Color faded = baseColor;
                faded.a = Mathf.Lerp(baseColor.a, 0f, t);

                if (runtimeMaterial.HasProperty("_BaseColor"))
                {
                    runtimeMaterial.SetColor("_BaseColor", faded);
                }
                else
                {
                    runtimeMaterial.color = faded;
                }
            }

            yield return null;
        }

        Destroy(gameObject);
    }
}

public class CollapsingFloorCover : MonoBehaviour
{
    private float collapseDelay = 0.18f;
    private float destroyDelay = 2.4f;
    private bool triggered;
    private Rigidbody cachedRigidbody;
    private Collider solidCollider;
    private Renderer[] cachedRenderers;
    private Transform collapseTrigger;
    private static readonly Collider[] overlapResults = new Collider[8];

    public void Configure(float newCollapseDelay, float newDestroyDelay)
    {
        collapseDelay = Mathf.Max(0f, newCollapseDelay);
        destroyDelay = Mathf.Max(0.5f, newDestroyDelay);
    }

    private void Awake()
    {
        cachedRigidbody = gameObject.AddComponent<Rigidbody>();
        cachedRigidbody.isKinematic = true;
        cachedRigidbody.useGravity = true;
        solidCollider = GetComponent<Collider>();
        cachedRenderers = GetComponentsInChildren<Renderer>(true);

        if (solidCollider != null)
        {
            GameObject triggerObject = new GameObject("CollapseTrigger");
            triggerObject.transform.SetParent(transform, false);
            triggerObject.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            triggerObject.transform.localRotation = Quaternion.identity;

            BoxCollider sourceBox = solidCollider as BoxCollider;
            BoxCollider triggerCollider = triggerObject.AddComponent<BoxCollider>();

            if (sourceBox != null)
            {
                triggerCollider.size = new Vector3(sourceBox.size.x * 0.95f, 0.8f, sourceBox.size.z * 0.95f);
                triggerCollider.center = Vector3.zero;
            }
            else
            {
                triggerCollider.size = new Vector3(0.95f, 0.8f, 0.95f);
            }

            triggerCollider.isTrigger = true;

            CollapseTriggerProxy proxy = triggerObject.AddComponent<CollapseTriggerProxy>();
            proxy.Initialize(this);
            collapseTrigger = triggerObject.transform;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        TryTrigger(collision.collider);
    }

    private void OnTriggerEnter(Collider other)
    {
        TryTrigger(other);
    }

    private void FixedUpdate()
    {
        if (triggered || solidCollider == null || !solidCollider.enabled)
        {
            return;
        }

        Bounds bounds = solidCollider.bounds;
        Vector3 checkCenter = new Vector3(bounds.center.x, bounds.center.y + 0.9f, bounds.center.z);
        Vector3 halfExtents = new Vector3(bounds.extents.x * 0.48f, 1.1f, bounds.extents.z * 0.48f);
        int hitCount = Physics.OverlapBoxNonAlloc(checkCenter, halfExtents, overlapResults, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);

        for (int index = 0; index < hitCount; index++)
        {
            Collider other = overlapResults[index];

            if (other == null || other.transform.IsChildOf(transform))
            {
                continue;
            }

            TryTrigger(other);

            if (triggered)
            {
                break;
            }
        }
    }

    private void TryTrigger(Collider other)
    {
        if (triggered || other == null)
        {
            return;
        }

        bool isPlayer = other.CompareTag("Player") || other.GetComponentInParent<Health>() != null;
        bool isEnemy = other.GetComponentInParent<MonsterBrain>() || other.GetComponentInParent<EnemyAI>();

        if (!isPlayer && !isEnemy)
        {
            return;
        }

        triggered = true;
        StartCoroutine(CollapseRoutine());
    }

    private IEnumerator CollapseRoutine()
    {
        yield return new WaitForSeconds(collapseDelay);

        if (solidCollider != null)
        {
            solidCollider.enabled = false;
        }

        if (collapseTrigger != null)
        {
            Destroy(collapseTrigger.gameObject);
        }

        if (cachedRigidbody != null)
        {
            cachedRigidbody.isKinematic = false;
        }

        yield return new WaitForSeconds(Mathf.Min(0.08f, destroyDelay));

        if (cachedRenderers != null)
        {
            foreach (Renderer renderer in cachedRenderers)
            {
                if (renderer != null)
                {
                    renderer.enabled = false;
                }
            }
        }

        yield return new WaitForSeconds(Mathf.Max(0f, destroyDelay - Mathf.Min(0.08f, destroyDelay)));
        Destroy(gameObject);
    }

    public void NotifyTrigger(Collider other)
    {
        TryTrigger(other);
    }
}

public class CollapseTriggerProxy : MonoBehaviour
{
    private CollapsingFloorCover owner;

    public void Initialize(CollapsingFloorCover collapsingFloorCover)
    {
        owner = collapsingFloorCover;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (owner != null)
        {
            owner.NotifyTrigger(other);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (owner != null)
        {
            owner.NotifyTrigger(other);
        }
    }
}
