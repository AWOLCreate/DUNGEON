using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    public event System.Action<string> AnimationAction;
    public float attackRange = 3f;
    public int damage = 25;
    public Camera playerCamera;
    [SerializeField] private int baseDamage = 25;
    [SerializeField] private float attackCooldown = 0.28f;

    private float nextAttackTime;
    CombatController combat;
    public int RunBonus=>Mathf.Max(0,damage-baseDamage);
    private DungeonDoorInteractable activeDoor;
    private float activeDoorHoldTime;
    public bool UsingDoor=>activeDoorHoldTime>0;

    private void Start()
    {
        if(GetComponent<NetworkTraveller>())return;
        LiveCharacterAnimation.Install(gameObject);
        if(!GetComponent<PlayerFoley>())gameObject.AddComponent<PlayerFoley>();
        damage = Mathf.Max(damage, baseDamage);
        combat=GetComponent<CombatController>()??gameObject.AddComponent<CombatController>();
        if(!GetComponent<InventoryPanel>())gameObject.AddComponent<InventoryPanel>();
        if(!GetComponent<SkillsPanel>())gameObject.AddComponent<SkillsPanel>();
        if(!GetComponent<CharacterStats>())gameObject.AddComponent<CharacterStats>();
        if(!GetComponent<AbilityCaster>())gameObject.AddComponent<AbilityCaster>();
        if(SkillDebugPanel.Allowed && !GetComponent<SkillDebugPanel>())gameObject.AddComponent<SkillDebugPanel>();

        if (playerCamera != null)
        {
            FirstPersonViewModel.Ensure(playerCamera);
        }
    }

    public void ApplyRunDamageBonus(int damageBonus)
    {
        damage = Mathf.Max(1, baseDamage + Mathf.Max(0, damageBonus));
    }

    void OnApplicationFocus(bool focused)
    {
        if(!focused && combat){combat.SetGuardInput(false);combat.Release();}
    }

    void Update()
    {
        if(GetComponent<NetworkTraveller>())return;
        if(DungeonParty.Menu){combat.SetGuardInput(false);return;}
        if(DungeonParty.Guest){DungeonParty.Controls(this);return;}
        var motor=GetComponent<StarterAssets.FirstPersonController>();
        combat.Gesture(new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y")));
        if(combat.MenuOpen){ResetDoorInteraction();return;}
        if(motor && (motor.Sliding || motor.SlideBlend>.01f))
        {
            // Only the strike is available from a slide. Doors, loot and guard wait for the feet.
            if(Input.GetMouseButtonDown(0))combat.Press();
            if(Input.GetMouseButtonUp(0))combat.Release();
            ResetDoorInteraction();
            return;
        }
        
        if(combat.isActiveAndEnabled && Input.GetMouseButtonDown(1))combat.SetGuardInput(true,combat.ReadGuard());
        if(Input.GetMouseButtonUp(1))combat.SetGuardInput(false);
        var rules=CombatTuning.Live;
        if(Input.GetKeyDown(rules.dodgeKey))
            combat.Dodge(GetComponent<StarterAssets.StarterAssetsInputs>()?.move??Vector2.zero);
        if(Input.GetKeyDown(rules.executeKey))combat.Execute();
        // The same key withdraws a strike that has not committed; otherwise it draws or sheathes.
        bool withdrew=Input.GetKeyDown(rules.feintKey) && combat.Feint();
        if(!withdrew && Input.GetKeyDown(KeyCode.Q) && !GetComponent<Inventory>().ToggleDraw())AudioCuePlayer.UI("Denied");
        if(Input.GetMouseButtonDown(0))Attack();
        if(Input.GetMouseButtonUp(0))combat.Release();
        if(!combat.CanInteract){ResetDoorInteraction();return;}
        UpdateDoorInteraction();

        if (Input.GetKeyDown(KeyCode.F))
        {
            TryPickup();
        }

        if (Input.GetKeyDown(KeyCode.E) && activeDoor == null)
        {
            TryCarve();
        }
        if (Input.GetKeyDown(KeyCode.G))
        {
            DropItem();
        }
    }

    void Attack()
    {
        if(!combat.CanInteract){combat.Press();return;}
        if (Time.time < nextAttackTime)
        {
            return;
        }

        if (TryGetCenterHit(out var hit))
        {
            if(hit.collider.TryGetComponent<CampStation>(out var camp)){nextAttackTime=Time.time+attackCooldown;camp.Press(this);return;}
            if(hit.collider.TryGetComponent<ExpeditionTable>(out var table)){table.Open();return;}
            if(hit.collider.GetComponent<TravelButton>() || hit.collider.GetComponent<SellButton>() ||
               hit.collider.GetComponent<GuildUpgradeStation>() || hit.collider.GetComponent<WorldProcessStation>() || hit.collider.GetComponent<SkillMerchantStation>() || hit.collider.GetComponent<ArmourerStation>())
                nextAttackTime=Time.time+attackCooldown;

            TravelButton travelButton = hit.collider.GetComponent<TravelButton>();

            if (travelButton != null)
            {
                travelButton.Press();
                AnimationAction?.Invoke("CaravanConfirm");
                return;
            }

            SellButton sellButton = hit.collider.GetComponent<SellButton>();

            if (sellButton != null)
            {
                Inventory inventory = GetComponent<Inventory>();

                if (inventory != null)
                {
                    if(sellButton.Press(inventory))AnimationAction?.Invoke("DepositLoot");
                }

                return;
            }

            if (hit.collider.TryGetComponent<ArmourerStation>(out var armourer))
            {
                armourer.Press(this);
                return;
            }

            if (hit.collider.TryGetComponent<SkillMerchantStation>(out var spellwright))
            {
                spellwright.Press(this);
                return;
            }

            GuildUpgradeStation guildUpgradeStation = hit.collider.GetComponent<GuildUpgradeStation>();

            if (guildUpgradeStation != null)
            {
                Inventory inventory = GetComponent<Inventory>();

                if (inventory != null)
                {
                    int before=inventory.gold;
                    guildUpgradeStation.Press(inventory);
                    if(inventory.gold<before)AnimationAction?.Invoke("GuildPurchase");
                }

                return;
            }

            WorldProcessStation worldProcessStation = hit.collider.GetComponent<WorldProcessStation>();

            if (worldProcessStation != null)
            {
                Inventory inventory = GetComponent<Inventory>();
                worldProcessStation.Press(inventory);
                return;
            }

        }
        combat.Press();
    }

    public float GetDoorHoldProgress(DungeonDoorInteractable door)
    {
        if (door == null || activeDoor != door)
        {
            return 0f;
        }

        return Mathf.Clamp01(activeDoorHoldTime / Mathf.Max(0.1f, door.HoldDuration));
    }

    void TryCarve()
    {
        if (TryGetCenterHit(out var hit))
        {
            if(Debug.isDebugBuild)Debug.Log("Carve hit: " + hit.collider.name);

            Carvable carvable = hit.collider.GetComponent<Carvable>();
            if (carvable != null)
            {
                if(carvable.Hunted)
                {
                    if(carvable.Begin(this,true))AnimationAction?.Invoke("Carve");
                    else AudioCuePlayer.UI("Denied",.2f);
                }
                else
                {
                    if(carvable.CanCarve)AnimationAction?.Invoke("Carve");
                    carvable.Carve();
                }
            }
        }
    }
    void TryPickup()
    {
        if (TryGetCenterHit(out var hit))
        {
            LootItem loot = hit.collider.GetComponent<LootItem>();

            if (loot != null)
            {
                Inventory inventory = GetComponent<Inventory>();

                if (inventory != null)
                {
                    if (inventory.Collect(loot))
                    {
                        AnimationAction?.Invoke("Pickup");

                    }
                }
            }
        }
    }

    void DropItem()
    {
        Inventory inventory = GetComponent<Inventory>();

        if (inventory != null)
        {
            Vector3 dropPosition = transform.position + transform.forward * 1.05f + Vector3.up * .72f;
            int index=inventory.items.FindLastIndex(item=>!item.equipped);
            if(inventory.Drop(index,1,dropPosition))AnimationAction?.Invoke("Drop");
            else AudioCuePlayer.UI("Denied");
        }
    }



    private void UpdateDoorInteraction()
    {
        if (!TryGetCenterHit(out RaycastHit hit))
        {
            ResetDoorInteraction();
            return;
        }

        DungeonDoorInteractable door = hit.collider.GetComponent<DungeonDoorInteractable>();

        if (door == null || !door.CanUse)
        {
            ResetDoorInteraction();
            return;
        }

        if (activeDoor != door)
        {
            ResetDoorInteraction();
            activeDoor = door;
        }

        if (!Input.GetKey(KeyCode.E))
        {
            if(UsingDoor)AudioCuePlayer.UI("Cancel",.14f);
            activeDoorHoldTime = 0f;
            return;
        }

        if(!UsingDoor)AudioCuePlayer.Play("Latch",door.transform.position);
        activeDoorHoldTime += Time.deltaTime;

        if (activeDoorHoldTime >= door.HoldDuration)
        {
            activeDoorHoldTime=0;
            door.Use(gameObject);
            AnimationAction?.Invoke("OpenDoor");
            ResetDoorInteraction();
        }
    }

    public bool TryGetCenterHit(out RaycastHit hit)
    {
        hit = default;

        if (playerCamera == null || combat && combat.MenuOpen)
        {
            return false;
        }

        Ray ray = playerCamera.ScreenPointToRay(
            new Vector3(Screen.width / 2f, Screen.height / 2f, 0f)
        );

        if (!TryGetComponent<ThirdPersonAnimationTest>(out var view) || !view.IsThirdPerson)
            return Physics.Raycast(ray, out hit, attackRange);

        // Measure interaction reach from the player, not from the chase camera.
        var pivot = transform.TransformPoint(GetComponent<CharacterController>().center);
        ray.origin = ray.GetPoint(Mathf.Max(0, Vector3.Dot(pivot-ray.origin,ray.direction)));
        return Physics.Raycast(ray, out hit, attackRange) && !hit.collider.transform.IsChildOf(transform);
    }

    private void ResetDoorInteraction()
    {
        if(UsingDoor)AudioCuePlayer.UI("Cancel",.14f);
        activeDoor = null;
        activeDoorHoldTime = 0f;
    }
}
