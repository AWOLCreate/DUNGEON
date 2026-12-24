# DUNGEON sound redesign

Why the old sounds read as beeps: Art/PhaseIV/foley.py built every cue from pure sine oscillators,
3 to 5 overtones and a tanh. Measured on the old files: the parry ring (Steel) has 4 spectral peaks,
the sword hit (Slash) 5, and the swings are narrow-band whistles (spectral flatness 0.003 to 0.005).

This folder rebuilds cues as shaped noise and resonances (no samples, no downloads):
- dsp.py: modal synthesis (dozens of inharmonic damped modes), time-varying STFT filters,
  irregular glottal pulse trains, loudness matching to the cue being replaced.
- swords.py: swings (blade-speed whoosh), ClashSteel, Steel, Block, Glance, Armor, Slash, Heavy,
  Fatal, Draw, Sheathe, GreatswordSwing/Heavy.
- hounds.py: the Hound (wolf) voice set through an 18 cm vocal tract model.
- weapons.py: axe, maul, spear, dagger and fist swings, wood and fist clashes, the bow (a plucked-string model).
- creatures.py: Scavenger and Brute voices (vowel formants scaled by body size, rough strained sources), steps from real recordings.
- recorded.py: cues built from real recordings (LICENSES.md). Run it after swords.py.
- world.py: footsteps on grass, gravel, sand, water, metal, bone, glass and hide; the camp, guild and dungeon beds (quiet floors, sparse real-world events, seamless loops).
- matter.py + hollowdeep.py: stone, iron, wood creaks (stick-slip friction), chain, ratchet, crystal, a cast bronze bell, furnace and steam; the Hollowdeep creatures (voices for living ones, materials for constructs), the mine and Kista. Cue lengths and 48 kHz rates are kept.
- Beasts/: every creature's calls, steps and attacks, made from code alone (Python, numpy, scipy, numba; no recordings). kit.py is the engine (vocal folds, throat,
  struck and scraped bodies, air), beasts.py the creatures and their variants, iron.py the Iron Colossus's blows. `python3 Art/Sound/Beasts/make.py [names]` writes them
  into Resonance, replacing older ones in place. Each attack is two sounds, the wind-up (HoundBite) and the blow let go (HoundBiteHit); MonsterSound.cs plays them.
  They replace what hounds.py, creatures.py, hollowdeep.py and recorded.py made for these creatures: running those again would overwrite them.
- Beasts/steps.py: reads off each creature's own movements when its feet and its falls meet the floor, and writes steps.json, by which beasts.py times them. After changing
  movements: steps.py, then make.py.
- Beasts/heard.py: whether the sounds land with the picture in the game, and how loud each is where the player stands. First run BestiaryTrial.Sound in Unity, then
  `python3 Art/Sound/Beasts/heard.py . <its -out folder>`.
- Beasts/make_bosses.py: the Sovereign, the Sea Bishop and the Drowned Cathedral, 173 sounds (sovereign.py, bishop.py, cathedral.py, on deep.py). Every sound stands under a
  description of what happens in it; ACTIONS.md collects them. They replace, take for take and second for second, what king.py and Art/Cathedral/Sound/cues.py made: running
  those again would overwrite them. The music (Art/Cathedral/Sound/music.py) is untouched.
- colossus_machine.py: the Iron Colossus's engine, furnace and jet loops, and his struck and blown sounds.
- ColossusMusic/: the music of his fight (ten files in Creatures/Colossus/Music). CUE_SHEET.md says what plays when; the other scripts are how it was made, on another machine (numpy, scipy, soundfile, pyloudnorm; paths as they were there). fightmix.py measures what can be heard over it in a recorded fight.
- body.py: hurt grunts, jump, land, fall, dodge, guard (Kenney boots, cloth and leather), wood and clay breaking, scrapes, and the interface as wood taps, a plucked string and small bells (D minor, low and warm).
- warm.py: rolls the harsh top end off the beds, stone/gravel/sand/water steps, the step cloth and Kista dust (run after the generators; originals kept in Originals/).
- analyse.py: waveform + spectrogram sheets and measures (centroid, flatness, partial count).
  Review/*.png compare old (odd rows) and new (even rows).

Rebuild: "<Blender>/5.3/python/bin/python.exe" -I Art/Sound/swords.py (and hounds.py).
Nobody has listened to these yet; they are checked by measurement only.
Provenance: all generated here, original signal generation, no third-party audio.
