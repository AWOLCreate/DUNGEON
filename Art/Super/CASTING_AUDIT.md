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

## 9. Corrective pass (visuals looked at, sound, delivery styles, policies)

Runs CS57-CS101, all through `Art/Super/sp.ps1` (batch mode, hidden). Captures are in `Art/Super/Casting/`: the bar is
`AbilityCaster.Bar` painted into a 1920x1080 render target over the player camera (HudPaint), not a screen grab. The
built-in font stands in for the game skin, the overlay meters are not in the picture, and blending in a linear target is
a little stronger than on screen.

### 9.1 Slot feedback (section 18)

| Capture | What it shows |
|---|---|
| 01_ready | four slots: key top left, name, gold top line; Charge/Hold/Toggle mode mark top right |
| 02_windup_half (+_frame) | tinted fill rising from the left with a white leading edge; key and name white while casting |
| 03_cooldown | dark shade with the seconds left; the name gives way to the number |
| 04_denied_pulse | red frame pulse on the slot that was refused |
| 05/06/07 charge | wind-up fill, then an arc of 12 marks over the slot filling left to right; unfilled marks dark-backed |
| 08_buffered | white corner brackets and underline on the slot whose press is being kept |
| 09_hold_sustained (+_frame) | 4 px tint line along the top for as long as the channel runs |
| 10_toggle_on (+_frame) | lit slot: name shown, no cooldown shade, toggle mark filled |
| 11/12/13 unavailable | veiled slot with dimmed key and name and a reason mark: empty meter (not enough), red cross (Silenced), red frame (hands do not fit) |

Fixed after looking: unavailable slots were nearly identical to ready ones; the charge arc overflowed sideways and its
unfilled marks were invisible; the buffered underline was too faint; a lit toggle showed a cooldown number; the white
fill washed the text out; the Silenced mark read as a plus.

### 9.2 Delivery styles (section 14)

Every manifestation is cast for real (CastCheck.Delivery 18/0, CastCheck.Conduits 1/0 over 14 conduit items, 20
item-and-grip casts). All of them read `SpellConduits.Deliver` through `CastPower.From`; nothing else decides a
manifestation. Fireball is the only spell with item-and-grip overrides.

| Manifestation | Through | Result |
|---|---|---|
| Projectile | staff in one hand | missile, 0.53 s to 8 m, 3 m burst |
| Projectile, fast and tight | seal, talisman, relic (x0.7 r, x1.5 v); wand (x0.8, x1.6); storm spear (x0.8, x1.2); orb (x1, x0.7) | seal 0.35 s to 8 m, 2.1 m burst: the creature 2.9 m aside is not caught |
| Area | staff in two hands (x1.5), greatstaff (x1.8), chime (x0.9, short reach) | no missile, lands at once; a wall between is respected |
| Area that lingers | scepter (x1.2, 3 s) | burst, then exactly 3 ticks of a third each, then stops |
| Sustained | grimoire (x1.1, 4 s; 5 s in two hands) | no burst: a standing patch, a third of the spell each second |
| Melee | blessed mace, runic gauntlet | burst at arm's length; nothing at 6 m; a wall 0.7 m ahead keeps it on this side; no weapon swing rides along |
| Beam, Self | no item gives these to Fireball: stand-in contract | beam bursts where the aim ends; self bursts around the caster |
| per catalogue | Arcane Bolt, Chain Lightning, Frost Nova, Gravity Well, Power Strike, Divine Barrier | one spell of each default manifestation |

Harm divided by `1 + attribute share x conductivity` is 25.0 to 26.3 for all 20: conductivity is applied once.

Defects fixed: Manifestation.Sustained had no branch in `Loose` and fell through to a missile (grimoire); a linger
could tick 2 or 3 times depending on frame timing (now one tick at each whole second); a lingering patch was invisible
between ticks (standing zone for its whole life, at the size it harms); burst visuals were drawn at the spell's base
radius whatever the delivery (now the real radius; the dome is capped at 3 m so a caster at the edge of a 5.4 m
greatstaff burst is not whited out, the ground ring runs to the true width); a melee burst was a white dome over the
eyes (now a crescent and a small pop); a self burst was invisible from inside (now a ground ring and a brief rim);
the melee burst could reach through a wall nearer than the arm; ground-aimed deliveries ignored the conduit's reach.

