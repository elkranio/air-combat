"""LYNX06 authored three distinct silhouettes, chassis-local +Z forward.
Uses only the primitive geometry helpers, not the old airframe configurations.
"""
from pathlib import Path
import math,json
from build_lynx import Model,mean,sub

# Main surfaces have explicit longitudinal stations and coherent wing ridges.
def hull(m,stations,mat='Hull'):
    m.body(stations,mat=mat)

def shifted(m,stations,cap0=True,cap1=True,mat='Hull'):
    m.loft([m.ringz(x,z,w,lo,hi) for x,z,w,lo,hi in stations],mat,cap0,cap1)

def wing(m,s,stations,mark=1,mat='Wing'):
    n=len(stations)-1
    m.wing(s,stations,[mat]*(n-mark)+['Mark']*mark)

def engines(m,s,stations):
    # Rear opening aligned to stock FX axis. Forward end can be buried in hull.
    shifted(m,stations,False,True)
    x,z,w,lo,hi=stations[0]
    m.aperture(x,z,(lo+hi)/2,w,(hi-lo)/2,.23,False,True,m.ringz(x,z,w,lo,hi))

def inlet(m,s,x,z,w,lo,hi):
    # Dark inset on forward-facing shoulder, short collar blends into body.
    x*=s
    shifted(m,[(x,z-.55,w*1.10,lo-.07,hi+.09),(x,z,w,lo,hi)],True,False)
    m.aperture(x,z,(lo+hi)/2,w,(hi-lo)/2,.17,True,True,m.ringz(x,z,w,lo,hi))

def gun(m,s):
    # Compact swept fairing joins the central body to stock muzzle location.
    shifted(m,[(s*.72,.70,.23,-.27,.06),(s*1.10,1.42,.26,-.26,.04),(s*1.35,2.30,.15,-.245,.025)],True,False,'Dark')
    m.aperture(s*1.35,2.30,-.11,.15,.135,.10,True,False,m.ringz(s*1.35,2.30,.15,-.245,.025))

def h():
    m=Model()
    # Mave-inspired lifting body: broad single sculpted shell; no long side pods.
    hull(m,[(-5.65,1.76,-.40,.38),(-4.55,2.18,-.54,.64),(-2.70,2.40,-.55,.76),(-.65,2.03,-.43,.67),(1.05,1.60,-.33,.57),(2.55,1.01,-.24,.47),(4.30,.55,-.15,.33),(6.12,.22,-.07,.15),(7.62,.023,-.023,.025)])
    hull(m,[(1.72,.23,.36,.52),(2.43,.43,.37,.87),(3.75,.39,.27,.95),(4.88,.25,.20,.63),(5.60,.07,.15,.25)],'Glass')
    for s in (-1,1):
        gun(m,s)
        engines(m,s,[(s*1.3,-6.23,.65,-.51,.19),(s*1.3,-5.45,.78,-.52,.40),(s*1.25,-4.40,.85,-.38,.54)])
        inlet(m,s,1.23,1.43,.41,-.25,.25)
        # Broad crescent main wing, smooth contour by deliberate station spacing.
        wing(m,s,[(1.35,1.02,-4.88,.02,.15,.37),(2.27,.28,-4.47,.025,.115,.37),(3.45,-1.03,-3.80,.055,.082,.39),(4.40,-1.82,-3.42,.10,.055,.42),(5.12,-2.36,-3.28,.14,.035,.43),(5.32,-2.72,-3.05,.16,.018,.45)],2)
        # Wide-set low canted tail, no separate horizontal appendages.
        m.fin(s,[(1.76,.36,-3.05,-5.70,.16),(2.06,.77,-3.66,-5.64,.12),(2.48,1.34,-4.36,-5.45,.065),(2.59,1.42,-4.57,-5.28,.025)],['Hull','Hull','Mark'])
    return m

