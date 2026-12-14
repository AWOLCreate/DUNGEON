using UnityEngine;

public class SlowZone : MonoBehaviour
{
    [SerializeField] private float moveMultiplier = 0.58f;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }

        WeightMovement movement = other.GetComponent<WeightMovement>();

        if (movement != null)
        {
            movement.SetEnvironmentalMoveMultiplier(moveMultiplier);

            if (RunManager.Instance != null)
            {
                int slowPercent = Mathf.RoundToInt((1f - moveMultiplier) * 100f);
                RunManager.Instance.PostNotice($"Terrain slows movement by {slowPercent}%.");
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }

        WeightMovement movement = other.GetComponent<WeightMovement>();

        if (movement != null)
        {
            movement.ResetEnvironmentalMoveMultiplier();

            if (RunManager.Instance != null)
            {
                RunManager.Instance.PostNotice("Clear footing. Environmental slow removed.");
            }
        }
    }
}
