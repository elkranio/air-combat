"""RIDGE03: authored branching alpine relief, irregular planar triangulation.
Output is relative height; Unity seats on the retained M01 F ground excerpt.
No runtime geometry or repeated transverse ribs.
"""
from pathlib import Path
import argparse
from collections import Counter
import numpy as np
import trimesh
from scipy.spatial import Delaunay
from shapely.geometry import Polygon, Point
from shapely import constrained_delaunay_triangles

# X,Z,relative Y. Backbone and independent off-axis branches, not cross-sections.
CREST=np.array([(-264,-18,75),(-231,-16,113),(-181,6,147),(-133,24,112),(-90,38,124),(-49,13,105),(-10,-13,137),(49,-31,111),(94,-10,124),(139,22,106),(188,38,132),(230,14,106),(263,-5,74)],float)
BRANCHES=[[( -181,6,147),(-205,-42,118),(-235,-84,77),(-258,-116,27)],
 [(-181,6,147),(-157,66,119),(-118,105,73),(-84,143,23)],
 [(-90,38,124),(-52,83,98),(-8,125,55),(9,153,15)],
 [(-10,-13,137),(-42,-53,113),(-63,-99,77),(-94,-150,22)],
 [(-10,-13,137),(30,28,112),(63,69,85),(90,115,24)],
 [(94,-10,124),(123,-61,100),(153,-105,61),(171,-126,17)],
 [(188,38,132),(213,77,102),(250,119,60),(250,136,18)],
 [(188,38,132),(185,-16,102),(205,-56,69),(251,-94,22)]]
# Convex outer buried footprint; real visible grassline is irregular within it.
# Independently placed low foothills soften the outline, not a colored skirt.
FOOT=[(-322,-16),(-305,-91),(-253,-145),(-166,-171),(-62,-183),(40,-178),(146,-158),(235,-137),(304,-83),(321,-12),(306,76),(266,143),(165,167),(50,180),(-66,174),(-180,154),(-274,106),(-311,52)]
LOW=[(-280,-65,15),(-145,-121,24),(-12,-146,27),(65,-115,20),(245,-67,16),(-253,48,20),(-175,106,28),(-35,146,26),(110,130,21),(277,87,20)]

