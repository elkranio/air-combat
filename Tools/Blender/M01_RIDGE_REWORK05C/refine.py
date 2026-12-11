"""Layout_04 rough angular ridge, from the original CORRECT02 mesh.
Macroform first: asymmetric inward expansions, one broken crest, directional ribs.
The original exterior flight section and end attachments are pinned; inner Y78 changes.
Run from the repo root. Optional --blend when invoked in Blender, for editable review.
"""
import json, math, struct, sys
from collections import Counter
from pathlib import Path
ROOT = Path(__file__).resolve().parents[3]
SRC = ROOT / 'Resources/Blender/M01_RIDGE_LAYOUT_CORRECT02/Layout_04_mesh.json'
OUT = ROOT / 'Resources/Blender/M01_RIDGE_REWORK05C/Layout_04_AngularRidge_mesh.json'
C, ROWS, N, TOP = 23, 32, 736, 1364
f32 = lambda x: struct.unpack('f', struct.pack('f', x))[0]
H = f32(f32(78.) + f32(.001))
# row, inward footprint delta, crest lift, crest column, shape blend
STATIONS = [(5,0,0,11,0),(7,10,14,10.6,.65),(9,39,35,11,1),
 (11,82,57,12.1,1),(13,95,47,12.4,1),(15,63,22,11.8,1),
 (17,16,2,10.7,1),(18,-9,-8,10.3,1),(19,-13,-10,10.6,1),
 (20,5,4,11.2,1),(22,49,32,12.1,1),(23,58,27,11.6,1),
 (24,31,16,11,.85),(26,0,0,11,0)]
# Exterior is measured from the real Y78 crossing, not from a guessed foot.
WEST = [(0,1),(.09,.79),(.23,.59),(.45,.36),(.66,.19),(.83,.08),(1,0)]
EAST = [(0,1),(.09,.76),(.24,.57),(.42,.37),(.61,.19),(.8,.075),(1,0)]
# row, column, row half length, column half width, lift, slant
RIBS = [(11.5,15,4,2.4,24,.9),(13.2,17.1,3.8,2,21,.75),
 (16,15,2.8,1.8,-13,.45),(21.5,14.4,3.3,2,18,-.65),
 (23,16.3,2.7,1.8,15,.55),(11.3,8.4,3,1.4,10,-.5)]

def smooth(x):
    x=max(0.,min(1.,x)); return x*x*(3-2*x)

def interp(knots,t):
    if t<=knots[0][0]:return knots[0][1]
    for (a,v),(b,w) in zip(knots,knots[1:]):
        if t<=b:return v+(w-v)*(t-a)/(b-a)
    return knots[-1][1]

def normal(a,b,c):
    u=[b[k]-a[k] for k in 'xyz'];w=[c[k]-a[k] for k in 'xyz']
    return (u[1]*w[2]-u[2]*w[1],u[2]*w[0]-u[0]*w[2],u[0]*w[1]-u[1]*w[0])

def crossings(row):
    hits=[]
    for j,(a,b) in enumerate(zip(row,row[1:])):
        if (a['y']>H)==(b['y']>H):continue
        t=(H-a['y'])/(b['y']-a['y'])
        hits.append((a['x']+(b['x']-a['x'])*t,a['z']+(b['z']-a['z'])*t,j+t))
    return hits

def segment(points,face):
    p=[points[face[k]] for k in 'abc'];hits=[]
    for a,b in zip(p,p[1:]+p[:1]):
        if (a['y']>H)==(b['y']>H):continue
        t=(H-a['y'])/(b['y']-a['y']);hits.append((a['x']+(b['x']-a['x'])*t,a['z']+(b['z']-a['z'])*t))
    return hits

