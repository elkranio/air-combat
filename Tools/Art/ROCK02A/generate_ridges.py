import numpy as np
from scipy.spatial import Delaunay
from collections import Counter
from pathlib import Path
# x along ridge, crest z, crest height, southern and northern footprint distances.
# Open-ended visual ridge: tall terminal sections, closed mesh below ground.
profiles=[
([0,44,93,145,192,226,279,333,381,420,469,518,568,620], [2,0,12,8,-9,-18,-9,12,24,17,3,-8,0,14], [108,139,112,154,124,94,137,158,121,143,100,145,126,113], [76,91,67,99,83,56,94,110,66,88,67,105,73,82], [69,76,88,61,84,100,64,78,99,65,84,77,92,68]),
([0,48,92,144,191,239,283,331,374,418,463,512,561,610], [-66,-68,-55,-38,-14,22,57,79,79,58,32,14,7,10], [108,133,156,120,143,102,134,149,106,141,159,119,145,110], [80,73,105,71,91,72,109,66,85,98,69,94,80,74], [68,91,73,92,64,93,79,93,71,80,89,63,100,76]),
([0,45,91,140,186,225,270,320,363,409,450,500,550,600], [0,-5,9,21,5,-12,-23,-10,11,20,7,-13,-5,5], [115,145,128,157,122,142,107,155,135,118,152,125,142,114], [70,74,63,78,68,85,72,70,80,64,83,69,80,75], [65,68,80,62,73,60,78,61,69,82,66,70,67,75]),
([0,45,87,139,185,235,279,325,370,418,470,515,558,600], [10,0,-12,-17,0,22,35,22,5,-9,-14,0,14,12], [122,143,113,153,132,105,149,124,156,116,140,151,110,128], [67,83,70,64,78,64,80,67,83,65,79,70,75,68], [76,68,83,67,75,79,62,80,65,77,70,82,66,78]),
([0,48,97,145,196,245,290,338,382,430,477,530,582,635,680], [0,5,-12,-21,-8,19,37,29,6,-13,-22,-9,13,23,20], [102,126,158,143,184,158,132,116,167,182,155,119,145,128,100], [75,103,127,99,145,117,86,74,120,139,94,71,103,87,75], [71,83,102,129,113,86,94,68,112,95,119,86,77,100,70])]

