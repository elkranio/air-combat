"""One world-oriented exterior sculpt on the east leg of MASSIF_LAYOUT01.
No terrain layout change: retain the original flight-plane triangles, all rim
vertices and all other top faces. Build a single closed paired loft.
"""
import importlib.util
import json
from pathlib import Path
from collections import defaultdict
import math

ROOT=Path(__file__).resolve().parents[3]
BASE=ROOT/'Tools/Blender/MASSIF_LAYOUT01/sculpt.py'
SOURCE=ROOT/'Resources/Blender/MASSIF_LAYOUT01/Layout_mesh.json'
OUTPUT=ROOT/'Resources/Blender/MASSIF_EAST01/Layout_mesh.json'
spec=importlib.util.spec_from_file_location('layout01',BASE)
b=importlib.util.module_from_spec(spec);spec.loader.exec_module(b)
COLS=14
# Row (north to south), three intermediate shelf fractions measured from the
# locked flight-side shoulder c3 toward crest c7; heights c4,c5,c6,c7.
# Each cut has a wide asymmetric mouth, one steep cheek and an oblique exit.
# Deliberate sharp piecewise planes; no smoothing or random displacement.
PROFILES={
  121:((.08,.32,.61),(129,140,165,184)),
  122:((.065,.26,.56),(149,151,179,194)),
  123:((.065,.29,.64),(156,158,185,203)),
  124:((.10,.33,.68),(148,153,180,201)),
  125:((.17,.43,.72),(130,145,163,190)),
  126:((.32,.56,.82),(99,111,135,156)),
  127:((.23,.49,.79),(109,123,145,171)),
  128:((.09,.31,.64),(148,157,175,195)),
  129:((.065,.24,.53),(160,162,183,206)),
  130:((.085,.30,.62),(150,157,181,201)),
  131:((.25,.51,.77),(111,126,150,178)),
  132:((.34,.59,.83),(98,108,134,157)),
  133:((.13,.37,.69),(127,142,163,188)),
  134:((.07,.26,.58),(151,153,180,204)),
  135:((.09,.33,.67),(147,155,177,200)),
  136:((.18,.43,.73),(125,143,169,194)),
  137:((.12,.35,.64),(132,148,174,195)),
}
# Signed local secondary facets on newly split shoulder edges. Not stochastic.
# The dominant planes remain large, with more compact transition facets.
BIAS={122:3,123:-4,124:3,125:-2,126:-5,127:3,128:4,129:-3,130:4,131:-3,132:-4,133:3,134:4,135:-3,136:2}

def ids(f): return tuple(f[k] for k in 'abc')
def xyz(p):return b.xyz(p)
def key(a,c):return tuple(sorted((a,c)))
def crossing(v,f):
    yy=[v[i]['y'] for i in ids(f)]
    return any(min(yy)<=y<=max(yy) for y in (78.,b.f32(78.001)))
def section_signature(v,faces):
    return [tuple(xyz(v[i]) for i in ids(f)) for f in faces if crossing(v,f)]

