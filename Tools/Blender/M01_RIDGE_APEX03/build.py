"""Build the three editable Blender massifs and the Unity-space mesh exports.

From the project directory:
    blender --background --factory-startup --python Tools/Blender/M01_RIDGE_APEX03/build.py

Primary ridge networks are defined by cross sections in sculpts.py. Sculpted rib and
gully paths shape the slopes before the section lattice is triangulated. All output
contains the single authoritative closed exterior, including the buried skirt.
"""
from collections import Counter, defaultdict
from pathlib import Path
import json
import math
import sys

import bpy
import numpy as np
from mathutils import Quaternion

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from sculpts import SCULPTS

ROOT = HERE.parents[2]
OUTPUT = ROOT / "Resources/Blender/M01_RIDGE_APEX03"
ATLAS = ROOT / "Assets/_Project/Art/Environment/M01MountainChunk02E/Faces_C.png"
RIM_Y = -18.0
SOLE_Y = -88.0

# Across-slope sample positions for the exposed shoulder, the two inner slopes
# and the lee shoulder. This topology follows the sculpt guides, not a point cloud.
STEPS = (
    (0, .13, .27, .45, .64, .83, 1),
    (0, .15, .34, .55, .81, 1),
    (0, .19, .43, .63, .82, 1),
    (0, .17, .35, .57, .74, .88, 1),
)

def smooth(t):
    t = min(max(t, 0), 1)
    return t * t * (3 - 2 * t)

def relief(x, z, path):
    best = None
    for a, b in zip(path, path[1:]):
        dx, dz = b[0] - a[0], b[1] - a[1]
        t = min(max(((x - a[0]) * dx + (z - a[1]) * dz) / (dx * dx + dz * dz), 0), 1)
        u = x - (a[0] + t * dx)
        v = z - (a[1] + t * dz)
        dist = math.hypot(u, v)
        if best is None or dist < best[0]:
            # Offset the gully's steep side so its opposite bank is broader.
            lean = .87 if dx * v - dz * u > 0 else 1.14
            width = (a[3] + t * (b[3] - a[3])) * lean
            height = a[2] + t * (b[2] - a[2])
            best = (dist, height * smooth(1 - dist / width))
    return best[1]

def station_rows(guide):
    for a, b in zip(guide, guide[1:]):
        count = max(1, round((b[0] - a[0]) / 14.8))
        for k in range(count):
            w = k / count
            yield [x + w * (y - x) for x, y in zip(a, b)]
    yield list(guide[-1])

def surface(sculpt):
    guide = sculpt["sections"]
    sections = list(station_rows(guide))
    points = []
    across = sum(len(s) - 1 for s in STEPS) + 1
    for row, v in enumerate(sections):
        z, *rest = v
        xs, yy = rest[:5], [RIM_Y, *rest[5:], RIM_Y]
        edge = row in (0, len(sections) - 1)
        z_step = min(z - sections[row - 1][0], sections[row + 1][0] - z) if not edge else 0
        for lane, steps in enumerate(STEPS):
            for j, t0 in enumerate(steps if lane == 3 else steps[:-1]):
                s = (lane + t0) * .25
                rim = edge or s in (0, 1)
                # Stagger lattice points, keeping every ridge/saddle anchor and
                # every perimeter point. This offsets diagonals without adding Y noise.
                t = t0
                if not rim and 0 < j < len(steps) - 1:
                    scale = min(steps[j + 1] - t0, t0 - steps[j - 1])
                    t += .15 * scale * math.sin(row * 2.43 + j * 2.05 + lane * 1.38)
                x = xs[lane] + t * (xs[lane + 1] - xs[lane])
                p = np.interp(t, steps, sculpt["profiles"][lane])
                y = yy[lane] + p * (yy[lane + 1] - yy[lane])
                dz = 0
                if not rim:
                    phase = (z - guide[0][0]) / (guide[-1][0] - guide[0][0])
                    dz = .45 * sculpt["skew"] * math.sin(math.pi * phase) * math.sin(2 * math.pi * s)
                    if 0 < j < len(steps) - 1:
                        dz += .085 * z_step * math.sin(row * 2.31 - j * 2.87 + lane * .82)
                    fade = smooth(min(s, 1 - s) / .16) * smooth(min(z - guide[0][0], guide[-1][0] - z) / 45)
                    y += fade * sum(relief(x, z + dz, path) for path in sculpt["features"])
                else:
                    y = RIM_Y
                points.append((x, y, z + dz))

    points = np.asarray(points, dtype=np.float64)
    def normals(faces):
        a,b,c = np.transpose(points[np.asarray(faces)], (1,0,2))
        n = np.cross(b-a,c-a)
        return n / np.linalg.norm(n,axis=1)[:,None]

    faces = []
    for row in range(len(sections)-1):
        for j in range(across-1):
            a = row * across + j
            b, d, c = a+1, a+across, a+across+1
            choices = (((a,d,c),(a,c,b)), ((a,d,b),(b,d,c)))
            options = []
            for pair in choices:
                n = normals(pair)
                if (n[:,1] > .0001).all():
                    t = points[np.asarray(pair)]
                    edges = ((t-np.roll(t,1,axis=1))**2).sum(axis=(1,2))
                    q = 2*np.sqrt(3)*np.linalg.norm(np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0]),axis=1)/edges
                    options.append((n[0] @ n[1] + .24 * q.min(), pair))
            if not options:
                raise ValueError(f"{sculpt['name']} folded lattice at section {row}, column {j}")
            faces.extend(max(options)[1])

    # In Unity's XZ plane this boundary follows the same outward winding as the surface.
    rim = (list(range(across-1,-1,-1)) + [r*across for r in range(1,len(sections))]
           + [(len(sections)-1)*across+j for j in range(1,across)]
           + [r*across+across-1 for r in range(len(sections)-2,0,-1)])
    return points, faces, rim, normals(faces)

