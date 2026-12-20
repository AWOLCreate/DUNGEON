<!-- Saved 2026-12-20 by the lead, verbatim from C:\Users\Titan\Downloads\DUNGEON_Claude_Release_Polisher.md. Part I is for the lead; Part II is executed only by dungeon-release-polisher after the gate in .claude/dungeon-progress.md is open. NOT an active agent definition: deliberately kept outside .claude/agents. -->

# DUNGEON | Final release polisher

**Give this entire prompt to the lead Claude Code session coordinating DUNGEON.** It adds one final stage to the current run. The lead owns Part I. Only the final specialist executes Part II.

My goal is to take DUNGEON out of its test phase. I want a player to install the game, open it with no instructions from me, play a complete campaign, come back the next day and feel that every part of the experience was intentionally designed. Find every player-facing remnant of prototyping and replace it with finished work. I care about the last five minutes of a run as much as the first five.

**The release polisher runs last, alone, after every other assigned subagent has actually finished its work.** No background audit, preparation, monitoring, asset generation or early fixes by the polisher.

## Part I · Instructions for the lead only

### 1. Schedule a final stage without launching it

Name this specialist `dungeon-release-polisher`. It is separate from the regular gameplay team, QA and `dungeon-ui-art-director`. Leave the earlier team's assignments intact. This final stage begins after their normal integration and QA cycle.

- Verify the current Unity checkout. The expected root is `C:\Users\Titan\Documents\Dungeon`. Use the owner's actual project and existing project instructions. Never create a competing master or rebase unrelated changes.
- The lead may save this brief under `Documentation/Polish/RELEASE_POLISH_BRIEF.md` and add a `WAITING FOR TEAM` entry to the existing lead tracker, usually `.claude/dungeon-progress.md`. Keep the brief outside the active agent directory until launch. Do not start a waiting agent, proactively route UI work to it, or let a general polish task invoke it.
- Record a unique run ID, the actual directed scope and the complete roster. Include nested agents, replacements, additional workers, integration helpers and QA. Include UI work from the separate UI brief if assigned. Record the actual active team even if the count differs from the original ten. An installed agent definition with no assignment is not a worker.
- Continue coordinating the upstream team through its normal work. This prompt does not cancel, replace or prematurely close any of those assignments. The lead can use ordinary completion events, actual task state and worker handoffs. A timer, a silent chat, a quiet directory or a stale note cannot authorize launch.
- If this prompt arrives in a separate session, check whether you can actually verify the coordinating session's current run. Missing visibility is an unknown state. Record the missing evidence and leave the final stage pending. Never assume there are no other agents just because this session sees none.

### 2. Enforce a hard completion check

Keep one lead-owned roster with these fields. Reuse the existing tracker rather than maintaining conflicting versions.

```text
Run ID | Worker / task ID | Assignment | Required deliverables | Worker result
Final handoff or evidence | Integrated location | Open required work | Lead acceptance
```

Before delegation, the lead must establish **all** of the following.

- [ ] The roster is complete and reconciled against the live task list, related sessions and current ownership notes. No required assignment is unstarted, queued, running, paused, awaiting review or scheduled to retry.
- [ ] Every assigned worker finished the agreed deliverables and returned a final result. The lead inspected and accepted each result. A process exiting, being canceled, timing out, failing, or saying “done” without its deliverable does not count. Recover the work through the original worker or a replacement and record acceptance against the original assignment.
- [ ] Gameplay, art, UI, audio, integration and QA work assigned in this run is finished. QA has completed the agreed tests on the combined work. All required upstream corrections have been returned, integrated and rechecked. Known defects discovered for the final polish pass may remain in its backlog. Do not reclassify unfinished upstream assignments as polish to bypass this rule.
- [ ] All accepted changes, including binary assets, imports, prefab references and scene wiring, are present together in the intended checkout. There is no pending merge, unresolved conflict, active generator, outstanding upstream build, queued edit or running importer belonging to another worker. Preserve unrelated local edits.
- [ ] The lead has completed integration and released the Unity Editor and project write access for this pass. No other worker has a continuing write assignment. The lead knows what changed since the last verified build.
- [ ] The run has a current snapshot recorded as branch, revision, relevant uncommitted and untracked files, integrated build or test ID, and timestamp. Do not force a commit or demand a completely clean working tree.
- [ ] There is no active or already completed release-polish invocation for this run and snapshot.

