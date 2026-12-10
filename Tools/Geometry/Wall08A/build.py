"""WALL08A: macro relief on the positive-X half of WALL07. No additional solids.
Input is the checked-in WALL07 indexed geometry text. All edits are baked offline.
"""
import argparse, pathlib, numpy as np, trimesh
from shapely.geometry import Polygon
from shapely.ops import unary_union

def load(path):
 lines=pathlib.Path(path).read_text().splitlines(); tag,nv,nf=lines[0].split();nv,nf=int(nv),int(nf);assert tag=='WALL07'
 v=np.array([list(map(float,l.split())) for l in lines[1:1+nv]])
 rows=np.array([list(map(float,l.split())) for l in lines[1+nv:]])
 assert len(rows)==nf
 return v,rows[:,:3].astype(int),rows[:,3].astype(int),rows[:,4:]

def split(v,f,ids,axis,cut):
 p=[x.copy() for x in v]; val=list(v@axis-cut); es={};out=[];tags=[]
 def intersect(a,b):
  u,w=sorted((a,b)); k=(u,w)
  if abs(val[u])<1e-10:return u
  if abs(val[w])<1e-10:return w
  if k not in es:
   t=val[u]/(val[u]-val[w]);z=p[u]+t*(p[w]-p[u]);es[k]=len(p);p.append(z);val.append(0.)
  return es[k]
 def clip(face,upper):
  a=face[-1];r=[]
  for b in face:
   A=val[a]>=0 if upper else val[a]<=0; B=val[b]>=0 if upper else val[b]<=0
   if A!=B:r.append(intersect(a,b))
   if B:r.append(b)
   a=b
  return [x for i,x in enumerate(r) if x!=r[i-1]]
 for face,s in zip(f,ids):
  ys=[val[i] for i in face]
  # only cut faces in test half above the preserved flight band, or shared boundary
  polys=[clip(face,False),clip(face,True)] if min(ys)<-1e-10 and max(ys)>1e-10 else [face]
  for poly in polys:
   for i in range(1,len(poly)-1):out.append([poly[0],poly[i],poly[i+1]]);tags.append(s)
 return np.array(p),np.array(out),np.array(tags)

def section(mesh,y):
 sec=mesh.section(plane_origin=[0,y,0],plane_normal=[0,1,0]);assert sec is not None
 return unary_union([Polygon(l[:,[0,2]]) for l in sec.discrete if Polygon(l[:,[0,2]]).is_valid])

def baseheight(x,z):
 return 110.5+.0546875*(x-36)+.009765625*(z+77)+np.interp(x,[-220.5,-194.5,-54.5,-32.5,147.5,171.5],[27,16,16,0,0,-10])

# Three roof masses, separated by two non-parallel, broad-bottomed erosion channels.
# q1 and q2 run obliquely to the long axis. All elevations are relative to WALL07.
# The untouched negative-X half is the comparison area.
X=[4.5,34.5,145.5,179.5,273.5,330.5,365.5]
B=[0,8,8,11,11,6,2]
Q1=[66.1,88.3,100.2,124.4]
Q2=[193.8,218.2,231.3,254.9]

def fields(x,z):
 q1=x+.20*z;q2=x-.17*z
 w1=np.interp(q1,Q1,[0,1,1,0]);w2=np.interp(q2,Q2,[0,1,1,0]); gate=np.clip((x-X[0])/(X[1]-X[0]),0,1)
 bump=np.interp(x,X,B)
 # Different cross slopes for the visible front/rear; not uniform extruded stripes.
 delta=bump-gate*(23*w1+25*w2)+gate*.023*z
 return delta,gate,w1,w2

