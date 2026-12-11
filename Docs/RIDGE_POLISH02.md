# RIDGE_POLISH02 — scale hierarchy (optional, unapproved)

2026-12-11 | Derived only from the saved POLISH01 tree sandbox. A clean saved Edit Mode scene is required. Run `AirCombat.RidgeTreesAuthoring.InstallHierarchy()` after compile. Opens existing output without rebuilding. New scene `Assets/_Project/Scenes/Sandboxes/RidgePolishHierarchySandbox.unity`; independent mutable mesh and material copies. Accepted RIDGE, POLISH01, WALL08J, shared F ground, camera, lighting and missions unchanged.

| Key | Shape | Trees |
| --- | --- | --- |
| F5 A (default) | exact POLISH01 control | exact saved 7 groups / 32 trees |
| F6 B | control | organic 6 groups, 32 trees |
| F7 C | incised lower green faces | original trees, same XZ/yaw/scale; root height reseated |
| F8 D | incised lower green faces | same organic trees as B, reseated |

Only shared edges of eligible upward green triangles entirely below Y65 may split; no rock/snow or material-boundary edits, new footprint, raised vertex, separate apron or random per-vertex bumps. Original vertices remain unchanged. Shared edge cuts use a coherent oblique field, tapered near the ground seam and upper limit, capped at 3.2u and by local projected triangle altitude. Exact closed-shell validation, unchanged bounds and rock/snow position/normal checks. Fresh exact Y78 bakes per shape, compare outline and fill area; only one real ridge obstacle active. F9/F10 actual collision probes, no-clip OFF. Trees remain visual only. Organic trees use common valid seats on both surfaces and preserve specimen palette and height range. No increase in tree count confounds the comparison.

Review at the same flight position and both sides of the ridge. Prefer restrained local cuts, not an all-over mosaic or growths; reject C/D if the secondary scale is not visibly useful or if terrain-shadow/ground seams regress. If B alone works, keep the geometry unchanged. No promotion or cleanup before visual choice and technical signoff. Local Unity compilation, installation, exact radar registration, flight, shadows and performance are unverified until run.

**Local review outcome:** root-lifetime fix resolved the installer exception; user screenshot shows D with F9 181/181 blocked. User reports the trees still feel like arbitrary props masking the terrain and lacks systemic visual coherence. Not approved. Do not iterate tree distribution further before testing bare slope grammar in [RIDGE_POLISH03](RIDGE_POLISH03.md). This is not a full collision or performance signoff.
