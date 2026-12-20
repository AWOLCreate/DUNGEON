# Casting audit (super-prompt sections 15-18, 51B)

Worker: dungeon-casting, branch `sp/casting`. Logs named CSnn are in `Documents/Dungeon-logs`.

## 1. The path of one press

1. Key: `AbilityCaster.Update` (order -140) reads `AbilityBindings.Down(slot)` -> `GameKeys.Down` (blocked while the
   settings menu is open; the pause sets `Time.timeScale=0`). Pad: d-pad through the same call.
2. Request: `Press(slot)` opens an attempt (dev-only id in `CastTrace`) and calls `Start`.
3. Validation: `Unusable(a)` - known, scene, silence, `CastingContext.For(actor, spell)` (hands, conduit), resource,
   cooldown; then the body (`CombatController.CanCast`).
4. Acceptance: `CombatMagic.BeginCast` opens the body's cast window and the casting arm rises; nothing is paid; stage = Windup.
5. Wind-up: `Advance` keeps the body's window open (`SustainCast`) until `windupEnds`; Charge abilities keep winding
   while the key is held.
6. Commitment: `Commit` reads `CastingContext.For` again, debits the cost once, snapshots it into `CastPower` (conductivity, conduit,
   manifestation, delivery scales, charge), starts the cooldown once, and dispatches `Release(a)` once.
7. Effect: `Release` -> `Loose` (projectiles, with aim and origin check) / area / self / melee / `ReleaseAdvanced`.
   `SpellEffect` carries the `CastPower` it was made with.
8. End: Completed, or a declared failure (`Fail`) -> full refund and a 0.5 s wait. Recovery is the body's
   `EndCast(a.recovery)`. `Cleanup` runs on death and on disable.

## 2. Why a press appeared to do nothing (before this pass)

| # | Cause | Evidence |
|---|---|---|
| 1 | Two timers for one wind-up. The caster waited for `Time.time>=releaseAt`; the body counted its cast phase down with `Time.deltaTime`, starting on the press frame itself because the caster runs earlier in the frame. The body's window closed a frame before the release, and `Resolve()` called it "Cast interrupted": half the mana gone, 1 s wait, no effect. | CS01 (old code, in-frame presses, 25 each): 30 and 60 fps 0 of 25 completed for all four abilities; 120 fps 0/25, 0/25, 14/25, 0/25; 240 fps 18/25, 17/25, 19/25, 0/25. QA QB24/QB26: 60 fps 42 of 100, 120 fps 40 of 100. Old trials called `TryCast` from outside the frame and retried in loops, which hid it. |
| 2 | No input buffer: a press during recovery, a flinch, an attack, or in the last moments of a cooldown was dropped. | QA: 20/100 lost at 30 fps and 11/100 at 60 fps within 150 ms of the cooldown's end. |
| 3 | Failures after payment were silent: "No ground there", "Lost the target", "No room", "No target" kept the cost and the full cooldown. | Inspection of the old `Resolve`/`ReleaseAdvanced`. |
| 4 | Every blow that did damage broke every wind-up. | `CombatController.OnHurt` flinch replaced the cast phase. |
| 5 | The bolt left from the hand even when the hand was in or beyond a wall. | Inspection; now CastCheck "pressed against a wall". |
| 6 | Nothing was cleaned up on disable; coroutine-made objects (meteor rock and mark, smoke, infusion light) were orphaned. | Inspection. |
| 7 | HUD: cooldown fill used the catalogue cooldown, not the wait in force; refusals were a floating sentence and a repeated sound. | Inspection. |

## 3. The state machine (one authority: `AbilityCasterFlow.cs`)

`Requested -> (Buffered, at most 150 ms) -> Windup -> Committed -> Executing -> (Sustained) -> Recovery -> terminal`

Terminal results, exactly one per attempt: Completed, Rejected (never accepted, nothing paid), Expired (buffer ran
out, or a Hold key was let go while buffered), Cancelled (hands no longer fit at commitment: nothing was paid, 0.5 s wait),
Interrupted (nothing was paid, 1 s wait), SpawnFailed (full refund, 0.5 s wait).

- One buffer, `CastRules.Buffer` = 0.15 s, newest press wins; the frame the buffer runs out still gets its try.
- Cost: once, at commitment (section 17); short of it by then, the cast is Cancelled unpaid. Cooldown: once, at commitment. Dispatch: once.
- The caster owns the wind-up length; the body's phase is only kept open by it.
- Wind-ups of 0.5 s or more are fragile (any blow interrupts). Shorter ones ride out a light blow; stagger, death,
  silence interrupt.
