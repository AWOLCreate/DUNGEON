<!-- Saved 2026-12-20 by the lead from C:\Users\Titan\Downloads\DUNGEON_Claude_UI_Overhaul.md, verbatim. Owner corrections are appended below, dated, in order. -->

# DUNGEON | Complete UI art direction, implementation and handoff

Claude Code, act as the lead integrator for my existing Unity game DUNGEON. **Create and actually use one dedicated, persistent, project-level UI/UX subagent.** Work with it to implement, visually review, test and refine every player-facing menu, HUD, GUI, interaction prompt and interface state in the game. Continue through the full list. I want the changes to work in my playable build.

## My creative direction, in order of priority

I want a finished, instantly recognizable interface. Right now too much of it looks like boxes with text. I love the visual confidence of Persona, especially the way typography, color, composition, selection and motion feel like part of the game's identity. Give DUNGEON that level of personality in an original **medieval guild** style. Think hand-cut printing, heraldry, painted pennants, electric lapis, warm ivory and a flash of bright yellow.

**The world we already built in 3D comes first.** Some of my attached mockups go much too far and turn basic interfaces into entire cinematic scenes. They are inspiration. A beautiful image can still be the wrong interaction. I should be able to open inventory halfway up a staircase, see the same staircase between the controls, drop something, close it and immediately continue from exactly the same viewpoint. I should never be transported to a beautifully lit workbench just to check my sword.

Use this order when references conflict.

1. My latest written direction here, preservation of real gameplay and the existing 3D experience.
2. The live local project, its actual content, interactions, bindings, player model, inventory, camera, saves and feature gates.
3. The compact first-person inventory reference for everyday UI behavior and visual density.
4. The live-looking title gate and the two travel images for their specific moments only.
5. The earlier illustrated screens and elaborate 3D mockups for their graphic details, shapes, color relationships and hierarchy.

**Every interface gets design attention. Only a few moments get spectacle.** An elegant prompt that disappears as soon as I look away can be as finished as the title screen.

## First action | create the dedicated UI/UX subagent

First read the entire brief, including the project safeguards below. After verifying the project root, create or carefully update the project-local definition at `.claude/agents/dungeon-ui-art-director.md`. Respect existing project conventions. Preserve unrelated definitions and any useful prior instructions. This is one specialist in addition to you, the lead. If my larger DUNGEON team is already working, integrate this specialist into that team. Do not recreate the rest of the team or spawn a separate specialist per menu.

Use this definition, adapting only what the installed Claude Code version requires. Inherit the lead model unless the project or owner explicitly sets a different one.

```markdown
---
name: dungeon-ui-art-director
description: Own DUNGEON's entire player-facing Unity UI, graphic design, interaction design, visual assets, moment-to-moment readability, UI implementation, visual QA and cross-session handoff. Invoke proactively for every UI change and regression.
model: inherit
---

You are DUNGEON's dedicated UI art director, interaction designer and Unity UI implementer. Read the owner's full brief in Documentation/UI/BRIEF.md and resume from Documentation/UI/HANDOFF.md and UI_STATUS.md. Read the image interpretation notes and inspect the actual reference images you can access. Inspect the current build and source before deciding what belongs on screen.

Own the shared graphic language, UI-specific art, components, responsive layouts, focus, motion, input feedback, UI sound hooks and every player-facing state. Account for all entry points. Preserve live 3D stations, player and item previews, exploration, first-person controls and authoritative systems. Keep routine UI quick. Reserve large cinematic presentation for the title and the two authorized travel outcomes. Reuse the working gameplay systems and never fabricate gameplay data.

Work in small integrated changes. Implement your assigned surfaces, capture and inspect them in real play, correct visual and interaction defects, and report evidence. Maintain the screen register and a precise restart point as you work. Coordinate shared files with the lead. Never start additional agents. Never claim a test or image inspection you did not perform. If blocked, record the smallest actionable blocker and continue independent work.
```

- Save this complete instruction set as `Documentation/UI/BRIEF.md` so the subagent and future sessions have it. Preserve prior instructions or decisions when merging. Save an image interpretation log as `Documentation/UI/REFERENCES.md`. Give the specialist access to the supplied images outside Unity's Assets folder if file access allows. Do not assume the specialist can see chat attachments. If only the lead can see them, inspect them yourself and pass concrete visual observations, including rejected elements. Record which images each role actually saw.
- Verify the definition is discoverable and **explicitly delegate** to `dungeon-ui-art-director`. A file on disk alone does not satisfy this request. In its first assignment, have it inventory the real interfaces, identify the legacy visual sources and implement the shared primitives with the compact inventory. Then keep using it through all subsequent groups and final review. Do not leave the work at recommendations.
- You own scope, integration, shared scenes and controllers, review of the specialist's work, test coordination and the final report. Give it clear write ownership of UI files and progress notes. Only one operator may control Unity at a time. Never edit a file concurrently. If the agent needs a change in gameplay-owned code, agree on a minimal presentation hook. Keep it out of simulation logic.
- Use normal project permissions. If a named agent cannot load immediately, identify the exact limitation, try the supported project registration route, and use the same brief with one available worker if possible. If delegation is genuinely unavailable, save the definition and continue authorized work as lead. Report definition creation, actual invocation and work performed separately. Never claim a worker ran if it did not.

## How to read the images I give you

Inspect them one at a time. If one file has four mockups, evaluate the four quadrants individually. Identify them by what they show, regardless of file name or order. For each, record the intended surface, one design detail worth carrying over, what to reject, the existing script or view and how to verify the adaptation in play. Avoid reproducing any protected game UI, logos, characters or assets.

