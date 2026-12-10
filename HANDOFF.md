# Air Combat / Trident Elite — current handoff

2026-12-08 | Unity 6000.6.10f1 / URP, master. Patch/script + docs, local compile/Play Mode, commit green. Preserve saved scenes and GUIDs. User considers M01–M05 a prototype Good Enough first act. The next production target is a polished external playtest build; M06–M10 and new gameplay concepts are parked.

## RESUME HERE — WALL05 / continuous crest and plateau

2026-12-10 | User accepts WALL04 joins and radar fix. Compile and invoke `AirCombat.Wall05Authoring.Install()` from one clean saved Edit Mode scene. New `Wall05PlateauSandbox.unity` trims only upper geometry, then builds one continuous faceted crown following the actual upper section with broad relief and small shoulder transitions. Preserve WALL04 lower wall, individual obstacle bodies, source assets and M01. Re-bake Y78 radar in editor. Review crest joins and plateau from flight and overhead; actual Unity and visual verification pending. [WALL05](Docs/WALL05.md).

## Previous checkpoint — WALL04RF / radar bake fallback

2026-12-10 | User accepts seam visual improvement, reports stalls; WALL04R bake failed before saving. Compile and invoke `AirCombat.Wall04RadarAuthoring.Bake()` in clean saved Edit Mode. Existing exact union first; if rejected, editor-only 2-unit sampled radar silhouette with merged fill and exterior-only edges. Approximate cache is HUD-only; warning and collision remain per-rock. Check actual saved scene, startup mode and profiler. No art or campaign edits. [WALL04](Docs/WALL04.md).

## Previous checkpoint — WALL04R / baked radar union

2026-12-10 | User accepts WALL04 seam infill but notices slowdown. Compile and invoke `AirCombat.Wall04RadarAuthoring.Bake()` in clean saved Edit Mode; updates only the saved WALL04 sandbox, preserves scene GUID and all geometry. Reuses the existing exact Y78 TerrainSectionUnion editor bake and registers the serialized scene-local section once at Start. Changed source identities/transforms or altitude fall back to per-rock radar; re-bake after edits. Flight/projectile collision unchanged. Compare profiler marker `AirCombat.TerrainRadar.Draw`, `Canvas.BuildBatch` and frame timings before/after; actual bottleneck and speedup not yet measured. [WALL04](Docs/WALL04.md).

## Previous checkpoint — WALL04 / local front joins

2026-12-10 | User accepts WALL03A fine top lip. Compile and invoke `AirCombat.Wall04Authoring.Install()` in clean saved Edit Mode. New `Wall04SeamSandbox.unity`: sample actual adjacent front-row mesh profiles and bake local closed faceted seam infill, leaving a shallow groove, tapered upper termination, and retaining all 25 source meshes/positions. New bridges have matching obstacle components; skips and actual coverage logged. No plateau/mission changes. Review geometry, radar and contact locally before the next pass. [WALL04](Docs/WALL04.md).

## Previous checkpoint — WALL03A / fine top lip

2026-12-10 | User rejects WALL03 oversized upper cuts; reduce nominal setbacks to 20%. Compile and invoke `AirCombat.Wall03AAuthoring.Install()` in clean saved Edit Mode. New `Wall03AFineLipSandbox.unity` is rebuilt directly from WALL02B; 2.6–5 units before variation/retry fractions, scaled inset thresholds and jitter, same topology guards. Keep previous versions, lower ribs, seams, plateau and M01 unchanged. Review in flight before moving on. Local Unity checks pending. [WALL03](Docs/WALL03.md).

## Previous checkpoint — WALL03 / top lip

2026-12-10 | User confirms WALL02B is slightly better; retain lower ribs. Compile and invoke `AirCombat.Wall03Authoring.Install()` from one saved clean Edit Mode scene. New `Wall03TopLipSandbox.unity` uses the actual upper convex wall/shoulder edges on the nine front chunks, varied supporting-plane cuts and guarded closed caps; unchanged chunks keep WALL02B mesh references, changed ones have new assets. No seam, general plateau, new prop, or mission work. Compare matched flight views; local Unity compile, topology and visual checks pending. [WALL03](Docs/WALL03.md).

## Previous checkpoint — WALL02B / individual cliff ribs

2026-12-10 | User confirms the WALL02A triangle repairs but sees no useful change to the sharp vertical side ridges. Compile and invoke `AirCombat.Wall02BAuthoring.Install()` from saved Edit Mode; new `Wall02BEdgeBevelSandbox.unity` copies the repaired WALL02A scene and bakes independent per-chunk bevels using actual convex side-edge adjacency and supporting planes. One flat facet, modest width variation; skip unsafe cuts with explicit coverage counts, no second pocket repair, no upper shoulder/plateau/joins or mission changes. Compare same flight angle before proceeding. Unity execution and visual approval pending. [WALL02B](Docs/WALL02B.md).

## Previous checkpoint — WALL02 / local pocket cleanup and plan corners

2026-12-10 | User accepts the raw WALL01 direction but rejects ugly triangular recesses and sharp corners. Keep original CL06 and WALL01 read-only. Compile and invoke `AirCombat.Wall02Authoring.Install()` in clean saved Edit Mode. New `Wall02SculptSandbox.unity` uses 25 unique mesh assets, conservative isolated inward triangle-fan repair, two planar cuts per outer XZ corner, closed caps; no smoothing, top shoulder, plateau/joins or new passage yet. The two marked spots were not attached to the request; exact defect match is a local visual check. Original flight setup and individual obstacle components retained; verify actual radar/contact after changes. [WALL02](Docs/WALL02.md).

## Previous checkpoint — WALL01 / existing M01 cliff kit assembly

2026-12-10 | User resets the canyon work to one horizontal rectangular massif from the actual M01 CL06 prefab kit. Compile and invoke `AirCombat.Wall01Authoring.Install()` in clean saved Edit Mode. New `Wall01ChunkMassifSandbox.unity`: 25 original CL06 prefab instances, front/rear rows and provisional plateau fill, root rotates in Edit Mode, starts eastbound on the south face at Y78, normal Lynx controls/R. No new models or changes to shared CL06/M01. Raw assembly only; stop for user review before chamfering vertical edges, upper shoulder, plateau and joins. Unity execution/flight/profile pending. [WALL01](Docs/WALL01.md).

## Previous checkpoint — ROCK_CLEAN01 / existing canyon wall language

2026-12-10 | User rejects the latest Codex canyon art and stops expanding the mountain study collection. Retire the explicitly rejected review packages; keep CANYON01, existing campaign cliffs, the ROCK03A flight template, and useful ROCK05/05C/06 comparisons. Explicitly named local CANYON01B outputs were included in cleanup. Next task: improve joins between our existing cliff sections, selective planar chamfers on sharp edges, modest secondary forms; no new canyon generator, no campaign integration until approved. See [cleanup](Docs/ROCK_CLEAN01.md). Previous checkpoints are history, not reinstall instructions.

## Previous checkpoint — CANYON01B / visual variants

2026-12-10 | Saved `Assets/_Project/Scenes/Sandboxes/Canyon01BVisualVariants.unity`. Play 0 original, 1 monolith/broken, 2 steep/stepped, 3 needles/broad, R retry. Switching restarts from the same entrance and updates both active radar/collision bodies. B is the preferred art candidate for its sloping ledges and strongest changes of form in the arcade camera. Unity compile, matched captures after the correction pass, Y0/Y78 radar fills, four full automated flights and eight deliberate contacts with HUD warning/retry verified. Open the saved scene. Use `AirCombat.Canyon01BAuthoring.BakeMeshes()` only for edited profiles. [CANYON01B](Docs/CANYON01B.md).

## Previous pass — ROCK05C / keep the hero peak

2026-12-10 | User flew B and prefers ORIGINAL hero peak. C locks 116 original central triangles including snow, adjusts exterior support and grass contact only. Run `bash Tools/Blender/ROCK05C/run.sh --render`, wait for import/compile, invoke `AirCombat.Rock05CHybridAuthoring.Install()` in clean saved Edit Mode. New sandbox: 1 x0.3, 2 x0.5 default, 3 x1, B original/C, R retry. Same flight/palette/camera; original and B preserved. Offline topology and locked face checks pass; local Blender/Unity review pending. No collision or M01 changes. [ROCK05C](Docs/ROCK05C.md).

## Previous pass — ROCK05B / connected massif comparison

2026-12-10 | User flew ROCK05 locally and reviewed full, x0.5 and x0.3 scales; smaller compositions are promising. Preserve the double summit and hierarchy, refine flanks/foothills and compare matched scales. Run `bash Tools/Blender/ROCK05B/run.sh --render`, wait for import and compile, invoke `AirCombat.Rock05BMassifAuthoring.Install()` in clean saved Edit Mode. New sandbox only; Play 1 x0.3, 2 x0.5 (default), 3 x1, B original/refined, R restart. Same lighting, palette, flight and camera; no contact. Original scene/assets untouched; Blender/Unity local review pending. [ROCK05B](Docs/ROCK05B.md).

## Previous pass — ROCK05 / Blender reference clone

