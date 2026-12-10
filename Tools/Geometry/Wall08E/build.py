"""WALL08E: diverse local fractures, from unscarred WALL07.
All coordinates are massif root-local; positive-X half only.
"""
import argparse,pathlib,numpy as np,trimesh
from shapely.geometry import Polygon
from shapely.ops import unary_union
from local import split_local

# Shared exact edge clipping (same algorithm as WALL08A).
def load(path):
 lines=pathlib.Path(path).read_text().splitlines();tag,nv,nf=lines[0].split();nv,nf=int(nv),int(nf);assert tag=='WALL07'
 v=np.array([list(map(float,l.split())) for l in lines[1:1+nv]])
 rows=np.array([list(map(float,l.split())) for l in lines[1+nv:]]);assert len(rows)==nf
 return v,rows[:,:3].astype(int),rows[:,3].astype(int),rows[:,4:]

def split(v,f,ids,axis,cut):
 p=[x.copy() for x in v];val=list(v@axis-cut);es={};out=[];tags=[]
 def intersect(a,b):
  u,w=sorted((a,b));k=(u,w)
  if abs(val[u])<1e-9:return u
  if abs(val[w])<1e-9:return w
  if k not in es:
   t=val[u]/(val[u]-val[w]);es[k]=len(p);p.append(p[u]+t*(p[w]-p[u]));val.append(0.)
  return es[k]
 def clip(face,upper):
  a=face[-1];r=[]
  for b in face:
   A=val[a]>=0 if upper else val[a]<=0;B=val[b]>=0 if upper else val[b]<=0
   if A!=B:r.append(intersect(a,b))
   if B:r.append(b)
   a=b
  return [x for i,x in enumerate(r) if x!=r[i-1]]
 for face,s in zip(f,ids):
  ys=[val[i] for i in face]
  polys=[clip(face,False),clip(face,True)] if min(ys)<-1e-9 and max(ys)>1e-9 else [face]
  for poly in polys:
   for i in range(1,len(poly)-1):out.append([poly[0],poly[i],poly[i+1]]);tags.append(s)
 return np.array(p),np.array(out),np.array(tags)

def section(mesh,y):
 sec=mesh.section(plane_origin=[0,y,0],plane_normal=[0,1,0]);assert sec is not None
 return unary_union([Polygon(l[:,[0,2]]) for l in sec.discrete if Polygon(l[:,[0,2]]).is_valid])

def baseheight(x,z):
 return 110.5+.0546875*(x-36)+.009765625*(z+77)+np.interp(x,[-220.5,-194.5,-54.5,-32.5,147.5,171.5],[27,16,16,0,0,-10])

# tip X, tip outward Z, side sign, axis shear, left/right spread,
# length to full depth, vertical depth and inward rim retreat.
# Wedges taper to inland points rather than crossing the massif.
SCARS=[(78.3,46.7,1,.34,.48,.61,104.,18.,11.),
       (248.7,31.9,1,-.28,.63,.36,112.,19.,14.),
       (289.1,63.4,-1,.27,.54,.42,86.,14.,8.)]

def planes(spec):
 tx,tz,sg,k,l,r,D,dy,dz=spec
 # d=sg*z-tz, u=x-tx-k*d; L=(u+l*d)/(l*D), R=(-u+r*d)/(r*D)
 return (np.array([1.,0.,(l-k)*sg])/(l*D), (tx+(l-k)*tz)/(l*D)), (np.array([-1.,0.,(r+k)*sg])/(r*D),(-tx+(r+k)*tz)/(r*D))

# Affine envelopes in the original wedge coordinates (L,R).
# Each scar has its own blunt tip, asymmetric cheek and broad internal shelf.
# These are geometric depth changes, not material stripes or normal noise.
DETAIL=[[0.05835, 0.09153, 0.08137, 0.46847, 0.54873, 0.4818, 0.1094, 0.14677], [0.1008, 0.05657, 0.10599, 0.58938, 0.41063, 0.13676, 0.49114, 0.17515], [0.05395, 0.06702, 0.07353, 0.39274, 0.61125, 0.43878, 0.17378, 0.12187]]
def detailplanes(spec,detail):
 (a,b),(c,d)=planes(spec)
 lo,ro,tip,tl,tr,sl,sr,shelf=detail
 return [(a,b-lo),(c,d-ro),(tl*a+tr*c,tl*b+tr*d+tip),
         (sl*a+sr*c,sl*b+sr*d-shelf)]

# Keep the two accepted north profiles exactly as in WALL08D. Replace
# the south fork with one broad stepped collapse, without a central tooth.
def profiles():
 deep=detailplanes(SCARS[0],DETAIL[0])
 broad=(237.5,72.8,1,-.12,1.08,.88,96.,11.,9.)
 (a,b),(c,d)=planes(broad)
 shelf=[(a,b-.015),(c,d-.035),(.53*a+.47*c,.53*b+.47*d+.035),
        (np.zeros(3),-.51)]
 # Single broad asymmetrical collapse. The lower envelope changes slope
 # twice inward, producing a blunt floor and two connected rock shelves.
 collapse=(282.3,64.7,-1,.15,.70,.54,87.,18.,8.)
 (a,b),(c,d)=planes(collapse)
 shelves=[(a,b-.035),(c,d-.075),
          (.62*a+.38*c,.62*b+.38*d+.075),
          (.26*a+.19*c,.26*b+.19*d-.10),
          (.055*a+.105*c,.055*b+.105*d-.27)]
 return [(1,18.,11.,[deep]),(1,16.,12.,[shelf]),(-1,18.,8.,[shelves])]

