# Faction visual identity — Trident Elite / Dominion

2026-12-10 | Trident approved and in production on PF02 Lynx. Dominion identity remains a design exploration, not an approved faction-wide repaint. Source baseline: `fb5240f`.

## Trident Elite — approved

**Visual reference:** PF02 Lynx, L5 Vandal + A2 Refined (`RaptorA2`). The original inspiration is the Ukrainian trident and Ukrainian armed forces; the fictional faction uses its own simplified D1 mark, not a copy of the national coat of arms. Keep the identity readable at the actual top-down flight-camera scale.

| Role | Source sRGB hex | Usage |
| --- | --- | --- |
| Main navy | `#254878` | Dominant painted surface |
| Deep navy | `#1C3558` | Secondary dark spine / subdivision of the main mass |
| Sky blue | `#5B9FD2` | Directional panels, shoulders, wing geometry |
| Gold | `#E8B747` | D1 insignia and restrained wing accents |

These are the exact paint recipe values, not sampled lit screen colors. Dark engine hardware and canopy retain their own materials; these are not additional primary faction colors. White is not a primary livery color: the earlier white-heavy passes were rejected. Do not divide painted area equally between colors. Navy remains the mass, blue describes form, gold identifies the faction. Avoid arbitrary extra stripes, busy detail, and decorative elements that compete with the mark. No mandatory percentage is specified.

### D1 insignia — approved

![D1 — approved gold mark](Trident_D1.svg)

[Standalone vector source](Trident_D1.svg). Three solid polygons, extracted directly from the accepted RaptorA2 right-wing emblem; the SVG changes only position, uniform scale and vertical coordinate convention. Monochrome gold on a dark background by default. Preserve all three silhouettes, symmetry, negative spaces and relative proportions. No frame, gradients, outlines, secondary colored marks or fine ornamental detail. On wings, orient toward the aircraft nose. Review at gameplay scale and as a small icon; exact minimum pixel size is not yet validated. The logo is a faction marking, not the HUD friend/foe color system.

Authoritative recipe: [`Livery03_Paint.json`](../Assets/Experiments/Lynx02/Source/Livery03_Paint.json), `designs[name=RaptorA2]`, base and layers; the final three polygons are D1. See [`LYNX_PRODUCTION.md`](LYNX_PRODUCTION.md) for the promoted production assets and model. This document and SVG are documentation assets; no Unity art is changed by this patch.

## Dominion — exploration only

Existing material continuity: Jackal, Viper and Interceptor already use steel-gray airframes and red markings. Examples of serialized material color channels converted to 8-bit hex for reference: Jackal hull `#7E858C`, wing `#636E7A`, mark `#B14033`; Viper hull `#58626E`, mark `#B14033`; Interceptor hull `#515D6B`, mark `#B84835`. These are existing asset values, not approved identity swatches or rendered color samples.

Design direction to explore: a compact, disciplined industrial/military identity; broader, heavier graphic masses than Trident, with a warm identification color distinct from its blue/gold. M4 Revenant is a retained candidate for a future Dominion aircraft and a suitable livery test subject, not a commissioned combat unit. Also compare on an existing aircraft (e.g. Jackal) and a ground unit before locking the palette. Preserve useful Harrier livery ideas rather than flatten every vehicle into one paint recipe.

| Candidate (not approved) | Base | Secondary | Identification accent |
| --- | --- | --- | --- |
| A — Iron / Vermilion | `#51565C` | `#858B8D` | `#D84C39` |
| B — Ash / Carmine | `#99968C` | `#43454A` | `#AC303C` |
| C — Graphite / Ember | `#37383D` | `#6D7075` | `#DB7040` |

A is the suggested first test, based on existing asset continuity and stronger warm identification. B tests an inverted, light industrial silhouette; C tests darker mass and burnt-orange identity. The candidates are new proposals, not extracted or approved colors. Avoid relying on red hue alone for gameplay friend/foe recognition, especially on green terrain. Check luminance, silhouette and HUD independently.

Logo explorations (not approved): Bastion (compact crenellated fortress / downward shield); Crown (three heavy connected blocks with a horizontal top rhythm, not a second trident); Grip (two inward opposing angular jaws with a central negative space). Keep any selected sign one-color, solid, compact, distinct from D1 and readable on aircraft wings, vehicle hulls and tiny icons. Avoid direct copies of real-world heraldry. No lore, repaint or production logo is locked in this atom.

Next decision: compare a few monochrome emblem sketches and palette tests side by side at gameplay scale. No Unity changes required for this documentation pass.
