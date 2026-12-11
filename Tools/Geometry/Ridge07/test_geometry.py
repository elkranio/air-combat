from pathlib import Path
import numpy as np,trimesh
from collections import defaultdict
import sys
root=Path(__file__).resolve().parents[3]
lines=(root/'Assets/_Project/Editor/Ridge05CGeometry.txt').read_text().splitlines()
name,nv,nf,ntop=lines[0].split();nv,nf,ntop=map(int,(nv,nf,ntop))
assert (name,nv,nf,ntop)==('RIDGE05',348,692,640)
p=np.array([list(map(float,x.split())) for x in lines[1:1+nv]],dtype=np.float32)
f=np.array([list(map(int,x.split())) for x in lines[1+nv:]])[:,:3]
toe=set(np.where(p[:,1]==-9)[0]);bottom=p[:,1]==-70
seg={tuple(sorted((int(a),int(b)))) for face in f[:ntop] for a,b in zip(face,np.roll(face,-1)) if a in toe and b in toe}
assert len(seg)==len(toe), (len(seg),len(toe))

def section(q,y):
    graph=defaultdict(list)
    for tri in f:
        h=[]
        for a,b in zip(q[tri],q[np.roll(tri,-1)]):
            if (a[1]>y)==(b[1]>y):continue
            if a[1]>b[1]:a,b=b,a
            v=a+(b-a)*((y-a[1])/(b[1]-a[1]));h.append(tuple(np.rint(v[[0,2]]*1000).astype(int)))
        assert len(h) in (0,2)
        if len(h)==2 and h[0]!=h[1]:graph[h[0]].append(h[1]);graph[h[1]].append(h[0])
    assert len(graph)>2 and all(len(v)==2 for v in graph.values())
    seen=set(); main=False
    for start in graph:
        if start in seen:continue
        seen.add(start); component=[start];todo=[start]
        while todo:
            for v in graph[todo.pop()]:
                if v not in seen:seen.add(v);component.append(v);todo.append(v)
        if min(u[0] for u in component)>-180370 or max(u[0] for u in component)<180000:continue
        wide=True
        cuts=sorted({-180000,180000}|{u[0] for u in component if -180000<u[0]<180000})
        samples=[x+.01 for x in range(-180000,180001,2000)]
        for l,r in zip(cuts,cuts[1:]):
            eps=min(.01,(r-l)*.25);samples.extend([l+eps,(l+r)*.5,r-eps])
        for x in samples:
            hits=sorted(u[1]+(v[1]-u[1])*(x-u[0])/(v[0]-u[0]) for u in component for v in graph[u] if u[0]<=x<v[0])
            if len(hits)%2 or max((b-a for a,b in zip(hits[::2],hits[1::2])),default=0)<=7000:wide=False;break
        main|=wide
    assert main
    return len(graph)

from generate import geometry
_,_,_,delta,protected=geometry()
scale=1.45;rng=np.random.default_rng(42);minimum=1e9;maximum=0;minarea=1e9;minseg=999
# Representative smooth relief and flat extrema; not a claim about the actual M01 tile.
for i in range(64):
    if i<2:
        ground=lambda x,z:np.full_like(x,[-12.,36.][i],dtype=float)
    else:
        phase1,phase2,phase3=rng.uniform(-np.pi,np.pi,3)
        ground=lambda x,z:np.clip(12+12*np.sin(x/110+phase1)+8*np.cos(z/75+phase2)+4*np.sin((x+z)/36+phase3),-12,36)
    q=p.copy();w=np.clip((65-q[~bottom,1])/35,0,1);q[~bottom,1]+=12+w*(ground(q[~bottom,0],q[~bottom,2])-12);
    for u,v in seg:
        a,b=q[[u,v]];tt=np.linspace(0,1,int(np.ceil(np.linalg.norm((a-b)[[0,2]])/5))+1);h=ground(a[0]+(b[0]-a[0])*tt,a[2]+(b[2]-a[2])*tt).min()-3
        q[[u,v],1]=np.minimum(q[[u,v],1],h)
    assert q[list(toe),1].min()>-69
    before=q.copy();h=ground(q[:,0],q[:,2]); q[:,1]+= (scale-1)*np.maximum(0,q[:,1]-h)
    assert np.array_equal(q[:,[0,2]],before[:,[0,2]]) and np.array_equal(q[list(toe)],before[list(toe)]) and np.array_equal(q[bottom],before[bottom])
    control=q.copy();section(control,np.float32(78.001))
    h=ground(q[:,0],q[:,2]);d=np.maximum(delta,-np.maximum(0,q[:,1]-h-2));q[:,1]+=d
    assert np.array_equal(q[f[protected]],control[f[protected]])
    assert np.array_equal(q[:,[0,2]],control[:,[0,2]])
    assert np.array_equal(q[list(toe)],control[list(toe)]) and np.array_equal(q[bottom],control[bottom])
    mesh=trimesh.Trimesh(vertices=q,faces=f,process=False)
    assert mesh.is_watertight and mesh.is_winding_consistent and mesh.volume>0 and mesh.euler_number==2 and len(mesh.split())==1
    assert (mesh.face_normals[:ntop,1]>0).all()
    minarea=min(minarea,mesh.area_faces.min());minseg=min(minseg,section(q,np.float32(78.001)))
    # Match the author's per-X section sample.
    e=q[f[:ntop]];a=e.reshape(-1,3);b=np.roll(e,-1,axis=1).reshape(-1,3)
    crests=[]
    for x in np.arange(-180.37,180,2):
        m=(a[:,0]>x)!=(b[:,0]>x);aa,bb=a[m],b[m];crests.append(np.max(aa[:,1]+(bb[:,1]-aa[:,1])*(x-aa[:,0])/(bb[:,0]-aa[:,0])))
    minimum=min(minimum,min(crests));maximum=max(maximum,max(crests))
    assert min(crests)>90
print('64 simulated RIDGE07 fits passed: min crest',minimum,'max crest',maximum,'min face area',minarea,'minimum section edges',minseg)
