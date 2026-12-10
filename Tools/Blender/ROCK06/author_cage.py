"""ROCK06: manually laid stepped buttresses, broad crown and asymmetric flanks.
Authoring-only scipy; the checked-in cage is read by Blender without scipy.
Coordinates X/depth/Z. Front is negative depth. No random height noise.
"""
from pathlib import Path
from collections import Counter
import numpy as np
from scipy.spatial import Delaunay, ConvexHull
import json
HERE=Path(__file__).resolve().parent
# Broad footprint; ridge knots deliberately spaced closely in depth where a
# steep front plane is wanted, and far apart on the talus and back slope.
boundary=[(-530,-142,-3),(-405,-220,-3),(-175,-254,-3),(100,-258,-3),(320,-235,-3),(478,-171,-3),(540,-50,-3),(512,115,-3),(373,239,-3),(138,294,-3),(-125,301,-3),(-360,224,-3),(-505,89,-3)]
rows=[
 # Low apron, interrupted by protruding feet.
 [(-490,-126,11),(-415,-170,24),(-335,-201,18),(-256,-222,23),(-178,-221,16),(-94,-229,13),(-17,-228,17),(72,-229,12),(147,-220,21),(230,-202,18),(310,-199,15),(390,-163,24),(463,-125,16),(500,-65,11)],
 # At the foot of the stepped front cliffs: use narrow run below each rib.
 [(-462,-97,33),(-389,-145,37),(-318,-158,31),(-242,-199,19),(-166,-177,38),(-100,-186,24),(-38,-207,10),(47,-199,17),(121,-208,10),(206,-201,17),(282,-166,28),(350,-141,34),(430,-110,28),(477,-57,29)],
 # The massive front buttress on left and block on right. Irregular large
 # facets continue from the toe, not a row of separate overlapping rocks.
 [(-423,-72,55),(-374,-99,78),(-305,-143,131),(-255,-152,143),(-201,-120,139),(-155,-125,99),(-102,-140,118),(-42,-111,82),(8,-117,95),(57,-161,112),(100,-167,145),(148,-159,137),(196,-151,129),(245,-113,75),(292,-118,73),(351,-100,64),(416,-70,53),(462,-28,43)],
 # Tops of the foreground shelves. Left broad shoulder, saddle, right shelf.
 [(-402,-24,67),(-341,-58,101),(-278,-89,150),(-225,-75,167),(-178,-72,147),(-122,-58,125),(-61,-61,100),(3,-74,103),(55,-60,122),(102,-82,159),(155,-87,154),(207,-63,129),(265,-56,104),(323,-38,91),(388,-22,73),(436,19,53)],
 # Middle recessed shelf and small upright left spur.
 [(-392,40,59),(-328,10,87),(-263,7,125),(-210,4,162),(-171,17,206),(-132,13,170),(-81,18,151),(-27,13,135),(32,6,145),(82,14,169),(121,16,155),(182,20,133),(231,16,111),(293,34,126),(351,49,92),(407,73,71),(452,86,47)],
 # Base and near-vertical planes of the high central rock face.
 [(-353,91,67),(-287,69,105),(-238,75,136),(-196,75,206),(-163,70,234),(-133,72,194),(-100,78,204),(-65,67,255),(-12,72,228),(45,78,218),(88,82,224),(130,90,183),(182,90,143),(239,85,128),(284,96,164),(324,103,129),(384,111,93),(438,123,54)],
 # A broad tilted crown, a deep saddle on the left and lower right spires.
 [(-319,145,66),(-253,132,108),(-204,119,188),(-180,111,236),(-148,119,239),(-120,133,203),(-78,118,273),(-38,126,259),(4,137,247),(54,121,254),(91,134,246),(125,148,207),(174,137,170),(224,145,133),(266,145,153),(306,154,144),(354,160,103),(402,165,65)],
 # North/back slopes. Distinct offset shoulders and falling flanks.
 [(-288,190,43),(-224,189,83),(-167,183,140),(-109,182,193),(-53,184,218),(10,192,204),(73,186,211),(130,203,160),(183,199,119),(243,204,106),(301,201,87),(351,210,47)],
 [(-221,231,25),(-152,249,51),(-82,239,96),(-9,248,112),(60,250,81),(132,252,62),(204,243,38),(285,229,24)],
 [(-110,280,14),(-8,282,19),(107,278,12)]
]
V=boundary+[p for row in rows for p in row]
# Constrained footprint is convex, hence Delaunay covers it without holes.
P=np.array(V,dtype=float); hull=ConvexHull(P[:,:2]); assert set(hull.vertices)==set(range(len(boundary)))
tri=Delaunay(P[:,:2]).simplices
F=[];S=[]
def slot(a,b,c):
 n=np.cross(b-a,c-a);n/=np.linalg.norm(n);h=(a[2]+b[2]+c[2])/3
 # Same stone family, subtle tonal separation on shallow shoulder and high crown.
 if h<45 and n[2]>.72:return 'Talus'
 if h>185 and n[2]>.55:return 'Crown'
 return 'Stone'
