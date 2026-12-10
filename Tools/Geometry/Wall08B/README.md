# WALL08B — Inward breaks

**Historical reproduction notes, not an active Unity installer.** [WALL08J / CLIFF_LOCK01](../../../Docs/CLIFF_LOCK01.md) is the approved immutable reference. Old scenes and one-shot installers are recoverable from the pinned checkpoint only; do not restore them into active Assets. Run Python generation in scratch only.


Alternative to WALL08A, regenerated from the original WALL07 baked exterior so the long erosion strips are removed rather than overlaid. Positive-X half only; negative-X remains the visual control. Two asymmetric rear wedges and one front wedge widen toward the outside and taper to individual inland points. The wedge axes have different directions (shear +0.34, -0.28 and +0.27 in local X per outward unit), depths 18, 19 and 14 units at full strength, and modest inward shoulder retreats. The existing broad height levels and short central ramp from WALL07 remain; WALL08A's through-going bands and extra broad lift are deliberately not inherited. No props, added solids or palette/lighting changes. Source and prior review scenes remain intact.

Reproduce from repository root with Python, numpy, trimesh and shapely:

```sh
python Tools/Geometry/Wall08B/export.py Assets/_Project/Editor/Wall07FullMesaGeometry.txt Assets/_Project/Editor/Wall08BInwardBreaksGeometry.txt
```

Baked output: 2146 vertices, 4288 triangles; closed, connected, consistently oriented genus-zero shell, positive volume, no collapsed faces or duplicate 0.001-unit Unity weld keys, no downward upper faces and zero projected roof overlap (within floating-point tolerance). Six near-coincident edges were collapsed with a local topology link-condition check. Y78.001 section boundary Hausdorff difference from WALL07 about 0.000015 units; area symmetric difference about 0.00155 square units. These metrics do not measure actual Unity runtime collision or all other altitudes. The installer uses the same scene/material source and actual 06H footprint guard as WALL08A, bakes a new radar snapshot, and creates a separate review scene. No M01 changes. Review rear outline, side cliff profiles and visible local scars in the game camera; Unity compile/render/contact tests remain outstanding.
