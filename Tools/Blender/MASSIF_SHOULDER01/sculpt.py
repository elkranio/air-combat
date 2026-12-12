"""MASSIF_SHOULDER01: independent height-profile study, no new tessellation.

The original hero and flight crossing remain exact. Sculpt a continuous southern
stretch into unequal, sloping upper shoulders. XZ, UVs and topology stay exact.
"""
import hashlib
import json
import math
import struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
SOURCE = ROOT / 'Resources/Blender/MASSIF_STRIP01/Strip_mesh.json'
OUT = ROOT / 'Resources/Blender/MASSIF_SHOULDER01/Shoulder_mesh.json'
SOURCE_BLOB = '75af0bb6304569efa2f956cd7019acb038d3e4da'
# Cross-section elevations at columns 4..9, moving the crown between columns
# rather than maintaining a single longitudinal peak. End rows are untouched.
PROFILES = {
    139: None,
    142: (170,235,300,330,310,295),
    145: (218,305,370,350,340,315),
    148: (155,211,255,282,260,247),
    151: (142,188,230,256,274,259),
    154: (166,235,310,348,335,316),
    157: (175,260,340,355,340,310),
    160: (228,305,352,330,309,292),
    163: (154,222,265,280,266,252),
    166: (188,253,325,347,329,309),
    169: (158,214,278,300,284,265),
    172: None,
}

def need(ok, message):
    if not ok:
        raise ValueError('MASSIF_SHOULDER01: ' + message)

def f32(x):
    return struct.unpack('<f', struct.pack('<f', x))[0]

def ids(f):
    return tuple(f[k] for k in 'abc')

def xyz(p):
    return tuple(p[k] for k in 'xyz')

def normal(a,b,c):
    x,y,z = (q-p for p,q in zip(a,b))
    u,v,w = (q-p for p,q in zip(a,c))
    return (y*w-z*v, z*u-x*w, x*v-y*u)

def crossing(v,f,h):
    ys = [v[k]['y'] for k in ids(f)]
    return min(ys) <= h <= max(ys)

def signature(v,faces,uv,h):
    return [(tuple(xyz(v[k]) for k in ids(f)),f['label'],f['slot'],uv[i*3:i*3+3])
            for i,f in enumerate(faces) if crossing(v,f,h)]

def build(d):
    old=d['vertices']; faces=d['faces']; uv=d['cornerUV']; half=len(old)//2
    need(d['version']==1 and (half,len(faces),len(uv))==(2771,11080,33240),'unexpected source')
    protected=set(d['rim'])
    for f in faces:
        ys=[old[k]['y'] for k in ids(f)]
        if min(ys)<=f32(78.001) and max(ys)>=78:
            protected.update(k%half for k in ids(f))
    v=[p.copy() for p in old]; moved=set(); keys=sorted(PROFILES)
    for row in range(140,172):
        a=max(k for k in keys if k<=row); b=min(k for k in keys if k>row)
        t=(row-a)/(b-a)
        for c in range(4,10):
            k=row*14+c; p=old[k]
            if k in protected or p['y']<=90: continue
            def at(r):
                return old[r*14+c]['y'] if PROFILES[r] is None else PROFILES[r][c-4]
            y=f32(at(a)*(1-t)+at(b)*t)
            if y!=p['y']:
                need(y>90 and y>old[k+half]['y'],'invalid shoulder altitude')
                v[k]['y']=y; moved.add(k)
    need(len(moved)==189,'unexpected changed point count')
    need(len({xyz(p) for p in v})==len(v),'duplicate vertices')
    affected=0; quality=1.; negative_before=negative_after=0
    for i,f in enumerate(faces):
        ks=ids(f)
        if not any(k in moved for k in ks): continue
        need(i<5154 and f['label']==1,'changed non-rock or non-top face')
        p=tuple(xyz(v[k]) for k in ks); n=normal(*p)
        old_n=normal(*(xyz(old[k]) for k in ks))
        need(n[1]>0 and n[1]==old_n[1],'folded or changed projection')
        q=math.hypot(*n)/max(math.dist(p[0],p[1])**2,math.dist(p[1],p[2])**2,math.dist(p[2],p[0])**2)
        quality=min(quality,q); need(q>.04,'degenerate shoulder face')
        def lit(a): return a[0]*.5337+a[1]*.7071-a[2]*.4639>0
        negative_before+=not lit(old_n); negative_after+=not lit(n)
        affected+=1
    need(affected==452,'unexpected changed face count')
    for h in (78.,f32(78.001)):
        need(signature(v,faces,uv,h)==signature(old,faces,uv,h),'flight crossing changed')
    print(f'MASSIF_SHOULDER01: {len(moved)} vertices / {affected} rock faces; '
          f'min quality {quality:.5f}; no projected folds; exact Y78/Y78.001; '
          f'changed faces without direct sun {negative_before} -> {negative_after}')
    return {**d,'vertices':v}

def main():
    raw=SOURCE.read_bytes().replace(b'\r\n',b'\n')
    sha=hashlib.sha1(f'blob {len(raw)}\0'.encode()+raw).hexdigest()
    need(sha==SOURCE_BLOB,f'wrong STRIP01 export ({sha})')
    d=build(json.loads(raw.decode('utf-8-sig')))
    if OUT.exists():
        need(json.loads(OUT.read_text(encoding='utf-8-sig'))==d,'refusing to overwrite differing export')
    else:
        OUT.parent.mkdir(parents=True,exist_ok=True)
        OUT.write_text(json.dumps(d,separators=(',',':'))+'\n',encoding='utf-8')
    print(OUT)

if __name__=='__main__':
    main()
