"""Offline cage authoring data for ROCK05. SciPy only needed to edit/retriangulate.
The Blender build consumes the checked-in topology JSON, not this dependency.
Coordinates X east, Y north/depth, Z up. Hand placed peaks, ribs, benches, toes.
"""
from pathlib import Path
import json, math
import numpy as np
from scipy.spatial import Delaunay
from collections import Counter

# X,Y,Z, zone: g grass, r rock, s snow edge/summit. Rows here are named
# independent features, NOT cross sections or height samples of a noise field.
features={
'outer meadow': [(-610,-465,1,'g'),(-330,-465,1,'g'),(-35,-465,1,'g'),(245,-465,1,'g'),(610,-465,1,'g'),(610,-220,1,'g'),(610,75,1,'g'),(610,365,1,'g'),(310,365,1,'g'),(0,365,1,'g'),(-310,365,1,'g'),(-610,365,1,'g'),(-610,80,1,'g'),(-610,-220,1,'g')],
'foreground': [(-540,-335,8,'g'),(-440,-385,12,'g'),(-330,-320,17,'g'),(-225,-395,8,'g'),(-135,-315,12,'g'),(-30,-385,6,'g'),(65,-320,18,'g'),(170,-395,11,'g'),(275,-315,17,'g'),(385,-370,13,'g'),(490,-318,10,'g'),(550,-390,5,'g'),(-485,-245,20,'g'),(-365,-240,26,'g'),(-252,-265,30,'g'),(-160,-242,19,'g'),(-55,-254,34,'g'),(42,-228,29,'g'),(155,-264,22,'g'),(245,-230,28,'g'),(345,-265,17,'g'),(450,-245,26,'g'),(555,-240,18,'g')],
'western shoulder': [(-565,-30,37,'g'),(-520,-125,32,'g'),(-466,-170,48,'g'),(-430,-103,72,'r'),(-394,-181,58,'g'),(-365,-113,87,'r'),(-386,-31,142,'r'),(-364,-13,138,'r'),(-286,-91,69,'r'),(-275,-25,82,'r'),(-300,6,127,'r'),(-273,-35,109,'r'),(-197,-119,55,'g'),(-225,-180,36,'g'),(-477,29,81,'r'),(-545,57,51,'r'),(-414,73,109,'r'),(-350,111,85,'r'),(-280,88,103,'r'),(-223,95,85,'r'),(-180,56,86,'r'),(-478,155,48,'g'),(-360,190,43,'g'),(-255,185,54,'g')],
'main apron': [(-185,-176,44,'g'),(-138,-177,62,'r'),(-102,-197,36,'g'),(-62,-160,75,'r'),(-26,-188,50,'g'),(13,-146,67,'r'),(55,-182,40,'g'),(103,-156,60,'r'),(155,-199,33,'g'),(207,-154,46,'g'),(-174,-91,93,'r'),(-123,-105,110,'r'),(-80,-85,91,'r'),(-31,-112,116,'r'),(17,-76,102,'r'),(63,-98,91,'r'),(112,-72,104,'r'),(163,-97,82,'r')],
'central buttresses': [(-202,-13,105,'r'),(-161,1,133,'r'),(-133,26,174,'r'),(-113,5,121,'r'),(-89,35,206,'r'),(-66,9,129,'r'),(-41,38,217,'r'),(-14,21,115,'r'),(13,36,172,'r'),(38,13,114,'r'),(65,37,177,'r'),(90,6,122,'r'),(112,24,150,'r'),(143,5,109,'r')],
# Distinct skyline peaks, saddle and snowline are physical vertices. The
# south-facing ribs reach down the mountain, rather than being painted stripes.
'crown': [(-148,70,162,'r'),(-111,76,210,'r'),(-82,71,251,'r'),(-65,58,208,'r'),(-48,81,264,'s'),(-25,64,237,'s'),(-9,92,301,'s'),(2,47,251,'r'),(20,88,246,'s'),(35,58,226,'r'),(47,102,308,'s'),(65,84,284,'s'),(75,49,225,'r'),(100,77,202,'r'),(126,65,161,'r')],
'northern slopes': [(-167,119,128,'r'),(-116,155,170,'r'),(-70,132,215,'r'),(-35,153,242,'s'),(4,149,218,'r'),(42,160,249,'s'),(84,142,213,'r'),(139,137,123,'r'),(-171,207,75,'r'),(-104,224,106,'r'),(-38,212,120,'r'),(28,220,117,'r'),(91,207,102,'r'),(166,214,65,'g'),(-160,289,23,'g'),(-70,290,40,'g'),(41,290,45,'g'),(135,288,26,'g')],
'eastern shoulder': [(184,3,92,'r'),(210,30,111,'r'),(246,62,107,'r'),(277,41,134,'r'),(301,5,107,'r'),(338,72,98,'r'),(371,22,121,'r'),(403,43,101,'r'),(438,12,85,'r'),(471,82,89,'r'),(502,37,77,'r'),(539,69,65,'r'),(560,4,50,'r'),(182,-62,61,'r'),(235,-79,74,'r'),(284,-96,48,'g'),(323,-57,84,'r'),(369,-120,54,'r'),(404,-85,78,'r'),(451,-126,49,'g'),(494,-63,54,'r'),(539,-126,36,'g'),(202,132,76,'r'),(285,147,81,'r'),(382,153,67,'r'),(475,157,45,'g'),(541,190,25,'g'),(238,245,33,'g'),(348,248,32,'g'),(444,274,19,'g')],
}
points=[p for group in features.values() for p in group]
v=np.array([p[:3] for p in points],float)
assert len(set(tuple(p[:2]) for p in points))==len(points)
tri=Delaunay(v[:,:2]).simplices
# Explicitly classify snow by crown geometry. Mixed faces meet along authored
# ridge/line triangles; lower snow-free fractures break the cap into wedges.
faces=[]; slots=[]
for a,b,c in tri:
    ids=[int(a),int(b),int(c)]
    p,q,r=v[ids]
    if np.cross(q-p,r-p)[2]<0: ids[1],ids[2]=ids[2],ids[1]
    p,q,r=v[ids]; n=np.cross(q-p,r-p); n/=np.linalg.norm(n)
    zones=[points[i][3] for i in ids]; z=(p[2]+q[2]+r[2])/3
    if zones.count('s')>=2 and z>=235: slot='Snow'
    elif zones.count('g')>=2 and z<65: slot='Grass' if n[2]>.73 else 'GrassDark'
    elif zones.count('g')==1 and z<45 and n[2]>.72: slot='GrassDark'
    else: slot='Rock' if n[2]<.85 or z>90 else 'RockWarm'
    faces.append(ids);slots.append(slot)
