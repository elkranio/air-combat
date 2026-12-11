# RIDGE04 — green divider scale / composition / palette comparison

2026-12-11. RIDGE03 accepted as the first promising geometry direction, not final; concrete-grey color rejected. User requested 0.8x of RIDGE03 and three-in-one comparison with independent material selection. RIDGE02's repetitive ribbed geometry remains rejected. WALL08J is the immutable desert-wall reference, not a source for this ridge. No M01 integration yet.

Install in one clean saved Edit Mode scene using `AirCombat.Ridge04Authoring.Install()` after successful compile. Copies saved `Ridge03GreenDividerSandbox.unity` to `Ridge04GreenDividerSandbox.unity`. Retains the exact saved M01 F ground excerpt and flight/camera/lighting template; no additive opening of M01. Three independently baked closed exteriors in `Art/Environment/Ridge04GreenDivider/`. Repeated installation only opens the existing review. No source asset edits or player-build changes.

| Key | Comparison |
| --- | --- |
| F6 | A: RIDGE03 at nominal 0.8x, reseated on actual F ground |
| F7 | B: same topology, locally raised broad foothills and greener gentle lower faces |
| F8 | C: same topology, four restrained signed diagonal relief fields on the slopes |
| 1 | Slate #657587 |
| 2 | Blue-violet #737689 |
| 3 | Cool natural #717F80 |
| 4 | Snow on/off, preserves selected stone palette |
| A/D, W, S, Space, R | Existing flight controls, editor speed cheat and retry |

F6–F8 rather than Q/W/E to avoid stealing W boost. Geometry switch requires the scene-local editor NoClip cheat, enabled by default, so the aircraft does not become trapped when geometry changes. Palette/snow switches never move the aircraft or alter collision. To test actual contact select a shape first, then disable NoClip in Play Mode and reset. Do not save review tweaks during Play. Each shape has its own baked Y78 outline and fill; controller deactivates the old obstacle, activates the new one and registers its own snapshot. No per-frame geometry baking; existing per-rock registration runs on variant activation. Shared runtime systems unchanged. Exactly one visible/active obstacle at any time. Default A / palette 1 / snow on.

Nominal XZ extent 514.4 by 290.4; 348 welded vertices, 692 faces (640 top) each. Scaling uses relative height, not scene-transform scaling: preserve buried markers, reseat in editor, use existing +12 high-altitude datum. Green foot and rock/snow face categories remain based on RIDGE03 except B's selected lower transition faces. Three palette colors are starting base colors, not measured rendered colors. `Tools/Geometry/Ridge04/generate.py` reads canonical RIDGE03 text and derives A/B/C deterministically. `python Tools/Geometry/Ridge04/test_geometry.py A` (repeat B/C) checks 64 synthetic fits per shape, winding, closed connectivity, continuous Y78 section and central 360-unit crest. Tests are not Unity verification. Actual ground seating, actual radar baking, editor compile, runtime switching and art approval remain local acceptance gates.

Next: select one shape and one palette in actual game view; only then refine relief, snow distribution and grass-to-rock transition. Do not interpret the comparative pass as final mountain art or start PROD05 yet.

## Palette extension (RIDGE04P)

User wants the B blue-violet character and C's natural integration compared in the same scene. Add four independent stone/transition pairs to the saved RIDGE04 comparison, without rebaking any mesh, changing snow/grass face tags, camera, lighting or radar. Original 1–3 and 4 snow remain; F6–F8 geometry remains. New keys: 5 B2 cooler (#69758C), 6 B3 deeper (#62677D), 7 B4 iris (#6D7194), 8 BC blend (equal mix of actual saved B and C base colors). Transition uses the original meadow/stone 28% mix. All colors are provisional, not approved.

In clean saved Edit Mode after compilation, invoke `AirCombat.Ridge04PaletteAuthoring.Install()`; it extends the existing RIDGE04 scene in place and creates eight new material assets under its PaletteStudy folder. Existing materials are read-only. Repeated install validates the saved bindings and opens the existing comparison without rebake. Select shape and palette independently in Play Mode. No changes to M01 or WALL08J. Unity execution and visual selection are local acceptance gates.
