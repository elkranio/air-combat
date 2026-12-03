#!/usr/bin/env python3
"""Viper V2 fictional arcade visual. Unity +Y up, +Z nose. No gameplay."""
from pathlib import Path
from math import cos, sin, pi
from collections import Counter
import json

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Assets/_Project/Editor/ViperGeometry.json'
PALETTE = {'Hull': (88, 98, 110), 'Wing': (63, 75, 88),
           'Dark': (34, 41, 49), 'Steel': (122, 135, 146),
           'Glass': (25, 62, 76), 'Mark': (177, 64, 51),
           'Rocket': (164, 174, 180)}
PARTS = []

def sub(a,b): return tuple(x-y for x,y in zip(a,b))
def dot(a,b): return sum(x*y for x,y in zip(a,b))
def cross(a,b): return (a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0])

def solid(name, material, vertices, faces):
    v = [tuple(round(x,6) for x in p) for p in vertices]
    t = [(f[0], f[i], f[i+1]) for f in faces for i in range(1,len(f)-1)]
    # Closed, consistently wound surface; orient by signed volume.
    edges = Counter((a,b) for tri in t for a,b in zip(tri,tri[1:]+tri[:1]))
    assert all(n == 1 and edges[b,a] == 1 for (a,b),n in edges.items()), name
    volume = sum(dot(v[a],cross(v[b],v[c])) for a,b,c in t)
    assert abs(volume) > 1e-8, name
    if volume < 0: t = [(a,c,b) for a,b,c in t]
    for a,b,c in t:
        n = cross(sub(v[b],v[a]),sub(v[c],v[a]))
        assert dot(n,n) > 1e-10, name
    PARTS.append((name,material,v,t))

ROUND = [(cos(2*pi*i/10),sin(2*pi*i/10)) for i in range(10)]
CHAMFER = [(1,.40),(.65,1),(-.65,1),(-1,.40),(-1,-.40),(-.65,-1),(.65,-1),(1,-.40)]

def rings(name,material,sections):
    n = len(sections[0]); v = [p for sec in sections for p in sec]
    assert all(len(sec)==n for sec in sections)
    faces = [list(reversed(range(n))), list(range(len(v)-n,len(v)))]
    for k in range(len(sections)-1):
        for i in range(n):
            a=k*n+i; b=k*n+(i+1)%n
            faces.append([a,b,b+n,a+n])
    solid(name,material,v,faces)

def loft(name,mat,stations,profile=ROUND):
    rings(name,mat,[[(x+w*u,y+h*q,z) for u,q in profile] for z,x,y,w,h in stations])

def wing(name,mat,s,stations):
    # x, forward edge, rear edge, ridge height, lower height.
    # Five-point airfoil, not a flat extruded plate.
    sections=[]
    for x,lead,trail,top,bottom in stations:
        chord=lead-trail
        sections.append([(s*x,0,lead),(s*x,top,lead-.30*chord),
                         (s*x,top*.38,trail+.12*chord),(s*x,0,trail),
                         (s*x,bottom,lead-.43*chord)])
    rings(name,mat,sections)

def fin(name,mat,s,profile):
    # y,z,half thickness. Compact outward-canted tails.
    def p(y,z,w,side): return (s*(1.9+.38*y)+side*w,y,z)
    rings(name,mat,[[p(y,z,w,q) for y,z,w in profile] for q in (-1,1)])

