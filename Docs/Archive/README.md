# Historical archive — read only on demand

## 2026-12-11 context cleanup
All 92 retired documents/local SVGs remain byte-identical in [pre-cleanup Docs snapshot](https://github.com/elkranio/air-combat/tree/c969e9f71c64fc80d1a1a3b04873646dd03eab7c/Docs), commit c969e9f71c64fc80d1a1a3b04873646dd03eab7c. No scene, asset, generator or gameplay changes in this cleanup. Recover a specific file with git show c969e9f71c64fc80d1a1a3b04873646dd03eab7c:Docs/<filename> (not a wholesale restore). Prior experiments and diagrams are not current contracts; never read this snapshot automatically. Keep reusable faction SVGs and the machine-readable M01 layout JSON in the active tree.

Retired files: CANYON01.md, CANYON01B.md, DC03b.md, M01RIDGE_ART01.md, M01RIDGE_ART02.md, M01RIDGE_ART03.md, M01RIDGE_LAYOUT01.md, M01_MOUNTAIN_CHUNK01.md, M01_MOUNTAIN_CHUNK02.md, M01_MOUNTAIN_CHUNK02A.md, M01_MOUNTAIN_CHUNK02B.md, M01_MOUNTAIN_CHUNK02C.md, M01_MOUNTAIN_CHUNK02D.md, M01_MOUNTAIN_CHUNK02E.md, M01_MOUNTAIN_CHUNK02F.md, M01_MOUNTAIN_CHUNK02G.md, M01_MOUNTAIN_CHUNK02G2.md, M01_MOUNTAIN_CHUNK05_06.md, M01_MOUNTAIN_CHUNK07_08.md, M01_RIDGE_LAYOUT_CORRECT01.svg, M01_RIDGE_LAYOUT_PLAN01.md, M01_RIDGE_LAYOUT_PLAN01.svg, M01_RIDGE_NORTH_COMPLETE.md, M01_TERRAIN01.md, M01_TERRAIN02.md, M04_LAYOUT02.svg, M05_CARRIERAA01.md, M05_LAUNCH01.md, M05_MORAY01.md, M05_MORAY02.md, M05_MORAY03.md, M05_MORAY05_TASK.md, M05_MORAY06.md, M05_STRIKE01.md, M05_STRIKEART01.md, MISSION_01_ROCK_LAYOUT_V3.svg, MISSION_02_TOPOLOGY_V03.svg, RIDGE01.md, RIDGE02.md, RIDGE03.md, RIDGE04.md, RIDGE05.md, RIDGE06.md, RIDGE07.md, RIDGE08.md, RIDGE09.md, RIDGE10.md, RIDGE11.md, RIDGE_POLISH01.md, RIDGE_POLISH02.md, RIDGE_POLISH03.md, RIDGE_POLISH04.md, ROCK01.md, ROCK02A.md, ROCK02B.md, ROCK03A.md, ROCK03B.md, ROCK03B2.md, ROCK03B3.md, ROCK03C.md, ROCK03D.md, ROCK04.md, ROCK05.md, ROCK05B.md, ROCK05C.md, ROCK06.md, ROCK_CLEAN01.md, SERVICE01.md, SERVICE02.md, SERVICE03.md, VISUAL01.md, VISUAL02.md, VISUAL03.md, VISUAL04.md, VISUAL05.md, VISUAL06.md, VISUAL07.md, VISUAL08.md, VISUAL09.md, VISUAL10.md, VISUAL11.md, VISUAL12.md, VISUAL13.md, VISUAL14.md, WALL01.md, WALL02.md, WALL02B.md, WALL03.md, WALL04.md, WALL08G_SECONDARY_RELIEF.svg, WRECK01.md, WRECK02.md.

# Historical archive

- [WALL08J approved pre-cleanup checkpoint](https://github.com/elkranio/air-combat/tree/39bedfcbd26e39d1f56afadc1c67e193c7d4b436) — all WALL01–J scenes, meshes, authoring code, baked data and prior docs. Tag `WALL08J_APPROVED_PRE_CLEANUP`. Recover historical experiments only in a separate checkout; [CLIFF_LOCK01](../CLIFF_LOCK01.md) is the active contract.

- [Pre-refresh full handoff, WALL04RF](https://github.com/elkranio/air-combat/blob/3a8bf6a64f56a46cddb49717e973a83fd63e1ea2/HANDOFF.md) — 73 KB of prior atoms, including rejected and retired trials; not a resume checklist.
- [Rejected WALL05/A/B snapshot](https://github.com/elkranio/air-combat/commit/4852b35cef21dcc5d7d50e013f8781fc74f80b10) — cap/compression/visual crown experiment. Do not restore its scene or installer. WALL04RF is historical; current reference is [WALL08J](../CLIFF_LOCK01.md).
Active docs describe the current baseline, not every intermediate installer. Retired notes remain in Git; do not rerun their setup steps on current scenes.

- [Pre-CLEAN-JDAM07 snapshot](https://github.com/elkranio/air-combat/tree/a3932952b109dda76a982c118ef42784eef27b63): Jackal/Viper V1+ visual logs, water study, old ArtLab/mission authoring and JDAM05 baseline. Local JDAM06 warning patch is also superseded; it is not current behavior.


- [Pre-DOC02 snapshot, 2026-11-27](https://github.com/elkranio/air-combat/tree/dbbb8a1b7a56d3836f7d17a5ec57ab45ca8d62ad/Docs): complete M02 convoy/depot/Carryall/cargo/terrain/audio atom notes and IN01/IN02 initial authoring, exact historical values and validation. Root docs also preserved at [same commit](https://github.com/elkranio/air-combat/tree/dbbb8a1b7a56d3836f7d17a5ec57ab45ca8d62ad).
- [Pre-DOC01 CLEAN-04 snapshot](https://github.com/elkranio/air-combat/tree/8134ba9afa1297c75f0ed30101661be9a9759e14/Docs): previous M01, terrain, art, cleanup/refactor milestones and atom logs.
- [Pre-CLEANUP-03 archive](https://github.com/elkranio/air-combat/tree/8bfbbb7698879b4809812894a5c7ebaba6c623fd/Docs/Archive): earlier history.
- Retained conceptual references: [art direction](ART_DIRECTION.md), [base design](BASE_DESIGN.md), [airfield design](AIRFIELD_B1E.md). Not current installation instructions.

Current: [README](../../README.md), [handoff](../../HANDOFF.md), [M01](../MISSION_01.md), [M02](../MISSION_02.md), [M03 design](../MISSION_03.md), [IN02](../IN_02_INTERCEPTOR_PASS.md).

- [Pre-AUTHORING_CLEANUP02 snapshot](https://github.com/elkranio/air-combat/tree/786e898c7dd75a0f4103b4ad24ef97c24eb850fa) — retired MASSIF scene/map/authoring chain, including lighting and shoulder experiments. Restore in a separate checkout only; retained art and generators are not a reinstall queue. See [cleanup](../AUTHORING_CLEANUP02.md).
