"""Reconstruct the original A mask midline with 4x4 subpixel coverage.
No blur, no new material regions, no mesh or UV changes.
"""
from pathlib import Path
import sys
import numpy as np
sys.dont_write_bytecode=True
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/'M01_MOUNTAIN_CHUNK02C'))
from sharp import read_mask
from masks import SIZE,NOISE,linear,noise_field,rgb8,png

RES=2048
SAMPLES=4

def coverage(mask,n=RES,samples=SAMPLES):
    """Integrate the >= 127.5 contour of the bilinear source field.
    Output texel footprints only; no multi-texel blur. Pixel centers aligned
    to the same UV domain as the original mask. Work in strips to cap memory.
    """
    assert mask.shape==(SIZE,SIZE) and mask.dtype==np.uint8
    src=mask.astype(np.float32)
    def axis(start,end,offset):
        x=np.clip((np.arange(start,end,dtype=np.float32)+offset)*SIZE/n-.5,0,SIZE-1)
        i=x.astype(np.int32)
        return i,np.minimum(i+1,SIZE-1),x-i
    offsets=[(i+.5)/samples for i in range(samples)]
    xs=[axis(0,n,o) for o in offsets]
    result=np.empty((n,n),np.float32)
    for start in range(0,n,128):
        end=min(start+128,n); acc=np.zeros((end-start,n),np.float32)
        for oy in offsets:
            y0,y1,fy=axis(start,end,oy); fy=fy[:,None]
            for x0,x1,fx in xs:
                lo=src[y0[:,None],x0]*(1-fx)+src[y0[:,None],x1]*fx
                hi=src[y1[:,None],x0]*(1-fx)+src[y1[:,None],x1]*fx
                acc+=((lo*(1-fy)+hi*fy)>=127.5)
        result[start:end]=acc/(samples*samples)
    return result

def bake(rock,snow,grass,art,source):
    r=coverage(rock);s=coverage(snow)
    assert np.count_nonzero(r>.5)>100 and np.count_nonzero(s>.5)>100
    colors={'Grass':grass,'Rock':'818086','Snow':'E2D1BF'}
    g,k,w=(linear(colors[x]) for x in ('Grass','Rock','Snow'))
    base=(g*(1-r[...,None])+k*r[...,None])*(1-s[...,None])+w*s[...,None]
    noise=noise_field(RES)
    for variant,amp in NOISE.items():
        png(art/f'{variant}_Albedo.png',rgb8(base*(1+amp*noise[...,None])))
    png(source/'RockMask.png',np.rint(r*255).astype(np.uint8));png(source/'SnowMask.png',np.rint(s*255).astype(np.uint8))
    print('CHUNK02D:',RES,'square, 4x4 subpixel contour coverage; AA texels',int(((r>0)&(r<1)).sum()),int(((s>0)&(s<1)).sum()),'palette',colors)
    return colors