def geometry():
    rng=np.random.default_rng(8143)
    outer=Polygon(FOOT); assert outer.is_valid and outer.equals(outer.convex_hull)
    # Irregular open point cloud: sampled feature lines and broad slope planes.
    # Delaunay chooses diagonal edges in XZ; each inserted feature is a genuine
    # height control, not a color-only crease or a periodic profile.
    anchors=np.vstack([CREST,*[np.array(b)[1:] for b in BRANCHES],LOW])
    points=[(float(x),float(z)) for x,z in FOOT]
    h=[-9.]*len(points)
    def add(x,z,y):
        if min(np.linalg.norm(np.asarray(points)-[x,z],axis=1))<.1: return
        assert outer.contains(Point(x,z));points.append((x,z));h.append(y)
    for x,z,y in anchors:add(x,z,y)
    # Crest/branch surfaces are blended as broad conical envelopes. Different
    # branch directions create downhill triangles without repetitive grooves.
    segments=[]
    for line in [CREST,*BRANCHES]:
        for a,b in zip(line,line[1:]):segments.append((np.array(a),np.array(b)))
    def field(x,z):
        q=np.array([x,z]);best=-9.
        for a,b in segments:
            d=b[:2]-a[:2];u=np.clip(np.dot(q-a[:2],d)/np.dot(d,d),0,1)
            c=a[:2]+u*d;v=a[2]+u*(b[2]-a[2]);dist=np.linalg.norm(q-c)
            # Strong slopes near crest, widening gentler grass at base.
            best=max(best,v-1.11*dist-.0019*dist*dist)
        for ax,az,ay in LOW:best=max(best,ay-.48*np.hypot(x-ax,z-az))
        distance=outer.boundary.distance(Point(x,z))
        best=min(best,-9+distance*1.05)
        # Broad asymmetrical relief, no alternating profile or per-face noise.
        if best>0:best+=3.8*np.sin(x*.038+z*.019)+2.4*np.cos(z*.051-x*.022)
        return max(-7.8,best)
    for k in range(16000):
        if len(points)>=330:break
        x=rng.uniform(-320,320);z=rng.uniform(-180,180)
        if not outer.contains(Point(x,z)) or outer.boundary.distance(Point(x,z))<7:continue
        y=field(x,z);spacing=12.8 if y>65 else 19.5 if y>27 else 25
        if np.min(np.linalg.norm(np.asarray(points)-[x,z],axis=1))<spacing:continue
        add(x,z,y)
    p=np.array([(x,y,z) for (x,z),y in zip(points,h)],float)
    triangles=Delaunay(np.asarray(points)).simplices
    # The design must be an unbroken separator at cruise height, with no
    # isolated flyable pocket. Only fill enclosed sublevel pockets locally.
    links=[set() for _ in points]
    for tri in triangles:
        for a,b in zip(tri,np.roll(tri,-1)):links[a].add(b);links[b].add(a)
    low={i for i in range(len(p)) if p[i,1]<=66.001}
    outside=set(range(len(FOOT)));todo=list(outside)
    while todo:
        for j in links[todo.pop()]&low-outside:outside.add(j);todo.append(j)
    pockets=low-outside
    for i in pockets:p[i,1]=69.0
    print('Local enclosed cruise-plane pockets filled:',len(pockets))
    f=[];tags=[]
    for tri in triangles:
        a,b,c=map(int,tri);n=np.cross(p[b]-p[a],p[c]-p[a]);
        if n[1]<0:a,c=c,a;n=-n
        x,y,z=p[[a,b,c]].mean(axis=0);slope=np.linalg.norm(n[[0,2]])/n[1]
        # Large green foothills and irregular uphill tongues. Snow gathers on
        # higher, gentler faces; some steeper rock remains exposed at the crown.
        grass=35+9*np.sin(x*.027+z*.037)+5*np.cos(z*.045-x*.021)-10*max(0,slope-.65)
        snow=99+9*np.sin(x*.047-z*.029)+5*np.cos(z*.059+x*.026)+12*max(0,slope-1.15)
        slot=0 if y<grass else 1 if y<grass+10 and slope<1.3 else 3 if y>snow else 2
        f.append((a,b,c));tags.append(slot)
    ntop=len(f);edges=Counter();direct={}
    for a,b,c in f:
        for u,v in [(a,b),(b,c),(c,a)]:
            k=tuple(sorted((u,v)));edges[k]+=1;direct[k]=(u,v)
    boundary=[direct[k] for k,n in edges.items() if n==1];nxt=dict(boundary);loop=[boundary[0][0]]
    while nxt[loop[-1]]!=loop[0]:loop.append(nxt[loop[-1]])
    assert len(loop)==len(boundary)==len(FOOT) and set(loop)==set(range(len(FOOT)))
    poly=Polygon(p[loop][:,[0,2]]);top_polys=[Polygon(p[list(t)][:,[0,2]]) for t in f]
    assert poly.is_valid and abs(sum(t.area for t in top_polys)-poly.area)<1e-5 and all(poly.covers(t) for t in top_polys)
    bottom={i:len(p)+j for j,i in enumerate(loop)}
    p=np.vstack([p,np.array([(p[i,0],-70,p[i,2]) for i in loop])])
    for u,v in boundary:f.extend([(v,u,bottom[u]),(v,bottom[u],bottom[v])]);tags.extend([0,0])
    lookup={(p[i,0],p[i,2]):bottom[i] for i in loop}
    for tri in constrained_delaunay_triangles(poly).geoms:
        a,b,c=[lookup[tuple(q)] for q in list(tri.exterior.coords)[:3]]
        if np.cross(p[b]-p[a],p[c]-p[a])[1]>0:a,c=c,a
        f.append((a,b,c));tags.append(0)
    p=p.astype(np.float32);f=np.array(f);tags=np.array(tags)
    mesh=trimesh.Trimesh(vertices=p,faces=f,process=False)
    assert mesh.is_watertight and mesh.is_winding_consistent and mesh.volume>0 and mesh.euler_number==2 and len(mesh.split())==1
    assert mesh.area_faces.min()>1e-5 and (mesh.face_normals[:ntop,1]>0).all()
    print(f'{len(p)} vertices, {len(f)} triangles, {ntop} top; min face area {mesh.area_faces.min():.3f}; material counts {np.bincount(tags[:ntop])}')
    return p,f,tags,ntop,loop

def main():
    ap=argparse.ArgumentParser();ap.add_argument('out',type=Path);a=ap.parse_args()
    p,f,t,ntop,loop=geometry()
    lines=[f'RIDGE03 {len(p)} {len(f)} {ntop}']+[' '.join(f'{v:.9g}' for v in q) for q in p]
    lines+=[' '.join(map(str,(*q,s))) for q,s in zip(f,t)]
    a.out.write_text('\n'.join(lines)+'\n',encoding='utf-8',newline='\n')
if __name__=='__main__':main()
