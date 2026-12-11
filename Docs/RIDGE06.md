# RIDGE06 — vertical-only divider comparison

2026-12-11. User prefers RIDGE05C deep relief and B3 Deeper with snow; RIDGE05 screenshot from north shows a local summit at or near Lynx cruise height. Goal: raise the visible ridge and its central saddles, not widen its footprint, change palette, or add triangles. Previous sandbox remains unchanged. This is a review, not approved production geometry.

Install from one clean saved Edit Mode scene after compilation: `AirCombat.Ridge06Authoring.Install()`. Requires the actual installed RIDGE05 scene and canonical C text, plus its existing B3 materials. Creates `Assets/_Project/Scenes/Sandboxes/Ridge06GreenDividerSandbox.unity` and independent meshes under `Art/Environment/Ridge06GreenDivider`. Repeated install opens the saved review. Copies the saved scene, never modifies M01, F banks, RIDGE05 or WALL08J. Exact saved C triplets are checked against the canonical C mesh seated using the same actual ground triangles before derivative mesh creation. A locally changed source or partial output is a stop, not permission to overwrite. No new build settings.

| Key | Vertical scale of positive relief above local ground | Minimum central crest in 64 synthetic fits |
| --- | --- | --- |
| F6 | 1.15x | Y96.44 |
| F7 | 1.30x | Y104.32 |
| F8 | 1.45x | Y112.20 |

4 toggles snow; B3 remains fixed. NoClip is required to switch solid geometry during flight; pose is preserved. Default is F6. R resets as before. Camera and lighting remain fixed. For actual collision tests disable NoClip in Play Mode without saving a change to the original reference.

The new vertex Y = original seated Y + (factor - 1) * max(0, original seated Y - sampled ground Y). X and Z, buried toe/base, face indices, material tags and snow mask remain unchanged; recompute affected flat face normals. All variants retain 348 welded vertices / 692 faces, 640 top. A larger Y78 cross-section is a necessary consequence of taller sloping geometry, not horizontal scaling. Closed side-peak sections can appear at Y78; these are actual visible rock, not fabricated barriers. Low outer foothills and ends can remain flyable, but no gap is permitted in the central barrier. The installer checks closed oriented connected genus-zero topology, upward top faces, sampled crest above Y90, and a single connected main Y78.001 section spanning the central 360 units with sampled individual solid width >7 units every 2 units. Additional closed side-peak loops are allowed. Each variant gets its own editor-baked radar data (exact preferred; grid fallback presentation only). No radar geometry from another variant is reused. These are local sampled gates, not a proof of all flight paths or of final mission placement.

`python Tools/Geometry/Ridge06/test_geometry.py 1.15` (also 1.30 and 1.45) tests 64 synthetic ground fits each from canonical C. All 192 passed, preserving XZ and buried vertices, valid topology, closed loops, continuous sampled main barrier and the crest minima shown above. Real ground, radar bake, Unity compile and visual/flight acceptance remain local checks. Do not equate synthetic testing with actual M01 fit. Select vertical scale before further snow, northern slope, or foothill polish. No campaign changes until green ridge acceptance; Phase 02 canyon work parked.
