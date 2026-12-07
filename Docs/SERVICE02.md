# SERVICE02 — assisted airborne docking

Atlas V1 accepted by user. No mesh/paint changes. Review in the existing AtlasSandbox, not M05. Apply patch, exit Play Mode and run `Air Combat > Authoring > Legacy > Sandbox > Atlas Docking (SERVICE02)` once. The existing scene is bound and saved in place: shared player/camera/session unchanged except for an aligned approach spawn, old F6/F7 visual controller disabled, new AtlasDocking component on FlightSession. Repeat menu calls do not overwrite tuning or recreate the scene.

User accepted the initial docking pass. SERVICE02b rotates the saved sandbox Atlas and aligned Lynx approach by +30 degrees in world yaw, preserving the capture distance, flight altitude, and camera clearance. The camera yaw is unchanged. User accepted the oblique test, docking and belly release/departure as Good Enough. The next atom adds the holding route, not a redesign of the assisted sequence. No changes to the docking controller.

## Capture and motion

Atlas flies straight at 45 u/s, berth Y92; Lynx remains on the usual Y78 plane until capture. Cyan corridor is on that plane, 60–110 units behind RearMouth, +/-5 lateral units. Match heading within 15 degrees for a continuous .5 s. Relative forward speed must be positive (at least 2 u/s). The measured real displacement includes boost and editor speed modifiers. Conditions are evaluated every frame and reset on violation. No capture if insufficient distance for minimum 1.4 s climb plus 8 u reserve at the current closing speed; a cubic longitudinal path must also stay within 0–60 u/s relative speed. Too close, fast, misaligned or wrong-direction passes stay under manual control with no collision or punishment. Guide becomes green during alignment; debug panel shows aft/heading/closing/lock and reason.

Captured aircraft is driven in Atlas-local coordinates, not parented or teleported. Smooth ascent to a staging pose 10 u aft of RearMouth, aligned and level before the nose enters. Climb duration is distance/32 with a 1.4 s minimum, selected only after the feasibility test. Longitudinal Hermite path matches measured initial closing speed and 16 u/s at entry. Entry takes 1.65 s to Berth, ending at zero relative speed. Service placeholder 1.5 s closes rear and opens belly doors. 1.15 s vertical release through fully opened doors restores original Y. Departure takes 2.2 s, advancing 36 u relative to Atlas and matching the ordinary cruise speed at handoff; belly closes afterwards. Actual typical cycle is longer than the initial 5.5 s concept to keep the ascent and release organic. Default camera follow retained. Fuel recharges normally during assisted motion; no weapon activation or rearm yet.

## Review

- Play without input: starting aligned just outside the far gate should capture on cruise. Watch climb, entry, service, drop, forward departure, handoff. Inspect from Scene view for clipping; inspect game camera for readability.
- R, steer out of corridor, fly wrong-way, hold S to fall behind, use boost near the corridor: verify rejection and ordinary flight underneath. Correct alignment with sufficient room to capture on another pass. Boost rejection must not forcibly brake the player.
- R in every phase: shared FlightSession resets pose, Atlas, visual rotation, doors, fuel, health and motor. No second R handler. No changes to M01–M05 or shared tuning.
- All capture tolerances, speed and stage durations are editable in AtlasDocking Inspector; the fixed model sockets and original flight plane remain authoritative. Default timings are for the V1 geometry. No real loadout change, checkpoint or mission integration in SERVICE02/03.

Static math and fixture patch check only; local Unity compilation, scene binding, play feel and clearances remain to be verified.
