using System;
using System.Linq;
using UnityEngine;

public enum GuildRank{F,E,D,C,B,A,S}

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

    [Header("World map")]
    [Tooltip("Position on the expedition table. Kista is 0 and must stay first.")]
    public int order;
    [Tooltip("False until the destination is fully built. Uncharted destinations never appear on the expedition table.")]
    public bool playable=true;
    [Range(1,10)] public int difficultyMin=1,difficultyMax=3;
    public GuildRank requiredRank=GuildRank.F;
    [Tooltip("Completing this contract opens the destination regardless of rank.")]
    public string unlockContract;
    [TextArea] public string identity;
    [Tooltip("Mechanics found only here, as shown to players and used by contract and modifier compatibility.")]
    public string[] mechanics={};
    [Tooltip("Expedition modifier ids that may be rolled here. Empty means every general modifier.")]
    public string[] modifiers={};
    [Tooltip("Contract categories that can be issued for this destination.")]
    public string[] contracts={};

    // Supplied by the guild reputation system. Until it exists everyone is an Initiate.
    public static Func<GuildRank> Standing=()=>GuildRank.F;
    public static Func<string,bool> ContractDone=_=>false;

    public static DestinationDefinition Selected {get;internal set;}
    // A guest builds whatever destination the host's accepted plan names, whatever it had selected at its own table.
    public static DestinationDefinition Active
    {
        get
        {
            var accepted=DungeonParty.Guest?DungeonParty.Accepted:null;
            if(accepted!=null && !string.IsNullOrEmpty(accepted.destination) && (!Selected || Selected.id!=accepted.destination))
            {
                var hosted=All().FirstOrDefault(d=>d.id==accepted.destination);
                if(hosted)return hosted;
            }
            return Selected ? Selected : Resources.Load<DestinationDefinition>("Kista/Ruins");
        }
    }
    // Developer builds only: lets the expedition table ignore guild rank until ranks and contracts exist (F6 at the table).
    public static bool IgnoreRank;

    public bool Built => playable && Raisable;
    // Has everything the generator needs. A destination still in development is raisable before it is charted, and only
    // developer builds and the editor may enter it (DestinationArgument).
    public bool Raisable => biome && biome.kit!=null && biome.kit.Length>0 && biome.generation;
    public bool Available(out string why)
    {
        why=null;
        if(!Built)why="Uncharted";
        else if(!unlocked)why="Locked";
        else if(Standing()<requiredRank && !(IgnoreRank && Debug.isDebugBuild) && !Cheats.AllOpen && !(unlockContract!="" && unlockContract!=null && ContractDone(unlockContract)))
            why="Requires guild rank "+requiredRank;
        else if(travelCost!=0)why="Fare not payable";
        return why==null;
    }
    public string Difficulty => difficultyMin==difficultyMax?difficultyMin.ToString():difficultyMin+" to "+difficultyMax;
    // Every destination a player may be shown. Unfinished ones are left out entirely.
    public static DestinationDefinition[] Charted() =>
        Resources.LoadAll<DestinationDefinition>("").Where(d=>d.Built).OrderBy(d=>d.order).ThenBy(d=>d.id).ToArray();
    public static DestinationDefinition[] All() =>
        Resources.LoadAll<DestinationDefinition>("").OrderBy(d=>d.order).ThenBy(d=>d.id).ToArray();
}
