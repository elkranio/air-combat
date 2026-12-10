import os, pathlib, numpy as np, trimesh, subprocess
from shapely.geometry import Polygon, Point
from shapely.ops import unary_union
HERE=pathlib.Path(__file__).resolve().parent
D=pathlib.Path(os.environ.get("WALL07_WORK", str(HERE / "work"))).resolve()
D.mkdir(parents=True, exist_ok=True)
pfs={}
for line in (HERE.parent/'Wall07'/'profiles.txt').read_text().splitlines():
 head,rows=line.split('|');n,x,z,top=map(float,head.split());pfs[int(n)]=(np.array([x,z]),np.array([list(map(float,row.split())) for row in rows.split(';')]))
assert set(pfs)==set(range(1,26))
def plane(x,z):return 110.5+.0546875*(x-36)+.009765625*(z+77)
def dirs(p):
 a=np.deg2rad(p[:,0]);return a,np.c_[np.cos(a),np.sin(a)]
polys={i:Polygon(c+dirs(p)[1]*p[:,4,None]) for i,(c,p) in pfs.items()}
def build(i):
 c,p=pfs[i];a,d=dirs(p);n=len(p)
 if i in (4,5,6):
  phase={4:.5,5:2.1,6:3.0}[i]; other=polys[4 if i==5 else 5]
 else:
  phase=i*1.83;other=unary_union([poly for j,poly in polys.items() if j!=i and np.linalg.norm(c-pfs[j][0])<220])
 outer=c+d*p[:,4,None]; signed=np.array([other.boundary.distance(Point(x))*(1 if other.contains(Point(x)) else -1) for x in outer]);j=np.clip((signed+7)/18,0,1);j=j*j*(3-2*j)
 shoulder=np.minimum(p[:,4]-.45,p[:,3]-1.25)
 w=np.maximum((1.15+.30*np.sin(3*a+phase)+.19*np.cos(5*a-phase))*(1-j)+.55*j,.55)
 dep=np.maximum(4.8+.65*np.cos(2*a+phase)+.45*np.sin(5*a+phase),3.8)
 # Keep roof outline and lower rings; move the shoulder to the straight
 # loft between flight-level contour and crown. Blend only on positive X.
 mode=os.environ.get('WALL08F_MODE','A')
 top=shoulder-w
 rim=c+top[:,None]*d
 xz78=c+p[:,3,None]*d
 # exact position on the straight segment in the flattened frame
 t=dep/(plane(xz78[:,0],xz78[:,1])-78.5)
 straight=top+(p[:,3]-top)*t
 x=rim[:,0];z=rim[:,1]
 fade=np.clip((x-2)/24,0,1);fade=fade*fade*(3-2*fade)
 if mode.startswith('A'): amount=float(os.environ.get('WALL08F_A','.96'))*fade
 elif mode=='B': amount=.60*fade
 else:
  # Continuous variable attenuation; fully remove at the three scar mouths.
  mouth=np.maximum.reduce([np.exp(-((x-a)/b)**2-((z-cz)/d0)**2) for a,b,cz,d0 in [(108,65,155,60),(227,65,150,60),(307,75,-140,65)]])
  amount=fade*np.clip(.30+.25*np.sin(x*.038+z*.023)+.20*np.cos(z*.051)+.85*mouth,0,1)
 shoulder=shoulder+(straight-shoulder)*amount
 v=[]
 for ring in range(5):
  r=p[:,ring+1] if ring<3 else shoulder if ring==3 else top
  xz=np.round((c+r[:,None]*d)*1024)/1024
  y=np.full(n,[0,38,78.5][ring])-plane(xz[:,0],xz[:,1]) if ring<3 else -np.round(dep*1024)/1024 if ring==3 else np.zeros(n)
  v.extend(np.c_[xz[:,0],y,xz[:,1]])
 v.extend([[c[0],-plane(*c),c[1]],[c[0],0,c[1]]]); f=[];s=[]
 for ring in range(4):
  for k in range(n):
   j=(k+1)%n;aa=ring*n+k;b=ring*n+j;cc=(ring+1)*n+k;dd=(ring+1)*n+j
   f.extend([[aa,cc,dd],[aa,dd,b]]);s.extend([i,i])
 for k in range(n):
  j=(k+1)%n;f.extend([[5*n,k,j],[5*n+1,4*n+j,4*n+k]]);s.extend([i,0])
 m=trimesh.Trimesh(vertices=v,faces=f,process=False)
 assert m.is_watertight and m.is_winding_consistent and m.volume>0 and m.area_faces.min()>1e-5,(i,m.volume,m.area_faces.min())
 return m,np.array(s)
if __name__=='__main__':
 ms=[build(i) for i in range(1,26)]
 print('solids',len(ms),'faces',sum(len(m.faces) for m,s in ms),flush=True)
 def scad(m):return 'polyhedron(points='+str(m.vertices.tolist())+',faces='+str(m.faces[:,::-1].tolist())+',convexity=10);'
 (D/'union.scad').write_text('union(){\n'+'\n'.join(scad(m) for m,s in ms)+'\n}')
 subprocess.run(['openscad','--export-format','binstl','-o',str(D/'union.stl'),str(D/'union.scad')],check=True)
 u=trimesh.load(D/'union.stl',process=True)
 print('union',len(u.vertices),len(u.faces),u.is_watertight,u.is_winding_consistent,u.volume,'min area',u.area_faces.min(),flush=True)
