# M05 Airshow — noncombat polish

Bring the existing coastal airshow to a playable, understandable Good Enough state. Work one atom at a time on `master`. Keep the saved M05 scene, accepted course geometry and global flight tuning. No combat phase, map expansion, warm-up, colored smoke, final art or changes to M01–M04.

| Atom | Status | Manual acceptance |
| --- | --- | --- |
| AS05a — Navigation and briefing | ACCEPTED | A first-time player knows where to fly and which side to approach from after either normal or skipped takeoff. |
| AS05b — Visual approach and reveal | ACCEPTED | Light chevrons, a gradual reveal and a brief GO cue make the handoff into the course clear. A missed entry remains recoverable. |
| AS06a — Airborne course style | REVIEW | Thin boundaries and directional cues read over land and sea. Retain the existing styles for comparison. Gate mechanics stay as authored. |
| AS06b — Complex turns | PENDING | The player can read the direction and shape of steep turns, including the 270° turn. Verify AS06a first and add a general solution only if needed. |
| AS07a — Exhibition weapon availability | PENDING | Aim, ready status and LMB work from flight handover through free flight after finish. Only in-course shots affect results. Keep current hitscan and effects. |
| AS07b — Exhibition projectile | PENDING | A visible 400 units/s projectile with swept hits, current range, 2 s cooldown and −2 s credit feels responsive. Verify pause, retry and frozen result. |
| AS08a — Balloon placement | PENDING | Eight distinct targets clear the corridor visually and remain hittable. Recalculate and verify projectile hit windows. |
| AS08b — Balloon appearance | PENDING | Targets appear ahead based on route progress, inflate in roughly 0.7–1 s and keep visual and hit size in sync. Retry resets them. |
| AS09 — Full playthrough | PENDING | Verify briefing, both takeoff paths, approach, course, shots, penalties, result, retry, HUD/radar/map, pause, audio, cheats and noticeable hitches. Freeze the noncombat phase after acceptance. |

Use `REVIEW` once an atom passes technical checks and is ready for manual play. Record feedback and keep working on the same atom until it is `ACCEPTED` or `SKIPPED`. Commit green only after user acceptance. Advance only when the user asks to move on. Keep the saved scene and existing QA controls available throughout the work.

- **«Го след пункт плана»** accepts the technically verified atom and starts the next open one.
- **«Допиливаем»** or specific feedback keeps the current atom in work.
- **«Закрываем»** accepts the result and records the commit here.
- **«Пропускаем»** marks the atom `SKIPPED` and advances to the next open one.

## AS05a

Use the shared flight HUD, radar and tactical map. Brief the pilot before takeoff and show a short approach notification after handover. Guide to a setup point before the entry and then along the inbound direction. Support the normal handover and the existing Skip Takeoff option. The start gate still decides whether the show has started.

The briefing lasts 7 s on the runway and the approach notification lasts 3.5 s after either handover. The cyan marker leads to the south-side setup or points directly to the entry when the pilot is already lined up. A missed pass restores the setup marker. The displayed setup is guidance only.

Unity Play Mode on 2026-12-06 verified both takeoff paths, cue timers, the shared screen/radar target and marker geometry, both Tab-map states and pause/resume, a missed pass, a direct entry, and retry. The M05 reference completed 93/93 in 40.0451 s with zero outside time. AirshowSandbox reference output matched the baseline byte-for-byte. The automated test called the production launch and map methods because the batch Game view has no keyboard focus.

Manual review: open the saved M05 scene and press Play. Check the cyan marker in flight and on Tab, pass the entry on the wrong side and verify it leads you back south. Use the player instance's Skip Takeoff option to compare the airborne start with the runway briefing and W launch.

The user passed the manual review. Implementation is in `2f0de11`.

## AS05b

Six translucent inbound chevrons lead to the gold start line. The Ribbon Vector preview stays hidden away from the inbound zone, then fades in from the first section toward the next sections as the aircraft approaches. A missed or reverse crossing does not arm the show. The preview fades out and returns on a fresh inbound pass. The existing directed crossing starts the clock, clears the chevrons and plays a 0.26 s rising chime with a 0.72 s GO notice. Tab pauses the cue and R clears it.

Unity Play Mode verified normal and skipped handover, hidden and staged preview, off-center and reverse crossings, recovery, GO and audio playback, Tab pause/resume, and retry. The full M05 reference completed 93/93 in 40.0451 s with zero outside time. AirshowSandbox reference output matched the baseline byte-for-byte.

Manual review: open M05 and fly the inbound line from the south. Check the chevrons, how the preview appears ahead, and the GO cue at the line. Miss once and turn back for a second approach. The saved scene starts on the runway.

The user passed the manual review. Implementation is in `50ab729`.

## AS06a

M05 defaults to Holographic: thin translucent rails with a dark fringe, raised centerline chevrons, and small highlighted ticks at the active gate. The open center leaves the environment visible. Future and passed sections use the existing preview fades, and outside-corridor feedback still turns red. F12 in Unity Play Mode compares Holographic with Ribbon Vector at the same progress and visual fade. The selected style survives R in the current Play Mode session. AirshowSandbox keeps its existing comparison modes.

Unity Play Mode verified style switching without a change in timing, progress, pose or preview opacity, checked red feedback outside the corridor and completed Staircase 93/93 in 40.0451 s with zero penalty. The AS05b approach and GO checks passed again. AirshowSandbox output matched the baseline byte-for-byte. The visual review included the coast and a temporary water backdrop in the isolated QA copy.

Manual review: open M05, press Play, and use W to launch or F8 to run the reference in the Editor. Compare both styles with F12 while the corridor is visible. Check whether the rail contrast, centerline direction and distinction between active and preview sections hold up in motion.
