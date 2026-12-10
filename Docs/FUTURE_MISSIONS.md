# Trident Elite — campaign direction and parked mission concepts

2026-12-11 | Phase 01 (M01–M05) is the green/white first-act playtest slice. Phase 02 (M06–M10) is Black Ops: stealth-flavored, small-scale surgical arcade operations rather than another large M05-style battle. Desert is the likely second biome, not a final commitment. Production of these missions and canyon routes is parked until the Phase 01 external playtest and the decision to proceed. Exact mission numbers/order remain open. [Phase 01 polish](PHASE01_POLISH.md).

## Canyon precision challenge / Dominion extraction installation (expanded user concept, 2026-12-11)

**Player fantasy:** a Star Wars-style trench run through an authored winding canyon with unpredictable rockfalls, followed by one short precision-objective window and an escape. The route itself is the main adversary; this is a fictional arcade mission, not a simulation of real targeting or flight tactics. Do not turn it into another large air battle. The exact mission number within M06–M10 is not chosen.

### Premise and objective

Dominion operates a colossal ground-penetrating/extraction machine. It is searching for or mining something of major strategic importance, potentially a rare material available only here that could change the course of the war. Exact resource, lore, process, machine design and name are open. Four control complexes sit relatively close together beyond the canyon exit. Destroy **at least one of the four** to fulfill the primary objective; destroying **all four** is the optional mastery objective. Do not require a specific one of the four unless the user later changes the design. One should be comfortably attainable in a competent pass; all four should require excellent execution. Partial success is meaningful. Mandatory objective completion does not require the optional perfect result.

### Inbound route and seismic events

- Use two authored, independently shaped cliff banks based on the locked desert-wall language of [WALL08J](CLIFF_LOCK01.md). Route bends, opens and narrows in places; tight enough to demand steering but not pixel-perfect. No runtime procedural generation of the entire route. No green-biome wall/trench mission required. Keep normal Lynx flight and fixed camera unless later explicitly revised.
- The enormous machine repeatedly strikes the ground. Each impact is felt across the map; sound, environmental motion and a restrained presentation shake convey the force. It is the cause of the canyon hazards, not an arbitrary obstacle spawner.
- Within the canyon, impacts are triggered by crossing authored route zones, not a fixed wall-clock schedule. Each active zone produces an impact and a selected rockfall/obstruction event. Rocks may roll, fall or break away from either side. Player must react to the visible hazard and choose an open side/route at the last moment. The runner analogy is two possible open routes, one of which closes late enough to require a decision but early enough to permit a fair response.
- Per attempt, choose a subset of a larger library of authored event zones, then a legal variant at each selected zone. The player cannot memorize either when an event will happen or which side is blocked. Geometry of the canyon remains authored and repeatable; the hazard pattern changes. Do not spawn a hazard simply to punish the direction the player has already chosen. No unavoidable random deaths or incompatible neighboring events.
- Design intent is reactive tension and replay variety, not blind trial-and-error. Actual Lynx turn/speed/boost/precision behavior and fixed-camera visibility determine the fair arcade reaction window. Do not lock timing, width, counts or difficulty before in-game testing.

### Short objective window and multi-designation JDAM

After emerging from the canyon the player has a brief, deliberately limited game-objective interaction window. One successful designation should be accessible; four is the optional high-skill challenge. The old single-target JDAM trajectory was rejected in favor of the current gravity bomb for earlier missions; this is a new arcade interaction, not a return to the rejected flight model.

