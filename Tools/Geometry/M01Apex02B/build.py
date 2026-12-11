"""APEX02B: explicit branching ridges and flank strips, no sampling or Delaunay.
Each section is hand-authored X,Z,Y. Columns are structural lines, not grid samples.
Unity replaces buried rim Y with actual F ground. All exposed vertices are absolute.
"""
from pathlib import Path
import json, math
from collections import Counter
# west rim, west foot, west face break, LEFT CREST, inner break,
# central cleft, inner break, RIGHT CREST, east face break, east foot, east rim.
# Southern interface to northern branching summit. Every crest/cleft vertex is explicit.
rows = [
 [(389,806,0),(420,790,39),(449,773,76),(480,779,117),(524,785,91),(612,807,0),(700,792,81),(785,780,116),(835,780,68),(875,795,33),(904,813,0)],
 [(399,865,0),(425,831,43),(451,812,91),(476,832,151),(499,820,103),(611,845,91),(771,817,100),(802,835,147),(848,819,92),(887,845,43),(921,860,0)],
 [(414,930,0),(438,884,49),(469,858,93),(488,901,131),(510,875,95),(633,890,87),(758,877,109),(785,906,169),(830,872,105),(869,901,47),(888,936,0)],
 [(432,979,0),(457,938,36),(478,916,108),(520,963,171),(536,933,112),(615,946,92),(748,936,100),(774,961,137),(809,926,86),(848,956,40),(869,983,0)],
 [(459,1041,0),(477,994,47),(510,966,89),(536,1005,142),(553,979,99),(640,1001,99),(730,980,110),(757,1015,165),(798,982,101),(825,1011,44),(845,1043,0)],
 [(482,1099,0),(506,1055,49),(526,1028,104),(558,1071,167),(576,1045,111),(636,1060,96),(712,1045,100),(738,1076,148),(777,1037,94),(804,1070,43),(817,1097,0)],
 [(526,1158,0),(541,1110,39),(563,1094,91),(587,1139,150),(601,1117,104),(650,1120,105),(689,1114,109),(708,1140,172),(744,1107,105),(763,1140,39),(779,1158,0)],
 [(550,1194,0),(572,1158,47),(578,1148,110),(603,1172,166),(619,1153,117),(643,1169,117),(674,1159,117),(692,1180,154),(721,1150,96),(743,1176,42),(752,1197,0)],
 [(572,1224,0),(588,1205,43),(601,1191,103),(620,1209,158),(632,1194,125),(650,1210,132),(665,1198,127),(685,1210,162),(705,1210,107),(720,1219,46),(730,1224,0)],
]
# Single summit, with a north-facing back buttress. Crest lines terminate here.
# Last cross-section is deliberately a fan, not eleven close-packed grid nodes.
peak=(645,1248,180)
north=[(605,1288,0),(641,1320,0),(673,1292,0)]
# Construct oriented XZ topology. Add strip triangles with alternating diagonals
# chosen by structural column, no random triangulation. Interior slopes retain
# shared continuous ridge edges. Southern rim is separately authored below.
points=[]
def add(p, buried=False):
 x,z,y=p; points.append(dict(x=x,z=z,height=y,fade=0 if buried else 1));return len(points)-1
ids=[]
# Southern rim forms one continuous convex-ish boundary; a straight buried south edge
# underneath the two shoulders, leaving the central valley to the south.
south=[(412,754,0),(451,741,0),(505,764,0),(554,775,0),(612,785,0),(674,775,0),(729,763,0),(790,750,0),(850,771,0)]
for j,row in enumerate(rows):
 ids.append([add(p,k in (0,10) or (j==0 and k==5)) for k,p in enumerate(row)])
# Important: central point of first section is below ground (valley notch), but not rim.
# Give it a low exposed floor instead; the actual closed perimeter is below.
points[ids[0][5]].update(height=36,fade=1)
s=[add(p,True) for p in south]; a=add(peak); n=[add(p,True) for p in north]
faces=[]
def tri(i,j,k):
 p,q,r=[points[v] for v in (i,j,k)]; cross=(q['x']-p['x'])*(r['z']-p['z'])-(q['z']-p['z'])*(r['x']-p['x'])
 assert abs(cross)>1e-4,(i,j,k,cross)
 faces.append((i,k,j) if cross>0 else (i,j,k))
# South skirt strip. Corresponding rim points follow the broad feet, no tall walls.
lo=[ids[0][0]]+s+[ids[0][-1]]
for k in range(10):
 # end cells are triangular (shared rim vertices)
 u,v=lo[k:k+2]; w,t=ids[0][k:k+2]
 if u==w:tri(u,v,t)
 elif v==t:tri(u,v,w)
 else:tri(u,v,t);tri(u,t,w)
