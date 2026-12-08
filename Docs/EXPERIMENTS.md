# Visual studies — Phase 01

The second of the three Codex airfield studies, Verdant Airfield - Arcade, is the current working reference. Open [Phase01_Airfield_Working](../Assets/_Project/Scenes/Polish/Phase01_Airfield_Working.unity). Its private meshes, materials and prefabs remain in `Assets/Experiments/VerdantAirfieldArcade/`, retaining their GUIDs. The scene itself is in the production-facing `Scenes/Polish` workbench, not the player build. RENDER01 removes the standalone profile component and assembly; the old renderer assets are inactive references. Use the same global URP as campaign scenes.

VerdantAirfield (variant 1) and GremlinDispatch (variant 3) are retired with their private packages. The old staging/capture scripts and comparison previews are historical under `Tools/Archive/AirfieldVariants/`; they intentionally refer to the former package layout and are not runnable production tools. The source of any retired asset remains in Git history, not in the active project.

The integrated DC11 carrier variants remain under `_Project/Prefabs/Environment/` and `_Project/Art/Environment/DC11_Carriers/`; keep `CarrierComparisonSandbox`, existing authoring and all other useful integrated reviews. Third-party demos and ArtLab are unchanged.

For a new standalone study, use `Assets/Experiments/<StudyName>/`. For Phase 01 production-facing visual reviews, use `Assets/_Project/Scenes/Polish/`; integrated gameplay trials remain in Sandboxes. Keep package-local dependencies independent until deliberately promoting assets. See [scene layout](SCENE_LAYOUT.md), [polish workflow](PHASE01_POLISH.md) and [repository instructions](../AGENTS.md).

After import, open the working scene and Play to inspect the shared profile and MSAA. The regression render probe checks the production pipeline across standalone/additive airfield, ArtLab, M01–M05 and CombatSandbox. No new Play Mode test or build is claimed here.
