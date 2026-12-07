# Mission01 — First Sortie

Source of truth: `Assets/_Project/Scenes/Missions/Mission01_FirstSortie.unity`. Authored campaign slice through assisted landing. First compact sortie results card after landing; final scoring/progression not implemented.

1. Disable Debug Air Start, Debug No Clip and Debug Landing Near Airfield on Mission01LaunchSequence before normal play (previous saved baseline had first two ON). W scripted takeoff; WASD handover at cruise Y78. LMB AC01 only.
2. Navigate desert rock formations and gaps in six Picket SAM coverage zones. Radar, terrain proximity cue, actual collision, projectile blocking and operation bounds are live. Tab tactical map; Esc/Tab close.
3. Destroy all three Watcher recon aircraft. Optional Overlord may be destroyed or escape; neither optional outcome blocks primary completion.
4. Follow cyan return cue into runway corridor after primary completion. Remain aligned within 15 degrees of inbound axis for one continuous second. No S hold/fuel requirement; departure, misalignment, lost focus or map opening clears capture.
5. Scripted landing disarms weapons/SAMs and clears owned threats; touch down and stop. Landed is success phase. R retries; debug early landing is not primary completion.

STAT01: the card shows game-time from takeoff to stop (Tab pause excluded), accepted cumulative HP loss, mandatory Watcher and optional Overlord outcomes, air/ground/structure kills and AC01 burst effectiveness. A burst is successful once any emitted round deals accepted damage; zero-use weapons are omitted. Debug early landing shows LANDING TEST COMPLETE, never victory. R resets all statistics. M01 kills derive from objective state (no allied kills); other missions need their own attribution adapters. No score, ranks, persistence or Continue flow yet. Check misses, hits spanning consecutive bursts, retry, and landing after optional escape or destruction.

Terrain crash/boundary exit fails sortie. Mission owner handles R, resets shared player pose/camera, health, targets and SAM state; shared pause owner handles Tab. Engine audio mixer shared with M02 (historical Mission01EngineAudio class).

## Authoring and regression

Prior authored operation bounds X -1100..2200, Z -1400..2550, landing corridor width scale 1, approach offsets 150–350; verify scene Inspector before tuning. Active Mission01_HangarPass pavement defines runway, not old disabled pavement. If fallback geometry used, inspect warning/corridor. Scene defines actual geography, not earlier planning sketch.

All scene actors already authored; no install menus needed. Air Combat > Missions > Bake Mission Map after terrain/geography edits. Use prefab instances; preserve GUIDs/valid FileIDs. Check normal no-debug sortie, optional destruction/escape, collision/boundary, pause/retry, runway capture/touchdown. Debug Near Player on Overlord accelerates isolated checks; restore normal flags for full test. Final art polish and campaign progression deferred while M03 behavior is prototyped.

[Architecture](../GAMEPLAY_ARCHITECTURE.md) | [Combat](../GAMEPLAY_COMBAT.md) | [Handoff](../HANDOFF.md)
