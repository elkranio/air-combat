"""Conservative polish of the accepted flight-readability mesh, Layout_08 only."""
import json, math, struct
from pathlib import Path
from collections import defaultdict, Counter
from refine import smooth, normal, C, N
from refine_b import H
ROOT=Path(__file__).resolve().parents[3]
SRC=ROOT/'Resources/Blender/M01_RIDGE_REWORK02/Layout_08_FlightReadability_mesh.json'
OUT=SRC.with_name('Layout_08_FlightPolish_mesh.json')
RIBS=[(12.7,14.4,3.8,1.9,13,.65),(17.1,14.1,3.1,1.7,-9,.45),
      (25.7,14.2,3.4,1.8,15,.7),(29.2,14.6,2.9,1.6,-7,-.4)]
def derive(src):
    orig=src['vertices'];faces=src['faces'];assert src['version']==1 and len(orig)>2*N and len(faces)>3860
    v=[p.copy() for p in orig];fs=[f.copy() for f in faces];uv=[p.copy() for p in src['cornerUV']];locked=set(src['rim']);adj=defaultdict(list)
    for i,f in enumerate(faces):
        ids=[f[k] for k in 'abc'];ys=[orig[k]['y'] for k in ids]
        if min(ys)<=H<=max(ys):locked.update(ids)
        for a,b in zip(ids,ids[1:]+ids[:1]):adj[tuple(sorted((a,b)))].append(i)
    support=detail=0
    for r in range(6,33):
        row=orig[r*C:(r+1)*C];k=max(range(C),key=lambda j:row[j]['y']);peak=row[k]['y'];env=smooth((r-5)/4)*smooth((33-r)/4)
        for j in range(1,22):
            i=r*C+j;y=orig[i]['y'];dist=abs(j-k)
            if i in locked or y<=H+10 or j==k:continue
            z=y
            if peak>150 and y>112 and dist<=3:
                target=peak-18-24*(dist-1);cap={1:26,2:16,3:8}[dist]
                z+=min(cap,max(0,target-y))*env*smooth((y-112)/15)
                support+=z>y+1e-8
            if j>=13 and y<peak-22 and y>H+17:
                delta=sum(a*max(0,1-abs(r-rc)/rl-abs(j-(jc+s*(r-rc)))/jl) for rc,jc,rl,jl,a,s in RIBS)
                dz=delta*env*smooth((y-H-17)/12)*smooth((peak-22-y)/12)
                z=max(H+10,min(peak-10,z+dz));detail+=abs(dz)>1e-8
            v[i]['y']=z
    # Correct only narrow atlas-color slivers below the steep belt. Geometry and rim stay fixed.
    # Use source adjacency (no cascaded painting); never paint snow or extend green to cruise height.
    recolored=0
    for i,f in enumerate(faces):
        label=f['label'];ids=[f[k] for k in 'abc'];originals=[k for k in ids if k<N]
        if label not in (0,1) or not originals or any(k//C<6 or k//C>=33 for k in originals) or any(N<=k<2*N for k in ids):continue
        ps=[orig[k] for k in ids];ys=[p['y'] for p in ps]
        if max(ys)>=65 or min(ys)<12:continue
        n=normal(*ps);area=math.sqrt(sum(t*t for t in n))
        if n[1]<=0 or area<=0:continue
        longest=max(sum((a[k]-b[k])**2 for k in 'xyz') for a,b in zip(ps,ps[1:]+ps[:1]));aspect=longest/area
        neighbors=[q for a,b in zip(ids,ids[1:]+ids[:1]) for q in adj[tuple(sorted((a,b)))] if q!=i]
        other=sum(faces[q]['label']==1-label for q in neighbors)
        if any(faces[q]['label']==2 for q in neighbors):continue
        if not ((label==0 and min(ys)>40 and aspect>8 and other>=1) or (other>=2 and (aspect>5 or area<20))):continue
        new=1-label;fs[i]['label']=new;dx=(new%2-label%2)*.5;dy=-(new//2-label//2)*.5
        for q in uv[3*i:3*i+3]:q['x']+=dx;q['y']+=dy
        recolored+=1
    f32=lambda x:struct.unpack('f',struct.pack('f',x))[0];fp=[{k:f32(p[k]) for k in 'xyz'} for p in v];edges=Counter();minarea=math.inf
    assert len(set(tuple(round(p[k]/.001) for k in 'xyz') for p in fp))==len(v),'weld duplicates'
    for i,(p,q) in enumerate(zip(orig,v)):
        assert p['x']==q['x'] and p['z']==q['z'] and math.isfinite(q['y'])
        if i>=N or i in locked or i//C<=5 or i//C>=33 or p['y']<=H+10:assert p==q,('pinned point',i)
        assert (p['y']>H)==(q['y']>H)
    for i,f in enumerate(faces):
        ids=[f[k] for k in 'abc'];a=normal(*(orig[k] for k in ids));b=normal(*(fp[k] for k in ids));area=math.sqrt(sum(t*t for t in b));minarea=min(minarea,area)
        assert area>1e-5 and (abs(a[1])<1e-8 or a[1]*b[1]>0),('collapsed or folded face',i)
        for x,y in zip(ids,ids[1:]+ids[:1]):edges[x,y]+=1
    assert all(n==1 and edges[b,a]==1 for (a,b),n in edges.items())
    assert max(p['y'] for p in v)==max(p['y'] for p in orig)
    changed=sum(a!=b for a,b in zip(orig,v));assert changed>0
    print(f'REWORK02C: {changed} moved vertices; {support} crest supports; {detail} relief points; {recolored} atlas slivers; {len(faces)} faces; min double area {minarea:.8g}; exact original Y78.001 crossing faces')
    return {**src,'vertices':v,'faces':fs,'cornerUV':uv}
def main():
    d=derive(json.loads(SRC.read_text(encoding='utf-8')));OUT.write_text(json.dumps(d,separators=(',',':'))+'\n',encoding='utf-8')
if __name__=='__main__':main()
