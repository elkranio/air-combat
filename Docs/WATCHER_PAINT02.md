# WATCHER02 — original RE01 paint review

2026-12-10 | Base `076985a`. User selects W0 over W1–W3; no shape changes. Original visual prefab, mesh positions, indices, normals, rotor and combat assets remain unchanged. A3 working Dominion mark and burgundy/black/ivory identity remain as documented in [faction identity](FACTION_VISUAL_IDENTITY.md).

Apply, compile, run `AirCombat.WatcherPaintAuthoring.Install()` in saved Edit Mode. Opens or creates `Assets/_Project/Scenes/Sandboxes/WatcherPaintSandbox.unity`, a separate saved comparison using the same two-by-two arrangement, lighting, floor, camera and controls as WATCHER01. The historical shape sandbox is untouched. W0 reference has its old gold neutralized as in WATCHER01.

| Variant | Body sRGB | Identification |
| --- | --- | --- |
| P1 Recon | `#ACB1B1` | Burgundy outer wing tips, small ivory A3 on both |
| P2 Military | `#73706B` | Broader burgundy wing bands, larger ivory A3 on both |
| P3 Dominion | `#959B9B` | Burgundy dorsal panel with ivory A3, small wing bands |

Burgundy `#702536`, ivory `#D9CEB4`. Identical original geometry; shared dark and equipment materials remain. Three persistent UV-only copies of Hull, Upper and Gold, three 512x512 mipmapped paint textures and three materials are stored under `RE01_Watcher/PaintReview/`. Top-down XZ projection shares markings with underside where geometry overlaps; no added decal meshes, shaders, lights or runtime paint generation. The original Gold mesh remains but uses the new paint material. A3 uses the exact outline from `Docs/Dominion_A3.svg`, oriented nose-up. These are comparison recipes, not production colors.

Play F6 game scale / F7 rotate / F8 top / R reset. Check actual contrast, glyph legibility and seam continuity, compare against W0. Reopen using the same command; no overwriting saved review scene. No build settings, missions, combat prefabs, original assets or game logic changed. Unity compile/bake/visual acceptance remain local; pick a paint before production promotion.

## WATCHER03 — red nose / functional markings

2026-12-10 | Local review: P1 is the accepted gray foundation, not a finished livery; P2 reads as WWII, P3 dorsal panel is rejected. User requests a burgundy nose and thicker P3-style wing bars without insignia. Replace the three display slots in the existing WatcherPaintSandbox in place; retain W0, lighting, controls, scene GUID, UV meshes, geometry and rotor. All three use P1 `#ACB1B1` and Dominion burgundy `#702536`; no ivory, A3, or gold in the paint maps. Existing dark/equipment mesh materials are unchanged.

| Variant | Nose | Wing bands (absolute local X) | Other |
| --- | --- | --- | --- |
| R1 Red Nose Recon | Z >= 5 | 7.4–9.4 | User's requested broad bands |
| R2 Thin Bars | Z >= 5 | 8.25–9.25 | Restrained markings |
| R3 Red Spine | Z >= 5 | 10.55–11.35 | Narrow 0.46-unit dorsal projection, Z >= -7.55 |

Run `AirCombat.WatcherPaintAuthoring.Install()` after compile in saved Edit Mode. Existing scene is refreshed, not regenerated; R1–R3 paint assets are baked separately, historical P1–P3 assets retained unused in the sandbox. Repeat invocation accepts either old or new slot bindings. New scene creation also uses R1–R3. No new geometry, decal objects, shaders or runtime painting; no production prefab or gameplay change. Shared XZ UV projection means the R3 spine also appears on the underside. Exact dimensions are authoring choices for review. Unity compile and real camera review remain local.
