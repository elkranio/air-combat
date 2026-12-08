# M05 STRIKE03 / MORAY08 — friendly sortie in the mission

2026-12-08 | User requests direct integration after STRIKEBOMB01. No separate full-sortie lab or final art pass. Existing M05 combat clock is the only sortie clock.

User confirms the complete M05 sortie works with AA disabled. The subsequent [CARRIERAA04](M05_CARRIERAA04.md) atom installs the existing live DC11 AA in M05; the rules below describe the preceding AA-off baseline.

- At checkpoint 110.0s spawn two SB02 at cruise altitude, centered around the authored runway marker with the accepted two-second in-air separation. No runway roll or landing choreography. Keep one HP, existing sandbox hitbox, cruise/exit 90% and attack 50% of Lynx cruise, accepted approach and internal release marker. Each drops once; after release a provisional visual half-turn and straight home leg remove a survivor over the airfield.
- Reuse the accepted STRIKEBOMB01 fixed visual clip, independent detached props and runtime island wreck. First impact changes the bridge; later impact is redundant. No shared asset mutation or changes to BOMB04, hostile waves, carrier position or Moray tuning. Carrier AA remains sandbox-only pending the next integration pass.
- Each living Moray selects a living SB02 over actual water, using that target's position, actual frame velocity and health. Keep the current ally while eligible; otherwise choose another or revert to Lynx. Apply to the return leg too. Detached Moray rounds retain their original target; returned aircraft no longer receive new attacks. Existing reveal, hunt, launch, cooldown and reserve allocation remain unchanged.
- Terminal result after both allies resolve (returned or down) and all detached bombs finish: destroyed bridge = success, intact = failure. Both allies lost after a successful drop is explicitly success. A pending drop must not cause premature failure. Existing Lynx loss and hostile bomber arrival remain independent failure gates. Success freezes mission progress and player input and retains the bridge wreck; R restores it. No results card or persistent checkpoint added.
- HUD: launch countdown, friendly returned/lost counts and bridge objective. Tab: cyan SB02 arrows, strike status, existing pause/geometry. No hostile radar registration for friendly units. No forced spectator camera.

## Install / local acceptance

Compile, exit Play Mode and save unrelated dirty scenes. Invoke `AirCombat.M05CombatAuthoring.InstallStrike()`; it binds SB02 on the existing M05 scene, preserving inspector flags and saved geometry. Commit the scene binding with this patch. Start After Atlas for fast review or test the full show/story handoff.

1. At checkpoint 109s no SB02; at 110s exactly one pair spawns. Tab pauses the clock; R clears actors, damage, props, priority and result. Test normal and debug starts.
2. Observe each ally cross actual beach into sea. Console records SEA ENTRY and MORAY08 PRIORITY for every living Moray; only an eligible over-water ally gets priority. Check player remains a fallback before/after sea eligibility. Kill a target or watch it return to land; existing detached rounds do not switch targets. Test original SUB10 unchanged.
3. Check one and two successful drops; destruction is a single event and bridge remains visibly wrecked. Both down before release => failure. Both down after release with a pending bomb => wait, then success if the bridge is destroyed. One or both returning => success after resolution. Preserve original player/airfield failures. Verify Tab and HUD and R after success/failure.
4. Re-run STRIKEBOMB01 and CARRIERAA03 labs; no changes to their tuning. Full Unity compile/Play and human balance review not performed by patch author. Return turn, disappearance radius and over-airfield spawn separation are provisional presentation decisions. Next: live carrier AA integration, combined pacing and final lifecycle/polish.
