# LYNX02 — player airframe geometry review

2026-12-09 | Nature composition ATLAS02 is accepted as a working baseline. Pause landscape polish and focus on the player airframe and combat feedback. The original PF02 is the control, not a retired asset.

## Install and review

Save the actual `Mission01_Landscape_Working` scene, leave Play Mode, apply the patch, compile, then invoke `Lynx02Study.LynxReviewAuthoring.Install()` (also under Air Combat > Authoring > Phase 01). The installer copies the saved local landscape scene to `Assets/Experiments/Lynx02/Lynx02_Review.unity` and saves a review-only switch on its player. Subsequent calls upgrade the existing review in place, retaining its scene GUID and original mesh bindings. An incomplete first install is explicitly rejected; inspect the Console before deleting only the incomplete review scene and reinstalling. The source mission, F terrain and existing production prefabs/materials are not edited. No Build Settings changes.

Enter Play Mode, W to take off. Use F6 = Original PF02, F7 = A Sabre, F8 = B Kite, F9 = C Panther, F10 = A2 Sabre, F11 = C2 Panther. All variants retain original materials to isolate geometry from the next livery pass. Compare in cruise, bank, takeoff and boost; look from normal gameplay camera first. No close-up-only detail budget. The review is intended for healthy-airframe comparison; the existing damage anchor can be stale if a model is changed after critical damage (restart the review). No changes to weapons, physics, hitboxes, engine tuning, health or gameplay. The shared mesh swap retains existing MeshFilter/Renderer instances and weapon/nozzle sockets. Existing mission effects are not being redesigned in this atom.

## Geometry

- A Sabre: narrow swept wings, distinct tailplanes, taller canted fins, sharp nose and comparatively slender fuselage. Rounder twin exhaust profile.
- B Kite: extended cranked-delta wing, smaller separate tailplanes, wider central fuselage, lower fins, wider exhaust profile.
- C Panther: broad shoulder/chine silhouette, forward-kinked outer wing, lower and more widely canted fins, broader tail and flatter nacelle sections.
- Common: faceted cross-section lofts, recessed intake and nozzle geometry, compact gun blisters, integrated tinted canopy, orange outer wing sections, original five PF02 material bindings. Original engine centers X ±1.30 / Y -0.16 / Z -6.23; AC sockets X ±1.35 / Y -0.12 / Z +2.30; nose +7.22. Overall span 9.50–9.56, length 13.475; height and silhouette vary modestly. 784/800/800 triangles respectively.
- Editable source: `Source/build_lynx.py`, standard Python 3, writes the five tracked `Models/*.json` files. Unity creates 25 flat-shaded persistent mesh assets under `Generated/` in filter-local coordinates. No Blender, runtime mesh generation, material instantiation or new renderer per frame. A selected model has the same five material/renderer slots as original.

Static checks: JSON regenerated deterministically; nonempty material slots, finite coordinates, triangle areas, dimensions and bilateral symmetry checked offline. Unity is unavailable in the patch authoring environment; compilation, binding, actual in-flight silhouettes, boost alignment and performance remain to be verified locally. On visual acceptance, promote only the chosen geometry via a separate production prefab pass; retain old geometry until validation. LIVERY01 then FLIGHTFX01. Remaining tasks: Watcher (Reaper) review, cannon feedback/pooling, world-space stylized airborne smoke based on WRECK02, chunked-ground crash contact and persistent wrecks. Return later to the sparse forest ridge near the reconnaissance targets.

## LYNX03 — A2 / C2 refinement

2026-12-09 | User prefers C for cool factor but considers it too thick in a bank; A has hero potential, B is a good serial fighter. Keep A/B/C for comparison. A2 introduces forward canards, a notched trailing edge and more strongly canted fins. C2 retains broad shoulders but reduces belly/dorsal depth, lowers the canopy and engine shoulders, thins the wing and fin profiles and lengthens the nose. Keep all five original materials and existing sockets; livery is deliberately deferred. Re-run Install in saved Edit Mode to update the existing review scene. No production changes. Compare F7/F10 and F9/F11 in identical flight conditions.

## LYNX04 — forward-swept airframe exploration

2026-12-09 | A2 and C2 did not deliver the desired hero silhouette. Explore forward sweep independently while preserving the original PF02 blue/orange materials. Three additional geometry candidates in the existing review:

