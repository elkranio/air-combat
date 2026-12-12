"""MASSIF02B: coarse block sculpt, on the validated MASSIF02 solid.
Only upper rock changes. No noise, subdivision, new material or flight belt.
"""
import argparse
import importlib.util
import json
import sys
sys.dont_write_bytecode = True
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
SOURCE = ROOT / 'Resources/Blender/MASSIF02/Massif02_mesh.json'
OUTPUT = ROOT / 'Resources/Blender/MASSIF02B/Massif02B_mesh.json'


def base_module():
    spec = importlib.util.spec_from_file_location('massif02', ROOT/'Tools/Blender/MASSIF02/sculpt.py')
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def tent(x, center, left, right):
    return max(0., 1.-abs(x-center)/(left if x<center else right))


def sample(knots, x):
    if x <= knots[0][0]: return knots[0][1]
    for (a,v),(b,w) in zip(knots,knots[1:]):
        if x<=b: return v+(w-v)*(x-a)/(b-a)
    return knots[-1][1]


# The two main gullies are not parallel: they turn inland along distinct
# trajectories and have different cross sections. Piecewise linear macro
# controls deliberately give flat cheeks rather than round depressions.
# z at front, drift per depth column, left/right span, depth in Y, retreat in X.
GULLIES = [(-43, 2.4, 17, 26, 43, 18), (53, -1.65, 24, 15, 47, 21)]
# Three unequal massive blocks. Each has a different shoulder and direction.
# z, drift, left/right span, vertical gain, outward push.
BLOCKS = [(-89, -1.4, 27, 31, 24, 14), (9, 1.8, 24, 33, 29, 17),
          (99, -2.0, 29, 21, 21, 12)]
# Broad depth envelopes; changes are zero at the protected low bank, and fade
# at the inner back slope. No repeated thin terrace or noise layer.
CUT = [(4,0),(6,.35),(8,.85),(10,1),(13,.95),(16,.62),(18,0)]
PUSH = [(4,0),(6,.52),(8,1),(10,.9),(12,.62),(15,.25),(18,0)]
LIFT = [(4,0),(6,.7),(7,1),(9,.95),(11,.75),(14,.22),(16,0),(18,0)]


def crossings(m, data, level):
    return [tuple(f[k] for k in 'abc') for f in data['faces']
            if min(data['vertices'][f[k]]['y'] for k in 'abc') <= level <=
            max(data['vertices'][f[k]]['y'] for k in 'abc')]


def sculpt(m, old, top_count, n):
    points = [p.copy() for p in old['vertices']]
    original = old['vertices']
    levels = (78.,m.f32(78.001))
    frozen = set(old['rim']) | {i for i in range(n) if original[i]['y']<=92}
    for level in levels:
        for face in crossings(m,old,level): frozen.update(face)
    nc=len(m.COLS)
    cap=max(p['y'] for p in original)
    for r,z in enumerate(m.STATIONS):
        end=m.smooth((155-abs(z)-33)/25)
        for c in range(nc):
            i=r*nc+c
            if i in frozen: continue
            x,y=original[i]['x'],original[i]['y']
            weight=end*m.smooth((y-92)/30)
            cut_y=cut_x=lift=push=0.
            for center,drift,left,right,depth,retreat in GULLIES:
                k=tent(z,center+drift*(c-6),left,right)*sample(CUT,c)
                cut_y+=k*depth; cut_x+=k*retreat
            for center,drift,left,right,gain,out in BLOCKS:
                k=tent(z,center+drift*(c-6),left,right)
                lift+=k*gain*sample(LIFT,c);push+=k*out*sample(PUSH,c)
            # Keep each row ordered in X: bounded move relative to adjacent
            # fixed source edges, so neighboring shifted vertices cannot fold.
            lo=(original[i+1]['x']-x)*.44 if c<nc-1 else 0.
            hi=(original[i-1]['x']-x)*.44 if c>0 else 0.
            dx=m.clamp((push-cut_x)*weight,lo,hi)
            ny=m.clamp(y+(lift-cut_y)*weight,92.,cap)
            points[i]=m.point(x+dx,ny,original[i]['z'])
            points[i+n]=m.point(x+dx,original[i+n]['y'],original[i+n]['z'])
    result={**old,'vertices':points}
    for level in levels:
        before=crossings(m,old,level);after=crossings(m,result,level)
        assert before==after and all(points[i]==original[i] for t in before for i in t)
    assert all(points[i]==original[i] and points[i+n]==original[i+n] for i in old['rim'])
    assert old['faces']==result['faces'] and old['cornerUV']==result['cornerUV']
    assert max(p['y'] for p in points)==cap
    m.validate(result,top_count,n)
    moved=sum(a!=b for a,b in zip(points[:n],original[:n]))
    dx=max(abs(a['x']-b['x']) for a,b in zip(points[:n],original[:n]))
    dy=[a['y']-b['y'] for a,b in zip(points[:n],original[:n])]
    assert moved>100 and min(dy)<-25 and max(dy)>12
    print(f'MASSIF02B: {moved} surface vertices changed; max X shift {dx:.1f}u; Y delta {min(dy):.1f}..{max(dy):+.1f}u; both Y78 crossing face sets identical')
    return result


def main():
    p=argparse.ArgumentParser();p.add_argument('--source',type=Path,default=SOURCE);p.add_argument('--output',type=Path,default=OUTPUT);a=p.parse_args()
    m=base_module();expected,top,n=m.build()
    old=json.loads(a.source.read_text(encoding='utf-8'))
    assert old==expected, 'source differs from MASSIF02 generator; do not overwrite or guess'
    data=sculpt(m,old,top,n)
    a.output.parent.mkdir(parents=True,exist_ok=True)
    a.output.write_text(json.dumps(data,separators=(',',':'))+'\n',encoding='utf-8')
    print(a.output)


if __name__=='__main__':main()
