# M01 / MASSIF_EAST02D — environment art study

## 0. Assignment

Act as a senior environment artist with procedural mesh tools, not as an engineer implementing a minimum vertex delta. Produce three visibly distinct local rock-face art studies, select and refine the strongest visually, then deliver independent saved Unity review scenes for user review. The goal is a better-looking rock wall at the actual gameplay scale, not a higher triangle count or merely a technically valid mesh.

This is a local study, not acceptance or production promotion. EAST02C is the accepted high-profile POC; B (Structured) is the preferred working hypothesis from the previous trials, not user-approved final art. Retain all existing sources and trials byte-for-byte; do not overwrite them. Use B as the common starting mesh for the three new candidates, not successive derivatives of each other. Keep EAST02C and B as comparison controls. If the starting scene/assets differ from the documented saved state, report the discrepancy rather than silently rebuilding or switching sources.

## 1. Read and actually view

Read `AGENTS.md` and `HANDOFF.md` once, then the active task references:

- `Docs/MASSIF_EAST02C_TRIALS.md` — installed trials, exact geometry bounds, capture poses, validation, scene paths.
- `Docs/MASSIF_EAST02C_CODEX_BRIEF.md` — inherited engineering and local-scope constraints. Its conservative artistic instructions are superseded by this brief where explicitly stated.
- `Docs/MASSIF_EAST02C.md` and `Docs/MASSIF_EAST02.md` — accepted high escarpment direction and rejected approaches.
- `Docs/ArtReferences/Massif/East02C_HeroApproved.webp` — accepted POC composition, camera, scale and wall mass.
- `Docs/ArtReferences/Massif/03_GameCameraTarget.webp` — main art grammar reference. Inspect the image, not just its filename or description. Observe broad angled facets, substantial buttress faces, irregular sloping shoulders and darker planes between them.
- `Docs/ArtReferences/Massif/02_Architecture.webp` — supplementary rock architecture reference: unequal connected masses, angular changes in surface direction, large-scale structure with subordinate detail. Do not copy its perspective, lighting, grass, terrain arrangement or detail density.

The approved hero image and the target concept are not interchangeable. Preserve the approved high mass and gameplay composition; borrow the concept's surface grammar. Its low shelves are NOT a mandate to reintroduce the rejected EAST02B low shoulder. Open the previous trial comparisons listed in the trial report if locally available. Otherwise capture the saved EAST02C and B scenes at matching documented poses. Read generators and authoring scripts only as needed. Do not dump raw geometry, screenshots or YAML into handoff/chat.

## 2. Diagnosis and visual goal

The previous A/B/C trials were technically sound, but differences were too subtle at actual game scale. B adds some coherent nested facets, while C introduces a long upright seam. The dominant wall still has large under-articulated flat areas. The next step is primarily secondary-scale rock architecture, not more small isolated triangles.

Three scales of form:

1. Primary (preserve): the massive, tall, steep, continuous escarpment; jet and trees must continue to feel small. Main crest mostly outside close gameplay view. No new mountain range or summit design.
2. Secondary (main target): unequal, connected broad rock planes/buttresses, oblique changes of plane, local folds and short angled shoulders. Make some broad forms turn visibly in space while remaining part of the continuous body. Relief should read through actual geometric normals under existing lighting.
3. Tertiary (support only): a few nested facets or smaller folds within selected larger forms. Do not scatter equally sized triangles or generate random micro-noise.

Keep large calm areas between designed features. Aim for a readable composition with a dominant rock form and subordinate forms, not detail spread uniformly across every face. Make visible changes at normal camera scale: if a before/after crop is needed to tell whether the result changed, the art pass has failed. Do not compensate by changing lights, materials, texture, global contrast or camera.

## 3. Local scope and artistic freedom

