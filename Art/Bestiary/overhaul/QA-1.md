# First quality review of the 19 creatures

By the independent reviewer (Agent 7). Judged from the six review sheets of each creature, from film strips of walk, run, two blows, a heavy hit, the posture break and death, and from pictures of my own. Mine are in `/tmp/qa/` and will be lost with the machine. The makers' notes were read after the pictures.

**Outcome: none is approved.** The work is a real rebuild, and most creatures are far better than before. The best stand near 80, the weakest near 64. Seven have a critical failure that blocks them whatever the total.


## The marks

| Creature | Anatomy 15 | Silhouette 15 | Forms 10 | Material 15 | Craft 10 | Story 10 | Rig, motion 10 | First person 10 | Optim. 5* | Total | Result | Critical |
|---|--:|--:|--:|--:|--:|--:|--:|--:|--:|--:|---|---|
| Hollow Hound | 11 | 10 | 7 | 8 | 6 | 5 | 8 | 5 | 4 | **64** | fail | attack tells cannot be read |
| Alpha Hound | 11 | 13 | 7 | 8 | 6 | 6 | 8 | 7 | 3 | **69** | fail |  |
| Shadow Hound | 10 | 13 | 7 | 7 | 6 | 6 | 8 | 7 | 4 | **68** | fail |  |
| Burrower | 12 | 12 | 8 | 9 | 6 | 6 | 5 | 7 | 4 | **69** | fail | nose feelers stretch with the jaw |
| Gloom Bat | 9 | 12 | 7 | 8 | 6 | 5 | 7 | 6 | 4 | **64** | fail | wing skin parts from the arm |
| Dungeon Scavenger | 11 | 12 | 7 | 8 | 6 | 9 | 8 | 8 | 4 | **73** | fail |  |
| Armored Scavenger | 11 | 13 | 8 | 11 | 7 | 8 | 8 | 8 | 4 | **78** | fail |  |
| Trickster Scavenger | 10 | 13 | 7 | 9 | 6 | 9 | 8 | 8 | 4 | **74** | fail |  |
| Crypt Skeleton | 10 | 11 | 7 | 10 | 6 | 8 | 7 | 8 | 4 | **71** | fail |  |
| Grave Knight | 12 | 11 | 8 | 10 | 6 | 7 | 8 | 6 | 4 | **72** | fail |  |
| Grave Brute | 10 | 12 | 7 | 10 | 7 | 8 | 8 | 7 | 4 | **73** | fail |  |
| Ancient Brute | 10 | 14 | 7 | 10 | 7 | 9 | 8 | 8 | 4 | **77** | fail |  |
| Cursed Brute | 8 | 13 | 7 | 9 | 6 | 8 | 7 | 4 | 4 | **66** | fail | head cannot be found |
| Crystalback | 12 | 14 | 9 | 10 | 7 | 7 | 8 | 7 | 4 | **78** | fail |  |
| Foundry Sentinel | 12 | 13 | 8 | 9 | 7 | 9 | 8 | 9 | 4 | **79** | fail |  |
| Grave Spider | 14 | 13 | 9 | 11 | 7 | 5 | 6 | 4 | 4 | **73** | fail | posture break cannot be read |
| Broodmother | 13 | 14 | 9 | 11 | 7 | 9 | 6 | 5 | 4 | **78** | fail | posture break and Lash cannot be read |
| Deepcrawler | 13 | 13 | 8 | 10 | 8 | 6 | 6 | 5 | 4 | **73** | fail | posture break cannot be read |
| Mimic | 11 | 14 | 8 | 10 | 7 | 9 | 7 | 8 | 3 | **77** | fail |  |

Mean 72.4. None reaches 90. *Provisional: triangles and skins only.

## Side by side

All 19 at one scale (`/tmp/qa/x_lineup.jpg`, `x_lineup_dark.jpg`).

- **One world?** Yes. Dry browns, greys and stained iron, light only where something burns. Nothing looks bought in. The price is that too many are the same brown, and that brown is close to the floor's in torchlight.
- **Families.** Hounds: three clear outlines, one shared bald head. Scavengers: three clear outlines, one shared face. Spiders: separated perfectly. Brutes: crystals, arch and slab tell them apart from above the shoulder; below it they are the same block, with the same legs, hands and stance.
- **Visibly weaker than the rest:** the Hollow Hound, the Gloom Bat and the Cursed Brute, then the Shadow and Alpha Hounds (heads and fur). **Visibly stronger:** Foundry Sentinel, Broodmother, Crystalback, Armored Scavenger.

## Faults that several share

1. **Posture break not shown** (Spider, Broodmother, Deepcrawler critical; Mimic, Bat, Cursed weak). The walkers take one small sway from `Stunned` in `beasts/walker.py`. One repair there helps most of them. The two-legged ones and the hounds do it well.
2. **Too little contrast from the player's eye** (Hounds, Spider, Broodmother, Deepcrawler, Burrower, Bat, Knight, Cursed). Brown on brown, and the head is seldom the lightest part, though `OVERHAUL.md` asks for it. In the Spider and Broodmother the light spot is on the back.
3. **Weak announcement seen from the front** (Hollow Hound, Broodmother's Lash, Mimic's Lash, Crystalback, Alpha). The windups move toward and away from the player, where they cannot be seen. They must change the outline sideways or upward.
4. **Hair cards** read as feathers, combs, crumbs or shingles (Hounds, Burrower, Bat, both Spiders), with stray pieces and bald smooth heads.
5. **Cloth**: weave several times too coarse, hems in stair steps, folds like pipes (Scavengers, Skeleton, Knight).
6. **Brute stones**: one soft rounding, open joints, pebble fists, one lichen stamp.
7. **One pattern over everything**: rust camouflage (Sentinel), mud net and scribbled veins (Crystalback), pale rims (Deepcrawler), corduroy legs (Hounds), worm lines (Bat).
8. **Crystals are opaque** (Crystalback, Cursed).
9. **Pieces that float or end in the air**: Knight's hem, straps on the Scavenger, mail roll on the Armored, Skeleton's breastplate, silk on the Broodmother.