def derive(src):
    old=src['vertices'];assert src['version']==1 and len(old)==2*N and len(src['faces'])==2940 and len(src['rim'])==106
    assert all(max(f[k] for k in 'abc')<N for f in src['faces'][:TOP])
    d={**src,'vertices':[p.copy() for p in old],'faces':[f.copy() for f in src['faces']], 'cornerUV':[p.copy() for p in src['cornerUV']]}; v=d['vertices'];locked=set()
    for f in src['faces'][:TOP]:
        ids=[f[k] for k in 'abc'];ys=[old[i]['y'] for i in ids]
        if max(i%C for i in ids)<=10 and min(ys)<=H<=max(ys):locked.update(ids)
    centers={}
    for r in range(6,26):
        row=old[r*C:(r+1)*C];w,lift,k,blend=[interp([(s[0],s[j]) for s in STATIONS],r) for j in range(1,5)];centers[r]=k
        vx=row[-1]['x']-row[0]['x'];vz=row[-1]['z']-row[0]['z'];length=math.hypot(vx,vz);vx/=length;vz/=length
        crest=min(202.,max(p['y'] for p in row)+lift);left=crossings(row);assert len(left)==2
        l=left[0][2]
        for j,p in enumerate(row):
            i=r*C+j
            if i in locked or j==0:continue
            q=v[i];shift=w*max(0.,(j-10)/12)
            # Actually broaden the solid's inward base, not only its high vertices.
            # The lower XZ offset remains as authored; the expanded rim is buried deeper.
            for pt in (q,v[i+N]):pt['x']+=vx*shift;pt['z']+=vz*shift
            if j==22:
                delta=12*smooth(abs(w)/18);q['y']=p['y']-delta;v[i+N]['y']-=delta;continue
            u=(k-j)/max(1.,k-l) if j<k else (j-k)/(22-k)
            target=H+(crest-H)*interp(WEST,u) if j<k else row[-1]['y']+(crest-row[-1]['y'])*interp(EAST,u)
            weight=blend*(smooth((p['y']-80)/32) if j<=10 else 1);y=p['y']+(target-p['y'])*weight
            for rc,jc,rl,jl,a,sl in RIBS:
                t=max(0.,1-abs(r-rc)/rl-abs(j-(jc+sl*(r-rc)))/jl)
                if j>10 or p['y']>105:y+=a*t*blend*min(1.,max(0.,(abs(j-k)-.5)/1.2))
            # Prevent a second Y78 crossing behind the pinned exterior belt.
            if j<=math.ceil(k) and p['y']>H:y=max(y,H+min(8.,(p['y']-H)*.5))
            q['y']=min(y,205.)
    # Rough material read only; defer final snow/teeth/seams/feet to the common pass.
    for i,f in enumerate(d['faces'][:TOP]):
        ids=[f[k] for k in 'abc'];row=sum(k//C for k in ids)/3;col=sum(k%C for k in ids)/3;r=round(row)
        if not (6<=row<=25 and r in centers):continue
        ps=[v[k] for k in ids];y=sum(p['y'] for p in ps)/3
        if f['label']==0 and y<95:continue
        n=normal(*ps);ny=n[1]/math.sqrt(sum(t*t for t in n));peak=max(p['y'] for p in v[r*C:(r+1)*C]);cap=22+4*math.sin(row*.65)
        new=2 if y>=max(138,peak-cap) and abs(col-centers[r])<1.6 and ny>.16 else 1
        prev=f['label'];f['label']=new;dx=(new%2-prev%2)*.5;dy=-(new//2-prev//2)*.5
        for uv in d['cornerUV'][3*i:3*i+3]:uv['x']+=dx;uv['y']+=dy
    validate(src,d,locked)
    return d

def validate(src,d,locked):
    old=src['vertices'];v=d['vertices'];edges=Counter();fp=[{k:f32(p[k]) for k in 'xyz'} for p in v];op=[{k:f32(p[k]) for k in 'xyz'} for p in old]
    assert d['rim']==src['rim'] and len(v)==len(old) and len(d['faces'])==len(src['faces'])
    assert len(set(tuple(round(p[k]/.001) for k in 'xyz') for p in fp))==len(fp),'duplicate weld'
    for i,p in enumerate(v):
        r=(i%N)//C;j=i%C
        assert all(math.isfinite(p[k]) for k in 'xyz')
        if r<=5 or r>=26 or i in locked or (i>=N and i-N in locked):assert p==old[i],('guard',i)
        if j<=10:assert p['x']==old[i]['x'] and p['z']==old[i]['z']
    for i in range(N):
        assert v[i]['y']>v[i+N]['y']
        for k in 'xz':assert abs((v[i][k]-v[i+N][k])-(old[i][k]-old[i+N][k]))<1e-8
    for i,(f,g) in enumerate(zip(src['faces'],d['faces'])):
        assert all(f[k]==g[k] for k in ('a','b','c','slot','parent'))
        ids=[f[k] for k in 'abc'];n=normal(*(fp[k] for k in ids));assert sum(t*t for t in n)>1e-8,('collapsed face',i)
        for a,b in zip(ids,ids[1:]+ids[:1]):edges[a,b]+=1
        if i<TOP:assert n[1]>1e-4,('folded top',i)
        elif i<2*TOP:assert n[1]<-1e-4,('folded bottom',i)
        if i<TOP and max(k%C for k in ids)<=10:
            a,b=segment(op,f),segment(fp,g);assert a==b,('exterior section changed',i)
        if f['label']!=g['label']:assert i<TOP and f['label'] in (0,1,2) and g['label'] in (1,2)
        dx=(g['label']%2-f['label']%2)*.5;dy=-(g['label']//2-f['label']//2)*.5
        for j in range(3*i,3*i+3):assert abs(d['cornerUV'][j]['x']-src['cornerUV'][j]['x']-dx)<1e-7 and abs(d['cornerUV'][j]['y']-src['cornerUV'][j]['y']-dy)<1e-7
    assert all(n==1 and edges[b,a]==1 for (a,b),n in edges.items()),'not closed oriented'
    for r in range(6,26):
        a=crossings(op[r*C:(r+1)*C]);b=crossings(fp[r*C:(r+1)*C]);assert len(a)==len(b)==2,('broken section',r)
        assert a[0]==b[0],('exterior row shifted',r)
    print('REWORK05C: closed mesh, float32 winding/welds and original outer section verified; inner section intentionally changes')

def main():
    src=json.loads(SRC.read_text(encoding='utf-8'));d=derive(src);OUT.parent.mkdir(parents=True,exist_ok=True)
    OUT.write_text(json.dumps(d,separators=(',',':'))+'\n',encoding='utf-8')
    print('REWORK05C:',sum(a!=b for a,b in zip(src['vertices'],d['vertices'])),'changed vertices; crest',round(max(p['y'] for p in d['vertices']),2))
    for r in (10,12,13,16,18,19,22,23):
        def width(p):
            a,b=crossings(p[r*C:(r+1)*C]);return math.dist(a[:2],b[:2])
        print('row',r,'Y78 width',round(width(src['vertices']),1),'->',round(width(d['vertices']),1))
    if '--blend' in sys.argv:
        import bpy
        bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
        m=bpy.data.meshes.new('Layout_04_AngularRidge');m.from_pydata([(p['x'],-p['z'],p['y']) for p in d['vertices']],[],[tuple(f[k] for k in 'abc') for f in d['faces']]);m.update()
        ob=bpy.data.objects.new(m.name,m);bpy.context.collection.objects.link(ob);bpy.context.view_layer.objects.active=ob;ob.select_set(True)
        image=bpy.data.images.load(str(ROOT/'Assets/_Project/Art/Environment/M01MountainChunk02E/Faces_C.png'),check_existing=True);image.pack()
        for name in ['Meadow','Rock','Snow']:
            mat=bpy.data.materials.new(name);mat.use_nodes=True;node=mat.node_tree.nodes.new('ShaderNodeTexImage');node.image=image;mat.node_tree.links.new(node.outputs['Color'],mat.node_tree.nodes.get('Principled BSDF').inputs['Base Color']);m.materials.append(mat)
        uv=m.uv_layers.new(name='FaceAtlas')
        for poly,f in zip(m.polygons,d['faces']):poly.use_smooth=False;poly.material_index=f['label']
        for loop,p in zip(uv.data,d['cornerUV']):loop.uv=(p['x'],p['y'])
        bpy.ops.wm.save_as_mainfile(filepath=str(OUT.with_suffix('.blend')),compress=True)

if __name__=='__main__':main()
