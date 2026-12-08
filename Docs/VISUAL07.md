# VISUAL07 — authored trees, density and placement

Review outcome: 2 preferred for the airfield, 3 useful for dense forest, but neither accepted as final airfield composition. Proceed to [VISUAL08](VISUAL08.md); historical comparison now hold D + 0–3.

2026-12-09 | Base master `2fe1d1b31d54a0abd5cecc09cf12f33a078d9b81`. VISUAL06/0 won decisively. New procedural trees were too small and shrubs became visual noise. Preserve the authored models, dimensions and silhouette; test clustering and density only. Keep the approved light, object palette, Lush Contrast L terrain, existing polygon assignments, camera and original shrubs/stone mesh unchanged.

Open Phase01_Airfield_Working and enter Play Mode; focus Game View. Use 0–3, H hides the legend. No installer.

| Key | Direction | Target trees | Placement |
| --- | --- | ---: | --- |
| 0 | Original | 393 | Exact saved meshes |
| 1 | Groves | 393 | Cluster-weighted sites, 3.5 minimum center spacing |
| 2 | Woodland | ~590 | More trees, 2.85 minimum spacing |
| 3 | Dense Forest | 786 | Denser groups, 2.3 minimum spacing, crowns may overlap |

Counts are targets; actual counts can be lower if clearance/spacing prevent placement. Source counts are north 153, south 138, west/east 51 each. Original tree heights span about 2.6–7.3 units (median ~5), crowns about 1.7–4.9 units across. Static inspection of all four mesh assets confirmed 30-vertex bark runs, contiguous 90/138-vertex tree blocks and zero triangles crossing tree boundaries. Runtime extraction validates the same structure. Copy vertices by translation only, preserving normals, UVs and six material assignments; no procedural substitute tree, rescale or new shrub. Deterministic template shuffle and noise-weighted jittered sites; reuse existing terrain sampling and conservative hardscape/verge exclusions. Source trees are reused once in Groves if target is reached, then cycled for higher counts. Keep four combined meshes, cache generated variants, restore originals when leaving review or disabling, destroy temporary meshes on dispose. No asset mutation.

CLI: SelectDensity(int) 0–3 on Phase01LightingReview. Historical VISUAL06 is Ctrl+Alt+Shift+0–3; Ctrl+Alt VISUAL05, Ctrl+Shift VISUAL04, Ctrl VISUAL03, Alt palettes, Shift lights. Existing SelectWoodland(0..3) semantics retained. Starts with original woodland on 0.

Acceptance: compare identical framing. No miniaturization, floating trunks, fences/runway clipping or excessive visual clutter. Verify 0 restores original exactly and non-forest assets are unchanged; check logs for actual counts, spacing limitations, vertex counts, compile errors and frame timing. Test repeated switches and historical presets. No Unity execution or performance verification in the patch authoring environment. Select Good Enough before expanding across missions.