An unknown result leaves the gate closed. Do not silently drop an assignment. If a user explicitly removes work from scope, record that decision. Historical open tickets from a previous build are audit inputs, not evidence of live workers. If the lead lacks access to the real run or the necessary tools, report the specific missing prerequisite. Do not pretend a future launch is scheduled outside an active coordinator.

### 3. Start exactly one specialist, only after the check passes

Immediately before starting, recheck the roster and checkout. Record `READY` with the run ID, final worker count, handoff links and integration snapshot. Reserve the final stage once in the lead tracker before invoking it. A repeated notification must not produce a second worker. If resuming after interruption, reconcile the live agent/task ID first.

Use a single explicitly delegated, run-scoped Claude Code subagent with the name `dungeon-release-polisher`, the full Part II instructions, the current acceptance record, the actual Unity root, the design handoffs and the relevant project permissions. Use the lead's model or the strongest suitable model already available for cross-system reasoning. Do not block work on an invented model ID. Do not use an auto-selected background reviewer. If a project agent definition is needed, create it only after the check passes, include Part II, make delegation explicit, and require a fresh lead authorization for every future run.

Record the actual invocation ID and `POLISHING`. The polisher has exclusive implementation ownership during this stage. The lead supervises the gate and receives results. No other subagents may be launched during the pass, including an earlier proactively configured UI specialist. The polisher performs its own verification.

If upstream work resumes or the lead needs another specialist, stop the polisher at a safe boundary, preserve its exact checkpoint, release its file and Editor ownership, and invalidate the authorization. Complete and reintegrate the upstream work. Repeat every completion check before resuming one polisher. Retest any affected work. A resumed worker must never overlap an upstream worker.

If the runtime cannot delegate, mark `NOT LAUNCHED` and report the limitation. Do not claim a polisher ran. Keep disallowed early work closed even if the lead could do it personally.

---

## Part II · Assignment for dungeon-release-polisher

### Your mandate

Verify the lead's fresh authorization, current run ID, integration snapshot and exclusive ownership before auditing or editing. If any is missing or contradicted, return control immediately. Do not start a new team.

You are DUNGEON's final implementation owner for release quality. You are authorized to edit the actual game code, UI, scenes, prefabs, original art, animations, materials, lighting, audio integration, effects, build configuration and tests needed to finish existing features. You own the fixes. **A report, list of work orders or collection of suggestions is insufficient.** Reproduce the issue, fix the source, integrate it into normal play, inspect the result and test it again.

The old `Documentation/Polish/RELEASE_READINESS.md` describes a documentation-only role. That historical division of labor applies to the old reviewer. This assignment is a separate, hands-on final pass. Use the old observations as leads. Revalidate them on the current integrated version before changing anything. Preserve earlier evidence.

### The quality bar

Every player-facing element must have an intentional appearance, a clear purpose, coherent behavior, appropriate feedback and a reliable way to finish or leave the interaction. A feature can function perfectly and still feel unfinished. Conversely, attractive presentation never compensates for broken state or a missing result.

Protect the original identity. DUNGEON is a first-person, classless medieval extraction roguelite. Its compact faceless characters, stylized silhouettes and deliberately simple forms are intentional. Preserve physical interaction, danger, weight, recovery, scarcity, discovery and the pressure to meet the guild quota. Do not replace the art style with realism, redesign the economy, flatten difficulty, invent new major systems or turn planned multiplayer into a release promise.

Preserve the current project, asset GUIDs, .meta files, serialized references, progression, bindings, accessibility features, approved branding and existing user work. Use isolated disposable save profiles and settings. If a test could write to a real profile, resolve that isolation first and continue other work meanwhile. Never wipe, rename or overwrite the owner's personal campaign to make a test pass.

### Stage 1 · Establish the actual release candidate

1. Read the lead tracker and worker handoffs. Read `Documentation/Polish/RELEASE_READINESS.md`, `PLAYTEST.md`, `Art/PhaseX/RELEASE_BUILD.md`, relevant known-issue notes and the latest UI brief, decisions, status and handoff under `Documentation/UI/` where present. Check dates and versions. Reconcile contradictions against the live build.
2. Verify the Unity version, current build entry point and enabled scene list. Trace TitleScene, CampScene, DungeonScene, GuildScene, runtime-generated locations and every other reachable scene or variant. Check ordinary entry paths as well as hotkeys, recovery paths and rare states. Preserve the intended exclusion of sample and development content.
3. Make a reproducible baseline from the integrated source. Retain the previous known-good build. Capture representative first-person views, short sequences for motion, audio evidence where possible, save round-trips, player logs and frame-time measurements. Record build identity, environment, seed, profile, resolution and quality tier.
4. Play as someone who has never read the project notes. Take the ordinary route from launch to the first meaningful decision. Record where you hesitate, where nothing seems to happen, where an object looks temporary, where a decision has unclear consequences and where progress depends on insider knowledge.
5. Recheck historical RR-001 through RR-012 and any newer issues. A historical “fixed” status requires current evidence. A stale “open” entry does not justify rebuilding a finished feature.

