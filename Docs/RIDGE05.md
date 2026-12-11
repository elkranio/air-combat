# RIDGE05 — local slope depth / height readability

2026-12-11. User chose RIDGE04A (the geometry shown in the palette screenshots) at the current 0.8x of RIDGE03 and B3 Deeper (key 6 in RIDGE04P). RIDGE04 A/B/C geometry differences were too small to matter. Keep snow on for this comparison. Goal: make elevation and depth legible from the fixed game camera through lower secondary masses and intervening hollows, not global subdivision, repeating ribs, arbitrary color patches or a new grade. Work only on a central southern slope before extending the winning approach. No new mountain class, no M01 integration.

Install from clean saved Edit Mode after compilation: `AirCombat.Ridge05Authoring.Install()`. Requires the saved RIDGE04 sandbox and installed RIDGE04P B3 material assets. Copies the saved scene to `Assets/_Project/Scenes/Sandboxes/Ridge05GreenDividerSandbox.unity`. The F-ground excerpt, player, spawn, camera, scale, lighting and B3 material assets are reused. The actual saved RIDGE04A mesh is the control and remains read-only. B/C use separate mesh assets, with identical XZ coordinates, face indices, material slots and snow mask to A. Before creating them the installer checks that the original saved A triplet positions agree with the canonical A geometry seated on the copied ground; stop if A was independently modified. Only the affected faces have their vertices/normals replaced. No shared source edits or build settings changes. Repeated install opens the saved review.

| Key | Shape |
| --- | --- |
| F6 | A: exact saved RIDGE04A control |
| F7 | B: three local asymmetric diagonal raised spurs, shallow intervening hollows |
| F8 | C: stronger versions of those spurs, deeper intervening hollows |
| 4 | Snow on/off, same B3 stone in every shape |

NoClip required for mid-flight shape switch; pose preserved, exactly one active real obstacle, its editor-baked Y78 radar registered on switch (grid fallback presentation only). R resets as before. Palette locked to the actual installed B3 Deeper (#62677D), same original B3 transition material. No lighting/camera changes. Geometry remains 348 welded vertices / 692 faces, 640 top. Before seating, B and C each move 37 existing vertices in the central southern slope, affecting 108 faces; B height deltas -3.56..+27.65, C -12.10..+38.14. Exact height changes after seating depend on local F samples. Original highest peak and entire XZ perimeter preserved. Snow material assignments unchanged; some snow faces move with the local relief. Do not treat this as snow or foothill polish.

`python Tools/Geometry/Ridge05/generate.py [scratch-output]` derives B/C from canonical RIDGE04A with compact-support asymmetric diagonal fields. No randomized noise or new triangles. `python Tools/Geometry/Ridge05/test_geometry.py B` and `... C` checked 64 synthetic fits each, closed oriented connected genus-zero mesh, positive top normals and one connected Y78 slice; sampled central crest minimum Y88.55. Actual ground fit and actual radar bake are installer gates; compile, runtime comparison, visible self-shadow and player judgment remain unverified until local Unity review. A visual success is not implied by topology.

Next: select the most readable depth treatment in game view (or revise locally if neither is good). Do not extend to the whole ridge or modify snow/foothills until approved. WALL08J remains immutable and Phase 02 canyon work parked. M01PROD05 waits for green ridge acceptance.
