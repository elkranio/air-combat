# WRECK03 — concrete impact

2026-12-09 | Incremental pass on WRECK02, source verified against master `a22b7fa`. User liked the direction but notes that the brown scorch reads as soil on a concrete apron. Target: a localized, readable point of impact, not a deep crater.

## Apply

Stop Play Mode, resolve unsaved changes, apply patch, recompile, then invoke `AirCombat.Phase01WreckAuthoring.RefineConcreteImpact()` via Unity CLI. Requires the installed WRECK02 wreck and its inactive original Interceptor 02. Do not rerun Install or Refine after this pass (Refine recreates WRECK02 scorch).

The command regenerates only the existing `Wreck_Scorch.asset` and changes its three existing scorch material colors. All GUIDs, prefab bindings, instance transforms and scene contents are retained. The source aircraft, hull/debris meshes, smoke/fire script, shared art palette, radar and grading are untouched. The generated mesh can be reused as a surface effect with the same materials on a level concrete surface.

## Visual changes

- Three irregular neutral-gray bands: outer soot (143/145/143), darker broken surface (99/101/100), graphite center (47/50/51). Outer soot is biased toward the WRECK02 local wind direction. Colors are material RGB, before lighting and ACES.
- Seven tapered angular cracks radiating from the hit, with four small branches. Approximate maximum reach 6.15 local units from the impact, with initial main crack width .23 units. Cracks sit slightly above the existing surface mesh; no decals or textures.
- Eight tiny faceted concrete chips around the epicenter, using the existing edge and middle materials (lighter faces relative to the graphite core). No new renderers or material slots. Chips are shallow protrusions, not a simulated crater.
- Existing WRECK02 fire speed, wind, smoke shape and damage geometry remain unchanged.

## Review pending

Check at the locked camera: scorched concrete rather than brown soil, readable but not exaggerated cracks, subtle spalling, no z-fighting and no interference with neighboring bays or markings. The mesh remains a visual overlay and receives shadows; it does not cast shadows or change collision. No actual Unity compile, asset bake or render has been performed in the patch authoring environment. Commit green code/docs and generated mesh/material changes together.
