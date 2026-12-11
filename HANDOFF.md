# Air Combat / Trident Elite — current handoff

2026-12-11 | Unity 6000.6.10f1 / URP / Input System, `master`. M01–M05 playable prototype first act, not finished player build. Active goal: production polish and external playtest. New missions and new gameplay concepts parked. Read [AGENTS](AGENTS.md). Open saved scenes, never regenerate the project to resume.

## RESUME HERE — M01 mission-specific mountain authoring

**Accepted RIDGE baseline (read-only historical reference).** RIDGE09A/B3, RIDGE06 F8 x1.45, RIDGE07 relief, RIDGE08/09 peak corrections and original green feet accepted in the standalone study; RIDGE10/11 rejected. See [RIDGE_ACCEPT01](Docs/RIDGE_ACCEPT01.md). Open the saved `Assets/_Project/Scenes/Sandboxes/RidgeAcceptedGreenDividerSandbox.unity` only for comparison; do not regenerate or modify accepted art. Standalone approval is not M01 production approval. Retain prior studies until dependency-audited cleanup. Preserve WALL08J and shared F banks.

**Current task — [CHUNK02A](Docs/M01_MOUNTAIN_CHUNK02A.md), material-only.** CHUNK02 (1716 upper / 3668 closed triangles) is user-approved working direction, not final art. CHUNK03 rejected: rebuilt form, fewer faces, regular grid and jagged snow. Return to CHUNK02 with fixed CHUNK03 `Select02()`; run CHUNK02A Blender paint builder on the existing exported mesh/source, then `Mission01MountainChunk02APaintAuthoring.Install()`. Same native mesh and exact Y78; F4 original/continuous paint, F5/F6/F7 0/6/12%. Do not regenerate CHUNK02. No local geometry pass until paint reviewed. See [CHUNK02](Docs/M01_MOUNTAIN_CHUNK02.md) and [AUTHORING01](Docs/M01_MOUNTAIN_AUTHORING01.md). Preserve original M01, F ground/forest, actors, camera/light, WALL08J and accepted source banks. Full barrier deliberately incomplete; restore south ends beyond Z=-1400 and verify all routes before production.

**WALL08J is fully accepted and immutable for the desert-wall class, not all mountains.** Sole permanent WALL sandbox: `Assets/_Project/Scenes/Sandboxes/Wall08JFullMassifSandbox.unity`. Mesh/text/scene and original GUIDs pinned. Open it; never regenerate, move, delete or resave it. [CLIFF_LOCK01](Docs/CLIFF_LOCK01.md) records all failures, geometry, radar/collision, offline reproduction and cleanup. Recovery checkpoint `39bedfcbd26e39d1f56afadc1c67e193c7d4b436`, tag `WALL08J_APPROVED_PRE_CLEANUP`. No mandatory plateau props; optional late polish only on derived assets.

**Parked Phase 02:** M06–M10 Black Ops / stealth-flavored surgical arcade operations, likely desert, only after the external playtest and decision to proceed. [FUTURE_MISSIONS](Docs/FUTURE_MISSIONS.md) now records the expanded Dominion extraction machine / randomized canyon hazards / multi-designation JDAM / escape shortcut concept in full; [NEXT_GAMEPLAY](Docs/NEXT_GAMEPLAY.md) records the mechanic queue. Do not build canyon routes or these mechanics now. Mission number is not fixed.

Verification boundary: J offline checks passed and user visual approval is recorded. Saved master contains an exact baked radar snapshot; full J contact, cache startup, projectile, retry and performance regression remain separate local checks. Run lock verification after cleanup and shared dependency changes; do not claim unrun tests.

## Production baseline — M01

Use original `Assets/_Project/Scenes/Missions/Mission01_FirstSortie.unity`. PROD01 promoted approved F ground, nature/stone and daylight; PROD02 installed authoritative editor-baked F ground triangle/cell query. PROD03 installed accepted Watcher destruction and shared Lo-Fi hit/damage/crash services; PROD04/A installed interactive forest with corrected Y78 and patrol Z -120. User reported forest and ENGINE07 green. Read [M01 production](Docs/M01_PRODUCTION.md) for precise contracts, not old reinstall commands.

