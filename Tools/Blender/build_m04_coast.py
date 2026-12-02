"""Run with Blender bundled Python: blender -b --factory-startup --python this_file -- <repo>"""
import bpy, math, random, sys
from pathlib import Path
repo=Path(sys.argv[sys.argv.index('--')+1]); out=repo/'Assets/_Project/Art/Environment/Mission04_BridgeOperation'; assert out.is_dir(), out
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
rng=random.Random(304)
def edge(z,s):
    return 95*math.sin(z*.0017)+38*math.sin(z*.0041)+s*(115+22*math.sin(z*.0023+1)+9*math.sin(z*.017)+3*math.sin(z*.061))
materials=[]
for name,col in [('Slate',(.20,.22,.20)),('Weathered',(.30,.29,.23)),('Light face',(.38,.37,.29)),('Moss',(.27,.34,.19))]:
    m=bpy.data.materials.new(name); m.diffuse_color=(*col,1); materials.append(m)
verts=[]; faces=[]; bands=[]
def rock(x,z,y,rx,rz,h):
    start=len(verts); n=7; angle=rng.uniform(0,6.28); radii=[rng.uniform(.8,1.2) for _ in range(n)]
    for level,scale in [(0,.92),(.42,1),(.82,.72),(1,.42)]:
        for i in range(n):
            a=angle+i*math.tau/n; r=radii[i]*scale
            # Blender Z up, Unity Z corresponds to negative Blender Y on FBX export.
            verts.append((x+math.cos(a)*rx*r,-z+math.sin(a)*rz*r,y+h*(level+rng.uniform(-.06,.06))))
    for k in range(3):
        for i in range(n):
            a=start+k*n+i; b=start+k*n+(i+1)%n; faces.append((a,b,b+n,a+n)); bands.append(rng.choices([0,1,2],[5,4,1])[0])
    faces.append(tuple(start+3*n+i for i in range(n))); bands.append(rng.choice([1,2,3]))
    faces.append(tuple(start+i for i in reversed(range(n)))); bands.append(0)
for z in range(-430,171,15):
    e=edge(z,-1); rock(e-rng.uniform(5,16),z,-22,rng.uniform(12,24),rng.uniform(12,23),rng.uniform(27,43))
    if rng.random()<.65: rock(e+rng.uniform(3,12),z+rng.uniform(-6,6),-25,rng.uniform(5,13),rng.uniform(6,15),rng.uniform(13,23))
for z in range(-420,171,28):
    e=edge(z,1); rock(e+rng.uniform(1,9),z,-21,rng.uniform(7,16),rng.uniform(9,20),rng.uniform(12,25))
    if rng.random()<.5: rock(e-rng.uniform(5,18),z,-25,7,9,rng.uniform(10,18))
mesh=bpy.data.meshes.new('Coast facets'); mesh.from_pydata(verts,[],faces); mesh.update(); obj=bpy.data.objects.new('M04 Coast Study',mesh); bpy.context.collection.objects.link(obj)
for m in materials: mesh.materials.append(m)
for p,i in zip(mesh.polygons,bands): p.material_index=i; p.use_smooth=False
bpy.context.view_layer.objects.active=obj; obj.select_set(True)
source=repo/'Tools/Blender/M04_Coast_Study.blend'; bpy.ops.wm.save_as_mainfile(filepath=str(source))
bpy.ops.export_scene.fbx(filepath=str(out/'M04_Coast_Study.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False)
