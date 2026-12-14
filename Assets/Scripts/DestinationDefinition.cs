using UnityEngine;

[CreateAssetMenu(menuName="Expeditions/Destination")]
public sealed class DestinationDefinition:ScriptableObject
{
    public string id="kista", title="The Ruins of Kista";
    [TextArea] public string description="An ancient fortress swallowed by the earth. Its outer structures have been reclaimed by nature, but explorers report that its underground halls remain strangely intact. Those who spend the night nearby claim to discover passages that were previously inaccessible. Few have returned from its deepest chambers.";
    public string danger="Low to moderate, rising with depth", loot="Hides, old silver and forgotten relics";
    public int travelCost,days=3;
    public bool unlocked=true;
    public Texture2D preview;
    public BiomeDefinition biome;
    public static DestinationDefinition Selected {get;internal set;}
    public static DestinationDefinition Active => Selected ? Selected : Resources.Load<DestinationDefinition>("Kista/Ruins");
}
