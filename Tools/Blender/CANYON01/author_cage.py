"""Independent, authored chains of the two canyon banks (X, depth, height).
Blender reads cage.json. No runtime procedural terrain. Offline authoring requires Shapely 2.1; Blender needs no extra packages.
"""
from pathlib import Path
import json, math
from collections import Counter
from shapely import Polygon, constrained_delaunay_triangles
HERE=Path(__file__).resolve().parent
# z, centre x, floor half width. Asymmetric S, not an extruded constant-width track.
ROUTE=[(-650,-35,70),(-525,-95,65),(-390,-128,61),(-275,-103,57),(-135,-42,54),(0,36,64),(155,110,66),(270,128,56),(390,95,58),(510,32,63),(650,-35,72)]
def lerp(z, col):
 for a,b in zip(ROUTE,ROUTE[1:]):
  if z<=b[0]:return a[col]+(b[col]-a[col])*(z-a[0])/(b[0]-a[0])
 return ROUTE[-1][col]
# z, lateral deviation (positive OUT of the gorge), y. Each line independently authored.
# Toe, low talus/fin root, sharp upper face/crest, broad high back and exterior toe.
# Each crest has a few dominant fins, not uniform accordion teeth.
LEFT=[
 [(-650,0,-2),(-561,5,-2),(-477,-8,-2),(-392,0,-2),(-303,6,-2),(-225,-6,-2),(-147,-9,-2),(-51,4,-2),(46,9,-2),(146,0,-2),(225,-8,-2),(314,3,-2),(405,8,-2),(486,-5,-2),(570,0,-2),(650,0,-2)],
 [(-630,12,26),(-553,19,46),(-479,9,38),(-419,25,61),(-360,11,45),(-307,13,35),(-244,22,55),(-192,9,32),(-119,12,42),(-60,27,64),(16,17,45),(86,8,36),(164,23,58),(213,11,37),(290,18,50),(362,24,44),(424,9,29),(502,19,50),(586,15,37),(630,16,24)],
 [(-626,47,105),(-558,59,132),(-493,34,152),(-466,39,165),(-426,58,136),(-348,46,124),(-282,53,137),(-223,33,157),(-193,35,173),(-146,55,126),(-63,63,117),(14,48,140),(83,34,161),(119,41,151),(181,54,132),(259,62,116),(325,37,153),(365,45,165),(410,52,138),(500,57,125),(581,39,140),(628,52,104)],
 [(-612,122,85),(-507,151,121),(-427,129,114),(-318,180,146),(-218,112,123),(-126,150,108),(-27,181,125),(93,130,135),(190,163,112),(312,148,126),(420,181,118),(523,134,96),(615,113,72)],
 [(-650,232,-2),(-532,278,-2),(-385,301,-2),(-242,268,-2),(-89,319,-2),(70,278,-2),(213,298,-2),(357,323,-2),(490,274,-2),(650,224,-2)]
]
RIGHT=[
 [(-650,0,-2),(-580,0,-2),(-490,8,-2),(-403,-5,-2),(-326,3,-2),(-250,8,-2),(-165,2,-2),(-82,-8,-2),(9,-5,-2),(98,8,-2),(182,5,-2),(251,-8,-2),(333,-4,-2),(418,5,-2),(500,4,-2),(580,0,-2),(650,0,-2)],
 [(-631,19,25),(-563,11,41),(-505,24,53),(-448,12,36),(-376,22,62),(-315,9,33),(-244,21,49),(-188,27,63),(-112,10,35),(-42,14,42),(32,24,61),(107,12,39),(177,18,44),(235,9,35),(300,24,62),(358,14,43),(442,25,53),(501,10,32),(572,22,44),(628,17,23)],
 [(-625,48,101),(-554,41,134),(-500,61,119),(-424,38,151),(-390,42,164),(-354,56,131),(-276,60,117),(-203,45,144),(-164,32,170),(-132,40,152),(-65,58,125),(6,62,119),(74,43,142),(137,37,159),(172,42,169),(221,61,134),(283,54,115),(352,42,143),(391,34,159),(432,48,137),(515,61,123),(583,45,135),(626,51,103)],
 [(-610,126,82),(-525,142,111),(-420,181,138),(-311,133,109),(-207,158,132),(-104,121,119),(9,176,132),(115,153,115),(213,120,128),(325,180,145),(435,128,113),(535,155,100),(615,110,67)],
 [(-650,231,-2),(-545,283,-2),(-395,325,-2),(-230,279,-2),(-72,310,-2),(85,325,-2),(238,277,-2),(395,303,-2),(532,268,-2),(650,230,-2)]
]
# Poly Canyon language: a few tall, blade-like buttresses with setback
# shoulders. Their roots are integrated in the bank, not separate props.
# (z, outward deviation, height) -- local crest/foot geometry, not noise.
def splice(line,lo,hi,points):
 return sorted([p for p in line if not lo<=p[0]<=hi]+points)
