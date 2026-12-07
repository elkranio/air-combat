# AS01 — grandstand and live crowd study

2026-12-06. First reusable spectator grandstand for M05. Test independently of the concurrent corridor visual iteration. No changes to the course, flight, weapons, shared prefabs or saved mission scenes.

## Installation and review

Apply patch; let Unity compile. In Edit Mode use `Air Combat > Authoring > Legacy > Sandbox > Airshow Grandstand (AS01)`. Opens the existing AirshowSandbox if necessary, bakes the new mesh/material assets and `Assets/_Project/Prefabs/Environment/AS01_Grandstand.prefab` if absent, and places one instance at (-66, 0, -882), yaw 90, facing the flight area. If the scene already contains an AS01 crowd, selects it instead. The existing scene is never regenerated or automatically saved. Move the prefab freely, duplicate it or rotate to test the actual camera. The static structure is visible in Edit Mode; the crowd appears in Play Mode. Save the scene and commit generated assets and metas after local acceptance. This is a placement study, not final venue layout. No Blender install required.

## Geometry and animation

- Three banks of nine seats, nine open stepped rows (243 potential seats), two stair aisles, side rails, blue fascia, orange/white accents, rear walkway and narrow service canopy. Approximately 52 x 24 ground footprint, height about 13 including flags. No large roof over the spectators, for top-down readability. The baked structure uses one mesh with seven material slots.
- Deterministically varied occupancy (86% default, roughly 209 spectators), clothing, skin, body scale, facing angle and timing. Seated idle, head turns, standing, one/two-arm waves and clapping via independent procedural cycles. No Animator, rigs, per-person GameObjects, colliders or navigation. Figures use a shared faceted prism mesh, up to 14 transformed parts each. CheeringFraction .36 controls the subset eligible to cheer; standing and arm movement fade between poses. Default pose sampling 24 Hz, rendering at game frame rate.
- `AirshowGrandstandCrowd` groups matrices by twelve shared instancing-enabled URP Lit materials and uses `Graphics.DrawMeshInstanced` in batches of at most 1023. No per-person shadow casters; structure receives/casts normal shadows. Matrices and batch storage allocated at enable; no per-frame array allocations. Skip pose work while the structure is not visible; headless/null graphics device skips crowd. Each duplicated module has its own seed/occupancy settings; change seed for variation. Unsupported instancing logs a warning and leaves structure visible.

## Acceptance

2026-12-06: user reviewed local screenshot and accepts AS01 as good enough for venue blockout. Reuse the prefab, vary seeds, avoid unique spectator objects. No more close-up art iterations now. AS02: place several modules and simple surrounding scenery, fly the real course (F9 or Shift+F8) and confirm crowd visibility, silhouettes, seating/clipping, and corridor readability. Compare CPU/GPU frame time in Unity Profiler; actual batching and multi-stand performance are still unmeasured. Final art, flags animation, audio and spectator reactions to passes/balloons/attack are polish work.
