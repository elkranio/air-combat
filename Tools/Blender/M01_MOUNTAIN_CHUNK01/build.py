"""Editable Blender source + three identical-geometry colour studies.
Run inside Blender via run.sh after the Unity Prepare context export.
"""
from pathlib import Path
import sys,json,math,random,struct,zlib
HERE=Path(__file__).resolve().parent
sys.dont_write_bytecode=True
sys.path.insert(0,str(HERE))
from cage import ORIGIN,PALETTE,NOISE,UV_MIN,UV_SIZE,make_cage
import bpy
from mathutils import Vector
ROOT=HERE.parents[2]
SOURCE=ROOT/'Resources'/'Blender'/'M01_MOUNTAIN_CHUNK01'
ART=ROOT/'Assets'/'_Project'/'Art'/'Environment'/'M01MountainChunk01'
D=json.loads((SOURCE/'context.json').read_text(encoding='utf-8-sig'))
assert D['version']==1 and D['originX']==ORIGIN[0] and D['originZ']==ORIGIN[1]
blend=SOURCE/'M01_Mountain_Chunk01.blend'
if blend.exists():
    raise RuntimeError('Existing editable .blend; refusing to overwrite. Open it for further authoring.')
ART.mkdir(parents=True,exist_ok=True)
def local(p):return (p['x']-ORIGIN[0],p['z']-ORIGIN[1],p['y'])
ground=[tuple(local(t[k]) for k in ('a','b','c')) for t in D['ground']]
def sample(x,y):
    top=None
    for a,b,c in ground:
        ux,uy=b[0]-a[0],b[1]-a[1];vx,vy=c[0]-a[0],c[1]-a[1];det=ux*vy-uy*vx
        if abs(det)<1e-8:continue
        dx,dy=x-a[0],y-a[1];u=(dx*vy-dy*vx)/det;v=(ux*dy-uy*dx)/det
        if u>=-1e-6 and v>=-1e-6 and u+v<=1.000001:
            h=a[2]+u*(b[2]-a[2])+v*(c[2]-a[2]);top=h if top is None else max(top,h)
    if top is None:raise ValueError(f'No F ground at {x},{y}')
    return top
verts,faces,slots,rim,uv=make_cage(sample)
# Bake exactly the same continuous local-world colour field for Blender and
# Unity. No normal/displacement texture and no per-face random tint.
def lin(c):return c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4
def srgb(c):return 12.92*c if c<=.0031308 else 1.055*c**(1/2.4)-.055
def png(path,w,h,rows):
    def chunk(tag,data):return struct.pack('>I',len(data))+tag+data+struct.pack('>I',zlib.crc32(tag+data)&0xffffffff)
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\0'+r for r in rows),9))+chunk(b'IEND',b''))
rng=random.Random(3101)
fields=[(n,[[rng.uniform(-1,1) for _ in range(n+1)] for _ in range(n+1)]) for n in (7,19)]
def field(u,v,n,g):
    x=u*n;y=v*n;i=min(n-1,int(x));j=min(n-1,int(y));a=x-i;b=y-j;a=a*a*(3-2*a);b=b*b*(3-2*b)
    return (g[j][i]*(1-a)+g[j][i+1]*a)*(1-b)+(g[j+1][i]*(1-a)+g[j+1][i+1]*a)*b
N=512
noise=[]
for j in range(N):
    y=1-(j+.5)/N
    noise.append([.72*field((i+.5)/N,y,*fields[0])+.28*field((i+.5)/N,y,*fields[1]) for i in range(N)])
# normalize actual baked extrema while keeping the three fields identical
peak=max(abs(v) for row in noise for v in row)
noise=[[v/peak for v in row] for row in noise]
for variant,amp in NOISE.items():
    for key,h in PALETTE.items():
        base=[lin(int(h[i:i+2],16)/255) for i in (1,3,5)]
        rows=[bytes(max(0,min(255,round(255*srgb(max(0,c*(1+amp*v)))))) for v in row for c in base) for row in noise]
        png(ART/f'{variant}_{key}.png',N,N,rows)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene

def solid(name,color):
    m=bpy.data.materials.new(name);m.diffuse_color=tuple(color)+(1,);m.use_nodes=True
    b=m.node_tree.nodes.get('Principled BSDF');b.inputs['Base Color'].default_value=m.diffuse_color;b.inputs['Roughness'].default_value=.94
    b.inputs['Specular IOR Level'].default_value=.12
    return m
mats={}
for variant in NOISE:
    mats[variant]=[]
    for key,h in PALETTE.items():
        m=solid(variant+' / '+key,[lin(int(h[i:i+2],16)/255) for i in (1,3,5)]);m.use_fake_user=True
        tex=m.node_tree.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(ART/f'{variant}_{key}.png'));tex.image.pack();tex.interpolation='Linear';tex.extension='EXTEND'
        m.node_tree.links.new(tex.outputs['Color'],m.node_tree.nodes.get('Principled BSDF').inputs['Base Color']);mats[variant].append(m)
