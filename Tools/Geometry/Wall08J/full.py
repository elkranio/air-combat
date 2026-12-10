"""Full WALL08J: independently authored western relief + retained I5 east.
Requires clean shoulder-free CGAL base from build.py/Wall07 finish.py.
"""
import argparse,sys,pathlib,numpy as np,trimesh
from collections import Counter
from shapely.geometry import Polygon,Point
from shapely.ops import unary_union
HERE=pathlib.Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/'Wall08H'))
import edge_relief as H
sys.path.insert(0,str(HERE.parent/'Wall08I4'))
import plateau_relief as I
# Distinct west composition. Avoid the two macro ramps and the join.
SITES=[((-288,136,113,43,47,19,14,'slab'),.90),((-162,153,76,45,57,23,17,'split'),.90),((-73,147,90,25,30,11,8,'remnant'),.74),((-361,33,178,38,38,20,13,'corner'),.90),((-333,-87,-141,34,41,17,14,'step'),.88),((-174,-152,-82,49,47,19,14,'slab'),.86),((-72.3,-135.2,-101.7,30,31,10,8,'corner'),.72)]
CONTROLS=[(-400,-220.5,[(-337,57,2.4),(-310,45,6.8),(-286,17,4.0),(-257,68,-5.7),(-281,90,-3.0),(-319,-28,-5.4),(-279,-51,-2.8),(-249,-80,3.8),(-244,-12,1.8),(-237,4,0.)]),(-194.5,-54.5,[(-181,83,3.4),(-154,66,8.0),(-128,37,4.4),(-96,70,-5.6),(-79,39,-3.3),(-168,0,-2.8),(-141,-29,-6.0),(-102,-19,4.7),(-82,-57,2.8),(-160,-85,1.9),(-118,-86,0.)]),(-32.5,31.75,[(-18,83,2.3),(-10,38,-3.4),(11,12,-1.7),(-14,-31,3.5),(8,-75,0.),(14,60,1.3)])]

def load(p):
 lines=pathlib.Path(p).read_text().splitlines();h,nv,nf=lines[0].split();nv,nf=int(nv),int(nf);assert (h,nv,nf)==('WALL08I5',2275,4546)
 v=np.array([list(map(float,x.split())) for x in lines[1:nv+1]],np.float32).astype(float);r=np.array([list(map(float,x.split())) for x in lines[nv+1:]]);return v,r[:,:3].astype(int),r[:,3].astype(int),r[:,4:]

def west(source):
 d=np.load(source);v,f,s=d['v'],d['f'],d['slots'];ids=np.arange(len(f));v,f,ids=H.split(v,f,ids,np.array([0.,1.,0.]),78.5)
 v,f,ids=H.split(v,f,ids,np.array([1.,0.,0.]),31.75)
 patches=[H.patch(spec,strength) for spec,strength in SITES]
 for xy,values,tri,edges in patches:v,f,ids=H.subdivide(v,f,ids,xy,edges)
 p=v+sum((H.field(v,xy,values,tri) for xy,values,tri,edges in patches),np.zeros_like(v))*np.clip((v[:,1]-78.5)/(I.baseheight(v)-78.5),0,1)[:,None]
 p=p.astype(np.float32).astype(float);p,v,f,ids=H.cleanup(p,v,f,ids);tags=s[ids]
 m=trimesh.Trimesh(vertices=p,faces=f,process=False);print('west primary',len(p),len(f),'min area',m.area_faces.min(),'bad upper',sum((p[f][:,:,1].min(axis=1)>78.49)&(m.face_normals[:,1]<-1e-5)),flush=True)
 print("slivers",p[f[m.area_faces<=1e-5]],"negative",p[f[(p[f][:,:,1].min(axis=1)>78.49)&(m.face_normals[:,1]<-1e-5)]],flush=True)
 assert m.is_watertight and m.is_winding_consistent and m.area_faces.min()>1e-5
 # Signed broad plateau relief: only replace planar roof islands, retaining all edge facets.
 d=p[:,1]-I.baseheight(p);verts=list(p.copy());removed=np.zeros(len(f),bool);new=[]
 for lo,hi,controls in CONTROLS:
  sel=(tags==0)&(np.max(abs(d[f]),axis=1)<.00015)&(p[f][:,:,0].min(axis=1)>=lo-1e-6)&(p[f][:,:,0].max(axis=1)<=hi+1e-6)
  u=unary_union([Polygon(t[:,[0,2]]) for t in p[f[sel]]]);poly=max(u.geoms,key=lambda q:q.area) if u.geom_type=='MultiPolygon' else u
  chosen=np.array([i for i in np.flatnonzero(sel) if poly.covers(Point(p[f[i]][:,[0,2]].mean(axis=0)))])
  avail=[c for c in controls if poly.contains(Point(c[:2])) and poly.boundary.distance(Point(c[:2]))>=8]
  print('plateau',lo,hi,'area',poly.area,'controls',avail,flush=True)
  assert len(avail)>=3,(lo,hi,avail)
  faces,used=I.remesh(poly,f[chosen],verts,avail);removed[chosen]=True;new.extend(faces)
 ff=np.vstack([f[~removed],new]);tt=np.r_[tags[~removed],np.zeros(len(new),int)];p=np.asarray(verts,np.float32).astype(float);used,inv=np.unique(ff,return_inverse=True);p=p[used];ff=inv.reshape(-1,3)
 return p,ff,tt,trimesh.Trimesh(vertices=p,faces=ff,process=False).face_normals

