# Air Combat

Unity 6000.6.10f1 / URP / Input System. Stylized top-down arcade jet combat: responsive flight, readable threats, tactical sorties and authored missions. Gameplay before simulation realism.

**Start here: [HANDOFF.md](HANDOFF.md).** M01–M05 form Phase 01, the prototype Good Enough first act. Active task: [Phase 01 visual polish and playtest preparation](Docs/PHASE01_POLISH.md). New mission production is parked.

## Open and play

Open the existing project in Unity Hub. Never regenerate authored scenes. Build Settings currently contain M01 and CombatSandbox only; a full five-mission player build is a finishing task.

| Scene under `Assets/_Project/Scenes/` | Current use |
| --- | --- |
| `Sandboxes/CombatSandbox.unity` | Isolated combat and weapon tests; choose the required mode in Inspector. R retries. |
| `Missions/Mission01_FirstSortie.unity` | Lynx, three Watchers, optional Overlord, six Pickets, RTB/assisted landing. Turn off mission debug shortcuts for normal play. |
| `Missions/Mission02_ConvoyInterdiction.unity` | Lynx, six mobile Pickets, two Wardens, C1/C2 optional cargo evacuation. Saved Base Assault Trial is OFF. |
| `Missions/Mission03_SparrowInterception.unity` | Lynx, two Sparrow waves, two Wardens and optional Overlord-triggered interceptor pair; test landing only. |
| `Missions/Mission04_BridgeOperation.unity` | Seven boats, six Jackals, four Bastions, both airfields and bridge; timed editor review and parked crew review. Station, final primary lifecycle, train and RTB pending. |
| `Missions/Mission05_Airshow.unity` | Airshow, Atlas, carrier battle and friendly strike prototype. |
| `Polish/Phase01_Airfield_Working.unity` | Current visual reference (Arcade variant 2), not a mission. |
| `Sandboxes/OperationsSandbox.unity` | Paired aircraft departure/recovery and airfield operations trial. |

ArtLab is a separate visual study at `Assets/_Project/ArtLab/ArtLab_HighEndLowPoly.unity`; see its [README](Assets/_Project/ArtLab/README.md). It is not a campaign scene.

| Input | Action |
| --- | --- |
| A/D | Steer |
| W / S | Afterburner / tight turn (shared fuel); W starts scripted takeoff in campaign |
| LMB / RMB | AC01 / equipped secondary (AAM or NURS; JDAM in sandbox/M04; none in M01) |
| Tab / Esc | Tactical map open / close where installed |
| R / H | Retry / diagnostic legend |
| 7 / 8 / 9 | Sandbox altitude comparison (78 / 110 / 150) |

The active visual workbench is `Assets/_Project/Scenes/Polish/`; the retained Arcade study assets live under `Assets/Experiments/`. See [visual experiments](Docs/EXPERIMENTS.md). Integrated carrier comparison: `Assets/_Project/Scenes/Sandboxes/CarrierComparisonSandbox.unity`.

## Editor menu

Open saved campaign scenes directly. CombatSandbox modes are selected before Play in Inspector; the three quick actions are Air Combat > Sandbox > Combat > Jackal, Viper, JDAM. Jackal count is an Inspector setting. Keep map bake, patrol-route creation, shared settings audit and both asset audits. Retired one-shot authoring commands are not needed to play saved scenes.

## Active documentation

- [Handoff](HANDOFF.md) — read first for each new development chat.
- [Phase 01 polish](Docs/PHASE01_POLISH.md) · [Military campaign narrative](Docs/CAMPAIGN_NARRATIVE.md) · [Crew dialogue](Docs/CREW_DIALOGUE.md).
- [M01](Docs/MISSION_01.md) · [M02](Docs/MISSION_02.md) · [M03](Docs/MISSION_03.md) · [Next gameplay passes](Docs/NEXT_GAMEPLAY.md). [M04](Docs/MISSION_04.md) · [M04 water](Docs/MISSION_04_WATER.md) · [JDAM](Docs/JDAM01.md) · [Jackal](Docs/JACKAL_COMBAT.md) · [Viper](Docs/VIPER_COMBAT.md).
- [IN02 interceptor trial](Docs/IN_02_INTERCEPTOR_PASS.md) — historical prototype and tuning reference; [Operations Sandbox](Docs/OPS01_OPERATIONS_SANDBOX.md).
- [Combat](GAMEPLAY_COMBAT.md) · [Architecture](GAMEPLAY_ARCHITECTURE.md).
- [Art pipeline](ART_PIPELINE.md) · [Model authoring](ART_AUTHORING.md) · [Lighting](LIGHTING_L1.md) · [Third-party assets](THIRD_PARTY_ASSETS.md).
- [Historical snapshots](Docs/Archive/README.md) — retired atom logs and old installer instructions, not current setup.

Raw editable art in `Resources/`; generators in `Tools/Blender/`; imported runtime art in `Assets/_Project/Art/`; reusable prefabs in `Assets/_Project/Prefabs/`.
