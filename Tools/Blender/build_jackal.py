#!/usr/bin/env python3
"""Jackal V4: fictional stylized arcade aircraft, visual only. Unity +Y up, +Z nose."""
from pathlib import Path
from math import cos, sin, pi
from collections import Counter
import json

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Assets/_Project/Editor/JackalGeometry.json'
PALETTE = {'Hull': (126, 133, 140), 'Wing': (99, 110, 122),
           'Dark': (27, 34, 42), 'Steel': (115, 125, 135),
           'Glass': (34, 69, 81), 'Mark': (177, 64, 51)}
PARTS = []

def sub(a,b): return tuple(x-y for x,y in zip(a,b))
def dot(a,b): return sum(x*y for x,y in zip(a,b))
def cross(a,b): return (a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0])

def rings(name, material, sections):
    n = len(sections[0]); v = [tuple(round(x,6) for x in p) for sec in sections for p in sec]
    assert all(len(sec)==n for sec in sections)
    faces = [list(reversed(range(n))), list(range(len(v)-n,len(v)))]
    for k in range(len(sections)-1):
        for i in range(n):
            a=k*n+i; b=k*n+(i+1)%n
            faces.append([a,b,b+n,a+n])
    t = [(f[0],f[i],f[i+1]) for f in faces for i in range(1,len(f)-1)]
    edges = Counter((a,b) for tri in t for a,b in zip(tri,tri[1:]+tri[:1]))
    assert all(count==1 and edges[b,a]==1 for (a,b),count in edges.items()),name
    volume=sum(dot(v[a],cross(v[b],v[c])) for a,b,c in t)
    assert abs(volume)>1e-8,name
    if volume<0: t=[(a,c,b) for a,b,c in t]
    for a,b,c in t:
        normal=cross(sub(v[b],v[a]),sub(v[c],v[a]))
        assert dot(normal,normal)>1e-10,name
    PARTS.append((name,material,v,t))

ROUND=[(cos(2*pi*i/10),sin(2*pi*i/10)) for i in range(10)]
CHAMFER=[(1,.40),(.65,1),(-.65,1),(-1,.40),(-1,-.40),(-.65,-1),(.65,-1),(1,-.40)]

def loft(name,mat,stations,profile=ROUND):
    rings(name,mat,[[(x+w*u,y+h*q,z) for u,q in profile] for z,x,y,w,h in stations])

def wing(name,mat,s,stations):
    # Spanwise stations: x, forward edge, rear edge, center Y, upper/lower thickness.
    sections=[]
    for x,lead,trail,y,top,bottom in stations:
        chord=lead-trail
        sections.append([(s*x,y,lead),(s*x,y+top,lead-.30*chord),
                         (s*x,y+top*.38,trail+.12*chord),(s*x,y,trail),
                         (s*x,y-bottom,lead-.43*chord)])
    rings(name,mat,sections)

def fin(name,mat,s,profile):
    rings(name,mat,[[(s*(4.77+.10*(y+.34))+side*w,y,z) for y,z,w in profile] for side in (-1,1)])

# Long armored body; a deliberately blunt prow instead of a fighter's needle nose.
loft('Central hull','Hull',[(-6.9,0,-.07,.61,.36),(-5.3,0,.03,.86,.51),(-2.2,0,.12,1.05,.62),
    (1.3,0,.10,1.13,.70),(3.5,0,.08,1.02,.64),(5.5,0,.04,.86,.54),(6.55,0,-.02,.72,.41),(6.91,0,-.08,.60,.34)],CHAMFER)