| Model | Key | Geometry | Triangles | Span / length / height |
| --- | --- | --- | ---: | --- |
| D Fang | Shift+F7 | Slender conventional fuselage, strong forward sweep, canards and separate tailplanes | 840 | 10.60 / 13.735 / 2.19 |
| E Scythe | Shift+F8 | Swept inner wing, forward-swept outer wing, pronounced break, no canards | 800 | 10.96 / 13.655 / 2.03 |
| F Wraith | Shift+F9 | Wide blended low-profile body, forward-swept outer wing and short tail | 800 | 10.78 / 13.695 / 1.58 |

Re-run `Lynx02Study.LynxReviewAuthoring.Install()` in saved Edit Mode. F6–F11 retain their previous assignments. The new span is intentionally 11–15% greater than the original ~9.56 for silhouette readability. Length stays close to the stock envelope; existing engine/gun socket axes and nozzle/muzzle planes remain unchanged. No production prefab, camera, environment, livery, flight or gameplay changes. The source now builds eight tracked JSON choices (40 generated mesh assets); only the selected five renderers are active as before. Check banked turns, boost socket alignment and normal gameplay scale. Switch while healthy; pre-existing damage-anchor limitation remains. Offline triangle area, bilateral symmetry and dimensions verified; Unity compile/render remain local tests. Choose a winner before livery.

## LYNX05 — G Berkut / rounded forward sweep

2026-12-09 | D/E/F tested; Scythe is closest but no winner. User supplied a Su-47-like reference and requested rounded wings instead of sharp pointed silhouettes. G is a new independent choice with longer slender nose, distinct canards and tailplanes, broad moderately forward-swept main wings with multi-station rounded tips, canted fins and twin stock-aligned engines. Flat shading and the original five materials remain. Span 11.34, length 14.305, height 2.10; 984 triangles. Shift+F10 selects G; prior keys unchanged. Re-run Install in saved Edit Mode. No production changes. Offline mesh checks and comparison preview are not Unity visual validation. Livery after geometry selection.

## LYNX06 — independent anime-inspired architectures

2026-12-09 | G rejected. New source `Source/build_anime.py` uses only the existing low-level mesh primitives, with independently authored fuselage/wing architecture. H Mave is a single blended lifting body with short integrated exhausts; I Valkyrie has a narrow waist, forward-swept wings and canards; J Lucifer has splayed engine booms bending back to the original nozzle centers. All retain existing five material slots. Active review roster: F6 original, F7 H, F8 I, F9 J, F10 E Scythe, F11 C2 Panther; no Shift combinations. Previous models and mesh assets remain on disk. Run `Lynx02Study.LynxReviewAuthoring.Install()` again in saved Edit Mode. Production unchanged. Check actual silhouette, socket alignment, banking and boost in Unity.

## LYNX07 — brutal angular airframes

2026-12-09 | H/I/J reviewed; none accepted. User supplied angular stealth fighter references and explicitly rejected short, square, thick silhouettes. K Reaver, L Vandal and M Revenant are new long low shell designs with cut wing tips, canted fins, integrated twin recessed exhausts and a restrained canopy. Width/length ~0.68–0.71. The main body is a single continuous shell, not separate engine pods. Body depth ~1.2–1.34 units excluding canopy and fins. Source `Source/build_brutal.py` builds three tracked JSON files using primitive helpers. Stock materials and engine/muzzle coordinates retained; no livery changes. F6 original, F7 K, F8 L, F9 M, F10 H Mave, F11 C2 Panther. Previous geometry retained. Re-run `Lynx02Study.LynxReviewAuthoring.Install()` in saved Edit Mode. No production changes. Offline triangle/symmetry checks passed; Unity render, clipping/FX and actual gameplay silhouette still need local review.

| Model | Triangles | Span / length / height (including fins) |
| --- | ---: | --- |
| K Reaver | 720 | 9.82 / 14.53 / 2.37 |
| L Vandal | 720 | 10.64 / 15.03 / 2.28 |
| M Revenant | 752 | 10.20 / 14.61 / 2.02 |

## LYNX08 — individual aft silhouettes

