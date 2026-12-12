# LYNXPROD01 — accepted Lynx visual production

Status: user confirmed the production promotion works; full M01–M05 regression and player build/profile remain pending. Base: `a9fe810` (2026-12-09). The goal is the first external playtest, not further art exploration.

## Accepted look

| Part | Source |
| --- | --- |
| Airframe | L5 Vandal / C60 belly; 808 triangles, five slots (user accepted, production install pending local check) |
| Paint | A2 Refined (RaptorA2), 512×512, dark navy / blue / gold D1 |
| W | ENGINE04, warm nozzle-first radiance |
| Cruise / S | ENGINE05, cold nozzle-first radiance |
| AC-01 tracer | TRACER03, two lines, hot tip |
| AC-01 muzzle | MUZZLE01, pooled flash and subtle gas |

## LYNXPROD02 — accepted C60 belly

2026-12-12. User selected C (+60% lower shell depth, tapered at nose and rear) from LYNX_BELLY01 in flight. Upper deck, X/Z silhouette, UVs, indices, all other meshes and sockets stay unchanged. Local minimum hull Y -0.60 -> -0.96, same 808 triangles. The production-only atom changes the existing `Production/L5_Hull.asset` in place, keeping its GUID/fileID, prefab bindings, materials, flight and effects. In clean saved Edit Mode compile and call `AirCombat.LynxProductionAuthoring.PromoteBelly();`. `Verify()` now also checks the accepted geometry, and the full `Install()` bakes C60 rather than reverting it. Original A/B/C/D flight review assets stay intact. Repo inspection confirmed C60 and original production UVs/indices match and the 210 moved vertices agree with the reviewed deformation; Unity compile/install and normal M01-M05 flight/build checks remain local. To undo, revert this atom's code/docs and the production Hull asset together, without reverting unrelated scene changes.

## Install

In saved Edit Mode, apply the patch, compile, then call `AirCombat.LynxProductionAuthoring.Install()` via Unity CLI. The authoring menu entry is also available. The installer performs a one-time production bake (repeatable with existing generated asset GUIDs), not a scene rebuild. For an existing LYNXPROD01 install, use the smaller `PromoteBelly()` atom above instead.

- Copies A2 texture/material and bakes the five reviewed UV meshes to `Assets/_Project/Art/Aircraft/PF02_Lynx/Production/`. Both `_BaseMap` and legacy `_MainTex` point at the production texture. Dark/glass retain their original production materials.
- Updates existing `PF02_Lynx.prefab` and `PlayerLynx_Combat.prefab` in place; retains their paths/GUIDs, existing root hierarchy and sockets. Only the two engine socket positions change to the accepted L5 coordinates. Gun/gauss/missile sockets, flight, resource, HP, colliders, audio and weapon parameters are unchanged.
- Keeps the existing `AfterburnerVfx` component and its scripted API. Opted-in Lynx uses the accepted profile with four renderers and six startup materials, no per-frame mesh rebuilding, dynamic lights, particles or new gameplay input. Cruise is shown only during active flight; scripted straight thrust (takeoff/legacy Q/E) uses W; scripted tight maneuver uses S; ready/landing/death remain dark when not powered. Other aircraft retain legacy effects.
- `AutocannonTracerStyle` is a serialized per-owner opt-in on the player root (TRACER03 + MUZZLE01), independent of weapon cadence, ballistics and impacts. The new production muzzle FX retains the four reusable quads. No comparison UI or keyboard handling on production prefabs.
- Accepted engine and muzzle shaders move into `_Project/Shaders/` with the original meta GUIDs. Player prefab explicitly references them so production does not rely on `Shader.Find` of an experimental asset. The review still uses comparisons and legacy fallback.

The original PF02 is copied once to `Assets/Experiments/Lynx02/Archive/PF02_Lynx_Original.prefab` before overwriting. Historical experiment assets, review scenes, M4 Revenant and alternatives remain in the repo. Do not regenerate old experiments from the new production baseline. M4 is reserved for a future Dominion aircraft, not an active unit. M05's unpacked static `Lynx exhibit` is a separate scene object and intentionally retains its existing appearance; it does not share the combat prefab.

## Verification

`AirCombat.LynxProductionAuthoring.Verify()` checks persistent mesh/material/texture bindings, player inheritance, engine sockets, serialized shader/style fields, experiment dependency leaks and mission prefab dependencies. The five mission scene YAMLs were inspected at the base commit: all use the same `PlayerLynx_Combat` GUID and none override the new visual fields, meshes or engine socket transforms. Saved mission YAML is not rewritten. Verification is not a substitute for actually opening the scenes and playing the game; Unity prefab serialization and shader compilation must be checked locally.

Before committing, inspect `git status` and ensure only expected production assets/prefabs, archive, runtime/editor code and documentation changed. If installer fails, inspect the Console; do not commit a partially migrated prefab. Rerun after correcting the cause, or revert migration changes with Git.

Local acceptance: M01 takeoff and flight handover, W/S/cruise/exhaustion, gun/muzzle/impact/aim, landing, death and retry; M02–M04 weapons and checkpoints; M05 airshow, dock/undock, checkpoint and combat weapon swap. Check that the player model appears in each mission, not the experimental overlay. Verify shader availability in a player build (not only Editor); profile CPU/GPU on a representative lower-spec configuration. Audio and hit/damage/destruction FX remain for later dedicated polish. No Unity runtime/build/performance result is asserted by the patch itself.

## ENGINE06 — ignition growth

User confirmed LYNXPROD01 works and requested a visible jet growth on engagement, especially scripted takeoff. Production `LynxRadianceExhaust` keeps immediate nozzle glow, accepted materials, nominal lengths and renderers. W reaches its nominal 6.7-unit length in 240 ms; S reaches its nominal 3.8-unit length in 140 ms, using a finite smoothstep ramp in scaled game time. Cold start begins at .05 units; mode changes begin from the current nominal length (existing S upper cap retained). Cruise/release retains its existing short-tail contraction, and Hide clears ignition state for retry. The small existing flutter remains. No flight/resource, audio, weapon, shader, prefab or scene edits. Apply, compile and play; no installer needed. Verify takeoff, W/S taps and sustained holds, switching, exhaustion, landing and retry at 30/60/120 FPS. Full Unity runtime verification pending.

## ENGINE07 — powered exhaust return

2026-12-10 | Base `056b364`; user confirms M01PROD04/04A green and requests smooth exhaust contraction. Powered-to-cruise return now uses the same finite smoothstep duration as engagement (W 240 ms, S 140 ms), starting from the actual current nominal geometry, including interrupted ignition. Length, width, height, steering spread and nozzle glow size return to the accepted cruise targets; the previous instant 1.8-unit clamp is not applied during return. The shader interpolates radiance continuously between the original warm, cruise and maneuver endpoints. Only the two private cruise materials are updated during the return; four existing renderers/six existing materials, no new objects, per-frame allocations or mesh rebuild. Existing small flutter and immediate powered ignition color, direct W/S switches and immediate Hide for nonflight/disable are retained. Exhaustion also returns to cruise; flight speed, fuel, audio and all prefab/scene data remain unchanged. Apply and compile only; no installer. Verify W hold/release, quick repeated taps, fuel exhaustion, S release, takeoff/landing and retry; Unity shader compile and visual review pending. Next mission atom: M01PROD05 cliffs.