2026-12-10 | After ROCK03/ROCK04 (Codex) the user requests one close recreation of the supplied alpine low-poly reference, not another modular ridge kit. Run `bash Tools/Blender/ROCK05/run.sh --render` to create the editable Blender file and FBX locally; wait for Unity import/compile, invoke `AirCombat.Rock05ReferenceAuthoring.Install()` in a clean saved Edit Mode scene. Separate flight sandbox reuses Lynx/camera/HUD at Y78; visual-only, no collision, no campaign changes. Snow retained from the reference; back side and scale are provisional. Blender and Unity execution not yet verified by patch author; evaluate actual local render/flight before another pass. [ROCK05](Docs/ROCK05.md). ROCK04 remains an independent [Codex study](Docs/ROCK04.md).

## Previous pass — ROCK03A / closed canyon flight sandbox

2026-12-10 | User confirms forest and ENGINE07 green; ROCK01/01B isolated props rejected, ROCK02A/B continuous ridge direction preferred. New user sketch: tilted closed loop, mountain walls on both sides. Compile and run `AirCombat.RockCanyonLoopAuthoring.Install()` in saved Edit Mode; Play with actual Lynx at Y78 and normal controls, optional G guide, R retry. Existing ROCK02B lighting/palette; two new watertight ridges, shared terrain sweeps and radar, no enemies or forced race. First test course readability and width; no Unity execution or performance measurement asserted. See [ROCK03A](Docs/ROCK03A.md). M01 unchanged; PROD05 cliff integration after selecting geometry.

## Previous pass — M01PROD04 / interactive F forest

2026-12-10 | User confirms PROD03 green and pushed. Compile and run `AirCombat.Mission01ForestAuthoring.Install()` in saved Edit Mode. Bake a read-only tree/face/cell index from the already installed F nature chunks; validate exact 76-face pine and 48-face broadleaf sequences, preserve all original assets and placements. GroundImpactRouter now feeds M01 forest events into bounded CRASH02 policy: core stumps, up to 4/2 nearby burning trees (global cap 6), persistent charred stems, no fire spread. Only affected chunks clone/reindex; original materials/meshes restored on R. M01PROD04A corrects the interpretation: restore/retain Y78, shift all three original patrol centres south by Z -120, no aim/hitbox/player altitude changes. Corrected installer repairs an already installed forest without rebaking; custom positions are refused. Burned-out tree silhouettes use two shared new meshes; burning crown is scorched but not shrunk. No per-healthy-tree objects or new colliders. Unity bake/flight/visual/CPU-GPU/teardown checks pending. Building destruction and closed-cliff contact still deferred. Next PROD05 cliffs after forest green. [M01 production](Docs/M01_PRODUCTION.md).

## Previous pass — M01PROD03 / production Watcher destruction

2026-12-10 | User confirms PROD02 green and pushed. Compile and run `AirCombat.Mission01WatcherDestructionAuthoring.Install()` in saved Edit Mode. The shared RE01 combat prefab references the accepted I1 breakup set and AC01 skin impact profile; the existing M01 recon encounter owns one HIT03 service, one Lo-Fi damage/crash pool and the shared F terrain query/router. Reuses sandbox-approved behavior without sandbox controller, comparison HUD or debug drop. Three Watchers retain their HP/patrol/objective timing; R resets target state and all shared FX. F slope seating and exposed-rock response enabled; forest/building damage and actual closed-cliff wreck contact still deferred. Unity compile/install/flight/retry/teardown/profile pending. Next PROD04 interactive vegetation. [M01 production](Docs/M01_PRODUCTION.md).

## Previous pass — M01PROD02 / authoritative F surface

2026-12-10 | User confirms M01PROD01 looks good. Compile and run `AirCombat.Mission01GroundSurfaceAuthoring.Install()` in saved Edit Mode. Bake one binary, scene-owned F triangle/cell index (32-unit cells) and bind the existing M01 ground root. Height/face normal/rock flag, exact point sweeps, no runtime mesh reads/index build or new colliders. M01 `GroundSurface`/legacy terrain helpers prefer this index; other scenes unchanged. Preserve existing closed-cliff/radar/map contract and normal Y78 flight. Installer validates sampled source planes, full-map grid coverage and vertical sweeps before saving; optional `Probe(x,z)`. Old Watcher still has legacy fall until M01PROD03; closed cliff wreck contact/interactive forests deferred. Unity compile/install/flight/profile pending. Next: production Watcher destruction and mission-owned services. [M01 production](Docs/M01_PRODUCTION.md).

## Previous pass — M01PROD01 / production landscape

2026-12-10 | User moves production work directly into original M01. M01PROD01 installer: compile and run `AirCombat.Mission01LandscapePromotion.Install()` in saved Edit Mode. Transfers saved F ground, baked nature/stone placements and approved scene-local lighting into the existing M01 scene, preserves GUID, gameplay, legacy hidden TerrainData, cliffs and tactical map. Removes only old Phase01 visual ground. F mesh banks are shared read-only; do not rebake from workbench. User confirms local visual/flight review looks good. Next M01PROD02 authoritative multi-chunk surface, then production Watcher destruction, interactive trees/props, cliffs and full regression/profile. [M01 production](Docs/M01_PRODUCTION.md).

## Previous pass — TERRAIN01 / slope-aware crashes

2026-12-10 | DESTRUCT01 F9 and actual bomb verified locally; aircraft-on-building still unconfirmed. TERRAIN01 uses one shared explicit GroundSurface height cache for reviewed Watcher body/section contact and compact remains. Signed support clearance, averaged normal/tangent alignment, per-fragment slope seating; bounded downhill slide above 45 degrees (.65s, 11 units/s). Install `AirCombat.WatcherCrashTerrainAuthoring.Install()` after compile in saved Edit Mode; four hills at X=-210/-70/70/210, Z=430 (15/30/50-degree central ramps and faceted rock). F10 consumes a live Watcher for controlled real body fall, Shift+F10 left-wing loss, R restores; HUD shows XZ, height, slope. F9/bomb projection follows terrain, prop roof contact remains bomb-only. Existing production scenes and flight/FX budgets unchanged. Approximate contacts on sharp ridges; actual M01 closed rock/cliff integration, Unity play/render/profile pending. [Destruction review](Docs/WATCHER_DESTRUCTION.md).

## Previous pass — DESTRUCT01 / shared building response

2026-12-10 | User accepts CRASH03. DESTRUCT01 adds three render-only PG02 buildings and PG07-style static ruin variants via `AirCombat.WatcherGroundPropAuthoring.Install()` after compile, saved Edit Mode. XZ (0,-190), (42,-100), (12,35). Full body crash/F9 and real RMB BOMB01 (9.6 radius, 5s reload) publish the same GroundImpactEvent to the dry-land prop response; light section does not demolish a house. Optional bomb review contact/marker uses intact PG07 box, not mesh/physics colliders; bomb FX at actual hit, prop response projected XZ; no production change without opt-in. Ruin swaps once, small local burst and two shared ground fire sites for 20s, then persistent rubble; R restores buildings and resets bomb/pools. No propagation, per-hit building allocation, mission objectives or aircraft roof contact. Unity compile/install/flight/profile pending; next terrain/ground contact and production integration after acceptance. [Destruction review](Docs/WATCHER_DESTRUCTION.md).

## Previous pass — CRASH03 / rock and water contact

2026-12-10 | User accepts CRASH02B. CRASH03 adds optional flat test patches to the existing range via `AirCombat.WatcherCrashSurfaceAuthoring.Install()` (saved Edit Mode). Rock uses CRASH01 wreck/fire plus bounded ballistic stone chips; water uses pale low-poly spray and two expanding segmented foam bands (shore-limited), suppresses ground wreck, fragments, fire and legacy ground burst. Same projected contact XZ for body/section and F9 preview; shared router keeps forest events on dry ground, F8 still airborne only, R clears all particles. New pools only when surface review installed; no production/terrain physics or water shader changes. Rock center (145,-110), water (155,220). Unity compile/install/flight/profile pending; DESTRUCT01 building/prop review next. [Destruction review](Docs/WATCHER_DESTRUCTION.md).

## Previous pass — CRASH02B / charred trees

2026-12-10 | User likes forest response but rejects burned-out trees disappearing into stumps. Preserve original trunk height and replace leafy crown with a connected charcoal upper stem and three branches; core-impact stumps unchanged. Recompile and rerun `AirCombat.WatcherCrashForestAuthoring.Install()` in saved Edit Mode to upgrade the existing yard in place. R restores intact trees; F9, caps, timing, radii, FX and missions unchanged. Unity compile/install/visual/profile pending. Next CRASH03 rock/water and DESTRUCT01 building/prop review. [Destruction review](Docs/WATCHER_DESTRUCTION.md).

## Previous pass — CRASH02 / forest surface response

