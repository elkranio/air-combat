# M01 / D2_POLISH01 — hand sculpt study

Status: patch prepared; Unity install, visual review and acceptance pending. D2 is a working rough-art comparison, not a promoted asset. Read the D2 report for existing controls and approved constraints.

- Independent derivative of saved D2, not a new layout. Hand-authored 20 existing edge-insert moves, with five existing nested B points following their parents. Support faces under the northern and southern shoulders, short uneven oblique middle returns. No new topology, no crest changes, no material or global lighting changes. Exact Y78/Y78.001 crossing signatures and existing rim required. The source generator must reproduce B and D2 exactly.
- `python Tools/Blender/MASSIF_EAST02D_POLISH01/sculpt.py` generates the isolated JSON. From clean saved D2 in Edit Mode run `AirCombat.M01MassifEast02DAuthoring.InstallPolish01();`. Reopen with `OpenPolish01()`; original D2 with `OpenD2()`. Installer reuses D2's topology/burial/section/route checks; separate saved scene, mesh, map. No campaign promotion. Verify WALL08J before and after.
- Review: same hero and adjacent north/south flyby, same camera/F7; evaluate shoulders' support, lower vertical stretches, absence of sharp dark pinches, Dotted 0/2 with NoClip OFF. If improvement is too subtle, consider a separate retopology study rather than widening this patch. Dotted contrast is not retuned here.
- Not yet verified in Unity; do not update HANDOFF to installed or accepted until actually reviewed.
