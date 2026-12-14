# QA art and animation review

Last updated: 2026-12-13 23:20. Game tree as snapshotted at 23:11.

## What this review is and is not

- **Rendered by QA** in batch-mode Unity from the QA mirror (`run QAAnimation.Sheets`, log `Logs/07-Animation.log`). The character prefab the game ships (`Resources/DungeonAnimatedCharacter`) is posed directly from the six pose banks the game reads (`DungeonGait`, `DungeonCombat`, `DungeonRush`, `DungeonContext`, `DungeonEvasion`, `DungeonClash`), with the Wayfarer sword attached the way `MeleeContact` attaches it.
- **This is the authored clip**, before the runtime blends it with locomotion, plants the feet (`GroundedFeet`) or fades it in and out. A fault measured here may be softened or hidden in play; none has been watched in motion or in a running game.
- **Stills, not motion.** Eight frames per clip in two views. Timing and transition quality cannot be judged from stills and are not scored.
- **The hand rework is not in this.** `Art/PhaseIX/Hands/DungeonHands.blend` was still open with unsaved changes at 23:03. This reviews the hands the game has today. Re-run the suite when new hands are exported; it takes about a minute.
- The first two runs of this suite drew every frame in the standing pose because off-screen edit-mode renders do not re-skin the mesh. Fixed by baking the mesh per frame; nothing from those runs was used.

## Evidence

| Path under `Art/QA/Evidence/Anim/` | Contents |
|---|---|
| `metrics.csv` | All 253 clips: hip travel, leg rotation range, foot travel, largest per-frame joint jump, loop closure, lowest sole point, planted-foot slide, fist closure |
| `Sheets/<clip>.png` | 99 contact sheets, one per base clip (aim variants `Down_`, `High_`, `Deep_` are measured but not drawn). Top row from the character's right, bottom row three-quarter front |
| `Anatomy/Turnaround_Bind.png`, `Turnaround_Idle.png`, `UpperBody.png` | Eight-view and four-view turnarounds |
| `Anatomy/Hands.png` | Ten hand shapes, six views each; row key in `anatomy.txt` |
| `anatomy.txt` | Body and finger measurements, hand-shape comparison |
| `Tracks/<clip>.csv` | Raw sole positions per frame for the ten travel cycles; `Tools/stride-check.ps1` analyses them |

Sheets opened and judged by eye: Jab, Cross, Haymaker, SlideKick, AirSmash, Cut, Cleave, Stab, SwordBlock, SwordDodgeL, Walk, Run, LowLeft, plus the anatomy sheets. The other 86 sheets were drawn and measured but not looked at.

## Anatomy

Measured at bind (`anatomy.txt`):

- One skinned mesh, 82,571 vertices, 153,172 triangles, one material.
- 1.67 m tall, head 0.44 m: **3.8 heads tall**. A deliberate chibi proportion, consistent from every side.
- Upper arm 0.17 m against forearm 0.24 m; thigh 0.29 m against shin 0.34 m. Upper segments are shorter than lower ones in both limbs.
- Hand 195 mm wrist to middle fingertip, 11.7% of height (adult reference about 10.8%), knuckle row 143 mm wide. Large hands, which suits a first-person game.
- **Fingers are thick, not thin.** Length to thickness: index 2.3, middle 2.4, ring 2.2, little 2.0, thumb 2.9 (an adult index finger is about 4.5). Segment thickness 28 to 49 mm. There is no risk here of the "thin skeletal fingers" the brief forbids; the fingers are short stubs with rounded tips and visible gaps between them.
- Left and right hands match to the millimetre.

Seen in the turnarounds:

- **The body is a blank mannequin.** Sphere head with no face, no neck taper, no hair, no clothing, no surface colour. Every capture in the project shows the same. This is the largest gap between the current game and a production-ready one, and it is outside what an animation pass can fix.
- Silhouette is clean and reads from all eight directions. Feet have modelled toes.
- **Upper-back bulge when an arm reaches forward** (QA-011): a pointed lump appears behind the shoulder in the extension frames of Cross, Haymaker, Cut and Stab (frames 4 to 6 of each sheet, side view).

## Hands

`anatomy.txt` and `Anatomy/Hands.png`:

| Shape | Finger closure (1.00 = open) | Reads as |
|---|---|---|
| Open, Rest | 0.99 | Flat hand, fingers spread |
| Defend, Interact, Parry | 0.97 to 0.91 | Slightly cupped |
| Pickup, Support, Loose | 0.88 to 0.82 | Half curled |
| Carry, Grip | 0.80, 0.79 | Hooked |
| Boxing | 0.76 | Hooked claw; from above it passes for a fist, from the front and side the fingers are separate and do not reach the palm |

- **No shape is a closed fist** (QA-009). The tightest, Boxing, brings the last finger joint only 24% closer to the wrist than an open hand. A closed fist would be near 0.5.
- **Every boxing strike holds that one shape for its whole length**, in both hands, in all 25 boxing moves and their aim variants: closure is 0.76 at the first frame, at impact and at the last. Nothing tightens on impact or opens on recovery.
- **Sword grip:** right hand 0.79, left 0.83, also constant through every one of the 26 sword moves. In `Hands.png` rows 8 and 9 the hilt sits in the palm and the thumb wraps, but the fingers hook around the hilt with daylight between them and the index fingertip stands off the grip. It reads as holding, not gripping.
- This matches the earlier note from `Art/PhaseVII/Review/Jab.png` and is now a number. It is the thing the hand rework should move; the same measurement will show whether it did.

## Animation: measurements across all 253 clips

- **Loops close.** Every idle, guard, block and travel cycle returns to its first frame within 0.7 degrees and 0 cm.
- **Lower bodies are not static.** This corrects the earlier note in this file, which was drawn from two development captures. In the authored clips every strike moves the legs: leg joints rotate 23 to 107 degrees and the hips travel 8 to 34 cm. The least involved are Jab (24 degrees, feet move 5 cm) and RetreatJab (23 degrees). When the player is moving, the runtime deliberately gives the legs back to locomotion (`movingBody`), which is probably what the earlier captures showed.
- **Crouched side-steps travel the wrong way** (QA-008). In `LowLeft` and `LowRight` (and the armed copies) the planted foot moves as if the body were going the opposite way, at every stance threshold tried. `StrafeLeft` and `StrafeRight`, measured the same way, are correct.
- **Feet cover less ground than the body in the slower gaits** (QA-012). Distance per cycle at which a planted foot would stand still, against the distance the game uses: Walk about 0.89 of 1.09 m, Back 1.44 of 1.63, Strafe 1.12 to 1.23 of 1.48, crouch 0.74 of 0.85. Jog (1.96 of 2.10) and Run (2.80 of 2.86) are close. The figure moves with the stance threshold (3 mm quoted; `stride-check.ps1` prints three), and the runtime pins planted feet, so this is a measurement to check in motion, not a confirmed visible slide.
- **First-frame jumps** (QA-013): `BoxRecoil` 96 degrees and `SwordRecoil` 86 degrees at the right forearm between frames 0 and 1; `BoxFeint` 38 and `SwordFeint` 37. The runtime fades these clips in from zero weight, so the jump may never show. `SlideKick` peaks at 42 degrees per frame on the kicking shin, which is a kick being fast.
- **Aerial strikes sink through the standing floor in their own data:** `AirSmash` 17 cm, `AirCleave` 12 cm at the lowest frame. They are played in the air and hand the legs to the landing on touchdown, so this only matters if that hand-over is late. Listed as suspected S-4.
- No clip in the moveset names a pose that is missing from the banks.

## Animation: scores

Scored 1 to 5 against the brief's criteria, from eight-frame stills and the measurements above. Timing and transition quality are not scored (stills cannot show them). A dash means the criterion does not apply to that clip. These are one reviewer's reading of stills and should be treated as a ranking, not as measurements.

