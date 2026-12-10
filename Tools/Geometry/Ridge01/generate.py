"""RIDGE01: authored crest and transverse ribs. Output is a relative-height mesh.
Unity fits its buried foot to sampled saved M01 ground; no runtime generation.
"""
from pathlib import Path
import argparse
import numpy as np
import trimesh
from shapely.geometry import Polygon
from shapely import constrained_delaunay_triangles
from collections import Counter

# x, crest z, height above ground, south/north extent, south/north upper rib
# elevations (fractions). Intentionally unequal peaks, saddles, flank volumes.
STATIONS = [
 (-425, -12, 57, 78, 64, .70, .52),
 (-377, -27, 105, 117, 92, .62, .83),
 (-321, -6, 164, 151, 110, .79, .58),
 (-260, 12, 218, 183, 142, .67, .74),
 (-217, 25, 168, 160, 155, .58, .81),
 (-161, 17, 117, 131, 135, .76, .64),
 (-104, -13, 155, 163, 109, .83, .67),
 (-53, -32, 192, 154, 145, .71, .76),
 (5, -17, 143, 113, 161, .55, .82),
 (54, 7, 111, 102, 111, .70, .58),
 (109, 29, 151, 143, 139, .83, .67),
 (158, 20, 179, 170, 125, .64, .77),
 (208, 0, 133, 134, 108, .75, .62),
 (261, -20, 103, 107, 120, .62, .80),
 (314, -30, 147, 143, 103, .78, .65),
 (365, -16, 106, 96, 93, .64, .77),
 (417, 3, 54, 66, 70, .55, .64),
]
# Non-periodic deliberate offsets, not per-vertex random displacement.
SX=[-8,12,-16,11,18,-5,-19,7,17,-13,5,-11,19,-7,-15,12,4]
NX=[11,-9,17,-13,5,16,-11,15,-18,8,13,-17,4,19,-8,-12,7]
MID=[.34,.23,.43,.30,.40,.26,.38,.28,.45,.27,.39,.30,.24,.42,.31,.38,.22]
FOOT=[.11,.16,.13,.09,.18,.12,.17,.10,.14,.12,.16,.10,.18,.11,.14,.12,.09]

