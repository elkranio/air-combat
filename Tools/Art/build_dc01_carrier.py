#!/usr/bin/env python3
"""DC01 V1 stylized game mesh. Standard-library only, Unity local axes: +Z bow, +Y up.
Outputs deterministic native mesh source; no Blender or external asset dependency.
"""
import json, math
from pathlib import Path

PALETTE = {
    'Hull': (111,120,128), 'HullDark': (61,69,79), 'Waterline': (76,47,45),
    'Armor': (133,142,148), 'Deck': (81,89,99), 'Panel': (99,109,119),
    'Dark': (28,34,42), 'Pit': (38,45,53), 'Glass': (34,69,81),
    'Red': (177,64,51), 'Mark': (181,185,176), 'Hazard': (179,143,69),
    'Light': (119,192,185),
}
assemblies=[]
sockets=[]

def xyz(p): return dict(zip(('x','y','z'),(round(float(v),5) for v in p)))

class Part:
    def __init__(self,name,pivot=(0,0,0)):
        self.name=name;self.pivot=pivot;self.v=[];self.slots={};self.index={}
        assemblies.append(self)
    def tri(self,a,b,c,mat):
        # Skip only degenerate clipped triangles, never emit invalid geometry.
        u=[b[i]-a[i] for i in range(3)];v=[c[i]-a[i] for i in range(3)]
        n=(u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0])
        if sum(x*x for x in n)<1e-12:return
        ids=self.slots.setdefault(mat,[])
        for p in (a,b,c):
            q=tuple(round(p[i]-self.pivot[i],5) for i in range(3))
            if q not in self.index:self.index[q]=len(self.v);self.v.append(q)
            ids.append(self.index[q])
    def quad(self,a,b,c,d,mat):self.tri(a,b,c,mat);self.tri(a,c,d,mat)
    def cap(self,poly,y,mat,up=True):
        # Polygon is CCW in XZ; reverse for +Y face in Unity XYZ.
        pts=[(x,y,z) for x,z in poly]
        for i in range(1,len(pts)-1):
            if up:self.tri(pts[0],pts[i+1],pts[i],mat)
            else:self.tri(pts[0],pts[i],pts[i+1],mat)
    def loft(self,rings,materials,top,bottom):
        # Each ring is (height, CCW xz polygon). Equal corner counts.
        for (y0,p0),(y1,p1),mat in zip(rings,rings[1:],materials):
            for i in range(len(p0)):
                j=(i+1)%len(p0)
                a=(p0[i][0],y0,p0[i][1]); b=(p0[j][0],y0,p0[j][1]);
                c=(p1[j][0],y1,p1[j][1]); d=(p1[i][0],y1,p1[i][1]);
                self.quad(a,d,c,b,mat)
        self.cap(rings[0][1],rings[0][0],bottom,False)
        self.cap(rings[-1][1],rings[-1][0],top)
    def prism(self,p,y0,y1,side,top=None):self.loft([(y0,p),(y1,p)],[side],top or side,side)
    def box(self,x,z,w,l,y0,y1,mat,top=None):self.prism(rect(x,z,w,l),y0,y1,mat,top)
    def bevel(self,x,z,w,l,y0,y1,b,side,top):
        p=chamfer(x,z,w,l,b)
        self.loft([(y0,p),(y1-.6,p),(y1,chamfer(x,z,w-1.2,l-1.2,max(.15,b-.5)))],[side,'Armor'],top,side)
    def paint(self,poly,y,mat):self.cap(poly,y,mat)
    def data(self):return {'name':self.name,'pivot':xyz(self.pivot),'vertices':[xyz(p) for p in self.v],'slots':[{'material':k,'triangles':v} for k,v in self.slots.items()]}

def rect(x,z,w,l):return [(x-w/2,z-l/2),(x+w/2,z-l/2),(x+w/2,z+l/2),(x-w/2,z+l/2)]
def chamfer(x,z,w,l,b):
    a,c=x-w/2,x+w/2;d,e=z-l/2,z+l/2
    return [(a+b,d),(c-b,d),(c,d+b),(c,e-b),(c-b,e),(a+b,e),(a,e-b),(a,d+b)]
