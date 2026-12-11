"""APEX04C: merge A3's western double crest, keep the eastern shoulder.
Run from project root: python Tools/Blender/M01_RIDGE_APEX04/refine_c.py
Optional Blender: blender -b --factory-startup --python Tools/Blender/M01_RIDGE_APEX04/refine_c.py -- --blend
"""
import json, sys
from collections import defaultdict
import refine as base
import refine_b as prior

OUT=base.OUT
SRC=OUT/'A3_TwinShoulderSaddle_mesh.json'
NAME='A4_LeftMerge'
# Sections: z, crest height, inner shoulder width (fraction between old side
# crests), shoulder break height, inner toe fraction and toe height.
# Merge the parallel inner crest by filling the narrow intervening trough,
# then falling in one direction from the outer crown into the high saddle.
# Thickest in mid reach; taper toward the existing southern attachment.
WEST=[
 (865,153,.14,144,.36,103),
 (890,158,.19,148,.41,113),
 (920,167,.27,155,.43,125),
 (950,194,.28,177,.45,137),
 (975,199,.30,180,.46,145),
 (1000,208,.29,189,.46,155),
 (1025,210,.31,189,.45,161),
 (1040,217,.30,195,.46,169),
 (1060,222,.27,201,.45,177),
 (1080,232,.25,211,.44,181),
 (1100,220,.25,200,.43,185),
 (1120,216,.23,201,.42,190),
 (1140,225,.23,211,.41,204),
 (1160,231,.20,222,.39,213),
 (1180,240,.19,231,.38,227),
 (1195,248,.18,239,.36,236),
 (1210,253,.17,246,.34,244),
 (1230,238,.15,234,.32,232),
]
# Non-repeating shoulder facets: signed small breaks on the unified inner slope.
# No continuous groove running parallel to the exterior crest.
RIBS=[(929,24,12,.54),(970,18,-8,-.52),(1018,26,13,.48),
      (1061,19,-9,-.47),(1106,23,10,.44),(1150,18,-6,-.36)]
# Three low isolated angular outcrops in the saddle, not a third ridge.
KNOLLS=[(640,941,20,25,11,.25),(642,1022,19,23,14,-.26),(659,1101,14,19,9,.2)]

def sculpt(p,neighbors):
    x,y,z=p
    if y<=80.01 or y>=254.99 or z<=865 or z>=1240: return p
    w,l,r,e=base.row(base.GUIDE,z); t=(x-l)/(r-l)
    delta=0.
    if 0<t<.52:
        h,width,shoulder,toe,foot=base.row(WEST,z)
        # Single crown, broad inner shoulder, then a short steep descent.
        # The profile is monotonic across the merged double-crest region.
        target=base.interp([(0,h),(.075,h-3),(width,shoulder),(toe,foot),(.52,y)],t)
        q=t/max(width,.01)
        for zz,span,amp,skew in RIBS:
            if .12<q<1.6:
                delta+=amp*max(0.,1-abs(z-zz-skew*(t-.22)*95)/span)*min(1.,q/.6,max(0.,(1.6-q)/.45))
        fade=base.smooth((z-865)/50)*base.smooth((1240-z)/27)
        mix=base.smooth(t/.055)*base.smooth((.52-t)/.10)*fade
        delta=(target+delta-y)*mix
    elif .72<t<1:
        # Conservative one-pass residual correction, only inside the right
        # shoulder. Neither its crown nor the outer slope is moved.
        residual=neighbors-y
        delta=max(-3.,min(3.,residual*.22))*base.smooth((t-.72)/.06)*base.smooth((1-t)/.07)*base.smooth((z-900)/45)*base.smooth((1170-z)/35)
    for px,pz,rx,rz,h,skew in KNOLLS:
        q=abs((x-px-skew*(z-pz))/rx)+abs((z-pz)/rz)
        delta+=h*max(0.,1-q)*base.smooth((t-.42)/.07)*base.smooth((.71-t)/.08)
    if not delta:return p
    return x,max(80.01,min(254.5,y+delta*base.smooth((y-80.01)/16))),z

def refine(data):
    v=[tuple(p[k] for k in 'xyz') for p in data['vertices']]
    f=[(base.face_ids(t),t['label']) for t in data['faces']]
    assert len(v)==3684 and len(f)==7364 and len(data['rim'])==216,'unexpected A3 source'
    expected=prior.refine(json.loads(prior.SRC.read_text(encoding='utf-8')))
    assert data['faces']==expected['faces'] and data['rim']==expected['rim'] and data['cornerUV']==expected['cornerUV'],'A3 topology or atlas changed'
    assert all(abs(p[k]-q[k])<1e-5 for p,q in zip(data['vertices'],expected['vertices']) for k in 'xyz'),'A3 geometry changed'
    top=[tri for tri,_ in f if base.cross(*(v[i] for i in tri))[1]>0]
    assert len(top)==5632
    upper={i for t in top for i in t};locked=set(data['rim']);adj=defaultdict(set)
    for tri in top:
        ys=[v[i][1] for i in tri]
        if min(ys)<=78.001 and max(ys)>=78:locked.update(tri)
        for i in tri:adj[i].update(j for j in tri if j!=i)
    new=[sculpt(p,sum(v[j][1] for j in sorted(adj[i]))/len(adj[i])) if i in upper and i not in locked else p for i,p in enumerate(v)]
    base.validate(new,f)
    assert all(new[i]==v[i] for i in locked)
    assert all((a[0],a[2])==(b[0],b[2]) for a,b in zip(v,new))
    assert max(p[1] for p in new)==255
    assert all((a[1]>78)==(b[1]>78) and (a[1]>78.001)==(b[1]>78.001) for a,b in zip(v,new))
    assert all(base.cross(*(new[i] for i in t))[1]>0 for t in top)
    result=dict(data,vertices=[dict(zip('xyz',p)) for p in new])
    print(NAME,len(v),'vertices',len(f),'triangles;',sum(a!=b for a,b in zip(v,new)),'vertices sculpted;',len(locked),'locked')
    return result

def main():
    data=refine(json.loads(SRC.read_text(encoding='utf-8')))
    (OUT/(NAME+'_mesh.json')).write_text(json.dumps(data,separators=(',',':'))+'\n',encoding='utf-8')
    if '--blend' in sys.argv:
        base.NAME=NAME; base.save_blend(data)
if __name__=='__main__':main()