def clip(v,f,s,n,x,left):
 ids=np.arange(len(f));p,ff,ii=H.split(v,f,ids,np.array([1.,0.,0.]),x);mask=(p[ff][:,:,0].max(axis=1)<=x+1e-8) if left else (p[ff][:,:,0].min(axis=1)>=x-1e-8)
 ff=ff[mask];ii=ii[mask];used,inv=np.unique(ff,return_inverse=True);p=p[used].astype(np.float32).astype(float);ff=inv.reshape(-1,3)
 # Extract oriented boundary edges and source material tags.
 directed={};counts=Counter()
 for tri,tag in zip(ff,s[ii]):
  for a,b in zip(tri,np.roll(tri,-1)):
   k=tuple(sorted((a,b)));counts[k]+=1;directed[k]=(a,b,tag)
 bd=[directed[k] for k,c in counts.items() if c==1];assert len(bd)>3 and all(abs(p[a,0]-x)<1e-5 and abs(p[b,0]-x)<1e-5 for a,b,t in bd)
 return p,ff,s[ii],n[ii],bd

def segments(p,bd,reverse=False):
 if reverse:bd=[(b,a,t) for a,b,t in bd]
 nxt={a:(b,t) for a,b,t in bd};assert len(nxt)==len(bd)
 # Find first roof edge after non-roof edge. Roof chain and bottom chain separate sides.
 start=next(a for a,b,t in bd if t==0 and not any(q==a and u==0 for _,q,u in bd));loop=[];a=start
 while True:
  b,t=nxt[a];loop.append((a,b,t));a=b
  if a==start:break
 assert len(loop)==len(bd)
 # split by roof/side/bottom and by Y78.5 on sides to preserve flight section.
 def kind(e):
  a,b,t=e;y=p[[a,b],1];return 0 if t==0 else 2 if max(abs(y))<1e-4 else 1
 groups=[];prev=None
 for e in loop:
  k=kind(e)
  if k!=prev:groups.append([]);prev=k
  groups[-1].append(e)
 assert len(groups)==4,[(kind(g[0]),len(g)) for g in groups]
 out=[]
 for g in groups:
  if kind(g[0])!=1:out.append(g);continue
  # Insert a group boundary at exact 78.5; the source was split there.
  hits=[i for i,e in enumerate(g) if i>0 and abs(p[e[0],1]-78.5)<1e-5]
  if len(hits)!=1:raise RuntimeError(('flight anchor',hits,[(p[e[0],1],p[e[1],1]) for e in g]))
  j=hits[0];out.extend([g[:j],g[j:]])
 return out

