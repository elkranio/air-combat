"""CM02: fictional, decorative game mesh only. +Z nose in Unity, Y up.
Plain Python bakes the checked-in JSON. Blender additionally saves editable art.
blender -b --factory-startup --python Tools/Blender/build_cm02.py
"""
import json
import math
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Assets/_Project/Editor/CM02_Model.json'
BLEND = ROOT / 'Resources/Blender/CM02_TridentCruise.blend'
PALETTE = {
    'TridentBlue': (43, 82, 122), 'BlueLight': (71, 116, 153),
    'Slate': (54, 65, 75), 'Pale': (176, 185, 184),
    'SignalOrange': (239, 124, 40), 'Charcoal': (28, 35, 44),
}
parts = {k: {'name': k, 'vertices': [], 'indices': []} for k in PALETTE}

def sub(a,b): return tuple(x-y for x,y in zip(a,b))
def cross(a,b): return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def dot(a,b): return sum(x*y for x,y in zip(a,b))
def poly(mat, pts, normal):
    pts=list(pts)
    if dot(cross(sub(pts[1],pts[0]),sub(pts[2],pts[0])),normal)<0: pts.reverse()
    p=parts[mat]; base=len(p['vertices'])//3
    for v in pts: p['vertices'].extend(round(x,5) for x in v)
    for i in range(1,len(pts)-1): p['indices'].extend((base,base+i,base+i+1))

def loft(rings, materials, n=12, cap_front='Slate', cap_back='Charcoal', lower=False):
    # Deliberately stylized closed exterior, no mechanical or internal components.
    def ring(r):
        z,y,rx,ry=r
        return [(rx*math.cos(2*math.pi*i/n+math.pi/n),y+ry*math.sin(2*math.pi*i/n+math.pi/n),z) for i in range(n)]
    rr=[ring(r) for r in rings]
    for k in range(len(rr)-1):
        for i in range(n):
            j=(i+1)%n; a=2*math.pi*(i+1)/n
            mat=materials[k]
            if lower and mat=='TridentBlue' and math.sin(a)<-.35: mat='Pale'
            poly(mat,[rr[k][i],rr[k][j],rr[k+1][j],rr[k+1][i]],(math.cos(a),math.sin(a),0))
    poly(cap_back,rr[0],(0,0,-1)); poly(cap_front,rr[-1],(0,0,1))

def plate(mat, profile, y, thick, angle=0):
    # Extruded convex graphic silhouette, radial axis rotated about local Z.
    c,s=math.cos(angle),math.sin(angle)
    def point(p,h):
        x,z=p; return (x*c-h*s, y+x*s+h*c,z)
    top=[point(p,thick/2) for p in profile]; bot=[point(p,-thick/2) for p in profile]
    poly(mat,top,(-s,c,0)); poly(mat,bot,(s,-c,0))
    center=tuple(sum(v[i] for v in top)/len(top) for i in range(3))
    for i in range(len(top)):
        j=(i+1)%len(top); mid=tuple((top[i][k]+top[j][k])/2 for k in range(3))
        poly(mat,[top[i],bot[i],bot[j],top[j]],sub(mid,center))

# Long, faceted blue body with pale belly, orange identification collar and blunt nose.
loft([(-5.3,0,.47,.46),(-4.75,0,.75,.72),(-3.65,0,.86,.81),
      (1.95,0,.86,.81),(2.18,0,.86,.81),(2.46,0,.85,.80),
      (3.45,0,.78,.73),(4.55,0,.49,.47),(5.15,0,.16,.17),(5.28,0,.07,.07)],
     ['Slate','TridentBlue','TridentBlue','BlueLight','SignalOrange','TridentBlue','TridentBlue','TridentBlue','BlueLight'],lower=True,cap_front='BlueLight')
# Bold graphic wings, not aerodynamic design. Large orange tips read at game zoom.
for sign in (-1,1):
    def mir(p): return [(sign*x,z) for x,z in p]
    plate('BlueLight',mir([(.55,1.08),(3.10,.82),(3.10,-.61),(.55,-1.34)]),.16,.22)
    plate('SignalOrange',mir([(3.10,.82),(3.82,.74),(3.82,-.48),(3.10,-.61)]),.16,.22)
# Chunky dorsal housing and closed dark end caps: silhouette only.
plate('Slate',[( -.46,-3.95),(.46,-3.95),(.46,-1.02),(-.46,-1.02)],.76,.70)
loft([(-4.92,1.40,.43,.42),(-4.66,1.40,.59,.56),(-3.95,1.40,.72,.68),
      (-2.03,1.40,.72,.68),(-1.72,1.40,.68,.64),(-1.52,1.40,.55,.52)],
     ['Charcoal','Slate','BlueLight','SignalOrange','Slate'],cap_front='Charcoal',cap_back='Charcoal')
# Four chunky tail plates, with deliberately asymmetric-looking color blocks.
for a in [math.pi/4,3*math.pi/4,5*math.pi/4,7*math.pi/4]:
    plate('TridentBlue',[(.52,-2.95),(1.72,-3.61),(1.72,-4.76),(.52,-5.06)],0,.17,a)
    plate('SignalOrange',[(1.72,-3.61),(2.08,-3.83),(2.08,-4.64),(1.72,-4.76)],0,.17,a)

model={'parts':list(parts.values())}
for p in model['parts']:
    vs=[tuple(p['vertices'][i:i+3]) for i in range(0,len(p['vertices']),3)]
    assert p['indices'] and len(p['indices'])%3==0
    for k in range(0,len(p['indices']),3):
        a,b,c=(vs[i] for i in p['indices'][k:k+3]); n=cross(sub(b,a),sub(c,a))
        assert dot(n,n)>1e-10, (p['name'],k,a,b,c)
OUT.parent.mkdir(parents=True,exist_ok=True)
OUT.write_text(json.dumps(model,separators=(',',':'))+'\n',encoding='utf-8')
try:
    import bpy
except ImportError:
    bpy=None
if bpy is not None:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    def linear(c):
        v=c/255
        return v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4
    for p in model['parts']:
        vs=[(p['vertices'][i],-p['vertices'][i+2],p['vertices'][i+1]) for i in range(0,len(p['vertices']),3)]
        faces=[tuple(p['indices'][i:i+3]) for i in range(0,len(p['indices']),3)]
        mesh=bpy.data.meshes.new(p['name']); mesh.from_pydata(vs,[],faces); mesh.update()
        ob=bpy.data.objects.new(p['name'],mesh); bpy.context.collection.objects.link(ob)
        mat=bpy.data.materials.new(p['name']); mat.diffuse_color=(*[linear(c) for c in PALETTE[p['name']]],1); mat.use_nodes=True
        bsdf=mat.node_tree.nodes.get('Principled BSDF'); bsdf.inputs['Base Color'].default_value=mat.diffuse_color; bsdf.inputs['Roughness'].default_value=.9
        mesh.materials.append(mat)
    BLEND.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND))
print('CM02:',sum(len(p['indices'])//3 for p in model['parts']),'triangles')
