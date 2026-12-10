"""Local irregular crown-edge weathering of the clean 08G base; no inland basins."""
import argparse,pathlib,sys,numpy as np,trimesh
from scipy.spatial import Delaunay
from shapely.geometry import Polygon
from shapely.ops import unary_union
HERE=pathlib.Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/'Wall08G'))
from sculpt import section,cleanup
from splitbase import split
from local import split_local
# Independently shaped triangulated patches in tangent/outward coordinates.
# Interior samples: tangent, outward, retreat, drop. Negative drop raises a remnant.
SHAPES={
 'split': ([(-1,-.38),(-.49,-1.03),(.32,-.86),(1,-.41),(.83,.74),(-.85,.78)],[(-.48,.10,.26,.25),(-.15,-.47,.45,.37),(.08,.33,1.,1.),(.47,.19,.32,.54)]),
 'slab': ([(-1,-.24),(-.76,-.77),(.42,-.96),(1,-.29),(.92,.68),(-.98,.65)],[(-.60,.07,.45,.48),(-.20,-.35,.67,.55),(.39,-.27,.83,.66),(.62,.27,1.,.82),(-.28,.38,.9,1.)]),
 'chip': ([(-1,-.24),(-.4,-.79),(.47,-.91),(1,-.12),(.75,.79),(-.82,.73)],[(-.31,-.24,.42,.3),(.06,.19,1.,.86),(.51,.28,.22,1.)]),
 'corner': ([(-1,-.34),(-.52,-.72),(.61,-1.0),(1,.06),(.73,.80),(-.96,.68)],[(-.55,.18,.62,.65),(-.06,.39,1.,1.),(.32,-.44,.32,.43),(.62,.14,.12,.12)]),
 'remnant': ([(-1,-.21),(-.57,-.77),(.51,-.89),(1,-.19),(.95,.83),(-.94,.76)],[(-.58,.22,.85,.85),(-.11,-.29,.08,-.32),(.03,.29,0.,-.30),(.48,.27,.87,1.)]),
 'step': ([(-1,-.30),(-.71,-.89),(.20,-.95),(1,-.28),(.94,.77),(-.97,.70)],[(-.58,.19,.55,.42),(-.24,-.36,.40,.48),(.18,.12,1.,.98),(.63,.39,.69,.65),(.48,-.29,.16,.28)])}
# x,z, outward angle, half-width, inland reach, retreat, drop, shape.
SITES={'n2quiet':(126.63,137.41,106.7,48,57,23,17,'split'),'n1':(68,149,91,36,43,15,12,'corner'),'n2':(126,137,107,48,57,23,17,'split'),'n3':(170,145,84,22,25,9,7,'chip'),'n4':(222,136,82,43,39,19,11,'slab'),'n5':(281,126,60,35,34,14,9,'remnant'),'end1':(351,64,16,30,39,17,13,'step'),'end2':(362.41,-15.67,-6.3,36,36,20,12,'slab'),'end3':(342,-93,-35,31,34,12,10,'corner'),'s1':(274,-140,-69,45,43,19,13,'step'),'s2':(205,-144,-91,30,30,12,8,'chip'),'s3':(139,-151,-101,42,49,21,15,'split'),'s4':(64,-163,-88,27,28,11,7,'remnant')}
MODES={'1':[('n2quiet',.83),('n4',.73),('n5',.62),('end1',.70),('s1',.84),('s4',.58)],'2':[('n1',.65),('n2',1.),('n3',.61),('n4',1.),('n5',.82),('end1',.85),('end3',.73),('s1',1.),('s3',.92),('s4',.69)],'3':[('n1',1.),('n2',1.12),('n3',.9),('n4',1.12),('n5',1.),('end1',1.),('end2',1.),('end3',1.),('s1',1.12),('s2',.76),('s3',1.05),('s4',1.)]}
# H4: preserve H1's two south sites exactly, retain larger northern shapes
# and restore the broad east slab from H3; omit H3's dense south sites and
# overlapping small northern chip. No secondary relief.
MODES['4']=[('n1',.65),('n2quiet',1.0),('n4',1.0),('n5',.82),('end1',.70),('end2',1.),('s1',.84),('s4',.58)]