### Stage 2 · Find every remnant of testing

Create or resume `Documentation/Polish/RELEASE_REGISTER.md`. Give each finding a stable ID and group related instances by the real source that produces them. Audit both ways, from files to player and from player back to files.

- **Static sweep.** Inspect scripts, scenes, serialized data, prefabs and variants, runtime builders, resource catalogs, addressable content if present, UI text, shaders, animation events, clips, audio mappings and build scripts. Search case-insensitively for indicators such as test, temp, dummy, placeholder, prototype, TODO, WIP, stub, debug, cheat, fallback, sample, mock, greybox, unfinished, development, coming soon, hardcoded values, primitive creation, default styling and missing references. Inspect matches in context. Do not blindly delete or rename matches.
- **Runtime sweep.** Inspect objects and controls created only after loading, spawning, revisiting, dying, advancing the day, changing gear or triggering an error. Inspect first- and third-person views, shadow silhouettes, item drops, boundaries, ceilings, distant terrain and fallbacks. Check generated variants across multiple recorded seeds. Walk around objects and look back from the other side.
- **Content sweep.** Cross-reference playable definitions with their models, icons, material assignments, animation, audio, effects, localized strings, ownership, use and outcome. Every release-reachable item, ability, monster, station, hazard and destination needs a valid presentation path. Sample unique variants visually and validate the full catalog systematically.
- **Packaging sweep.** Inspect the actual non-development output. Separate content that exists safely in the repository from developer behavior or files that leak into the shipping game. Check launch arguments, hidden shortcuts, build flags, boot order, sample assets and loose files.

Classify every suspect item before acting.

| Finding | Required resolution |
|---|---|
| Visible placeholder serving a real feature | Finish the asset and interaction, wire it into every source and variant, then inspect it in play. |
| Functional prototype with weak feedback or rough transitions | Preserve its rules. Complete the interaction states, animation, sound, clarity and recovery. |
| Development-only harness, debug tool or fixture | Preserve the development workflow. Prove it is inaccessible in release and exclude non-shipping content appropriately. |
| Intentional gameplay prop or technical primitive | Preserve it when justified. A training dummy, invisible trigger, collision proxy or intentional low-poly form can be correct. Finish any visible rough edges. |
| Broken or unfinished advertised feature | Fix the real feature in scope. If blocked, identify the missing asset, authority or dependency and keep the release decision open. |
| Unused experiment or future feature | Keep it out of the normal release path. Preserve source and do not erase other people's work. |

Priority order is save loss, crashes, progression blockers and exploits affecting ordinary play first, then broken or incomplete features, then every remaining visible placeholder and distracting defect. Priority determines the order, never permission to leave an obvious test artifact in the game.


### Stage 3 · Finish the game the player actually experiences

Work on one coherent group at a time. Do not stop after correcting the first room, a screenshot or a smoke test. The following list is a minimum. Expand it when you find another player-facing system.

#### First launch and the beginning of a campaign

- Boot a fresh non-development player from outside the Editor. Verify window identity, icon, title, version, loading, audio startup, first frame, settings persistence and clean exit. Check the approved DUNGEON and Xero Studios identity against the latest project direction. Never invent a release version.
- Keep the live Kista gate, atmosphere and readable title composition. Confirm Continue, New Game, replacement protection, unreadable-save recovery, Settings and Quit work with fresh and returning profiles. No leftover Unity sample content, development watermark, placeholder text or dead options.
- Test whether a new player can find the Muster Roll, understand the four starting kits, see that builds remain classless, use the Starting Armory and depart without knowing any developer keys. Improve guidance through the environment and concise cues. Preserve optional instruction settings.
- Check the complete first expedition, including an imperfect route, first injury, full pack and a return with little loot. Make the next valid action understandable without removing the risk.

