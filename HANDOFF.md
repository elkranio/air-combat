# Air Combat / Trident Elite — current handoff

2026-12-08 | Unity 6000.6.10f1 / URP, master. Patch/script + docs, local compile/Play Mode, commit green. Preserve saved scenes and GUIDs. User considers M01–M05 a prototype Good Enough first act. The next production target is a polished external playtest build; M06–M10 and new gameplay concepts are parked.

## RESUME HERE — VISUAL01

RENDER01: project-wide `ArcadeCombat_URP` (MSAA 4x, render scale 1), no scene-owned URP overrides. The working airfield, missions, sandboxes and ArtLab inherit the same asset. Review the airfield image again under the production renderer; Unity verification is pending. [RENDER01](Docs/RENDER01.md).

Open `Assets/_Project/Scenes/Polish/Phase01_Airfield_Working.unity` (Codex airfield variant 2, formerly Verdant Airfield - Arcade). POLISH_PREP01 promotes the saved scene without regenerating it, preserves its art/render package and GUIDs, rotates the four environment roots +30 degrees about Y, leaves camera and daylight unchanged, and retires variants 1 and 3. Check the migrated scene in Unity before editing. The angle and visual quality are working, not final. Next: review the overall image/palette/light from the actual game camera, agree on a visual target, then reuse it across Phase 01. [Phase 01 polish](Docs/PHASE01_POLISH.md) / [Scene layout](Docs/SCENE_LAYOUT.md).

Campaign phases are five missions per biome: M01–M05 first biome, M06–M10 different biome, subsequent groups follow suit. Record military throughline ideas in [Campaign narrative](Docs/CAMPAIGN_NARRATIVE.md), personal/relationship intermissions in [Crew dialogue](Docs/CREW_DIALOGUE.md). Both are placeholders; do not start story implementation now. Tone: grounded, warm, light humor, relatable relationships and earned heartfelt moments. Visual proof/footage first, then approach the sound collaborator; no audio commitment assumed.

## Preserve playable baseline / finishing debt

- [M01](Docs/MISSION_01.md): three Watchers, optional Overlord, six Pickets, AC01; assisted landing and STAT01 results. Normal no-debug sortie, performance and onboarding regression.
- [M02](Docs/MISSION_02.md): six Pickets, five buildings, two Wardens, C1/C2 optional cargo, NURS, assisted RTB and STAT02. Keep optional semantics and verify launched SAM survival.
- [M03](Docs/MISSION_03.md): two Sparrow waves (9 + 12), two Wardens, optional Overlord/interceptor pair, AC01/AAM. Final victory/failure/RTB and scene presentation still need production finishing.
- [M04](Docs/MISSION_04.md): seven Barracuda, Bastion/Jackal pressure, AC01/BOMB03, Flamingo/bridge, evacuation and RTB. Final outcomes/results, rail/station/bridge/train art and set-piece polish remain. Keep accepted gameplay unless playtest calls for a correction.
- [M05](Docs/MISSION_05.md): 93-gate airshow, eight balloons, Atlas, rough coastal/aircraft launch cinematic; 3+3+4 initial enemies and 4+2 second wave, existing Moray priority, two SB02 at checkpoint 110s, bridge strike/return. User confirmed friendly sortie with carrier AA off. CARRIERAA04 compiled locally; installer hit dirty-scene protection, later combined test/save not independently verified here. Verify saved AA binding and full combined encounter. Bridge down succeeds even if both SB02 die, after detached bombs resolve and existing fail gates. Preserve [STRIKE03](Docs/M05_STRIKE03.md), [CARRIERAA04](Docs/M05_CARRIERAA04.md), [M05 finishing debt](Docs/MISSION_05_POLISH.md). M05 normal player-build cinematic, checkpoint/retry persistence and results need production work. Do not regenerate scene or change accepted tuning for visual review.
- Shared playtest needs: menus/settings and full campaign progression, gamepad feel trial before final UX, visual/audio feedback, clear failure/results, normal debug flags, regression and real Windows player build. Current Build Settings only M01 + CombatSandbox; not yet a five-mission distributable build. [NEXT_GAMEPLAY](Docs/NEXT_GAMEPLAY.md), [ARCH01](Docs/ARCH01_CODE_QUALITY.md).
- Water lab and all useful existing sandboxes retained. Lighting/art should first be judged from the fixed game camera, not on close-up asset inspection. Historical model/weapon/cinematic tuning remains in individual docs. No new mission production during playtest preparation.

## Technical rules

Read [AGENTS](AGENTS.md), use Unity CLI on the existing editor, compile before invoking authoring, no second editor on an open project, preserve unrelated dirty scenes. Historical regression suite: `bash Tools/Unity/Regression/run.sh --build-player`; current render probe now covers the single working airfield plus neutral host. No fresh compile, Play Mode, visual review or build is asserted by the migration. Use actual Inspector/code over historical notes. Previous full handoff: master `a454d5de33481b659a5cecf5029c2ef091ab3146` (`HANDOFF.md`). [Architecture](GAMEPLAY_ARCHITECTURE.md) | [Combat](GAMEPLAY_COMBAT.md) | [History](Docs/Archive/README.md).
