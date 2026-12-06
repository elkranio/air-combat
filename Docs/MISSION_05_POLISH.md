# M05 Airshow — noncombat polish

Bring the existing coastal airshow to a playable, understandable Good Enough state. Work one atom at a time on `master`. Keep the saved M05 scene, accepted course geometry and global flight tuning. No combat phase, map expansion, warm-up, colored smoke, final art or changes to M01–M04.

| Atom | Status | Manual acceptance |
| --- | --- | --- |
| AS05a — Navigation and briefing | ACCEPTED | A first-time player knows where to fly and which side to approach from after either normal or skipped takeoff. |
| AS05b — Visual approach and reveal | ACCEPTED | Light chevrons, a gradual reveal and a brief GO cue make the handoff into the course clear. A missed entry remains recoverable. |
| AS06a — Airborne course style | SKIPPED | Manual review found the holographic boundaries hard to read in turns. Retain the accepted Ribbon Vector for this pass. |
| AS06b — Complex turns | ACCEPTED | User chose the restored Ribbon Vector as Good Enough; no further turn-visual changes in this pass. |
| AS07a — Exhibition weapon availability | ACCEPTED | User advanced to AS08a after the shared HUD patch applied; full regression remains in AS09. |
| AS07b — Exhibition projectile | ACCEPTED | User accepted the pulse effect as Good Enough; preserve travel, cooldown and visuals. Regression checks remain in AS09. |
| AS08a — Balloon placement | ACCEPTED | Keep eight targets; UX03 subsequently moved B1 only. |
| AS08b — Balloon appearance | ACCEPTED WITH SHOW BASELINE | Keep gate-progress unlock and 0.8 s inflation. |
| AS09 — Full playthrough | REGRESSION CHECKLIST | Retain checks below; user accepted the overall gameplay as Good Enough, not a claim that every manual scenario was run. |
| UX01 — Directed start | ACCEPTED / PLAY MODE PASS | Keep alignment cue and ±15° GO. |
| UX02 — Gate recovery | ACCEPTED / PLAY MODE PASS | Keep recovery mechanism; user reported displaced guides before overall acceptance. No fix claimed. |
| UX03 — First balloon | ACCEPTED / PLAY MODE PASS | Keep revised B1 and GO reset. |
| UX04 — Time and result | ACCEPTED / PLAY MODE PASS | Keep actual time and separate result. |
| UX05 — Quick retry | ACCEPTED / PLAY MODE PASS | Keep F6. SERVICE04 adds independent Skip Airshow on M05. |

**Closure (2026-12-06):** the user accepted the airshow gameplay as Good Enough and moved on to Atlas. Do not reopen course geometry, scoring, target count or additional mechanics without new user direction. Visual/audio polish is deferred. The saved M05 now includes SERVICE04 and starts with editor Skip Airshow ON; turn it off for ordinary show regression. F6 still starts the actual show. Post-FINISH behavior now suspends the show pulse and enables Atlas rendezvous. Older atom notes below are historical, not instructions to reapply or reopen accepted work.

Use `REVIEW` once an atom passes technical checks and is ready for manual play. Record feedback and keep working on the same atom until it is `ACCEPTED` or `SKIPPED`. Commit green only after user acceptance. Advance only when the user asks to move on. Keep the saved scene and existing QA controls available throughout the work.

- **«Го след пункт плана»** accepts the technically verified atom and starts the next open one.
- **«Допиливаем»** or specific feedback keeps the current atom in work.

## UX01 and UX02 — Start and recovery

UX01 uses a serialized 15° heading tolerance on `Mission05Airshow`. A crossing inside the entry gate with the wrong heading shows an alignment prompt and points back to the existing southern approach. Batch Play Mode verified ±14.5° acceptance, ±15.5°, 45° and reverse rejection, zero time and no GO for rejected crossings, a correct retry without reset and a single GO. F7 and F8 passed. Updated `Mission05Airshow.cs` and `AirshowCourse.cs`.

