"""Build editable .blend and Unity FBX from authored ROCK06 cage; Blender Python only."""
from pathlib import Path
import sys,json,math
import bpy
from mathutils import Vector
HERE=Path(__file__).resolve().parent; ROOT=HERE.parents[2]
SOURCE=ROOT/'Resources'/'Blender'/'ROCK06'
EXPORT=ROOT/'Assets'/'_Project'/'Art'/'Environment'/'Rock06Reference'
SOURCE.mkdir(parents=True,exist_ok=True);EXPORT.mkdir(parents=True,exist_ok=True)
D=json.loads((HERE/'cage.json').read_text(encoding='utf-8'))
PALETTE={'Stone':'#819398','Talus':'#8C9B94','Crown':'#8D9FA3','PreviewGround':'#DCD8A9'}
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
# Export one render-only partition per material; preserve connected topology
# in the .blend. The separately authored talus blocks remain editable objects.
parts=[]
for key in ('Stone','Talus','Crown'):
    v=[];f=[]
    for o in D['objects']:
        fs=[face for face,s in zip(o['faces'],o['slots']) if s==key]
        if not fs:continue
        used=sorted(set(i for face in fs for i in face));remap={i:j+len(v) for j,i in enumerate(used)}
        v.extend(o['vertices'][i] for i in used);f.extend([remap[i] for i in face] for face in fs)
    parts.append(mesh('ROCK06_'+key,v,f,[key]*len(f)))
bpy.ops.object.select_all(action='DESELECT')
for ob in parts:ob.select_set(True)
bpy.context.view_layer.objects.active=parts[0]
bpy.ops.export_scene.fbx(filepath=str(EXPORT/'ROCK06_Reference.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,global_scale=1.0,mesh_smooth_type='FACE',add_leaf_bones=False)
for ob in parts:
    data=ob.data;bpy.data.objects.remove(ob,do_unlink=True)
    if data.users==0:bpy.data.meshes.remove(data)
# Only for the reference render; excluded from Unity export.
mesh('Preview ground - not exported',[(-3000,-3000,0),(3000,-3000,0),(3000,3000,0),(-3000,3000,0)],[(0,1,2),(0,2,3)],['PreviewGround']*2)
scene=bpy.context.scene;scene.unit_settings.system='METRIC';scene.unit_settings.scale_length=1.0
scene.camera=camera_at('Reference view',(0,-1450,245),(0,0,110),39)
game=camera_at('Game angle overview',(0,-850,1100),(0,-25,120),45);game.data.type='ORTHO';game.data.ortho_scale=1300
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
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'ROCK06_Reference.blend'))
if '--render' in sys.argv:
    scene.render.filepath=str(SOURCE/'ROCK06_Reference.png');bpy.ops.render.render(write_still=True)
    scene.camera=game;scene.render.filepath=str(SOURCE/'ROCK06_GameAngle.png');bpy.ops.render.render(write_still=True)
print('ROCK06 exported:',EXPORT/'ROCK06_Reference.fbx')
