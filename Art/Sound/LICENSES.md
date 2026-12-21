# Sound sources and licences

Every third-party recording used in the game's cues is listed here. Raw downloads are kept outside
the repository, in C:/Users/Titan/Documents/Dungeon-audio-sources, and are never committed; only the
game cues built from them (trimmed, re-pitched, filtered and layered by Art/Sound/recorded.py) live
under Assets/Resources/Resonance.

## Kenney, RPG Audio (50 files)
- Author: Kenney Vleugels, www.kenney.nl
- Licence: CC0 1.0 (public domain dedication), http://creativecommons.org/publicdomain/zero/1.0/
  Licence text shipped with the pack: "You may use these graphics in personal and commercial
  projects. Credit (Kenney or www.kenney.nl) would be nice but is not mandatory."
- Downloaded 2026-12-16 from the OpenGameArt mirror of the same pack, also marked CC0:
  https://opengameart.org/content/50-rpg-sound-effects (RPGsounds_Kenney.zip, 690,952 bytes).
  Original page: https://kenney.nl/assets/rpg-audio
- Converted from OGG to 44.1 kHz mono WAV with Blender's audaspace (aud module).
- Used in: Surfaces/Wood, Stone, Dirt, Coin; Contact/Door, Latch, Draw, Slash, Heavy, Fatal;
  Mimic/MimicCreak; Foley/Cloth, PackOpen, PackClose; Contact/Equip, Unequip, Drop;
  Contact/Chop (chop), Thud (dropLeather), Pierce (knifeSlice, knifeSlice2), built by impacts.py.
- Credit (optional, given gladly): sounds by Kenney (www.kenney.nl).

## Sonniss, #GameAudioGDC 2026 bundle
- Downloaded 2026-12-16 by the person (their go-ahead in the project thread, "yes download sonnis"), five zips
  (6.9 GB) to C:/Users/Titan/Documents/Sonniss-GDC2026, outside the repository. Contents: 347 WAVs, the licence
  PDF and readmes only. The licence PDF in the bundle was read and matches the terms below.
- Licence read 2026-12-16 at https://sonniss.com/gdc-bundle-license/ (version 2.0, effective
  27 August 2026): royalty-free use in the licensee's own projects, no attribution; may not
  distribute the sounds as sound effects (raw or re-designed), and may not use them to train AI.
  If used: cues built from it stay inside this project, the raw files stay out of the repository.
