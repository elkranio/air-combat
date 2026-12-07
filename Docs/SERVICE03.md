# SERVICE03 — Atlas holding pattern

SERVICE02 docking, release and +30-degree view accepted. No mesh, scene, shared flight/camera, or M05 changes. Use the existing bound AtlasSandbox; Play directly (or Air Combat > Authoring > Legacy > Sandbox > Atlas Docking (SERVICE02) to open it).

Short sandbox route: authored Atlas spawn and heading define the local frame. 630-unit legs, radius 72 semicircular right turns, 45 u/s, 9-degree peak visual bank. First straight 14 s, each turn ~5.03 s, lap ~38.05 s. The analytic tangent path returns to exactly its start; no accumulated world-position drift, altitude change or in-place yaw. Curvature changes at the tangent joins; bank ramps to zero at both ends. These are deliberately short test legs, not M05 production tuning. Leg/radius/bank/reserve are in AtlasDocking Inspector; adjust outside Play Mode, then restart Play.

Capture uses the unchanged SERVICE02 course, lateral, speed, climb feasibility and .5 s lock gates. Turns always reject, including lock accumulated before the turn. On a straight, remaining time must cover the selected climb + entry + service + drop + departure + a reserve (at least .75 s by default, or maximum delta time + .1 s if larger). Corridor hides once the shortest legal climb cannot fit; a longer candidate can be rejected earlier with a clear reason. Once captured, the existing automatic sequence is unchanged, and ordinary authored straight legs cannot end before handoff. After handoff the belly closes then the rear reopens over 1.2 s, enabling another service pass without R. No weapon swap, no new mission mechanics.

## Sandbox acceptance

- Play or R: aligned first approach; ordinary cruise captures and completes before the first turn. R resets route, doors, flight, alignment and completed-cycle counter.
- F6 (editor): aligned 90 units aft, six seconds left on the first straight. Capture refused; flight remains manual and guide hidden. Observe transition into the turn.
- F7 (editor): aligned 90 units behind the middle of the first turn. Capture refused; watch bank and tangent motion.
- F8 (editor): aligned 122 units aft at the start of the second straight. Guide returns; normal cruise docks on the opposite heading.
- Miss the first pass, let Atlas loop several times and intercept on a fresh straight. Try holding alignment across the closing window and approaching too fast. Verify no capture during turn, no stale lock, no boundary jump, and no forced braking. Try R or editor jump during each assisted phase. HUD shows straight seconds remaining or TURN, lap time and completed cycles.
- Use scene view to inspect path, door clearances and visual bank; no actual Unity Play Mode is available in patch-generation environment. Static mathematical checks are not a substitute for this review.

Production integration later: route inside the peaceful region for unlimited pre-show delay, docking disabled until show ends; longer straight legs for comfortable rendezvous. Boarding Atlas triggers the scripted attack/cutscene while Lynx is inside. Emergency rearm and release; checkpoint at restored player control. No M05 integration in this atom.
