"""ROCK05C: original hero faces locked; edit only surrounding terrain.
Offline authoring requires numpy/scipy. Blender consumes checked-in cage.json.
"""
from pathlib import Path
from collections import Counter, defaultdict
import json, math
import numpy as np
from scipy.spatial import Delaunay
HERE=Path(__file__).resolve().parent
old=json.loads((HERE.parent/'ROCK05'/'cage.json').read_text())
orig=np.array(old['vertices'],float)
faces0=old['faces'][:old['top_faces']]; slots0=old['slots'][:old['top_faces']]
N=max(max(f) for f in faces0)+1
v=orig[:N].copy()
# Lock entire original hero, including the front buttress planes and back.
# Face lock expands to every vertex of a face touching the hero anchors.
hero={i for i,(x,y,z) in enumerate(v) if -180<=x<=145 and -125<=y<=225 and z>=80}
locked={i for i,f in enumerate(faces0) if hero.intersection(f) or slots0[i]=='Snow'}
fixed={j for i in locked for j in faces0[i]}
# Broad eastern ridge: two distinct subordinate crowns and descending distal spur.
# Keep all XY coordinates, all central faces, and perimeter positions unchanged.
changes={
 (184,3):88,(210,30):116,(246,62):123,(277,41):146,(301,5):119,
 (338,72):82,(371,22):107,(403,43):93,(438,12):72,(471,82):70,
 (502,37):53,(539,69):37,(560,4):25,
 (182,-62):57,(235,-79):75,(284,-96):57,(323,-57):66,(369,-120):36,
 (404,-85):58,(451,-126):31,(494,-63):37,(539,-126):19,
 (202,132):77,(285,147):84,(382,153):59,(475,157):31,(541,190):18,
 (238,245):30,(348,248):23,(444,274):12,
 # Gently graded lower contact; keep western rock profile intact.
 (-138,-177):49,(-62,-160):57,(-26,-188):38,(13,-146):56,(55,-182):37,
 (103,-156):49,(155,-199):29,(207,-154):35,(-394,-181):45,
 (-225,-180):32,(-197,-119):50,(-252,-265):24,(-55,-254):25,(42,-228):24,
 (245,-230):21,(450,-245):19,(555,-240):12,
}
for i,(x,y,z) in enumerate(v):
 if i not in fixed and (x,y) in changes: v[i,2]=changes[x,y]
# A few hand placed support/foothill vertices, not a dense fracture grid.
# Insert strictly inside existing unlocked faces so no hero triangulation changes.
add=[(232,1,107),(255,-18,99),(318,38,86),(359,-13,84),(411,-23,76),
 (486,-13,48),(545,-40,24),(300,-144,29),(403,-152,26),
 (-357,-201,32),(-229,-207,25),(-106,-217,26),(10,-211,31),(117,-214,25),
 (198,-214,23),(353,201,35),(502,223,16)]
verts=v.tolist(); byface=defaultdict(list)
for p in add:
 for k,f in enumerate(faces0):
  a,b,c=v[f,:2]; u,w=np.linalg.solve(np.column_stack((b-a,c-a)),np.array(p[:2])-a)
  if min(u,w,1-u-w)>0.10:
   if k not in locked:
    base_z=float((1-u-w)*v[f[0],2]+u*v[f[1],2]+w*v[f[2],2])
    byface[k].append(len(verts));verts.append([p[0],p[1],float(np.clip(p[2],base_z-10,base_z+10))])
   break
# Retain the original material exactly on every locked face. On the outer
# terrain, cut a continuous grass boundary into the existing triangles.
# All locked vertices are on the positive side of the field, so no locked
# edge is ever split, including at the boundary with an unlocked face.
field=[]
for i,(x,y,z) in enumerate(verts):
 threshold=40+10*math.sin(x/95+.5)+7*math.cos(x/62-y/90)
 field.append(max(1,z-threshold) if i in fixed else z-threshold)
faces=[];slots=[];cuts={};locked_out={}
def emit(poly,slot):
 for i in range(1,len(poly)-1):
  faces.append([poly[0],poly[i],poly[i+1]]);slots.append(slot)
def cross(a,b):
 key=tuple(sorted((a,b)))
 if key not in cuts:
  t=field[a]/(field[a]-field[b]);p=np.array(verts[a])*(1-t)+np.array(verts[b])*t
  cuts[key]=len(verts);verts.append(p.tolist());field.append(0.)
 return cuts[key]
def clip(f,positive):
 out=[]
 for a,b in zip(f,f[1:]+f[:1]):
  sa=field[a]>0;sb=field[b]>0
  if sa==positive:out.append(a)
  if sa!=sb:out.append(cross(a,b))
 return out
for k,f0 in enumerate(faces0):
 if k in locked:
  locked_out[k]=len(faces);emit(f0,slots0[k]);continue
 ids=f0+byface[k]
 local=np.array([verts[i] for i in ids])
 tris=Delaunay(local[:,:2]).simplices if len(ids)>3 else [[0,1,2]]
 for t in tris:
  f=[ids[i] for i in t];a,b,c=np.array([verts[i] for i in f]);n=np.cross(b-a,c-a)
  if n[2]<0:f[1],f[2]=f[2],f[1];n=-n
  n/=np.linalg.norm(n)
  grass='Grass' if n[2]>.78 else 'GrassDark'
  rock='RockWarm' if n[2]>.87 and (a[2]+b[2]+c[2])/3<85 else 'Rock'
  signs=[field[i]>0 for i in f]
  if all(signs):emit(f,rock)
  elif not any(signs):emit(f,grass)
  else:emit(clip(f,False),grass);emit(clip(f,True),rock)
top=len(faces)
for k,j in locked_out.items():
 assert faces[j]==faces0[k] and slots[j]==slots0[k]
 assert all(verts[i]==old['vertices'][i] for i in faces[j])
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
(HERE/'cage.json').write_text(json.dumps({'vertices':verts,'faces':faces,'slots':slots,'top_faces':top,'locked_original_faces':sorted(locked),'locked_output_faces':[locked_out[k] for k in sorted(locked)]},separators=(',',':'))+'\n')
print(f'{len(locked)} exact original hero faces; {sum(bool(p) for p in byface.values())} support faces locally refined; {len(verts)} vertices, {top} surface triangles, {len(faces)} total; {Counter(slots)}')
