"""WALL08I: signed low-amplitude inland relief on an exact baked H variant.
Only planar crown faces are replaced. All primary fractures, walls, ramp,
outline and flight section are retained. Offline, no Unity dependencies.
"""
import argparse
from pathlib import Path
from collections import defaultdict, Counter
import numpy as np
import trimesh
from shapely import constrained_delaunay_triangles
from shapely.geometry import Polygon, Point
from shapely.ops import unary_union

# Sparse, deliberately asymmetric controls (x, z, delta y). Not repeated pockets.
# Negative and positive broad folds; quiet zero nodes taper the ends.
WEST=[(55.2,96.7,.0),(72.4,71.8,2.1),(93.6,58.4,-3.3),
      (112.8,36.1,-2.1),(73.1,18.3,1.4),(100.4,-12.6,3.8),
      (128.3,-24.5,1.8),(67.5,-50.2,-1.7),(88.7,-78.3,-.6),
      (115.1,-71.7,1.5),(48.6,-95.1,0.)]
EAST=[(191.4,83.8,0.),(210.7,72.4,-2.6),(236.9,62.2,-3.5),
      (261.2,76.8,1.8),(288.6,69.3,2.9),(269.7,43.2,5.1),
      (248.4,26.7,2.9),(219.6,18.2,-1.4),(191.7,-8.6,0.),
      (292.4,8.3,1.8),(320.3,-12.2,-.8),(281.2,-32.4,-2.8),
      (244.8,-49.6,-1.7),(203.2,-62.8,1.9),(228.6,-83.3,2.7),
      (265.3,-78.2,0.)]

def load(path):
    lines=Path(path).read_text().splitlines();header,nv,nf=lines[0].split();nv,nf=int(nv),int(nf)
    v=np.array([list(map(float,l.split())) for l in lines[1:1+nv]],np.float32).astype(float)
    rows=np.array([list(map(float,l.split())) for l in lines[1+nv:]])
    assert len(rows)==nf and header in ('WALL08H4',)
    return header,v,rows[:,:3].astype(int),rows[:,3].astype(int),rows[:,4:]

def baseheight(v):
    x,_,z=np.asarray(v).T
    return 110.5+.0546875*(x-36)+.009765625*(z+77)+np.interp(x,[-220.5,-194.5,-54.5,-32.5,147.5,171.5],[27,16,16,0,0,-10])

def edge(a,b):return tuple(sorted((int(a),int(b))))
def edges(f):return [edge(a,b) for a,b in zip(f,np.roll(f,-1))]
def cross(a,b):return a[0]*b[1]-a[1]*b[0]
def area2(a,b,c):return cross(b-a,c-a)
def oriented(f,xy):
    a,b,c=f
    return (a,b,c) if area2(xy[a],xy[b],xy[c])>0 else (a,c,b)

def legalize(tris,xy,boundary):
    # Constrained Delaunay improvement. No boundary edge can flip.
    for _ in range(12000):
        adj=defaultdict(list)
        for i,t in enumerate(tris):
            for k in edges(t):adj[k].append(i)
        flipped=False
        for (a,b),ij in adj.items():
            if (a,b) in boundary or len(ij)!=2:continue
            i,j=ij;c=next(q for q in tris[i] if q not in (a,b));d=next(q for q in tris[j] if q not in (a,b))
            if c==d or edge(c,d) in adj:continue
            A,B,C,D=(xy[k] for k in (a,b,c,d))
            if area2(C,D,A)*area2(C,D,B)>=-1e-14:continue
            # Opposite angles > pi indicates illegal internal edge.
            u,w=A-C,B-C; U,W=A-D,B-D
            angles=np.arctan2(abs(cross(u,w)),u@w)+np.arctan2(abs(cross(U,W)),U@W)
            if angles<=np.pi+1e-8:continue
            if min(abs(area2(C,D,A)),abs(area2(C,D,B)))<=2.1e-5:continue
            tris[i]=oriented((c,d,a),xy);tris[j]=oriented((d,c,b),xy);flipped=True;break
        if not flipped:return tris
    raise RuntimeError('edge legalization did not converge')

def remesh(poly,oldfaces,verts,controls):
    # Polygon comes from original planar roof faces; preserve each boundary
    # vertex exactly, even collinear points joining the primary fracture mesh.
    boundary={k for k,n in Counter(k for f in oldfaces for k in edges(f)).items() if n==1}
    bid=set(q for k in boundary for q in k); lookup={tuple(verts[q][[0,2]]):q for q in bid}
    assert len(lookup)==len(bid)
    xy={q:verts[q][[0,2]] for q in bid}; tris=[]
    for g in constrained_delaunay_triangles(poly).geoms:
        t=tuple(lookup[tuple(c)] for c in list(g.exterior.coords)[:3]);tris.append(oriented(t,xy))
    assert {k for k,n in Counter(k for f in tris for k in edges(f)).items() if n==1}==boundary
    used=0
    for x,z,delta in controls:
        point=np.array([x,z]);p=Point(point)
        if not poly.contains(p) or poly.boundary.distance(p)<8:continue
        # All authored points are inside one triangle (never a seam point).
        for i,t in enumerate(tris):
            A,B,C=(xy[q] for q in t)
            if min(area2(A,B,point),area2(B,C,point),area2(C,A,point))>1e-6:break
        else:raise RuntimeError(('interior sample on triangulation edge',point))
        q=len(verts);v=np.array([x,0.,z]);v[1]=baseheight(v[None,:])[0]+delta;verts.append(v);xy[q]=point
        a,b,c=t;tris[i]=(a,b,q);tris.extend([(b,c,q),(c,a,q)]);used+=1
    assert used>=len(controls)-3,(used,len(controls))
    tris=legalize(tris,xy,boundary)
    assert {k for k,n in Counter(k for f in tris for k in edges(f)).items() if n==1}==boundary
    # XZ CCW gives negative Unity Y; reverse winding.
    return [(a,c,b) for a,b,c in tris],used

