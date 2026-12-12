# M01 / MASSIF_EAST02D environment art trials

12 December 2026. Three independent saved studies derived from EAST02C Trial B. **D2 is the recommended review candidate.** The dominant shoulder and its darker return read across both main gameplay frames, with a second smaller mass toward the north. The plane changes give the cliff more depth while the jet still reads small against the continuous wall. Artistic acceptance remains open. [Art brief](MASSIF_EAST02D_ART_BRIEF.md)

## Art review

The approved hero image set the wall height, near-vertical lower profile and framing. The game-camera target supplied the unequal buttresses, short angled shoulders and broad dark returns. The architecture reference supplied the transitions between connected masses. Matched EAST02C and B controls showed where small folds give way to a long, quiet middle face. Viewport/depth queries on the actual mesh put the editable visible wall directly west of the aircraft and kept the distant dark slab outside the sculpt. [Approved hero](ArtReferences/Massif/East02C_HeroApproved.webp) · [Game-camera target](ArtReferences/Massif/03_GameCameraTarget.webp) · [Architecture](ArtReferences/Massif/02_Architecture.webp)

| Candidate | Composition and judgment |
| --- | --- |
| [D1](../Assets/_Project/Scenes/Sandboxes/M01MassifEast02D1Sandbox.unity) | **Folded faces.** A broad center plane turns into two unequal folds, with a quieter lower face. The first close-up produced a sharp dark pinch. The revised return reads as a short angled crease, with a small dark mark still visible in the flyby. The softest alternative at distance. |
| [D2](../Assets/_Project/Scenes/Sandboxes/M01MassifEast02D2Sandbox.unity) | **Interlocking buttresses.** An oblique projecting southern shoulder and a smaller counterfort divide the lit wall into distinct masses. The initial underside produced a narrow dark notch. The first revision widened and softened the return. The second rolled one broad connector back into shade so the two masses remain distinct without the notch. The upper shoulder approaches the top of the closest frame. |
| [D3](../Assets/_Project/Scenes/Sandboxes/M01MassifEast02D3Sandbox.unity) | **Oblique fracture planes.** A diagonal change in plane direction connects a darker upper block to a broad lower facet. The initial fracture produced a long black pinched edge. Widening the transition and reducing the midpoint offsets removed the dominant crack. The upper group still breaks into a few harder triangles in the flyby. |

## Matched Unity captures

The local hero-pose file was absent. The center recovered for the EAST02C trials from the approved WEBP was reused. Hero and flyby focus at X1252.85, Y78 and Z120.16 / Z164.16. Same north-up camera, 50° pitch, ortho size 80, existing URP/daylight and F7 ±12%. The play-test aircraft is at a separate Y78 world position behind the camera focus to reproduce gameplay lead. Game View comparisons use full frames with aircraft and HUD. Actual camera position agreed within 0.003u across the five scenes. The match to the approved screenshot remains approximate.

- [Hero comparison](<C:/Users/Andrey/.codex/visualizations/2026/12/12/01a267a1-3a23-7661-a9a0-9b2f875df3a7/MASSIF_EAST02D/final/hero-comparison.jpg>) · [adjacent flyby](<C:/Users/Andrey/.codex/visualizations/2026/12/12/01a267a1-3a23-7661-a9a0-9b2f875df3a7/MASSIF_EAST02D/final/flyby-comparison.jpg>) · [reverse, close and farther evidence in the individual folders](<C:/Users/Andrey/.codex/visualizations/2026/12/12/01a267a1-3a23-7661-a9a0-9b2f875df3a7/MASSIF_EAST02D/final>)
- [D2 refinement rounds](<C:/Users/Andrey/.codex/visualizations/2026/12/12/01a267a1-3a23-7661-a9a0-9b2f875df3a7/MASSIF_EAST02D/D2-refinement.jpg>) · [D2 warning off/on](<C:/Users/Andrey/.codex/visualizations/2026/12/12/01a267a1-3a23-7661-a9a0-9b2f875df3a7/MASSIF_EAST02D/final/D2-warning.jpg>) · [D2 live north/south flyby frames](<C:/Users/Andrey/.codex/visualizations/2026/12/12/01a267a1-3a23-7661-a9a0-9b2f875df3a7/MASSIF_EAST02D/final/D2-flight.jpg>)

