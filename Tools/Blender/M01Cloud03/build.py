"""Blender background authoring and FBX export for the six CLOUD03 meshes.

blender --background --factory-startup --python-exit-code 1 --python Tools/Blender/M01Cloud03/build.py
blender --background Resources/Blender/M01_CLOUD03/Cloud03.blend --python-exit-code 1 --python Tools/Blender/M01Cloud03/build.py -- --export-only
"""

import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector


ROOT = Path(__file__).resolve().parents[3]
SOURCE = ROOT / "Resources/Blender/M01_CLOUD03/Cloud03.blend"
ART = ROOT / "Assets/_Project/Art/Environment/M01CloudStudy03"
COLOR = "Cloud Facets"
METERS = 19.0

# Blender X, Y, Z; radii along those axes; yaw in degrees. Islands are
# authored separately so voxel fusion never closes D's intentional gaps.
SHAPES = {
    "A_Compact_Cumulus": (404, [
        [
            (-.78, -.12, -.43, 1.43, 1.04, .53, -14),
            (.69, .04, -.41, 1.19, .89, .54, 18),
            (-.53, .25, .48, 1.08, .95, 1.15, -19),
            (.67, .33, .08, .93, .78, .76, 11),
            (-1.25, -.33, -.03, .76, .68, .69, -18),
            (.06, -.57, -.17, 1.13, .82, .56, 33),
            (1.34, -.33, -.23, .62, .60, .46, 25),
            (-.42, .94, .36, .51, .49, .62, 0),
        ],
    ]),
    "B_Elongated_Cumulus": (498, [
        [
            (-1.53, .13, -.42, 2.04, .79, .37, 12),
            (1.21, -.21, -.43, 2.27, .88, .37, -13),
            (-.18, -.03, .06, 1.32, 1.08, .94, -21),
            (.62, .45, .35, 1.12, .80, .83, 15),
            (1.66, -.36, -.17, 1.23, .70, .56, -29),
            (-2.03, .46, -.09, .94, .59, .54, 20),
            (-3.05, .17, -.22, .72, .44, .36, -9),
            (.49, -.74, -.22, 1.18, .66, .47, -9),
            (2.79, -.68, -.36, .75, .41, .32, -19),
        ],
    ]),
    "C_Layered_Cloud_Bank": (710, [
        [
            (-1.65, -.51, -.47, 2.06, 1.18, .49, 9),
            (1.55, -.37, -.46, 2.30, 1.17, .50, -8),
            (-1.58, .66, -.12, 1.74, .94, .58, -4),
            (.66, .74, .05, 2.02, 1.02, .70, 5),
            (-2.49, .56, .12, 1.05, .86, .65, 13),
            (-.86, 1.15, .41, 1.37, .82, .71, -21),
            (1.22, 1.00, .33, 1.07, .78, .72, -14),
            (2.48, .05, -.17, 1.23, .79, .53, -21),
            (-2.15, -.98, -.22, 1.37, .58, .48, 12),
            (-.32, -1.02, -.36, 1.51, .66, .38, -17),
            (1.42, -.88, -.32, 1.61, .65, .43, 8),
            (3.03, -.69, -.33, .92, .48, .33, -12),
        ],
    ]),
    "D_Broken_Cloud_Cluster": (560, [
        [
            (-.43, .39, -.36, 1.23, .81, .47, -11),
            (-.86, .53, .16, .87, .73, .72, 12),
            (.34, .57, .15, .81, .80, .84, 19),
            (.75, .31, -.09, .77, .70, .55, 14),
            (-.65, -.22, -.23, .80, .60, .55, -19),
        ],
        [
            (-2.89, -.36, -.51, .93, .46, .32, 15),
            (-2.76, -.25, -.27, .61, .46, .39, 19),
            (-3.46, -.44, -.41, .61, .31, .23, -8),
        ],
        [
            (2.64, -.23, -.51, .99, .60, .36, -17),
            (2.81, -.12, -.29, .65, .48, .44, 20),
            (3.31, -.44, -.41, .45, .40, .31, -23),
        ],
        [
            (.46, -1.91, -.70, .71, .37, .24, -13),
            (.59, -1.84, -.58, .43, .33, .28, -15),
        ],
    ]),
    "E_Dense_Faceted_Cloud": (1110, [
        [
            (-1.17, -.34, -.47, 1.85, 1.15, .53, -14),
            (1.40, -.23, -.47, 1.72, 1.14, .56, 17),
            (-1.79, .22, .11, 1.06, .94, .82, -11),
            (-.53, .29, .67, 1.02, .99, 1.21, 4),
            (.71, .35, .29, 1.11, 1.07, .86, -23),
            (1.78, .54, .30, .89, .86, .92, 15),
            (2.42, -.19, -.07, .73, .66, .66, 26),
            (-2.37, -.46, -.25, .71, .60, .51, -20),
            (-1.52, -.95, -.12, .76, .71, .65, -17),
            (-.49, -.66, .11, 1.02, .72, .68, -18),
            (.66, -.61, -.08, .84, .83, .71, 25),
            (1.58, -.56, -.05, .91, .82, .62, 8),
            (-.91, 1.12, .87, .66, .66, .76, 8),
            (.37, 1.29, .42, .70, .56, .68, -23),
            (1.38, 1.36, .23, .83, .67, .54, 13),
        ],
    ]),
    "F_Mountain_Cloud": (530, [
        [
            (-.52, -.52, -.35, 2.49, .89, .49, 14),
            (1.57, .15, -.39, 2.09, .94, .42, 18),
            (-2.14, -.85, -.19, 1.32, .76, .55, 16),
            (-1.31, -.32, .24, 1.29, .86, .81, 19),
            (.20, -.48, -.04, 1.38, .84, .60, 12),
            (.89, .30, -.01, 1.55, .81, .49, 23),
            (2.13, .43, -.16, 1.07, .73, .54, 8),
            (3.00, .72, -.30, 1.02, .52, .35, 16),
            (-1.07, -1.10, -.23, .74, .59, .52, -21),
            (.65, -.87, -.28, .86, .61, .38, 17),
        ],
    ]),
}


