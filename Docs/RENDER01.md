# RENDER01 — shared production URP

Phase 01 playtest preparation. Use one active pipeline for all owned scenes, including the working airfield and ArtLab. No new quality tiers or scene regeneration.

- Graphics Settings default: `Assets/_Project/Settings/ArcadeCombat_URP.asset` (existing GUID). Both existing Quality Settings entries inherit it; their other platform/quality settings stay intact.
- Keep the existing production asset: MSAA 4x, render scale 1, HDR, depth/opaque textures, shared PC renderer and existing SSAO, 4096 main shadow atlas, 600 shadow distance, four cascades. Do not copy the isolated airfield renderer over production: its disabled textures/features differ from the production contract. No FXAA/TAA added.
- Remove the saved airfield profile component and its dedicated script/assembly. CombatLightingRig retains scene sun/ambient ownership but no pipeline ownership. ArtLab retains its static camera without overriding URP. Legacy authoring method signatures remain for compatibility; they no longer set a pipeline. Leave old unused URP/renderer assets and third-party packages alone in this pass; they are not active defaults. No camera, geometry, material, mission tuning, scene GUID or build list changes.
- Lighting, fog and volumes remain scene-specific. Later quality tiers may select different URP assets if justified; do not implement mission-specific overrides.

## Validation — pending Unity

1. Exit Play Mode, apply the patch, reimport and compile in the existing editor. Open `Phase01_Airfield_Working`, enter Play Mode; compare at 1x Game View and target resolution. Check actual effective MSAA (Frame Debugger/render targets), aircraft/runway edges, shadow appearance and SSAO. The shared renderer is not visually identical to the old airfield profile.
2. Review M01–M05 and especially M04/M05 water, shadows and VFX. Check frame pacing on target hardware. MSAA setting is not a GPU benchmark.
3. Run `bash Tools/Unity/Regression/run.sh --build-player`. The updated render probe checks the default asset, quality entries, MSAA, additive and standalone transitions, and editor restoration. No runtime result is claimed by this patch. Build scope is still the currently enabled scenes.
