"""LYNX11: L4B with short, faceted exhaust collars. +Z forward.
Rebuild only L5 from the checked-in L4B mesh; all external airframe panels stay.
"""
from pathlib import Path
import json
from build_vandal_l4 import VARIANTS, mouth, rounded

NAME = 'L5_Vandal'
EXTENSION = .34


def mirror(p, side):
    return rounded((side*p[0], p[1], p[2]))


def sub(a,b):
    return tuple(x-y for x,y in zip(a,b))


def cross(a,b):
    return (a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0])


def dot(a,b):
    return sum(x*y for x,y in zip(a,b))


def quad(dst, a,b,c,d, normal):
    for p,q,r in ((a,b,c),(a,c,d)):
        n=cross(sub(q,p),sub(r,p))
        if dot(n,n)<1e-10: raise ValueError('degenerate collar')
        if dot(n,normal)<0: q,r=r,q
        for v in (p,q,r): dst.extend(v)


def build(base):
    spec=VARIANTS['L4B_Vandal']
    x,y,z=spec['nozzle']
    old_lip,old_recess=mouth(spec['nozzle'],spec['mouth_width'])
    def shape(ring,dz,sx,sy):
        return [rounded((x+(a-x)*sx,y+(b-y)*sy,c-dz)) for a,b,c in ring]
    # Broad root, shallow faceted shoulder, narrower dark end band.
    mid=shape(old_lip,.21,1.04,1.03)
    lip=shape(old_lip,EXTENSION,.94,.96)
    recess=shape(old_recess,EXTENSION,.94,.96)
    mapping={mirror(a,s):mirror(b,s) for s in (-1,1)
             for aa,bb in ((old_lip,lip),(old_recess,recess)) for a,b in zip(aa,bb)}
    parts={p['slot']:list(p['vertices']) for p in base['parts']}
    # Preserve the old hull-to-mouth seam, move only the original dark liner.
    dark=parts['Dark']; found=set()
    for i in range(0,len(dark),3):
        v=tuple(dark[i:i+3])
        if v in mapping:
            dark[i:i+3]=mapping[v]; found.add(v)
    if found!=set(mapping): raise ValueError('L4B nozzle vertices no longer match')
    for s in (-1,1):
        rings=[[mirror(p,s) for p in r] for r in (old_lip,mid,lip)]
        for a,b,slot in ((rings[0],rings[1],'Hull'),(rings[1],rings[2],'Dark')):
            for i in range(len(a)):
                j=(i+1)%len(a)
                points=(a[i],a[j],b[j],b[i])
                normal=(sum(p[0] for p in points)/4-s*x,
                        sum(p[1] for p in points)/4-y,0)
                quad(parts[slot],*points,normal)
    return {'name':NAME,'parts':[{'slot':p['slot'],'vertices':parts[p['slot']]} for p in base['parts']],
            'customNozzles':True,'leftNozzle':{'x':-x,'y':y,'z':round(z-.002-EXTENSION,5)},
            'rightNozzle':{'x':x,'y':y,'z':round(z-.002-EXTENSION,5)}}


def main():
    out=Path(__file__).resolve().parents[1]/'Models'
    base=json.loads((out/'L4B_Vandal.json').read_text(encoding='utf-8'))
    data=build(base)
    (out/(NAME+'.json')).write_text(json.dumps(data,separators=(',',':'))+'\n',encoding='utf-8')


if __name__=='__main__': main()
