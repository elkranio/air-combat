"""Local crease envelopes on the shoulder-free solid. All coordinates root-local."""
import argparse,pathlib,sys,numpy as np,trimesh
from shapely.geometry import Polygon
from shapely.ops import unary_union
HERE=pathlib.Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/'Wall08E'))
from local import split_local

def section(mesh,y):
 sec=mesh.section(plane_origin=[0,y,0],plane_normal=[0,1,0]);assert sec is not None
 return unary_union([Polygon(l[:,[0,2]]) for l in sec.discrete if Polygon(l[:,[0,2]]).is_valid])

def wedge(tx,tz,sg,k,l,r,D):
 return (np.array([1.,0.,(l-k)*sg])/(l*D),(tx+(l-k)*tz)/(l*D)),(np.array([-1.,0.,(r+k)*sg])/(r*D),(-tx+(r+k)*tz)/(r*D))

def edge_specs():
 # Narrower mouths and shorter inland reaches (~22% at z=145) than 08E.
 a,b=wedge(85.7,68.3,1,.34,.48,.61,81.1)
 A,B=a;C,D=b
 deep=[(A,B-.05835),(C,D-.09153),(.46847*A+.54873*C,.46847*B+.54873*D+.08137),(.4818*A+.1094*C,.4818*B+.1094*D-.14677)]
 (A,B),(C,D)=wedge(235.4,88.7,1,-.12,1.08,.88,74.9)
 broad=[(A,B-.015),(C,D-.035),(.53*A+.47*C,.53*B+.47*D+.035),(np.zeros(3),-.51)]
 (A,B),(C,D)=wedge(285.2,82.4,-1,.15,.70,.54,67.9)
 step=[(A,B-.035),(C,D-.075),(.62*A+.38*C,.62*B+.38*D+.075),(.26*A+.19*C,.26*B+.19*D-.10),(.055*A+.105*C,.055*B+.105*D-.27)]
 # New angled south scarp with a narrow cheek and broad oblique floor.
 (A,B),(C,D)=wedge(119.7,97.3,-1,-.32,.64,.29,66.4)
 notch=[(A,B-.024),(C,D-.05),(.71*A+.29*C,.71*B+.29*D+.032),(.24*A+.34*C,.24*B+.34*D-.21)]
 return [(1,18.,10.,deep),(1,16.,10.,broad),(-1,18.,7.,step),(-1,15.,7.,notch)]

def pocket(vertices,center,cap):
 # Convex irregular polygon, normalized inward signed edge distances;
 # max(0,min(planes)) gives a continuous faceted basin, not a noise field.
 poly=Polygon(vertices);assert poly.is_valid and poly.equals(poly.convex_hull) and poly.exterior.is_ccw
 pp=[];c=np.array(center)
 for p,q in zip(vertices,vertices[1:]+vertices[:1]):
  p,q=np.array(p),np.array(q);e=q-p;normal=np.array([-e[1],e[0]]);d=normal@(c-p);assert d>0
  a=normal/d;pp.append((np.array([a[0],0.,a[1]]),a@p))
 pp.append((np.zeros(3),-cap));return pp

def secondary_specs():
 return [
  # First basin joins the deep northern edge scar, with an offset broad floor.
  (0,8.5,0.,pocket([(54,57),(80,16),(130,19),(157,49),(137,104),(93,115)],(107,67),.86)),
  # Independent oblique fold in the plateau; does not touch the crown rim.
  (0,7.8,0.,pocket([(164,-45),(195,-75),(247,-58),(265,-23),(225,10),(181,3)],(217,-31),.83)),
  # Continuation of broad northern cut, shifted left, shallower than primary.
  (0,8.2,0.,pocket([(177,62),(205,25),(250,39),(282,77),(262,110),(215,106)],(228,73),.88)),
 ]

def subdivide(v,f,ids,pp):
 height=(np.array([0.,1.,0.]),78.5)
 for i,(a,b) in enumerate(pp):
  if np.linalg.norm(a)<1e-12:continue
  v,f,ids=split_local(v,f,ids,a,b,[height]+[q for j,q in enumerate(pp) if j!=i])
 for i,(a,b) in enumerate(pp):
  for j in range(i+1,len(pp)):
   c,d=pp[j]
   if np.linalg.norm(a-c)<1e-12:continue
   guards=[height,(a,b)]+[(e-a,g-b) for k,(e,g) in enumerate(pp) if k not in (i,j)]
   v,f,ids=split_local(v,f,ids,a-c,b-d,guards)
 return v,f,ids

def cleanup(p,v,f,ids):
 # Link condition, no unrestricted welding. Collapse only genuinely tiny
 # neighboring edges sharing the same two oppositely oriented incident faces.
 for _ in range(200):
  keys=np.rint(p.astype(np.float32)/np.float32(.001)).astype(int);_,inv,cnt=np.unique(keys,axis=0,return_inverse=True,return_counts=True)
  if cnt.max()==1:return p,v,f,ids
  cluster=np.flatnonzero(inv==np.flatnonzero(cnt>1)[0]);found=False
  for a in cluster:
   for b in cluster:
    if b<=a or np.linalg.norm(p[a]-p[b])>=.0018:continue
    fa=f[np.any(f==a,axis=1)];fb=f[np.any(f==b,axis=1)];common=set(fa.ravel())&set(fb.ravel());both=np.sum(np.isin(f,[a,b]),axis=1)==2
    if both.sum()==2 and len(common)==4:found=True;break
   if found:break
  assert found,(cluster,p[cluster])
  f[f==b]=a;f=f[~both];ids=ids[~both];f[f>b]-=1
  p=np.delete(p,b,axis=0);v=np.delete(v,b,axis=0)
 raise RuntimeError('microedge collapse did not converge')

