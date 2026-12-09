# M01 western ridge bedrock

The three playable scenes are saved beside their respective `Shape.json` files. Open any scene directly and enter Play Mode. Each starts at the usual M01 launch location. The [review and full-resolution captures](../../../Docs/M01_BEDROCK_STUDY.md#saved-study) show the ridge from flight altitude.

| Scene | Editable form | What to change |
| --- | --- | --- |
| [A / asymmetric hill](A/Bedrock_A.unity) | [Contour cage](A/Shape.json) | Move the toe, shoulder and crest rings independently. Widen a bay to expose a buttress, or pull the lip back to form a turf tongue. The last ring closes onto the offset summit. |
| [B / inclined beds](B/Bedrock_B.unity) | [Cross-sections](B/Shape.json) | Each section runs across the same sequence of toes, lips and landings. Vary their spacing, elevation and position along strike. Converging pairs of points bury a bed at one end. Keep the sections ordered. |
| [C / jointed outcrop](C/Bedrock_C.unity) | [Joint diagram](C/Shape.json) | Move the joint sites and adjust their shear/stretch. Each cell has its own lift, shoulder inset, dip and crown offset. Adjacent cells share a floor. A broad backbone ties the higher cells into one outcrop. |

## Shape and contact

X and Z are offsets from the study origin at world (−936, 0, −625). Y is world elevation. The editable cages lie inside a 144 × 160 control rectangle. The full 180 × 200 footprint includes the tie into the surrounding terrain. For A and B the points in each row correspond to those in its neighbour. The two face-code strings set the initial grass or exposed-rock assignment on either side of each bay diagonal. `g` seeds turf. `r`, `d` and `w` seed exposure. Final stone shades follow facet inclination and weathering.

The Editor reads the saved F surface, recovers the substrate beneath the historical cut and cuts a hole in the relevant ground tiles. Each model produces its own interior topology. A shared finishing pass rounds its control edges, refines the rock contact and splits the triangles along the resulting soil boundary. The outer slopes converge onto the individual planes of the saved terrain. The patch replaces the ground inside the footprint and has one static MeshRenderer. The old woodland bed is clipped at the same perimeter. Within the patch, the forest-floor tones are assigned to grass faces according to retained stem density.

The vegetation bake reads the original batched specimens, preserves each mesh, scale and heading, and adjusts its height against the final triangles. A failed root can move up to 5.5 units onto turf with adequate spacing. The bake omits specimens that cannot be seated. Every survivor retains its original trunk embedment.

## Baking

Compile in the open project Editor. From one saved scene in Edit Mode, use **Air Combat → Authoring → M01 Bedrock → Bake A**, **Bake B**, or **Bake C**. The corresponding public CLI calls are `M01BedrockStudy.BedrockBake.BakeA()`, `BakeB()` and `BakeC()`. For example, from the project root in Git Bash:

```bash
unity command script eval 'M01BedrockStudy.BedrockBake.BakeB();'
```

Rebaking opens and saves the selected study scene. Each variant owns six geography/woodland banks, the ridge mesh, the local material palette and its shape data. Meshes retain their asset references across bakes. The saved working scene and its F meshes are read-only inputs for the bake. Mission prefabs, the original bank container script, lighting references and the global URP remain shared dependencies. The two texturing decisions that persist across bakes are the editable per-variant material assets and the shape's exposure codes/sites. Manual changes to baked triangle buffers are replaced by the next bake.

For another location, reuse the contour, section or joint model with a new shape plan. Bind the site origin, baseline ground, vegetation source and elevation budget in the Editor adapter. The cut recovery in `Surface.Recover` is specific to the M01 EROSION03 checkpoint. A clean substrate can go straight into the embedding pass.

## Reproducing the review

Open a saved variant, enter Play Mode and wait for flight handover. The CLI helper snaps the real flight rig to the common pose and pauses the Editor. Run the following in Git Bash from the project root. `Review~` keeps the helper out of imported game assemblies.

```bash
review=Assets/Experiments/M01BedrockStudy/Review~/FlightReview.cs
unity command script run --file "$review" --entry FlightReview.Pose &&
unity command capture game_view --source camera --overlay false --width 1440 --height 810 --output-path Library/bedrock-review.png &&
unity command script run --file "$review" --entry FlightReview.Fly --args '[1]' &&
unity command script run --file "$review" --entry FlightReview.Fly --args '[-1]' &&
unity command editor.playmode stop
```

The two passes use the mission flight motor. Each starts at X −936, Y 78 and crosses the ridge between Z −723 and −527. The oblique Scene View uses pivot (−936, 24, −625), rotation (25°, 26°, 0°) and size 83.