2026-12-10 | Agreed direction: reusable ground impact/environment response, bounded destruction (no fire spread, no physical wreck colliders, no mission logic changes). Current master already contains CRASH01 compact wrecks, corrected tail dive and ground-fire/teardown fixes. CRASH02 adds sandbox-only `GroundImpactEvent` / `IGroundImpactResponse` for body/section contact and a forest consumer. Run `AirCombat.WatcherCrashForestAuthoring.Install()` after compile, saved Edit Mode, existing breakup-enabled range. West woodland reuses TreeCrown/Bark/Foliage; body impact core/outer 7/15 units, detached 3/8; core becomes short charred stumps, up to 4/2 nearby trees burn 8–11.2s then become taller stumps, global cap 6, no spread. Shared ground FX pools, indexed XZ queries only on impact, active fire list only per frame. F9 preview at player ground position; R restores forest and clears particles. Existing flight/wreck geometry/production unchanged. Unity install/play/render/profile pending. Next CRASH03 rock/water and DESTRUCT01 building/prop review. [Destruction review](Docs/WATCHER_DESTRUCTION.md).

## Previous pass — CRASH01 / ground fire variation and teardown fix

2026-12-10 | User accepts CRASH01 ground scale and appearance; requests varied fire count/placement and reports MissingReferenceException on Play Mode exit. Per body impact choose 1–3 separated points on retained wreck roof triangles, not fixed sockets; no fire on lost sections. Guard all ground-wreck and breakup reset/disposal accesses against destroyed Unity objects. Keep geometry, air effects, pools and crash timing unchanged. Recompile and Play, no installer. Verify repeated kills/R and exiting Play Mode (healthy, falling, landed). Unity/profile pending; terrain/production integration remains next after acceptance. [Destruction review](Docs/WATCHER_DESTRUCTION.md).

## Previous pass — CRASH01 / compact ground wreckage and tail dive

2026-12-10 | User likes breakup, rejects end-over-end tail tumble and full-size ground pieces. Installed range: tail loss dives along velocity and rolls 28–112 deg/s with yaw wobble; wing/intact dynamics retained. Flat-ground contact uses retained extremity samples; section impacts break into 3–4 compact angular fragments; body becomes custom collapsed ~11.3-unit shell with shortened wings/tail according to lost section, 5 scattered fragments and 2 sustained ground fire sites. Separate shared opaque CRASH01 fireball/smoke/flame pools; F8 only toggles live/airborne damage, R resets all. No production edits or re-bake. Compile and Play; optional `AirCombat.WatcherCrashScaleAuthoring.Install()` adds render-only native tank/house and illustrative 7/9/11-unit trees in the range. Unity compile, installation, scale/readability, terrain and performance verification pending. Next polish after review. [Destruction review](Docs/WATCHER_DESTRUCTION.md).

## Previous pass — DEATH02 / accelerating fall and grounded sections

2026-12-10 | User likes DEATH01; wants continuous roll/tumble, acceleration and detached parts remaining on ground. Installed range: integrate gravity/planar acceleration, curved rolling wing-loss fall, continuous tail pitch, smooth intact dive; preserve critical fire ownership. Detached parts settle on flat ground with three small static scraps, stop emitting airborne fire, R clears all. Existing body ground burst/cutoff and production legacy unchanged. Recompile and Play, no installer/rebake. Unity compile/flight/profile pending; next CRASH01 then WRECK01. [Destruction review](Docs/WATCHER_DESTRUCTION.md).

## Previous pass — DEATH01 / BREAKUP01 airborne destruction

2026-12-10 | User accepts DAMAGE02 Good Enough. Compile and run `AirCombat.WatcherBreakupAuthoring.Install()` in saved Edit Mode on existing all-I1 range. Bakes shared mesh partitions, sandbox-only binding; fatal hit selects left/right outer wing, V-tail fins or intact fall. Retain the critical fire source on its actual owning section, including detached parts; old automatic tail flame and delayed air bursts removed in installed mode. Wing-loss roll toward lost side, tail-loss steep dive, bounded ballistic detached part, temporary hide near flat ground. R restores meshes and effects; F8 only toggles Lo-Fi trails; production and ground burst unchanged. Unity compile/install/flight/profile pending; next CRASH01 then WRECK01. [Destruction review](Docs/WATCHER_DESTRUCTION.md).

## Previous pass — DAMAGE02 / threshold cloud and surface regions

2026-12-10 | User prefers one persistent plume over DAMAGE01's two sources. DAMAGE02: 60% HP crossing emits one short orange/amber flash + five gray puffs; 30% starts one persistent severe smoke/fire source with existing critical recipe. Fixed sockets replaced by authored RE01 top-skin triangles and nearest XZ projection with interpolated Y; one stored point follows model banking. Shared extra 48-particle burst pool, no gameplay/mission/prefab changes; F8 Lo-Fi/legacy, F6/F7 unchanged, R reset. Compile and Play existing range; local visual/Unity/profile pending, next DEATH01. [Destruction review](Docs/WATCHER_DESTRUCTION.md).

## Previous pass — DAMAGE01 / localized live smoke and fire

2026-12-10 | User accepts HIT03 2–3 chips and requests localized Lo-Fi damage. Existing HIT01 range only: 6/10 HP selects nearest RE01 dorsal/wing socket to threshold hit; 3/10 HP selects critical fire socket, same socket merges, distinct adds second smoke source. Shared opaque world-space mesh pools (256 smoke / 128 fire), WRECK palette, rearward flames, no physics or lights. F8 live Lo-Fi/legacy, F6/F7 impacts unchanged, R resets sites/pools. Compile and Play, no installer or mission/prefab edits. Legacy fall/crash unchanged. Local flight review: reduce live Lo-Fi smoke puff size by 25% at both stages; fire and all other settings unchanged. Follow-up: another 10% smoke size reduction (0.675 original), spawn 1.2 units farther aft and at -0.6 world-Y relative to socket instead of +0.35; drift, flame and other parameters unchanged. Local lower/aft review rejected the gap. Restore smoke birth at socket, reduce newborn size multiplier from 0.75 to 0.25 with delayed growth and same peak, reduce rise to 0.3–1 units/s, retain moderate first site if a distinct critical fire site appears. Keep base scale 0.675, lifetimes and flame. Recompile and re-check source continuity and silhouette; profile pending; next DEATH01 after acceptance. [Destruction review](Docs/WATCHER_DESTRUCTION.md).

## Previous pass — HIT03 / spatial fragment suppression

2026-12-10 | User likes individual HIT02 chips but concentrated AC-01 bursts create confetti. HIT03 defaults on in existing range: F7 HIT03/HIT01/HIT02, F6 profile/legacy, R reset. Local review: spatial suppression much better; tune HIT03 only to 2–3 pieces per allowed hit (HIT02 still 4–6 for comparison). Keep other chip parameters and every hit's flash/sparks/damage; gate chip bursts by same ImpactSurface/profile within 3 local units and 0.45s of the last emitted burst. Fixed 16-site history per surface, shared across Watcher colliders, reset on F6/F7/R. HUD chip bursts/suppressed counts. Compile and Play existing range, no installer, scene, production or gameplay edits. Recompile and re-check density; profile pending; next DAMAGE01. [Destruction review](Docs/WATCHER_DESTRUCTION.md).

## Previous pass — HIT02 / readable metal chips

2026-12-10 | User likes HIT01 in flight and requests visible falling gray/black pieces. HIT02 defaults on in the existing range: F6 profile/legacy impact, F7 HIT02/HIT01 chips, R reset. Same three world-space particle pools; new irregular plate/sliver meshes, 4–6 pieces, ~0.65–1.30 units, 0.8–1.4s, gravity x2.5, late shrink, 192 fragment cap. Inherit 70% of target motion plus outward ejection corrected in target frame. No gameplay, production prefab, shader or scene changes. Compile and Play existing range, no installer. Unity visual/runtime/profile pending; next DAMAGE01. [Destruction review](Docs/WATCHER_DESTRUCTION.md).

## Previous pass — WATCHERPROD01 / accepted I1

2026-12-10 | User accepts I1 over I2: original gray, outer 0.8-unit ivory caps, no logos/burgundy. Compile and run `AirCombat.WatcherProductionAuthoring.Install()` in saved Edit Mode. Copies exact I1 assets to Production, updates shared combat prefab and existing HIT01 three targets in place; original art and comparisons preserved, no mission YAML or gameplay edits. M01 has three prefab instances with no visual overrides. Unity install and M01 regression pending; next HIT01 F6 impact review, then DAMAGE01. [Destruction review](Docs/WATCHER_DESTRUCTION.md).

## Previous pass — WATCHER05 / ivory wing tips

2026-12-10 | G1 unmarked stock gray wins local flight review; burgundy bands rejected. Try ivory `#D9CEB4` only at outer wing tips. Compile and run `AirCombat.WatcherGrayRangeAuthoring.InstallIvory()` in saved Edit Mode. Existing HIT01 target 01 I1 narrow caps (0.8 units each), 02 I0 unmarked G1, 03 I2 wider caps (1.65 units each). Only marked Upper slots use new paint assets; stock gray body and neutralized Gold preserved. No production, impact or gameplay edits. If ivory reads toy-like, choose I0. Local compile/visual review pending; HIT01 impact acceptance then DAMAGE01. [Destruction review](Docs/WATCHER_DESTRUCTION.md).

## Previous pass — WATCHER04 / original gray comparison

