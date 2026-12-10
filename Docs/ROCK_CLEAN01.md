# ROCK_CLEAN01 — retire rejected rock reviews

**Historical reference only (2026-12-10).** Current working scene is saved WALL04RF; do not rerun this installer/cleanup to resume. See [WALL04](WALL04.md) and [cliff workflow](CLIFF_WORKFLOW.md).
2026-12-10 | User rejects the latest Codex canyon study and wants to reduce accumulated failed visual studies before working on existing cliff walls. This is cleanup only, not a geometry or gameplay pass.

## Targets and preservation

- Retire ROCK01B, ROCK03B/B2/B3/C/D, ROCK04 and ROCK05B: their exact saved sandbox paths, dedicated art packages, and uniquely owned review scripts/generators are allowlisted in `RockReviewCleanup.cs`. The ROCK01B menu is retired, but its shared ROCK01 authoring source remains because ROCK02A uses it.
- Include local CANYON01B outputs only under explicitly matching study names in sandbox/art/editor/runtime/experiment and Blender/Art source roots. The newest checked remote commit `fb1c07e` does not contain CANYON01B; the local Codex output cannot be enumerated from that commit. If its files use unrelated names, report the unmatched scene and leave them alone. Never delete arbitrary changed or untracked files.
- Preserve original ROCK01 and ROCK02A/B as the template chain, ROCK03A as the saved flight template, ROCK05 original/C, ROCK06 and CANYON01. Preserve existing campaign cliff meshes, shared art, materials, player and runtime systems. Do not save or regenerate a mission. Retired reports remain readable with a historical warning; Git history and a local byte backup retain the removed sources.

## Run

Exit Play Mode, wait for import/compile, open a clean saved **retained** scene (M01 or CANYON01). Do not save/discard unrelated work automatically. Compile and invoke `AirCombat.RockReviewCleanup.Plan()` for a read-only report, or `AirCombat.RockReviewCleanup.Apply()` to check and remove the named packages. Both run the retained Unity asset dependency closure and a retained-source reference guard; Apply also checks Build Settings and the active scene. A blocker aborts before deletion. Report: `Temp/ROCK_CLEAN01_plan.txt`.

Apply makes a copy of every target and its `.meta` in `Library/RockCleanupBackups/<UTC timestamp>/`, including local untracked output; it also backs up edited docs/source. Delete via AssetDatabase for Unity assets and normal filesystem deletion for offline study sources. If deletion fails midway, stop and inspect the backup; there is no automatic rollback. No scene save, geometry rebuild, automatic commit or push.

Recompile afterward, inspect `git status --short`, verify the retained CANYON01 and existing M01 open without missing scripts/materials; check flight/radar/collisions and Console in both. The cleanup author has not executed Unity or inspected the local Codex package. No runtime tests asserted.

## Next

Keep our current cliff language. Fix visible joins, add selective faceted chamfers and limited medium-scale planar breaks without rebuilding another mountain kit. Preserve the existing playable boundaries/radar and defer the lower entrance/closure until the wall shape works. No new visual variants or integration in M01 in this cleanup.
