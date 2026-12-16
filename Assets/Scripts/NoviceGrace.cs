using System.Linq;
using UnityEngine;

// RR-008: the first day of a new character's first expeditions is survivable for a beginner who guards and dodges
// imperfectly. While no campaign has been won, on the Novice tier and on the first day of the expedition, creatures'
// blows that get past the guard land for this share of their damage. Day two, any harder tier, or one campaign won,
// and the grace is gone: the dungeon is as dangerous as ever and careful play is still what keeps a character alive.
// Measured by PhaseIIITest.Novice (a scripted beginner across ten seeds).
public static class NoviceGrace
{
    public static bool Enabled=true;
    [Range(.1f,1)] public static float Damage=.6f;
    // For the trials: the grace applies whatever the day or record says.
    public static bool Forced;
    public static int CampaignsWon=>PlayerPrefs.GetString(GuildStanding.StorageKey+".Done","").Split('|').Count(s=>s.StartsWith("campaign:"));
    public static bool Active=>Enabled && (Forced || ExpeditionDifficulty.Live.tier==ExpeditionDifficulty.Tier.Novice && CampaignsWon==0
        && RunManager.Instance && RunManager.Instance.currentDay<=1);
    public static float Factor=>Active?Damage:1;
}
