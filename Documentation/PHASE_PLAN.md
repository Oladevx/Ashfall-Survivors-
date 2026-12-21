# Ashfall Survivors — phase-by-phase production plan

## Guiding rule

Build a **small, testable vertical slice first**, then expand content. Do not attempt to make the whole PRD at once. Each phase ends with a playable build and a gate; do not proceed if the gate fails. Prioritize input feel, combat readability and mobile stability over asset count.

## Phase 1 — playable greybox (starter delivered)

**Goal:** prove the core minute-to-minute loop in a genuine 3D scene before investing in final assets.

Included: movement, camera, one automatic projectile weapon, basic chasing enemy, XP, choice pause, minimal upgrades, Ashfall warning/surge, timer and prototype boss arrival.

**Exit gate:** Unity import and compile cleanly; Android touch movement is responsive; a complete five-minute attempt (or controlled accelerated test) can be played without soft-locks; level-up pause/resume, death and boss victory work; combat is readable with a crowded screen. Record device, frame rate and defects rather than guessing.

**Known gap before gate:** this repository has not been run in Unity yet. Import/compile is the first required validation.

## Phase 2 — stable gameplay foundation (in progress)

**Implemented in this pass:** a ScriptableObject catalog for survivor, weapon, passive, enemy-role, upgrade and stage/Ashfall records; a starter weapon and survivor are read from catalog data; all six weapon archetypes have prototype runtime attacks and can be drafted as new weapons; two passive-gated evolutions transform Cinderbolt into a three-shot Ashstorm and Gravecleaver into a broad-sweep Last Rite; enemy roles now include ranged bolts, telegraphed special hazards and elite radial volleys; the boss has a two-phase telegraphed slam/fan/radial pattern set; Ashfall surges increase enemy pressure and XP yield, bias special/elite spawns and award configurable shards after completion. Pools cover enemies, player shots, enemy shots, XP drops, Ashfall hazard rings and runtime particle burst emitters for hit/death/pickup/surge/boss feedback. Thirteen reproducibly generated low-poly OBJ actor/prop meshes are included under Resources and loaded into survivor previews, pooled enemies and arena landmarks; they remain interim art pending the final art pass. Upgrade drafts filter capped entries, avoid duplicate offers, show ranks, support weapon acquisition and queue multiple level-up choices. A local v3 JSON save with backup/recovery, run rewards, tutorial state, persistent achievements and permanent upgrades is wired into the result screen. A prototype main menu, one-stage selection, persisted two-survivor selection, a five-step first-run guide with completion/skip state, scrollable field guide, sensitivity/accessibility/audio settings, and run-again/main-menu navigation are wired through scene transitions. Android landscape orientation and dynamic screen safe-area layout are applied to both front-end and gameplay UI. Runtime audio routing now generates a low-volume ambient bed and placeholder gameplay/UI cues; final authored audio is still required. A bootstrap-only `Assets/Scenes/AshfallPrototype.unity`, default `AshfallContent.asset`, stable script/asset GUIDs, build-scene registration and legacy keyboard input axes are now included; the Editor command can regenerate/merge defaults, and the validator checks catalog references and numeric guardrails.

1. Convert remaining tuning values and spawn schedules to assets; validate catalog IDs and references at editor time.
2. Separate run state, combat, content definitions, UI presentation and persistence; replace remaining scene lookups with explicit references/events.
3. Extend pools to VFX/damage feedback and set measurable pool capacities/overflow behavior.
4. Replace immediate enemy contact damage with authored, telegraphed attacks and invulnerability feedback; add role-specific ranged/special/elite behaviors.
5. Build a real 5-minute encounter curve: onboarding pressure, elite introduction, Ashfall warning/surge, boss warning, boss phases, results. Tune by playtest.
6. Add deterministic upgrade offer validation (no duplicate cards, max-level filtering, mutually exclusive/evolution conditions, offer queue for multi-level XP).
7. Add basic automated edit/play-mode tests for XP thresholds, damage, caps, boss lifecycle and run-state transitions.

**Exit gate remains open:** an offline static preflight now checks C# delimiter balance, catalog IDs/references and run/save API wiring (`python3 Tools/validate_project.py`), but Unity import/compile, runtime and Android touch testing have not yet been performed. The script is a smoke check, not a compiler or test suite. Do not call this phase complete until those checks pass.

**Exit gate:** repeatable run loop, no critical state bugs, bounded allocations/object counts under load, all upgrade choices valid, tuning data editable without code changes.

## Phase 3 — content-complete MVP systems