2026-12-10 | R1 rejected at gameplay scale as toy-like. `AirCombat.WatcherGrayRangeAuthoring.Install()` refreshes the existing HIT01 sandbox in place: target 01 G2 thin burgundy wing bars, 02 G1 unmarked stock gray, 03 G3 wider bars. Original Hull/Upper gray colors, Gold neutralized to Upper, no red nose or logo. `UseG2()` applies G2 to all three. No production, impact or gameplay edits. Local compile/visual review pending; HIT01 impact acceptance then DAMAGE01. [Destruction review](Docs/WATCHER_DESTRUCTION.md).

## Previous pass — HIT01 / Watcher destruction range

2026-12-10 | User selects R1 on original Watcher. HIT01 adds a real Lynx/AC-01 versus three R1 RE01 flat-ground flight sandbox and opt-in AircraftSkin impact profile with bounded mesh-particle pools. Compile and run `AirCombat.WatcherDestructionAuthoring.Install()` in saved Edit Mode; F6 new/legacy impact, R reset. No production repaint, target logic, mission edits or terrain-hit changes. Existing damage smoke/fall/crash remain legacy. HIT01 compile fix replaces the obsolete int scene-handle registry with typed SceneHandle keys (CS0619). Compile succeeded; installer fix explicitly selects AC01_Autocannon rather than requiring only one autocannon (AC02_Continuous also exists). Recompile and install; visuals and performance pending; next DAMAGE01. [Destruction review](Docs/WATCHER_DESTRUCTION.md).

## Previous pass — WATCHER03 / red nose Recon paint

2026-12-10 | User prefers P1 light gray but requests no logos, burgundy nose and wider P3-style wing bars; P2/P3 rejected. WATCHER03 replaces P1–P3 display slots with R1 thick bands, R2 thin bands and R3 spine/tip bars on identical original RE01. Compile and run `AirCombat.WatcherPaintAuthoring.Install()`; existing WatcherPaintSandbox refreshed in place, W0/scene GUID/UV meshes/controls retained. Historical P paint assets remain unused by the comparison. No production or mission changes. Select livery after local visual review; [Watcher paint](Docs/WATCHER_PAINT02.md).

## Previous pass — WATCHER02 / original RE01 livery review

2026-12-10 | User prefers W0 and accepts original Watcher geometry without refinement. WATCHER02 compares W0 reference with P1 light gray/ burgundy tips, P2 warm gray/ burgundy bands, P3 gray/ dorsal burgundy panel, each with exact A3 ivory mark. Compile and run `AirCombat.WatcherPaintAuthoring.Install()`; opens separate WatcherPaintSandbox, F6/F7/F8/R unchanged. UV-only mesh copies, persistent paint maps, no production or mission changes. Choose paint after local compile and visual review; [Watcher paint](Docs/WATCHER_PAINT02.md).

## Previous pass — WATCHER01 / Dominion A3 and RE01 shape review

2026-12-10 | User selects A3 Upright Bull as the working Dominion emblem; exact SVG saved in Docs, burgundy/black/ivory retained as working palette. WATCHER01 compares original RE01 with three new closed low-poly silhouettes on the existing stock material family, using the original rotor and nominal span. Compile and run `AirCombat.WatcherShapeAuthoring.Install()` in saved Edit Mode; F6/F7/F8/R compare shapes. No production repaint, combat prefab, missions or gameplay changes. Unity visual review pending; select shape before practical gray/burgundy paint and emblem. [Watcher review](Docs/WATCHER_SHAPE01.md) / [Faction identity](Docs/FACTION_VISUAL_IDENTITY.md).

## Faction identity — Trident locked / Dominion exploration

2026-12-10 | User accepts ENGINE06 in local play. Trident visual identity fixed to the accepted A2 recipe: navy, blue, gold and the exact D1 insignia. [Faction visual identity](Docs/FACTION_VISUAL_IDENTITY.md) and [D1 vector](Docs/Trident_D1.svg). Dominion palette/logo candidates are proposals only; no repaint. Next gameplay-facing work recommended: terrain interaction on F, then crash feedback, then M01 environment composition. Full campaign regression/build/profile remain pending.

## Previous checkpoint — ENGINE06 / finite ignition growth

2026-12-10 | User confirms LYNXPROD01 works. ENGINE06 removes full-length first-frame jets: W ramps to 6.7 in 240 ms, S to 3.8 in 140 ms; immediate nozzle glow, current-length retargeting and existing cruise contraction. Applies to production flight and scripted takeoff through AfterburnerVfx. No prefab/scene/shader or gameplay changes. Compile and play existing missions, no installer. Verify W/S transitions, takeoff and retry; full regression/build/profile pending. [Production notes](Docs/LYNX_PRODUCTION.md).

## Previous pass — LYNXPROD01 / accepted Lynx production promotion

2026-12-09 | User accepted L5/A2, ENGINE04 W, ENGINE05 cruise/S, TRACER03 and MUZZLE01. Apply LYNXPROD01, compile, run `AirCombat.LynxProductionAuthoring.Install()` in saved Edit Mode. The installer promotes production visual assets and updates existing PF02 / PlayerLynx_Combat prefabs, preserving socket/component identity and leaving saved missions untouched. Direct shader references replace review-only lookups; production has no comparison HUD/hotkeys. Original PF02 and rejected models (including M4 for Dominion) retained in study archive. All M01–M05 YAMLs reference the shared player prefab with no art/nozzle overrides. M05 unpacked static Lynx exhibit is not migrated in this pass. Run mission playtests and build/profile before calling production green. [Production notes](Docs/LYNX_PRODUCTION.md).

## Previous pass — ENGINE05 / cold cruise and maneuver radiance

2026-12-09 | MUZZLE01 accepted; subtle gas is fine. ENGINE05 applies nozzle-first radiance to cruise (short, restrained blue) and S (stronger, wider, divergent white-cyan). ENGINE04 W, TRACER03 and MUZZLE01 retained. F10/F11 compare new cruise/S with ENGINE01; F6–F9 unchanged. Same four renderers and existing meshes, four startup material profiles, no new lights/particles. Compile and play existing flight review, no rebake. Unity shader, visuals and GPU cost pending; flight and production untouched. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — MUZZLE01 / source-first shot impulse

2026-12-09 | TRACER03 accepted good enough; preserve ENGINE04 W. MUZZLE01 adds a short white-hot socket flash and soft warm halo, plus a subtle world-space gas puff. Review player only; four pooled quads, one shared runtime material per emitter, no extra per-shot allocations for muzzle effects. F9 compares new/stock flashes independently of F8 tracers; F6/F7 unchanged. Compile and play existing flight review, no rebake. Unity shader, motion and profile checks pending. Gameplay, sound and impact unchanged. Next cruise/S; dedicated sound pass later. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — TRACER03 / hot leading radiance

2026-12-09 | TRACER02 is still too sterile. TRACER03 keeps the thin white core and length, adds localized red-orange light and soft expansion at the front via an opt-in halo shader parameter, no separate head or new renderer. F8 cycles 03/02/01/stock; F6/F7 unchanged. Compile and play existing flight review, no rebake. ENGINE04, gameplay, audio and hit FX unchanged. Unity shader, render and profile checks pending. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — TRACER02 / radiant slim autocannon streak

2026-12-09 | TRACER01 width accepted; raise perceived energy without returning the bolt silhouette. TRACER02 retains length/core width, increases additive core intensity 50%, halo intensity 60% and halo width 20%, near-white leading core and amber fade. Two lines, no radial head or outer glow, per-renderer property overrides only. F8 cycles 02/01/stock for new rounds; F6/F7 unchanged. Compile and play existing flight review; no rebake. ENGINE04, gameplay, audio and hit FX unchanged. Unity render and profile checks pending. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — TRACER01 / slim autocannon streak

2026-12-09 | ENGINE04 W accepted. Refine AC-01 tracer on the review player only: narrow hot core, soft amber fade, no leading disc or outer halo, two lines instead of four. Keep physical and audio parameters, muzzle flash and hit FX. F8 switches new rounds between TRACER01 and stock; F6/F7 retain engine comparison. Compile and play the existing flight review scene; no rebake. Unity visual/readability and performance verification pending. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — ENGINE04 / nozzle-first W radiance

2026-12-09 | ENGINE03 judged too solid/sprite-like. ENGINE04 prioritizes white-hot nozzle cores and warm additive halos, with shorter soft transparent gas tails (6.7 units) and internal motion. Four renderers only during ENGINE04 W; no real lights or particles. F7 cycles 04/03/02/01; F6 stock/polished. Compile and play existing `Assets/Experiments/Lynx02/Lynx_Flight_Review.unity`; no rebake. Cruise/S and gameplay unchanged. Review shader/render, glow visibility and GPU cost locally. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — ENGINE03 / continuous W exhaust

2026-12-09 | ENGINE02 screenshot rejected for segmented Contra-style fire. ENGINE03 uses a smooth envelope and continuous hot core, soft edges, downstream GPU deformation, same nominal dimensions as ENGINE02. F7 cycles 03/02/01; F6 stock/polished. Compile and play existing `Assets/Experiments/Lynx02/Lynx_Flight_Review.unity`; no rebake. Cruise/S and gameplay unchanged. Experimental shader is Editor review only with smooth vertex-color fallback; Unity shader/render and profiling unverified. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — ENGINE02 / richer W exhaust