for f in tri:
 f=list(map(int,f));a,b,c=P[f]
 if np.cross(b-a,c-a)[2]<0:f[1],f[2]=f[2],f[1];b,c=c,b
 F.append(f);S.append(slot(a,b,c))
top=len(F)
# Seal below the visible ground. Delaunay hull's vertex loop is CCW.
loop=list(map(int,hull.vertices)); base={i:len(V)+j for j,i in enumerate(loop)}
V += [(V[i][0],V[i][1],-8) for i in loop];center=len(V);V.append((0,0,-8))
for i,j in zip(loop,loop[1:]+loop[:1]):
 F.extend([[j,i,base[i]],[j,base[i],base[j]],[base[j],base[i],center]]);S+=['Stone']*3
# Several subordinate fragments in front of the main body, kept independent.
# None is large enough to compete with the central formation.
fragments=[
 [(-390,-275,-3),(-327,-297,-3),(-280,-267,-3),(-315,-229,-3),(-347,-237,49),(-326,-254,58),(-309,-273,30),(-365,-267,29)],
 [(-228,-275,-3),(-201,-288,-3),(-177,-264,-3),(-192,-240,-3),(-208,-260,29),(-191,-257,19)],
 [(352,-263,-3),(379,-269,-3),(402,-249,-3),(365,-238,-3),(370,-253,15)],
 [(423,-244,-3),(445,-258,-3),(467,-239,-3),(442,-224,-3),(445,-239,13)],
 [(-25,-294,-3),(-8,-305,-3),(12,-287,-3),(-3,-275,-3),(-7,-290,10)],
 [(490,-178,-3),(515,-180,-3),(521,-159,-3),(502,-145,-3),(507,-165,13)]
]
def check(v,f):
 edges=Counter(tuple(sorted((t[i],t[(i+1)%3]))) for t in f for i in range(3)); directed=Counter((t[i],t[(i+1)%3]) for t in f for i in range(3))
 assert all(n==2 and directed[a,b]==directed[b,a]==1 for (a,b),n in edges.items())
 a,b,c=np.array(v)[np.array(f)].transpose(1,0,2)
 assert np.min(np.linalg.norm(np.cross(b-a,c-a),axis=1))>1e-6
 assert np.sum(a*np.cross(b,c))/6>0
check(V,F)
objects=[dict(name='Continuous massif',vertices=V,faces=F,slots=S,top_faces=top)]
for k,v in enumerate(fragments):
 p=np.array(v);h=ConvexHull(p);f=[]
 for t,eq in zip(h.simplices,h.equations):
  t=list(map(int,t));a,b,c=p[t]
  if np.dot(np.cross(b-a,c-a),eq[:3])<0:t[1],t[2]=t[2],t[1]
  f.append(t)
 check(v,f);objects.append(dict(name=f'Talus block {k+1:02}',vertices=v,faces=f,slots=['Talus']*len(f)))
(HERE/'cage.json').write_text(json.dumps({'objects':objects},separators=(',',':'))+'\n')
print('ROCK06',len(V),'vertices',len(F),'main triangles',sum(len(o['faces']) for o in objects),'total triangles',Counter(S))
