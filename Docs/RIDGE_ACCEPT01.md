# RIDGE_ACCEPT01 — approved green mountain divider

2026-12-11 | User accepts the alpine green divider as a stable baseline before a couple of optional curiosity-driven polish passes. This is not a new geometry pass, not M01 integration, and not yet the permanent deletion/hash lock. The new saved reference is read-only by workflow; all optional studies must copy its scene, native mesh and mutable materials before editing. Final cleanup/lock follows those studies and technical acceptance. WALL08J remains independently locked; Phase 02 canyon routes remain parked.

## Approved defaults and identity

- Source: saved `Assets/_Project/Scenes/Sandboxes/Ridge09GreenDividerSandbox.unity`, root `RIDGE09 / Variant OriginalSnow` (F6), mesh `Assets/_Project/Art/Environment/Ridge09GreenDivider/RIDGE09_OriginalSnow.asset`. **Do not derive from RIDGE10 or RIDGE11**, and do not rely on RIDGE09's default runtime F8 snow mask.
- Accepted shape: RIDGE04A horizontal scale (RIDGE03 x0.8), RIDGE05C local relief, RIDGE06 F8 vertical x1.45 relative to ground, RIDGE07 full slope relief, RIDGE08 selected apex bevels, RIDGE09 terminal-tip correction. Retain all original green feet; no raised or widened apron.
- Saved master asset: 2,304 flat-shaded vertices, 768 triangles, 5 submeshes (186 / 24 / 432 / 123 / 3 triangles). Bounds X -257.6..256.8, Z -146.4..144.0, Y -70..174.125 approximately. These are native asset measurements, not estimated synthetic dimensions. Original snow uses slot 3; stone B3/deeper slot 2; retain all five actual material slots and normals, not a simplified four-slot palette. Copy bytes/assets, not an approximation from screenshots or a new generator seed.
- Colors: B3/deeper (selected key 6 in RIDGE04P); original snow distribution selected F6 in RIDGE09. No palette tuning, snow alternatives, white/gray recolor or geometry detail required. No extra props required for approval.
- Lighting: keep existing F-derived daylight, camera, tone mapping and shadow casting/reception. Scene-local `M01 reference sun`: `UniversalAdditionalLightData.m_UsePipelineSettings = false`, Light `shadowBias = 0.30`, `shadowNormalBias = 0.00`. Shared ArcadeCombat_URP unchanged. Last user flight found shadows normal and no apparent flicker; retest in the final scene. Do not treat this as full render regression or permission to change global lighting.

## Workflow and lessons from each trial