def scale(p,x,z):return [(a*x,b*z) for a,b in p]
def clip(p,axis,value,greater):
    out=[]
    def inside(a):return a[axis]>=value-1e-8 if greater else a[axis]<=value+1e-8
    for a,b in zip(p,p[1:]+p[:1]):
        if inside(a):out.append(a)
        if inside(a)!=inside(b):
            t=(value-a[axis])/(b[axis]-a[axis]);out.append(tuple(a[i]+t*(b[i]-a[i]) for i in range(2)))
    return out

def sock(name,p,parent=''):sockets.append({'name':name,'position':xyz(p),'parent':parent})

# Broad armored shoulders, faceted bow and a low sloped waterline hull.
outline=[(-42,-126),(42,-126),(55,-110),(60,-82),(60,72),(48,104),(25,126),(-25,126),(-48,104),(-60,72),(-60,-82),(-55,-110)]
hull=Part('Hull')
hull.loft([(-8,scale(outline,.73,.92)),(-.2,scale(outline,.82,.97)),(2,scale(outline,.87,.98)),(7,scale(outline,.94,.99)),(12,outline)],['HullDark','Waterline','HullDark','Hull'],'HullDark','HullDark')
# The hull's roof is below the lift well, not a solid slab spanning its travel.
# Main deck height 22; opening x +/-27, z -44..34. The four pieces form a real hole.
for name,p in [('Deck_Bow',clip(outline,1,34,True)),('Deck_Stern',clip(outline,1,-44,False)),('Deck_Port',clip(clip(clip(outline,1,-44,True),1,34,False),0,-27,False)),('Deck_Starboard',clip(clip(clip(outline,1,-44,True),1,34,False),0,27,True))]:
    Part(name).prism(p,12,22,'Armor','Deck')
# Recessed floor, darker internal walls visible when the platform is lowered.
pit=Part('Lift_Well')
pit.box(0,-5,54,78,12.02,12.55,'Pit')
for x in [-26.6,26.6]:pit.box(x,-5,.8,78,12.55,21.8,'Pit')
for z in [-43.6,33.6]:pit.box(0,z,52.4,.8,12.55,21.8,'Pit')
for x in [-25.9,25.9]:
    for z in [-31,-5,21]:pit.box(x,z,.6,1.5,13,21.6,'Armor')
# 52 x 76 platform, clear of the inner walls. Local origin is its upper surface.
lift=Part('GroupLift',(0,22,-5))
lift.box(0,-5,51.8,75.8,20.8,22,'HullDark','Panel')
for x in [-17,0,17]:
    # Three simple parking guides; no permanently parked aircraft.
    for z in [-25,15]:lift.paint(rect(x,z,11,.45),22.025,'Mark')
    lift.paint(rect(x,-5,.35,18),22.025,'Mark')
for x in [-25,25]:lift.paint(rect(x,-5,.7,74),22.03,'Hazard')
for z in [-41.8,31.8]:lift.paint(rect(0,z,49,.7),22.03,'Hazard')
for i,x in enumerate([-17,0,17],1):sock(f'VTOL_{i:02d}',(x,.06,0),'GroupLift')
sock('LiftLower',(0,14,-5))
# Deck rim and readable warning markings. No runway/catapult strips.
trim=Part('Deck_Markings')
for x in [-28.3,28.3]:
    trim.paint(rect(x,-5,1.2,80),22.04,'Hazard')
for z in [-45.3,35.3]:trim.paint(rect(0,z,56.6,1.2),22.04,'Hazard')
for x in [-53,53]:
    trim.paint(rect(x,-4,1.5,122),22.045,'Mark')
    trim.paint(rect(x*0.88,3,3.8,19),22.05,'Red')
for z in [87,94]:
    # Bold Dominion chevrons near the otherwise clear bow.
    trim.paint([(-20,z-4),(0,z+4),(0,z+8),(-20,z)],22.06,'Red')
    trim.paint([(0,z+4),(20,z-4),(20,z),(0,z+8)],22.06,'Red')
# Rear six symbolic cell lids in a recessed dark visual block.
frame=Part('Cell_Bank')
frame.bevel(0,-85,49,71,22,24,4,'HullDark','Dark')
for i,(x,z) in enumerate([(x,z) for z in [-108,-85,-62] for x in [-12,12]],1):
    lid=Part(f'Cell_{i:02d}',(x,24,z))
    lid.bevel(x,z,20,19,24,25.8,2.4,'Hull','Panel')
    lid.paint(rect(x,z-5,16,1.2),25.83,'Red')
    lid.paint(rect(x,z,1,12),25.83,'Dark')
    sock(f'CellVisual_{i:02d}',(x,25.9,z))
