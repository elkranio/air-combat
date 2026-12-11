import sys,math,importlib.util
from pathlib import Path
H=Path(__file__).resolve().parent
sys.path.insert(0,str(H.parent/'M01_MOUNTAIN_CHUNK02'))
from cage import make_cage
spec=importlib.util.spec_from_file_location('bshape',H.parent/'M01_MOUNTAIN_CHUNK02B'/'shape.py');b=importlib.util.module_from_spec(spec);spec.loader.exec_module(b)
from shape import make
import json

for g in [lambda x,z: -12,lambda x,z:10,lambda x,z:36,lambda x,z:12+8*math.sin((x+150)/45)*math.cos((z+720)/38)]:
 v,f,s,r,uv=make_cage(lambda x,y:g(x-150,y-720));d={'version':1,'vertices':[dict(x=x-150,y=z,z=y-720) for x,y,z in v],'faces':[dict(a=a,b=c,c=b,slot=t,label=t) for (a,b,c),t in zip(f,s)],'uv':[dict(x=x,y=y) for x,y in uv],'rim':r};d,_=b.broaden(d)
 for face,old in zip(d['faces'],s):face['label']=old
 before=json.dumps(d);out,stats=make(d,g,340.,7);assert json.dumps(d)==before; before=json.dumps(out);out2,stats2=make(out,g,370.,8);assert json.dumps(out)==before;print("PASS B -> 07 -> 08",stats,stats2,flush=True)

# Full synthetic B -> E -> F -> G2 -> G3 -> 04 integration (flat F=10).
# Retain the already imported CHUNK04 module while loading the previous stages.
import numpy as np
for name in ('M01_MOUNTAIN_CHUNK02A','M01_MOUNTAIN_CHUNK02E','M01_MOUNTAIN_CHUNK02F','M01_MOUNTAIN_CHUNK02C'):
    sys.path.insert(0,str(H.parent/name))
from masks import paint
from compare import face_uv
from retopo import refine
def module(name,path):
    spec=importlib.util.spec_from_file_location(name,path);obj=importlib.util.module_from_spec(spec);spec.loader.exec_module(obj);return obj
g2=module('g2_exposure',H.parent/'M01_MOUNTAIN_CHUNK02G2'/'exposure.py')
g3=module('g3_exposure',H.parent/'M01_MOUNTAIN_CHUNK02G3'/'exposure.py')
v,f,s,r,uv=make_cage(lambda x,y:10.)
d={'version':1,'vertices':[dict(x=x-150,y=z,z=y-720) for x,y,z in v],'faces':[dict(a=a,b=c,c=b,slot=t) for (a,b,c),t in zip(f,s)],'uv':[dict(x=x,y=y) for x,y in uv],'rim':r}
bd,_=b.broaden(d);rock,snow,*_=paint(d);rock=np.rint(rock*255).astype(np.uint8);snow=np.rint(snow*255).astype(np.uint8)
cont,_,_=face_uv(bd,rock,snow);old_uv=[dict(x=float(x),y=float(y)) for x,y in cont]
fd,_=refine(bd,old_uv,rock,snow);g2d,_=g2.relabel(fd);g3d,_=g3.relabel(g2d,fd)
before=json.dumps(g3d);out,stats=make(g3d,lambda x,z:10.,340.,7);assert json.dumps(g3d)==before;before=json.dumps(out);out2,stats2=make(out,lambda x,z:10.,370.,8);assert json.dumps(out)==before;print('FULL G3 -> 07 -> 08 PASS',stats,stats2,flush=True)