| Study | Outcome / lesson |
| --- | --- |
| [RIDGE01](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/RIDGE01.md) | Real saved M01 F ground excerpt, isolated WALL-derived flight rig, first continuous ridge; initial scale too big and warm stone reads desert. Preserve ground and camera; no terrain generator reset. |
| [RIDGE02](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/RIDGE02.md) | x0.65, cooler stone promising, dense parallel ribs rejected as radiator/accordion. More triangles alone do not create alpine terrain. |
| [RIDGE03](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/RIDGE03.md) | Spatial triangulation with unequal peaks, divergent spurs and shared green feet; not transverse sections. Alpine valley reference, snow retained. User wants 0.8x of this scale. |
| [RIDGE04](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/RIDGE04.md) / RIDGE04P | Three small geometry variants indistinguishable; A selected. Independent palette comparison; B3/deeper wins over gray, overly purple iris, and dull BC mix. |
| [RIDGE05](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/RIDGE05.md) | C deep relief wins over A/B; actual secondary masses and valley shade, not merely colored triangles. Local test before full spread. |
| [RIDGE06](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/RIDGE06.md) | F8 x1.45 Y only selected. Increase above local sampled ground, leave XZ and buried bottom unchanged; update flight section even if footprint unchanged. |
| [RIDGE07](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/RIDGE07.md) | Secondary relief continued onto north and remaining south slopes. Preserve accepted areas/end routes; F9/F10 actual collision probes. |
| [RIDGE08](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/RIDGE08.md) | Local oblique summit cuts, larger upper mass, some sharp peaks retained; reject needle-like scissors. Avoid cutting into core flight section. |
| [RIDGE09](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/RIDGE09.md) | Local east terminal correction; original snow A wins over compact B (patchy) and broad C (too snowy). Low terminal cut can change the end section, not central barrier. |
| [RIDGE10](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/RIDGE10.md) | Local green bumps did not improve perceived transition enough. Do not include them in accepted art. |
| [RIDGE11](https://github.com/elkranio/air-combat/blob/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs/RIDGE11.md) | Added broad apron reads as artificial embankment with long seam; user rejected. F11/F12 valuable for diagnosing flicker, not final controls. |

Reproduce by using the saved meshes and `.meta` GUIDs. Per-study editor installers and `Tools/Geometry/Ridge*/` scripts are historical reproduction/validation tools; never rerun them over an accepted scene or shared F bank. Preserve one actual closed exterior, welded orientation and face-scale hierarchy; no collision-only wall, no flat top lid, no repeated parallel folds or random uniform subdivision. A natural divider for green/snow is not a recolored desert WALL. Adapt derived assets independently to mission geography and local ground; don't simply scale the locked exemplar or move its origin without rebaking collision/map data.

## Flicker investigation and accepted shadow treatment

User saw moving stipple on a rocky facet in RIDGE10. Inspection of actual saved RIDGE09A native mesh from master `8dd0e35ef151d13af157ff9a15e9f146544fa437`: 0 duplicate or degenerate triangles; 0 nonmanifold/unbalanced welded edges (0.001 weld); 0 positive-area projected overlaps among 716 upward faces; normals agree with geometric face normals (minimum dot 0.9999999). This excludes the tested mesh defects, not every possible render artifact. RIDGE11 F11 disables both renderer shadow reception and the URP material receive-shadows keyword, using transient material copies. User reports flicker gone with F11 OFF, so reception is implicated. F12 was available to hide ground, not required for diagnosis.

The saved light had 0.06/0.34 but used pipeline settings; shared ArcadeCombat_URP has depth 0.06, normal 0. User tests with explicit local override and shadows ON:

| Depth | Normal | Result |
| --- | --- | --- |
| 0.06 | 0.00 | Original moving flicker |
| 0.06 | 0.34 | Light seams inside ground shadow |
| 0.15 | 0.05 | Residual light specks/streaks; rejected |
| 0.30 | 0.00 | User reports shadows normal, flicker apparently gone; accepted provisionally |

Flat face normals can cause normal-bias separation at shared positions in shadow caster passes. Prefer depth-only tuning first for this style; do not disable shadows, globally rewrite URP or change geometry to cure unverified shadow artifacts. Watch for detached shadows and cascade changes at gameplay distances. When integrating into M01, validate the same local light setting against terrain, aircraft, props and forest; do not blindly promote to global settings. If future defects return, diagnose first; separate welded shadow caster is a possible fallback experiment, not part of this acceptance.

## Installation and scene contract

Exit Play Mode; save or explicitly discard unrelated dirty scenes. One clean saved Edit Mode scene. Compile, run `AirCombat.RidgeAcceptedAuthoring.Install()` once. It copies the saved RIDGE09 scene, selects 09A by its actual asset path and expected topology, copies native mesh and five material assets into `Assets/_Project/Art/Environment/RidgeAcceptedGreenDivider/`, validates exact vertex/normal/index equality and welded geometry, deletes the other two variants and comparison controller **only from the new scene**, enables shadows and sets the local light override. It preserves F visual context and normal flight, does not alter source files, Build Settings, campaign or WALL. It requires a fresh exact Y78 radar bake (no grid approximation for approval) and binds standalone `WallRadarSnapshot`. A failed install before save rolls back only its own new scene/folder. Reinvocation opens existing reference and never regenerates.

New scene `Assets/_Project/Scenes/Sandboxes/RidgeAcceptedGreenDividerSandbox.unity`. Only one obstacle and fixed B3 + original snow. F6–F8, 1–8 palette/cap controls, F11/F12 removed. F9 and F10 are read-only editor collision diagnostics, not art settings. A/D turn, W boost, S tight, R reset retained. NoClip defaults **off** for normal collision test; editor-only full fuel and Space triple displacement retained. For art fly-through explicitly enable NoClip on the scene player in Play Mode/derived study; do not save changes into the accepted baseline.

## Technical acceptance boundary and next steps

User's RIDGE10 screenshots showed `core 181/181 blocked` for both compared variants; 181 straight N/S sweep lines at X -180..180 step 2, Y78, collision radius 3.5, both directions. That result is not proof of no curved shortcut, nor a fresh test on the new accepted scene. End passages are welcome if genuinely flyable; do not invent invisible restrictions. F9 repeats core sweeps using the actual `TerrainFlightCollision`; F10 checks 60 units ahead on actual heading. Test NoClip-off flight both sides, central routes and both ends, radar exact startup, warning, crash and R retry. Check projectile/contact and full M01 wreck integration separately. No fresh Unity compile, runtime, performance or curved-route proof claimed by the patch author. Acceptance is artistic baseline plus user shadow test; full local technical signoff remains open.

Optional polish passes may be tried on separate named derived copies, not the baseline. Only promote if user sees a real improvement; otherwise discard. After those trials, archive intermediate scenes/scripts in Git, dependency-audit live shared material/ground banks, implement permanent RIDGE lock and preserve source GUIDs, then M01PROD05 derived placement/closed obstacle contact and explicit map rebake. No Phase 02 production before external playtest.