## One by one

Points are what the repair could win back; some repairs overlap, so they do not simply add up. They are estimates. Causes were looked up in the code only for the walkers' posture break and the Burrower's feelers, and partly for the Knight's hem; every other cause is inferred from the pictures. For the Hollow Hound, the Gloom Bat and most of those now near 70, the listed repairs alone would land at or just under 90; the general finish has to rise with them.


### Hollow Hound: 64, critical failure

**Good.** A true dog now in clay: hock, wrist, elbow, scapula and tucked loin sit right, paws carry it, gaits and hit reactions are believable, no purple paint on the coat.

1. **CRITICAL.** From the player's eye it vanishes and its blows are not announced. At 1.9 m Bite and Lunge look like rest: a brown strip on a brown floor, with only the bone patch on the muzzle to find it by. Swipe, where the head rises and the paw goes out, shows how it can be done. *Seen:* review_5_first, all four; /tmp/qa/x_tells.jpg row 5; hound_blow.jpg. *Cause:* coat has the value of the floor, 0.82 m high, seen end on; the windups move along the line of sight. *Cure:* lighter ash on back and skull, dark legs; in every windup lift the head and drop or spread the forequarters sideways, without changing the blow's times; test in the first-person sheet. *+5*
2. The head is a bald, smooth mask set on a furred body. Fur stops in a hard line behind ear and jaw. *Seen:* review_1_turn three quarters; review_3_close head; review_6 after. *Cause:* no short cards or short painted coat on the skull; the coat's mask ends abruptly. *Cure:* short lie-flat hair painted and carded over cheek, brow and throat, thinning over 10 cm toward the muzzle; stop and lip folds deeper. *+6*
3. Bone on the muzzle and ribs in the flank read as cut-outs. The bone patch is flat, level with the skin, with a jagged map outline. The rib window is a near rectangle with equal bars whose ends are cut square. *Seen:* review_3_close head and material. *Cause:* bone is painted, not sunk; opening cut with one mask. *Cure:* sculpt a rim of dried hide, step the bone 3 to 5 mm down, taper and break the ribs unequally, let torn strips cross. *+4*
4. Fur is stiff pointed tufts, near to feathers, with stair-stepped edges; legs carry an even corduroy stripe. *Seen:* review_6 after; review_3_close material. *Cause:* one card shape, one length; hair normal of constant wavelength. *Cure:* three lengths and narrower tips, clumps of mixed direction; quiet the leg normal. *+4*
5. Tells nothing about where it lived or died. *Seen:* all sheets. *Cause:* not in the notes, not in the pictures. *Cure:* one cause: a kennel collar with Kista's ring, or old chain gall on the neck. *+3*
6. The eye lies loose in its hole with dark gaps round it. *Seen:* review_3_close head. *Cause:* socket larger than ball, no lid contact. *Cure:* close the lids on the ball, wet rim. *+1*

### Alpha Hound: 69

**Good.** Heavy front, hyena slope, broad paws, one snapped and one whole horn growing out of a bone boss: plainly the leader, and never a Hollow Hound with a hat. At its game size it reads well (/tmp/qa/x_alpha_first.jpg).

1. Bald, waxy head with a mild, almost smiling mouth. It is the calmest face of the three and should be the worst. Ears are lost in the mane. *Seen:* review_3_close head; review_1_turn front. *Cause:* no hair on the skull, lip line curved up, no scars on the face. *Cure:* short coat on cheeks and brow, lip raised over the fangs, torn lip, scarred bridge, one ear visible. *+7*
2. The mane is wide flat ribbons with parallel lines; single ones float free, and the shoulder that was modelled is hidden by it. *Seen:* review_3_close head 340,780 and material 1540,68; review_6 after. *Cause:* large cards laid at one angle. *Cure:* narrower tips, mixed widths, more overlap at the root, open the mane over the shoulder blade so blade and scars show. *+5*
3. Ribs are four straight sticks in a rectangular hole before a flat black sheet. *Seen:* review_3_close material. *Cause:* same method as the Hollow Hound. *Cure:* curved ribs of unequal length, wet dark depth behind, ragged rim. *+3*
4. The violet on the hip is an airbrushed bruise. *Seen:* review_6 after 1230,410. *Cause:* paint without form. *Cure:* vessels and swelling under the skin that run from the wound. *+2*
5. Head falls under the horns when close; Bite and Lunge windups differ from rest by little (outline changes 31 and 26 %). *Seen:* review_5_first 0.8 m; /tmp/qa/x_alpha_first.jpg. *Cause:* head carried low in all clips. *Cure:* throw the head up and to the side before both. *+2*
6. 61,542 triangles, 1,500 over budget. The skin collars at the horns look like rolls of clay. *Seen:* review_4_shape; review_3_close head. *Cure:* drop hidden under-mane cards; crease the collars. *+2*

### Shadow Hound: 68

**Good.** The best idea of the three hounds: a dog in front, leaving behind. Closed outline ahead, open plume after, blue kept to eye and chest. Its dark body stands out on a lit floor.

