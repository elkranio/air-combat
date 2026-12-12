# ALPINE_FREE01A — macro massing / visual trial

Art direction: reject CAMERA_BOUNDARY01 (axis-dependent camera motion caused discomfort); use the original fixed-world camera. The earlier alpine perimeter was promising, but extending its strips inland caused empty dark slopes and sheet folds. Study a full district rather than another strip. No production integration.

## Install / resume

```bash
python Tools/Blender/ALPINE_FREE01A/generate.py
unity recompile
unity command --project-path "E:/Unity/air-combat" script eval 'AirCombat.AlpineFree01AAuthoring.Install();'
```

Open saved `AlpineFree01ASandbox.unity` via `AirCombat.AlpineFree01AAuthoring.Open()`; install also opens an existing saved copy without regenerating it. Source is the approved green RIDGE sandbox, copied for its F ground, Daylight Clear, original camera, aircraft and FlightSession only. The original source and WALL08J are not edited. No mission map, terrain collision, encounter or new lighting. Existing rejected camera-boundary files, if still installed locally, are not removed in this pass; the green reference has no such opt-in component.

## Geometry

Independent 1000 x 1000 working area centered at X=-350/Z=-400. Twelve hand-composed asymmetric main summits, thirteen ridge connections, broad root fans and irregular spurs. Height -12..231.5. Jittered points with local Delaunay edge flips; 8,712 macro facets, each refined into nine noncoplanar triangles (78,408 triangles total; 235,224 render vertices). Fine positions sample the underlying heightfield while custom normals blend macro facet and fine normal. Simple three-material grass/rock/snow split. No added vertex noise, trees or fill light. Outer rim buried below the F ground; no closed underside because this is visual-only. Unity creates a native Mesh asset from the deterministic binary export. Optional Blender preview: `blender --background --python Tools/Blender/ALPINE_FREE01A/generate.py -- --blender-preview` uses the same source; Blender execution is not required for the Unity install. Python standard library only.

## Review

F1 south, F2 west, F3 north, F4 east: Y78 approach positions; F5 elevated interior at Y300 (explicit non-gameplay inspection only); F6 southwest corner. Q pauses/resumes; R returns to initial south spawn. Compare normal game camera, not an orbiting beauty camera. Scene View for full overview. Collision intentionally absent and fly-through can put camera inside the visual mesh. Reject repeated pyramids, disconnected peaks, empty dark faces, obvious square rim or mismatch to ground; secondary art pass only after macro acceptance.

Validation: offline generator and triangle winding/count tested; Unity compilation, scene install, material appearance, local flight review and profiling pending. Do not treat offline preview as in-game evidence.
