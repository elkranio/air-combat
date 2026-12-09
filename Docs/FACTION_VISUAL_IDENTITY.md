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

### Current direction — Burgundy / Black Iron / Ivory

2026-12-10 | User rejects institutional gray as the primary faction identity. Concept comparison of burgundy/black with old gold (A), ivory (B), and bronze (C) favors B: ivory separates Dominion from Trident gold. A is a reserve; C lacks contrast. The comparison was conceptual, not an actual Unity Harrier render. The following sRGB swatches are working proposals for the next in-engine pass, not an approved production paint recipe.

| Role | Working sRGB hex | Usage |
| --- | --- | --- |
| Burgundy | `#702536` | Primary faction paint / broad identification fields |
| Black Iron | `#211D22` | Dark structural mass, panels, silhouette |
| Ivory | `#D9CEB4` | Monochrome insignia, restrained high-contrast accent |

Faction identity is not a mandatory three-color paint job for every vehicle. Use a family resemblance rather than identical ratios or graphic layouts. Gray remains valid as a functional equipment finish, not the defining faction palette. No change to tactical friend/foe UI or detection rules.

| Vehicle family | Working art direction (not a locked material recipe) |
| --- | --- |
| Combat fighters / elite aircraft | Full faction livery; vary the dominant burgundy/black mass, with restrained ivory accents. Harrier, Jackal, Viper, Interceptor and future M4 Revenant are suitable tests. |
| Reconnaissance UAV (RE01 Watcher, Reaper-like role) | Practical light or medium neutral gray body, limited burgundy identification bars, optional small contrast insignia. No ornate fighter livery. Retain the Watcher name and role. |
| Ground combat / SAM / AA | Test functional muted armor (e.g. warm earth, dusty dark olive or brown-black) with larger coherent burgundy panels on housings or armor and small ivory identification. Avoid both a green vehicle with a token stripe and a uniformly parade-painted tank. |
| Naval / carrier / transport | Adapt palette by role and visible scale: restrained burgundy/ivory markings on practical finishes, stronger faction graphics on command or high-visibility surfaces. Test separately; not yet approved. |

### Insignia study 01 — candidates

![Dominion insignia study](Dominion_Insignia_Study01.svg)

[Editable vector comparison](Dominion_Insignia_Study01.svg): A Bull (broad swept horns and compact head), B Ram (angular coils), C Crown (broad imperial silhouette), D Bastion (fortress/shield). All use a single solid ivory color on burgundy. 32/24/16-pixel nominal scale samples are included; actual gameplay readability is unverified. A Bull was selected for refinement; see the working A3 mark below. Avoid direct copies of existing franchise or real-world marks, and avoid fine heraldic detail. This historical comparison is not a legal clearance.

### A3 Upright Bull — selected working insignia

![Dominion A3](Dominion_A3.svg)

2026-12-10 | User selects A3 Upright from Bull Study 02 by a narrow margin over A2: at miniature sizes it reads less like a demon. The [standalone A3 vector](Dominion_A3.svg) preserves the exact selected path from [Bull Marks 02](Dominion_Bull_Marks02.svg), with only the sheet's translation removed. One solid silhouette, wide blunt muzzle, raised horn tips, default ivory `#D9CEB4` on burgundy `#702536`. No added eyes, outlines or heraldic ornament. A3 is the working mark, not a final production or trademark clearance; validate on actual vehicles and at gameplay scale. No faction-wide repaint yet.

### WATCHER01 — geometry comparison

See [Watcher shape review](WATCHER_SHAPE01.md). User selects W0 original without geometry changes. [WATCHER02 paint review](WATCHER_PAINT02.md) compares three practical gray/ burgundy A3 recipes on that exact shape; production selection pending. Compare full burgundy/black/ivory fighter liveries on Harrier in its existing livery sandbox later. M4 remains a reserved future Dominion aircraft, not a commissioned combat unit. Ground/sea palettes follow separate tests. Production RE01, missions and combat behavior unchanged by WATCHER01.

Earlier Iron/Vermilion, Ash/Carmine and Graphite/Ember proposals are superseded as the primary faction direction; retain them in Git history, not as active candidates. Do not rely on red hue alone for gameplay friend/foe recognition; assess luminance, silhouettes and HUD independently.