Target the visible east-facing wall immediately LEFT of the blue jet, not the distant dark slab, green ground, crest or hidden interior. Use actual viewport projection/depth and parent rows to locate visible geometry. The previous trial touched rows 129–132. Start there; allow the adjacent blend area 125–133 if a coherent secondary form or clean transition needs it, within the already defined east strip 119–138. Do not expand farther without user review. Report actual touched rows/world bounds and justification for scope expansion. Preserve all nonlocal geometry and boundary transitions. Respect conforming midpoint parent reconstruction; do not infer rows by raw index division.

Above the protected flight intersection and outside the protected boundaries, you may redistribute existing vertices, retriangulate, insert or remove local vertices and design the geometry deliberately. No arbitrary cap on triangle count or displacement from the previous brief; no target percentage, forced facet count or mandatory depth. Use as much local geometry as needed for coherent, game-scale secondary shapes while remaining efficient. Do not use blanket noise or a global displacement multiplier as a substitute for art direction.

Lower two thirds remain a steep heavy body. Permit moderate local folds/plane rotation without broad low shoulders, deep dents, new long ramps or gameplay silhouette changes at flight height. Stronger inclined shoulders belong in the upper third (roughly Y267+) where visible. Do not spend effort on changes hidden by the fixed camera. Keep the high backbone/crest, lower toe, rear slab and inner slopes. No new overhang geometry in this pass.

## 4. Three independent art directions

All start from saved B; D1/D2/D3 are different compositions, not low/medium/high strength presets. These are hypotheses, not instructions to stamp particular triangles or enforce feature counts. Place forms based on their appearance in the actual game camera.

### D1 — Folded faces

Preserve a broad dominant wall plane, with several asymmetric groups of real oblique folds and secondary face rotations. Let a large face divide into a few coherent surfaces that visibly turn in different directions. Short angular transitions connect groups; retain quiet stretches. Avoid thin dark seams, uniform corrugations and repeated triangular dents. This is the closest evolution of B, but it must be visibly more expressive at gameplay scale.

### D2 — Interlocking buttresses

Create a more architectural wall: unequal broad rock masses that project or retreat locally and blend into the continuous main body. Use varied widths, orientations and heights; upper-third angled shoulders may help separate forms where visible. The lower wall remains steep, not a staircase or collection of rectangular pillars. No detached blocks, uniform vertical columns, isolated rocks or deep slots. The `03_GameCameraTarget.webp` grammar is particularly relevant here.

### D3 — Oblique fracture planes

Favor a few broad angled structural breaks that change the orientation of whole local planes, with smaller complementary facets. Break up uninterrupted vertical lines through irregular changes in plane direction and termination, not painted cracks or a single dramatic razor ridge. Avoid a zigzag pattern repeated across the wall or a large diagonal ramp near flight level. Distinguish D3 from D1 by the dominant directional structure of the large planes rather than a larger number of folds.

## 5. Reject these outcomes

- At normal gameplay scale the candidate is essentially indistinguishable from B.
- A long razor-like continuous seam, needle triangles, folded-cardboard appearance, accordion or repeated identical patterns.
- Several independent columns/cuboids, plastic caps, artificially stepped terraces, or a mountain range with individual alpine peaks.
- A broad low shoulder, deep lower-wall recess, new long slope, or loss of the tall monolithic appearance.
- Uniform fine triangulation, random color/geometry noise, texture cracks, fake shadows or material tricks to simulate geometry.
- Visually significant features that are only visible in an orbit camera or on a hidden summit.
- A confusing change to the perceived flight boundary or weaker terrain-warning readability at the same actual clearance.

## 6. Work cycle — render, judge, revise

