import pathlib, numpy as np, trimesh
from shapely.geometry import Polygon
from shapely.ops import unary_union
import build as g
D=g.D
m=trimesh.load(D/'union.stl',process=True)
v=m.vertices.copy();f=m.faces.copy()
assert m.is_watertight and m.is_winding_consistent and m.volume>0 and len(m.split())==1
# Classify faces in flattened space, before height deformation. Same roof material across all regions.
roof=np.max(abs(v[f][:,:,1]),axis=1)<1e-6
slots=np.zeros(len(f),dtype=int)
cent=m.triangles_center[~roof];best=np.full(len(cent),np.inf);idx=np.zeros(len(cent),dtype=int)
for i in range(1,26):
 src,_=g.build(i);_,dist,_=trimesh.proximity.closest_point_naive(src,cent)
 better=dist<best;best[better]=dist[better];idx[better]=i
slots[~roof]=idx
assert np.all(slots[~roof]>0)
v[:,1]+=g.plane(v[:,0],v[:,2]);v[abs(v[:,1])<.00002,1]=0

def split(v,f,slots,axis,cut):
 p=[x.copy() for x in v];es={};out=[];tags=[]
 def intersect(a,b):
  u,w=sorted((a,b));k=(u,w)
  if abs(p[u][axis]-cut)<1e-9:return u
  if abs(p[w][axis]-cut)<1e-9:return w
  if k not in es:
   x,y=p[u],p[w];t=(cut-x[axis])/(y[axis]-x[axis]);z=x+t*(y-x);z[axis]=cut;es[k]=len(p);p.append(z)
  return es[k]
 def clip(face,upper):
  a=face[-1];r=[]
  for b in face:
   A=p[a][axis]>=cut if upper else p[a][axis]<=cut;B=p[b][axis]>=cut if upper else p[b][axis]<=cut
   if A!=B:r.append(intersect(a,b))
   if B:r.append(b)
   a=b
  r=[x for i,x in enumerate(r) if x!=r[i-1]]
  return r
 for face,s in zip(f,slots):
  ys=[p[i][axis] for i in face]
  polys=[clip(face,False),clip(face,True)] if min(ys)<cut<max(ys) else [face]
  for poly in polys:
   for i in range(1,len(poly)-1):out.append([poly[0],poly[i],poly[i+1]]);tags.append(s)
 return np.array(p),np.array(out),np.array(tags)

def poly(mesh,y):
 sec=mesh.section(plane_origin=[0,y,0],plane_normal=[0,1,0]);assert sec is not None
 return unary_union([Polygon(l[:,[0,2]]) for l in sec.discrete if Polygon(l[:,[0,2]]).is_valid])
base=trimesh.Trimesh(vertices=v,faces=f,process=False)
ref=poly(base,78.001)
expected=unary_union([Polygon(c+g.dirs(p)[1]*p[:,3,None]) for c,p in g.pfs.values()]);print('section union base vs sampled originals',ref.boundary.hausdorff_distance(expected.boundary),'symdiff',ref.symmetric_difference(expected).area,flush=True)
# Vary levels at the ends, preserve the already approved 22-unit central ramp.
for left,right in [(-220.5,147.5),(-219.5,148.5),(-218.5,146.5),(-221.5,149.5),(-222.5,150.5)]:
 cuts=[left,left+26,-54.5,-32.5,right,right+24]
 p,t,s=v.copy(),f.copy(),slots.copy()
 for a in cuts:p,t,s=split(p,t,s,0,a)
 delta=np.interp(p[:,0],cuts,[27,16,16,0,0,-10])
 frac=np.clip((p[:,1]-78.5)/(g.plane(p[:,0],p[:,2])-4-78.5),0,1)
 p[:,1]+=delta*frac
 p=p.astype(np.float32).astype(float)
 q=trimesh.Trimesh(vertices=p,faces=t,process=False)
 keys=np.round(p/.001).astype(int);_,ids=np.unique(keys,axis=0,return_inverse=True)
 upper=(p[t][:,:,1].min(axis=1)>78.49)&(s!=0)
 neg=int(np.sum(q.face_normals[upper,1]<-1e-5))
 print('candidate',cuts,len(p),len(t),'duplicate weld',len(p)-len(set(ids)),'min area',q.area_faces.min(),'negative upper',neg,'volume',q.volume,flush=True)
 if len(set(ids))!=len(p) or q.area_faces.min()<1e-5 or not q.is_watertight or not q.is_winding_consistent or q.volume<=0 or neg:continue
 ds=poly(q,78.001).boundary.hausdorff_distance(ref.boundary)
 rr=t[s==0];target=lambda x,z:g.plane(x,z)+np.interp(x,cuts,[27,16,16,0,0,-10]);err=np.max(abs(p[rr][:,:,1]-target(p[rr][:,:,0],p[rr][:,:,2])))
 print('FINAL',q.volume,'section deviation',ds,'roof error',err,'bounds',q.bounds,flush=True)
 assert ds<.01 and err<.00005 and len(q.split())==1
 # Ensure each roof point belongs to the single height field. All source solids were unioned before ramps.
 np.savez(D/'final.npz',v=p,f=t,slots=s,cuts=cuts)
 break
else:raise RuntimeError('no viable candidate')
