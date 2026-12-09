"""LYNX12: two independently authored aft shapes, using M2's baked mesh.
No runtime geometry; +Z forward. Preserve front, wing, cockpit, weapon sockets.
"""
from pathlib import Path
import json
from build_vandal_l4 import rounded, ring, MOUTH

OLD_EDGE=(-7.26,-6.23,-6.18,-5.35,-5.62,-6.23,-7.10)
OLD_TAIL=[(1.72,-3.56,-5.78),(2.22,-3.76,-6.15),
          (2.93,-4.05,-6.22),(3.52,-4.82,-7.12),(3.78,-5.72,-6.74)]
VARIANTS={
    # Compact power block: broad shallow exhausts at the aft edge; shorter
    # swept control surfaces nest against the chine, not a second main wing.
    'M3A_Revenant': dict(edge=(-6.34,-6.50,-6.40,-5.60,-5.84,-6.50,-6.25),
        width=2.30, nozzle=(1.34,-.16,-6.57), mouth_width=1.10, mouth_height=1.04,
        tail=[(1.72,-3.48,-5.52),(2.22,-3.70,-5.91),(2.80,-4.30,-6.14),
              (3.18,-5.33,-6.55),(3.32,-5.74,-6.42)], thickness=.87),
    # Central spear: two tucked exhausts flank an elongated angular spine.
    # Short clipped lateral planes give the centerline clear priority.
    'M3B_Revenant': dict(edge=(-7.48,-6.05,-5.98,-5.38,-5.56,-6.05,-7.25),
        width=2.17, nozzle=(1.43,-.14,-6.10), mouth_width=.94, mouth_height=.92,
        tail=[(1.72,-3.42,-5.58),(2.22,-3.72,-5.94),(2.74,-4.36,-6.18),
              (3.10,-5.15,-6.49),(3.23,-5.72,-6.36)], thickness=.82),
}


def section(w,edge):
    lo,hi=-.51,.34
    xy=[(0,hi),(.55*w,hi),(.88*w,hi*.65),(w,(lo+hi)*.30),
        (.86*w,lo*.68),(.55*w,lo),(0,lo)]
    return [(x,y,z) for (x,y),z in zip(xy,edge)]


def mouth(nozzle,w=1,h=1):
    x,y,z=nozzle
    return ([(x+a*w,y+b*h,z-.002) for a,b in MOUTH],
            [(x+a*w*.88,y+b*h*.85,z+.29) for a,b in MOUTH])


def build(base,name,spec):
    mapping={}
    def add(old,new):
        for side in (-1,1):
            for a,b in zip(old,new):
                k=rounded((side*a[0],a[1],a[2]))
                v=rounded((side*b[0],b[1],b[2]))
                if k in mapping and mapping[k]!=v: raise ValueError(('ambiguous vertex',k))
                mapping[k]=v
    add(section(2.22,OLD_EDGE),section(spec['width'],spec['edge']))
    for a,b in zip(mouth((1.30,-.16,-6.23)),mouth(spec['nozzle'],spec['mouth_width'],spec['mouth_height'])):
        add(a,b)
    for a,b in zip(OLD_TAIL,spec['tail']): add(ring(a),ring(b,spec['thickness']))
    used=set(); parts=[]
    for part in base['parts']:
        src=part['vertices']; verts=[]
        for i in range(0,len(src),3):
            p=tuple(src[i:i+3]); verts.extend(mapping.get(p,p))
            if p in mapping: used.add(p)
        parts.append({'slot':part['slot'],'vertices':verts})
    if used!=set(mapping): raise ValueError(('unmatched source vertices',set(mapping)-used))
    x,y,z=spec['nozzle']
    return {'name':name,'parts':parts,'customNozzles':True,
            'leftNozzle':{'x':-x,'y':y,'z':round(z-.002,5)},
            'rightNozzle':{'x':x,'y':y,'z':round(z-.002,5)}}


def main():
    out=Path(__file__).resolve().parents[1]/'Models'
    base=json.loads((out/'M2_Revenant.json').read_text(encoding='utf-8'))
    for name,spec in VARIANTS.items():
        d=build(base,name,spec)
        (out/(name+'.json')).write_text(json.dumps(d,separators=(',',':'))+'\n',encoding='utf-8')
        print(name,sum(len(p['vertices'])//9 for p in d['parts']),'triangles')

if __name__=='__main__': main()
