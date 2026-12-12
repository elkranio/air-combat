"""EAST02C: accepted EAST02 wall, high shoulders and restrained folded facets.
Derive from EAST02, not rejected EAST02B. No changes to the flight section.
"""
import importlib.util
import json
import math
import sys
from collections import defaultdict
from pathlib import Path
sys.dont_write_bytecode=True
ROOT=Path(__file__).resolve().parents[3]
SOURCE=ROOT/'Resources/Blender/MASSIF_EAST02/Layout_mesh.json'
OUTPUT=ROOT/'Resources/Blender/MASSIF_EAST02C/Layout_mesh.json'
spec=importlib.util.spec_from_file_location('east02',ROOT/'Tools/Blender/MASSIF_EAST02/sculpt.py')
e=importlib.util.module_from_spec(spec);spec.loader.exec_module(e)
b=e.b
COLS=e.COLS
UPPER=267.
# Only a few upper ledges, different heights and lengths. A ledge is formed
# by an existing thick bank into the high body, not by a detached slab.
# Strengths by station; the split edge from column 6 to 7 supplies the back.
SHOULDERS={120:.30,121:.78,122:.92,123:.60,124:.18,
           127:.22,128:.82,129:.90,130:.62,131:.18,
           134:.35,135:.86,136:.75,137:.24}
# Discrete, intentionally sparse folded facet edges, using existing mids.
# These are not another set of terraces or a per-vertex random field.
FOLDS={(120,3):1.4,(122,3):-1.9,(124,4):1.6,(127,3):1.8,
       (129,3):-1.8,(130,4):1.5,(134,3):1.7,(136,4):-1.6}

def ids(f):return tuple(f[k] for k in 'abc')
def lerp(a,c,t):return tuple(x+(y-x)*t for x,y in zip(a,c))
def orient(a,c,d):return b.cross(b.sub(c,a),b.sub(d,a))[1]
def mid_index(original,prev,n,nt):
    faces=original['faces'][:nt];v=prev['vertices']
    forbidden={e.key(a,c) for f in faces if e.crossing(v,f) for a,c in b.edges(ids(f))}
    selected=set()
    for f in faces:
        for a,c in b.edges(ids(f)):
            ra,ca=divmod(a,COLS);rc,cc=divmod(c,COLS)
            if 119<=ra<=138 and 119<=rc<=138 and 3<=ca<=7 and 3<=cc<=7 and e.key(a,c) not in forbidden:
                selected.add(e.key(a,c))
    result={k:n+i for i,k in enumerate(sorted(selected))}
    assert n+len(result)==len(v)//2
    for (a,c),i in result.items():
        assert abs(v[i]['x']-(v[a]['x']+v[c]['x'])/2)<.0002
        assert abs(v[i]['z']-(v[a]['z']+v[c]['z'])/2)<.0002
    return result

