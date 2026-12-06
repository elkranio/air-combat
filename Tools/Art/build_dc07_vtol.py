#!/usr/bin/env python3
"""Three fictional low-poly silhouette studies. Decorative exterior meshes only."""
import json, math
from pathlib import Path

class Model:
    def __init__(self,name):
        self.name=name; self.vertices=[]; self.slots={}
    def face(self,points,ink,inside):
        # Convex component faces, outward winding, flat shaded.
        for i in range(1,len(points)-1):
            a,b,c=points[0],points[i],points[i+1]
            u=[b[k]-a[k] for k in range(3)]; v=[c[k]-a[k] for k in range(3)]
            n=(u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0])
            if sum(t*t for t in n)<1e-12: raise ValueError('degenerate face')
            if sum(n[k]*(a[k]-inside[k]) for k in range(3))<0:b,c=c,b
            j=len(self.vertices);self.vertices.extend([a,b,c]);self.slots.setdefault(ink,[]).extend([j,j+1,j+2])
    def loft(self,rings,ink='Panel',top='Armor',bottom='HullDark',ends='Dark'):
        inside=tuple(sum(p[k] for r in rings for p in r)/sum(map(len,rings)) for k in range(3))
        self.face(rings[0],ends,inside);self.face(rings[-1],ends,inside)
        for a,b in zip(rings,rings[1:]):
            local=tuple(sum(p[k] for p in a+b)/len(a+b) for k in range(3))
            for i in range(len(a)):
                j=(i+1)%len(a); poly=[a[i],a[j],b[j],b[i]]
                y=sum(p[1] for p in poly)/4
                color=top if y>inside[1]+.14 else bottom if y<inside[1]-.14 else ink
                self.face(poly,color,local)
    def body(self,sections,ink='Panel',top='Armor',bottom='HullDark',ends='Dark'):
        # Cross-section silhouette, no interiors or moving pieces.
        rings=[]
        for z,x,y,w,h in sections:
            rings.append([(x+w*a,y+h*b,z) for a,b in [(-.62,-1),(.62,-1),(1,-.38),(1,.38),(.62,1),(-.62,1),(-1,.38),(-1,-.38)]])
        self.loft(rings,ink,top,bottom,ends)
    def wing(self,side,sections,y=.1):
        # One continuous tapered silhouette; red outer panel, no shared end caps.
        rings=[]
        for x,front,rear,offset,t in sections:
            rings.append([(side*x,y+offset-t/2,rear),(side*x,y+offset-t/2,front),(side*x,y+offset+t/2,front),(side*x,y+offset+t/2,rear)])
        for k,(a,b) in enumerate(zip(rings,rings[1:])):
            inside=tuple(sum(p[d] for p in a+b)/8 for d in range(3)); red=k==len(rings)-2
            for i in range(4):
                j=(i+1)%4;self.face([a[i],a[j],b[j],b[i]],'Red' if red else ('Armor' if i==2 else 'HullDark' if i==0 else 'Panel'),inside)
            if k==0:self.face(a,'Panel',inside)
            if k==len(rings)-2:self.face(b,'Red',inside)
    def fin(self,x,points,cant=0,ink='Panel'):
        # Fixed decorative tail silhouette, extruded in X.
        rings=[[(x+dx+cant*(y-0.4),y,z) for z,y in points] for dx in [-.15,.15]]
        self.loft(rings,ink,'Red','HullDark',ink)
    def data(self):
        return {'name':self.name,'vertices':[dict(zip(('x','y','z'),(round(v,5) for v in p))) for p in self.vertices], 'slots':[{'material':k,'triangles':v} for k,v in self.slots.items()]}

