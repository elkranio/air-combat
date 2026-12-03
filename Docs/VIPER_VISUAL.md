# Viper V1 — visual study

Fictional Dominion arcade flyby fighter, intended to have a distinct wide silhouette. Visual-only first pass; no AI, damage, firing or physics. Length 12.88 units, span 13.40 units. Broad kinked wings, compact twin-engine hull, muted grey-green paint, red accents, four separate cosmetic rocket props. The shape and paint are provisional pending game-view review.

`Tools/Blender/build_viper.py` is the reproducible source. Running it with Python emits `Assets/_Project/Editor/ViperGeometry.json`; running with Blender in factory-empty background mode additionally saves `Resources/Blender/Viper.blend`. JSON is included for immediate Unity review without requiring Blender. The generator validates each part's closed topology and triangle area.

In Unity, run **Air Combat > Sandbox > Viper - Build Visual Sandbox** once. It creates a separate `ViperVisualSandbox` scene with existing Lynx and IN01 references, the new visual prefab and shared daylight. **Toggle Comparison Scale** switches orthographic size between 23 (close) and 80 (nominal gameplay). No campaign or CombatSandbox scenes modified. No runtime tests claimed before local review. Future pass: revise silhouette if needed, then create an isolated fictional arcade encounter in CombatSandbox.
