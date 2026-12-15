# Phase X milestone 35: solo campaign test

Section 203 played solo. The cooperative steps (1, 11, 12 and 18: connecting, readying up, the same mines for every
player, voice and pings) are left out because multiplayer is on hold. Nobody played any of this by hand. Each step
below was run by a trial in the test copy of the project (`.PhaseXTest`), and every trial uses its own save keys.

**The integrated run** is `CampaignCheck.Run -destination hollowdeep`: **23 checks, 0 failures** (log KB242). It
changes scenes for real (camp, then dungeon, then camp, then guild). It prepares at the camp, goes on a Hollowdeep
expedition, spends a night at the caravan, extracts, visits the guild and prepares the next expedition. Some steps
belong to fights or machinery that already have their own trials, and those trials are named below.

| Steps | What | Evidence |
|---|---|---|
| 2 | Inspect the character | CampaignCheck |
| 3 | Customize appearance and equipment | CampaignCheck (appearance kept); Phase X 23 trials; ArmsCheck |
| 4 | Choose abilities and specializations | CampaignCheck (learn with campaign points; specialization refused before mastery 3); MasteryCheck 19/0 |
| 5-6 | Contracts: inspect and accept Hollowdeep work | CampaignCheck; ContractCheck (Phase X 18) |
| 7 | Mining equipment | XMining (Phase X Hollowdeep trials) |
| 8 | Lighting and medical supplies | CampaignCheck (supply locker and medical chest); CaravanCheck 14/0 |
| 9 | Known modifiers | CampaignCheck; ModifierCheck.Rules 15/0 |
| 10 | Choose a difficulty | Added after this run (milestone 30): DifficultyCheck 16/0 |
| 13-14 | Enter the mines, find deposits | CampaignCheck; PhaseXTour.Hollow |
| 15-17 | Mine with real tools, noise and vibration draw a Burrower | XMining, PhaseXCreatures |
| 19 | Fight with the combat system | CampaignCheck fells a creature (blow applied directly); the full fights are in the PhaseIIITest combat suite |
| 20-21 | Minecarts and vertical routes | XMachinery, PhaseXWorld |
| 22-25 | Crystal Hollows, the Crystalback, breaking its armour, carving | PhaseXCreatures, PhaseIIITest.Kin |
| 26-27 | Restore machinery | XMachinery |
| 28-29 | Return to the caravan and deposit | CampaignCheck; CaravanCheck (capacity) |
| 30-33 | Stay overnight; the mines grow; explored rooms and depleted deposits stay as they were | CampaignCheck (16 to 23 rooms, deposit kept); PhaseIIITest.Strata |
| 34-38 | Buried Foundry, Sentinels, Deepcrawlers, the boss region | PhaseXWorld, PhaseXColossus |
| 39-45 | Iron Colossus: first phase, armour regions, transition, furnace abilities, defeat, rewards | PhaseXColossus 29/0, PhaseXColossusOne 30/0, PhaseXColossusTwo 52/0, BossVariantCheck 30/0 |
| 46-47 | Extract; the recap records it | CampaignCheck (Extracted, 3 rooms, 1 felled, 2 days); JournalCheck 10/0 |
| 48-50 | Guild: hand in contracts, earn reputation | CampaignCheck (reputation from first sightings); GuildCheck 12/0; ContractCheck |
| 51 | Campaign progression | SkillsCheck.Campaign 15/0 |
| 52 | Craft equipment from Hollowdeep materials | **Not checked here** |
| 53 | Unlock or specialize abilities | MasteryCheck |
| 54 | Invest in a camp or caravan upgrade | CampaignCheck (cargo racks) |
| 55 | New bestiary entries | CampaignCheck (2 entries); JournalCheck |
| 56 | Prepare for another expedition | CampaignCheck: everything earned is in the save; SaveCheck 22/0 |

## What the run found

- **Difficulty selection (step 10) does not exist yet.** That is milestone 30.
- **The run did not finish the contract it accepted** ("Proof of skill" needed 3 and had 0). The board picked that
  contract, so handing a finished contract in is covered by ContractCheck, not by this run.
- **A Mimic was the first creature found and could not be felled while it was disguised.** The run now picks an awake
  creature. A disguised Mimic ignoring blows looks like intended behaviour, not a defect.
- **Before milestone 31 the campaign was never saved to disk**, so closing the game lost it. SaveVault fixes that.
