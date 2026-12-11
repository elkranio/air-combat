"""Derive Layout_09 only, using the existing closed APEX01 mesh and its UVs.
Run from project: python Tools/Blender/M01_RIDGE_REWORK01/refine.py
Optional editable Blender source: blender -b --python .../refine.py -- --blend
"""
import argparse
import json
import math
from collections import Counter
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[3]
SRC = ROOT / 'Resources/Blender/M01_RIDGE_APEX01/Layout_09_mesh.json'
OUT = ROOT / 'Resources/Blender/M01_RIDGE_REWORK01/Layout_09_RockySpur_mesh.json'
ROWS, COLS = 42, 23
N = ROWS * COLS
# row, inward expansion, crest lift, crest column, shape blend
STATIONS = [(0,0,0,12,0),(5,0,0,12,0),(8,12,5,11.8,.45),
 (11,36,23,11.3,.88),(14,56,46,10.8,1),(17,34,17,11.7,.92),
 (20,6,1,11.5,.85),(22,-9,-5,10.7,.80),(24,9,10,10.6,.9),
 (27,39,39,11.2,1),(29,65,57,11.8,1),(32,49,32,12.0,.95),
 (34,18,14,11.4,.70),(36,0,0,11,0),(41,0,0,11,0)]
# Local ribs: row, column, row half length, column half width, lift, slant.
RIBS = [(11.8,15.2,4.0,2.4,25,.75),(16.0,16.9,3.8,2.3,18,.62),
        (25.7,14.4,3.8,2.2,25,.68),(29.2,17.1,4.2,2.6,32,.8),
        (32.0,15.4,2.7,1.9,14,-.38)]
WEST = [(0,1),(.15,.87),(.35,.64),(.55,.38),(.76,.14),(1,0)]
EAST = [(0,1),(.12,.95),(.30,.59),(.48,.43),(.65,.22),(.84,.07),(1,0)]

def interp(knots, t):
    if t <= knots[0][0]: return knots[0][1]
    for (a,v),(b,w) in zip(knots,knots[1:]):
        if t <= b: return v+(w-v)*(t-a)/(b-a)
    return knots[-1][1]

def smooth(t):
    t=max(0,min(1,t)); return t*t*(3-2*t)

def cross(a,b,c):
    return ((b['x']-a['x'])*(c['z']-a['z'])-(b['z']-a['z'])*(c['x']-a['x']))

def validate(src,d):
    v=d['vertices']; old=src['vertices']; fs=d['faces']; edges=Counter()
    assert len(v)==2*N and len(fs)==3860 and d['rim']==src['rim'] and d['cornerUV']==src['cornerUV'] and fs==src['faces']
    for i,f in enumerate(fs):
        a,b,c=(v[f[k]] for k in 'abc')
        for p,q in [(f['a'],f['b']),(f['b'],f['c']),(f['c'],f['a'])]: edges[p,q]+=1
        u=[b[k]-a[k] for k in 'xyz']; w=[c[k]-a[k] for k in 'xyz']; n=[u[1]*w[2]-u[2]*w[1],u[2]*w[0]-u[0]*w[2],u[0]*w[1]-u[1]*w[0]]
        assert sum(x*x for x in n)>1e-8, ('degenerate',i)
        if i<1804:
            assert cross(a,b,c)<-1e-4, ('folded top',i)
        if i>=1804 and i<3608:
            assert cross(a,b,c)>1e-4, ('folded bottom',i)
    assert all(n==1 and edges[b,a]==1 for (a,b),n in edges.items())
    for i,p in enumerate(v):
        assert all(math.isfinite(p[k]) for k in 'xyz')
        row=(i%N)//COLS; col=i%COLS
        if row<=5 or row>=36: assert p==old[i], ('joint guard',i)
        if col<=10: assert p['x']==old[i]['x'] and p['z']==old[i]['z'], ('west guard',i)
    for i in range(N):
        assert v[i]['x']==v[i+N]['x'] and v[i]['z']==v[i+N]['z'] and v[i]['y']>v[i+N]['y']
    # The west Y78 contour is frozen triangle-for-triangle. East may vary.
    for f in fs[:1804]:
        ids=[f[k] for k in 'abc']; ys=[old[i]['y'] for i in ids]
        if max(i%COLS for i in ids)<=10 and min(ys)<=78<=max(ys):
            assert all(v[i]==old[i] for i in ids), ('west section changed',ids)