- Cursor selects distinct game targets. First completed lock starts a common countdown. While it runs, up to three more distinct targets may be added to the queue. Do not restart the common timer with each additional lock or add the same actor twice. The earlier approximately 30-second proposal is historical/provisional, not the mission's fixed duration.
- RMB commits the queued one to four fictional game projectiles, one per selected actor. Preserve an understandable arcade release eligibility condition and clear UI feedback; no real-world guidance model. The intended rhythm is exit, designate, optionally add further targets, commit and leave. Four is a mastery goal, not a campaign gate.
- Projectile animation/visual readability needs a fresh sandbox pass. Existing JDAM09 is reference code only; do not silently revive its rejected visual trajectories or change accepted BOMB03, AAM or NURS. See [NEXT_GAMEPLAY](NEXT_GAMEPLAY.md).
- Exact timer/lock duration, queue expiry, lost/destroyed target policy, eligibility, HUD, reload/charges, feedback and retry/checkpoint behavior remain open. Prototype abstract game targets first, independent of mission production.

### Escape and set piece

Return to base through different geography, potentially a short exit corridor. Preferred new narrative possibility: after the machine's controls are damaged, a final impact causes a scripted collapse that opens a previously unavailable shortcut (the Skyrim dungeon exit analogy). The original alternate-return canyon / inbound blockage remains a valid alternative; exact layout and whether both changes occur are undecided. The escape should release tension rather than force another equally long runner segment by default. Recommendation from discussion: unlock the escape after the primary objective, not only after all four. That trigger policy is not yet a locked implementation. Show the change clearly in the world and tactical map.

### Implementation notes and proposals (not approved tuning or completed work)

- Build a reusable library of preauthored game-obstacle events with readable anticipation (impact/audio, local dust/debris cue, obstruction motion, then aftermath). Candidate effects: rolling boulder, falling rock mass, local wall collapse, crossing debris, opening a passage. Use authored animation, existing Lo-Fi VFX and bounded dynamic collision; do not simulate mountain destruction or rebuild giant static mesh unions in play. Avoid camera shake that obscures the narrow route or makes motion uncomfortable.
- Example only: 16 event sites, 6–9 active. Choose a constrained seeded pattern once per attempt, permit debug reproduction of a seed, and refresh the pattern for a new attempt; define checkpoint and retry semantics separately. Author/validate compatible event combinations and ensure a reachable open route. This is a proposed game fairness architecture, not a fixed number or proven system.
- Existing `Canyon01SPassSandbox` and `Docs/CANYON01B.md` show flight-course, warning and collision prototypes; CANYON01B visual variants are historical/retired, not a source to reinstall. WALL08J is the immutable geometric wall exemplar, not a ready-made canyon. Current static radar snapshots assume stationary geometry; moving hazards and a scripted opening need their own bounded, scene-local game obstacle/cache lifecycle. Static flight/map data must not be silently stale. Test contact, warnings, map consistency and retry/teardown.
- Existing `JdamLauncher.cs` is a single-candidate lock prototype; it has cursor/HUD state and independent projectile lifecycle. The new game queue, common expiry, release feedback and visuals remain work. Use abstract sandbox targets; keep the campaign weapon baselines unchanged. Existing M04/M05 staged events and Lo-Fi effects provide useful engineering patterns, not ready-made systems for this mission.
- Suggested order after a successful playtest: (1) canyon flight blockout with fixed camera and no hazards; (2) one fair animated rockfall, then constrained event library and varied seeds; (3) independent arcade multi-designation HUD/queue and visual prototype; (4) combine into the short objective sequence; (5) model/animate the extraction installation and build the escape set piece; (6) full route, retry/checkpoints, map/contact and performance tests. Order and scope are recommendations, not active tasks.
- Test from the actual game camera at normal/boost/precision flight, including first-time player reaction, repeat attempts, optional success and failure recovery. Automated game-flight reachability can reject impossible authored variants but cannot certify player enjoyment. No implementation, timing or performance result is claimed here.

## The Duel (Echelon: Wind Warriors / Шторм: Солдаты неба homage)

- A Dominion ace challenges the player after the prior operations. Short approach (roughly ten seconds), then a defined duel arena; one opponent with custom game AI, not a large wave or inflated HP by default.
- Leaving the arena loses the duel. Both sides return to base after the result; violating the ceasefire by attacking after the duel triggers a scripted conflict/failure. Exact defeat/withdrawal and ceasefire outcome policy TBD. Preserve fair readable cues, avoid unavoidable losses.
- Candidate presentation: named pilot, unique livery/callsign, radio exchanges and a radar boundary. Distinct personality and behavior rather than raw difficulty. Short, memorable mission. No implementation yet.

