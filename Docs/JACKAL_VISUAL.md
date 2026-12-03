# JACKAL01 — Dominion visual study

Fictional arcade aircraft inspired by the broad straight-wing silhouette of a heavy attack aircraft, rather than a second delta fighter. The model is visual only, with no flight AI, damage, firing or physics. Length 15.01 units, span 16.10 units; 32 mesh parts, 1228 triangles. Long blunt armored nose with cosmetic dark insert, high separated twin engine nacelles, narrow nearly straight wings, paired tail fins, cold grey paint with red Dominion tip stripes. All dimensions and colors provisional until the game-view review.

`Tools/Blender/build_jackal.py` is the reproducible source. Plain Python writes `Assets/_Project/Editor/JackalGeometry.json`; Blender background mode additionally writes `Resources/Blender/Jackal.blend`. JSON is included so Blender need not run for Unity review. The generator checks closed oriented topology and triangle area for each solid.

Run **Air Combat > Sandbox > Jackal - Build Visual Sandbox** once in Edit Mode. It creates a new visual-only `JackalVisualSandbox` scene and `Jackal.prefab`, with independent Jackal meshes/materials, existing Lynx, Viper and IN01 prefab references, and the same lighting and 50-degree comparison camera as the Viper study. Left to right: Lynx, Jackal, Viper, IN01. **Jackal - Toggle Comparison Scale** switches orthographic size 30/80. No changes to existing assets/scenes, gameplay or build settings. Do not regenerate once the assets exist.

Inspect silhouette, nacelle spacing, nose and paint against the existing fighters at both scales before implementing an isolated game trial. VIPER06 rocket visuals provisionally accepted; final VFX polish parked. No Unity compile or playtest in the patch environment.

## JACKAL02 — silhouette polish (pending local review)

User accepted the basic V1 silhouette but wanted more character. Keep the wing meshes, length and span; broaden the blunt armored prow and its cosmetic dark nose insert, separate and raise the nacelles, give them slanted recessed dark intakes and darker paint, enlarge the twin fins and widen the horizontal tail slightly to support them. 32 parts, 1324 triangles; length 15.01, span 16.10. No gameplay changes.

With the existing Jackal assets installed, run **Air Combat > Sandbox > Jackal - Apply V2 Polish** in Edit Mode. It updates existing mesh/material assets in place and changes only the two nacelle material references on the existing prefab. No scene rebuild or Blender required. The generator and JSON are synchronized. Review the saved comparison scene at close and gameplay scale; Unity compile and visual verification pending.

## JACKAL03 — H-tail correction (pending local review)

User review: V2 is more expressive, but tail fins appear to cross the exhausts. Keep all 28 non-tail parts and the complete palette byte-identical in the generated geometry. Widen the H-tail to 10.7 units, place outward-canted fins outside the nacelles, and lower/recess the middle stabilizer to leave the exhausts unobstructed. 32 parts, 1364 triangles; overall span and length unchanged (16.10 / 15.01). Analytical orthographic projection at the comparison camera's 50-degree pitch and matching heading shows zero overlap of either tail mesh with the same-side exhaust meshes. Other headings and actual Unity rendering require visual review.

For an installed V2 model run **Air Combat > Sandbox > Jackal - Apply V3 Tail Fix** in Edit Mode. Only the four existing tail mesh assets are updated; GUIDs, prefab, materials, other meshes and scene stay unchanged. Fresh builds use V3 geometry directly. No AI or weapon changes. Unity compilation and play-mode appearance not verified here.

## JACKAL04 — integrated H-tail (pending local review)

User confirmed V3 after restarting Unity; exhaust obstruction is resolved, but the thin tail resembles a separate spoiler. V4 broadens the stabilizer chord, brings the leading edge forward while keeping the engine-span section low, widens the trapezoidal fins with less outward cant, and slightly fills out the aft hull. Tail span reduced from 10.70 to 10.36; main wing span and overall length remain 16.10 / 15.01. Exactly five parts change (four tail meshes and central hull); other 27 parts and palette are unchanged. 32 parts, 1384 triangles. Projection at 40 and 50 degrees with comparison heading shows no tail/exhaust overlap; at 60 degrees some overlap remains in projection. Actual Unity visuals and other headings need review.

Run **Air Combat > Sandbox > Jackal - Apply V4 Tail Polish** in Edit Mode. The updater forces synchronous JSON import and explicitly replaces mesh vertex/index data on the existing assets before saving; GUIDs, prefab, materials and scene are retained. Fresh builds use V4 directly. No Blender run or gameplay changes needed. Unity compile and visual validation pending.


## JACKAL05 — compact central tail (pending local review)

User confirmed V4 still reads as a separate rear spoiler. Abandon the wide H-tail rather than enlarging it again. Extend the central aft hull slightly, replace the crossbar with two short swept shoulders (total span 4.10 units), and mount two moderately canted fins close to the centerline. The shoulders stop inside the engines' inner envelope. The main wing span remains 16.10 units; overall length increases from 15.01 to 15.37. Exactly the same five named mesh assets are updated; 32 parts, 1360 triangles. All other geometry, materials and prefab references are unchanged. Orthographic projection at 40/50/60 degrees in the comparison heading has no tail/exhaust overlap; other headings and actual Unity visuals are unverified.

Run **Air Combat > Sandbox > Jackal - Apply V5 Central Tail** in Edit Mode. The same synchronous import and in-place vertex/index update as V4 retains GUIDs and the comparison scene. No Blender run, scene rebuild, AI or combat changes. Review close and gameplay scale before accepting the model.
