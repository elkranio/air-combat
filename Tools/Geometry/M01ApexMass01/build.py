import numpy as np, json, math
from scipy.spatial import Delaunay, ConvexHull
from pathlib import Path
rng=np.random.default_rng(1287)
raw=np.array([(450,900),(470,845),(540,808),(650,800),(755,825),(815,875),(825,930),(770,1055),(703,1168),(653,1228),(610,1215),(540,1090),(480,980)],float)
poly=raw[ConvexHull(raw).vertices]
# CCW polygon in XZ; include all boundary points and jittered inner samples.
ends=np.roll(poly,-1,axis=0); edges=ends-poly; lengths=np.linalg.norm(edges,axis=1)
def distance(p):
 return np.min((edges[:,0]*(p[1]-poly[:,1])-edges[:,1]*(p[0]-poly[:,0]))/lengths)
pts=[]
for a,b,l in zip(poly,ends,lengths):
 n=int(math.ceil(l/15));pts.extend(a+(b-a)*t/n for t in range(n))
for z in np.arange(802,1230,15):
 for x in np.arange(450,827,15):
  p=np.array([x,z])+rng.uniform(-4,4,2)
  if distance(p)>9:pts.append(p)
# exact peak anchors and saddles, avoid too-near random points
peaks=[(565,914,191,70,83,-.25),(651,891,211,79,80,.48),(592,1015,232,68,85,.25),(700,1039,215,64,92,-.42),(639,1139,220,53,76,.12)]
anchors=[np.array(p[:2],float) for p in peaks]+[np.array([632,968]),np.array([649,1074])]
pts=[p for p in pts if all(np.linalg.norm(p-a)>8 for a in anchors)]+anchors
pts=np.array(pts); tri=Delaunay(pts).simplices
# form distinct, asymmetric lofts rather than a smooth dome
vals=[]
for x,z in pts:
 d=max(0,distance([x,z])); t=min(1,d/39); fade=t*t*(3-2*t)
 best=0
 for px,pz,h,rx,rz,a in peaks:
  dx,dz=x-px,z-pz; c,s=math.cos(a),math.sin(a); qx=c*dx+s*dz; qz=-s*dx+c*dz
  # asymmetric broad triangular flanks; no point needle
  r=math.hypot(qx/(rx*(1.12 if qx>0 else .9)),qz/(rz*(1.1 if qz<0 else .94)))
  l=max(0,1-r**.91);best=max(best,(h-100)*l)
 # oblique fold/rib relief is broad and fades at rim
 rib=7*math.sin((x-.62*z)/21)*math.sin((z-810)/56)+4*math.sin((x+.48*z)/28)
 h=100+best+rib
 vals.append([round(x,4),round(z,4),round(fade,5),round(h,4)])
# top winding clockwise in XZ -> +Y
out=[]
for a,b,c in tri:
 p,q,r=pts[[a,b,c]]; cross=np.cross(q-p,r-p)
 if abs(cross)<1e-4: continue
 if cross>0:b,c=c,b
 out.append([int(a),int(b),int(c)])
from collections import Counter
cnt=Counter(tuple(sorted((a,b))) for f in out for a,b in zip(f,f[1:]+f[:1]))
# boundary is top-directed CW; invert to make CCW side ring
bnd=[(b,a) for f in out for a,b in zip(f,f[1:]+f[:1]) if cnt[tuple(sorted((a,b)))]==1]
nxt=dict(bnd);start=min(nxt);rim=[start];p=nxt[start]
while p!=start:rim.append(p);p=nxt[p]
assert len(rim)==len(bnd)
assert all(vals[i][2]<1e-6 for i in rim)
# quality
print('points',len(pts),'top faces',len(out),'rim',len(rim),'all faces',len(out)+3*len(rim),'peak',max(v[3]*v[2] for v in vals))
path=Path(__file__).with_name('shape.json');path.write_text(json.dumps({'points':[{'x':x,'z':z,'fade':f,'height':h} for x,z,f,h in vals],'triangles':[i for f in out for i in f],'rim':rim},separators=(',',':'))+'\n')
# rough preview height sampling
for z in range(800,1240,40):
 s=''
 for x in range(440,840,20):
  i=np.argmin(np.sum((pts-[x,z])**2,axis=1)); h=vals[i][2]*vals[i][3] if distance([x,z])>=0 else 0
  s+= 'A' if h>195 else '#' if h>150 else 'o' if h>78 else '.' if h>10 else ' '
 print(z,s)
