"""Decorative fictional crew figure. Python bakes Unity JSON; Blender also saves editable hierarchy."""
from pathlib import Path
import json, math
ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Assets/_Project/Editor/CREW01_Model.json'
PALETTE = {'Suit': (83,92,99), 'Vest': (120,130,130), 'Boot': (43,48,54),
           'Helmet': (172,176,160), 'Skin': (185,145,111), 'Amber': (238,180,51), 'Visor': (48,56,62)}
joints = []
parts = []
def joint(name, parent, pivot):
    joints.append(dict(name=name,parent=parent,pivot=list(pivot)))
    return name

def sub(a,b): return tuple(x-y for x,y in zip(a,b))
def cross(a,b): return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def dot(a,b): return sum(x*y for x,y in zip(a,b))
def avg(v): return tuple(sum(p[i] for p in v)/len(v) for i in range(3))
def loft(name, parent, material, rings):
    n=len(rings[0]); v=sum(rings,[]); c=avg(v)
    faces=[list(range(n)),list(range(len(v)-n,len(v))) ]
    for k in range(len(rings)-1):
        for i in range(n): faces.append([k*n+i,k*n+(i+1)%n,(k+1)*n+(i+1)%n,(k+1)*n+i])
    p=dict(name=name,parent=parent,material=material,vertices=[],indices=[])
    for face in faces:
        f=[v[i] for i in face]
        if dot(cross(sub(f[1],f[0]),sub(f[2],f[0])),sub(avg(f),c))<0: f.reverse()
        base=len(p['vertices'])//3
        p['vertices'].extend(round(x,5) for pt in f for x in pt)
        for i in range(1,len(f)-1): p['indices'].extend((base,base+i,base+i+1))
    parts.append(p)

def ring(x,y,z,w,d,b):
    w=w/2; d=d/2; b=min(b,w*.6,d*.6)
    return [(x+u,y,z+v) for u,v in [(-w+b,-d),(w-b,-d),(w,-d+b),(w,d-b),(w-b,d),(-w+b,d),(-w,d-b),(-w,-d+b)]]
def block(name,parent,mat,x,y,z,w,h,d,b=.04):
    loft(name,parent,mat,[ring(x,y-h/2,z,w,d,b),ring(x,y+h/2,z,w,d,b)])

# Pivots are absolute in the neutral pose, vertices are local to the owning joint.
# +Z forward, Y up. Slightly oversized helmet and shoulders for top-down readability.
joint('Pelvis','', (0,1.12,0))
joint('Chest','Pelvis',(0,1.32,0))
joint('Head','Chest',(0,2.0,0))
block('Hip','Pelvis','Suit',0,.02,0,.61,.29,.35)
loft('Jacket','Chest','Suit',[ring(0,-.08,0,.53,.36,.065),ring(0,.39,0,.79,.43,.09),ring(0,.49,0,.64,.38,.07)])
loft('Vest','Chest','Vest',[ring(0,.03,.075,.53,.33,.06),ring(0,.40,.075,.66,.37,.075)])
block('Backpack','Chest','Suit',0,.23,-.27,.48,.42,.18)
block('BackMark','Chest','Amber',0,.33,-.37,.37,.10,.045,.012)
block('FrontMark','Chest','Amber',0,.32,.27,.39,.09,.045,.012)
block('Neck','Chest','Skin',0,.57,0,.22,.19,.22)
loft('Face','Head','Skin',[ring(0,-.02,.025,.32,.29,.05),ring(0,.25,.025,.41,.38,.07)])
loft('Helmet','Head','Helmet',[ring(0,.12,-.015,.53,.48,.09),ring(0,.33,-.015,.59,.53,.10),ring(0,.48,-.015,.40,.37,.075)])
block('Visor','Head','Visor',0,.17,.24,.41,.105,.065,.025)
for side,s in [('L',-1),('R',1)]:
    joint('UpperArm'+side,'Chest',(s*.42,1.76,0))
    joint('Forearm'+side,'UpperArm'+side,(s*.49,1.40,.035))
    joint('Thigh'+side,'Pelvis',(s*.20,1.08,0))
    joint('Shin'+side,'Thigh'+side,(s*.20,.60,0))
    j='UpperArm'+side
    loft('Sleeve'+side,j,'Suit',[ring(s*.07,-.37,.035,.23,.23,.045),ring(0,-.06,0,.30,.31,.06),ring(0,.08,0,.25,.27,.05)])
    block('ShoulderMark'+side,j,'Amber',0,-.01,0,.29,.085,.32,.025)
    j='Forearm'+side
    loft('ForearmMesh'+side,j,'Suit',[ring(s*.015,-.26,.035,.17,.19,.035),ring(0,.015,0,.235,.235,.045)])
    block('Glove'+side,j,'Boot',s*.015,-.30,.04,.18,.17,.20,.035)
    j='Thigh'+side
    loft('Trouser'+side,j,'Suit',[ring(0,-.48,0,.25,.29,.045),ring(0,.03,0,.31,.34,.06)])
    j='Shin'+side
    loft('LowerLeg'+side,j,'Suit',[ring(0,-.40,0,.22,.24,.04),ring(0,.03,0,.27,.29,.045)])
    block('Knee'+side,j,'Vest',0,-.045,.13,.245,.21,.10,.025)
    block('Boot'+side,j,'Boot',0,-.48,.085,.29,.24,.43,.05)

OUT.parent.mkdir(parents=True,exist_ok=True)
OUT.write_text(json.dumps({'joints':joints,'parts':parts},separators=(',',':'))+'\n',encoding='utf-8')
try: import bpy
except ImportError: bpy=None
if bpy is not None:
    bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
    def bvec(v): return (v[0],v[2],v[1])
    mats={}
    for name,color in PALETTE.items():
        m=bpy.data.materials.new(name);m.diffuse_color=tuple(c/255 for c in color)+(1,);mats[name]=m
    nodes={}; pivots={}
    for j in joints:
        obj=bpy.data.objects.new(j['name'],None);bpy.context.collection.objects.link(obj)
        p=j['parent']; obj.parent=nodes.get(p); obj.location=bvec(sub(j['pivot'],pivots.get(p,(0,0,0))))
        nodes[j['name']]=obj;pivots[j['name']]=j['pivot']
    for p in parts:
        v=p['vertices'];i=p['indices'];mesh=bpy.data.meshes.new(p['name']);mesh.from_pydata([bvec(v[k:k+3]) for k in range(0,len(v),3)],[],[(i[k],i[k+2],i[k+1]) for k in range(0,len(i),3)]);mesh.update()
        obj=bpy.data.objects.new(p['name'],mesh);bpy.context.collection.objects.link(obj);obj.parent=nodes[p['parent']];mesh.materials.append(mats[p['material']])
    dest=ROOT/'Resources/Blender/CREW01_DominionCrew.blend';dest.parent.mkdir(parents=True,exist_ok=True);bpy.ops.wm.save_as_mainfile(filepath=str(dest))
print('CREW01 triangles:',sum(len(p['indices'])//3 for p in parts))
