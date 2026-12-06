#!/usr/bin/env python3
"""DC01 V4 + DC02d + DC04b + DC05 + DC06 + DC07 + DC08 + DC09 + DC10 stylized game mesh. Standard-library only, Unity local axes: +Z bow, +Y up.
Outputs deterministic native mesh source; no Blender or external asset dependency.
"""
import json, math
from pathlib import Path

PALETTE = {
    'Hull': (103,115,126), 'HullDark': (48,60,74), 'Waterline': (76,47,45),
    'Armor': (145,155,160), 'Deck': (64,73,85), 'Panel': (101,113,125),
    'Dark': (25,33,43), 'Pit': (32,40,49), 'Glass': (32,81,96),
    'Red': (177,64,51), 'Mark': (181,185,176), 'Hazard': (179,143,69),
    'Light': (119,192,185), 'DeckRaised': (80,94,108), 'DeckRecess': (43,54,67),
    'Equipment': (119,129,130), 'Grille': (47,59,68), 'Trim': (172,176,168),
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

# Mid-scale visual equipment: long ribbed surfaces, beams, and panel strips.
# Each pattern is confined to its host assembly; no extra scene behaviours.
def grille(p,x,z,w,l,y,n,axis='z'):
    p.box(x,z,w,l,y,y+.40,'HullDark','Dark')
    p.box(x-w/2+.24,z,.48,l,y+.4,y+.72,'Equipment')
    p.box(x+w/2-.24,z,.48,l,y+.4,y+.72,'Equipment')
    p.box(x,z-l/2+.24,w,.48,y+.4,y+.72,'Equipment')
    p.box(x,z+l/2-.24,w,.48,y+.4,y+.72,'Equipment')
    for i in range(n):
        u=(i+.5)/n-.5
        if axis=='z':p.box(x,z+u*(l-1),w-1,.44,y+.4,y+.85,'Grille','Panel')
        else:p.box(x+u*(w-1),z,.44,l-1,y+.4,y+.85,'Grille','Panel')

def rail(p,x,z,length,y,axis='z'):
    # Chunky stylized maintenance guard, deliberately not hairline geometry.
    for k in range(max(2,math.ceil(length/5)+1)):
        n=max(2,math.ceil(length/5)+1); u=(k/(n-1)-.5)*length
        p.box(x+(u if axis=='x' else 0),z+(u if axis=='z' else 0),.55,.55,y,y+1.6,'Equipment')
    p.box(x,z,length+.55 if axis=='x' else .42,.42 if axis=='x' else length+.55,y+1.2,y+1.58,'Trim')

def panel_bank(p,x,z,w,l,y,columns,rows):
    # Grouped removable floor plates, with a dark seam between each plate.
    p.paint(rect(x,z,w,l),y,'DeckRecess')
    for i in range(columns):
        for j in range(rows):
            cx=x+(i+.5-columns/2)*w/columns; cz=z+(j+.5-rows/2)*l/rows
            p.paint(rect(cx,cz,w/columns-.38,l/rows-.38),y+.025,'DeckRaised')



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
# DC07: decorative lift wall panels and three marked parking bays.
# Retain the original swept volume, platform surface and socket positions.
pit=Part('Lift_Well')
pit.box(0,-5,54,78,12.02,12.55,'Pit')
for x in [-26.6,26.6]:pit.box(x,-5,.8,78,12.55,21.8,'Pit')
for z in [-43.6,33.6]:pit.box(0,z,52.4,.8,12.55,21.8,'Pit')
for sign in [-1,1]:
    # Broad structural divisions and two rows of contrasting wall cladding.
    for z in [-33,-17,-1,15,28]:
        pit.box(sign*26.25,z,.35,2.1,13,21.6,'Armor')
    for z in [-25,-9,7,21.5]:
        pit.box(sign*26.19,z,.20,11.5,14.4,18.3,'HullDark','Panel')
        pit.box(sign*26.12,z,.10,8.0,18.65,19.6,'Equipment')
        pit.box(sign*26.10,z,.10,4.0,20.0,20.6,'Light')
    # Color band integrated into the wall, clear of the platform at all heights.
    pit.box(sign*26.16,-5,.12,72,13.2,13.85,'Red')
for sign in [-1,1]:
    z=-5+sign*38.18
    for x in [-18,0,18]:
        pit.box(x,z,12,.18,14.8,18.8,'HullDark','Panel')
        pit.box(x,z-sign*.06,7,.10,19.5,20.2,'Light')
# Platform: same slab and surface level, six parking centers.
lift=Part('GroupLift',(0,22,-5))
lift.box(0,-5,51.8,75.8,20.8,22,'HullDark','Panel')
# Six graphic parking bays, in two rows of three; static flat markings.
for row,z in enumerate([-23,13]):
    for col,x in enumerate([-17,0,17]):
        lift.paint(chamfer(x,z,14.4,23,1.5),22.008,'DeckRaised')
        for dz in [-10,10]:
            for dx in [-5.7,5.7]:
                lift.paint(rect(x+dx*.75,z+dz,3.8,.55),22.022,'Mark')
                lift.paint(rect(x+dx,z+dz-math.copysign(1.7,dz),.55,3.4),22.025,'Mark')
        lift.paint(rect(x,z,.38,12),22.022,'Mark')
        # Distinguish the two rows with one/two broad dashes near the bay edge.
        for j in range(row+1):
            lift.paint(rect(x+(j-row/2)*1.5,z-13,.65,2.1),22.025,'Mark')
for x in [-8.5,8.5]:lift.paint(rect(x,-5,.65,63),22.018,'DeckRecess')
lift.paint(rect(0,-5,46,.65),22.018,'DeckRecess')
# Graphic perimeter edging: deliberately flat so the original travel is retained.
for x in [-24.2,24.2]:
    lift.paint(rect(x,-5,1.35,72),22.016,'DeckRecess')
    for z in [-35,-23,-11,1,13,25]:
        lift.paint(rect(x,z,1.0,6),22.026,'Hazard')
for z in [-39,29]:lift.paint(rect(0,z,46,1.7),22.018,'DeckRecess')
for x in [-25,25]:lift.paint(rect(x,-5,.7,74),22.03,'Hazard')
for z in [-41.8,31.8]:lift.paint(rect(0,z,49,.7),22.03,'Hazard')
for i,(x,z) in enumerate([(x,z) for z in [-18,18] for x in [-17,0,17]],1):
    sock(f'VTOL_{i:02d}',(x,.06,z),'GroupLift')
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
# DC05: faceted foredeck architecture. Decorative exterior only.
bow=Part('Bow_Armor')
# One tapered structural footprint; leave the deck and adjacent props untouched.
bow.loft([(22,[(-22,42),(22,42),(28,55),(26,84),(13,115),(-13,115),(-26,84),(-28,55)]),
          (23.8,[(-22,42),(22,42),(28,55),(26,84),(13,115),(-13,115),(-26,84),(-28,55)]),
          (25.1,[(-20,44),(20,44),(26,56),(24,83),(12,112),(-12,112),(-24,83),(-26,56)])],
         ['HullDark','Armor'],'DeckRecess','HullDark')
# Continuous central architectural spine, rising toward its broad aft shoulder.
# Successive facets sweep forward; a shadow band separates the upper armor.
bow.loft([(25.1,[(-11,46),(11,46),(15,57),(13,83),(5.5,109),(-5.5,109),(-13,83),(-15,57)]),
          (29.0,[(-11,46),(11,46),(15,57),(13,83),(5.5,109),(-5.5,109),(-13,83),(-15,57)]),
          (30.4,[(-10,48),(10,48),(13.5,58),(11.8,82),(5,106),(-5,106),(-11.8,82),(-13.5,58)]),
          (34.8,[(-8,51),(8,51),(11,60),(9,81),(3.8,102),(-3.8,102),(-9,81),(-11,60)])],
         ['Hull','HullDark','Armor'],'DeckRaised','HullDark')
# Top ridge: three large coherent surface panels, rather than a full-length grille.
bow.loft([(34.8,[(-5,54),(5,54),(7.2,62),(6,79),(2.6,98),(-2.6,98),(-6,79),(-7.2,62)]),
          (36.2,[(-4.4,56),(4.4,56),(6.1,63),(5,79),(2.1,95),(-2.1,95),(-5,79),(-6.1,63)])],
         ['HullDark'],'Panel','HullDark')
# A broad graphic identity along the crown; simple at the normal camera scale.
bow.paint([(-3.0,65),(3.0,65),(2.0,84),(0,91),(-2.0,84)],36.23,'DeckRecess')
for z,w in [(60,7.0),(63,7.5),(87,4.0)]:
    bow.paint(rect(0,z,w,.7),36.235,'Mark')
bow.paint([(-1.7,70),(1.7,70),(1.25,79),(0,83),(-1.25,79)],36.26,'Red')
# Two lower swept shoulders share the central volume's architectural language.
# Their facets are solid exterior styling, with short dark service panels only.
for sign in [-1,1]:
    def mirror(q):
        q=[(sign*x,z) for x,z in q]
        return q if sign>0 else list(reversed(q))
    lower=mirror([(16,52),(22,55),(24,63),(22,81),(12,99),(14.6,77)])
    upper=mirror([(17,55),(21,58),(22.5,64),(20.5,79),(13,93),(16.0,77)])
    bow.loft([(25.1,lower),(28.0,lower),(30.0,upper)],['HullDark','Hull'],'Panel','HullDark')
    # Compact contrasting inset shapes on the shoulder caps.
    bow.paint(mirror([(18,60),(21,62),(21,66),(18,73),(17.3,70)]),30.03,'DeckRecess')
    bow.paint(mirror([(17.9,75),(20,74),(19.7,78),(16.3,84),(15.6,82)]),30.035,'Red')
# Retain the existing small deck-level graphic and walkway details.
for z in [119,122]:
    bow.paint([(-6,z-1.6),(0,z+.3),(0,z+1.5),(-6,z-.4)],22.035,'Red')
    bow.paint([(0,z+.3),(6,z-1.6),(6,z-.4),(0,z+1.5)],22.035,'Red')
for sign in [-1,1]:
    for z,x in [(63,37),(77,35),(91,25)]:
        if sign>0 and z>=77:continue
        panel_bank(bow,sign*x,z,4.4,8,22.052,1,3)
# DC08: integrated decorative machinery and crew-service shoulders.
# The port foundation carries Auxiliary; starboard carries a walk-through visual gallery.
for sign in [-1,1]:
    gallery=Part('Gallery_Port' if sign<0 else 'Gallery_Starboard')
    aft=-39; fore=28 if sign<0 else 20
    def shoulder(inboard,outboard,aft,fore,cut):
        q=[(inboard+cut,aft),(outboard-2,aft),(outboard,aft+5),
           (outboard,fore-4),(outboard-3,fore),(inboard+cut,fore),
           (inboard,fore-cut),(inboard,aft+cut)]
        q=[(sign*u,z) for u,z in q]
        return q if sign>0 else list(reversed(q))
    gallery.loft([(22,shoulder(40,57.5,aft,fore,5)),
                  (22.65,shoulder(40,57.5,aft,fore,5)),
                  (24.4,shoulder(42,56.2,aft+1,fore-1,4))],
                  ['HullDark','Hull'],'DeckRaised','HullDark')
    # One clear walkway instead of isolated square deck panels and cable boxes.
    gallery.paint(rect(sign*44.5,(aft+fore)/2,3.6,fore-aft-13),24.425,'DeckRecess')
    gallery.paint(rect(sign*42.95,(aft+fore)/2,.38,fore-aft-16),24.45,'Mark')
    for z in [-28,-17,-6,5]:
        gallery.paint(rect(sign*44.5,z,2.5,.48),24.45,'Hazard')
    if sign>0:
        # Crew shelter and service lockers form one low asymmetric gallery.
        gallery.loft([(24.4,chamfer(51.5,-17,8.6,26,1.7)),
                      (30.4,chamfer(51.5,-17,8.6,26,1.7)),
                      (31.7,chamfer(51.5,-17,7.2,24,1.2))],['Hull','Armor'],'Panel','HullDark')
        gallery.box(47.12,-17,.25,19,27.1,29.7,'Glass')
        for z in [-23,-17,-11]:gallery.box(46.95,z,.24,.46,27.1,29.7,'HullDark')
        gallery.paint(rect(51.5,-17,2.2,16),31.73,'DeckRecess')
        gallery.paint(rect(51.5,-26,4.6,1),31.73,'Red')
        gallery.loft([(24.4,chamfer(51.2,6,8.3,12,1.2)),
                      (28.2,chamfer(51.2,6,8.3,12,1.2)),
                      (29.2,chamfer(51.2,6,7.1,10.8,.8))],['HullDark','Armor'],'DeckRaised','HullDark')
        for z in [2,6,10]:gallery.box(46.96,z,.20,2.9,25.0,27.8,'Panel')
        gallery.paint(rect(51.2,6,4.5,5.5),29.23,'Dark')
        # Painted continuation toward the island; no walkable gameplay surface.
        gallery.paint(rect(48,21.9,8,2.9),22.055,'DeckRecess')
        for gx in [44.3,51.7]:gallery.paint(rect(gx,21.9,.35,2.9),22.08,'Mark')
    # Keep narrow deck-edge accents and guards from the accepted layout.
    gallery.paint(rect(sign*58.0,-4,1.0,65),22.035,'Mark')
    for z in [-25,3,17]:rail(gallery,sign*58.6,z,10,22.03)
    for z in [-57,53]:gallery.paint(rect(sign*53,z,3.2,9),22.04,'Red')
# DC04b: a single faceted fictional aft-deck architectural prop.
# Closed decorative panels only; no modeled internals or runtime behavior.
frame=Part('Cell_Bank')
# A thin deck skirt, shadow band and sloped armor shoulders give the
# structure a readable side silhouette rather than six isolated coasters.
frame.loft([(22,chamfer(0,-85,35,54,4)),(22.65,chamfer(0,-85,35,54,4)),
            (23.05,chamfer(0,-85,34,53,3.8))],['HullDark','Armor'],'HullDark','HullDark')
frame.loft([(23.05,chamfer(0,-85,32,51,3.0)),(24.05,chamfer(0,-85,32,51,3.0)),
            (25.65,chamfer(0,-85,30,50,2.4))],['DeckRecess','Hull'],'DeckRaised','HullDark')
# One central architectural rib and paired edge strips unify the roof.
frame.loft([(25.65,chamfer(0,-85,2.8,47,0.65)),(26.55,chamfer(0,-85,2.2,45.6,.5))],
           ['HullDark'],'Equipment','HullDark')
for sign in [-1,1]:
    frame.paint(rect(sign*14.45,-85,.55,43),25.68,'Trim')
    for z in [-99,-85,-71]:
        frame.box(sign*16.65,z,.85,5.5,23.05,23.55,'HullDark','Equipment')
    # Broad end accents belong to the housing, not every individual panel.
    frame.paint(rect(sign*7,-109.25,8.0,.75),25.68,'Red')
    frame.paint(rect(sign*7,-60.75,8.0,.75),25.68,'Red')
for i,(x,z) in enumerate([(x,z) for z in [-102,-85,-68] for x in [-8,8]],1):
    # Rectangular dark graphic surround with a distinct closed armored panel.
    frame.paint(chamfer(x,z,12.0,13.2,.65),25.68,'DeckRecess')
    lid=Part(f'Cell_{i:02d}',(x,25.72,z))
    lid.loft([(25.72,chamfer(x,z,10.8,11.8,.7)),(26.10,chamfer(x,z,10.8,11.8,.7)),
              (26.75,chamfer(x,z,9.7,10.7,.55))],['HullDark','Armor'],'Panel','HullDark')
    # A single broad colored surface and dark transverse seam, readable at distance.
    lid.paint(chamfer(x,z,8.2,8.8,.45),26.78,'DeckRaised')
    lid.paint(rect(x,z,8.2,.72),26.81,'Dark')
    for dx in [-2.7,2.7]:
        lid.paint(rect(x+dx,z+3.1,.65,1.2),26.81,'Mark')
    sock(f'CellVisual_{i:02d}',(x,26.75,z))
# DC06: stepped architectural command island. One static exterior art mesh.
# Preserve the original footprint envelope and origin; no scene or runtime edits.
island=Part('Island',(44,22,46))
island.loft([(22,chamfer(44,47,25,47,4)),(24.2,chamfer(44,47,25,47,4)),
             (26.5,chamfer(44,47,23,44,3.4)),(30,chamfer(44.5,47,21,42,3))],
            ['HullDark','Armor','Hull'],'DeckRecess','HullDark')
# Tall continuous command mass, with a swept rear shoulder and dark setback.
island.loft([(30,chamfer(44.5,50,21,35,3)),(33,chamfer(44.5,50,21,35,3)),
             (39,chamfer(45,53,18,29,3)),(40.2,chamfer(45,54,18,28,2.5))],
            ['HullDark','Hull','Armor'],'DeckRaised','HullDark')
# Broad wraparound dark glazing, framed by an angular overhanging canopy.
bridge=chamfer(44.5,57,23,25,4)
island.loft([(40.2,chamfer(44.5,56,18,22,3)),(41.8,bridge),
             (47.4,bridge),(48.5,chamfer(44.5,57,24,26,4)),
             (50.2,chamfer(44.5,57,21,23,3.2))],
            ['HullDark','Glass','HullDark','Armor'],'DeckRaised','HullDark')
# Thick window divisions remain legible at the normal flight camera scale.
for x in [33,56]:
    for z in [51,57,63]:island.box(x,z,.44,.74,41.8,47.4,'HullDark')
for z in [44.5,69.5]:
    for x in [40,44.5,49]:island.box(x,z,.74,.44,41.8,47.4,'HullDark')
# Single integrated aft service volume, replacing the twin chimneys.
island.loft([(30,chamfer(44.5,34.8,19,16,2.6)),(36,chamfer(44.5,34.8,19,16,2.6)),
             (42,chamfer(46,37,15,14,2.3)),(43.4,chamfer(46,37,13,12,1.8))],
            ['Hull','HullDark','Armor'],'Panel','HullDark')
grille(island,46,34.8,9,5.7,43.45,4)
island.paint(rect(46,39,9,1),43.43,'Red')
# An offset upper tower and a broad dark-faced decorative crest.
island.loft([(50.2,chamfer(47,54.5,10,12,2)),(56,chamfer(47,54,9,10,1.6)),
             (59,chamfer(47.8,53,6.5,7.4,1.1))],['Hull','Armor'],'DeckRaised','HullDark')
island.loft([(59,chamfer(47.8,53,5,5,1)),(63,chamfer(47.8,53,4,4,0.8))],
            ['HullDark'],'Panel','HullDark')
island.loft([(60.8,chamfer(47.8,53.2,14,4.2,.9)),(64.4,chamfer(47.8,53.2,13,3.6,.7)),
             (65.5,chamfer(47.8,53.2,11,3,0.6))],['DeckRecess','Armor'],'Equipment','HullDark')
for x in [43.3,47.8,52.3]:island.box(x,55.1,.55,.22,61.35,63.7,'Trim')
island.box(47.8,53.2,1,1,65.5,66.4,'Light')
# Large readable fascia details, not a field of tiny pipes.
for z in [33,42,52,61]:
    island.box(55.45,z,.45,3.2,26.3,28.2,'HullDark','Panel')
    island.box(55.71,z,.18,2.3,26.8,27.6,'Dark')
for z in [34,43,52,61]:
    island.box(32.9,z,.55,2.7,26.2,27.6,'HullDark','Panel')
# Faction graphic accents on the upper roof and aft deck.
island.paint(rect(38,57,1.15,10.5),50.23,'Red')
island.paint(rect(44.5,66,8,.75),50.23,'Mark')
# DC08: port decorative ventilation and maintenance plant, on Gallery_Port.
aux=Part('Auxiliary')
# A long sloped plant enclosure leaves the inboard service lane clear.
aux.loft([(24.4,chamfer(-51,-8,9.3,37,1.7)),
          (30.8,chamfer(-51,-8,9.3,37,1.7)),
          (32.3,chamfer(-51,-8,7.8,34,1.2))],['Hull','Armor'],'DeckRaised','HullDark')
# Two separated broad cooling accents rather than a single giant grille.
for z in [-18,3]:
    grille(aux,-51,z,5.8,10,32.33,4)
aux.paint(rect(-51,-7.5,5.8,3.6),32.33,'Dark')
aux.paint(rect(-51,-7.5,4.4,1.1),32.36,'Red')
# Inboard access doors and colored status bands.
for z in [-18,-8,2]:
    aux.box(-46.28,z,.18,4.4,25.2,29.6,'HullDark')
    aux.box(-46.14,z,.14,3.3,26.0,28.7,'Panel')
    aux.box(-46.02,z,.12,.65,27.5,28.2,'Light')
# Short lower end enclosures with different roof treatments.
for z in [-31,19]:
    aux.loft([(24.4,chamfer(-51,z,8.5,7.7,1.2)),
              (27.5,chamfer(-51,z,8.5,7.7,1.2)),
              (28.5,chamfer(-51,z,7.0,6.3,.8))],['HullDark','Armor'],'Panel','HullDark')
    aux.paint(rect(-51,z,4.8,3.2),28.53,'DeckRecess')
# DC02d: compact fictional deck props. Fixed foundation follows the hull;
# only the upper visual assembly is yawed. One square launcher pod with 4 cells.
def disc(x,z,r,n=16):
    return [(x+r*math.cos(2*math.pi*i/n),z+r*math.sin(2*math.pi*i/n)) for i in range(n)]

def visual_inset(p,x,z):
    # Shallow, solid-bottomed decorative panel; no modeled internals.
    outer=rect(x,z,2.50,2.05)
    inner=rect(x,z,2.04,1.59)
    for i in range(4):
        j=(i+1)%4
        a,b=outer[i],outer[j]; c,d=inner[j],inner[i]
        p.quad((a[0],6.25,a[1]),(d[0],5.92,d[1]),
               (c[0],5.92,c[1]),(b[0],6.25,b[1]),'Armor')
    p.cap(inner,5.92,'Dark')


def pod_roof(p):
    # Build the visible skin around the four decorative insets instead of
    # placing solid capped shapes over an already capped roof.
    rings=[(2.75,chamfer(0,-.3,8.6,8.4,.85)),
           (5.0,chamfer(0,-.3,8.6,8.4,.85)),
           (6.25,chamfer(0,.45,7.6,7.2,.68))]
    for (y0,r0),(y1,r1),ink in zip(rings,rings[1:],['HullDark','Hull']):
        for i in range(8):
            j=(i+1)%8
            a,b=r0[i],r0[j]; c,d=r1[j],r1[i]
            p.quad((a[0],y0,a[1]),(d[0],y1,d[1]),
                   (c[0],y1,c[1]),(b[0],y0,b[1]),ink)
    p.cap(rings[0][1],rings[0][0],'HullDark',False)
    outer=rings[-1][1]
    # Match the outer octagon to a rectangular panel with coincident corner
    # vertices. Degenerate corner triangles are skipped by Part.tri.
    inner=chamfer(0,-.10,6.4,4.7,0)
    for i in range(8):
        j=(i+1)%8
        a,b=outer[i],outer[j]; c,d=inner[j],inner[i]
        p.quad((a[0],6.25,a[1]),(d[0],6.25,d[1]),
               (c[0],6.25,c[1]),(b[0],6.25,b[1]),'DeckRaised')
    xs=[-3.2,-2.85,-.35,.35,2.85,3.2]
    zs=[-2.45,-2.20,-.15,.15,2.20,2.25]
    for i,(x0,x1) in enumerate(zip(xs,xs[1:])):
        for j,(z0,z1) in enumerate(zip(zs,zs[1:])):
            if i in (1,3) and j in (1,3):
                visual_inset(p,(x0+x1)/2,(z0+z1)/2)
            else:
                p.cap(rect((x0+x1)/2,(z0+z1)/2,x1-x0,z1-z0),6.25,'DeckRaised')

def launcher_shell(p):
    # Turntable / lower body
    p.loft([(1.35,disc(0,0,5.2)),(2.0,disc(0,0,5.2)),(2.75,disc(0,0,4.7))],['Dark','Hull'],'Panel','HullDark')
    # Main square pod with a slightly directional roof.
    pod_roof(p)
    # Front cheek / chin to give the pod a readable forward face.
    p.loft([(3.2,chamfer(0,-3.45,6.5,1.85,.42)),(5.9,chamfer(0,-3.55,6.0,1.55,.35))],['HullDark'],'Panel','HullDark')
    # Small rear equipment blister for asymmetry.
    p.loft([(5.0,chamfer(0,3.3,3.6,1.9,.35)),(6.4,chamfer(0,3.35,3.2,1.6,.28))],['Armor'],'Panel','HullDark')
    # Offset sensor package on the port-rear quarter.
    p.box(-4.25,1.15,1.4,1.55,4.25,7.0,'HullDark','Armor')
    p.loft([(7.0,chamfer(-4.25,1.15,2.45,2.2,.35)),(8.85,chamfer(-4.25,1.15,2.45,2.2,.35)),(9.25,chamfer(-4.25,1.15,2.05,1.8,.28))],['Hull','Armor'],'Panel','HullDark')
    p.box(-4.25,2.15,1.75,.22,7.45,8.4,'Glass')
    p.box(-4.25,1.15,.42,.62,9.25,9.65,'Light')
    # Dominion accents.
    p.paint(rect(0,-2.85,5.0,.48),6.33,'Red')
    p.paint(rect(3.05,1.9,.44,1.4),6.33,'Red')
    p.paint(rect(-3.05,1.9,.44,1.4),6.33,'Red')

for i,(x,z) in enumerate([(-44,51),(44,-71),(-44,-71),(38.5,94.5)],1):
    p=Part(f'DefenseModule_{i:02d}')
    # Deck-aligned mounting plate.
    p.loft([(-.18,chamfer(0,0,12.6,13.7,1.8)),(.7,chamfer(0,0,12.6,13.7,1.8)),(1.35,chamfer(0,0,11.4,12.5,1.3))],['HullDark','Hull'],'DeckRecess','HullDark')
    for dx in [-4.5,4.5]:p.paint(rect(dx,-4.95,1.1,1.15),1.38,'Red')
    upper_start=len(p.v)
    launcher_shell(p)
    yaw=math.radians(-35 if i==4 else (15 if x>0 else -15));co,si=math.cos(yaw),math.sin(yaw)
    p.v[upper_start:]=[(round(v[0]*co+v[2]*si,5),v[1],round(-v[0]*si+v[2]*co,5)) for v in p.v[upper_start:]]
    p.pivot=(x,22,z)
    sock(f'DefenseVisual_{i:02d}',(x,33,z))
# DC09: continuous outboard cladding and grouped visual service panels.
# Retain the authored hull outline and all flight-deck sections.
side=Part('Hull_Detail')
for sign in [-1,1]:
    # Broad, low-relief longitudinal fairings replace the detached blocks.
    for z,l in [(-42,30),(-6,35),(32,30)]:
        side.loft([(8.5,chamfer(sign*57.0,z,2.4,l-5,1.0)),
                   (11.4,chamfer(sign*57.5,z,4.0,l,1.5)),
                   (13.7,chamfer(sign*57.4,z,4.8,l-2,1.8))],
                  ['HullDark','Hull'],'Armor','HullDark')
    # Shoulder recess cladding: long dark panels broken by sloped ribs.
    for z,l in [(-43,25),(-9,33),(28,31)]:
        side.loft([(16.8,chamfer(sign*57.0,z,3.8,l,1.3)),
                   (18.2,chamfer(sign*57.6,z,4.2,l,1.3)),
                   (19.1,chamfer(sign*57.6,z,4.2,l,1.3)),
                   (19.8,chamfer(sign*57.0,z,3.6,l-1,1.2))],
                  ['HullDark','DeckRecess','Hull'],'Hull','HullDark')
        # Broad contrasting decorative insets on the visible outer face.
        side.box(sign*59.75,z,.12,l-7,18.3,19.05,'Dark')
        side.box(sign*59.84,z,.06,l-9,18.55,18.78,'Equipment')
    for z in [-60,-27,10,49]:
        side.loft([(14.9,chamfer(sign*57.1,z,5.6,7.2,1.6)),
                   (18.2,chamfer(sign*57.6,z,4.6,6.0,1.4)),
                   (20.3,chamfer(sign*57.0,z,4.8,7.2,1.5))],
                  ['Hull','Armor'],'HullDark','HullDark')
    # Retain low deck-edge equipment; group color accents with each bay.
    for z in [-51,-7,34]:
        side.box(sign*58.0,z,1.8,9.5,22,22.85,'HullDark','Panel')
        side.box(sign*58.0,z-3.2,1.2,1.1,22.85,23.18,'Red')
# Additional collar machinery in the existing deck-markings assembly, wholly
# outboard of the 54 x 78 well. Door-like panels and hazard dashes set scale.
for sign in [-1,1]:
    for z in [-32,-13,6,25]:
        x=sign*31.9
        trim.box(x,z,2.6,4.5,23.4,25.0,'HullDark','Panel')
        trim.box(x,z,1.8,2.6,25.0,25.4,'Equipment')
        trim.box(x,z-1.8,1.8,.48,25.02,25.42,'Light')
    for z in [-24,-5,14]:
        # Walkway strip at the outside of the long beam.
        trim.paint(rect(sign*35.2,z,1.5,10),22.049,'DeckRecess')
        for dz in [-3,0,3]:trim.paint(rect(sign*35.2,z+dz,1.1,.65),22.071,'Hazard')
for z in [-46.7,36.7]:
    for x in [-18,-9,9,18]:trim.box(x,z,3.8,2.4,24.0,24.7,'HullDark','Equipment')
# DC10: original bow accents retained, aft markings use a common graphic language.
for sign in [-1,1]:
    # Swept paired stripes on the empty stern shoulders.
    for dx in [0,4.4]:
        q=[(sign*(25+dx),-117),(sign*(27+dx),-117),
           (sign*(36+dx),-103),(sign*(34+dx),-103)]
        if sign<0:q.reverse()
        trim.paint(q,22.06,'Red')
    q=[(sign*23,104),(sign*26,106),(sign*20,112),(sign*17,114)]
    if sign<0:q.reverse()
    if sum(a[0]*b[1]-b[0]*a[1] for a,b in zip(q,q[1:]+q[:1]))<0:q.reverse()
    trim.paint(q,22.06,'Red')
# Large, block-stencil 01 identifier on the clear strip behind the aft housing.
# The digits read facing the bow, and are graphic deck paint only.
for x,z,w,l in [(-3.8,-122.1,4.8,1.05),(-3.8,-115.9,4.8,1.05),
                (-5.7,-119,1.0,5.15),(-1.9,-119,1.0,5.15),
                (3.4,-119,1.15,7.25),(1.725,-122.1,2.2,1.05),
                (2.325,-115.9,1.0,1.05)]:
    trim.paint(rect(x,z,w,l),22.065,'Mark')
for sign in [-1,1]:
    trim.paint(rect(sign*12,-119,4.6,1.1),22.065,'Red')
# DC09: retain the integrated aft housings; contrast the broad inset faces.
stern=Part('Stern_Detail')
for x in [-20,20]:
    stern.loft([(5.5,chamfer(x,-119,22,12,3)),(10,chamfer(x,-121.35,24,10,3)),(15.6,chamfer(x,-121.35,24,10,3)),(18.2,chamfer(x,-119,20,10,3))],['HullDark','Hull','Armor'],'DeckRaised','HullDark')
    stern.box(x,-126.52,16,.38,10.9,14.4,'Dark')
    # Split the old single bright slab into three short decorative bars.
    for dx in [-4.25,0,4.25]:
        stern.box(x+dx,-126.76,3.2,.28,12.15,13,'Armor')
    stern.box(x,-126.76,1.2,.28,13.4,13.95,'Red')
if __name__=='__main__':
    dst=Path(__file__).resolve().parents[2]/'Assets/_Project/Editor/Carrier01/DC01Geometry.json'
    data={'palette':[{'name':k,'rgb':list(v)} for k,v in PALETTE.items()], 'assemblies':[a.data() for a in assemblies], 'sockets':sockets}
    # One line per assembly for useful source-control diffs.
    dst.parent.mkdir(parents=True,exist_ok=True)
    dst.write_text('{\n"palette":'+json.dumps(data['palette'],separators=(',',':'))+',\n"assemblies":[\n'+',\n'.join(json.dumps(a,separators=(',',':')) for a in data['assemblies'])+'\n],\n"sockets":'+json.dumps(sockets,separators=(',',':'))+'\n}\n',encoding='utf-8')
    print(dst, len(assemblies),'parts',sum(len(t)//3 for a in assemblies for t in a.slots.values()),'triangles')