def build():
    prev=json.loads(SOURCE.read_text(encoding='utf-8-sig'))
    # Check that this really is the approved source, not a local variant.
    assert prev==e.build(),'EAST02 source does not match generator'
    original,nt,n,st=b.build();half=len(prev['vertices'])//2
    old=prev['vertices'];top=[v.copy() for v in old[:half]]
    faces=prev['faces'];topcount=next(i for i,f in enumerate(faces) if max(ids(f))>=half)
    mids=mid_index(original,prev,n,nt)
    frozen=set(prev['rim'])
    for f in faces:
        if e.crossing(old,f):frozen.update(ids(f))
    # Keep every coarse vertex and all bank geometry from EAST02. Widen selected
    # high shoulders by lowering only their existing middle edge, with the
    # front lip and crest fixed. No depression or major slope below Y267.
    high=set()
    for (a,c),i in mids.items():
        if i in frozen or {a%COLS,c%COLS}!={6,7}:continue
        lip=a if a%COLS==6 else c
        if min(old[a]['y'],old[c]['y'],old[i]['y'])<UPPER:continue
        strength=(SHOULDERS.get(a//COLS,0)+SHOULDERS.get(c//COLS,0))/2
        if not strength:continue
        # Midpoint remains on the original XZ edge; its shallower riser is
        # entirely above the upper-third threshold. No material trickery.
        rise=9.+.12*abs(old[a]['y']-old[c]['y'])
        target=max(UPPER,old[lip]['y']+rise)
        yy=old[i]['y']+strength*min(0.,target-old[i]['y'])
        if old[i]['y']-yy>.1:
            top[i]=b.p(old[i]['x'],yy,old[i]['z']);high.add(i)
    # Fold existing edge mids gently in XZ, not by dragging the coarse wall.
    # Only one sparse family of diagonal edges, above Y110 and below the high
    # shoulder. Adaptive cap protects the slender projection of a steep face.
    adj=defaultdict(list)
    for f in faces[:topcount]:
        t=ids(f)
        for i in t:adj[i].append(t)
    folded=set()
    for (a,c),i in mids.items():
        ra,ca=divmod(a,COLS);rc,cc=divmod(c,COLS)
        if i in frozen or ra==rc or ca==cc:continue
        strength=FOLDS.get((min(ra,rc),min(ca,cc)))
        if strength is None or old[i]['y']<125 or min(old[a]['y'],old[c]['y'])<=78.001 or max(old[a]['y'],old[c]['y'])>UPPER:continue
        r=min(ra,rc);front=b.xyz(old[r*COLS+3]);back=b.xyz(old[r*COLS+7]);dx=front[0]-back[0];dz=front[2]-back[2];l=math.hypot(dx,dz)
        orig=b.xyz(old[i]);step=strength
        while abs(step)>.15:
            candidate=b.p(orig[0]+step*dx/l,orig[1],orig[2]+step*dz/l)
            top[i]=candidate
            # Never collapse the XZ triangle or create a knife-edge face.
            if all(orient(*(b.xyz(top[j]) for j in t))>=.65*orient(*(b.xyz(old[j]) for j in t)) for t in adj[i]):
                folded.add(i);break
            top[i]=old[i].copy();step*=.5
    assert high and folded,(len(high),len(folded))
    verts=top+[b.p(v['x'],-120,v['z']) for v in top]
    result={**prev,'vertices':verts,'cornerUV':[uv.copy() for uv in prev['cornerUV']]}
    # Keep the existing atlas mapping exactly except at moved XZ points.
    for k,f in enumerate(faces):
        for j,i in enumerate(ids(f)):
            if i%half not in folded:continue
            v=verts[i];result['cornerUV'][3*k+j]=dict(x=b.f32(.045+.40*((v['x']+1100)/3300)+.5*f['label']),y=b.f32(.545+.40*((v['z']+1800)/4500)))
    assert e.sig(verts,faces)==e.sig(old,faces),'flight geometry changed'
    assert all(verts[i]==old[i] for i in frozen)
    assert all(verts[i]==old[i] for i in range(n)),'coarse wall changed'
    assert all(top[i]['y']==old[i]['y'] for i in range(half) if old[i]['y']<UPPER)
    assert all(verts[i]==old[i] for i in range(half) if i not in high|folded)
    assert max(v['y'] for v in verts)==max(v['y'] for v in old)
    b.validate(result,topcount,half)
    print(f'EAST02C: {len(high)} high shoulder mids (Y267+), {len(folded)} small facet folds; exact coarse wall and Y78 retained')
    print('Maximum high shoulder height change:',round(max(old[i]['y']-top[i]['y'] for i in high),2))
    print('Maximum facet displacement:',round(max(math.dist(b.xyz(old[i]),b.xyz(top[i])) for i in folded),2))
    return result

def main():
    result=build();OUTPUT.parent.mkdir(parents=True,exist_ok=True)
    OUTPUT.write_text(json.dumps(result,separators=(',',':'))+'\n',encoding='utf-8');print(OUTPUT)
if __name__=='__main__':main()