def mesh(name,v,f,materials,indices):
    data=bpy.data.meshes.new(name);data.from_pydata(v,[],f);data.update()
    ob=bpy.data.objects.new(name,data);scene.collection.objects.link(ob)
    for mat in materials:data.materials.append(mat)
    for p,s in zip(data.polygons,indices):p.material_index=s;p.use_smooth=False
    return ob
ob=mesh('CHUNK01 / editable alpine cage',verts,faces,mats['B'],slots)
uv_layer=ob.data.uv_layers.new(name='Local ground colour field')
for loop in ob.data.loops:uv_layer.data[loop.index].uv=uv[loop.vertex_index]
# F triangle excerpt is real authoritative world geometry. Its Blender
# colour is an approximation, not a Unity lighting/material capture.
gmat=solid('F ground preview', [lin(int('798e4a'[i:i+2],16)/255) for i in (0,2,4)])
gv=[];gf=[]
for t in ground:
    i=len(gv);gv.extend(t)
    a,b,c=t;up=(b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
    gf.append((i,i+1,i+2) if up>=0 else (i,i+2,i+1))
mesh('F ground excerpt / preview only',gv,gf,[gmat],[0]*len(gf))
# Scaled silhouette (not a duplicate Lynx model). NE flight approach.
jetw=D['jetWidth'];jetl=D['jetLength'];jetmat=solid('Lynx scale marker',(.018,.075,.22))
outline=[(0,.5),(.10,.08),(.50,-.22),(.19,-.17),(.17,-.50),(0,-.37),(-.17,-.50),(-.19,-.17),(-.50,-.22),(-.10,.08)]
px,py=-111,-55
jv=[(px+x*jetw*.866+y*jetl*.5,py-x*jetw*.5+y*jetl*.866,D['flightY']) for x,y in outline]
mesh('Lynx scale silhouette / preview only',jv,[tuple(reversed(range(len(jv))))],[jetmat],[0])
# Captured pitch/yaw and orthographic size. Camera centre is an authored
# review position, not a claim of exact runtime aircraft lead framing.
pitch=math.radians(D['pitch']);yaw=math.radians(D['yaw']);forward=Vector((math.cos(pitch)*math.sin(yaw),math.cos(pitch)*math.cos(yaw),-math.sin(pitch)))
camd=bpy.data.cameras.new('M01 fixed game camera');cam=bpy.data.objects.new(camd.name,camd);scene.collection.objects.link(cam)
focus=Vector((-35.,-10.,D['flightY']));cam.location=focus-forward*600;cam.rotation_euler=forward.to_track_quat('-Z','Y').to_euler();camd.type='ORTHO';camd.ortho_scale=2*D['orthoSize']*16/9;camd.clip_end=3000;scene.camera=cam
sunD=bpy.data.lights.new('M01 sun direction','SUN');sun=bpy.data.objects.new(sunD.name,sunD);scene.collection.objects.link(sun)
f=D['sunForward'];sun.rotation_euler=Vector((f['x'],f['z'],f['y'])).to_track_quat('-Z','Y').to_euler();sunD.energy=max(.1,D['sunIntensity']);sunD.angle=math.radians(.8)
sunD.color=tuple(D['sunColor'][k] for k in ('r','g','b'))
world=bpy.data.worlds.new('Preview ambient');world.use_nodes=True;world.node_tree.nodes['Background'].inputs['Color'].default_value=(.48,.49,.42,1);world.node_tree.nodes['Background'].inputs['Strength'].default_value=.6;scene.world=world
try:scene.render.engine='BLENDER_EEVEE_NEXT'
except (ValueError,TypeError):scene.render.engine='BLENDER_EEVEE'
scene.render.resolution_x=1440;scene.render.resolution_y=810;scene.render.resolution_percentage=100;scene.view_settings.view_transform='Standard';scene.render.image_settings.file_format='PNG'
scene.unit_settings.system='METRIC';scene.unit_settings.scale_length=1
for o in bpy.context.selected_objects:o.select_set(False)
ob.select_set(True);bpy.context.view_layer.objects.active=ob
for scr in bpy.data.screens:
    for area in scr.areas:
        if area.type=='VIEW_3D':area.spaces.active.region_3d.view_perspective='CAMERA'
# Export from actual Blender mesh with one handedness reversal. Preserve
# the shared, closed topology and material slots for Unity's flat normals.
def xyz(p):return dict(x=p[0]+ORIGIN[0],y=p[2],z=p[1]+ORIGIN[1])
export={'version':1,'vertices':[xyz(v.co) for v in ob.data.vertices], 'faces':[dict(a=p.vertices[0],b=p.vertices[2],c=p.vertices[1],slot=p.material_index) for p in ob.data.polygons], 'uv':[dict(x=u,y=v) for u,v in uv], 'rim':rim}
(SOURCE/'chunk01_mesh.json').write_text(json.dumps(export,indent=2),encoding='utf-8')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(blend))
if '--render' in sys.argv:
    for variant in NOISE:
        for i,m in enumerate(mats[variant]):ob.data.materials[i]=m
        scene.render.filepath=str(SOURCE/f'CHUNK01_{variant}_GameAngle.png');bpy.ops.render.render(write_still=True)
print('CHUNK01 Blender saved:',blend,'triangles:',len(faces))
