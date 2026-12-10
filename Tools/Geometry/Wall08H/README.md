# WALL08H — primary edge relief only (three local trials)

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