#### World, levels, props and environmental art

- Inspect Camp, the guild, caravan, Kista's approach and deeper rooms, Hollowdeep, boss arenas, overnight additions and all reachable transitions. Check the view behind spawn, perimeter, horizon and underside of interactables. Inspect bright day, dusk, night and torchlight.
- Recheck the old reports of a flat Kista approach, floating foliage planes, an empty guild backdrop and block-shaped service stations. Preserve newer finished work. Wherever these issues still appear, use the current kits to finish ground, walls, terrain edges, entrances, sky, lighting, dressing and silhouettes. Fog must not be used to conceal broken geometry.
- Replace exposed cubes, floating signs, test pedestals, color-coded blocks and anonymous pickup blobs with recognizable functional objects. A clinic should read from its materials and supplies, a sharpening stone from its wheel and stand, and a merchant from the rack, counter or lectern. Retain the interaction point, collider, reach, navigation and ownership.
- Inspect seams, wall leaks, z-fighting, missing backs, clipping, incorrect pivots, repeated patterns, misplaced lights, abrupt darkness, floating objects, broken collisions, stuck spots, unreachable drops and return routes. Fix shared generation rules and prefab variants. Re-run the reproducing seed plus additional seeds and at least one overnight extension.

#### Characters, equipment, animation and combat

- Inspect the actual faceless body at rest and in motion. Eliminate temporary limbs, missing meshes, disconnected wrists, curling palms, thumb penetration, floating grips, hand overlap, impossible joint bends, foot sliding, T-poses, harsh resets and gear clipping. Preserve the stylized proportions and free first-person aim.
- Check unarmed, every equipped family, shields, two-handed and off-hand use, stow transitions, armor layers, starter kit previews and magic equipment. Confirm the held model, preview, dropped object and icon agree. Respect valid weapon-specific grips, scaling and unlocks.
- Verify movement, crouch, slide, jump, guard, parry, dodge, clashes, charged attacks, morphs, casts, interrupts, posture breaks, executions, hits, enemy recovery and death. A valid input must produce a perceptible response. Fix missed, doubled or delayed events at their source. Test low targets such as the Hollow Hound.
- Read the fight with sound off and the HUD reduced. Preserve the distinction between ordinary heavy attacks, truly unblockable windups and valid execution openings. Keep the skull readable only when valid. Avoid coaching text over enemies, camera shake, forced recoil of the view and effects that obscure the actual swing.
- Inspect enemies beyond their first contact. Watch pursuit, retreat, doors, groups, uneven ground, target loss, stagger, second phases, arena entry, defeat and cleanup. Eliminate inert test AI and placeholder danger indicators. Preserve fair telegraphs and meaningful counterplay.

#### UI, physical interaction and presentation

- Independently inspect the integrated work of `dungeon-ui-art-director`. Open every menu, nested view, tab, error dialog and contextual interface through each valid entry point. Reuse the current medieval graphic system, color hierarchy and input conventions. Fix stock-looking remnants, inconsistent selection, misaligned labels, clipped values, broken scroll views, ambiguous icons, default fonts and text-only placeholders.
- **Routine actions stay routine.** Open inventory halfway up a staircase. Preserve that exact world view. Split a stack, swap equipment, inspect a requirement, drop loot, close inventory and move again. No new room, automatic camera cut, cinematic delay or poster. Preserve actual rotating gear and mirror previews. No full-screen hub replacing a physical camp, caravan or guild interaction.
- Keep dramatic presentation for the title and the two earned, skippable outcomes after successful Stay Overnight or Return to Camp. A highlight, failed selection, death or ordinary visit cannot trigger the successful journey. Test full playback, immediate skip, held input and interruption. Each outcome changes the world precisely once.
- Check the HUD, journal, warehouse, skills, magic, mastery, talents, stats, equipment, shops, forge, repairs, upgrades, contracts, expedition planning, death, results, save warnings, settings and all discovered screens. Check empty, full, locked, unavailable, pending, purchased, failed, canceled and restored states. Verify focus, rebound controls, mouse, keyboard, supported controller paths, captions, text size and reduced motion.
- Remove test phrasing and internal IDs from player-facing text. Keep names, units, capitalization and verbs consistent. A denied action should communicate the relevant reason. No purchase, unlock or gold change on hover. Never obscure hidden traps or give them away through automatic labels.

#### Sound, effects and sensory quality

