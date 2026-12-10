# WALL08H — primary edge relief only (three local trials)

**Historical reproduction notes, not an active Unity installer.** [WALL08J / CLIFF_LOCK01](../../../Docs/CLIFF_LOCK01.md) is the approved immutable reference. Old scenes and one-shot installers are recoverable from the pinned checkpoint only; do not restore them into active Assets. Run Python generation in scratch only.


WALL08G review: shoulder removal accepted; primary edge cuts still look authored and secondary basins look repeated. The decisive game view is the north/rear silhouette where vertical walls are nearly hidden. Defer all inland secondary relief until the first level is accepted. No scaling, props, terrain integration or shared visual changes.

Rebuild from the **unscarred, shoulder-free 08G union**, not the sculpted G mesh. Retain the lower massif, Y78.5 ring, macro height changes and central ramp. The three variants use irregular local triangulated control fields with independent planar profiles (split, slab collapse, chip, corner loss, step and remnant). Sites follow the actual north/south/east contour; fields are open to the exterior, not closed inland pockets. Inward retreats, unequal height drops, and small raised remnants form the upper edge; no outward overhang or vertex jitter. Only the positive-X test half is deformed. H1 has six active sites, H2 ten, H3 twelve, with different placement and amplitudes. Keep broad quiet intervals, especially in H1. No previous G secondary pockets survive.

Reproduce: `python Tools/Geometry/Wall08H/generate.py /path/to/scratch` (numpy, scipy, trimesh, shapely, OpenSCAD CGAL and the checked-in WALL07/E/G generators). The bake uses the same clean G base and source material tags. A few float32 slivers are removed only by tiny existing edge collapses with manifold link condition; no blind welding or relaxed area threshold. Maximum additional collapse edge length .035 units, above Y78.51 and on positive X; final topology/overlap/normal/section guards remain strict. No runtime sculpting.

Offline verification on exported text re-imported as float32:

| Variant | Welded vertices | Triangles | Minimum area | Y78.001 Hausdorff vs G |
| --- | ---: | ---: | ---: | ---: |
| H1 | 1895 | 3786 | 0.00001167395 | 0.0000128516 |
| H2 | 2628 | 5252 | 0.00001165177 | 0.0000128547 |
| H3 | 3119 | 6234 | 0.00001156982 | 0.0000145436 |

All: one connected closed oriented genus-zero mesh, no duplicate millimeter weld keys, no downward upper faces, no projected roof/upper overlap at the existing tolerance, minimum export normal alignment > .965, all original material tags resolved, flight boundary deviation vs checked-in A section < .000016 units. Negative-X ramp shading corrections preserved. These checks do not prove all possible 3D intersections, actual Unity camera appearance, runtime behavior or performance.

Install from one clean saved Edit Mode scene using `AirCombat.Wall08HEdgeReliefAuthoring.Install()` (creates all three independent scenes and opens H2). Existing saved G is required as a flight-section reference; E is copied as the stable material/scene source. H1/H2/H3 methods open the saved scene or create it if absent. Each has one authoritative visible mesh, independent persistent mesh asset, explicit radar bake and editor-only cheat overrides. Do not switch mesh during flight. NoClip requires the previous scoped WALL Review Cheats fix if not already applied. Review each from actual fixed camera, particularly north edge and ends; test contact/warning with NoClip disabled, R retry and WALL04R startup cache. No changes to E/F/G or campaign assets. H2 is the initial review default, not an accepted winner.

## H4 — hybrid review, not yet accepted

H1 is the south-side baseline: keep both south field definitions and strengths exactly, omit H3's s2/s3 additions. Keep H1's first east step, add H3's full broad end2 slab, omit end3. North: add the restrained n1 corner, strengthen n2quiet/n4/n5, omit the overlapping small n3 chip. Eight active sites; no inland relief. The clean base, lower geometry, materials, shoulder removal and Y78 contract remain unchanged. This is a new scene, not a change to H1/H2/H3.

Offline generator: 2332 welded vertices / 4660 triangles; minimum face area 0.0000116517685; projected roof and upper overlap 0 at reported precision; Y78.001 Hausdorff vs clean G base 0.0000145436 units. Exported text re-import checks passed; Y78.001 Hausdorff vs H1 0.0000145242 units; 957 H4 and 951 H1 sampled south vertices/face centers (X>26, Z<-100, Y>78.5) differ by at most 0.000002465 units in bidirectional nearest-surface distance. Runtime validation and visual approval pending.

Install only H4 with `AirCombat.Wall08HEdgeReliefAuthoring.H4()` (one clean saved Edit Mode scene); menu WALL08H4 - Hybrid edge. Existing Install() still creates/opens only the original three studies. Do not apply the original I1/I2/I3 geometry to H4; generate a new I4 from H4 after approval.
