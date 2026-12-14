using UnityEngine;

[CreateAssetMenu(menuName="Expeditions/Biome")]
public sealed class BiomeDefinition:ScriptableObject
{
    public GameObject[] kit;
    public ItemDefinition[] spoils;
    public MonsterDefinition[] residents;
    public GenerationProfile generation;
    public StoneResponse[] responses=StoneResponse.Defaults();
    public Color[] flames={new(1,.39f,.055f),new(1,.048f,.022f),new(.05f,.46f,1)};
}
