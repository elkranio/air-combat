# WALL08E — Step collapse

**Historical reproduction notes, not an active Unity installer.** [WALL08J / CLIFF_LOCK01](../../../Docs/CLIFF_LOCK01.md) is the approved immutable reference. Old scenes and one-shot installers are recoverable from the pinned checkpoint only; do not restore them into active Assets. Run Python generation in scratch only.


Positive-X half trial from WALL07. The two accepted northern profiles from WALL08D are unchanged. Replace the southern fork by a single broad asymmetric collapse with a blunt inland termination and two changes in floor slope; no central tongue. The deformation tapers to zero at Y78.5. No added props, materials or lighting changes; negative X remains a control.

Reproduce from repository root with Python, numpy, trimesh and shapely:

```sh
python Tools/Geometry/Wall08E/export.py Assets/_Project/Editor/Wall07FullMesaGeometry.txt Assets/_Project/Editor/Wall08EStepCollapseGeometry.txt
```

Baked: 1263 welded vertices, 2522 triangles. Closed oriented connected genus-zero shell, positive volume, no duplicate 0.001-unit Unity weld keys, minimum triangle area 0.00016045 square units; no downward upper faces and zero projected roof overlap. At Y78.001 Hausdorff boundary change relative to WALL07 is 8.99e-6 units, symmetric area difference 0.0008213 square units. Relative to the shipped WALL08D data, all 1195 triangles wholly north of Z30 are identical by geometry and material tag; 10395 sampled shared roof points at Z>0 differ by at most 4e-6 units. One adjacent north-side triangle is tessellated differently nearer the center. Offline checks do not replace Unity visual/contact review or establish the absence of all 3D self-intersections.

The installer uses the same 06H source and material mapping, footprint guard and radar bake as WALL08D, saves a separate scene and does not touch M01 or previous trials. User ran the scene in Unity and accepted the two north cuts; the south replacement still showed an artificial continuous shoulder crossing the fracture. Superseded for visual review by WALL08F-A. Full contact regression remains outstanding. See [current task](../../../Docs/CLIFF_WORKFLOW.md).
