using UnityEngine;

// Section 30: effective speed = base speed x load factor x injury factor x applicable movement factors.
//   base       normalMoveSpeed / normalSprintSpeed (haste lifts these through StatusBearer.Pace)
//   load       InjuryRules.LoadFactor(share of the Constitution-based carry capacity, Inventory.MaxWeight, counted once)
//   injury     InjuryState.MoveFactor (section 27 bands with hysteresis)
//   other      the environmental multiplier (statuses, slow zones, a drawn bow)
// Load x injury never drops below InjuryTuning.voluntaryFloor; the environmental multiplier and death are applied as they
// are (PlayerDeathHandler disables this component), so the floor never overrides an explicit immobilization.
// The locomotion rig follows the controller's actual velocity, so gait speed and footfalls follow this result.
public class WeightMovement : MonoBehaviour
{
    private Inventory inventory;
    private StarterAssets.FirstPersonController controller;
    private InjuryState injury;

    public float normalMoveSpeed = 4f;
    // Older three-tier speeds, kept so saved scenes and prefabs keep their serialized values. No longer read.
    public float mediumMoveSpeed = 2.8f;
    public float heavyMoveSpeed = 1.6f;

    public float normalSprintSpeed = 6f;
    public float mediumSprintSpeed = 4f;
    public float heavySprintSpeed = 2.2f;

    private float environmentMoveMultiplier = 1f;
    private int loadBand = -1;

    // What was last applied, for the inventory line and the trials.
    public float LoadShare {get;private set;}
    public float LoadFactor {get;private set;}=1;
    public float InjuryFactor {get;private set;}=1;
    public float Environment=>environmentMoveMultiplier;
    public float Walk {get;private set;}
    public int LoadBand=>Mathf.Max(0,loadBand);

    void Start()
    {
        inventory = GetComponent<Inventory>();
        controller = GetComponent<StarterAssets.FirstPersonController>();
        injury = InjuryState.Of(this);
    }

    void Update()
    {
        if (inventory == null || controller == null) return;
        Apply();
    }

    // Computes and writes the controller's speeds now (also called by the trials).
    public void Apply()
    {
        if (inventory == null) inventory = GetComponent<Inventory>();
        if (controller == null) controller = GetComponent<StarterAssets.FirstPersonController>();
        if (injury == null) injury = InjuryState.Of(this);
        if (inventory == null || controller == null) return;
        LoadShare = inventory.currentWeight / Mathf.Max(.01f, inventory.MaxWeight);
        int band = InjuryRules.LoadBand(LoadShare);
        LoadFactor = InjuryTuning.Live.loadMove[band];
        InjuryFactor = injury ? injury.MoveFactor : 1f;
        float voluntary = InjuryRules.Voluntary(LoadFactor, InjuryFactor);
        controller.MoveSpeed = Walk = normalMoveSpeed * voluntary * environmentMoveMultiplier;
        controller.SprintSpeed = normalSprintSpeed * voluntary * environmentMoveMultiplier;

        if (band != loadBand)
        {
            if (loadBand >= 0) AudioCuePlayer.Play("Equip", transform.position, Bus.Movement, .23f);
            bool first = loadBand < 0;
            loadBand = band;
            if (!first || band > 0) PostLoadNotice(band);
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

    private void PostLoadNotice(int band)
    {
        if(GuildHud.Showing){GuildHud.LoadChanged(band);return;}
        if (!Application.isPlaying || RunManager.Instance == null) return;
        float factor = InjuryTuning.Live.loadMove[band];
        if (band == 0)
        {
            if (inventory != null && inventory.currentWeight > 0f) RunManager.Instance.PostNotice("Load light again. Full movement speed restored.");
        }
        else RunManager.Instance.PostNotice($"Load {InjuryRules.LoadNames[band].ToLowerInvariant()}: movement {factor:P0}.");
    }
}
