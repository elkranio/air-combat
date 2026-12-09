"""LYNX10: two L3S derivatives. Explicit aft vertex remapping of the baked L3S
mesh keeps all forward triangles, slots, and topology intact. No runtime mesh work.
Coordinates are chassis-local; +Z forward. Run with Python 3 to rebuild JSON.
"""
from pathlib import Path
import json

OLD_TAIL = [(1.72,-3.70,-5.72),(2.22,-4.12,-6.02),(3.10,-4.91,-6.42),
            (3.64,-5.82,-6.82),(3.78,-6.12,-6.61)]
OLD_EDGE = (-5.22,-6.23,-6.10,-5.40,-5.65,-6.23,-5.22)
MOUTH = [(-.54,.28),(.35,.28),(.49,.19),(.52,0),(.49,-.19),(.35,-.25),(-.54,-.25)]
VARIANTS = {
    'L4A_Vandal': dict(tail=[(1.72,-3.70,-5.60),(2.18,-4.12,-5.96),
        (2.78,-4.90,-6.37),(3.48,-6.27,-6.82),(3.63,-6.67,-6.79)],
        edge=(-5.32,-6.48,-6.36,-5.52,-5.74,-6.48,-5.32),
        width=2.04, nozzle=(1.18,-.16,-6.48), mouth_width=.91, thickness=.82),
    'L4B_Vandal': dict(tail=[(1.72,-3.18,-5.58),(2.24,-3.28,-5.97),
        (2.88,-4.35,-6.48),(3.24,-5.83,-6.82),(3.37,-6.36,-6.70)],
        edge=(-5.54,-6.12,-6.14,-5.53,-5.72,-6.12,-5.54),
        width=2.28, nozzle=(1.48,-.16,-6.12), mouth_width=.93, thickness=.87),
}

def rounded(p): return tuple(round(v,5) for v in p)

def section(w,edge):
    lo,hi=-.55,.37
    return [(x,y,z) for (x,y),z in zip([(0,hi),(.55*w,hi),(.88*w,hi*.65),
        (w,(lo+hi)*.30),(.86*w,lo*.68),(.55*w,lo),(0,lo)],edge)]

def ring(st,scale=1):
    x,le,te=st; y=.055+.012*x; h=(.115-.012*x)*scale
    return [(x,y+h,le),(x,y+h,te),(x,y-h,te),(x,y-h,le)]

def mouth(nozzle,width=1):
    x,y,z=nozzle
    return ([(x+a*width,y+b,z-.002) for a,b in MOUTH],
            [(x+a*width*.88,y+b*.85,z+.29) for a,b in MOUTH])

def build(base,name,spec):
    mapping={}
    def add(old,new):
        for s in (-1,1):
            for a,b in zip(old,new):
                k=rounded((s*a[0],a[1],a[2])); v=rounded((s*b[0],b[1],b[2]))
                if k in mapping and mapping[k]!=v: raise ValueError(('ambiguous vertex',k))
                mapping[k]=v
    add(section(2.20,OLD_EDGE),section(spec['width'],spec['edge']))
    for a,b in zip(mouth((1.30,-.16,-6.23)),mouth(spec['nozzle'],spec['mouth_width'])): add(a,b)
    for old,new in zip(OLD_TAIL,spec['tail']): add(ring(old),ring(new,spec['thickness']))
    used=set(); parts=[]
    for part in base['parts']:
        src=part['vertices']; verts=[]
        for i in range(0,len(src),3):
            p=tuple(src[i:i+3]); q=mapping.get(p,p)
            if p in mapping: used.add(p)
            verts.extend(q)
        parts.append({'slot':part['slot'],'vertices':verts})
    if used!=set(mapping): raise ValueError(('unmatched source vertices',set(mapping)-used))
    x,y,z=spec['nozzle']
    return {'name':name,'parts':parts,'customNozzles':True,
            'leftNozzle':{'x':-x,'y':y,'z':z-.002},
            'rightNozzle':{'x':x,'y':y,'z':z-.002}}

def main():
    out=Path(__file__).resolve().parents[1]/'Models'
    base=json.loads((out/'L3S_Vandal.json').read_text(encoding='utf-8'))
    for name,spec in VARIANTS.items():
        d=build(base,name,spec)
        (out/(name+'.json')).write_text(json.dumps(d,separators=(',',':'))+'\n',encoding='utf-8')
        print(name,sum(len(p['vertices'])//9 for p in d['parts']),'triangles')

if __name__=='__main__': main()