## Scope and verification

All three remain at **5,542 welded vertices and 11,080 triangles**, equal to B. The table includes the neighboring fixed vertices of affected upper triangles. Parent rows are reconstructed from the original grid, edge inserts and B’s nested faces. The blend rows carry the ends of the broad planes into the untouched cliff. D2 reaches row 125 through the blend from the smaller northern counterfort. Its 93.51u maximum is mainly upward movement of the existing southern shoulder lip, from about Y181 to Y274.

| Candidate | Affected parent rows | Bounds X / Y / Z | Moved upper points / max displacement |
| --- | --- | --- | --- |
| D1 | 126–133 | 1124.38–1233.92 / 79.10–390.56 / −47.15–197.09 | 94 / 42.31u |
| D2 | 125–133 | 1124.38–1233.92 / 79.10–390.56 / −47.15–233.30 | 105 / 93.51u |
| D3 | 126–133 | 1124.38–1233.92 / 79.10–390.56 / −47.15–197.09 | 94 / 51.95u |

- Offline verification passed for each oriented closed exterior, XZ projection, fixed boundaries, relative upper triangle quality, atlas tiles and exact flight-crossing positions, labels and UVs at Y78 and Y78.001 against both B and EAST02C. The high crest remains Y399.8. Each flight section is a single 752-edge loop.
- Unity compilation, F-ground burial, native mesh verification, exact live-section equality, isolated saved map verification and the established Y78 route checks passed after reopening each candidate. The route checks cover southern barriers, the north passage, valley isolation and access to Watchers and Overlord.
- Play tests used NoClip OFF. Q/R, F5–7, Dotted 0/2, infinite-boost configuration and the exact Y78 cache were checked across all five scenes. The same projectile contact occurred at approximately (1234.04, 78, 106.56) and the airplane crashed at (1237.544, 78, 106.560) with its 3.50u radius. The center-to-section clearance was 21.34u in the hero frame, 15.56u in the flyby and 10.71u in the closer shot. Dotted is still faint on the lit face near the limit in the hero frame. The closer view gives a clearer comparison. D2 also completed two short ordinary passes, northbound and southbound, and opened its Tab map.
- The accepted EAST02C and A/B/C scene, map, mesh, export and reference hashes were checked against the start of the task. The source maps’ automatic Play-mode fingerprint changes were reverted from exact byte copies. CLIFF_LOCK01 passed before and after the study. Full regression, Player build, performance profiling and an end-to-end mission flight remain open.

## Open or reproduce

Open one clean saved B source in Edit Mode. Run `python Tools/Blender/MASSIF_EAST02D/sculpt.py D1 D2 D3`, compile, then evaluate `AirCombat.M01MassifEast02DAuthoring.InstallAll();`. Existing D scenes are verified in place. Each D study uses its own native mesh, scene and baked map. Menu fallback is **Air Combat → Authoring → Missions → M01 MASSIF_EAST02D**.

```powershell
$unityCli = "$env:LOCALAPPDATA/Unity/bin/unity.exe"
& $unityCli command --project-path "E:/Unity/air-combat" script eval 'AirCombat.M01MassifEast02DAuthoring.OpenD1();'
& $unityCli command --project-path "E:/Unity/air-combat" script eval 'AirCombat.M01MassifEast02DAuthoring.OpenD2();'
& $unityCli command --project-path "E:/Unity/air-combat" script eval 'AirCombat.M01MassifEast02DAuthoring.OpenD3();'
```