LEFT[1]=splice(LEFT[1],-245,-140,[(-252,22,44),(-224,22,53),(-202,3,44),(-178,7,38),(-152,24,49)])
LEFT[2]=splice(LEFT[2],-260,-140,[(-260,70,128),(-233,65,136),(-208,28,167),(-191,36,180),(-169,68,124),(-146,74,113)])
LEFT[1]=splice(LEFT[1],300,420,[(304,25,48),(329,10,37),(352,5,45),(382,18,53),(414,26,50)])
LEFT[2]=splice(LEFT[2],300,420,[(300,68,118),(327,62,132),(349,30,169),(366,40,175),(398,72,131),(418,65,125)])
RIGHT[1]=splice(RIGHT[1],-460,-340,[(-459,21,45),(-432,7,43),(-407,5,38),(-376,22,58),(-348,25,46)])
RIGHT[2]=splice(RIGHT[2],-465,-340,[(-465,71,122),(-441,63,140),(-416,29,170),(-401,36,178),(-375,73,125),(-349,65,122)])
RIGHT[1]=splice(RIGHT[1],105,230,[(108,23,48),(132,15,39),(156,4,43),(180,11,45),(210,24,51)])
RIGHT[2]=splice(RIGHT[2],100,225,[(104,68,128),(136,65,141),(157,30,172),(174,35,180),(200,72,128),(224,67,119)])
# Larger asymmetric outer shoulders: leave a few wide bodies rather than
# making both banks identical ribbons of constant thickness.
LEFT[4]=[(-650,232,-2),(-532,310,-2),(-385,374,-2),(-242,268,-2),(-89,232,-2),(70,270,-2),(213,362,-2),(357,388,-2),(490,274,-2),(650,224,-2)]
RIGHT[4]=[(-650,231,-2),(-545,240,-2),(-395,325,-2),(-230,379,-2),(-72,359,-2),(85,325,-2),(238,242,-2),(395,303,-2),(532,326,-2),(650,230,-2)]
# Tapered ends turn outward from the corridor; no rectangular cliff end caps.
def build(name,side,lines):
 v=[]; f=[]; slots=[]; chains=[]
 def point(z,d,h):
  v.append((round(lerp(z,1)+side*(lerp(z,2)+d),4),z,h));return len(v)-1
 start=point(-714,125,-2); end=point(714,125,-2)
 for band,line in enumerate(lines):
  chains.append([start]+[point(z,(max(d*.72,12) if band==1 else d*.72 if band==2 else d)-7,h) for z,d,h in line]+[end])
 def area(a,b,c):
  x,y,z=v[a];X,Y,Z=v[b];u,w,k=v[c];return (X-x)*(w-y)-(Y-y)*(u-x)
 def add(a,b,c,slot):
  if len({a,b,c})<3:return
  if area(a,b,c)<0:b,c=c,b
  if abs(area(a,b,c))<1e-4:raise ValueError(('degenerate top',name,a,b,c))
  f.append([a,b,c]);slots.append(slot)
 # Constrained triangulation of independent authored bands; preserve crest
 # and toe breaklines even at concave bends. No repeated cross-section grid.
 for band,(a,b) in enumerate(zip(chains,chains[1:])):
  loop=a+list(reversed(b[1:-1])); coords={v[i][:2]:i for i in loop}
  poly=Polygon([v[i][:2] for i in loop]); assert poly.is_valid,(name,band)
  for tri in constrained_delaunay_triangles(poly).geoms:
   t=[coords[tuple(p)] for p in list(tri.exterior.coords)[:3]]
   add(*t,'Talus' if band==0 else 'Crown' if band==3 else 'Stone')
 top=len(f)
 # Check projected surface does not fold; boundary follows toe to outer toe.
 loop=chains[0]+list(reversed(chains[-1][1:-1]));
 if sum(v[a][0]*v[b][1]-v[b][0]*v[a][1] for a,b in zip(loop,loop[1:]+loop[:1]))<0:loop.reverse()
 # Ear clipping on concave footprint for the buried bottom. Topological
 # closure, no fan through the concave S boundary.
 base={i:len(v)+j for j,i in enumerate(loop)};v.extend((v[i][0],v[i][1],-8) for i in loop)
 for a,b in zip(loop,loop[1:]+loop[:1]):f.extend([[b,a,base[a]],[b,base[a],base[b]]]);slots.extend(['Stone']*2)
 def cross(a,b,c):return area(a,b,c)
 def inside(p,a,b,c):return min(cross(a,b,p),cross(b,c,p),cross(c,a,p))>=-1e-7
 poly=loop[:]
 while len(poly)>3:
  for i,b in enumerate(poly):
   a=poly[i-1];c=poly[(i+1)%len(poly)]
   if cross(a,b,c)<=1e-6:continue
   if any(inside(p,a,b,c) for p in poly if p not in (a,b,c)):continue
   f.append([base[c],base[b],base[a]]);slots.append('Stone');poly.pop(i);break
  else:raise ValueError('bottom triangulation stuck')
 f.append([base[poly[2]],base[poly[1]],base[poly[0]]]);slots.append('Stone')
 edges=Counter((a,b) for t in f for a,b in zip(t,t[1:]+t[:1]));assert all(n==1 and edges[b,a]==1 for (a,b),n in edges.items()),name
 return dict(name=name,vertices=v,faces=f,slots=slots,top_faces=top)
objects=[build('CANYON01_West',-1,LEFT),build('CANYON01_East',1,RIGHT)]
(HERE/'cage.json').write_text(json.dumps({'objects':objects},separators=(',',':'))+'\n')
print([(o['name'],len(o['vertices']),len(o['faces'])) for o in objects])
