"""Synthetic seating regression of the terminal cut and snow masks. Not a Unity test."""
from pathlib import Path
import sys
import numpy as np
import trimesh
from shapely.geometry import LineString, box
from shapely.ops import unary_union
ROOT=Path(__file__).resolve().parents[3]
sys.path.insert(0,str(ROOT/'Tools/Geometry/Ridge07'))
from generate import geometry
p,fs,ntop,delta,_=geometry(); f=fs[:,:3]; slots=fs[:,3]
toe=set(np.where(p[:,1]==-9)[0]);bottom=p[:,1]==-70
seg={tuple(sorted((int(a),int(b)))) for face in f[:ntop] for a,b in zip(face,np.roll(face,-1)) if a in toe and b in toe}
specs=[(19,15,.23,-.12),(29,13,-.18,.22),(49,14,.20,.17),(28,9,-.20,-.13),(31,6,.13,.10),(34,6,-.16,.12)]
def polish(q):
    out=list(q.copy());ring={};cuts=[]
    for id,drop,sx,sz in specs:
        fan=f[:ntop][np.any(f[:ntop]==id,axis=1)];neighbors=sorted(set(fan.ravel())-{id})
        apex=q[id];n=q[neighbors];den=apex[1]+sx*(n[:,0]-apex[0])+sz*(n[:,2]-apex[2])-n[:,1];drop=min(drop,.83*den.min())
        if drop<3:continue
        center=apex.copy();center[1]-=drop;t=drop/den;r=apex+(n-apex)*t[:,None]
        if min(center[1],r[:,1].min())<=90:continue
        out[id]=center
        for j,pt in zip(neighbors,r):ring[id,j]=len(out);out.append(pt)
        cuts.append(id)
    ff=[];ss=[];top=0
    for i,tri in enumerate(f):
        match=[j for j in tri if j in cuts]
        if not match:ff.append(tri);ss.append(slots[i]);top+=i<ntop;continue
        x=match[0];k=list(tri).index(x);y,z=tri[(k+1)%3],tri[(k+2)%3];u,v=ring[x,y],ring[x,z]
        ff.extend([(u,y,z),(u,z,v),(x,u,v)]);ss.extend([slots[i]]*3);top+=3
    return np.array(out),np.array(ff),np.array(ss),top

def tip(q,ff,ss,top):
    id=50;fan=ff[np.any(ff==id,axis=1)];nb=sorted(set(fan.ravel())-{id});assert len(nb)==len(fan)==6
    apex=q[id];n=q[nb];den=apex[1]+.24*(n[:,0]-apex[0])-.16*(n[:,2]-apex[2])-n[:,1];drop=min(12,.72*den.min());assert drop>=4
    center=apex.copy();center[1]-=drop;t=drop/den;assert np.all((t>0)&(t<1));r=apex+(n-apex)*t[:,None];assert (r[:,0]>180.5).all() and (r[:,1]<apex[1]).all()
    v=q.copy();v[id]=center;v=np.vstack([v,r]);ring=dict(zip(nb,range(len(q),len(v))))
    faces=[];slots2=[];top2=0
    for i,tri in enumerate(ff):
        if id not in tri:faces.append(tri);slots2.append(ss[i]);top2+=i<top;continue
        assert i<top and ss[i]==2;k=list(tri).index(id);a,b=tri[(k+1)%3],tri[(k+2)%3];u,w=ring[a],ring[b]
        faces.extend([(u,a,b),(u,b,w),(id,u,w)]);slots2.extend([2]*3);top2+=3
    return v,np.array(faces),np.array(slots2),top2,drop

