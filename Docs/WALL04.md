# WALL04 / WALL04RF — historical local seam and radar baseline

2026-12-10 | Saved scene `Assets/_Project/Scenes/Sandboxes/Wall04SeamSandbox.unity` at `3a8bf6a`; open directly. User accepts local seam improvement and corrected radar silhouette. No measured performance result. The subsequent WALL05 lid was rejected. Superseded by WALL06–08 work; current task is [WALL08G](CLIFF_WORKFLOW.md). Keep this scene read-only as historical source.

## Geometry

Source: WALL03A fine lip, with 25 independent CL06-based chunks (9 front, 7 interior, 9 rear). WALL04 samples actual adjacent front-row triangle intervals along +Z and searches valley shoulders at Y78. Candidate widths 22/30/38/46 units, central groove 3.5–6.5 plus embedding bias, local fill limit 18–22 units. Separate closed faceted strips taper above flight altitude and stop below the crown. Five of eight joins were accepted by the builder (02, 03, 04, 05, 07; saved assets in `Assets/_Project/Art/Environment/Wall04Seams/`). Preserve the original 25 meshes and transforms. This is not a welded Boolean union. Embedding samples do not prove complete overlap; some remaining dark seams and upper intersections are visible. Rear and plateau are not finished. Each bridge has its own `RadarTerrainObstacle`.

## Radar bake — current behavior

WALL04R exact union failed before saving. WALL04RF retries exact, then uses a 2-unit world XZ cell-center grid on the actual Y78 sections; OR occupancy, merge contiguous runs into fill rectangles and emit only occupied/empty boundaries. Odd crossings retry at Z +/-0.001 then report source and row and stop. No convex hull or runtime union. Fallback is **HUD-only**, not a collision or warning approximation. Original closed bodies remain authoritative for flight and projectile hits. Exact mode may be used for warning by the existing cache path.

The snapshot on the massif root is serialized in the saved scene. Start validates source references, matrices, obstacle registration/count and (in Editor) dependency hashes; cache uses scene, global obstacle revision and altitude tolerance. Re-bake after editing/moving/rotating the massif or changing source assets. For diagnostic A/B disable the snapshot before Play and re-enable after. Check startup message `WALL04R: active Y78.0 union` and mode, not just editor bake success. If rejected, per-rock radar returns; inspect exact log rather than assuming it baked. No runtime global reconstruction.

For **changed geometry only** after compile in one clean saved Edit Mode scene, use `AirCombat.Wall04RadarAuthoring.Bake()` for WALL04. A future derived scene must have its own correctly scoped bake (do not accidentally open and overwrite WALL04). Open saved WALL04 normally to resume; no install or rebake needed if unchanged. `AirCombat.Wall04Authoring.Install()` is historical construction, not a resume step.

## Verification debt

Visual seam and unified radar accepted in local Play. Actual slowdown cause and speedup not measured. Deliberate bridge contacts, warning, retry, full frame profile and any future plateau integration must be checked. See [cliff workflow](CLIFF_WORKFLOW.md). No M01 or campaign asset changes in WALL04/R/RF.
