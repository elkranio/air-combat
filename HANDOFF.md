# Trident Elite — current handoff

2026-12-11 | Unity 6000.6.10f1 / URP / Input System | master. M01–M05 playable prototype; Phase 01 polish and external playtest. Read [AGENTS](AGENTS.md); no recursive documentation load.

## Resume: M01 mountain polish
- Workbench: `Assets/_Project/Scenes/Sandboxes/M01MountainAuthoringSandbox.unity`. APEX04D / A5 Left Rocky Shoulder accepted by user as the working crown art reference; keep its native mesh, JSON, GUID and material bindings unchanged. 14 active obstacles (13 retained chunks plus crown); final seams/snow/feet still pending.
- Layout_09 / RIDGE_REWORK01B Razor Ridge accepted as rough art by user; keep native mesh, JSON and GUID unchanged. Apex connection/snow transition deferred to the final stitch pass. Next: [RIDGE_REWORK02](Docs/M01_RIDGE_REWORK01.md#ridge_rework02--layout_08-broken-crest-review-pending), Layout_08 only, angular crest and asymmetric mass. REWORK02B installed; user flight review accepted improved collision readability. Preserve its steep belt around Y78 for north/south-oriented chunks; evaluate diagonal chunks separately. Green low foothill is optional, not a mandatory uniform border. [REWORK02C Flight Polish](Docs/M01_RIDGE_REWORK01.md#ridge_rework02c--flight-polish-and-review-end-markers) is the local crest/inner-flank/sliver pass; review pending before Layout_07. Editor-only chunk end markers auto-show for C in Play Mode. Preserve exterior route, north passage, isolated valley and southern crossings at Y78. Judge in flight and on radar/Tab; keep review PNGs outside Git and Library.
- [Route contract](Docs/M01_RIDGE_LAYOUT_CORRECT01.md), [CORRECT02](Docs/M01_RIDGE_LAYOUT_CORRECT02.md) and [ART_CAPTURE01](Docs/ART_CAPTURE01.md) on demand. Preserve original sources and 12% noise. Rebake saved isolated map after each geometry switch; PROD05 only after art acceptance, including player/rocket/closed-obstacle wreck contact, then PROD06 profiling/regression.
## Locked baseline
- WALL08J desert reference immutable; [CLIFF_LOCK01.md](Docs/CLIFF_LOCK01.md). Green mountains separate. Shared F ground/forest/CL06 banks read-only. Original M01 PROD01–04/A installed; PROD05 derived mountains + closed-obstacle wreck contact pending, PROD06 regression/profile.
- Fixed north-up ~50° camera, production URP 4x MSAA, approved daylight/airfield, Lynx L5 Trident navy/blue/gold, Watcher destruction accepted. No global retuning.

## Read on demand
- [M01 production](Docs/M01_PRODUCTION.md) · [Phase 01 polish](Docs/PHASE01_POLISH.md) · [scene layout](Docs/SCENE_LAYOUT.md).
- Missions [01](Docs/MISSION_01.md), [02](Docs/MISSION_02.md), [03](Docs/MISSION_03.md), [04](Docs/MISSION_04.md), [05](Docs/MISSION_05.md). M05 combined carrier AA binding/test not independently confirmed. Results/checkpoints/menu/settings, audio, gamepad and full Windows build/regression pending; no external playtest readiness asserted.
- [Architecture](GAMEPLAY_ARCHITECTURE.md) · [combat](GAMEPLAY_COMBAT.md) · [parked Phase 02](Docs/FUTURE_MISSIONS.md) · [archive](Docs/Archive/README.md). Historical links are not startup instructions.