def activate(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def build_island(name, lobes, triangles):
    parts = []
    for i, (x, y, z, rx, ry, rz, angle) in enumerate(lobes):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=4, location=(x, y, z),
                                              rotation=(0, 0, math.radians(angle)))
        part = bpy.context.object
        # Broad deformation keeps the crests off-center and the bellies round.
        for vert in part.data.vertices:
            u, v, w = vert.co
            tilt = .10 + .026 * (i % 4)
            vert.co = (rx * (u + tilt * w * w), ry * (v + .14 * u * w),
                       rz * (w + .11 * u * v - .11 * u))
        parts.append(part)
    activate(parts[0])
    for part in parts[1:]:
        part.select_set(True)
    bpy.ops.object.join()
    obj = bpy.context.object
    obj.name = name
    obj.data.remesh_voxel_size = .052
    bpy.ops.object.voxel_remesh()
    smooth = obj.modifiers.new("Round billow joins", "SMOOTH")
    smooth.factor = .85
    smooth.iterations = 23
    bpy.ops.object.modifier_apply(modifier=smooth.name)
    decimate = obj.modifiers.new("Readable facet size", "DECIMATE")
    decimate.ratio = triangles / (2 * len(obj.data.polygons))
    decimate.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=decimate.name)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return obj


def facet_colors(mesh):
    color = mesh.color_attributes.new(name=COLOR, type="FLOAT_COLOR", domain="CORNER")
    # The FBX mapping sends Blender +X/+Y toward Unity west/south.
    blue_side = Vector((.72, .62, .20)).normalized()
    depth = min(v.co.z for v in mesh.vertices)
    ceiling = max(v.co.z for v in mesh.vertices)
    cold = Vector((.39, .59, .80))
    pearl = Vector((.99, .99, 1.0))
    for face in mesh.polygons:
        face.use_smooth = False
        n = face.normal
        altitude = (face.center.z - depth) / (ceiling - depth)
        belly = .27 * max(0.0, -n.z)
        shade = .56 * max(0.0, n.dot(blue_side))
        white = min(1.0, max(0.0, .30 + altitude * .79 + .17 * n.z - belly - shade))
        white = white * white * (3 - 2 * white)
        tint = cold.lerp(pearl, white)
        for loop in face.loop_indices:
            color.data[loop].color_srgb = (*tint, 1.0)
    mesh.color_attributes.active_color = color


