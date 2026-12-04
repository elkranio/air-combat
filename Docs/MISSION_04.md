# M04 — Bridge Operation

2026-12-03 | Current scene: `Assets/_Project/Scenes/Mission04_BridgeOperation.unity`. Fictional arcade mission. Combat/geography blockout accepted; timed objective and set piece are designed, not implemented. Open the saved scene; do not regenerate it. W takeoff, R retry, H diagnostics, Tab/Esc paused map. Preserve current combat tuning for the next implementation pass.

## Accepted playable baseline

- Lynx AC01 + JDAM, no AAM. Shared AC01 maximum range 204 (previously 170); user accepted the feel. JDAM follows moving locked targets and uses JDAM08's visual descent, retaining actual contact checks.
- LAYOUT02: 4000 x 2800 fictional Y-shaped river, WATER09 at Y-16, dry land Y0. See [geography](M04_LAYOUT02.svg) and [water](MISSION_04_WATER.md). Bridge at (1402.1, 0, 920.3), yaw 147.4451, 208-unit main span, 300-unit track segment. Friendly runway center (-1500, .052, -1000); Dominion runway center (130, .052, 1000) after AIRFIELD02; the layout SVG remains the original geography reference. Existing lighting and camera retained.
- Seven SHIP01 patrol boats: three around the junction; four on the northeast branch, two on either side of the bridge. Independent stadium routes, speed 8, HP 3, current aircraft-engagement radius 210, alternating forward vertical rocket launch. Rear defensive displays are still visual-only.
- Six Jackals in two groups of three. One-shot zone at (0, 0, -85), radius 430; second zone at the bridge, radius 520. Existing runway launch spacing 2.5 s; reserve staged only when first queue clears. Jackal09 recovery, map bounds, friendly runway avoidance retained. No player AAM.
- Four Bastion sites protect Dominion airfield; 6 HP, two existing 3-damage JDAM hits. Two-shot salvo, shared sandbox settings. Player can risk a raid, but sustained flight over the airfield is dangerous. No arbitrary player no-fly wall. AIRFIELD02 moves the entire perimeter 520 game units west with the airfield to reduce river overlap; no SAM tuning changes. User playtest pending.
- User playtest: original junction 90–95 s before AC01/Jackal changes, ~75 s after; ~160 s to clear both ship/fighter encounters (reported difficult, airport SAMs noticeably interfere). This is one experienced developer's test, not a balance target for average players. Do not infer the final deadline from it.
- Current scene has no mission win/fail clock, train, allied objective actor, rear defensive gameplay or final RTB flow. Current flight timer is a diagnostic only.

## Agreed mission design (next work)

**Primary:** secure the passage of an allied scripted objective missile to the bridge. The player clears the seven patrol boats; the player does not personally destroy the bridge or train. The missile launches at a scheduled time, follows the authored river corridor at low visual altitude, and remains in flight for a final opportunity to finish the boat objective. This is a fictional game rule, not a real-world system simulation.

The mission timer begins at a consistent sortie time origin (exact launch-time origin to finalize with retry policy). Before launch, HUD reports time to launch; afterward, display time to expected arrival and a moving friendly marker on the tactical map. Launch is not itself a fail condition if boats survive. The missile's actual arrival or destruction resolves the primary objective; no arbitrary end when the launch countdown reaches zero. Tab pauses the clock and the entire simulation; R restores all actors, projectiles, clock and state.

Only the ships' rear defensive weapon participates in the scripted missile-interception mechanic. Its gameplay eligibility is separate from the forward player-targeting weapon, with a larger abstract detection area not drawn as a player threat radius. Bastion and fighters do not engage the allied objective actor. Surviving boats can stop the objective actor; the player must clear them in time. Keep this simple, deterministic and readable as an arcade rule. Exact ranges, deadline, flight duration, defensive behavior and warning presentation are TBD and require in-game playtesting. No final numerical tuning approved.

On interception of the allied missile, fail the primary mission. On impact, the bridge is destroyed and the train is on the bridge for the scripted set piece. The train and bridge are not JDAM targets; the train is not a separate mandatory target. Show the consequence clearly even if the player is elsewhere (camera treatment TBD). A successful strike resolves primary success; normal landing/debrief policy still needs integration. Aircraft loss remains a mission failure. Confirm priority for simultaneous terminal events during implementation.

Fighters and Bastion are obstacles, not compulsory kill objectives. A skilled player may ignore aircraft, raid the parked fighters or defeat defenses; do not invalidate legitimate alternate approaches. Optional time-limited objective: still undecided. An escaping valuable transport is only a candidate, not an approved task. Fast boat clearance should free time for optional action and/or RTB rather than require killing everything.

## Next atoms

1. TRAIN01: extend track from both bridge sockets, create/edit low-poly locomotive and wagons, run an authored moving consist. No separate JDAM targeting or destruction requirement.
2. CM02: introduce the allied scripted objective actor, visible travel and map contact. No real-world guidance simulation.
3. SHIP08: implement the ships' separate fictional defensive interaction with the allied objective actor.
4. M04-OBJECTIVES01: timer, primary lifecycle, outcomes, reset/pause, radio/HUD diagnostics. Test late ship kills and both terminal outcomes; exact timing is a playtest parameter.
5. BRIDGE02: synchronized train/bridge destruction blockout on successful arrival. Validate staging, then full sortie balance.
6. Optional task and normal RTB/debrief. Choose optional target only after real timer pressure is understood.

## Parked polish

Ship wakes/sinking, stylized water impacts, detailed bridge collapse, train debris/water effects, cinematics and trailer framing, vegetation/terrain/environment, anime radio, sound and final balance. Airfield: actual parking/taxi, possible additional Mantis or separate airfield-triggered Viper reserve, optional relocation deeper inland. None approved for immediate implementation; current Bastion balance frozen. Controller prototype follows M04 gameplay slice.