def derive(src):
    assert src['version']==1 and len(src['vertices'])==2*N and len(src['faces'])==3860
    old=src['vertices']; assert all(old[i]['x']==old[i+N]['x'] and old[i]['z']==old[i+N]['z'] for i in range(N))
    d={**src,'vertices':[p.copy() for p in old]}; v=d['vertices']
    locked=set()
    for f in src['faces'][:1804]:
        ids=[f[k] for k in 'abc']; ys=[old[i]['y'] for i in ids]
        if max(i%COLS for i in ids)<=10 and min(ys)<=78<=max(ys): locked.update(ids)
    for r in range(6,36):
        row=old[r*COLS:(r+1)*COLS]
        width,lift,k,blend=[interp([(s[0],s[j]) for s in STATIONS],r) for j in range(1,5)]
        vx=row[-1]['x']-row[0]['x']; vz=row[-1]['z']-row[0]['z']; length=math.hypot(vx,vz); vx/=length; vz/=length
        crest=max(p['y'] for p in row)+lift
        for j,p in enumerate(row):
            i=r*COLS+j
            if i in locked or j==0: continue
            q=v[i]; bot=v[i+N]
            # Keep western footprint, expand or pinch only towards the valley.
            frac=max(0,(j-10)/12); shift=width*frac
            for pt in (q,bot): pt['x']+=vx*shift; pt['z']+=vz*shift
            if j==22:
                # Preserve a buried skirt even where its XZ moved.
                q['y']=min(p['y'],p['y']-7*smooth(abs(width)/18)); continue
            floor=row[0]['y'] if j<k else row[-1]['y']
            u=(k-j)/k if j<k else (j-k)/(22-k)
            target=floor+(crest-floor)*interp(WEST if j<k else EAST,u)
            # Keep exterior cut sharp but do not modify any lower western faces.
            weight=blend*(smooth((p['y']-82)/35) if j<=10 else 1)
            y=p['y']+(target-p['y'])*weight
            for rc,jc,rl,jl,h,slant in RIBS:
                w=max(0,1-abs(r-rc)/rl-abs(j-(jc+slant*(r-rc)))/jl)
                if j>10: y+=h*w*blend
            # No new high needle at the core: maintain the solid ridge axis.
            if 10<=j<=12 and p['y']>90: y=max(y,95)
            q['y']=min(y,218)
    validate(src,d)
    return d

def main():
    src=json.loads(SRC.read_text(encoding='utf-8')); d=derive(src)
    OUT.parent.mkdir(parents=True,exist_ok=True)
    OUT.write_text(json.dumps(d,separators=(',',':'))+'\n',encoding='utf-8')
    print('RIDGE_REWORK01:',sum(a!=b for a,b in zip(src['vertices'],d['vertices'])),'changed vertices;',len(d['faces']),'triangles; crest',max(p['y'] for p in d['vertices']))
    args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else sys.argv[1:]
    if '--blend' in args:
        import bpy
        bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
        m=bpy.data.meshes.new('Layout_09_RockySpur'); m.from_pydata([(p['x'],-p['z'],p['y']) for p in d['vertices']],[],[tuple(f[k] for k in 'abc') for f in d['faces']]); m.update()
        ob=bpy.data.objects.new(m.name,m); bpy.context.collection.objects.link(ob); bpy.context.view_layer.objects.active=ob; ob.select_set(True)
        image=bpy.data.images.load(str(ROOT/'Assets/_Project/Art/Environment/M01MountainChunk02E/Faces_C.png'),check_existing=True); image.pack()
        for name in ['Meadow','Rock','Snow']:
            mat=bpy.data.materials.new(name); mat.use_nodes=True; node=mat.node_tree.nodes.new('ShaderNodeTexImage'); node.image=image; mat.node_tree.links.new(node.outputs['Color'],mat.node_tree.nodes.get('Principled BSDF').inputs['Base Color']); m.materials.append(mat)
        uv=m.uv_layers.new(name='FaceAtlas')
        for poly,f in zip(m.polygons,d['faces']): poly.use_smooth=False; poly.material_index=f['label']
        for loop,p in zip(uv.data,d['cornerUV']): loop.uv=(p['x'],p['y'])
        bpy.ops.wm.save_as_mainfile(filepath=str(OUT.with_suffix('.blend')),compress=True)

if __name__=='__main__': main()