- Built by Art/Sound/sonniss.py (cut into single events, pitched, filtered, layered, loudness-matched).
  Each cue and the recordings it is cut from (library - file):
  - Hound/HoundAlert, HoundHurt: 344 Audio Dog Vocalisations Vol 1 - "Dog Barks, Multiple, Indoors, Perspective"
  - Hound/HoundStun: 344 Audio Dog Vocalisations Vol 1 - "Dog Shuffle, Grunt, Movement, Lying Down"
  - Hound/HoundDeath: both Dog Vocalisations recordings above
  - Hound/HoundIdle, Lunge: Epic Stock Media Halloween Game - "Creature Werewolf Growl Menacing Monstrous 06"
  - Hound/Bite: the werewolf growl, over 344 Audio Cinematic Fight Vol 1 - "4 x Punch, Body 02"
  - Contact/Slash: 344 Audio Historical Weapons Vol 2 - "Sword Slide Cuts, Metallic, Impact CM4 2", over
    David Dumais Melee Weapons Pack 2 - "SWING IMPACTS Quick Heavy Weapon Swing To Thud Impact Var 01"
  - Contact/Heavy, Contact/Thud: David Dumais Melee Weapons Pack 2 - "SWING IMPACTS ... Var 01" (the impacts)
  - Arms/AxeSwing, AxeHeavy, MaulSwing, MaulHeavy: the same recording (the swings before each impact)
  - Arms/GreatswordSwing, GreatswordHeavy, DaggerSlash, DaggerHeavy: David Dumais Melee Weapons Pack 2 -
    "SWING SCRAPE Swift Melee Weapon Swing With A Long Blade 14"
  - Combat/ClashSteel: David Dumais Melee Weapons Pack 2 - "METAL SWING HIT Weapon Swing To Metallic Body Impact
    And Resonant Tail 01"
  - Combat/ClashWood: 344 Audio Historical Weapons Vol 2 - "Spear And Stick Impact, Wooden MKH 2"
  - Combat/ClashFist: 344 Audio Cinematic Fight Vol 1 - "4 x Punch, Body 02"
  - Brute/BruteAlert: Epic Stock Media Humanoid Creatures Vol 4 - "Designed Orc Male Attack Long Heavy Hit Charged Up 03"
  - Brute/BruteHurt: Epic Stock Media Humanoid Creatures Vol 4 - "Designed Sea Beast Creature Pain Intense Yell Long 04"
  - Brute/BruteDeath: Epic Stock Media Humanoid Creatures Vol 4 - "Construction Kit Male Flutter Death Vocal Stuttered Long 05"
  - Brute/BruteIdle: SoundBits Vox Bestiae Source Elements - "Violent Humanoid Creature Exhale Short 4"
  - Scavenger/ScavengerAlert, ScavengerStun: Epic Stock Media Humanoid Creatures Vol 4 - "Construction Kit Male
    Screeching Breath Inhale Weak Squeal 05" (Alert also the orc attack above)
  - Scavenger/ScavengerIdle: the violent humanoid exhale above; ScavengerHurt: the sea beast pain above;
    ScavengerDeath: the stuttered death vocal above (all pitched up)
  - Crystalback/CrystalbackAlert, Hurt, Death: 344 Audio Dinosaurs Vol 2 - "Large Herbivore Roar 01"
  - Crystalback/CrystalbackIdle, Stun: 344 Audio Dinosaurs Vol 1 - "T Rex"
  - Crystalback/CrystalBreak: Epic Stock Media Elemental Mutation Whooshes and Impacts - "Whoosh Glass Crystal
    Fragments Sharp Shards Dry 05"
  - Burrower/BurrowerAlert: 344 Audio Dinosaurs Vol 1 - "Raptor Flair"; BurrowerHurt: "Hatchling Calling Out";
    BurrowerDeath: the herbivore roar above; BurrowerIdle, Stun: SoundBits Vox Bestiae - "Aquatic Creature Gurgling 2"
  - Deepcrawler/DeepcrawlerAlert, Idle, Hurt, Stun: SoundBits Vox Bestiae - "Insectoid Creature Tremble Attack Long 1";
    DeepcrawlerDeath: SoundBits Vox Bestiae - "Ethereal Entity Grim Pain Long 4"
  - Sentinel/SentinelAlert, Idle: The Noisery Moaning Metal - "Designed Metal Bowed Screech Tonal Reverb 7";
    SentinelHurt, Stun: The Noisery Moaning Metal - "Metal Hit Thud Thump Low Ring Geofon 1"; SentinelDeath: both
  - Beds/Camp: the camp's own generated air, with Ivo Vicic Campfire Bonfire FX - "24 Campfire, Dropping Fresh Pine
    Branches in Fire, Crackling, Sizzling Strong, Close 02" under it
  - Mimic (all but MimicCreak): 344 Audio Haunting Ambiences Vol 3 - "Wooden Hit, Dark, Heavy Hit, Vampire's Prison";
    the werewolf growl, sea beast pain, herbivore roar and aquatic gurgle above; 344 Audio Dinosaurs Vol 2 -
    "Dinosaur Eating Meat 01" (Chomp, Gulp); David Dumais Melee Weapons Pack 2 - "WHIP Snap Crack 05" (Lash);
    344 Audio Haunting Ambiences Vol 3 - "Metal Bangs, Metal Hits, Banging On Doors" (Crash)
  - Colossus/ColossusStep, Hurt, Armor, PlateBreak, Hammer, Alert, Idle, Stir, Stun, Death, Sweep, Charge, Faultline,
    Eruption, DebrisFall, MoltenSplash, FoundryRumble: the metal bangs and wooden hits above; The Noisery Moaning
    Metal - the bowed screech and low ring above, and "Metal Scrape Low Tonal LFE 4"; 344 Audio Extreme Winds Vol 1 -
    "Large Metal Box, Drag, Geofon"; Jake Fielding Interior Wind Rain and Storms - "Interior Thunder Rumble 01";
    the T Rex above; Epic Stock Media Elemental Mutation - "Whoosh Fire Deep Growl Monster Saturated Crisp 03";
    344 Audio Elemental Palette Designed Vol 1 - "Water, Liquid Impact, Bubble, Sci Fi, Hit 04" and
    "Metal, Slow Whoosh, Rattle, Pass By x4 01". (The colossus's other cues are still generated.)
  - Kista/Toll: Ivo Vicic Church Bells - "04 Church Bells, Near Distance, In Church Tower-3 Different Bell 02";
    Kista/Funeral: Ivo Vicic Church Bells - "25 Church Bells, Far Distance, Rural Soundscape Distant, Hills Ridge,
    Spring 02"; Kista/Portcullis: the metal box drag and metal bangs above; Kista/SovereignStep, SovereignPlate:
    the low metal ring and metal bangs above
  - Mine/PickStrike: Epic Stock Media HD Game Materials - "Metal Old File Impact Tap Against Tire Iron Metallic
    Hit 01" over the wooden hits; Mine/Lever: Epic Stock Media HD Lock And Mechanism - "Click Deep Mechanism Latch
    Button Nearfield Thunk 02"; Mine/LiftWinch: the same kit - "Tool Tape Measure Pull Retract Spring Slide Spin
    Long 07"; Mine/CartLoad: the same kit - "Item Spring Wire Impact Flick Top Clatter Light Tap Roll Handling
    Short 01", over the wooden hits; Mine/Groan: the metal scrape above; Mine/Collapse: the thunder and wooden
    hits above; Mine/CartBump: the metal bangs above
  - Contact/Punch, Palm: 344 Audio Cinematic Fight Vol 1 - "4 x Punch, Body 02"; Contact/Trap: the latch and spring
    wire above

## Generated sounds
Everything else in Assets/Resources/Resonance is generated by code in this repository
(Art/PhaseIV, Art/PhaseVIII, Art/PhaseIX, Art/PhaseX and Art/Sound): no third-party audio.

## Heartbeat (sp-injury, section 28): MOSS-SoundEffect takes, synthesized fallback
The spec's order: a free recording first, then the local MOSS-SoundEffect setup. No recording was used (the Sonniss GDC 2026
bundle in Documents/Sonniss-GDC2026 has no heartbeat, and no download was approved). MOSS-SoundEffect is installed on this
machine (C:\Users\Titan\MOSS-DUNGEON-Test, found by QA), so the heartbeat now comes from it.

