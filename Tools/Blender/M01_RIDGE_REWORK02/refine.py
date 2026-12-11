"""Layout_08 rough angular ridge. Only this chunk changes; Layout_09B/A5 are pinned.
Run from repo root: python Tools/Blender/M01_RIDGE_REWORK02/refine.py
Optional Blender source: blender -b --python Tools/Blender/M01_RIDGE_REWORK02/refine.py -- --blend
"""
import json, math, sys
from collections import Counter
from pathlib import Path
ROOT=Path(__file__).resolve().parents[3]
SRC=ROOT/'Resources/Blender/M01_RIDGE_LAYOUT_CORRECT02/Layout_08_mesh.json'
OUT=ROOT/'Resources/Blender/M01_RIDGE_REWORK02/Layout_08_BrokenCrest_mesh.json'
C,N=23,966
# Longitudinal stations: row, inward footprint delta, crest lift, crest column, blend.
# Larger southern node, compressed saddle, smaller northern node; not a repeat of 09B.
STATIONS=[(5,0,0,10,0),(7,4,8,10,.45),(10,20,20,10.5,.9),
 (13,47,45,11,1),(15,64,55,11,1),(17,39,27,11.3,1),
 (20,-10,0,11,.95),(22,-14,-4,10.5,1),(24,3,13,10,1),
 (27,38,33,11,1),(29,27,20,11.5,.9),(31,8,8,11,.55),(33,0,0,11,0)]
WEST=[(0,1),(.09,.77),(.23,.58),(.45,.37),(.66,.19),(.83,.08),(1,0)]
EAST=[(0,1),(.09,.72),(.24,.52),(.42,.34),(.61,.17),(.8,.07),(1,0)]
RIBS=[(10.5,14.4,4,2,14,.62),(14,15.8,4.4,2.4,22,.86),
 (18,14.7,3.3,1.8,-11,.5),(25.7,14.5,4,2,18,.75),
 (28,16.3,3,1.7,12,-.45),(13,8,3,1.3,9,-.4),(27,8.5,3.2,1.3,8,-.4)]
def interp(knots,t):
    if t<=knots[0][0]: return knots[0][1]
    for (a,v),(b,w) in zip(knots,knots[1:]):
        if t<=b: return v+(w-v)*(t-a)/(b-a)
    return knots[-1][1]
def smooth(t):
    t=max(0,min(1,t));return t*t*(3-2*t)
def normal(a,b,c):
    u=[b[k]-a[k] for k in 'xyz'];w=[c[k]-a[k] for k in 'xyz']
    return (u[1]*w[2]-u[2]*w[1],u[2]*w[0]-u[0]*w[2],u[0]*w[1]-u[1]*w[0])
def width(v,r):
    row=v[r*C:(r+1)*C]; pts=[]
    for a,b in zip(row,row[1:]):
        if (a['y']>78)==(b['y']>78): continue
        t=(78-a['y'])/(b['y']-a['y']);pts.append(tuple(a[k]+t*(b[k]-a[k]) for k in 'xz'))
    return math.dist(pts[0],pts[-1]) if len(pts)>=2 else 0

