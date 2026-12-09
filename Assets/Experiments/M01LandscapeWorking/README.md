# M01 Landscape Working

The single active M01 landscape workbench is `Assets/_Project/Scenes/Polish/Mission01_Landscape_Working.unity`. This is the saved F scene, not a new generation or a production mission replacement. Its GUID, baked geometry, materials and scene content are preserved. The F identifier, namespace `M01GeographyStudy02`, assembly name and serialized root names remain intentionally stable.

## Current status

A/B/C explored landscape construction; C's authored landforms and local triangulation were selected. D/E/F explored global geography; F won. A–E and obsolete study captures were retired in CLEANUP01 and remain recoverable in Git history. F global height is capped at Y36 (floor Y-12, compression starts at Y18); flight is normally Y78. COLOR01 muted bright high-meadow caps. SW NATURE02 woodland composition is the current working baseline. EROSION01–03, Bedrock A–C and RockHill A–B were rejected; complex exposed summits are deferred until a mission actually needs them. MEADOW01 clears SW's bedrock cut and outcrop definitions, and keeps legacy standalone rocks hidden as spacing reservations. Rebuild SW ground, then nature. [Stone kit review](STONE_KIT.md) is a separate prefab study for flat ground and foothills. Existing gameplay cliffs are unchanged.

## Authoring

- `Plans/F.json`: global geography. `Drafts/F/{SW,NW,SE,NE}.json`: local relief. `Baked/F/Applied.json`: applied layers, separate from drafts. `Drafts/F/SW_Nature.json`: woodland and props. `Baked/F/*.asset`: persistent mesh banks. Never overwrite shared source assets during independent studies.
- Four pilot sectors of 800 x 800: X -1040 / -240 / 560; Z -1160 / -360 / 440. The render grid is separate (260-unit base tiles, clipped at sector edges). Local bake preserves other sectors; sector feather and fixed edge samples preserve boundaries. `SW-SE`, `NW-NE`, `SW-NW`, `SE-NE` are editable transition bands.
- Work on a saved scene in Edit Mode. Keep the existing namespace and use Unity CLI:
  - `M01GeographyStudy02.SectorOverlay.Frame("SW")` — frame a sector.
  - `M01GeographyStudy02.GeographyAuthoring.BakeSector("F","SW")` — local terrain bake.
  - `M01GeographyStudy02.SectorNatureAuthoring.BakeSW()` — reproject/rebake SW vegetation after ground changes.
  - `M01GeographyStudy02.GeographyAuthoring.BakeGeography("F")` — global bake only if required; retains applied local layers.
  - `M01GeographyStudy02.GeographyAuthoring.PrepareTransitionDraft("F","SW-SE")` then `BakeTransition("F","SW-SE")` after editing the draft.
- Preserve manual anchors below `Geography Study 02 / Decoration anchors/<sector>`. Existing root names are deliberately unchanged. `AddDecorationAnchor` samples saved ground height. Visual ground is not authoritative collision geometry. Keep production M01, Locked, gameplay cliffs, URP, camera and flight unchanged.
- Ground and nature are editor-baked, spatially grouped, with shared materials and no runtime generation. Profile standalone player CPU/GPU, shadows and spikes before integration. Actual performance and the final visual style remain unapproved.

## Pass history

Earlier detailed SW relief, nature and erosion notes and retired experiment files are available in the pre-CLEANUP01 commit. The active handoff is in `HANDOFF.md` at repo root.
