# ART_CAPTURE01 — targeted Edit Mode art review

Shared Editor-only tool `AirCombat.ArtCapture` for active saved flight scenes with one active `ArcadeCameraFollow`. No Play Mode, scene changes/saves, camera/aircraft teleport, runtime scripts or Assets captures. Uses the existing atlas URP single-camera render-request method with the current serialized pitch/yaw/orthographic size and saved camera-to-aircraft height. The frame center is explicit, without aircraft lead. Captures include current unsaved visual edits but never save/revert them. Use a single saved scene outside Prefab Mode, idle after imports/compile.

CLI expressions (pass to `unity command --project-path "E:/Unity/air-combat" script eval 'EXPRESSION'`):

| Expression | Result |
| --- | --- |
| `AirCombat.ArtCapture.CaptureObject("Layout_05");` | One gameplay-scale frame centered on visible object bounds. |
| `AirCombat.ArtCapture.CaptureObjectGrid("Layout_05");` | Gameplay-scale grid with 25% overlap; use index.csv coordinates for repeatable close review. |
| `AirCombat.ArtCapture.CapturePoint(100f, -300f);` | Exact frame center on the flight plane (M01 cruise altitude, fallback Y78). |
| `AirCombat.ArtCapture.CapturePoint(100f, -300f, .5f);` | 2x closer. Optional width, height, focusY. |
| `AirCombat.ArtCapture.CaptureFit("Layout_05");` | Whole object fitted at gameplay viewing angle, inspection clipping. |
| `AirCombat.ArtCapture.CaptureTop("Layout_05");` | Whole object top-down, north up. |
| `AirCombat.ArtCapture.CaptureOverview(-1100f,-1400f,2200f,2550f);` | M01 operation rectangle overhead. No-argument version fits active scene renderers, including decorative surround. |
| `AirCombat.ArtCapture.Latest();` | Latest successful output directory. |

Default 1600x900 PNG (overview 1600x1600); scale 1 = gameplay, .5 = closer, 2 = wider. Object names must uniquely resolve among active objects; use full hierarchy path for ambiguity. Grid max 48 frames, increase scale if needed. The grid covers the projected renderer AABB (below-zero buried skirts excluded vertically); actual visible terrain and seams still need review. Menu: Air Combat > Tools > Art Capture for selection, grid, top, overview and latest folder.

Outputs: `Library/TridentElite/ArtCapture/<timestamp>_<target>_<id>/`, `index.csv` with exact center, camera, scale and per-frame milliseconds, `info.txt`. `Library/TridentElite/ArtCapture/latest.txt` holds the absolute folder of the last successful request. Inspect only relevant PNGs, not the entire capture directory in model context. Delete old output folders manually if disk usage grows. No new scene or committed PNGs.

Limitations: static Edit Mode snapshot, no runtime-only rendering/animation/actors, HUD, cinematic/overlay camera stack or gameplay test; single-sample render target follows existing atlas, not exact Game View MSAA. CapturePoint/Object/Grid retain gameplay clipping; Fit/Top/Overview change clipping/distance for inspection. Current tool supports scenes with an active arcade flight camera, not arbitrary perspective/standalone art scenes. Actual Unity compile, visual parity, timing and scene dirty-state checks require the user's connected editor; do not claim them before local validation.
