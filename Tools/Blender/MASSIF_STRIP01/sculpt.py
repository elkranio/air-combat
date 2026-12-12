"""MASSIF_STRIP01: continue the unpainted POLISH02 wall as one closed massif.

No duplicate chunks, new tessellation, paint or change to the Y78 route.
The original 119..138 hero station band and its inserted vertices stay exact.
Run from anywhere using the committed POLISH02 export in this checkout.
"""
import hashlib
import json
import math
import struct
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
SOURCE = ROOT / 'Resources/Blender/MASSIF_EAST02D/D2_POLISH02_mesh.json'
OUT = ROOT / 'Resources/Blender/MASSIF_STRIP01/Strip_mesh.json'
SOURCE_BLOB = '6b54a556f80ff230699e0b93c718903e11ff65b3'
COLS = 14
# Row: signed outward offsets for c4..6 (scaled to fit narrow toe bands),
# height offsets for c4..7, absolute inner heights for c8..9 (0 = source).
# Unequal large forms, not a periodic noise field. The south shoulder is
# lower and broader than the northern spur; the last block grows inward.
PROFILES = {
    104:(0,0,0,0,0,0,0,0,0),
    106:(0,6,-14,8,15,12,8,420,435),
    109:(9,10,6,42,63,26,22,472,515),
    111:(13,15,8,55,42,9,37,506,552),
    113:(3,7,-4,-18,-28,-14,12,475,501),
    115:(-6,-4,4,-35,-22,14,-4,440,478),
    116:(1,5,0,6,15,25,11,460,497),
    118:(0,0,0,0,0,0,0,0,0),
    139:(0,0,0,0,0,0,0,0,0),
    141:(4,8,-2,19,33,-18,0,502,567),
    144:(12,13,9,65,58,8,26,508,573),
    146:(7,5,-2,38,78,28,15,487,550),
    148:(-9,-7,4,-16,-27,4,-8,465,511),
    150:(-4,-3,2,-23,-10,34,10,454,480),
    152:(1,6,6,10,27,42,25,470,506),
    154:(0,-2,-4,-9,4,-11,0,450,470),
    156:(3,4,0,18,14,-23,-4,443,487),
    159:(10,13,9,49,76,23,30,492,539),
    162:(5,9,11,28,47,51,43,516,563),
    164:(-6,-4,5,-25,-14,26,18,482,513),
    166:(-4,-8,-3,-12,-30,-24,-8,450,470),
    169:(4,7,4,9,12,13,9,430,449),
    172:(0,0,0,0,0,0,0,0,0),
}
WINDOWS = ((104,118),(139,172))


def need(ok, message):
    if not ok:
        raise ValueError(f'MASSIF_STRIP01: {message}')


def f32(x):
    return struct.unpack('<f',struct.pack('<f',x))[0]


def ids(f):
    return tuple(f[k] for k in 'abc')


def xyz(p):
    return tuple(p[k] for k in 'xyz')


def sub(a,b):
    return tuple(x-y for x,y in zip(a,b))


def cross(a,b):
    return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])


def normal(t):
    a,b,c=t
    return cross(sub(b,a),sub(c,a))


def quality(t):
    a,b,c=t
    return math.hypot(*normal(t))/max(math.dist(a,b)**2,math.dist(b,c)**2,math.dist(c,a)**2)


def atlas(p,label):
    return {'x':f32(.045+.40*((p['x']+1100)/3300)+.5*label),
            'y':f32(.545+.40*((p['z']+1800)/4500))}


def crossing(v,f,h):
    ys=[v[k]['y'] for k in ids(f)]
    return min(ys)<=h<=max(ys)


def signature(v,faces,uv,h):
    return [(tuple(xyz(v[k]) for k in ids(f)),f['label'],f['slot'],uv[i*3:i*3+3])
            for i,f in enumerate(faces) if crossing(v,f,h)]


