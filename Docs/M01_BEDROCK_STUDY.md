# M01 — Bedrock / mountain foothill study (Codex)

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
