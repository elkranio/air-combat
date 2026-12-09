"""LYNX13: M3B with reinforced shoulder chines and short exhaust collars.
Keep the center spear, wings, fins and tailplanes. +Z forward; no runtime mesh work.
"""
from pathlib import Path
import json
from build_revenant_m3 import VARIANTS, mouth
from build_vandal_l4 import rounded
from build_vandal_l5 import quad, mirror

NAME = 'M4_Revenant'
EXTENSION = .28
# Body sections of M_Revenant, behind the canopy. Keep the low profile:
# broaden the upper shoulder and chine more than the lower sidewall.
SECTIONS = [(-4.65, 2.31, -.54, .56, 1.06, .035),
            (-2.45, 2.41, -.55, .62, 1.09, .055),
            (-.25, 2.25, -.49, .62, 1.035, .025)]


def build(base):
    parts = {p['slot']: list(p['vertices']) for p in base['parts']}
    hull = parts['Hull']
    # Exact station vertices; do not scale fins, wing, cockpit, or gun sockets.
    mapping = {}
    for z, w, lo, hi, spread, rise in SECTIONS:
        pts = [(0,hi,z),(.55*w,hi,z),(.88*w,hi*.65,z),
               (w,(lo+hi)*.30,z),(.86*w,lo*.68,z),(.55*w,lo,z),(0,lo,z)]
        for (x,y,z), f, dy in zip(pts,(1,spread,spread,spread,1.025,1.015,1),
                                   (0,rise,rise*.55,0,0,0,0)):
            for s in (-1,1):
                mapping[rounded((s*x,y,z))] = rounded((s*x*f,y+dy,z))
    found = set()
    for i in range(0,len(hull),3):
        p = tuple(hull[i:i+3])
        if p in mapping:
            hull[i:i+3] = mapping[p]; found.add(p)
    if found != set(mapping): raise ValueError(('M3B shoulder mismatch', set(mapping)-found))

    spec = VARIANTS['M3B_Revenant']
    x,y,z = spec['nozzle']
    old_lip,old_recess = mouth(spec['nozzle'],spec['mouth_width'],spec['mouth_height'])
    def shape(ring,dz,sx,sy):
        return [rounded((x+(a-x)*sx,y+(b-y)*sy,c-dz)) for a,b,c in ring]
    # Short broad power collar; slightly splayed midsection and clipped exit.
    mid = shape(old_lip,.16,1.09,1.04)
    lip = shape(old_lip,EXTENSION,1.02,.98)
    recess = shape(old_recess,EXTENSION,1.02,.98)
    mapping = {mirror(a,s):mirror(b,s) for s in (-1,1)
               for aa,bb in ((old_lip,lip),(old_recess,recess)) for a,b in zip(aa,bb)}
    dark = parts['Dark']; found = set()
    for i in range(0,len(dark),3):
        p = tuple(dark[i:i+3])
        if p in mapping:
            dark[i:i+3] = mapping[p]; found.add(p)
    if found != set(mapping): raise ValueError(('M3B nozzle mismatch',set(mapping)-found))
    for s in (-1,1):
        rings = [[mirror(p,s) for p in r] for r in (old_lip,mid,lip)]
        for a,b,slot in ((rings[0],rings[1],'Hull'),(rings[1],rings[2],'Dark')):
            for i in range(len(a)):
                j = (i+1)%len(a)
                points = (a[i],a[j],b[j],b[i])
                normal = (sum(p[0] for p in points)/4-s*x,
                          sum(p[1] for p in points)/4-y,0)
                quad(parts[slot],*points,normal)
    return {'name':NAME, 'parts':[{'slot':p['slot'],'vertices':parts[p['slot']]} for p in base['parts']],
            'customNozzles':True,'leftNozzle':{'x':-x,'y':y,'z':round(z-.002-EXTENSION,5)},
            'rightNozzle':{'x':x,'y':y,'z':round(z-.002-EXTENSION,5)}}


def main():
    out = Path(__file__).resolve().parents[1]/'Models'
    base = json.loads((out/'M3B_Revenant.json').read_text(encoding='utf-8'))
    data = build(base)
    (out/(NAME+'.json')).write_text(json.dumps(data,separators=(',',':'))+'\n',encoding='utf-8')

if __name__ == '__main__': main()
