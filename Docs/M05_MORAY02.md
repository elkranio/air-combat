# M05 MORAY02 — live reserve actors

**Superseded in M05 by [MORAY03](M05_MORAY03.md) for hunt range, land waiting and debug contact reach.** The original allocation, actor and cycle baseline below remains historical.

User accepted the MORAY01 lateral allocation as a first pass; while closing with the fighter group, Moray can end up behind Lynx. Keep that default. Exit Play, compile, run `AirCombat.M05CombatAuthoring.InstallMoray()` via delayCall; it only binds the existing Moray prefab to the saved M05, preserves settings and refuses dirty scenes. No regeneration or rebake required (normal auto-map may refresh the fingerprint).

- The two pairs use the existing one-shot reserve and fixed slot identity. Allocation spawns each actor once; death cannot respawn it. Carrier fallback remains part of the four-unit budget. M05 drives existing SUB10 unit and round code through a launch delegate; no second session, bomb launcher or input source. Existing sandbox overload, movement and reveal timing remain unchanged. Preserve SUB10 tuning and surfaced BOMB03 damage. No fighter/bomber retuning.
- Deep reserve reveal defaults to 1.25s: hidden art, no radar, no movement or attack. Then ordinary SUB10 patrol visibility and initial slot-staggered cooldown start (1.5 + 2s per slot). No actual deep hull overlay. Normal surface/launch/dive cycle remains unchanged. Live rounds survive boat death; all units/rounds unregister and clear on mission stop, R or teardown. Tab pauses the existing tick.
- `Moray Fore Aft` off: lateral A (default); on: fore/aft B, relative to player heading at trigger. Same candidate fan, min distances and offscreen rules. Both use coast mesh/depth checks, now with extra 12u clearance around the hull. Hidden movement tests each segment through the water and operation boundary, falling back toward home when blocked. No navigation on land; coastline steering is provisional.
- Tab shows range-limited active Moray positions using the same reach rules as radar, hollow submerged glyph or red exposed diamond. Existing debug overlay retains original allocation locations (not current boat positions) and pending circles. Toggle Show Moray Debug off for normal view. Deep reserve is not on ordinary radar/Tab. RADAR01 discovery pings and first-contact dialogue are not in this atom.
- Add third objective Destroy Moray 0/4. The prototype WAVE CLEARED label now means all ten enemies destroyed, not final mission victory. Carrier fallback can remain until player approaches it. Future progression policy is still open.

## Local verification

Play/R with Start After Atlas. Tab initially 0/4; enter either group zone, check two actors after allocation and delayed radar reveal, no immediate shots. Compare A/B in Inspector before Play. Verify surface cycle, bomb kill, no damage while hidden, independent live round after boat death, and no new actor after death. Fly along the coast and check Moray stay in valid water. Resolve both groups including carrier fallback, check four total and no duplicates. Clear all 10 for prototype wave cleared. Verify R during deep/rising/exposed and with rounds airborne, Tab pause, player defeat, normal/F9 opening. No Unity compilation or runtime test performed by patch author.

Next: RADAR01 three short expanding rings per first detected unit, then joint balance. Bomber evasion sandbox and narrative tutorial deferred.
