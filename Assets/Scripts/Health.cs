using System;
using System.Collections;
using UnityEngine;

public class Health : MonoBehaviour
{
    public int maxHealth = 100;
    [SerializeField] private bool scaleWithRunDifficulty = true;
    [SerializeField] private bool enableDamageFlash = true;
    [SerializeField] private Color damageFlashColor = new Color(1f, 0.35f, 0.35f, 1f);
    [SerializeField] private float damageFlashDuration = 0.12f;
    // A body that shows and sounds its hurts in its own way (the King of Kista) is neither painted over nor given a man's cry.
    public bool Flashes {get=>enableDamageFlash;set=>enableDamageFlash=value;}
    public string Cry {get;set;}="Hurt";

    private int baseMaxHealth;
    // From Vitality. Kept apart from the base so guild upgrades and run saves never absorb it.
    private int attributeHealth;
    public int AttributeHealth => attributeHealth;
    private int currentHealth;
    private bool isDead = false;
    private bool hasInitializedState;
    private Renderer[] cachedRenderers;
    private Color[][] originalColors;
    private Coroutine damageFlashRoutine;

    public event Action<int> DamageTaken;
    // Any body taking any damage: the floating numbers listen here.
    public static event Action<Health,int> AnyDamage;
    public event Action Died;
    public event Action Revived;

    public int CurrentHealth => currentHealth;
    public int BaseMaxHealth => baseMaxHealth;
    public float HealthPercent => maxHealth <= 0 ? 0f : (float)currentHealth / maxHealth;
    public bool IsDead => isDead;

    // Every Health on an active object, kept as they come and go: what FindObjectsByType<Health>(Exclude) would
    // return, without the array (R49.10: a status zone asked for that array every 0.4 s).
    public static readonly System.Collections.Generic.List<Health> Active=new();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget()=>Active.Clear();
    void OnEnable(){if(!Active.Contains(this))Active.Add(this);}
    void OnDisable()=>Active.Remove(this);

    void Awake()
    {
        if(TryGetComponent<MonsterBrain>(out var creature) && creature.data)maxHealth=creature.data.hp;
        baseMaxHealth = maxHealth;
        CacheDamageFlashRenderers();
    }

    void Start()
    {
        if (!hasInitializedState)
        {
            InitializeDefaultState();
        }
    }

    public event Action<CombatImpact> Impact;
    // Set by a body that weighs blows itself (a boss broken open, a riposte). Not used for players.
    public System.Func<CombatImpact,int,int> Scale;
    public void ReceiveHit(CombatImpact hit)
    {
        if(isDead || hit.damage<=0 || !hit.source || hit.source==transform)return;
        int amount=DamageKinds.Felt(this,hit);   // what is worn, or what it is, turns part of some kinds away (DamageTypes)
        if(TryGetComponent<CombatController>(out var combat) && combat.isActiveAndEnabled)
        {
            // Section 20: a finishing strike in progress refuses hits (damage, stagger, push, interruption) here, first.
            if(combat.RefuseHit() || combat.Evade(hit) || combat.Deflect(hit))return;
            amount=combat.ResolveIncoming(amount,hit.source.position,hit.stagger,hit.push,hit.strike?.blockable??true,hit.direction);
            // A fighter's own scaling (the expedition's difficulty) applies to what gets past the guard.
            if(Scale!=null && amount>0)amount=Mathf.Max(1,Scale(hit,amount));
        }
        else if(Scale!=null)amount=Mathf.Max(1,Scale(hit,amount));
        // Section 37: the blow's own source is the dealer of whatever health it takes (and of anything its reaction adds).
        var outer=Dealer;Dealer=hit.source;
        try{TakeDamage(amount);if(!isDead)Impact?.Invoke(hit);}
        finally{Dealer=outer;}
    }
    // Section 37: who is dealing the damage being applied right now. Null for anything without an owner: a trap, a fall,
    // a hazard, the clock. Set only around the call that applies it (ReceiveHit above; a status tick; a player-owned device).
    public static Transform Dealer;
    // Health actually lost (always above zero) and who dealt it, raised before death is processed so a lethal blow counts.
    public static event Action<Health,int,Transform> Lost;
    public void ReceiveHit(int amount,Vector3 source,float stagger=0,float push=0)
    {
        if(isDead || amount<=0)return;
        if(TryGetComponent<CombatController>(out var combat) && combat.isActiveAndEnabled)
        {
            if(combat.RefuseHit() || combat.Evade(false,source))return;
            amount=combat.ResolveIncoming(amount,source,stagger,push);
        }
        TakeDamage(amount);
    }

