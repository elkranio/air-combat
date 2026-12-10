# Mountain workflow — three distinct classes

2026-12-11 | User clarification: WALL08J completed only one of three mountain tasks, not the entire terrain-art program.

| Class | Purpose and biome | State |
| --- | --- | --- |
| WALL / monolithic cliff masses | Hard rock walls, principally desert; source language for later trench banks | WALL08J approved and permanently locked |
| RIDGE / natural mountain separators (working name) | Hard geographic map dividers, green and snow biomes; more triangular ridge-like masses | Next active art task, not yet designed/approved |
| CANYON / authored flight routes | Winding/narrow passes between independently shaped rock walls; likely desert Phase 02 | Parked until Phase 01 external playtest and decision to proceed |

## Next: natural mountain separators (RIDGE01, working name)

Mountains are impassable map dividers, not just decoration or substitutes for AA. The user expects a more triangular mountain silhouette suited to green/snow biomes; do not force desert WALL forms into Phase 01 or create trench missions in green just to reuse them. Green separator approval comes before M01PROD05; a snow treatment can share the language but is not a requirement for the first study. Exact dimensions, crest layout, slope/profile, palette, count of variants and scene names remain to be decided in the art pass.

Reuse technical lessons from WALL, not the desert silhouette: offline/editor-baked closed geometry, large coherent facets, purposeful irregularity, no noisy tessellation, readable shape at the actual fixed north-up camera, no fictitious collision proxy. Preserve Y78 flight barrier, verify the flight-plane footprint and clear routes rather than relying on the apparent visual slope. Real projectile/flight/map/warning inputs must agree. Keep the original F ground and CL06 banks read-only; separate ground, mountain and forest contracts. Use independent asset paths and a separate review sandbox; no changes to campaign, camera, global lighting, URP or locked references during art comparison. Props not a prerequisite. Test from all relevant bearings at flight scale and verify topology/contact/cache locally; no performance claim without measurements. Once approved, integrate derived separator geometry and actual closed-obstacle wreck contact in original M01 under PROD05; PROD06 regression/profile follows.

## Permanent WALL08J reference — desert wall class only

The user accepted the full WALL08J massif on 2026-12-11. **[CLIFF_LOCK01](CLIFF_LOCK01.md) is the authoritative detailed WALL workflow and immutable art/technical contract.** Read it before terrain tasks. No more WALL design iterations or mandatory plateau props. Open `Assets/_Project/Scenes/Sandboxes/Wall08JFullMassifSandbox.unity` directly; do not regenerate, move, delete or resave. Keep original mesh/text/GUIDs and live dependencies. Do not bypass its guard or pinned verification. Optional late props may decorate derived assets only. New separator and canyon classes do not reopen this lock.

The complete earlier workflow, all saved intermediate scenes and old authoring tools remain recoverable in the [pre-cleanup checkpoint](https://github.com/elkranio/air-combat/tree/39bedfcbd26e39d1f56afadc1c67e193c7d4b436), tag `WALL08J_APPROVED_PRE_CLEANUP`. Historical instructions are not current tasks. No old experiments are to be regenerated into Assets. The canonical baked files and reproducible Python generators remain in the repository. See [archive](Archive/README.md).

## Future canyon routes

Phase 02 (M06–M10, Black Ops / surgical arcade operations, likely desert): [Dominion extraction installation and variable canyon hazards](FUTURE_MISSIONS.md) is the full user concept. Author winding paired banks using the WALL language, not mirrored copies or a literal paste of the exemplar. No new canyon geometry, dynamic hazards, multi-designation weapon or mission now. The phase begins only after the external playtest and decision to proceed.
