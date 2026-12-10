"""ROCK05B: retain the original crown, re-author the buttresses and foothills.
Offline cage authoring requires numpy/scipy; Blender build uses baked JSON only.
"""
from pathlib import Path
from collections import Counter
import json, math
import numpy as np
from scipy.spatial import Delaunay
HERE=Path(__file__).resolve().parent
old=json.loads((HERE.parent/'ROCK05'/'cage.json').read_text())
# Recover original *surface* vertices; the buried perimeter is not a landform.
ids=sorted({i for f in old['faces'][:old['top_faces']] for i in f})
points={tuple(old['vertices'][i][:2]):old['vertices'][i][2] for i in ids}
# Move some original apron points down to form connected, wider green shoulders.
# Retain the double summit and its asymmetry; break up the excessively flat flanks.
for (x,y),z in list(points.items()):
    if y < -75 and z<125:
        points[x,y]=z*(.84 if z>45 else .91)
# Hand-sculpted secondary ridges, ravines and intermediate apron planes. Not noise.
add=[
 # Foreground grassy fingers (ridge, shoulder and hollow pairs)
 (-525,-205,24),(-498,-195,29),(-450,-205,16),(-412,-213,36),(-382,-205,31),(-347,-201,17),
 (-310,-191,36),(-285,-207,25),(-248,-213,16),(-210,-225,26),(-165,-212,23),(-118,-233,14),
 (-77,-224,28),(-35,-213,41),(5,-240,17),(39,-206,34),(81,-222,22),(124,-235,12),
 (178,-221,28),(215,-203,37),(262,-202,16),(300,-205,32),(340,-228,17),(391,-214,31),(432,-219,20),(488,-204,29),
 # West shoulder: branching folds, not a row of equally tall peaks.
 (-510,-72,47),(-481,-82,35),(-446,-61,81),(-418,-46,103),(-403,-79,66),(-376,-72,108),
 (-344,-61,52),(-329,-83,46),(-312,-45,92),(-300,-12,112),(-268,-69,45),(-247,-47,70),
 (-236,-98,38),(-210,-76,53),(-183,-46,100),(-153,-55,72),
 # Main apron: three distinct descending ribs separated by lower ravines.
 (-154,-137,58),(-127,-142,85),(-111,-126,69),(-96,-151,46),(-87,-123,62),(-69,-141,74),
 (-53,-136,94),(-38,-141,68),(-15,-145,47),(5,-116,70),(25,-130,84),(44,-124,64),
 (73,-151,50),(88,-123,78),(125,-126,72),(143,-151,44),(178,-126,47),
 (-154,-24,119),(-143,1,153),(-123,-28,88),(-105,-4,150),(-97,12,178),(-76,-16,113),
 (-60,-29,98),(-49,-7,157),(-34,10,193),(-24,-18,108),(-5,-28,80),(6,2,133),
 (19,17,160),(30,-14,95),(53,-29,81),(63,4,150),(77,20,167),(91,-16,90),(127,-24,91),
 # Upper fractures: narrow elongated ribs from crowns, with deep saddle channels.
 (-120,53,191),(-104,58,231),(-93,47,218),(-75,61,237),(-56,43,187),(-39,62,254),
 (-25,43,202),(-12,63,275),(5,78,262),(17,55,218),(29,77,264),(42,39,182),
 (55,64,255),(65,106,273),(85,70,237),(99,52,181),(113,86,174),
 # East: low branching spur in front, interrupted by sheltered grassy valleys.
 (195,-34,73),(214,-49,55),(239,-35,96),(260,-57,62),(276,-17,112),(297,-37,70),
 (315,-94,44),(337,-32,101),(353,-65,56),(377,-36,94),(395,-48,66),(423,-68,53),
 (447,-40,79),(467,-73,42),(512,-88,38),(552,-70,38),(570,-105,21),
 # Rear, invented from the same structural hierarchy.
 (-450,116,70),(-401,145,55),(-322,142,72),(-276,154,47),(-213,142,76),(-143,172,111),
 (-88,179,156),(-59,184,167),(-18,186,151),(21,177,170),(67,185,151),(112,183,94),
 (189,177,63),(230,190,43),(322,195,53),(409,203,36),(-397,247,22),(-286,247,28),
 (-194,262,25),(213,279,20),(299,298,17),(500,289,12)]
