"""ROCK05C: Blender source, production-axis FBX, optional reference camera render.
Run from anywhere: blender -b --factory-startup --python-exit-code 1 --python build.py -- --render
All edits stay in ROCK05C paths. No Unity or campaign source is changed.
"""
from pathlib import Path
import sys, json, math, random
import bpy
from mathutils import Vector

HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[2]
SOURCE=ROOT/'Resources'/'Blender'/'ROCK05C'
EXPORT=ROOT/'Assets'/'_Project'/'Art'/'Environment'/'Rock05CHybrid'
SOURCE.mkdir(parents=True,exist_ok=True); EXPORT.mkdir(parents=True,exist_ok=True)
D=json.loads((HERE/'cage.json').read_text(encoding='utf-8'))
V=D['vertices']; F=D['faces']; S=D['slots']
ORIGINAL=json.loads((HERE.parent/'ROCK05'/'cage.json').read_text(encoding='utf-8'))
# Colors are authored in display sRGB, converted to Blender linear for lighting.
PALETTE={'Grass':'#415D39','GrassDark':'#344B31','Rock':'#625C57','RockWarm':'#76695A','Snow':'#B9D2DA',
         'Bark':'#69583E','Needles':'#759F63','NeedlesDark':'#56804E'}
def linear(c):
    return c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4
def color(s):
    return tuple(linear(int(s[i:i+2],16)/255) for i in (1,3,5))+(1.,)

def material(name):
    m=bpy.data.materials.new(name); m.diffuse_color=color(PALETTE[name]);m.use_nodes=True
    bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=m.diffuse_color;bs.inputs['Roughness'].default_value=.92
    return m

def mesh(name,verts,faces,slots):
    data=bpy.data.meshes.new(name);data.from_pydata(verts,[],faces);data.update()
    ob=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(ob)
    order=list(dict.fromkeys(slots))
    for key in order: data.materials.append(MATS[key])
    for p,key in zip(data.polygons,slots): p.material_index=order.index(key);p.use_smooth=False
    return ob

def surface(x,y,data=D):
    for i,f in enumerate(data['faces'][:data['top_faces']]):
        a,b,c=(data['vertices'][j] for j in f)
        det=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1])
        u=((b[1]-c[1])*(x-c[0])+(c[0]-b[0])*(y-c[1]))/det
        w=((c[1]-a[1])*(x-c[0])+(a[0]-c[0])*(y-c[1]))/det
        t=1-u-w
        if min(u,w,t)>=-1e-7:
            n=(Vector(b)-Vector(a)).cross(Vector(c)-Vector(a)).normalized()
            return u*a[2]+w*b[2]+t*c[2],n.z,data['slots'][i]
    return None

