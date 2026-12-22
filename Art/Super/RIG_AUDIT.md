# Rig audit (super-prompt sections 2-6)

Worker: dungeon-rig, branch `sp/rig`. Trial: `Assets/Editor/RigCheck.cs` (`RigCheck.Run`, or `Hands` / `Lean` / `View` / `Energy`).
Logs: `C:\Users\Titan\Documents\Dungeon-logs\RG02.log`, `RG03.log` (before), `RG06.log` (after). Captures: `Art/Super/Rig/baseline`, `Art/Super/Rig/after`.

## The rig

- Humanoid avatar `DungeonMotionAvatar`: 51 mapped bones, 55 skeleton entries, no custom muscle limits (all default), arm and leg stretch 0, root motion off, culling AlwaysAnimate.
- Pelvis, spine and chest local axes match the body's (x right, y up, z forward) to within 2.5 degrees. The hands are mirrored: the left and right thumb hinges are mirror images, not the same signed axis (left tip hinge (0.795, 0.550, 0.255) in the bone's frame, right (0.795, -0.550, -0.255)). Every limit below is measured per hand.
- The Animator does not pose the body in play. The pose comes from baked local rotations (`Assets/Resources/Dungeon*.bytes`, written from Blender) that one class samples and writes.
- No bone is scaled or stretched by anything: RigCheck measures every bone's length and scale in every case (0.0000 mm change).

## Who writes which bone, in order, each frame

All in `LateUpdate`, after the Animator.

| Order | Writer | Bones | When |
|---|---|---|---|
| 1 | Animator (interaction clips) | upper body only, blended in by `action` | pickup, carry, interact states |
| 2 | `DungeonGait.Evaluate` (called by `LiveCharacterAnimation.LateUpdate`) | visual root yaw, pelvis position, every joint | always. Layers inside it, in order: locomotion, jump/land, stance, guard, strike (+aim, deep, charge), flinch/stagger, low posture and slide, whole-body strike, enter/leave blends, **free off-hand arm (new)**, **lean and cast body drive (new, replaces the old spine-only term)**, relaxed finger overlay, old-to-new hand shape carry, **relaxed fingers of a free off hand (new)**, finger limits including **the thumb-tip hinge (new)**, pelvis floor lift, planted-foot IK (`GroundedFeet`) |
| 3 | `WeaponHold.After` | both arms | every held weapon, bare fists and (called by `MeleeContact.Steady`) the shield arm |
| 4 | `CombatController.AfterPose` | cast arm and fingers (`CastPose.Apply`), off-arm light carry and shield strap (`MeleeContact.Steady`) | casting; torch, lantern, shield |
| 5 | `ClimbGesture.After` | arms | climbing |
| 6 | `DungeonGait.LimitTips` (**new**, one call) | thumb tips only | always; holds the hinge after 4 and 5 |
| later | `FirstPersonController.LateUpdate` | camera pitch and body yaw, from look input only | always |
| 10900-10960 | `WornGear`, `WornLook`, `WornArmor` | worn items, not bones | always |
| 10910 | `JointFollow` | both Shoulders, UpperArms and LowerArms, the Hands only to keep them in place, ten helper bones | always; helpers only when dead |
| 11000 | `FirstPersonViewModel` | its own proxy arm bones (a copy placed against the camera) | first person |

`HumanoidPoseDriver` is legacy and disabled. Death hands the body to the ragdoll.

The camera (`MainCamera` under `PlayerCameraRoot` under the player root) is not under any animated bone. Nothing in steps 1-6 can move it.

## Off hand with a one-handed weapon: what was wrong

Reproduced with Wayfarer (sword), Pilgrim's Mace, Pilgrim's Scepter and Apprentice's Staff, all with nothing in the off hand (RG03):

- External view: the left hand was a full grip (fingers 163 closed, the same as the weapon hand at 162), held up in front of the chest (wrist 35 cm above the pelvis, elbow bent to 80 degrees), and almost did not swing on the run (5 cm fore and aft against 47 cm bare-handed).
- First person: `FirstPersonViewModel.Frame` clamped that hand into the lower left corner of the view at every moment a weapon was drawn, so the player saw a fist closed on nothing.

Causes:

1. The one-handed stance, guard and strike clips were authored with a second hand closed on the weapon (`Hand_Support`), and with a weapon drawn the fighting layer owns the whole upper body (`CombatController.Blend` is 1 for as long as the weapon is out), so the relaxed-hand overlay never ran.
2. Nothing asked whether the hand held anything.
3. The first-person arm placement clamps the off hand into the view whenever the stance is up.

It is not a stale IK target or cached equip state: the pose is the same straight after switching from a Greatsword (case `SwordAfterGreatsword`).

## Thumb tip: what was wrong

The newer hand shapes (`Hand_Fist`, `Hand_GripX`, `Hand_SupportX`, `Hand_CarryX`, `Hand_LooseX`, `Hand_PickupX`) turned the tip joint sideways and about its own length, not about its hinge:

