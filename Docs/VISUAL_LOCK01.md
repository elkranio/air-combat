# VISUAL_LOCK01 — lock the approved Phase 01 art direction

2026-12-09 | Based on master `50a57f10e443f81e5d471c1c984f2850276d149a`. Static grading is closed by user decision: VISUAL14/1 Daylight Clear, chosen for volume and slightly darker runway. This pass transfers the actual approved preview, without approximating its colors or regenerating the airfield.

| Element | Approved reference |
| --- | --- |
| Light | VISUAL01/A Golden Daylight |
| Objects | VISUAL02/3 Arcade Contrast |
| Ground | VISUAL05/3 Lush Contrast L, original polygon distribution |
| Trees | Original silhouettes/scale, VISUAL08/1 Soft Edges |
| Forest floor | VISUAL09/3 Forest Bed at 90% strength |
| Broadleaf | VISUAL10/2 Deep Leaf |
| Post | VISUAL14/1 ACES +0.61 EV; no extra contrast, saturation, lift/gamma or bloom |
| Pipeline | Existing global ArcadeCombat_URP, unchanged |

## Local workflow (existing editor)

1. Exit Play Mode, explicitly resolve any unsaved scenes, apply patch, compile green. Run `AirCombat.Phase01VisualLockAuthoring.Prepare()` through Unity CLI (or Air Combat > Authoring > Phase 01 Visual Lock > 1 Prepare). It checks the clean single-scene state, opens the saved working airfield if needed, rejects existing generated outputs and remembers its on-disk hash. Scene Reload must be enabled.
2. Enter Play Mode, then run `AirCombat.Phase01VisualLockAuthoring.CaptureApproved()`. It forces VISUAL14/1 and verifies the entire selected preset chain, live profile, camera, terrain and four woodland meshes. Capture saves exact mesh clones, deduplicated material copies (including unchanged visible materials), a persistent Volume Profile with copied override subassets, and an auditable Capture.json with renderer bindings and light/ambient state. H hides the legend for a reference screenshot. Do not save the running source scene.
3. Stop Play Mode, then run `AirCombat.Phase01VisualLockAuthoring.ApplyCaptured()`. The installer verifies the source hash again, copies the saved scene to a new scene, replaces mesh/material references, persists light/ambient state and the camera-local grade, removes the review component from the copy only, saves and reloads the copy, and checks asset persistence, material bindings, mesh counts and grade. Original scene and GUID are not changed. `VerifyLocked()` can recheck persistent references after reopening.

CLI invocation pattern: `unity command --project-path "E:/Unity/air-combat" script eval --code 'AirCombat.Phase01VisualLockAuthoring.Prepare();'` (replace method for steps 2/3/4). Use manual Play/Stop between commands; avoid an HTTP request spanning a domain reload. If a call fails, inspect Console; do not reapply the patch. Capture failure removes its newly created output folder when possible; apply failure removes only the newly created locked scene, preserving captured assets for retry. Existing output is never silently overwritten. A deliberate full retry requires removing the generated locked scene (if present) and generated asset folder through Unity after verifying they are unneeded.

## Output and scope

- `Assets/_Project/Art/Phase01VisualLock/Materials/`: shared approved scene palette (same runtime material reference is copied once).
- `Assets/_Project/Art/Phase01VisualLock/Meshes/`: exact accepted terrain/forest meshes (five assets), including forest floor material buckets.
- `Assets/_Project/Art/Phase01VisualLock/Phase01_DaylightClear.asset`: reusable Volume Profile, with the original isolated review override settings. The locked scene uses layer 30 for the volume and the same mask on its main camera; choose a deliberate production volume layer/mask and check other volumes before mission integration.
- `Assets/_Project/Art/Phase01VisualLock/Capture.json`: capture manifest, including source hash and persistent references.
- `Assets/_Project/Scenes/Polish/Phase01_Airfield_Locked.unity`: new static reference without the runtime review component. The original working scene defaults to approved /1 and retains VISUAL01–14 switches solely as the A/B/history workbench. Its scripts stay in place to preserve the original scene and GUID references. No runtime preview is required by the locked scene.

Unchanged source meshes and prefabs remain referenced; this does not promote or rebuild the historical independent architecture package, create production gameplay prefabs, modify missions, Build Settings, project URP, AA or gameplay. Forest floor still uses the approved extra material slots: optimization/batching and mission-scale generation are deferred until measurement, to avoid changing the approved image during the lock. Copying material assets alone does not remove shader/texture dependencies. The installer guards against transient textures and unexpected collider/static batching/property-block state; it targets this specific saved scene, not arbitrary Unity scenes.

## Acceptance (pending actual Unity)

- Compile and run all three steps. Reopen locked scene, enter Play Mode and verify it needs no review script or runtime mesh/material generation. Check Console and use VerifyLocked.
- Compare working VISUAL14/1 (legend hidden) vs locked scene at identical Game View size, scale, camera and project quality. Check runway, hangars, aircraft, foliage and forest floor; no unintended color, geometry or shadow differences. The reference/locked capture comparison is a separate visual acceptance, not implied by structural checks.
- Check persisted assets and `.meta` files in Git, scene dependencies, draw calls/frame timing and no missing references. Commit only after green checks. No Unity compile, authoring execution, pixel comparison or performance measurements are asserted by this patch.
- Next: use the locked look as the target for representative gameplay-camera footage and first mission art integration; evaluate moving aircraft, water, VFX/bloom separately and readability/performance in context. No further static global-grade search unless a concrete game-context defect requires it.