def derive(src):
    assert src['version']==1 and len(src['vertices'])==2*N and len(src['faces'])==3860
    old=src['vertices']; d={**src,'vertices':[p.copy() for p in old],'faces':[f.copy() for f in src['faces']], 'cornerUV':[p.copy() for p in src['cornerUV']]}; v=d['vertices']; locked=set()
    for f in src['faces'][:1804]:
        ids=[f[k] for k in 'abc'];ys=[old[i]['y'] for i in ids]
        if max(i%C for i in ids)<=10 and min(ys)<=78<=max(ys):locked.update(ids)
    centers={}
    for r in range(6,33):
        row=old[r*C:(r+1)*C];w,lift,k,blend=[interp([(s[0],s[j]) for s in STATIONS],r) for j in range(1,5)];centers[r]=k
        vx=row[-1]['x']-row[0]['x'];vz=row[-1]['z']-row[0]['z'];L=math.hypot(vx,vz);vx/=L;vz/=L
        crest=max(p['y'] for p in row)+lift
        for j,p in enumerate(row):
            i=r*C+j
            if i in locked or j==0:continue
            q=v[i];shift=w*max(0,(j-10)/12)
            # Keep each original lower XZ offset, not a forced top/bottom projection.
            for pt in (q,v[i+N]):pt['x']+=vx*shift;pt['z']+=vz*shift
            if j==22:q['y']=p['y']-8*smooth(abs(w)/18);continue
            floor=row[0]['y'] if j<k else row[-1]['y'];u=(k-j)/k if j<k else (j-k)/(22-k)
            target=floor+(crest-floor)*interp(WEST if j<k else EAST,u)
            weight=blend*(smooth((p['y']-80)/32) if j<=10 else 1);y=p['y']+(target-p['y'])*weight
            for rc,jc,rl,jl,h,slant in RIBS:
                t=max(0,1-abs(r-rc)/rl-abs(j-(jc+slant*(r-rc)))/jl)
                if j>10 or p['y']>105:y+=h*t*blend*min(1,max(0,(abs(j-k)-.5)/1.2))
            if 10<=j<=12 and p['y']>90:y=max(y,95)
            q['y']=min(y,205)
    for i,f in enumerate(d['faces'][:1804]):
        ids=[f[k] for k in 'abc'];row=sum(k//C for k in ids)/3;col=sum(k%C for k in ids)/3;r=round(row)
        if not (6<=row<=32 and r in centers and f['label'] in (1,2)):continue
        ps=[v[k] for k in ids];y=sum(p['y'] for p in ps)/3;n=normal(*ps);ny=n[1]/math.sqrt(sum(t*t for t in n));peak=max(p['y'] for p in v[r*C:(r+1)*C]);cap=22+4*math.sin(row*.65)
        new=2 if y>=max(138,peak-cap) and abs(col-centers[r])<1.6 and ny>.16 else 1
        prev=f['label'];f['label']=new
        dx=(new%2-prev%2)*.5;dy=-(new//2-prev//2)*.5
        for uv in d['cornerUV'][3*i:3*i+3]:uv['x']+=dx;uv['y']+=dy
    validate(src,d,locked)
    return d

def validate(src,d,locked):
    old=src['vertices'];v=d['vertices'];edges=Counter()
    assert d['rim']==src['rim'] and len(v)==len(old) and len(d['faces'])==len(src['faces'])
    for i,p in enumerate(v):
        r=(i%N)//C;j=i%C
        assert all(math.isfinite(p[k]) for k in 'xyz')
        if r<=5 or r>=33 or i in locked:assert p==old[i],('guard',i)
        if j<=10:assert p['x']==old[i]['x'] and p['z']==old[i]['z']
    for i in range(N):
        assert v[i]['y']>v[i+N]['y']
        for k in 'xz':assert abs((v[i][k]-v[i+N][k])-(old[i][k]-old[i+N][k]))<1e-8
    for i,(f,g) in enumerate(zip(src['faces'],d['faces'])):
        assert all(f[k]==g[k] for k in ('a','b','c','slot','parent'))
        ids=[f[k] for k in 'abc'];n=normal(*(v[k] for k in ids));assert sum(t*t for t in n)>1e-8
        for a,b in zip(ids,ids[1:]+ids[:1]):edges[a,b]+=1
        if i<1804:assert n[1]>1e-4,('folded top',i)
        elif i<3608:assert n[1]<-1e-4,('folded bottom',i)
        if f['label']!=g['label']:assert i<1804 and {f['label'],g['label']}=={1,2}
        dx=(g['label']%2-f['label']%2)*.5;dy=-(g['label']//2-f['label']//2)*.5
        for j in range(3*i,3*i+3):assert abs(d['cornerUV'][j]['x']-src['cornerUV'][j]['x']-dx)<1e-7 and abs(d['cornerUV'][j]['y']-src['cornerUV'][j]['y']-dy)<1e-7
        ys=[old[k]['y'] for k in ids]
        if i<1804 and max(k%C for k in ids)<=10 and min(ys)<=78<=max(ys):assert all(v[k]==old[k] for k in ids)
    assert all(n==1 and edges[b,a]==1 for (a,b),n in edges.items())

def main():
    src=json.loads(SRC.read_text(encoding='utf-8'));d=derive(src);OUT.parent.mkdir(parents=True,exist_ok=True)
    OUT.write_text(json.dumps(d,separators=(',',':'))+'\n',encoding='utf-8')
    print('RIDGE_REWORK02:',sum(a!=b for a,b in zip(src['vertices'],d['vertices'])),'changed vertices; crest',max(p['y'] for p in d['vertices']))
    for r in (10,15,20,22,27,29):print('row',r,'Y78 width',round(width(src['vertices'],r),1),'->',round(width(d['vertices'],r),1))
    if '--blend' in sys.argv:
        import bpy
        bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
        m=bpy.data.meshes.new('Layout_08_BrokenCrest');m.from_pydata([(p['x'],-p['z'],p['y']) for p in d['vertices']],[],[tuple(f[k] for k in 'abc') for f in d['faces']]);m.update()
        ob=bpy.data.objects.new(m.name,m);bpy.context.collection.objects.link(ob);bpy.context.view_layer.objects.active=ob;ob.select_set(True)
        image=bpy.data.images.load(str(ROOT/'Assets/_Project/Art/Environment/M01MountainChunk02E/Faces_C.png'),check_existing=True);image.pack()
        for name in ['Meadow','Rock','Snow']:
            mat=bpy.data.materials.new(name);mat.use_nodes=True;node=mat.node_tree.nodes.new('ShaderNodeTexImage');node.image=image;mat.node_tree.links.new(node.outputs['Color'],mat.node_tree.nodes.get('Principled BSDF').inputs['Base Color']);m.materials.append(mat)
        uv=m.uv_layers.new(name='FaceAtlas')
        for poly,f in zip(m.polygons,d['faces']):poly.use_smooth=False;poly.material_index=f['label']
        for loop,p in zip(uv.data,d['cornerUV']):loop.uv=(p['x'],p['y'])
        bpy.ops.wm.save_as_mainfile(filepath=str(OUT.with_suffix('.blend')),compress=True)
if __name__=='__main__':main()
