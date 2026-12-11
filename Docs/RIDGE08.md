# RIDGE08 — summit silhouette polish

Source: saved `Ridge07GreenDividerSandbox.unity`, `RIDGE07 / Variant Full`. User accepted the RIDGE06 F8 vertical scale (1.45 relative to RIDGE05C), B3/deeper and RIDGE07 slope relief direction. Before snow distribution, remove the most unpleasant thin, scissors-like summit tips; retain some sharp peaks and vary the crown shape. This is a review, not final approval.

## Geometry

Keep the ground excerpt, player, fixed camera, lighting, B3, existing snow material regions, all foot and buried geometry, and the original XZ footprint. Select canonical apex IDs 19, 29, 49, 28, 31, 34; requested vertical cuts 15, 13, 14, 9, 6, 6 units respectively, with different small plane tilts. Clip each incident triangular fan by its own oblique plane, preserving the original planes below the cut. Retain the main peaks 20 and 26 unchanged. Avoid adjacent summit fans. On actual seated terrain limit the cut to 83% of the smallest tilt-adjusted neighbor gap; skip unsafe cuts or rings at/below Y90. At least three cuts required. No smoothing, global height change, shoulder or periodic rib pattern. The cap inherits the source triangle's actual material slot; no snow painting in this atom.

Verify the saved RIDGE07 Full triangle triplets against canonical seated data, preserve untouched vertices/normals/material assignments, use one continuous closed authoritative mesh per active variant. Validate positive volume, welded manifold, genus zero, positive upward top faces and central Y78 barrier. Bake each variant's radar in Edit Mode with the existing HUD-only fallback. All removed volume is above Y90, and outer portions of split triangles retain their original planes, so cruise sections are geometrically equivalent (segment subdivision and float rounding can differ). No extra collision proxy.

`python Tools/Geometry/Ridge08/test_geometry.py`: 64 synthetic grounds, 5–6 accepted cuts, 373–380 welded vertices, 742–756 triangles, 660–667 unchanged source faces, watertight oriented topology and Y78 section Hausdorff deviation below 0.00002 units in this run. Real terrain and Unity compilation/flight not executed by patch author. Installer logs exact counts and rejects unsafe geometry. Actual visual silhouette, F9/F10 collision, NoClip-off end pass, and snow review remain local tests.

## Install/review

Clean saved single Edit Mode scene; compile; `AirCombat.Ridge08Authoring.Install()`. New separate `Ridge08GreenDividerSandbox.unity`. F6 exact RIDGE07 Full; F8 polished (default); 4 snow on/off; F9 central barrier probe; F10 60-unit forward sweep. NoClip needed to switch meshes in flight. Previous scenes, M01, WALL08J and shared art unchanged. No need to regenerate earlier scenes. Next only after acceptance: snow geography, then remaining foothill polish if needed.
