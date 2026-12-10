# WALL08I4 — second level on approved H4

**Historical reproduction notes, not an active Unity installer.** [WALL08J / CLIFF_LOCK01](../../../Docs/CLIFF_LOCK01.md) is the approved immutable reference. Old scenes and one-shot installers are recoverable from the pinned checkpoint only; do not restore them into active Assets. Run Python generation in scratch only.


H4 is the accepted first-level hybrid. Keep the saved H4 scene and baked mesh read-only. This independent installer requires H4, not the earlier I1–I3 patch. Open a single clean saved scene in Edit Mode and invoke `AirCombat.Wall08I4PlateauReliefAuthoring.Install()`; the installer copies the saved H4 scene to `Wall08I4PlateauReliefSandbox.unity`, replaces the sole obstacle mesh, preserves material mapping/renderer flags and scene bindings, and rebakes radar. Reopening an existing I4 scene does not regenerate it. No changes to campaign, opposite half, props, lighting or camera. NoClip requires the scoped WALL review cheat fix already supplied.

Use the previous I signed field on the actual H4 planar crown, not on H1–H3. 27 interior controls (all used), -3.5 to +5.1 units relative to the original roof plane. Two positive-X planar regions, outside the existing macro ramp, are remeshed with their exact boundary vertices locked. Only 355 flat crown faces are replaced by 241 faces; 4305 source faces and authored normals remain unchanged. No new edge cuts or independent geometry layers. H4: 2332 vertices / 4660 triangles; I4: 2275 vertices / 4546 triangles. Keep depth modest until flight review.

Reproduce using Python, numpy, trimesh, Shapely >= 2.1:

```bash
python Tools/Geometry/Wall08I4/plateau_relief.py Assets/_Project/Editor/Wall08H4EdgeReliefGeometry.txt /path/to/scratch/I4.txt
```

Offline validation: float32 positions, single connected oriented closed genus-zero surface, weld uniqueness, min area 0.0000116517685 > 1e-5, normal alignment > .94, no downward upper faces, zero roof and upper projected overlap, zero roof plan symmetric difference and Y78.001 Hausdorff distance. All unmodified source faces verified bit-exactly. The installer additionally checks source text/mesh agreement, imported topology and Y78 section, then saves and rebakes radar (exact preferred, radar-only grid fallback). Unity compile, installation, cache registration, in-game art approval and performance not measured here. No scaling until art approval.
