# Air Combat / Trident Elite — current handoff

2026-12-10 | Unity 6000.6.10f1 / URP / Input System, `master`. M01–M05 are a playable prototype first act, not a finished player build. Active goal: production polish and external playtest. New missions and new gameplay concepts are parked. Read [AGENTS](AGENTS.md) before edits. Open saved scenes, never regenerate the project to resume.

## RESUME HERE — WALL04RF / two-chunk crest experiment

**Working scene:** `Assets/_Project/Scenes/Sandboxes/Wall04SeamSandbox.unity`. Saved and pushed at `3a8bf6a`. User accepted WALL03A fine lip, WALL04 local seam improvement and the corrected unified radar display. Actual post-revert scene reopening must still be checked locally; if the Editor shows missing meshes, do not save that view. Open the saved WALL04 scene explicitly after imports/compile. WALL05/A/B rejected and reverted: a separate crown reads as a thick lid and destroys the accepted lip. No new plateau solution is approved.

Next task: **one local crest transition between two adjacent front-row chunks**, not the whole massif. Inspect real saved mesh topology and camera views first. Modify their original upper geometry locally (height/slope/vertex correspondence); do not introduce a continuous cap, broad horizontal trim, compressed shell or duplicate visual-only crown. Preserve all lower faces, narrow lip, existing seam bridges, Y78 flight section and other chunks. Use a separate comparison scene and new mesh assets. If existing CL06 topology prevents a clean edit, test a local replacement crest in Blender instead of forcing another global Unity clipping workaround. Stop at local user visual approval before scaling. See [cliff workflow and constraints](Docs/CLIFF_WORKFLOW.md) and [WALL04](Docs/WALL04.md).

## Current cliff baseline

- WALL01 assembled the existing M01 CL06 kit (9 front + 7 interior + 9 rear); WALL02/A repaired triangular pockets and attempted plan-corner cuts; WALL02B added individual vertical ridge facets. WALL03 oversized lip rejected; WALL03A fine 20% lip accepted. WALL04 added five local closed seam bridges (02, 03, 04, 05, 07). The scene contains 25 source chunks + 5 bridges, not a welded massif. Rear, ends and plateau still provisional. No campaign changes.
- WALL04RF: exact section union rejected; editor-only 2-unit grid fallback produces an exterior-only radar silhouette at Y78. Saved snapshot present in the pushed scene. Grid is HUD-only; warning, flight collision and projectiles retain original geometry. Re-bake after changing source meshes/transforms. User confirmed visually clean radar, not a measured frame-time improvement. No runtime global bake.
- Previous canyon/rock trials are historical. ROCK_CLEAN01 removed rejected packages; preserve retained source dependencies and M01. Do not reinstall CANYON01B, ROCK05B or WALL05 variants. Full old logs are in [Git history](https://github.com/elkranio/air-combat/blob/3a8bf6a64f56a46cddb49717e973a83fd63e1ea2/HANDOFF.md).

## Production baseline — M01

Use original `Assets/_Project/Scenes/Missions/Mission01_FirstSortie.unity`. PROD01 promoted approved F ground, nature/stone and daylight; PROD02 installed authoritative editor-baked F ground triangle/cell query. PROD03 installed accepted Watcher destruction and shared Lo-Fi hit/damage/crash services; PROD04/A installed interactive forest with corrected Y78 and patrol Z -120. User reported forest and ENGINE07 green. Read [M01 production](Docs/M01_PRODUCTION.md) for precise contracts, not old reinstall commands.

F workbench `Scenes/Polish/Mission01_Landscape_Working.unity` and its banks under `Assets/Experiments/M01LandscapeWorking/` are shared read-only sources. Hidden legacy Terrain/TerrainData are retained for explicitly authored consumers; do not remove or use as new authoritative ground without dependency audit. Ground index, forest face index, closed cliffs and tactical map are separate systems. PROD05 (approved cliff art + actual closed-cliff wreck contact) is pending; PROD06 full regression/profile follows. Do not change encounter layout or integrate the wall sandbox into M01 before art approval. Production airbase composition and building destruction integration remain pending.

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