| Reference you recognize | Carry into DUNGEON | Leave out |
|---|---|---|
| First-person inventory with the stairs visible | Primary everyday example. Compact translucent dark backing, open middle, bright selection corners, small item pictures, integrated hand slots, clear stack actions and currency. | Giant preview item, automatic close-up, dramatic lighting, forced blur or a fresh camera. |
| Kista gate with two fires | Hero wordmark, confident list, yellow painted focus, negative space and atmosphere over the live gate. | Baked key art or a replacement level. |
| Earlier flat blue and yellow illustrations | Shape language, silhouettes, wedge serifs, purposeful asymmetry, gate and stair motifs, confident use of one accent. | Painted characters replacing the character preview, flat camp poster, mandatory bright background or the incomplete three-kit lineup. |
| Cinematic equipment, shop, skills, forge, bestiary and journal images | Information order, hierarchy, icons, attractive spacing, readable costs, ownership and selection. | New rooms, staged props, pedestal turntables on every page, camera cuts, NPCs, fake loot, full-screen art and involuntary travel. |
| Camp, mirror, starting kits, armory, table and caravan | Respect the actual object, place labels near the action, and retain existing preview controls. | A screen that lets me bypass walking, positioning, discovery, station range or the existing commitment step. |
| Overnight by the wagon and arrival at the palisade | Two short, earned, skippable in-engine moments after successful choices. | Playing on hover, opening a menu, a denied choice, a failed load, death, a routine visit or every scene change. |

Do not paste the images into Unity as finished interfaces. Use real controls, live text, responsive layouts, separate art layers and current data. Take no literal costs, equipment, bindings, spell names, environment requirements, UI copy or progression rules from the images.

## Decide the presentation before drawing a screen

| Situation | Default treatment | Camera and time |
|---|---|---|
| Moving, fighting, interacting, looting | Compact edge HUD, small glyphs, one contextual prompt and short feedback | Current camera, normal control and existing time rules |
| Inventory, equipment, skills, stats, talents, journal, settings, shops | Immediate overlay with local contrast, focused controls and optional detail region | Same world, perspective, FOV, light and location. Preserve actual pause behavior. |
| Mirror and existing item or body inspection | Keep the working interactive render or dedicated preview camera inside its current flow | Orbit and zoom only when the player requests them. Preserve and restore the gameplay view. |
| Physical station, training bell, sales tray, travel posts | Retain the object, approach, aim, availability and activation. Minimal direct feedback. | No forced cut, pathing, auto-framing or added confirmation for a routine action |
| Title screen | The strongest graphic statement, composed around the actual live 3D backdrop | Existing atmospheric drift with a reduced-motion fallback |
| Successful Stay Overnight and successful Return to Camp from an expedition | Short skippable visual transition with one type lockup and a restrained audio cue | Controlled transition only after authoritative success. Restore the correct destination view cleanly. |

Test every design by hiding the UI. For routine interfaces the view underneath must still be the same place and moment I was playing in, subject to normal gameplay. If I open and close a menu ten times in a row, it should still feel fast. If the design needs a separate landscape, staged action or new room just to be interesting, redesign the control itself.

## Read this before touching the project

1. Work at the verified Unity root, expected at `C:\Users\Titan\Documents\Dungeon`. Locate `Assets`, `Packages`, `ProjectSettings`, the active scenes, project instructions, branch and outstanding changes. Use the user's existing checkout. Do not create a replacement game or fork. Do not reset, stash, revert other people's work, touch personal saves, push, publish or do a global reimport. If you cannot access the checkout, state the exact blocker and never claim an implementation.
2. Read existing development notes, including `.claude/dungeon-progress.md` if present. Check for other active work and coordinate edits. Use one writer per file and one Unity Editor operator. Integrate with any running team. Do not overwrite another agent's HUD, gameplay events or serialized references behind its back.
3. The reference inventory was based on a source review of AWOLCreate/DUNGEON master at tree `0a787f8ac981e8dca80a5656e6c4cb14c7d24607`. Treat paths as search anchors. The current local game, the owner's latest instructions, and actual data govern. Review newer edits and feature flags. Preserve all real actions, formulas, pricing, save migration, authority, requirements, key bindings and feedback. Report differences and adapt. Do not check out the reference tree. Confirm all paths and behaviors locally. A source review is not a playtest.
4. Inspect the installed Unity version, pipeline, target platforms, render scale, current UI implementation, fonts, localization, input package, scene lifecycle and test harnesses. Read `PLAYTEST.md` and relevant active release notes. Use safe temporary test profiles. Keep development tools, test switches, automated checks and shipping exclusions working. All edits must reach the real runtime owner.

## Build a complete inventory before calling anything done

Create or resume `Documentation/UI/UI_STATUS.md`, `Documentation/UI/HANDOFF.md` and `Documentation/UI/DECISIONS.md`. Use the checkpoint format below. Keep evidence paths relative to the checkout, outside `Assets`. If another authoritative checklist exists, link it and keep a single source of status. Never let documentation delay the first working screen.

- Search all build scenes, additive scenes, prefabs, variants, script-instantiated objects, resources and prefabs loaded indirectly. Trace `OnGUI`, `GUI`, `GUILayout`, uGUI canvases and selectable controls, TMP, world-space TextMesh, UI Toolkit documents if present, material displays, runtime bootstrap, scene-loaded callbacks, cursor state, raycasts, notices, audio and input ownership. Search for literal old labels, color fills and stock panel constructors. Inspect disabled, open-on-error, first-run, role-gated, merchant-only and save-dependent branches.
- Follow entry points both directions. For example, K, a camp tome and the guild lectern can open related pages with different permissions. Inspect components installed in play, including re-created and persistent objects. Record actual source path, method, scene, trigger, state owner, view, foreground input owner, data source, exit, retained world subject, and dependencies. Match every route and interaction to a stable ID. Break out independent subpages, states and role differences. Add missing items under new IDs, including ones unpictured here.
- Baseline real screenshots at the same camera pose, lighting, profile and resolution used for comparison. Capture short motion clips or a small frame sequence where timing matters. Record which features exist, are dormant, are development-only, or are still design requests. Avoid promoting tests to shipping features. Respect gated multiplayer. Leave no potential surface silently excluded.
- Keep a list of old boxes and the exact view that emits them. Convert the source, then prove the old view no longer renders or intercepts input. Trace double draws and pause/menu layering before removing anything. Re-run discovery after integration. The coverage target is every accessible surface and its important states, even when the initial list was incomplete.