# A: long narrow fuselage, clipped swept wings, twin tails on visibly separated shoulders.
a=Model('DC07_A_Freestyle')
a.body([(-7.1,0,0,.62,.56),(-5.4,0,.02,1.05,.82),(-1.4,0,.06,1.65,1.08),(2.5,0,.08,1.5,1.03),(4.5,0,.04,1.02,.76),(6.1,0,.03,.51,.39),(7.7,0,0,.08,.08)])
a.body([(2.05,0,.72,.69,.27),(3.1,0,.93,.84,.61),(4.55,0,.75,.66,.45),(5.25,0,.47,.29,.19)],'Glass','Glass','HullDark','Glass')
for s in [-1,1]:
    a.body([(-6.7,s*1.48,.06,.65,.66),(-4.8,s*1.51,.1,.79,.78),(-.4,s*1.68,.04,.86,.81),(2.6,s*1.75,.05,.79,.77),(3.35,s*1.68,.04,.55,.57)],'Panel','Armor','HullDark','Dark')
    a.wing(s,[(1.05,2.1,-3.15,0,.48),(4.8,-.25,-3.9,.05,.28),(5.65,-.95,-3.95,.08,.18)])
    a.wing(s,[(1.0,-4.55,-6.8,.1,.25),(3.6,-5.5,-7.0,.22,.16),(4.1,-5.75,-7.05,.23,.11)])
    a.fin(s*1.75,[(-6.8,.55),(-4.4,.62),(-5.7,2.95),(-6.65,3.05)],s*.12)
# B: short nose and stout shoulders, high swept wings and single vertical tail.
b=Model('DC07_B_Harrier')
b.body([(-6.6,0,0,.43,.48),(-5.1,0,0,.83,.75),(-2.2,0,.03,1.41,.97),(1.2,0,.1,1.86,1.22),(3.1,0,.08,1.65,1.08),(4.9,0,.05,.92,.72),(6.7,0,0,.1,.1)])
b.body([(2.4,0,.9,.69,.32),(3.3,0,1.08,.82,.59),(4.6,0,.76,.62,.42),(5.35,0,.45,.28,.18)],'Glass','Glass','HullDark','Glass')
for s in [-1,1]:
    b.body([(-2.6,s*1.32,.05,.55,.62),(-.9,s*1.91,.12,.98,.98),(2.35,s*2.02,.12,1.05,1.02),(3.25,s*1.9,.1,.78,.85)],'Panel','Armor','HullDark','Dark')
    b.wing(s,[(1.25,1.55,-2.55,0,.48),(4.75,.0,-3.4,.06,.28),(5.75,-.5,-3.55,.07,.17)],y=.65)
    b.wing(s,[(.45,-4.25,-6.4,0,.24),(2.75,-5.1,-6.7,.1,.16),(3.2,-5.3,-6.7,.15,.11)],y=.18)
b.fin(0,[(-6.5,.4),(-3.65,.55),(-5.25,3.15),(-6.3,3.2)])
# DC07d: more sculptural volume without changing the chosen plan silhouette.
b.vertices=[(x,y*1.28,z) for x,y,z in b.vertices]
# C: broad faceted center mass and trapezoid wings, outward canted tail pair.
c=Model('DC07_C_Lightning')
c.body([(-7.1,0,0,.92,.82),(-5.55,0,.02,1.45,.99),(-2.2,0,.03,2.12,1.18),(1.65,0,.05,2.28,1.22),(3.3,0,.02,1.8,.98),(5.15,0,.01,1.03,.66),(7.45,0,0,.09,.09)])
c.body([(1.6,0,.96,.78,.26),(2.65,0,1.18,.88,.57),(4.15,0,.82,.69,.44),(4.95,0,.47,.34,.19)],'Glass','Glass','HullDark','Glass')
for s in [-1,1]:
    c.body([(-4.2,s*1.58,.04,.42,.55),(-1.2,s*2.06,.04,.61,.8),(2.5,s*2.02,.03,.75,.86),(3.3,s*1.89,.02,.49,.61)],'Panel','Panel','HullDark','Dark')
    c.wing(s,[(1.5,2.0,-3.6,0,.51),(4.7,-.15,-3.75,.02,.32),(5.7,-.8,-3.45,.02,.17)],y=.05)
    c.wing(s,[(.95,-3.9,-6.8,.06,.31),(3.6,-5.1,-6.9,.08,.19),(4.2,-5.35,-6.85,.1,.12)],y=.15)
    c.fin(s*1.55,[(-6.45,.5),(-3.45,.62),(-4.95,2.72),(-6.15,2.82)],s*.42)

if __name__=='__main__':
    dst=Path(__file__).resolve().parents[2]/'Assets/_Project/Editor/Carrier01/DC07VtolGeometry.json'
    data={'models':[m.data() for m in (a,b,c)]}
    dst.parent.mkdir(parents=True,exist_ok=True)
    dst.write_text('{\n"models":[\n'+',\n'.join(json.dumps(m,separators=(',',':')) for m in data['models'])+'\n]\n}\n',encoding='utf-8')
