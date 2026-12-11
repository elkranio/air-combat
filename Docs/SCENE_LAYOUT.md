# Scene layout — Phase 01 visual production

**Cliff reference LOCKED (2026-12-11):** `Assets/_Project/Scenes/Sandboxes/Wall08JFullMassifSandbox.unity` is the permanent, only active WALL reference. Never delete, move, edit, regenerate or resave it. Retired WALL scenes and their one-shot authoring tools belong in the pinned Git checkpoint, not active Assets; preserve actual live art dependencies and original `.meta` GUIDs. No change to other sandboxes or campaign scenes. No plateau props required. [CLIFF_LOCK01](CLIFF_LOCK01.md). The current mission production surface is original M01; F and Locked airfield are read-only references. After Git removes a scene or mesh bank, reopen a retained saved scene explicitly before saving anything.

**Accepted RIDGE baseline:** `Assets/_Project/Scenes/Sandboxes/RidgeAcceptedGreenDividerSandbox.unity` (created once by RIDGE_ACCEPT01). Open only for comparison/flight; optional polish uses separate scene and assets. Historical RIDGE01–11 scenes retained until the final dependency-audited cleanup. See [RIDGE_ACCEPT01](RIDGE_ACCEPT01.md).

| Path | Purpose |
| --- | --- |
| `Assets/_Project/Scenes/Missions/` | M01–M05 and future campaign scenes. Do not regenerate saved missions. |
| `Assets/_Project/Scenes/Sandboxes/` | Mechanics, weapon, AI and isolated gameplay/art reviews; retain existing useful labs. |
| `Assets/_Project/Scenes/Polish/` | Production-facing visual workbench, not campaign scenes or player-build content. |
| `Assets/_Project/ArtLab/` | Existing technical visual lab; unchanged. |
| `Assets/Experiments/` | Independent study packages. Arcade airfield assets stay here; its working scene lives in Polish. |

## Current visual reference

All owned scenes inherit the project production URP. Legacy private renderer assets are inactive references, not scene dependencies; see [RENDER01](RENDER01.md). No scene-local pipeline switching.

`Assets/_Project/Scenes/Polish/Phase01_Airfield_Working.unity` is the accepted second airfield variant (Verdant Airfield - Arcade), now the editable Phase 01 reference, NOT final art. Its scene GUID `6b0374522dde9794c819f1d730a4c7c3` and all retained asset GUIDs are unchanged. Terrain/woodland, movement area, hangars and flightline root groups share a +30 degree world-Y rotation around their existing origin. Camera and daylight are unchanged. Open the saved scene; do not rebuild it from historical authoring scripts. [Polish workflow](PHASE01_POLISH.md).

VISUAL_LOCK01 adds a separate `Assets/_Project/Scenes/Polish/Phase01_Airfield_Locked.unity` when its local installer succeeds. It contains persistent approved materials, terrain/woodland meshes and the Phase01_DaylightClear Volume Profile under `Assets/_Project/Art/Phase01VisualLock/`; unchanged architectural meshes and prefab dependencies are retained. Working stays the historical comparison source, not a production dependency of the locked scene. Neither scene is added to the player build. [VISUAL_LOCK01](VISUAL_LOCK01.md).

Variants 1 (VerdantAirfield) and 3 (GremlinDispatch) and their private art/render packages are retired. Old staging and preview tools are archived under `Tools/Archive/AirfieldVariants/` as historical material only. The regression render probe now checks the global profile across the retained study and campaign. No Build Settings or mission/sandbox contents changed by this migration.

## Menus and assets

`Phase01_M01_FrontierAirbase_Review.unity` and `Phase01_RuralInfrastructure_Review.unity` live in `Scenes/Polish/`. Their reusable root and individual prefabs live in `Prefabs/Environment/FrontierAirbase/` and `Prefabs/Environment/RuralInfrastructure/`. The standalone Dominion prop collection lives in `Prefabs/Environment/DominionFieldProps/`. [Frontier production handoff](PHASE01_FRONTIER.md).

Keep existing Sandbox/Flight, Sandbox/Combat, Sandbox/Art, Missions, Authoring and Tools menus. Production prefabs/art remain under `_Project/Prefabs` and `_Project/Art`; standalone package assets/assemblies stay independent until explicitly promoted. Move a scene and its `.meta` together. Update active paths and regression references when moving assets. [Experiments](EXPERIMENTS.md) · [AGENTS](../AGENTS.md).

Run `bash Tools/Unity/Regression/run.sh --build-player` after Unity reimports. SCENES01/EXPERIMENTS01/CLEAN-04 historical migrations and retired sandbox lists are in Git history; do not rerun them. Retain the current saved sandboxes and their useful assets. No Unity regression result is asserted by POLISH_PREP01.