UX02 uses the existing HUD screen marker, radar and Tab map. A real missed crossing triggers the setup target once the aircraft is at least 5 units past the gate and outside the corridor. The setup samples the incoming route 36 units before the active gate, with a tangent fallback if the route folds back. At 14 units on the inbound side the target switches to the gate. Crossing the active gate clears recovery. Batch Play Mode checked gates 1, 26, 82 and 93 with controlled approach positions, reverse crossing, boundary touch, hysteresis, shared target bindings and continued ability to fire. Manual rendering and ease of rejoining are pending. UX02 also updates `TacticalMapView.cs`.

The recovery cue also uses three cyan approach chevrons along the incoming curve. Their tips follow the centerline on the same display plane as Ribbon Vector, with the last tip at the active gate. They remain visible while the target switches from the setup point to the gate and disappear when the gate is scored or the attempt ends. `AirshowEntryPresentation.cs` uses the same chevron shape as the start approach.

## UX03 — First balloon and practice shot

The B1 center moved 15 units toward the reference shot origin to `(143.629, 78, -965.613)`. The minimum distance to the full reference centerline is 29.16 units, leaving 10.16 units between the full-size balloon and the effective corridor. The 15-, 20- and 25-unit variants all produced B1 hits in the cruise probe. The 15-unit variant offers the widest clearance of the three with the same measured aiming envelope.

The 16:9 Play Mode camera projection put the selected B1 inside a 5% viewport inset at 80% scale by 0.99 s, compared with 1.09 s at the previous position. With the nose within 5° and center distance within 140 units, the cruise opportunity measured from 1.12 to 1.71 s. The scoring cruise pulse launched around 1.21 s. After 0.20 s of W, the probe hit with a settled shot around 1.46 s. A shot issued earlier in that W probe missed. These are geometry and projectile checks, and reaction time requires manual flight.

GO clears pre-start pulse, feedback and cooldown before processing a new shot. Batch Play Mode confirmed immediate readiness, a fresh scoring launch and no carryover from the active practice pulse. F7 scored B1 and −2 s. F8 stayed at 93/93 in 40.0451 s. Updated `AirshowExhibition.cs`, the F7 comment in `Mission05Airshow.cs`, and the B1 entry in `mission05-balloons.json` and `StaircaseBalloons.bytes`.

## UX04 — Time and result

The existing HUD and Tab panel show actual time while flying, with a separate outside-time penalty, balloon bonus and OUT ×3 warning. At FINISH they promote the adjusted result and keep the three inputs visible. Batch Play Mode held the live clock above zero when F7's adjusted time was clamped, checked monotonic progression and matched the pre-UX04 scores of 24.3918 s on cruise and 22.5596 s with W and shots. The mixed-penalty finish gave 39.8256 + 2.4 − 14 = 28.2256 s. R reset all score components. Updated `Mission05Airshow.cs`, `AirshowCourse.cs`, `AirshowExhibition.cs` and `TacticalMapView.cs`.

## UX05 — Quick retry in the editor

F6 with Mission Cheats enabled starts an ordinary, aligned cruise approach 100 units before entry. At 70 units/s the player gets about 1.43 s before the gate. The same attempt reset used for R restores flight and camera, score, fuel, navigation, balloons and the exhibition weapon. The crossing still triggers GO. R keeps its existing runway or Skip Takeoff path. F6 is scoped to the M05 editor code in `Mission05Airshow.cs`.

Batch Play Mode invoked the handlers directly. It reset from the runway, a live pre-GO practice pulse, an active show with a hit, outside time, recovery marker and spent fuel, from FINISH, and from running QA. Consecutive quick retries each produced a single normal GO with no carried-over state. Both settings of Skip Takeoff were exercised with the ordinary restart handler. Focused F6/R keystrokes are part of manual acceptance.

## UX pass regression and manual acceptance

The final isolated Unity 6000.6.10f1 batch run compiled the saved M05 and passed UX01–UX05. The ordinary scripted takeoff lasted 4.70 s. An input pilot took 7.78 s to align and cross GO and finished 93/93 in 38.4343 s with 0/8 and no penalty. F8 stayed at 40.0451 s with the same clean result. A switched W/S/LMB run finished with seven hits in 36.5596 s, yielding 22.5596 s. The deliberate mid-route detour with seven hits recovered and finished at 39.8256 s actual, 1.2000 s outside, and 28.2256 s adjusted. F7 confirmed B1 and −2 s. The local log is `Library/M05-UX-Review/UX-final.log`.