def generate(path,output):
 v,f,s,oldnorm=load(path);orig=trimesh.Trimesh(vertices=v,faces=f,process=False)
 assert orig.is_watertight and orig.is_winding_consistent
 ids=np.arange(len(f))
 # Split at Y78.5 before applying a strictly upper-only sculpt. The exact
 # piecewise planes on the crown avoid long triangles spanning both banks.
 # Also split at all field breakpoints, keeping the original face identity.
 for axis,cut in [(np.array([0,1,0]),78.5)]+[(np.array([1,0,0]),a) for a in X]+[(np.array([1,0,.20]),a) for a in Q1]+[(np.array([1,0,-.17]),a) for a in Q2]:
  v,f,ids=split(v,f,ids,axis,cut)
 p=v.copy();x,y,z=v.T;delta,gate,w1,w2=fields(x,z)
 # Keep the flight band intact. Upper rings slope into the valley, while
 # the actual plateau rim recedes; the rear is sculpted a little deeper.
 frac=np.clip((y-78.5)/(baseheight(x,z)-78.5),0,1)
 p[:,1]+=frac*delta
 # Horizontal retreat on the upper edge, not at the collision plane.
 # Apply only on the outer flanks; inner roof remains continuous.
 # Scale by fraction of height so the new shoulder cannot be a hanging cap.
 retreat=gate*(.045+.085*w1+.11*w2)
 p[:,2]-=z*retreat*frac
 # Narrow the far end of the test half slightly; fade from x270.
 p[:,0]-=np.clip((x-275)/90,0,1)*5*frac
 p=p.astype(np.float32).astype(float)
 # Collapse only sub-millimetre edges that would be welded by Unity's validator.
 # Link condition: exactly two incident faces and two common neighbors.
 for _ in range(24):
  keys=np.round(p/.001).astype(int);_,inv,cnt=np.unique(keys,axis=0,return_inverse=True,return_counts=True)
  if np.max(cnt)==1:break
  pair=np.flatnonzero(inv==np.flatnonzero(cnt>1)[0]);assert len(pair)==2
  a,b=pair;assert np.linalg.norm(p[a]-p[b])<.0015
  fa=f[np.any(f==a,axis=1)];fb=f[np.any(f==b,axis=1)]
  common=set(fa.ravel())&set(fb.ravel());both=np.sum(np.isin(f,pair),axis=1)==2
  assert both.sum()==2 and len(common)==4 and min(p[a,0],p[b,0])>4.5
  f[f==b]=a;f=f[~both];ids=ids[~both];f[f>b]-=1
  p=np.delete(p,b,axis=0);v=np.delete(v,b,axis=0)
 else:raise RuntimeError('microedge collapse did not converge')
 q=trimesh.Trimesh(vertices=p,faces=f,process=False)
 keys=np.round(p/.001).astype(int);dups=len(p)-len(np.unique(keys,axis=0))
 roof=s[ids]==0;upper=(p[f][:,:,1].min(axis=1)>78.49)&~roof
 print('mesh',len(p),len(f),'watertight',q.is_watertight,'winding',q.is_winding_consistent,'volume',q.volume,'dups',dups,'min area',q.area_faces.min(),'upper downward',sum(q.face_normals[upper,1]<-1e-5),'roof downward',sum(q.face_normals[roof,1]<=0))
 a,b=section(orig,78.001),section(q,78.001);print('flight boundary',a.boundary.hausdorff_distance(b.boundary),'area diff',a.symmetric_difference(b).area,'roof min',p[f[roof]][:,:,1].min())
 np.savez(output,v=p,f=f,slots=s[ids],ids=ids,oldnorm=oldnorm,source_v=v)
 assert q.is_watertight and q.is_winding_consistent and q.volume>0 and len(q.split())==1
 assert dups==0 and q.area_faces.min()>1e-5 and np.all(q.face_normals[roof,1]>0)
 assert not np.any(q.face_normals[upper,1]<-1e-5)
 assert a.boundary.hausdorff_distance(b.boundary)<.005
 return q
if __name__=='__main__':
 ap=argparse.ArgumentParser();ap.add_argument('source');ap.add_argument('output');a=ap.parse_args();generate(a.source,a.output)