2026-12-09 | ENGINE01 reviewed in flight: painted L5/A2 works; W is a little long and washed out. ENGINE02 refines W only (7.38 length, .77 width, saturated orange envelope and narrow hot shock-cell core, two existing renderers). F6 stock/polished; F7 ENGINE01/ENGINE02 W. Compile and play existing `Assets/Experiments/Lynx02/Lynx_Flight_Review.unity`; no scene rebake. Cruise/S and gameplay unchanged. Unity render and profile checks pending. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — ENGINE01 / painted L5 flight review

2026-12-09 | A2 Refined selected on L5; M4 reserved for Dominion. `Lynx02Study.LynxEngineReviewAuthoring.Install()` copies the saved model review into `Assets/Experiments/Lynx02/Lynx_Flight_Review.unity`, reuses the accepted A2 paint and L5 UVs with correct filter transforms and sockets. Play after saved Edit Mode compile; F6 compares legacy and new cruise/W/S engine effects in actual flight. Three fixed plume meshes, two renderers, stock takeoff path, no new flight tuning or production edits. Validate compile, actual flight, charge depletion, retry, crash, plume readability and performance locally. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — LIVERY03 / directional Trident graphics

2026-12-09 | LIVERY02 sandbox review: retain navy/sky/gold, unify graphic gestures and reduce the visual bulk of L5's center. LIVERY03 compares old A Raptor with A2 refined, A3 aggressive and C2 Sentinel. D1 enlarged 12%, gold tail accents removed, new paint assets only. Compile and run `Lynx02Study.LynxLiveryAuthoring.Install()` in saved Edit Mode. `InstallFirstPass()` / `InstallSecondPass()` restore the old sets. F6 scale, F7 rotate, F8 top, F9 bank, F10 ground, R reset. L5 geometry unchanged, M4 retained for Dominion. Offline projection checked; Unity review pending. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — LIVERY02 / dark navy Trident paint

2026-12-09 | LIVERY01 white-heavy schemes rejected after sandbox review. Dark navy dominant, sky blue and gold as limited graphic accents, gold D1. LIVERY02 compares original L5, A Raptor, B Interceptor and C Sentinel in the same livery sandbox; geometry remains identical. Compile and run `Lynx02Study.LynxLiveryAuthoring.Install()` in saved Edit Mode. `InstallFirstPass()` restores LIVERY01 without replacing its source or paint textures. F6 scale, F7 rotate, F8 top, F9 bank, F10 ground, R reset. L5 is the player geometry candidate; M4 reserved for Dominion. Offline projection checked; local Unity bake and visual review pending. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — LIVERY01 / Lynx paint comparison

2026-12-09 | User selects L5 as player Lynx and retains M4 for a future Dominion fighter. Blue/white/matte-gold Trident identity, D1 three-piece emblem; use Harrier-style baked paint maps, not added geometry. LIVERY01 presents original L5, A Spearhead, B Vanguard and C Falcon side by side in `Scenes/Sandboxes/LynxLiverySandbox.unity`. Compile and run `Lynx02Study.LynxLiveryAuthoring.Install()` in saved Edit Mode. Play F6 scale, F7 rotate, F8 top, F9 bank, F10 ground, R reset. Choose paint composition and revisit shape if necessary; no production changes. Offline projection checked, Unity compile/bake/visual review pending. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — LYNX13 / Revenant M4 reinforced shoulders

2026-12-09 | M3B preferred; M3A blunt rear rejected. M4 retains M3B central spear and outline, broadens the midbody shoulder chines, and adds short defined exhaust collars with matching socket metadata. L5 remains untouched for later livery. F6 original, F7 M4, F8 M3B, F9 M2, F10 L5, F11 L4B, F12 M3A. Compile and run `Lynx02Study.LynxReviewAuthoring.Install()` in saved Edit Mode. Offline geometry checks passed; Unity flight, boost and maneuver flame review pending. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — LYNX12 / Revenant M3 independent study

2026-12-09 | L5 looks promising in flight; retain for eventual livery. User requests independent M branch exploration with free nozzle positions. M3A compact power block, shortened tailplanes and broader aft nozzles; M3B long center spear, smaller lateral tailplanes and wider-set tucked nozzles. M2 forward geometry and weapon sockets retained. F6 original, F7 M3A, F8 M3B, F9 M2, F10 L5, F11 L4B, F12 L3S. Compile and run `Lynx02Study.LynxReviewAuthoring.Install()` in saved Edit Mode. Existing candidates and production unchanged. Offline checks passed; Unity visual and W/S clearance review pending. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — LYNX11 / Vandal L5 exhaust definition

2026-12-09 | User prefers L4B slightly over L4A; wants L4B silhouette with stronger nozzle definition. L5 adds short 0.34-unit faceted exhaust collars to L4B, matching existing custom nozzle socket metadata. Existing outer airframe and M2 untouched. F6 original, F7 L5, F8 L4B, F9 L4A, F10 M2, F11 L3S, F12 L2. Compile and run `Lynx02Study.LynxReviewAuthoring.Install()` in saved Edit Mode. Review actual flight, boost and maneuver flame clearance; livery with D1 after geometry choice. Offline checks passed, Unity pending. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — LYNX10 / Vandal aft refinements

2026-12-09 | L3S preferred; user releases nozzle layout constraint. L4A swept pointed tail and closer aft nozzles; L4B more integrated tail and wider forward nozzles. Both retain L3S overall dimensions and front geometry; M2 untouched. F6 original, F7 L4A, F8 L4B, F9 L3S, F10 M2, F11 L3L, F12 L2. Review switch restores stock nozzle positions for old variants and moves existing socket transforms for new variants. Compile and run `Lynx02Study.LynxReviewAuthoring.Install()` in saved Edit Mode. D1 emblem remains preferred for later livery. Offline checks passed; Unity flight, bank, boost and maneuver flame clearance pending. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — LYNX09 / lighter Vandal tails

2026-12-09 | LYNX08 flight review: L2 fast, M2 tough, both promising but tailplanes feel heavy. Keep branches independent; Vandal first. L3S reduces length by 0.80 units; L3L keeps L2 length. Both reduce gross horizontal tailplane area ~30%, with all other geometry and sockets unchanged. F6 original, F7 L3S, F8 L3L, F9 L2, F10 M2, F11 K2, F12 L old. Compile and run `Lynx02Study.LynxReviewAuthoring.Install()` in saved Edit Mode. Codex character study reviewed and not selected; retain its independent package. D1 monochrome trident is the preferred emblem direction for a later livery pass. Offline JSON checks passed; Unity review pending. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — LYNX08 / individual aft silhouettes

2026-12-09 | K/L/M have potential but user rejects the blunt common rear silhouette. LYNX08 retains forward geometry, stock materials and nozzle/muzzle coordinates, and adds K2 split-tail rails, L2 swept blade tailplanes and M2 central spear with angular side planes. F6 original, F7 K2, F8 L2, F9 M2, F10 K old, F11 L old, F12 M old. Recompile and run `Lynx02Study.LynxReviewAuthoring.Install()` in saved Edit Mode. Source `build_tail.py`, three new tracked JSON models; existing variants and production unchanged. Offline geometry checks passed; Unity flight, bank, boost/socket and damage checks pending. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — LYNX07 / brutal angular silhouettes

2026-12-09 | H/I/J not accepted. User wants elongated low-profile brutal fighters, not square or chunky Kestrel-like forms. K Reaver / L Vandal / M Revenant use unified faceted shells, recessed exhausts, clipped wings and canted tails. Existing palette and sockets retained. F6 original, F7 K, F8 L, F9 M, F10 H Mave, F11 C2 Panther. Recompile and run `Lynx02Study.LynxReviewAuthoring.Install()` in saved Edit Mode. Older models retained; no production changes. Offline geometry checked, Unity flight review pending. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — LYNX06 / anime-inspired silhouettes

2026-12-09 | G Berkut rejected. Explore independent H Mave, I Valkyrie, J Lucifer; no livery changes. F6 original, F7 H, F8 I, F9 J, F10 E Scythe, F11 C2 Panther. No modifier keys. Previous candidates retained on disk. Re-run `Lynx02Study.LynxReviewAuthoring.Install()` in saved Edit Mode. Production unchanged; Unity review pending. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — LYNX05 / rounded forward sweep

2026-12-09 | D/E/F reviewed, Scythe closest but no accepted silhouette. User requests a Berkut-like aircraft with rounded wings. LYNX05 adds G Berkut: elongated nose, moderate forward sweep, rounded outer panels, distinct canards and tailplanes; same five stock materials and sockets. Shift+F10 selects G; previous keys unchanged. Compile and re-run `Lynx02Study.LynxReviewAuthoring.Install()` in saved Edit Mode. Production assets untouched. Offline geometry checked; Unity review pending. Livery follows geometry choice. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — LYNX04 / forward-swept airframe exploration