def snow(v,ff,ss,mode):
    tri=v[ff];p=tri.mean(axis=1);n=np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]);n/=np.linalg.norm(n,axis=1)[:,None]
    eligible=np.isin(ss,[2,3])&(n[:,1]>0);edges={};adj=[[] for _ in ff]
    for i,t in enumerate(ff):
        for a,b in zip(t,np.roll(t,-1)):edges.setdefault(tuple(sorted((a,b))),[]).append(i)
    for a,b in edges.values():adj[a].append(b);adj[b].append(a)
    G=lambda x,c,w:np.exp(-((x-c)/w)**2)
    line=145-5*G(p[:,0],-8,58)-5*G(p[:,0],150,42)+4*G(p[:,0],-145,48)-3*np.clip(p[:,2]/65,-1,1)
    hollow=np.zeros(len(ff))
    for i in np.flatnonzero(eligible):
        d=tri[adj[i]].reshape(-1,3)-p[i];length=np.linalg.norm(d,axis=1);hollow[i]=max(0,np.max(d[length>.01]@n[i]/length[length>.01]))
    area=np.linalg.norm(np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]),axis=1)/2
    target=area[ss==3].sum()*(.68 if mode==1 else 1.13)
    def grow(offset):
        mask=eligible&(p[:,1]>=line+offset)&(n[:,1]>=.26)
        for k in range(2 if mode==1 else 4):
            next=mask.copy()
            for i in np.flatnonzero(eligible&~mask):
                if not any(mask[j] for j in adj[i]):continue
                allowance=11 if mode==1 else 13+17*np.clip(hollow[i]*3.5,0,1)+6*np.clip(n[i,1],0,1)
                if n[i,1]>=(.40 if mode==1 else .33) and p[i,1]>=max(105,line[i]+offset-allowance):next[i]=True
            mask=next
        seen=set()
        for i in np.flatnonzero(mask):
            if i in seen:continue
            component=[i];seen.add(i)
            for j in component:
                for k in adj[j]:
                    if mask[k] and k not in seen:seen.add(k);component.append(k)
            if len(component)<3:mask[component]=False
        return mask
    lo,hi=-25,30;error=float('inf');best=None
    for k in range(14):
        offset=(lo+hi)/2;mask=grow(offset);actual=area[mask].sum();e=abs(actual-target)
        if e<error:error=e;best=mask
        if actual>target:lo=offset
        else:hi=offset
    assert best.sum()>=12 and error<target*.25
    return best

def section(v,f):
    lines=[];y=78.001
    for tri in f:
        pts=[]
        for a,b in zip(v[tri].astype(float),v[np.roll(tri,-1)].astype(float)):
            if (a[1]>y)==(b[1]>y):continue
            if a[1]>b[1]:a,b=b,a
            pts.append((a+(b-a)*((y-a[1])/(b[1]-a[1])))[[0,2]])
        if len(pts)==2 and np.linalg.norm(pts[0]-pts[1])>1e-8:lines.append(LineString(pts))
    return unary_union(lines).intersection(box(-180,-1000,180,1000))
rng=np.random.default_rng(42);counts=[];drops=[];end_change=0;ratios=[];central_error=0
for i in range(64):
    if i<2:ground=lambda x,z:np.full_like(x,[-12.,36.][i],dtype=float)
    else:
        a,b,c=rng.uniform(-np.pi,np.pi,3)
        ground=lambda x,z:np.clip(12+12*np.sin(x/110+a)+8*np.cos(z/75+b)+4*np.sin((x+z)/36+c),-12,36)
    q=p.copy();w=np.clip((65-q[~bottom,1])/35,0,1);q[~bottom,1]+=12+w*(ground(q[~bottom,0],q[~bottom,2])-12)
    for u,v in seg:
        a0,b0=q[[u,v]];tt=np.linspace(0,1,int(np.ceil(np.linalg.norm((a0-b0)[[0,2]])/5))+1);h=ground(a0[0]+(b0[0]-a0[0])*tt,a0[2]+(b0[2]-a0[2])*tt).min()-3;q[[u,v],1]=np.minimum(q[[u,v],1],h)
    h=ground(q[:,0],q[:,2]);q[:,1]+=.45*np.maximum(0,q[:,1]-h);q[:,1]+=np.maximum(delta,-np.maximum(0,q[:,1]-h-2))
    old,ff,ss,top=polish(q);v,faces,s,top2,drop=tip(old,ff,ss,top);drops.append(drop)
    m=trimesh.Trimesh(vertices=v,faces=faces,process=False)
    assert m.is_watertight and m.is_winding_consistent and m.volume>0 and m.euler_number==2 and (m.face_normals[:top2,1]>0).all()
    assert len(faces)==len(ff)+12 and np.array_equal(v[:len(old)][np.arange(len(old))!=50],old[np.arange(len(old))!=50])
    # Removed volume is within the convex hull of apex and cut ring, all x>180.5.
    # The central section is therefore unchanged, even if the terminal cut intersects Y78.
    error=section(old,ff).hausdorff_distance(section(v,faces));assert error<.001;central_error=max(central_error,error)
    end_change+=int(old[50,1]>78 and min(v[-6:,1].min(),v[50,1])<=78)
    b=snow(v,faces,s,1);c=snow(v,faces,s,2);assert np.count_nonzero(b!=c)>=5
    ratios.append((m.area_faces[b].sum()/m.area_faces[s==3].sum(),m.area_faces[c].sum()/m.area_faces[s==3].sum()))
    counts.append((len(faces),int((s==3).sum()),int(b.sum()),int(c.sum())))
print('64 fits passed; (faces, original snow, caps, tongues) min/max:',np.min(counts,axis=0),np.max(counts,axis=0),'cut drop',min(drops),max(drops),'potential terminal slice changes',end_change)

print("snow area ratios (B,C) min/max",np.min(ratios,axis=0),np.max(ratios,axis=0))
print("central section max Hausdorff",central_error)