- In the game: Assets/Resources/Injury/Heartbeat_0..2.wav (0.40 s, used at every BPM) and Heartbeat_Slow_0..2.wav (the same
  three beats with 0.56 s of natural tail, used below 100 BPM, i.e. the 80 and 95 BPM brackets). One file is one heartbeat,
  a lub-dub double pulse (lub about 45 ms in, dub about 150 ms after it). Beats are scheduled by Heartbeat.cs at the
  bracket's BPM; a take is always shorter than the beat interval, so nothing overlaps.
- Source: one MOSS generation, Art/Sound/Heartbeat/heart_2805.wav (8 s, 48 kHz mono), cut at 3.925 s, 4.815 s and
  6.415 s (Art/Sound/Heartbeat/analyze.py `cut`: DC removed, 4 ms fade-in, 50 ms squared fade-out, peak normalised to
  -1 dBFS, 16-bit PCM).
- Model and licence: MOSS-SoundEffect-v2.0 by the OpenMOSS team, https://huggingface.co/OpenMOSS-Team/MOSS-SoundEffect-v2.0
  (pipeline https://github.com/OpenMOSS/MOSS-TTS/tree/main/moss_soundeffect_v2; Windows/ROCm launcher
  https://github.com/VladimirTalyzin/MOSS-SoundEffect_v2.0_MPS_ROCm). Licence: Apache-2.0, as stated by the model card and
  the LICENSE files in the local install (app/LICENSE, src/moss-soundeffect-v2/LICENSE). Apache-2.0 places no conditions on
  generated audio. Credit is not required; suggested credit: "Heartbeat generated with MOSS-SoundEffect-v2.0 (OpenMOSS,
  Apache-2.0)". I read the local copies only, not the live pages.
