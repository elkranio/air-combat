"""BRIDGE01, authored local game units (+Z along rail, +Y up).

Blender: blender -b --factory-startup --python Tools/Blender/build_m04_bridge01.py
Also works with normal Python to bake the exact same mesh JSON without Blender.
Generated .blend is editable source outside Unity Assets. JSON is the installer input.
"""
import json
import math
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Assets/_Project/Editor/BRIDGE01_Model.json'
BLEND = ROOT / 'Resources/Blender/BRIDGE01_RailBridge.blend'
PALETTE = {
    'Concrete': (133, 138, 132), 'ConcreteDark': (101, 109, 105),
    'Steel': (78, 94, 97), 'SteelLight': (111, 126, 125),
    'Ballast': (103, 106, 99), 'Sleepers': (79, 74, 65), 'Rails': (174, 178, 169),
}
parts = {k: {'name': k, 'vertices': [], 'indices': []} for k in PALETTE}

def add(a,b): return tuple(x+y for x,y in zip(a,b))
def sub(a,b): return tuple(x-y for x,y in zip(a,b))
def mul(a,s): return tuple(x*s for x in a)
def dot(a,b): return sum(x*y for x,y in zip(a,b))
def cross(a,b): return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def unit(a): return mul(a,1/math.sqrt(dot(a,a)))

def poly(mat, pts, normal):
    p = parts[mat]; base = len(p['vertices'])//3
    if dot(cross(sub(pts[1],pts[0]),sub(pts[2],pts[0])),normal) < 0: pts = pts[::-1]
    for v in pts: p['vertices'].extend(round(x,5) for x in v)
    for i in range(1,len(pts)-1): p['indices'].extend((base,base+i,base+i+1))

def block(mat, center, size, axes=((1,0,0),(0,1,0),(0,0,1))):
    def p(i,j,k):
        return add(center,add(mul(axes[0],i*size[0]/2),add(mul(axes[1],j*size[1]/2),mul(axes[2],k*size[2]/2))))
    for sign in (-1,1):
        poly(mat,[p(sign,-1,-1),p(sign,1,-1),p(sign,1,1),p(sign,-1,1)],mul(axes[0],sign))
        poly(mat,[p(-1,sign,-1),p(1,sign,-1),p(1,sign,1),p(-1,sign,1)],mul(axes[1],sign))
        poly(mat,[p(-1,-1,sign),p(1,-1,sign),p(1,1,sign),p(-1,1,sign)],mul(axes[2],sign))

def beam(mat,a,b,width,depth):
    axis = unit(sub(b,a)); right = unit(cross((0,1,0) if abs(axis[1])<.98 else (0,0,1),axis)); up = cross(axis,right)
    block(mat,mul(add(a,b),.5),(width,depth,math.dist(a,b)),(right,up,axis))

def section(mat,z0,z1,y0,y1,w0,w1,thickness,grounded=False):
    # Continuous beveled-looking approach slab with a sloping top, no staircase.
    a=[(-w0/2,y0,z0),(w0/2,y0,z0),(w1/2,y1,z1),(-w1/2,y1,z1)]
    b=[(x*1.25,-.8,z) if grounded else (x,y-thickness,z) for x,y,z in a]
    poly(mat,a,(0,1,0)); poly(mat,b,(0,-1,0))
    for i,n in enumerate(((0,0,-1),(1,0,0),(0,0,1),(-1,0,0))):
        j=(i+1)%4; poly(mat,[a[i],b[i],b[j],a[j]],n)

# 208-unit main span, 40-unit approaches. Ballast top at 4.1 on deck.
block('ConcreteDark',(0,2.1,0),(15.8,1.3,208))
block('Ballast',(0,3.55,0),(13.8,1.1,208))
for side in (-1,1):
    x=side*7.4
    # Full depth side girders plus a readable open web above deck.
    block('Steel',(x,0.65,0),(1.2,3.7,208))
    block('SteelLight',(x,2.65,0),(1.65,.55,208))
    block('Steel',(x,4.0,0),(1.25,1.25,208))
    block('SteelLight',(x,11.0,0),(1.35,1.15,208))
    for z in range(-100,101,20):
        beam('Steel',(x,4,z),(x,11,z),1.2,1.2)
    for i,z in enumerate(range(-100,100,20)):
        a=(x,4 if i%2==0 else 11,z); b=(x,11 if i%2==0 else 4,z+20)
        beam('SteelLight',a,b,1.05,1.0)
    for s in (-1,1):
        beam('Steel',(x,4,s*104),(x,11,s*100),1.3,1.2)
