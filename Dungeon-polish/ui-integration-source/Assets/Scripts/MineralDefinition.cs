using System.Linq;
using UnityEngine;

public enum DepositQuality{Poor,Ordinary,Rich,Exceptional}

// Phase X sections 24-27: one mineral of the resource library and how its deposits are configured.
[CreateAssetMenu(menuName="Expeditions/Mineral")]
public sealed class MineralDefinition:ScriptableObject
{
    public string id,title;
    [TextArea] public string uses;
    public ItemDefinition item;
    [Tooltip("Depth bands where deposits of this mineral may form, inclusive.")]
    public int fromBand,toBand=5;
    [Tooltip("Relative chance among the minerals allowed in a band.")]
    [Min(0)] public float frequency=1;
    [Tooltip("0 basic pickaxe, 1 reinforced pickaxe, 2 advanced mining tool.")]
    [Range(0,2)] public int tool;
    [Tooltip("Seconds of work per piece with the required tool.")]
    [Min(.2f)] public float hardness=1.5f;
    [Tooltip("Pieces in an ordinary deposit.")]
    [Min(1)] public int yield=4;
    public Color vein=Color.white;
    public bool crystal;

    public static MineralDefinition[] Library => Resources.LoadAll<MineralDefinition>("World/Hollowdeep/Minerals").OrderBy(m=>m.item?m.item.value:0).ToArray();

    // Quality changes how much a deposit holds and how long each piece takes; never the item itself, so inventories do not fragment.
    public static int Pieces(MineralDefinition m,DepositQuality q)=>Mathf.Max(1,Mathf.RoundToInt(m.yield*(q switch{DepositQuality.Poor=>.5f,DepositQuality.Rich=>1.5f,DepositQuality.Exceptional=>2.25f,_=>1f})));
    public static float Duration(MineralDefinition m,DepositQuality q)=>m.hardness*(q==DepositQuality.Exceptional?1.25f:q==DepositQuality.Poor?.85f:1f);

    // Pick the mineral and quality for a deposit at this band, from a seeded stream.
    public static (MineralDefinition mineral,DepositQuality quality) Roll(System.Random rng,int band,MineralDefinition[] library=null)
    {
        library??=Library;
        var allowed=library.Where(m=>band>=m.fromBand && band<=m.toBand && m.frequency>0).ToArray();
        if(allowed.Length==0)return (null,DepositQuality.Poor);
        float total=allowed.Sum(m=>m.frequency),roll=(float)rng.NextDouble()*total;
        var pick=allowed[^1];
        foreach(var m in allowed){roll-=m.frequency;if(roll<=0){pick=m;break;}}
        double q=rng.NextDouble()+band*.05;
        var quality=q<.22?DepositQuality.Poor:q<.72?DepositQuality.Ordinary:q<.94?DepositQuality.Rich:DepositQuality.Exceptional;
        return (pick,quality);
    }
}
