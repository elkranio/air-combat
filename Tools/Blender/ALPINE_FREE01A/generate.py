#!/usr/bin/env python3
"""ALPINE_FREE01A: independent dense, faceted mountain district.
Standard-library generator; binary Unity export + optional Blender construction.
Run from anywhere. No old ridge inputs, no third-party dependencies.
"""
import argparse
import math
from pathlib import Path
import random
import struct
import sys
from collections import defaultdict

ROOT = Path(__file__).resolve().parents[3]
OUTPUT = ROOT / 'Resources/Blender/ALPINE_FREE01A/Alpine01A.bin'
SEED = 19042
# x, z, height, major/minor footprint radius, axis (degrees), asymmetric rib phase
# Hand-composed connected mountain districts, with two offset trunk ridges.
PEAKS = [
    (-292,-235,157,175,125, 22,.5), (-165,-297,204,182,134,-32,1.8),
    (  20,-274,180,158,115, 37,2.4), ( 208,-274,163,160,119,-52,.8),
    (-320, -32,186,174,136,-66,2.1), (-120, -82,232,193,153, 55,.3),
    ( 140, -50,253,212,145,-31,1.4), ( 326,  14,181,173,122, 64,2.8),
    (-285, 208,158,160,137,-34,.1), ( -86, 255,196,184,125, 19,2.9),
    ( 102, 171,219,179,128,-47,2.0), ( 276, 255,174,154,123, 32,1.1),
]
# ridge connections and low saddle heights; not a closed perimeter ring
RIDGES = [(0,1,105,90),(1,5,131,105),(1,2,112,83),(2,6,117,78),
          (3,6,105,92),(4,5,126,101),(4,8,90,81),(5,9,119,90),
          (6,10,151,108),(6,7,111,85),(9,10,105,80),(10,11,101,92),
          (8,9,88,75)]
P = [(x,z,h,a,b,math.cos(math.radians(rot)),math.sin(math.radians(rot)),phase)
     for x,z,h,a,b,rot,phase in PEAKS]

def clamp(x,a=0.,b=1.): return max(a,min(b,x))
def smooth(x):
    x=clamp(x); return x*x*(3-2*x)
def mix(a,b,t): return a+(b-a)*t

def terrain(x,z):
    # Broad, low-frequency warp. Never depends on a strip or row coordinate.
    wx=x+15*math.sin(z*.012+1.1)+9*math.sin((x+z)*.017)
    wz=z+18*math.sin(x*.011-.7)+8*math.cos((x-z)*.019)
    # Root fans reach the outer edge, but the border itself is always buried.
    values=[]
    for px,pz,h,a,b,ca,sa,ph in P:
        dx,dz=wx-px,wz-pz
        u=(ca*dx+sa*dz)/a; v=(-sa*dx+ca*dz)/b
        r=math.hypot(u,v)
        ang=math.atan2(v,u)
        # Broad asymmetrical spurs and incised intervening gullies.
        ribs=1+.17*math.cos(3*ang+ph)+.11*math.cos(5*ang-ph*1.7)+.07*math.sin(7*ang+ph)
        r/=ribs
        if r<1.53:
            # Steep crown with widening foot; no tabletop and no needle cap.
            q=clamp(1-r/1.53)
            y=h*(.70*q**1.25+.30*q**3.8)
            # Local shoulders, strongest mid slope, not a continuous horizontal band.
            y+=h*.035*math.sin(ang*4+ph)*math.sin(math.pi*q)**2
            values.append(y)
    for ia,ib,h,w in RIDGES:
        ax,az,*_=PEAKS[ia]; bx,bz,*_=PEAKS[ib]; dx=bx-ax; dz=bz-az
        t=clamp(((wx-ax)*dx+(wz-az)*dz)/(dx*dx+dz*dz))
        d=math.hypot(wx-ax-t*dx,wz-az-t*dz)
        if d<w*1.7:
            # Ridge saddle, tapered into the adjacent separate summits.
            along=h+18*(2*t-1)**2
            values.append(along*max(0.,1-d/(w*1.7))**1.5)
    # Smooth max only around intersecting formations (not an additive pile of cones).
    top=sorted(values,reverse=True)
    y=top[0] if top else 0.
    for b in top[1:4]:
        k=15.; q=max(0.,k-abs(y-b))/k; y=max(y,b)+q*q*k*.25
    # Secondary forms controlled by existing relief. Avoid random per-vertex spikes.
    mask=smooth((y-10)/40)*smooth((245-y)/55)
    y+=mask*(3.9*math.sin(x*.052+math.sin(z*.032))*math.cos(z*.045)
           +2.6*math.sin((x+z)*.072+.8)*math.cos((x-z)*.038))
    edge=smooth((500-max(abs(x),abs(z)))/65.)
    return -12.+edge*(y+4.)