def join(L,R):
 lp,lf,ls,ln,lb=L;rp,rf,rs,rn,rb=R;off=len(lp);p=np.vstack([lp,rp]);f=list(lf)+list(rf+off);s=list(ls)+list(rs);n=list(ln)+list(rn)
 A=segments(lp,lb);B=segments(rp,rb,True);assert len(A)==len(B)
 for aa,bb in zip(A,B):
  # Match corresponding roof and side chains by arc length. Small central strip only.
  a=[aa[0][0]]+[e[1] for e in aa];b=[bb[0][0]]+[e[1] for e in bb];a=np.array(a);b=np.array(b)+off
  def param(q):
   t=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p[q],axis=0),axis=1))];return t/t[-1]
  u,w=param(a),param(b);i=j=0
  while i<len(a)-1 or j<len(b)-1:
   if j==len(b)-1 or (i<len(a)-1 and u[i+1]<=w[j+1]):
    tri=[a[i+1],a[i],b[j]];tag=aa[i][2];i+=1
   else:
    tri=[a[i],b[j],b[j+1]];tag=bb[j][2];j+=1
   f.append(tri);s.append(tag);q=p[tri];normal=np.cross(q[1]-q[0],q[2]-q[0]);n.append(normal/np.linalg.norm(normal))
 return p,np.array(f),np.array(s),np.array(n)

def generate(base,source,out):
 v,f,s,n=load(source);wp,wf,ws,wn=west(base);L=clip(wp,wf,ws,wn,31.75,True);R=clip(v,f,s,n,32.125,False);p,ff,tags,norm=join(L,R)
 m=trimesh.Trimesh(vertices=p,faces=ff,process=False);orig=trimesh.Trimesh(vertices=v,faces=f,process=False);a,b=I.section(orig,78.001),I.section(m,78.001)
 roof,overlap=I.projection(p,ff[tags==0]);upper,uo=I.projection(p,ff[p[ff][:,:,1].min(axis=1)>=78.49999]);bad=np.flatnonzero((p[ff][:,:,1].min(axis=1)>78.49)&(m.face_normals[:,1]<-1e-5));dot=np.einsum('ij,ij->i',norm,m.face_normals)
 print('J',len(p),len(ff),'area',m.area_faces.min(),'bad',len(bad),'roof overlap',overlap,'upper overlap',uo,'Y78 delta',a.boundary.hausdorff_distance(b.boundary),'area drift',a.symmetric_difference(b).area,'min normal dot',dot.min(),'roof min',p[ff[tags==0]][:,:,1].min(),flush=True)
 if len(bad):print('bad points',p[ff[bad[:5]]],flush=True)
 np.savez(str(out)+'.npz',v=p,f=ff,slots=tags)
 assert m.is_watertight and m.is_winding_consistent and m.volume>0 and m.euler_number==2 and len(m.split())==1
 assert m.area_faces.min()>1e-5 and dot.min()>.94 and not len(bad) and np.all(m.face_normals[tags==0,1]>0)
 assert roof.is_valid and roof.geom_type=='Polygon' and abs(overlap)<.001 and upper.is_valid and upper.geom_type=='Polygon' and abs(uo)<.001
 assert a.boundary.hausdorff_distance(b.boundary)<.005 and p[ff[tags==0]][:,:,1].min()>78.5
 assert len(np.unique(np.rint(p.astype(np.float32)/np.float32(.001)).astype(int),axis=0))==len(p)
 # Entire accepted east outside the seam is byte-exact in vertex positions and source normals.
 def key(q,t,n):return (tuple(q.ravel()),int(t),tuple(n))
 old={key(v[q],t,nn) for q,t,nn in zip(f,s,n) if v[q,0].min()>32.125};new={key(p[q],t,nn) for q,t,nn in zip(ff,tags,norm)};assert old<=new;print('exact retained east faces',len(old))
 fmt=lambda x:format(float(x),'.9g');lines=[f'WALL08J {len(p)} {len(ff)}']+[' '.join(map(fmt,row)) for row in p];lines+=[' '.join(map(str,row))+f' {tags[i]} '+' '.join(map(fmt,norm[i])) for i,row in enumerate(ff)];pathlib.Path(out).write_text('\n'.join(lines)+'\n',encoding='utf-8',newline='\n')
if __name__=='__main__':
 ap=argparse.ArgumentParser();ap.add_argument('base');ap.add_argument('source');ap.add_argument('output');a=ap.parse_args();generate(a.base,a.source,a.output)
