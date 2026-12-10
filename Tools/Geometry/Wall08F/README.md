# WALL08F — shoulder study (A selected)

**Historical reproduction notes, not an active Unity installer.** [WALL08J / CLIFF_LOCK01](../../../Docs/CLIFF_LOCK01.md) is the approved immutable reference. Old scenes and one-shot installers are recoverable from the pinned checkpoint only; do not restore them into active Assets. Run Python generation in scratch only.


2026-12-11: user compared the alternatives in Unity and chose A; remove the remaining continuous shoulder in WALL08G and focus on two levels of relief. See [current task and sketch](../../../Docs/CLIFF_WORKFLOW.md). Do not ship the review scene. B/C are rejected as the next visual baseline.

Three offline variations of WALL08E, reconstructed from the same 25 WALL07 profiles and the unchanged WALL08E fracture envelopes. Preserve crown outline, flight ring, height transitions, material tags and negative-X control. Change intermediate shoulder ring only, with a 24-unit fade near X=0. A moves 96% toward a straight wall-to-roof loft (100% created a tiny triangle); B moves 60%; C varies the attenuation with spatially coherent functions and strongest removal near scar mouths. These are geometric shoulder reductions, not a literal width scale or a material-only change. The crown and shoulder are still one closed mesh. No secondary relief or new scars.

Reproduce in scratch: `python Tools/Geometry/Wall08F/generate.py /path/to/scratch`. Uses checked-in Wall07 finish/export, Wall08E export/build and OpenSCAD CGAL. Compare generated text to the checked-in editor text before replacing anything.

Each baked variant: 1259 welded vertices, 2514 triangles, one closed oriented connected genus-zero mesh. Float-export checked for duplicate weld keys, minimum triangle areas A 0.0000934, B/C 0.0001604, roof projected overlap 0, same roof outline and identical Y78.001 polygon versus 08E. This is a geometric test, not a proof of all 3D intersections or visual approval. Actual shoulder geometry is reconstructed, triangulation differs from 08E. No campaign changes.

The installer copies the saved 08E scene and preserves its sole terrain obstacle and original radar snapshot. Alternate renderers live outside that obstacle hierarchy; only one renderer is visible at a time. At Y78 the collision section is identical in offline checks. The review does not change radar, source mesh or source asset. If a variant is accepted, install it as the actual terrain mesh and rebake radar in a separate production pass. Do not ship the review scene with hidden comparison meshes.

F6 A, F7 B, F8 C, F9 baseline, F5 freeze/resume. NoClip, infinite fuel and x3 enabled as scene overrides; the previously supplied WALL Review Cheats Fix must be applied for NoClip to be honored by Wall01Flight. No player prefab changes. The Edit Mode cheat-install guard was fixed and the user reviewed the saved scene. At master 4ebd030, Wall01Flight still lacks the NoClip guard; verify the separate cheat fix in local source before claiming it works. Full gameplay regression remains pending.