loft('Prow face','Dark',[(6.89,0,-.08,.60,.34),(7.24,0,-.08,.55,.31),(7.52,0,-.08,.40,.26)],CHAMFER)
# Cosmetic dark nose insert; no functional weapon geometry or internal detail.
loft('Nose insert','Steel',[(7.50,0,-.08,.34,.23),(7.78,0,-.08,.32,.21)],CHAMFER)
loft('Nose cap','Dark',[(7.77,0,-.08,.27,.17),(7.89,0,-.08,.27,.17)],CHAMFER)
loft('Canopy','Glass',[(2.03,0,.68,.23,.09),(2.65,0,.81,.52,.31),(3.6,0,.80,.52,.39),(4.5,0,.59,.35,.21),(4.97,0,.46,.12,.06)])
# Raised spine aft of the cabin.
loft('Dorsal spine','Hull',[(-4.4,0,.54,.25,.12),(-2.6,0,.70,.46,.20),(.4,0,.76,.53,.26),(1.85,0,.76,.34,.15),(2.24,0,.69,.19,.075)],CHAMFER)
for s,side in [(-1,'L'),(1,'R')]:
    def n(x): return side+' '+x
    # Long, nearly straight wings; chunky roots and slightly swept tapered tips.
    wing(n('wing root'),'Hull',s,[(.72,2.1,-3.35,-.10,.44,.28),(2.1,1.65,-3.05,-.10,.30,.21)])
    wing(n('wing panel'),'Wing',s,[(2.1,1.65,-3.05,-.10,.30,.21),(5.35,1.25,-2.62,-.06,.20,.14),(7.20,.85,-2.23,-.01,.12,.09)])
    wing(n('wing stripe'),'Mark',s,[(7.20,.85,-2.23,-.01,.12,.09),(7.76,.66,-2.05,.01,.095,.07)])
    wing(n('wing tip'),'Wing',s,[(7.76,.66,-2.05,.01,.095,.07),(8.05,.30,-1.76,.025,.055,.045)])
    # Independent high-mounted engine nacelles, with a visible gap to the fuselage.
    wing(n('nacelle support'),'Hull',s,[(.75,-1.05,-4.85,.30,.44,.30),(2.92,-1.65,-4.35,.79,.28,.32)])
    # Higher, wider-set graphite nacelles. A slanted open lip exposes the
    # dark inset from the overhead/rear arcade camera, not just a front view.
    x=s*3.22
    loft(n('engine housing'),'Wing',[(-5.85,x,1.05,.72,.68),(-4.85,x,1.12,.98,.90),(-2.65,x,1.12,1.04,.93),(-1.18,x,1.08,.94,.84),(-.92,x,1.08,.80,.74)])
    def intake_sections(stations):
        return [[(x+w*u,1.08+h*q,z-shear*q) for u,q in ROUND] for z,w,h,shear in stations]
    # Closed cup: outside base -> slanted lip -> inner lip -> recessed back.
    rings(n('intake rim'),'Steel',intake_sections([(-.94,.80,.74,0),(.30,.81,.75,1.05),
        (.30,.62,.55,.80),(-.37,.57,.49,.34)]))
    rings(n('intake face'),'Dark',intake_sections([(-.40,.565,.485,.34),(-.34,.565,.485,.34)]))
    loft(n('exhaust collar'),'Dark',[(-6.48,x,1.05,.57,.53),(-6.13,x,1.05,.70,.65),(-5.83,x,1.05,.72,.68)])
    loft(n('exhaust insert'),'Steel',[(-6.53,x,1.05,.44,.40),(-6.46,x,1.05,.46,.42)])
    loft(n('exhaust core'),'Dark',[(-6.58,x,1.05,.33,.31),(-6.51,x,1.05,.34,.32)])
    # Fuller low H-tail, joined to a broader aft hull. The center dips
    # below the exhaust projection; the outer leading edge sweeps forward.
    wing(n('tailplane'),'Wing',s,[(.30,-4.70,-7.12,-.14,.24,.18),
        (1.40,-5.00,-7.11,-.38,.20,.15),(2.15,-5.53,-7.10,-.77,.16,.12),
        (4.25,-5.53,-7.06,-.77,.15,.11),(4.60,-5.00,-7.04,-.52,.17,.12),
        (5.18,-4.91,-7.01,-.46,.13,.09)])
    fin(n('tail fin'),'Hull',s,[(-.50,-4.98,.18),(1.80,-5.44,.12),
        (2.08,-6.50,.10),(-.50,-7.00,.16)])

def main():
    OUT.parent.mkdir(parents=True,exist_ok=True)
    data={'palette':[{'name':k,'rgb':v} for k,v in PALETTE.items()], 'parts':[
        {'name':name,'material':mat,'vertices':[dict(zip('xyz',p)) for p in v],
         'triangles':[i for tri in tris for i in tri]} for name,mat,v,tris in PARTS]}
    OUT.write_text(json.dumps(data,separators=(',',':'))+'\n',encoding='utf-8')
    vertices=[p for _,_,v,_ in PARTS for p in v]
    print('Jackal:',len(PARTS),'parts,',sum(len(t) for _,_,_,t in PARTS),'triangles')
    print('Bounds:',[(min(p[i] for p in vertices),max(p[i] for p in vertices)) for i in range(3)])
    try: import bpy
    except ImportError: return
    bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
    mats={}
    for name,rgb in PALETTE.items():
        m=bpy.data.materials.new('Jackal_'+name); m.diffuse_color=(*[x/255 for x in rgb],1); mats[name]=m
    for name,mat,v,t in PARTS:
        mesh=bpy.data.meshes.new(name); mesh.from_pydata([(x,-z,y) for x,y,z in v],[],t); mesh.update()
        obj=bpy.data.objects.new(name,mesh); bpy.context.collection.objects.link(obj); mesh.materials.append(mats[mat])
    path=ROOT/'Resources/Blender/Jackal.blend'; path.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(path))

if __name__=='__main__': main()
