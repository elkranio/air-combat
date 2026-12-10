# ROCK03B — Rock Anatomy

> RETIRED by ROCK_CLEAN01 — historical review only. The rejected scene/art may no longer exist; do not reinstall it. See [cleanup and current direction](ROCK_CLEAN01.md).

2026-12-10 | Base `0e78b70`. User confirms ROCK03A flight corridor is readable and flyable (one partial foreground occlusion, radar helps), but rock surfaces remain placeholder-like. Canyon Wall: keep corridor-facing cliff relatively vertical and readable at the actual flight altitude. Mountain Massif: slope and shape can be more varied; preserve its gameplay barrier function. These are distinct level-design uses, not necessarily different material families.

## Install / review

In saved Edit Mode, compile and call `AirCombat.RockCanyonAnatomyAuthoring.Install()` (menu Air Combat / Authoring / Rocks / ROCK03B - Canyon anatomy). Copies the saved ROCK03A scene to `Assets/_Project/Scenes/Sandboxes/RockCanyonAnatomySandbox.unity`; source and M01 are untouched. Play normally, R resets, G centreline. 0 original, 1 D1 tilted strata (default), 2 D2 fractured ribs, 3 D3 broken mass. All three are on the same local approximately 345-unit span centered ahead of spawn, including faded entry/exit. Switch in flight or after crashing, restart to compare the same view. The rest of the circuit remains geometrically unchanged. No new player controls, weapons, enemies, race, obstructions or changes to Build Settings.

D1 uses broken diagonal bedding and long cleavage surfaces. D2 uses offset steep ribs, narrow clefts and a transverse ledge. D3 uses two concentrated fracture groups with comparatively quiet planes between. Explicit feature positions, slope, extent and depth control displacement; no random face-color noise. The core foot band is broken using the existing three material slots. Ground contact, lighting, palette, flight camera and the original closed corridor are retained. The art test does not yet include talus, vegetation or a final biome palette.

The original two persistent meshes remain on their RadarTerrainObstacle roots; only their MeshRenderer visibility changes. Six new visual-only meshes in `Art/Environment/RockCanyonAnatomy03B/` live on separate sibling objects so they cannot pollute radar geometry. Authoring cuts the original faces exactly at Y78, performs two conforming local edge-split passes (nonuniform, canonical shared-edge positions), and shifts vertices radially with a bounded 12-unit amplitude, fading at ground and flight plane and the ends of the sector. The unchanged collision footprint is intentional for comparison; visual shape can deviate away from Y78. No new colliders or per-frame geometry work. The installer checks paired oppositely oriented edges, positive volume, nondegenerate faces and sampled bidirectional section deviation <= .03 units at the actual Y78+.001 radar slice. It refuses unexpected partial outputs; repeated install opens the saved scene. This is not a production collision bake. Profile renderer/shadow costs separately if the direction is accepted.

## Acceptance

Compare the identical near-start section at game scale. Is the rock's geological structure stronger, the facet scale more convincing, the foot band less obvious? Keep flight readability and assess foreground occlusion. Check 0–3, R, G, actual contact and terrain caution, no console errors. If one direction works, use it for the next design pass: integrate rock/ground contact and scale cues, then palette and shadows; adapt the chosen language separately to the M01 massif. No local Unity execution or visual result asserted.

Follow-up: [ROCK03B2 directional facets and pale crest comparison](ROCK03B2.md) keeps D2 as the control, with two elongated-facet variants and a material-only pale-cap variant before the production hybrid.
