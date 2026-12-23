using UnityEngine;

// The person's test build (PhaseXBuild.Cheats): the game as released, plus a menu that takes you anywhere and gives you
// anything (F1, CheatMenu.cs). This file is the only part of it the rest of the game knows. In every other player the
// answers below are fixed at "no" and the menu is not compiled in at all, so a release cannot be made to cheat.
// The test build carries a product name of its own, so its saves and settings lie in a folder and a registry key of
// their own and the real ones are never opened.
public static class Cheats
{
#if DUNGEON_CHEATS || UNITY_EDITOR
#if DUNGEON_CHEATS
    public static bool On=>true;
#else
    public static bool On;   // the editor: only while CheatCheck runs
#endif
    public static bool God,Endless,Swift,LightPack,NoNeeds=true,OpenRoads=true;
    public static int Power=1;          // the player's blows are worth this many times as much
    public static string Variant;       // null: by the odds; "standard" or a variant's id
    internal static bool MenuShown;
    static bool Mine(Component c)
    {
        var me=DungeonParty.Local<PlayerAttack>();
        return me && c && c.transform.root==me.transform.root;
    }
    public static bool Blocking=>On && MenuShown;
    public static bool Guards(Health h)=>On && God && Mine(h);
    public static int Blow(Health h,int amount)=>On && Power>1 && amount>0 && Mine(Health.Dealer) && !Mine(h)?(int)Mathf.Min(999999f,(float)amount*Power):amount;
    public static float Carry=>On && LightPack?5000:0;
    public static bool AnyGear=>On && NoNeeds;
    public static bool AllOpen=>On && OpenRoads;
    public static string BossVariant=>On?Variant:null;
#else
    public static bool On=>false;
    public static bool Blocking=>false;
    public static bool Guards(Health h)=>false;
    public static int Blow(Health h,int amount)=>amount;
    public static float Carry=>0;
    public static bool AnyGear=>false;
    public static bool AllOpen=>false;
    public static string BossVariant=>null;
#endif
}
