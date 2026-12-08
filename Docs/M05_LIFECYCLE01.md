# M05-LIFECYCLE01 — rough opening flow

2026-12-08 | Base f1a9860. Editor Play integration, pending local Unity validation. No scene, prefab, art, route, weapon or scoring changes. The accepted C05d storyboard uses editor-only AssetDatabase dependencies; player-build promotion is intentionally deferred. The pre-existing non-editor service path remains available, with cinematic displayed as N/A (EDITOR ONLY), not a fake completed story.

## Flow

W takeoff → ordered Staircase course → FINISH → manual Atlas rendezvous/capture → berth → story hold → automatic C05d combined storyboard → service doors/belly drop/departure → normal flight control. The mission score and balloon credit remain frozen after FINISH. No new combat loadout or combat phase yet.

Atlas closes both doors on reaching the berth. While waiting for the story it freezes its route distance, so the existing straight-time admission check remains valid after the cinematic. The existing exclusive VisualReview pause freezes gameplay; the accepted carrier/coastal storyboard advances with unscaled time. The mission temporarily hides its CombatHUD and objective panel; the review owns the temporary camera/stage and restores them before the mission authorizes release. The release service timer and assisted drop/departure are reused. Capture is disabled after the first completed release in M05 only; AtlasSandbox is still repeatable.

F9 skips the automatic story in Editor Play only, including its cleanup; objective shows SKIPPED and release proceeds. Natural playback shows DONE. F5/F4/F10 manual reviews retain their independent controls outside the automatic story. F5/F12/scrub are ignored during automatic playback; Tab cannot acquire the existing exclusive pause. R cancels the story, releases camera/pause, resets score/Atlas and follows the existing start flags. Missing art or interrupted playback does not authorize release; show FAILED and retry R. The rough storyboard still restores temporary art (no persistent damage or combat actors are created).

## Verify in Unity

1. Both Skip Takeoff and Skip Airshow off: W, finish the real course (or use existing QA replay for the approach/show), capture Atlas. Confirm automatic cutscene starts only at berth, both doors shut, camera switches, score stops changing and Atlas route distance remains fixed.
2. Let the full story run. Verify carrier/coast playback, camera/HUD restore, belly release, normal cruise altitude Y78 and manual control. Wait/reapproach: no second capture. Check objective transitions and frozen show score.
3. Set Skip Airshow in Inspector for faster rendezvous tests; repeat and press F9 during the story. Verify same release path and SKIPPED, not a fabricated score or completion.
4. R during approach, entry, story and departure. Confirm temporary review objects disappear, pause released, HUD restored, doors and phase reset. Check independent F5 review after retry; AtlasSandbox unchanged.
5. Full local compile/Play tests and visual validation not run in patch preparation. Test player-build compilation separately; the automatic story is editor-only for now.

Next: add an Inspector start-at-post-release toggle that also works for R, with a clearly debug/unscored opening. No general checkpoint/save system. Then first combat slice, rearm and bomber role. Do not promote the storyboard to final art or damage state in this atom.