def make():
    original,nt,n,st=b.build()
    b.validate(original,nt,n)
    if not SOURCE.is_file():raise RuntimeError('Missing installed layout export; generate MASSIF_LAYOUT01 first')
    on_disk=json.loads(SOURCE.read_text(encoding='utf-8-sig'))
    if on_disk!=original:raise RuntimeError('MASSIF_LAYOUT01 export differs from expected source; no overwrite')
    old=original['vertices'];top=[v.copy() for v in old[:n]];faces=original['faces'][:nt]
    frozen=set(original['rim'])
    for f in faces:
        if crossing(old,f):frozen.update(ids(f))
    for r,(fractions,ys) in PROFILES.items():
        a=top[r*COLS+3];d=top[r*COLS+7]
        # The boundary-facing columns remain in ordered XZ. The large crest
        # does not drift in plan; individual shoulders retract independently.
        for c,(u,y) in enumerate(zip((*fractions,1.),ys),4):
            i=r*COLS+c
            if i in frozen:raise RuntimeError(f'Unexpected flight-plane vertex {r}/{c}')
            top[i]=b.p(a['x']+(d['x']-a['x'])*u,y,a['z']+(d['z']-a['z'])*u)
    # Split only local upper edges, including any neighbor sharing such edge.
    # Exact original section faces remain byte-for-coordinate identical.
    forbidden={key(a,c) for f in faces if crossing(old,f) for a,c in b.edges(ids(f))}
    selected=set()
    for f in faces:
        for a,c in b.edges(ids(f)):
            ra,ca=divmod(a,COLS);rc,cc=divmod(c,COLS)
            if 121<=ra<=137 and 121<=rc<=137 and 4<=ca<=7 and 4<=cc<=7 and key(a,c) not in forbidden:
                selected.add(key(a,c))
    mids={}
    for a,c in sorted(selected):
        pa,pc=top[a],top[c];r=(a//COLS+c//COLS)/2;col=(a%COLS+c%COLS)/2
        dy=0
        # Small broad angular breaks confined to shoulders (not a mosaic).
        if 4.5<=col<=6.5:
            dy=(BIAS.get(math.floor(r),0)+BIAS.get(math.ceil(r),0))/2
            if a//COLS!=c//COLS and a%COLS!=c%COLS:dy*=-.75
        mids[a,c]=len(top)
        top.append(b.p((pa['x']+pc['x'])/2,(pa['y']+pc['y'])/2+dy,(pa['z']+pc['z'])/2))
    tris=[]
    for f in faces:
        a,c,d=ids(f);ab=mids.get(key(a,c));bc=mids.get(key(c,d));ca=mids.get(key(d,a))
        # cyclically rotate to a canonical split arrangement, preserving winding
        nn=sum(x is not None for x in (ab,bc,ca))
        if nn==0:out=[(a,c,d)]
        elif nn==3:out=[(a,ab,ca),(ab,c,bc),(ca,bc,d),(ab,bc,ca)]
        elif nn==1:
            while ab is None:a,c,d=c,d,a;ab,bc,ca=bc,ca,ab
            out=[(a,ab,d),(ab,c,d)]
        else:
            while ca is not None:a,c,d=c,d,a;ab,bc,ca=bc,ca,ab
            out=[(a,ab,d),(ab,bc,d),(ab,c,bc)]
        tris.extend((t,f['label']) for t in out)
    half=len(top);verts=top+[b.p(v['x'],-120,v['z']) for v in top];fs=[];uv=[]
    def add(t,label):
        fs.append(dict(a=t[0],b=t[1],c=t[2],slot=0,label=label))
        for i in t:
            v=verts[i];uv.append(dict(x=b.f32(.045+.40*((v['x']+1100)/3300)+.5*label),y=b.f32(.545+.40*((v['z']+1800)/4500))))
    for t,label in tris:add(t,label)
    for (a,c,d),label in tris:add((a+half,d+half,c+half),1)
    rim=original['rim']
    for a,c in b.edges(rim):add((a,c,a+half),1);add((c,c+half,a+half),1)
    result=dict(version=1,vertices=verts,faces=fs,cornerUV=uv,rim=rim)
    b.validate(result,len(tris),half)
    assert section_signature(old,original['faces'])==section_signature(verts,fs),'flight crossing faces changed'
    assert all(top[i]==old[i] for i in frozen)
    assert max(v['y'] for v in verts)==max(v['y'] for v in old)
    # Original top faces outside the edited rows/columns remain identical,
    # including their UVs; split neighbors are confined to the same patch.
    print(f'MASSIF_EAST01: {sum(a!=c for a,c in zip(top[:n],old[:n]))} original vertices moved, {len(mids)} new top vertices; identical Y78 / Y78.001 crossing triangles')
    return result

def main():
    result=make();OUTPUT.parent.mkdir(parents=True,exist_ok=True)
    OUTPUT.write_text(json.dumps(result,separators=(',',':'))+'\n',encoding='utf-8');print(OUTPUT)
if __name__=='__main__':main()
