# Repository instructions

## Unity Editor workflow

- For tasks involving Unity Editor interaction, use the installed `unity-pipeline` skill. Read the relevant skill references before running editor commands. Prefer Unity CLI connected to the already-open project editor for inspection, compilation, authoring, scene review, Play Mode and targeted tests.
- Check the target project, editor state, compilation status and unsaved changes before modifying or running anything. Wait for successful compilation before invoking authoring methods; inspect command results and Console errors before reporting success. Preserve unrelated scene changes and do not silently save or discard them.
- Do not launch a second Unity process against the open project. Use the existing batch regression runner when full regression/build verification is required; coordinate editor shutdown if necessary. If the CLI or skill is unavailable, report the limitation and use a safe documented fallback.
- Keep editor authoring entry points callable from CLI (public static methods where appropriate). For patch delivery, prefer a Git Bash command block chaining `git apply --check`, `git apply`, successful compilation and the specific authoring invocation with `&&`. Retain existing menu entries as a manual fallback. Never claim tests that were not run.

## Visual experiments and authored scenes

- All owned scenes inherit the production URP from Graphics Settings (`Assets/_Project/Settings/ArcadeCombat_URP.asset`). Do not install scene-local pipeline overrides. Keep lighting, fog and volumes scene-local; future quality tiers are separate from mission identity. See [RENDER01](Docs/RENDER01.md).
- Phase 01 production-facing visual reviews live in `Assets/_Project/Scenes/Polish/`. The working airfield scene is promoted here while its existing independent art package stays under `Assets/Experiments/VerdantAirfieldArcade/`. Preserve references and GUIDs; do not generate or restore retired variants. See [Phase 01 polish](Docs/PHASE01_POLISH.md). The active M01 landscape workbench is `Assets/_Project/Scenes/Polish/Mission01_Landscape_Working.unity`; F authoring data lives under `Assets/Experiments/M01LandscapeWorking/`. Do not regenerate retired A–E landscape studies.

- Place new **standalone visual experiments** (including Codex art studies) in `Assets/Experiments/<StudyName>/`, with their scene, materials, meshes, prefabs and any package-local scripts together. Do not create new study folders directly under `Assets/`.
- Integrated studies that use production assets belong under `Assets/_Project/`: reusable art in `Art/`, reusable prefabs in `Prefabs/`, editor tools in `Editor/`, and saved test scenes in `Scenes/Sandboxes/`. Campaign scenes belong in `Scenes/Missions/`. Existing ArtLab stays in `Assets/_Project/ArtLab/`.
- Keep standalone package-local assemblies, namespaces and serialized references independent. Do not merge them into the production runtime just to organize folders. Preserve `.meta` files when relocating Unity assets. Never regenerate saved authored scenes to relocate or open them.
- Before creating or promoting a visual experiment, read `HANDOFF.md` and `Docs/SCENE_LAYOUT.md`. Update authoring, staging, review and regression paths whenever moving assets. Do not add a scene to the player build unless requested. Keep authoring menus grouped, not one flat menu per experiment.

## Cliff and documentation guardrails (WALL04RF)

- Read [current cliff workflow](Docs/CLIFF_WORKFLOW.md) for terrain tasks. Keep the accepted WALL04RF scene, original CL06 prefabs and shared F banks read-only. Work on one local crest join before editing the whole massif. No separate global plateau lid, visual-only collision divergence, or relaxed topology checks to force a bake. Blender is a valid fallback for difficult local mesh editing; preserve explicit geometry contracts.
- After Git changes remove a scene or its dependencies, wait for refresh/compile and explicitly reopen the retained saved scene. Never save a missing-mesh view or auto-discard unrelated edits. Before calling a bake successful, verify saved scene changes and actual Play Mode cache registration. Re-bake only after geometry changes, never during flight.
- For a requested implementation, deliver the actual verified patch/script rather than repeating an approved plan. Distinguish patch applicability, compile, installer execution, topology, visual acceptance and measured profiling. If the unity-pipeline skill or editor is unavailable, state that explicitly.
- Keep HANDOFF short: current baseline, one next task, unresolved constraints and links to history. Mark retired installers and failed experiments as historical; do not revive them in the resume path.
