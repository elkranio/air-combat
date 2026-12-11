"""Synthetic regression of the RIDGE11 apron. Unity samples the real saved F meshes."""
from pathlib import Path
import numpy as np
import trimesh
from shapely.geometry import Polygon
from shapely.ops import unary_union
ROOT=Path(__file__).resolve().parents[3]
prior=ROOT/'Tools/Geometry/Ridge10/test_geometry.py'
ns={'__file__':str(prior)}
exec(prior.read_text().split('\nrng=np.random.default_rng(42);')[0],ns)
p,f,ntop,delta,seg=map(ns.get,['p','f','ntop','delta','seg'])
polish,tip,adjust=map(ns.get,['polish','tip','adjust'])
bottom=p[:,1]==-70

def expand(v,faces,slots,top,ground):
    edges={}
    for t in faces[:top]:
        for a,b in zip(t,np.roll(t,-1)):
            if (b,a) in edges:del edges[b,a]
            else:edges[a,b]=1
    next_={a:b for a,b in edges};ring=[next(iter(next_))]
    while next_[ring[-1]]!=ring[0]:ring.append(next_[ring[-1]])
    assert len(ring)==len(edges)==18
    q=v.copy();inner=q[ring].copy();outer=inner.copy();outer[:,0]*=1.12;outer[:,2]*=1.48
    middle=inner+.52*(outer-inner)
    h=lambda p:ground(p[:,0],p[:,2])
    for j,k in enumerate(ring):
        ix=np.flatnonzero(np.any(faces[:top]==k,axis=1))
        if np.all(~np.isin(slots[ix],[2,3])) and v[faces[ix],1].max()<70:
            x,y,z=inner[j];inner[j,1]=min(65,max(y,h(inner[j:j+1])[0]+13+4*np.sin(x*.031+z*.019)))
    q[ring]=inner
    middle[:,1]=h(middle)+6+3*np.sin(inner[:,0]*.023-inner[:,2]*.031)
    outer[:,1]=h(outer)-4
    for i in range(len(ring)):
        j=(i+1)%len(ring);a,b=outer[[i,j]];tt=np.linspace(0,1,int(np.ceil(np.linalg.norm((a-b)[[0,2]])/3))+1)
        low=h(a+(b-a)*tt[:,None]).min()-4
        outer[[i,j],1]=np.minimum(outer[[i,j],1],low)
    assert outer[:,1].min()>-69
    lower=outer.copy();lower[:,1]=-70
    n=len(q);nr=len(ring);mid=np.arange(n,n+nr);out=mid+nr;lo=out+nr;center=n+3*nr
    q=np.vstack((q,middle,outer,lower,[0,-70,0]));ff=list(faces[:top]);ss=list(slots[:top]);changed=np.any(q[faces[:top]]!=v[faces[:top]],axis=(1,2))
    assert not np.any(np.isin(slots[:top][changed],[2,3]));assert v[faces[:top][changed],1].max()<70;assert q[faces[:top][changed],1].max()<70
    for a,b in [(ring,mid),(mid,out)]:
        for i in range(nr):
            j=(i+1)%nr;ff.extend([(a[j],a[i],b[i]),(a[j],b[i],b[j])]);ss.extend([0,0])
    nt=len(ff)
    assert q[np.array(ff[top:]),1].max()<70
    for i in range(nr):
        j=(i+1)%nr;ff.extend([(out[j],out[i],lo[i]),(out[j],lo[i],lo[j]),(lo[j],lo[i],center)]);ss.extend([0,0,0])
    ff=np.array(ff);used,idx=np.unique(ff,return_inverse=True);mesh=trimesh.Trimesh(vertices=q[used],faces=idx.reshape(-1,3),process=False)
    assert mesh.is_watertight and mesh.is_winding_consistent and mesh.volume>0 and mesh.euler_number==2 and (mesh.face_normals[:nt,1]>0).all()
    poly=Polygon(outer[:,[0,2]]);polys=[Polygon(q[t][:,[0,2]]) for t in ff[:nt]]
    assert abs(sum(t.area for t in polys)-poly.area)<.05 and abs(unary_union(polys).area-poly.area)<.05
    assert np.array_equal(q[faces[:top][~changed]],v[faces[:top][~changed]])
    return len(ff),changed.sum(),np.ptp(outer[:,2]),np.ptp(inner[:,2])

rng=np.random.default_rng(42);counts=[]
for i in range(64):
    if i<2:ground=lambda x,z:np.full_like(x,[-12.,36.][i],dtype=float)
    else:
        a,b,c=rng.uniform(-np.pi,np.pi,3)
        ground=lambda x,z:np.clip(12+12*np.sin(x/110+a)+8*np.cos(z/75+b)+4*np.sin((x+z)/36+c),-12,36)
    q=p.copy();w=np.clip((65-q[~bottom,1])/35,0,1);q[~bottom,1]+=12+w*(ground(q[~bottom,0],q[~bottom,2])-12)
    for u,v in seg:
        a0,b0=q[[u,v]];tt=np.linspace(0,1,int(np.ceil(np.linalg.norm((a0-b0)[[0,2]])/5))+1);h=ground(a0[0]+(b0[0]-a0[0])*tt,a0[2]+(b0[2]-a0[2])*tt).min()-3;q[[u,v],1]=np.minimum(q[[u,v],1],h)
    h=ground(q[:,0],q[:,2]);q[:,1]+=.45*np.maximum(0,q[:,1]-h);q[:,1]+=np.maximum(delta,-np.maximum(0,q[:,1]-h-2))
    old,ff,ss,top=polish(q);v,faces,s,top,drop=tip(old,ff,ss,top)
    v,n=adjust(v,faces,s,top,ground)
    counts.append(expand(v,faces,s,top,ground))
print('64 fits passed; faces, changed original top faces, expanded/original toe depth:',np.min(counts,axis=0),np.max(counts,axis=0))
