from pathlib import Path
import sys,json,hashlib,math
import numpy as np
from retopo import refine, labels_from_uv
from collections import defaultdict
HERE=Path(__file__).resolve().parent
sys.path[:0]=[str(HERE.parent/p) for p in ('M01_MOUNTAIN_CHUNK02','M01_MOUNTAIN_CHUNK02B','M01_MOUNTAIN_CHUNK02A','M01_MOUNTAIN_CHUNK02E','M01_MOUNTAIN_CHUNK02C')]
from cage import make_cage
from shape import broaden
from masks import paint
from compare import face_uv
for sample in (lambda x,y:-12.,lambda x,y:10.,lambda x,y:36.,lambda x,y:12+8*math.sin(x/45)*math.cos(y/38)):
    v,f,s,r,uv=make_cage(sample)
    d={'version':1,'vertices':[dict(x=x-150,y=z,z=y-720) for x,y,z in v],'faces':[dict(a=a,b=c,c=b,slot=t) for (a,b,c),t in zip(f,s)],'uv':[dict(x=x,y=y) for x,y in uv],'rim':r}
    b,_=broaden(d);r,s,*_=paint(d);r=np.rint(r*255).astype(np.uint8);s=np.rint(s*255).astype(np.uint8)
    cont,_,_=face_uv(b,r,s);old_uv=[dict(x=float(x),y=float(y)) for x,y in cont];before=json.dumps(b)
    out,stats=refine(b,old_uv,r,s);assert json.dumps(b)==before
    assert stats['topFaces']>1716 and stats['movedOld']>0 and stats['repaintedChildren']>0
    assert all(0<=p['x']<=1 and 0<=p['y']<=1 for p in out['cornerUV'])
    def positions(d):return np.array([[p['x'],p['y'],p['z']] for p in d['vertices']],dtype=np.float32)
    def faces(d):return np.array([[f[k] for k in ('a','b','c')] for f in d['faces']])
    p,q=positions(b),positions(out); fa,fb=faces(b),faces(out)
    assert np.array_equal(p.min(axis=0),q.min(axis=0)) and np.array_equal(p.max(axis=0),q.max(axis=0))
    def crossing(d):
        vv=positions(d); ff=faces(d); parts=[];h=np.float32(78.001)
        for slot in range(3):
            for i,f in enumerate(d['faces']):
                if f['slot']!=slot:continue
                tri=vv[ff[i]]
                if tri[:,1].min()<=h<tri[:,1].max():parts.append(tri)
        return np.asarray(parts)
    assert np.array_equal(crossing(b),crossing(out))
    def boundary_lengths(d,labels):
        vv=positions(d); ff=faces(d); ee=defaultdict(list)
        for i,f in enumerate(ff):
            if np.cross(vv[f[1]]-vv[f[0]],vv[f[2]]-vv[f[0]])[1]<=0:continue
            for a,c in zip(f,np.roll(f,-1)):ee[tuple(sorted((a,c)))].append(i)
        return np.asarray([np.linalg.norm(vv[a]-vv[c]) for (a,c),ls in ee.items() if len(ls)==2 and labels[ls[0]]!=labels[ls[1]] and min(vv[a,1],vv[c,1])>78.01])
    before_edges=boundary_lengths(b,labels_from_uv(old_uv));after_edges=boundary_lengths(out,[f['label'] for f in out['faces']]);assert len(before_edges) and len(after_edges)
    print('upper material border edge p90 %.1f -> %.1f units'%(np.percentile(before_edges,90),np.percentile(after_edges,90)))
    assert np.percentile(after_edges,90)<np.percentile(before_edges,90)
    print('PASS synthetic ground; protected faces and float32 crossing triangles exact, bounds, closure, UV range, source unchanged')
