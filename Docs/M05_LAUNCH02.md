# M05 LAUNCH02 — second wave integration

2026-12-08 | Master `b39e0f5f413f31dacd61d1f4e2ad80cfe92178cb`. User accepted LAUNCH01, pushed installed HANGAR01. Code patch; local Unity compile and combined playtest pending. No scene rebake, installer or asset changes.

## Behavior

- M05 Inspector `secondWaveDelay = 35` uses the existing checkpoint combat age, not a second clock or real time. At Begin validate all six A2 hangar and lift sockets and the staging/holding positions against operation bounds; no reinforcements before the trigger. Normal and debug Start After Atlas share this path.
- `M05CarrierLaunch` ports the accepted LAUNCH01 pose/schedule to the actual A2 ship in local coordinates; no cutaway, camera or input takeover. Four fighters and two bombers start under the actual roof, taxi onto the lowered lift, rise, form an asymmetric group in the air, and depart. Bombers rise one at a time after the fighter departure. The sandbox remains an independent visual reference; timings are duplicated from its accepted defaults for this first integration, not a live link to sandbox Inspector tuning.
- Same roots transfer to `M05CombatWave` after one second of airborne acceleration (existing motors start at cruise). Preserve world pose and ship departure heading; existing AI subsequently steers toward the player or runway. No immediate heading snap, fresh visual spawn or rearm. Fighters transfer together, bombers independently. Live HP, radar, weapons and objectives use the existing paths. Pre-handoff actors are visual only and cannot yet be damaged; this is intentionally the next atom.
- Total objectives from combat start: 7 fighters, 5 bombers, 4 Moray. Any living bomber reaching the runway arrival circle still fails the mission. `WAVE CLEARED` requires all totals. Original first-wave formation, movement and phase tuning are unchanged. Moray zones remain tied to first-wave survivors only; no extra Moray or new attacks.
- Tab pauses the same mission tick. R/failure/disable dispose untransferred staging roots, remove transferred combat actors via existing cleanup and restore the lift pose. No second-wave replay on the same attempt. Console logs planned departure times and actual combat-clock handoffs.

**Baseline note:** saved master M05 serializes `morayHuntSpeedRatio: 1.25`, `morayHuntTurnRate: 315`, and `morayAttackCommitRange: 80`, overriding the MORAY06 code defaults of 1.75/440. This patch leaves those scene values untouched to preserve the tested encounter. Check the Begin log and change only if the intended playtest baseline differs.

## Analytical default timeline

| Event | Checkpoint seconds |
| --- | ---: |
| Start hangar sequence | 35.00 |
| Six parked on lift | 43.31 |
| Deck ready | 46.16 |
| Four fighters depart | 53.24 |
| Four fighters hand off to AI | 54.24 |
| First bomber airborne / AI | 55.14 / 56.14 |
| Second bomber airborne / AI | 56.34 / 57.34 |

These are pose milestones, not first enemy contact or bomber arrival estimates. Actual distance and steering after handoff determine gameplay. Existing ship heading is retained, so aircraft may turn back toward the runway after launch.

## Local acceptance

Apply/check patch and compile. Open existing Mission05_Airshow, Start After Atlas, Play. Verify log shows 35s, totals 7/5/4, no premature clear after the first 3+3. Use Tab near 35s and during lift movement, then unpause. Watch the carrier on a separate invulnerable test; verify real roof occlusion and taxi, lift and vertical departure, no duplicate visual at handoff, four fighter radar contacts together and two bomber contacts separately. Check normal and debug release, R before/during/after launch, failure during launch, and actual bomber runway failure. Compare sustained pressure with the previous deliberate ~60s air-target clear. Verify all six reinforcements can be destroyed once handed off. No local Unity execution by patch author.

Next: make exposed pre-handoff actors damageable, preserve missing slot identity and release with survivors, count destroyed slots once and avoid respawns or blocked formation; then carrier PVO. Do not treat visual-only staging as finished gameplay. No further waves in this atom.