def generate(source,output):
 data=np.load(source);v,f,s=data['v'],data['f'],data['slots'];cuts=data['cuts'];orig=trimesh.Trimesh(vertices=v,faces=f,process=False)
 ids=np.arange(len(f))
 # Existing base has a flight-level ring. All local feature creases are
 # above it; guard on this plane and preserve the flight cross-section.
 # Some union triangles straddle this ring, so split first.
 from splitbase import split
 v,f,ids=split(v,f,ids,np.array([0.,1.,0.]),78.5)
 specs=edge_specs()+secondary_specs()
 for sg,dy,dz,pp in specs:v,f,ids=subdivide(v,f,ids,pp)
 p=v.copy();x,y,z=v.T
 h=110.5+.0546875*(x-36)+.009765625*(z+77)+np.interp(x,cuts,[27,16,16,0,0,-10])
 frac=np.clip((y-78.5)/(h-78.5),0,1)
 for sg,dy,dz,pp in specs:
  raw=np.min([v@a-b for a,b in pp],axis=0);w=np.maximum(raw,0)
  print('feature',sg,dy,'max weight',w.max(),flush=True)
  assert w.max()<1.25
  p[:,1]-=dy*1.12*w*frac;p[:,2]-=sg*dz*1.08*w*frac
 p=p.astype(np.float32).astype(float);p,v,f,ids=cleanup(p,v,f,ids)
 m=trimesh.Trimesh(vertices=p,faces=f,process=False);tags=s[ids];roof=tags==0;upper=(p[f][:,:,1].min(axis=1)>78.49)&~roof
 a,b=section(orig,78.001),section(m,78.001)
 polys=[Polygon(t[:,[0,2]]) for t in p[f[roof]]];u=unary_union(polys);overlap=sum(t.area for t in polys)-u.area
 print('mesh',len(p),len(f),'min area',m.area_faces.min(),'negative upper',sum(m.face_normals[upper,1]<-1e-5),'roof overlap',overlap,'roof min',p[f[roof]][:,:,1].min(),'Y78 delta',a.boundary.hausdorff_distance(b.boundary),'area diff',a.symmetric_difference(b).area,flush=True)
 upper_all=p[f][:,:,1].min(axis=1)>=78.49999
 upper_polys=[Polygon(t[:,[0,2]]) for t in p[f[upper_all]]];upper_polys=[t for t in upper_polys if t.area>1e-10]
 upper_union=unary_union(upper_polys);upper_overlap=sum(t.area for t in upper_polys)-upper_union.area
 print('upper projected overlap',upper_overlap,flush=True)
 assert upper_union.is_valid and upper_union.geom_type=='Polygon' and abs(upper_overlap)<.001
 np.savez(str(output)+'.npz',v=p,f=f,slots=tags)
 assert m.is_watertight and m.is_winding_consistent and m.volume>0 and m.euler_number==2 and len(m.split())==1
 assert m.area_faces.min()>1e-5 and np.all(m.face_normals[roof,1]>0) and not np.any(m.face_normals[upper,1]<-1e-5)
 assert abs(overlap)<.001 and u.is_valid and u.geom_type=='Polygon'
 assert a.boundary.hausdorff_distance(b.boundary)<.005 and p[f[roof]][:,:,1].min()>78.5
 normals=m.face_normals.copy()
 # Preserve accepted WALL06H ramp edge normal correction, when source
 # triangle lies at the original correction coordinates.
 patches=[([[-46.25275040,115.60158539,-118.18734741],[-32.5,106.25530243,-128.05688477],[-32.5,106.13324738,-128.08312988]],[-.48776508,.18351838,-.85346718],[-.35166537,.40818467,-.84244688]),([[-46.25275040,115.60158539,-118.18734741],[-32.5,106.13324738,-128.08312988],[-46.44364548,114.10562897,-118.39978790]],[-.48780756,.18344728,-.85345819],[-.35166537,.40818467,-.84244688]),([[-32.5,106.25530243,-128.05688477],[-31.36816406,106.30926514,-128.86914062],[-32.5,106.13324738,-128.08312988]],[-.57980486,.17127936,-.79654862],[-.56947425,.35842570,-.73975002])]
 for pts,before,after in patches:
  one=trimesh.Trimesh(vertices=pts,faces=[[0,1,2]],process=False);_,dist,_=trimesh.proximity.closest_point_naive(one,m.triangles_center)
  hit=np.flatnonzero((dist<.01)&(normals@np.array(before)>.999)&~roof)
  assert len(hit)==1,hit
  normals[hit]=np.array(after)/np.linalg.norm(after)
  print('H shading match',hit.tolist())
 assert np.min(np.einsum('ij,ij->i',normals,m.face_normals))>.94
 fmt=lambda v:format(float(v),'.9g')
 lines=[f'WALL08G {len(p)} {len(f)}']+[' '.join(map(fmt,row)) for row in p]
 lines+=[' '.join(map(str,row))+f' {tags[i]} '+' '.join(map(fmt,normals[i])) for i,row in enumerate(f)]
 pathlib.Path(output).write_text('\n'.join(lines)+'\n',encoding='utf-8',newline='\n')
if __name__=='__main__':
 ap=argparse.ArgumentParser();ap.add_argument('source');ap.add_argument('output');a=ap.parse_args();generate(a.source,a.output)