## Graphic direction · the guild seal

Center the identity on a pointed gate cut by three descending steps, a bright lance-shaped selection stroke and a single small split diamond. Repeat them with restraint. From across a room I should read the silhouette of DUNGEON, the decision in front of me and the selected action. Up close I should see good letter spacing, small ink cuts, sharp bevel-free icons and live materials.

| Role | Starting color | Use |
|---|---|---|
| Ink | `#10121C` | Feathered local shadow behind text, cut silhouettes, type on yellow |
| Bone | `#FFF0CF` | Primary readable type, highlights, unselected icons |
| Lapis | `#1555F5` | Short edge slashes, secondary flourishes, magic or navigation accent |
| Sun | `#FFCC12` | Current focus, with ink text, notch and cursor mark |
| Silver | `#C4CCDC` | Secondary data and quiet rules on ink |
| Malachite | `#51E2A0` | Confirmed gains with plus or up arrow and wording |
| Ember | `#FF8966` | Cost or loss with signed amount, warning shape and wording |

These are UI swatches, never a color grade over the world. Preserve lighting and combat color conventions. Keep enemy unblockable crimson distinct. Reduce decoration on dense and dangerous screens. No gratuitous fog, depth of field, vignette, camera shake, palette swap or exposure change to force a mockup match.

### Composition and typography

- **Walking and fighting.** Start with a clean center. Put vitals and abilities around the perimeter, reserve a tiny aim point, and place the single eligible contextual action close enough to associate with its subject. Use short stepped silhouettes. Remove persistent paragraphs. Keep action windups, the Hound at your feet, interactable edges and first-person hands visible.
- **At a station.** Let the player walk up and aim. Existing one-click services stay direct. If an actual menu opens, place an ink wash on the least valuable edge, generally 24–36% wide. Keep the prop in view. Fade toward the world, taper the edge and hand-cut the corners. A focus glyph belongs to the selected object alone. Do not attach giant banners to every building.
- **Inspecting a character or object.** Give the lit live preview enough room to see the whole silhouette, hand placement, weapon tips and boots. Use a narrow list and optional collapsible comparison. Frame the actual body bounds across the largest and smallest kits. Preserve zoom and orbit. No force-rotating the player's gameplay camera. If a preview needs isolation, use the existing preview stage and lighting, rendered only while visible.
- **Reading.** Journal pages, bindings and settings need more quiet area. Allow a wider local ink field and a second open column when necessary. A table or inventory grid is useful for comparison. Use whitespace, icon shapes and a shared baseline. Avoid a grid of generic boxed cards. At large text sizes, reflow or show details on demand. Let the text win over the decoration.
- **Reference canvas.** At 1920 × 1080 begin with 64–88 px side insets, 44–60 px vertical insets, 8 px spacing increments and 16/24/32 px group gaps. Try 76–108 px section titles, 34–46 px key actions, 26–32 px body, 22–26 px secondary labels and 20–24 px HUD data. Tune by measured glyph height in rendered output. Long localized names can wrap. No squashed fonts, clipped diacritics or microscopic footnotes.
- Commission or draw one original DUNGEON wordmark in tight carved capitals with the descending stair counter. Use an angular display face for short headings, a robust readable humanist face for actions and body, and tabular figures for meters, prices and changes. Distinguish I, l, 1, O and 0. Use the project's licensed fonts or documented permitted additions, fallbacks and tested glyph coverage. Preserve live layout for every changing string. Keep distressed marks out of body text.
- Use bespoke, legible symbols for categories, stats, currency, quota, posture, weight, support effects, gear, spells and stations. Build silhouettes at 24, 32, 48 and 64 px. Use an actual item render where item identity matters. No emoji, first-character item placeholders, default square buttons or decorative fantasy borders around every label. Include empty, unknown, locked, broken, worn, stowed, cooling and sold-out art. Keep original editable sources, import details, rights and attribution in the project notes.

### Interaction, motion and audio

- Build shared controls for a painted focus stroke, page heading, tab, action row, steppers, compact meters, icon slot, price, tooltip, confirmation, short notice, binding glyph, scroll cue and comparison. Separate decorative masks from clean hit regions. Scale a stable center with custom ends or authored slices. Avoid stretching the brush tip. Edge accents may tilt. Text, hit targets and numeric columns stay aligned.
- Rest is bone on a local ink shadow. Hover adds a small notch. Keyboard/pad focus lays the golden pennant **behind** the word in ink. Active tab keeps a separate underline. A pressed selection briefly compresses. A committed choice gains a seal. Mixed input must not leave two competing selections. Disabled choices remain legible with the exact requirement. A missing requirement should tell the player how to recover, for example “Need 2 more iron” if that is true.
- Start with 70–110 ms focus travel, 140–220 ms opening, 90–150 ms closing, and a 180–260 ms confirmation stamp. Give a response on the first input frame. Mask from the owner edge, settle 6–14 px, reveal the artwork already in the world. Interrupt and reverse cleanly. No mandatory flourish on a repeat action or a start-up wait. Use an unscaled presentation clock when needed, leaving gameplay clocks untouched. Reduced motion should preserve the same information with a static mark or very short fade. Never affect aim, time scale, damage or invulnerability for a flourish.
- Use existing UI audio events and mixer routing. Focus can be a dry brush or page touch, accept a small wood-and-wax tap, cancel a cloth lift, denied a quiet wooden knock, transfer a short coin or gear sound. Rate-limit scrolling, avoid double sounds on input-device changes, keep world cues and speech audible. No harsh metallic ticks, generic beeps, excessive reverb or automatic global muffling. Confirm muted play is readable. Do not regenerate unrelated sound banks.


## First playable proof | the inventory test