2026-12-09 | A2/C2 reviewed but not accepted as hero geometry. Codex independent five-model exploration deferred until usage reset; user requests our own forward-swept candidates first. LYNX04 adds D Fang (classic forward sweep with canards), E Scythe (cranked wing with forward-swept outer panel), F Wraith (low blended airframe). Re-run `Lynx02Study.LynxReviewAuthoring.Install()` after compile in saved Edit Mode; Shift+F7/F8/F9 select D/E/F. Existing F6–F11 choices unchanged. Same five original materials and weapon/nozzle sockets; intentionally wider span, no gameplay changes. Offline geometry validated; Unity compile/render pending. Livery after silhouette selection. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — LYNX03 / A2 and C2 silhouette refinement

2026-12-09 | LYNX02 tested successfully in flight. User prefers C cool factor but finds it too thick in turns; A has main-character potential; B is a good serial fighter. LYNX03 keeps old choices and adds A2 (canards, notched wing, canted fins) and C2 (slimmer body, nacelles, canopy and wing profile, longer nose). Same materials and sockets. Run `Lynx02Study.LynxReviewAuthoring.Install()` again after compilation in saved Edit Mode; upgrades existing review in place. F10 A2, F11 C2; F6–F9 unchanged. Select geometry before livery and flight FX. Production assets unchanged; Unity verification pending. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — LYNX02 / player model review

2026-12-09 | ATLAS02 composition accepted as working nature baseline; pause environment polish. User requests Lynx geometry, livery, flight effects, Watcher/Reaper review, AC-01 shot/impact feedback, stylized airborne smoke/fire, terrain-correct crashes and persistent wrecks. LYNX02 adds three geometry choices A Sabre / B Kite / C Panther using the original five PF02 materials and six existing chassis sockets. Compile then run `Lynx02Study.LynxReviewAuthoring.Install()` from saved Edit Mode; it copies the local working F into `Assets/Experiments/Lynx02/Lynx02_Review.unity`. F6 original / F7 A / F8 B / F9 C in Play Mode. No production prefab/scene or tuning edits. Choose silhouette before livery/flight FX; existing damage anchors are not designed for mid-damage visual swapping. Unity compile/render unverified. Sparse forest ridge near recon targets deferred. WatcherTarget currently descends to fixed groundY; later crash pass must use actual baked ground. [Review notes](Assets/Experiments/Lynx02/README.md).

## Previous pass — M01 COMPOSITION02 / atlas corrections

2026-12-09 | Full ATLAS01 succeeded (736 frames / 79 sheets). User approves targeted composition pass, not universal seam filling. COMPOSITION02 revises C2, D2, D3, D4, E2, E3, E4 and B4/NW nature only; four paired forest seam windows, broader east saddle woodland, lowland fringe and a modest B4 extension. Preserve B5/SW, terrain, stones, lighting, gameplay and all other cells. Compile in saved Edit Mode, explicitly `SectorNatureAuthoring.BakeNature("C2")` etc. for all eight cells (CoverageAuthoring skips existing roots), then `SectorOverlay.FrameAll()` and `LandscapeAtlasAuthoring.CaptureAll()`. Compare matched frame IDs, review actual continuity/clearance and profile. [Pass notes](Assets/Experiments/M01LandscapeWorking/COMPOSITION02.md). Unity unverified here.

## Previous pass — M01 ATLAS01 / full-map visual survey

2026-12-09 | COVERAGE01 accepted for review; user reports sector borders are visible from overhead but not obvious during flight. Do not blindly fix seams yet. ATLAS01 adds a local editor-only capture tool using saved gameplay camera projection, URP settings and fixed flight altitude; full 5200x5200 survey with >=20% projected overlap, overhead overview, indexed contact sheets and CSV. Open saved working F in Edit Mode; run `M01GeographyStudy02.LandscapeAtlasAuthoring.Test()` and compare representative shots with gameplay before `CaptureAll()`. `Status()` / `Stop()` available. Output `Library/M01Atlas01/` (outside Assets). No terrain, decoration or gameplay changes. Unity compile/render unverified here. Review captured frame IDs/coordinates, then targeted seam/polish and profiling. [Atlas notes](Assets/Experiments/M01LandscapeWorking/ATLAS01.md).

## Previous pass — M01 COVERAGE01 / full-map decoration

2026-12-09 | User accepts B3/B4/B5, delegates all remaining cells, then overview review, explicit seam pass and indexed gameplay-camera atlas. COVERAGE01 adds 33 individually authored nature and rare-stone plans; preserve the accepted cells, terrain, cliffs and lighting. Run `M01GeographyStudy02.CoverageAuthoring.BakeCell("A1")` etc. or `BakeRow(1)` through `BakeRow(6)` in saved Edit Mode with the working scene open. Completed roots are skipped on retry, optional stone pockets without safe sites are omitted, empty/no-site cells are logged for review, unexpected errors stop the batch. Local report: `Library/M01Coverage01/`; `PrintReport()` summarizes it. FrameAll after bake. Review seams and actual flight coverage before building automated screenshot atlas; no atlas tool or performance verification in this patch. [Coverage notes](Assets/Experiments/M01LandscapeWorking/COVERAGE01.md).

## Previous pass — M01 DECORATION_GRID01 / B3 population

2026-12-09 | User accepts NW as baseline and requests a complete sector grid, then populate all relevant areas with forest/rare stone groups before Codex captures an indexed gameplay-camera atlas. New independent 6×6 decoration grid A1–F6, legacy aliases B4=NW, B5=SW, C4=NE, C5=SE. No relief rebake or migration of existing roots/GUIDs. Frame all with `M01GeographyStudy02.SectorOverlay.FrameAll()`; B3 first new cell via `M01GeographyStudy02.SectorNatureAuthoring.BakeNature("B3")` and `BakeStones("B3")`. Labels reflect actual nonempty baked roots, not approval. Verify compilation and actual placement; keep deliberate meadows, do not populate rock-only or irrelevant off-playable cells blindly. [Grid and pass notes](Assets/Experiments/M01LandscapeWorking/DECORATION_GRID01.md).

## Previous pass — M01 F NW NATURE01 / sector population

2026-12-09 | SW FOREST01 accepted in flight. Generalize nature and StoneKit placement to existing sector IDs, retain SW wrappers and assets. NW has three distinct authored woodland belts, five copses and two sparse stone pockets; keep the central meadow open. Run `M01GeographyStudy02.SectorNatureAuthoring.BakeNW()` then `M01GeographyStudy02.SectorNatureAuthoring.BakeNWStones()` in saved Edit Mode. No terrain rebake, no SW changes, no runtime generators. Review NW in flight; actual bake and profiling pending. [Pass notes](Assets/Experiments/M01LandscapeWorking/NW_NATURE01.md).

## Previous pass — M01 F COLOR02 / SW FOREST01

2026-12-09 | User reports large dark green patches in flight and asks for varied, winding forest silhouettes instead of round clumps. COLOR02 reduces Locked 008 contrast toward 006 by 60% in a single F-owned material; no terrain rebuild or Locked edits. FOREST01 adds optional variable-width, variable-density spline woodland belts with clearings, replaces eight SW grove lobes with three authored belts and preserves seven other groves. Existing STONES02 compositions are protected from new tree roots, no new rock props. Compile, run `M01GeographyStudy02.LandscapeColor02.Apply()` then `M01GeographyStudy02.SectorNatureAuthoring.BakeSW()` in saved Edit Mode. Verify both dark patches and SW forest shapes in flight; actual bake/profiling pending. Then generalize authoring to the playable area in additional sectors, preserving meadow space. [Pass notes](Assets/Experiments/M01LandscapeWorking/SW_FOREST01.md).

## Previous pass — M01 SW STONES02 / readable small pockets

2026-12-09 | Flight review accepted the dense and woodland groups; isolated meadow stones read poorly at gameplay altitude. Replace zone 02's three tiny specimens with small multi-stone StoneCluster, MeadowRubble and CliffScree groups, slightly closer together. No additional zones or assets. Retain the other two zone definitions and existing seating safeguards. Run the existing `M01GeographyStudy02.SectorNatureAuthoring.BakeSWStones()` in saved Edit Mode; no recompilation or terrain/nature rebake required for this data-only pass. Review actual placement and readability in flight. [Pass notes](Assets/Experiments/M01LandscapeWorking/SW_STONES01.md).

## Previous pass — M01 SW STONES01 / natural pockets

2026-12-09 | User accepted STONEKIT02 in flight. Place three deliberately separated SW stone pockets using the approved kit: dense west-foot composition, sparse open meadow, small mossy woodland edge. Edit `Assets/Experiments/M01LandscapeWorking/Drafts/F/SW_Stones.json`; compile and run `M01GeographyStudy02.SectorNatureAuthoring.BakeSWStones()` in saved Edit Mode. The command modifies only a dedicated prefab hierarchy in working F, validates terrain and protection masks, and logs actual counts/centers. No terrain or nature rebake, no other sectors. Review in flight; actual seating, placement and Unity compilation pending. [Pass notes](Assets/Experiments/M01LandscapeWorking/SW_STONES01.md).