for j in range(len(ids)-1):
 for k in range(10):
  u,v=ids[j][k:k+2];w,t=ids[j+1][k:k+2]
  # Alternate diagonals across consecutive structural lines; use one coherent
  # direction along the large outward slopes, and reverse in the interior.
  if ((k in (0,1,3,4,7,9)) ^ (j in (2,5) and k in (1,4,7))) or (j==6 and k==2):
   tri(u,v,t);tri(u,t,w)
  else:tri(u,v,w);tri(v,t,w)
# Apex: all structural lines converge on the top; north skirt separate.
for u,v in zip(ids[-1],ids[-1][1:]):tri(u,v,a)
for u,v in zip([ids[-1][0]]+n,n+[ids[-1][-1]]):tri(u,v,a)
# Recover the directed boundary and check planar non-overlap (all internal edges
# must have opposite orientation). A height field with no XZ overlap is one shell.
counts=Counter(tuple(sorted((u,v))) for f in faces for u,v in zip(f,f[1:]+f[:1]))
directed=Counter((u,v) for f in faces for u,v in zip(f,f[1:]+f[:1]))
assert all(c in (1,2) for c in counts.values())
assert all(directed[u,v]==directed[v,u]==1 for (u,v),c in counts.items() if c==2), [(u,v) for (u,v),c in counts.items() if c==2 and directed[u,v]!=1]
boundary=[(v,u) for f in faces for u,v in zip(f,f[1:]+f[:1]) if counts[tuple(sorted((u,v)))]==1]
nxt=dict(boundary);rim=[min(nxt)]
while nxt[rim[-1]]!=rim[0]:rim.append(nxt[rim[-1]])
assert len(rim)==len(boundary) and all(points[i]['fade']==0 for i in rim)
# Densify only the buried perimeter and bottom using edge midpoint subdivision.
# This guarantees actual F ground sampling at reasonable spacing without adding
# any triangulation to the exposed flanks. Split boundary-adjacent top faces.
# Use uniform subdivisions <= 20u; preserve existing visible edges.
newfaces=[]
for f in faces:
 boundary_edges=[(u,v) for u,v in zip(f,f[1:]+f[:1]) if counts[tuple(sorted((u,v)))]==1]
 if len(boundary_edges)!=1:
  newfaces.append(f);continue
 u,v=boundary_edges[0];w=next(k for k in f if k not in (u,v));p,q=points[u],points[v]
 m=math.ceil(math.hypot(p['x']-q['x'],p['z']-q['z'])/20)
 chain=[u]+[add((p['x']+(q['x']-p['x'])*i/m,p['z']+(q['z']-p['z'])*i/m,0),True) for i in range(1,m)]+[v]
 newfaces.extend((j,k,w) for j,k in zip(chain,chain[1:]))
faces=newfaces
cnt=Counter(tuple(sorted((u,v))) for f in faces for u,v in zip(f,f[1:]+f[:1]))
nxt={v:u for f in faces for u,v in zip(f,f[1:]+f[:1]) if cnt[tuple(sorted((u,v)))]==1};rim=[min(nxt)]
while nxt[rim[-1]]!=rim[0]:rim.append(nxt[rim[-1]])
assert len(rim)==len(nxt)
# Original installer uses a center fan for bottom: verify star-shaped boundary.
center=[sum(points[i][k] for i in rim)/len(rim) for k in ('x','z')]
for u,v in zip(rim,rim[1:]+rim[:1]):
 p,q=points[u],points[v]; assert (q['x']-p['x'])*(center[1]-p['z'])-(q['z']-p['z'])*(center[0]-p['x'])>0,('non-star rim',u,v)
nn,rr=len(points),len(rim);closed=faces.copy()
for i,u in enumerate(rim):
 j=(i+1)%rr;v=rim[j];closed.extend(((u,v,nn+j),(u,nn+j,nn+i),(nn+i,nn+j,nn+rr)))
edges=Counter((u,v) for f in closed for u,v in zip(f,f[1:]+f[:1]));assert all(c==1 and edges[v,u]==1 for (u,v),c in edges.items())
assert nn+rr+1-len(edges)//2+len(closed)==2
Path(__file__).with_name('shape.json').write_text(json.dumps(dict(points=points,triangles=[i for f in faces for i in f],rim=rim),separators=(',',':'))+'\n')
print(f'{nn} top vertices; {len(faces)} top triangles; {rr} rim; {len(closed)} closed triangles; apex Y180')