2026-12-09 | K/L/M have potential but the common flat rear contour reads as a cut-off block in gameplay. Keep the nose, canopy, main wings, inlet, muzzle and nozzle coordinates, and original five materials. Three independent rear redesigns, with elongated rear control surfaces and shaped aft shell boundaries around the same recessed engine mouths. Previous JSON/mesh variants retained. F6 original, F7 K2, F8 L2, F9 M2, F10 K old, F11 L old, F12 M old. No modifier. Run Install in saved Edit Mode; review normal flight scale, bank and boost, especially whether elongated tailplanes clear the plume. No production or gameplay changes.

| Model | Aft geometry | Triangles | Span / length / height |
| --- | --- | ---: | --- |
| K2 Reaver | Deep center notch, elongated side rails and outward canted fins | 752 | 9.82 / 16.18 / 2.35 |
| L2 Vandal | Split engine outline, swept-back blade tailplanes | 752 | 10.64 / 16.42 / 2.18 |
| M2 Revenant | Central spear, clipped outer chine and angular side planes | 784 | 10.20 / 15.64 / 1.93 |

Source: `Source/build_tail.py` imports LYNX07 config and primitives. Five slots, symmetric finite vertices, nondegenerate triangles, forward triangles at Z >= -3 unchanged in offline checks. Length increases deliberately at the aft end; physical envelope and flight tuning are unchanged. Unity compile, real silhouette, lighting, plume clearance and performance are unverified locally. Choose geometry before livery/FX.

## LYNX09 — Vandal tailplane weight A/B

2026-12-09 | L2 and M2 have distinct promising characters (fast vs tough); K2 is not a priority. Both tails feel visually heavy. Refine Vandal independently, keeping M2 untouched. L3S shortens the aft outline by 0.80 units; L3L retains L2 length, with narrower swept tailplanes. Both reduce the gross projected tailplane area by about 30% (including overlap with the hull). Only the horizontal tailplane stations change; thickness rule, fins, fuselage, main wings, all five materials and stock sockets are unchanged. F6 original, F7 L3S, F8 L3L, F9 L2, F10 M2, F11 K2, F12 L old. Run Install in saved Edit Mode. Older candidates remain on disk. No production changes.

| Model | Triangles | Span / length / height | Gross tailplane area vs L2 |
| --- | ---: | --- | ---: |
| L3S Vandal | 752 | 10.64 / 15.62 / 2.18 | -29.9% |
| L3L Vandal | 752 | 10.64 / 16.42 / 2.18 | -30.5% |

Source: `Source/build_vandal.py` reuses LYNX08 build and changes only the tail stations. Offline checks on the delivered JSON verified the exact previous tailplate sequences, unchanged other material parts, symmetric vertex positions, finite coordinates, nondegenerate triangles and measured dimensions. Unity compilation, rendering and full generator execution remain unverified here. Compare at normal flight scale and during boost; select the Vandal direction before further L/M refinement or livery.

## LYNX10 — Vandal aft refinements with free nozzle positions

2026-12-09 | User prefers L3S and wants to refine the rear silhouette further. Fixed nozzle positions are no longer an art constraint. L4A uses pointed swept tailplanes, a narrowed aft shell and slightly closer aft nozzles; L4B blends the tailplanes toward the wing root and uses wider, more forward nozzles. Both keep L3S's 15.62 length, span, nose, main wing, canopy, fin geometry, material slots and all weapon sockets. M2 remains untouched. F6 original, F7 L4A, F8 L4B, F9 L3S, F10 M2, F11 L3L, F12 L2. All old models remain on disk.

| Model | Triangles | Span / length / height | Nozzle center (abs X / Y / Z) |
| --- | ---: | --- | --- |
| L4A Vandal | 752 | 10.64 / 15.62 / 2.18 | 1.18 / -0.16 / -6.482 |
| L4B Vandal | 752 | 10.64 / 15.62 / 2.18 | 1.48 / -0.16 / -6.122 |

`Source/build_vandal_l4.py` maps explicit aft vertices of the tracked L3S JSON, with no topology changes. Custom nozzle positions travel in each model JSON and are serialized into the review switch. Existing socket transforms move at model selection only; stock poses restore for historical models. Plume orientation/shape remains stock for this visual pass; check boost and maneuver flame alignment and clearance in Unity. No production prefab, flight tuning or VFX code changes. Offline generator, geometry checks and patch application to reconstructed source/context passed; Unity compilation and Play Mode are pending.

