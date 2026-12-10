"""Generate and validate the editor-importable WALL08A baked asset from WALL07."""
import argparse,pathlib,tempfile,numpy as np,trimesh
from shapely.geometry import Polygon
from shapely.ops import unary_union
import build as g

def export(source,output):
 with tempfile.TemporaryDirectory() as work:
  path=pathlib.Path(work)/'result.npz';g.generate(source,path);new=np.load(path)
  p,f,s=new['v'],new['f'],new['slots'];m=trimesh.Trimesh(vertices=p,faces=f,process=False)
  norm=m.face_normals.copy()
  unchanged=np.max(abs(p[f]-new['source_v'][f]),axis=(1,2))<1e-4
  # Keep original normal overrides on unchanged WALL07/06H faces.
  norm[unchanged]=new['oldnorm'][new['ids'][unchanged]]
  assert np.min(np.einsum('ij,ij->i',norm,m.face_normals))>.94
  weld=np.rint(p.astype(np.float32)/np.float32(.001)).astype(int)
  assert len(np.unique(weld,axis=0))==len(p) and m.euler_number==2
  roof=[Polygon(t[:,[0,2]]) for t in p[f[s==0]]]
  u=unary_union(roof);overlap=sum(t.area for t in roof)-u.area
  assert u.is_valid and abs(overlap)<.001 and u.geom_type=='Polygon'
  print('roof projected overlap',overlap,'unchanged face normals',unchanged.sum())
  a=g.section(m,106);assert a.geom_type=='MultiPolygon' and len(a.geoms)>=3
  print('upper masses at Y106',len(a.geoms))
  fmt=lambda v:format(float(v),'.9g')
  lines=[f'WALL08A {len(p)} {len(f)}']
  lines+=[' '.join(map(fmt,row)) for row in p]
  lines+=[' '.join(map(str,row))+f' {s[i]} '+' '.join(map(fmt,norm[i])) for i,row in enumerate(f)]
  pathlib.Path(output).write_text('\n'.join(lines)+'\n',encoding='utf-8',newline='\n')
if __name__=='__main__':
 ap=argparse.ArgumentParser();ap.add_argument('source');ap.add_argument('output');a=ap.parse_args();export(a.source,a.output)