def build(base):
    old=base['vertices'];faces=base['faces'];half=len(old)//2
    nt=next(i for i,f in enumerate(faces) if max(ids(f))>=half)
    need(base['version']==1 and (half,len(faces),nt)==(2771,11080,5154), 'unexpected source topology')
    need(len(base['cornerUV'])==len(faces)*3, 'missing source UV')
    protected=set(base['rim'])
    for f in faces:
        ys=[old[k]['y'] for k in ids(f)]
        if min(ys)<=f32(78.001) and max(ys)>=78:
            protected.update(k%half for k in ids(f))
    verts=[p.copy() for p in old]
    moved=set()
    for lo,hi in WINDOWS:
        keys=sorted(k for k in PROFILES if lo<=k<=hi)
        for row in range(lo+1,hi):
            a=max(k for k in keys if k<=row)
            b=min(k for k in keys if k>row)
            t=(row-a)/(b-a)
            for c in range(4,10):
                k=row*COLS+c;p=old[k]
                if k in protected or p['y']<=90: continue
                def at(j,r):
                    value=PROFILES[r][j]
                    return value if j<7 or value else old[r*COLS+c]['y']
                def interp(j):
                    return at(j,a)*(1-t)+at(j,b)*t
                dx=.20*interp(c-4) if c<=6 else 0.
                y=p['y']+interp(c-1) if c<=7 else min(577.,interp(c-1))
                if y<=90: continue
                q={'x':f32(p['x']+dx),'y':f32(y),'z':p['z']}
                if q==p: continue
                verts[k]=q
                verts[k+half]={**old[k+half],'x':q['x']}
                moved.add(k)
    need(len(moved)==263, f'unexpected moved point count {len(moved)}')
    need(not moved.intersection(protected), 'flight or rim moved')
    need(all(k<181*COLS and (105<=k//COLS<=117 or 140<=k//COLS<=171) for k in moved), 'hero/insert moved')
    need(all(verts[k]==old[k] and verts[k+half]==old[k+half] for k in protected), 'protected geometry changed')
    need(max(p['y'] for p in verts)<=max(p['y'] for p in old), 'camera height budget exceeded')
    need(len({xyz(p) for p in verts})==len(verts), 'duplicate welded vertex')
    need(all(verts[k]['x']==verts[k+half]['x'] and verts[k]['z']==verts[k+half]['z'] and verts[k]['y']>verts[k+half]['y'] for k in range(half)), 'invalid paired shell')
    uv=list(base['cornerUV']);affected=0;min_ratio=1.;min_quality=1.
    edges=Counter()
    volume=0.
    for i,f in enumerate(faces):
        ks=ids(f);a,b,c=(xyz(verts[k]) for k in ks)
        n=normal((a,b,c))
        need(sum(x*x for x in n)>1e-8, f'degenerate {i}')
        if i<nt: need(n[1]>0, f'folded projection {i}')
        edges.update(zip(ks,ks[1:]+ks[:1]))
        volume+=sum(x*y for x,y in zip(a,cross(b,c)))/6
        if i<nt and any(k in moved for k in ks):
            prev=tuple(xyz(old[k]) for k in ks)
            ratio=n[1]/normal(prev)[1];q=quality((a,b,c))
            need(f['label']==1 and ratio>.25 and q>=min(.049,.8*quality(prev)), f'upper quality {i}: {ratio}, {q}')
            min_ratio=min(min_ratio,ratio);min_quality=min(min_quality,q);affected+=1
        for j,k in enumerate(ks):
            if verts[k]['x']!=old[k]['x'] or verts[k]['z']!=old[k]['z']:
                uv[3*i+j]=atlas(verts[k],f['label'])
            p=uv[3*i+j];label=f['label']
            need(.5*label<p['x']<.5*(label+1) and .5<p['y']<1, f'atlas tile {i}')
    need(affected==646, f'unexpected affected upper faces {affected}')
    need(all(v==1 and edges[b,a]==1 for (a,b),v in edges.items()), 'not an oriented closed shell')
    need(len(verts)-len(edges)//2+len(faces)==2 and volume>0, 'shell topology/orientation')
    for h in (78.,f32(78.001)):
        need(signature(verts,faces,uv,h)==signature(old,faces,base['cornerUV'],h), f'crossing changed at {h}')
    print(f'MASSIF_STRIP01: {len(moved)} moved upper vertices, {affected} changed upper faces; '
          f'{len(verts)} welded vertices / {len(faces)} triangles; min projection ratio {min_ratio:.3f}; '
          f'min quality {min_quality:.4f}; crest {max(p["y"] for p in verts):.2f}; exact Y78/Y78.001')
    return {**base,'vertices':verts,'cornerUV':uv}


def main():
    raw=SOURCE.read_bytes().replace(b'\r\n',b'\n')
    blob=hashlib.sha1(f'blob {len(raw)}\0'.encode()+raw).hexdigest()
    need(blob==SOURCE_BLOB, f'POLISH02 export not the pinned source ({blob})')
    candidate=build(json.loads(raw.decode('utf-8-sig')))
    if OUT.exists():
        need(json.loads(OUT.read_text(encoding='utf-8-sig'))==candidate, 'existing derivative differs; refusing overwrite')
    else:
        OUT.parent.mkdir(parents=True,exist_ok=True)
        OUT.write_text(json.dumps(candidate,separators=(',',':'))+'\n',encoding='utf-8')
    print(OUT)


if __name__=='__main__':
    main()