# Command island on starboard edge; stepped, asymmetric angular masses.
island=Part('Island',(44,22,46))
island.loft([(22,chamfer(44,46,25,48,5)),(27,chamfer(44,46,25,48,5)),(34,chamfer(44,49,19,35,4)),(35,chamfer(44,49,17,33,3))],['HullDark','Hull','Armor'],'Panel','HullDark')
island.bevel(44,51,17,26,35,40,3,'Hull','Armor')
# Panoramic tinted window band on front and sides, slightly inset from corners.
island.box(44,64.1,13,.4,36.4,38.4,'Glass')
for x in [35.4,52.6]:island.box(x,51,.4,18,36.4,38.4,'Glass')
for x in [38,44,50]:island.box(x,64.4,.45,.28,36.3,38.6,'Armor')
island.bevel(44,48,10,12,40,43,2,'Dark','Armor')
island.box(44,48,2.5,3,43,50,'HullDark')
island.box(44,48,15,2,47.5,49,'Armor')
island.box(44,48,2,10,47.5,49,'Armor')
island.box(44,48,1,1,50,51.4,'Light')
# Low port machinery block and hull edge galleries reinforce the large scale.
aux=Part('Auxiliary')
aux.bevel(-43,-9,23,27,22,28,4,'HullDark','Hull')
for z in [-17,-10,-3]:aux.box(-43,z,15,2.4,28,28.5,'Dark')
for x in [-47,47]:
    for z in ([-99,-52,0,79] if x<0 else [-99,-52,0]):
        aux.bevel(x,z,12,13,22,23.5,2,'HullDark','Armor')
# Independent fictional defense-module silhouettes; no weapon/collision behavior.
for i,(x,z) in enumerate([(-44,51),(44,-71),(-44,-71),(36,94)],1):
    p=Part(f'DefenseModule_{i:02d}',(x,22,z))
    p.bevel(x,z,22,24,22,25.5,4,'HullDark','Armor')
    p.bevel(x,z,16,17,25.5,31,3,'Hull','Dark')
    p.bevel(x,z+1,12,12,31,33,2,'HullDark','Armor')
    p.box(x,z+7,9,1,28,30.5,'Red')
    p.box(x,z-3,7,1.7,33,34,'Glass')
    sock(f'DefenseVisual_{i:02d}',(x,33,z))
# Side armor strakes, vents and a few large readable red panels.
side=Part('Hull_Detail')
for sign in [-1,1]:
    x=sign*60
    for z in [-58,-20,18,56]:
        side.box(x+sign*.25,z,.55,30,14,19,'HullDark')
        side.box(x+sign*.65,z,.35,23,16.3,17.4,'Armor')
    side.box(x+sign*.42,-75,.7,8,14,20,'Red')
    side.box(x+sign*.42,68,.7,8,14,20,'Red')
# Stern low hangar-like facade is decorative; only the deck lift well is open.
stern=Part('Stern_Detail')
for x in [-26,26]:
    stern.box(x,-126.15,21,.45,13,20,'HullDark')
    stern.box(x,-126.45,17,.4,16,17.2,'Armor')

if __name__=='__main__':
    dst=Path(__file__).resolve().parents[2]/'Assets/_Project/Editor/Carrier01/DC01Geometry.json'
    data={'palette':[{'name':k,'rgb':list(v)} for k,v in PALETTE.items()], 'assemblies':[a.data() for a in assemblies], 'sockets':sockets}
    # One line per assembly for useful source-control diffs.
    dst.parent.mkdir(parents=True,exist_ok=True)
    dst.write_text('{\n"palette":'+json.dumps(data['palette'],separators=(',',':'))+',\n"assemblies":[\n'+',\n'.join(json.dumps(a,separators=(',',':')) for a in data['assemblies'])+'\n],\n"sockets":'+json.dumps(sockets,separators=(',',':'))+'\n}\n',encoding='utf-8')
    print(dst, len(assemblies),'parts',sum(len(t)//3 for a in assemblies for t in a.slots.values()),'triangles')
