# M01 / EAST_RIDGE_POLISH03 — targeted right-wall support pass

This pass is a narrow follow-up to the installed EAST_RIDGE_POLISH02 candidate. The user accepted the broader east-ridge macro split, but a gameplay-angle review found the flight-facing right wall reading as too thin in one of the central approach shots. The goal is not another global redesign. Keep APEX05B/A7, RIDGE_INTERIOR12B, the west ridge, palette, materials, flight system and the established POLISH02 macro silhouette.

## Candidate / generation

- Derive independently from the currently installed EAST_RIDGE_POLISH02 meshes Layout_13–17 only. Layout_12 stays untouched. Add visual body to the flight-facing right wall through broad mid-height support masses and a slightly heavier base, not through fine teeth or a new peak pattern.
- Preserve XZ, end rows, buried closure, existing face topology and all faces crossing Y78 and Y78.001 exactly at float32 runtime levels. Use the established 01 validator for closed oriented mesh, retained rim, nonadjacent intersections, one rock contour and atlas validity.
- `python Tools/Blender/M01_EAST_RIDGE_POLISH03/sculpt.py` generates five exports and an independent `M01EastRidgePolish03Authoring.cs` from the current 02 installer contract. No 02 asset is overwritten. Install from the clean saved current 02 sandbox in idle Edit Mode: `AirCombat.M01EastRidgePolish03Authoring.Install();`. Menu: Air Combat / Authoring / Missions / M01 EAST_RIDGE_POLISH03. The inherited installer validates the retained A7 / INTERIOR12B references, the five 02 source bindings, ground burial, camera clipping, route, all six joins and the isolated map.
- Run the immutable WALL08J verification before and after the install. This patch is still a review candidate; actual Unity generation, visual acceptance and flight tests remain pending on the user's checkout.
- Review priority: the previously thin right wall should read as part of a heavy mountain mass from ordinary flight distance. If the wall becomes bloated or loses the useful dark notch, back off the support lobes rather than widening the whole ridge.
