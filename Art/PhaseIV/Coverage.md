# Phase IV | Feedback audit

Baseline before changes. Related actions share rows where they use the same resolver. The last columns track implementation / evidence (see Review.md for details). No second input, damage, equipment, quest or currency path.

Action | Commit boundary | Before | Sound target | World cue | Pose | Interface | Status | QA
---|---|---|---|---|---|---|---|---
Walk, strafe, reverse, turn, jog, sprint | planted foot | gait | surface step + cloth | ground | alternating foot | none | integrated | Pass: eight walking surfaces; turns not isolated
Start, stop, crouch in/out, sneak | grounded transition | pose | cloth/scuff | none | blend | none | integrated | Partial: starts, stops, low pose; manual sneak mix not tested
Jump, fall, land, hard land | ground edges | pose | lift, weighted impact | dust | legs | none | integrated | Pass: normal jump/land; hard fall not isolated
Slide, brake, wall, exit | slide state | pose | scrape loop + stop | dust | slide | none | integrated | Pass: slide lifecycle; obstacle mix not isolated
Carry near/full/over | weight thresholds | notice | gear | none | heavy | weight | integrated | Partial: load tiers and rejection; exact threshold chime not tested
Free look, zoom, V | camera | perspective | silent by design | stable | visibility | hint | retained | Pass: camera and perspective; wheel not tested
Jab, cross, hook, uppercut, haymaker | startup to active | clip | distinct air | arc if debug | high/mid/low | debug | integrated | Pass: chain, heavy, low and high miss
Cut, return, sweep, cleave | same | clip | blade, heavy | short trail | high/mid/low | debug | integrated | Pass: chain, heavy, low and high miss
Miss, buffer, interruption | no contact | clip | swing only if released | end trail | recovery | none | integrated | Pass: no impact on air jab, walls and sides
Contact, fatal, terrain, obstruction | accepted sweep or terrain | tone | flesh, armor, wall, finisher | fleck | flinch | marker | integrated | Pass: damage and death; terrain timbre not separately tested
Guard, release, partial block, guard broken | guard and incoming | pose | brace, muffled impact | glint | block/hit | reduction | integrated | Pass: front block; guard break audio not tested
X, early, late, wrong arc, ineligible, deflect | actual window | ring | soft attempt vs confirmed ring | sparks | recovery/stagger | outcome | integrated | Pass: defense rules, empty attempt, live sword and palm
Hurt, knockback, trap | damage | tone, HP | hurt | edge | flinch | direction | integrated | Partial: damage and direction logic; traps not tested
Death, revive, lost upgrades | health/run | tone, text | fall, recover | existing | ragdoll | notice | integrated | Partial: death/revive; expedition penalty audio not tested
Scavenger, Hound, Brute roam, investigate, chase, retreat | AI state and feet | animation | voices + contacts | existing | gait | none | integrated | Partial: packs and AI; individual foot timings not visually graded
Alert, windups, attacks, recovery | AI commitment | prompt | species warning and rush | existing | authored | parry/dodge | integrated | Pass: ten active contacts, real swing warning and response
Monster hurt, poise, stagger, death | health and state | tone | separate voices | particles | existing | HP, opportunity | integrated | Pass: stagger, death and corpse timing
I open/close, hover, select, drag | UI event | panel | soft ticks | none | none | selection | integrated | Partial: I open/close; pointer interactions not tested
Move, swap, split, merge | inventory commit | panel | material | none | none | quantity | integrated | Partial: split/merge and reorder; individual cues not isolated
Equip, replace, remove, Q | gear commit | mesh | gear, draw | socket | draw | slot | integrated | Pass: draw, equip, unequip; custom equipment not tested
Invalid, full, heavy rejection | failed transaction | notice | muted | none | none | reason | integrated | Partial: weight rejection; full slots sound not isolated
Carve, release, interrupt, finish | hold and reward | progress, tone | scrape loop + end | particles | existing | hold | integrated | Pass: interruption, retry and completion; live key release not tested
Drop, spawn, bounce, collect, valuable | loot transaction/impact | object, tone | materials | glint | existing | notice | integrated | Partial: physical spawn, pickup, sale and rarity; individual bounces not isolated
Aim, use, doors, hold, cancel, reject | focus / use | prompt | focus, latch | existing | existing | highlight | integrated | Not tested: pointer, door hold and denial
Caravan enter, leave, select, confirm, overnight, travel, left behind | trigger/run | text | bell, rest | existing | none | notice | integrated | Partial: extraction and persistence; overnight and left-behind branch not tested
Tray in/out, turn in, payout, quota pass/fail | sale | tone, summary | clink, reward | existing | none | summary | integrated | Pass: tray, quota once and payout; failed quota cue not tested
Station available, purchased, sold, locked, insufficient | process result | tone, FX | buy/deny | FX | none | upgrade | integrated | Pass: purchase and sold-out denial; insufficient funds sound not isolated
Camp, dungeon, guild, scene transfer | scene lifecycle | silent | beds + spatial | existing | none | none | integrated | Pass: three scene beds; long-loop listening not tested
Settings and preview | UI | absent | preview | sample | none | saved | integrated | Partial: all mixer routes and sample signal; keyboard settings persistence not manually tested

Not gameplay systems in this audit: network replication, dedicated music score, enemy shield/parry logic, dialogue, arbitrary destructible scenery, alternate weapon classes. No audio for internal AI timers, saving snapshots, collider queries or per-frame HUD redraws.
