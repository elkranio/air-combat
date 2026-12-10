# WALL08I5 — selective plateau height polish

**Historical reproduction notes, not an active Unity installer.** [WALL08J / CLIFF_LOCK01](../../../Docs/CLIFF_LOCK01.md) is the approved immutable reference. Old scenes and one-shot installers are recoverable from the pinned checkpoint only; do not restore them into active Assets. Run Python generation in scratch only.


Source: exact I4 baked text and saved I4 scene, with the approved H4 primary contour. No changes to tessellation, materials, outline, wall/ramp or negative-X half. Keep I4 as comparison. Two broad dominant rises (+7.4 and +8.5 u relative to original roof plane) and two basins (-6.2 and -6.5 u); nearby controls reinforce their slopes, other relief stays quiet. Of 27 existing inland controls, only 13 change Y. The XZ positions, all triangle indices and 4487 unaffected faces/normals remain identical. 2275 vertices / 4546 triangles. No new cuts.

Reproduce from repository root (same Python dependencies as I4, Python >=3.10):

```bash
python Tools/Geometry/Wall08I5/polish.py Assets/_Project/Editor/Wall08I4PlateauReliefGeometry.txt /path/to/scratch/I5.txt
```

Offline checks: float32 uniqueness, closed oriented connected genus-zero mesh, min triangle area 0.0000116517685 > 1e-5, normal alignment > .94, no downward upper faces, zero projected upper/roof overlap, zero roof plan difference and zero Y78.001 section deviation vs I4. No change to the original 4305 non-remeshed H4 faces.

Install from one clean saved Edit Mode scene using `AirCombat.Wall08I5PlateauReliefAuthoring.Install()`. It copies the saved I4 scene, validates the source asset against I4 text, replaces the sole obstacle mesh, preserves material mapping/renderer flags and scene bindings, validates imported topology and flight section, saves a separate persistent mesh and rebakes radar. Existing I5 reopens without rebuilding. NoClip requires the scoped WALL review cheat fix already supplied. No changes to campaign or shared prefabs. Unity compilation, installation, radar startup, actual flight review and profiling must be checked locally; offline validation does not certify visual acceptance.