def make(idx):
    xx,cc,hh,ww0,ww1=map(np.array,profiles[idx]); L=xx[-1]; rng=np.random.default_rng(413+idx*73)
    pts=[]; faces=[]; slots=[]; sides=[]
    def add(p): pts.append(tuple(p));return len(pts)-1
    # shared crest, sampled at intentional irregular geological breaks
    crest=[add((x-L/2,h,c)) for x,h,c in zip(xx,hh,cc)]
    for side,ww in enumerate([ww0,ww1]):
        sign=-1 if side==0 else 1
        # triangulate independent irregular side facets in actual horizontal domain.
        # Parameter mesh in (x, transverse distance): nonuniform density, no shared interior rows.
        uv=[]; ids=[]
        for i,x in enumerate(xx): uv.append((x,0));ids.append(crest[i])
        foot=[]
        for i,x in enumerate(xx):
            uv.append((x,1));j=add((x-L/2,-3,cc[i]+sign*ww[i]));ids.append(j);foot.append(j)
        # cap endpoint subdivisions keep real polygon shape at end faces
        ends=[]
        def calc(x,u):
            c=np.interp(x,xx,cc); h=np.interp(x,xx,hh); w=np.interp(x,xx,ww)
            # steep upper wall, fractured mid slope, spreading foot; vary along ridge coherently.
            k=.045*np.sin(x*.038+side*2+idx)+.035*np.sin(x*.081+idx*1.7)
            if idx in (2,3) and side==0: frac=np.interp(u,[0,.15,.37,.60,.82,1],[1,.96,.80,.52,.13,0])
            else: frac=np.interp(u,[0,.16,.40,.65,.85,1],[1,.91,.68,.39,.09,0])
            frac+=k*np.sin(np.pi*u)+.055*np.sin(x*.063+u*10+side)*np.sin(np.pi*u)
            return (x-L/2,max(-2.5,h*frac-3*u),c+sign*w*u)
        for i in [0,len(xx)-1]:
            row=[crest[i]]
            for u in [.22,.49,.79]:
                uv.append((xx[i],u));j=add(calc(xx[i],u));ids.append(j);row.append(j)
            row.append(foot[i]);ends.append(row)
        # Irregular Poisson-like samples: denser near selected fracture clusters, not whole mesh.
        accepted=[]
        for i in range(len(xx)-1):
            x0,x1=xx[i:i+2]
            for u in ([.16,.45,.77] if (i+side+idx)%3==0 else [.30,.64]):
                x=rng.uniform(x0+4,x1-4); u=float(np.clip(u+rng.uniform(-.10,.10),.08,.94));accepted.append((x,u))
        for _ in range(1600):
            x=rng.uniform(8,L-8);u=rng.uniform(.09,.95)
            w=np.interp(x,xx,ww)
            gap=10 if ((int(x/75)+side+idx)%4==1 and .18<u<.7) else 17
            if min(((x-a)**2+((u-b)*w)**2 for a,b in accepted),default=1e9)<gap*gap:continue
            accepted.append((x,u))
            if len(accepted)>int(L*float(np.mean(ww))/390):break
        for x,u in accepted:uv.append((x,u));ids.append(add(calc(x,u)))
        # Use constrained triangulation of the physical XZ boundary, then insert
        # interior points and improve edges by local Delaunay flips.
        from shapely import Polygon, constrained_delaunay_triangles
        from shapely.geometry import Point
        # ordered rim: crest, end cap, foot reverse, first cap reverse
        rim=crest+ends[1][1:]+foot[-2::-1]+ends[0][-2:0:-1]
        coords={j:(pts[j][0],pts[j][2]) for j in ids}
        poly=Polygon([coords[j] for j in rim]);assert poly.is_valid
        lookup={coords[j]:j for j in rim}
        tris=[]
        def area(a,b,c):
            x,y=coords[a];X,Y=coords[b];U,V=coords[c];return (X-x)*(V-y)-(Y-y)*(U-x)
        def orient(a,b,c):return (a,b,c) if area(a,b,c)>0 else (a,c,b)
        for t in constrained_delaunay_triangles(poly).geoms:
            a,b,c=[lookup[tuple(p)] for p in list(t.exterior.coords)[:3]];tris.append(orient(a,b,c))
        assert len(tris)==len(rim)-2,(idx,side,len(tris),len(rim))
        for j in ids:
            if j in rim:continue
            # strict interior; all chosen points are well away from boundaries.
            hit=next((k for k,(a,b,c) in enumerate(tris) if min(area(a,b,j),area(b,c,j),area(c,a,j))>1e-8),None)
            if hit is None:raise ValueError((idx,side,j,coords[j]))
            a,b,c=tris.pop(hit);tris.extend([(a,b,j),(b,c,j),(c,a,j)])
        # Delaunay-ish quality, while keeping polygon boundary edges. All top faces remain nonoverlapping.
        for _ in range(40):
            edges={}
            for k,t in enumerate(tris):
                for a,b,c in [(t[0],t[1],t[2]),(t[1],t[2],t[0]),(t[2],t[0],t[1])]:edges.setdefault(tuple(sorted((a,b))),[]).append((k,c))
            dirty=set();changes=0
            for (a,b),adj in edges.items():
                if len(adj)!=2:continue
                (i,c),(j,d)=adj
                if i in dirty or j in dirty or area(c,d,a)*area(c,d,b)>=-1e-8:continue
                def angle(p,q,r):
                    v=np.array(coords[p])-coords[q];w=np.array(coords[r])-coords[q];return np.arctan2(abs(v[0]*w[1]-v[1]*w[0]),v@w)
                if angle(a,c,b)+angle(a,d,b)>np.pi+1e-6:
                    tris[i]=orient(c,d,a);tris[j]=orient(d,c,b);dirty.update([i,j]);changes+=1
            if not changes:break
        for a,b,c in tris:
            # world normal up (XZ CCW gives negative Y)
            faces.append((a,c,b));slots.append(1)
        sides.append((foot,ends))
    # close end walls and bottom using shared boundary points. Bottom at -8; foot slopes buried.
    perimeter=sides[0][0]+sides[0][1][1][-2::-1]+sides[1][1][1][1:]+sides[1][0][-2::-1]+sides[1][1][0][-2::-1]+sides[0][1][0][1:-1]
    assert len(perimeter)==len(set(perimeter)),perimeter
    # end walls: each endpoint cross-section includes vertical crest, so projection onto XZ is collinear.
    # Add underside points for each unique footprint vertex and wall strip; endpoint projected coordinates distinct.
    bottoms=[add((pts[j][0],-8,pts[j][2])) for j in perimeter]
    # determine wall orientation via edge direction of top faces
    oriented={}
    for a,b,c in faces:
        for p,q in [(a,b),(b,c),(c,a)]:oriented[(p,q)]=True
    for k,a in enumerate(perimeter):
        n=(k+1)%len(perimeter);b=perimeter[n];c=bottoms[k];d=bottoms[n]
        if (a,b) in oriented:faces.extend([(b,a,c),(b,c,d)])
        else: assert (b,a) in oriented;faces.extend([(a,b,d),(a,d,c)])
        slots.extend([1,1])
    # triangulate base polygon with exact perimeter vertices
    from shapely import Polygon, constrained_delaunay_triangles
    lookup={(pts[j][0],pts[j][2]):j for j in bottoms};poly=Polygon([ (pts[j][0],pts[j][2]) for j in bottoms]); assert poly.is_valid
    for t in constrained_delaunay_triangles(poly).geoms:
        a,b,c=[lookup[tuple(p)] for p in list(t.exterior.coords)[:3]]
        p,q,r=np.array(pts[a]),np.array(pts[b]),np.array(pts[c]);
        if np.cross(q-p,r-p)[1]>0:b,c=c,b
        faces.append((a,b,c));slots.append(0)
    v=np.round(np.array(pts),4); f=np.array(faces)
    # geometric validation
    es=Counter();direct=Counter()
    for a,b,c in f:
        for p,q in [(a,b),(b,c),(c,a)]:es[tuple(sorted((p,q)))]+=1;direct[(p,q)]+=1
    assert all(n==2 for n in es.values()),(idx,Counter(es.values()))
    assert all(direct[(q,p)]==1 for p,q in direct)
    normals=np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]]);assert np.min(np.linalg.norm(normals,axis=1))>.00001
    # restrained tone: no repeating horizontal material bands; most faces share same stone.
    for i,(a,b,c) in enumerate(f):
        y=np.mean(v[[a,b,c],1]);n=normals[i]/np.linalg.norm(normals[i]);
        if y<5:slots[i]=0
        elif n[1]>.62 and y>40 and (i+idx)%5==0:slots[i]=2
        else:slots[i]=1
    print(idx,len(v),len(f),np.min(v,axis=0),np.max(v,axis=0))
    return v,f,slots

if __name__=='__main__':
    meshes=[make(i) for i in range(5)]
    # serialize explicit authored cages, no procedural topology dependency in Unity.
    out=['using UnityEngine;','namespace AirCombat {','internal static class RockRidge02Geometry {','internal static readonly Vector3[][] Points = {']
    for v,f,s in meshes:
        out.append('new Vector3[] {');out.extend('new Vector3('+','.join(f'{x:.4f}f' for x in p)+'),' for p in v);out.append('},')
    out.append('}; internal static readonly int[][] Faces = {')
    for v,f,s in meshes:
        out.append('new int[] {');out.extend(f'{a},{b},{c},{slot},' for (a,b,c),slot in zip(f,s));out.append('},')
    out.extend(['};','}}'])
    Path('Assets/_Project/Editor/RockRidge02Geometry.cs').write_text('\n'.join(out)+'\n')
