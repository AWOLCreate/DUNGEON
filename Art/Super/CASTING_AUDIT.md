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

Unlock: where it is learned (the Spellwright's Lectern price and guild rank, or a Skill Shard only). Mode: Press, Hold, Toggle or
Charge; a toggle also says whether it stays on when the hands change (R18.7). Delivery: the spell's own manifestation
(`SpellConduits.Default`); Fireball's is changed by item and grip (section 9.2). Broken by: "stagger" = a light blow is
ridden out and a stagger breaks the wind-up; "any blow" = any blow that lands breaks it. After release nothing can be
stopped (Hold: ends on release, depletion, stagger, lost target; Toggle: second press, no mana, death). Hands lost: what
happens when the hands stop fitting ("rechecked at release": if invalid then, nothing is cast and nothing is paid; what has
left the hand flies on). Last column: CastCheck.Spells on sp/casting2, log CA57 (`CAST results 50 checks, 0 failures`).

| Ability | School | Unlock | Mode | Delivery | Requirement | Cost | Cooldown | Wind-up | Broken by | Hands lost | Trial |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Ambush | Shadow Arts | Lectern 260 g, or shard | Press | Melee | Melee weapon in main hand; No Magic Conduit needed | 22 stamina | 8 s | 0.15 s | stagger | rechecked at release | pass |
| Arcane Bolt | Arcana | Lectern 0 g, or shard | Press | Projectile | A free or catalyst hand; No Magic Conduit needed | 12 mana | 1.2 s | 0.35 s | stagger | rechecked at release | pass |
| Blade Tempest | Weapon Arts | Skill Shard only | Press | Area | Melee weapon in main hand; No Magic Conduit needed | 34 stamina | 14 s | 0.2 s | stagger | rechecked at release | pass |
| Blink | Arcana | Lectern 200 g, or shard | Press | Self | None; No Magic Conduit needed | 20 mana | 6 s | 0.12 s | stagger | none needed | pass |
| Blizzard | Cryomancy | Skill Shard only | Press | Sustained | A free or catalyst hand; Any Magic Conduit in hand | 40 mana | 22 s | 0.35 s | stagger | rechecked at release | pass |
| Bone Armor | Necromancy | Lectern 300 g, or shard | Press | Self | None; Any Magic Conduit in hand | 26 mana | 22 s | 0.35 s | stagger | none needed | pass |
| Chain Lightning | Storm Magic | Lectern 240 g, or shard | Press | Beam | A free or catalyst hand; Any Magic Conduit in hand | 28 mana | 9 s | 0.35 s | stagger | rechecked at release | pass |
| Consecration | Divine Magic | Lectern 200 g, or shard | Press | Sustained | None; Any Magic Conduit in hand | 30 mana | 16 s | 0.35 s | stagger | none needed | pass |
| Counter Stance | Martial Arts | Lectern 240 g, or shard | Press | Self | None; No Magic Conduit needed | 20 stamina | 12 s | 0.12 s | stagger | none needed | pass |
| Detect Treasure | Utility Magic | Lectern 220 g, or shard | Press | Self | None; No Magic Conduit needed | 18 mana | 30 s | 0.35 s | stagger | none needed | pass |
| Divine Barrier | Divine Magic | Lectern 180 g, or shard | Press | Self | None; Any Magic Conduit in hand | 28 mana | 18 s | 0.35 s | stagger | none needed | pass |
| Divine Light | Divine Magic | Lectern 160 g, or shard | Press | Self | None; No Magic Conduit needed | 24 mana | 30 s | 0.35 s | stagger | none needed | pass |
| Divine Smite | Divine Magic | Lectern 320 g, or shard | Charge | Melee | Melee weapon in main hand; No Magic Conduit needed | 26 mana | 9 s | 0.5 s | any blow | rechecked at release | pass |
| Earthshatter | Weapon Arts | Lectern rank E, 340 g, or shard | Press | Melee | Melee weapon in main hand; No Magic Conduit needed | 32 stamina | 12 s | 0.55 s | any blow | rechecked at release | pass |
| Fire Infusion | Pyromancy | Lectern 280 g, or shard | Press | Self | Melee weapon in main hand; No Magic Conduit needed | 24 mana | 25 s | 0.35 s | stagger | rechecked at release | pass |
| Fireball | Pyromancy | Lectern 220 g, or shard | Press | Projectile | A free or catalyst hand; Any Magic Conduit in hand | 30 mana | 8 s | 0.55 s | any blow | rechecked at release | pass |
| Flame Wall | Pyromancy | Lectern rank E, 320 g, or shard | Press | Sustained | A free or catalyst hand; Any Magic Conduit in hand | 30 mana | 16 s | 0.35 s | stagger | rechecked at release | pass |
| Frost Nova | Cryomancy | Lectern 180 g, or shard | Press | Area | None; Any Magic Conduit in hand | 26 mana | 12 s | 0.35 s | stagger | none needed | pass |
| Frozen Barrier | Cryomancy | Lectern rank E, 300 g, or shard | Press | Sustained | None; Any Magic Conduit in hand | 30 mana | 20 s | 0.35 s | stagger | none needed | pass |
| Gravity Crush | Gravity Magic | Lectern 300 g, or shard | Press | Beam | A free or catalyst hand; Any Magic Conduit in hand | 26 mana | 8 s | 0.45 s | stagger | rechecked at release | pass |
| Gravity Well | Gravity Magic | Lectern 260 g, or shard | Press | Sustained | None; Any Magic Conduit in hand | 32 mana | 14 s | 0.35 s | stagger | none needed | pass |
| Guardian Spirit | Divine Magic | Skill Shard only | Press | Self | None; Any Magic Conduit in hand | 30 mana | 26 s | 0.35 s | stagger | none needed | pass |
| Healing Light | Divine Magic | Lectern 0 g, or shard | Press | Self | None; No Magic Conduit needed | 22 mana | 3 s | 0.35 s | stagger | none needed | pass |
| Ice Lance | Cryomancy | Lectern 200 g, or shard | Press | Projectile | A free or catalyst hand; Any Magic Conduit in hand | 16 mana | 3 s | 0.35 s | stagger | rechecked at release | pass |
| Iron Fist | Martial Arts | Lectern 200 g, or shard | Press | Melee | Empty hands; No Magic Conduit needed | 18 stamina | 5 s | 0.22 s | stagger | rechecked at release | pass |
| Iron Guard | Martial Arts | Lectern 100 g, or shard | Press | Self | None; No Magic Conduit needed | 25 stamina | 16 s | 0.18 s | stagger | none needed | pass |
| Lightning Dash | Storm Magic | Lectern 260 g, or shard | Press | Self | None; Any Magic Conduit in hand | 22 mana | 7 s | 0.08 s | stagger | none needed | pass |
| Mage's Light | Arcana | Lectern 120 g, or shard | Toggle (stays on) | Self | None; No Magic Conduit needed | 14 mana + 0.25/s | 10 s | 0.35 s | stagger | Stays on when the hands change. | pass |
| Mass Heal | Divine Magic | Lectern 260 g, or shard | Press | Area | None; Any Magic Conduit in hand | 45 mana | 20 s | 0.35 s | stagger | none needed | pass |
| Meteor | Pyromancy | Skill Shard only | Press | Area | A free or catalyst hand; Any Magic Conduit in hand | 48 mana | 24 s | 0.9 s | any blow | rechecked at release | pass |
| Phantom Step | Shadow Arts | Lectern 90 g, or shard | Press | Self | None; No Magic Conduit needed | 18 stamina | 5 s | 0.05 s | stagger | none needed | pass |
| Piercing Assault | Weapon Arts | Lectern 300 g, or shard | Press | Melee | Melee weapon in main hand; No Magic Conduit needed | 28 stamina | 9 s | 0.25 s | stagger | rechecked at release | pass |
| Piercing Thrust | Weapon Arts | Lectern 120 g, or shard | Press | Melee | Melee weapon in main hand; No Magic Conduit needed | 24 stamina | 6 s | 0.18 s | stagger | rechecked at release | pass |
| Power Strike | Weapon Arts | Lectern 110 g, or shard | Charge | Melee | Melee weapon in main hand; No Magic Conduit needed | 28 stamina | 7 s | 0.45 s | stagger | rechecked at release | pass |
| Purification | Divine Magic | Lectern 140 g, or shard | Press | Area | None; No Magic Conduit needed | 18 mana | 10 s | 0.35 s | stagger | none needed | pass |
| Recall | Utility Magic | Lectern rank D, 400 g, or shard | Press | Self | None; No Magic Conduit needed | 30 mana | 90 s | 2.5 s | any blow | none needed | pass |
| Repulsion | Gravity Magic | Lectern 240 g, or shard | Press | Area | None; Any Magic Conduit in hand | 24 mana | 12 s | 0.35 s | stagger | none needed | pass |
| Resurrection | Divine Magic | Lectern 600 g, or shard | Press | Self | None; Magic Conduit: Seal, Scepter, Chime, Talisman, Relic | 80 mana | 120 s | 2.2 s | any blow | none needed | pass |
| Rising Dragon | Martial Arts | Skill Shard only | Press | Melee | None; No Magic Conduit needed | 30 stamina | 11 s | 0.35 s | stagger | none needed | pass |
| Sanctuary | Divine Magic | Lectern 360 g, or shard | Press | Sustained | None; Any Magic Conduit in hand | 34 mana | 24 s | 0.35 s | stagger | none needed | pass |
| Shadow Step | Shadow Arts | Skill Shard only | Press | Melee | None; No Magic Conduit needed | 20 stamina | 9 s | 0.1 s | stagger | none needed | pass |
| Shield Bash | Weapon Arts | Lectern 0 g, or shard | Press | Melee | Shield in off hand; No Magic Conduit needed | 22 stamina | 6 s | 0.18 s | stagger | rechecked at release | pass |
| Singularity | Gravity Magic | Skill Shard only | Press | Sustained | A free or catalyst hand; Magic Conduit: Staff, Greatstaff, Orb | 46 mana | 26 s | 0.6 s | any blow | rechecked at release | pass |
| Smoke Veil | Shadow Arts | Lectern 240 g, or shard | Press | Sustained | None; No Magic Conduit needed | 22 stamina | 20 s | 0.18 s | stagger | none needed | pass |
| Soul Drain | Necromancy | Lectern 280 g, or shard | Hold | Beam | A free or catalyst hand; Any Magic Conduit in hand | 22 mana + 16/s | 6 s | 0.35 s | stagger | rechecked at release and at every pull | pass |
| Storm Field | Storm Magic | Skill Shard only | Press | Sustained | A free or catalyst hand; Any Magic Conduit in hand | 36 mana | 20 s | 0.35 s | stagger | rechecked at release | pass |
| Summon Wraith | Necromancy | Skill Shard only | Press | Self | None; Magic Conduit: Grimoire, Staff, Greatstaff | 40 mana | 30 s | 0.8 s | any blow | none needed | pass |
| Telekinesis | Utility Magic | Lectern 160 g, or shard | Press | Projectile | A free or catalyst hand; No Magic Conduit needed | 8 mana | 3 s | 0.35 s | stagger | rechecked at release | pass |
| Thunderstrike | Storm Magic | Lectern 340 g, or shard | Press | Area | A free or catalyst hand; Any Magic Conduit in hand | 34 mana | 12 s | 0.4 s | stagger | rechecked at release | pass |
| Whirlwind | Weapon Arts | Lectern 140 g, or shard | Press | Area | Melee weapon in main hand; No Magic Conduit needed | 35 stamina | 10 s | 0.3 s | stagger | rechecked at release | pass |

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
shaft); multiplayer (on hold). Corners, moving creatures, a blocked hand and the spell page are closed in section 10.

