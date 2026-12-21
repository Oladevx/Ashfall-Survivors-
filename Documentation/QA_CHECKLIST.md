# First Unity import / manual QA checklist

This is a test plan, not a report that these tests have passed. Run it in the Unity Editor and on a landscape Android device before calling the greybox stable.

## Import and editor setup

- [ ] Open with Unity 6.0 LTS; resolve `com.unity.ugui` without package errors.
- [ ] Confirm every C# script compiles with no errors.
- [ ] Run **Ashfall Survivors → Verify Build Inputs** and **Run Isolated Smoke Test**. Do not regenerate the supplied scene.
- [ ] Run **Ashfall Survivors → Validate Content Catalog**; expect a pass with exactly six base weapon definitions plus two evolution targets, six passives, six enemy roles, two survivor records and two evolution recipes.
- [ ] Confirm the prototype scene is in the build scene list.

## Play-mode combat

- [ ] Press Play; confirm the illustrated menu, survivor cards and stage art have no missing-reference/font errors. Verify both animated survivor meshes in runs, all seven enemy/boss forms and near/far transitions.
- [ ] Open survivor selection; choose each survivor, return to menu and confirm the selected summary persists after a scene reload.
- [ ] Open stage selection and confirm the single MVP stage has the configured name/description.
- [ ] On a fresh save, enter the stage and verify the five-step tutorial; complete it and confirm it is not forced again. Repeat with Skip, then open How to Play manually.
- [ ] Browse all field-guide tabs; verify content wraps and scrolls without clipping or UI exceptions.
- [ ] Start as Mara and Bram; verify the selected survivor has the expected base stats and starting passive effect.
- [ ] Change joystick sensitivity in Settings; enter a run and confirm the input response changes.
- [ ] Toggle reduced camera shake and haptics; verify reduced shake lowers the hit-camera impulse and haptics only vibrate when enabled on a supported device.
- [ ] Verify ambient audio and UI/weapon/impact/pickup/level-up/Ashfall cues route correctly; adjust music/SFX volumes, reload the scene and confirm values persist. Check for clipping, excessive cue repetition and AudioSource exhaustion.
- [ ] Verify pooled hit/death/pickup/surge/boss particle bursts position correctly, clear/reuse under sustained combat, remain visible against fog and do not exceed the mobile particle budget.
- [ ] Enter the stage; confirm player/camera/HUD appear. Test WASD/arrow movement and the touch/simulated joystick; confirm the player stays in the arena. On multi-touch, verify a second finger cannot steal joystick ownership or release the first finger's movement.
- [ ] Check Shift/Run, Space/Jump and E/Dodge during joystick motion, pauses, wall collisions, arena edges, slam warnings and projectile volleys. Check dodging locks out for 1.6 seconds and cannot be chained through pause.
- [ ] Confirm automatic attacks select nearby enemies, projectiles collide and pooled objects return/reuse.
- [ ] Observe crowded melee enemies and terrain obstacles; verify steering separates units, routes around blockout props, preserves attack telegraphs when hit, and never pushes them outside arena bounds.
- [ ] Collect XP; confirm bar, level and upgrade choices update; no duplicate cards appear in a single draft.
- [ ] Pause from the HUD and with Escape; verify enemy movement, attacks and timer stop. Resume, restart and return-to-camp actions should behave distinctly.
- [ ] Background the app during a run and restore it; verify the run remains paused until explicitly resumed.
- [ ] Grant enough XP to cross multiple levels in a test; confirm each level-up choice is presented and time resumes only after the final choice.
- [ ] Check each weapon archetype: projectile, directional, area, orbit, chain and ground-targeted. Acquire one per run during testing if the offer appears.
- [ ] Raise Tempered Edge to rank 3 and acquire Cinderbolt; verify Ashstorm becomes an evolution choice. Repeat with Ashbound Vitality + Gravecleaver for Last Rite.
- [ ] Test all six role silhouettes and behavior cues; verify role accents reset correctly when pooled enemies are reused for a different role.
- [ ] Test special-enemy hazard warnings and elite radial volleys; confirm a player can move out of warning areas.
- [ ] In a test-only catalog copy, lower boss arrival time to a few seconds. Verify boss HUD, slam warning, fan/radial patterns, phase change near half health, victory and death paths.
- [ ] Lower Ashfall interval in a test catalog; verify surge telegraph, enemy pressure, surge XP boost, elevated elite/special spawn bias and per-surge shard reward after completion.

## Offline progression / local save

- [ ] Finish a run and verify the configured shard reward formula in the catalog is reflected in the wallet.
- [ ] Trigger first-run, boss, kill-count, level and Ashfall-surge achievements; confirm each unlocks once, grants its configured shard reward and appears in the Field Guide.
- [ ] Purchase each permanent result-screen upgrade; verify cost, rank, save, and effect on the next run. Confirm resource-gain ranks multiply run rewards according to catalog tuning.
- [ ] Use **Run Again** and **Main Menu** separately; verify the former begins gameplay directly and the latter returns to the menu without erasing progression.
- [ ] Stop and restart Play; confirm wallet and ranks persist locally.
- [ ] Load representative schema v1 and v2 fixture saves; verify known fields survive migration to v3, tutorial defaults are sensible, and new achievement/stat fields initialize safely.
- [ ] Test airplane mode; the prototype should start and complete runs without network access.
- [ ] Copy the save file aside, corrupt the primary JSON, and verify recovery from `.bak` without overwriting the good backup.
- [ ] Test an empty/corrupt save with no backup; confirm the game recovers to a fresh default save and logs a useful warning.
- [ ] Test a save with duplicate/invalid upgrade and achievement records; confirm values are sanitized/deduplicated without negative balances.
- [ ] Test a primary save with a schema version newer than the build, both with and without a valid backup; confirm unsupported files are archived before recovery and never silently overwritten if archiving fails.

## Android device pass

- [ ] Confirm forced landscape orientation and touch input.
- [ ] Check safe areas, aspect ratio, joystick reach, text legibility and upgrade-button tap targets; verify safe-area anchors refresh after device rotation or system-bar changes.
- [ ] Profile a crowded encounter for frame time, memory, thermal behavior and battery; record device/model and build settings.
- [ ] Run app pause/resume and process-kill scenarios; verify no stale UI or corrupted save.

Record Unity version, device/OS, build settings, exact reproduction steps and Console output for every issue. Do not infer Android performance from Editor Play mode.
