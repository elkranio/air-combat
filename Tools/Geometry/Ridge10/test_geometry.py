"""Synthetic regression; exact saved mesh and real ground are checked by Unity installer."""
from pathlib import Path
import numpy as np
import trimesh
ROOT=Path(__file__).resolve().parents[3]
# Reuse the earlier synthetic seating, bevel and terminal definitions without
# running the previous snow comparison loop.
prior=ROOT/'Tools/Geometry/Ridge09/test_geometry.py'
ns={'__file__':str(prior)}
exec(prior.read_text().split('rng=np.random.default_rng(42);')[0],ns)
p,f,ntop,delta,seg=map(ns.get,['p','f','ntop','delta','seg'])
polish,tip=ns['polish'],ns['tip']
bottom=p[:,1]==-70
# cx,cz,angle,along,across, peak relief above local ground
LOBES=[(-121,-110,28,52,29,25),(-21,-120,-17,48,29,29),(61,-116,28,55,31,23),(-180,91,-40,48,32,24),(-60,115,17,50,31,30),(99,113,-32,53,32,27)]
def adjust(v,faces,slots,top,ground):
    incident=[[] for _ in v]
    for i,tri in enumerate(faces):
        for j in tri:incident[j].append(i)
    q=v.copy();n=0
    for i,(x,y,z) in enumerate(v):
        ix=incident[i]
        if not ix or any(j>=top or slots[j] in (2,3) or v[faces[j],1].max()>=70 for j in ix):continue
        h=float(ground(np.array([x]),np.array([z]))[0]); lift=0
        for cx,cz,angle,a,b,peak in LOBES:
            angle=np.deg2rad(angle);u=(x-cx)*np.cos(angle)+(z-cz)*np.sin(angle);w=-(x-cx)*np.sin(angle)+(z-cz)*np.cos(angle)
            s=max(0,1-(u/a)**2-(w/b)**2)**1.25
            lift=max(lift,s*min(17,max(0,h+peak-y)))
        if lift<.75:continue
        target=min(68,y+lift)
        if target-y<.75:continue
        q[i,1]=target;n+=1
    return q,n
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
    new,n=adjust(v,faces,s,top,ground);changed=np.any(new[faces]!=v[faces],axis=(1,2))
    assert n>=4 and np.all(s[changed]<2) and np.all(np.flatnonzero(changed)<top)
    assert v[faces[changed],1].max()<70 and new[faces[changed],1].max()<70
    assert np.array_equal(new[:,[0,2]],v[:,[0,2]])
    m=trimesh.Trimesh(vertices=new,faces=faces,process=False)
    assert m.is_watertight and m.is_winding_consistent and m.volume>0 and m.euler_number==2 and (m.face_normals[:top,1]>0).all()
    counts.append((n,changed.sum(),(new[:,1]-v[:,1]).max()))
print('64 fits passed; changed vertices, changed faces, max lift min/max:',np.min(counts,axis=0),np.max(counts,axis=0))