def label_surface(sculpt, points, faces, normals):
    lo, hi, phase = sculpt["snow"]
    labels = []
    for triangle, n in zip(faces, normals):
        x,y,z = points[list(triangle)].mean(axis=0)
        # Snow rests on high shoulders and ledges. Exposed steep faces stay rock.
        snowline = lo + 11*math.sin((z-963)/73 + phase) + 9*math.sin((x-550)/62)
        if (y > hi and n[1] > .40) or (y > snowline and n[1] > .68):
            labels.append(2)
        elif y >= 57 or y >= 30 and n[1] < .73:
            labels.append(1)
        else:
            labels.append(0)
    # Trim isolated specks while keeping the main snow fields and treeline crisps.
    edges = defaultdict(list)
    for i, face in enumerate(faces):
        for a,b in zip(face, face[1:]+face[:1]):
            edges[tuple(sorted((a,b)))].append(i)
    adjacency = defaultdict(list)
    for owners in edges.values():
        if len(owners)==2:
            a,b=owners
            adjacency[a].append(b)
            adjacency[b].append(a)
    for _ in range(2):
        patched = labels.copy()
        for i,adj in adjacency.items():
            neighbor_labels={labels[j] for j in adj}
            if len(adj)==3 and len(neighbor_labels)==1:
                patched[i]=neighbor_labels.pop()
        labels=patched
    return labels

def atlas_uv(p, label):
    u = .5 + (p[0] - 647) / 575
    v = .5 + (p[2] - 1033) / 575
    assert 0 < u < 1 and 0 < v < 1, (p, u, v)
    return ((label % 2*1024 + 8 + u*1008)/2048, 1 - (label//2*1024 + 8 + (1-v)*1008)/2048)

def build_solid(sculpt):
    top, faces, rim, normals = surface(sculpt)
    labels = label_surface(sculpt, top, faces, normals)
    count = len(top)
    bottom = top.copy()
    bottom[:,1] = SOLE_Y
    faces += [(a+count,c+count,b+count) for a,b,c in faces]
    labels += [0] * (len(faces) - len(labels))
    directed = Counter((a,b) for face in faces for a,b in zip(face,face[1:]+face[:1]))
    for a,b in zip(rim, rim[1:]+rim[:1]):
        if not directed[a,b]:
            a,b=b,a
        faces.extend(((b,a,a+count),(b,a+count,b+count)))
        labels.extend((0,0))
    points = np.vstack((top,bottom)).astype(np.float32)
    uv = np.asarray([atlas_uv(points[k], label) for face,label in zip(faces,labels) for k in face],dtype=np.float32)
    oriented = Counter((a,b) for face in faces for a,b in zip(face,face[1:]+face[:1]))
    assert all(n==1 and oriented[b,a]==1 for (a,b),n in oriented.items())
    t=points[np.array(faces)]
    normals=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0])
    assert np.isfinite(points).all() and (np.linalg.norm(normals,axis=1)>.05).all()
    assert np.sum(t[:,0]*np.cross(t[:,1],t[:,2]))>0
    return points, faces, rim, labels, uv

