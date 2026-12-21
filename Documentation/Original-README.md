# Ashfall Survivors — Unity starter

**Purpose:** a playable engineering greybox to start building the PRD in controlled phases. This is not a release-ready game or a finished art build.

## Current phase: Phase 2 — stable gameplay foundation (in progress)

Phase 1's playable greybox loop is in place. The next engineering pass adds a data catalog and pooling while retaining the prototype presentation:

- Fixed angled camera follow and player boundary clamp.
- Keyboard movement for editor testing and on-screen virtual joystick for touch with single-finger ownership, Android landscape orientation and notch/system-bar safe-area layout.
- Six prototype weapon behaviors: projectile, directional strike, target-centered blast, orbiting shards, chaining hit, and delayed ground explosion. New weapons can appear as level-up choices.
- Distinct enemy roles use different combat behaviors plus reusable role accents (armor, crests, staff/runes) for swarm/fast/heavy/ranged/special/elite silhouettes; ranged bolts, special telegraphed ground hazards and elite radial volleys; attack wind-up is signaled with a color cue.
- XP drops, collection magnet, level progression and a three-choice upgrade pause.
- Prototype main menu, one-stage selection, two-survivor selection with saved choice and distinct base stats/starting passives, a five-step first-run guide, joystick-sensitivity, reduced-camera-shake and haptic-feedback settings.
- Scrollable field guide for weapons/evolutions, passives, enemies, survivors and achievement progress.
- Prototype health/XP HUD, damage flash and optional impact shake/haptics, timer, boss bar, pause/resume (including focus-loss pause), and results panel with restart/main-menu navigation.
- Audio routing for a generated ambient bed and procedural placeholder cues for UI, weapons, impacts, pickups, level-ups, damage, Ashfall and run results; music/SFX volumes persist in Settings. These synthesized cues and pooled primitive particle bursts are integration placeholders, not release-quality authored audio/VFX.
- Timed Ashfall warnings/surges that increase enemy movement pressure, bias elite/special spawns, boost XP from kills during the surge, and grant catalog-configured shard rewards for completed surges.
- A five-minute timer that introduces a two-phase prototype boss with telegraphed ground slams, fan volleys and radial bursts; defeating it ends the run in victory.
- A ScriptableObject content catalog with two survivor records, six weapon definitions, six enemy-role definitions, six passive stat upgrades, five weapon-acquisition offers and stage/Ashfall tuning.
- Thirteen source low-poly OBJ meshes (Mara, Bram, six enemy roles, the Ash Warden and four arena prop types) with MTL materials, loaded from `Resources` for survivor previews, gameplay actors and landmarks; generated reproducibly by `Tools/generate_lowpoly_models.py`.
- Data-driven upgrade drafts with unique eligible choices, per-upgrade caps, displayed ranks, queued multi-level choices, new weapon acquisitions, and two passive-gated weapon evolutions (three-shot Ashstorm and broad-sweep Last Rite).
- Reuse pools for enemies, player projectiles, ranged-enemy projectiles, XP drops, Ashfall hazard rings and prototype hit/death/pickup/surge/boss particle bursts.
- Offline-first local JSON save (schema v3) with recovery backup, future-schema quarantine, record sanitization/deduplication, run totals, boss clears, Ashfall counts, tutorial state, achievements, Ash Shards and permanent upgrade ranks.
- Post-run reward/spend loop: catalog-configured provisional reward starts at one shard per enemy defeated, 50 for a boss clear and 8 per completed Ashfall Surge; the results screen can buy permanent health, damage, movement, XP or shard-reward bonuses for future runs.
- Editor menu commands to create/update the prototype scene and catalog asset and validate content references, plus `python3 Tools/validate_project.py` for offline static preflight of C# delimiters, catalog IDs/references, scene/catalog/build-settings GUID wiring, input axes and the run/save API wiring.

**Still incomplete:** the six weapons and enemy roles have early prototype behaviors; the two evolutions are functional greybox transformations, but all need tuning, animation and production VFX/audio. Passive/economy values need balance validation; the boss needs playtested timing and rewards; production menu/character presentation, stage expansion, save migrations beyond schema v3, and production art/audio remain; the current synthesized audio is integration-only placeholder content. The catalog is a data foundation, not a claim that all listed content is release-ready.

**Art-production warning:** player/enemy actors now use generated low-poly OBJ meshes, but those meshes and their MTL colors are procedural source assets, not commissioned/approved final art. Arena environment and props, weapon VFX, particles and interface styling still use primitives/basic UGUI. The art pass remains incomplete and does not yet meet the PRD's commercial art-quality requirement.

## Open the project

1. Install **Unity 6.0 LTS** with Android Build Support (SDK/NDK and OpenJDK modules). The starter is configured for editor version `6000.0.40f1`; a newer Unity 6 LTS can migrate it if needed.
2. Open the `AshfallSurvivors` folder in Unity Hub and allow package resolution.
3. Open the included `Assets/Scenes/AshfallPrototype.unity`; it contains `GameBootstrap` and references the included catalog asset. From Unity's top menu choose **Ashfall Survivors → Create Prototype Scene** to regenerate the scene/catalog from code defaults and ensure the scene is registered for builds/restart.
4. Optionally choose **Ashfall Survivors → Validate Content Catalog** and check the Console for errors.
5. Press Play. From the main menu, choose a survivor if desired, then enter the stage. Use WASD/arrow keys in the editor or the on-screen joystick on a touch device; weapons attack automatically.

The code builds the temporary arena when Play begins; it does not write those generated objects back into the scene. This keeps the greybox easy to replace and avoids shipping generated primitives as authored assets. If you prefer manual setup, create an empty scene, add `GameBootstrap` to an empty GameObject, save it and add it to the build scene list.

## Project structure

- `Assets/Ashfall/Runtime/Core` — prototype bootstrap, object pools, run lifecycle and audio routing
- `Content` — ScriptableObject catalog and gameplay data
- `Player` — movement, health and camera
- `Combat` — six prototype weapon archetypes and pooled projectile
- `Enemies` — enemy controller, ranged projectile and spawner
- `Progression` — XP drops, level system and capped upgrade drafts
- `World` — Ashfall surge state and pooled particle burst feedback
- `UI` — prototype front end, HUD, joystick, upgrade and result panels
- `Documentation/PHASE_PLAN.md` — staged production plan and acceptance gates
- `Documentation/QA_CHECKLIST.md` — Unity import, combat, save and Android checks (not yet passed)

## Important status and limitations

- This workspace does not contain the Unity Editor, so the project has **not** been imported, compiled, profiled or run on an Android device here. Treat Unity compilation and playtesting as the first verification step after opening it.
- The current pass is a single-scene combat greybox with prototype main-menu/character-selection screens. It does not yet include polished 3D survivor previews, production-quality weapons/enemies/passives, stage selection, full audio, analytics, localization, accessibility options, device-tier quality settings or final models/animations/materials/VFX/SFX.
- Damage/rates and encounter timings are provisional. Use playtests to tune them; no balance or performance claims are made.
- `PlayerController` uses Unity's legacy `Input` axes as an editor fallback. Verify **Active Input Handling** is set to `Both` or `Input Manager (Old)` if keyboard movement is unavailable. Touch joystick input uses EventSystem pointer events.
- Combat enemies, projectiles and XP use pools, but terrain, telegraphs and orbit visuals still use runtime primitive creation. Phase 2 must measure peak counts, define pool overflow behavior and extend pooling to transient VFX before content expands.

See `Documentation/PHASE_PLAN.md` for the recommended build sequence and gates. Do not start production art until core controls, readability and run pacing pass a device playtest.
