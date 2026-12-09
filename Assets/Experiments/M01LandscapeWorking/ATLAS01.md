# M01 ATLAS01 — editor-only landscape survey

User requests automated complete coverage before any seam/polish edits. Retain the saved F scene and all decoration/ground banks as-is. The production follow is orthographic; read its serialized pitch, yaw, half-size and the flight session's player/rig offset plus mission cruise altitude. Use a hidden, temporary URP base camera with the existing camera settings, volume and lighting; no player motion, HUD stack, gameplay simulation or scene save. The fixed 1600x900 frame aspect is a survey convention, not a claim about the user's Game View aspect.

## Run (saved working scene, Edit Mode)

- `M01GeographyStudy02.LandscapeAtlasAuthoring.Test()` — overhead plus two representative flight frames (B5 and B3). Inspect color, shadows and scale before a full run.
- `M01GeographyStudy02.LandscapeAtlasAuthoring.CaptureAll()` — full 5200 x 5200 terrain extent, including margins. One render per editor update. The CLI returns after scheduling the local editor job; completion is recorded on disk and logged. Do not edit the scene, change lighting or enter Play Mode during the job.
- `M01GeographyStudy02.LandscapeAtlasAuthoring.Status()` / `Stop()` — status or cancel. Stop leaves completed files; a new run creates a new timestamped folder, not a resume.
- `M01GeographyStudy02.LandscapeAtlasAuthoring.FramePoint(x,z)` — approximate Scene View framing at a review coordinate (not an exact runtime camera screenshot).

## Output

`Library/M01Atlas01/<UTC timestamp>_full/` (or `_test`); `Library/M01Atlas01/latest.txt` holds the most recent run's absolute path. Outside Assets, no import or Git churn.

- `gameplay/`: full 1600x900 JPEGs (quality 94), e.g. `B5_0501_R22_C08.jpg` (illustrative name only).
- `review/overview.png`: 3072x3072 north-up full-map overview, with a different camera altitude and zoom; use for composition, not for judging gameplay-scale shadows.
- `review/*_sheet_*.jpg`: 4-column contact sheets, at most 12 numbered frames each; thumbnails 400x225.
- `review/index.csv`: frame ID, sector, global row/column, ground-center X/Z, camera position and relative full-frame filename.
- `review/index.html`: clickable sector overview and individual full-resolution frames (keep next to gameplay folder for full links).
- `review/settings.txt`, `status.txt`: actual camera values, estimated footprint, completion state. Only COMPLETE means all planned frames and sheets were written.

The global grid is computed in the camera's projected world axes, with at least 20% neighboring overlap and coverage of the ground-to-highest-art projection bounding box. Sector IDs group frames by their ground-plane center; screenshots may cross sector edges, intentionally. Gameplay near/far clipping stays unchanged: tall cliffs may be clipped or occlude surfaces, so projection coverage does not guarantee visibility of every surface. The overhead overview complements it. No arbitrary zoom or camera lead changes; lead is irrelevant when the center itself is explicitly positioned.

Editor captures do not simulate moving actors, gameplay effects or runtime initialization. Actual URP rendering, color/scale match, memory/time and compilation must be verified locally. If the test differs visually from flight, fix the capture before running the full survey. Atlas images are diagnostics, not art changes. Next: review contact sheets, identify frame IDs/coordinates, then targeted seam/composition fixes and performance profiling.