- Hold: fixed-tick pulls (frame-rate independent), each paid and revalidated. Toggle: drain per second, second press
  always allowed. Charge: up to 1 s past the wind-up for up to +50 %, auto-release at full.
- `CastTrace` (editor and development builds only): id, steps with frame numbers, first reason. Nothing on the HUD.


## 4. Feedback (section 18)

Slot only: mode mark, wind-up fill, charge arc, lit frame for a toggle, underline while buffered, red pulse and a
short reason mark when refused, cooldown fill from the wait in force. The floating notice sentence is gone; the
refusal sound is rate-limited. Spellbook detail shows mode, bound key, the reason it cannot be cast now, and the
conduit it needs. Left alone: `combat.Announce` and the "Press K" label.

## 5. Equipment

All hand and conduit rules come from `CastingContext.For`. Power = `EquipmentStats.SpellPower` (1 + attribute share x
conductivity + worn bonus), read at commitment. Delivery from `SpellConduits.Deliver`: for projectile spells
Projectile (speed, range, blast radius scaled), Area (set down at once on the aimed ground; the override's `speed` has nothing to act on and is unused), Melee (burst at arm's
length), Self, Beam; `linger` leaves a patch that repeats a third of the blast each second (tuning proposal).
A change of hands raises `CastingContext.Changed`: a channel or a non-persistent toggle that no longer fits ends on
the next frame; a wind-up is revalidated at commitment.

## 6. Spell matrix

Interruption: "stagger" = a light blow is ridden out, a stagger breaks the wind-up; "any blow" = any blow that lands
breaks it. After release nothing can be stopped (Hold: ends on release, depletion, stagger, lost target; Toggle: second
press, no mana, death). Equipment loss: revalidated at commitment (if invalid, nothing is cast or paid), Hold at every pull.
Last column: CastCheck.Spells, log CS22.

