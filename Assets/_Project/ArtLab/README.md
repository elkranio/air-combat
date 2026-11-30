# ART01 — High-End Low-Poly Airfield Lab

Independent art benchmark, not a mission. Goal: a repeatable high-end low-poly hero sector in the actual game renderer and at gameplay camera scale. Reference: green airbase with arched shelter, aircraft, warehouse, pavement markings, containers, communications tower and vegetation.

## ART01a — foundation

Open Unity menu `Air Combat > Art Lab > ART01 - Create Green Foundation` once. All newly generated assets and the scene live inside `Assets/_Project/ArtLab/`. The scene is not added to build settings. Do not regenerate after authoring; subsequent atoms extend this scene. The lab clones the existing ArcadeCombat URP asset for Play mode; its renderer resources remain shared, read-only. Scene-local lighting and materials, no mission scripts or player prefab. The runtime observer restores the previous quality pipeline on disable. Edit-mode preview uses the project's current pipeline; Play mode is the comparison baseline.

ART01b supersedes the earlier alternate cameras: Game view / Play use only the fixed oblique lab framing (pitch 50, yaw -25, orthographic size 80; production yaw remains 0). Use Scene view for authoring only. No automatic motion or camera hotkeys. No need to fly or use Play continuously. The initial scene contains a 480 x 432 faceted terrain mesh with collider, shallow terrain relief outside the paved area, provisional road, apron and taxiway with colliders and marks, reserved placement anchors, and provisional trees for palette comparison. Hangar mouth anchor faces -Z (model orientation to be checked in next atom). No final architecture or aircraft yet. No runtime effects.

Acceptance: scene saves and reopens; no errors in Play; green palette, coherent ground seams, camera framing, tree shadows and flat paving visible. Compare at production pitch and scale, preferably 16:9. Lab yaw is deliberately oblique; production camera is unchanged. Save and commit generated assets only after inspection. Next after ART01b: warehouse, aircraft, props, terrain polish, lighting and VFX.

## ART01b — arched shelter

Open the saved ArtLab scene and run `Air Combat > Art Lab > ART01b - Build Arch Hangar` once; save the scene. The installer will not overwrite existing hangar assets or a populated mouth anchor. It creates a reusable prefab and all its meshes/materials in `Generated/ArchHangar/`. Local origin is the mouth; front faces -Z, shell extends +Z. The shelter is 37 units wide, 46 deep and approximately 22 high, with a hollow 24-segment arch and explicit smooth normals, separate inner and outer materials, standing seams, interior frames, a rear wall, open door placeholders and safety markings. Shell/rear wall have static mesh colliders; the paved ground remains the foundation's collider. No vehicle, animation, lighting overhaul or campaign references. Review silhouette, entrance readability, panel joints, shadows and scale in the actual game camera. Door leaves and lamp diffusers are provisional static details, not operating doors or real lights.

### ART01b camera adjustment

Open ArtLab and run `Air Combat > Art Lab > ART01b - Apply Oblique Camera`, then save the scene. The menu restores the existing hangar prefab only if its mouth anchor is empty. The runtime view uses the same fixed pose. No model or mission assets are changed.

## ART01c — fighter visual study

Open the saved ArtLab scene and run `Air Combat > Art Lab > ART01c - Build Fighter Study` once, then save. Creates `Generated/AircraftStudy/AL02_Lynx_Study.prefab` and its own materials and faceted meshes. Fictional twin-engine Lynx study, approximately 13.42 units nose-to-tail and 10.32 wingspan. Local +Z forward; parked facing the taxiway in front of the arch shelter. Blue-grey two-tone paint, orange wing tips, contrasting canopy, graphic intake faces, exhausts, separate control surface meshes and deployed gear. Static visual only: no collision, player controller, weapons, animated gear or combat prefab changes. Compare using the existing oblique camera at orthographic size 80, with readability at smaller apparent scale as a design constraint; no camera changes. Acceptance: clean silhouette, gear sits on pavement, visible color separation, no holes or obvious intersecting surfaces, prefab/scene save and reopen. Future animation requires real pivot and rig authoring; the separated meshes alone are not a finished rig.

## ART01c2 — fighter V2 comparison

Run `Air Combat > Art Lab > ART01c2 - Build Fighter V2` in the saved ArtLab scene. V2 has independent geometry/material assets in `Generated/AircraftStudyV2/`. V1 and production Lynx remain untouched. Compare three aircraft in the same fixed view. V2 has a blended canopy sill and spine, tapered radome, recessed intake/nozzle ducts, tapered fin thickness, wider gear stance and wheel hubs. Paint values remain identical to V1 to isolate the geometry experiment. `ART01c2 - Toggle V2 85 Percent Scale` switches between 100% and 85%, keeping wheels on the apron; save if desired. Neither menu changes the camera or combat assets. Inspect silhouettes, cavity shading, seams, ground contact and small-scale legibility. Static only; no flight rig. Next: alternate material palettes on the accepted geometry.

### ART01c3 — continuous fuselage

