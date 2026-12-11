"""Offline synthetic paint regression; does not execute Blender or Unity."""
from pathlib import Path
import sys,json,hashlib,math,tempfile
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent.parent/'M01_MOUNTAIN_CHUNK02'))
from cage import make_cage
from masks import bake
import numpy as np

for i,fn in enumerate((lambda x,y:-12,lambda x,y:10,lambda x,y:36,lambda x,y:12+8*math.sin(x/45)*math.cos(y/38))):
    v,f,s,r,uv=make_cage(fn);v=np.asarray(v,dtype=np.float32)
    d={'version':1,'vertices':[dict(x=float(x)-150,y=float(z),z=float(y)-720) for x,y,z in v],
       'faces':[dict(a=a,b=c,c=b,slot=t) for (a,b,c),t in zip(f,s)],'uv':[dict(x=x,y=y) for x,y in uv],'rim':r}
    def digest():return hashlib.sha256(json.dumps(d,sort_keys=True).encode()).hexdigest()
    h=digest();n=1024 if i==0 else 512
    with tempfile.TemporaryDirectory() as td:
        p=Path(td);bake(d,'709B58',p,p,n=n)
        for variant in 'ABC':
            raw=(p/f'{variant}_Albedo.png').read_bytes();assert raw[:8]==b'\x89PNG\r\n\x1a\n' and int.from_bytes(raw[16:20],'big')==n and int.from_bytes(raw[20:24],'big')==n
        assert (p/'A_Albedo.png').read_bytes()!=(p/'B_Albedo.png').read_bytes()!=(p/'C_Albedo.png').read_bytes()
    assert digest()==h
    print('Synthetic surface',i,'unchanged source SHA256',h)
