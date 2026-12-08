# Lighting — shared URP rig

The authored sunlight prefab is `Assets/_Project/Prefabs/Environment/CombatLightingRig.prefab`. One scene sun; `CombatLightingRig` manages light/ambient settings and restores global settings on disable. Do not add another directional sun or bake its shadows into albedo.

`Assets/_Project/Settings/ArcadeCombat_URP.asset` is the project-wide production pipeline (600 units, four cascades, 4096 atlas, MSAA 4x). Graphics Settings owns the profile; CombatLightingRig owns only lighting and ambient state. Historical lab profiles are inactive references. Quality/cost is not a concluded performance benchmark. See [RENDER01](Docs/RENDER01.md).

Fly at the actual camera settings over ground, plateau, rocks and airfield; check shadow clipping in the viewport, cascade transitions, terrain self-shadowing and frame time. Sandbox altitude comparison 7/8/9 is useful for diagnosis. Mission01 flat faceted ground was configured to receive rather than cast shadows to avoid striping. Verify behavior in both working scenes before changing global rendering settings.
