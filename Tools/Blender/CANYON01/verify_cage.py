"""Offline geometry checks. Optional numpy/shapely for developer, not Blender build."""
from pathlib import Path
import json, numpy as np
from collections import Counter
from shapely import Polygon, LineString
from shapely.ops import unary_union, polygonize
D=json.loads((Path(__file__).parent/'cage.json').read_text())
def section(o,y):
 p=np.array(o['vertices']);lines=[]
 for t in o['faces']:
  hit=[]
  for i,j in zip(t,t[1:]+t[:1]):
   a,b=p[i],p[j]
   if (a[2]>y)==(b[2]>y):continue
   if a[2]>b[2]:a,b=b,a
   h=a+(b-a)*((y-a[2])/(b[2]-a[2]));hit.append(tuple(np.round(h[:2],7)))
  if len(hit)==2 and hit[0]!=hit[1]:lines.append(LineString(hit))
 polygons=list(polygonize(unary_union(lines)));assert len(polygons)==1,(o['name'],y,len(polygons))
 return polygons[0]
for o in D['objects']:
 p=np.array(o['vertices']);f=np.array(o['faces']);a,b,c=p[f].transpose(1,0,2);normal=np.cross(b-a,c-a)
 assert np.min(np.linalg.norm(normal,axis=1))>1e-6
 assert np.sum(a*np.cross(b,c))/6>0
 directed=Counter((i,j) for t in o['faces'] for i,j in zip(t,t[1:]+t[:1]));assert all(n==1 and directed[j,i]==1 for (i,j),n in directed.items())
 top=[Polygon(p[t,:2]) for t in f[:o['top_faces']]];u=unary_union(top);assert abs(sum(t.area for t in top)-u.area)<1e-5
 print(o['name'],'bounds',p.min(0),p.max(0),'tris',len(f),'volume',round(np.sum(a*np.cross(b,c))/6))
for y in (.001,78.001):
 L,R=[section(o,y) for o in D['objects']];assert not L.intersects(R)
 gaps=[];center=[]
 from shapely import Point
 for z in range(-600,601,2):
  line=LineString([(-2000,z),(2000,z)])
  l=L.intersection(line);r=R.intersection(line);assert not l.is_empty and not r.is_empty,(y,z)
  a=l.bounds[2];b=r.bounds[0];gaps.append(b-a);center.append(Point((a+b)/2,z))
 d=min(min(p.distance(L),p.distance(R)) for p in center)
 print('Y',y,'width',round(min(gaps),2),round(max(gaps),2),'centre clearance',round(d,2))
 assert min(gaps)> (85 if y<1 else 110) and d>35
 if y>1: assert min(gaps)>120
