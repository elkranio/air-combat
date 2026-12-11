"""Paint the existing CHUNK02 export, never generate or edit mesh geometry.
All operations are in the original 500u planar UV space. NumPy only (bundled with Blender).
"""
import math
import random
import struct
import zlib
from collections import deque
import numpy as np

SIZE=1024
UV_SPAN=500.0
NOISE={'A':0.,'B':.06,'C':.12}


def box(a,r):
    """Separable box average with zero padding; fixed full kernel width."""
    if r<=0:return a.astype(np.float32)
    a=a.astype(np.float32)
    for axis in (0,1):
        x=np.moveaxis(a,axis,0)
        x=np.pad(x,((r,r),(0,0)),mode='constant')
        c=np.concatenate((np.zeros((1,x.shape[1]),np.float64),np.cumsum(x,axis=0,dtype=np.float64)),axis=0)
        a=np.moveaxis(((c[2*r+1:]-c[:-(2*r+1)])/(2*r+1)).astype(np.float32),0,axis)
    return a


def px(units,n):return max(1,round(units*n/UV_SPAN))
def smooth(a,units,n):
    r=px(units,n)
    return box(box(a,r),r)


def dilate(a,r):return box(a,r)>1e-8
def erode(a,r):return box(a,r)>1-1e-7
def close(a,r):return erode(dilate(a,r),r)
def opening(a,r):return dilate(erode(a,r),r)


def remove_small(a,min_area):
    """4-connected components, remove only small islands; no dependency on SciPy."""
    out=a.copy(); h,w=a.shape
    seen=np.zeros((h,w),np.bool_)
    for y,x in zip(*np.nonzero(a)):
        y=int(y); x=int(x)
        if seen[y,x]:continue
        seen[y,x]=True; q=deque([(y,x)]); component=[]
        while q:
            yy,xx=q.popleft();component.append((yy,xx))
            for v,u in ((yy-1,xx),(yy+1,xx),(yy,xx-1),(yy,xx+1)):
                if 0<=v<h and 0<=u<w and a[v,u] and not seen[v,u]:
                    seen[v,u]=True;q.append((v,u))
        if len(component)<min_area:
            ys,xs=zip(*component);out[ys,xs]=False
    return out


def remove_islands(a,area,n):return remove_small(a,max(1,round(area*(n/UV_SPAN)**2)))


def raster(d,n=SIZE):
    """Rasterize the exact exported upper triangles, using UV and world-space slope.
    PNG rows are top-down, hence y = 1-v. Never rasterize underside over top.
    """
    v=np.array([[p['x'],p['y'],p['z']] for p in d['vertices']],dtype=np.float64)
    uv=np.array([[p['x'],p['y']] for p in d['uv']],dtype=np.float64)
    assert d['version']==1 and len(v)==len(uv)==1836 and len(d['faces'])==3668, 'expected original CHUNK02 export'
    assert np.isfinite(v).all() and np.isfinite(uv).all() and ((uv>=0)&(uv<=1)).all()
    slot=np.full((n,n),-1,np.int8); height=np.full((n,n),-np.inf,np.float64); slope=np.zeros((n,n),np.float32)
    top=0
    for f in d['faces']:
        ids=[f[k] for k in ('a','b','c')]; assert f['slot'] in (0,1,2)
        a,b,c=v[ids]; normal=np.cross(b-a,c-a)
        if normal[1]<=1e-6:continue
        top+=1
        p=uv[ids]*n-.5; p[:,1]=(n-1)-p[:,1]
        x0,y0=np.maximum(0,np.floor(p.min(axis=0)).astype(int)); x1,y1=np.minimum(n-1,np.ceil(p.max(axis=0)).astype(int))
        if x1<x0 or y1<y0:continue
        x,y=np.meshgrid(np.arange(x0,x1+1),np.arange(y0,y1+1))
        a2,b2,c2=p; ab=b2-a2; ac=c2-a2; den=ab[0]*ac[1]-ab[1]*ac[0]
        assert abs(den)>1e-8
        u=((x-a2[0])*ac[1]-(y-a2[1])*ac[0])/den; w=(ab[0]*(y-a2[1])-ab[1]*(x-a2[0]))/den
        yy=a[1]+u*(b[1]-a[1])+w*(c[1]-a[1])
        h=height[y0:y1+1,x0:x1+1]; select=(u>=-1e-7)&(w>=-1e-7)&(u+w<=1.0000001)&(yy>h)
        h[select]=yy[select]
        slot[y0:y1+1,x0:x1+1][select]=f['slot']
        slope[y0:y1+1,x0:x1+1][select]=min(4,math.hypot(normal[0],normal[2])/normal[1])
    assert top==1716, f'expected 1716 top triangles, got {top}'
    cover=slot>=0
    assert cover.sum()>.1*n*n and (slot==2).sum()>100 and (slot==1).sum()>100
    return slot,slope,cover


