# WALL03 — top lip pass

**Historical reference only.** The active cliff reference is [WALL08J / CLIFF_LOCK01](CLIFF_LOCK01.md). The saved scenes and installers described below are retired into Git history, not current setup.
2026-12-10 | User accepts the modest improvement in WALL02B vertical ribs. Work on the upper shoulder of the front wall only, then stop for visual review. Do not repair seams, redesign the plateau, add props or build another canyon in this atom.

## Install

Compile and invoke `AirCombat.Wall03Authoring.Install()` in one clean saved Edit Mode scene (Air Combat > Authoring > Rocks > WALL03 - Top lip pass). Source: `Wall02BEdgeBevelSandbox.unity`. Output: `Wall03TopLipSandbox.unity`; new native meshes for changed front chunks only under `Assets/_Project/Art/Environment/Wall03TopLip/`. The source remains read-only. The other 16 chunks and any skipped front chunks reuse their unchanged WALL02B meshes; do not edit those shared assets in place. The root pivot, transforms, materials, lighting, controls, spawn, radar/contact components and all campaign scenes remain untouched. Repeated install opens the existing saved scene. No runtime geometry generation.

## Geometry

Identify actual convex wall-to-shoulder and shoulder-to-crown edges on the front (south) side of the nine front-row meshes using welded face adjacency. Exclude near-vertical, low, rear-facing, concave and nearly coplanar edges. Prefer the lower steep-to-sloped transition. Cut a planar facet using the adjacent normals, nominal setbacks of 13–25 units with per-edge/per-chunk variation, modest plane tilt and normal bias. Smaller setbacks are attempted if the full cut is unsafe. Adjacent upper breaks may yield more than one transition plane, but no recursive beveling, smooth shading or deliberately sculpted concavities. Check both removed vertices and prospective intersections to avoid shaving distant protrusions, rear crown or lower shell. Each cut must preserve closed oriented topology, volume sign and reasonable remaining volume; rollback unsuccessful attempts. Keep existing UV0, vertex colors and submesh material slots as in WALL02B. Log actual per-chunk candidates and accepted/skipped cuts; abort if nothing changes, warn if coverage is partial. This is a conservative planar operation, not a guarantee of a visually continuous lip or seam-free cap.

## Review

Compare the exact same front-wall view in WALL02B and WALL03. HUD reads WALL03 / TOP LIP. Normal flight and R restart. Check that the transition from steep wall to upper shoulder is visible, uneven and faceted, while the accepted lower ribs and triangular repairs remain intact. Check Console, radar and deliberate contact/retry. If the upper cuts are insufficient, inspect the logged coverage before changing the algorithm. Next pass only after approval: joins, then plateau. Local Unity compilation, topology on the actual CL06 meshes, play and visual checks are pending; no performance measurement asserted.

## WALL03A — fine top lip (20%)

User rejects WALL03 because the upper cuts remove too much volume. Compile and invoke `AirCombat.Wall03AAuthoring.Install()` in clean saved Edit Mode. The installer copies WALL02B again, **not** WALL03; nominal setbacks are scaled by 0.2 (2.6–5 units before existing variation and retry fractions). Inset thresholds and plane jitter scale with the cut; the existing topology tolerances and safeguards remain unchanged. Output `Wall03AFineLipSandbox.unity`, independent changed meshes in `Assets/_Project/Art/Environment/Wall03AFineLip/`. WALL03, WALL02B, M01, lower ribs, seams and plateau remain untouched. Compare matched flight views (HUD WALL03A / FINE LIP 20%). Candidate coverage can differ at smaller setbacks; check actual logs. Patch applicability checked; local Unity compilation and visual review pending.
