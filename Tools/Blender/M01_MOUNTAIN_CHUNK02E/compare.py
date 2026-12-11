"""Four paint approaches on the exact same B shape. NumPy only."""
from pathlib import Path
import sys, math
import numpy as np
from collections import defaultdict, Counter
sys.dont_write_bytecode=True
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/'M01_MOUNTAIN_CHUNK02C'))
from sharp import read_mask
from masks import SIZE,NOISE,linear,noise_field,rgb8,png,box
RES=2048; TILE=1024; PAD=8; INNER=TILE-2*PAD

def trace(mask):
    """Clockwise pixel-edge contours, including holes; right-turn at diagonal contacts."""
    a=np.pad(mask,1); center=a[1:-1,1:-1]; edges=defaultdict(set)
    for test,offset in [(center&~a[:-2,1:-1],(0,0,1,0)),(center&~a[1:-1,2:],(1,0,1,1)),(center&~a[2:,1:-1],(1,1,0,1)),(center&~a[1:-1,:-2],(0,1,0,0))]:
        x0,y0,x1,y1=offset
        for y,x in zip(*np.nonzero(test)):
            edges[(int(x)+x0,int(y)+y0)].add((int(x)+x1,int(y)+y1))
    loops=[]
    while edges:
        start=min(edges); p=start; q=min(edges[p]); path=[p]
        while True:
            edges[p].remove(q)
            if not edges[p]:del edges[p]
            if q==start:break
            path.append(q); dx,dy=q[0]-p[0],q[1]-p[1]
            def rank(r):
                ex,ey=r[0]-q[0],r[1]-q[1]; cross=dx*ey-dy*ex; dot=dx*ex+dy*ey
                return 0 if cross>0 else 1 if dot>0 else 2 if cross<0 else 3
            p,q=q,min(edges[q],key=rank)
        if len(path)>=3:loops.append(np.asarray(path,dtype=np.float64))
    return loops

def rdp(p,tol):
    if len(p)<=2:return p
    a,b=p[0],p[-1]; d=b-a; den=float(d@d)
    t=np.clip((p-a)@d/max(den,1e-12),0,1); dist=np.linalg.norm(p-a-t[:,None]*d,axis=1); i=int(np.argmax(dist))
    if dist[i]<=tol:return p[[0,-1]]
    return np.concatenate((rdp(p[:i+1],tol)[:-1],rdp(p[i:],tol)))

def area(p):return .5*float(np.sum(p[:,0]*np.roll(p[:,1],-1)-p[:,1]*np.roll(p[:,0],-1)))

def simple(p):
    # Reject proper intersections and non-neighbor endpoint touches.
    def cross(a,b,c):return float((b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0]))
    def on(a,b,c):return abs(cross(a,b,c))<1e-9 and np.all(c>=np.minimum(a,b)) and np.all(c<=np.maximum(a,b))
    n=len(p)
    for i in range(n):
        a,b=p[i],p[(i+1)%n]
        for j in range(i+2,n):
            if i==0 and j==n-1:continue
            c,d=p[j],p[(j+1)%n]
            if (cross(a,b,c)*cross(a,b,d)<0 and cross(c,d,a)*cross(c,d,b)<0) or on(a,b,c) or on(a,b,d) or on(c,d,a) or on(c,d,b):return False
    return True

def simplify(p,tol):
    i=int(np.lexsort((p[:,1],p[:,0]))[0]); p=np.roll(p,-i,axis=0); j=int(np.argmax(np.sum((p-p[0])**2,axis=1)))
    for t in (tol,tol*.65,tol*.4):
        q=np.concatenate((rdp(p[:j+1],t)[:-1],rdp(np.concatenate((p[j:],p[:1])),t)[:-1]))
        if len(q)>=3 and abs(area(q)-area(p))<=max(8,abs(area(p))*.18) and simple(q):return q
    raise ValueError('Unable to simplify contour safely; inspect source mask.')

def raster(loops,n=RES,samples=4):
    """Even-odd polygon coverage, exact straight segments; no blur."""
    a=np.concatenate(loops)*n/SIZE; b=np.concatenate([np.roll(p,-1,axis=0) for p in loops])*n/SIZE
    non=a[:,1]!=b[:,1]; a=a[non];b=b[non]
    lo=np.minimum(a[:,1],b[:,1]); hi=np.maximum(a[:,1],b[:,1]); slope=(b[:,0]-a[:,0])/(b[:,1]-a[:,1])
    out=np.zeros((n,n),np.float32); width=n*samples
    for y in range(n):
        acc=np.zeros(n,np.float32)
        for k in range(samples):
            yy=y+(k+.5)/samples; active=(lo<=yy)&(yy<hi); xx=np.sort(a[active,0]+(yy-a[active,1])*slope[active]); assert len(xx)%2==0
            row=np.zeros(width,np.uint8)
            for l,r in zip(xx[::2],xx[1::2]):
                i,j=np.clip(np.ceil(np.array([l,r])*samples-.5).astype(int),0,width);row[i:j]=1
            acc+=row.reshape(n,samples).sum(axis=1)
        out[y]=acc/(samples*samples)
    return out

