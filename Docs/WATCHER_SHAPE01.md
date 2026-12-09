# WATCHER01 — RE01 silhouette review

2026-12-10 | Base `ea8e9d0`. First geometry pass for the existing Reaper-like unarmed recon drone; not a new vehicle or a combat migration. A3 Upright Bull is selected as the working Dominion insignia in [faction identity](FACTION_VISUAL_IDENTITY.md).

## Install and review

Apply patch, compile, run `AirCombat.WatcherShapeAuthoring.Install()` in saved Edit Mode. The installer creates `Assets/_Project/Scenes/Sandboxes/WatcherShapeSandbox.unity`, or opens it if it already exists. Three persistent generated meshes are stored in `Assets/_Project/Art/Aircraft/Dominion/RE01_Watcher/ShapeReview/`. No changes to the existing visual/combat prefab, mission, Build Settings, shader or gameplay. The shared camera and combat lighting are reused. The scene uses the same stock material family on all four displays, with the old gold accent neutralized on the original instance only. Final gray paint and burgundy/A3 markings are deliberately deferred until silhouette selection.

| Display | Geometry |
| --- | --- |
| W0 Original | Existing RE01 visual prefab and original pusher rotor. |
| W1 Longbow | Slim midbody, fuller observation nose, clean taper, shallow V tail. |
| W2 Surveyor | Broad blunt sensor bay, shoulder wing root, ventral equipment fairings, medium V tail. |
| W3 High-V | Swept outer wing, compact middle, high open V tail. |

All candidates keep the 25-unit span of the existing wing, the forward body extent +9, rear collar near the original -8 body and the actual existing rotor asset and socket at (0, .15, -8.85). The models are closed faceted lofts and equipment pieces, built and saved in the Editor, not runtime generation. Actual mesh count and visual clearance are logged/checked locally; no new collider, flight, animation, patrol, target, HP or hitbox work. The original combat collider envelope is unchanged and must be reviewed before promoting a new silhouette. W1–W3 are temporary review labels, not reserved unit names.

Play: F6 toggles close / 80-unit game scale, F7 rotates every aircraft 45°, F8 changes between 50° and top view, R resets. Compare the same camera and material treatment; inspect from side/oblique angles in Scene View. No runtime mesh generation. Validate successful compile, saved scene, normal rendering, rotor clearance, readable shape at game scale and unchanged production RE01. Unity is not available in the patch authoring environment; local compile/visual checks pending. Select shape, then paint/insignia in a separate pass.

2026-12-10 | User reviewed W0–W3 locally and prefers W0 clearly; original geometry accepted without further refinement. Keep the saved shape review and generated candidates as historical comparisons. Next: [WATCHER02](WATCHER_PAINT02.md), original-shape livery only.