def geometry():
    p=[(-485, -12, -9)] # x,z,relative height, later reorder x,y,z
    rows=[]
    for i,(x,z,h,sw,nw,sr,nr) in enumerate(STATIONS):
        rows.append(list(range(len(p),len(p)+9)))
        p.extend([
          (x+SX[i]*.75,z-sw,-9),
          (x+SX[i],z-sw*(.77+.03*(i%3)),h*FOOT[i]),
          (x+SX[i]*1.15,z-sw*(.51+.055*(i%3)),h*MID[i]),
          (x+SX[i]*.8,z-sw*(.23+.045*((i+1)%3)),h*sr),
          (x,z,h),
          (x+NX[i]*.8,z+nw*(.22+.04*((i+2)%3)),h*nr),
          (x+NX[i]*1.1,z+nw*(.48+.045*((i+1)%3)),h*MID[(i+5)%len(MID)]),
          (x+NX[i],z+nw*(.76+.04*((i+2)%3)),h*FOOT[(i+4)%len(FOOT)]),
          (x+NX[i]*.75,z+nw,-9),
        ])
    end=len(p);p.append((480,10,-9));p=np.array(p,float)[:,[0,2,1]]
    f=[]; tags=[]
    def top(a,b,c):
        v=p[[a,b,c]];n=np.cross(v[1]-v[0],v[2]-v[0]);assert abs(n[1])>1e-4
        if n[1]<0:a,c=c,a
        # Broad altitude and slope-dependent material transition; all geometry
        # remains identical if palette is later revised. No white cap in A+B.
        height=v[:,1].mean();slope=np.linalg.norm(n[[0,2]])/abs(n[1]);x=v[:,0].mean();z=v[:,2].mean()
        cutoff=36+7*np.sin(x*.014)+5*np.cos(z*.035+x*.007)
        slot=0 if height<cutoff else 1 if height<cutoff+22 and slope<1.6 else 2
        f.append((a,b,c));tags.append(slot)
    for j in range(8):top(0,rows[0][j],rows[0][j+1]);top(end,rows[-1][j+1],rows[-1][j])
    for i in range(len(rows)-1):
        a,b=rows[i],rows[i+1]
        for j in range(8):
            # Alternate the dominant diagonal but prefer a split that leaves
            # broad valid XZ triangles. Crest and shoulder lines are retained.
            q=[a[j],a[j+1],b[j+1],b[j]]
            choices=[[(q[0],q[1],q[2]),(q[0],q[2],q[3])],[(q[0],q[1],q[3]),(q[1],q[2],q[3])]]
            def quality(ts):
                ns=[np.cross(p[t[1]]-p[t[0]],p[t[2]]-p[t[0]])[1] for t in ts]
                return min(abs(n) for n in ns) if ns[0]*ns[1]>0 else -1
            k=(i+j+(i//3))%2
            if quality(choices[k])<.45*quality(choices[1-k]):k=1-k
            for t in choices[k]:top(*t)
    ntop=len(f)
    # The perimeter is defined by the actual oriented top edges. Use the same
    # projected polygon for the buried bottom; no overlapping solid bodies.
    edges=Counter();direct={}
    for a,b,c in f:
        for u,v in [(a,b),(b,c),(c,a)]:
            k=tuple(sorted((u,v)));edges[k]+=1;direct[k]=(u,v)
    boundary=[direct[k] for k,n in edges.items() if n==1]
    nxt=dict(boundary);loop=[boundary[0][0]]
    while nxt[loop[-1]]!=loop[0]:loop.append(nxt[loop[-1]])
    assert len(loop)==len(boundary)
    poly=Polygon(p[loop][:,[0,2]]);assert poly.is_valid and poly.area>0
    top_polys=[Polygon(p[list(t)][:,[0,2]]) for t in f]
    assert abs(sum(t.area for t in top_polys)-poly.area)<1e-5
    assert all(poly.covers(t) for t in top_polys)
    bottom={i:len(p)+j for j,i in enumerate(loop)}
    p=np.vstack([p,np.array([(p[i,0],-70,p[i,2]) for i in loop])])
    for u,v in boundary:
        f.extend([(v,u,bottom[u]),(v,bottom[u],bottom[v])]);tags.extend([0,0])
    lookup={(p[i,0],p[i,2]):bottom[i] for i in loop}
    for tri in constrained_delaunay_triangles(poly).geoms:
        a,b,c=[lookup[tuple(q)] for q in list(tri.exterior.coords)[:3]]
        if np.cross(p[b]-p[a],p[c]-p[a])[1]>0:a,c=c,a
        f.append((a,b,c));tags.append(0)
    p=p.astype(np.float32);f=np.array(f);tags=np.array(tags)
    mesh=trimesh.Trimesh(vertices=p,faces=f,process=False)
    assert mesh.is_watertight and mesh.is_winding_consistent and mesh.volume>0 and mesh.euler_number==2 and len(mesh.split())==1
    assert mesh.area_faces.min()>1e-5 and (mesh.face_normals[:ntop,1]>0).all()
    print(f'{len(p)} vertices, {len(f)} triangles, {ntop} visible upper faces, min area {mesh.area_faces.min():.3f}, volume {mesh.volume:.2f}')
    print('material top counts',np.bincount(tags[:ntop]));print('bounds',mesh.bounds)
    return p,f,tags,ntop,loop

def main():
    ap=argparse.ArgumentParser();ap.add_argument('out',type=Path);a=ap.parse_args()
    p,f,t,ntop,loop=geometry()
    lines=[f'RIDGE01 {len(p)} {len(f)} {ntop}']+[' '.join(f'{v:.9g}' for v in q) for q in p]
    lines+=[' '.join(map(str,(*q,s))) for q,s in zip(f,t)]
    a.out.write_text('\n'.join(lines)+'\n',encoding='utf-8',newline='\n')
if __name__=='__main__':main()
