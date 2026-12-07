# SERVICE04 — M05 Atlas rendezvous

SERVICE03 short stadium, edge-case tests, docking and belly release accepted. M05 airshow gameplay accepted; do not change course, rules, control tuning or visual design. This atom links the accepted airborne service system to the authored M05 without changing any other mission or the Atlas prefab.

## Accepted baseline / how to run

User confirmed SERVICE04 works and pushed the saved M05 (master 95c8aef). Open the existing scene directly; no authoring rerun required. `Air Combat > Authoring > Legacy > Missions > M05 Bind Atlas (SERVICE04)` is the original installation entry point only. One Atlas instance has AtlasDocking on that instance (not on FlightSession); M05 is the sole mission/engine-audio owner. Under **M05 / Atlas rendezvous**, `Skip Airshow` is ON in the saved scene. Play/R spawn aligned 122 units aft of RearMouth at the regular flight altitude Y78; Atlas berth Y92. The debug path uses the completed course state but explicitly labels it unscored, not a genuine timed result. Only the editor honors this checkbox. F6 remains the existing debug retry of the actual show if shared MissionCheats is enabled. Turn off Skip Airshow for normal mission/replay checks; existing Skip Takeoff flag is independent.

## Route

World spawn (-1300,92,-1200), yaw 0. 2400/2240-unit alternating tangent straights, R180 quarter turns, 45 units/s, 9 degrees maximum bank. Centerline X -1300..1300, Z -1380..1380, inside the existing [-2000,2000] operation bounds; authoring validates a further 250-unit envelope. Period ~231.36 s; straight legs ~53.33 / 49.78 s, quarter turns ~6.28 s. Route parameters on the scene AtlasDocking Inspector; do not use short lab route for M05. Cross Straight Length=0 preserves the original two-straight stadium exactly. SERVICE03 sandbox remains unchanged and is the fast edge-case lab.

Atlas advances throughout Ready, takeoff, approach and show, but rear doors and capture guides stay closed until real FINISH or debug skip. Tab pauses the route along with the rest of the mission. The current Atlas position and heading are drawn dynamically in Tab; no new geography bake. After FINISH, the existing navigation target leads toward the moving rendezvous, and the guide takes over at close range. Completed show score is preserved; SHOW PULSE is suspended until R/F6. The existing 0.5 s capture hold, climb feasibility, route time guard, assisted entry, service placeholder, belly release, departure and handover remain the same. R resets the route and full mission state. Failure stops service authority without returning control to a failed aircraft.

## Regression checklist (accepted as Good Enough)

- Play with Skip Airshow: normal cruise starts aligned behind Atlas, auto capture and release, same Y78 and controls after handoff. Tab shows live marker and correct heading; opening Tab freezes both aircraft, clock and doors. R in each stage restarts both route and player cleanly.
- Disable Skip Airshow: normal launch and F7/F8 QA preserved. Wait several minutes without starting the show; Atlas loops without crossing the boundary. Approach before FINISH: no capture. FINISH opens capture; 0/8 and poor results are allowed and remain unchanged. Tab marker follows Atlas around all four corners.
- Observe late straight/turn rejection and recovery on the next straight; use the unchanged AtlasSandbox F6/F7/F8 for quick edge-case testing. Verify no capture during turn, no accepted path reaches turn, no snap or double motion at the loop seam.
- No cinematic, real loadout swap, checkpoint, mission map expansion or attack yet. Next, separate boarding from release for the cinematic and emergency rearm; accepted full-cycle test remains useful.

Validation: original patch used exact SHA-pinned source hunks and mathematical route/guard checks. User subsequently confirmed local operation and pushed the saved scene. This records overall acceptance, not independent confirmation that every listed edge case was exercised. No new runtime tests in this documentation atom.
