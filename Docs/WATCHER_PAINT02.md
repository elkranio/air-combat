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