def patch(spec,strength):
 x,z,angle,width,depth,retreat,drop,kind=spec;a=np.deg2rad(angle);n=np.array([np.cos(a),np.sin(a)]);t=np.array([n[1],-n[0]])
 boundary,core=SHAPES[kind];uv=np.array(boundary+[r[:2] for r in core],float);xy=np.array([x,z])+uv[:,0,None]*width*t+uv[:,1,None]*depth*n
 values=np.zeros((len(xy),3));c=np.array(core);values[len(boundary):,0]=-c[:,2]*retreat*strength*n[0];values[len(boundary):,2]=-c[:,2]*retreat*strength*n[1];values[len(boundary):,1]=-c[:,3]*drop*strength
 tri=Delaunay(xy).simplices;edges=set(tuple(sorted((int(i),int(j)))) for f in tri for i,j in zip(f,np.roll(f,-1)))
 return xy,values,tri,edges
def subdivide(v,f,ids,xy,edges):
 for i,j in sorted(edges):
  p,q=xy[i],xy[j];d=q-p;along=d/np.linalg.norm(d);cross=np.array([-along[1],along[0]]);a=np.array([cross[0],0,cross[1]]);g=np.array([along[0],0,along[1]])
  v,f,ids=split_local(v,f,ids,a,cross@p,[(g,along@p),(-g,-along@q),(np.array([0.,1.,0.]),78.5)])
 return v,f,ids
def field(v,xy,values,tri):
 out=np.zeros_like(v);assigned=np.zeros(len(v),bool);xz=v[:,[0,2]]
 for face in tri:
  a,b,c=xy[face];B=np.column_stack([b-a,c-a]);uv=(xz-a)@np.linalg.inv(B).T;w=np.column_stack([1-uv.sum(axis=1),uv]);inside=(w.min(axis=1)>=-1e-8)&~assigned;out[inside]=w[inside]@values[face];assigned|=inside
 return out
def collapse_slivers(p,v,f,ids):
 # Only a genuinely tiny existing edge with the manifold link condition.
 # No global weld, no tolerance relaxation; never touch the flight ring.
 for _ in range(100):
  m=trimesh.Trimesh(vertices=p,faces=f,process=False)
  bad=np.flatnonzero(m.area_faces<=1e-5)
  if not len(bad):return p,v,f,ids
  face=f[bad[0]];pairs=sorted([(np.linalg.norm(p[a]-p[b]),int(a),int(b)) for a,b in zip(face,np.roll(face,-1))])
  found=False
  for length,a,b in pairs:
   if length>=.035 or min(p[a,1],p[b,1])<=78.51 or min(p[a,0],p[b,0])<=26:continue
   fa=f[np.any(f==a,axis=1)];fb=f[np.any(f==b,axis=1)];both=np.sum(np.isin(f,[a,b]),axis=1)==2
   if both.sum()!=2 or len(set(fa.ravel())&set(fb.ravel()))!=4:continue
   found=True;break
  if not found:raise RuntimeError(('unsafe sliver',p[face],pairs))
  f[f==b]=a;f=f[~both];ids=ids[~both];f[f>b]-=1;p=np.delete(p,b,axis=0);v=np.delete(v,b,axis=0)
 raise RuntimeError('sliver collapse did not converge')
