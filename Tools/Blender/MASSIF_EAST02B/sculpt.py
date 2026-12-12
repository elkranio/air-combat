"""EAST02B: raised, thick inclined shoulders on the approved high escarpment.
Rebuild the same deterministic shell; compare directly with the EAST02 export.
No new crack geometry, painted shadows or global shape changes.
"""
import importlib.util
import json
import math
import sys
from pathlib import Path
sys.dont_write_bytecode=True
ROOT=Path(__file__).resolve().parents[3]
SOURCE=ROOT/'Resources/Blender/MASSIF_LAYOUT01/Layout_mesh.json'
OUTPUT=ROOT/'Resources/Blender/MASSIF_EAST02B/Layout_mesh.json'
spec=importlib.util.spec_from_file_location('layout01',ROOT/'Tools/Blender/MASSIF_LAYOUT01/sculpt.py')
b=importlib.util.module_from_spec(spec);spec.loader.exec_module(b)
COLS=14
# Row: signed outward toe movement; first cliff lip, sloping shoulder and
# second massive riser heights; their fractions of the distance to the body.
# Unequal large blocks, staggered cuts: no identical terraces or peaks.
# All untouched cross-section faces outside this local region stay exact.
PROFILES={
 # off, lower lip, shoulder back, upper lip, transverse fractions
 119:(0, 157,195,286, .12,.41,.69),
 120:(3, 142,168,282, .12,.43,.70),
 121:(12, 160,174,282, .09,.60,.77),
 122:(16, 179,190,303, .075,.66,.80),
 123:(10, 155,171,278, .14,.55,.73),
 124:(-3, 143,176,278, .21,.48,.74),
 125:(-13, 118,151,248, .29,.56,.81),
 126:(-15, 126,164,258, .30,.58,.82),
 127:(-5, 139,164,260, .14,.48,.73),
 128:(11, 132,150,242, .075,.59,.75),
 129:(14, 153,164,270, .065,.67,.80),
 130:(7, 147,165,255, .11,.56,.73),
 131:(-8, 151,181,292, .21,.51,.76),
 132:(-16, 119,151,244, .31,.60,.83),
 133:(-8, 135,160,262, .22,.53,.78),
 134:(8, 140,153,232, .10,.52,.70),
 135:(12, 157,166,264, .08,.64,.78),
 136:(7, 177,190,282, .12,.57,.75),
 137:(-2, 155,192,292, .19,.48,.74),
 138:(0, 150,192,285, .15,.43,.69),
}
# Upper shoulder terminates at the midpoint between upper lip and backbone.
# Zero near connecting rows; these ledges do not form a continuous horizontal band.
UPPER={120:.25,121:.85,122:.95,123:.65,124:.15,127:.3,128:.8,129:.9,130:.5,134:.45,135:.9,136:.55}

# Signed subdivision heights: art-directed secondary breaks in the shoulder,
# not random noise or a second set of long parallel terrace edges.
DETAIL={120:2,121:7,122:-5,123:5,124:-6,125:-4,126:3,127:5,128:-5,129:7,130:-4,131:4,132:-3,133:5,134:-4,135:6,136:-4,137:3}

def ids(f):return tuple(f[k] for k in 'abc')
def key(a,c):return tuple(sorted((a,c)))
def crossing(v,f):
    yy=[v[i]['y'] for i in ids(f)]
    return any(min(yy)<=y<=max(yy) for y in (78.,b.f32(78.001)))
