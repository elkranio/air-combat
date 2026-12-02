# Mission04 river surface

The saved `Mission04_BridgeOperation` scene uses **WATER09** on the existing `M04 Water04` renderer. The river plane stays at Y−16 under the authored environment transform. The shader uses that transform only to align the flow, with the wave fields evaluated in world units. The material is [Water09.mat](../Assets/_Project/Art/Environment/Mission04_BridgeOperation/Water09.mat) and its shader is [M04River.shader](../Assets/_Project/Art/Environment/Mission04_BridgeOperation/M04River.shader).

In Edit Mode, open **Air Combat → Missions → M04 - Restore WATER04 Surface** to save the flat baseline. **M04 - Apply WATER09 River** restores the animated material. Both commands were exercised on the saved scene before the final Play Mode captures.

## What the captures showed

- The vendor demo uses a close perspective camera. Tropical showed animated normal detail and bright glints, and Anime showed how the foam reads at that distance. In M04, the original Wavy 2 preset tiled the foam densely over the much wider orthographic view and obscured the aircraft shadow.
- The [vendor shader](../Assets/ThirdParty/Uber%20Stylized%20Water/Shader/UberStylizedWater.shader) projects world XZ into UVs, then tiles and pans two normal-map samples. WATER08 disabled surface foam, contact foam, shoreline, refraction and mesh waves. Its small normal amplitudes, low pan speeds and weak reflections left barely any surface signal. Two fixed-camera Wavy Lite captures 0.68 s apart matched at all 14,580 samples in the main channel.
- Uber's scene-depth helper unprojects with inverse view-projection in orthographic mode. Its subsequent world-space depth helper reconstructs the hit from a single camera origin, and the camera-space path subtracts the surface clip W from eye depth. Orthographic rays have varying origins and clip W is constant, so neither of those latter operations gives a reliable water-column depth for this camera. WATER09 unprojects the bed sample directly and compares its world Y to the surface Y. [Unity URP depth reconstruction](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/writing-shaders-urp-reconstruct-world-position.html)
- The package demo also logged a missing render destination in its planar reflection script and a legacy input error from its UI. WATER09 uses the mission's main light and its realtime shadow maps. Those demo errors were absent in the final Mission04 Play Mode runs.

## Selected surface

The first procedural pass used warped sine waves and produced long parallel bands. The original WATER09 replaced the bands with an irregular height field, but its continuous soft highlights still looked plastic against the faceted banks at full Game view size.

The current WATER09 uses a matte base close to WATER04, with broad tonal changes and short, two-tone angular crests. The crests vary in length and intensity as they drift downstream. The selected tuning is deliberately quiet in a still frame so Lynx and its shadow remain easy to track. The existing `ArcadeCombat_URP` depth texture and main-light shadows supply the shallow tint and the Lynx shadow.

Shore foam drifts in short, muted patches. A narrow submerged depth band places the main patches, and nearby depth samples keep a faint fringe visible where a steep bank hides the shallows in the game camera. WATER09 exposes **Bank foam opacity** and **Bank foam** color in the material Inspector.

## Unity captures

Unity 6000.6.10f1, Direct3D 12, 1280 × 720, existing gameplay camera, orthographic size 80, pitch 50°, yaw 0°, Lynx Y78. The comparison and animation sequence use the same fixed pose. The crests travel about 4.6 world units per 0.68 s frame interval, and the sampled land patch matches across the first two frames. Additional captures use the opposite bank and the live flight controller during cruise.

- [WATER04, WATER07, WATER08 and WATER09 at the same pose](Mission04Water/comparison.png)
- [Original WATER09 and the matte revision](Mission04Water/style-comparison.png)
- [Three WATER09 frames at 0.00, 0.68 and 1.36 seconds](Mission04Water/animation.png)
- [WATER09 full-resolution frame](Mission04Water/river.png) · [Opposite bank](Mission04Water/opposite-bank.png) · [Cruise](Mission04Water/cruise.png)
- [Shore foam at Y78](Mission04Water/shore-foam.png) · [Foam at the opposite bank](Mission04Water/shore-foam-opposite.png)
