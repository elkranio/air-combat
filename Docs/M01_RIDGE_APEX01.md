# M01 RIDGE_APEX01 — sharper northern join

2026-12-11. CORRECT02 installed and reviewed locally. User identifies the perfectly rounded hairpin at the north apex as too artificial. Preserve the restored macro route; this is a local layout/art trial, not PROD05 or final seam polish.

## Install

From the clean saved `M01MountainAuthoringSandbox.unity` in Edit Mode, compile and call `AirCombat.Mission01MountainLayoutCorrect02Authoring.InstallApex()`. Requires the installed CORRECT02 layout, not the original 15-chunk chain. Do not reinstall CORRECT02 or regenerate Blender assets. Keep WALL08J locked; verify the existing lock before and after the terrain pass.

Only Layout_09–12 receive new mesh assets and JSON exports; the other eleven keep their exact native references. All CORRECT02 assets and exports stay byte-identical. The scene keeps the same 15 obstacles, same renderers, noise keys F5–7 and atlas, with an APEX01 HUD label. No changes to actors, F ground, camera, flight, other scenes or global rendering.

XZ warp is identity at/below Z900. The crown centre at X640 stays fixed; west/east shoulders move south by up to 115/135u, with a 12u softened cusp, smooth Z envelope finishing at Z1200. X is unchanged; the analytic longitudinal derivative is at least 0.325, avoiding an intentional fold or a collapsed centreline. The 3D result still requires triangle/solid checks. Below Y78 only, adjust moved vertices for actual F ground and a blended extra burial margin. UVs, topology and material assignments stay; unchanged face normals are retained. The result is a sharper plan-view join, not a needle-shaped vertical peak. Shape constants are an authored trial pending visual acceptance.

Validate actual source mesh/JSON match and expected affected chunks before modification. Validate rim burial, closed exterior, union core probes on the warped route, southern crossings, clear valley and north passage, and the same actual-actor/SAM buffered route checks as CORRECT02. Re-bake only the existing isolated sandbox map once. Save once after validation. Backup exact input scene/map bytes under `Library/TridentElite/RidgeApex01_*`; failure restores saved state and removes new derived outputs. Repeated successful install is a no-op.

## Verification boundary

Offline replay of the actual 15 original JSON exports through the CORRECT02 and APEX01 XZ functions used uniform below-Y78 offsets -25/-5/+15u with linear fade. Each run passed 2181 transformed core samples, all six southern samples and six clear points; exactly Layout_09–12 were affected. This is a sampled section parity check, not an actual Unity F-ground or collision/turn-radius proof. The actual saved CORRECT02 scene, new installer compilation and actual visual outcome remain local tests. Review Tab and fly along the apex from both sides; no further seam/prop/promotion work until accepted.
