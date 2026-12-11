# M01 CHUNK07/08 — north ridge continuation

User accepted G3/04/05/06 as the current ridge baseline. Do not modify their native meshes, Blender files or original mission scene. Extend the same divider northward from G3 toward positive Z, now with a mild left-right snake in plan so the whole range does not read as one straight sausage. Composition first, polish later: keep joins working and the barrier readable; defer prop dressing, seam cleanup and lower-slope beautification.

## Run once

Exit Play Mode; open the clean saved mountain sandbox with G3+04+05+06 active. From the repo root:

```bash
unity recompile && unity command --project-path "E:/Unity/air-combat" script eval 'AirCombat.Mission01MountainNorthAuthoring.Prepare();' && bash Tools/Blender/M01_MOUNTAIN_CHUNK07_08/run.sh --render && unity recompile && unity command --project-path "E:/Unity/air-combat" script eval 'AirCombat.Mission01MountainNorthAuthoring.Install();'
```

Prepare exports the actual F triangles around the north continuation corridor and checks the actual positive mission boundary Z=2550 (production scene operation rectangle y=-1400, height=3950). This is an intermediate composition pass, not a terminal extension. CHUNK07 and CHUNK08 extend 340u and 370u respectively from their sampled high-flank joins; the two footprints overlap. Blender reads the accepted G3 source mesh plus the already-built south-ridge blend, then appends two new solids that continue from the north shoulder of G3. It reuses the E face atlas (no new textures), broad faceted crowns, whole-face rock/snow regions and the same 0/6/12% noise materials. One editable six-chunk `.blend`, two mesh JSON files and preview renders are written under `Resources/Blender/M01_MOUNTAIN_CHUNK07_08/`. Existing accepted sources stay read-only.

Install validates actual G3 native positions/UV/index order, source and atlas hashes, real F rim burial, closed solids, individual Y78 sections, exact six-obstacle union and map obstacle count. Failure before save restores the saved scene and map and deletes only newly created mesh assets. F5/F6/F7 control all six chunks together, default 12%. Do not change camera, flight limits or the original mission.

## Review

Review both sides of the new north section in flight. Focus on:
- whether the mild plan-view snake helps the ridge read less procedurally;
- whether the G3→07 and 07→08 joins stay visually acceptable;
- whether the new visible spine is continuously blocked at Y78; CHUNK08 is an intermediate end, with substantial northward continuation still required;
- which lower-slope seams and empty side slopes should be hit later by a dedicated polish/props pass.

This atom is still composition-first. Accept or reject the north continuation shape before doing seam cleanup or slope dressing.

## Offline regression

`python Tools/Blender/M01_MOUNTAIN_CHUNK07_08/test_shape.py` generates both closed solids on four synthetic grounds from B, plus a fifth reconstruction through B/E/F/G2/G3. All five pass: 1672 / 1804 upper faces, 3584 / 3860 total faces, nine shared blocked probes per joint, sampled new spine coverage, positive upper winding and paired oriented closed edges. Source input unchanged. The final footprint ends near Z=-33..+15 on these test grounds; actual position is derived locally from G3. No Blender executable or Unity runtime available here; true F sampling, exact Unity union, source asset compatibility and visual joins remain local checks. The production M01 scene and accepted chunk assets remain unchanged.
