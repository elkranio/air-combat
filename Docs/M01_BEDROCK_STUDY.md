# M01 — Bedrock / mountain foothill study (Codex)

## Saved study

2026-12-09 · Ready for art review in Unity 6000.6.10f1. Three playable copies of F use independently baked ground and woodland at the western SW ridge. The footprint is X −1026…−846, Z −725…−525. The production decision is pending.

![Matched gameplay views of EROSION03, A, B and C](M01_BEDROCK/Comparison.png)

| Alternative | Flight camera | Oblique Scene View | What to look for |
| --- | --- | --- | --- |
| EROSION03 | [Baseline](M01_BEDROCK/EROSION03-flight.png) | — | The pale cut in the original working scene. |
| [A · Asymmetric hill](../Assets/Experiments/M01BedrockStudy/A/Bedrock_A.unity) | [Game](M01_BEDROCK/A-flight.png) | [Geometry](M01_BEDROCK/A-oblique.png) | One grassy crown with a broad exposed face. The western stand screens the toe. The main turf tongue breaks up the upper contact. |
| [B · Inclined beds](../Assets/Experiments/M01BedrockStudy/B/Bedrock_B.unity) | [Game](M01_BEDROCK/B-flight.png) | [Geometry](M01_BEDROCK/B-oblique.png) | A dominant ledge and shorter adjacent beds. Look along the shared strike and at the trees rooted on the intervening shelves. |
| [C · Jointed outcrop](../Assets/Experiments/M01BedrockStudy/C/Bedrock_C.unity) | [Game](M01_BEDROCK/C-flight.png) | [Geometry](M01_BEDROCK/C-oblique.png) | Rounded rock backs meet at shallow joints. Their crowns and sheltered turf pockets all belong to one continuous surface. |

**Art assessment.** A is my first choice for a general campaign hill. Its outline remains legible over the wing and the artist controls the amount of exposed slope directly. B gives the clearest sense of a specific geology and suits a ridge where repeated beds are intentional. Its parallel rhythm is conspicuous in the north-up camera. C reads as a compact weathered outcrop and has the highest geometry cost. These are candidates for the user's review.

### Local geometry

| Measurement | A | B | C |
| --- | ---: | ---: | ---: |
| Terrain triangles in the 180 × 200 replacement | 3,431 | 3,595 | 5,256 |
| Of those, stone triangles | 498 | 865 | 1,086 |
| Nature triangles from specimens rooted inside | 7,032 | 7,384 | 7,244 |
| New terrain renderers / material slots | 1 / 6 | 1 / 7 | 1 / 7 |
| Local baked renderers / distinct materials, including original chunks | 8 / 14 | 8 / 15 | 8 / 15 |
| Retained / removed from 141 original local trees and shrubs | 116 / 25 | 121 / 20 | 118 / 23 |
| Of those retained, roots moved horizontally | 5 | 7 | 6 |
| Terrain Y range | 12.09–34.68 | 12.09–34.65 | 12.09–35.63 |
| Highest local crown Y | 40.78 | 40.27 | 41.68 |

The renderer count uses the saved ground and nature renderers whose world bounds overlap the footprint with positive area. A chunk can also draw triangles beyond the footprint. The patch material count includes meadow and forest-bed faces. Each alternative adds one scene object with a Transform, MeshFilter and MeshRenderer.

### Verification

- All three saved scenes reopened and ran in Play Mode. Six final motor-driven passes crossed the ridge northbound and southbound at Y78 in mission state Flight. Minimum clearance above the highest sampled crown was 36.3 units.
- The four flight images are 1440 × 810 renders from the actual E1 / Main Camera with the overlay omitted. The Lynx was at (−936, 78, −716), heading north. The rig snapped to (−936, 243.1143, −796.9473) with rotation (50°, 0°, 0°). The oblique captures share a second pose. All views use the scene lighting.
- Each saved patch covered 36,000 square units. For each scene, 11,845 height samples checked the patch and its surroundings. Every sample had ground. Inside the rectangle the old SW surface had zero hits. The greatest sampled height difference outside was 0.000013 units. Maximum edge deviation from F was 0.000010. The largest vertex-to-neighbour height mismatch inside any patch was 0.000025.
- Every retained local stem was seated in turf, with its lowest vertex 0.210–0.232 units below the supporting triangle. The study scenes use the same tree and shrub silhouettes as F. Tree crowns, shadows, contact, and surface continuity were reviewed in the captures.
- A serialized-component reference scan found zero missing scripts or unresolved object references in F and all three copies. Each contained 21 colliders and 330 MonoBehaviours. The variant scenes resolve their own mesh banks. Scene YAML comparison found four added records per variant and changes to existing mesh/material references and the SW parent's child list. Lighting, cameras, volumes and gameplay records matched F.
- Compilation succeeded. Final Unity Console reported zero errors and zero warnings. Git comparison with the starting commit `7ede7cfc` was clean for the entire working package, production assets, Packages and ProjectSettings. Standalone CPU/GPU performance and the full campaign regression were outside this study.

