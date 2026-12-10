"""RIDGE02: authored crest and transverse ribs. Output is a relative-height mesh.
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
def geometry():
    # Three longitudinal lanes per original interval. Narrow downhill ribs,
    # staggered gullies, nonuniform widths. No noise on the old triangles.
    a=np.asarray(STATIONS,float)
    t=np.arange(49)/3
    st=np.stack([np.interp(t,np.arange(len(a)),a[:,k]) for k in range(7)],axis=1)
    p=[(-485*.65,-12*.65,-9)]
    rows=[]
    # Offsets and strengths cycle independently on opposite faces; main crest
    # stays calm, flanks carry the directionality. All stations are ordered X.
    south=[.95,-.65,.35,-.9,.75,-.25,.60,-.85,.22,.85,-.55,.45,-.75,.15,.65,-.4,.9]
    north=[-.45,.85,-.75,.18,.65,-.3,.95,-.6,.38,-.88,.5,-.2,.72,-.63,.24,.8,-.52]
    for i,(x,z,h,sw,nw,sr,nr) in enumerate(st):
        x,z,h,sw,nw=np.array([x,z,h,sw,nw])*.65
        j=i//3;k=i%3
        x+= [0,1.9,-1.7][k]
        if k:h+= [0,2.1,-1.8][k]*np.sin(i*.87)
        z+= 2.8*np.sin(i*.71)+1.4*np.sin(i*1.67)
        s=south[i%len(south)];n=north[i%len(north)]
        sw*=1+.105*s;nw*=1+.105*n
        # Mid-slope height differences and staggered toe/slope widths create
        # actual buttresses and recessed gullies, not merely painted stripes.
        rows.append(list(range(len(p),len(p)+7)))
        p.extend([
          (x+2.6*s,z-sw,-9),
          (x+3.0*s,z-sw*(.70+.055*s),h*(.16+.065*s)),
          (x+2.2*s,z-sw*(.36+.055*s),h*(.55+.16*s)),
          (x,z,h),
          (x+2.1*n,z+nw*(.34+.055*n),h*(.56+.16*n)),
          (x+3.1*n,z+nw*(.71+.055*n),h*(.16+.065*n)),
          (x+2.5*n,z+nw,-9),
        ])
    end=len(p);p.append((480*.65,10*.65,-9));p=np.array(p,float)[:,[0,2,1]]
    f=[]; tags=[]
    def top(a,b,c):
        v=p[[a,b,c]];n=np.cross(v[1]-v[0],v[2]-v[0]);assert abs(n[1])>1e-4
        if n[1]<0:a,c=c,a
        height=v[:,1].mean();slope=np.linalg.norm(n[[0,2]])/abs(n[1]);x=v[:,0].mean();z=v[:,2].mean()
        # Allow green to climb gentle gullies and retreat from exposed spurs.
        cutoff=23+7*np.sin(x*.068+z*.035)+5*np.cos(z*.077-x*.031)-6*np.clip(slope-.65,0,1.6)
        slot=0 if height<cutoff else 1 if height<cutoff+13 and slope<1.6 else 2
        f.append((a,b,c));tags.append(slot)
    for j in range(6):top(0,rows[0][j],rows[0][j+1]);top(end,rows[-1][j+1],rows[-1][j])
    for i in range(len(rows)-1):
        a,b=rows[i],rows[i+1]
        for j in range(6):
            q=[a[j],a[j+1],b[j+1],b[j]]
            choices=[[(q[0],q[1],q[2]),(q[0],q[2],q[3])],[(q[0],q[1],q[3]),(q[1],q[2],q[3])]]
            def quality(ts):
                ns=[np.cross(p[t[1]]-p[t[0]],p[t[2]]-p[t[0]])[1] for t in ts]
                return min(abs(n) for n in ns) if ns[0]*ns[1]>0 else -1
            k=(i+j+(i//3))%2
            if quality(choices[k])<.45*quality(choices[1-k]):k=1-k
            for tr in choices[k]:top(*tr)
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
    lines=[f'RIDGE02 {len(p)} {len(f)} {ntop}']+[' '.join(f'{v:.9g}' for v in q) for q in p]
    lines+=[' '.join(map(str,(*q,s))) for q,s in zip(f,t)]
    a.out.write_text('\n'.join(lines)+'\n',encoding='utf-8',newline='\n')
if __name__=='__main__':main()