## 10. Row closure pass (sp/casting2, logs CA50-CA7x, Unity copy .SPM-e)

Every open casting row of `Art/QA/REQUIREMENTS_LEDGER.md` (master 64c53cc), re-audited against the code and closed with
a result line. All runs through `Art/Super/sp.ps1` (batch mode, no window, audio disabled in the copy). Captures are in
`Art/Super/Casting/` and each one named below was opened and looked at.

### 10.1 Input Action transitions behind GameKeys (R16.8)

- `GameKeys.Watch` is one Input System button action. `GameKeys.Make(name, paths)` creates and enables it; its press and
  release edges are the action's own `started` and `canceled` callbacks, stamped with the frame they arrive in.
  `GameKeys.Pressed/Released/Held(Watch)` read them behind the same `Blocked` rule as every other key (the settings menu
  owns the keyboard). `GameKeys.Path(KeyCode)` gives the Input System control for a key.
- `AbilityBindings` makes one Watch per slot, bound to the slot's key and its pad button (`<Keyboard>/1` +
  `<Gamepad>/leftShoulder`, and so on), rebuilt when the key is rebound. `Down/Held/Up(slot)` read the Watch. A key with
  no Input System control, or a joystick that is not a standard pad, is still read through `GameKeys.Down/Held(KeyCode)`.
