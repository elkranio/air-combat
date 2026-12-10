# WALL08D — Fracture diversity

**Historical reproduction notes, not an active Unity installer.** [WALL08J / CLIFF_LOCK01](../../../Docs/CLIFF_LOCK01.md) is the approved immutable reference. Old scenes and one-shot installers are recoverable from the pinned checkpoint only; do not restore them into active Assets. Run Python generation in scratch only.


Positive-X half trial, rebuilt from the accepted WALL07 mesh (as in 08C). Keep the first deep 08C scar, replace the second with a broad capped shallow shelf, and replace the front scar with two unequal, angled lobes. The branching fracture uses the maximum of the lobe depth envelopes rather than summing depressions; an intervening tongue of rock remains. Locally split active creases only. No added props, materials or lighting changes; negative X remains a control.

Reproduce from repository root with Python, numpy, trimesh and shapely:

```sh
python Tools/Geometry/Wall08D/export.py Assets/_Project/Editor/Wall07FullMesaGeometry.txt Assets/_Project/Editor/Wall08DFractureDiversityGeometry.txt
```

Baked: 1488 welded vertices, 2972 faces; closed oriented connected genus-zero shell, positive volume, no duplicate 0.001-unit Unity weld keys, minimum triangle area 4.988e-5 square units; no downward upper faces and zero projected roof overlap. At Y78.001 Hausdorff boundary change relative to WALL07 is 9.29e-6 units and symmetric area change 0.000981 square units. These are offline checks only. The installer uses the same accepted 06H material/scene source and footprint guard as 08C, rebakes radar and saves a separate scene. Previous scenes and M01 untouched. Compile, in-game visual and contact review remain outstanding.
