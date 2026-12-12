"""Layout_06 art-first trial, from CORRECT02, not a flight-belt sculpt.
Asymmetric peaks, a saddle and slanted rock buttresses. Actual section may move.
Run from repository root with Python 3; optional --blend under Blender.
"""
import json, math, struct, sys
from collections import Counter
from pathlib import Path
ROOT = Path(__file__).resolve().parents[3]
SRC = ROOT / 'Resources/Blender/M01_RIDGE_LAYOUT_CORRECT02/Layout_06_mesh.json'
OUT = ROOT / 'Resources/Blender/M01_RIDGE_REWORK07/Layout_06_ArtFirst_mesh.json'
C, ROWS, N, TOP = 23, 49, 1127, 2112
f32 = lambda x: struct.unpack('f', struct.pack('f', x))[0]
H = f32(f32(78.) + f32(.001))
# row, inward expansion, peak lift, crest column, shape strength, flank profile blend
STATIONS = [(9,0,0,11,0,0),(12,16,24,10.6,.8,.25),(15,34,41,11.6,1,.1),
 (18,26,18,12.4,1,.85),(21,7,-5,10.4,1,.7),(24,-6,16,9.7,1,.15),
 (27,29,45,11.4,1,.05),(30,43,37,12.2,1,.8),(33,20,20,11.5,1,.6),
 (36,9,24,10.5,1,.2),(39,4,13,11.5,.7,.85),(43,0,0,11,0,0)]
# Two continuous artistic profiles from foot to crest; neither is keyed to Y78.
WEST_A = [(0,0),(.18,.045),(.34,.145),(.51,.34),(.67,.66),(.84,.85),(1,1)]
WEST_B = [(0,0),(.18,.10),(.34,.24),(.51,.43),(.67,.60),(.84,.79),(1,1)]
EAST = [(0,0),(.18,.07),(.35,.20),(.52,.38),(.70,.63),(.87,.81),(1,1)]
RIBS = [(13.5,7.2,3.8,2.1,13,-.65),(16.4,8.4,3.5,2.2,-11,.55),
 (19.1,6.6,3.6,2.,12,.7),(24.5,7.5,3.1,1.8,-12,-.7),
 (27.2,7.8,4,2.2,17,.8),(31.3,9,3.4,2,-10,-.65),(35.8,7.1,3.8,2.4,14,.55),
 (16.2,15.2,3.6,2.1,18,.8),(27.8,15.8,4.2,2.5,20,-.6),(33.5,14.6,3.1,2.1,-13,.7)]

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
        t=(H-a['y'])/(b['y']-a['y']);hits.append((a['x']+(b['x']-a['x'])*t,a['z']+(b['z']-a['z'])*t,j+t))
    return hits

