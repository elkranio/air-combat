"""Fictional low-poly Dominion scenery prop; visual geometry only.
Plain Python bakes Unity JSON; Blender also writes an editable .blend.
"""
from pathlib import Path
import math, json
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Assets/_Project/Editor/TANK01_Model.json'
PALETTE={'Hull_Olive':(91,101,91),'Hull_Skirt':(65,75,69),'Hull_Tracks':(38,42,43),'Hull_Wheels':(100,109,98),'Hull_Marks':(188,63,51),'Hull_Detail':(43,54,56),'Turret_Olive':(91,101,91),'Turret_Light':(125,133,117),'Turret_Detail':(43,54,56),'Turret_Marks':(188,63,51)}
parts={n:{'name':n,'vertices':[],'indices':[]} for n in PALETTE}
def sub(a,b):return tuple(x-y for x,y in zip(a,b))
def cross(a,b):return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def dot(a,b):return sum(x*y for x,y in zip(a,b))
def center(v):return tuple(sum(p[i] for p in v)/len(v) for i in range(3))
def solid(name, verts, faces):
    p=parts[name]; c=center(verts)
    for face in faces:
        v=[verts[i] for i in face]; n=cross(sub(v[1],v[0]),sub(v[2],v[0]))
        if dot(n,sub(center(v),c))<0:v.reverse()
        base=len(p['vertices'])//3
        p['vertices'].extend(round(x,5) for pt in v for x in pt)
        for i in range(1,len(v)-1):p['indices'].extend((base,base+i,base+i+1))
def loft(name,rings):
    n=len(rings[0]); v=sum(rings,[]); f=[list(range(n)),list(range(len(v)-n,len(v))) ]
    for j in range(len(rings)-1):
        for i in range(n):f.append([j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i])
    solid(name,v,f)
def octagon(w,back,front,bevel,y):
    return [(-w+bevel,y,back),(w-bevel,y,back),(w,y,back+bevel),(w,y,front-bevel),(w-bevel,y,front),(-w+bevel,y,front),(-w,y,front-bevel),(-w,y,back+bevel)]
def box(name,x,y,z,w,h,d):
    loft(name,[[(x+sx*w/2,y+sy*h/2,z+sz*d/2) for sx,sz in [(-1,-1),(1,-1),(1,1),(-1,1)]] for sy in [-1,1]])
def cyl(name,axis,origin,length,r,n=10):
    x,y,z=origin; rings=[]
    for end in [-.5,.5]:
        ring=[]
        for i in range(n):
            a=2*math.pi*i/n; u=r*math.cos(a); v=r*math.sin(a)
            ring.append((x+end*length,y+u,z+v) if axis=='x' else (x+u,y+end*length,z+v) if axis=='y' else (x+u,y+v,z+end*length))
        rings.append(ring)
    loft(name,rings)
# Broad faceted chassis. All sizes are artistic Unity units, not real dimensions.
loft('Hull_Olive',[octagon(1.43,-3.35,3.15,.42,.55),octagon(1.92,-3.65,3.65,.45,1.30),octagon(1.78,-3.38,2.95,.42,1.83)])
for side in [-1,1]:
    x=side*1.65
    # Track outline in YZ plane, angular ends; wheel discs are deliberately graphic.
    profile=[(0,-2.62),(0,2.62),(.54,3.28),(1.19,3.10),(1.42,2.52),(1.42,-2.52),(1.19,-3.10),(.54,-3.28)]
    loft('Hull_Tracks',[[(x+s*.43,y,z) for y,z in profile] for s in [-1,1]])
    for z in [-2.35,-1.4,-.47,.47,1.4,2.35]:
        cyl('Hull_Wheels','x',(side*2.045,.65,z),.14,.43,8)
    # Upper skirt with chamfered lower edge, no individual link clutter.
    profile=[(.88,-3.12),(.88,2.88),(1.20,3.26),(1.76,3.00),(1.76,-3.12),(1.45,-3.36)]
    loft('Hull_Skirt',[[(side*s,y,z) for y,z in profile] for s in [1.50,2.15]])
    box('Hull_Marks',side*2.16,1.48,-1.82,.03,.20,.72)
    box('Hull_Detail',side*1.45,1.87,2.45,.42,.14,.56)
# Rear deck vents and simple hatch silhouette.
for z in [-2.95,-2.66,-2.37,-2.08]:box('Hull_Detail',0,1.855,z,2.45,.07,.14)
cyl('Hull_Detail','y',(.69,1.88,2.0),.13,.37,8)
# Low angular turret, broad shoulders narrowing toward front and roof.
# Intentionally stylized decorative barrel, no functional interior.
loft('Turret_Detail',[octagon(1.26,-1.72,1.25,.42,1.76),octagon(1.37,-1.77,1.30,.42,2.02)])
loft('Turret_Olive',[octagon(1.54,-2.04,1.54,.48,1.94),octagon(1.81,-2.28,1.87,.63,2.28),octagon(1.22,-1.88,1.24,.49,2.99)])
loft('Turret_Light',[octagon(1.19,-1.83,1.20,.46,2.98),octagon(1.05,-1.70,1.12,.40,3.04)])
box('Turret_Detail',0,2.44,1.66,.82,.62,.65)
cyl('Turret_Olive','z',(0,2.48,3.53),3.7,.19,10)
cyl('Turret_Detail','z',(0,2.48,5.40),.28,.25,10)
# Sparse roof details sized for the arcade camera.
box('Turret_Detail',-.69,3.12,.45,.48,.24,.68)
box('Turret_Olive',.63,3.17,-.26,.48,.34,.58)
box('Turret_Detail',.63,3.18,.043,.31,.16,.03)
box('Turret_Marks',-.63,3.05,-1.07,.75,.035,.28)
box('Turret_Marks',.63,3.05,-1.07,.75,.035,.28)
OUT.parent.mkdir(parents=True,exist_ok=True)
OUT.write_text(json.dumps({'parts':list(parts.values())},separators=(',',':'))+'\n',encoding='utf-8')
try:import bpy
except ImportError:bpy=None
if bpy is not None:
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    for name,p in parts.items():
        coords=p['vertices']; v=[(coords[i],coords[i+2],coords[i+1]) for i in range(0,len(coords),3)]
        ids=p['indices']; faces=[(ids[i],ids[i+2],ids[i+1]) for i in range(0,len(ids),3)]
        mesh=bpy.data.meshes.new(name);mesh.from_pydata(v,[],faces);mesh.update()
        obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj)
        mat=bpy.data.materials.new(name);mat.diffuse_color=tuple(c/255 for c in PALETTE[name])+(1,);mesh.materials.append(mat)
    dest=ROOT/'Resources/Blender/TANK01_DominionPrototype.blend';dest.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(dest))
print('TANK01 triangles:',sum(len(p['indices'])//3 for p in parts.values()))