def i():
    m=Model()
    # YF-19-inspired wasp waist, distinct narrow forebody, forward-swept wings.
    hull(m,[(-5.74,1.87,-.40,.31),(-4.45,1.89,-.47,.49),(-2.65,1.66,-.48,.61),(-.82,1.23,-.38,.59),(1.03,.82,-.29,.49),(2.55,.66,-.22,.45),(4.33,.47,-.15,.31),(6.36,.18,-.065,.13),(8.03,.023,-.023,.024)])
    hull(m,[(2.04,.22,.35,.51),(2.87,.39,.33,.79),(4.01,.36,.25,.89),(5.17,.23,.15,.57),(5.83,.07,.12,.21)],'Glass')
    for s in (-1,1):
        gun(m,s)
        engines(m,s,[(s*1.3,-6.23,.55,-.48,.16),(s*1.30,-5.30,.68,-.52,.34),(s*1.23,-3.85,.73,-.48,.41),(s*1.00,-2.1,.64,-.39,.40)])
        inlet(m,s,.91,.32,.40,-.24,.23)
        # Longer span, gentle sweep, narrow chord; not a broad V-shaped slab.
        wing(m,s,[(1.08,-1.10,-4.60,.02,.135,.40),(1.85,-.92,-4.04,.025,.10,.40),(2.85,-.12,-2.93,.035,.073,.41),(4.08,.83,-1.64,.055,.052,.42),(5.22,1.66,-.42,.075,.035,.43),(5.62,1.83,.04,.085,.023,.44),(5.75,1.56,.42,.09,.014,.45)],2)
        wing(m,s,[(.49,3.98,2.78,.11,.07,.4),(1.24,3.72,2.69,.13,.048,.4),(1.91,3.30,2.80,.15,.024,.44),(2.03,3.06,2.93,.15,.014,.45)],0)
        wing(m,s,[(1.45,-4.30,-6.0,.03,.095,.4),(2.50,-4.54,-6.10,.08,.062,.41),(3.45,-5.22,-5.95,.16,.025,.43)],1)
        m.fin(s,[(1.32,.30,-3.72,-5.71,.15),(1.60,.88,-4.1,-5.63,.105),(2.11,1.50,-4.82,-5.43,.05),(2.17,1.58,-4.96,-5.30,.022)],['Hull','Hull','Mark'])
    return m

def j():
    m=Model()
    # Lucifer-inspired twin-boom architecture, deliberately separated shoulders.
    hull(m,[(-4.90,.39,-.27,.32),(-3.60,.56,-.39,.47),(-1.28,.69,-.39,.58),(1.2,.72,-.34,.57),(3.0,.60,-.23,.48),(4.9,.38,-.16,.33),(6.62,.13,-.06,.12),(7.71,.024,-.024,.025)])
    hull(m,[(1.80,.24,.43,.58),(2.63,.40,.42,.92),(3.77,.36,.33,.98),(4.88,.21,.23,.65),(5.52,.07,.15,.27)],'Glass')
    for s in (-1,1):
        gun(m,s)
        # Splayed nacelles bend back toward stock exhaust sockets rather than
        # displacing the existing engine VFX. Gap is intentional and readable.
        stations=[(s*1.3,-6.23,.59,-.49,.17),(s*1.73,-5.20,.69,-.52,.31),(s*2.35,-3.73,.78,-.54,.48),(s*2.69,-1.60,.79,-.49,.51),(s*2.44,.25,.69,-.35,.46),(s*2.05,1.62,.50,-.22,.35)]
        shifted(m,stations,False,False)
        for (x,z,w,lo,hi),front in [(stations[0],False),(stations[-1],True)]:
            m.aperture(x,z,(lo+hi)/2,w,(hi-lo)/2,.23,front,True,m.ringz(x,z,w,lo,hi))
        wing(m,s,[(.51,2.0,-2.98,.02,.13,.33),(1.33,1.18,-3.44,.025,.10,.35),(2.55,.20,-4.04,.04,.09,.38)],0)
        # Outboard swept blades; broad tip with two clipped corners.
        wing(m,s,[(2.62,-.25,-3.92,.025,.125,.36),(3.45,-.58,-4.07,.06,.085,.37),(4.40,-1.55,-4.18,.12,.055,.4),(5.42,-2.55,-4.04,.20,.034,.43),(5.68,-2.96,-3.72,.22,.018,.45)],2)
        m.fin(s,[(2.13,.37,-3.20,-5.52,.16),(2.40,.82,-3.68,-5.30,.10),(2.76,1.39,-4.32,-5.02,.054),(2.83,1.46,-4.46,-4.88,.023)],['Hull','Hull','Mark'])
    return m

MODELS={'H_Mave':h,'I_Valkyrie':i,'J_Lucifer':j}
if __name__=='__main__':
    out=Path(__file__).resolve().parents[1]/'Models'
    for name,build in MODELS.items():
        data=build().data(name)
        (out/(name+'.json')).write_text(json.dumps(data,separators=(',',':'))+'\n',encoding='utf-8')
        print(name,sum(len(p['vertices'])//9 for p in data['parts']))
