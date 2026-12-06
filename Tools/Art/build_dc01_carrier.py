#!/usr/bin/env python3
"""DC01 V2 stylized game mesh. Standard-library only, Unity local axes: +Z bow, +Y up.
Outputs deterministic native mesh source; no Blender or external asset dependency.
"""
import json, math
from pathlib import Path

PALETTE = {
    'Hull': (111,120,128), 'HullDark': (61,69,79), 'Waterline': (76,47,45),
    'Armor': (133,142,148), 'Deck': (81,89,99), 'Panel': (99,109,119),
    'Dark': (28,34,42), 'Pit': (38,45,53), 'Glass': (34,69,81),
    'Red': (177,64,51), 'Mark': (181,185,176), 'Hazard': (179,143,69),
    'Light': (119,192,185), 'DeckRaised': (72,81,91), 'DeckRecess': (49,58,68),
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

# Fine silhouette, deep lower hull, projecting shoulder belt and a stepped deck.
# Full 252 x 120 envelope; cut-back bow and transom distinguish the ends.
outline=[(-34,-126),(34,-126),(49,-116),(57,-96),(60,-65),(60,66),(54,89),(42,106),(17,126),(-17,126),(-42,106),(-54,89),(-60,66),(-60,-65),(-57,-96),(-49,-116)]
hull=Part('Hull')
hull.loft([(-8,scale(outline,.61,.90)),(-1,scale(outline,.70,.965)),(1.0,scale(outline,.74,.98)),(5.5,scale(outline,.85,.985)),(8.5,scale(outline,.96,.99)),(11.9,scale(outline,.96,.99))],['HullDark','Waterline','HullDark','Hull','DeckRaised'],'HullDark','HullDark')
# Same clipped seams on every ring; the lift's entire swept rectangle remains empty.
# A sloped shoulder rises to a thin projecting upper deck instead of a solid ten-unit wall.
def deck_section(poly,name):
    if name=='Deck_Bow':return clip(poly,1,34,True)
    if name=='Deck_Stern':return clip(poly,1,-44,False)
    return clip(clip(clip(poly,1,-44,True),1,34,False),0,-27 if name=='Deck_Port' else 27,name=='Deck_Starboard')
for name in ['Deck_Bow','Deck_Stern','Deck_Port','Deck_Starboard']:
    rings=[(y,deck_section(scale(outline,sx,sz),name)) for y,sx,sz in [(11.9,.96,.99),(14.4,1,1),(15.6,1,1),(18.1,.94,.985),(19.2,.94,.985),(20.3,1,1),(22,1,1)]]
    assert len({len(poly) for _,poly in rings})==1,(name,[len(poly) for _,poly in rings])
    Part(name).loft(rings,['Hull','Armor','HullDark','DeckRecess','Armor','HullDark'],'Deck','HullDark')
# Recessed floor, darker internal walls visible when the platform is lowered.
pit=Part('Lift_Well')
pit.box(0,-5,54,78,12.02,12.55,'Pit')
for x in [-26.6,26.6]:pit.box(x,-5,.8,78,12.55,21.8,'Pit')
for z in [-43.6,33.6]:pit.box(0,z,52.4,.8,12.55,21.8,'Pit')
for x in [-26.25,26.25]:
    for z in [-33,-17,-1,15,28]:
        pit.box(x,z,.35,2.1,13,21.6,'Armor')
    for z in [-26,10]:pit.box(x,z,.3,9,16,19.5,'HullDark')
# 52 x 76 platform, clear of the inner walls. Local origin is its upper surface.
lift=Part('GroupLift',(0,22,-5))
lift.box(0,-5,51.8,75.8,20.8,22,'HullDark','Panel')
for x in [-24.5,24.5]:lift.paint(rect(x,-5,1.1,72),22.028,'DeckRaised')
for z in [-39,29]:lift.paint(rect(0,z,46,2),22.028,'DeckRaised')
for x in [-17,0,17]:
    # Three simple parking guides; no permanently parked aircraft.
    for z in [-25,15]:lift.paint(rect(x,z,11,.45),22.025,'Mark')
    lift.paint(rect(x,-5,.35,18),22.025,'Mark')
for x in [-25,25]:lift.paint(rect(x,-5,.7,74),22.03,'Hazard')
for z in [-41.8,31.8]:lift.paint(rect(0,z,49,.7),22.03,'Hazard')
for i,x in enumerate([-17,0,17],1):sock(f'VTOL_{i:02d}',(x,.06,0),'GroupLift')
sock('LiftLower',(0,14,-5))
# Thick structural collar outside the clear lift rectangle, stepped end beams.
# The collar never enters the opening. The top-level rails define the visual hangar bay.
trim=Part('Deck_Markings')
for sign in [-1,1]:
    x=sign*30.4
    trim.loft([(22,chamfer(x,-5,6.6,85,1.5)),(23.4,chamfer(x,-5,6.6,85,1.5)),(24.2,chamfer(x,-5,4.6,83,1))],['HullDark','Armor'],'DeckRaised','HullDark')
    trim.paint(rect(x,-5,1,77),24.23,'Hazard')
    # Broad end posts rather than a thin outline around a pool.
    for z in [-42,32]:trim.bevel(x,z,6,9,24.2,26.8,1.4,'Hull','Armor')
for z in [-46.7,36.7]:
    trim.loft([(22,chamfer(0,z,54,5.2,1.0)),(23.4,chamfer(0,z,54,5.2,1.0)),(24.0,chamfer(0,z,51,3.8,.7))],['HullDark','Armor'],'DeckRaised','HullDark')
    trim.paint(rect(0,z,47,1),24.03,'Hazard')
# Wide raised foredeck armor and distinct recessed service lanes, no runway.
bow=Part('Bow_Armor')
bow.loft([(22,[(-25,40),(25,40),(34,57),(32,85),(16,116),(-16,116),(-32,85),(-34,57)]),(24,[(-24,43),(24,43),(31,58),(29,85),(15,113),(-15,113),(-29,85),(-31,58)]),(25,[(-22,45),(22,45),(28,59),(26,84),(14,110),(-14,110),(-26,84),(-28,59)])],['HullDark','Armor'],'DeckRaised','HullDark')
# Broad inset foredeck facets split the armor at the natural changes of section.
for sign in [-1,1]:
    # CCW irrespective of mirrored side.
    plate=[(sign*14,52),(sign*23,56),(sign*26,76),(sign*21,88),(sign*14,83)]
    if sign<0:plate.reverse()
    bow.paint(plate,25.035,'Panel')
# Distinct raised central spine, angular side facets.
bow.loft([(25,chamfer(0,74,25,48,8)),(27,chamfer(0,76,20,45,7))],['Hull'],'Panel','HullDark')
for z in [79,87]:
    bow.paint([(-8,z-3),(0,z+1),(0,z+4),(-8,z)],27.04,'Red')
    bow.paint([(0,z+1),(8,z-3),(8,z),(0,z+4)],27.04,'Red')
# Recessed walkways and stepped service galleries separate the large upper volumes.
for sign in [-1,1]:
    gallery=Part('Gallery_Port' if sign<0 else 'Gallery_Starboard')
    x=sign*49.7
    for z,l in [(-23,32),(13,30)]:
        gallery.loft([(22,chamfer(x,z,16, l,4)),(23.5,chamfer(x,z,16,l,4)),(24.4,chamfer(x,z,13,l-3,3))],['HullDark','Armor'],'DeckRaised','HullDark')
    gallery.paint(rect(sign*57,-4,1.0,65),22.035,'Mark')
    # Wide sloped structural bands, outboard of the walkways.
    for z in [-57,53]:gallery.paint(rect(sign*53,z,3.2,9),22.04,'Red')
# Rear six symbolic cell lids in a recessed dark visual block.
frame=Part('Cell_Bank')
frame.loft([(22,chamfer(0,-85,61,72,5)),(23,chamfer(0,-85,59,71,5)),(24,chamfer(0,-85,51,70,4))],['HullDark','Armor'],'Dark','HullDark')
for x in [-27.5,27.5]:
    frame.loft([(23,chamfer(x,-85,5,62,2)),(25,chamfer(x,-85,4,59,1.6))],['Hull'],'DeckRaised','HullDark')
    for z in [-111,-85,-60]:frame.paint(rect(x,z,2.6,3),25.03,'Red')
for z in [-96.5,-73.5]:frame.box(0,z,43,1.1,24,24.55,'HullDark','Armor')
for i,(x,z) in enumerate([(x,z) for z in [-108,-85,-62] for x in [-12,12]],1):
    lid=Part(f'Cell_{i:02d}',(x,24,z))
    lid.bevel(x,z,20,19,24,25.8,2.4,'Hull','Panel')
    lid.paint(rect(x,z-5,16,1.2),25.83,'Red')
    lid.paint(rect(x,z+5,12,2.0),25.83,'HullDark')
    lid.paint(rect(x,z,1,12),25.83,'Dark')
    sock(f'CellVisual_{i:02d}',(x,25.9,z))
# Broad lower block, offset bridge and separate mast tower: silhouette at game distance.
island=Part('Island',(44,22,46))
island.loft([(22,chamfer(44,47,25,47,5)),(27,chamfer(44,47,25,47,5)),(32,chamfer(45,48,21,42,5)),(33,chamfer(45,48,20,40,4))],['HullDark','Hull','Armor'],'DeckRaised','HullDark')
# Lower outboard service volume and recessed glass band, layered command deck.
island.bevel(46,45,17,34,33,38,3,'Hull','Panel')
island.bevel(44,57,23,22,38,43,4,'HullDark','Armor')
island.box(44,68.12,15,.35,39.0,41.6,'Glass')
for x in [32.35,55.65]:island.box(x,57,.35,13,39,41.6,'Glass')
for x in [39,44,49]:island.box(x,68.35,.55,.3,38.9,41.7,'Armor')
# Aft technical tower, broad horizontal cap and asymmetric mast mass.
island.loft([(38,chamfer(46,37,14,15,3)),(45,chamfer(46,38,12,12,2)),(46,chamfer(46,38,10,10,2))],['Hull','Armor'],'DeckRaised','HullDark')
island.bevel(46,38,12,12,46,49,2,'Dark','Armor')
island.box(46,38,3.2,3.2,49,57,'HullDark')
island.box(46,38,18,2.8,53,55,'Armor')
island.box(46,38,3,13,53,55,'Armor')
island.box(46,38,1.6,1.6,57,58.4,'Light')
# Visible side panels set a human-readable smaller scale without micro greebles.
for z in [35,45,55]:island.box(56.7,z,.35,5,27.2,29.3,'Dark')
# Low port machinery block nested in its raised deck gallery.
aux=Part('Auxiliary')
aux.loft([(24.4,chamfer(-45,-8,19,30,4)),(28,chamfer(-45,-8,18,28,4)),(30,chamfer(-45,-8,15,23,3))],['HullDark','Hull'],'DeckRaised','HullDark')
for z in [-15,-8,-1]:aux.box(-45,z,12,2.3,30,30.55,'Dark')
# Independent fictional defense-module silhouettes; no weapon/collision behavior.
for i,(x,z) in enumerate([(-44,51),(44,-71),(-44,-71),(36,94)],1):
    p=Part(f'DefenseModule_{i:02d}',(x,22,z))
    p.loft([(20.3,chamfer(x,z,20,22,5)),(22,chamfer(x,z,25,26,5)),(24,chamfer(x,z,25,26,5)),(25.5,chamfer(x,z,22,23,4))],['HullDark','Hull','Armor'],'DeckRaised','HullDark')
    # Lower, elongated armored placeholders: deliberately not final defense art.
    p.loft([(25.5,chamfer(x,z,16,19,3)),(29,chamfer(x,z,16,19,3)),(32,chamfer(x,z+1,13,16,3))],['HullDark','Hull'],'DeckRecess','HullDark')
    for dx in [-4.3,4.3]:
        p.bevel(x+dx,z+1,5.4,12,32,33.4,1.4,'Hull','Armor')
    p.box(x,z+1,1.5,10,32,33.05,'Dark')
    p.box(x,z+8.9,9,.5,27.7,29,'Red')
    p.box(x,z-3,3,1.7,33.05,34,'Glass')
    sock(f'DefenseVisual_{i:02d}',(x,33,z))
# Sculpted outboard galleries and inset broad structural ribbing. Main envelope retained.
side=Part('Hull_Detail')
for sign in [-1,1]:
    for z,l in [(-42,30),(-6,30),(30,30)]:
        x=sign*57.5
        side.loft([(8.5,chamfer(x,z,2.8,l-5,1.2)),(11.5,chamfer(x,z,4.8,l,1.8)),(13.7,chamfer(x,z,4.5,l-2,1.7))],['HullDark','Hull'],'Armor','HullDark')
        # Inset horizontal band on actual side surface, under upper deck lip.
        side.box(sign*56.4,z,.3,l-9,16.3,17.4,'HullDark')
    # Alternating armor columns bridge the upper shoulder recess.
    for z in [-59,-24,12,48]:
        x=sign*57.0
        side.loft([(14.9,chamfer(x,z,5.8,8,2)),(18.9,chamfer(x,z,4.0,6,1.4)),(20.3,chamfer(x,z,5.6,8,2))],['Hull','Armor'],'HullDark','HullDark')
# Distinct transom: two structural housings and recessed-looking exhaust/utility slots.
stern=Part('Stern_Detail')
for x in [-20,20]:
    stern.loft([(5.5,chamfer(x,-119,22,12,3)),(10,chamfer(x,-121,24,10,3)),(15.6,chamfer(x,-121,24,10,3)),(18.2,chamfer(x,-119,20,10,3))],['HullDark','Hull','Armor'],'DeckRaised','HullDark')
    stern.box(x,-126.16,16,.4,10.9,14.4,'Dark')
    stern.box(x,-126.4,12,.3,12.15,13,'Armor')
if __name__=='__main__':
    dst=Path(__file__).resolve().parents[2]/'Assets/_Project/Editor/Carrier01/DC01Geometry.json'
    data={'palette':[{'name':k,'rgb':list(v)} for k,v in PALETTE.items()], 'assemblies':[a.data() for a in assemblies], 'sockets':sockets}
    # One line per assembly for useful source-control diffs.
    dst.parent.mkdir(parents=True,exist_ok=True)
    dst.write_text('{\n"palette":'+json.dumps(data['palette'],separators=(',',':'))+',\n"assemblies":[\n'+',\n'.join(json.dumps(a,separators=(',',':')) for a in data['assemblies'])+'\n],\n"sockets":'+json.dumps(sockets,separators=(',',':'))+'\n}\n',encoding='utf-8')
    print(dst, len(assemblies),'parts',sum(len(t)//3 for a in assemblies for t in a.slots.values()),'triangles')
