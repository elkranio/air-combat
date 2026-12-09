"""LYNX07: long, low, angular fighter airframes. +Z forward; +Y up.
Only primitive triangle/loft helpers reused. A continuous shell includes
both exhausts. No external nacelles; no noisy random surface subdivision.
"""
from pathlib import Path
import json, math
from build_lynx import Model, mean, sub

# (z, half width, belly, dorsal deck); tail to nose.
CONFIG = {
 'K_Reaver': dict(body=[(-6.23,2.18,-.56,.38),(-4.65,2.25,-.61,.62),(-2.20,2.20,-.61,.73),(.30,2.02,-.52,.68),(2.20,1.60,-.41,.56),(3.20,1.04,-.30,.46),(5.18,.72,-.22,.39),(7.10,.29,-.10,.17),(8.30,.025,-.025,.025)],
 wing=[(1.40,1.12,-2.62),(2.12,.52,-2.88),(4.68,-1.47,-3.05),(4.91,-1.62,-3.08)],
 tail=[(1.54,-3.96,-5.84),(2.17,-4.06,-5.77),(3.13,-5.05,-5.84)],
 fin=[(1.47,.38,-3.12,-5.89,.16),(2.19,1.65,-4.40,-5.57,.052),(2.25,1.76,-4.56,-5.44,.024)],
 glass=[(2.82,.31,.36,.53),(3.63,.43,.42,.76),(4.78,.40,.34,.75),(5.73,.26,.23,.47),(6.22,.07,.17,.24)],
 intake=(1.34,2.25,.47,-.22,.20)),
 'L_Vandal': dict(body=[(-6.23,2.20,-.55,.37),(-4.80,2.29,-.60,.56),(-2.28,2.33,-.60,.69),(-.10,2.14,-.48,.65),(1.72,1.71,-.40,.53),(2.90,1.12,-.29,.43),(5.03,.62,-.18,.32),(7.27,.26,-.09,.15),(8.80,.025,-.025,.025)],
 wing=[(1.43,.90,-3.23),(2.24,.20,-3.22),(5.04,-2.20,-3.56),(5.32,-2.47,-3.60)],
 tail=[(1.63,-3.95,-5.96),(2.05,-4.18,-5.78),(3.08,-5.26,-5.88)],
 fin=[(1.63,.34,-3.26,-5.91,.15),(2.40,1.54,-4.56,-5.64,.055),(2.48,1.68,-4.74,-5.48,.024)],
 glass=[(2.97,.30,.32,.49),(3.82,.40,.38,.69),(5.04,.34,.28,.66),(6.02,.23,.19,.41),(6.47,.07,.13,.21)],
 intake=(1.36,2.08,.48,-.23,.20)),
 'M_Revenant': dict(body=[(-6.23,2.22,-.51,.34),(-4.65,2.31,-.54,.56),(-2.45,2.41,-.55,.62),(-.25,2.25,-.49,.62),(1.68,1.95,-.40,.53),(3.32,1.22,-.30,.45),(5.12,.79,-.20,.34),(7.04,.31,-.09,.16),(8.38,.025,-.025,.025)],
 wing=[(1.42,2.28,-2.85),(2.45,1.22,-3.14),(3.12,.89,-3.01),(3.35,-.18,-2.83),(4.88,-1.79,-3.05),(5.10,-2.02,-3.08)],
 tail=[(1.55,-3.54,-6.02),(2.35,-4.07,-5.85),(2.87,-4.76,-5.65)],
 fin=[(1.53,.32,-3.05,-5.86,.16),(2.42,1.34,-4.26,-5.64,.055),(2.55,1.47,-4.44,-5.43,.024)],
 glass=[(3.12,.30,.34,.49),(3.90,.43,.40,.72),(4.91,.39,.33,.68),(5.79,.25,.23,.44),(6.22,.07,.16,.23)],
 intake=(1.52,2.12,.48,-.21,.19)),
}

def section(z,w,lo,hi):
    # Broad central deck and angular shoulder, not three round tubes.
    return [(0,hi,z),(.55*w,hi,z),(.88*w,hi*.65,z),(w,(lo+hi)*.30,z),(.86*w,lo*.68,z),(.55*w,lo,z),(0,lo,z)]

def outer_ring(st):
    h=section(*st)
    return h+ [(-x,y,z) for x,y,z in reversed(h[1:-1])]

def exhaust(m,st,s):
    # Close each half of aft shell around an actual recessed exhaust.
    a=section(*st); z=st[0]; cx=1.30; cy=-.16
    coords=[(-.54,.28),(.35,.28),(.49,.19),(.52,0),(.49,-.19),(.35,-.25),(-.54,-.25)]
    b=[(cx+x,cy+y,z-.002) for x,y in coords]
    c=[(cx+x*.88,cy+y*.85,z+.29) for x,y in coords]
    a,b,c=([ (s*x,y,zz) for x,y,zz in ring] for ring in (a,b,c))
    for i in range(len(a)):
        j=(i+1)%len(a)
        m.face('Hull',[a[i],a[j],b[j],b[i]],(0,0,-1))
        pts=[b[i],b[j],c[j],c[i]]
        m.face('Dark',pts,sub((s*cx,cy,mean(pts)[2]),mean(pts)))
    m.face('Dark',c,(0,0,-1))

def shell(m,stations):
    rings=[outer_ring(st) for st in stations]
    # Explicit outward vector for each panel; identical top deck normals on
    # planar sections. Avoid any triangle-wise material variation.
    m.loft(rings,'Hull',False,True)
    for s in (-1,1): exhaust(m,stations[0],s)

def plate(m,s,stations,mark=False):
    # Thin planar wing slabs with shallow taper; independent top and bottom
    # planes rather than a noisy ridge per triangle. All heights affine in X.
    rings=[]
    for x,le,te in stations:
        y=.055+.012*x; h=.115-.012*x
        rings.append([(s*x,y+h,le),(s*x,y+h,te),(s*x,y-h,te),(s*x,y-h,le)])
    mats=['Wing']*(len(rings)-1)
    if mark: mats[-1]='Mark'
    m.loft(rings,mats)

def inlet(m,s,c):
    x,z,w,lo,hi=c; x*=s
    # Small angular mouth half-buried at leading shoulder. The collar is
    # local only: it does not extend into a separate engine nacelle.
    rings=[m.ringz(x,z-.55,w*1.04,lo-.06,hi+.09),m.ringz(x,z,w,lo,hi)]
    m.loft(rings,'Hull',True,False)
    m.aperture(x,z,(lo+hi)/2,w,(hi-lo)/2,.16,True,True,rings[-1])

def gun(m,s):
    # Preserve the old muzzle location with a short fairing in the chine.
    x=s*1.35
    rings=[m.ringz(x,1.93,.19,-.25,.03),m.ringz(x,2.30,.135,-.235,.015)]
    m.loft(rings,'Dark',True,False)
    m.aperture(x,2.30,-.11,.135,.125,.095,True,True,rings[-1])

def build(c):
    m=Model(); shell(m,c['body']); m.body(c['glass'],mat='Glass')
    for s in (-1,1):
        plate(m,s,c['wing'],True); plate(m,s,c['tail'])
        m.fin(s,c['fin'],['Hull','Dark']); inlet(m,s,c['intake']); gun(m,s)
    return m

if __name__=='__main__':
    out=Path(__file__).resolve().parents[1]/'Models'
    for name,c in CONFIG.items():
        d=build(c).data(name)
        (out/(name+'.json')).write_text(json.dumps(d,separators=(',',':'))+'\n',encoding='utf-8')
        print(name,sum(len(p['vertices'])//9 for p in d['parts']))
