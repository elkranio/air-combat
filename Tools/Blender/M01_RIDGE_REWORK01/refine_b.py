"""Sharpen the installed RockySpur, preserving every Y78 crossing face.
Run from repo root: python Tools/Blender/M01_RIDGE_REWORK01/refine_b.py
Optional Blender source: blender -b --python .../refine_b.py -- --blend
"""
import json, math, sys
from collections import Counter
from pathlib import Path
import refine as first

ROOT=first.ROOT
SRC=first.OUT
OUT=SRC.with_name('Layout_09_RazorRidge_mesh.json')
C,N=23,966
# A single continuous crest, with unequal rocky nodes; not a mirrored profile.
# row, crest column, height correction, sculpt strength
GUIDES=[(2,12,0,0),(5,12,7,.65),(8,11.7,10,1),(11,11.1,5,1),
 (14,11,0,1),(17,11.8,-7,1),(20,12,-5,1),(22,11,-2,1),
 (25,11,6,1),(29,12,0,1),(32,11.7,-8,1),(35,11,8,1),
 (37,10.5,6,.82),(39,10,0,0)]
WEST=[(0,1),(.12,.79),(.28,.61),(.45,.43),(.65,.24),(.83,.10),(1,0)]
EAST=[(0,1),(.11,.72),(.26,.53),(.43,.39),(.62,.19),(.80,.10),(1,0)]
# Local angled ribs on the flank, separated by short cuts. Never add a parallel crest.
RIBS=[(9.8,14.4,3.8,1.9,10,.63),(14.6,15.2,3.8,2.1,13,.8),
 (18.3,14.2,2.4,1.6,-9,.45),(25.8,13.8,3.3,1.7,11,.67),
 (29.8,15.8,4.0,2.2,14,.82),(33.5,14.5,2.7,1.6,-8,.42),
 (13,8.5,3.4,1.2,7,-.45),(30.5,9,3.1,1.4,9,-.35)]

def section_edges(row):
    xs=[]
    for j,(a,b) in enumerate(zip(row,row[1:])):
        if (a['y']>78)!=(b['y']>78): xs.append(j+(78-a['y'])/(b['y']-a['y']))
    return (xs[0],xs[-1]) if len(xs)>=2 else None

