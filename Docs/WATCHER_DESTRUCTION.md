# HIT01 — Watcher destruction range / aircraft-skin impacts

2026-12-10 | Base `3e891f7`. User selects R1 Red Nose Recon on the original RE01 shape, without logos. Production promotion is deliberately separate; this sandbox uses the exact accepted R1 material and UV meshes as scene-instance overrides on the actual RE01 combat prefab. No Watcher or Lynx production prefab/mission edits. User wants a Lo-Fi mesh-based destruction pipeline, not the existing realistic-looking smoke/fire. The first atom is the range and the common impact response.

## Install and review

Apply, compile, run `AirCombat.WatcherDestructionAuthoring.Install()` in saved Edit Mode. The installer creates or opens `Assets/_Project/Scenes/Sandboxes/WatcherDestructionSandbox.unity`; existing saved scenes are never regenerated. It creates a persistent `Assets/_Project/Art/Weapons/ImpactProfiles/AircraftSkin_AC01.asset` if absent. Production URP, shared combat lighting/camera/HUD, flat 4000×4000 ground, actual production Lynx starts airborne Y78, actual AC-01 burst weapon (ordinary cadence, no finite ammo), three actual 10-HP Watchers on separated patrols. First is about 69 units directly ahead at start. No mission phases, enemy weapons, or new flight model. F6 toggles profile versus legacy impact; R resets Lynx pose/health/boost, target patrol/health/visuals, pending player rounds, new impact pool and legacy air-target effects (legacy impact sparks expire in .17 s); H shared HUD legend. No Build Settings changes. No need to regenerate older paint/shape sandboxes.

## Weapon × surface

`BallisticProjectile` retains the chosen raycast hit's collider and normal. Only after successful existing damage does it try `ImpactFxService.TryPlay(Autocannon, collider, point, normal, direction)`; old callback runs if no active scene service, profile or matching weapon. Rock branch, target eligibility, friendly fire, damage, shot timing, trajectories, tracer, muzzle and sound are unchanged. `ImpactSurface` resolves a profile from the collider's GameObject or nearest parent; colliders on one GameObject share its profile. For different surfaces author separate collider objects. The profile is keyed by weapon kind, not Watcher class; AircraftSkin is only the first recipe. Terrain, water, ground and non-air hits are NOT newly enabled. Existing mission scenes do not opt in, so retain legacy presentation. Approximate hit location comes from existing box hitboxes, not exact visual mesh triangles.

AircraftSkin: brief additive amber/white diamond flash, seven directed hot tapered sparks, four tumbling metal chips. The spread uses incidence and normal, biased upward. Three world-space mesh ParticleSystems (64 / 192 / 128 max), three eight-triangle meshes and two scene-owned materials initialized once. No new GameObjects, materials or managed collections per profiled hit, no lights, colliders, shadows or camera shake. Shader explicitly serialized on the service; world-space particles remain behind moving aircraft. Caps are budgets, not measured performance. F6 legacy comparison retains the old allocation behavior by design. Existing legacy air/ground death bursts and smoke remain until their own passes. Sound not changed.

## HIT01 compile fix — Unity 6000.6

The initial compile reported CS0619 at the two `Scene.handle` uses. Store `SceneHandle` directly in the scene registry and instance field, rather than implicitly converting it to `int`. No effect or gameplay tuning changes. Recompile, then run the original installer; runtime review remains pending.

## HIT01 installer fix — AC-01 selection

Unity compilation succeeded after the SceneHandle fix; installer preflight failed on `Single()` at line 41. Production `PlayerLynx_Combat` contains both `AC01_Autocannon` (burst, bound to PlayerWeaponTrigger) and `AC02_Continuous` (disabled). Select the exact AC01 mount on both the source prefab and scene instance, require one match with a preset, and leave the existing sandbox-only weapon disabling logic intact. No production prefab or combat changes. The failure occurred before profile or scene creation; rerun the installer in saved Edit Mode.

## Local verification

Compile and install, inspect the Console; Play, hold LMB toward first target, check hit counters and normal AC-01 cadence, flash on actual accepted hits, coherent directional sparks/chips at gameplay scale, no double legacy sparks. F6 compare, R repeatedly with rounds and falling targets active, verify no stale particles or targets. Fly around to kill the other two. Check that the existing 10-HP kill and fall work; compare missed shots, all three targets, and a production M01 run (legacy impacts). Check mesh particle shader on actual URP camera, render and CPU/GPU timings at representative scale. Unity runtime, visual review and player-build/profile checks not executed by patch author.

## Next atoms

DAMAGE01: world-space stylized polygon smoke and local fire on damage, use accepted WRECK02/03 art language. DEATH01: loss of control and readable falling aircraft; CRASH01: fast fireball transitioning to opaque dark puffs plus debris on contact; WRECK01: grounded persistent damaged geometry with localized fire/smoke; BREAKUP01: optional authored wing/tail sections selected by terminal hit location, no change to HP or objective timing. Each is a separate review. Flat ground first, terrain interaction later. Keep effects bounded, no physical wreck colliders in air combat, no whole-scene scans in per-frame hot paths. Full R1 promotion and M01 integration follow acceptance.