def generate(source,output,mode):
 data=np.load(source);v,f,s=data['v'],data['f'],data['slots'];cuts=data['cuts'];orig=trimesh.Trimesh(vertices=v,faces=f,process=False)
 ids=np.arange(len(f));v,f,ids=split(v,f,ids,np.array([0.,1.,0.]),78.5);patches=[patch(SITES[key],strength) for key,strength in MODES[mode]]
 for xy,values,tri,edges in patches:v,f,ids=subdivide(v,f,ids,xy,edges)
 p=v.copy();x,y,z=v.T;h=110.5+.0546875*(x-36)+.009765625*(z+77)+np.interp(x,cuts,[27,16,16,0,0,-10]);frac=np.clip((y-78.5)/(h-78.5),0,1)
 delta=sum((field(v,xy,values,tri) for xy,values,tri,edges in patches),np.zeros_like(v));p+=delta*frac[:,None]
 p=p.astype(np.float32).astype(float);p,v,f,ids=cleanup(p,v,f,ids);p,v,f,ids=collapse_slivers(p,v,f,ids);m=trimesh.Trimesh(vertices=p,faces=f,process=False);tags=s[ids];roof=tags==0;upper=(p[f][:,:,1].min(axis=1)>78.49)&~roof;a,b=section(orig,78.001),section(m,78.001)
 def projected(mask):
  polys=[Polygon(t[:,[0,2]]) for t in p[f[mask]]];polys=[t for t in polys if t.area>1e-10];u=unary_union(polys);return u,sum(t.area for t in polys)-u.area
 u,overlap=projected(roof);uu,uo=projected(p[f][:,:,1].min(axis=1)>=78.49999);bad=np.flatnonzero(upper&(m.face_normals[:,1]<-1e-5));badarea=np.flatnonzero(m.area_faces<=1e-5)
 print('H'+mode,len(p),len(f),'area',m.area_faces.min(),'bad upper',len(bad),'roof overlap',overlap,'upper overlap',uo,'Y78 delta',a.boundary.hausdorff_distance(b.boundary),'area diff',a.symmetric_difference(b).area,'roof min',p[f[roof]][:,:,1].min(),flush=True)
 if len(bad):print('bad upper faces',p[f[bad[:5]]],flush=True)
 if len(badarea):print('bad area faces',p[f[badarea[:5]]],flush=True)
 np.savez(str(output)+'.npz',v=p,f=f,slots=tags)
 assert m.is_watertight and m.is_winding_consistent and m.volume>0 and m.euler_number==2 and len(m.split())==1
 assert m.area_faces.min()>1e-5 and np.all(m.face_normals[roof,1]>0) and not len(bad)
 assert abs(overlap)<.001 and u.is_valid and u.geom_type=='Polygon'
 assert abs(uo)<.001 and uu.is_valid and uu.geom_type=='Polygon'
 assert a.boundary.hausdorff_distance(b.boundary)<.005 and p[f[roof]][:,:,1].min()>78.5
 weld=np.rint(p.astype(np.float32)/np.float32(.001)).astype(int);assert len(np.unique(weld,axis=0))==len(p)
 normals=m.face_normals.copy()
 # Reuse exact accepted 06H ramp normal corrections on the unchanged side.
 patches06=[([[-46.25275040,115.60158539,-118.18734741],[-32.5,106.25530243,-128.05688477],[-32.5,106.13324738,-128.08312988]],[-.48776508,.18351838,-.85346718],[-.35166537,.40818467,-.84244688]),([[-46.25275040,115.60158539,-118.18734741],[-32.5,106.13324738,-128.08312988],[-46.44364548,114.10562897,-118.39978790]],[-.48780756,.18344728,-.85345819],[-.35166537,.40818467,-.84244688]),([[-32.5,106.25530243,-128.05688477],[-31.36816406,106.30926514,-128.86914062],[-32.5,106.13324738,-128.08312988]],[-.57980486,.17127936,-.79654862],[-.56947425,.35842570,-.73975002])]
 for pts,before,after in patches06:
  one=trimesh.Trimesh(vertices=pts,faces=[[0,1,2]],process=False);_,dist,_=trimesh.proximity.closest_point_naive(one,m.triangles_center);hit=np.flatnonzero((dist<.01)&(normals@np.array(before)>.999)&~roof);assert len(hit)==1,hit;normals[hit]=np.array(after)/np.linalg.norm(after)
 assert np.min(np.einsum('ij,ij->i',normals,m.face_normals))>.94
 fmt=lambda v:format(float(v),'.9g');lines=[f'WALL08H{mode} {len(p)} {len(f)}']+[' '.join(map(fmt,row)) for row in p];lines+=[' '.join(map(str,row))+f' {tags[i]} '+' '.join(map(fmt,normals[i])) for i,row in enumerate(f)];pathlib.Path(output).write_text('\n'.join(lines)+'\n',encoding='utf-8',newline='\n')
if __name__=='__main__':
 ap=argparse.ArgumentParser();ap.add_argument('source');ap.add_argument('output');ap.add_argument('mode',choices=MODES);a=ap.parse_args();generate(a.source,a.output,a.mode)