def projection(v,f):
    ps=[Polygon(t[:,[0,2]]) for t in v[f]];ps=[p for p in ps if p.area>1e-10];u=unary_union(ps)
    return u,sum(p.area for p in ps)-u.area

def section(m,y):
    sec=m.section(plane_origin=[0,y,0],plane_normal=[0,1,0]);assert sec is not None
    return unary_union([Polygon(l[:,[0,2]]) for l in sec.discrete if Polygon(l[:,[0,2]]).is_valid])

def generate(source,output):
    header,v,f,s,n=load(source);orig=trimesh.Trimesh(vertices=v,faces=f,process=False)
    d=v[:,1]-baseheight(v);verts=list(v.copy());removed=np.zeros(len(f),bool);new=[]
    for lo,hi,controls in [(26,147.5,WEST),(171.5,400,EAST)]:
        selected=(s==0)&(np.max(abs(d[f]),axis=1)<.00015)&(v[f][:,:,0].min(axis=1)>=lo-1e-6)&(v[f][:,:,0].max(axis=1)<=hi+1e-6)
        union=unary_union([Polygon(t[:,[0,2]]) for t in v[f[selected]]]);poly=max(union.geoms,key=lambda p:p.area) if union.geom_type=='MultiPolygon' else union
        assert poly.is_valid and poly.geom_type=='Polygon' and poly.area>20000
        # Ignore isolated tiny islands. The actual component is defined by its original faces.
        sel=np.flatnonzero(selected);sel=np.array([i for i in sel if poly.covers(Point(v[f[i]][:,[0,2]].mean(axis=0)))])
        faces,used=remesh(poly,f[sel],verts,controls);removed[sel]=True;new.extend(faces)
        print(header,lo,'replaced',len(sel),'with',len(faces),'controls',used,flush=True)
    ff=np.vstack([f[~removed],new]);tags=np.r_[s[~removed],np.zeros(len(new),int)]
    p=np.asarray(verts,dtype=np.float32).astype(float);used,inv=np.unique(ff,return_inverse=True);p=p[used];ff=inv.reshape(-1,3)
    m=trimesh.Trimesh(vertices=p,faces=ff,process=False);norm=m.face_normals.copy();norm[:sum(~removed)]=n[~removed]
    # Verify original triangles (including every primary fracture, wall and ramp)
    # survive bit-exactly, and roof boundary is identical.
    assert np.array_equal(p[ff[:sum(~removed)]],v[f[~removed]])
    oldroof,_=projection(v,f[s==0]);roof,overlap=projection(p,ff[tags==0]);up,uo=projection(p,ff[p[ff][:,:,1].min(axis=1)>=78.49999]);a,b=section(orig,78.001),section(m,78.001)
    assert m.is_watertight and m.is_winding_consistent and m.volume>0 and m.euler_number==2 and len(m.split())==1
    assert m.area_faces.min()>1e-5 and np.min(np.einsum('ij,ij->i',norm,m.face_normals))>.94
    assert np.all(m.face_normals[tags==0,1]>0) and not np.any((p[ff][:,:,1].min(axis=1)>78.49)&(m.face_normals[:,1]<-1e-5))
    assert roof.is_valid and roof.geom_type=='Polygon' and abs(overlap)<.001 and up.is_valid and up.geom_type=='Polygon' and abs(uo)<.001
    assert oldroof.symmetric_difference(roof).area<1e-6 and a.boundary.hausdorff_distance(b.boundary)<1e-6
    assert len(np.unique(np.rint(p.astype(np.float32)/np.float32(.001)).astype(int),axis=0))==len(p)
    print(header,'->',len(p),len(ff),'min area',m.area_faces.min(),'roof overlap',overlap,'upper overlap',uo,'roof symmetric difference',oldroof.symmetric_difference(roof).area,'Y78 delta',a.boundary.hausdorff_distance(b.boundary),'unchanged faces',sum(~removed),flush=True)
    fmt=lambda x:format(float(x),'.9g');lines=[f'WALL08I{header[-1]} {len(p)} {len(ff)}']+[' '.join(map(fmt,row)) for row in p];lines+=[' '.join(map(str,row))+f' {tags[i]} '+' '.join(map(fmt,norm[i])) for i,row in enumerate(ff)];Path(output).write_text('\n'.join(lines)+'\n',encoding='utf-8',newline='\n')

if __name__=='__main__':
    ap=argparse.ArgumentParser();ap.add_argument('source');ap.add_argument('output');a=ap.parse_args();generate(a.source,a.output)
