"""Reconstruct the exact CLOUD02 welded meshes in Blender (not a generator).
blender --background --python Tools/Blender/M01Cloud02/import_blender.py
Saves an editable .blend outside Assets; never touches mountain files.
"""
import bpy
import json
from pathlib import Path
root=Path(__file__).resolve().parents[3]
folder=root/'Resources/Blender/M01_CLOUD02'
output=folder/'CloudShapes.blend'
if output.exists():
    raise FileExistsError(f'{output} exists; preserve hand edits. Move it before reimport.')
bpy.ops.wm.read_factory_settings(use_empty=True)
data=json.loads((folder/'Shapes.json').read_text(encoding='utf-8'))
for i,s in enumerate(data['shapes']):
    # Unity X/Y/Z -> Blender X/-Z/Y is a proper rotation (preserves winding).
    v=[(x,-z,y) for x,y,z in zip(*[iter(s['vertices'])]*3)]
    f=list(zip(*[iter(s['triangles'])]*3))
    mesh=bpy.data.meshes.new(s['name']);mesh.from_pydata(v,[],f);mesh.update()
    if mesh.validate(): raise ValueError(f'Unexpected correction of {s["name"]}')
    obj=bpy.data.objects.new(s['name'],mesh);bpy.context.collection.objects.link(obj)
    obj.location=(i*1.35,0,0)
    for p in mesh.polygons:p.use_smooth=False
bpy.ops.wm.save_as_mainfile(filepath=str(output))
