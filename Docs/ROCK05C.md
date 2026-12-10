# ROCK05C — keep the hero peak

2026-12-10 | User compared A/B at x0.5 and prefers ORIGINAL's hero. B's dense central ribs and revised snow are rejected. Keep the central double summit and its large planes. Change only supporting ridge and ground contact. This is a separate visual study, not production M01.

## Build and fly

Exit Play Mode; save or deliberately discard any unrelated dirty scene edits in Unity before invoking the installer. Apply the patch, run `bash Tools/Blender/ROCK05C/run.sh --render` (optional render flag), wait for FBX import and `unity recompile`, then `unity command --project-path "E:/Unity/air-combat" script eval 'AirCombat.Rock05CHybridAuthoring.Install();'`. Menu: Air Combat > Authoring > Rocks > ROCK05C - Hybrid comparison. The installer reports the individual editor guard states if blocked; never silently saves/discards existing work. Source: saved ROCK05 reference flight scene. Output: `Assets/_Project/Scenes/Sandboxes/Rock05CHybridSandbox.unity`. Existing destination opens without regeneration. Original and B remain untouched. `.blend` and two optional renders under `Resources/Blender/ROCK05C/`; FBX under `Assets/_Project/Art/Environment/Rock05CHybrid/`.

Same original flight, material assets, lighting, fixed camera and matched scale/anchor as B. Play: `1` x0.3, `2` x0.5 (default), `3` x1, `B` original/C, `R` retry, standard WASD. No obstacle components, weapons, campaign changes or collision test. The forest uses the original deterministic placement sequence; surviving trees are reseated on the C surface, invalid sites omitted rather than replaced. Tree size/style unchanged.

## Geometry and checks

- 116 original central surface triangles (including every original snow face) locked with exact original coordinates, indices, winding and material slots. No retriangulation across their edges; the hero is the original, not an approximation.
- Rework eastern subordinate ridge with a stronger first shoulder and lower distal spur. Local heights adjusted outside locked faces, only eight original exterior faces subdivided with individually placed interior support anchors. No new summit ribs or global noise.
- Cut the lower grass/rock transition along a varying continuous contour only outside the locked region. Preserve the same rectangular buried perimeter, material family and 308-unit crown. One closed source mesh, FBX render-only partitions as before.
- Offline cage: 244 vertices, 442 surface triangles / 484 total; positive volume, nondegenerate faces and two opposite directed incidences on every edge; exact locked-face comparisons passed. Python syntax, shell syntax and patch application checked. Preview is a geometry projection, not a Blender/Unity render. Blender and Unity unavailable to patch author, so local render/import/compile/flight checks pending. Do not treat shape as accepted or collision-ready.

Review at x0.3 and x0.5 first: verify peak is unchanged at matched pose; inspect the eastern shoulder and the rock/grass boundary in flight, then the back. Do not promote solely on the numerical checks.
