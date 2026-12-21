using UnityEngine;

[CreateAssetMenu(menuName="Expeditions/Generation")]
public sealed class GenerationProfile:ScriptableObject
{
    [Range(6,16)] public int spine=8;
    public float[] additions={1,.30f,.40f};
    [Tooltip("Buried, Crimson, Deep Crimson, Abyss. Entrance and outer ruins are excluded.")]
    [Range(0,1)] public float[] opportunity={.05f,.15f,.30f,.50f};
    public float Chance(int band)=>band>=2 && band<=5 && opportunity!=null && opportunity.Length>=4
        ? Mathf.Clamp01(opportunity[band-2]):0;
    public int seedOverride;
}