- `AbilityCaster.Update` takes the release transition first, so a key let go and pressed again inside one frame is two
  presses, and a tap that goes down and up inside one frame is still one press and one release.
- No casting file reads a key or makes an action itself (checked in the trial by searching the six files).

CastCheck.InputActions, CA56: `CAST results 15 checks, 0 failures`. A keyboard and a pad are added to the Input System and
their state events queued, so each press comes through the device, the action and its transition:
- "key 1 down for six frames through the keyboard device: started 1, canceled 1; ... one request, one cast"
- "down and up inside one frame: started 1, canceled 1, and the tap is one request and one cast"
- "a key let go and pressed again inside one frame is two requests, each ended, and one effect"
- 30, 60, 120 and 240 frames a second: "25 key taps through the device, requested 25 accepted 25 committed 25 spawned 25 charged 25 ... completed 25" at each
- Hold ends on the canceled transition; Charge "reached 68 % and nothing struck; it strikes on the release"; pad Y toggles
  Mage's Light and LB casts slot 1; with the settings menu open "a key press reaches nothing (0 requests); still held
  when the menu closes it does not fire late (0)"; rebinding moves the action (`[<Keyboard>/semicolon, <Gamepad>/leftShoulder]`).
The trial puts the saved ability keys (PlayerPrefs `Dungeon.Controls.Abilities`) back exactly as it found them.

### 10.2 Corners, moving creatures, a blocked hand (R17.17) and Fire Infusion (R13.19)

CastCheck.Evidence, CA55: `CAST results 16 checks, 0 failures`.
- "corner: in the open Fireball's burst on A reaches B 2.9 m beside it (A 26, B 26); with a wall's end between them the
  missile passes the corner 1.5 m from its path, bursts on A (26) and B round the corner takes 0"