The input pilot and direct handler checks establish technical behavior before SERVICE04. The user accepted the overall gameplay; retain the following manual scenarios for regression, not as a new acceptance blocker. Disable Skip Airshow for these checks.

1. Disable Skip Takeoff, press W, and fly an angled entry and a correct retry. Check the alignment prompt and a single GO.
2. Miss an early and a late gate by enough to cross the plane outside the permitted width. Use the screen marker, radar and Tab to return. Check an edge touch during an ordinary turn and fire LMB while the marker is active.
3. Fire a practice pulse just before GO. Try B1 at cruise and after a short W, judge when it becomes readable, and finish once with 0/8 and again with hits and a penalty. Read the resulting breakdown.
4. With Mission Cheats enabled, press F6 before GO, during active recovery, after FINISH, and twice in succession. Verify the approach and use R to confirm the normal reset. From a fresh approach, try F7 and F8.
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

The user found the holographic boundaries too hard to read in turns and chose Ribbon Vector as Good Enough for M05. The experiment is preserved in Git (`b0397bd`). The saved M05 again uses Ribbon Vector for the approach reveal and show. AirshowSandbox keeps its existing comparison modes. Further visual polish is deferred.

Unity Play Mode confirmed Ribbon Vector, the staged reveal, GO and a 93/93 reference run with zero penalty. The restored runtime and shader files match the accepted AS05b revision.

## AS06b — accepted

User accepted the restored Ribbon Vector as Good Enough, including complex turns. Do not reopen the visualization work during this polish pass.

## AS07a/b — combined show pulse

M05 opts into a flight-time weapon with a fixed 400 units/s display pulse, unchanged 135 range from the muzzle, 36 sight, 5.5 balloon radius, 2 s cooldown, and 2 s credit. The sight and LMB work from either takeoff handover until failure/retry, including free flight after FINISH. The common WeaponHud displays LMB SHOW PULSE and its real readiness in the same primary slot as AC01; RMB remains EMPTY. The top-left panel retains course and hit feedback, not a second cooldown display. A pulse has a fixed world-space direction from the nose, a short bright core/tapered tail, swept nearest-balloon contact, launch/pop sounds and existing confetti. No homing, gravity, damage to combat actors or changes to the eight positions. Only a shot both launched and arriving during the timed course can pop a balloon. Course completion freezes the score and hides the remaining balloons, but practice shots still work. Pause freezes projectile movement/cooldown and audio. Retry clears the pulse and feedback and restores all balloons; failure hides the exhibition. The lab remains on its original hitscan and course-time clock.

Manual acceptance: check both launch paths, fire twice during approach (course time remains zero, no credit), open Tab during flight/reload, confirm resume, fire in the course, and verify post-finish practice cannot change the result. R during flight/reload clears the shot and restores readiness. F7 fires at 1.478 s and simulates ordinary pulse travel until the manual handover at ~1.95 s after AS08a; expected B1 hit around 1.80 s. F8 remains 93/93, about 40.0451 s, zero penalty and 0/8. Compare AirshowSandbox to the old hitscan baseline. Check the shared primary slot, green-ready/orange-reload fill, ground/failed state, pause and R; then retain those checks for AS09. User accepted the pulse effect; no visual changes in this follow-up. Run Air Combat > Missions > Audit Shared Settings (open scene). Static review of be919959 found the shared player, camera, lighting, engine profile, HUD and map intact, with no flight/camera tuning overrides. The authored camera clearance is scene-specific, as in M04. M05-specific GO and pulse sounds honor shared listener pause. Unity verification of this HUD/audit change is pending.

## AS08a — separate M05 balloon layout (accepted)

The M05 layout is authored in `Tools/Airshow/AIRSHOW05/03-staircase/mission05-balloons.json` and committed byte-identically as the existing serialized `StaircaseBalloons.bytes`. The old `balloons.json` stays the lab layout. AS03 authoring reads the M05 file; no authoring run or scene regeneration is needed for this patch.