Treat this as the first visual benchmark. Complete it early, review it in Unity and improve the design system before applying it everywhere. Continue automatically to the rest of the game afterward.

**Open it in an ordinary dungeon corridor.** Use the existing I action, chest route, exit paths, cursor policy and combat/input ownership. Keep the player's current perspective. At 16:9 try a 30–36% wide pack on the left, 21–26% inspection area on the right and a clear middle third. Place the two regions where the player will naturally look. Test a narrower adjacent layout if the mouse travel is excessive. Respect large text settings and let details expand deliberately where space runs out.

1. **Left.** An angled ink field, short cobalt brush behind the heading, small bag emblem, live gold and a six-column by four-row inventory page. Make item art the primary read. Display quantities at consistent corners. Use an equipped mark distinct from the selected corner and a stowed symbol distinct from both. Let empty slots recede. A flat grid is appropriate here. The entire surrounding interface should feel designed. Keep page controls and total load visible.
2. **Right.** Integrate the real hand shortcuts, selected name, icon, quantity, total weight and total value. Give damage, condition, set bonuses, enchantment effects, requirements, current grip and comparison a clear reading order where applicable. Let the player expand details without a camera change. Use the real preview only where it helps. Never spawn scenery or a floating giant potion.
3. **Actions.** Show only relevant controls. Preserve equip/unequip, draw/sheathe, split half, move/merge, drag to hand, swap, drop stack, quick drop and any more recent features. Put related actions close to the current selection. Keep dangerous stack disposal visually separate from a harmless split. Preview the load difference before a drop. Distinguish unit and total. Do not change which item the quick-drop binding targets.
4. **Feedback.** Clicking, hovering, dragging and navigating must reveal the current selection, valid targets and a clear cancellation path. Hover never spends or equips. Failed actions retain selection and explain the specific failure. A successful move updates counts and load once. Keep an item visible when moving between pages. The nearest sensible item inherits focus when one disappears.
5. **Proof.** Test empty, one item, full page, additional page, long names, unknown item, worn or broken gear, odd stack, invalid hand, equipped item, stowed item, rapid open/close, cancel outside the grid and last item removed. Capture the same position closed, open, dragging, rejected and closed again. Verify no idle camera jump, zoom, new lighting, duplicated input, accidental attack, lost cursor lock, wrong weight or stale tooltip.

### Review the first pass against these failure cases

- If the inventory looks good only because the doorway behind it was replaced by a new illustration, restore the live doorway.
- If the merchant is now accessed remotely from a global menu, restore the walk-up interaction and improve its prompt.
- If the interface still looks like the original rectangle with a gold stroke and a medieval font, redo the visual hierarchy. Start with which information can disappear until focus, then the silhouette, active marker, icon and spacing.
- If opening a routine menu makes the player wait for a flourish, let input work immediately and shorten the motion.
- If the art suggests a feature that does not exist in the build, preserve the working interaction and borrow only the applicable styling.

## Surface register | seed it, verify it, expand it

The following groups point to actual project code and design requirements. Most files are under `Assets/Scripts`. The list is a starting point for discovery. Create a separate tracking row for each reachable page, control family, conditional dialog and materially different state. Preserve subviews within their existing flows. A named action here is not a request to create a stand-alone menu. Never expose a speculative feature as a working button. If the current build differs, record that difference and follow the current owner.

### A · Title, launch, settings and leaving

- **A01 · TitleScreen / TitleBackdrop / TitleScene.** Recompose the first impression around the current live Kista gate at dusk, the two braziers, statues, mist, rubble, azure depth and drift. Shape the dark edge to support a large carved DUNGEON wordmark with a stair-cut counter. Give the arch a clean sightline. Continue has priority only with a usable save. Otherwise focus New Game. Keep Settings, Quit and version. Use the real launch actions. A menu focus changes the marker, lettering and small sound. It does not cut the scene. No extra “press any key” gate. The first interaction must work during the reveal.
- **A02 · New Game / SaveVault / SaveMigration.** Handle no save, valid save, backup recovery, unreadable save and replacement confirmation. State what will happen to the character, campaign and previous file using the true behavior. Keep the safe option focused. Require a fresh deliberate input. Test existing fallback, migration and harness paths on throwaway data.
- **A03 · LoadingVeil and arriving.** Keep the veil before blocking work. Use a brief ink edge and actual place name as the scene settles. No fake percentage or unnecessary wait. Coordinate with the two special transitions so an arrival does not show two title cards.
- **A04–A07 · GameSettings / SettingsMenu.** Keep Graphics, Audio, Controls and Accessibility accessible in their valid contexts. Shared header, stable subnavigation, aligned values, reachable step buttons and live feedback. Cover actual presets, quality controls, display mode, resolution, vertical sync, cap, lighting, shadows, render scale, anti-aliasing, brightness and atmosphere. Reflect dependent settings accurately. Retain Master, Combat, Creatures, World, Ambience and Interface buses. Keep both look sensitivities distinct from ability rebinding. Preserve hit-stop, sound captions, objective line and text sizing. Verify Restore defaults, Escape, Quit to title and Quit to desktop eligibility from title, solo and any supported party context. Do not imply the simulation pauses if it continues.

### B · Physical camp and character creation

