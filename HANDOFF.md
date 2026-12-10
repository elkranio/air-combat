# Air Combat / Trident Elite — current handoff

2026-12-11 | Unity 6000.6.10f1 / URP / Input System, `master`. M01–M05 playable prototype first act, not finished player build. Active goal: production polish and external playtest. New missions and new gameplay concepts parked. Read [AGENTS](AGENTS.md). Open saved scenes, never regenerate the project to resume.

## RESUME HERE — implement WALL08G / Secondary Relief

**User selected WALL08F-A (F6, almost no shoulder).** Saved review: `Assets/_Project/Scenes/Sandboxes/Wall08FShoulderStudySandbox.unity`; confirmed present on master `4ebd030` before docs update. A mesh: `Assets/_Project/Art/Environment/Wall08FShoulderStudy/WALL08F_Shoulder_A.asset`; baked text `Assets/_Project/Editor/Wall08FShoulderAGeometry.txt`. Default review renderer is 08E; F6 selects A. F5 freeze, F7/F8 alternatives, F9 original. Previous 08E scene retained.

**Next chat starts implementation, not another plan.** Read [full current cliff workflow + exact task](Docs/CLIFF_WORKFLOW.md) and [08F generator](Tools/Geometry/Wall08F/README.md). Local test half only (positive X); no scaling, props or M01 integration yet.

![Two-level relief concept](Docs/WALL08G_SECONDARY_RELIEF.svg)

- Remove residual shoulder properly (A is 96% straightening; 100% previously produced a microtriangle). No decorative rim crossing cuts, no lid. Keep accepted hard faceted wall and roof materials/shadows.
- Level 1: reduce current edge cuts about 20–25% in plan, keep useful depth, diverse profiles and uneven spacing; add one different cut. Preserve macro heights and short ramp.
- Level 2: broad gentler inland relief, roughly half primary depth, asymmetric large planes. Some extend existing cuts, some independent. Break the edge-only / flat-center look at actual fixed camera; unseen center can remain calm. No fine noise.
- Save separate 08G with one authoritative visible closed exterior, matching real collision/projectile geometry, explicit radar rebake; preserve Y78 barrier and retained references. Check front/rear/ends, overhead, topology/float32 export, contact, warning and radar. Only scale after user visual approval.
- Keep NoClip, infinite W/S fuel and hold Space x3 on scene player. **Repository caveat:** checked master still has old Wall01Flight direct TryHit ignoring NoClip; previous WALL_Review_Cheats_Fix.patch may be local/unpushed. Verify actual source and restore scoped fix if missing. 08F installer Edit Mode cheats failure already fixed in saved master. Don't touch campaign or shared prefab.

## Current cliff lineage

06H local union and 22-unit ramp accepted; real CGAL union, remove interfering bridge solids, preserve shadows. WALL07 full 25-body union succeeded technically but rear/ends looked flat. 08A through-cuts looked like accordion; 08B/C local inward large facets worked but repeated shapes. 08D/E deep and wide north cuts accepted, fork rejected and replaced by step collapse. 08F A chosen over B/C; previous lip decision superseded. Current 08F comparison is render-only by design: original 08E obstacle/radar remain active. Do not ship it as final geometry. No measured performance or full collision regression claimed. Read [cliff workflow](Docs/CLIFF_WORKFLOW.md) for all retired approaches, constraints and validation. WALL04RF/05 are historical, not resume tasks.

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