Static geometry check against the committed 5152 Staircase reference samples: every balloon center is at least 32.23 units from the **entire** flight centerline (not only the current section). With the 13.5 effective half-width and 5.5 radius, the minimum geometric gap is 13.23 units. B1/B2/B5 have unmodified-reference ray hits; B3/B4/B6/B7/B8 ask for a modest approximately 6-degree correction, then return to the corridor. The aim windows for corrected targets are geometric opportunities with up to 11 degrees of heading correction, not proven controller-driven playthroughs. Impact times use the accepted 400 u/s projectile, 7.3 nose offset and 5.5 radius; corrected shots assume the nose is aimed at the target. An approximate 16:9 camera projection (pitch 50, orthographic size 80, cruise lead 57.6) was used to favor visible opportunities; actual smoothing, input and aspect-ratio feel still need Unity review.

| Target | Centerline clearance | Aim type | Reference firing opportunity | AS08b reveal after completed gates |
| --- | ---: | --- | --- | ---: |
| B1 | 33.27 | Direct | 1.353–1.944 s | 1 |
| B2 | 32.23 | Direct | 5.284–6.351 s | 7 |
| B3 | 32.41 | Left ~6° | 10.218–11.320 s | 19 |
| B4 | 34.11 | Right ~6° | 15.687–16.621 s | 32 |
| B5 | 33.81 | Direct | 21.166–22.181 s | 44 |
| B6 | 34.43 | Right ~6° | 26.057–27.064 s | 56 |
| B7 | 34.35 | Left ~6° | 31.127–32.129 s | 68 |
| B8 | 33.88 | Right ~6° | 35.953–37.075 s | 78 |

`revealAfterGates` is the ordered-progress threshold used by AS08b, not a timer or proximity trigger. AS08b tuning: shorten the original lead to the first firing opportunity by approximately one third (two gates later for B2–B8, one gate later for B1). Later targets unlock about four gates before the first reference opportunity; B1 starts inflating after gate 1. Inflation duration is unchanged. Recheck visibility/lead during manual play, especially the first target at boost speed.

QA: F7 fires B1 using the existing 1.478 s threshold (reference sample ~1.486 s), estimated impact ~1.80 s; extend the automatic probe to 1.95 s so the real swept pulse has time to hit before releasing to manual. Expect 1/8 and -2 s; F8 remains 93/93, zero penalty and 0/8. Manually fly the entire show and try small yaw corrections, especially B7/B8 after the sharp turns. Check clearance from adjacent ribbons, visibility, pause and R. User accepted the layout; preserve these coordinates and verify F7/F8 again in AS08b/AS09.

## AS08b — staged balloon appearance (review)

M05 starts with all eight balloons hidden and non-hittable. The targets unlock after 1, 7, 19, 32, 44, 56, 68 and 78 completed ordered gates. Unlock depends exclusively on `course.Started` and `course.NextSection`, never proximity, elapsed course time or shooting prior balloons. An unlocked balloon starts at 12% scale, grows to 108% in 0.56 s, then settles to 100% by 0.8 s. The existing sphere and knot scale together; swept pulse collision uses the displayed envelope radius at the start of each simulation step. A pulse cannot hit a hidden target retroactively on its reveal step. Previously revealed, unpopped balloons remain available until FINISH. No position, pulse tuning, camera, scoring or scene changes. The original lab retains immediate full-size targets and hitscan.

Manual review: normal/skip takeoff and pre-entry practice shots show no balloons; GO starts the course; crossing the first gate reveals B1. Stop advancing gates and fly toward a future balloon location: no new balloon unlocks. Return and advance the ordered gates; watch the next balloons appear well ahead of the firing window. Tab freezes the inflation and pulse; R clears all reveal/scale/hit state, including mid-inflation and after a pop. FINISH hides all targets and freezes the result. F7 should still hit B1 around 1.80 s (check inflation after the new gate-1 reveal) and release at 1.95 s; F8 should remain 93/93, zero penalty and 0/8. Check high-speed approach visibility manually, especially B1. Runtime verification pending; AS09 is next after user approval.