- Generation (headless; no UI, no browser, nothing played): Art/Sound/Heartbeat/heartgen.py run with the install's own
  venv python against app/ (the code the launcher "Open MOSS SoundEffect.cmd" starts), HF_HUB_OFFLINE=1, on
  cuda (ROCm, AMD RX 9070 XT) in bfloat16 with the VAE decoded on CPU (the install's ROCm default).
  Settings from section 28: 50 inference steps, 30 s internal generation (max_inference_seconds=30), 8 s requested (at least
  3 s and several cycles), CFG 4.0, sigma shift 5.0, no negative prompt, the spec's prompt verbatim
  ("Isolated internal human heartbeat, close chest perspective. ... artificial impacts or reverb tails.", with the
  pipeline's standard " duration: 8.0s" suffix). Seeds 2801-2812, one take each; every take's parameters are in
  Art/Sound/Heartbeat/params.json.
- Selection, by analysis rather than listening (audio is never played in this environment; the person should listen):
  waveform, 25-400 Hz envelope and spectrogram sheets are in Art/Sound/Heartbeat/takes_*.png.
  Rejected: 2801, 2802, 2804, 2807, 2808, 2809 and 2811 (irregular pulses, no lub-dub pattern, broadband noise); 2803 and 2806
  (broadband clicks); 2810 (a ringing ~100 Hz tone: synthetic bass); 2812 (machine-regular, sharp double spikes).
  Kept: 2805, which has distinct lub-dub pairs about 0.15 s apart at about 70 BPM, with almost nothing above 1.5 kHz.
  The three chosen beats (chosen_beats.png, fast.json, slow.json): 0.40 s each, peak -1.0 dBFS, RMS -13.4 to -14.3 dBFS,
  0 clipped samples, noise floor -43 to -45 dB, more than 99% of the energy below 150 Hz, none above 2 kHz.
- Fallback: the original synthesized takes are kept as Assets/Resources/Injury/Synth/HeartSynth_0..2.wav (their old .meta
  files and GUIDs moved with them). They are written by Assets/Editor/HeartbeatForge.cs (-executeMethod HeartbeatForge.Run):
  44.1 kHz, 16-bit mono, 0.44 s; lub a damped sine gliding 65 -> 38 Hz plus low-passed noise, dub 170 ms later at
  86 -> 50 Hz and 0.7 of the level; seeds 2601-2603; normalised to -1 dBFS. They are original and carry no licence
  obligations. To use them instead, set InjuryTuning.asset > Heartbeat Source to Synthesized.
- Checks: InjuryCheck measures each bracket from the scheduled beat times (80.0, 95.0, 115.0, 130.0 BPM) and confirms that
  the take playing is shorter than the beat. The listening pass is the person's.

## Game over cutaway (2026-12-21): MOSS-SoundEffect takes
- In the game: Assets/Resources/Resonance/GameOver/Go*.wav (GoWalkOut, GoPanelSlam x3, GoHeadsmanCreak, GoStageBed, GoBladeRelease x2,
  GoShatter x2, GoBandSlam x2, GoDrone loop, GoUiSlam x2, GoTick x2), played by GameOver.cs on the interface bus.
- Source: one generation per take by Art/Sound/moss_gameover.py (prompts and seeds in the script), run headless on the CPU with the
  local MOSS-SoundEffect-v2.0 install (same model and Apache-2.0 licence as the heartbeat above). Raw takes and fitted copies in
  Art/GameOverCutaway/review/audio. Fitting: onset trim, length cut, 2 ms fade-in, squared fade-out, DC removed, peak -1 dBFS,
  16-bit PCM 48 kHz mono; the drone loop is crossfaded over 0.6 s.
