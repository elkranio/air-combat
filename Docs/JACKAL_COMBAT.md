# Jackal — arcade gun-pass fighter

V5 appearance and JACKAL08 tracers accepted as good enough. CombatSandbox mode 10; Air Combat > Sandbox > Jackal selects the mode, `jackalCount` in Inspector selects 1-3 aircraft. Existing Kestrel AC01 + AAM. R retries. Not integrated into campaign.

Independent approach / prepare / strafe / breakaway / reposition loops; no special counterturn or immunity. 8 HP, speeds 95/55/105, 0.7 s cyan warning, up to 1.5 s gunfire at 16 rounds/s, 6 s individual recovery. Group stagger and 0.9 s minimum spacing between preparations. Individual threat deliberately modest; use groups and mixed threats. Dedicated rounds survive shooter death until expiry/hit/reset. Accepted hot-core tracers width 0.40, length 8; final VFX polish deferred.

Visual source: `Tools/Blender/build_jackal.py`, `Resources/Blender/Jackal.blend`, `Assets/_Project/Editor/JackalGeometry.json`; existing Jackal prefab and mesh/material GUIDs retained. Old V1-V5 installer notes are in Git history, not current setup. No scene regeneration.
