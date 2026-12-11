# Air Combat

Unity 6000.6.10f1 / URP / Input System. Stylized top-down arcade jet combat: responsive flight, readable threats, tactical sorties and authored missions. Gameplay before simulation realism.

**Start here: [AGENTS.md](AGENTS.md) + [HANDOFF.md](HANDOFF.md).** Read other docs only for the current task; this README is an optional index, not a third startup file. Read headings/ranges before full topic documents; never recursively load Docs or raw geometry. M01–M05 form Phase 01, the prototype Good Enough first act. Active task: [Phase 01 visual polish and playtest preparation](Docs/PHASE01_POLISH.md). Desert wall geometry is [locked at WALL08J](Docs/CLIFF_LOCK01.md); the [natural green mountain separator baseline is accepted](Docs/RIDGE_ACCEPT01.md), with optional derived polish and technical acceptance before M01PROD05. Phase 02 Black Ops and canyon routes are [parked ideas](Docs/FUTURE_MISSIONS.md) until external playtest and go/no-go.

## Open and play

Open the existing project in Unity Hub. Never regenerate authored scenes. Build Settings currently contain M01 and CombatSandbox only; a full five-mission player build is a finishing task.

| Scene under `Assets/_Project/Scenes/` | Current use |
| --- | --- |
| `Sandboxes/CombatSandbox.unity` | Isolated combat and weapon tests; choose the required mode in Inspector. R retries. |
| `Missions/Mission01_FirstSortie.unity` | Lynx, three Watchers, optional Overlord, six Pickets, RTB/assisted landing. Turn off mission debug shortcuts for normal play. |
| `Missions/Mission02_ConvoyInterdiction.unity` | Lynx, six mobile Pickets, two Wardens, C1/C2 optional cargo evacuation. Saved Base Assault Trial is OFF. |
| `Missions/Mission03_SparrowInterception.unity` | Lynx, two Sparrow waves, two Wardens and optional Overlord-triggered interceptor pair; test landing only. |
| `Missions/Mission04_BridgeOperation.unity` | Seven Barracuda, Jackal/Bastion pressure, Flamingo/bridge, evacuation and assisted RTB prototype. Final results and set-piece art remain pending. |
| `Missions/Mission05_Airshow.unity` | Airshow, Atlas, carrier battle and friendly strike prototype. |
| `Polish/Phase01_Airfield_Locked.unity` | Approved static visual reference (Daylight Clear), not a mission. |
| `Polish/Phase01_Airfield_Working.unity` | Historical editable A/B source. |
| `Sandboxes/Wall08JFullMassifSandbox.unity` | Permanent approved cliff flight reference. Open only; never edit, delete, move or regenerate. |
| `Sandboxes/OperationsSandbox.unity` | Paired aircraft departure/recovery and airfield operations trial. |

ArtLab is a separate visual study at `Assets/_Project/ArtLab/ArtLab_HighEndLowPoly.unity`; see its [README](Assets/_Project/ArtLab/README.md). It is not a campaign scene.

| Input | Action |
| --- | --- |
| A/D | Steer |
| W / S | Afterburner / tight turn (shared fuel); W starts scripted takeoff in campaign |
| LMB / RMB | Equipped primary / secondary (AC01, AAM, NURS, BOMB03 or Gauss as configured; JDAM remains a sandbox/review option; no secondary in M01) |
| Tab / Esc | Tactical map open / close where installed |
| R / H | Retry / diagnostic legend |
| 7 / 8 / 9 | Sandbox altitude comparison (78 / 110 / 150) |

The active visual workbench is `Assets/_Project/Scenes/Polish/`; the retained Arcade study assets live under `Assets/Experiments/`. See [visual experiments](Docs/EXPERIMENTS.md). Integrated carrier comparison: `Assets/_Project/Scenes/Sandboxes/CarrierComparisonSandbox.unity`.

## Editor menu

Open saved campaign scenes directly. CombatSandbox modes are selected before Play in Inspector; the three quick actions are Air Combat > Sandbox > Combat > Jackal, Viper, JDAM. Jackal count is an Inspector setting. Keep map bake, patrol-route creation, shared settings audit and both asset audits. Retired one-shot authoring commands are not needed to play saved scenes.

## Active documentation

Everything below is on demand. Use the narrowest relevant document or section; historical iterations and backlog are not startup context.

- [Handoff](HANDOFF.md) — read with AGENTS at startup; other docs only on demand.
- [Phase 01 polish](Docs/PHASE01_POLISH.md) · [Military campaign narrative](Docs/CAMPAIGN_NARRATIVE.md) · [Crew dialogue](Docs/CREW_DIALOGUE.md).
- [M01](Docs/MISSION_01.md) · [M02](Docs/MISSION_02.md) · [M03](Docs/MISSION_03.md) · [Next gameplay passes](Docs/NEXT_GAMEPLAY.md). [M04](Docs/MISSION_04.md) · [M04 water](Docs/MISSION_04_WATER.md) · [JDAM](Docs/JDAM01.md) · [Jackal](Docs/JACKAL_COMBAT.md) · [Viper](Docs/VIPER_COMBAT.md).
- [IN02 interceptor trial](Docs/IN_02_INTERCEPTOR_PASS.md) — historical prototype and tuning reference; [Operations Sandbox](Docs/OPS01_OPERATIONS_SANDBOX.md).
- [Combat](GAMEPLAY_COMBAT.md) · [Architecture](GAMEPLAY_ARCHITECTURE.md).
- [Art pipeline](ART_PIPELINE.md) · [Model authoring](ART_AUTHORING.md) · [Lighting](LIGHTING_L1.md) · [Third-party assets](THIRD_PARTY_ASSETS.md).
- [Faction visual identity](Docs/FACTION_VISUAL_IDENTITY.md) — art contract; raw marks: [Trident D1](Docs/Trident_D1.svg), [Dominion A3](Docs/Dominion_A3.svg), [Dominion bull marks](Docs/Dominion_Bull_Marks02.svg), [Dominion insignia study](Docs/Dominion_Insignia_Study01.svg). Open SVG only for actual art work.
- [M01 layout contract](Docs/M01_RIDGE_LAYOUT_CORRECT01.md) — machine-readable [layout data](Docs/M01_RIDGE_LAYOUT_PLAN01.json) is tooling input, not reading material. [Current ridge rework](Docs/M01_RIDGE_REWORK01.md) — use the current handoff section only.
- [Future missions / Phase 02 backlog](Docs/FUTURE_MISSIONS.md) — parked ideas, not current work.
- [Historical snapshots](Docs/Archive/README.md) — retired atom logs and old installer instructions, not current setup.

Raw editable art in `Resources/`; generators in `Tools/Blender/`; imported runtime art in `Assets/_Project/Art/`; reusable prefabs in `Assets/_Project/Prefabs/`.
