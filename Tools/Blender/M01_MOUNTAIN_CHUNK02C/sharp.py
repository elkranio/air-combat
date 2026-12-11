"""Hard-edge version of the already accepted CHUNK02A mask regions.
No rasterization, no new geometry, no reclassification. Preserve the 50% isocontour.
"""
from pathlib import Path
import sys,struct,zlib
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent.parent/'M01_MOUNTAIN_CHUNK02A'))
from masks import SIZE,NOISE,linear,noise_field,rgb8,png
import numpy as np


def read_mask(path):
    # CHUNK02A's masks.png writes grayscale, 8 bit, noninterlaced, filter 0.
    raw=path.read_bytes()
    if raw[:8]!=b'\x89PNG\r\n\x1a\n':raise ValueError(f'not a PNG: {path}')
    pos=8; chunks=[]; header=None; ended=False
    while pos<len(raw):
        n=struct.unpack_from('>I',raw,pos)[0];tag=raw[pos+4:pos+8];data=raw[pos+8:pos+8+n]
        if len(data)!=n or struct.unpack_from('>I',raw,pos+8+n)[0]!=(zlib.crc32(tag+data)&0xffffffff):raise ValueError(f'invalid PNG chunk: {path}')
        pos+=12+n
        if tag==b'IHDR':header=struct.unpack('>IIBBBBB',data)
        elif tag==b'IDAT':chunks.append(data)
        elif tag==b'IEND':ended=True;break
    if not ended or header!=(SIZE,SIZE,8,0,0,0,0):raise ValueError(f'expected original {SIZE}px mask: {path}')
    a=np.frombuffer(zlib.decompress(b''.join(chunks)),np.uint8).reshape(SIZE,SIZE+1)
    if np.any(a[:,0]):raise ValueError(f'expected original filter-0 mask: {path}')
    return a[:,1:].copy()


def bake(rock,snow,grass,art,source):
    assert rock.shape==snow.shape==(SIZE,SIZE) and rock.dtype==snow.dtype==np.uint8
    # Exactly the existing midline, with the original subpixel ramp removed.
    # Trilinear sampling/mipmaps remain responsible for antialiasing in Unity.
    r=(rock>=128).astype(np.float32);s=(snow>=128).astype(np.float32)
    assert np.count_nonzero(r)>100 and np.count_nonzero(s)>100
    colors={'Grass':grass,'Rock':'818086','Snow':'E2D1BF'}
    g,k,w=(linear(colors[x]) for x in ('Grass','Rock','Snow'))
    base=(g*(1-r[...,None])+k*r[...,None])*(1-s[...,None])+w*s[...,None]
    noise=noise_field(SIZE)
    for variant,amp in NOISE.items():
        png(art/f'{variant}_Albedo.png',rgb8(base*(1+amp*noise[...,None])))
    png(source/'RockMask.png',(r*255).astype(np.uint8));png(source/'SnowMask.png',(s*255).astype(np.uint8))
    print('CHUNK02C: original mask midlines retained; fractional rock/snow pixels removed:',int(((rock>0)&(rock<255)).sum()),int(((snow>0)&(snow<255)).sum()),'palette',colors)
    return colors
