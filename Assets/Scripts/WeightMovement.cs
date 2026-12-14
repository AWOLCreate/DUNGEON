using UnityEngine;

public class WeightMovement : MonoBehaviour
{
    private enum LoadTier
    {
        Light,
        Burdened,
        Heavy
    }

    private Inventory inventory;
    private StarterAssets.FirstPersonController controller;

    public float normalMoveSpeed = 4f;
    public float mediumMoveSpeed = 2.8f;
    public float heavyMoveSpeed = 1.6f;

    public float normalSprintSpeed = 6f;
    public float mediumSprintSpeed = 4f;
    public float heavySprintSpeed = 2.2f;

    private float environmentMoveMultiplier = 1f;
    private LoadTier currentLoadTier = LoadTier.Light;
    private bool hasResolvedLoadTier;

    void Start()
    {
        inventory = GetComponent<Inventory>();
        controller = GetComponent<StarterAssets.FirstPersonController>();
    }

    void Update()
    {
        if (inventory == null || controller == null) return;

        float weightPercent = inventory.currentWeight / inventory.MaxWeight;
        LoadTier nextLoadTier;

        if (weightPercent < 0.4f)
        {
            controller.MoveSpeed = normalMoveSpeed * environmentMoveMultiplier;
            controller.SprintSpeed = normalSprintSpeed * environmentMoveMultiplier;
            nextLoadTier = LoadTier.Light;
        }
        else if (weightPercent < 0.75f)
        {
            controller.MoveSpeed = mediumMoveSpeed * environmentMoveMultiplier;
            controller.SprintSpeed = mediumSprintSpeed * environmentMoveMultiplier;
            nextLoadTier = LoadTier.Burdened;
        }
        else
        {
            controller.MoveSpeed = heavyMoveSpeed * environmentMoveMultiplier;
            controller.SprintSpeed = heavySprintSpeed * environmentMoveMultiplier;
            nextLoadTier = LoadTier.Heavy;
        }

        if (!hasResolvedLoadTier || nextLoadTier != currentLoadTier)
        {
            if(hasResolvedLoadTier)AudioCuePlayer.Play("Equip",transform.position,Bus.Movement,.23f);
            currentLoadTier = nextLoadTier;
            hasResolvedLoadTier = true;
            PostLoadTierNotice(nextLoadTier);
        }
    }

    public void SetEnvironmentalMoveMultiplier(float multiplier)
    {
        environmentMoveMultiplier = Mathf.Clamp(multiplier, 0.2f, 1f);
    }

    public void ResetEnvironmentalMoveMultiplier()
    {
        environmentMoveMultiplier = 1f;
    }

    private void PostLoadTierNotice(LoadTier tier)
    {
        if (!Application.isPlaying || RunManager.Instance == null)
        {
            return;
        }

        switch (tier)
        {
            case LoadTier.Burdened:
                RunManager.Instance.PostNotice("Load burdened. Movement speed is reduced.");
                break;
            case LoadTier.Heavy:
                RunManager.Instance.PostNotice("Load heavy. Sprinting is now sluggish.");
                break;
            default:
                if (inventory != null && inventory.currentWeight > 0f)
                {
                    RunManager.Instance.PostNotice("Load light again. Full movement speed restored.");
                }
                break;
        }
    }
}