| Ability | School | Mode | Requirement | Cost | Cooldown | Wind-up | Broken by | Trial |
|---|---|---|---|---|---|---|---|---|
| Ambush | Shadow Arts | Press | Melee weapon in main hand; No Magic Conduit needed | 22 stamina | 8 s | 0.15 s | stagger | pass |
| Arcane Bolt | Arcana | Press | A free or catalyst hand; No Magic Conduit needed | 12 mana | 1.2 s | 0.35 s | stagger | pass |
| Blade Tempest | Weapon Arts | Press | Melee weapon in main hand; No Magic Conduit needed | 34 stamina | 14 s | 0.2 s | stagger | pass |
| Blink | Arcana | Press | None; No Magic Conduit needed | 20 mana | 6 s | 0.12 s | stagger | pass |
| Blizzard | Cryomancy | Press | A free or catalyst hand; Any Magic Conduit in hand | 40 mana | 22 s | 0.35 s | stagger | pass |
| Bone Armor | Necromancy | Press | None; Any Magic Conduit in hand | 26 mana | 22 s | 0.35 s | stagger | pass |
| Chain Lightning | Storm Magic | Press | A free or catalyst hand; Any Magic Conduit in hand | 28 mana | 9 s | 0.35 s | stagger | pass |
| Consecration | Divine Magic | Press | None; Any Magic Conduit in hand | 30 mana | 16 s | 0.35 s | stagger | pass |
| Counter Stance | Martial Arts | Press | None; No Magic Conduit needed | 20 stamina | 12 s | 0.12 s | stagger | pass |
| Detect Treasure | Utility Magic | Press | None; No Magic Conduit needed | 18 mana | 30 s | 0.35 s | stagger | pass |
| Divine Barrier | Divine Magic | Press | None; Any Magic Conduit in hand | 28 mana | 18 s | 0.35 s | stagger | pass |
| Divine Light | Divine Magic | Press | None; No Magic Conduit needed | 24 mana | 30 s | 0.35 s | stagger | pass |
| Divine Smite | Divine Magic | Charge | Melee weapon in main hand; No Magic Conduit needed | 26 mana | 9 s | 0.5 s | any blow | pass |
| Earthshatter | Weapon Arts | Press | Melee weapon in main hand; No Magic Conduit needed | 32 stamina | 12 s | 0.55 s | any blow | pass |
| Fire Infusion | Pyromancy | Press | Melee weapon in main hand; No Magic Conduit needed | 24 mana | 25 s | 0.35 s | stagger | pass |
| Fireball | Pyromancy | Press | A free or catalyst hand; Any Magic Conduit in hand | 30 mana | 8 s | 0.55 s | any blow | pass |
| Flame Wall | Pyromancy | Press | A free or catalyst hand; Any Magic Conduit in hand | 30 mana | 16 s | 0.35 s | stagger | pass |
| Frost Nova | Cryomancy | Press | None; Any Magic Conduit in hand | 26 mana | 12 s | 0.35 s | stagger | pass |
| Frozen Barrier | Cryomancy | Press | None; Any Magic Conduit in hand | 30 mana | 20 s | 0.35 s | stagger | pass |
| Gravity Crush | Gravity Magic | Press | A free or catalyst hand; Any Magic Conduit in hand | 26 mana | 8 s | 0.45 s | stagger | pass |
| Gravity Well | Gravity Magic | Press | None; Any Magic Conduit in hand | 32 mana | 14 s | 0.35 s | stagger | pass |
| Guardian Spirit | Divine Magic | Press | None; Any Magic Conduit in hand | 30 mana | 26 s | 0.35 s | stagger | pass |
| Healing Light | Divine Magic | Press | None; No Magic Conduit needed | 22 mana | 3 s | 0.35 s | stagger | pass |
| Ice Lance | Cryomancy | Press | A free or catalyst hand; Any Magic Conduit in hand | 16 mana | 3 s | 0.35 s | stagger | pass |
| Iron Fist | Martial Arts | Press | Empty hands; No Magic Conduit needed | 18 stamina | 5 s | 0.22 s | stagger | pass |
| Iron Guard | Martial Arts | Press | None; No Magic Conduit needed | 25 stamina | 16 s | 0.18 s | stagger | pass |
| Lightning Dash | Storm Magic | Press | None; Any Magic Conduit in hand | 22 mana | 7 s | 0.08 s | stagger | pass |
| Mage's Light | Arcana | Toggle | None; No Magic Conduit needed | 14 mana + 0.25/s | 10 s | 0.35 s | stagger | pass |
| Mass Heal | Divine Magic | Press | None; Any Magic Conduit in hand | 45 mana | 20 s | 0.35 s | stagger | pass |
| Meteor | Pyromancy | Press | A free or catalyst hand; Any Magic Conduit in hand | 48 mana | 24 s | 0.9 s | any blow | pass |
| Phantom Step | Shadow Arts | Press | None; No Magic Conduit needed | 18 stamina | 5 s | 0.05 s | stagger | pass |
| Piercing Assault | Weapon Arts | Press | Melee weapon in main hand; No Magic Conduit needed | 28 stamina | 9 s | 0.25 s | stagger | pass |
| Piercing Thrust | Weapon Arts | Press | Melee weapon in main hand; No Magic Conduit needed | 24 stamina | 6 s | 0.18 s | stagger | pass |
| Power Strike | Weapon Arts | Charge | Melee weapon in main hand; No Magic Conduit needed | 28 stamina | 7 s | 0.45 s | stagger | pass |
| Purification | Divine Magic | Press | None; No Magic Conduit needed | 18 mana | 10 s | 0.35 s | stagger | pass |
| Recall | Utility Magic | Press | None; No Magic Conduit needed | 30 mana | 90 s | 2.5 s | any blow | pass |
| Repulsion | Gravity Magic | Press | None; Any Magic Conduit in hand | 24 mana | 12 s | 0.35 s | stagger | pass |
| Resurrection | Divine Magic | Press | None; Magic Conduit: Seal, Scepter, Chime, Talisman, Relic | 80 mana | 120 s | 2.2 s | any blow | pass |
| Rising Dragon | Martial Arts | Press | None; No Magic Conduit needed | 30 stamina | 11 s | 0.35 s | stagger | pass |
| Sanctuary | Divine Magic | Press | None; Any Magic Conduit in hand | 34 mana | 24 s | 0.35 s | stagger | pass |
| Shadow Step | Shadow Arts | Press | None; No Magic Conduit needed | 20 stamina | 9 s | 0.1 s | stagger | pass |
| Shield Bash | Weapon Arts | Press | Shield in off hand; No Magic Conduit needed | 22 stamina | 6 s | 0.18 s | stagger | pass |
| Singularity | Gravity Magic | Press | A free or catalyst hand; Magic Conduit: Staff, Greatstaff, Orb | 46 mana | 26 s | 0.6 s | any blow | pass |
| Smoke Veil | Shadow Arts | Press | None; No Magic Conduit needed | 22 stamina | 20 s | 0.18 s | stagger | pass |
| Soul Drain | Necromancy | Hold | A free or catalyst hand; Any Magic Conduit in hand | 22 mana + 16/s | 6 s | 0.35 s | stagger | pass |
| Storm Field | Storm Magic | Press | A free or catalyst hand; Any Magic Conduit in hand | 36 mana | 20 s | 0.35 s | stagger | pass |
| Summon Wraith | Necromancy | Press | None; Magic Conduit: Grimoire, Staff, Greatstaff | 40 mana | 30 s | 0.8 s | any blow | pass |
| Telekinesis | Utility Magic | Press | A free or catalyst hand; No Magic Conduit needed | 8 mana | 3 s | 0.35 s | stagger | pass |
| Thunderstrike | Storm Magic | Press | A free or catalyst hand; Any Magic Conduit in hand | 34 mana | 12 s | 0.4 s | stagger | pass |
| Whirlwind | Weapon Arts | Press | Melee weapon in main hand; No Magic Conduit needed | 35 stamina | 10 s | 0.3 s | stagger | pass |