### 9.3 Sound

CastCheck.Sound 9/0 runs with Unity's audio off (the runner forces it): all 100 cue names of the 50 abilities and the
fixed Primed/Release/Denied resolve to clips; 47 abilities cast once each all ask for a voice with a clip of its cue,
level 0.29-0.78, full 3-D, 2.6-24 m falloff, no loop; one cast cue at the caster and one impact cue at the burst;
refusals are limited to one each 0.45 s of real time; Soul Drain sounds per pull and nothing after release; Mage's
Light sounds once on, once off; nothing while paused; nothing after death.
CastCheck.SoundDevice 5/0 is the one run with the device ON, in the test copy only, output silenced twice (editor
master mute and AudioListener.volume 0; 48 kHz stereo, probe confirmed live): voices really play, their time advances,
they end by themselves, they are routed to the Combat / Attacks / UI mixer groups, 12 identical cues in a frame are
thinned, no casting voice outlives a channel or a toggle.

Facts found: there are no looping casting sounds at all (a channel is pulses, a toggle is on/off cues), so there is no
loop to stop; the game does not set AudioListener.pause (a one-shot already sounding runs out during a pause; the
longest casting clip is 2.35 s); the pause menu cannot open in mid wind-up. Fixed: a burst played its impact cue once
for the burst and once more for every creature caught (now one); dying in a wind-up played the refusal blip.
Not verified: how any of it sounds (timbre, balance, whether cues suit their spells), by ear or by level meter.

### 9.4 Interruption policy (section 18)

| Doing | A new press | The same thing asked for during a wind-up |
|---|---|---|
| walking, strafing, backpedalling | cast (instant and wound-up) | the caster keeps walking: 2.3 m in Fireball's 0.55 s |
| sprinting | accepted on the press frame, cast, no change of speed | - |
| in the air | cast | a jump is allowed and does not interrupt |
| crouched | cast, stays crouched | - |
| sliding | buffered 150 ms, then dropped unpaid | - |
| dodging | never cast inside the step; buffered, dropped unpaid if the step outlasts the buffer | dodge refused, cast goes on |
| guarding | buffered, dropped unpaid; cast if the guard comes down inside the buffer | guard refused, cast goes on |
| attacking | never cast inside the swing; buffered as above | attack refused, one effect, no blow added |
| struck | wind-up under `fragileFrom` (0.5 s) rides out a light blow; longer ones break unpaid; a stagger always breaks | - |
| toggles | Mage's Light is compatible with everything; a rule with `persists` off ends when the hands stop fitting (asked every frame) | - |

Chip damage flinches at most once per 1.2 s (injury rule), so a second light blow inside that gap does not break a long
wind-up either.

### 9.5 Other changes

- `CastTuning` asset (Resources/Loadout/CastTuning): buffer, fragileFrom, failWait, interruptWait, denySoundEvery and the
  per-ability rule list, in the Inspector. `CastRules` reads it and holds no constants.
- A buffered press is cleared on the frame its ground goes (conduit, slot content, silence, menu or pause), not fired late.
- `AbilityCaster.StageEntered` / `Ended` static events for animation, sound and effects.
- The cast gesture is chosen from `CastContext` (hand, conduit, grip), not from gear slots.
- No ability text on screen: all `combat.Announce` calls from abilities are gone (kept as `AbilityCaster.Outcome`);
  the "Press K" label is removed.
- `string Start(Attempt)` renamed `BeginAttempt` (Unity took it for the Start message).
- `AbilityCaster.GearPower` now returns 1 + `EquipmentStats.WornBonus`; the StartingGear fixture expects the worn share.

### 9.6 Still unverified

Heard audio; a windowed build on a monitor (no build was run); two-handed staff poses (captures show one hand on the
shaft); multiplayer (on hold); corners, moving targets and muzzle obstruction beyond the wall cases (R17.17);
the spellbook and bindings page as pictures (R18.9).