[Editable shape data, authoring methods, bake commands and review procedure](../Assets/Experiments/M01BedrockStudy/README.md)

## Goal and scope

Find a reusable artistic and technical method for natural low-poly exposed bedrock, mountain slopes and grass-to-rock contact. Do not polish the entire sector or mission. Study only the western SW woodland ridge, around world X=-936, Z=-625 (the existing EROSION03 scarp, halfLength=62, depth=16, lean=-0.24). Review the surrounding woods as context; work within approximately 180 x 200 units around the ridge. Adjust this envelope only if required by the existing landform; document why. The user rejected EROSION01/02 (gray separate blobs and artificial green rims) and EROSION03 (deep cut with a conspicuous stripe of pale polygons). F and the current woodland are working baselines, not approvals of the scarp.

## Preparation and isolation

Read `AGENTS.md`, `HANDOFF.md`, `Docs/PHASE01_POLISH.md`, and the active `Assets/Experiments/M01LandscapeWorking/README.md`. Read the actual source plans, applied snapshot, mesh code and material palette. Use `Assets/_Project/Scenes/Polish/Mission01_Landscape_Working.unity` as the source scene and `Phase01_Airfield_Locked.unity` as the approved art reference. Copy the working scene into `Assets/Experiments/M01BedrockStudy/` for the study. Use the same gameplay camera, lights, volume, URP, plane and vegetation scale. The rejected scarp is the comparison baseline, not a mandatory starting shape: remove or undo its local cut independently in each variant before sculpting. Preserve the rest of the landscape.

Create 3 genuinely different saved, playable alternatives. Give each independent mutable mesh banks, material assets and source data within the study; copying a scene alone leaves shared mesh references and is unsafe. Do not mutate any F bank, F draft, Locked asset or production scene. Reuse shared read-only assets where appropriate. Ensure the copied scene references only its own mutable ground/nature meshes for the edited area. Do not invoke existing F-only bake entry points on a study scene; create isolated authoring entry points instead.

## Approaches to test

A — Landform first: hand-author a broad asymmetric grassy hill and coherent rocky slope, with a deliberately broken rock/grass boundary that follows the actual shape; use irregular planar facets at appropriate gameplay scale. No trench, no long uniform stone stripe.

B — Geological strata: sculpt a small number of interconnected irregular rock shelves, stepped ledges or ribs with consistent geological direction; grass occupies stable shelves and intervening pockets. Use real geometry, not a material mask pasted over a smooth surface. Avoid regular stair steps and uniform repeated patterns.

C — Alternative of your choice: investigate a materially different approach (for example a hand-authored sculpted patch or modular rock slope with carefully fitted ground contact). The priority is convincing landform integration and reusability, not an arbitrary algorithm. If using separate meshes, prove that their contact is physically and visually coherent and that there are no floating rocks, skirts, obvious overlays or z-fighting.

## Visual requirements

- From normal gameplay view, the hill is one recognizable landform. Rock emerges from the slope, not from an arbitrary painted band. Keep a grass-covered crest and/or shoulders where appropriate. Break broad expanses into irregular shapes while avoiding high-frequency triangulation noise and decorative pebble spam.
- Use muted rock and green tones consistent with Phase01. Try rock/grass boundaries following strata, slope, soil pockets and actual shape; avoid conspicuous light gray/white stripes and uniform green rings. No soft blurry gradient as a substitute for geometry. Small loose debris is allowed only if tied to an actual source rock face.
- Preserve woodland character; reproject nearby trees and remove a limited number only where actual rock or slope requires it. Do not scatter additional forests. Retain the approved terrain height range -12..36 and normal flight clearance at Y78; no new gameplay collision or obstacles. Existing rock massifs, runway and all other sectors remain untouched.
- Use true editor-baked meshes, bounded local complexity and shared materials; no runtime generation or individual Update scripts. Preserve boundary heights/topology at the patch edges; do not create cracks. The method must be parameterizable or manually editable for later mountains/biomes, not a one-off black box.

## Comparison and acceptance

Deliver three independent saved scenes with same-location screenshots from the actual gameplay camera at identical coordinates/orientation/lighting and an oblique Scene View showing the geometry. Include a baseline screenshot of EROSION03. Fly through the area in both directions in each variant; inspect seams, tree grounding, shadows, surface material continuity and flight clearance. Verify original working scene and its mutable assets remain unchanged (Git diff or hashes), no new missing references and no compile errors. Record per-variant local triangle count, renderer/material count and the editable source/workflow. Any unavailable test or actual issue must be reported, not invented. Full CPU/GPU performance benchmarking is not required for this bounded study, but avoid obvious cost increases.

Do the actual modeling, baking, compilation and available visual checks. Do not stop at a plan. Do not integrate any variant into the working mission: the user and ChatGPT select the visual approach after review.
