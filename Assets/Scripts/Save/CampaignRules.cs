using System.Collections.Generic;

// Save overhaul, spec section 15: what a FAILED CAMPAIGN costs the company, one rule per kind of thing. Separate from
// DeathRules (what one adventurer's death costs), which this never touches. Change a rule here and the next failure
// applies it; nothing in the save system has to change. The defaults are the person's spec of 2026-12-21.
//
// Categories the spec names as reset: campaign number, day, quota, quota progress, the expedition in progress, temporary
// dungeon effects, gold, purchased stat bonuses, unsecured loot (the pack and the caravan's cargo), equipment (back to
// the starting armory's choice), per-campaign guild station stock.
// Categories the spec names as kept are not listed: identity, playtime, characters, appearance, attributes, skills,
// spells, talents, masteries, bestiary, boss records, history, highest campaign, permanent unlocks.
// Categories the spec leaves open keep the established behaviour (none of them were ever reset by the old campaign
// reset) and are listed for review in Documentation/Save/REPORT.md: camp facilities, warehouse, caravan fittings,
// guild reputation and rank, contracts, cosmetics bought.
public enum OnFailure { Kept, Reset }
public static class CampaignRules
{
    public static OnFailure gold=OnFailure.Reset;
    public static OnFailure statBonuses=OnFailure.Reset;
    public static OnFailure carriedLoot=OnFailure.Reset;
    public static OnFailure caravanCargo=OnFailure.Reset;
    public static OnFailure equipment=OnFailure.Reset;         // worn gear goes; the starting armory offers a kit again
    public static OnFailure temporaryEffects=OnFailure.Reset;
    public static OnFailure stationStock=OnFailure.Reset;
    // Open in the spec: established behaviour, Kept.
    public static OnFailure campFacilities=OnFailure.Kept;
    public static OnFailure warehouse=OnFailure.Kept;
    public static OnFailure caravanFittings=OnFailure.Kept;
    public static OnFailure guildStanding=OnFailure.Kept;
    public static OnFailure contracts=OnFailure.Kept;

    public static void Reset()
    {
        gold=statBonuses=carriedLoot=caravanCargo=equipment=temporaryEffects=stationStock=OnFailure.Reset;
        campFacilities=warehouse=caravanFittings=guildStanding=contracts=OnFailure.Kept;
    }
    // A plain list for the failure screen and the report.
    public static string Describe(bool lost)
    {
        var l=new List<string>();
        void A(OnFailure r,string what){if((r==OnFailure.Reset)==lost)l.Add(what);}
        A(gold,"gold");A(statBonuses,"the guild's stat bonuses");A(carriedLoot,"the pack's loot");A(caravanCargo,"the caravan's cargo");
        A(equipment,"worn equipment (the armory offers a starting kit again)");A(temporaryEffects,"temporary dungeon effects");
        A(campFacilities,"camp facilities");A(warehouse,"the warehouse");A(caravanFittings,"caravan fittings");A(guildStanding,"guild standing");A(contracts,"contracts");
        if(!lost)l.InsertRange(0,new[]{"your adventurers, their attributes, skills, talents and masteries","the bestiary, boss records and company history"});
        return string.Join(", ",l);
    }
}