| Shape | Tip closed about the hinge | Turned any other way (before) | After |
|---|---|---|---|
| Hand_Fist | 31 | 74 | 19 closed, 0 off |
| Hand_CarryX | 68 | 55 | 68, 0 |
| Hand_GripX | 65 | 34 | 64, 0 |
| Hand_SupportX | 24 | 40 | 24, 0 |
| Hand_PickupX | -4 (bent back) | 29 | 0, 0 |
| Hand_LooseX | 17 | 16 | 20, 0 |

Source: `Art/PhaseX/Hands/hand_wall.py`'s thumb search treated the tip as a free three-axis joint limited only by total angle, and `Art/PhaseX/Hands/fist_pose.py` stored the result. The runtime limiter (`DungeonGait.HandJoints`) also limited thumbs by total angle only. The first authored shapes (`Hand_Grip`, `Hand_Boxing`, `Hand_Support`, `Hand_Loose`) all close the tip about one axis, 23 degrees from the palm's normal; that axis is the hinge used.

Not the cause: `LiveCharacterAnimation` `CoverDigit` (it only adds hit colliders). The tips are 4 degrees from the skin's bind in the open hand and 19 in the fist, so the "62 degrees off bind in both poses" reading in the QA report is not a reading against the skin's bind; it is most likely Humanoid muscle space, whose zero is not this rig's bind.

## What changed

- `fist_pose.py`: each style has a `tip` flexion; the tip joint is the middle joint's turn plus that flexion about the hinge (`tip_hinge`, built from joint positions so it is the same on any import). `hand_wall.py` gained `tip` and `thumbtip` searches. The fist's base and middle joint were searched again with a hinged tip (base moved 7 degrees, middle 15, so the tip still lies across the fingers without turning sideways); the other shapes keep their base and middle joint exactly. `DungeonHands.bytes` rebuilt by `Art/PhaseVIII/fist.py`; a bone-by-bone diff shows only the thumbs changed (tips, plus the fist's two lower joints). Both hands, every shape: 0 walls broken (`hand_wall.py measure`).
- `DungeonGait.HandJoints`: the tip joint is held to its hinge (0-80 closed, 3 degrees any other way), per hand, from measured axes. Run inside the limiter and once more at the end of the frame.
- `DungeonGait`: free off hand (asks `CastingContext.HandsOf`), lean, cast body drive. Review switches `GripFreeHand`, `LegacyLean`, `StillCast`, `HandJoints.FreeThumbTip` show the old behaviour for comparison sheets.
- `FirstPersonViewModel`: a free off hand is not held up in the view; it comes up for a strike, a guard and a free-hand cast.

## Lean table (degrees, pelvis-to-neck line, measured from standing)

| Move | Wanted | Before, bare | After, bare | Before, sword | After, sword |
|---|---|---|---|---|---|
| Walk 2 m/s | 3 to 6 | 0.6 | 4.9 | 0.0 | 3.9 |
| Run 4 m/s | 7 to 12 | 4.7 | 9.5 | 0.4 | 9.2 |
| Sprint 6 m/s | 15 to 22 | 8.0 | 18.1 | 0.1 | 19.0 |
| Backpedal | -3 to -7 | 0.3 | -4.6 | -0.4 | -4.0 |
| Strafe | 5 to 10 aside | 0.0 | 7.1 | -1.2 | 7.3 |
| Sprint turn 90 deg/s | 8 to 15 aside | 2.9 | 10.8 | 1.8 | 11.0 |

Before, all of it was in the spine and chest (pelvis 0.0); after, the pelvis takes part (sprint: pelvis/spine/chest lines 4.4/16.6/29.1 against the vertical, which add up to the 18 overall). Feet stay on the floor (lowest sole 1.8 cm or more above it). 30 against 120 frames a second: 17.2 against 18.1 degrees, reached in 0.43 s both.

## Camera

Fixed look input, pitch/yaw/roll and reticle direction logged every frame to `Logs/Combat/Rig/View_*.csv` in the Unity copy: turn-away cast, sprint turn (120 deg/s), heavy hit (40 damage, thrown 3.45 m), execution (SwordFinisher on a Scavenger). In all four the camera moved by 0.0000 degrees other than the commanded yaw, and the eye moved 0.00 mm in the body's frame, while the shoulders turned by up to 41 degrees.

## Not done, or only measured

- A free main hand beside an occupied off hand (for example a conduit carried in the left hand only) still uses the old pose. That needs equipment's resolver.
- Crouching or sliding with a free off hand: the arm follows the armed low clips (fingers relaxed).
- The thumb's middle joint still turns 42-45 degrees off its own hinge in the grip shapes. The brief says to keep the thumb base; this was left alone.
- Attack clips were measured, not changed: light against heavy and dagger against hammer already differ in wind-up time, pelvis sink and hip turn (see the `energy` lines).
- Schools do not yet have their own body gestures; the cast drive is one profile for all.
- Network play is unverified (multiplayer on hold).

## Corrective pass (branch sp/rig2)

Trial: `RigCheck.Run` now ends with the stage `RigCheck.More` (`Assets/Editor/RigCheckMore.cs`). Captures of this pass are in
`Art/Super/Rig/corrective`; the first pass's before captures are committed as `Art/Super/Rig/baseline` (a folder named
`before` is ignored by `.gitignore`).

