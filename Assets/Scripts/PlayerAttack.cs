using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    public event System.Action<string> AnimationAction;
    // A stop's menu (HubMenu) did what a click on the old station did: play the same gesture.
    internal void Perform(string action)=>AnimationAction?.Invoke(action);
    public float attackRange = 3f;
    public int damage = 25;
    public Camera playerCamera;
    [SerializeField] private int baseDamage = 25;
    [SerializeField] private float attackCooldown = 0.28f;

    private float nextAttackTime;
    CombatController combat;
    Health health;
    float struckAt=-9;int lastHealth=-1;
    public float SinceStruck=>Time.time-struckAt;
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
        // Rebound walk, jump and sprint keys reach this player's Starter Assets actions.
        ControlBindings.Apply(GetComponent<UnityEngine.InputSystem.PlayerInput>());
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
        // When this player was last struck (health fell): the late-feint guard waits half a second after a hit.
        if(!health)health=GetComponent<Health>();
        if(health){if(lastHealth>=0 && health.CurrentHealth<lastHealth)struckAt=Time.time;lastHealth=health.CurrentHealth;}
        var arts=WeaponArts.Of(combat);
        if(DungeonParty.Menu){combat.SetGuardInput(false);if(arts)arts.SetAim(false);return;}
        if(DungeonParty.Guest){DungeonParty.Controls(this);return;}
        var motor=GetComponent<StarterAssets.FirstPersonController>();
        combat.Gesture(new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y")));
        // A bow in hand never guards: its aim key (by default the guard key, right mouse) is held to aim instead.
        bool bow=combat.CannotGuard;
        if(arts)arts.SetAim(bow && ControlBindings.Held(ControlAction.Aim));
        if(combat.MenuOpen){ResetDoorInteraction();return;}
        if(motor && (motor.Sliding || motor.SlideBlend>.01f))
        {
            // Only the strike is available from a slide. Doors, loot and guard wait for the feet.
            if(GameKeys.MouseDown(0))combat.Press();
            if(GameKeys.MouseUp(0))combat.Release();
            ResetDoorInteraction();
            return;
        }
        
        if(!bow && combat.isActiveAndEnabled && ControlBindings.Down(ControlAction.Guard))combat.SetGuardInput(true,combat.ReadGuard());
        // The bow's draw on a key of its own: held to pull, released to loose (on the attack button it goes through Press).
        if(bow && arts && !ControlBindings.DrawOnAttack)
        {
            if(ControlBindings.Down(ControlAction.DrawBow))arts.Begin();
            if(ControlBindings.Up(ControlAction.DrawBow))arts.Loose();
        }
        if(ControlBindings.Up(ControlAction.Guard))combat.SetGuardInput(false);
        if(ControlBindings.Down(ControlAction.Dodge))
            combat.Dodge(GetComponent<StarterAssets.StarterAssetsInputs>()?.move??Vector2.zero);
        if(ControlBindings.Down(ControlAction.Finish))combat.Execute();
        // Feint withdraws a strike that has not committed. Draw / sheathe is its own control; by default it shares the feint
        // key, and then a press that could not feint falls through to it, but not mid-fight (ControlBindings.DrawWaits):
        // a late feint never leaves the player empty-handed.
        bool withdrew=ControlBindings.Down(ControlAction.Feint) && combat.Feint();
        bool late=ControlBindings.FeintSharesDraw && ControlBindings.DrawWaits(combat.Phase,Time.time-struckAt);
        if(!withdrew && !late && ControlBindings.Down(ControlAction.Draw) && !GetComponent<Inventory>().ToggleDraw())AudioCuePlayer.UI("Denied");
        if(GameKeys.MouseDown(0))Attack();
        if(GameKeys.MouseUp(0))combat.Release();
        if(!combat.CanInteract){ResetDoorInteraction();return;}
        UpdateDoorInteraction();

        if (ControlBindings.Down(ControlAction.PickUp))
        {
            TryPickup();
        }

        if (ControlBindings.Down(ControlAction.Use) && activeDoor == null)
        {
            TryCarve();
        }
        if (ControlBindings.Down(ControlAction.Drop))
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
            if(hit.collider.GetComponentInParent<HubStop>() is {} stop){nextAttackTime=Time.time+attackCooldown;stop.Press(this);return;}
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
        if(BodyPanel.TryOpen(this))return;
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

        if (!ControlBindings.Held(ControlAction.Use))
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
