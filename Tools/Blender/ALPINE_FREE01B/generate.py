#!/usr/bin/env python3
"""Correct only concave-cell triangulation in A; preserve its artistic field.
Generate the corrected upper surface for B. Closed shells and slope variants
are created in the Unity installer. No edits to A or external dependencies.
"""
import importlib.util
import math
import random
from collections import defaultdict, Counter
from pathlib import Path
import struct
ROOT=Path(__file__).resolve().parents[3]
spec=importlib.util.spec_from_file_location('alpine_a',ROOT/'Tools/Blender/ALPINE_FREE01A/generate.py')
a=importlib.util.module_from_spec(spec);spec.loader.exec_module(a)
SEED=a.SEED
cross2=a.cross2
oriented=a.oriented
incircle=a.incircle

def coarse_mesh(n=67):
    rng=random.Random(SEED); step=1000/(n-1)
    pts=[]
    for j in range(n):
        for i in range(n):
            x=-500+i*step; z=-500+j*step
            if 0<i<n-1 and 0<j<n-1:
                x+=rng.uniform(-.42,.42)*step; z+=rng.uniform(-.42,.42)*step
            pts.append((x,z))
    faces=[]
    for j in range(n-1):
        for i in range(n-1):
            a=j*n+i;b=a+1;c=a+n;d=c+1
            choice=rng.random()<.5 # consume exactly the original RNG sequence
            first=((a,b,c),(b,d,c)); second=((a,b,d),(a,d,c))
            good1=all(cross2(*(pts[k] for k in tri))>0 for tri in first)
            good2=all(cross2(*(pts[k] for k in tri))>0 for tri in second)
            if not (good1 or good2): raise ValueError('invalid base cell')
            faces.extend(first if good1 and (choice or not good2) else second)
    faces=[oriented(t,pts) for t in faces]
    # Flip across every eligible edge, including the initial cell boundaries.
    # Irregular triangulation, not rows of strip cross sections.
    for _ in range(20):
        adj=defaultdict(list)
        for i,t in enumerate(faces):
            for k in range(3): adj[tuple(sorted((t[k],t[(k+1)%3])))].append(i)
        used=set(); flips=0
        for (a,b),ids in adj.items():
            if len(ids)!=2: continue
            i,j=ids
            if i in used or j in used: continue
            c=next(v for v in faces[i] if v not in (a,b));d=next(v for v in faces[j] if v not in (a,b))
            if cross2(pts[c],pts[d],pts[a])*cross2(pts[c],pts[d],pts[b])>=0: continue
            t=faces[i]
            if incircle(*(pts[k] for k in t),pts[d])<=1.e-6:continue
            faces[i]=oriented((c,d,a),pts);faces[j]=oriented((d,c,b),pts)
            used.update((i,j));flips+=1
        if not flips:break
    return pts,faces

def check_top(faces):
    edges=Counter(); directions=Counter()
    for m,tri,n in faces:
        v=[struct.unpack('<3f',struct.pack('<3f',*p)) for p in tri]
        for p,q in zip(v,v[1:]+v[:1]):
            k=tuple(sorted((p,q))); edges[k]+=1; directions[k]+=1 if p<q else -1
    assert len(faces)==78408
    assert Counter(edges.values())=={1:792,2:117216}
    assert all(directions[k]==0 for k,c in edges.items() if c==2)
    assert all(all(p[1]==-12 and (abs(p[0])==500 or abs(p[2])==500) for p in k) for k,c in edges.items() if c==1)

if __name__=='__main__':
    old_points,old_faces=a.coarse_mesh()
    points,faces=coarse_mesh()
    assert old_points==points
    common=len(set(map(frozenset,old_faces)) & set(map(frozenset,faces)))
    assert common==8666 and len(faces)==8712
    a.coarse_mesh=coarse_mesh
    out,counts,coarse=a.build(); check_top(out)
    target=ROOT/'Resources/Blender/ALPINE_FREE01B/Alpine01B_Corrected.bin'
    a.write(target,out)
    print(f'ALPINE_FREE01B: {common}/{coarse} original art faces retained; {len(out):,} upward triangles, oriented interior, buried rim; {counts}; {target}')
