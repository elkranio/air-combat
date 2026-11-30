# ART01 — High-End Low-Poly Airfield Lab

Independent art benchmark, not a mission. Goal: a repeatable high-end low-poly hero sector in the actual game renderer and at gameplay camera scale. Reference: green airbase with arched shelter, aircraft, warehouse, pavement markings, containers, communications tower and vegetation.

## ART01a — foundation

Open Unity menu `Air Combat > Art Lab > ART01 - Create Green Foundation` once. All newly generated assets and the scene live inside `Assets/_Project/ArtLab/`. The scene is not added to build settings. Do not regenerate after authoring; subsequent atoms extend this scene. The lab clones the existing ArcadeCombat URP asset for Play mode; its renderer resources remain shared, read-only. Scene-local lighting and materials, no mission scripts or player prefab. The runtime observer restores the previous quality pipeline on disable. Edit-mode preview uses the project's current pipeline; Play mode is the comparison baseline.

Play: 1 reference framing (pitch 50, yaw -35, size 74), 2 gameplay framing (pitch 50, yaw 0, size 80), 3 overview. All are fixed views, no automatic motion. No need to fly or use Play continuously. The initial scene contains a 480 x 432 faceted terrain mesh with collider, shallow terrain relief outside the paved area, provisional road, apron and taxiway with colliders and marks, reserved placement anchors, and provisional trees for palette comparison. Hangar mouth anchor faces -Z (model orientation to be checked in next atom). No final architecture or aircraft yet. No runtime effects.

Acceptance: scene saves and reopens; no errors in Play; green palette, coherent ground seams, camera framing, tree shadows and flat paving visible. Compare screenshots from views 1 and 2, preferably 16:9. Save and commit generated assets only after inspection. Next: arch hangar geometry and apron detail; later warehouse, aircraft, props, terrain polish, lighting and VFX.