def cross2(a,b,c): return (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
def oriented(t,pts):
    a,b,c=t
    return (a,b,c) if cross2(pts[a],pts[b],pts[c])>0 else (a,c,b)
def incircle(a,b,c,d):
    ax,ay=a[0]-d[0],a[1]-d[1]; bx,by=b[0]-d[0],b[1]-d[1]; cx,cy=c[0]-d[0],c[1]-d[1]
    return (ax*ax+ay*ay)*(bx*cy-by*cx)-(bx*bx+by*by)*(ax*cy-ay*cx)+(cx*cx+cy*cy)*(ax*by-ay*bx)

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
            faces.extend(((a,b,c),(b,d,c)) if rng.random()<.5 else ((a,b,d),(a,d,c)))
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

def unit(v):
    l=math.sqrt(sum(c*c for c in v));return tuple(c/l for c in v)
def normal(a,b,c):
    u=tuple(b[i]-a[i] for i in range(3));v=tuple(c[i]-a[i] for i in range(3))
    return unit((u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]))

def slot(p,n):
    # Cohesive material regions, not independently randomized face colors.
    x,y,z=p
    variation=8*math.sin(x*.022+z*.014)+5*math.sin(z*.036-x*.008)
    # Grass at lower altitude and moderate slope. Rock is main mountain substance.
    grassline=64+variation
    if y<grassline-23 or (y<grassline+7 and n[1]>.69):return 0
    # Restrained snow above tree-line, accumulating on flatter shoulders/gullies.
    snowline=166+variation+13*math.sin(x*.009)
    if y>snowline and (n[1]>.55 or y>snowline+30):return 2
    return 1

def build():
    points,faces=coarse_mesh(); pos=[(x,terrain(x,z),z) for x,z in points]
    # Three subdivisions per edge. A dense continuous surface, but normals retain
    # large art-directed facets; geometry and normals do not share the same scale.
    div=3; out=[]; material_counts=[0,0,0]
    for face in faces:
        a,b,c=[pos[k] for k in (face[0],face[2],face[1])] # Unity +Y winding
        macro=normal(a,b,c)
        cache={}
        def at(i,j):
            if (i,j) not in cache:
                u=i/div;v=j/div;w=1-u-v
                x=w*a[0]+u*b[0]+v*c[0];z=w*a[2]+u*b[2]+v*c[2]
                planar=w*a[1]+u*b[1]+v*c[1]
                # On a shared edge the interpolation and field agree from either face.
                y=mix(planar,terrain(x,z),.50)
                cache[i,j]=(x,y,z)
            return cache[i,j]
        for i in range(div):
            for j in range(div-i):
                tris=[(at(i,j),at(i+1,j),at(i,j+1))]
                if i+j<div-1:tris.append((at(i+1,j),at(i+1,j+1),at(i,j+1)))
                for t in tris:
                    fine=normal(*t)
                    assert fine[1]>0
                    # Blend local normal into macro plane, retain sharp macro boundaries.
                    shading=unit(tuple(mix(macro[k],fine[k],.38) for k in range(3)))
                    center=tuple(sum(v[k] for v in t)/3 for k in range(3))
                    m=slot(center,macro);material_counts[m]+=1
                    out.append((m,t,shading))
    # Buried perimeter; no underside. The study is a visual heightfield, not a
    # collision/radar mesh. Top has no overhangs or overlapping sheets by construction.
    return out,material_counts,len(faces)

def write(path,faces):
    path.parent.mkdir(parents=True,exist_ok=True)
    with path.open('wb') as f:
        f.write(b'ALP1'+struct.pack('<I',len(faces)))
        for m,t,n in faces:f.write(struct.pack('<B12f',m,*(x for p in t for x in p),*n))

def blender_preview(faces):
    import bpy
    name='ALPINE_FREE01A'
    old=bpy.data.objects.get(name)
    if old: raise RuntimeError('preview already exists; use a fresh Blender file')
    vs=[];ts=[]
    for m,t,n in faces:
        start=len(vs); vs.extend((x,z,y) for x,y,z in t);ts.append((start,start+2,start+1))
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(vs,[],ts);mesh.update()
    ob=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(ob)
    for label,rgb in [('Grass',(.30,.39,.19)),('Rock',(.32,.33,.32)),('Snow',(.77,.78,.74))]:
        mat=bpy.data.materials.new(name+' '+label);mat.diffuse_color=(*rgb,1);mesh.materials.append(mat)
    for polygon,(m,t,n) in zip(mesh.polygons,faces):polygon.material_index=m;polygon.use_smooth=True
    mesh.normals_split_custom_set([(n[0],n[2],n[1]) for m,t,n in faces for _ in range(3)])
    bpy.context.view_layer.objects.active=ob;ob.select_set(True)

def main():
    parser=argparse.ArgumentParser();parser.add_argument('--output',type=Path,default=OUTPUT);parser.add_argument('--blender-preview',action='store_true');args=parser.parse_args(sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else None)
    faces,counts,coarse=build();write(args.output,faces)
    ys=[p[1] for _,t,_ in faces for p in t]
    assert min(ys)==-12 and max(ys)>190
    print(f'ALPINE_FREE01A: {coarse:,} art facets; {len(faces):,} triangles; grass/rock/snow={counts}; Y {min(ys):.1f}..{max(ys):.1f}; {args.output}')
    if args.blender_preview:blender_preview(faces)
if __name__=='__main__':main()
