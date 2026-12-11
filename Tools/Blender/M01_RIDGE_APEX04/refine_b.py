"""APEX04B: thicken the two shoulders of the installed A2, remove its third spine.
Run from repo: python Tools/Blender/M01_RIDGE_APEX04/refine_b.py
Optional Blender: blender -b --factory-startup --python Tools/Blender/M01_RIDGE_APEX04/refine_b.py -- --blend
"""
from pathlib import Path
import json, math, sys
import refine as base

ROOT=base.ROOT
OUT=base.OUT
SRC=OUT/'A2_CentralCascade_mesh.json'
NAME='A3_TwinShoulderSaddle'
# Cross-section controls, south to north. z, valley center fraction, valley Y,
# west inner buttress fraction/height, east inner buttress fraction/height.
# Shoulder crowns fade toward the joins; the interior is a subordinate saddle.
SECTIONS=[
 (850,.49,78,.13,125,.86,118),
 (880,.52,91,.15,146,.84,134),
 (910,.55,105,.21,159,.83,154),
 (938,.52,119,.24,173,.77,166),
 (968,.47,132,.19,188,.80,179),
 (995,.50,143,.25,192,.76,185),
 (1025,.54,151,.21,196,.75,201),
 (1054,.56,163,.25,212,.81,202),
 (1080,.51,171,.23,215,.76,205),
 (1107,.47,180,.21,204,.79,202),
 (1134,.49,192,.24,215,.78,220),
 (1160,.53,206,.23,230,.75,226),
 (1185,.51,231,.26,242,.73,239),
 (1208,.49,246,.24,251,.75,249),
 (1227,.50,242,.24,247,.75,243),
 (1245,.50,211,.22,217,.78,210),
]
# Small, separated sharp rocks on the saddle, not a connected third crest.
# x,z, half widths x/z, height, oblique x shift per z.
KNOLLS=[(637,907,22,22,13,.28),(600,963,19,24,17,-.28),
        (655,1026,21,29,18,.20),(617,1090,17,23,14,-.24),
        (649,1140,13,16,10,.18)]
# Local shoulder relief within the inner flanks: staggered angular spurs and cuts.
# Each feature tapers to zero toward the saddle and the original outer crest.
WEST=[(914,17,9),(965,22,13),(1004,14,-8),(1047,25,11),(1095,18,-8),(1144,18,9)]
EAST=[(930,18,10),(982,15,-8),(1024,23,12),(1073,18,-9),(1124,22,11),(1162,14,-6)]

def sculpt(p):
    x,y,z=p
    if z<=850 or z>=1247 or y<=80.01 or y>=254.99: return p
    w,l,r,e=base.row(base.GUIDE,z); t=(x-l)/(r-l)
    if not 0<t<1: return p  # existing outer flanks and footprint unchanged
    c,low,wl,wh,er,eh=base.row(SECTIONS,z)
    # Broad shoulder mass, then a clearly subordinate, wide inner depression.
    # Near the peak the cleft closes; downstream the saddle fans out.
    left_floor=wl+(c-wl)*.73; right_floor=c+(er-c)*.32
    keys=[(0,y),(wl,wh),(left_floor,low+3),(c,low),
          (right_floor,low+2),(er,eh),(1,y)]
    target=base.interp(keys,t)
    # Keep narrow, independent angular spurs. No random height noise.
    for px,pz,rx,rz,h,skew in KNOLLS:
        q=abs((x-px-skew*(z-pz))/rx)+abs((z-pz)/rz)
        target+=h*max(0.,1-q)*base.smooth((t-wl)/.12)*base.smooth((er-t)/.12)
    for features,left in ((WEST,True),(EAST,False)):
        q=(t-wl)/(left_floor-wl) if left else (er-t)/(er-right_floor)
        if 0<q<1:
            for z0,width,amp in features:
                offset=(q-.5)*(19 if left else -23)
                target+=amp*max(0.,1-abs(z-z0-offset)/width)*min(1.,q*3,(1-q)*3)
    fade=base.smooth((z-850)/50)*base.smooth((1247-z)/24)
    blend=base.smooth(t/.10)*base.smooth((1-t)/.10)*fade
    yy=y+(target-y)*blend*base.smooth((y-80.01)/16)
    return (x,max(80.01,min(254.5,yy)),z)

def refine(data):
    v=[tuple(p[k] for k in 'xyz') for p in data['vertices']]
    f=[(base.face_ids(t),t['label']) for t in data['faces']]
    assert len(v)==3684 and len(f)==7364 and len(data['rim'])==216,'unexpected A2 source'
    # Compare against a fresh reconstruction of A2 from its locked A source.
    expected=base.refine(json.loads(base.SRC.read_text(encoding='utf-8')))
    assert data['faces']==expected['faces'] and data['rim']==expected['rim'],'A2 topology changed'
    assert all(abs(p[k]-q[k])<1e-5 for p,q in zip(data['vertices'],expected['vertices']) for k in 'xyz'),'A2 geometry changed'
    assert data['cornerUV']==expected['cornerUV'],'A2 atlas changed'
    top=[tri for tri,_ in f if base.cross(*(v[i] for i in tri))[1]>0]
    assert len(top)==5632
    upper={i for tri in top for i in tri}; locked=set(data['rim'])
    for tri in top:
        ys=[v[i][1] for i in tri]
        if min(ys)<=78.001<=max(ys):locked.update(tri)
    # Leave all non-upper geometry and every crossing triangle exactly as stored.
    new=[sculpt(p) if i in upper and i not in locked else p for i,p in enumerate(v)]
    base.validate(new,f)
    assert all(new[i]==v[i] for i in locked)
    assert all((a[0],a[2])==(b[0],b[2]) for a,b in zip(v,new))
    assert max(p[1] for p in new)==255
    assert all((a[1]>78.001)==(b[1]>78.001) for a,b in zip(v,new))
    assert all(base.cross(*(new[i] for i in t))[1]>0 for t in top)
    result=dict(data,vertices=[dict(zip('xyz',p)) for p in new])
    print(NAME, len(v),'vertices',len(f),'triangles;',sum(a!=b for a,b in zip(v,new)),'vertices sculpted;',len(locked),'locked')
    return result

def main():
    data=refine(json.loads(SRC.read_text(encoding='utf-8')))
    (OUT/(NAME+'_mesh.json')).write_text(json.dumps(data,separators=(',',':'))+'\n',encoding='utf-8')
    if '--blend' in sys.argv:
        base.NAME=NAME; base.save_blend(data)
if __name__=='__main__':main()
