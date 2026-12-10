"""ROCK03C G1 secondary relief; run from repo root. No runtime mesh generation."""
import importlib.util, json, math, random
from collections import Counter
from pathlib import Path
import numpy as np
spec=importlib.util.spec_from_file_location('b3',Path(__file__).with_name('ROCK03B3_Generate.py'))
b3=importlib.util.module_from_spec(spec); spec.loader.exec_module(b3)
TAU=b3.TAU

def build(variant,side):
    rng=random.Random(920+side*13)
    # The buttresses are actual large-scale depth changes, not surface noise.
    # Station pattern deliberately groups three or four close structural edges
    # around a buttress and leaves a wide calm plane between clusters.
    count=36
    spans=np.array([rng.uniform(.65,1.35) for _ in range(count)])
    starts=np.r_[0,np.cumsum(spans)]/spans.sum()*TAU
    stations=[]
    for i in range(count):
        a,b=starts[i:i+2]; power=rng.uniform(.65,1.25)
        peak=rng.uniform(.20,.39); end=rng.uniform(.58,.82)
        # (angle, buttress strength, local cut, height phase)
        for f,v in [(0,-.40),(peak*.55,.26),(peak,1),(end,.22)]:
            stations.append((a+(b-a)*f,v*power,i))
    pts=[]; faces=[]; profile=7
    amp=9 if variant==1 else 15
    phase=side*.73
    for t,rib,i in stations:
        broad=4.5*math.sin(7*t+phase)+3*math.sin(13*t-phase)
        # Positive depth moves away from the flight corridor on both sides.
        # A forward face is a negative offset; retreating planes positive.
        core=-amp*rib
        h=b3.crest(t,side)+7*math.sin(9*t+phase)+4*math.sin(17*t-phase)+3*rib
        f=(14 if variant==1 else 22)+broad*.50+core*.72
        top=(34 if variant==1 else 42)+broad*.65+core*.58
        # Structural creases shear diagonally; intermediate knots occur at
        # differing heights and share a coherent broad rock profile, not a ledge.
        lean=.014+.012*math.sin(5*t+phase)+.006*math.sin(11*t-phase)
        u=.28+.105*math.sin(8*t+phase)+.045*math.sin(19*t)
        v=.69+.09*math.sin(11*t-phase)+.04*math.sin(23*t)
        # Vary depth over height. Adjacent columns share the large buttress;
        # no independent per-vertex random offsets, horizontal bands or pin at Y78.
        middle=core*.38+3.0*math.sin(9*t+phase)
        upper=core*.25-2.5*math.sin(7*t-phase)
        def p(angle,d,y):
            c=b3.center(angle); x,z=c+c/np.linalg.norm(c)*(side*(b3.gap(angle)+d))
            return [float(x),float(y),float(z)]
        pts += [p(t,f,.35),p(t+lean*u,f+(top-f)*u+middle,h*u),
                p(t+lean*v,f+(top-f)*v+upper,h*v),p(t+lean,top,h),
                p(t+lean*.7,max(top+23,b3.width(t,side)*.70),h*(.57+.09*math.sin(6*t+phase))),
                p(t,b3.width(t,side),-4),p(t,f,-4)]
    n=len(stations)
    for i in range(n):
        t=stations[i][0]
        for j in range(profile):
            a=i*profile+j;b=((i+1)%n)*profile+j;c=((i+1)%n)*profile+(j+1)%profile;d=i*profile+(j+1)%profile
            # Same palette as F1, no deliberately dark strip at ground.
            slot=1 if j<=3 else 0
            if j<3 and math.sin(9*t+side)+.4*math.sin(19*t)>1:slot=2
            # Alternate along structural grain rather than global checkerboard.
            if (i%4 in (0,1)) ^ (j==1): faces += [(a,b,d,slot,0),(b,c,d,slot,0)]
            else: faces += [(a,b,c,slot,0),(a,c,d,slot,0)]
    pts=np.round(np.array(pts),5)
    # Validate exactly the quantized mesh; closed and consistently oriented.
    volume=sum(np.dot(pts[a],np.cross(pts[b],pts[c]))/6 for a,b,c,_,_ in faces)
    if volume<0:faces=[(a,c,b,s,k) for a,b,c,s,k in faces]
    edges=Counter(); orientation=Counter(); volume=0
    for a,b,c,s,k in faces:
        assert np.linalg.norm(np.cross(pts[b]-pts[a],pts[c]-pts[a]))>1e-4
        volume+=np.dot(pts[a],np.cross(pts[b],pts[c]))/6
        for x,y in [(a,b),(b,c),(c,a)]:
            key=tuple(sorted((x,y)));edges[key]+=1;orientation[key]+=1 if x<y else -1
    assert volume>0 and all(n==2 for n in edges.values()) and all(n==0 for n in orientation.values())
    return pts,faces

if __name__=='__main__':
    data=[]
    for variant in (1,2):
        pair=[build(variant,s) for s in (-1,1)]
        print('G1'+('A' if variant==1 else 'B'), 'triangles',sum(len(f) for _,f in pair))
        for y in (.001,30.001,55.001,78.001,100.001):
            # Original validator demands flight-level clearance above ground.
            # Validate extra heights for a continuous non-overlapping wall.
            b3.validate(pair,y)
        for pts,faces in pair:
            data.append({'points':[{'x':float(x),'y':float(y),'z':float(z)} for x,y,z in pts], 'faces':[int(n) for f in faces for n in f]})
    dest=Path('Assets/_Project/Editor/ROCK03C_Geometry.json')
    dest.write_text(json.dumps({'walls':data},separators=(',',':'))+'\n')
    print(dest)