## 7. Decisions and changed expectations

- Gear cannot be changed in mid-cast or mid-channel: the pack refuses (`CombatController.CanChangeGear`), and the only
  way a player changes gear is the pack menu, which cannot be opened while the body is casting. The refusal is
  therefore not reachable by a player in mid-channel; the pack panel shows its own result when it is. Left as it is.
- The grip key cannot be given to an ability (`AbilityBindings.Rebind`), and a saved ability key equal to the grip key
  goes back to its default at load. The check is not in `Reserved()`, because `GripBindings` asks `Reserved()` about its
  own key.

Trial expectations changed, each for one reason:

| Trial | Change | Reason |
|---|---|---|
| SkillsCheck.Library, ability loop | staff (arcane) or holy symbol (divine) in the off hand for spells that need a conduit | section 12: these spells are cast through a Magic Conduit |
| SkillsCheck.Library, ability loop | cost read when the cast has gone off, not on the call | section 17: cost is debited at commitment |
| SkillsCheck.Library, "sword drawn and off hand free" | Power Strike and Arcane Bolt allowed; Fireball refused with "Needs a Magic Conduit in hand" | section 12: a free hand is enough only for no-conduit spells |
| SkillsCheck.Library, Resurrection | holy symbol in the off hand; "the cast begins and nothing is paid"; the 80 mana is checked when the companion stands | sections 12 and 17 |
| SkillsCheck.Library, Gravity Well at the wall | staff in the off hand | section 12 |
| SkillsCheck.Library, "N of 14 abilities sound their own cast cue" | none | it failed (8 of 14) only because six spells were refused for want of a conduit and never cast; not audio, not a defect |
| SkillsCheck.Casting, Frost Nova and Fireball | staff in the off hand | section 12 |
| SkillsCheck.Casting, "Arcane Bolt costs mana" | read after the bolt has gone | section 17 |
| SkillsCheck.Casting, "a hit interrupts the cast" | nothing was paid and the spell waits (was: half the mana returns); 15 mana is then spent by hand for the recovery check that follows | section 17: an interrupted wind-up costs nothing |
| PhaseIXStatus (PhaseIIITest.Status), Frost Nova | staff drawn in the main hand | section 12 |
| PhaseIXDark (PhaseIIITest.Dark), Mage's Light | fed it does not run down, second press lets it go, starved it goes out | Mage's Light is a toggle (section 16) |
| SuperCheck.Cast (QA's, not edited) | fails "billed once": it reads the debit on the frame of the call | section 17: the debit is at commitment; QA must read it after the cast commits |

## 8. Not verified

- Guest and host casting (multiplayer is on hold): the guest request path compiles and is untested.
- Feel, readability of the slot marks and the charge arc on a real screen: no visual run was made.
- Audio: trials ran with audio disabled; cue checks use the caster's own `Cued` event, not playback.
- Manifestations other than Fireball through a staff (one and two hands) and the stand-in Beam.
