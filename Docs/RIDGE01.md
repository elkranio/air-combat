# RIDGE01A+B — green divider / first macro review

2026-12-11 | User wants an elongated, naturally triangular mountain chain with varied heights, green feet blended into existing nonflat M01 terrain, warm rather than gray stone. The locked WALL08J remains the desert-wall class, not the mountain-divider template. [Terrain classes](CLIFF_WORKFLOW.md) · [WALL lock](CLIFF_LOCK01.md).

## Sandbox foundation

Run in one clean saved Edit Mode scene after successful compile:

```text
AirCombat.Ridge01Authoring.Install();
```

Creates `Assets/_Project/Scenes/Sandboxes/Ridge01GreenDividerSandbox.unity` and its own `Assets/_Project/Art/Environment/Ridge01GreenDivider/` native mesh/material assets. An existing saved review is opened without rebuilding. The saved WALL08J scene is copied only as a flight/daylight/HUD template; its copied obstacle, radar snapshot and flat meadow are removed from the NEW scene. The actual protected source scene, mesh, text and dependencies are not edited. No mission gameplay objects, forests, terrain generators, Build Settings, camera/flight settings, global URP changes or campaign integration. Uses existing Wall01Flight and scene-local editor cheats. New scene name does not use the protected WALL family prefix.

Copy only active saved `Geography Study 02 / Ground` MeshFilter/MeshRenderer tiles from `Mission01_FirstSortie.unity` whose bounds overlap the local patch: center world X=-240, Z=-360, half-extent 1060. Preserve original geometry, materials and orientation, translated to the local sandbox origin. Take whole tiles, not a resampled heightmap; bounds may extend beyond the selected patch. Verify continuous sampled ground coverage and nonflat height range during install. Read-only additive source is inspected for persistent tile references and world transforms, then closed without saving before creating any ground objects. Do not require SceneManager.SetActiveScene to return true during additive editor loading; validate the actual single active destination scene after closing the source. FIX01 corrects the original activation guard. The floor is visual context below Y78 in this flight study, not a copy of the M01 ground or forest collision indexes. Flight half-extent 850; spawn on south side at (-430,78,-365), heading east along the ridge. NoClip, infinite W/S fuel, hold Space x3 displacement; R retry. Disable NoClip in Play for actual ridge contact and warning tests.

## Macro form, first palette

One closed angular ridge with 17 nonuniform authored transverse sections, unequal crest elevations, saddles, asymmetrical flank/buttress profiles and tapering ends. Four principal peaks +218/+192/+179/+147 units relative to sampled terrain. 965 x 366 plan bounds; 191 welded vertices / 378 faces (272 upper surface). Green foot and weathered olive transition, provisional warm earth-brown rock #96734E. Reuse the actual selected M01 meadow materials for low feet; no gray palette, snow or props in this atom. The slope/height-dependent material zones are baked; no continuous rim, plateau, Boolean scars, multiple overlapping mountain cones or fine noise. Reference image sets form language, not an exact reconstruction. Final height, ridge width and material/cap choices are open for game-camera review.

Sample the actual saved F ground triangle height at each surface vertex before building the mesh. Bury outer toe vertices under the sampled ground; inspect samples every 5 units along toe segments and lower the endpoints if necessary. Buried closed bottom Y=-70. Top remains a single nonoverlapping XZ surface. One real RadarTerrainObstacle on the persistent mesh. Verify weld/edge orientation/connectedness/Euler/positive volume, positive upper face normals, single closed connected section at Y78.001 and central sampled crest above Y83. Bake actual Y78 radar; exact preferred, existing presentation-only grid fallback if exact bake fails. No false invisible wall or separate visual-only summit. F ground and original M01 are untouched.

## Review and next decision

1. Fly along both sides, around both ends and through the middle using NoClip. Inspect actual fixed camera, especially north side, silhouette, large facet character and foot transition. Is this a chain rather than four similar isolated pyramids? Is there enough natural asymmetry and readable height variation?
2. Disable NoClip in Play. Confirm real collision, proximity warning, radar startup, retry and no pass-through saddle. Check ground coverage around the review area. Actual performance is unmeasured.
3. If macro shape approved, adjust palette/green transition and compare no cap / restrained light cap / stronger snow cap as separate visual choices. Do not iterate detail, props or M01 placement before macro approval. No work on canyon routes until Phase 02 decision after playtest.

[Offline generator](../Tools/Geometry/Ridge01/README.md) includes synthetic fit tests; neither successful patch application nor offline geometry tests imply Unity compilation, local installation, actual flight or visual approval. No Unity execution claimed by patch author.

## Successor

User reviewed RIDGE01 and requested a smaller (.65 nominal), ribbed and cooler stone variant. See [RIDGE02](RIDGE02.md); retain this scene as comparison.