### Thumb
- Fist: the thumb base is the original one again (78.3 / -6.6 / 4.1); only the middle joint and the hinged tip were
  searched (`hand_wall.py thumbtip` with `TIP_BASE_FIXED=1`): no finger wall crossed, pad 6.1 mm from the fingers.
- Weapon grip: the middle joint is a hinge as well (`mid=` in `fist_pose.py`, axis `MID_HINGE` measured the same way as
  the tip's). It was turned 45 degrees off its hinge; it is 0 now, closed 11 degrees, the tip 40 (was 64), and the thumb
  lies 18 mm from the fingers (33 before). With the base held where it was the thumb stands 49-55 mm off the fingers, so
  the grip's base rolls 11 degrees and swings 7: that change is needed, the fist's was not.
- One metric: with these shapes QA's palm-side measure (`SuperCheck.Hands`) passes its six weapon-grip rows unchanged, and
  `RigCheck` reports the hinge measure for the tip and the middle joint. `SuperCheck` was not edited.

### Free hands
- The hand contract decides (`CastingContext.HandsOf`): off hand free when `offEmpty` beside a main-hand weapon; main
  hand free when `mainEmpty` beside an off-hand weapon that is the active one. Today an item carried only in the off hand
  leaves the body bare-handed (no active weapon), so the main hand is the relaxed bare hand: measured, 50 closed.
- Crouch and slide: the empty arm takes the bare-handed low clips and the relaxed fingers.
- The empty arm joins a strike (travels 0.52 m in a heavy sword blow) and a jump and landing (0.16 m against the body).

### Lean
- Every number is a field of `RigTuning` (`Assets/Resources/Loadout/RigTuning.asset`, edited in the Inspector): the
  speed curve, backward and sideways lean, turn, change of pace, slope, load, dead zone, limits, springs, the shares of
  pelvis, spine and chest, and the scales under a strike, a guard, a reaction, the air, a landing, a crouch and a cast.
- Sprint with a one-handed weapon: 16.6 degrees (19.0), chest line 22.1 (27.6). Slope: 7.4 degrees up a 12 degree rise
  against 4.9 on the flat at a walk. Jump at a run: 9.3 on the ground, 7.8 in the air, no snap (202 deg/s at most).

### Casting and combat body
- `DungeonGait.CastBody.For(ability)` picks the body: Summoning, Defence, Healing, Fire (Pyromancy), Lightning (Storm),
  Ice (Cryomancy), Arcane, Divine, Dark (Necromancy, Shadow), Earth (Gravity), Utility. Wind has no school and no spell:
  not applicable. A Toggle is half the gather and quicker; a Hold keeps the gather down and works while it is
  sustained; a Charge deepens with `AbilityCaster.Charge`.
- Strikes: the stance sinks while loading and pitches through, scaled by light, heavy or execution
  (`Attack.context==AttackContext.Execution`) and by weapon weight; a held charge sinks further as it fills (2.6 to 4.8 cm);
  a deflection (`CombatController.Deflections`) turns the chest 10 degrees with the weapon and braces.

### Injury
- Limp from `InjuryState.Limp` on `InjuryPosture.Side`: the hurt foot is planted 42 % of the stride (49 % healthy) and the
  pelvis rides 1.7 cm lower over it. Carriage: sword lowered when travelling (9 cm), dagger and grimoire drawn in, two-handed
  weapons carried lower with a sunk stance, shield drooped at rest, staff planted with the hurt leg.
- Blows (`HitReaction.LastLocal`, `Intensity`): the pelvis gives 4 cm away from the source and sinks 2-3 cm; a blow to
  one side turns the hips 4 degrees that way. The camera does not move in any of it (0.0000 degrees, 0.00 mm).

## Pass 3 (branch sp/rig3)

Trial stages added to `RigCheck.Run`: the rest of `RigCheck.More`, `RigCheck.Clips`, `RigCheck.Two`. Captures in
`Art/Super/Rig/pass3` (`before` holds the first-person two-handed views before the change).

- Off-hand catalyst beside an empty main hand (R3.10). Cause found: `MeleeContact.Carry` looked its arm bones up from
  the player root and met the first-person view's arms first whenever they were active, so the carry pose never reached
  the body (order dependent: it worked when the first carry happened with the view's arms inactive). The lookup now
  starts at the body's left shoulder. An off-hand staff is held upright in a closed hand (fingers 228, wrist 0.38 m
  above the pelvis, haft 23 degrees from upright), the main hand hangs relaxed (50), a spell casts through it, and the
  bare-handed strikes still play. The bare-handed combo opens with the off hand's jab, so the first blow is a short
  shove of the staff hand (0.25 m); a combo that opens with the free main hand would be a moveset change.
- Support hand: the thumb's middle joint is a hinge as in the weapon grip (42 degrees off its hinge to 0). Over every
  frame of every clip (16856 frames) no thumb tip leaves its hinge or folds back; the middle joint is at most 0.0 off
  in the two-handed and staff book and 23.3 in the finishing strikes (the fist, whose base is kept). Still off their
  hinge and not weapon grips: Carry 55, Pickup 49, Loose 39.
- Casts without effects (R6.15): `School_*` captures hide every effect, light and other body. A held charge deepens
  the stance (Divine Smite 1.7 to 3.1 cm as the charge fills); a charge plants whatever its school.
- Limp: the hurt foot ranges 39.0 cm under the body a stride, the sound foot 52.9 (46.9 both when healthy), matching
  its shorter share of the stride (42 %), from `RigTuning.limpStep`.
- First-person two-handed hold: the weapon hand is carried higher and the second hand closes up along the shaft until
  it is inside the picture (never nearer than a fist), so both hands are seen on a staff, greatstaff or greatsword.

## Pass 4 (branch sp/rig4)

Runs RG80-RG104 in the test copy (muted, hidden), after merging master (equipment pass 4) into the branch.

### Thumb middle joint
- Carry, Pickup and Loose now bend the thumb's middle joint about its hinge (`mid=` rows in `Art/PhaseX/Hands/fist_pose.py`), found with `hand_wall.py thumbtip` (TIP_MID). Degrees off the hinge: Carry 55 to 0, Pickup 49 to 0, Loose 39 to 0. Support and Grip stay 0; the fist base is unchanged (23). `hand_wall.py measure`: 0 walls, both hands. `hand_wall.py` had a search line that never moved the base joint; fixed.
- Clips (17544 frames): thumb tips 0.0 off / 0.0 back everywhere; middle joint at most 23.3 (fist-shaped frames, e.g. BoxParry 0 Right); "Run 0 Left" 48.9 is gone; the two-handed and staff book reads 0.0.

### Off hand busy, main hand empty
- `CombatController.Begin`: with no weapon and an item in the off hand (`OffHandBusy`), the bare-handed combo skips the blows thrown by the off hand (Jab, Hook). Measured: first blow Cross (main hand travels 0.44 m, staff hand 0.24 m), second Uppercut. Asserted in RigCheck (More).

### Charged weapon art
- power_strike read 0.0 in the full run because a stamina art raises no cast gesture, so the body's drive stayed 0 unless an earlier stage had left one. `DungeonGait` now gathers the body for any charged windup without a cast gesture. Measured in the full run: 2.3 cm low under a quarter charge, 4.3 cm at full; asserted.

### Planted feet through standing strikes
- New stage `RigCheck.Feet`: total ground travel of each planted foot through light and heavy strikes for fists, sword, greatsword and two-handed staff (body root travel 0.0 cm in all).
- `DungeonGait` holds a planted foot where it was planted from 10-20% of the strike and gives it back over 72-94%, on a leash (`RigTuning.footHold`, `footLeash`); the foot keeps its own turn. Holding from the first frame made a visible jump at the start of the next strike (58 mm in a frame), so the hold eases in and out.
- Before to after, cm (fastest m/s): Jab 5.9 (0.54) to 2.2 (0.30); Haymaker 5.3 (0.52) to 6.5 (0.34); Sword Cut 5.9 (0.53) to 6.1 (0.47); Sword Cleave 6.6 (0.79) to 5.1 (0.25); Greatsword Sweep 6.1 (0.40) to 7.0 (0.40); Greatsword Cleave 6.2 (0.63) to 4.8 (0.18); StaffJab 5.6 (0.45) to 4.2 (0.30); StaffSweep 11.4 (0.53) to 7.9 (0.46). The worst offender is down by a third and every peak speed is lower; Haymaker, Cut and Sweep totals are not improved (the remainder is the clip's own weight shift before and after the hold). Limit asserted: 10 cm.

### First-person two-handed hold
- Second hand placed clearly in frame: left wrist at viewport (0.35,0.07) staff, (0.37,0.07) greatstaff, (0.49,0.08) greatsword (pass 3: about 0.01 high); weapon hand at 0.38. Proxies 10 cm apart. Captures viewed: `Art/Super/Rig/pass4/Two_Staff_View.png`, `Two_Greatsword_View.png`, `Two_Staff_Run_View.png` (both hands whole on the shaft, forearm entering from the right). The braced-shield view from equipment pass 4 is kept (BraceCheck 22/0).

### Results
RigCheck.Run 222/0; HandWall 70530/0; CastPoseCheck 12/0; ArmsCheck 21/0; InjuryCheck 74/0; GripCheck 66/0; CombatLabCheck 149/0; ExecutionCheck 56/0; BraceCheck 22/0; TorchCheck 9/0; PhaseIIITest.Grips 27/0; SuperCheck.Hands 78 checks, 4 failures (ArmoryIron Katana/Longsword/Rapier/Scimitar "could not be equipped", unchanged, not rig).

### Not done
- AbilityCaster.StageEntered/Ended not adopted in the trial (optional; polling works and the events would not shorten it).
- Foot hold covers standing strikes only; moving strikes, casts and parries are unmeasured.
- Network play unverified (multiplayer on hold).

## Pass 5 (branch sp/rig5): foot contacts (R51B.16)

Runs RG110-RG127.

### Finding: the clips were not the fault, the measure and two ankle anchors were
- The strike sources (`Art/PhaseVII/performance.py`, line 204 on) place each foot by a pivot at the ball: the ball is fixed and the foot turns and rolls over it, so the ankle travels in an arc. Pass 4 measured the ankle and read that arc as slide (Haymaker, Cut and Sweep were never sliding at the ball: 0.9, 1.3 and 2.3 cm with nothing held). The shipped `DungeonCombat.bytes` matches the Phase VII bake in every body bone (largest difference 0.9 degrees, toes), so no clip was re-authored.
- Pass 4's hold pinned the ankle, which dragged the ball (Haymaker 12.8 cm, Cut 10.7, Sweep 13.6 at the ball). `GroundedFeet` did the same outside strikes (about 7 cm through every cast).
- Real slides at the ball before this pass: first Jab from the neutral stance 23.8 cm (55 mm in one frame: the stance changes under the feet), StaffSweep 11.5, frost_nova 28.8 and charged divine_smite 33.7 (81 mm in one frame), other casts about 7, guard with deflection 4.7.

### Fix
- `DungeonGait`: while the body stands (grounded, not low, under 0.3 m/s, not turning faster than 90 degrees a second) the ball of each planted foot is held where it is. When the pose asks for the foot more than `RigTuning.footLeash` (4 cm) away, the foot is lifted (`footStepLift`) and set down there in one step (`footStepTime`), one foot at a time. Applies to strikes, guards, casts and stance changes.
- `GroundedFeet` (narrow claim): the standing anchor is the ball, not the ankle.
- Strikes on the move: the legs were planted in the strike's stance (42 to 94 percent) while the body still travelled. They now keep their stride in proportion to the travel speed (`RigTuning.strideKeep`, `strideFrom`, `strideFull`), for standing-context strikes and the back-pedal and strafe step strikes; the share changes over a fifth of a second. Upper body, timing and arcs unchanged (CombatLabCheck 149/0, ArmsCheck 21/0).

### Measured (ball of the planted foot, cm in all, including 0.6 s after)
- Standing strikes: Jab 23.8 to 1.0; Haymaker 0.9 to 0.8; Cut 1.3 to 0.7; Sword Cleave 0.9 to 0.9; Greatsword Sweep 2.3 to 0.8; Greatsword Cleave 1.4 to 0.9; StaffJab 1.0 to 0.6; StaffSweep 11.5 to 1.8.
- Guard with a deflection 4.7 to 1.3. Casts: meteor 6.9 to 1.1; frost_nova 28.8 to 0.4; consecration 7.2 to 0.5; summon_wraith 6.8 to 0.7; arcane_bolt 7.0 to 0.7; charged divine_smite 33.7 to 1.0.
- Strikes while travelling at 4 m/s, cm a second: Fists forward (Jab) 21 (was 288, walking alone 17); Fists sideways (StepHookR) 134 (was 438, walking alone 60); Fists backward (RetreatJab) 54 (was 356, walking alone 45); Sword forward (Cut) 47 (was 438, walking alone 24); Sword sideways (StepSweepR) 118 (was 545, walking alone 66); Sword backward (RetreatCut) 83 (was 424, walking alone 52); Greatsword forward (Sweep) 38 (was 303, walking alone 20); Greatsword sideways (StepSweepR) 104 (was 398, walking alone 61); Greatsword backward (RetreatCut) 80 (was 266, walking alone 64)
- Captures viewed: `Art/Super/Rig/pass5/Feet_MovingCut_Left.png` (legs in stride under a cut), `Feet_FirstJabStep_Front.png`.

### Results
RigCheck.Run 224/0; HandWall 70530/0; CombatLabCheck 149/0; ArmsCheck 21/0; ExecutionCheck 56/0; GripCheck 66/0; BraceCheck 22/0; CastPoseCheck 12/0; InjuryCheck 91/0; TorchCheck 9/0.

### Open
- The sideways step strikes still slide about 0.4 to 0.7 m/s more than walking alone (the strafe itself measures about 0.6 m/s by this measure). The walk and strafe cycles' own skate is not addressed here.
- Channelled and toggled casts, crouched and airborne strikes, and slopes are not in the foot trial. Stepping while turning slowly on the spot is new behaviour and has only been exercised by the trials, not judged by eye in motion.
- Network play unverified (multiplayer on hold).

## Pass 6 (branch sp/rig6): locomotion foot contact (R51B.16)

Runs RG130-RG149.

### Measured first
- New stage `RigCheck.Stride`: 14 ways of travelling (walk, jog, run, strafe left/right, slow strafe, back-pedal fast and slow, diagonal, three crouch-walks, limp at two speeds), speed of the ball of a planted foot over the ground, with the fixes off and on.
- A frame-by-frame profile showed the stride lengths were right: mid-stance already held at 0.00 m/s. The skate was at the edges of the stance. (a) The old plant used a window of the stride and the ankle's height, so it let go at heel-rise and the ball crept forward at 0.2 to 0.5 m/s until toe-off. (b) In the strafe, back-pedal and diagonal the foot came in and left within millimetres of the floor at 4 to 5 m/s. No cycle was re-baked.

### Fix
- `GroundedFeet`: while travelling the plant is read from the foot itself (ball low and the pose no longer carrying it), held at the ball until the pose lifts it or carries it away, then let go over a few frames with the foot lifted while it catches up. A foot still moving fast is kept clear of the floor (up to 2.6 cm). The ground is read under the ball, and the foot's tilt to the ground keeps the ball on its anchor. `RigTuning.gaitLock` (0 restores the old window).
- `DungeonGait`: the plant stays on under strikes thrown on the move and under standing strikes (it was switched off for every strike, which also made feet pop on slopes); a foot the pose carries fast (the hop inside frost_nova) is not treated as planted; a stepping foot lifts before it travels.

### Results (cm a second, off to on)
- walk 28 to 1; jog 29 to 1; run 42 to 0; strafe left 124 to 0; strafe right 127 to 1; slow strafe 71 to 0; back-pedal 95 to 0; slow back-pedal 54 to 0; diagonal 205 to 0; crouch-walk 38 to 0; sideways 38 to 0; back 37 to 0; limp walk 24 to 0; limp jog 78 to 3.
- Strikes on the move: all nine within 3 cm a second of walking alone (was 269 to 582 with planted legs); the sideways step strikes 0.
- Added to `RigCheck.Feet` (cm in all, off to on): channelled soul_drain 4.5 to 1.3; toggled mage_light 41 to 0.9 (4.5 in one run); crouched LowSweep 1.8 to 0.3; landing from a jump 0.8 to 0.3; strike on a 12 degree slope, Cut 5.2 to 0.4, Cleave 5.3 to 0.6.
- Strips viewed (`Art/Super/Rig/pass6/strip_*.png`, eight frames each): slow turn on the spot (feet stay down and step round, 6 to 13 cm of ball travel counted over 84 degrees, during the steps), strafe, StepSweepR over strafing legs, RetreatCut over back-pedalling legs. Nothing wrong seen in the stills; they are stills, not motion.
- RigCheck.Run 225/0; CombatLabCheck 149/0; ArmsCheck 21/0; ExecutionCheck 56/0; HandWall 70530/0; GripCheck 66/0; BraceCheck 22/0; CastPoseCheck 12/0; InjuryCheck 91/0; TorchCheck 9/0.

### Open
- mage_light: at the change from wind-up to recovery the underlying pose moves both feet about 20 cm for some six frames and back (seen with the fixes off; the stance under the cast changes). The feet now step through it; the cause is in the cast/stance layers, not the feet.
- Walking on a slope is not measured (the measure needs each foot's own ground height); standing on one is.
- The measure counts a ball within 1.2 cm of the floor; the clearance added to a fast foot is what takes it out of that band, so the strips, not the number, are the evidence for the strafe.
- Network play unverified (multiplayer on hold).

## Pass 7 (branch sp/rig7): the feet under a cast

Runs RG150-RG163.

- Two separate causes, neither a blend window nor a stance key at the phase boundary.
- (1) mage_light: the caster's own position moved 20 cm back in one frame as the light appeared (root z 0 to -0.200, controller velocity 12 m/s for that frame). `ConjuredLight.Cast` builds the orb from a sphere primitive and removed its collider with `Destroy`, which only takes effect at the end of the frame; for that frame the collider stood inside the caster's capsule and the controller pushed the caster out of it. The feet then stepped back under the body. Fixed in `ConjuredLight.cs` (narrow): the collider is switched off before it is destroyed. Divine Light shares the code.
- (2) Every cast that uses the "Draw" gesture pose: the pose was layered whole-body, so it pulled the feet to the sword stance and back at each phase change (about 7 cm at the ball with the holds off). In `DungeonGait` a cast's gesture pose is now upper body only. With the holds off: meteor 6.9 to 0.8, frost_nova to 0.6, consecration 7.2 to 0.6, summon_wraith 6.8 to 0.8, arcane_bolt 7.0 to 0.6, charged divine_smite to 1.0.
- `RigCheck.Feet` asserts five toggled mage_light casts under 2 cm each with the foot holds on and with them off, and that the caster's position does not move: worst 1.0 cm held, 1.0 to 1.1 cm with the holds off, 0.0 mm of shove.
- RigCheck.Run 226/0; CastPoseCheck 12/0; CastCheck.Spells 50/0; CombatLabCheck 149/0; ArmsCheck 21/0; ExecutionCheck 56/0; HandWall 70530/0; GripCheck 66/0; BraceCheck 22/0; InjuryCheck 91/0; TorchCheck 9/0.
- Open: 41 other places in `Assets/Scripts` remove a primitive's collider with a deferred `Destroy` (inspection only: a text search, none tested); any that spawn inside the player's capsule can shove the player the same way for a frame. With the foot holds off, the channelled soul_drain still drifts 4.5 to 7.9 cm at the ball near its release (1.1 to 1.3 with the holds on).

## Pass 8 (branch sp/rig8): collider sweep, and the channelled cast

Runs RG170-RG185.

- New `Assets/Scripts/ColliderStrip.cs`: `Strip(GameObject|Component|Collider)` and `StripAll(...)` switch a collider off, then destroy it. Used at 46 places in 31 files (every deferred `Destroy` of a primitive's or a model copy's collider, `ConjuredLight` included). `DestroyImmediate` sites were left: they have no such frame.
- Not swept, files held by other workers: `AbilityAdvanced.cs` (582 falling rock, 715 wraith ally), `ThiefTools.cs` (163 caltrops), `StatusEffects.cs` (398 zone disc) held by sp-ecology; `AlarmBell.cs` (20), `AmbushSigns.cs` (23) held by sp-ambushes.
- `RigCheck.Props` (in `RigCheck.Run`): each prop is built in the side of the player's capsule from inside the game's frame (after the physics step, ahead of every Update). A control sphere built the old way is solid there and moves the player 140 mm; nine swept kinds (ColliderStrip itself, Mage's Light, Divine Light, a spell projectile, dungeon fixture part, world fixture block, trap mechanism part, service prop part, generated module child) leave nothing solid and move the player 0.0 mm. The unswept ones are noted, not asserted: status zone 1 solid collider (0 mm here), ambush sign part 1 (140 mm), caltrops 2 (61 mm).
- Built from the editor's update, between frames, the same control moves the player 0 mm: the fault only shows when the prop is built inside the frame, as play does.
- Channelled soul_drain: the drift was not in the pose. Per-frame trace with the holds off: both balls stay put relative to the caster through wind-up, channel and recovery; about 2.5 s in the Scavenger the trial aimed at had walked up and struck, and the stagger's knock-back moved the caster's whole body 4.6 cm. (Its approach also cut the channel to 0.5 s.) The trial now keeps the target where it stands: 2.25 s sustained, 1.2 cm with the holds off, 1.3 cm held, caster's position 0.0 mm, and both are asserted under 2 cm. No production change was needed.
- RigCheck.Run 229/0; CastCheck.Spells 50/0; CastPoseCheck 12/0; CombatLabCheck 149/0; TrapCheck 49/0; TrapVariantCheck 113/0; AmbushCheck 56/0; SkillsCheck.Library 80/0.
- Open: the six held sites above; props not reached by the trial (boss hazards, camp and guild stations, Hollowdeep dressing, title backdrop, worn gear) are swept by text, not tested one by one; walking on a slope not measured; network play unverified.

## Pass 9 (branch sp/rig9): the open ledger rows

Runs RG200-RG256. Trials: `RigCheck.Hands`, `RigCheck.Lean`, `RigCheck.More`, `RigCheck.Stride`, new `RigCheck.Nine` (`Assets/Editor/RigCheckNine.cs`), all inside `RigCheck.Run`.

### Sprint lean at 30 fps (R51B.43)
- Not a frame-rate fault. The lean the body is given is the same at every rate (18.460 to 18.466 degrees). The trial took its standing line before the body had settled, so whichever rate ran first read 0.9 to 1.5 degrees short (120 fps first gave the same shortfall at 120).
- Trial fixed (4 s settle, 6 s baseline, rates 30, 120, 60, 120, 30): 18.10, 18.47, 18.82, 18.63, 18.19 degrees, spread 0.73 (under 1), arriving in 0.43 s each. No production change.

### Wand hands (R3.20)
- Each hand on the 24 mm Ashwood Wand, standing and running. Right: fingers 166, nearest joint 16.3 mm from the shaft's line, thumb tip 0 off its hinge. Left, before: closed to 228 with 2 joints inside the shaft and the thumb's middle joint 36 off (the torch hold laid over it). After (`DungeonGait.ThinHold`, in `CastArms`): fingers 162, no joint inside, thumb 0 off.

### Schools (R6.15-R6.26, R18.11, R0.6)
- New `CastSchoolArms` (arm gesture per school, two-bone IK at the arm's own lengths) and `ElementalAbilities` (Earth: stone_spear, tremor, boulder; Wind: wind_blade, gale, squall). Library 50 to 56, disciplines 10 to 12.
- Measured from the arm track with effects hidden: Fire sweep 190 degrees; Lightning 0.07 s at 27.2 arm lengths a second; Ice straight (path 1.01x) with no overshoot; Arcane 795 degrees of circle; Divine both hands up and out; Healing hands 18 to 59 cm apart; Earth both hands low and ahead with a 9.8 cm lower stance (5.6 for the rest); Wind 509 degrees of circle after the release; Summoning lowered 0.60 over 0.62 s; Defence forearms crossed and held; Dark and Gravity pass their own lines. The two most alike (Healing and Ice) differ by 0.43 of an arm's length (0.3 asked).
- Press, channel, toggle, charge: a press gathers 0.38 s and lets go; a toggle is the same gesture small (0.72 against 0.92 of an arm's length); a channel holds 1.42 s; a charge holds and deepens 1.45 s.
- Contact sheets, effects hidden: `Art/Super/Rig/pass9/Schools_A.png`, `Schools_B.png`, `Kinds.png` (viewed).
- Both hands on a greatstaff: the cast poses are one-handed and stood the staff upright at the side, its place for the second hand 1.7 to 2 arm lengths from that shoulder (31 to 43 cm off the shaft). The arms now keep the hold they had as the cast began; the second hand stays within 2 cm of its rest line, spacing changes 4.1 cm at most. With both hands on it the school's arm motion is small (5 to 17 cm); the body's cast carries it.

### Walking on a slope (R4.8)
- The measure now takes each foot against the ground under its own ball (`FootMeter` with `ground`). Before: walking up a 12 degree slope a ball went 5 cm under the surface and no planted foot was found; with the planted measure corrected the ball moved 266 cm a second (walk up) and 425 (jog up).
- `GroundedFeet.Uneven`: each foot is carried to its own ground and laid along it, the pelvis lowers for the lower foot (`RigTuning.footGround`). After, six ways (walk and jog up, walk and jog down, across, strafe up): 4 cm a second at worst, a foot down at least 15% of the time. Flat ground unchanged (14 ways, worst 4 cm a second).

### RigCheck.Nine
- R2.11: the pose is finished once a frame (688 frames, 9 actions). In 593 frames with no injured carriage laid over, nothing writes a bone afterwards. Hurt, `InjuryPosture` (order 100) writes Spine, Chest and both Shoulders, and nothing else.
- R2.12: a two-handed grip asked 3.4 to 4.9 arm lengths away (ahead, overhead, to the side): wrists at 0.62 to 0.98 of the arm, no bone longer by more than 0.06 mm, weapon and second hand stay put. A casting hand sent 3 m off stops at 0.985 of the arm.
- R5.6: found, two-handed swings carried the forearm over the middle of the view (greatsword 26%, warhammer 35% of the strike). `FirstPersonViewModel.Aside` moves the arm (both, when joined) out of a cone about the aim (`RigTuning.viewAim`), let go slowly. After: nearest 0.057 of the picture's height in 6 strikes and 7 casts; a weapon crosses the aim for 8% of a strike at most.
- R5.9: per frame, the first-person hand never moves while the body's is still (0 of 895 frames) and makes none of its 60 fast moves where the body's is not moving; in strikes the speeds match best with no shift (weakest 0.72); the blow falls within 0.19 of the hands' travel of one another; what is held is the same in both views every frame.
- R5.12: an execution (dungeon.SwordFinisher) at six moments from the front, the side and between, `Art/Super/Rig/pass9/Execution.png` (viewed; from the front the creature stands between).
- R6.1, nine strikes: wind back 8 to 57 cm or hips 13 to 37 degrees away; balls slide 0.6 cm at most; weight moves 2.8 to 7.8 cm onto the blow and the pelvis sinks 4.3 to 18 cm; hips, shoulders, hand fastest in that order; the hand carries on 27 to 157 cm past its fastest; it returns slower than it struck.
- Found by the same trial and fixed: the pose jumped to the strike's place when an impact hold ended (25 to 29 cm in one frame after a heavy blow), now given back over 0.12 s (`CombatClash.PoseProgress`); a strike that ran its length cut to the stance (2 to 9 cm in the frame it ended), now left through its last pose and settled over its last fifth.

### Open
- With a staff in one hand, the first-person view shows little of a school's gesture: the view's own framing clamps the hand, so most of the sweep is out of the picture. Timing agrees; extent does not.
- The dagger's Cut still slows from 8.5 to 0.9 m/s in three frames at its end (the clip's own return).
- `InjuryPosture` on sp/injury6 adds arm carriage after the pose; the R2.11 trial allows the torso, shoulders, arms and hands to that layer and no fingers.
- Network play unverified (multiplayer on hold).

### Suites on the branch after merging master d8d1cc1 (RG240-RG256)
- RG256 RigCheck.Run: "RIG results 274 checks, 0 failures". RG241 CastPoseCheck 12/0. RG242 CastCheck.Spells 56/0. RG243 CombatLabCheck 149/0. RG254 SkillsCheck.Rules 67/0 (after adding six shards for the Earth and Wind spells). RG255 ArmsCheck 21/0. RG248 GripCheck 66/0. RG249 BraceCheck 22/0. RG250 InjuryCheck 95/0. RG252 HandWall 75682/0.
- Master's RigCheck failure (LEADB7, both hands on a greatstaff) was the trial merged without its fix; the fix is b8f55c0.
- The strike's settle was shortened from its last fifth to its last eighth: at a fifth the warhammer's off hand left the haft by 5.9 cm in the Sweep (4.0 before and after). In the same run (RG240) the blow-from-the-left reading was 0.1 cm (4.4 in RG230 and RG256); its cause was not isolated.
- Not the rig's: RG244 SkillsCheck.Library 80/7 (six spells pay 5 to 8% less mana than listed with a conduit held, from equipment's per-conduit mana price, 854c786; one companion healing line); RG246 ExecutionCheck 56/1 (16 of 19 distinct finishing poses, same on master in LEADB6); RG251 TorchCheck 4/1 (the throne does not generate on day 1, "Unreachable Kista section").
