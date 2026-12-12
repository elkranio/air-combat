# Trident Elite — current handoff

2026-12-12 | Unity 6000.6.10f1 / URP / Input System | master. M01–M05 playable prototype; Phase 01 polish and external playtest. Read [AGENTS](AGENTS.md) once; links are opt-in except the explicitly required active-task brief.

## Resume: M01 / ALPINE_FREE01F accepted and profiled
- Required: [F working contract](Docs/ALPINE_FREE01F.md) and [ALPINE_PERF01](Docs/ALPINE_PERF01.md). User accepted saved F as the geometry/gameplay base. Extreme-close height ambiguity is acceptable. Keep the 33.75u Dotted range and 3.5u sweep. Park foothill/material boundary polish. Open the saved F scene and retain the independent E comparison.
- Baseline on Unity 6000.6.10f1: Edit → Play transition 149–154 ms, obstacle initialization 25–28 ms, first FlightSession bind spike. Y78 primed before first queries. Radar draw costs ~4.6 ms near, ~2.0 ms far. A 60 s flight and the triggered timeline confirm GC contributes to some periodic hitches. The 20.08 ms maximum needs its own Timeline. F9 captures CSV/TXT in the sandbox.
- Next: use the audit's [reproduction procedure](Docs/ALPINE_PERF01.md#воспроизведение) for the observed manual stutter and cold startup. First optimization candidate is **ALPINE_RADAR_PERF02** on the saved F comparison path. Production promotion remains a separate decision.

## Pending: M01 / EAST_RIDGE_POLISH01 review
- **Current: [EAST_RIDGE_POLISH01](Docs/EAST_RIDGE_POLISH01.md) — required.** Six independent derivatives (Layout_17 south through Layout_12 north) installed in the saved `M01MountainAuthoringSandbox.unity` and its own Y78 map. Rock surrounds Y78 across both flanks. Six joins, routes, live map/cache, projectile queries and 48 short approaches with NoClip OFF verified. Original scene/map backup, ArtCapture before/after, runtime pairs and rollback are linked in the pass report. User art acceptance pending.
- Next: review the paired game-scale frames and fly the saved sandbox with NoClip OFF. Prioritize east-facing Layout_12 and the Layout_16/15 bend, where a few fixed views had faint/occluded Dotted dots. Compare the same stretch in modes `0` and `2`, plus northern passage and RTB. [Warning](Docs/TERRAIN_WARNING02.md) · [ArtCapture](Docs/ART_CAPTURE01.md) · [Route contract](Docs/M01_RIDGE_LAYOUT_CORRECT01.md) · [CORRECT02](Docs/M01_RIDGE_LAYOUT_CORRECT02.md)
- APEX04D / A5 remains the immutable working crown reference for this pass. West bindings retain accepted rough 09B, 08C, 07, 02G3/04 and 04/05D, the Layout_05 / 06C comparison neighbor and the saved [REWORK07 Layout_06 art-first trial](Docs/M01_RIDGE_REWORK07.md). West art changes require a separate direction. [Active rough-art brief](Docs/M01_RIDGE_REWORK01.md#active-rough-ridge-art-brief--required)
- Keep original sources, 12% noise and local map isolation. PROD05 requires user art acceptance and separate promotion, including player/rocket/closed-obstacle wreck contact, then PROD06 profiling and full regression.
## Locked baseline
- WALL08J desert reference immutable; [CLIFF_LOCK01.md](Docs/CLIFF_LOCK01.md). Green mountains separate. Shared F ground/forest/CL06 banks read-only. Original M01 PROD01–04/A installed; PROD05 derived mountains + closed-obstacle wreck contact pending, PROD06 regression/profile.
- Fixed north-up ~50° camera, production URP 4x MSAA, approved daylight/airfield, Lynx L5 Trident navy/blue/gold (C60 belly accepted; [LYNXPROD02](Docs/LYNX_PRODUCTION.md#lynxprod02--accepted-c60-belly) local promotion/flight verification pending), Watcher destruction accepted. No global retuning.

## Read on demand
- [M01 production](Docs/M01_PRODUCTION.md) · [Phase 01 polish](Docs/PHASE01_POLISH.md) · [scene layout](Docs/SCENE_LAYOUT.md).
- Missions [01](Docs/MISSION_01.md), [02](Docs/MISSION_02.md), [03](Docs/MISSION_03.md), [04](Docs/MISSION_04.md), [05](Docs/MISSION_05.md). M05 combined carrier AA binding/test not independently confirmed. Results/checkpoints/menu/settings, audio, gamepad and full Windows build/regression pending; no external playtest readiness asserted.
- [Architecture](GAMEPLAY_ARCHITECTURE.md) · [combat](GAMEPLAY_COMBAT.md) · [parked Phase 02](Docs/FUTURE_MISSIONS.md) · [archive](Docs/Archive/README.md). For other topics and raw resource paths, use the [optional index](README.md#active-documentation). Historical links are not startup instructions.