1. Open saved EAST02C and B and capture comparison controls at the same gameplay camera settings. Start from the exact previous trial poses if the local approved pose is unavailable: X1252.85, focus Y78, Z120.16 and Z164.16; pitch 50°, yaw 0°, ortho size 80. Check these values against the active scene/capture tool and distinguish camera focus from player position. A recovered pose is approximate to the original approved screenshot; state this. Do not silently substitute an unrelated view.
2. Design and generate D1/D2/D3 as independent local derivatives. Use deterministic reproducible Blender/Python or an equivalent established local geometry workflow. Capture each in actual Unity Game View at identical poses, existing production URP, camera, light, flat shading and F7 ±12%. Inspect images visually. A geometry validator cannot assess art.
3. Self-review at normal size: identify the dominant form, what visually improved over B, what still looks flat or artificial, whether the direction is genuinely different, and whether mass/readability remain intact. Inspect the neighboring flyby, both travel directions as practical, and a close and farther approach. Include an ordinary flight view with aircraft/HUD and Dotted off/on (0/2). Do not rely on an enlarged detail crop as primary evidence.
4. If initial variants are too subtle or one has an obvious art flaw, actually revise them rather than stopping at the first valid mesh. Perform up to two focused visual refinement rounds as needed, retaining intermediate work separately if useful. Do not run indefinitely or expand to the full massif. Keep the strongest three distinguishable review candidates, and identify your own recommended candidate and why. If none meets the visual goal, report that rather than declaring success.
5. Save review scenes and final matched screenshots. Produce a full-frame comparison EAST02C / B / D1 / D2 / D3 (split across sheets if necessary to preserve legibility), individual full-resolution captures and a matching adjacent-flyby comparison. Detail crops are supplemental. Prefer a brief recorded flight or ordered gameplay-scale frames showing how the surface reads in motion; state what was actually tested. Include artifact paths accessible to the user on the local machine.

## 7. Engineering constraints — not relaxed

- Follow AGENTS and existing Unity CLI workflow: one verified target editor/project, clean saved Edit Mode scene; no silent save/discard of unrelated changes, no second Unity process. Use installed unity-pipeline skill if available. Preserve existing sources, GUIDs and shared dependencies.
- WALL08J immutable; run `python Tools/Geometry/Wall08J/lock_reference.py verify` before and after. Do not modify its files/guards, shared F ground/forest/CL06 banks, campaign, objectives, actors, PVO, materials, camera, URP or lighting. Keep original EAST02C and all A/B/C assets/scenes/maps unchanged; verify their source bytes as appropriate, including after Play Mode.
- Preserve exact triangle coordinates, labels and UVs crossing Y78 and Y78.001 relative to EAST02C/B, existing flight contour, original burial and nonlocal boundaries. Keep a single authoritative closed oriented exterior for visual/collision/projectile/radar geometry. No detached decorative collision proxies, overlapping rocks, T-junctions, inverted faces, folded XZ projection or newly introduced pathological slivers. Run established topology, atlas, section and real-route validators. No shader/texture/noise changes; maintain original atlas contract and flat shading.
- Independent reproducible exports, native meshes, saved review scenes, separately baked isolated maps and runtime bindings; never bake during flight. Validate after reopening scenes. Preserve Q/R, F5–7, Dotted 0/2, existing speed/boost controls and NoClip OFF. Verify actual player contact, map/cache, terrain-warning projection/occlusion and routes using established checks. No global retuning to hide a local issue.
- Compile and install, capture actual runtime evidence, distinguish compile/topology/contact/art/profile tests, and disclose unrun tests and blockers. Do not claim long-flight verification or full regression/build unless performed. No production promotion, no PROD05, no auto propagation to the remaining wall.

## 8. Deliverables and documentation

Use distinct MASSIF_EAST02D naming for new study assets. Retain source controls. Supply one simple Unity CLI open command for each candidate and the exact generator/install/reproduce instructions; provide menu fallback if practical. Do not overwrite any existing study.

Write `Docs/MASSIF_EAST02D_ART_TRIALS.md` with visual observations, candidate recommendation, changed rows/bounds, mesh delta, validation outcomes, pose and capture paths, remaining flaws and exact review commands. Update `HANDOFF.md` in place to point at the new review only after actual work is saved; preserve other pending tasks and reference locks. Do not accumulate bulky historical context. Note decisions taken without user guidance. Do not declare the user's artistic approval. Leave the final selection and any production promotion for the user.

Success: at a glance in the real game camera, the wall reads as a massive natural rock formation with deliberately shaped secondary relief; the jet still feels small, the play boundary stays unchanged and clear, and at least one candidate is visibly better than B. More polygons alone are not success.
