"""Synthetic geometry checks using earlier B/04 generators, no Blender required."""
import sys,math,importlib.util,json
from pathlib import Path
H=Path(__file__).resolve().parent
from shape import make

def mod(name,path):
 s=importlib.util.spec_from_file_location(name,path);m=importlib.util.module_from_spec(s);s.loader.exec_module(m);return m
c=mod('cage',H.parent/'M01_MOUNTAIN_CHUNK02'/'cage.py')
b=mod('bshape',H.parent/'M01_MOUNTAIN_CHUNK02B'/'shape.py')
four=mod('four',H.parent/'M01_MOUNTAIN_CHUNK04'/'shape.py')
for g in [lambda x,z:-12.,lambda x,z:10.,lambda x,z:36.,lambda x,z:12+8*math.sin((x+150)/45)*math.cos((z+720)/38)]:
 v,f,s,r,uv=c.make_cage(lambda x,y:g(x-150,y-720));d={'version':1,'vertices':[dict(x=x-150,y=z,z=y-720) for x,y,z in v],'faces':[dict(a=a,b=c,c=b,slot=t,label=t) for (a,b,c),t in zip(f,s)],'uv':[dict(x=x,y=y) for x,y in uv],'rim':r};d,_=b.broaden(d)
 for face,old in zip(d['faces'],s):face['label']=old
 a,ast=four.make(d,g);before=json.dumps(a);x,st=make(a,g,-1440.,5);assert json.dumps(a)==before;before=json.dumps(x);y,st2=make(x,g,-1810.,6);assert json.dumps(x)==before;print('PASS',ast['southZ'],st,st2,flush=True)
