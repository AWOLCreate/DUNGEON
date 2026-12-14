using System;
using UnityEngine;

// One stretch of a destination's depth: what it looks like, what lives there and what can be taken from it.
[Serializable]
public sealed class DepthRegion
{
    public string id,title;
    [TextArea] public string identity;
    [Tooltip("Logical depth bands this region covers, inclusive. 0 entrance, 1 outer, 2 to 5 deep.")]
    public int fromBand,toBand;
    [Tooltip("Room themes the generator may place in this region.")]
    public string[] themes={};
    public Color light=new(1,.39f,.055f);
    [Tooltip("Index into the biome's acoustic responses for ordinary rooms here.")]
    public int tone;
    public MonsterDefinition[] residents={};
    public ItemDefinition[] treasure={};
    public ItemDefinition[] materials={};
    public bool Covers(int band)=>band>=fromBand && band<=toBand;
}

[CreateAssetMenu(menuName="Expeditions/Biome")]
public sealed class BiomeDefinition:ScriptableObject
{
    public GameObject[] kit;
    public ItemDefinition[] spoils;
    public MonsterDefinition[] residents;
    public GenerationProfile generation;
    public StoneResponse[] responses=StoneResponse.Defaults();
    public Color[] flames={new(1,.39f,.055f),new(1,.048f,.022f),new(.05f,.46f,1)};

    [Header("Multi-biome")]
    [Tooltip("Which architecture builder raises this biome's rooms. Empty is the Kista fortress.")]
    public string architecture="";
    public DepthRegion[] regions={};
    [Tooltip("The boss raised when a boss site is accepted. Empty falls back to Kista's sovereign.")]
    public MonsterDefinition boss;
    [Tooltip("How the boss-bearing region announces itself. Kista: azure flame.")]
    public string bossSignal="";
    [Tooltip("Dynamic environmental events that may occur here.")]
    public string[] events={};

    public DepthRegion Region(int band)
    {
        if(regions!=null)foreach(var r in regions)if(r.Covers(band))return r;
        return null;
    }
}