## Previous pass — M01 STONEKIT02 / variety pack

2026-12-09 | User flight-reviewed the first four stone kit samples and accepted the direction. Expand the kit to 12 reusable compositions (48 stones, 1,188 source triangles) with small chips, buried crowns, split blocks, meadow rubble, mossy banks, a larger boulder family and cliff-foot fan. The original four meshes and palette are unchanged. Compile then run `M01GeographyStudy02.SectorNatureAuthoring.BuildStoneKitReview()` in saved Edit Mode; review `Assets/Experiments/M01StoneKit/StoneKit_Review.unity`. No terrain or nature rebake, no working F integration. [Kit notes](Assets/Experiments/M01LandscapeWorking/STONE_KIT.md). Visual acceptance and Unity compilation/bake pending.

## Previous pass — M01 SW meadow restore / stone kit

2026-12-09 | User rejected exposed summit experiments (EROSION01–03, Bedrock A–C, RockHill A–B): terrain and woodland are already good enough, complex rock/grass mountain integration is deferred. MEADOW01 removes SW's authored cut and outcrops, keeps old rocks invisible, and retains F height/palette and NATURE02 grove design. Apply and compile; run `M01GeographyStudy02.GeographyAuthoring.BakeSector("F","SW")` then `M01GeographyStudy02.SectorNatureAuthoring.BakeSW()`. Check restored working scene before reviewing props. The optional `M01GeographyStudy02.SectorNatureAuthoring.BuildStoneKitReview()` builds four small reusable stone composition prefabs and places them on verified flatter meadow sites in a separate review copy. No new gameplay collision or runtime generation. [Stone kit notes](Assets/Experiments/M01LandscapeWorking/STONE_KIT.md). Keep rejected studies for now; no integration without visual approval. Unity tests pending.

## Previous pass — M01 RockHill B / structural ridge

2026-12-09 | User flight-reviewed A: standalone mesh direction accepted, but large abstract facets and patchwork palette rejected. B is a separate Blender mesh study under `Assets/Experiments/M01RockHillStudyB/`: hand-authored cross sections, connected ledges and rock faces, quieter warm palette, flatter irregular meadow apron, 512 triangles and Y35 peak. Compile then run `M01RockHillStudyB.RockHillAuthoring.Install()` in saved Edit Mode. Compare `RockHill_B_Review.unity` against A from gameplay camera. Preserve A, F, Locked and production scenes. No vegetation or added gameplay geometry. [B notes](Assets/Experiments/M01RockHillStudyB/README.md). Local Blender export/Unity check pending.

## Previous pass — M01 RockHill A / standalone Blender mesh

2026-12-09 | User and ChatGPT prefer C relative to A/B but reject all three Bedrock variants as a final style: rock looks laid on top. Try a standalone Blender hill, one contiguous grass/stone mesh on flat ground. `Assets/Experiments/M01RockHillStudy/` contains the editable blend, FBX, authoring tool and source cage. Run `M01RockHillStudy.RockHillAuthoring.Install()` after compilation in saved Edit Mode. The separate visual review scene hides F ground/nature and uses a flat meadow at Y0; hill at X=-936 Z=-625, 150 triangles, Y-2..35. Preserve F, Locked and all production missions. Review silhouette, crest, grass contact and lighting from normal flight camera. Blender export runs locally; Unity import/visual checks pending. [RockHill A notes](Assets/Experiments/M01RockHillStudy/README.md).

## Previous pass — M01 western ridge bedrock review