def generate(path,output):
 v,f,s,oldnorm=load(path);orig=trimesh.Trimesh(vertices=v,faces=f,process=False)
 assert orig.is_watertight and orig.is_winding_consistent
 ids=np.arange(len(f))
 v,f,ids=split(v,f,ids,np.array([0.,1.,0.]),78.5)
 height=(np.array([0.,1.,0.]),78.5)
 for sg,dy,dz,branches in profiles():
  for pp in branches:
   for i,(a,b) in enumerate(pp):
    if np.linalg.norm(a)<1e-12:continue
    v,f,ids=split_local(v,f,ids,a,b,[height]+[q for j,q in enumerate(pp) if j!=i])
   for i,(a,b) in enumerate(pp):
    for j in range(i+1,len(pp)):
     c,d=pp[j]
     if np.linalg.norm(a-c)<1e-12:continue
     guards=[height,(a,b)]+[(e-a,g-b) for k,(e,g) in enumerate(pp) if k not in (i,j)]
     v,f,ids=split_local(v,f,ids,a-c,b-d,guards)
  if len(branches)==2:
   P,Q=branches
   for a,b in P:
    for c,d in Q:
     if np.linalg.norm(a-c)<1e-12:continue
     guards=[height,(a,b)]+[(e-a,g-b) for e,g in P]+[(e-c,g-d) for e,g in Q]
     v,f,ids=split_local(v,f,ids,a-c,b-d,guards)
 p=v.copy();x,y,z=v.T
 frac=np.clip((y-78.5)/(baseheight(x,z)-78.5),0,1)
 weights=[]
 for sg,dy,dz,branches in profiles():
  raw=np.max([np.min([v@a-b for a,b in pp],axis=0) for pp in branches],axis=0)
  print('max weight',raw.max(),flush=True);assert raw.max()<1.25
  w=np.maximum(raw,0);weights.append(w)
  p[:,1]-=dy*1.12*w*frac
  p[:,2]-=sg*dz*1.08*w*frac
 # Narrow upper shoulder locally around the scars; no global longitudinal bands.
 p=p.astype(np.float32).astype(float)
 print('precleanup',len(p),len(f),flush=True)
 # Link-condition cleanup of near-coincident vertices. Do not merge unrelated sheets.
 collapsed=0
 for _ in range(200):
  keys=np.rint(p.astype(np.float32)/np.float32(.001)).astype(int);_,inv,cnt=np.unique(keys,axis=0,return_inverse=True,return_counts=True)
  if np.max(cnt)==1:break
  cluster=np.flatnonzero(inv==np.flatnonzero(cnt>1)[0]);found=False
  for a in cluster:
   for b in cluster:
    if b<=a or np.linalg.norm(p[a]-p[b])>=.0018:continue
    pair=[a,b];fa=f[np.any(f==a,axis=1)];fb=f[np.any(f==b,axis=1)]
    common=set(fa.ravel())&set(fb.ravel());both=np.sum(np.isin(f,pair),axis=1)==2
    if both.sum()==2 and len(common)==4:found=True;break
   if found:break
  assert found,(cluster,p[cluster])
  f[f==b]=a;f=f[~both];ids=ids[~both];f[f>b]-=1
  p=np.delete(p,b,axis=0);v=np.delete(v,b,axis=0);collapsed+=1
 else:raise RuntimeError('microedge collapse did not converge')
 q=trimesh.Trimesh(vertices=p,faces=f,process=False)
 keys=np.rint(p.astype(np.float32)/np.float32(.001)).astype(int);dups=len(p)-len(np.unique(keys,axis=0))
 roof=s[ids]==0;upper=(p[f][:,:,1].min(axis=1)>78.49)&~roof
 print('mesh',len(p),len(f),'watertight',q.is_watertight,'winding',q.is_winding_consistent,'volume',q.volume,'dups',dups,'min area',q.area_faces.min(),'upper downward',sum(q.face_normals[upper,1]<-1e-5),'roof downward',sum(q.face_normals[roof,1]<=0),'collapsed',collapsed,flush=True)
 a,b=section(orig,78.001),section(q,78.001);print('flight boundary',a.boundary.hausdorff_distance(b.boundary),'area diff',a.symmetric_difference(b).area,'roof min',p[f[roof]][:,:,1].min(),flush=True)
 np.savez(output,v=p,f=f,slots=s[ids],ids=ids,oldnorm=oldnorm,source_v=v)
 assert q.is_watertight and q.is_winding_consistent and q.volume>0 and len(q.split())==1
 assert dups==0 and q.area_faces.min()>1e-5 and np.all(q.face_normals[roof,1]>0)
 assert not np.any(q.face_normals[upper,1]<-1e-5)
 assert a.boundary.hausdorff_distance(b.boundary)<.005
 return q
if __name__=='__main__':
 ap=argparse.ArgumentParser();ap.add_argument('source');ap.add_argument('output');a=ap.parse_args();generate(a.source,a.output)