- **B01 · CampHub / FirstSteps / CampGuildSummaryUI.** Walk the camp. Keep the fire, palisade, practice yard, caravan, training dummy, real signs and landmarks visible. Replace verbose always-visible instructions with the current objective and progressive disclosure. Preserve the actual eligibility, range, click or key for every object. Do not build a camp navigation screen in front of the camp.
- **B02 · Muster Roll / SkillsPanel.Presets.** Include Knight, Mage, Priest **and Thief**, plus any newer kits. Show weapon identity, sample ability, total load and one sentence about playstyle. State that the kit is a starting suggestion. Avoid implying permanent access restrictions. Keep the actual one-time decision and confirm boundary. Do not commit while browsing.
- **B03 · ArmoryPanel / StartingArmory / GearPreview.** Cover Weapons, Off hand, Armor, Supplies, whole-outfit actions, optional starter skill, suggested kit, clear and final validation. Show credits and load remaining together. Preview the actual selected model and fitted character through existing render paths where supported. Check the longest weapon, different armor sizes, an empty hand and a full set. Preserve the Character tab before setting out. Never turn model previews into a level of their own.
- **B04 · AppearanceMirror / WornLook.** Let the player rotate and zoom the existing live body. Keep garment colors honest. Put options around its silhouette. Include presets, store/try, dye, trim, unavailable ownership, guild purchase, saved versus preview, cancel and Escape. Verify cancel restores the prior appearance, input, camera, lighting and renderer visibility.
- **B05 · Quartermaster's Chest, Campaign Tome, Muster Bell, sparring bell and dummy.** Preserve each physical destination and its existing owner. Reuse the corresponding pack or skills view without showing two windows. Solo bell planning and party readiness must remain distinct. Keep partner availability, end-bout behavior and dummy feedback readable in the yard.

### C · Pack, skills, character and talents

- **C01–C03 · InventoryPanel / Inventory / EquipmentSets / WeaponScaling.** Apply the inventory benchmark in all contexts. Cover equipped, inspected, compared, invalid, encumbered, stowed, unarmed and stack-management states. Respect actual gear slots. Where the grip system is active, distinguish one-hand, versatile, two-hand and occupied hands. Show how changing grip affects the current loadout. Use real scaling data, including weapon exceptions. An item still in the pack must not look actively wielded.
- **C04 · SkillsPanel / CharacterSkills / AbilityBindings.** K, station and merchant paths can share controls while preserving different permissions. Put active slots and their current bindings first, the library second, details on focus. Show learned, undiscovered where applicable, locked with reason, equipped slot, swap and unequip. Cover mixed martial, arcane and divine builds. Present cost, cooldown, posture, damage/healing, scaling and exact activation mode where supported. A learned spell and a usable spell are different states.
- **C05 · Magic Conduits / AbilityMastery / SkillShards.** Respect the terms Magic Knowledge, Magic Conduit, Magic Conductivity and Spell Manifestation in builds that support them. Show the actual equipped hand, grip and compatibility. A stowed staff cannot satisfy an active-only requirement. Keep Press, Hold, Toggle and Charge visually distinct. Show mastery progress, how it advances, specialization choices and paid changes. Render allowed shard redemption, duplicate sale, price, unavailable reasons and committed result. The mockups' illustrative specialization names are not game data.
- **C06 · Character page and progression.** Keep editable name, original kit as history, remaining points and current derived values. Show Strength, Dexterity, Vitality, Endurance, Intelligence, Faith and Constitution. Align base, modified, pending and capped values. A selected attribute reveals only the affected outcomes in a readable before/after pair. Include confirm, cancel, respecialization cost and points returned. Preserve permanent versus temporary benefits. Allocation cannot grant locked abilities. Prevent double spend and show why further changes are unavailable.
- **C07 · Controls tab.** Present the complete combat reference by context and the actual ability bindings. Include listening, duplicate, cancellation, reset, reserved input, control scheme switch and persistence. Text entry never triggers hotkeys. Preserve current key ownership, including actions that share a key contextually.
- **C08 · ThiefPanel / ThiefLedger / ItemLore / Professions.** Make Talents available to the builds that can open it. Populate every actual branch. Design for many branches with icons and a scrollable or paged index. Differentiate undiscovered, locked, eligible, learned and ranked. Show discovered prerequisites, renown, unspent points, costs and mentor study. Include identify, field study, appraisal, decipher and curse handling wherever currently offered. Keep the stealth eye, tools, status changes and utility outcomes compact.

### D · Journal, settlement and caravan services

- **D01–D04 · ExpeditionJournal / GuildStanding.** Build a readable J journal with visible active page and consistent navigation. Guild shows rank, reputation, next requirements and real contracts. Last expedition shows actual outcome, location, time, day, rooms, kills, bosses, cargo, discoveries and changes as recorded. Bestiary uses actual encounters, seen attacks, felled and carved records, staged discoveries and hidden weaknesses. Archive preserves collected categories and genuine discoveries. Include the empty journal, long history, unknown fields and unavailable data. No new lore room, boss spoilers or requirement to render undiscovered creatures.
- **D05 · Caravan page / CaravanWorks.** Separate viewing fittings from fitting at the guild and using services at the dungeon caravan. Cover cargo racks, medical chest, bedrolls, workbench, alchemy table and supply locker. Show current level, next cost, missing materials, cargo, location, restock or remaining daily uses. Keep pack supplies, treat wounds, mend weapon, brew Glowstone and mana draught where supported. Preserve real cargo racks and service props in the world.
- **D06–D10 · Camp page / CampWorks.** Design Build, Warehouse, Trophies, Maps and Workshop. Show facility level, next requirements and useful benefits. Distinguish pack and warehouse, deposit and withdraw, equipped restrictions and full capacity. Trophies show earned records. Maps respect exploration. Workshop changes dye and trim on actual equipment. Empty, unbuilt and away-from-camp states explain what to do. Keep the training grounds, medical tent, supply warehouse, arcane laboratory, trophy hall, map archive, equipment workshop and all discovered facilities connected to their actual visible upgrades.

### E · Guild and economy

