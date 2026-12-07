# Repository instructions

## Visual experiments and authored scenes

- Place new **standalone visual experiments** (including Codex art studies) in `Assets/Experiments/<StudyName>/`, with their scene, materials, meshes, prefabs, render profiles and any package-local scripts together. Do not create new study folders directly under `Assets/`.
- Integrated studies that use production assets belong under `Assets/_Project/`: reusable art in `Art/`, reusable prefabs in `Prefabs/`, editor tools in `Editor/`, and saved test scenes in `Scenes/Sandboxes/`. Campaign scenes belong in `Scenes/Missions/`. Existing ArtLab stays in `Assets/_Project/ArtLab/`.
- Keep standalone package-local assemblies, namespaces and serialized references independent. Do not merge them into the production runtime just to organize folders. Preserve `.meta` files when relocating Unity assets. Never regenerate saved authored scenes to relocate or open them.
- Before creating or promoting a visual experiment, read `HANDOFF.md` and `Docs/SCENE_LAYOUT.md`. Update authoring, staging, review and regression paths whenever moving assets. Do not add a scene to the player build unless requested. Keep authoring menus grouped, not one flat menu per experiment.
