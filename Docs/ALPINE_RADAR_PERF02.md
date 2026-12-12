# ALPINE_RADAR_PERF02 — exact terrain radar presentation trial

F remains accepted geometry/gameplay base. Audit [ALPINE_PERF01](ALPINE_PERF01.md) measured terrain radar ~4.62–4.63 ms near, ~1.93–2.00 ms far on CPU main. This pass only changes Editor F's cached-union radar presentation algorithm. No saved asset, geometry, material, collision, warning, radar range, altitude section, contacts, update rate, map, or URP change. Original fallback for missing/stale cache and every other scene retained. No runtime union bake.

## Implementation
- One lazy, measured index per registered union generation: separate AABB hierarchies for fill triangles and outline segments, built over contiguous ranges of the original scanline-ordered primitives. Leaves contain at most 16. Conservative world-square query skips disjoint ranges, copies fully included spans, keeps original order and original per-primitive rejection. Reusable result lists; no per-frame sort or new list. Registration invalidates generation even if scene and obstacle revision are unchanged. Cache build is a one-off cost to measure separately, not a startup optimization.
- For partially clipped projected triangles/quads, pre-test the existing 48 half planes against original vertices. Reject only a confidently separating plane; skip planes confidently containing the entire polygon. Remaining planes use original order, original interpolation and original fan emission. 0.002 local UI-unit margin avoids borderline skips; world-query margin 0.02u. No approximation of the contour or reduction of update frequency. Full inside fast path unchanged. Baseline uses all 48 planes.
- `AirCombat.TerrainRadar.Draw` retained; Editor markers `AirCombat.TerrainRadar.IndexBuild`, `.Select`, `.Fill`, `.Outline` separate one-off build, candidate selection and fill/outline (projection + clipping + emission). The latter two do not independently isolate clipping versus vertex writing; drill into them if still costly. No marker per primitive. Shared overlay is refactored but the optimization is gated to F exact cached path; verify locked WALL runtime as well as file lock before promoting.

## Compare in the saved F scene
Apply and recompile in clean Edit Mode. Open saved F (no reinstall or rebake) and enter Play. Optimized defaults ON for F; baseline switch does not save anything. `Air Combat/Diagnostics/ALPINE_RADAR_PERF02 Toggle algorithm` and `... Verify current radar` are available in F Play. Or use Unity CLI:

```bash
unity command script eval 'AirCombat.AlpineRadarPerf02.SetOptimized(false);'
unity command script eval 'AirCombat.AlpineRadarPerf02.SetOptimized(true);'
unity command script eval 'AirCombat.AlpineRadarPerf02.VerifyNextDraw();'
```

Verification on the next cached-union draw renders both terrain paths into scratch VertexHelpers and compares counts and the ordered triangle vertex stream (exact position, color and UV0). A mismatch logs an error and reverts to baseline. A cache miss defers verification until a valid slice. This deliberate extra work must not be included in perf captures; no automatic per-frame validation. Repeat near/far, partial disc crossings, several approaches, F5 elevated fallback and return to Y78. F10 OFF, warning Dotted ON, collision ON. Check radar shape and motion at game scale. Then compare original vs optimized via the same two repeated near/far route captures from ALPINE_PERF01 (set mode in each fresh Play session before starting capture; optimized resets ON). Compare P50/P95/P99/max, per-marker times, GC and VB/IB; report lazy build separately. F9 capture for manual passes; for controlled matrix use the audit CLI commands. Do not mix verification or mode switch frames into metrics. Test WALL08J without modifying/resaving it and verify lock. No production promotion.

Targets (not measured): terrain radar <0.5 ms near, <0.2 ms far; frame median <4 ms near. Canvas emission and dense visible fill may remain dominant; if so, use the submarkers to choose next optimization instead of reducing accuracy. Unity compile, real geometry parity, actual lock verification and timings are pending local execution.