## LYNX11 — Vandal L5 exhaust definition

2026-12-09 | L4B preferred for its integrated silhouette; L4A has appealing visible nozzles. L5 retains L4B shell, fins, tailplanes, front geometry, materials and overall dimensions. Add two faceted nozzle collars extending 0.34 units aft, with a short dark end band and the original recessed liners moved to the new exit. Existing custom nozzle metadata moves the original sockets to X +/-1.48, Y -0.16, Z -6.462. 808 triangles; no extra material slots or runtime geometry. F6 original, F7 L5, F8 L4B, F9 L4A, F10 M2, F11 L3S, F12 L2. M2 and older models untouched. Re-run Install in saved Edit Mode. `Source/build_vandal_l5.py` regenerates only L5 from L4B. Offline geometry checks passed; Unity compile/render, plume clearance and W/S review pending. Next livery only after geometry approval.

## LYNX12 — Revenant M3 independent aft study

2026-12-09 | L5 is promising; retain it unchanged for later livery and compare the independent tough M branch. M3A shortens the central spear and tailplanes into a compact power block, with broader aft exhausts. M3B prioritizes the long centerline spear, shorter side planes and wider-set tucked nozzles. Both retain M2 front geometry, main wings, fins, five material slots and weapon sockets. Existing custom nozzle metadata moves the original engine sockets on selection. No production changes. F6 original, F7 M3A, F8 M3B, F9 M2, F10 L5, F11 L4B, F12 L3S. Re-run Install in saved Edit Mode.

| Model | Triangles | Span / length / height | Nozzle center (abs X / Y / Z) |
| --- | ---: | --- | --- |
| M3A Revenant | 784 | 10.20 / 14.952 / 1.93 | 1.34 / -0.16 / -6.572 |
| M3B Revenant | 784 | 10.20 / 15.86 / 1.93 | 1.43 / -0.14 / -6.102 |

Source: `Source/build_revenant_m3.py` regenerates both from the tracked M2 JSON with explicit aft vertex mapping, retaining topology and unchanged forward triangles. Offline generation, finite vertices, bilateral symmetry and triangle-area checks passed. Unity compile, lighting, flight and W/S plume clearance require local verification.

## LYNX13 — Revenant M4 / reinforced shoulders

2026-12-09 | User prefers M3B; M3A blunt rear rejected. M4 strengthens M3B shoulder chines by up to 9% at the central body stations, lifts local upper shoulder facets by at most 0.055 units, and adds short 0.28-unit exhaust collars with dark outlet bands. Preserve M3B central spear, tailplanes, fins, main wings, canopy, weapon sockets and five material slots. Dimensions 10.20 / 15.86 / 1.93 (span / length / height); 840 triangles. Custom nozzle positions X +/-1.43, Y -0.14, Z -6.382. F6 original, F7 M4, F8 M3B, F9 M2, F10 L5, F11 L4B, F12 M3A. Re-run Install in saved Edit Mode. Prior variants and production unchanged. `Source/build_revenant_m4.py` rebuilds from M3B JSON. Offline generation, symmetry, finite vertices, triangle area, preserved triangle winding and unchanged wing/glass/mark slots checked. Unity compile, normal flight readability and W/S plume clearance remain local review tasks.

## LIVERY01 — L5 Trident paint comparison

2026-12-09 | User selects L5 as the player Lynx geometry direction; M4 is retained for a future Dominion aircraft, not integrated. L5 may still receive shape corrections after paint review. Three blue/white/matte-gold compositions: A Spearhead (royal blue, tapered white spine and wing wedges), B Vanguard (sky blue, broad white and gold chevrons), C Falcon (white base, blue spear and engine panels). Each uses a single-color, three-piece D1-inspired mark on both wings. Exact same 808-triangle L5 geometry on all four displays. Source polygon layers in `Source/Livery01_Paint.json` use chassis-local X/Z; editor bakes shared planar UV meshes and three 512x512 sRGB mipmapped maps, no additional geometry or runtime paint. Dark and Glass remain stock; Hull/Wing/Mark share the relevant map.