for x,y,z in add:
    assert (x,y) not in points
    points[x,y]=z
v=np.array([(x,y,z) for (x,y),z in points.items()],float)
tri=Delaunay(v[:,:2]).simplices
verts=v.tolist(); faces=[]; slots=[]; intersections={}
# Elevation contour for grass/stone contact. It is intentionally not a row of
# triangle labels: cut each mixed face along a continuous interpolated boundary.
# Varies along the strike to let turf climb in valleys and retreat from spurs.
def turf_height(x,y):
    return 40 + 9*math.sin(x/70+.4) + 6*math.cos(x/37-y/74) + 4*math.sin(y/55)
def snow_height(x,y):
    return 252 + 10*math.sin(x/19+y/37) + 6*math.cos(y/22)
fields=[np.array([z-turf_height(x,y) for x,y,z in v]),np.array([z-snow_height(x,y) for x,y,z in v])]
def cut(a,b,field):
    key=(min(a,b),max(a,b),field)
    if key not in intersections:
        da,db=fields[field][a],fields[field][b]; t=da/(da-db)
        intersections[key]=len(verts); verts.append((v[a]+t*(v[b]-v[a])).tolist())
    return intersections[key]
def split(poly,field,positive):
    result=[]
    for a,b in zip(poly,poly[1:]+poly[:1]):
        inside=lambda j: (fields[field][j]>=0)==positive
        if inside(a): result.append(a)
        if inside(a)!=inside(b):result.append(cut(a,b,field))
    return result

def emit(poly,slot):
    for i in range(1,len(poly)-1):
        faces.append([poly[0],poly[i],poly[i+1]]);slots.append(slot)
for face in tri:
    ids=list(map(int,face));a,b,c=v[ids]
    n=np.cross(b-a,c-a)
    if n[2]<0: ids[1],ids[2]=ids[2],ids[1];n=-n
    n/=np.linalg.norm(n)
    grass='Grass' if n[2]>.81 else 'GrassDark'
    rock='RockWarm' if n[2]>.91 and np.mean(v[ids,2])<85 else 'Rock'
    # The two iso-contours cannot coexist within one triangle with this cage.
    mix=[min(f[ids])<0<max(f[ids]) for f in fields]
    assert not all(mix),ids
    if mix[0]:emit(split(ids,0,False),grass);emit(split(ids,0,True),rock)
    elif mix[1]:emit(split(ids,1,False),rock);emit(split(ids,1,True),'Snow')
    elif min(fields[0][ids])>=0:emit(ids,'Snow' if min(fields[1][ids])>=0 else rock)
    else:emit(ids,grass)
top=len(faces)
counts=Counter(tuple(sorted((f[i],f[(i+1)%3]))) for f in faces for i in range(3))
boundary=[(f[i],f[(i+1)%3]) for f in faces for i in range(3) if counts[tuple(sorted((f[i],f[(i+1)%3])))]==1]
next_vert=dict(boundary);loop=[boundary[0][0]]
while next_vert[loop[-1]]!=loop[0]:loop.append(next_vert[loop[-1]])
assert len(loop)==len(boundary)
base={i:len(verts)+j for j,i in enumerate(loop)}
verts += [[verts[i][0],verts[i][1],-5.] for i in loop]
center=len(verts);verts.append([0,-50,-5])
for i,j in zip(loop,loop[1:]+loop[:1]):
    faces.extend([[j,i,base[i]],[j,base[i],base[j]],[base[j],base[i],center]]);slots+=['Grass']*3
edges=Counter(tuple(sorted((f[i],f[(i+1)%3]))) for f in faces for i in range(3))
directed=Counter((f[i],f[(i+1)%3]) for f in faces for i in range(3))
assert all(c==2 for c in edges.values()) and all(directed[a,b]==directed[b,a]==1 for a,b in edges)
a,b,c=np.array(verts)[np.array(faces)].transpose(1,0,2)
assert np.min(np.linalg.norm(np.cross(b-a,c-a),axis=1))>1e-7
assert np.sum(a*np.cross(b,c))/6>0
(HERE/'cage.json').write_text(json.dumps({'vertices':verts,'faces':faces,'slots':slots,'top_faces':top},separators=(',',':'))+'\n')
print(f'{len(verts)} vertices, {top} surface triangles, {len(faces)} total; {Counter(slots)}')
