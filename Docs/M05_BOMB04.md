# M05 BOMB04 — carrier bomb surface and next atoms

2026-12-08 | Master baseline `8c9b53a3e1693108f14bb5b29d072b01d06dd76d`; designed to stack after MORAY07 without touching its code or documentation hunks. User reports the BOMB03 cross disappears over the A2 carrier (it is projected onto the map below the deck). Fix only the bomb surface first.

M05 binds the actual saved carrier to ArcadeBombLauncher. BOMB04 caches the readable native carrier meshes and queries the earliest triangle contact along the existing bomb clip, using live part transforms (including the lift). The same contact function serves the straight-flight prediction and actual bomb surface collision; existing turn scatter, ground/river/water, blast, damage and cooldown remain unchanged. The cross samples the carrier's visible surface when the predicted impact is on the ship; arms extending over an edge stay at the impact height instead of dropping down to the sea. No global colliders, physics layers, mesh or scene changes. M04 and other callers keep their previous surface policy. Existing ground-target/terrain collision ordering remains in the actual projectile path; preexisting turn scatter/target-hit differences are not removed.

## Review

Apply/check patch and compile. No installer. Play Mission05_Airshow with Start After Atlas; use the existing invulnerability/debug options if needed to reach the carrier. Inspect the cross over sea, flat deck, deck edge, lift (up/down), bridge and each decorative defense module; drop in straight flight and verify impact FX occurs on the predicted ship surface, not underneath. Check R, Tab and regular Moray/land bombing. Carrier has no functional AA or new damage receivers in BOMB04. Cached mesh data assumes the existing readable native A2 meshes; verify cost near the carrier in Unity. No Unity runtime check performed by patch author.

## Current finale queue (supersedes prior carrier-PVO deferral)

1. BOMB04: deck bomb surface/cross; local verification first.
2. CARRIERAA01: isolated A2 sandbox with four existing DefenseModule visuals, one shared cyclic fire scheduler, three seconds between actual shots, skip destroyed slots without changing cadence; initial range 430u from Picket, reuse existing Picket missile/telegraph behavior. One successful BOMB03 hit per module. No mission AA yet.
3. CARRIERAA02: player attack-run playtest, visual cue, damage and surviving-slot cadence; tune after observation.
4. STRIKE01: model friendly strike aircraft and large fictional missile; STRIKE02: timed two-aircraft sortie, straight outbound route, one shot each, return. Initial strike release-distance candidate 3x nominal cruise bomb throw (~135u); measure in-game. No new Moray.
5. MORAY08: surviving four Moray prioritize living friendly aircraft over sea; test target lifetime and the MORAY07 pursuit regression. FINALE01: one successful bridge strike sufficient, second missile redundant, both friendly aircraft lost means failure; returning at least one survivor after bridge destruction is provisional. Integrate accepted AA and sortie only after standalone checks.
6. BALANCE01/EDGE01: full M05 overlap, arrival timing, exposed deck-aircraft damage, missing slots, retry, final lifecycle and polish. No extra mechanics unless needed.