def audit(obj, expected_islands=None):
    mesh = bmesh.new()
    try:
        mesh.from_mesh(obj.data)
        assert all(len(f.verts) == 3 and f.calc_area() > 1e-8 for f in mesh.faces), obj.name
        assert all(e.is_manifold and e.is_contiguous for e in mesh.edges), obj.name
        unseen = set(mesh.verts)
        islands = 0
        while unseen:
            queue = [unseen.pop()]
            for vert in queue:
                for edge in vert.link_edges:
                    neighbor = edge.other_vert(vert)
                    if neighbor in unseen:
                        unseen.remove(neighbor)
                        queue.append(neighbor)
            islands += 1
        assert expected_islands is None or islands == expected_islands, (obj.name, islands)
        assert mesh.calc_volume(signed=True) > 0, obj.name
        assert obj.data.color_attributes.get(COLOR) and not any(p.use_smooth for p in obj.data.polygons), obj.name
        print(f"{obj.name}: {len(mesh.faces)} triangles, {islands} closed islands")
    finally:
        mesh.free()


def build():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    preview = bpy.data.materials.new("Cloud Facets")
    preview.use_nodes = True
    nodes = preview.node_tree.nodes
    attribute = nodes.new("ShaderNodeVertexColor")
    attribute.layer_name = COLOR
    preview.node_tree.links.new(attribute.outputs["Color"], nodes.get("Principled BSDF").inputs["Base Color"])
    nodes.get("Principled BSDF").inputs["Roughness"].default_value = 1.0

    objects = []
    for name, (budget, islands) in SHAPES.items():
        weights = [sum((rx * ry * rz) ** (2 / 3) for _, _, _, rx, ry, rz, _ in lobes) for lobes in islands]
        parts = [build_island(name, lobes, round(budget * weight / sum(weights)))
                 for lobes, weight in zip(islands, weights)]
        activate(parts[0])
        for part in parts[1:]:
            part.select_set(True)
        if len(parts) > 1:
            bpy.ops.object.join()
        obj = bpy.context.object
        obj.data.name = name
        for vert in obj.data.vertices:
            vert.co *= METERS
        obj.data.update()
        facet_colors(obj.data)
        obj.data.materials.append(preview)
        audit(obj, len(islands))
        objects.append(obj)

    # Lay the six editable objects out as a study sheet. FBX uses centered objects.
    for i, obj in enumerate(objects):
        obj.location = ((i % 2 - .5) * 195, (1 - i // 2) * 120, 0)
    activate(objects[0])
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                view = area.spaces.active
                view.clip_end = 2000
                view.region_3d.view_distance = 410
                view.region_3d.view_rotation = Vector((0, -1, .95)).to_track_quat("Z", "Y")
                view.region_3d.view_perspective = "ORTHO"
                view.shading.color_type = "VERTEX"
    SOURCE.parent.mkdir(parents=True, exist_ok=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE), compress=True)


def export():
    ART.mkdir(parents=True, exist_ok=True)
    for name, (_, islands) in SHAPES.items():
        obj = bpy.data.objects[name]
        audit(obj, len(islands))
        activate(obj)
        location = obj.location.copy()
        try:
            obj.location = (0, 0, 0)
            bpy.context.view_layer.update()
            bpy.ops.export_scene.fbx(filepath=str(ART / (name + ".fbx")),
                                     use_selection=True, object_types={"MESH"},
                                     axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                                     apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                                     mesh_smooth_type="FACE", colors_type="LINEAR",
                                     use_triangles=True, bake_anim=False)
        finally:
            obj.location = location


if __name__ == "__main__":
    if "--export-only" not in sys.argv:
        build()
    export()
