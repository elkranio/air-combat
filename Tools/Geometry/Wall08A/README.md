# WALL08A — Clustered mesa, half-massif trial

**Historical reproduction notes, not an active Unity installer.** [WALL08J / CLIFF_LOCK01](../../../Docs/CLIFF_LOCK01.md) is the approved immutable reference. Old scenes and one-shot installers are recoverable from the pinned checkpoint only; do not restore them into active Assets. Run Python generation in scratch only.


This experiment sculpts the positive-X half of the checked-in WALL07 indexed geometry. The negative-X half remains the control (triangles may be subdivided but the original surface and normals are retained). The two oblique erosion saddles separate three upper masses, with variable horizontal setbacks and stepped elevations. The base is deliberately connected and impassable at Y78; these are not fly-through canyon passes. No props, added overlay, legacy seam bridges, lighting or palette changes. The accepted WALL06H central ramp is unchanged. The installer copies WALL06H as its scene and material source just like WALL07 and validates the same flight footprint before committing the new scene. WALL06H and WALL07 remain intact.

Reproduce from repository root with Python, numpy, trimesh and shapely:

```sh
python Tools/Geometry/Wall08A/export.py Assets/_Project/Editor/Wall07FullMesaGeometry.txt Assets/_Project/Editor/Wall08AClusteredMesaGeometry.txt
```

Checks: closed oriented genus-zero shell, one connected body, positive volume, no collapsed faces or duplicate 0.001-unit Unity weld keys, no downward upper faces, no projected roof overlap, Y78.001 section boundary preserved to <0.005 units, multiple upper section components at Y106. Three local microedges introduced by splitting the old mesh are collapsed under a link-condition check. Full engine rendering, physics and frame-time review remain required.