Run `Lynx02Study.LynxLiveryAuthoring.Install()` in saved Edit Mode. Opens `Assets/_Project/Scenes/Sandboxes/LynxLiverySandbox.unity`, four side-by-side static displays and shared combat lighting/camera. Play: F6 close/game scale (80 ortho size), F7 rotate 45 degrees, F8 top/50-degree camera, F9 bank, F10 green/gray ground, R reset. Re-run only to rebake the generated review root; saved scene GUID preserved. No production asset, geometry, flight scene, pipeline or Build Settings changes. Green ground is a comparison surface, not the actual M01 landscape/grade. Final livery and D1 readability must be tested in actual flight. Offline projection checked against the exact tracked L5 JSON; Unity compilation, scene bake and actual rendering pending.

## LIVERY02 — dark navy Trident paint

2026-12-09 | LIVERY01 reviewed in Unity; white dominates and breaks the silhouette. Use dark navy #254878 as the base, deep navy #1C3558 for limited shaded panels, sky blue #5B9FD2 and matte gold #E8B747 only as accents. Three independent layouts on the unchanged L5: A Raptor (long swept shoulder/leading-edge panels, single gold bars), B Interceptor (broken wing chevrons, paired gold bars), C Sentinel (angular shoulder and outer wing panels, gold tips). Gold three-piece D1 on each wing; the existing canopy and nozzle materials are retained. The labels identify paint schemes, not unit names.

Run `Lynx02Study.LynxLiveryAuthoring.Install()` to compare the original plus the three new schemes in the same saved sandbox. `InstallFirstPass()` restores the first paint set for comparison. Prior source and textures are preserved; the shared UV mesh cache and generated scene root are reused. Source `Source/Livery02_Paint.json`; no production changes. Offline projection on L5 checked; Unity compile/bake, small-size readability, bank and real flight verification remain local tasks.

## LIVERY03 — directional Trident graphics

2026-12-09 | LIVERY02 reviewed in the saved sandbox; all three show potential, but paint must form one coherent gesture and reduce the rectangular center mass. Keep the navy/sky/gold palette and L5 geometry. A2 refines Raptor with slimmer dark spine, swept shoulder panels and restrained tip bars; A3 extends a broader continuous shoulder-to-engine ribbon; C2 simplifies Sentinel into connected side panels and outer wing shapes. Gold D1 enlarged 12% in all three, no gold tail accents. A Raptor stays at left as the direct baseline. The new schemes have distinct material and texture names; LIVERY01/02 are retained.

Run `Lynx02Study.LynxLiveryAuthoring.Install()` in saved Edit Mode, same sandbox and controls. `InstallFirstPass()` and `InstallSecondPass()` restore earlier comparisons. Exact tracked L5 mesh used for offline top projection; no production, geometry, controls or runtime changes. Unity compile/bake and gameplay-scale review remain local.

## ENGINE01 — accepted A2 paint in flight / engine feedback

2026-12-09 | User selects A2 Refined as the working Trident paint on L5. Use the exact existing RaptorA2 material and L5 UV assets. The new standalone `Lynx_Flight_Review.unity` is a copy of the saved `Lynx02_Review.unity`, with the model switch removed only in the copy. Five meshes retain their paint UVs when converted to the existing filter transforms. Weapon sockets and flight tuning are unchanged; engine sockets use the L5 JSON metadata. M4 remains a future Dominion candidate.

Run `Lynx02Study.LynxEngineReviewAuthoring.Install()` in saved Edit Mode after compilation. Play and take off normally. F6 compares old and new engine effects on the same painted model. ENGINE01 uses two socket-parented renderers and three fixed eight-sided plume meshes built once at startup: short blue cruise exhaust, hot amber W shock-cell silhouette, shorter divergent cyan S jets. Color/shape switches follow actual powered states; scale and yaw transition quickly. No particle systems, lights, trails, new shader or per-frame mesh generation. Stock effects remain available for takeoff/nonflight and A/B review. Audio, mission rules and production assets untouched. Verify real flight, boost exhaustion, W/S transitions, retry and death cleanup locally; visual quality and performance are not yet measured.

## ENGINE02 — richer W exhaust