- **E01 · GuildHall / GuildContracts.** Retain the hall, the physical contract board, forge, rack, lectern, counter, upgrade stations and route through them. A selected contract shows objective, progress and reward. Keep offered, active, finished, accept, abandon, hand-in and denied states readable. One transaction produces one result. Avoid duplicating the board in a universal shop.
- **E02 · ArmourerStation / GearShopPanel.** Provide a scannable, scrollable catalog with an icon, name, real slot, weight, cost, ownership, comparison and balance after purchase. Test the last listing at small resolutions. Keep the current bag, capacity, funds and any dynamic price modifiers authoritative.
- **E03 · SkillMerchantStation.** Preserve the Spellwright's Lectern and merchant-only permissions. Reuse the skill and character layouts. Make it immediately clear when the player is inspecting, learning, equipping, redeeming a shard, selling a duplicate or redistributing points. Preserve guest receipt handling if supported.
- **E04 · GuildForge.** Distinguish working on a carried item from making a new one. Show valid targets, costs owned versus needed, result and insufficient inventory space. Reinforcement, infusion, armor and consumables must use actual recipes. Never consume materials as a presentation event. Keep the anvil in view.
- **E05–E07 · SellZone / SellButton / RunManager / repairs and physical upgrades.** Keep loose loot on the real tray. Show tray value, current quota, shortfall, expected payout and bonus separately. Differentiate a sale from quota success. Keep repair cost, no wear, unaffordable and repaired states next to the actual service. For randomized stations show the current offer, effect, price, prerequisites, purchased state and restock. Preserve duplicate offers, limits and per-cycle behavior. Show one concise outcome instead of a second checkout scene.

### F · Travel, party and results

- **F01 · ExpeditionTable.** Keep the 3D table and current destination artwork. Include The Ruins of Kista, Hollowdeep and other real destinations. Present known resources, danger, available difficulty, unlocked modifiers, contracts, access reason and actual departure action. A rank gate should name the requirement. Never expose the current layout, hidden modifiers or an unconfirmed boss. Preserve difficulty controls and separate debug overrides.
- **F02 · DungeonParty / MusterMenu.** Respect live feature gates. If present, style the F2 panel, display name, trusted LAN option, address entry, hosting, joining, pending, failure, roster, readiness, withdrawal, host departure, disconnect, return and waiting states. Show the actual blocker. Respect readiness invalidation after a loadout changes. Do not advertise networking to solo players or activate suspended multiplayer work.
- **F03 · TravelButton / CaravanZone / CaravanStatusUI.** Preserve the distinct physical overnight, return and commit controls. Their signs should be readable from approach distance. Looking at one previews its consequence. Selection is reversible and does not spend time. The commit post identifies the chosen action, day, known recovery, cost and cargo consequences as applicable. An invalid attempt stays in the current world with the real reason. Keep the clinic, sharpening stone and travel signs physical.
- **F04 · DeathScreen / DeathRules / RunManager.** Preserve the existing delay, loss resolution, current save behavior and deliberate return. Let the player see exactly what was lost and kept. No replay of the successful extraction scene. Differentiate living survivors, true return, cycle result, quota success, quota shortfall and failure. Use existing notices or recap surfaces instead of inserting new mandatory summary screens.


### G · HUD, GUI and moment-to-moment feedback

