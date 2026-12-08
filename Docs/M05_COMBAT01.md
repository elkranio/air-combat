# M05 COMBAT01 — first mixed wave

**SEA01 supersedes the original spawn distance and map limits below.** User cleared this first wave but reported insufficient timing margin. See [SEA01](M05_SEA01.md) for current offshore tuning and rebake.

User confirmed the full and F9-skipped LIFECYCLE01 opening. This atom adds only the first playable combat beat; no Moray, later waves, map expansion or real checkpoint. Existing scene is edited by `AirCombat.M05CombatAuthoring.Install` after compilation (asset bindings only, no regeneration). First installation enables `Start After Atlas` on Mission05Airshow; subsequent calls preserve the flag. Play/R starts at a deterministic sample of the actual Atlas departure pose, with show/story explicitly skipped; F6 still retries the real show. Disable the flag for the full loop. Debug start takes priority over Skip Airshow/Skip Takeoff. Actual release and debug release enter the same combat wave.

## First pass tuning

- Three existing Gauss fighters (accepted HarrierFlight and DominionGaussTrial, cue range .65 camera width, no balance edits). Three bomber-livery Harriers in a separate trio, moving directly toward the current runway center; no attack/pursuit code on bombers.
- Both trios are already airborne on manual release. Current carrier is beyond playable bounds; use the authored carrier-side direction (currently 2650,200 XZ), runway-relative spawn distances 2800/2350, lateral spacing 110. This is a staged arcade entry, not actual takeoff. Inspector values are provisional. Bomber speed .82 player cruise, arrival radius 110 Unity units, 20 HP per enemy, same one-shot Gauss baseline. Any living bomber entering arrival circle is immediate failure; destroyed bombers never count. No fabricated bombing effects yet. Both trios destroyed = wave cleared, free flight for now, not mission victory.
- LMB actual Gauss, RMB existing BOMB03 (ground-only); no invented air-to-air bomb damage. Use the common two-slot HUD and ring at the sandbox Gauss aim distance. Show pulse remains separately owned before FINISH. Rearm before release on normal editor story, input only after manual handoff. No new weapons or shared prefab changes.
- Radar registration and collision/HP use the accepted sandbox path. R clears actors, cues, weapon projectiles and counts. Destruction uses sandbox immediate disappearance; wreck art deferred. Tab pauses the wave. Objectives display two live counters, and the runway failure uses existing M05 fail/retry.

## Local checks

1. Exit Play, compile, run installer, Play: six contacts, two liveries, Gauss/Bomb HUD and LMB/RMB behavior. R repeats identical starting pose/formation. Tab freezes movement and cooldowns. Test F6 actual show retry.
2. Shoot bombers/fighters, check 0/3 through 3/3 counters and live radar. Ignore bombers to verify arrival failure; kill all three to verify no false failure. Destroy all six for wave cleared. Player loss and R clear all previous actors/rounds.
3. Uncheck Start After Atlas, play through show/docking/cutscene/release (normal/F9); check show score unchanged and actual loadout on release, no pre-release enemies, no duplicate waves. Restore flag for iteration. Unity compile/runtime, balance and visual acceptance pending.
