# WALL08G — secondary relief (local trial)

**Historical reproduction notes, not an active Unity installer.** [WALL08J / CLIFF_LOCK01](../../../Docs/CLIFF_LOCK01.md) is the approved immutable reference. Old scenes and one-shot installers are recoverable from the pinned checkpoint only; do not restore them into active Assets. Run Python generation in scratch only.


Reconstruct from the same 25 measured WALL07 profiles as 08F-A. Beyond X26, omit the shoulder ring entirely and triangulate the transition from flight ring to crown. X2–26 retains a short blend, negative X is the unscarred comparison. CGAL real union; reuse WALL07 macro-height/22-unit ramp finish. No separate lid or hidden solids.

Four primary edge envelopes: the two north cuts and southeast collapse are reduced in plan (about 22% near the mouth), with a new southwest oblique cut. Three asymmetric secondary pockets (two north continuations, one independent inland fold) are broad piecewise-planar relief, no noise. Depth is roughly half the primary profile amplitude. No scaling, props, M01 integration or change to shared lighting/player prefab.

Rebuild offline: `python Tools/Geometry/Wall08G/generate.py /path/to/scratch` with numpy, trimesh, shapely and OpenSCAD CGAL. The generator uses the existing Wall07 finish and Wall08E local crease splitter; generated text is checked in under Editor. Compare output to it before replacing the baked file. Each file is separate from 08E/F.

Offline verification: 1898 welded vertices, 3792 triangles, closed oriented connected genus-zero, minimum float32 face area 0.0000738488 u^2, no duplicate millimeter weld keys, no downward upper faces, roof/upper projected overlap 0, roof minimum Y98.558, Y78.001 boundary deviation from reconstructed base 0.00000654 u. Comparison against actual checked-in 08F-A section (rounded to 5 decimals, collinear points simplified) ~0.000013 u, symmetric difference ~0.00486 u^2. All three accepted H ramp shading corrections matched. These are geometry checks, not a Unity compile, full intersection proof, actual game camera approval or performance test.

Installer: `AirCombat.Wall08GSecondaryReliefAuthoring.Install()` from one clean saved Edit Mode scene. Copies saved 08E only, swaps the one real obstacle mesh/materials in the copy; rechecks sections against imported E and A, validates the mesh, saves an independent asset, explicitly bakes a new radar snapshot, saves the new scene. Scene-only cheats (NoClip, infinite W/S fuel, hold Space x3). Master still needs the scoped WALL Review Cheats fix unless already present locally. Review NoClip off for contact/warning, on for free review, R retry; inspect actual WALL04R startup and real game camera front/rear/ends. No campaign changes.
