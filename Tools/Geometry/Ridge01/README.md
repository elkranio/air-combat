# RIDGE01 — green biome divider, first macro study

Separate from immutable WALL08J (desert wall reference). One continuous ridge, 17 authored cross sections, four principal crests (+218/+192/+179/+147 relative units), irregular saddles, asymmetric flank widths and diagonals. Long axis X, native Y up. 965 x 366 plan bounds, 191 indexed vertices, 378 triangles, 272 upper triangles. Not a tessellated heightmap or separate intersecting pyramids. Low-frequency material transition; no white cap in the first review. Green feet are not a decorative second shell.

Offline generation (Python 3.10+, numpy, trimesh, shapely >=2.1):

```bash
python Tools/Geometry/Ridge01/generate.py /path/to/scratch/Ridge01Geometry.txt
python Tools/Geometry/Ridge01/test_geometry.py
```

Compare the generated relative geometry with `Assets/_Project/Editor/Ridge01Geometry.txt`. Generator checks closed, connected oriented genus-zero surface, positive volume, no degenerate faces, positive upper normals, valid nonoverlapping top projection. Synthetic height-fit test uses 64 terrain fields (including constant -12 and +36 extrema); tests toe fitting, topology, single connected Y78.001 section, and sampled crest height. These are not measurements of actual M01. Unity authoring reads the saved mission's real triangles and repeats geometry/section checks on the seated mesh. No runtime mesh generation. No shared source edits.

See [RIDGE01 review](../../../Docs/RIDGE01.md) for the install, placement and acceptance criteria.