2026-12-09 | Three playable study scenes are ready under `Assets/Experiments/M01BedrockStudy/{A,B,C}/`. A is a contour-sculpted hill, B uses inclined strata, and C uses a jointed dome. Start with the [matched flight comparison](Docs/M01_BEDROCK/Comparison.png), then inspect the [oblique views and measurements](Docs/M01_BEDROCK_STUDY.md#saved-study). Each scene has private baked banks, materials and an editable shape plan. [Bake and review commands](Assets/Experiments/M01BedrockStudy/README.md).

The final bakes compiled, reopened, and passed six directional ridge crossings at Y78. Scene/reference audits and terrain/vegetation contact checks passed. The original F workbench still contains EROSION03. The working package, Locked art reference, production missions and project settings match the starting commit. The user selects an approach before any integration. Standalone performance remains unmeasured.

## Previous pass — M01 Landscape Working / CLEANUP01

2026-12-09 | User rejected EROSION03's integrated pale rock stripe. F remains the global working landscape; SW NATURE02 vegetation and compressed height range -12..36 are retained. The saved F scene is relocated (not regenerated) to `Assets/_Project/Scenes/Polish/Mission01_Landscape_Working.unity`; authoring and baked F data live in `Assets/Experiments/M01LandscapeWorking/`. Retired A–E, captures and superseded pass notes are recoverable in Git history. Existing F-only CLI namespace/entry points remain; D/E bake entry points retired. The scene still contains EROSION03 as the rejected comparison checkpoint, not an approved mountain style. No production M01/Locked changes.

CLEANUP01 handed the western SW ridge to the isolated bedrock study above. The working F authoring paths and sector workflow are documented in the [working notes](Assets/Experiments/M01LandscapeWorking/README.md).

## Previous pass — M01-TERRAIN01–03

2026-12-09 | Start M01 with baked visual mesh terrain, not another Unity Terrain visual experiment. First atom replaces only the flat visible core/surround with chunked approved meadow geometry and hides legacy ENV01/02/03 desert decor, preserving ground data, cliff geometry, combat and map. Install via `AirCombat.Phase01MeshGroundAuthoring.Install()` after compile; flight review pending. Next mountains, relief, vegetation, roads, frontier base and mission polish. Performance is an explicit gate: editor-baked static assets, no runtime global geometry work, real player profiling including handover/map/flight and lower-spec validation. [M01-TERRAIN01](Docs/M01_TERRAIN01.md).

## Previous production decision — M01 / Codex asset outsourcing

2026-12-09 | User reviewed the Frontier Airbase and Rural Infrastructure scenes. Frontier composition rejected; rural scene is an asset showcase, not a production layout. Preserve both reviews and assess individual prefabs. Next active task: M01, compact functioning friendly frontier airbase and green/white landscape. Compose the base and mission ourselves, preserving existing gameplay. Do not integrate the Frontier layout as-is. The Locked airfield is the approved static visual reference; RADAR01 and WRECK03 are visually accepted. In-flight validation and mission integration remain pending. [Asset inventory](Docs/PHASE01_FRONTIER.md).

**Default production split (OUTSOURCE01):** user + ChatGPT own art direction, location composition, visual hierarchy, mission staging and final approval. Codex is an asset-production subcontractor: bounded batches (typically 5–10 related models), variants, reusable prefabs, simple ambient loops, compact asset review scenes and targeted fixes. Identify missing assets while composing the actual missions; use the approved locked airfield as the style reference and preserve the existing assets and gameplay. Do not delegate open-ended level composition by default. User-reported cost of the Frontier + Rural experiment: 4% weekly and 25% five-hour allowance; asset-only briefs may be cheaper, not yet measured. See [production workflow](Docs/PHASE01_POLISH.md#codex-asset-production-workflow).

## Previous pass — Frontier Airbase review

2026-12-09 | Saved the Frontier Airbase and Rural Infrastructure review scenes. Frontier includes a 240 × 24 strip, three static Kestrels, RADAR01 and animated flag, windsock, fans and vehicle beacons. Rural includes a working farm, roadside hamlet and regional service yard, with two rotating wind assets. The decorative Dominion kit is available as individual prefabs and a small field site. The user reviewed both scenes; retain their individual assets for review, not their layouts. [Asset inventory, validation and screenshots](Docs/PHASE01_FRONTIER.md).

## Previous pass — WRECK03

VISUAL_LOCK01 is visually green; approved VISUAL14/1 Daylight Clear is unchanged. RADAR01 accepted by the user after visual review from two antenna angles, no further model pass requested. WRECK01 adds a localized destroyed Interceptor 02 in the locked airfield: original geometry with torn wing, local burn/cavity, fragments and apron scorch; reusable opaque polygon flame/smoke prefab. Original parked instance is retained inactive. WRECK01 installed and visually reviewed; both prefer clearer damage/scorch and broader smoke. User requests faster flames and wind drift. WRECK02 refines the existing assets in place via `Phase01WreckAuthoring.Refine()`; 30% faster flame animation, broader smoke with 2.5x horizontal wind, enlarged scorch and stronger wing separation. WRECK02 installed and reviewed; user requests a final surface-only pass because brown scorch reads as soil on concrete. WRECK03 replaces only the existing scorch mesh and its three materials via `Phase01WreckAuthoring.RefineConcreteImpact()`: neutral gray soot, graphite epicenter, seven radiating cracks with four branches, eight small concrete chips. Aircraft geometry and WRECK02 VFX remain unchanged. User visually accepted WRECK03 after review; no actual crater excavation, no missions, global grade, bloom or gameplay changes. [RADAR01](Docs/RADAR01.md) / [WRECK01](Docs/WRECK01.md) / [WRECK02](Docs/WRECK02.md) / [WRECK03](Docs/WRECK03.md).

VISUAL05/3 Lush Contrast L, Golden Daylight and Arcade Contrast objects are the working palette. VISUAL06/0 established original tree scale/silhouette. VISUAL07/2 and /3 improved woodland composition; VISUAL08/1 Soft Edges accepted by both. VISUAL09/3 Forest Bed preferred, with user requesting slightly less intensity. VISUAL10/2 Deep Leaf accepted by both, with Forest Bed at 90% (28.8% maximum RGB reduction before cool bias). The approved nature composition and palette remain fixed. VISUAL11/3 ACES is the most interesting grade to both, but too dark; user wants an intermediate look between Clean Contrast and ACES. VISUAL12 lifted shadows but user finds Balanced too flat; original ACES retains the preferred depth but is slightly dark. VISUAL13 varies exposure alone on exact ACES (+0.25/+0.40/+0.55/+0.70 EV), with no lift/gamma or contrast changes. Both chose VISUAL13/2 ACES Daylight (+0.55 EV). User requests one final micro-polish and then stop static global grading. VISUAL14 retains exact Daylight on 0; 1 Clear (tiny exposure step), 2 Open (tiny neutral lift/gamma), 3 Vivid (tiny exposure/lift/gamma and global saturation). No material or light changes. Select the preferred grade, then lock it as the static reference; validate in flight before production rollout. [VISUAL14](Docs/VISUAL14.md) / [VISUAL13](Docs/VISUAL13.md) / [VISUAL12](Docs/VISUAL12.md). Compare identical framing and check AA/clarity; no production rollout yet. [VISUAL11](Docs/VISUAL11.md). [VISUAL10](Docs/VISUAL10.md) / [VISUAL09](Docs/VISUAL09.md) / [VISUAL08](Docs/VISUAL08.md) / [VISUAL07](Docs/VISUAL07.md) / [VISUAL06](Docs/VISUAL06.md).

User selected VISUAL14/1 Daylight Clear (ACES +0.61 EV, no extra lift/gamma/saturation/contrast) for slightly stronger volume and darker runway. Static overall look is artistically approved; no VISUAL15. VISUAL_LOCK01 is the technical transfer, not another style trial: run Prepare in Edit Mode, CaptureApproved in Play Mode, then ApplyCaptured in Edit Mode. The installer writes five baked meshes, shared material copies and the reusable grade profile to `Assets/_Project/Art/Phase01VisualLock/`, and saves `Scenes/Polish/Phase01_Airfield_Locked.unity` without the runtime review component. Original working scene remains the historical A/B source, defaulting to /1. No mission or URP changes; local bake completed and static reference accepted. In-flight validation and mission integration are pending. [VISUAL_LOCK01](Docs/VISUAL_LOCK01.md).

Playtest polish quality bar (user decision): do not close a visibly deficient visual pass as Good Enough; if a concrete improvement is apparent, iterate and review. Prototype acceptance is not final art acceptance.

RENDER01: project-wide `ArcadeCombat_URP` (MSAA 4x, render scale 1), no scene-owned URP overrides. The working airfield, missions, sandboxes and ArtLab inherit the same asset. User confirmed the working airfield opens and looks clean under the production renderer; full mission/build regression is still pending. [RENDER01](Docs/RENDER01.md).

VISUAL01: user selected A (Golden Daylight) as the provisional light; Original and B were reviewed, C screenshot was not available. VISUAL02 starts on A and compares original palette (0), Verdant Calm (1), Dry Summer (2), Arcade Contrast (3). Shift+0–3 retains the original lighting comparison; H toggles the legend. No material asset is edited. User and assistant chose Arcade Contrast for objects, but rejected the overly saturated grass. VISUAL03 starts on Golden Daylight + Arcade Contrast and compares three ground-only alternatives. 0–3 terrain, Alt+0–3 historical palettes, Shift+0–3 historical lights, H legend. [VISUAL03](Docs/VISUAL03.md). [VISUAL01](Docs/VISUAL01.md) / [VISUAL02](Docs/VISUAL02.md). User selected Natural Green (original polygon assignments) over Organic/Soft, but wants fresher, less olive grass. VISUAL04 starts with Natural Green; 1 Fresh, 2 Lush, 3 Rich, 0 exact control. Ctrl+0–3 retains VISUAL03, Alt palettes, Shift lighting, H legend. All other objects remain Arcade Contrast under Golden Daylight. [VISUAL04](Docs/VISUAL04.md). User liked Rich for its vivid polygon contrast and Lush for natural green; neither locked. VISUAL05 uses exact Lush on 0, with small local contrast increases on 1/2/3; Meadow unchanged, no face redistribution. Ctrl+Shift+0–3 retains VISUAL04; Ctrl VISUAL03, Alt palettes, Shift lights, H legend. [VISUAL05](Docs/VISUAL05.md).

Open `Assets/_Project/Scenes/Polish/Phase01_Airfield_Working.unity` (Codex airfield variant 2, formerly Verdant Airfield - Arcade). POLISH_PREP01 promotes the saved scene without regenerating it, preserves its art/render package and GUIDs, rotates the four environment roots +30 degrees about Y, leaves camera and daylight unchanged, and retires variants 1 and 3. Check the migrated scene in Unity before editing. The angle and visual quality are working, not final. Next: review the overall image/palette/light from the actual game camera, agree on a visual target, then reuse it across Phase 01. [Phase 01 polish](Docs/PHASE01_POLISH.md) / [Scene layout](Docs/SCENE_LAYOUT.md).

Campaign phases are five missions per biome: M01–M05 first biome, M06–M10 different biome, subsequent groups follow suit. Record military throughline ideas in [Campaign narrative](Docs/CAMPAIGN_NARRATIVE.md), personal/relationship intermissions in [Crew dialogue](Docs/CREW_DIALOGUE.md). Both are placeholders; do not start story implementation now. Tone: grounded, warm, light humor, relatable relationships and earned heartfelt moments. Visual proof/footage first, then approach the sound collaborator; no audio commitment assumed.

## Preserve playable baseline / finishing debt

- [M01](Docs/MISSION_01.md): three Watchers, optional Overlord, six Pickets, AC01; assisted landing and STAT01 results. Normal no-debug sortie, performance and onboarding regression.
- [M02](Docs/MISSION_02.md): six Pickets, five buildings, two Wardens, C1/C2 optional cargo, NURS, assisted RTB and STAT02. Keep optional semantics and verify launched SAM survival.
- [M03](Docs/MISSION_03.md): two Sparrow waves (9 + 12), two Wardens, optional Overlord/interceptor pair, AC01/AAM. Final victory/failure/RTB and scene presentation still need production finishing.
- [M04](Docs/MISSION_04.md): seven Barracuda, Bastion/Jackal pressure, AC01/BOMB03, Flamingo/bridge, evacuation and RTB. Final outcomes/results, rail/station/bridge/train art and set-piece polish remain. Keep accepted gameplay unless playtest calls for a correction.
- [M05](Docs/MISSION_05.md): 93-gate airshow, eight balloons, Atlas, rough coastal/aircraft launch cinematic; 3+3+4 initial enemies and 4+2 second wave, existing Moray priority, two SB02 at checkpoint 110s, bridge strike/return. User confirmed friendly sortie with carrier AA off. CARRIERAA04 compiled locally; installer hit dirty-scene protection, later combined test/save not independently verified here. Verify saved AA binding and full combined encounter. Bridge down succeeds even if both SB02 die, after detached bombs resolve and existing fail gates. Preserve [STRIKE03](Docs/M05_STRIKE03.md), [CARRIERAA04](Docs/M05_CARRIERAA04.md), [M05 finishing debt](Docs/MISSION_05_POLISH.md). M05 normal player-build cinematic, checkpoint/retry persistence and results need production work. Do not regenerate scene or change accepted tuning for visual review.
- Shared playtest needs: menus/settings and full campaign progression, gamepad feel trial before final UX, visual/audio feedback, clear failure/results, normal debug flags, regression and real Windows player build. Current Build Settings only M01 + CombatSandbox; not yet a five-mission distributable build. [NEXT_GAMEPLAY](Docs/NEXT_GAMEPLAY.md), [ARCH01](Docs/ARCH01_CODE_QUALITY.md).
- Water lab and all useful existing sandboxes retained. Lighting/art should first be judged from the fixed game camera, not on close-up asset inspection. Historical model/weapon/cinematic tuning remains in individual docs. No new mission production during playtest preparation.

## Technical rules

Read [AGENTS](AGENTS.md), use Unity CLI on the existing editor, compile before invoking authoring, no second editor on an open project, preserve unrelated dirty scenes. Historical regression suite: `bash Tools/Unity/Regression/run.sh --build-player`; current render probe now covers the single working airfield plus neutral host. No fresh compile, Play Mode, visual review or build is asserted by the migration. Use actual Inspector/code over historical notes. Previous full handoff: master `a454d5de33481b659a5cecf5029c2ef091ab3146` (`HANDOFF.md`). [Architecture](GAMEPLAY_ARCHITECTURE.md) | [Combat](GAMEPLAY_COMBAT.md) | [History](Docs/Archive/README.md).