1. The smoke is opaque, crisp-edged shreds. It reads as torn leaves or feathers, the brief's own complaint. Seen level from behind, black spikes stand straight out. *Seen:* review_2_clay rear and three quarters; review_1_turn rear; review_4_shape front. *Cause:* cut-out hair material, wide cards seen edge on. *Cure:* dithered fade and slight emission in Unity; in the model, finer broken tips, fewer flat cards, none perpendicular to the view line from behind. *+7*
2. Same bald mask of a head, with a hard neck line; the pale spot on the muzzle looks like a sticker; clean yellow teeth. *Seen:* review_3_close head. *Cause:* family head without coat. *Cure:* as for the Hollow Hound; dissolve the back of the skull and one ear. *+5*
3. The change from flesh to shadow is abrupt, and the hind legs under it are ordinary legs wrapped in rags. *Seen:* review_1_turn side; review_3_close material. *Cause:* smoke is added over a whole body. *Cure:* eat real holes through thigh and flank so daylight shows; let bone run bare into nothing. *+4*
4. The glow in the chest is a flat lit card with a drawing of lightning on it, behind four sticks. *Seen:* review_3_close material 1780,320. *Cause:* light painted on one plane. *Cure:* two or three nested small shapes at different depth, light falling on the inside of the ribs. *+3*
5. 0.69 m high: the player looks 34 degrees down at 1.5 m. Bite is announced by little. *Seen:* review_5_first. *Cause:* low stance. *Cure:* raise head and plume in windups. *+2*
6. Dead, the body flattens into smoke but the neck bends up and the snout points at the ceiling. *Seen:* /tmp/qa/shadow_move.jpg, Death 0.56 on. *Cause:* family clip on a longer neck. *Cure:* lay neck and head down. *+1*

### Burrower: 69, critical failure

**Good.** The most convincing flesh in the set in clay: one mole-badger mass, true digging arm and spade hand, thick worn claws, soft pink belly, armour that belongs to the skull. Head within easy reach.

1. **CRITICAL.** When the mouth opens, the feelers round the nose are dragged down with the lower jaw into a 20 cm curtain of flesh. It happens in the windup of Bite and Rake, in HeavyHit and in Death. *Seen:* /tmp/qa/x_burrower_mouth.jpg; burrower_blow.jpg, Bite tell; burrower_move.jpg, HeavyHit 0.10. *Cause:* `jawness()` in beasts/burrower.py shares skin by height against the mouth line; the feelers hang below that line in front of it, so their tips belong to `Jaw`. *Cure:* bind everything ahead of the lip (f above about .52) and the feelers to `Skull`; look again at jaw 26 degrees. *+5*
2. Fur is dirty crumbs and short shingles; the hide looks scabbed. *Seen:* review_3_close material; review_1_turn. *Cause:* cards too short, too sparse, one tuft shape. *Cure:* longer brushed-back guard hair in fewer dense areas, bare elsewhere. *+5*
3. The front of the snout is a flat slab like a duck's bill. "A plate over the face" is still half true from the front and side. *Seen:* review_1_turn side; review_3_close head; review_5_first 0.8 m. *Cause:* thin even edge, level top. *Cure:* thicker lip, worn unevenly to one side, nostrils and flesh visible from the front. *+4*
4. Brown on brown, no visible earth, no story of the ruins; frills stand out stiff and regular like fins. *Seen:* review_1_turn; review_5_first red. *Cause:* one hue for hide, dirt, claws. *Cure:* pale dry clay on hands, brow and back, dark damp belly; droop and tear the frills; a scrap of masonry or root caught in the hide. *+4*
5. Head scutes are a cobble pattern of one size, almost absent in clay, where only dark pits show. *Seen:* review_2_clay front and three quarters against review_1_turn. *Cause:* relief lives in the normal map. *Cure:* model the 20 largest scutes, graded in size. *+3*
6. Folded frills push through the shoulder: pink points stand out of the hide. *Seen:* /tmp/qa/x_burrower_mouth.jpg, first picture 95,360. *Cause:* fold angle not tested against the neck. *Cure:* fold them higher, along the nape. *+1*

### Gloom Bat: 64, critical failure

**Good.** Real hand, fingers, thumb, leaf nose, tragus and keeled chest; the skins sag and gather. At flying height the outline is good and Lunge is well announced (/tmp/qa/x_bat_fly.jpg, my picture).

1. **CRITICAL.** The great wing skin is not joined to the arm. When the wing is up a long slit of daylight runs from the armpit past the elbow, on both sides, in every wingbeat. *Seen:* review_2_clay front 260,540, rear, three quarters 1210,1470; review_4_shape front; /tmp/qa/x_bat_arm.jpg, first. *Cause:* the skin is fixed at body, elbow and wrist only, and hangs as the arm rises. *Cure:* root it along the whole upper arm and forearm, with weights shared across the seam. *+6*
2. The face is a wrinkled old man crossed with a boar, waxy, with a bored human amber eye. Not yet a predator. *Seen:* review_3_close head; review_1_turn front. *Cause:* small almond lids, even folds, snout too long. *Cure:* round black wet eye, shorter snout, split lip drawn up, damp nose, down on the cheeks. *+5*
3. Stunned is close to normal flight; Bite is announced weakly; it is all one dark brown. *Seen:* /tmp/qa/bat_move.jpg, x_bat_fly.jpg. *Cure:* let it drop half a metre and flutter on one side; paler face and ears. *+5*
4. The wing and ear "vessels" are short worm squiggles; the wings are opaque in both torches. *Seen:* review_3_close head and red torch. *Cause:* noise lines not branching from the arm. *Cure:* branching vessels from arm to edge, none on the ears; thin-skin light in Unity. *+4*
5. Fur is flat ribbons lying across each other, bald patches between, white square cards on the breast. *Seen:* review_2_clay front 410,700; review_3_close head. *Cause:* cards face on. *Cure:* smaller cards, aligned, darker mat below. *+3*
6. Holes in the wings have square corners. *Seen:* review_1_turn three quarters 1065,1480. *Cause:* cut along mesh cells. *Cure:* round and thicken the rims, stretch them along the pull. *+1*

