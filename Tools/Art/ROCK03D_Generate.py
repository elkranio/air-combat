"""Independent convex rock bodies with broad interlocking rear shoulders.
Run from repo root with numpy, scipy, shapely. No runtime geometry generation.
"""
import json, math, random
from collections import Counter
from pathlib import Path
import numpy as np
from scipy.spatial import ConvexHull
from shapely.geometry import MultiPoint, LineString, Point
from shapely.ops import unary_union
TAU=math.tau
angles=np.linspace(0,TAU,8193)
rot=math.radians(26)
# Unity Y rotation -26 maps x,z to (cos*x-sin*z,sin*x+cos*z).
def center(t):
    x,z=530*math.cos(t),330*math.sin(t)
    return np.array([math.cos(rot)*x-math.sin(rot)*z,math.sin(rot)*x+math.cos(rot)*z])
centers=np.array([center(t) for t in angles]); distances=np.r_[0,np.cumsum(np.linalg.norm(np.diff(centers,axis=0),axis=1))]; length=distances[-1]
def angle(s): return float(np.interp(s%length,distances,angles))
def gap(t): return 56+15*math.sin(2*t+.45)+11*math.sin(3*t-1.1)+3*math.sin(7*t)
def point(s,side,d,y):
    t=angle(s);c=center(t); x,z=c+c/np.linalg.norm(c)*side*(gap(t)+d)
    return [x,y,z]
def body(mid,L,side,rng,variant,i):
    # Each body gets its own footprint, shoulder, and offset crest, not a row of vertices on a shared wall.
    tower=variant==2 and rng.random()<.38
    front=rng.uniform(7,24)+(6 if variant==2 else 0)
    depth=rng.uniform(87,119) if side<0 else rng.uniform(116,155)
    h=rng.uniform(115,155)+(rng.uniform(14,32) if tower else 0)
    shoulder=rng.uniform(99,114)
    lean=rng.uniform(-.17,.17)
    # Wider rear shoulders overlap neighbours at flight height, leaving staggered independent front faces.
    specs=[(-.47,front+12,-5),(-.19,front+rng.uniform(-5,5),-5),(.30,front+rng.uniform(0,9),-5),(.48,front+19,-5),
           (.80,depth*.72,-5),(.61,depth,-5),(-.63,depth,-5),(-.82,depth*.68,-5),
           (-.38,front+8,shoulder+rng.uniform(-9,8)),(.14,front+rng.uniform(3,14),shoulder+rng.uniform(-8,8)),(.43,front+24,shoulder+rng.uniform(-5,6)),
           (-.83,depth*.70,100),(.83,depth*.70,100),(-.70,depth*.93,105),(.71,depth*.94,106),
           (lean-.19,front+depth*.32,h-rng.uniform(5,18)),(lean+.04,front+depth*.24,h),(lean+.25,depth*.66,h-rng.uniform(12,27)),
           (lean-.20,depth*.83,h-rng.uniform(13,30))]
    if tower:
        specs += [(lean+.02,front+depth*.19,h+10),(lean-.11,front+depth*.32,h+3)]
    else:
        specs += [(lean+.34,depth*.47,h-rng.uniform(15,35))]
    # Optional broad low flanks; no high-frequency random displacement.
    specs += [(-.56,front+depth*.23,rng.uniform(26,52)),(.51,front+depth*.20,rng.uniform(32,64))]
    p=np.asarray([point(mid+x*L,side,d,y) for x,d,y in specs],dtype=np.float32).astype(float)
    hull=ConvexHull(p); ids=sorted(hull.vertices); remap={old:new for new,old in enumerate(ids)}
    faces=[]
    for tri,equation in zip(hull.simplices,hull.equations):
        a,b,c=tri; normal=np.cross(p[b]-p[a],p[c]-p[a]);
        if np.dot(normal,equation[:3])<0: b,c=c,b
        # Keep original stone palette; no horizontal base stripe or random checkerboard.
        slot=2 if equation[1]>.62 else 1
        faces.append((remap[a],remap[b],remap[c],slot,0))
    p=p[ids]; edges=Counter(); orient=Counter(); volume=0
    for a,b,c,_,_ in faces:
        assert np.linalg.norm(np.cross(p[b]-p[a],p[c]-p[a]))>1e-4
        volume+=np.dot(p[a],np.cross(p[b],p[c]))/6
        for x,y in [(a,b),(b,c),(c,a)]:
            k=tuple(sorted((x,y)));edges[k]+=1;orient[k]+=1 if x<y else -1
    assert volume>0 and all(n==2 for n in edges.values()) and all(n==0 for n in orient.values())
    return p,faces