for z in range(-100,101,20):
    # Lower cross members keep the rail visible from the game camera.
    block('Steel',(0,0.45,z),(15.5,1.15,1.25))
    block('SteelLight',(0,11.0,z),(15.7,.65,.85))

for sign in (-1,1):
    # Deep abutment and footing overlap the sloped bank, avoiding floating ends.
    block('Concrete',(0,-8.0,sign*100),(21,22,18))
    block('ConcreteDark',(0,-18.5,sign*100),(23,3,20))
    block('Concrete',(0,2.3,sign*100),(22,1.6,19))
    for side in (-1,1):
        # Short angled wing walls, buried into the dry ground.
        beam('Concrete',(side*9.3,-1,sign*103),(side*13,-1,sign*119),2.2,5)
    z0,z1=sorted((sign*104,sign*144))
    y0=4.1 if abs(z0)==104 else .25; y1=4.1 if abs(z1)==104 else .25
    section('Ballast',z0,z1,y0,y1,13.8,13.8,2.2,grounded=True)
    # Slightly flared foot of the approach, flush with terrain.
    z0,z1=sorted((sign*144,sign*150)); section('Ballast',z0,z1,.25,.25,13.8,13.8,.65)

def rail_y(z): return 4.1 if abs(z)<=104 else 4.1-(4.1-.25)*min(1,(abs(z)-104)/40)
# Single track scaled to the game camera. No minute bolts or microgeometry.
for z in range(-148,149,4):
    block('Sleepers',(0,rail_y(z)+.18,z),(9.0,.38,1.2))
for x in (-2.8,2.8):
    for z0,z1 in ((-150,-144),(-144,-104),(-104,104),(104,144),(144,150)):
        beam('Rails',(x,rail_y(z0)+.58,z0),(x,rail_y(z1)+.58,z1),.7,.6)

model={'parts':list(parts.values())}
# Validate the baked data before writing it. Each facet has independent normals.
for p in model['parts']:
    vs=[tuple(p['vertices'][i:i+3]) for i in range(0,len(p['vertices']),3)]
    assert len(p['indices'])%3==0
    for i in range(0,len(p['indices']),3):
        a,b,c=(vs[j] for j in p['indices'][i:i+3]); n=cross(sub(b,a),sub(c,a)); assert dot(n,n)>1e-10,p['name']
OUT.parent.mkdir(parents=True,exist_ok=True)
OUT.write_text(json.dumps(model,separators=(',',':'))+'\n',encoding='utf-8')
print('BRIDGE01:',sum(len(p['indices'])//3 for p in model['parts']),'triangles; baked',OUT)

try:
    import bpy
except ImportError:
    print('Blender not available; baked JSON only.')
else:
    # Own the factory-empty scene; never touch another open .blend.
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for p in model['parts']:
        # Unity local XYZ -> Blender X,-Z,Y (same geometry, Z-up).
        v=[(x,-z,y) for x,y,z in zip(*[iter(p['vertices'])]*3)]
        faces=list(zip(*[iter(p['indices'])]*3))
        mesh=bpy.data.meshes.new(p['name']); mesh.from_pydata(v,[],faces); mesh.update()
        ob=bpy.data.objects.new(p['name'],mesh); bpy.context.collection.objects.link(ob)
        mat=bpy.data.materials.new(p['name']); mat.diffuse_color=tuple(c/255 for c in PALETTE[p['name']])+(1,)
        mesh.materials.append(mat)
    BLEND.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND)); print('Saved',BLEND)
