using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class EnemyAI : MonoBehaviour
{
    public enum EnemyArchetype
    {
        Brute,
        Skitter
    }

    public Transform player;

    [SerializeField] private EnemyArchetype archetype = EnemyArchetype.Brute;
    [SerializeField] private bool scaleSpeedWithRunDifficulty = true;
    [SerializeField] private float speedScalingStrength = 0.35f;
    [SerializeField] private int baseContactDamage = 10;
    [SerializeField] private float contactDamageRange = 1.35f;
    [SerializeField] private float contactDamageCooldown = 1.1f;
    [SerializeField] private float attackWindupDuration = 0.22f;
    [SerializeField] private float attackRecoverDuration = 0.18f;
    [SerializeField] private float attackScaleMultiplier = 1.12f;
    [SerializeField] private float attackFacingArcDegrees = 85f;
    [SerializeField] private Color attackTelegraphColor = new Color(1f, 0.68f, 0.34f, 1f);

    private NavMeshAgent agent;
    private float baseMoveSpeed;
    private float nextDamageTime;
    private int currentContactDamage;
    private bool isDead;
    private bool isAttacking;
    private Vector3 baseScale;
    private Renderer[] cachedRenderers;
    private Color[][] baseRendererColors;
    private CharacterController fallbackController;

    private void Start()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
            {
                player = playerObject.transform;
            }
        }

        agent = GetComponent<NavMeshAgent>();
        fallbackController = GetComponent<CharacterController>();
        baseScale = transform.localScale;
        CacheRenderers();
        currentContactDamage = CalculateContactDamage();

        if (agent != null)
        {
            baseMoveSpeed = agent.speed;
            ApplyRunDifficulty();
        }
    }

    private void Update()
    {
        if (isDead)
        {
            return;
        }

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
            {
                player = playerObject.transform;
            }

            return;
        }

        if (!isAttacking)
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.SetDestination(player.position);
            }
            else
            {
                UpdateFallbackMovement();
            }
        }

        TryContactDamage();
        EnsureGroundedVisuals();
    }

    public void StopAI()
    {
        isDead = true;

        if (agent != null && agent.enabled)
        {
            agent.isStopped = true;
            agent.enabled = false;
        }

        transform.localScale = baseScale;
        RestoreRendererColors();
    }

    public void ConfigureArchetype(EnemyArchetype newArchetype)
    {
        archetype = newArchetype;

        Health health = GetComponent<Health>();
        Carvable carvable = GetComponent<Carvable>();

        if (archetype == EnemyArchetype.Skitter)
        {
            transform.localScale = new Vector3(0.17f, 0.17f, 0.17f);
            baseContactDamage = 7;
            contactDamageRange = 1.05f;
            contactDamageCooldown = 0.75f;
            attackWindupDuration = 0.14f;
            attackRecoverDuration = 0.12f;
            attackScaleMultiplier = 1.22f;

            if (agent != null)
            {
                agent.speed = 5.4f;
                agent.acceleration = 11f;
                agent.angularSpeed = 180f;
            }

            if (health != null)
            {
                health.ConfigureState(55, 55, true);
            }

            if (carvable != null)
            {
                carvable.maxCarves = 1;
            }

            TintBody(new Color(0.55f, 0.8f, 0.95f, 1f));
        }
        else
        {
            transform.localScale = new Vector3(0.25f, 0.25f, 0.25f);
            baseContactDamage = 10;
            contactDamageRange = 1.35f;
            contactDamageCooldown = 1.1f;
            attackWindupDuration = 0.22f;
            attackRecoverDuration = 0.18f;
            attackScaleMultiplier = 1.12f;

            if (agent != null)
            {
                agent.speed = 3.5f;
                agent.acceleration = 8f;
                agent.angularSpeed = 120f;
            }

            if (health != null)
            {
                health.ConfigureState(100, 100, true);
            }

            if (carvable != null)
            {
                carvable.maxCarves = 3;
            }

            TintBody(Color.white);
        }

        baseScale = transform.localScale;
        currentContactDamage = CalculateContactDamage();

        if (agent != null)
        {
            baseMoveSpeed = agent.speed;
            ApplyRunDifficulty();
        }

        if (health != null)
        {
            health.RefreshDamageFlashBaseline();
        }
    }

    private void ApplyRunDifficulty()
    {
        if (!scaleSpeedWithRunDifficulty || agent == null || RunManager.Instance == null)
        {
            return;
        }

        float combatMultiplier = RunManager.Instance.GetCombatDifficultyMultiplier();
        float speedMultiplier = 1f + (combatMultiplier - 1f) * Mathf.Clamp01(speedScalingStrength);
        agent.speed = baseMoveSpeed * speedMultiplier;
        currentContactDamage = CalculateContactDamage();
    }

    private void TryContactDamage()
    {
        if (player == null || Time.time < nextDamageTime || isAttacking)
        {
            return;
        }

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        if (distanceToPlayer > contactDamageRange)
        {
            return;
        }

        Health playerHealth = player.GetComponent<Health>();

        if (playerHealth == null || playerHealth.IsDead)
        {
            return;
        }

        StartCoroutine(ContactAttackRoutine(playerHealth));
    }

    private void UpdateFallbackMovement()
    {
        if (player == null)
        {
            return;
        }

        Vector3 currentPosition = transform.position;
        Vector3 targetPosition = player.position;
        Vector3 toPlayer = targetPosition - currentPosition;
        toPlayer.y = 0f;

        if (toPlayer.sqrMagnitude < 0.01f)
        {
            return;
        }

        float speed = agent != null ? agent.speed : 3.5f;
        Vector3 step = toPlayer.normalized * speed * Time.deltaTime;
        transform.position += step;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toPlayer.normalized, Vector3.up), Time.deltaTime * 8f);
    }

    private IEnumerator ContactAttackRoutine(Health playerHealth)
    {
        if (playerHealth == null)
        {
            yield break;
        }

        isAttacking = true;
        nextDamageTime = Time.time + contactDamageCooldown;

        if (agent != null && agent.enabled)
        {
            agent.isStopped = true;
        }

        transform.localScale = baseScale * attackScaleMultiplier;
        SetRendererColors(attackTelegraphColor);
        AudioCuePlayer.PlayTelegraph(transform.position);
        yield return new WaitForSeconds(attackWindupDuration);

        if (!isDead && player != null && !playerHealth.IsDead && CanLandAttack(playerHealth))
        {
            playerHealth.ReceiveHit(currentContactDamage,transform.position);
            if(Debug.isDebugBuild)Debug.Log($"{gameObject.name} hit the player for {currentContactDamage} damage.");
        }

        yield return new WaitForSeconds(attackRecoverDuration);
        transform.localScale = baseScale;
        RestoreRendererColors();

        if (agent != null && agent.enabled)
        {
            agent.isStopped = false;
        }

        isAttacking = false;
    }

    private int CalculateContactDamage()
    {
        if (RunManager.Instance == null)
        {
            return Mathf.Max(1, baseContactDamage);
        }

        float combatMultiplier = RunManager.Instance.GetCombatDifficultyMultiplier();
        return Mathf.Max(1, Mathf.RoundToInt(baseContactDamage * combatMultiplier));
    }

    private bool CanLandAttack(Health playerHealth)
    {
        if (playerHealth == null)
        {
            return false;
        }

        Collider enemyCollider = GetComponent<Collider>();
        Collider playerCollider = playerHealth.GetComponent<Collider>();

        Vector3 enemyPoint = enemyCollider != null ? enemyCollider.ClosestPoint(player.position) : transform.position;
        Vector3 playerPoint = playerCollider != null ? playerCollider.ClosestPoint(transform.position) : player.position;

        float hitDistance = Vector3.Distance(enemyPoint, playerPoint);

        if (hitDistance > contactDamageRange)
        {
            return false;
        }

        Vector3 toPlayer = playerPoint - transform.position;
        toPlayer.y = 0f;

        if (toPlayer.sqrMagnitude <= 0.0001f)
        {
            return true;
        }

        float angleToPlayer = Vector3.Angle(transform.forward, toPlayer.normalized);
        return angleToPlayer <= attackFacingArcDegrees * 0.5f;
    }

    private void CacheRenderers()
    {
        cachedRenderers = GetComponentsInChildren<Renderer>(true);
        baseRendererColors = new Color[cachedRenderers.Length][];

        for (int rendererIndex = 0; rendererIndex < cachedRenderers.Length; rendererIndex++)
        {
            Material[] materials = cachedRenderers[rendererIndex].materials;
            baseRendererColors[rendererIndex] = new Color[materials.Length];

            for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
            {
                baseRendererColors[rendererIndex][materialIndex] = GetMaterialColor(materials[materialIndex]);
            }
        }
    }

    private void TintBody(Color color)
    {
        SetRendererColors(color);
        CacheRenderers();
    }

    private void SetRendererColors(Color color)
    {
        if (cachedRenderers == null)
        {
            return;
        }

        for (int rendererIndex = 0; rendererIndex < cachedRenderers.Length; rendererIndex++)
        {
            if (cachedRenderers[rendererIndex] == null)
            {
                continue;
            }

            Material[] materials = cachedRenderers[rendererIndex].materials;

            for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
            {
                SetMaterialColor(materials[materialIndex], color);
            }
        }
    }

    private void RestoreRendererColors()
    {
        if (cachedRenderers == null || baseRendererColors == null)
        {
            return;
        }

        for (int rendererIndex = 0; rendererIndex < cachedRenderers.Length; rendererIndex++)
        {
            if (cachedRenderers[rendererIndex] == null || rendererIndex >= baseRendererColors.Length)
            {
                continue;
            }

            Material[] materials = cachedRenderers[rendererIndex].materials;

            for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
            {
                if (materialIndex >= baseRendererColors[rendererIndex].Length)
                {
                    continue;
                }

                SetMaterialColor(materials[materialIndex], baseRendererColors[rendererIndex][materialIndex]);
            }
        }
    }

    private Color GetMaterialColor(Material material)
    {
        if (material == null)
        {
            return Color.white;
        }

        if (material.HasProperty("_BaseColor"))
        {
            return material.GetColor("_BaseColor");
        }

        if (material.HasProperty("_Color"))
        {
            return material.color;
        }

        return Color.white;
    }

    private void SetMaterialColor(Material material, Color color)
    {
        if (material == null)
        {
            return;
        }

        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }

        if (material.HasProperty("_Color"))
        {
            material.color = color;
        }
    }

    private void EnsureGroundedVisuals()
    {
        if (cachedRenderers == null || cachedRenderers.Length == 0)
        {
            return;
        }

        Bounds? combinedBounds = null;

        foreach (Renderer renderer in cachedRenderers)
        {
            if (renderer == null || !renderer.enabled)
            {
                continue;
            }

            if (combinedBounds.HasValue)
            {
                Bounds value = combinedBounds.Value;
                value.Encapsulate(renderer.bounds);
                combinedBounds = value;
            }
            else
            {
                combinedBounds = renderer.bounds;
            }
        }

        if (!combinedBounds.HasValue)
        {
            return;
        }

        Vector3 rayOrigin = transform.position + Vector3.up * 4f;
        Collider[] ownColliders = GetComponentsInChildren<Collider>(true);
        RaycastHit[] hits = Physics.RaycastAll(rayOrigin, Vector3.down, 12f);

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        bool foundGround = false;
        float groundY = 0f;

        foreach (RaycastHit hit in hits)
        {
            Collider hitCollider = hit.collider;

            if (hitCollider == null)
            {
                continue;
            }

            bool isOwnCollider = false;

            foreach (Collider ownCollider in ownColliders)
            {
                if (ownCollider == hitCollider)
                {
                    isOwnCollider = true;
                    break;
                }
            }

            if (isOwnCollider || hitCollider.isTrigger)
            {
                continue;
            }

            groundY = hit.point.y;
            foundGround = true;
            break;
        }

        if (!foundGround)
        {
            return;
        }

        float minVisualY = combinedBounds.Value.min.y;
        float desiredMinY = groundY + 0.03f;
        float delta = desiredMinY - minVisualY;

        if (Mathf.Abs(delta) <= 0.001f)
        {
            return;
        }

        transform.position += new Vector3(0f, delta, 0f);

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.Warp(transform.position);
        }
    }
}