def paint(d,n=SIZE):
    slot,slope,cover=raster(d,n)
    old_snow=slot==2; old_exposed=slot>=1
    # Old material regions provide spatial anchors. No new randomized spots.
    # Broad cleanup operates in UV units rather than face boundaries.
    snow=close(opening(old_snow,px(2.4,n)),px(4.0,n))
    snow=smooth(snow,3.8,n)>.46
    snow=remove_islands(snow,55,n)&cover
    # Keep snow crowns connected and avoid long needle-like tips.
    snow=opening(snow,px(1.7,n))&cover
    # Fill small holes in rock band; expand only near existing exposure on steep slopes.
    exposure=smooth(old_exposed,4.0,n)
    slope_s=smooth(slope,3.2,n)/np.maximum(.01,smooth(cover,3.2,n))
    rock=close(old_exposed,px(5.5,n)) | ((slope_s>1.10)&(exposure>.11)) | snow
    rock=smooth(rock,4.2,n)>.43
    rock=remove_islands(rock,95,n)&cover
    # Remove tiny grass holes completely enclosed by the rock region.
    rock=(cover & ~remove_islands(cover & ~rock,280,n)) | rock | snow
    # Continuous contours with a narrow anti-aliased transition, not a wide airbrush fade.
    def alpha(a):return np.clip((smooth(a,1.35,n)-.27)/.46,0,1)
    r=alpha(rock); s=alpha(snow)
    assert np.count_nonzero(s>.5)>100 and np.count_nonzero(r>.5)>100
    return r,s,slot,cover


def linear(rgb):
    x=np.array([int(rgb[i:i+2],16)/255 for i in (0,2,4)],np.float32)
    return np.where(x<=.04045,x/12.92,((x+.055)/1.055)**2.4)


def noise_field(n):
    # Same seed, frequencies, weights, amplitudes and coordinates as CHUNK02.
    # Evaluate at the original 512px for exact normalization then at target res.
    rng=random.Random(3102)
    fields=[(k,np.array([[rng.uniform(-1,1) for _ in range(k+1)] for _ in range(k+1)])) for k in (8,23,55)]
    def eval_at(res):
        u=(np.arange(res)+.5)/res; v=1-u; result=np.zeros((res,res))
        for weight,(k,g) in zip((.58,.29,.13),fields):
            x=u*k;y=v*k;i=x.astype(int);j=y.astype(int);a=x-i;b=y-j;a=a*a*(3-2*a);b=b*b*(3-2*b)
            result+=weight*((g[j[:,None],i]*(1-a)+g[j[:,None],i+1]*a)*(1-b[:,None])+(g[j[:,None]+1,i]*(1-a)+g[j[:,None]+1,i+1]*a)*b[:,None])
        return result
    peak=np.max(np.abs(eval_at(512)))
    return np.clip(eval_at(n)/peak,-1,1).astype(np.float32)


def rgb8(a):
    a=np.clip(a,0,1);srgb=np.where(a<=.0031308,12.92*a,1.055*a**(1/2.4)-.055)
    return np.rint(255*srgb).astype(np.uint8)


def png(path,a):
    a=np.ascontiguousarray(a,dtype=np.uint8);h,w=a.shape[:2];color=0 if a.ndim==2 else 2
    def chunk(tag,data):return struct.pack('>I',len(data))+tag+data+struct.pack('>I',zlib.crc32(tag+data)&0xffffffff)
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,color,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\0'+row.tobytes() for row in a),9))+chunk(b'IEND',b''))


def bake(d,grass,art,source,n=SIZE):
    r,s,slot,cover=paint(d,n)
    colors={ 'Grass':grass,'Rock':'818086','Snow':'E2D1BF' }
    g,k,w=(linear(colors[x]) for x in ('Grass','Rock','Snow'))
    base=(g*(1-r[...,None])+k*r[...,None])*(1-s[...,None])+w*s[...,None]
    noise=noise_field(n)
    for variant,amp in NOISE.items():png(art/f'{variant}_Albedo.png',rgb8(base*(1+amp*noise[...,None])))
    png(source/'RockMask.png',np.rint(r*255).astype(np.uint8));png(source/'SnowMask.png',np.rint(s*255).astype(np.uint8))
    print('CHUNK02A palette',colors,'top pixels',int(cover.sum()),'snow before/after',int((slot==2).sum()),int((s>.5).sum()),'rock or snow before/after',int((slot>=1).sum()),int(((r>.5)|(s>.5)).sum()))
    return colors