2026-12-09 | ENGINE01 flight screenshot: W plume is slightly long and too pale. Refine W only: target length 7.38 instead of 8.2 (-10%), width .77 instead of .67 (+15%), height .50 instead of .44. Saturated orange radial envelope and narrow golden/hot core with distinct shock cells are combined into one startup mesh per style, reused by the same two renderers. Stable width and stronger length flutter. Cruise, S, stock takeoff, paint, geometry, sockets, audio and gameplay unchanged. F6 stock/polished, F7 ENGINE01/ENGINE02 W comparison; ENGINE02 defaults on. Exit Play Mode, apply and compile, then play the existing Lynx_Flight_Review scene; no rebake needed. Visual blend and performance still require Unity review.

## ENGINE03 — continuous W plume

2026-12-09 | ENGINE02 reviewed in flight: repeating luminous shock cells read as segmented retro arcade fire (Contra), not a fluid exhaust. ENGINE03 replaces W with a single uninterrupted tapered envelope, smooth axial heat gradient and a soft radial core in an experimental URP unlit shader. Small downstream-only vertex displacement gives continuous motion; base remains anchored, length 7.38, width .77, height .50 as ENGINE02, reduced global length flutter. 480 triangles for both plumes, two existing renderers; one shared material allocated at startup, no CPU mesh updates or extra particles/lights. F7 cycles ENGINE03 -> ENGINE02 -> ENGINE01 -> ENGINE03; F6 retains stock toggle. If shader unavailable, the smooth vertex-color mesh is used and HUD reports fallback. Shader lookup is for the Editor review, not production build integration. Cruise/S, flight model, paint, geometry, takeoff and audio unchanged. Compile and play existing flight review scene, no rebake. Verify shader compilation, color, motion, bank, transitions and GPU cost in Unity.

## ENGINE04 — nozzle-first W radiance

2026-12-09 | ENGINE03 reviewed in flight: solid orange taper reads as an attached sprite, not hot gas. ENGINE04 moves the brightest point to each nozzle: localized additive HDR white-hot core, warm halo and a separate translucent additive gas strip that fades smoothly along and across the exhaust. Nominal tail length 6.7 (previously 7.38); stable width, very small length pulse, low-amplitude downstream material motion. Two extra glow renderers only for ENGINE04 W; two existing exhaust renderers use a camera-oriented strip, 52 triangles total during ENGINE04 W, no CPU mesh rebuilds, particle systems or dynamic lights. Bloom optional; shader fallback to ENGINE03 if unavailable. F7 cycles 04/03/02/01; F6 stock/polished. Cruise/S, flight model, paint, geometry, takeoff and audio unchanged. Compile and play existing flight review scene, no rebake. Verify shader compile, nozzle glow placement under bank, actual W release/exhaustion, transitions, death/retry and GPU cost in Unity; offline source and patch checks only.

## TRACER01 — slim hot autocannon streak

2026-12-09 | ENGINE04 W visually accepted; preserve it. AC-01 currently looks like a thick energy bolt, with separate leading head and outer glow. TRACER01 keeps the exact 8-unit trail, 420 speed, range, damage, firing cadence, sockets, muzzle flashes, impact and audio. For the flight review player only, core width becomes .2312 (from .34), halo width .8967 (from 1.47), flat ends, hot head and low-alpha amber tail, mild deterministic brightness variation. Skip outer halo and radial head entirely: two LineRenderers per round instead of four; reuse existing shared materials and projectile update. Optional per-owner presentation marker created by LynxEngineReview; other aircraft and production scenes retain stock presentation. F8 toggles the style for newly emitted rounds, independent of F6/F7. Compile and play existing Lynx_Flight_Review; no rebake. Verify readability at game scale, actual player mount binding, impacts and performance in Unity.

## TRACER02 — radiant slim streak

2026-12-09 | TRACER01 accepted for width but lacks perceived energy. TRACER02 retains the .2312 core and 8-unit trail, adds +50% core shader intensity (3.9 -> 5.85), +60% halo intensity (2.8 -> 4.48), +20% halo width (.8967 -> 1.07604), near-white leading core and warm amber halo with a restrained tail. No radial head or outer halo; two existing lines. Per-renderer intensity via one lazily reused MaterialPropertyBlock per emitter; no shared asset mutation or per-frame updates beyond existing projectile drawing. F8 cycles TRACER02 -> TRACER01 -> stock -> TRACER02 for newly fired rounds only. Review player defaults to TRACER02; other owners and legacy emitters retain their presentation. No changes to ENGINE04, cruise/S, sound, muzzle flash, impacts or physical rounds. Compile and play existing flight review, no rebake. Verify actual brightness, motion readability and GPU cost in Unity.

