# WALL08C — Fracture detail

**Historical reproduction notes, not an active Unity installer.** [WALL08J / CLIFF_LOCK01](../../../Docs/CLIFF_LOCK01.md) is the approved immutable reference. Old scenes and one-shot installers are recoverable from the pinned checkpoint only; do not restore them into active Assets. Run Python generation in scratch only.


Rebuild the three accepted WALL08B inward scars from WALL07 rather than layering geometry on them. Each scar uses an asymmetric four-plane depth envelope: two cheeks, a truncated inland termination and a broad internal shelf. Offsets and slope weights differ per scar. Large-scale scar positions, original three directions, base height levels and the 22-unit central ramp remain. Local crease splitting inserts shared vertices into incident neighbors so there are no T-junctions; unlike 08B, unrelated triangles are not split by every extended cutting plane. No extra props, shader effects, material or light changes. Negative X remains a visual control. The original 06H materials and scene are reused by the installer, leaving the previous review scenes untouched.

Reproduce from repository root with Python, numpy, trimesh and shapely:

```sh
python Tools/Geometry/Wall08C/export.py Assets/_Project/Editor/Wall07FullMesaGeometry.txt Assets/_Project/Editor/Wall08CFractureDetailGeometry.txt
```

Baked output: 1307 unique vertices, 2610 triangles. Connected closed oriented genus-zero shell, positive volume, no duplicate 0.001-unit Unity weld keys, minimum triangle area 1.639e-5 square units, no downward upper faces and zero projected roof overlap. Four microedges collapsed using a local topology link-condition check. The original WALL08B section at Y78.001 differs from this output by about 0.0000184 units Hausdorff boundary distance and 0.00165 square units symmetric area. These are offline geometry metrics, not runtime contact or performance tests. Existing unchanged source-face normals retained. Installer checks actual 06H footprint and rebakes radar; M01 unchanged. Review in the game camera; compile/render/contact tests remain outstanding.