def sig(v,faces):return [tuple(b.xyz(v[i]) for i in ids(f)) for f in faces if crossing(v,f)]
def local(f):return any(119<=i//COLS<=138 and i%COLS<=6 for i in ids(f))
def build():
    original,nt,n,st=b.build()
    if json.loads(SOURCE.read_text(encoding='utf-8-sig'))!=original:
        raise RuntimeError('Installed layout export differs from source generator')
    old=original['vertices'];top=[v.copy() for v in old[:n]];faces=original['faces'][:nt]
    frozen=set(original['rim'])
    for f in faces:
        if crossing(old,f):frozen.update(ids(f))
    # Broad high backbone across the whole accepted layout. It is an unfinished
    # backdrop, not a series of independently sculpted peaks. Keep all existing
    # flight-plane vertices and buried toes unchanged outside the local study.
    for r,(_,_,_,_,h) in enumerate(st):
        crest=390.+.35*(h-180.)
        levels={4:155.+.2*(h-180),5:210.+.25*(h-180),6:310.+.3*(h-180),7:crest,8:crest-8.,9:crest-53.,10:215.+.2*(h-180)}
        for c,y in levels.items():
            i=r*COLS+c
            if i not in frozen and old[i]['y']>78.001:
                p=top[i];top[i]=b.p(p['x'],max(y,p['y']),p['z'])
    # Real external blocks: move the entire near-flight bank by a bounded amount,
    # not just the hidden roof. Shape the steep faces directly below each shoulder.
    for r,(off,y1,y2,y3,u1,u2,u3) in PROFILES.items():
        a=old[r*COLS+3];d=old[r*COLS+7]
        dx,dz=a['x']-d['x'],a['z']-d['z'];length=math.hypot(dx,dz)
        dx,dz=dx/length,dz/length
        for c in range(4):
            i=r*COLS+c;p=old[i]
            top[i]=b.p(p['x']+off*dx,p['y'],p['z']+off*dz)
        a=top[r*COLS+3];d=top[r*COLS+7]
        for c,u,y in ((4,u1,y1),(5,u2,y2),(6,u3,y3)):
            i=r*COLS+c
            if i in frozen:raise RuntimeError('unexpected flight vertex in upper art strip')
            top[i]=b.p(a['x']+(d['x']-a['x'])*u,y,a['z']+(d['z']-a['z'])*u)
    # Conforming splits on the visible upper faces. Flight-section edges are
    # excluded, so collision does not depend on detail triangulation.
    forbidden={key(a,c) for f in faces if crossing(top,f) for a,c in b.edges(ids(f))}
    selected=set()
    for f in faces:
        for a,c in b.edges(ids(f)):
            ra,ca=divmod(a,COLS);rc,cc=divmod(c,COLS)
            if 119<=ra<=138 and 119<=rc<=138 and 3<=ca<=7 and 3<=cc<=7 and key(a,c) not in forbidden:
                selected.add(key(a,c))
    mids={}
    for a,c in sorted(selected):
        pa,pc=top[a],top[c];r=(a//COLS+c//COLS)/2;col=(a%COLS+c%COLS)/2
        dy=0.
        if 3.5<=col<=6.5:
            dy=(DETAIL.get(math.floor(r),0)+DETAIL.get(math.ceil(r),0))/2
            if a//COLS!=c//COLS and a%COLS!=c%COLS:dy*=-.6
            dy*=.45
        if col==6.5 and {a%COLS,c%COLS}=={6,7}:
            lip=pa if a%COLS==6 else pc
            strength=(UPPER.get(a//COLS,0)+UPPER.get(c//COLS,0))/2
            dy+=strength*(lip['y']+7-(pa['y']+pc['y'])/2)
        mids[a,c]=len(top)
        top.append(b.p((pa['x']+pc['x'])/2,(pa['y']+pc['y'])/2+dy,(pa['z']+pc['z'])/2))
    tris=[]
    for f in faces:
        a,c,d=ids(f);ab=mids.get(key(a,c));bc=mids.get(key(c,d));ca=mids.get(key(d,a))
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
    # The unmodified flight faces must still match by exact positions.
    outside=[f for f in faces if not local(f) and crossing(old,f)]
    assert all(all(top[i]==old[i] for i in ids(f)) for f in outside)
    assert all(top[i]==old[i] for i in frozen if not(119<=i//COLS<=138 and i%COLS<4))
    assert max(v['y'] for v in verts)>390
    prev=json.loads((ROOT/'Resources/Blender/MASSIF_EAST02/Layout_mesh.json').read_text(encoding='utf-8-sig'))
    assert sig(verts,fs)==sig(prev['vertices'],prev['faces']), 'EAST02 flight geometry changed'
    assert len(verts)==len(prev['vertices']) and len(fs)==len(prev['faces'])
    assert [(ids(f),f['label']) for f in fs]==[(ids(f),f['label']) for f in prev['faces']]
    assert max(v['y'] for v in verts)==max(v['y'] for v in prev['vertices'])
    print('EAST02B: exact flight triangle positions and topology retained; changed vertices:',sum(p!=q for p,q in zip(verts,prev['vertices'])))
    print(f'MASSIF_EAST02B: {len(mids)} new top vertices, {len(outside)} unchanged nonlocal flight faces; high backbone; local toe offsets -16..+16u')
    return result

def main():
    result=build();OUTPUT.parent.mkdir(parents=True,exist_ok=True)
    OUTPUT.write_text(json.dumps(result,separators=(',',':'))+'\n',encoding='utf-8');print(OUTPUT)
if __name__=='__main__':main()