## TRACER03 — hot leading radiance

2026-12-09 | TRACER02 flight review: width is good, but the luminous streak lacks punch. Keep its .2312 core, 8-unit trail, and intensities. TRACER03 changes only the halo: per-renderer opt-in _HotTip on the existing additive shader, smooth red-orange accent near the front (onset at 70% of tail-to-front UV, peaks at 86-93%), modest local expansion and soft leading fade. Halo raster width 1.452654; the tail shader support remains the TRACER02 width of 1.07604. No separate leading sprite, no extra renderers, no per-frame material updates. F8 cycles 03/02/01/stock for new rounds; review player defaults to 03. Other owners, ENGINE04, cruise/S, muzzle flash, impacts, audio and gameplay unchanged. Compile and play existing flight review, no rebake. Verify shader compilation and warm accent readability against bright terrain in Unity; visual and GPU performance not measured.

## MUZZLE01 — source-first muzzle flash and gas

2026-12-09 | TRACER03 accepted good enough; ENGINE04 W remains accepted. User wants a visual shot impulse before a later audio pass. MUZZLE01 replaces the stock sphere/long flare on the flight review player only with a 65 ms white-hot directional flash and warm additive halo at the authored barrel socket, plus a subtle 160 ms expanding translucent gas puff drifting in world space. A fixed pool of four quads (two flashes/two gas slots), one material and one reused property block per opted-in emitter, allocated once at first use; no per-round VFX objects, lights or particles for the new muzzle effect. F9 switches muzzle style for newly fired rounds independently of F8 tracer selection; F6/F7 unchanged. Missing review shader falls back to stock. No changes to tracer geometry/material settings, ballistics, hit FX, audio, flight, other owners or production scenes. Compile and play existing Lynx_Flight_Review; no rebake. Verify shader, visibility at gameplay scale and 30/60 FPS, W/S, retry/death, fallback and GPU cost in Unity. Next: cruise/S engine visuals; audio and hit FX later.

## ENGINE05 — cold cruise and maneuver radiance

2026-12-09 | MUZZLE01 accepted good enough (gas subtle); retain L5/A2, ENGINE04 W and TRACER03. ENGINE05 reuses the same radiance strip, nozzle glow and four renderers for cold cruise and S. Cruise: modest blue-white nozzle, 1.35-unit soft tail, .43 width, 1.05 glow scale. S: stronger white-cyan nozzle, 3.8-unit broader .83 tail, 1.65 glow scale, existing 40-degree divergence. W retains warm shader path, scales and tuning. Four cold material profiles created once and released with the review; no extra meshes, lights, particles or renderers. F10/F11 compare new cruise/S independently against ENGINE01 (F6 still toggles full stock, F7 W, F8 tracer, F9 muzzle). Missing radiance shader falls back to existing meshes. Compile and play existing flight review; no rebake. Verify shader, visibility, W/S switching, boost exhaustion, retry and GPU cost in Unity; no production/flight/audio changes. Audio and impacts later.

## LYNXPROD01 — accepted production promotion

2026-12-09 | Cruise/S accepted. L5/A2, ENGINE04/05, TRACER03 and MUZZLE01 are frozen for the first external playtest. `AirCombat.LynxProductionAuthoring.Install()` promotes exact reviewed meshes/paint and binds production shader references and fixed presentation on the shared player prefab. The accepted nozzle/muzzle shaders now live under `_Project/Shaders/` with their original GUIDs; the experimental fluid shader and comparisons are retained. Historical PF02 is copied before promotion, M4 and alternative models are not deleted. Saved missions are not regenerated. Existing flight review remains a comparison tool, not a production dependency; older model study restores original flat materials in Editor Play Mode. Do not rebake historical studies from the new production baseline. See [production notes](../../../Docs/LYNX_PRODUCTION.md) for verification and remaining tests.
