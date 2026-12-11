"""Offline regression on reconstructed synthetic F/G2 exports (not actual Unity scene)."""
from pathlib import Path
import sys, math, json, importlib.util
import numpy as np
from exposure import relabel, geometry_equal, labels, uv_array
H=Path(__file__).resolve().parent
for name in ('M01_MOUNTAIN_CHUNK02','M01_MOUNTAIN_CHUNK02B','M01_MOUNTAIN_CHUNK02A','M01_MOUNTAIN_CHUNK02E','M01_MOUNTAIN_CHUNK02F','M01_MOUNTAIN_CHUNK02C'):
    sys.path.insert(0,str(H.parent/name))
from cage import make_cage
from shape import broaden
from masks import paint
from compare import face_uv
from retopo import refine
spec=importlib.util.spec_from_file_location('g2_exposure',H.parent/'M01_MOUNTAIN_CHUNK02G2'/'exposure.py');g2=importlib.util.module_from_spec(spec);spec.loader.exec_module(g2)
for sample in (lambda x,y:-12.,lambda x,y:10.,lambda x,y:36.,lambda x,y:12+8*math.sin(x/45)*math.cos(y/38)):
    v,f,s,r,uv=make_cage(sample)
    d={'version':1,'vertices':[dict(x=x-150,y=z,z=y-720) for x,y,z in v],'faces':[dict(a=a,b=c,c=b,slot=t) for (a,b,c),t in zip(f,s)],'uv':[dict(x=x,y=y) for x,y in uv],'rim':r}
    b,_=broaden(d);r,s,*_=paint(d);r=np.rint(r*255).astype(np.uint8);s=np.rint(s*255).astype(np.uint8)
    cont,_,_=face_uv(b,r,s);old_uv=[dict(x=float(x),y=float(y)) for x,y in cont]
    f,_=refine(b,old_uv,r,s);a,_=g2.relabel(f);before=json.dumps(a);out,stats=relabel(a,f)
    assert json.dumps(a)==before and geometry_equal(a,out)
    assert np.array_equal(labels(a)==2,labels(out)==2) and np.array_equal(uv_array(a)[labels(a)==2],uv_array(out)[labels(a)==2])
    assert stats['actualGain']>0
    print('PASS: G2->G3 gain %.1f%% of G2 rock; %.1f%% of prior gain; border %.1f -> %.1f'%(100*stats['actualGain']/stats['projectedRockG2'],100*stats['actualGain']/max(1,stats['projectedRockG2']-stats['projectedRockF']),stats['boundaryG2'],stats['boundaryG3']),flush=True)