# Compact blunt wedge; no enormous central tube. Total length ~12.8.
loft('Central hull','Hull',[(-5.65,0,.03,.67,.29),(-4.20,0,.08,1.10,.49),(-1.65,0,.10,1.54,.65),(1.05,0,.10,1.44,.62),(3.10,0,.06,.96,.46),(4.8,0,.03,.50,.29),(5.75,0,0,.24,.17)],CHAMFER)
loft('Radome','Dark',[(5.75,0,0,.24,.17),(6.45,0,-.035,.035,.045)],CHAMFER)
loft('Canopy','Glass',[(1.55,0,.62,.20,.085),(2.15,0,.70,.46,.22),(3.20,0,.66,.48,.30),(4.20,0,.43,.30,.15),(4.75,0,.35,.095,.045)])
for s,side in [(-1,'L'),(1,'R')]:
    def n(x): return side+' '+x
    # Broad shoulder plus kinked outer wing, short and wide relative to Lynx.
    wing(n('wing root'),'Hull',s,[(1.0,3.55,-4.75,.48,-.41),(2.8,1.90,-4.78,.30,-.24)])
    wing(n('wing panel'),'Wing',s,[(2.8,1.90,-4.78,.30,-.24),(4.15,.85,-4.30,.18,-.14),(5.88,1.38,-2.75,.095,-.08)])
    wing(n('wing tip stripe'),'Mark',s,[(5.88,1.38,-2.75,.095,-.08),(6.36,1.20,-2.43,.065,-.055)])
    wing(n('wing tip'),'Wing',s,[(6.36,1.20,-2.43,.065,-.055),(6.70,.96,-2.06,.04,-.035)])
    loft(n('engine housing'),'Hull',[(-5.52,s*1.72,-.09,.66,.45),(-4.30,s*1.80,-.08,.78,.50),(-2.10,s*1.80,-.10,.80,.48),(.18,s*1.73,-.12,.68,.38),(1.95,s*1.61,-.14,.47,.25)],CHAMFER)
    loft(n('intake rim'),'Steel',[(1.95,s*1.61,-.14,.47,.25),(2.20,s*1.58,-.14,.44,.23)],CHAMFER)
    loft(n('intake face'),'Dark',[(2.20,s*1.58,-.14,.35,.16),(2.23,s*1.58,-.14,.35,.16)],CHAMFER)
    loft(n('exhaust collar'),'Dark',[(-6.34,s*1.72,-.09,.54,.39),(-6.02,s*1.72,-.09,.64,.44),(-5.52,s*1.72,-.09,.66,.45)],CHAMFER)
    loft(n('exhaust insert'),'Steel',[(-6.39,s*1.72,-.09,.40,.28),(-6.34,s*1.72,-.09,.46,.32)],CHAMFER)
    loft(n('exhaust core'),'Dark',[(-6.43,s*1.72,-.09,.31,.21),(-6.39,s*1.72,-.09,.31,.21)],CHAMFER)
    wing(n('aft stabilizer'),'Wing',s,[(1.9,-3.65,-5.95,.16,-.13),(3.22,-4.70,-5.55,.05,-.045)])
    fin(n('canted fin'),'Hull',s,[(.26,-3.10,.10),(1.57,-4.25,.065),(1.65,-4.92,.055),(.27,-5.69,.09)])
    # Two distinct cosmetic props per side. Separate named meshes for later arcade VFX.
    for i,(x,front) in enumerate([(3.40,2.50),(5.15,2.05)],1):
        prefix=n('rocket '+str(i))
        # Cosmetic visibility pass: move the displayed prop ahead, keeping its mount fixed.
        nose=front+.75
        loft(prefix,'Rocket',[(nose-2.85,s*x,-.39,.17,.17),(nose-.38,s*x,-.39,.17,.17),(nose,s*x,-.39,.025,.025)])
        loft(prefix+' collar','Dark',[(nose-2.60,s*x,-.39,.179,.179),(nose-2.42,s*x,-.39,.179,.179)])
        wing(prefix+' mount','Dark',s,[(x-.13,front-1.10,front-2.10,-.04,-.31),(x+.13,front-1.10,front-2.10,-.04,-.31)])


def main():
    OUT.parent.mkdir(parents=True,exist_ok=True)
    data={'palette':[{'name':k,'rgb':v} for k,v in PALETTE.items()], 'parts':[
        {'name':name,'material':mat,'vertices':[dict(zip('xyz',p)) for p in v],
         'triangles':[i for t in tris for i in t]} for name,mat,v,tris in PARTS]}
    OUT.write_text(json.dumps(data,separators=(',',':'))+'\n',encoding='utf-8')
    print('Viper:',len(PARTS),'parts,',sum(len(t) for _,_,_,t in PARTS),'triangles')
    try: import bpy
    except ImportError: return
    bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
    mats={}
    for name,rgb in PALETTE.items():
        m=bpy.data.materials.new('Viper_'+name); m.diffuse_color=(*[x/255 for x in rgb],1); mats[name]=m
    for name,mat,v,t in PARTS:
        mesh=bpy.data.meshes.new(name); mesh.from_pydata([(x,-z,y) for x,y,z in v],[],t); mesh.update()
        obj=bpy.data.objects.new(name,mesh); bpy.context.collection.objects.link(obj); mesh.materials.append(mats[mat])
    path=ROOT/'Resources/Blender/Viper.blend'; path.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(path))

if __name__=='__main__': main()
