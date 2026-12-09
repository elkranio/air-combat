# Lynx character aircraft review

Open [Lynx_Character_Review.unity](Lynx_Character_Review.unity), enter Play Mode and give the Game view keyboard focus. F6 restores PF02. F7–F11 swap the five mesh bindings on the live Lynx. The starting scene is a copy of Mission01_Landscape_Working. All six choices share its camera, flight controller, colliders, weapons and effects.

[Matched four-view comparison](../../../Docs/LynxCharacterStudy/Comparison.png)

| Key | Chassis prefab | Design | Triangles | Span × height × length | Gameplay image |
| --- | --- | --- | ---: | --- | --- |
| F6 | Original PF02 | Stock twin-tail Lynx | 900 | 9.56 × 2.84 × 13.45 | [PF02](../../../Docs/LynxCharacterStudy/PF02.png) |
| F7 | [Shrike](Models/Shrike/Shrike.prefab) | Narrow waist with forward-reaching wingtips and swept tail paddles. The two orange tips bracket the cockpit in the overhead view. | 720 | 9.88 × 2.39 × 13.42 | [Flight](../../../Docs/LynxCharacterStudy/Shrike.png) |
| F8 | [Halcyon](Models/Halcyon/Halcyon.prefab) | A high forward wing and low return spar close around two open windows. The single dorsal sail gives the outline a clear front and rear. | 696 | 10.12 × 2.56 × 13.45 | [Flight](../../../Docs/LynxCharacterStudy/Halcyon.png) |
| F9 | [Vesper](Models/Vesper/Vesper.prefab) | A tailless mantle curves back into two hooks. Raised inlet lips define the shoulders. Its broad planform rolls down to the shallowest profile of the set. | 704 | 10.61 × 1.49 × 13.44 | [Flight](../../../Docs/LynxCharacterStudy/Vesper.png) |
| F10 | [Trident](Models/Trident/Trident.prefab) | Two long shoulder spines flank the central spear. An aft delta joins them, with low splayed fins above the outlets. | 816 | 9.66 × 1.92 × 13.45 | [Flight](../../../Docs/LynxCharacterStudy/Trident.png) |
| F11 | [Crosswind](Models/Crosswind/Crosswind.prefab) | A diagonal wing crosses the fuselage. Unequal tail surfaces answer its sweep and the two orange end caps make the asymmetry deliberate. | 672 | 10.24 × 2.37 × 13.44 | [Flight](../../../Docs/LynxCharacterStudy/Crosswind.png) |

Dimensions include tails and fittings. Each candidate uses five baked flat-shaded meshes and the existing five PF02 material bindings. The reusable chassis prefabs include both engine anchors, both cannon mounts, the missile mount and the nose socket. The switch leaves the existing renderer instances and gameplay chassis in place.

## Review conditions

The full-frame images use the actual E1 / Main Camera at 1280 × 720, with the player at (−936, 78, −716) facing north and the follow rig snapped at 50° pitch. Only the screen overlay was excluded. On the sheet, the terrain views are unscaled pixel crops. The three enlarged views use common orthographic inspection cameras, scene light and a plain background. The bank pose uses 37° of roll.

Unity compiled the study and reopened its saved scene. An Input System keyboard test selected all six choices in Play Mode. Each activated two stock plumes and emitted three test rounds through the existing autocannon. Both flash renderers were attached to the original muzzle sockets. Each candidate's mesh references matched its saved prefab. Geometry checks verified nondegenerate triangles, unit face normals consistent with winding, and flat normals across each face. Standalone GPU performance and campaign regression were not measured.

## Authoring

[CharacterAirframes.cs](Editor/CharacterAirframes.cs) defines five independent sets of body stations, wing sections, cockpit and tail layouts. [AirframeMesh.cs](Editor/AirframeMesh.cs) builds their closed sections, nozzle lips and material parts. To rebake in saved Edit Mode, use **Air Combat → Authoring → Lynx Character Study → Bake and open review** or call `LynxCharacterStudy.CharacterReviewAuthoring.Bake()`. The bake updates this package's meshes, chassis prefabs and review scene.
