# M05 CARRIERAA04 — live carrier AA

2026-12-08 | Master `916daae031ca5985037e4c2647235425b2cdc9d8`. User confirms M05 STRIKE03/MORAY08 works without carrier AA and requests integration. Existing M05 scene and all shared art/loadout tuning preserved.

- Use the existing four A2 defense meshes/sockets, DC11 loadout, shared cyclic scheduler and fresh-lock CARRIERAA03 behavior. Default profile is 430u coverage, 3 HP per site, minimum 2.5s between shots, 2s acquisition and .65s pre-launch cue. No new game weapon values.
- Active only from the actual/debug checkpoint handoff. Any living eligible Lynx or SB02 is a candidate; keep the acquired target while eligible and use the accepted nearest-candidate rule for new acquisitions. No additional SB02 priority for carrier AA (Moray priority over sea remains unchanged). Already launched rounds are independent of their source. Only shots at Lynx produce player-local audio/bearing and incoming missile radar warnings; SB02-targeted shots remain visible in the world.
- Runtime sites are registered on the existing radar, can be destroyed by BOMB04, and disappear provisionally. Tab reads each living module's position and circle directly. HUD shows destroyed / four as a supporting optional objective, not a new independent victory condition. Bridge destruction remains the decisive strike outcome. No new carrier attacks or Moray, no mission timing or SB02 change.
- Receivers are allocated once per mission component lifetime, restored and disabled outside the combat attempt. R unregisters/cleans rounds and cues, restores all modules and original bridge; success stops AA immediately and retains final damage until retry. Failure follows the existing encounter cleanup. No scene regeneration.

## Install / test

Compile, stop Play Mode, save unrelated scenes; invoke `AirCombat.M05CombatAuthoring.InstallCarrierAa()` and verify the binding log. Commit saved scene with patch. The existing STRIKE03 installation is required; debug flags are preserved. No new prefab or loadout generation.

1. Start After Atlas; Tab shows four live circles and HUD 0/4. Approach and check red warning / three beeps on Lynx, launch logs and familiar dodge behavior. Bomb one site: only that site's visual, contact and ring disappear; already launched rounds survive. Destroy all four: no new shots.
2. At 110s SB02 spawn as before; with carrier AA alive, confirm actual hits/target loss, fresh acquisitions and no player warning when only SB02 is targeted. Destroy some/all modules before the strike; test the bridge outcome, pending drops and return. Existing Moray priority, hostile bomber arrival and Lynx defeat remain.
3. Tab during lock/flight, R during combat, after failure and after success. No duplicates, stale cues, live shots after success or module damage retained on retry. Re-run CARRIERAA02/03 labs and STRIKEBOMB01; their caller defaults are unchanged.

Patch author checked code and context only; no Unity compilation or Play Mode. Combined difficulty is not accepted until user playtest. Nearest eligible target policy is the provisional mission interpretation of the accepted range-lab rule. Wreck art and finale presentation deferred.