## Other Act II candidates

The existing agent-protection optional objective could become a dedicated operation (not decided): avoid destroying a hostile-looking undercover ally until the scripted withdrawal. See [NEXT_GAMEPLAY](NEXT_GAMEPLAY.md). Transport escort and Long Way Home below are other candidates. No fixed sequence, and not every concept needs to occupy its own mission.

## Long Way Home (working title; later campaign)

**Player fantasy:** a familiar flight sortie turns into survival and a return home on the ground, using the same map with a completely different perspective. One self-contained mission, not a mandatory captivity arc or forced defeat after a successful dogfight.

- Fly a restricted air corridor deep into Dominion territory around fictional defense zones. Complete a deliberately simple first objective far from home. Then an authored mechanical fault starts on the return leg: smoke/fire and loss of power. Possible sabotage/spy on the friendly base is a story option, not decided. No unavoidable enemy win that invalidates a successful combat performance.
- Keep player agency until an emergency ejection if feasible. Radio support from the crew; failure cues and exact ejection interaction TBD. Parachute/landing near an abandoned civilian vehicle. Aircraft lost in the story, not a normal mission retry or extra life.
- Switch to a simple unarmed arcade vehicle controller and lower camera. Return across the same terrain along a different route, using roads/off-road shortcuts, bumps/jumps, obstacles, dust and readable staged fictional aerial-threat events. Air-only exclusion zones do not apply to the vehicle. Do not implement a full driving sim, realistic weapon evasion or a ground-combat system. The point is vulnerability and variety, not a new game genre.
- Reach the friendly base. Emotional welcome from the Trident girls (flowers, relief, tears, character humor); possible later sabotage reveal. Keep it one exceptional episode; no permanent vehicle mode. Placement, route, length, failure/reset and exact story cause remain open. After the midpoint was a suggestion, not a locked mission number.

**Possible prototypes:** a basic vehicle on existing terrain with camera and readable authored obstacles; ejection/transition; short return challenge; only then a full two-phase mission. No development during M05.

## Transport escort (mission number TBD)

**Player fantasy:** protect a single friendly transport on an authored flight until it lands at a Trident airfield. Player is the active defender, not a passenger watching allied AI resolve the encounter.

- Player loadout: AC01 autocannon on LMB; fictional protective flare/decoy ability on RMB instead of a secondary offensive weapon. Do not treat this as a simulation of actual countermeasure effectiveness.
- Periodic enemy fighter encounters interrupt the route. Player can move away from transport to engage; enemies may turn their attention toward the player. Keep threats readable and give the player agency rather than allowing unavoidable random losses.
- Occasionally a scripted incoming-threat event calls the player back to the transport. Successful use of the protective ability resolves that event with a visible decoy effect. Use abstract game-event eligibility and a readable cue, not real-world missile/countermeasure calculations.
- Transport has multiple HP and can survive mistakes. No one-hit failure by default. Landing successfully resolves the primary objective. Player loss or transport loss are failure candidates; exact final policy, transport type, route, wave schedule, health, ability charges/cooldown and optional objective are TBD.

**Suggested prototypes, not commitments:** (1) authored transport flight and landing, health feedback and reset; (2) fighter encounters and clear focus/return cues; (3) isolated protective-ability story event with readable feedback; (4) full escort playtest. Avoid unpredictable ally failure, forced formation keeping or continuous babysitting. The interesting decision is when to leave and when to return, not flying at an exact distance indefinitely.

## Shared design opportunities

M05 introduces a reusable airborne service platform and phase-dependent map extents. Long Way Home changes perspective and control mode within one map. Escort introduces a defensive secondary slot and priority switching; it is a separate idea, not a mandatory ground-vehicle escort. Shared transport identity is not locked.
