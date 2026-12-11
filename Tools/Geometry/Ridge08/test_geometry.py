"""Synthetic seating + summit clip regression. Actual Unity mesh and terrain checked by installer."""
from pathlib import Path
import sys
import numpy as np
import trimesh
from shapely.geometry import LineString
from shapely.ops import unary_union
ROOT=Path(__file__).resolve().parents[3]
sys.path.insert(0,str(ROOT/'Tools/Geometry/Ridge07'))
from generate import geometry
p,f,ntop,delta,protected=geometry(); f=f[:,:3]
toe=set(np.where(p[:,1]==-9)[0]);bottom=p[:,1]==-70
seg={tuple(sorted((int(a),int(b)))) for face in f[:ntop] for a,b in zip(face,np.roll(face,-1)) if a in toe and b in toe}
specs=[(19,15,.23,-.12),(29,13,-.18,.22),(49,14,.20,.17),(28,9,-.20,-.13),(31,6,.13,.10),(34,6,-.16,.12)]
def polish(q):
    out=list(q.copy());ring={};selected={s[0] for s in specs};cuts=[]
    for id,drop,sx,sz in specs:
        fan=f[:ntop][np.any(f[:ntop]==id,axis=1)];neighbors=sorted(set(fan.ravel())-{id});assert len(neighbors)==len(fan)>=4 and not selected.intersection(neighbors)
        apex=q[id];n=q[neighbors];den=apex[1]+sx*(n[:,0]-apex[0])+sz*(n[:,2]-apex[2])-n[:,1];drop=min(drop,.83*den.min())
        if drop<3:continue
        center=apex.copy();center[1]-=drop;t=drop/den;assert np.all((t>0)&(t<1));r=apex+(n-apex)*t[:,None]
        if min(center[1],r[:,1].min())<=90:continue
        out[id]=center
        for j,pt in zip(neighbors,r):ring[id,j]=len(out);out.append(pt)
        cuts.append(id)
    ff=[];top=0;changed=0
    for i,tri in enumerate(f):
        match=[j for j in tri if j in cuts]
        if not match:ff.append(tri);top+=i<ntop;continue
        assert len(match)==1 and i<ntop
        x=match[0];k=list(tri).index(x);y,z=tri[(k+1)%3],tri[(k+2)%3];u,v=ring[x,y],ring[x,z]
        ff.extend([(u,y,z),(u,z,v),(x,u,v)]);top+=3;changed+=1
    return np.array(out),np.array(ff),top,cuts,changed

def slice_lines(q,faces):
    y=78.001;lines=[]
    for tri in faces:
        pts=[]
        for a,b in zip(q[tri],q[np.roll(tri,-1)]):
            if (a[1]>y)==(b[1]>y):continue
            if a[1]>b[1]:a,b=b,a
            pts.append((a+(b-a)*((y-a[1])/(b[1]-a[1])))[[0,2]])
        if len(pts)==2 and np.linalg.norm(pts[0]-pts[1])>1e-8:lines.append(LineString(pts))
    return unary_union(lines)
rng=np.random.default_rng(42);maxerror=0;counts=set();mincut=99
for i in range(64):
    if i<2:ground=lambda x,z:np.full_like(x,[-12.,36.][i],dtype=float)
    else:
        a,b,c=rng.uniform(-np.pi,np.pi,3)
        ground=lambda x,z:np.clip(12+12*np.sin(x/110+a)+8*np.cos(z/75+b)+4*np.sin((x+z)/36+c),-12,36)
    q=p.copy();w=np.clip((65-q[~bottom,1])/35,0,1);q[~bottom,1]+=12+w*(ground(q[~bottom,0],q[~bottom,2])-12)
    for u,v in seg:
        a0,b0=q[[u,v]];tt=np.linspace(0,1,int(np.ceil(np.linalg.norm((a0-b0)[[0,2]])/5))+1);h=ground(a0[0]+(b0[0]-a0[0])*tt,a0[2]+(b0[2]-a0[2])*tt).min()-3;q[[u,v],1]=np.minimum(q[[u,v],1],h)
    h=ground(q[:,0],q[:,2]);q[:,1]+=.45*np.maximum(0,q[:,1]-h);q[:,1]+=np.maximum(delta,-np.maximum(0,q[:,1]-h-2))
    v,ff,top,cuts,changed=polish(q);assert len(cuts)>=3
    mesh=trimesh.Trimesh(vertices=v,faces=ff,process=False)
    assert mesh.is_watertight and mesh.is_winding_consistent and mesh.volume>0 and mesh.euler_number==2 and len(mesh.split())==1
    assert (mesh.face_normals[:top,1]>0).all()
    assert np.array_equal(v[list(toe)],q[list(toe)]) and np.array_equal(v[:len(q)][bottom],q[bottom])
    assert np.array_equal(v[:len(q),[0,2]],q[:,[0,2]])
    s0=slice_lines(q,f);s1=slice_lines(v,ff);err=s0.hausdorff_distance(s1);maxerror=max(maxerror,err);assert err<.001
    counts.add((len(cuts),len(v),len(ff),len(f)-changed));mincut=min(mincut,min(q[j,1]-v[j,1] for j in cuts))
print('64 fits passed; (bevels, vertices, triangles, untouched faces):',sorted(counts),'max section Hausdorff',maxerror,'min bevel drop',mincut)