# Boundary closes at a buried plane. Keep this unified manifold for future
# collision work; no separate boulders or intersecting skirt meshes.
counts=Counter(tuple(sorted((f[i],f[(i+1)%3]))) for f in faces for i in range(3))
boundary=[(f[i],f[(i+1)%3]) for f in faces for i in range(3) if counts[tuple(sorted((f[i],f[(i+1)%3])))]==1]
next_vert=dict(boundary); loop=[boundary[0][0]]
while next_vert[loop[-1]]!=loop[0]: loop.append(next_vert[loop[-1]])
assert len(loop)==len(boundary)
base={i:len(v)+j for j,i in enumerate(loop)}
verts=v.tolist()+[[float(v[i,0]),float(v[i,1]),-5.] for i in loop]
center=len(verts); verts.append([0.,-50.,-5.])
for i,j in zip(loop,loop[1:]+loop[:1]):
    faces.extend([[j,i,base[i]],[j,base[i],base[j]],[base[j],base[i],center]]); slots+=['Grass']*3
edges=Counter(tuple(sorted((f[i],f[(i+1)%3]))) for f in faces for i in range(3))
assert all(c==2 for c in edges.values())
va=np.array(verts); fa=np.array(faces); a,b,c=va[fa].transpose(1,0,2)
assert np.min(np.linalg.norm(np.cross(b-a,c-a),axis=1))>0
assert np.sum(a*np.cross(b,c))/6>0
out=Path(__file__).with_name('cage.json'); out.write_text(json.dumps({'vertices':verts,'faces':faces,'slots':slots,'top_faces':len(tri),'features':{k:len(v) for k,v in features.items()}},indent=1)+'\n')
print(f'{len(verts)} verts, {len(faces)} tris, {len(tri)} visible tris; material counts {Counter(slots)}')
