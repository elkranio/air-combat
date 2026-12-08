# M05 LAUNCH01 — carrier turnaround timing sandbox

2026-12-08 | Master baseline `dbef481d686ab16f1f579532f208f75422de3f58`. MORAY06 user reports sustained pressure during relaxed flight and a defeat; a deliberate air-target-first clear took approximately 60 s without destroying Moray. Keep pursuit tuning for now. User subsequently accepted the timing/visual sandbox. This atom is a scenic timing test only, not second-wave integration.

## Review

Apply patch, compile, run `AirCombat.M05CarrierLaunchAuthoring.OpenOrCreate()` in Edit Mode. It creates `Assets/_Project/Scenes/Sandboxes/M05CarrierLaunchSandbox.unity` once, or opens the existing saved scene on subsequent calls. Play starts the sequence immediately. R replays, Space pauses, left/right arrows scrub 0.5 s, V cycles Auto / Deck / Wide / Cutaway. HUD and Console show the elapsed timeline and all milestone times. The review uses the existing DC01 six-bay lift, accepted role liveries, shared lighting and sea. No production prefab or saved mission scene changes.

Existing DC01 has a closed decorative lift well, not a modeled taxi-through hangar. A temporary schematic cutaway with floor, lanes and open aft entrance is shown during loading in Auto; exterior view uses the original shell. This intentionally does not prove that the real model has an interior taxi path. HANGAR01 is the follow-up that prepares the actual M05 A2 carrier and migrates this saved review from old DC01 to A2. The historical schedule below refers to DC01; see [HANGAR01](M05_HANGAR01.md) for updated analytical A2 times. All aircraft are scenic mesh-only actors, not armed or damageable. There is no combat behavior or real runway destination in this sandbox.

## Schedule (analytical defaults, not Unity-observed)

| Event | Seconds after launch sequence starts |
| --- | ---: |
| Empty lift down | 2.20 |
| Six parked on lowered lift | 8.31 |
| Lift raised and settled | 11.16 |
| Four fighters at airborne holding points | 17.96 |
| Four depart together | 18.31 |
| First bomber airborne and free to depart | 20.21 |
| Second bomber airborne and free to depart | 21.41 |
| Both bombers clear bow marker | 25.64 |
| Review ends | 27.64 |

Three lanes, two rows, 0.18 s lane staggering, 5.5 s taxi; near/far aircraft begin 30 units apart. Four fighters occupy the forward three bays and rear center; two bombers occupy rear outside bays. Vertical rise 1.5 s, staggered launch starts 1.2 s apart. Each fighter moves to its own deliberately asymmetric holding point at Y78, then hovers until the last arrives and the group releases. The bombers depart one by one after that release. Their scenic outbound movement uses the accepted `.738 * Lynx cruise` speed; fighter group uses `.92 * cruise`. All timings except small holds are configurable on the sandbox component before Play. The actual accepted player prefab cruise is 70u/s. The schedule can change with Inspector values. No claim about combat separation or actual second-wave contact time.

## Next

Inspect the taxi and lift transition, view clarity, aircraft separation, sequential rise and the formation hold/release. Verify R and scrubbing reproduce the same poses. If the sequence is accepted, the second wave should be driven by the existing M05 combat clock and the actual release milestones, rather than spawn all six at a single time. User chose a first preparation trigger of 35.0 s after checkpoint for the integration atom (A2 fighters released about 53.24 s, last bomber airborne about 56.34 s, plus travel). First install/review [HANGAR01](M05_HANGAR01.md); then integrate the sequence, and only afterwards handle early carrier approach and exposed-aircraft destruction. No mission timer, enemy counts, objectives, or combat logic changed in LAUNCH01. No actual Unity compile, installation or Play Mode performed by the patch author.
