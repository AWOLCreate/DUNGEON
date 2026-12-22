using UnityEngine;

public class DungeonDoorInteractable : MonoBehaviour
{
    [SerializeField] private string promptLabel = "Enter Dungeon";
    [SerializeField] private float holdDuration = 1.8f;
    [SerializeField] private float reuseCooldown = 0.8f;
    [SerializeField] private Vector3 teleportTarget;
    [SerializeField] private Vector3 facingDirection = Vector3.forward;

    private float nextUsableTime;
    private DungeonDoorInteractable linkedDoor;

    // The door that leads back out into the day (its other side is outside the walls).
    public bool Out => promptLabel == "Return Outside";
    public float HoldDuration => Mathf.Max(0.1f, holdDuration);
    public bool CanUse => Time.time >= nextUsableTime;

    public void Configure(string newPromptLabel, Vector3 newTeleportTarget, Vector3 newFacingDirection, DungeonDoorInteractable newLinkedDoor)
    {
        promptLabel = string.IsNullOrWhiteSpace(newPromptLabel) ? "Use Door" : newPromptLabel;
        teleportTarget = newTeleportTarget;
        facingDirection = newFacingDirection.sqrMagnitude > 0.01f ? newFacingDirection.normalized : Vector3.forward;
        linkedDoor = newLinkedDoor;
    }

    public string GetPromptText(float holdProgress = 0f)
    {
        if (!CanUse)
        {
            return string.Empty;
        }

        if (holdProgress > 0.01f)
        {
            return $"Hold {ControlBindings.Label(ControlAction.Use)}  {promptLabel}  {Mathf.RoundToInt(Mathf.Clamp01(holdProgress) * 100f)}%";
        }

        return $"Hold {ControlBindings.Label(ControlAction.Use)}  {promptLabel}";
    }

    public void Use(GameObject player)
    {
        if (player == null || !CanUse)
        {
            return;
        }

        CharacterController characterController = player.GetComponent<CharacterController>();

        if (characterController != null)
        {
            bool wasEnabled = characterController.enabled;
            characterController.enabled = false;
            player.transform.position = teleportTarget;
            characterController.enabled = wasEnabled;
        }
        else
        {
            player.transform.position = teleportTarget;
        }

        Vector3 flattenedFacing = new Vector3(facingDirection.x, 0f, facingDirection.z);

        if (flattenedFacing.sqrMagnitude > 0.01f)
        {
            player.transform.rotation = Quaternion.LookRotation(flattenedFacing.normalized, Vector3.up);
        }

        nextUsableTime = Time.time + reuseCooldown;

        if (linkedDoor != null)
        {
            linkedDoor.nextUsableTime = Time.time + reuseCooldown;
        }

        if (RunManager.Instance != null)
        {
            RunManager.Instance.PostNotice($"{promptLabel}.");
        }

        AudioCuePlayer.Play("Door",teleportTarget,Bus.Environment);
        FxWorks.Travelled(teleportTarget,flattenedFacing.normalized);
    }
}