- "a creature half hidden by a corner 2 m in front of it, aimed at through the stone: the missile bursts on the corner
  (5.9 m out, the wall's face is at 5.85 m) and the creature takes 0; the cast is whole and billed once"
- "a wall 0.6 m in front of the hand (creature 1.9 m away behind it): nothing leaves through the stone" (Fireball and
  Arcane Bolt: committed 1, billed 1, completed 1, 0 harm, 0 missiles left flying)
- "moving creatures (3 m/s; Arcane Bolt takes 0.65 s from the press to a still creature at 8 m): walking at the caster it
  is hit (14); crossing at 8 m, a bolt pressed as it reaches the line passes behind it (0, no harm from a miss) and one
  pressed 1.9 m early meets it (14); Chain Lightning pressed its wind-up early strikes it on the line (18)"
- "Fire Infusion is paid for once when it is cast (24 mana, billed 1); after that one attack input is one weapon blow
  ... every hit on the creature in the infused swing: dungeon.Cut 33; fire_infusion 5 ... not a second full spell hit".
  The melee manifestation of Fireball has its own line in CastCheck.Delivery ("no weapon swing rides along with it").
Looked at: `Evidence_Corner_Blast_frame.png` (the fireball leaving the hand, a wall's end between the two goblins),
`Evidence_Corner_Hidden_frame.png` (the wall covers the goblin; one ear shows past its edge), `Evidence_Muzzle_Blocked_frame.png`
(the whole view is the lit wall, washed orange and yellow by the burst 0.6 m away, with orange shards flying back).

### 10.3 The spell page and the ability keys (R18.9)

`SkillsPanel.SpellHead/SpellStats/SpellBound/SlotLine` are now the panel's own source for these words (the drawing is
unchanged), so the trial pictures exactly what the panel says. The panel is IMGUI and does not draw in batch mode; the
pictures are painted with the same strings at the same rectangles through HudPaint in the built-in font.
CA55: "the spell page names the mode and the bound control of each: Power Strike: 'Weapon Arts   Melee   Charge   Learned'
/ 'On key 1 (gamepad LB)   Now: ready / Charge: a tap strikes after the wind-up. Hold up to 1 s longer for up to 50 % more,
and let go to strike.'; Soul Drain: ... Hold ...; Mage's Light: ... Toggle ...; Fireball: ... 'On key 4 (gamepad Y)   Now: ready
/ Press: one cast for one press. Letting go does not take it back.'" and "the controls page's ability line: '1: Power Strike
(Charge)     2: Soul Drain (Hold)     3: Mage's Light (Toggle)     4: Fireball (Press)'; after slot 4 is rebound to ; the spell
page says 'On key Semicolon (gamepad Y)   Now: ready'".
Looked at: `Evidence_Spellbook_Hold_SoulDrain.png` (list on the left, Soul Drain selected; "Necromancy Chain Hold Learned",
cost, cooldown, requirement, then in brass "On key 2 (gamepad RB) Now: ready" and the Hold sentence) and
`Evidence_Controls.png` (control rows, "Abilities 1 2 3 4 gamepad LB RB X Y", the four ability-key buttons and the line
naming each slot's spell and mode). Seen there and not changed: the six-line statistics block ends where the brass
"On key" line begins (a spell with an effect line fills its box), and the "Attack direction" row is cut at the row's edge.

### 10.4 Told apart with the sound off (R18.10, R18.13, R18.16) and light and sound (R18.12)

CA55, measured in the picture itself (share of the 400x150 bar area that differs from the ready bar; two pictures of the
ready bar differ by 0.0 %): wind-up 3.1 %, cooldown 5.3 %, refused press 5.5 %, not enough mana 9.2 %, silenced 8.0 %,
toggle lit 1.0 % (about 600 pixels; 1.0 % in CA53 and CA55, 5.9 % in CA52 and CA54, cause of the difference not traced), channel held 5.9 %,
no target 5.2 %; in the view: gathering in the hand 7.7 %, missile in the air 17.2 %, the burst at its widest 41.1 %,
Mage's Light lit 5.0 %, Soul Drain's tether 12.2 %.
"Soul Drain with nothing to aim at: refused unpaid (rejected 1, billed 0), the trace says 'No target', and the slot shows
it (5.2 % of the bar changes on the press)". Looked at `14_no_target.png`: slot 2 is filled red for the refusal, the
other three unchanged, each slot with its mode mark (two bars for Hold, a square for Toggle, steps for Charge).
"one Fireball: 3 light(s) of its own (Fireball flash range 2.5 m, 0.03-0.65 s, Fireball range 5 m, 0.57-1.07 s, Fireball
flash range 6 m, 1.08-1.37 s), none reaching past 6 m, none left 6 s later (0); 2 sound cue(s): Primed, Smash".
The bar states themselves are pictured by CastCheck.Look and the sounds counted by CastCheck.Sound (lines in 10.7).

### 10.5 Ways a spell is delivered, one picture and one check each

CA55. Fireball's item-and-grip deliveries are in 9.2; these are the catalogue's own.
| Style | Spell | Result line | What the picture shows |
|---|---|---|---|
| Projectile | Arcane Bolt | "a missile leaves the hand and hurts what it meets (14) after 0.27 s" | `Style_1`: a pale violet orb with a white tail, between the hands and the goblin |
| Beam | Chain Lightning | "no missile; it strikes along the aim at once (18 in 0.02 s)" | `Style_2`: a white bolt from the hand to the goblin's chest, the goblin flashing red |
| Cone | Earthshatter | "the creature 2.2 m ahead is hurt (26), the ones as near to the side and behind are not (0, 0)" | `Style_3`: pale columns thrown up in widening rows round and behind the goblin, which flashes red |
| Ground zone | Blizzard | "goes on hurting the creature in it (5 then 15 two seconds on); the one 6.5 m beyond takes 0" | `Style_4`: a wide disc of white and ice blue on the floor round the goblin, with a rim |
| Self | Bone Armor | "nothing is thrown; the caster's own ward rises (0 -> 30)" | `Style_5`: a pale ring sweeping out over the floor from the feet; the mana line reads "Barrier 30   Fortified" |
| Summon | Summon Wraith | "an ally appears (True), goes to the creature 6 m off and strikes it (1 strike(s), 8 harm) with no further key press" | `Style_6`: a green figure with a head inside a turning pale shroud, first in a rising spiral in front of the caster, then at the goblin |

Changed for this: Earthshatter's round shock ring is replaced by columns in three rows inside the wedge's own angle and
length (before, nothing in the picture said "wedge"); a spell that only changes the caster (`SelfFlash`) opens a ring
at the feet wide enough to be seen at eye level; the wraith has a head, eyes and a shroud and turns to what it hunts
(it was a plain capsule); the mana line says "Fortified" for any ward on the body (it said "Iron Guard" under Bone Armor).
The catalogue has no cone spell in a magic school; Earthshatter (a weapon art) is its one wedge.

### 10.6 Policies per action (R18.1, R18.3, R18.4, R18.7, R12.15, R17.20) and scene change (R17.13, R51B.12)

| While | A spell press | The other way round | Line |
|---|---|---|---|
| Walking, strafing, backpedalling | cast | movement goes on through the wind-up | Policies "casting on the move" |
| Sprinting | accepted on the press frame, cast; no dead stop | sprint still held 0.1 s after | Policies "sprinting at 6.0 m/s" |
| Jump | cast in the air | a jump during a wind-up is allowed and does not interrupt | Policies "jump" |
| Crouch | cast, stays crouched | | Policies "crouched" |
| Slide | buffered, dropped unpaid if the slide outlasts the buffer | | Policies "sliding" |
| Dodge | never cast inside the step | a dodge during a wind-up is refused, the cast goes on | Policies "dodge" |
| Guard | buffered, dropped unpaid; cast from the buffer as the guard comes down | raising the guard during a wind-up is refused | Policies "guard" |
| Melee swing | never cast inside the swing | an attack during a wind-up neither interrupts nor adds a blow | Policies "melee" |
| Weapon swap / hands change | buffered press cleared on the frame; wind-up rechecked at commitment | toggles follow `persists` | Policies "a buffered press is cleared", "a toggle follows its declared persistence rule" |
| Silence | refused; a wind-up is interrupted unpaid | | Boundaries, Policies "silence" |
| Stagger / stun | interrupts any wind-up unpaid | | Boundaries, Policies "hyperarmor" |
| Hyperarmor | wind-ups under `fragileFrom` (0.5 s) ride out a light blow; longer ones break on any blow | | Policies "hyperarmor of a cast" |
| Damage | as hyperarmor; chip damage follows the injury rule | | Boundaries |
| Scene change | everything released: effects, lights, attempts, subscriptions | first press in the next scene casts once | Scene |

Toggle compatibility (R18.7) is in the matrix's Mode column: Mage's Light "Toggle (stays on)".

### 10.7 Events for animation (RT.13)

Casting publishes two static events from `AbilityCasterFlow.cs`, raised for every attempt of every caster:
- `AbilityCaster.StageEntered(AbilityCaster caster, AbilityDefinition ability, CastStage stage)`: Buffered,
  Windup (the gesture starts), Committed (cost and cooldown are taken on this frame: the commitment event), Executing
  (the effect is dispatched: the release event), Sustained (a channel or toggle is running), Recovery.
- `AbilityCaster.Ended(AbilityCaster caster, AbilityDefinition ability, CastEnd end)`: exactly one of Completed, Rejected,
  Expired, Cancelled, Interrupted, SpawnFailed.
The rig's cast drive reads `AbilityCaster.Stage`, `Pending` and `Charge` each frame (RG06); the events are for anything
that must act once. Counted by CastCheck.Scene ("every attempt is closed (0 open; 5 end events raised)").

### 10.8 Result lines of this pass (sp/casting2)

| Log | Run | Result line |
|---|---|---|
| CA55 | CastCheck.Evidence | `CAST results 16 checks, 0 failures` |
| CA56 | CastCheck.InputActions | `CAST results 15 checks, 0 failures` |
| CA57 | CastCheck.Spells | `CAST results 50 checks, 0 failures` |
| CA58 | CastCheck.Policies | `CAST results 14 checks, 0 failures` |
| CA59 | CastCheck.Scene | `CAST results 2 checks, 0 failures` |
| CA60 | CastCheck.Delivery | `CAST results 18 checks, 0 failures` |
| CA61 | CastCheck.Look | `CAST results 1 checks, 0 failures` |
| CA62 | CastCheck.Sound | `CAST results 9 checks, 0 failures` |
| CA63 | CastCheck.Boundaries | `CAST results 33 checks, 0 failures` |
| CA64 | CastCheck.Baseline | `CAST results 16 checks, 0 failures` |
| CA65 | CastCheck.Reliability | `CAST results 11 checks, 0 failures` |
| CA66 | CastCheck.Conduits | `CAST results 1 checks, 0 failures` |
| CA67 | CastCheck.SoundDevice (audio device on, muted) | `CAST results 5 checks, 0 failures` |
| CA68 | SuperCheck.Cast | `SUPER results 7 checks, 0 failures` |
| CA69 | SkillsCheck.Library | `SK results 80 checks, 0 failures` |
| CA70 | SkillsCheck.Casting | `SK results 24 checks, 0 failures` |
| CA71 | SkillsCheck.Rules | `SK results 67 checks, 0 failures` |
| CA72 | SkillsCheck.StartingGear | `SK results 29 checks, 0 failures` |
| CA73 | CastPoseCheck.Run | `CAST results 12 checks, 0 failures` |
| CA74 | PhaseIIITest.Status | `III results 11 checks, 0 failures` |
| CA75 | EcologyCheck.More (the wraith's strike) | `ECO results 22 checks, 0 failures` |

Earlier runs of this pass that failed, and why: CA50 (Hold release measured one frame too tight by the trial), CA51 (two
trial faults: the first Fireball's fire still burning when the corner cast was measured; weapon damage read as spell
damage), CA53 (bar threshold), CA54 (the infused swing's own blow landed for 58 instead of 33; the trial now counts the
spell's hits by name: one `fire_infusion 5`).

### 10.9 Row by row

| Row | Closed by |
|---|---|
| RT.13 | 10.7 (event list); CA59 "5 end events raised" |
| R12.15 | CA58 "a toggle follows its declared persistence rule ... persists True: lit True, after the hands change still lit; persists False: ... ended" |
| R13.19 | CA55 Fire Infusion line; CA60 "no weapon swing rides along with it" |
| R16.8 | 10.1; CA56 |
| R17.13, R51B.12 | CA59 both lines |
| R17.17 | 10.2; CA55 |
| R17.20 | CA58 "a buffered press is cleared the frame its ground is taken away, not fired late" (conduit, slot, silence, menu) |
| R18.1 | CA58 "casting on the move" |
| R18.3 | CA58 "sprinting at 6.0 m/s ... no step larger than 0.00 m/s in a frame (no dead stop)" |
| R18.4 | 10.6 table; CA58, CA63 |
| R18.7 | matrix Mode column; CA58 persistence line |
| R18.9 | 10.3; CA55; pictures looked at |
| R18.10 | CA61 (52 pictures of the bar); CA55 pixel shares; `06_charge_half.png` looked at again on this branch (arc of ticks over slot 1, slot 4 red on cooldown) |
| R18.12 | CA55 light and cue line; CA62; CA67 |
| R18.13 | CA55 "Soul Drain with nothing to aim at"; `14_no_target.png`, `13_hands_do_not_fit.png` |
| R18.15 | CA58 "an ability puts no words on the screen"; no "Press K" text is left in `Assets/Scripts` (the label at AbilityCaster.cs:584 was removed on sp/casting and is on master) |
| R18.16 | 10.4; CA55 |
| R51E.4 | section 6: Unlock, Delivery and Hands-lost columns added; CA57 |

Still not verified by anything here: heard audio on speakers, a windowed build, multiplayer (on hold), the real IMGUI
drawing of the Skills & Magic panel (batch mode does not draw it), a physical keyboard or pad (the trial's devices are
virtual ones added to the Input System).

## 11. Pass 3 (sp/casting3, logs CA80-CA117, Unity copy .SPM-e)

Four requests left by equipment pass 5 and by the row closure pass.

### 11.1 The conduit's casting traits in a real cast (R13.14, casting side)

Equipment pass 5 gave every conduit grip five traits (GripProfile: price, pace, channel efficiency, healing, duration) and
applied the price (GearEffects.Mana). The caster now applies the other four, read from the context the cast was resolved
with (`EquipmentCasting.Traits`):

| Trait | Where it is applied | What it changes |
|---|---|---|
| pace | `AbilityCaster.Windup(a)` = cast time / pace, used by `Start` for the wind-up, the gesture, the hand glow and the slot fill | how long the wind-up lasts. Whether a blow breaks it is still the spell's own class |
| channel efficiency | `Upkeep(context)` divides each pull of a held channel and the per-second drain of a toggle | what a channel or a toggle drinks |
| healing | `CastPower.heal`, multiplied into `Mend` | what a healing spell mends |
| duration | `CastPower.lasting`; `AbilityCaster.Lasting(a)` replaces `a.duration` wherever a cast leaves something timed (areas, walls, wards, infusion, slow, veil, wraith, halo) | how long it lasts |

The healing and duration traits travel in the cast's `CastPower`, so they are those of the conduit the cast was committed
through, not of what is in hand later. A spell cast by the free hand (no conduit in its context) has all traits at one:
Healing Light is such a spell unless the conduit in hand conducts better than the bare hand, so most conduits' healing
trait does not reach it (see "left open" below).

Trial `CastCheck.Traits` (CA100 `CAST results 4 checks, 0 failures`): every Magic Conduit item in each grip it allows (26), four real casts each. Measured:
Fireball's wind-up between the Windup and Executing events and the mana it took; each pull of a held Soul Drain as the
mana leaves; what Healing Light mends on a caster wounded to the same health; how long an Arcane Halo says it has left
as it appears. One `CAST data traits` line per conduit and grip is in the log, for example:

- Runic Gauntlet (one hand): pace x1.25, wind-up 0.450 s (spell 0.55 s); channel x0.85, pulls 10.35 mana (plain 8); duration x0.85, halo 11.88 s (spell 14 s); paid 33.00.
- Ironbound Greatstaff (two hands): pace x0.9, wind-up 0.617 s; channel x1.31, pulls 5.21; duration x1.15, halo 16.08 s; paid 25.65.
- Saint's Relic (off hand): healing x1.3, Healing Light mends 21 where the others mend 16.

Two older trials had the price or the upkeep hard-wired and were corrected to ask the caster: Fire Infusion's bill
(Evidence) and Soul Drain's bill at two frame rates (Boundaries). Both failed on master after equipment pass 5 merged.

### 11.2 SpellEffect's flight is public; OrbSteer reads no private field (R14.11)

`SpellEffect` now has `IsProjectile`, `Caster`, `Ability`, `Power` (read only) and `Direction` (settable; a zero vector
is ignored and the heading is kept normalised). `OrbSteer` uses them; `System.Reflection` is gone from it and
`OrbSteer.Available` is kept as a constant true for callers. EquipFiveCheck's steering check passes on this branch
(CA113 `EQUIP5 results 30 checks, 0 failures`: "R14.11 orb Fireball limited steering: Crystal Orb: cast True, turned 32.0 deg in 0.80 s (its rate 40 deg/s)").

### 11.3 Arcane Halo, an exotic spell (R51D.4)

A delivery none of the existing styles give (projectile, beam, area, self, melee, sustained patch, summoned ally): three
motes of force circle the caster (1.25 m out, a metre up) and each leaps at the first foe that comes within 2.6 m with
nothing solid between, one at a time (0.3 s apart), and is spent on it. What is left fades after 14 s (times the conduit's
duration trait), when the caster falls or is switched off, or when the spell is cast again (replaced, never doubled).
Arcana, Press, 28 mana, 18 s cooldown, any Magic Conduit, rank E at the lectern or a Skill Shard. The harm is the
caster's own `Hurt` with the power the cast was committed with (`ArcaneHalo.cs`, `AbilityCaster.HaloTarget/HaloStrike`).

Extension point used: an `AbilityLibrary` entry (AbilityAdvanced.Define), a case in `ReleaseAdvanced`, and a small
component for what it leaves in the world. `SpellConduits.specific` was left alone (any conduit casts it).

Feedback: the motes are small churning orbs with their own light; the leap is a thin tapering streak with an impact
flash on the foe; `SelfFlash` at the cast; the fade is a small burst per mote. Trial `CastCheck.Exotic` (CA101 `CAST results 7 checks, 0 failures`).

Looked at: `Art/Super/Casting/Exotic_Halo_Circling_frame.png` (from the caster's eyes: one mote passing in front of the
staff as a small pale ball, another streaking by at the top right) and `Exotic_Halo_Strike_frame.png` (a thin violet
streak from the right running into the Scavenger's chest). The first version was wrong and was changed after looking:
a mote 0.95 m out at chest height filled a third of the view as it passed, and the leap was drawn with the lightning
arc, a thick white slab across the screen.

### 11.4 Spell page layout and the "toggle lit" figure

- Statistics block: it was 96 px high for up to seven lines and ran into the "On key" line. `SkillsPanel.StatsRect`
  (404,256,456,124), `BoundRect` (404,380,456,50) and `EquipY` 432 are now the panel's and the trial page's shared
  places. Check (Evidence): "the spell page holds every spell's text: the statistics need at most 116 of 124 px (Flame Wall), the key and mode lines 42 of 50 px (Power Strike), the description 50 of 60 px (Resurrection); the statistics end at 380, the key line starts at 380 and ends at 430, the slot buttons start at 432"
- "Attack direction": four arrow keys are named once ("Left / Right / Up / Down arrows, thrust Middle mouse, or move the
  mouse"). Check (Evidence): "every row of the controls page fits its one line: the widest value is 390 of 476 px ('Attack direction: Left / Right / Up / Down arrows, thrust Middle mouse, or move the mouse'), the widest name 213 of 326 px"
- Looked at: `Evidence_Spellbook_Hold_SoulDrain.png` (six statistics lines, a clear gap, then "On key 2 (gamepad RB)
  Now: ready" and the two Hold lines, then EQUIP TO SLOT) and `Evidence_Controls.png` (the Attack direction value on one
  line, ending well inside the row). The widths are measured with the off-screen font (`HudPaint.Measure`), not the
  game's skin font, with a tenth to spare; the real IMGUI panel is still not drawn in a batch run.
- "toggle lit" 1.0 % against 5.9 %: neither the lamp nor the toggle. The red pulse of a refused press lasts 0.3 s of
  real time (`Time.unscaledTime`), and the trial runs game time faster than real time; the pulse from the refused press
  three steps earlier was still on slot 1 when the lit toggle was measured on a fast run and gone on a slow one (seen in
  a picture of the bar taken at that moment: slot 1 solid red, slot 3 with its lit frame). The trial now waits the pulse
  out in real time, and the bar is measured over a flat page so the floor behind the slots cannot count either. The
  lit toggle is the frame and the filled mode mark: 0.9 % (CA99), beside wind-up 3.1 %, cooldown 5.4 %, not enough mana 4.5 %, silenced 3.2 %, channel held 5.8 %.

### 11.5 Result lines of this pass

- CA99 Evidence: `CAST results 18 checks, 0 failures`
- CA86 Spells: `CAST results 57 checks, 0 failures`
- CA87 Policies: `CAST results 14 checks, 0 failures`
- CA88 Delivery: `CAST results 18 checks, 0 failures`
- CA98 Boundaries: `CAST results 33 checks, 0 failures`
- CA90 Baseline: `CAST results 16 checks, 0 failures`
- CA91 Reliability: `CAST results 11 checks, 0 failures`
- CA92 InputActions: `CAST results 15 checks, 0 failures`
- CA93 Scene: `CAST results 2 checks, 0 failures`
- CA94 Look: `CAST results 1 checks, 0 failures`
- CA95 Sound: `CAST results 9 checks, 0 failures`
- CA96 Conduits: `CAST results 1 checks, 0 failures`
- CA100 Traits: `CAST results 4 checks, 0 failures`
- CA101 Exotic: `CAST results 7 checks, 0 failures`
- CA102 SoundDevice (-AudioMuted): `CAST results 5 checks, 0 failures`
- CA103 SuperCheck.Cast: `SUPER results 7 checks, 0 failures`
- CA114 SkillsCheck.Library: `SK results 80 checks, 0 failures`
- CA116 SkillsCheck.Casting: `SK results 24 checks, 0 failures`
- CA117 SkillsCheck.Rules: `SK results 67 checks, 0 failures`
- CA107 SkillsCheck.StartingGear: `SK results 29 checks, 0 failures`
- CA108 CastPoseCheck.Run: `CAST results 12 checks, 0 failures`
- CA109 PhaseIIITest.Status: `III results 11 checks, 0 failures`
- CA110 EcologyCheck.More: `ECO results 22 checks, 0 failures`
- CA111 GripCheck.Run: `GRIP results 66 checks, 0 failures`
- CA112 BraceCheck.Run: `BRACE results 22 checks, 0 failures`
- CA113 EquipFiveCheck.Run: `EQUIP5 results 30 checks, 0 failures`
CA86 to CA96 ran before the last changes, which touched only trial files (CastCheckEvidence, CastCheckBounds, SkillsCheck) and
added shard assets; the runs after them (CA98 on) are on the final game code, which did not change after CA85.

Runs that failed on the way and why: CA83 ran another worker's tree (the shared copy was re-synced between the sync and
Unity starting; the runner script now gives way on the claims file and checks the copy afterwards) and showed Fire
Infusion's bill failing on master; CA84, CA85, CA97 Evidence (Fire Infusion's bill; then two wrong explanations of the
toggle figure, each disproved by its own run); CA89 Boundaries (Soul Drain's bill); CA104 Library (six prices and the
Resurrection price asked of the spell, not the caster); CA106 and CA115 Rules (library count; no shard for Arcane Halo
and, already on master, none for the six Earth and Wind spells: seven shard items added,
`Assets/Resources/Loadout/Shards/Shard_{arcane_halo,stone_spear,tremor,boulder,wind_blade,gale,squall}.asset`).

### 11.6 Left open

- Healing Light and the other spells that need no conduit are cast "by the free hand" unless the conduit in hand conducts
  better than the bare hand (equipment's rule in `EquipmentCasting.Resolve`), so a Scepter's healing x1.1 does not reach
  Healing Light. Only the Relic, the Greatstaff and the two-handed Archmage's Staff carried it in the trial. Whether a
  held holy conduit should lend its healing to a free spell is equipment's rule to change.
- Not verified here: heard audio, a windowed build, the real IMGUI panel, a physical keyboard or pad, multiplayer (on
  hold; the halo is struck from the host side only, guests are not exercised).

### 11.7 Addendum: the price by spell (equipment pass 6)

`AbilityCaster.Cost` now asks `GearEffects.Mana(this, a)` (through `EquipmentCasting.ManaPrice(who, spell)`): only the
conduit doing that spell's work sets its price, and it is applied in `Cost` and nowhere else (the caster does not also
read `Traits().mana`). Trial line added to `CastCheck.Traits`, CA118 `CAST results 5 checks, 0 failures`: "Fireball
(needs a conduit) paid its cost times the conduit's price, in one debit, through all 26 (23 of them with a price other
than x1); Healing Light (needs none, listed 22) cast by the free hand paid the plain cost while a conduit with a price
other than x1 was held in 20 of them, and paid the conduit's price once in the 3 where the conduit carried it" (for
example Ashwood Wand x1.05 held: 22.0 paid; Saint's Relic x0.9 carrying it: 19.8).

Master was merged again for this (equipment pass 6): its six Earth and Wind shard items and its SkillsCheck price lines
were kept in place of this branch's. Rerun after the merge: CA119 SkillsCheck.Library `SK results 80 checks, 0 failures`,
CA120 Rules `SK results 67 checks, 0 failures`, CA121 Casting `SK results 24 checks, 0 failures`, CA122 Evidence
`CAST results 18 checks, 0 failures`, CA123 Boundaries `CAST results 33 checks, 0 failures`, CA124 Spells
`CAST results 57 checks, 0 failures`. The other runs listed in 11.5 were not repeated after this merge.
