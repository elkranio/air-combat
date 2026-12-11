# M01RIDGE_ART03 — Ridge 02 macro mass

2026-12-11 | Base master `a1bcd20`. User finds ART02 locally convincing where the mountain has mass, but thin stretches still read as a wall. Stay on Ridge 02. ART03 compares one stronger macro-form variant against unchanged ART02, not a final asset promotion.

## Install / compare

Save one scene, exit Play Mode, compile, invoke `AirCombat.Mission01MountainLayoutAuthoring.InstallRidge02Mass()` once. B opens `Assets/_Project/Scenes/Sandboxes/M01MountainMassSandbox.unity`; A is `M01MountainContextSandbox.unity`. Repeated invocation opens saved B without regeneration. Source is the actual saved `Ridge_02_Context.asset`. The copy binds a new mesh and its own mission map; all other scene content is inherited. No edit to the source scene, original M01, shared source banks, trees, ground query, aircraft, SAMs, other nine ridges, or locked WALL08J.

## Design

Three compact, asymmetric X-displacement lobes centered at Z -755/-625/-480, with radii 67/85/64u and peak inward displacement 85/125/92u. Smooth lateral weighting; upper crests can drift eastward, low outside flank fixed. Y and Z unchanged, no snow/material reassignment or triangle subdivision. Entire end rims remain untouched. Existing flat-shaded normals recalculated only for moved triangles. The goal is to create distinct bodies of rock with narrow necks, not an uniformly enlarged wall. No additional relief or props. No height gain, so the ART02 saddle elevations remain.

## Checks and boundaries

Offline test of the actual master ART02 triangle data: 1428 triangles retained; maximum X displacement about 125u; no degenerate triangles; scanlines at Y12/35/78.001/100/130/150 sampled at 0.5u retain intersection count; outside edge at Y78 unchanged within numerical precision, inside expansion about 88u. All 1181 occupied sampled scanlines preserve the main interval, 234 flat joint vertices remain fixed, and 366 core probes pass. Separate small interior islands translate at 17 sampled scanlines; not an identical whole section. The editor checks fixed joint vertices, closed mesh, sampled main Y78 interval containment and exterior edge, full existing barrier probes and valley samples, then bakes its separate map. This does not constitute a proof of all self-intersections or gameplay routes. Inner flight boundary changes intentionally; do not claim identical whole radar section. No Unity execution or visual acceptance claimed. Check forest intersections, shadow silhouette, joins and radar, southern no-bypass and exterior approaches. Compare identical flight positions in A and B. If B merely looks like a thicker wall, stop width experiments and revisit longitudinal axis / secondary ridge structure. Do not start another ridge before visual decision.
