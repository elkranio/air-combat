# M01 RockHill A — Blender asset trial

After the Bedrock A/B/C study, user and assistant prefer C relative to A/B but reject all three as a final mountain style: exposed rock still reads like an image applied to terrain. The new experiment is a single reusable Blender mesh placed on flat meadow. No changes to F, production M01, the previous study, lighting or gameplay.

## Asset

One hand-authored asymmetric contour cage and internal ridge strip, 84 source vertices / 150 flat-shaded triangles. The model extends about 202 × 179 units, from Y −2 (buried perimeter) to Y35. Grass apron, rising grassy shoulders and brown-gray rock crest are connected faces of the same mesh; materials are authored per face, not classified by height or painted on top. The outer band uses the exact Locked Meadow material in Unity. Palette and shape are provisional. No collider, runtime script, smoothing modifier or extra surface overlay. Seven material slots on one renderer; actual draw and shadow cost is not measured. The model is intentionally open at the buried underside (not intended for a floating object).

`Source~/RockHill_A.blend` is the editable Blender file; `Models/RockHill_A.fbx` is its Unity export. `Source~/M01_ROCKHILL_A.py` retains the explicit cage and export source. `RockHill_A.prefab` is created by the Unity authoring tool with the shared Locked greens and four local soil/stone materials. To edit the model, open the blend and export FBX again using the same RH_* slot names; the initial Install validates the exact A topology and bounds, so changed topology requires updating those explicit validation expectations.

## Review

`RockHill_A_Review.unity` is a saved copy of the F workbench, created by `M01RockHillStudy.RockHillAuthoring.Install()` after compilation. The copy hides the F visual land and nature roots, turns off built-in terrain rendering, and shows a flat green plane. The new hill is at X −936, Z −625, base Y0. Original mission camera, lighting, airfield, cliffs, flight and mission components remain. All source banks are read-only; no original scene is modified. The tactical map and original invisible collision/data terrain are unchanged, so this is a visual sandbox, not an integrated mission. Start M01 normally or inspect the selected hill in Scene View. No vegetation on the hill in this first isolated comparison.

```bash
unity command --project-path "E:/Unity/air-combat" script eval 'M01RockHillStudy.RockHillAuthoring.Install();'
```

Check whether a standalone mountain form reads naturally at gameplay scale and whether the grass apron disappears into the plane; inspect the crest from oblique and gameplay views. Check import scale, materials, shadow and no errors. Source cage projection, topology and height range were checked externally. Blender export and Unity validation are pending local execution. No result has been integrated.