def faceted(mask,units,n=RES):
    source=mask>=128; loops=trace(source); keep=[p for p in loops if abs(area(p))>=24]
    assert keep
    for tol in (units*SIZE/500,units*SIZE/500*.6,units*SIZE/500*.35):
        poly=[simplify(p,tol) for p in keep]; r=raster(poly,n)
        original=np.repeat(np.repeat(source,n//SIZE,axis=0),n//SIZE,axis=1) if n%SIZE==0 else None
        if original is not None:
            changed=np.count_nonzero((r>=.5)!=original); assert original.any()
            if changed>original.sum()*.18:continue
        print('contour vertices',sum(len(p) for p in keep),'->',sum(len(p) for p in poly),'regions',len(poly))
        return r,poly
    raise ValueError('Faceted outline area drift too large')

def face_uv(d,rock,snow):
    """Select coherent material region on original triangles; preserve every index.
    Nine barycentric samples per face from same A regions; only isolated labels
    with unanimous neighboring labels are removed. Buried closure stays grass."""
    v=np.asarray([[p['x'],p['y'],p['z']] for p in d['vertices']]); uv=np.asarray([[p['x'],p['y']] for p in d['uv']]); fs=np.asarray([[f[k] for k in ('a','b','c')] for f in d['faces']]); pts=v[fs]; normals=np.cross(pts[:,1]-pts[:,0],pts[:,2]-pts[:,0]); top=normals[:,1]>1e-6
    assert len(fs)==3668 and top.sum()==1716 and len(v)==1836
    face=uv[fs]; labels=np.zeros(len(fs),np.int32); neigh=defaultdict(list)
    weights=np.asarray([[1/3,1/3,1/3],[.6,.2,.2],[.2,.6,.2],[.2,.2,.6],[.45,.45,.1],[.45,.1,.45],[.1,.45,.45],[.8,.1,.1],[.1,.8,.1],[.1,.1,.8]])
    for i in np.flatnonzero(top):
        q=weights@face[i]; x=np.clip((q[:,0]*SIZE).astype(int),0,SIZE-1);y=np.clip(((1-q[:,1])*SIZE).astype(int),0,SIZE-1)
        votes=np.where(snow[y,x]>=128,2,np.where(rock[y,x]>=128,1,0));counts=np.bincount(votes,minlength=3);labels[i]=votes[0] if counts[votes[0]]==counts.max() else counts.argmax()
        for a,b in zip(fs[i],np.roll(fs[i],-1)):neigh[tuple(sorted((int(a),int(b))))].append(i)
    adjacent=defaultdict(list)
    for ls in neigh.values():
        if len(ls)==2:a,b=ls;adjacent[a].append(b);adjacent[b].append(a)
    old=labels.copy()
    for i,ns in adjacent.items():
        if len(ns)==3 and len(set(old[ns]))==1:labels[i]=old[ns[0]]
    assert set(labels[top])=={0,1,2}
    col=(labels%2)[:,None]; row=(labels//2)[:,None]
    def remap(q):
        x=(col*TILE+PAD+q[:,:,0]*INNER)/RES; y=1-(row*TILE+PAD+(1-q[:,:,1])*INNER)/RES
        return np.stack((x,y),axis=2).reshape(-1,2)
    continuous=remap(face); flat=remap(np.repeat(face.mean(axis=1,keepdims=True),3,axis=1))
    print('face region counts',Counter(labels[top]),'island fixes',int(np.count_nonzero(old!=labels)))
    return continuous,flat,labels

def bake(d,rock,snow,grass,art,source):
    r,rp=faceted(rock,4.0);s,sp=faceted(snow,3.0);r=np.maximum(r,s)
    g,k,w=(linear(x) for x in (grass,'818086','E2D1BF'))
    base=(g*(1-r[...,None])+k*r[...,None])*(1-s[...,None])+w*s[...,None]
    noise=noise_field(RES); local=noise_field(INNER)
    # Fade noise near either material boundary only. No change to contour coverage.
    # A 3u neighborhood at 2048px. Interior noise remains exactly the same.
    rad=round(3*RES/500); rr=box((r>=.5).astype(np.float32),rad);ss=box((s>=.5).astype(np.float32),rad)
    gate=np.clip((np.minimum(abs(rr-.5),abs(ss-.5))-.20)/.30,0,1)
    for v,amp in NOISE.items():
        png(art/f'Polygon_{v}.png',rgb8(base*(1+amp*noise[...,None])))
        png(art/f'Guarded_{v}.png',rgb8(base*(1+amp*noise[...,None]*gate[...,None])))
        atlas=np.empty((RES,RES,3),np.uint8)
        for i,c in enumerate((g,k,w,g)):
            a=rgb8(c*(1+amp*local[...,None]));a=np.pad(a,((PAD,PAD),(PAD,PAD),(0,0)),mode='edge');y=i//2*TILE;x=i%2*TILE;atlas[y:y+TILE,x:x+TILE]=a
        png(art/f'Faces_{v}.png',atlas)
    png(source/'RockMask.png',np.rint(r*255).astype(np.uint8));png(source/'SnowMask.png',np.rint(s*255).astype(np.uint8))
    return face_uv(d,rock,snow),rp,sp
