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

## Generated sounds
Everything else in Assets/Resources/Resonance is generated by code in this repository
(Art/PhaseIV, Art/PhaseVIII, Art/PhaseIX, Art/PhaseX and Art/Sound): no third-party audio.
