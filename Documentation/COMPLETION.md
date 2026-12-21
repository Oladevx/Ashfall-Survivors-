# Ashfall Survivors — implementation and verification ledger

Baseline: ashfall-survivors-visual-overhaul.zip. No standalone PRD present. This is an updated source project, not a QA-approved release. [x] denotes an inspected source change or a check actually performed, not a guarantee of gameplay behavior.

## Implementation inventory
- [x] Preserved the linked bootstrap scene, existing GUIDs, built-in render pipeline, two survivors, one arena and catalog rules. Serialized the 41 content records previously present only in script initializers.
- [x] Regenerated the missing 18 near/far actor buffers and gate, pyre, relics and XP prism using Tools/forge.py. Retained 13 OBJ/MTL fallback pairs. Kept procedural vertex poses, hit/dissolve effects and rig LOD switching. No authored skeletal clips.
- [x] Replaced planar Y-lock with Rigidbody movement, ground checks, jump, sprint, dodge, invulnerability window, camera stabilization, grounded shadows, mobile buttons and tutorial. Added legacy Submit/Cancel bindings.
- [x] Reviewed Mara/Bram selection and passives, six base auto-weapons, two rank-3 evolutions, six passives, healing, multi-level XP, shard economy, five achievements, permanent spending and v3 backup/migration. Fixed projectile aim, simultaneous XP choices and stale draft actions. No revival condition or additional ability definitions found; death still ends a run.
- [x] Corrected enemy height and volley geometry, obstacle casts, edge spawn selection, melee wind-up resets, surge duration effects, high-density steering cadence and Warden slam/fan/radial behavior. Pooled additional warnings. Ashfall affects pyres, ash and lighting. World blockers remain collidable; most decorations are visual only.
- [x] Preserved Unity menus, field guide, HUD, safe areas, pause/results and settings. Corrected descriptions, added cooldown feedback and separated important sound cues from repeated effects. Audio is still synthesized.
- [x] Added Unity build-input validation, isolated Play Mode smoke runner and development APK build command. Unity generates missing import metadata and default settings on import.

## Evidence
- [x] Offline preflight: 36 Unity scripts, scene/catalog links, Forge binary formats and LOD sizes, OBJ geometry checks, serialized record counts, input names and required resources.
- [x] Desktop runtime compatibility compile with Roslyn 4.8 against non-target 2021.3.33 engine and 2018.3.5.1 UI reference assemblies, using velocity in place of Unity 6 linearVelocity in a temporary copy. Editor, Android-only code, shaders and Unity import were not covered.
- [x] 117 isolated .NET assertions, including 100 unique draft checks; uses stand-ins for Unity services, weapons and JSON. Not a Unity playtest.

## Open gates
- [ ] Unity 6000.0.40f1 clean import, package resolution, all C# assemblies including Editor and Android-only branches, shader compilation, isolated smoke run and manual QA checklist.
- [ ] Human review of art, procedural poses, difficulty, jump/dodge tuning, audio mix, mobile UI and combat readability. Check Warden and arena geometry, projectile overlap and pooled role changes in actual gameplay.
- [ ] Confirm original full PRD scope, any additional stages, revive rules and production assets. No such rules were inferred from the prototype.
- [ ] APK generation, physical device install, safe areas, Android suspend/resume, offline save recovery, GLES/Vulkan visuals, memory, heat and frame pacing. Economy/High are targets, not benchmarks.
- [ ] Release ID, signing, device support, store compliance, licensing and final QA approval. No release signing material or binary included.
