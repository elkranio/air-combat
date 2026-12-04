"""Fictional low-poly Dominion scenery prop; visual geometry only.
Plain Python bakes Unity JSON; Blender also writes an editable .blend.
"""
from pathlib import Path
import math, json
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Assets/_Project/Editor/TANK01_Model.json'
PALETTE={'Hull_Olive':(113,121,111),'Hull_Skirt':(64,75,76),'Hull_Tracks':(35,40,43),'Hull_Wheels':(119,129,122),'Hull_Marks':(189,55,49),'Hull_Detail':(46,57,60),'Turret_Olive':(100,113,111),'Turret_Light':(151,159,145),'Turret_Detail':(46,57,60),'Turret_Marks':(189,55,49)}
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
# Fictional visual blockout, no functional systems. Bold shapes read from top-down.
loft('Hull_Olive',[octagon(1.43,-3.35,3.15,.42,.55),octagon(2.06,-3.65,3.65,.55,1.30),octagon(1.72,-3.38,2.95,.62,1.83)])
for side in [-1,1]:
    x=side*1.65
    profile=[(0,-2.62),(0,2.62),(.54,3.28),(1.19,3.10),(1.42,2.52),(1.42,-2.52),(1.19,-3.10),(.54,-3.28)]
    loft('Hull_Tracks',[[(x+s*.43,y,z) for y,z in profile] for s in [-1,1]])
    for z in [-2.35,-1.4,-.47,.47,1.4,2.35]:
        cyl('Hull_Wheels','x',(side*2.045,.65,z),.14,.43,8)
    # Three chunky bevelled side panels with dark gaps and a distinctive stepped outline.
    for z0,z1 in [(-3.23,-1.33),(-1.22,.65),(.76,3.08)]:
        profile=[(.98,z0+.16),(.98,z1-.28),(1.42,z1),(1.84,z1-.21),(1.84,z0+.25),(1.40,z0)]
        loft('Hull_Skirt',[[(side*w,y,z) for y,z in profile] for w in [1.50,2.24]])
    # Repeated belt stripe follows the three existing panel divisions.
    for z0,z1 in [(-3.23,-1.33),(-1.22,.65),(.76,3.08)]:
        box('Hull_Marks',side*2.25,1.52,(z0+z1)/2,.026,.13,z1-z0-.50)
    box('Hull_Detail',side*1.30,1.87,2.40,.62,.14,.56)
    # Broad colored shoulder panels on the deck; no tiny hardware clutter.
    loft('Hull_Skirt',[[(side*x,y,z) for x,z in [(1.15,.95),(1.83,1.18),(1.83,2.44),(1.15,2.68)]] for y in [1.81,1.94]])
    # Matched longitudinal stripes on the two contrasting shoulder panels.
    box('Hull_Marks',side*1.49,1.955,1.95,.25,.03,1.12)
# Exposed dark decorative rear grille, framed by raised contrasting deck blocks.
box('Hull_Detail',0,1.86,-2.79,2.55,.14,1.04)
for side in [-1,1]:
    box('Hull_Skirt',side*1.38,1.99,-2.82,.52,.33,1.04)
for z in [-3.16,-2.89,-2.62,-2.35]:box('Hull_Wheels',0,1.97,z,2.05,.08,.105)
# Asymmetric polygonal turret roof, angular shoulders and offset observation prop.
# Retain the existing turret group and all ten material identities.
loft('Turret_Detail',[octagon(1.29,-1.74,1.25,.42,1.76),octagon(1.47,-1.84,1.30,.42,2.02)])
def turret_ring(w,back,front,bevel,y):
    v=octagon(w,back,front,bevel,y)
    return [(x+(.17 if z<0 else -.12),y,z) for x,y,z in v]
loft('Turret_Olive',[turret_ring(1.46,-2.00,1.44,.55,1.98),turret_ring(1.88,-2.30,1.76,.80,2.32),turret_ring(1.30,-1.97,1.20,.58,2.92)])
loft('Turret_Light',[turret_ring(1.26,-1.92,1.16,.54,2.91),turret_ring(1.17,-1.83,1.07,.49,3.03)])
# Twin silhouette: two non-functional decorative rods on a shared visual block.
box('Turret_Detail',0,2.44,1.62,1.68,.64,.76)
for side in [-1,1]:
    x=side*.51
    box('Turret_Olive',x,2.46,1.99,.63,.49,.42)
    cyl('Turret_Olive','z',(x,2.48,3.64),3.50,.165,10)
    cyl('Turret_Detail','z',(x,2.48,5.40),.28,.225,10)
# Offset raised roof block and broad contrasting graphic panels.
loft('Turret_Detail',[[(x,y,z) for x,z in [(-1.00,-.56),(-.32,-.56),(-.32,.68),(-.92,.91),(-1.12,.63)]] for y in [3.02,3.23]])
loft('Turret_Olive',[octagon(.43,-.86,.24,.12,3.02),octagon(.34,-.79,.16,.12,3.32)])
box('Turret_Detail',.0,3.19,.25,.48,.19,.04)
# One deliberate roof stripe; align it with the longitudinal shoulder graphics.
box('Turret_Marks',.78,3.045,-.40,.32,.03,1.96)
# Uniform 25% artistic size increase baked into mesh vertices, not scene scale.
for p in parts.values():
    p['vertices']=[round(v*1.25,5) for v in p['vertices']]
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
