using UnityEngine;

public class PlayerDeathHandler : MonoBehaviour
{
    [SerializeField] private bool allowDebugReviveInput = true;
    [SerializeField] private KeyCode debugReviveKey = KeyCode.Y;
    [SerializeField] [Range(0.05f, 1f)] private float reviveHealthPercent = 0.5f;
    [SerializeField] private Health health;
    [SerializeField] private StarterAssets.FirstPersonController firstPersonController;
    [SerializeField] private PlayerAttack playerAttack;
    [SerializeField] private WeightMovement weightMovement;
    [SerializeField] private ReadyUp readyUp;
    [SerializeField] private CharacterController characterController;

    private bool deathHandled;

    private void Awake()
    {
        if (health == null)
        {
            health = GetComponent<Health>();
        }

        if (firstPersonController == null)
        {
            firstPersonController = GetComponent<StarterAssets.FirstPersonController>();
        }

        if (playerAttack == null)
        {
            playerAttack = GetComponent<PlayerAttack>();
        }

        if (weightMovement == null)
        {
            weightMovement = GetComponent<WeightMovement>();
        }

        if (readyUp == null)
        {
            readyUp = GetComponent<ReadyUp>();
        }

        if (characterController == null)
        {
            characterController = GetComponent<CharacterController>();
        }
    }

    private void Update()
    {
        if (health == null)
        {
            return;
        }

        // The debug revive exists only in development builds (RR-001); players never see it named.
        if (Debug.isDebugBuild && !DungeonParty.Guest && !DungeonParty.Host && deathHandled && allowDebugReviveInput && health.IsDead && GameKeys.Down(debugReviveKey))
        {
            RevivePlayer();
            return;
        }

        if(deathHandled && !health.IsDead)
        {
            RestoreControls();
            return;
        }
        if (deathHandled || !health.IsDead)
        {
            return;
        }

        HandleDeath();
    }

    private void HandleDeath()
    {
        deathHandled = true;

        if (firstPersonController != null)
        {
            firstPersonController.enabled = false;
        }

        if (playerAttack != null)
        {
            playerAttack.enabled = false;
        }

        if (weightMovement != null)
        {
            weightMovement.enabled = false;
        }

        if (readyUp != null)
        {
            readyUp.enabled = false;
        }

        if (characterController != null)
        {
            characterController.enabled = false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Debug.Log("Player died. Run continues unless all players are dead.");
        if (RunManager.Instance != null) RunManager.Instance.NoteFall();

        if (RunManager.Instance != null)
        {
            // Alone, the expedition ends: the death screen (DeathScreen) takes over. In a party, the others can carry you home.
            if (RunManager.Solo) { RunManager.Instance.BeginSoloDeath(); DeathScreen.Show(); }
            else RunManager.Instance.PostNotice("You are down. Your party can take items from your body. If the party returns to camp with you, you revive at full health but lose purchased stat bonuses.");
        }
    }

    public void RevivePlayer()
    {
        if (health == null)
        {
            return;
        }
        if (RunManager.Instance != null) RunManager.Instance.CancelSoloDeath();

        health.Revive(reviveHealthPercent);
        RestoreControls();
    }

    private void RestoreControls()
    {
        deathHandled = false;

        if (characterController != null)
        {
            characterController.enabled = true;
        }

        if (firstPersonController != null)
        {
            firstPersonController.enabled = true;
        }

        if (playerAttack != null)
        {
            playerAttack.enabled = true;
        }

        if (weightMovement != null)
        {
            weightMovement.enabled = true;
        }

        if (readyUp != null)
        {
            readyUp.enabled = true;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        Debug.Log("Player revived; controls restored.");

        if (RunManager.Instance != null)
        {
            RunManager.Instance.PostNotice("You are back on your feet.");
        }
    }
}