def atlas_materials():
    image = bpy.data.images.load(str(ATLAS), check_existing=True)
    image.pack()
    materials = []
    for name,color in (("Meadow",(.30,.44,.17,1)),("Rock",(.35,.34,.32,1)),("Snow",(.86,.82,.72,1))):
        material = bpy.data.materials.new(name)
        material.diffuse_color = color
        material.use_nodes = True
        tree = material.node_tree
        atlas = tree.nodes.new("ShaderNodeTexImage")
        atlas.image = image
        atlas.label = "M01 Faces_C atlas | 12% noise"
        tree.links.new(atlas.outputs["Color"], tree.nodes.get("Principled BSDF").inputs["Base Color"])
        tree.nodes.get("Principled BSDF").inputs["Roughness"].default_value = 1
        materials.append(material)
    return materials

def save_blender(sculpts, materials):
    first=bpy.context.scene
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for index,(sculpt,data) in enumerate(sculpts):
        points,faces,_,labels,uv=data
        scene=first if index==0 else bpy.data.scenes.new(sculpt["name"])
        scene.name=sculpt["name"]
        mesh=bpy.data.meshes.new(sculpt["name"]+"_ClosedExterior")
        mesh.from_pydata([(float(x),float(-z),float(y)) for x,y,z in points], [], faces)
        mesh.update()
        obj=bpy.data.objects.new(sculpt["name"], mesh)
        scene.collection.objects.link(obj)
        obj["Source"] = "Tools/Blender/M01_RIDGE_APEX03/sculpts.py"
        obj["Axes"] = "Unity north = Blender -Y; one unit = one mission unit"
        for material in materials:
            mesh.materials.append(material)
        layer = mesh.uv_layers.new(name="M01 face atlas")
        for poly,label in zip(mesh.polygons,labels):
            poly.material_index=label
            poly.use_smooth=False
        for loop,xy in zip(layer.data,uv):
            loop.uv=tuple(xy)
        scene.view_layers[0].objects.active=obj
        obj.select_set(True, view_layer=scene.view_layers[0])
    for workspace in bpy.data.workspaces:
        for screen in workspace.screens:
            for area in screen.areas:
                if area.type == "VIEW_3D":
                    space=area.spaces.active
                    space.shading.color_type="MATERIAL"
                    view=space.region_3d
                    view.view_location=(642,-1026,90)
                    view.view_distance=970
                    view.view_rotation=Quaternion((1,0,0),math.radians(49))
                    view.view_perspective="ORTHO"
    bpy.ops.wm.save_as_mainfile(filepath=str(OUTPUT/"M01_APEX03.blend"), compress=True)

def main():
    OUTPUT.mkdir(parents=True,exist_ok=True)
    bpy.context.preferences.filepaths.save_version=0
    sculpts=[]
    for sculpt in SCULPTS:
        data=build_solid(sculpt)
        points,faces,rim,labels,uv=data
        export={
            "version":1,
            "vertices":[dict(zip("xyz",v)) for v in points.tolist()],
            "faces":[dict(a=a,b=b,c=c,slot=0,label=label) for (a,b,c),label in zip(faces,labels)],
            "cornerUV":[dict(zip("xy",p)) for p in uv.tolist()],
            "rim":rim,
        }
        (OUTPUT/(sculpt["name"]+"_mesh.json")).write_text(json.dumps(export,separators=(",",":"))+"\n",encoding="utf-8")
        sculpts.append((sculpt,data))
        crest=points[points[:,1].argmax()]
        print(sculpt["name"],len(points),len(faces),"crest",crest,"atlas faces",Counter(labels))
    save_blender(sculpts,atlas_materials())

if __name__=="__main__":
    main()