- **G01 · HudTheme / HealthBarUI / DayUI / WeightUI / QuotaUI / GoldUI / RunStatusUI.** Assign each fact one home. Prioritize current health, stamina, mana, posture and the current action. Use small distinctive silhouettes and stable meter directions. Day, time, quota, load, gold and the optional first objective become prominent when relevant. Avoid several systems telling me the same thing. At rest let the 3D environment dominate.
- **G02 · CombatFeedbackUI / CombatReserves / GuardWarning / HurtReadout / DamageNumbers / status effects.** Present true attack feedback, weapon condition, four slots, binding, readiness, active toggle, held channel, charging, depletion, cooldown, interruptions and missing requirements. Use short nonverbal feedback in combat and a precise reason in the relevant menu. Differentiate posture pressure, break, stamina exhaustion, damage, low health and active bleeding. Preserve the clear center, restrained injury edge, sound-off readability, optional heartbeat, accessibility controls and localized hit-stop. No added camera shake.
- **G03 · Enemy, execution and boss cues.** Keep the threat's silhouette, attack limb and low enemies visible. Do not reintroduce floating BLOCKABLE, UNBLOCKABLE, PARRY, DODGE, EXECUTE or comparable coaching. Respect the intended crimson unblockable anticipation. When an execution is genuinely available, use the original angular skull at the core with valid range and line-of-sight states, no text or keycap. Reuse the gameplay signal. No icon through walls, behind camera, beyond timeout or after death. Keep boss title, health, posture and phase elegant and exclusive to an active encounter. Clear everything on exit.
- **G04 · InteractionPromptUI / LootLookUI / Carvable / active world interactions.** Resolve exactly one eligible prompt, with the real input and verb. Include focus, press, hold progress, interruption, denial and success. Test doors, ladders, lifts, minecarts, mining, carving, harvesting, pickups, tool use, cargo, crates and any other interactable. Preserve the actual harvest eligibility and loot authority. No automatic warning labels, outlines or detection popups giving away traps, mimics, concealed floors, tripwires or ambushes.
- **G05 · Captions, notices, hints and edge cases.** (Sound captions were removed on 2026-12-22 at the person's request; do not bring them back.) Verify overlapping objectives, invalid actions, saves, status ticks, region entry, stealth, system errors, missing art, disconnect and controller changes. Coalesce repeated low-priority notices. Preserve important failures long enough to read. Never conceal damage, an attack, a commitment or an irreversible cost. Test a dim corridor, bright exterior and blue boss lighting.
- **G06 · Everything else discovered.** Add the source and entry path for every unlisted view. Check legacy scene objects, prefab variants and dynamically generated interfaces. Log developer-only surfaces separately, verify they work for developers and remain excluded from player builds. Do not ship a developer toggle as a player menu.

## Two cinematic exceptions after a caravan choice

I specifically like the idea of a short scene **after** successfully staying overnight or returning to camp. Give these two outcomes an emotional contrast using the real adventurer, actual equipment and visible environment. Build short skippable in-engine transitions. The suggested lengths are tuning targets. Never require a full scene every time just to hide a fast operation.

### H01 · Stay Overnight

The feeling is shelter with something still out there. Compose around the current location, the real wagon wheel, cargo and a small pool of warm light against cool darkness. If the equipped character can sit naturally, let them settle against the wheel. Otherwise use the fire, wagon cloth and a real equipped detail. Never clone gear into gameplay, change inventory or force an unsupported pose.

- **0.0–0.4 seconds.** After authoritative success, retire the selection prompt, bridge the sound of the campfire and enter a protected transition only if gameplay is actually safe.
- **0.4–2.6 seconds.** One quiet angle, subtle breathing or cloth, low embers and a sense of time passing. The distant threshold or mine mouth stays visible where appropriate. Keep the danger uncertain. No monster reveal, boss hint or false encounter.
- **2.6–4.0 seconds.** Use a small crescent, “Overnight” and the actual resulting day and location. Bring back the real world and HUD. Show only recovery or danger changes that actually occurred, once, in the appropriate existing feedback area.

Inspect `RunManager.ExecuteSelectedCaravanDecision` and `StayOvernightAtCaravan` in the current revision. Respect guest authority, last day, zone restrictions and failed dungeon growth. The overnight path can advance the same live dungeon without loading another scene. Verify one day advancement, one expansion, one application of recovery, danger, daily service state and loot changes. No success scene when the passage is blocked. Keep the party and room simulation safe. If control would be taken away while vulnerable, use a nonblocking outcome accent until a genuinely safe transition is available. Do not silently add invulnerability or pause another player.

### H02 · Return to Camp

The feeling is relief. Show the travel-worn character arriving with the wagon at the actual timber palisade. Use warmer light, familiar shelters and the fire. Preserve the live time of day and real camp upgrades. Favor an easy, grounded approach over a sweeping fly-through.

- **0.0–0.5 seconds.** Accept the actual expedition return. Use the existing loading veil when needed. Save enough presentation context to distinguish this return from ordinary camp loads.
- **0.5–2.7 seconds of the ready arrival.** Show wheels slowing, a pack shifting or a quiet silhouette entering the camp. Use an existing pose and a simple composed camera when animation support is limited. No fabricated party members, guaranteed loot, bonus gold or victory.
- **2.7–4.0 seconds.** Show a little tent crest and “Back at Camp”. Use actual outcome copy. A successful return does not automatically mean a completed quota or campaign. Blend directly to the correct camp spawn and surface the real recap once.

Trace `GoToCamp`, actual load success, the returned expedition state, camp initialization and recap paths. A generic CampScene load is insufficient evidence. Exclude first boot, Continue, guild travel, debug jumps, failed requests, death and respawn. Clear a pending presentation on cancellation or failure. Never let a stale flag trigger on a later visit.

### H03 · Transition contract

- Trigger from the actual successful outcome, with a stable identity or existing transition token. Gameplay owns the transaction. A clip ending, skipping, losing focus, reloading, network reconnection or a scene callback must never spend a day, grant rewards, restore health, regenerate the dungeon or apply a successful return twice.
- Keep a small Skip hint with the actual device glyph from the start. Require a fresh input after the commit button releases. A skip ends presentation immediately or reveals the existing loading veil if loading is still necessary. Offer a short/reduced presentation using the existing accessibility conventions. Never let held skip attack, buy or activate an object on the next frame.
- Have one cleanup path for normal finish, early skip, error, unloading, interruption and destroyed objects. Restore gameplay camera, listener, visibility, action maps, cursor policy, input lock, HUD, time ownership and valid focus. No stranded camera, double listener, duplicate player, stale dimmer or orphan transition audio. Respect another system's locks.
- Capture full and skipped versions, zero days left, invalid location, failed growth, duplicate confirmation, death return and an ordinary trip from guild to camp. Confirm the save and gameplay results are identical with cinematics on, reduced or skipped. Do not enable a new multiplayer feature to test this.

## Technical quality and testing

1. **Integrate the working stack.** The reference tree mixes immediate-mode GUI, runtime-created Unity UI and physical signs. Identify ownership per screen. Prefer reusable presentation functions, authored sprites and styles compatible with what is installed. If you migrate a particular view, prove feature parity and retire its old input and rendering paths in the same integrated change. No blanket UI framework conversion, render-pipeline switch, paid plugin or unrelated gameplay rewrite.
2. **Respect state.** Separate preview, selection, command and confirmed response. Bind live data on opening and whenever it changes. Preserve stable item identity, do not derive ownership from a filtered index. Never execute transactions in drawing or animation callbacks. Do not poll a costly catalog or allocate styles and preview assets every frame. Preserve GUIDs, .meta pairs, save keys, serialized links and registered listeners. Reuse actual controllers for game and menu behavior.
3. **Input and focus.** Define ownership for world, menu, subview, text entry, rebind, modal and transition. Preserve the project's supported devices. Test mouse, keyboard and available gamepad navigation. The current input sets glyphs. Handle long names, mouse leaving the game, Escape, tab switching, back one level, focus return, nonselectable entries, scrolling, key-repeat and last-item deletion. Consume an action once. No click-through, invisible pointer blockers, stuck held channels, hotkeys while typing or a click that also swings the weapon.
4. **Readability.** At minimum exercise 1280 × 720, 1920 × 1080, 2560 × 1440, a 16:10 size and an ultrawide size where supported. Check default and largest text, long names, 30% expanded strings, very large prices and a full list. Target roughly 4.5:1 contrast for normal text and 3:1 for large type and key boundaries against the actual composite. Provide non-color cues, reduced motion, captions and meaningful silent feedback. Never shrink the combat view to fix a bad layout.
5. **Artwork.** Create the missing icons, pennant ends, stamp, gate mark, divider and motion states using available suitable asset tools. If image generation is unavailable, author clean original paths, sprites or masks using supported project tools. A new font and tinted stock button alone fail the brief. Keep data text crisp and dynamic. Test alpha fringes, downsampling and texture compression over dark and bright scenes. Do not ship full-screen concept plates, default missing thumbnails or a UI full of question marks.
6. **Performance.** Compare the same location and profile before and after. Check CPU and GPU frame time where available, GC allocations, layout rebuilds, overdraw, preview camera/render texture lifetimes and retained listeners. Repeat open/close at least 20 times for inventory and the mirror. Inspect idle and moving focus, full lists, a dense fight and scene travel. Cache, pool or virtualize where measured. Record actual measurements and name any unmeasured target.
7. **Visual review.** Inspect real rendered screenshots, not only source diffs. For each unique surface compare old and new at gameplay size, at thumbnail size and in motion. Ask what the player sees first, what action is focused, what it costs, what changes after pressing it, whether the valuable 3D subject is unobscured, and whether this still looks like a stock panel. Revise the weakest answer, recapture and verify. Keep original reference art separate from evidence. Where sighted review is unavailable, mark it as pending.
8. **Regression route.** Run fresh start and existing save → four-kit review → Starting Armory → camp stations → inventory and Skills → Talents and Journal → expedition planning → Kista and an eligible Hollowdeep path → harvest, gear, damage and active boss HUD → selected then canceled overnight → successful overnight → successful return → guild sale, repair, purchase, contract, forge and progress → quit and reload. Separately test a death, an invalid transaction and a quota failure. Use existing automated tests and safe fixtures plus Play Mode and a normal build when available. Never present a debug jump as a full natural playthrough or a local simulation as a live network test.

## Persistent notes so another AI can continue

Create these under `Documentation/UI/` in the real project. Reopen them at the beginning of every session. Keep the handoff short enough to read first. Use the existing project tracker as a pointer to it. Never depend on chat history or an agent's memory for continuity.

| File | Contents |
|---|---|
| `BRIEF.md` | This full instruction set and any later owner corrections, dated in order |
| `REFERENCES.md` | Image or quadrant, intended use, specific detail to borrow, what to avoid, actual visibility to the agent |
| `UI_STATUS.md` | One row per actual surface or independently testable state, plus the uncovered and dormant lists |
| `DECISIONS.md` | Approved direction, shared styles, asset paths, reasons, remaining exceptions, integration agreements |
| `HANDOFF.md` | Short current checkpoint with exact next operation and how to verify it |
| `Evidence/` | Safe, clearly named before/after captures, test logs and focused measurements outside Unity Assets |

Use a stable, searchable register. Copy the following row format and expand it. The example is a starting state only.

```markdown
| ID | Screen and state | Entry and owner | 3D content to preserve | Status | Changed paths | Evidence and actual result | Remaining work / next action |
|---|---|---|---|---|---|---|---|
| C01.01 | Pack, occupied grid | I / InventoryPanel | Current view and hands | Unreviewed | — | No test yet | Capture the same stairway with the pack closed and open |
```

Allowed statuses are **Unreviewed**, **Audited**, **In progress**, **Implemented / unverified**, **Needs correction**, **Blocked**, **Verified** and **Dormant / excluded with reason**. Distinguish a feature that is outside the active build from a missing polish pass. A script that compiles is not visual evidence. Each verified row needs a working entry and exit, correct live data and focus, reviewed visual evidence, tested relevant input and layout cases, preserved 3D behavior and a reproducible result. Reopen affected rows after shared component changes. Never mark an entire family verified from a single example.

Update the register and rewrite the current handoff after each meaningful batch, every confirmed screen, a failed verification, a blocker, before changing owners and before context runs low. Preserve evidence from prior sessions. Do not postpone the notes until the end.

```markdown
# DUNGEON UI | Resume here
Updated with timestamp and time zone
Project root, branch, revision and relevant uncommitted work
Lead, active specialist, definition path, actual invocation and file ownership
Last verified screen ID and what was observed
Implemented but unverified IDs and precisely which tests remain
Current screen ID, scene, method, prefab or asset, last successful action
Known defects, exact reproduction and expected versus observed behavior
Blocked items, cause, attempted remedies and work that can continue
Outstanding surface IDs, including newly discovered states
First next action, exact file or editor path and a concrete pass condition
Next two actions in priority order
Test commands or Play Mode route, fixture, resolution and evidence paths
Design decisions to preserve and unrelated work to leave untouched
```

On a new session, read HANDOFF first, then BRIEF, the affected status rows, decisions, references and current changes. Confirm the active checkout and whether source or evidence has changed. Resume the highest-priority incomplete item. Continue from real state, avoiding duplicate work or overwriting another person's edits. Capture the next checkpoint before stopping.

## Sequence and final sign-off

1. Register and invoke the UI specialist. Hand off references, ownership, constraints and the verified project location.
2. Audit the complete interface and baseline the title, inventory, camp, guild and combat. Prioritize immediate usability defects.
3. Prove the compact inventory in a live corridor and the distinctive title over the gate. Compare both to their specific references. Establish reusable assets and controls from those results.
4. Finish remaining player-facing pages and states, station interactions, HUD, settings, save flows, travel outcomes and feedback. Let the audit add more work. Never stop at a showcase.
5. Complete both cinematic outcomes, test the skip and failure cases, run the regression route and revisit any screen whose quality falls below the standard.
6. Report the actual agent definition and invocation, counts by status, verified routes, clear before/after evidence, changed paths, remaining blockers, tests not run and the exact next action. Avoid a global completion claim with unreviewed or unverified active screens. State what still needs a person with Unity access if execution is genuinely blocked.

Begin now. Make the world worth looking at, make the controls feel unmistakably like DUNGEON, and make the routine actions effortless.



---

## Owner cover note (2026-12-20)

Read the attached DUNGEON UI overhaul prompt in its entirety before beginning. The attached images provide artistic inspiration. Pay particular attention to my concerns about excessive cinematic interfaces and preserving our existing 3D environments. Create and actively delegate to the dedicated UI/UX subagent specified in the prompt. Execute the entire overhaul in the existing master project. Continue beyond planning and auditing through implementation, visual review, testing and refinement. Maintain persistent progress documentation throughout the process so another AI can resume without losing context. Every interface deserves professional graphic design, but not every interface needs to become a cinematic experience.
