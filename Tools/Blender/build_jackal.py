#!/usr/bin/env python3
"""Jackal V1: fictional stylized arcade aircraft, visual only. Unity +Y up, +Z nose."""
from pathlib import Path
from math import cos, sin, pi
from collections import Counter
import json

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Assets/_Project/Editor/JackalGeometry.json'
PALETTE = {'Hull': (126, 133, 140), 'Wing': (99, 110, 122),
           'Dark': (36, 43, 50), 'Steel': (155, 163, 170),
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
    rings(name,mat,[[(s*(2.45+.13*y)+side*w,y,z) for y,z,w in profile] for side in (-1,1)])

# Long armored body; a deliberately blunt prow instead of a fighter's needle nose.
loft('Central hull','Hull',[(-6.9,0,.03,.43,.28),(-5.3,0,.08,.72,.43),(-2.2,0,.12,1.05,.62),
    (1.3,0,.10,1.13,.70),(3.5,0,.08,.95,.62),(5.5,0,.04,.68,.49),(6.75,0,-.02,.52,.33),(7.15,0,-.08,.38,.26)],CHAMFER)
loft('Prow face','Dark',[(7.13,0,-.08,.38,.26),(7.52,0,-.08,.28,.21)],CHAMFER)
# Cosmetic dark nose insert; no functional weapon geometry or internal detail.
loft('Nose insert','Steel',[(7.50,0,-.08,.23,.17),(7.78,0,-.08,.22,.16)],CHAMFER)
loft('Nose cap','Dark',[(7.77,0,-.08,.18,.13),(7.89,0,-.08,.18,.13)],CHAMFER)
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
    wing(n('nacelle support'),'Hull',s,[(.75,-1.05,-4.85,.30,.44,.30),(2.5,-1.65,-4.35,.46,.22,.26)])
    loft(n('engine housing'),'Hull',[(-5.85,s*2.85,.74,.72,.68),(-4.85,s*2.85,.80,.98,.90),(-2.65,s*2.85,.80,1.04,.93),(-.95,s*2.85,.77,.94,.84),(-.42,s*2.85,.77,.76,.70)])
    loft(n('intake rim'),'Steel',[(-.44,s*2.85,.77,.76,.70),(-.18,s*2.85,.77,.74,.68)])
    loft(n('intake face'),'Dark',[(-.18,s*2.85,.77,.57,.53),(-.15,s*2.85,.77,.57,.53)])
    loft(n('exhaust collar'),'Dark',[(-6.48,s*2.85,.74,.57,.53),(-6.13,s*2.85,.74,.70,.65),(-5.83,s*2.85,.74,.72,.68)])
    loft(n('exhaust insert'),'Steel',[(-6.53,s*2.85,.74,.44,.40),(-6.46,s*2.85,.74,.46,.42)])
    loft(n('exhaust core'),'Dark',[(-6.58,s*2.85,.74,.33,.31),(-6.51,s*2.85,.74,.34,.32)])
    # Broad H-tail with two short vertical surfaces, visually distinct from Viper.
    wing(n('tailplane'),'Wing',s,[(.30,-5.30,-7.12,.08,.18,.13),(1.8,-5.52,-7.08,.10,.13,.09),(2.90,-5.88,-6.91,.12,.08,.06)])
    fin(n('tail fin'),'Hull',s,[(.14,-5.78,.11),(1.65,-6.09,.075),(1.73,-6.66,.055),(.15,-7.03,.095)])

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