| Clip | Natural | Expressive | Anticipation | Weight | Full body | Silhouette | Follow-through | Recovery | Feet | Joints | Hands | Grip | Readable | Mean |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Cleave (heavy) | 4 | 4 | 4 | 4 | 4 | 4 | 4 | 3 | 4 | 3 | 2 | 2 | 5 | 3.6 |
| SwordDodgeL | 3 | 3 | 3 | 4 | 4 | 4 | 3 | 3 | 3 | 3 | 2 | 2 | 4 | 3.2 |
| SlideKick | 3 | 3 | 3 | 3 | 4 | 4 | 3 | 3 | 3 | 3 | 2 | - | 4 | 3.2 |
| Haymaker | 3 | 3 | 4 | 3 | 3 | 4 | 3 | 3 | 4 | 2 | 2 | - | 4 | 3.2 |
| AirSmash | 3 | 4 | 4 | 3 | 4 | 4 | 3 | 3 | 2 | 3 | 2 | - | 4 | 3.3 |
| Cut | 3 | 3 | 4 | 3 | 3 | 4 | 3 | 3 | 4 | 2 | 2 | 2 | 4 | 3.1 |
| Stab | 3 | 3 | 3 | 3 | 3 | 4 | 3 | 3 | 4 | 2 | 2 | 2 | 4 | 3.0 |
| Cross | 3 | 3 | 3 | 3 | 3 | 3 | 3 | 3 | 4 | 2 | 2 | - | 4 | 3.0 |
| SwordBlock | 3 | 2 | - | 3 | 2 | 4 | - | - | 4 | 3 | 2 | 2 | 4 | 2.9 |
| Walk | 3 | 2 | - | 3 | 3 | 3 | - | - | 2 | 3 | 2 | - | 4 | 2.8 |
| Jab | 3 | 2 | 2 | 2 | 2 | 3 | 2 | 3 | 4 | 3 | 2 | - | 4 | 2.7 |
| Run | 2 | 2 | - | 3 | 2 | 2 | - | - | 4 | 3 | 2 | - | 3 | 2.6 |
| LowLeft | 2 | 2 | - | 3 | 3 | 3 | - | - | 1 | 3 | 2 | - | 3 | 2.4 |

Not scored: the other 86 base clips, anything in motion, every creature and the sovereign.

## Weakest first, by how often players see them

1. **Run** (QA-010). Both arms are held out in front of the chest for the whole cycle with the fingers splayed; neither arm swings back past the hip. The legs are fine and the stride matches travel within 2%. It is the default way to move and it reads as reaching, not running.
2. **Hands in every strike and every grip** (QA-009). One half-closed shape per weapon, never changing. Seen in first person on every attack.
3. **Walk.** Reads as a walk, but the feet cover about a fifth less ground than the body and the fingers are splayed.
4. **Jab.** The most-used strike has the least body in it: almost no step, little hip turn, a short push of the arm.
5. **Crouched side-steps** (QA-008). Wrong direction of travel in the data.
6. **Shoulder deformation** (QA-011) on every forward reach.

Best of what was looked at: Cleave. Clear wind-up overhead, a committed drop of the whole body, a low finish. It is the model for what the lighter strikes lack.

## Not reviewed

- Motion: no clip was watched playing, in the editor or in the game.
- First-person view: nothing here was drawn from the player camera.
- Creatures (Hound, Brute, Scavenger), the sovereign, loot and environment art.
- The eleven Humanoid interaction clips under `Assets/CharacterValidation/Animations` (pickup, carve, door, rest, death, revive and others), which go through the Animator and not the pose banks.
- Sheath position, off-hand items (torch, lantern, glowstone).
- No before-and-after images exist because QA has changed no art.

## After the fix round (2026-12-13 23:45)

Re-measured with `QAAnimation.Sheets` on the main tree (suite 19). Looked at again by eye: `Anatomy/Hands.png`, `Sheets/Run.png`, `Sheets/Jab.png`, and the Blender shoulder renders in `Art/QA/Work/Shoulder/`. Nothing was watched in motion.

| Item | Before | After |
|---|---|---|
| Fist closure (1 = open) | 0.76 | 0.65; knuckles read as closed from the front |
| Sword grip / support hand | 0.79 / 0.83 | 0.69 / 0.71; fingers lie round the hilt |
| Run arm swing, hand travel about the shoulder | -11 to +29 cm (both arms ahead) | -22 to +22 cm (one arm behind the body each stride) |
| Run and jog leg reach | ankle target up to 3.7 cm beyond a straight leg | reached in every sample |
| BoxRecoil / SwordRecoil largest one-sample step | 96.0 / 86.1 degrees | 13.0 / 11.3 |
| BoxFeint / SwordFeint | 38.5 / 36.6 | 7.7 / 8.4 |
| Back of the shoulder on a forward raise | two crease lines and a ridge | smooth |

Scores would move for hand quality, equipment gripping and joint articulation on every strike, and for the run. They are not re-issued here because the scored criteria include movement and nothing has been seen moving.

Still true and not addressed: the body is an untextured mannequin with no face or clothing; fingers are short and thick, which limits how good a fist can look; the earlier foot-travel finding (QA-012) was a measurement error and is withdrawn.
