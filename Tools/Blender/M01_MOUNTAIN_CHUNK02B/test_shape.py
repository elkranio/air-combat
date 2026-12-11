"""Synthetic regression; source cage used only to create test fixtures, not production."""
import sys,math,copy
from pathlib import Path
sys.dont_write_bytecode=True
from shape import broaden,f32
sys.path.insert(0,str(Path(__file__).resolve().parent.parent/'M01_MOUNTAIN_CHUNK02'))
from cage import make_cage

def export(sample):
    v,f,s,r,uv=make_cage(sample)
    return {'version':1,'vertices':[dict(x=f32(x)-150,y=f32(z),z=f32(y)-720) for x,y,z in v],
            'faces':[dict(a=a,b=c,c=b,slot=k) for (a,b,c),k in zip(f,s)],'rim':r,
            'uv':[dict(x=f32(a),y=f32(b)) for a,b in uv]}

surfaces=[lambda x,y,h=h:h for h in (-12,0,10,20,36)]
surfaces += [lambda x,y,h=h,a=a,b=b:h+a*math.sin(x/45+b)*math.cos(y/38) for h in (-4,10,22) for a in (4,8,12) for b in (0,1.3)]
ratios=[]; counts=[]
for sample in surfaces:
    d=export(sample);original=copy.deepcopy(d);n,stats=broaden(d)
    assert d==original
    # Unity import operates in float32; repeat all checks in that representation.
    a=copy.deepcopy(d); b=copy.deepcopy(n)
    for z in (a,b):
        for p in z['vertices']:
            for k in p:p[k]=f32(p[k])
    protected=set(a['rim'])|set(range(918,1836))
    for face in a['faces']:
        f=[face[k] for k in ('a','b','c')]
        if min(a['vertices'][i]['y'] for i in f)<=f32(78.01):protected.update(f)
    assert all(a['vertices'][i]==b['vertices'][i] for i in protected)
    assert max(p['y'] for p in a['vertices'])==max(p['y'] for p in b['vertices'])
    assert sum(p!=q for p,q in zip(a['vertices'],b['vertices']))==stats['changed']
    ratios.append(sum(q for _,_,p,q in stats['rows'])/sum(p for _,_,p,q in stats['rows']))
    counts.append(stats['changed'])
print(f'{len(surfaces)} synthetic surfaces passed; changed vertices {min(counts)}..{max(counts)}, mean crown width ratio per fixture {min(ratios):.3f}..{max(ratios):.3f}')