def derive(src):
    old=src['vertices']; assert len(old)==1932 and len(src['faces'])==3860
    d={**src,'vertices':[p.copy() for p in old],'faces':[f.copy() for f in src['faces']], 'cornerUV':[p.copy() for p in src['cornerUV']]}; v=d['vertices']
    locked=set()
    for f in src['faces']:
        ids=[f[k] for k in 'abc']; ys=[old[i]['y'] for i in ids]
        if min(ys)<=78<=max(ys): locked.update(ids)
    centers={}; peaks={}
    for r in range(3,39):
        row=old[r*C:(r+1)*C]; edges=section_edges(row)
        if edges is None: continue
        l,h=edges
        k,delta,blend=[first.interp([(g[0],g[j]) for g in GUIDES],r) for j in (1,2,3)]
        k=max(l+.8,min(h-.8,k)); centers[r]=k
        crest=min(212,max(p['y'] for p in row)+delta)
        for j,p in enumerate(row):
            i=r*C+j
            if i in locked or p['y']<=78: continue
            u=(k-j)/(k-l) if j<k else (j-k)/(h-k)
            target=78+(crest-78)*first.interp(WEST if j<k else EAST,max(0,min(1,u)))
            for rc,jc,rl,jl,a,sl in RIBS:
                w=max(0,1-abs(r-rc)/rl-abs(j-(jc+sl*(r-rc)))/jl)
                target+=a*w*min(1,max(0,(abs(j-k)-.6)/1.4))
            # Keep the existing uneven footprint and only reshape the visible crown.
            v[i]['y']=max(78.02,min(212,p['y']+(target-p['y'])*blend*.93))
        peaks[r]=max(p['y'] for p in v[r*C:(r+1)*C])
    snow_changes=0
    for i,f in enumerate(d['faces'][:1804]):
        ids=[f[k] for k in 'abc']; row=sum(k//C for k in ids)/3; col=sum(k%C for k in ids)/3
        r=round(row)
        if not (4<=row<=37.5 and r in centers and f['label'] in (1,2)): continue
        ps=[v[k] for k in ids]; y=sum(p['y'] for p in ps)/3
        a,b,c=ps; u=[b[k]-a[k] for k in 'xyz']; w=[c[k]-a[k] for k in 'xyz']; n=[u[1]*w[2]-u[2]*w[1],u[2]*w[0]-u[0]*w[2],u[0]*w[1]-u[1]*w[0]]; ny=n[1]/math.sqrt(sum(t*t for t in n))
        # Narrow, asymmetric snow along actual high rock crest, not old round cap.
        cap=24+4*math.sin(row*.57)+3*math.sin(row*.91+1)
        new=2 if y>=max(137,peaks[r]-cap) and abs(col-centers[r])<1.65 and ny>.18 else 1
        old_label=f['label']
        if new==old_label: continue
        f['label']=new; snow_changes+=1
        dx=(new%2-old_label%2)*.5; dy=-(new//2-old_label//2)*.5
        for uv in d['cornerUV'][3*i:3*i+3]: uv['x']+=dx; uv['y']+=dy
    validate(src,d,locked)
    print('RIDGE_REWORK01B: changed positions',sum(a!=b for a,b in zip(old,v)),'snow/rock faces',snow_changes,'crest',max(p['y'] for p in v))
    return d

def validate(src,d,locked):
    old=src['vertices']; v=d['vertices']; counts=Counter()
    assert d['rim']==src['rim'] and len(v)==len(old) and len(d['faces'])==len(src['faces'])
    for i,(p,q) in enumerate(zip(old,v)):
        assert p['x']==q['x'] and p['z']==q['z'] and math.isfinite(q['y'])
        assert (p['y']>78)==(q['y']>78)
        if i in locked or i>=N or p['y']<=78 or i//C<=2 or i//C>=39: assert p==q,('protected vertex',i)
    for i,(f,g) in enumerate(zip(src['faces'],d['faces'])):
        assert all(f[k]==g[k] for k in ('a','b','c','slot','parent'))
        ids=[f[k] for k in 'abc']; a,b,c=(v[j] for j in ids)
        for j,k in zip(ids,ids[1:]+ids[:1]): counts[j,k]+=1
        u=[b[k]-a[k] for k in 'xyz']; w=[c[k]-a[k] for k in 'xyz']; n=[u[1]*w[2]-u[2]*w[1],u[2]*w[0]-u[0]*w[2],u[0]*w[1]-u[1]*w[0]]
        assert sum(t*t for t in n)>1e-8
        if i<1804: assert n[1]>1e-4
        elif i<3608: assert n[1]<-1e-4
        if f['label']!=g['label']: assert i<1804 and {f['label'],g['label']}=={1,2}
        dx=(g['label']%2-f['label']%2)*.5; dy=-(g['label']//2-f['label']//2)*.5
        for j in range(3*i,3*i+3):
            assert abs(d['cornerUV'][j]['x']-src['cornerUV'][j]['x']-dx)<1e-7
            assert abs(d['cornerUV'][j]['y']-src['cornerUV'][j]['y']-dy)<1e-7
    assert all(n==1 and counts[b,a]==1 for (a,b),n in counts.items())
    assert all(v[i]['y']>v[i+N]['y'] for i in range(N))

def main():
    src=json.loads(SRC.read_text(encoding='utf-8')); original=json.loads(first.SRC.read_text(encoding='utf-8'))
    first.validate(original,src)
    d=derive(src); OUT.write_text(json.dumps(d,separators=(',',':'))+'\n',encoding='utf-8')
    if '--blend' in sys.argv:
        # Reuse the same Blender export implementation without touching A.
        import bpy
        bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
        m=bpy.data.meshes.new('Layout_09_RazorRidge'); m.from_pydata([(p['x'],-p['z'],p['y']) for p in d['vertices']],[],[tuple(f[k] for k in 'abc') for f in d['faces']]); m.update()
        ob=bpy.data.objects.new(m.name,m); bpy.context.collection.objects.link(ob); bpy.context.view_layer.objects.active=ob; ob.select_set(True)
        image=bpy.data.images.load(str(ROOT/'Assets/_Project/Art/Environment/M01MountainChunk02E/Faces_C.png'),check_existing=True); image.pack()
        for name in ['Meadow','Rock','Snow']:
            mat=bpy.data.materials.new(name); mat.use_nodes=True; node=mat.node_tree.nodes.new('ShaderNodeTexImage'); node.image=image; mat.node_tree.links.new(node.outputs['Color'],mat.node_tree.nodes.get('Principled BSDF').inputs['Base Color']); m.materials.append(mat)
        uv=m.uv_layers.new(name='FaceAtlas')
        for poly,f in zip(m.polygons,d['faces']): poly.use_smooth=False; poly.material_index=f['label']
        for loop,p in zip(uv.data,d['cornerUV']): loop.uv=(p['x'],p['y'])
        bpy.ops.wm.save_as_mainfile(filepath=str(OUT.with_suffix('.blend')),compress=True)

if __name__=='__main__': main()
