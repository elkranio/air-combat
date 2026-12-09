"""LYNX08: preserve the LYNX07 nose/wing architecture and rework only aft geometry.
Run from any directory with Python 3; no Blender or runtime generation needed.
"""
from pathlib import Path
import json
from build_lynx import Model, mean, sub
from build_brutal import CONFIG, section, outer_ring, plate, inlet, gun

# Aft shell Z at center top, inner engine shoulder, outer engine shoulder,
# outer chine, lower chine, lower engine shoulder, center bottom.
# Nozzle lip is always Z=-6.232, center X=+/-1.30, Y=-.16.
TAILS = {
    'K2_Reaver': dict(base='K_Reaver',
        edge=(-4.98,-6.23,-6.22,-5.30,-5.60,-6.23,-4.98),
        tail=[(1.82,-3.65,-5.75),(2.18,-3.92,-7.10),
              (2.78,-4.85,-7.88),(3.16,-5.65,-7.30),(3.37,-6.02,-6.92)],
        fin=[(1.58,.36,-3.12,-6.05,.16),(2.35,1.50,-4.52,-6.74,.07),
             (2.65,1.74,-5.16,-6.62,.028)]),
    'L2_Vandal': dict(base='L_Vandal',
        edge=(-5.22,-6.23,-6.10,-5.40,-5.65,-6.23,-5.22),
        tail=[(1.72,-3.70,-5.72),(2.22,-4.00,-6.06),
              (3.15,-4.80,-6.75),(3.92,-5.79,-7.62),(4.13,-6.12,-7.25)],
        fin=[(1.66,.35,-3.26,-5.96,.15),(2.51,1.35,-4.43,-6.58,.065),
             (2.83,1.58,-4.95,-6.52,.026)]),
    'M2_Revenant': dict(base='M_Revenant',
        edge=(-7.26,-6.23,-6.18,-5.35,-5.62,-6.23,-7.10),
        tail=[(1.72,-3.56,-5.78),(2.22,-3.76,-6.15),
              (2.93,-4.05,-6.22),(3.52,-4.82,-7.12),(3.78,-5.72,-6.74)],
        fin=[(1.57,.32,-3.08,-5.91,.16),(2.48,1.16,-4.30,-6.12,.065),
             (2.83,1.38,-4.92,-6.02,.025)]),
}

def aft_half(st,edge):
    return [(x,y,z) for (x,y,_),z in zip(section(*st),edge)]

def exhaust(m,half,s):
    # Keep the original LYNX07 nozzle mouth, recess and socket axes exactly.
    z=-6.23; cx=1.30; cy=-.16
    coords=[(-.54,.28),(.35,.28),(.49,.19),(.52,0),(.49,-.19),(.35,-.25),(-.54,-.25)]
    b=[(cx+x,cy+y,z-.002) for x,y in coords]
    c=[(cx+x*.88,cy+y*.85,z+.29) for x,y in coords]
    a,b,c=([(s*x,y,zz) for x,y,zz in ring] for ring in (half,b,c))
    for i in range(len(a)):
        j=(i+1)%len(a)
        m.face('Hull',[a[i],a[j],b[j],b[i]],(0,0,-1))
        pts=[b[i],b[j],c[j],c[i]]
        m.face('Dark',pts,sub((s*cx,cy,mean(pts)[2]),mean(pts)))
    m.face('Dark',c,(0,0,-1))

def build(spec):
    c=CONFIG[spec['base']]
    m=Model()
    h=aft_half(c['body'][0],spec['edge'])
    aft=h+[(-x,y,z) for x,y,z in reversed(h[1:-1])]
    m.loft([aft]+[outer_ring(st) for st in c['body'][1:]],'Hull',False,True)
    for s in (-1,1): exhaust(m,h,s)
    m.body(c['glass'],mat='Glass')
    for s in (-1,1):
        plate(m,s,c['wing'],True)
        plate(m,s,spec['tail'])
        m.fin(s,spec['fin'],['Hull','Dark'])
        inlet(m,s,c['intake']); gun(m,s)
    return m

if __name__=='__main__':
    out=Path(__file__).resolve().parents[1]/'Models'
    for name,spec in TAILS.items():
        d=build(spec).data(name)
        (out/(name+'.json')).write_text(json.dumps(d,separators=(',',':'))+'\n',encoding='utf-8')
        print(name,sum(len(p['vertices'])//9 for p in d['parts']))