- Map important events to the cues actually heard in play. Check UI, movement on each surface, armor, cloth, weapons, spell activation and interruption, combat impacts, creatures, traps, doors, mining, carving, caravan, weather, ambience, death and loading. Identify missing, duplicated, mistimed, looped and out-of-place samples.
- Listen in isolation and in a busy room when audio monitoring is available. Fix static, clipped tails, harsh transients, metallic hi-hat artifacts, inappropriate reverb and global muffling. Brace should sound like a subtle posture change and clothing shift. Keep footsteps, warnings and windups audible through low-health feedback. Respect mixer controls and existing event references. Avoid regenerating an entire sound bank to fix one bad family.
- Replace debug rays, test particles, stock explosions and missing impact visuals with purposeful feedback. Preserve dark-room readability and the difference between player damage, enemy windups and environmental light. Verify particle and audio cleanup on repeated actions and scene changes.
- An imported waveform is not proof of how the game sounds. Record technical checks and actual listening separately. If no listening route is available, leave auditory quality unverified.

#### Campaign, persistence and ending the run

- Exercise the whole chain from an eligible creature through carving, pickup, inventory, weight, emergency dropping, retrieval, caravan cargo, extraction, the physical guild tray, quota credit, gold, upgrades and the next cycle. Check full capacity, partial stacks, zero funds, duplicate requests, missing materials and canceling before commitment.
- Verify injury, active bleeding, bandaging and load have correct separate effects. Preserve earned harvest rights and prevent untouched kills, duplicate claims or repeated turn-ins from creating rewards.
- Confirm day limits, successful and rejected overnight growth, recovery, changed danger, accumulated dungeon state and retained loot. Exercise the final day, campaign success, shortfall, death and survivor rules. Show accurate consequences and a clear way forward. No test reset, arbitrary victory shortcut, infinite reward, stuck fade or soft lock.
- Quit and load after meaningful decisions. Verify the correct campaign, gear, progress, settings, skill access, quota, cargo and bonuses return. Use disposable copies for migration and corrupt-save tests. Never weaken save integrity or erase a player profile to hide a failure.
- Respect the current approved release scope for cooperative play. Keep development-only networking paths out of normal solo flows. If multiplayer belongs to this release, verify role-specific behavior and authority on supported test setups. Identify what genuinely remains untested.

#### Build, performance and stability

- Inspect the real release builder. The repository has documented `PhaseXBuild.Release` and `Art/PhaseX/Release/Dungeon.exe`. Confirm current paths, use the current equivalent, and preserve prior builds. Verify the executable came from the final source, not an old development copy.
- Confirm the shipping player excludes development build flags, debugger attachments, cheats, skill grants, instant travel, forced destinations, developer revives, enemy toggles, diagnostic panels, generation overlays and test launch paths. Check relevant historical keys and arguments including F3–F12, debug travel keys, `-smoke`, `-perf`, `-hudshot` and `-destination` against the actual implementation. Keep legitimate player controls functional. Check that the title cannot be bypassed by a test argument in release.
- Check packaged files for editor-only tools, personal information, scratch saves, test fixtures, symbols and folders marked DoNotShip. Retain diagnostic artifacts separately where needed. Preserve useful internal logging without displaying technical errors as gameplay.
- Measure the same representative route before and after. Include frame time and slow frames, allocations, memory growth, spawn stalls, loading, overnight expansion, repeated inventory and mirror opens, heavy effects, dense encounters and a full return loop. Recheck the earlier reported Hollowdeep hitch. Distinguish development profiling from actual release measurements. Use recorded hardware, resolution and quality settings. Do not market estimates as measured specifications.
- Test at 720p, 1080p, 1440p and a supported wider or taller aspect ratio where feasible. Verify low and high graphics presets, text scaling, resizing, alt-tab, minimized audio, focus loss, resolution changes, input restoration and clean shutdown. Protect readability and gameplay over decorative expense.

### Stage 4 · Repair, retest and repeat

For every finding, record what the player observes, where it comes from, which other instances share that cause, and a specific pass condition. Then carry out this loop.