def build(variant,side):
    rng=random.Random(31087+variant*239+side*17)
    n=27 if variant==1 else 34
    widths=np.array([rng.uniform(.62,1.52) if variant==1 else rng.uniform(.44,1.67) for _ in range(n)])
    widths=widths/widths.sum()*length
    starts=np.r_[0,np.cumsum(widths)]
    shift=0 if side<0 else 31
    return [body((a+b)/2+shift,b-a,side,rng,variant,i) for i,(a,b) in enumerate(zip(starts,starts[1:]))]
def section(body,y):
    pts,faces=body; hits=[]
    for a,b,c,_,_ in faces:
        for i,j in [(a,b),(b,c),(c,a)]:
            p,q=pts[i],pts[j]
            if (p[1]>y)==(q[1]>y):continue
            v=p+(q-p)*(y-p[1])/(q[1]-p[1]);hits.append((v[0],v[2]))
    return MultiPoint(hits).convex_hull

def validate(pair,y):
    polys=[unary_union([section(b,y) for b in side]) for side in pair]
    a,b=polys
    # Each wall must enclose the origin, no radial escape through rear shoulders.
    for p in polys:
        assert p.geom_type=='Polygon' and len(p.interiors)==1 and not p.covers(Point(0,0)),(y,p.geom_type, len(p.geoms) if hasattr(p,'geoms') else len(p.interiors))
    assert not a.intersects(b)
    low=1e9; high=0; clearance=1e9
    for i in range(1440):
        p=center(i*TAU/1440); u=p/np.linalg.norm(p); c=Point(*p)
        assert not a.covers(c) and not b.covers(c)
        ray=LineString([(0,0),tuple(u*1500)])
        left=a.intersection(ray); right=b.intersection(ray)
        # use projection of every line endpoint; each union can be nonconvex.
        def distances(g):
            if g.geom_type in ('LineString','Point'): return [np.dot(v,u) for v in g.coords]
            return [d for part in g.geoms for d in distances(part)]
        la=max(distances(left)); rb=min(distances(right)); w=rb-la
        assert la<np.linalg.norm(p)<rb
        low=min(low,w);high=max(high,w);clearance=min(clearance,a.distance(c),b.distance(c))
    assert low>=75 and clearance>=30,(y,low,clearance)
    print(f'Y{y:.3f}: radial gap {low:.2f}–{high:.2f}; minimum centreline clearance {clearance:.2f}')

if __name__=='__main__':
    variants=[]
    for v in (1,2):
        pair=[build(v,s) for s in (-1,1)]
        print('H'+str(v),'bodies',sum(map(len,pair)),'triangles',sum(len(f) for side in pair for _,f in side))
        for y in (.001,30.001,55.001,78.001): validate(pair,y)
        variants.append({'bodies':[{'points':[dict(x=float(x),y=float(y),z=float(z)) for x,y,z in p], 'faces':[int(n) for f in faces for n in f]} for side in pair for p,faces in side]})
    Path('Assets/_Project/Editor/ROCK03D_Geometry.json').write_text(json.dumps({'variants':variants},separators=(',',':'))+'\n')