    // Set by a scripted moment (a boss transition) that must not be cut short. Callers say so on screen.
    public bool Invulnerable;
    public void TakeDamage(int amount)
    {
        if (isDead || Invulnerable || Cheats.Guards(this)) return;
        amount = Cheats.Blow(this, amount);

        int before = currentHealth;
        currentHealth -= amount;
        currentHealth = Mathf.Max(0, currentHealth);
        if(before>currentHealth)Lost?.Invoke(this,before-currentHealth,Dealer);
        if(Debug.isDebugBuild)Debug.Log(gameObject.name + " took damage: " + amount);
        DamageTaken?.Invoke(amount);
        AnyDamage?.Invoke(this,amount);
        TriggerDamageFlash();
        if(currentHealth>0 && !string.IsNullOrEmpty(Cry) && !TryGetComponent<MonsterBrain>(out _))AudioCuePlayer.Play(Cry,transform.position,Bus.Combat);

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public void ConfigureState(int newBaseMaxHealth, int newCurrentHealth, bool shouldScaleWithRunDifficulty)
    {
        scaleWithRunDifficulty = shouldScaleWithRunDifficulty;
        baseMaxHealth = Mathf.Max(1, newBaseMaxHealth);
        maxHealth = baseMaxHealth;
        if (!TryGetComponent<MonsterBrain>(out _)) maxHealth += attributeHealth;
        ApplyRunDifficulty();
        currentHealth = Mathf.Clamp(newCurrentHealth, 0, maxHealth);
        isDead = currentHealth <= 0;
        hasInitializedState = true;
    }

    public void SetAttributeHealth(int bonus)
    {
        bonus = Mathf.Max(0, bonus);
        if (bonus == attributeHealth || TryGetComponent<MonsterBrain>(out _)) return;
        int delta = bonus - attributeHealth;
        attributeHealth = bonus;
        maxHealth = Mathf.Max(1, maxHealth + delta);
        currentHealth = Mathf.Clamp(currentHealth + Mathf.Max(0, delta), isDead ? 0 : 1, maxHealth);
    }

    internal void Replica(int max,int value)
    {
        bool was=isDead;
        // The host's maximum already includes this character's attribute bonus; do not add it twice.
        ConfigureState(TryGetComponent<MonsterBrain>(out _)?max:max-attributeHealth,value,false);
        if(!was && isDead)Died?.Invoke();
        if(was && !isDead)Revived?.Invoke();
    }

    public void RestoreFullHealth()
    {
        isDead = false;
        currentHealth = maxHealth;
        hasInitializedState = true;
        Revived?.Invoke();
    }

    public void RestoreHealth(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        bool wasDead = isDead;
        isDead = false;
        FxBody.Healed(this,Mathf.Min(amount,maxHealth-currentHealth),StatusBearer.Of(this,false) is StatusBearer sb && sb.Has(StatusKind.Regeneration));
        currentHealth = Mathf.Clamp(currentHealth + amount, 0, maxHealth);
        hasInitializedState = true;

        if (wasDead && currentHealth > 0)
        {
            Revived?.Invoke();
        }
    }

    public void HealToAtLeastPercent(float healthPercent)
    {
        float clampedPercent = Mathf.Clamp01(healthPercent);
        int targetHealth = Mathf.Max(1, Mathf.RoundToInt(maxHealth * clampedPercent));

        if (currentHealth >= targetHealth && !isDead)
        {
            return;
        }

        bool wasDead = isDead;
        isDead = false;
        currentHealth = Mathf.Clamp(targetHealth, 0, maxHealth);
        hasInitializedState = true;

        if (wasDead && currentHealth > 0)
        {
            Revived?.Invoke();
        }
    }

    public void Revive(float healthPercent = 0.5f)
    {
        isDead = false;
        float clampedPercent = Mathf.Clamp01(healthPercent);
        currentHealth = Mathf.Max(1, Mathf.RoundToInt(maxHealth * clampedPercent));
        hasInitializedState = true;
        FxBody.Revived(this);
        Revived?.Invoke();
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;
        FxBody.Fallen(this);

        if(Debug.isDebugBuild)Debug.Log(gameObject.name + " died");

        EnemyAI enemyAI = GetComponent<EnemyAI>();
        if (enemyAI != null)
        {
            enemyAI.StopAI();
        }

        bool creature=TryGetComponent<MonsterBrain>(out _) || TryGetComponent<KistaSovereign>(out _);
        if(!creature && GetComponent<LiveCharacterAnimation>()==null)StartCoroutine(DeathReactionRoutine());

        Carvable carvable = GetComponent<Carvable>();
        if (!creature && carvable != null)
        {
            carvable.EnableCarving();
        }

        if(!string.IsNullOrEmpty(Cry) && !TryGetComponent<MonsterBrain>(out _))AudioCuePlayer.Play("Fall",transform.position,Bus.Combat);
        Died?.Invoke();
    }

    private void ApplyRunDifficulty()
    {
        if (!scaleWithRunDifficulty || (!GetComponent<EnemyAI>() && !GetComponent<MonsterBrain>()) || RunManager.Instance == null)
        {
            return;
        }

        // Phase X 30: the expedition's difficulty tier adds its own share (ExpeditionDifficulty).
        float difficultyMultiplier = RunManager.Instance.GetCombatDifficultyMultiplier() * ExpeditionDifficulty.Live.health;
        maxHealth = Mathf.Max(1, Mathf.RoundToInt(baseMaxHealth * difficultyMultiplier));
    }

    private void InitializeDefaultState()
    {
        ApplyRunDifficulty();
        currentHealth = maxHealth;
        hasInitializedState = true;
    }

    private void CacheDamageFlashRenderers()
    {
        cachedRenderers = GetComponentsInChildren<Renderer>(true);

        if (cachedRenderers == null || cachedRenderers.Length == 0)
        {
            originalColors = Array.Empty<Color[]>();
            return;
        }

        originalColors = new Color[cachedRenderers.Length][];

        for (int rendererIndex = 0; rendererIndex < cachedRenderers.Length; rendererIndex++)
        {
            Material[] materials = cachedRenderers[rendererIndex].materials;
            originalColors[rendererIndex] = new Color[materials.Length];

            for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
            {
                originalColors[rendererIndex][materialIndex] = GetMaterialColor(materials[materialIndex]);
            }
        }
    }

    public void RefreshDamageFlashBaseline()
    {
        CacheDamageFlashRenderers();
    }

    private IEnumerator DeathReactionRoutine()
    {
        Collider objectCollider = GetComponent<Collider>();
        Carvable carvable = GetComponent<Carvable>();

        if (objectCollider != null && carvable == null)
        {
            objectCollider.enabled = false;
        }

        Vector3 initialScale = transform.localScale;
        Quaternion initialRotation = transform.rotation;
        Quaternion targetRotation = Quaternion.Euler(85f, transform.eulerAngles.y, transform.eulerAngles.z);
        Vector3 targetScale = new Vector3(initialScale.x * 1.08f, initialScale.y * 0.68f, initialScale.z * 1.08f);

        float duration = 0.18f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            transform.rotation = Quaternion.Slerp(initialRotation, targetRotation, t);
            transform.localScale = Vector3.Lerp(initialScale, targetScale, t);
            yield return null;
        }
    }

