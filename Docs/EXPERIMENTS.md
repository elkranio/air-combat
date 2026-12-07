# EXPERIMENTS01 — standalone visual experiments

Standalone visual studies live under `Assets/Experiments/`, one self-contained directory per study:

| Study | Saved scene |
| --- | --- |
| VerdantAirfield | [Verdant Airfield](../Assets/Experiments/VerdantAirfield/Verdant%20Airfield.unity) |
| VerdantAirfieldArcade | [Verdant Airfield - Arcade](../Assets/Experiments/VerdantAirfieldArcade/Verdant%20Airfield%20-%20Arcade.unity) |
| GremlinDispatch | [Gremlin Dispatch - After Hours](../Assets/Experiments/GremlinDispatch/Gremlin%20Dispatch%20-%20After%20Hours.unity) |

These are still independent packages, with their original folder and asset GUIDs, assemblies, local render profiles and authored scenes. Their staging and capture tools remain in `Tools/AirfieldVariants/`; staging uses the same Experiments root in the disposable verification project. They are not campaign scenes and are not enabled in the player build.

## Integrated carrier studies

The four carrier variants (Baseline/A/B/A2) are already integrated visual assets of `_Project`. Open [CarrierComparisonSandbox](../Assets/_Project/Scenes/Sandboxes/CarrierComparisonSandbox.unity) or **Air Combat > Sandbox > Art > Carrier > DC11 Carrier Comparison**. The prefab variants remain in `_Project/Prefabs/Environment/`, with native art under `_Project/Art/Environment/DC11_Carriers/` and editor authoring under `_Project/Editor/Carrier01/`. No extra standalone carrier package is needed. A2 visual acceptance is a separate task.

## Rules for subsequent work

- Place new **standalone visual experiments** (including Codex art studies) in `Assets/Experiments/<StudyName>/`, with their scene, materials, meshes, prefabs, render profiles and any package-local scripts together. Do not create new study folders directly under `Assets/`.
- Integrated studies that use production assets belong under `Assets/_Project/`: reusable art in `Art/`, reusable prefabs in `Prefabs/`, editor tools in `Editor/`, and saved test scenes in `Scenes/Sandboxes/`. Campaign scenes belong in `Scenes/Missions/`. Existing ArtLab stays in `Assets/_Project/ArtLab/`.
- Keep standalone package-local assemblies, namespaces and serialized references independent. Do not merge them into the production runtime just to organize folders. Preserve `.meta` files when relocating Unity assets. Never regenerate saved authored scenes to relocate or open them.
- Before creating or promoting a visual experiment, read `HANDOFF.md` and `Docs/SCENE_LAYOUT.md`. Update authoring, staging, review and regression paths whenever moving assets. Do not add a scene to the player build unless requested. Keep authoring menus grouped, not one flat menu per experiment.

## Verification

After relocation, open Unity and inspect the three airfield scenes and the carrier comparison. Run `bash Tools/Unity/Regression/run.sh --build-player`; this includes the airfield render-profile regression. The migration itself does not run Unity or claim a passing Play Mode/build result. Third-party demo assets, ArtLab and mission/sandbox scene contents are not changed.
