# Early-campaign balance, progression side (Agent 1)

**The person's goal (2026-12-15, before bed):** characters are not strong for the first few campaigns. They should play safe and rely on teamwork. Tested solo, because multiplayer is on hold.

**Scope:**
- Agent 1 owns the progression side: talents, attribute points, field healing and renown.
- Agent 2 owns enemy combat and the weapon numbers (Art/PhaseXI/BALANCE.md).

## Changes

| Lever | Before | Now | Why |
|---|---|---|---|
| Renown for one talent point | 10 | 20 | Deeds count half as much. A kill now gives renown (QA L3), so the old pace would have given about 3 points a campaign. |
| Renown at the start / per finished campaign | 10 / 10 | 20 / 20 | Still exactly one talent point at the start and one per campaign. |
| Bandage | 20 health at once | 20 health over 6 s; a blow stops it | Dressings are for after a fight or behind a friend, not mid-swing. |
| Salve | 30 health at once | 30 health over 6 s; a blow stops it | Same. |
| Healing draught | 45 at once | unchanged | The emergency option stays. It needs Alchemy ("brew") and Hollowdeep or carved parts. |
| Attribute points | 3 at start, 3 per campaign | unchanged | Already the slow half of the curve. |

## The curve this gives

Every attribute starts at 4.

| | Attribute points | Talent points (campaign + start) | Talent points from deeds (est.) |
|---|---|---|---|
| New character | 3 | 1 | 0 |
| After campaign 1 | 6 | 2 | about 1 to 2 |
| After campaign 3 | 12 | 4 | about 3 to 5 |
| After campaign 6 | 21 | 7 | about 7 to 10 |

- **Deed estimate:** a campaign of 3 days with about 10 to 15 kills, a few backstabs or crits, and a lock or two. That is 20 to 35 renown, or 1 to 2 points.
- **Talent minimums:** most ask for 5 to 7 in an attribute. A new character can meet one of them.
- **Effect:** the strong combinations come after the third or fourth campaign.

## Existing characters

- Their renown now buys half as many points.
- Talents already learned are kept.
- A character who has spent more points than the new pace allows gets no new point until renown catches up.

## Not done here (suggested to Agent 2 through the coordinator)

These are enemy-side numbers, which are Agent 2's:
- Creatures that punish a lone player who over-commits: flanking pairs, guard breaks.
- First-campaign enemy health and damage measured against a 3-point character.

## Tests

| Suite | Result |
|---|---|
| ProfessionCheck | 43/0, including the bandage mending over 6 s and a blow stopping it |
| ThiefCheck | 47/0 |
| SkillsCheck Library | 77/0 |
| SkillsCheck Rules | 67/0 |
| SkillsCheck Presets | 50/0 |

## Teamwork lever: healers mend themselves at half strength (second pass)

Healing Light (32) and Mass Heal (22) now heal a companion fully but the caster only at half.

**Why:**
- Before, a lone priest could close 32 health every 3 s for 22 mana: four heals from a full pool.
- That made a solo priest the strongest way to play the first campaigns, and it made a companion unnecessary.
- Now the priest's strength is in a party.
- Alone, a priest still has dressings, caution and a half-strength light.

**Tests:**
- SkillsCheck Library is 80/0. It now casts Healing Light on oneself and checks it gives at most half.
- The Presets trial is 50/0. The Priest's starting heal healed 13 on itself.
- MasteryCheck is 19/0.

## Left alone on purpose

**Attribute curves** (CharacterStats):
- Three starting points in Vitality give +31 health, which is front-loaded.
- Making the curve gentler would break the spec's "one point is felt" rule (ThiefCheck: one point gives at least +10 health) and the Dexterity tiers the spec fixes (+1/+4/+6/+8).
- The early ramp is held back instead by how few points arrive: 3 at the start and 3 per campaign.

**Arcane Bolt** (12 mana, 14 damage, 26 m):
- It is the safe ranged option, which is the play the goal asks for.
- A full pool is eight bolts, then about 16 s per bolt.
