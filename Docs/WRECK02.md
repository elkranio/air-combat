# WRECK02 — destruction readability and motion

2026-12-09 | Incremental pass on locally installed WRECK01. Master `bd73c14` did not yet contain WRECK01 at authoring time; apply only on top of the successful local WRECK01 installation. User and assistant agree on the visual direction but request clearer damage, stronger scorch, broader smoke; user requests faster flames and a little wind.

## Apply

Stop Play Mode, save or discard any unrelated changes, apply patch, recompile, then invoke `AirCombat.Phase01WreckAuthoring.Refine()` via Unity CLI or Air Combat > Authoring > Phase 01 > Refine interceptor wreck (WRECK02). The existing installed WRECK01 and its inactive Interceptor 02 are required. Do not rerun Install on existing output.

Refine regenerates the hull, wing/debris and scorch mesh data into the three existing persistent mesh assets, updates three existing scorch materials, and saves assets. No prefab or scene rewrite; existing references and GUIDs are retained. Mesh bindings and expected scene objects are validated before modification; editor Undo records changed assets. Repeatable from original unmodified interceptor mesh, not a cumulative deformation. Runtime VFX changes take effect after compilation and entering Play Mode. Existing static Edit Mode VFX poses are not rebaked by Refine.

## Changes

- Port wing cut at local X=-2.65 instead of -3.1; detached section lowered to ground using its transformed lowest vertex, further offset and rotated. Two additional larger shards (11 total). Larger irregular upper-skin cavity and char/heat region; original aircraft remains recognizable.
- Scorch radii 4.85 x 4.45 local units instead of 4.0 x 3.65 (~48% more ellipse area before irregular edges). Larger inner core and darker neutral soot colors. Same ground height; check nearby markings and bays.
- All flame motion frequencies multiplied by 1.30, with unchanged heights, colors and amplitudes.
- Smoke starting radius .72 instead of .48, peak nominal radius 2.22 instead of 2.05; horizontal scale +10%, vertical scale .80, increased lateral wobble, shorter grow-in. Existing serialized wind vector's horizontal component multiplied by 2.5 and applied with progressive drift. Default wind is aircraft-local, not a global weather system. Lifetime remains 5.2 seconds, eleven opaque pooled puffs, no runtime instantiation or material clones.
- Locked palette, grade, radar, healthy aircraft, missions, URP and bloom untouched. No new meshes/materials/prefabs created by Refine.

## Review pending

Review from actual locked camera and in motion: clear destroyed silhouette, separated fragment rests on apron, soot localized without z-fighting or covering adjacent bay, lively fire without strobe, broader plume bending gently without obscuring the wreck. Compare multiple frames or a short clip for speed. Unity compilation, asset regeneration, actual rendering and performance have not been tested in the authoring environment. Commit green generated assets together with code/docs.
