using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// RunManager's share of build queue items 1 and 2 (December 20, 2026).
//
// Since December 22, 2026 every death in the dungeon costs the pack (DeathRules.everything), so there is nothing left to
// wager: the toggle is not offered. Everything below stands for the older rule and comes back with it.
//
// Item 1, loot risk on death. A high-stakes toggle at the expedition table, beside the difficulty tier. Off by default,
// solo only, and it lasts one expedition: on it, a death loses everything carried in the pack (DeathRules.carriedLoot),
// not only the bonuses bought at the guild. What is worn, and what was already loaded into the caravan's cargo, is never
// at risk, so extracting partway through still pays. Carried out alive, each thing in the pack is valued up once
// (LootItemData.staked), which is the reward the table shows before setting out. DeathRules is reset when the expedition
// ends either way. The choice and the live flag are saved with the run, so a restart on the death screen still costs
// the pack (RR-001).
//
// Item 2, game over on a missed quota. Leaving the guild with the campaign's quota unpaid ends the game. The result is
// written to the save before anything is shown; then GameOver.Play stages the party at the guillotines and cuts to the
// Game Over screen. Any later scene load with the flag set goes straight to that screen (quit mid-scene, relaunch).
// Leaving Game Over starts a fresh profile through TitleScreen.NewGame, which sets the old save aside (never deletes it).
public partial class RunManager
{
    // ---- Item 1 ----------------------------------------------------------------------------------------------------
    public const float HighStakesBonus=.35f;
    [SerializeField] private bool highStakesChosen;
    [SerializeField] private bool highStakesLive;
    // Chosen at the table for the next expedition. Solo only: in a party a death is shared (see DungeonParty).
    public bool HighStakesChosen{get=>highStakesChosen && Solo && HighStakesOffered;set=>highStakesChosen=value && Solo && HighStakesOffered;}
    public static bool HighStakesOffered=>!DeathRules.everything;
    public bool HighStakesLive=>highStakesLive;
    public static string HighStakesTerms=>
        $"Die and you lose your whole pack, not only the guild's bonuses. Carry it out alive and it is worth {Mathf.RoundToInt(HighStakesBonus*100)}% more. Worn gear and caravan cargo stay safe.";

    // Camp to dungeon: the expedition takes the table's choice, and the choice goes back to off for the next one.
    void BeginStakes()
    {
        highStakesLive=HighStakesChosen;
        highStakesChosen=false;
        ArmStakes();
    }
    // DeathRules is static and not saved: set it from the saved flag wherever a death could be applied.
    void ArmStakes(){if(highStakesLive)DeathRules.carriedLoot=OnDeath.Lost;}
    // The expedition is over. Returns a sentence for the camp summary (or empty).
    string EndStakes(bool died)
    {
        bool was=highStakesLive;
        highStakesLive=false;
        DeathRules.Reset();
        if(!was)return "";
        if(died){SyncBag();return " High stakes: the pack was lost with you.";}
        int raised=0,count=0;
        foreach(var it in savedItems)
        {
            if(it==null || it.equipped || it.staked || it.value<=0)continue;
            int add=Mathf.Max(1,Mathf.RoundToInt(it.value*HighStakesBonus));
            it.value+=add;it.staked=true;
            raised+=add*Mathf.Max(1,it.quantity);count+=Mathf.Max(1,it.quantity);
        }
        SyncBag();
        return count>0?$" High stakes paid: what you carried out is worth {raised} more.":" High stakes: you came back with an empty pack.";
    }

    // The pack still in the dungeon saves itself again as it is unloaded (Inventory.OnDisable): give it the changed list
    // first, so what a death took (or the value added) is what it saves.
    void SyncBag(){var bag=DungeonParty.Local<Inventory>();if(bag && bag.persistRun)LoadInventory(bag);}

    // ---- Item 2 ----------------------------------------------------------------------------------------------------
    [SerializeField] private bool gameOver;
    [SerializeField] private string gameOverSummary="";
    public bool IsGameOver=>gameOver;
    public string GameOverSummary=>gameOverSummary;

    // From LoadScene: the party is leaving the guild. True when that ends the game (the scene has been started instead).
    bool GameOverOnLeaving(string sceneName)
    {
        if(gameOver){GameOver.Screen(gameOverSummary);return true;}
        if(SceneManager.GetActiveScene().name!=GuildSceneName || sceneName==GuildSceneName || DungeonParty.Guest)return false;
        RecordCycleResolution();
        if(lastCycleSucceeded)return false;
        gameOver=true;
        gameOverSummary=$"The guild was owed {quotaTarget} and received {currentQuotaValue}. Campaign {cycleNumber}, day {currentDay}.";
        // Written before anything is shown: quitting or crashing during the scene still lands on Game Over.
        SaveVault.Gather();
        SaveVault.Save("game over");
        GameOver.Play(GameOver.Party(),gameOverSummary);
        return true;
    }
    bool GameOverOnLoad(Scene scene)
    {
        if(!gameOver || DungeonParty.Guest || GameOver.Running)return false;
        GameOver.Screen(gameOverSummary);
        return true;
    }
}