def pine_geometry():
    rng=random.Random(501); sites=[]; verts=[]; faces=[]; slots=[]
    # Clusters hug the meadow and extend into the lower foothills; no trees on rock.
    clusters=[(-465,-245,88,78,15),(-310,-275,100,65,13),(-130,-280,85,90,14),
              (80,-265,100,90,16),(270,-215,98,90,17),(465,-215,90,80,13),
              (-375,170,100,75,7),(350,220,110,65,9)]
    def tri(a,b,c,slot): faces.append((a,b,c));slots.append(slot)
    def cone(x,y,z,r,h,angle,slot,n=5):
        start=len(verts)
        verts.extend((x+r*math.cos(angle+2*math.pi*i/n),y+r*math.sin(angle+2*math.pi*i/n),z) for i in range(n))
        verts.extend([(x,y,z+h),(x,y,z)])
        for i in range(n):
            j=(i+1)%n;tri(start+i,start+j,start+n,slot);tri(start+j,start+i,start+n+1,slot)
    for cx,cy,sx,sy,count in clusters:
        placed=0
        for _ in range(400):
            if placed>=count: break
            x=cx+rng.uniform(-sx,sx);y=cy+rng.uniform(-sy,sy)
            hit=surface(x,y,ORIGINAL)
            if not hit or not hit[2].startswith('Grass') or hit[1]<.76 or hit[0]>59:continue
            if any((x-p[0])**2+(y-p[1])**2<20**2 for p in sites):continue
            sites.append((x,y));placed+=1
            h=rng.uniform(14,26);angle=rng.random()*math.tau
            slot='NeedlesDark' if rng.random()<.30 else 'Needles'
            new=surface(x,y)
            if not new or not new[2].startswith('Grass') or new[1]<.76:continue
            z=new[0]-.35
            cone(x,y,z,h*.045,h*.43,angle,'Bark')
            for i,(base,r,high) in enumerate(((.18,.245,.43),(.39,.19,.38),(.59,.135,.41))):
                cone(x,y,z+h*base,h*r,h*high,angle+i*.08,slot)
    print('ROCK05C original sites:',len(sites),'retained trees:',len(faces)//40)
    return verts,faces,slots

def camera_at(name,location,target,lens):
    data=bpy.data.cameras.new(name);data.lens=lens;data.clip_end=5000
    obj=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(obj)
    obj.location=location;obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler();return obj

def export_parts(geometry):
    parts=[]
    for verts,faces,slots in geometry:
        for key in dict.fromkeys(slots):
            fs=[f for f,s in zip(faces,slots) if s==key]
            used=sorted(set(i for f in fs for i in f)); remap={i:j for j,i in enumerate(used)}
            parts.append(mesh('ROCK05C_'+key,[verts[i] for i in used],[[remap[i] for i in f] for f in fs],[key]*len(fs)))
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]
    bpy.ops.export_scene.fbx(filepath=str(EXPORT/'ROCK05C_Hybrid.fbx'),use_selection=True,object_types={'MESH'},
        axis_forward='-Z',axis_up='Y',apply_unit_scale=True,global_scale=1.0,mesh_smooth_type='FACE',add_leaf_bones=False)
    for o in parts:
        m=o.data;bpy.data.objects.remove(o,do_unlink=True)
        if m.users==0:bpy.data.meshes.remove(m)

# Start fresh in this process only. Caller MUST use a separate Blender process.
bpy.ops.wm.read_factory_settings(use_empty=True)
MATS={key:material(key) for key in PALETTE}
terrain=mesh('01 - continuous massif and foothills',V,F,S)
trees=pine_geometry(); forest=mesh('02 - foothill pines',*trees)
# Keep source topology editable; export render-only per-material partitions.
export_parts([(V,F,S),trees])
# A render-only extension keeps the distant meadow continuous in the reference camera.
extent=2600
mesh('03 - preview meadow extension', [(-extent,-extent,0),(extent,-extent,0),(extent,extent,0),(-extent,extent,0)], [(0,1,2),(0,2,3)], ['Grass','Grass'])
scene=bpy.context.scene
scene.unit_settings.system='METRIC';scene.unit_settings.scale_length=1.0
scene.camera=camera_at('Reference view',(0,-1400,178),(0,0,126),43)
camera_at('Game scale check',(0,-280,245),(0,-140,78),48)
sun_data=bpy.data.lights.new('Sun from upper left','SUN');sun_data.energy=2.2;sun_data.angle=math.radians(1.7)
sun=bpy.data.objects.new('Sun from upper left',sun_data);bpy.context.collection.objects.link(sun)
sun.rotation_euler=Vector((.85,.24,-.64)).to_track_quat('-Z','Y').to_euler()
world=bpy.data.worlds.new('Blue sky');world.use_nodes=True;world.node_tree.nodes['Background'].inputs['Color'].default_value=(.19,.33,.53,1);world.node_tree.nodes['Background'].inputs['Strength'].default_value=.55;scene.world=world
try:
    scene.render.engine='BLENDER_EEVEE_NEXT'
except (TypeError, ValueError):
    scene.render.engine='BLENDER_EEVEE'
scene.render.resolution_x=1440;scene.render.resolution_y=810;scene.render.resolution_percentage=100
scene.view_settings.view_transform='Standard'
bpy.ops.object.select_all(action='DESELECT');terrain.select_set(True);bpy.context.view_layer.objects.active=terrain
# A newly opened source starts with the camera view where available.
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D' and area.spaces.active.region_3d:
            area.spaces.active.region_3d.view_perspective='CAMERA'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'ROCK05C_Hybrid.blend'))
if '--render' in sys.argv:
    scene.render.filepath=str(SOURCE/'ROCK05C_Hybrid.png');bpy.ops.render.render(write_still=True)
print('ROCK05C exported:',EXPORT/'ROCK05C_Hybrid.fbx')