### Dungeon Scavenger: 73

**Good.** The pack tells the whole story (bedroll, lantern, dead man's hat, broken hilt). Grounded face, long gripping hands. Swing and Overhead are announced as well as anything in the set.

1. Every cloth has a weave several times too coarse. On a body of 1.1 m it makes a burlap doll and it flickers. *Seen:* review_1_turn; review_3_close material; review_6 after. *Cause:* one weave scale for all. *Cure:* a third of the size, fading with distance, different for shirt, sack and wool. *+5*
2. One ear is cut off like a box; a large blank dome of a skull; eyes flat orange discs. *Seen:* review_3_close head. *Cause:* torn ear cut by a plane; smooth cranium. *Cure:* ragged healed notch; sparse hair, veins, scars on the dome; wet eye with lid shadow. *+4*
3. Wasp waist: the jerkin flares from it like a dress form. No belly, no ribs. *Seen:* review_2_clay front and rear. *Cause:* trunk too thin under stiff leather. *Cure:* slack belly, thicker waist, creases where it bends. *+3*
4. Metal is jagged patches of silver and red; the hilt's pommel outshines the face. *Seen:* review_1_turn; /tmp/qa/scavenger_blow.jpg. *Cause:* hard thresholds in the mask. *Cure:* soft rust from seams; dull pommel. *+3*
5. Straps end square in the air on both shoulders and at the chest. *Seen:* review_3_close head and material; review_1_turn front. *Cause:* strips not carried to a seat. *Cure:* take each to a buckle, seam or under the next piece. *+2*
6. Hems and scarf end in stair steps. The club's head is a ball with a nipple. *Seen:* review_1_turn front; review_6 after. *Cause:* mesh-cell cuts. *Cure:* thread cards; root burl with cut shoots. *+2*

### Armored Scavenger: 78

**Good.** The strongest of the family. Quilt, mail, unequal pauldrons, ear slot bound in leather and a riveted patch make a believable salvaged harness, and the metal is the best of the scavengers. Outline clearly heavier.

1. The quilted sleeves are deep lengthwise grooves in skin colour: bark or flayed muscle. *Seen:* review_1_turn; review_3_close material. *Cause:* folds without stitch lines, wrong hue. *Cure:* stitched channels, tufts, torn stuffing; faded linen against ochre skin. *+4*
2. Face is the Scavenger's. Knee and elbow are smooth balls. The mail collar is torn into black triangles. *Seen:* review_3_close head. *Cause:* shared head file. *Cure:* broken nose set differently, jaw under strap; modelled poleyn with wings; finer mail edge. *+4*
3. At rest it stands open with the mace hanging, just as the Scavenger does. The defensive stance exists only in Guard. *Seen:* review_1_turn; /tmp/qa/x_armored_roll.jpg, Guard. *Cause:* the sheets and Idle use the family pose. *Cure:* bring iron shoulder and forearm forward in Idle too. *+2*
4. The mail roll and gauntlet hang 5 cm clear of the back in Guard and hover over it in Death. *Seen:* /tmp/qa/x_armored_roll.jpg, x_armored_helm.jpg. *Cause:* offset, no contact strap. *Cure:* seat it and let it settle on the back. *+2*
5. At the nape the helmet has no edge: iron melts into skin. Pale blotches on helmet and pauldron look like holes in the mask. *Seen:* /tmp/qa/x_armored_helm.jpg; review_1_turn rear. *Cause:* shell closed onto the head. *Cure:* turned rim, shadow gap, cap below it. *+2*
6. Club was asked for with wood grain and wrapping: the haft looks like bamboo, the flanges like petals. *Seen:* review_1_turn. *Cause:* ringed haft. *Cure:* long grain, oil-dark grip, thicker flanges with bent edges. *+2*

### Trickster Scavenger: 74

**Good.** Real asymmetry: one shoe, one bare foot, torn hood tail, long sleeve, hooked marotte, mask and smoke pots. Faded colours are right. The powdered face is the clearest head of the family in torchlight.

1. The cape is a smooth balloon with a breast-like bulge on the right. *Seen:* review_2_clay three quarters; review_3_close torches. *Cause:* sheet over the shoulder without folds. *Cure:* two or three heavy folds from the neck, sag between, thinner hem. *+4*
2. The waist is shredded clutter: cloth, straps and knives cannot be told apart. *Seen:* review_1_turn front. *Cause:* many dark strips within a centimetre. *Cure:* remove half; one belt, clear knives, quiet cloth between. *+4*
3. Weave far too coarse, hems and sleeve in pixel steps. *Seen:* review_1_turn rear 480,1450; review_3_close. *Cause:* as Scavenger. *Cure:* as Scavenger. *+4*
4. Under the chin is a dark hollow ring; no neck can be seen in it. *Seen:* review_3_close head; /tmp/qa/x_trickster_neck.jpg. *Cause:* collar stands off, throat not carried down. *Cure:* close the hood on the throat, or show cords and larynx. *+3*
5. It moves on the Scavenger's timing: nothing in the clips deceives. *Seen:* /tmp/qa/trickster_move.jpg. *Cause:* shared clips. *Cure:* a false start or weight shift in one windup, without changing the blow's times. *+2*
6. Bells are identical and new gold, the brightest thing on it. *Seen:* review_1_turn. *Cause:* one clean brass. *Cure:* dull, dented, one crushed. *+1*

### Crypt Skeleton: 71

**Good.** Good skull with sutures and bound jaw, keys and mark that make it a warden, a real blade with fuller and guard up close. The brightest head of the set, and very clear windups. Nothing rigid bends.

1. The sword hand does not close. In Idle and Guard the four fingers lie almost straight across the grip with no thumb round it. The notes say every finger closes. *Seen:* /tmp/qa/x_skel_hand.jpg; review_1_turn side. *Cause:* fingers curl too little. *Cure:* curl the last two joints and oppose the thumb. *+4*
2. The breastplate's collar stands empty in the air before the ribs; nothing is seen to hold it. The shoulder bone comes through the mail in Guard. *Seen:* review_1_turn front; /tmp/qa/x_skel_hand.jpg, right. *Cause:* plate sized for a living chest, no visible straps. *Cure:* drop it on the ribs, crooked, from one rotten strap; clear the mail. *+4*
3. Ribs kink like bent pipe, and some front ends stop short of the breastbone. The loins are a twisted rope. *Seen:* review_3_close material; review_1_turn front. *Cause:* few points per rib; vertebrae too alike and twisted. *Cure:* smooth curve with twist and flattening; bodies, discs and processes distinct. *+4*
4. At rest it stands with legs together, no threat; body changed little from before. *Seen:* review_1_turn; review_6. *Cure:* weight on one leg, sword half raised. *+4*
5. Cloth is flat boards with straight edges, coarse weave and pixel hems. *Seen:* review_1_turn rear. *Cure:* gathered at the pins, uneven hem. *+3*
6. Eye points are flat hexagons, off centre: it squints. *Seen:* review_3_close head. *Cause:* low disc. *Cure:* small round point deep and centred. *+1*

### Grave Knight: 72

**Good.** A real harness: lames, couters, tassets, fluting, two closed fists on a true two-hand sword, sober iron. Disciplined in every clip.

1. He is a black shape in a black passage. At 2.4 m only brass and eye show; cloak, iron and leather share one value. *Seen:* review_5_first; review_3_close torches. *Cause:* everything near 0.03. *Cure:* bright worn edges on helm, shoulder and sword, paler dusty cloak, dead red larger. *+5*
2. The cloak is seven equal tubes, a corrugated sheet. *Seen:* review_1_turn rear; /tmp/qa/x_knight_cape.jpg. *Cause:* folds from one wave. *Cure:* three or four unequal folds from the brooches, one flat field, a tear. *+4*
3. The helm is a toy: a brass bow like a stuck-on nose, a square box, a pail handle on top. *Seen:* review_3_close head. *Cause:* symbol placed on the shape, not made of it. *Cure:* sharpen the visor into a keel, forge the ring as a broken crest rising out of the comb, less brass. *+4*
4. Scraps of the cloak's and tabard's frayed hem float free in the air behind him in all motion, also with the cloth simulated. *Seen:* review_1_turn side 1180,690; review_4_shape side; /tmp/qa/x_knight_cape.jpg, all three. *Cause:* fringe cards do not touch the hem, or swing on another joint than the cloth they edge. *Cure:* root each card inside the cloth with the cloth's own weights; delete those over holes. *+3*
5. Not imposing: narrow from the front, head bent, shoulders sloping. *Seen:* review_1_turn front; review_4_shape. *Cure:* raise head, widen the left shoulder, plant the feet. *+3*
6. Mark and engraving cannot be found at play distance; mail is a knitted rib. *Seen:* review_1_turn; review_3_close material. *Cure:* one large worn mark on the tabard. *+2*

### Grave Brute: 73

**Good.** A new creature of cut boulders, no bodybuilder left. Coffin lid, cross and shrouded belt give it a churchyard. Falls apart into rubble when it dies. The stones stay rigid.

1. The stones do not bear on each other. Dark gaps open at shoulder, wrist, thigh and ankle; it is a stack held by nothing. *Seen:* review_1_turn front and rear; review_4_shape front; /tmp/qa/brute_blow.jpg. *Cause:* stones placed side by side with a hidden core. *Cure:* cut mating faces, wedge small stones and packed earth or root in the joints, let the big ones overlap. *+5*
2. Every stone has the same soft round edge: loaves, not slate. No fresh break, no bedding. *Seen:* review_2_clay. *Cause:* one rounding for all sizes. *Cure:* split faces along one bedding direction, sharp chips on struck edges, rounding only where it rubs. *+5*
3. Face is a slightly comic stack of blocks with pin eyes; a small cone is stuck on the horn tip. *Seen:* review_3_close head 870,400. *Cure:* one skull stone split by mouth and sockets; restore the horn end. *+4*
4. Lichen is one flower-shaped stamp, repeated at one size over arms and shoulder. *Seen:* review_1_turn; review_5_first blue. *Cause:* stamp. *Cure:* three sizes, merged crusts, only on upward faces. *+3*
5. Fists and feet are rows of equal pebbles; at 1.9 m the arms cross into one heap. *Seen:* /tmp/qa/brute_blow.jpg. *Cause:* equal finger stones. *Cure:* fewer, unequal finger blocks; paler forearms than trunk. *+3*
6. Belt is a clean orange hoop off the body; loincloth cut in zigzags. *Seen:* review_1_turn. *Cure:* sag, dirt, torn threads. *+2*

### Ancient Brute: 77

**Good.** The best story of the Brutes: column arm, capital shoulder, relief slab, coursed back, wall crown, moss where water stays. The arch gives it an outline no other has, and it reads best of the three from the player's eye.

1. Built like toy blocks: the same soft edges as the Grave Brute, boxes on boxes, open joints. In Crush the chest slab tips away from the belly over a black gap. *Seen:* review_2_clay; /tmp/qa/x_ancient_arch.jpg. *Cause:* shared rounding; slab rigid on one bone. *Cure:* crisp masonry arrises against rounded boulders, mortar and roots in the joints, a hidden course behind the slab. *+7*
2. The face is an old man with a moustache. *Seen:* review_3_close head; /tmp/qa/x_ancient_arch.jpg. *Cause:* nose block over a bar between two cheeks. *Cure:* one eroded mask or a blank lintel with deep sockets; drop the bar. *+4*
3. The arch is thin and stands on top as a handle. *Seen:* review_1_turn front. *Cause:* two small feet on the frieze. *Cure:* sink its feet into the shoulders, break it on one side, let the masonry run on down the back. *+3*
4. Belt too bright, orange and turquoise in even spots; lichen stamp repeated. *Seen:* review_1_turn; review_3_close material. *Cure:* darker bronze, green only in runs. *+3*
5. Roots are thin hairs hung on the back. *Seen:* review_1_turn rear. *Cure:* a few as thick as a wrist, gripping stones. *+2*
6. Hands are the family's pebbles. *Seen:* /tmp/qa/ancient_blow.jpg. *Cure:* as Grave Brute. *+2*

### Cursed Brute: 66, critical failure

**Good.** The boldest change of the set: one arm swollen to the floor, shoulder burst, one horn, violet only in the depth. It could never be taken for a recoloured Grave Brute.

1. **CRITICAL.** The head cannot be found. It is made of the same grey blocks as the chest, without eyes, off centre, and at 1.9 m in all four blow pictures one searches for it. The arms cross into the same heap, so it is not clear which strikes. *Seen:* review_5_first; review_3_close head; /tmp/qa/cursed_blow.jpg. *Cause:* head equals body in value and size of stone; eye burst, no light. *Cure:* paler skull stone and horn as on the Grave Brute, one living eye, clear space round the head, dark swollen arm against a pale small one. *+6*
2. It does not hold together: the small arm's hand is five loose pebbles, daylight in thigh and foot, legs of stacked bricks. *Seen:* review_2_clay side and three quarters. *Cause:* as the family, worse. *Cure:* as Grave Brute; let crystal crust be the mortar on the left side. *+7*
3. Crystals look like cloudy lilac plastic. Small hexagon stubs sit on flat faces instead of rising from cracks. *Seen:* review_3_close material; review_1_turn front 660,370. *Cause:* opaque skin, scattered small ones. *Cure:* clear tip and dark root in value, internal planes, stubs only along breaks. *+5*
4. Straight white scratches on the stones; all stone one grey, no darkened, crushed zone to be seen at play distance. *Seen:* review_1_turn side; /tmp/qa/x_cursed_top.jpg. *Cause:* lime runs too thin and straight. *Cure:* broad stains; blacken and craze the stone near the growth. *+3*
5. The swollen arm swings as fast as a sound one; Stunned is a small lean. *Seen:* /tmp/qa/cursed_move.jpg. *Cause:* family clips. *Cure:* drag and late follow-through inside the same times. *+3*

### Crystalback: 78

**Good.** With the Sentinel the best heavy: overlapping plates with growth steps, pillar legs with folds and nails, crystals from a crust in a rift, gills over a lit throat. Skin, slate and crystal are three things. Instantly known by its outline.

1. The crystals are painted green stone: opaque, marbled, milky facets. *Seen:* review_1_turn; review_3_close head. *Cause:* depth painted as cloud. *Cure:* dark clear body, bright edges, few inner planes, light at the root; Unity crystal material. *+4*
2. White veins are thin scribbles of one width on every plate; the hide is one cracked-mud net from nose to tail. *Seen:* review_1_turn side; review_3_close head. *Cause:* two all-over patterns. *Cure:* veins only from bed to bed, thick to thin; folds at joints, calm hide elsewhere. *+4*
3. Head low-key: slit orange eye, closed grin line, no jaw muscle, head brown as the floor. Headbutt and Charge both begin with the same small dip of the horn (outline changes 15 and 21 %). *Seen:* review_3_close head; /tmp/qa/x_tells.jpg row 3. *Cure:* pale bony brow; Headbutt draws the head up and back, Charge paws and drops it. *+4*
4. Plates are soft as dough in clay; shin plates are coins stuck on. *Seen:* review_2_clay; review_1_turn front. *Cause:* high rounding. *Cure:* broken thin rims, shin plates wrapped round the leg. *+2*
5. The weak throat cannot be seen from the front. *Seen:* review_5_first. *Cause:* it lies under the chin. *Cure:* bring the gill light round to the front of the neck. *+2*
6. Story: a beast, not yet one of Kista. *Cure:* a snapped bolt, broken mine shackle or masonry in the plates. *+2*

### Foundry Sentinel: 79

**Good.** The highest total of the round. A furnace on legs with parts one can follow: trussed arm, sliding rams, slewing ring, barred hearth, flue box. Eyes and grate find it in any light and the weak points glow. In Stunned the fires go out, which reads.

1. Rust, soot and iron are one even camouflage pattern on every plate; cast, forged and rolled iron cannot be told apart at 2 m. *Seen:* review_1_turn; review_3_close head. *Cause:* one noise mask over all metals. *Cure:* rust below rivets and seams, soot above openings, bright forged rods against black cast. *+6*
2. Plates and door are wavy like wax. *Seen:* review_3_close head (door, collar). *Cause:* sculpted surface noise at low frequency. *Cure:* true planes and circles; damage as few clear dents. *+3*
3. Still near a steampunk robot: kettle head, gauge, funnel stacks. *Seen:* review_1_turn; review_6. *Cure:* sink the head into the yoke, square masonry-like flues, gauge smaller and dead. *+3*
4. Fists hang to the ground on thin wrists and are plain boxes; feet are thin slabs. *Seen:* review_4_shape front; review_1_turn. *Cure:* thicker wrist sleeve, bevelled palm, deeper foot casting. *+3*
5. Piston lands with the fist low across the belly, not straight out; 89,906 triangles of 90,000. *Seen:* /tmp/qa/sentinel_blow.jpg, Piston lands. *Cure:* aim the fist at the chest of a man. *+2*
6. Shoulder guards are open folded sheets: from below one sees nothing carries them. *Seen:* /tmp/qa/sentinel_blow.jpg, ArmSweep. *Cause:* hinge not visible. *Cure:* bracket and hinge in view. *+1*

### Grave Spider: 73, critical failure

**Good.** Anatomically the best of all 19: eight coxae under the shield, four different legs, hinged chelicerae and fangs, wolf-spider eyes with depth, hard shell against pale joint skin.

1. **CRITICAL.** A broken posture cannot be seen: Stunned is the resting stance with the fangs a little open (vertices move 1.6 % of its size). *Seen:* /tmp/qa/x_stun_all.jpg row 1; spider_move.jpg. *Cause:* `Stunned` in beasts/walker.py is one small sway for all walkers. *Cure:* legs splay and slip, body drops to the floor, one side gives way, abdomen up. *+5*
2. From the player's eye it is a brown sketch on a brown floor, 35 degrees down at 1.5 m, 51 at 0.8 m. The brightest thing is the pattern on its rump, not its head. Bite is announced by a shift one can miss. Close to critical. *Seen:* review_5_first; /tmp/qa/x_tells.jpg row 1; spider_blow.jpg. *Cause:* head never lifted; light pattern on the abdomen. *Cure:* pale band over eyes and chelicerae, darker rump, front rears up with both forelegs high in Bite and Lash. *+6*
3. No trace of graves or prey. *Seen:* all. *Cure:* silk on the feet, grave dust, a ring or finger bone caught in the hair. *+4*
4. Hair on legs is flat combs with stray pixels; the abdomen is thatch. *Seen:* review_3_close; review_1_turn front. *Cause:* few wide cards. *Cure:* thinner cards near joints, painted down between. *+3*
5. Joint edges are a sawtooth collar. *Seen:* review_3_close head 850,810. *Cause:* mask cut. *Cure:* soft lip. *+1*

### Broodmother: 78, critical failure

**Good.** The strongest design of the set: raised forelegs, hanging belly with plates pushed apart, eggs under the skin, torn sac with young, a wrapped corpse. Shares anatomy with the Spider and nothing else.

1. **CRITICAL.** A broken posture cannot be seen: Stunned keeps the raised forelegs of her guard (outline changes 11 %). Lash, too, is announced by nothing (14 %); from the front the two pictures are the same. *Seen:* /tmp/qa/x_stun_all.jpg row 2; x_tells.jpg row 2. *Cause:* the walkers' small sway on top of the guard; Lash windup starts from a pose that already looks like one. *Cure:* Stunned: forelegs fall, belly on the ground, head down. Lash: draw back and lift the belly first. *+6*
2. The face is lost: small, black, under the knees. The skull on her back is what the eye goes to. *Seen:* review_5_first; review_3_close torches. *Cause:* no light value on the head. *Cure:* ochre chelicerae and eye rims, dirtier skull. *+4*
3. Silk scraps are hard grey cut-outs, some floating off the belly; the sacs carry a clean net; eggs are polka dots. *Seen:* review_3_close material 1800,800; review_1_turn side. *Cause:* card alpha, regular weave. *Cure:* stretch threads between sac, plate and leg; irregular mat; eggs clustered and half hidden. *+4*
4. Hair is orange combs stuck on; from afar orange crumbs. *Seen:* review_3_close head; review_1_turn. *Cause:* as Spider. *Cure:* as Spider, darker. *+3*
5. Feet slide: by the notes they pass at 1.25 m/s in Walk and 2.71 in Run while she moves at 3.4. I did not measure it. *Seen:* overhaul/broodmother.md. *Cause:* stride too short for the speed. *Cure:* longer stride, or match the clip rate. *+2*

### Deepcrawler: 73, critical failure

**Good.** A real centipede: segments, notched overlapping plates, one leg pair to each, killing claws hinged twice, slate that the shell has grown round (the best integration in the set). A superb death.

1. **CRITICAL.** A broken posture cannot be seen: Stunned is the walk of an unhurt animal standing still (vertices move 2.2 %). *Seen:* /tmp/qa/x_stun_all.jpg row 3; deepcrawler_move.jpg. *Cause:* as Spider. *Cure:* front third falls on its side, legs ripple out of time, belly shows. *+4*
2. It lies flat and straight, head the lowest point; the player looks 21 to 40 degrees down on a brown animal on a brown floor and never sees its eyes. *Seen:* review_1_turn side; review_5_first; review_3_close torches. *Cause:* rest pose level. *Cure:* carry the first four segments raised in an S; pale head shield edge and mouth parts. *+7*
3. No sign of the place beyond slate; feet slide by the notes (4.0 against 5.0 m/s). *Seen:* overhaul/deepcrawler.md. *Cure:* mortar dust, scars from narrow gaps; stride. *+4*
4. The legs are one comb: same pitch, almost the same length and angle. The variation in the notes does not show. *Seen:* review_1_turn side and three quarters; review_4_shape. *Cause:* differences too small. *Cure:* front pairs half as long and forward, middle spread, last trailing; one stump. *+3*
5. All shell plates have the same pale painted rim; from afar the slate is stripes. *Seen:* review_1_turn three quarters. *Cause:* edge mask. *Cure:* wear only where it scrapes. *+3*
6. Stray hair cards hang as dots by the legs. *Seen:* review_3_close head 780,220. *Cause:* cards on thin legs. *Cure:* remove. *+1*

### Mimic: 77

**Good.** Closed, it is an ordinary chest from every side: the disguise is solved (/tmp/qa/x_mimic_dormant.jpg). The gape before Chomp is the best windup of all. Teeth, webs and tongue hold the eye in first person.

1. Open, it is still a chest with legs. The box stays perfectly square, no flesh between or behind the boards of the walls, although the notes say so. *Seen:* review_1_turn; review_2_clay. *Cause:* walls untouched by the change. *Cure:* part and bow the front boards, tendons and wet tissue in the gaps, one band sprung. *+6*
2. The thighs are smooth hoses that go under the bottom; the broken sockets are never seen. All four legs are one leg. *Seen:* review_2_clay front; review_3_close material; /tmp/qa/x_mimic_dormant.jpg, Idle. *Cause:* sockets on the underside. *Cure:* break out at the lower corners, splinters and cords in view; muscle on the thigh; one leg stunted. *+4*
3. Lash, the far blow, is not announced: outline changes 5 % and the tongue only draws in. Stunned merely lowers the lid. *Seen:* /tmp/qa/x_tells.jpg row 4; x_stun_all.jpg row 6. *Cure:* box tips back and swells before Lash; in Stunned lid hangs aside, tongue on the floor, legs give way. *+4*
4. Upper teeth grow straight from iron and wood; the row is even white cones. *Seen:* review_3_close head. *Cause:* no upper gum outside. *Cure:* gum under the lid's rim, uneven worn and missing teeth, brown roots. *+3*
5. Wood grain is one smear on each board; iron is a single blue-black with an oily sheen. *Seen:* review_3_close material. *Cure:* per-board grain and end wear; brown-black iron. *+3*
6. The flesh fingers over the rim are one stencil five times. *Seen:* review_1_turn front. *Cause:* copied shape. *Cure:* three different, one thick and torn. *+2*
7. 67,194 triangles is within budget, but a 4096 skin on something smaller than a man is not. *Seen:* /tmp/qa/strips2.log. *Cure:* 2048, or say why. *+1*

## Where the notes and the pictures disagree

- Skeleton: "Every finger bone closes round the grip." In Idle and Guard they do not.
- Hollow Hound: "Roots are ragged so that no line shows." The line behind the head is the first thing one sees.
- Mimic: flesh "seen between and behind the boards". It is seen only at the rim.
- Burrower: nothing is said of the feelers that stretch with the jaw.
- Bat: the notes mention a "tightly bunched" armpit at the upstroke; what the pictures show is an open slit.
- Deepcrawler: legs "short and steep in front, longest in the middle". The difference can hardly be seen.
- Bat: "vessels from the arm outward". They are short unconnected squiggles.
- Knight: the notes do not mention the loose scraps of hem.

The notes are honest otherwise: several faults above (opaque smoke, opaque crystals, family blows on the Cursed Brute, tangled waist of the Trickster) were named there first.

## What I could not judge

- **Unity**: import, materials, hit areas, distance models, fires, frame rate. The marks for optimization count only triangles and skin sizes. A little over budget: Alpha (61,542 of 60,000), Spider (60,042 of 60,000). At the limit: Sentinel (89,906 of 90,000).
- **Soft light through skin, smoke and crystal**: the pictures cannot show it. Better materials in the game may raise Shadow Hound, Bat, Crystalback and Cursed.
- **The floor in the first-person pictures** is a stand-in. If the game's floors are greyer or lighter, the contrast faults get smaller. The marks and the critical failure of the Hollow Hound partly rest on it and should be looked at again in the game.
- **Stairs, uneven tiles, turning, strafing, executions, looking up from below**: no pictures; not judged. Other blows than the two or three in each strip were compared only by how much the outline changes.
- **Foot sliding and jumps between frames**: stills do not show them. By the makers' own notes feet slide on Broodmother, Deepcrawler and Mimic, and limbs turn 60 to 80 degrees within one frame in some leaps.
- **Black bands and notches** on Brute, Cursed, Knight and Burrower: I counted none. The mesh has no open edge at the dark notch on the Cursed Brute's shoulder, so that is probably the renderer; I am not certain. The welded mesh does have about 4,570 open edges elsewhere, which I did not look into. The dark pits on the Burrower's crown I could not decide.
- **Bat**: its first-person sheet has it lying on the floor and is useless; I judged it from a picture at flying height, 1.35 m. The sheet should be fixed.
- **Alpha and Trickster**: the sheets show them at the base scale, not 1.32 and 0.92. I checked the Alpha at its game size.

