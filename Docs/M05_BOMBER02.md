# M05 BOMBER02 — shallow evasive flight

2026-12-08 | User reports the SEA01 Gauss-fighter encounter is manageable. Reduce bomber speed by 10% (0.82 x 0.9 = 0.738 of Lynx cruise), then test pursuit with mild evasive steering before introducing Moray.

- The two airborne formations, carrier, 110u runway arrival circle, HP, fighters and weapons are unchanged. Bomber motion stays at fixed cruise altitude and constant speed. Heading follows the runway bearing plus a bounded sinusoidal offset (12 degrees, 5s cycle, phase staggered 120 degrees per bomber). Distance envelope begins at 320u and reaches full strength at 160u; the envelope approaches its target over 0.7s. The offset fades near the runway; no pursuit, reaction to shots or sharp reversals. Continuous yaw limited to 40 degrees/s and subtle visual bank capped at 12 degrees. Arrival checks the actual movement segment against the circle. ETA log is the straight-line baseline, not a deadline timer. All settings reset deterministically on R. Setting Bomber Evasion Angle to zero disables the evasive offset for comparison; speed ratio is independently adjustable.
- Inspector defaults and the existing saved mission are updated. No scene regeneration or rebake needed for this behavior-only change (normal auto-map bake may refresh due to the scene fingerprint). Save unrelated scene edits and exit Play before applying; reload the saved scene after compile. No new combat logic in M01-M04.

## Local acceptance

Play/R with Start After Atlas. Observe straight flight at range, smoothly increasing weave as Lynx approaches and return to direct flight when Lynx leaves. Verify the three do not weave in sync, stay on the flight plane, point along actual velocity and do not orbit the runway. Compare evasion angle 0 vs 12 in Inspector (edit mode, next Play). Check actual arrival failure, all-six clear, Tab heading/contact snapshots and repeatability on R. Unity compile/runtime and subjective tuning pending.

## Agreed next atoms (not implemented here)

1. MORAY01: independent moving 400u (initial) circles centered on living members of fighter/bomber groups, one-shot each, each with a two-Moray reserve. If group is destroyed before trigger, or suitable water is unavailable at trigger, allocate its pair to carrier defense. Total four Moray for the first wave; no lost budget or duplicate allocation. Debug zone visualization for testing.
2. MORAY02: integrate accepted SUB10 AI without weapon/cooldown rebalance. Place pair laterally relative to Lynx heading first; Inspector A/B fore/aft alternative. Water/depth and operation-bound checks, separation and off-screen preference; avoid immediate attack. Hidden deep reserve becomes detectable as it enters active patrol state. Never spawn onto land. Carrier fallback remains part of the four-unit budget.
3. RADAR01: each newly detected Moray gets three brief, local, expanding/fading rings, once per actor, not each resurfacing. No permanent overlay; first-discovery radio dialogue and vulnerability teaching deferred to narrative/UX polish.
4. Joint playtest 3 fighters + 3 bombers + 4 Moray; assess priority, time margin and bomb usefulness before later waves. Dynamic map reveal and checkpoint system remain separate.