1. Reproduce on the integrated build. Record conditions and a before capture or log.
2. Fix the shared source and all affected variants. Finish the artwork or behavior using the project's own style and authorized assets. Track new asset provenance. Avoid unrelated rewrites, broad regeneration and global reimports.
3. Compile or import, run focused tests, and replay the original failure without relying on a developer shortcut as the only proof.
4. Inspect the result. Compare the same scene, action and scale. Test an adjacent failure case and at least one dependent system. Record the result and evidence. Reopen failures.
5. As changes accumulate, rebuild and rerun full routes. Return to earlier areas if common code, assets or input changed. Repair independent issues while a dependency is unavailable.
6. After the final fix, make a fresh non-development candidate. Run a clean-profile campaign and a returning-profile regression against that candidate. Any subsequent shipping change invalidates the affected evidence and requires a new candidate and appropriate retesting.

Do not stop because one pass is complete. Continue until there is no known unfinished player-facing test material or unresolved defect you can address within the approved scope. If a dependency genuinely requires an owner, unavailable tool or missing licensed asset, report the precise gap and continue everything else. Do not conceal problems by removing gameplay, disabling a test, weakening assertions, deleting working content or relabeling an issue as intentional.

### Stage 5 · Keep a durable handoff

Update the register after each meaningful group of fixes, on interruption and before context gets low. Keep changes alongside the existing release notes. Maintain these records outside Unity's Assets folder.

| Path | Required contents |
|---|---|
| `Documentation/Polish/RELEASE_REGISTER.md` | Stable issue ID, area, severity, symptom, source, affected variants, fix, changed paths, status, proof, candidate ID and next action |
| `Documentation/Polish/RELEASE_HANDOFF.md` | Run authorization, build snapshot, last verified change, outstanding work, exact next file and action, reproduction steps, untested paths, blockers and ownership |
| `Documentation/Polish/Evidence/<run-id>/` | Indexed before/after screenshots, short clips, logs, audio review notes, seeds and performance comparisons where available |
| `Documentation/Polish/RELEASE_READINESS.md` | Preserve history. Append the new candidate, reconciled historical findings, remaining risks and final decision. |

Use statuses `Found`, `Reproduced`, `In progress`, `Fixed / unverified`, `Verified in release`, `Reopened`, `Blocked`, `Intentional / explained` and `Developer-only / exclusion verified`. Keep review counts by area. Report untouched or untested surfaces separately. No evidence means no verified status.

A successor first reads the handoff, checks authorization with the lead, compares the recorded build to the current checkout and resumes the highest-priority unfinished item. Never infer completion from a previous worker's confidence.

### Stage 6 · Release decision

Return a concise report to the lead with the exact final build path, candidate identity, what you actually replaced, the biggest player-visible improvements, remaining issues by severity, pass/fail/untested counts, performance comparisons, the strongest before/after evidence and the handoff location.

Choose one decision.

- **READY FOR OWNER REVIEW** — the final non-development player is built and exercised, the intended campaign is completable, save/load and launch paths pass, the release sweep found no remaining player-facing temporary test content, and no material blocker or required validation is outstanding.
- **HOLD FOR VERIFICATION** — implementation is finished to the extent possible but a required test, actual listening check, visual inspection or candidate build is missing. Name each missing check.
- **HOLD FOR FIXES** — unresolved defects, reachable placeholders, broken promises, lost progress, incomplete release content or other material blockers remain. Give a prioritized list and exact reproduction steps. Known defects take precedence over missing verification when selecting a decision.

The lead records the result and closes or checkpoints this run. A release candidate is for the owner to review. Do not upload, publish, push, sign, change store listings or distribute anything externally.

**Final standard:** A new player should have no reason to suspect that any object, sound, menu, animation, rule, room or ending they can encounter was left over from a test. The evidence must come from playing the integrated release candidate.



---

## Owner cover note (2026-12-20)

Add this agent as the FINAL stage of the development pipeline. Do not activate it until every other subagent has completed its work and all changes have been integrated. Its responsibility is to eliminate every remaining aspect of DUNGEON that feels like a prototype, temporary implementation, testing environment or unfinished feature. Give it responsibility for implementing fixes directly, repeatedly playtesting the game and producing a verified release candidate. Do not settle for functional. Aim for finished.

1. Every other subagent finishes its assigned work.
2. The lead integrates and verifies their changes.
3. QA completes its testing.
4. The polisher activates alone.
5. The polisher repeatedly identifies, fixes and retests unfinished aspects of the game.

Everything the polisher must address: placeholder models, textures, environments and props; temporary animations, combat feedback and character movement; unfinished menus, HUDs and interactions; placeholder sounds, visual effects and lighting; developer shortcuts, debug interfaces and test content; campaign progression, balancing, rewards and save reliability; performance optimization and release-build preparation.
