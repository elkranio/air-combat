"""Build the editable Blender study from the exact authored shape.
Open via Blender's Python console or: blender -b --python open_in_blender.py
The Unity installer substitutes measured F-ground values for the preview ground.
"""
import bpy
import json
from pathlib import Path
from math import sin, cos
from mathutils import Vector

base = Path(__file__).resolve().parent
shape = json.loads((base / 'shape.json').read_text())
points, rim = shape['points'], shape['rim']
n, r = len(points), len(rim)
vertices = [(p['x']-640, 1030-p['z'], -12*(1-p['fade'])+p['height']*p['fade']) for p in points]
vertices += [(vertices[i][0], vertices[i][1], -40) for i in rim]
vertices += [(sum(vertices[i][0] for i in rim)/r, sum(vertices[i][1] for i in rim)/r, -40)]
indices=shape['triangles']
faces = [tuple(indices[i:i+3]) for i in range(0,len(indices),3)]
top_count = len(faces)
for i,a in enumerate(rim):
    j=(i+1)%r;b=rim[j];faces.extend([(a,b,n+j),(a,n+j,n+i),(n+i,n+j,n+r)])
name='APEX02B_Massif'
old=bpy.data.objects.get(name)
if old: bpy.data.objects.remove(old,do_unlink=True)
mesh=bpy.data.meshes.new(name);mesh.from_pydata(vertices,[],faces);mesh.update()
obj=bpy.data.objects.new(name,mesh);bpy.context.scene.collection.objects.link(obj)
# Preview colors only. Unity uses the existing 12% face atlas, not these materials.
for label,color in [('Grass',(.30,.39,.11,1)),('Rock',(.32,.29,.27,1)),('Snow',(.77,.70,.60,1))]:
    mat=bpy.data.materials.new(name+'_'+label);mat.diffuse_color=color;mesh.materials.append(mat)
for i,face in enumerate(mesh.polygons):
    face.use_smooth=False
    if i>=top_count:face.material_index=0;continue
    p=sum((Vector(vertices[j]) for j in face.vertices),Vector((0,0,0)))/3
    x,z,y=p.x+640,1030-p.y,p.z
    snow=153+5*sin(x*.035+z*.016)+3*cos(z*.043)
    face.material_index=2 if y>snow and face.normal.z>.18 else 1 if y>60 or (y>39 and face.normal.z<.56) else 0
for selected in list(bpy.context.selected_objects):selected.select_set(False)
obj.select_set(True);bpy.context.view_layer.objects.active=obj
# Keep the preview outside Assets so it cannot change the approved Unity project.
if bpy.app.background:
    out=base/'Apex02B_preview.blend';bpy.ops.wm.save_as_mainfile(filepath=str(out));print(out)
