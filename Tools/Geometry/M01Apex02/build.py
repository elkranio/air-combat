"""APEX02A: authored crown relief; deterministic triangulation/export for Unity.
Run with Python + numpy/scipy. Unity conforms the buried rim to actual F ground.
"""
from pathlib import Path
import json, math
from collections import Counter
import numpy as np
from scipy.spatial import Delaunay
from scipy.interpolate import LinearNDInterpolator

# X,Z world positions. Irregular triangular perimeter, not a bent strip.
outline = [(389,806),(412,754),(451,741),(505,764),(554,790),(612,807),
 (674,793),(729,802),(790,767),(850,771),(904,813),(921,860),(888,936),
 (835,1020),(768,1126),(710,1224),(673,1292),(641,1320),(605,1288),
 (551,1205),(505,1118),(458,1037),(417,937)]
# Interior control cage: deliberately unequal summits, oblique ridge spurs and saddles.
# (x,z,world height). Ridge axes do not follow the footprint perimeter.
controls = [
 (447,809,116),(480,790,102),(503,837,139),(474,865,151),(451,919,120),
 (486,965,135),(508,1013,119),(529,1080,152),(546,1114,170),(567,1150,144),
 (587,1192,144),(617,1244,155),(646,1282,109),(655,1235,146),(666,1195,128),
 (615,1169,180),(604,1128,158),(590,1083,98),(568,1037,112),(551,984,104),
 (525,919,115),(544,860,111),(575,840,100),(595,880,146),(610,923,160),
 (634,967,170),(654,1018,144),(646,1066,105),(668,1112,163),(693,1156,172),
 (713,1118,146),(730,1076,128),(749,1042,149),(760,997,165),(789,963,150),
 (813,931,132),(843,891,151),(858,850,122),(823,816,111),(789,844,116),
 (746,855,124),(719,895,143),(689,930,103),(672,891,115),(642,858,135),
 (642,826,105),(707,829,99),(722,970,135),(696,1020,98),(596,1005,137),
 (572,931,104),(660,1164,111),(805,1007,103),(786,1057,101),(724,1185,104),
 (537,1161,85),(482,1055,77),(427,882,75),(879,915,86),
]
poly=np.asarray(outline,float); ends=np.roll(poly,-1,axis=0); edges=ends-poly

def inside(p):
 x,z=p; hit=False
 for (a,b),(c,d) in zip(poly,ends):
  if (b>z)!=(d>z) and x<(c-a)*(z-b)/(d-b)+a: hit=not hit
 return hit

def distance(p):
 t=np.clip(np.sum((p-poly)*edges,axis=1)/np.sum(edges*edges,axis=1),0,1)
 return np.min(np.linalg.norm(p-poly-t[:,None]*edges,axis=1))

# The convex hull is only the buried footprint. The visible silhouette and
# irregular southern shoulders are controlled by the interior relief cage.
from scipy.spatial import ConvexHull
hull=poly[ConvexHull(poly).vertices]; poly=hull; ends=np.roll(poly,-1,axis=0); edges=ends-poly
rimpts=[]
for a,b in zip(poly,ends):
 n=math.ceil(np.linalg.norm(b-a)/17)
 rimpts.extend(a+(b-a)*i/n for i in range(n))
controls=[p for p in controls if inside(p[:2]) and distance(np.array(p[:2]))>6]
coarse=np.array(rimpts+[np.array(p[:2],float) for p in controls]); coarse_h=np.array([35.]*len(rimpts)+[p[2] for p in controls]); interpolator=LinearNDInterpolator(coarse,coarse_h)
rng=np.random.default_rng(20261211)
points=list(coarse)
# staggered anisotropic sampling yields longitudinal facets, not a square grid.
for row,z in enumerate(np.arange(752,1320,27)):
 for x in np.arange(394+(row%2)*11,922,22):
  p=np.array([x,z])+rng.uniform(-5,5,2)
  if inside(p) and distance(p)>9 and min(np.linalg.norm(p-q) for q in points)>10:points.append(p)
points=np.array(points); triangles=Delaunay(points).simplices
out=[]
for a,b,c in triangles:
 p,q,r=points[[a,b,c]]; cr=np.linalg.det(np.array([q-p,r-p]));
 if abs(cr)<1e-5:continue
 if cr>0:b,c=c,b
 out.append([int(a),int(b),int(c)])
cnt=Counter(tuple(sorted((a,b))) for f in out for a,b in zip(f,f[1:]+f[:1]))
bnd=[(b,a) for f in out for a,b in zip(f,f[1:]+f[:1]) if cnt[tuple(sorted((a,b)))]==1]
nxt=dict(bnd);start=min(nxt);rim=[start];p=nxt[start]
while p!=start:rim.append(p);p=nxt[p]
assert len(rim)==len(bnd) and all(i<len(rimpts) for i in rim)
assert len(set(i for f in out for i in f))==len(points)
vals=[]
for i,(x,z) in enumerate(points):
 d=distance(points[i]); t=min(1.,d/30.); fade=t*t*(3-2*t)
 h=float(interpolator(x,z)); assert math.isfinite(h)
 if i>=len(coarse):
  h+= (3.4*math.sin((x-.57*z)/16)+2.2*math.sin((x+.41*z)/23))*fade
 if i in rim:fade=0.
 vals.append(dict(x=round(x,4),z=round(z,4),fade=round(fade,5),height=round(h,4)))
# Check the complete closed mesh, including skirt and bottom, in indexed topology.
n=len(points); r=len(rim); faces=out.copy()
for i,a in enumerate(rim):
 j=(i+1)%r;b=rim[j];faces.extend([(a,b,n+j),(a,n+j,n+i),(n+i,n+j,n+r)])
edges2=Counter((a,b) for f in faces for a,b in zip(f,list(f[1:])+[f[0]]))
assert all(k==1 and edges2.get((b,a))==1 for (a,b),k in edges2.items())
assert n+r+1-len(edges2)//2+len(faces)==2
path=Path(__file__).with_name('shape.json');path.write_text(json.dumps(dict(points=vals,triangles=[i for f in out for i in f],rim=rim),separators=(',',':'))+'\n')
print(f'{n+r+1} vertices, {len(faces)} triangles, {r} rim points, max Y={max(v["height"] for v in vals):.1f}; oriented closed genus-0 mesh')
