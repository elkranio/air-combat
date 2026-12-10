"""Build editable .blend and Unity FBX from authored CANYON01 cage; Blender Python only."""
from pathlib import Path
import sys,json,math
import bpy
from mathutils import Vector
HERE=Path(__file__).resolve().parent; ROOT=HERE.parents[2]
SOURCE=ROOT/'Resources'/'Blender'/'CANYON01'
EXPORT=ROOT/'Assets'/'_Project'/'Art'/'Environment'/'Canyon01SPass'
SOURCE.mkdir(parents=True,exist_ok=True);EXPORT.mkdir(parents=True,exist_ok=True)
D=json.loads((HERE/'cage.json').read_text(encoding='utf-8'))
PALETTE={'Stone':'#A66D46','Talus':'#B78357','Crown':'#AC7952','PreviewGround':'#D1B589'}
def linear(c):return c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4
def material(name):
    m=bpy.data.materials.new(name);s=PALETTE[name];m.diffuse_color=tuple(linear(int(s[i:i+2],16)/255) for i in (1,3,5))+(1.,);m.use_nodes=True
    bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=m.diffuse_color;bs.inputs['Roughness'].default_value=.92
    return m
def mesh(name,v,f,s):
    data=bpy.data.meshes.new(name);data.from_pydata(v,[],f);data.update()
    ob=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(ob)
    order=list(dict.fromkeys(s))
    for key in order:data.materials.append(MATS[key])
    for p,key in zip(data.polygons,s):p.material_index=order.index(key);p.use_smooth=False
    return ob
def camera_at(name,location,target,lens):
    data=bpy.data.cameras.new(name);data.lens=lens;data.clip_end=5000
    obj=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(obj)
    obj.location=location;obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler();return obj
bpy.ops.wm.read_factory_settings(use_empty=True)
MATS={key:material(key) for key in PALETTE}
source=[]
for o in D['objects']:source.append(mesh(o['name'],o['vertices'],o['faces'],o['slots']))
# Export both complete watertight banks, each one mesh with material slots.
# Never partition a collision body into open material-specific meshes.
bpy.ops.object.select_all(action='DESELECT')
for ob in source:ob.select_set(True)
bpy.context.view_layer.objects.active=source[0]
bpy.ops.export_scene.fbx(filepath=str(EXPORT/'CANYON01_SPass.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,global_scale=1.0,mesh_smooth_type='FACE',add_leaf_bones=False)
# Only for the reference render; excluded from Unity export.
mesh('Preview ground - not exported',[(-3000,-3000,0),(3000,-3000,0),(3000,3000,0),(-3000,3000,0)],[(0,1,2),(0,2,3)],['PreviewGround']*2)
scene=bpy.context.scene;scene.unit_settings.system='METRIC';scene.unit_settings.scale_length=1.0
scene.camera=camera_at('Reference view',(820,-1150,1150),(0,0,65),45);scene.camera.data.type='ORTHO';scene.camera.data.ortho_scale=1850
game=camera_at('Game angle overview',(0,-1190,1480),(0,0,60),45);game.data.type='ORTHO';game.data.ortho_scale=1900
close=camera_at('Inside gorge',(-75,-520,115),(-110,-360,80),30)
sun_data=bpy.data.lights.new('Sun upper left','SUN');sun_data.energy=2.2;sun_data.angle=math.radians(1.7)
sun=bpy.data.objects.new('Sun upper left',sun_data);bpy.context.collection.objects.link(sun);sun.rotation_euler=Vector((.85,.24,-.64)).to_track_quat('-Z','Y').to_euler()
world=bpy.data.worlds.new('Pale daylight');world.use_nodes=True;world.node_tree.nodes['Background'].inputs['Color'].default_value=(.50,.51,.42,1);world.node_tree.nodes['Background'].inputs['Strength'].default_value=.55;scene.world=world
try:scene.render.engine='BLENDER_EEVEE_NEXT'
except (TypeError,ValueError):scene.render.engine='BLENDER_EEVEE'
scene.render.resolution_x=1440;scene.render.resolution_y=900;scene.render.resolution_percentage=100;scene.view_settings.view_transform='Standard'
bpy.ops.object.select_all(action='DESELECT');source[0].select_set(True);bpy.context.view_layer.objects.active=source[0]
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D' and area.spaces.active.region_3d:area.spaces.active.region_3d.view_perspective='CAMERA'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'CANYON01_SPass.blend'))
if '--render' in sys.argv:
    scene.render.filepath=str(SOURCE/'CANYON01_SPass.png');bpy.ops.render.render(write_still=True)
    scene.camera=game;scene.render.filepath=str(SOURCE/'CANYON01_GameAngle.png');bpy.ops.render.render(write_still=True)
    scene.camera=close;scene.render.filepath=str(SOURCE/'CANYON01_Inside.png');bpy.ops.render.render(write_still=True)
print('CANYON01 exported:',EXPORT/'CANYON01_SPass.fbx')