Run `Air Combat > Art Lab > ART01c3 - Blend V2 Fuselage` in saved ArtLab. The V2 dorsal tube is removed from the prefab and the central hull crown is widened and blended into one mesh using the hull material. The old unused spine mesh is retained for rollback. V1, wings, gear, ducts, paint slots and camera are unchanged. The V2 builder also uses the continuous hull for fresh creation.

### ART01c4 — low-profile fuselage

Run `Air Combat > Art Lab > ART01c4 - Flatten V2 Fuselage` in saved ArtLab. The central crown is lowered about 23–25% behind the cockpit, widened slightly, with unchanged belly height and forward rings. The editor saves a new `Central_fuselage_C4.asset`, updates the existing V2 prefab, removes any remaining separate `Dorsal spine`, and verifies the saved prefab after reimport. Old geometry assets remain for rollback. Fresh builds use the new hull profile. No changes to camera, paint, V1, wings, gear, ducts or production Lynx. Save and commit the new mesh, its meta, and the changed prefab, not just the generator. Inspect the result at the same fixed camera scale before paint trials.


## ART01d — livery comparison

Open and save ArtLab, run `Air Combat > Art Lab > ART01d - Build Livery Comparison`, then save again. Adds a three-aircraft row on the left of the apron: baseline Trident, Dark Combat (graphite and muted red), Arctic (light grey, slate blue and orange). All use the accepted C4 geometry, at identical size and heading, with the original gear, intake/nozzle and metal materials. Dark Combat and Arctic are prefab variants with independent paint materials in `Generated/LynxLiveries/`; base meshes are inherited rather than copied. Existing comparison aircraft and camera are untouched. No texture patterns, camouflage decals, flight controls or campaign changes. Compare silhouette and contrast in the same fixed game view. Commit the scene and all new assets/metas together.

## ART01e — operational apron composition

Open and save ArtLab, run `Air Combat > Art Lab > ART01e - Build Aircraft Parking`, then save again. The menu checks the expected ART01d scene and C4 prefab/variant references before changing anything. It replaces only the six aircraft comparison instances and three obsolete stand marks; all existing aircraft, livery, mesh and material assets are retained. The new row has four numbered 18 x 25 stands at x -99, -77, -55, -33, three occupied by Trident, Dark Combat and Arctic C4 aircraft facing the taxiway, and one empty. Rounded guide branches join a common taxi spine and existing hangar/taxiway guide. Scene-only marks reuse foundation materials and have no colliders or cast shadows. Aircraft remain static visual instances with no flight or combat code. The warehouse anchor, hangar, camera, terrain and existing missions are unchanged. Compare composition at the fixed game view and commit the saved scene. Future atoms add warehouse, support vehicles and prop clusters.

### ART01e2 — separate parking and hangar access

In saved ArtLab run `Air Combat > Art Lab > ART01e2 - Separate Parking and Hangar`, then save. Requires ART01e parking already present. The row shifts 10 units west (stand centers -109, -87, -65, -43) and the arch shelter shifts 20 units east (mouth x=8), maintaining the existing apron bounds and creating a 23.5-unit gap between the last painted bay and the shelter shell. Parking has its own curved exit to the main taxiway at x=-20; the hangar lead-in is separate at x=8. All aircraft, stand sizes, numbering, materials, terrain, warehouse anchor and camera are unchanged. Scene-only and undoable; do not run twice. Save and commit the scene.

## ART01f — rectangular maintenance hangar

In saved ART01e2 ArtLab, run `Air Combat > Art Lab > ART01f - Build Maintenance Hangar`, then save. Adds a standalone prefab and assets under `Generated/RectHangar/`. The empty warehouse anchor moves from (-85, .08, 29) to (-85, .08, 16) so the 60 x 40 footprint stays on the apron (x -115 to -55; z 16 to 56). Local front faces -Z. Shallow gable roof, panel seams, skylight strips, structural framing, two bays (left closed, right open), separate door leaves, static colliders for major solids, side utility fixtures. The closest stand numbering is at z about -11, leaving a clear service area. No new taxi guide, functional doors, light sources, or gameplay code. Camera, aircraft, shelter, paving and existing mission assets unchanged. Check silhouette and facade readability in the fixed game view, then commit scene and generated assets together. Do not regenerate over existing assets.

## ART01g — hardened aircraft shelters

Open and save ArtLab, run `Air Combat > Art Lab > ART01g - Build Hardened Shelters`, then save the scene. The new reusable `Generated/HardenedShelter/AL04_HardenedShelter.prefab` has a 19.2 x 24 concrete shell (11.6 high before vents), a 2-unit wall section, a real interior, separate sliding door leaves, cast-concrete joints, roof vents and static structure/door colliders. Three instances at x -34, -4, 26, with portal z=24: H01 open with a partially rolled-out C4 Lynx, H02 closed, H03 open and empty. The outer door fittings extend to roughly 13.5 units on each side of the center. All sit on the current apron with a separate shared guide at z=7 and exit at x=8. Only the old arch scene instance and its two dedicated guide marks are removed; the old prefab/assets, maintenance hangar, open parking, terrain, camera and all combat assets are retained. The door positions are static prefab overrides, not a functional repair, damage or protection system. Inspect silhouette, openings, spacing and visual composition in the fixed game view. Commit the scene and new assets/metas together. Do not regenerate over existing assets.