    private void TriggerDamageFlash()
    {
        if (!enableDamageFlash || cachedRenderers == null || cachedRenderers.Length == 0)
        {
            return;
        }

        if (damageFlashRoutine != null)
        {
            StopCoroutine(damageFlashRoutine);
        }

        damageFlashRoutine = StartCoroutine(DamageFlashRoutine());
    }

    // For a picture of this body (DeathPortrait): the flush of the last blow is over at once.
    public void EndDamageFlash()
    {
        if(damageFlashRoutine==null)return;
        StopCoroutine(damageFlashRoutine);damageFlashRoutine=null;RestoreRendererColors();
    }

    private IEnumerator DamageFlashRoutine()
    {
        // The hit shows as a flush that dies away in three steps over the same time. A body painted one flat red for the whole
        // of it hid its shape, and the blood, sparks and chips that now fly from it.
        BlendRenderersToward(damageFlashColor,.62f);
        yield return new WaitForSeconds(damageFlashDuration*.35f);
        BlendRenderersToward(damageFlashColor,.34f);
        yield return new WaitForSeconds(damageFlashDuration*.3f);
        BlendRenderersToward(damageFlashColor,.14f);
        yield return new WaitForSeconds(damageFlashDuration*.35f);
        RestoreRendererColors();
        damageFlashRoutine = null;
    }

    private void BlendRenderersToward(Color color, float share)
    {
        for (int rendererIndex = 0; rendererIndex < cachedRenderers.Length; rendererIndex++)
        {
            if (cachedRenderers[rendererIndex] == null || rendererIndex >= originalColors.Length)
            {
                continue;
            }

            Material[] materials = cachedRenderers[rendererIndex].materials;

            for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
            {
                if (materialIndex < originalColors[rendererIndex].Length)
                {
                    SetMaterialColor(materials[materialIndex], Color.Lerp(originalColors[rendererIndex][materialIndex], color, share));
                }
            }
        }
    }

    private void RestoreRendererColors()
    {
        for (int rendererIndex = 0; rendererIndex < cachedRenderers.Length; rendererIndex++)
        {
            if (cachedRenderers[rendererIndex] == null || rendererIndex >= originalColors.Length)
            {
                continue;
            }

            Material[] materials = cachedRenderers[rendererIndex].materials;

            for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
            {
                if (materialIndex >= originalColors[rendererIndex].Length)
                {
                    continue;
                }

                SetMaterialColor(materials[materialIndex], originalColors[rendererIndex][materialIndex]);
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
}
