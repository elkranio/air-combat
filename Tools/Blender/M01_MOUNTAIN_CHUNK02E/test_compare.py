"""Synthetic regression; never author production geometry."""
from pathlib import Path
import sys,json,hashlib,tempfile
import numpy as np
sys.dont_write_bytecode=True
HERE=Path(__file__).resolve().parent
sys.path[:0]=[str(HERE.parent/'M01_MOUNTAIN_CHUNK02'),str(HERE.parent/'M01_MOUNTAIN_CHUNK02B')]
from cage import make_cage
from shape import broaden
from compare import bake,faceted,face_uv
from masks import paint
for h in (10,-12,36):
    v,f,s,r,uv=make_cage(lambda x,y:h)
    d={'version':1,'vertices':[dict(x=x-150,y=z,z=y-720) for x,y,z in v],'faces':[dict(a=a,b=c,c=b,slot=t) for (a,b,c),t in zip(f,s)],'uv':[dict(x=x,y=y) for x,y in uv],'rim':r}
    b,_=broaden(d);digest=lambda:hashlib.sha256(json.dumps(b).encode()).hexdigest();before=digest()
    r,s,*_=paint(d);r=np.rint(r*255).astype(np.uint8);s=np.rint(s*255).astype(np.uint8)
    if h==10:
        with tempfile.TemporaryDirectory() as td:
            p=Path(td);(cont,flat,labels),rp,sp=bake(b,r,s,'709B58',p,p)
            assert (p/'Polygon_A.png').read_bytes()==(p/'Guarded_A.png').read_bytes()
            assert (p/'Polygon_C.png').read_bytes()!=(p/'Guarded_C.png').read_bytes()
    else:
        faceted(r,4);faceted(s,3);cont,flat,labels=face_uv(b,r,s)
    assert digest()==before
    assert cont.shape==flat.shape==(3668*3,2) and (cont>=0).all() and (cont<=1).all() and (flat>=0).all() and (flat<=1).all()
    assert np.all(flat.reshape(-1,3,2)==flat.reshape(-1,3,2)[:,:1,:])
    print('PASS ground',h,'unchanged source, UV ranges and flat face sampling')
