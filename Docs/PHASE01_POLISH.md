# Phase 01 — visual production and external playtest

2026-12-08 | The user accepts the five-mission prototype as Good Enough and moves from content prototyping to playtest preparation. Goal: a cohesive, attractive first act that external players can judge as a game, not a collection of placeholders. No M06–M10 production before external feedback. Do not promise release readiness or treat two-to-three weeks (user estimate) as a fixed delivery date.

## Campaign structure (approved)

- Phase 01 = M01–M05, one shared biome and a coherent local campaign arc. Retain distinct geography and encounters within that biome. Exact biome name, palette, flora and landscape rules will follow the visual study, not a new lore decision here.
- Phase 02 = M06–M10, a different biome. Follow the same five-mission / new-biome structure for subsequent phases. Later biome order, total phase count and exact missions remain undecided.
- Gameplay of M01–M05 is the prototype reference, not a final balance lock. Fix genuine player-facing blockers and clarity/balance issues discovered in playtests; do not invent new systems just to extend the slice.

## Start here: VISUAL11

Working visual reference accepted: Golden Daylight (VISUAL01/A), Arcade Contrast objects (VISUAL02/3), Lush Contrast L ground (VISUAL05/3) with original polygon spots. VISUAL06/0 won: keep original tree silhouettes and scale. Reject miniature procedural trees and excess understory. [VISUAL07](VISUAL07.md) established the preferred scale and density range. [VISUAL08](VISUAL08.md)/1 Soft Edges accepted by user and assistant for organic composition. [VISUAL09](VISUAL09.md)/3 Forest Bed preferred, user requests slightly lower intensity. [VISUAL10](VISUAL10.md)/2 Deep Leaf accepted, with Forest Bed at 90%. Nature color and composition accepted in the static review. [VISUAL11](VISUAL11.md) tests camera-local post-processing (ungraded / clean contrast / Neutral / ACES) on that fixed base. No production rollout or final in-flight acceptance yet.

Quality bar for playtest polish: the user rejects Good Enough as a reason to close a pass when a visible deficiency remains and an actionable improvement is available. Iterate toward a positively approved visual result; record remaining validation and constraints rather than treating prototype acceptance as final art acceptance.

RENDER01 makes `ArcadeCombat_URP` the shared production profile for the workbench and missions (4x MSAA, scale 1). The old standalone airfield override is retired. Reassess the actual image before accepting the palette or light. [Rendering policy and validation](RENDER01.md).

VISUAL01 selected A (Golden Daylight) as the provisional working light, with only marginal improvement. VISUAL02 compares three intentionally distinct material palettes with that light fixed; 0 restores original materials, 1–3 selects palettes, Shift+0–3 retains lighting comparison. No geometry, camera or render profile changes. VISUAL02 review accepted Arcade Contrast objects but found its ground too saturated. VISUAL03 compares muted Natural Green, spatially coherent Organic Landscape and slope-driven Soft Terrain; [terrain review](VISUAL03.md). [Lighting review](VISUAL01.md) / [Palette review](VISUAL02.md). VISUAL03 selected Natural Green and its existing faceted color spots; Organic/Soft were judged less lively. VISUAL04 tests three fresher greens with that exact face layout and other colors locked. [VISUAL04](VISUAL04.md). VISUAL05 compares Lush against three slight local contrast steps; retain its green hue and existing polygon spots, taking the stronger contrast idea from Rich without shifting the meadow color. [VISUAL05](VISUAL05.md).

Open `Assets/_Project/Scenes/Polish/Phase01_Airfield_Working.unity`. The second Codex airfield is the current working reference, not approved final art. POLISH_PREP01 preserves the scene and private package GUIDs, rotates the four authored environment groups +30 degrees about Y, and leaves camera/daylight untouched. Review from the fixed north-up gameplay camera (50-degree pitch); assess composition, legibility, silhouette, scale and visual hierarchy. The yaw is a provisional review setting.

1. Compare existing palette/materials and lighting at gameplay scale. Agree on a coherent Phase 01 visual direction, then record the actual accepted reference/settings here. Do not spend a pass polishing every small mesh before the overall image works.
2. Develop reusable environment assets and materials (airfields, hangars, structures, roads, ground equipment, vegetation, props, terrain/river/coast transitions). Add detail only where readable at game distance. Keep production art reuse explicit; the independent study is not yet a production prefab library.
3. Horizontal passes across shared aircraft/vehicles, weapon feedback, fire/smoke/explosions, shadows and color/lighting. Review in real flight and from the actual camera; keep low-poly styling and readability. Then per-mission composition and unique set pieces. Preserve gameplay colliders and performance, rebake maps only when geography changes.
4. Bring the resulting visual proof and representative gameplay footage to the sound collaborator. No request for audio work or commitment has been made. Prepare a short audio brief with actual gameplay clips, engine/weapon/impact/warning priorities and music mood; assets and timing to be agreed after the visual direction is established.
5. Assemble the playtest build: full campaign path and menus/settings, gamepad experiment before finalizing tutorials/UI, clear objective and result lifecycle, real M05 checkpoint/normal player-build cinematic, retry and progress, sound/feedback and blocker-free regression. M01–M05 must work in the player build, not merely in Editor. No menu, gamepad, checkpoint or audio implementation in PREP01.

## Exit criteria / playtest

Aim for a professional-looking demo of the first act, not perfect release art. Consistent presentation, understandable tasks and failure, stable frame pacing, reliable restart and a satisfying conclusion. Shared assets should not need per-mission reinvention. Timebox and prioritize changes by player impact. Test a small early cohort for onboarding, then external players for whether flight/combat is enjoyable, missions are distinct, tactical choices matter, and they want more. Optional local diagnostic data (attempts, failures, completion times, exits) should be agreed before implementation; no telemetry or collection yet.

## Living narrative docs

[Campaign narrative](CAMPAIGN_NARRATIVE.md) tracks strategic mission purpose and consequence. [Crew dialogue](CREW_DIALOGUE.md) tracks interpersonal dynamics and conversations. Add ideas as they arise; no scripts, character cast, political lore or scenes are commissioned by this cleanup. Keep [future mission ideas](FUTURE_MISSIONS.md) parked. [HANDOFF](../HANDOFF.md) is the resume point.