- Two mechanically distinct survivors (stats, starting weapon, passive, unlock conditions).
- Six weapons covering projectile, directional/melee, area, orbit, chain/pierce and ground-targeted behaviors.
- Six passives with levels; two weapon evolutions with visible/mechanical transformation.
- Six role-readable enemy archetypes, including elite; one bespoke boss with at least three clearly telegraphed patterns and a death/reward sequence.
- Ashfall states with explicit gameplay modifiers and counterplay; distinguish normal, moderate, severe and surge states. Add scalable particles/visibility/hazard behavior, warnings and rewards.
- One fully bounded stage; one clear completion condition and a results/reward flow.

**Exit gate:** every required MVP content item can be reached and tested; players can explain the warning/counterplay for major attacks and Ashfall hazards; no enemy/weapon role is visually interchangeable.

## Phase 4 — production presentation and UX

- Replace every placeholder with licensed, consistent 3D models, rigs, animations, materials, VFX and SFX; maintain provenance in an asset register.
- Finalize dark-fantasy art direction, palette, lighting, landmarks and boundaries while preserving gameplay visibility.
- Build splash, main menu, survivor selection with 3D previews, stage selection, collection/unlocks, settings, pause, level-up, boss HUD and results.
- Expand accessibility/readability settings (prototype reduced camera shake and haptics toggle are present); add text scaling and validate safe-area support across target devices.
- Establish LODs, material/shader budgets, texture limits, quality tiers and memory budgets for supported Android device classes.

**Exit gate:** no placeholder assets in the release candidate; UI tested at supported aspect ratios and safe areas; art is readable in motion on low-tier target hardware.

## Phase 5 — progression, offline reliability and release readiness

**Prototype groundwork now present:** local v3 JSON save with backup recovery, tutorial flags and achievement tracking, Ash Shards rewards, and five permanent result-screen upgrades. This does not pass the release gate; automated save-migration/corruption tests, full unlocks/achievements and device interruption testing remain.

- Local-first save schema with versioning, corruption recovery and migration tests; permanent upgrades, currency, unlocks and achievements/challenges.
- Define economy pacing from observed playtests; avoid fabricated retention targets and avoid making permanent upgrades mandatory to overcome skill checks.
- Add offline-first startup and save behavior; test airplane mode, app pause/resume, process kill and low storage.
- Android build signing/release pipeline, device matrix, crash logging/analytics only after consent/privacy approval, QA checklist and store-ready legal/age/privacy materials.
- Performance profiling: frame time, memory, thermal behavior, battery and crash-free runs across agreed devices. Tune target FPS and scalable VFX based on measurement.

**Exit gate:** release candidate passes functional, device, offline, save migration, performance and privacy checks. Set actual device support and numerical performance thresholds before certification; the PRD currently leaves them undefined.

## Architecture direction for Phase 2+

- **Domain/runtime:** `RunDirector`, `PlayerCombatant`, `EnemyAgent`, `WeaponRuntime`, `ExperienceService`, `UpgradeDraft`, `AshfallDirector`, `StageDirector`.
- **Data:** immutable ScriptableObject definitions for stats/behavior parameters; runtime instances hold mutable level/state.
- **Presentation:** pooled VFX/audio, animation events, HUD subscribes to state events instead of polling scene objects.
- **Persistence:** versioned local save service behind an interface; gameplay can run without network services.
- **Performance:** explicit target registry/spatial queries, pooled projectiles and enemies, bounded spawn budget, mobile quality tiers.
- **Testing:** pure logic tests for progression/balance rules plus play-mode tests for collisions, UI pause/resume and lifecycle.

## Recommended PRD decisions to lock before Phase 3

1. Confirm supported Android minimum OS/device tiers and target FPS/resolution. “Broad range” needs testable limits.
2. Choose a fail/victory run contract: the starter uses a 5-minute boss arrival and boss kill for victory; decide whether death before that still grants partial rewards.
3. Define the two survivors, six weapon/passive identities, two exact evolution recipes and enemy/boss names before final production asset commissioning.
4. Set a content rule for upgrade offer rarity, rerolls/banishes (if any), max levels and evolution timing.
5. Define what enhanced Ashfall rewards are and how a player opts to risk a surge; make warning time/counterplay explicit.
6. Confirm premium vs free-to-play, monetization boundaries and privacy requirements. Keep commerce out of the offline combat loop until this is decided.
7. Define analytics event list and consent/privacy review before adding tracking. Day 1/Day 7 are evaluation metrics, not implementation specifications.