F workbench `Scenes/Polish/Mission01_Landscape_Working.unity` and its banks under `Assets/Experiments/M01LandscapeWorking/` are shared read-only sources. Hidden legacy Terrain/TerrainData are retained for explicitly authored consumers; do not remove or use as new authoritative ground without dependency audit. Ground index, forest face index, closed cliffs and tactical map are separate systems. PROD05 is pending **after approval of green-biome separators**: derived approved mountain placement/scale, actual closed-obstacle wreck contact, explicit relevant obstacle/map rebake; preserve mission GUID, actors, routes, Y78 and ground/forest bindings. Do not paste the locked desert wall sandbox into M01. PROD06 full regression/profile follows. Production airbase composition and building destruction integration remain pending.

## Locked visual and gameplay references

- Green/white Phase 01, hard faceted low-poly, fixed north-up camera, 50-degree pitch in current flight reviews. `Phase01_Airfield_Locked.unity` is the approved static reference (Daylight Clear, ACES +0.61 EV, no extra lift/gamma, contrast/saturation or bloom). Shared `ArcadeCombat_URP`: 4x MSAA, scale 1. No scene-local pipeline override or new global grade iteration. [Polish](Docs/PHASE01_POLISH.md), [rendering](Docs/RENDER01.md).
- Shared player Lynx L5/A2, dark navy/blue/gold Trident, D1 insignia, accepted engine/maneuver/tracer treatment. Original gray RE01 I1 with restrained ivory tips, accepted destruction effects. Dominion art direction exploratory; do not promote unapproved livery/model candidates. [Lynx](Docs/LYNX_PRODUCTION.md), [faction identity](Docs/FACTION_VISUAL_IDENTITY.md), [Watcher destruction](Docs/WATCHER_DESTRUCTION.md).
- User + ChatGPT own composition/art direction; Codex for bounded individual assets and technical jobs. Frontier layout rejected; retain useful props, not the whole scene. No open-ended outsourcing of level composition by default.

## Preserve playable campaign / remaining finishing debt

- [M01](Docs/MISSION_01.md): three Watchers, optional Overlord, six Pickets, AC01, assisted landing and STAT01. Normal sortie and onboarding regression pending.
- [M02](Docs/MISSION_02.md): six Pickets, five buildings, two Wardens, C1/C2 optional cargo, NURS, assisted RTB and STAT02. Preserve optional outcomes and launched SAM lifecycle.
- [M03](Docs/MISSION_03.md): two Sparrow waves (saved balance is authoritative; old handoff 9 + 12), Warden escort and optional Overlord/interceptor pair, AC01/AAM. Final victory/failure/RTB and art finishing pending.
- [M04](Docs/MISSION_04.md): seven Barracuda, Bastion/Jackal pressure, AC01/BOMB03, Flamingo/bridge, evacuation and RTB. Final outcomes/results, rail/station/bridge/train art and set-piece polish remain. Do not revive JDAM as the default M04 weapon.
- [M05](Docs/MISSION_05.md): airshow, Atlas, combat waves, Moray, carrier AA and two friendly SB02 at checkpoint age 110s. STRIKE03/MORAY08 without AA accepted; CARRIERAA04 compiled but combined saved binding/test not independently confirmed. Bridge destruction wins even if both friendly strike aircraft die, after detached bombs resolve and existing fail gates. [STRIKE03](Docs/M05_STRIKE03.md), [CARRIERAA04](Docs/M05_CARRIERAA04.md), [finishing debt](Docs/MISSION_05_POLISH.md). Normal player-build cinematic, persistent checkpoint/retry and results remain finishing work.
- Shared: menu/settings, campaign progression, gamepad feel trial, clear objective/failure/results, sound, full five-mission Windows build and regression. Build Settings last documented as M01 + CombatSandbox only; inspect before building. No external playtest readiness or performance target achieved yet. [Next gameplay](Docs/NEXT_GAMEPLAY.md).

## Verification / workflow

Before any authoring: verify editor mode, one saved clean scene, imports and compile. Use the existing editor via Unity CLI; no second Unity process. Do not silently save/discard unrelated work. If reverting scene/assets, reopen a retained scene explicitly after refresh; a missing-mesh view is not proof the saved source is broken. Use small independent trials and keep GUIDs. `bash Tools/Unity/Regression/run.sh --build-player` is the documented regression runner; coordinate editor shutdown if needed. No fresh compile, build or profile is asserted by this documentation pass. Profile CPU/GPU and frame pacing on representative hardware, not only the user's high-end machine.

[Architecture](GAMEPLAY_ARCHITECTURE.md) | [Scene layout](Docs/SCENE_LAYOUT.md) | [Archive](Docs/Archive/README.md).