def derive(src):
    old=src['vertices'];assert src['version']==1 and len(old)==2*N and len(src['faces'])==4504 and len(src['rim'])==140
    assert all(max(f[k] for k in 'abc')<N for f in src['faces'][:TOP])
    d={**src,'vertices':[p.copy() for p in old],'faces':[f.copy() for f in src['faces']], 'cornerUV':[p.copy() for p in src['cornerUV']]}; v=d['vertices'];centers={}
    for r in range(10,43):
        row=old[r*C:(r+1)*C];w,lift,k,blend,mix=[interp([(s[0],s[j]) for s in STATIONS],r) for j in range(1,6)];centers[r]=k
        vx=row[-1]['x']-row[0]['x'];vz=row[-1]['z']-row[0]['z'];length=math.hypot(vx,vz);vx/=length;vz/=length
        crest=min(199.,max(p['y'] for p in row)+lift)
        for j in range(1,23):
            i=r*C+j;p=row[j];q=v[i];shift=w*max(0.,(j-10)/12)
            for pt in (q,v[i+N]):pt['x']+=vx*shift;pt['z']+=vz*shift
            if j==22:
                delta=10*smooth(abs(w)/16);q['y']-=delta;v[i+N]['y']-=delta;continue
            u=j/k if j<=k else (22-j)/(22-k);base=row[0 if j<=k else 22]['y']
            shape=(1-mix)*interp(WEST_A,u)+mix*interp(WEST_B,u) if j<=k else interp(EAST,u)
            target=base+(crest-base)*shape;y=p['y']+(target-p['y'])*blend
            for rc,jc,rl,jl,a,sl in RIBS:
                t=max(0.,1-abs(r-rc)/rl-abs(j-(jc+sl*(r-rc)))/jl)
                y+=a*t*blend*smooth(abs(j-k)/1.4)
            q['y']=min(202.,y)
    # Art-directed materials; retain atlas UV structure and all source slots.
    # No color boundary based on collision altitude.
    for i,f in enumerate(d['faces'][:TOP]):
        ids=[f[k] for k in 'abc'];row=sum(k//C for k in ids)/3;col=sum(k%C for k in ids)/3;r=round(row)
        if not (10<=row<=42 and r in centers):continue
        ps=[v[k] for k in ids];y=sum(p['y'] for p in ps)/3;n=normal(*ps);ny=n[1]/math.hypot(*n)
        peak=max(p['y'] for p in v[r*C:(r+1)*C]);cap=19+5*math.sin(row*.51)
        if y>=max(140,peak-cap) and abs(col-centers[r])<1.6 and ny>.18:new=2
        elif y<38 or (f['label']==0 and y<62 and ny>.53):new=0
        else:new=1
        prev=f['label'];f['label']=new;dx=(new%2-prev%2)*.5;dy=-(new//2-prev//2)*.5
        for uv in d['cornerUV'][3*i:3*i+3]:uv['x']+=dx;uv['y']+=dy
    validate(src,d)
    return d

def validate(src,d):
    old=src['vertices'];v=d['vertices'];edges=Counter();fp=[{k:f32(p[k]) for k in 'xyz'} for p in v];op=[{k:f32(p[k]) for k in 'xyz'} for p in old]
    assert d['rim']==src['rim'] and len(v)==len(old) and len(d['faces'])==len(src['faces'])
    assert len(set(tuple(round(p[k]/.001) for k in 'xyz') for p in fp))==len(fp),'duplicate weld'
    for i,p in enumerate(v):
        r=(i%N)//C;j=i%C
        assert all(math.isfinite(p[k]) for k in 'xyz')
        if r<=9 or r>=43:assert p==old[i],('attachment/end guard',i)
        if j<=10:assert p['x']==old[i]['x'] and p['z']==old[i]['z']
    for i in range(N):
        assert v[i]['y']>v[i+N]['y']
        for k in 'xz':assert abs((v[i][k]-v[i+N][k])-(old[i][k]-old[i+N][k]))<1e-8
    for i,(f,g) in enumerate(zip(src['faces'],d['faces'])):
        assert all(f[k]==g[k] for k in ('a','b','c','slot','parent'))
        ids=[f[k] for k in 'abc'];n=normal(*(fp[k] for k in ids));assert math.hypot(*n)>2e-5,('collapsed face',i)
        for a,b in zip(ids,ids[1:]+ids[:1]):edges[a,b]+=1
        if i<TOP:assert n[1]>1e-4,('folded top',i)
        elif i<2*TOP:assert n[1]<-1e-4,('folded bottom',i)
        if f['label']!=g['label']:assert i<TOP and f['label'] in (0,1,2) and g['label'] in (0,1,2)
        dx=(g['label']%2-f['label']%2)*.5;dy=-(g['label']//2-f['label']//2)*.5
        for j in range(3*i,3*i+3):assert abs(d['cornerUV'][j]['x']-src['cornerUV'][j]['x']-dx)<1e-7 and abs(d['cornerUV'][j]['y']-src['cornerUV'][j]['y']-dy)<1e-7
    assert all(n==1 and edges[b,a]==1 for (a,b),n in edges.items()),'not closed oriented'
    for r in range(ROWS):
        a=crossings(op[r*C:(r+1)*C]);b=crossings(fp[r*C:(r+1)*C]);assert len(a)==len(b) and len(a) in (0,2),('broken section',r)
        if a:
            # Envelope guard only, not a belt or fixed crossing profile.
            assert -12<=b[0][0]-a[0][0]<=20,('exterior route envelope',r,a,b)
            assert b[1][0]-b[0][0]>20,('narrowed section',r)
    print('REWORK07: float32 winding, closed oriented mesh, frozen ends, and exterior envelope verified')

def main():
    src=json.loads(SRC.read_text(encoding='utf-8'));macro=derive(src);OUT.parent.mkdir(parents=True,exist_ok=True)
    sys.path.insert(0,str(Path(__file__).resolve().parent))
    from facets import derive as refine_facets
    d=refine_facets(macro)
    OUT.write_text(json.dumps(d,separators=(',',':'))+'\n',encoding='utf-8')
    print('REWORK07:',sum(a!=b for a,b in zip(src['vertices'],d['vertices'])),'changed source vertices; crest',round(max(p['y'] for p in d['vertices']),2))
    if '--blend' in sys.argv:
        import bpy
        bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
        m=bpy.data.meshes.new('Layout_06_ArtFirst');m.from_pydata([(p['x'],-p['z'],p['y']) for p in d['vertices']],[],[tuple(f[k] for k in 'abc') for f in d['faces']]);m.update()
        ob=bpy.data.objects.new(m.name,m);bpy.context.collection.objects.link(ob);bpy.context.view_layer.objects.active=ob;ob.select_set(True)
        image=bpy.data.images.load(str(ROOT/'Assets/_Project/Art/Environment/M01MountainChunk02E/Faces_C.png'),check_existing=True);image.pack()
        for name in ['Meadow','Rock','Snow']:
            mat=bpy.data.materials.new(name);mat.use_nodes=True;node=mat.node_tree.nodes.new('ShaderNodeTexImage');node.image=image;mat.node_tree.links.new(node.outputs['Color'],mat.node_tree.nodes.get('Principled BSDF').inputs['Base Color']);m.materials.append(mat)
        uv=m.uv_layers.new(name='FaceAtlas')
        for poly,f in zip(m.polygons,d['faces']):poly.use_smooth=False;poly.material_index=f['label']
        for loop,p in zip(uv.data,d['cornerUV']):loop.uv=(p['x'],p['y'])
        bpy.ops.wm.save_as_mainfile(filepath=str(OUT.with_suffix('.blend')),compress=True)

if __name__=='__main__':main()
