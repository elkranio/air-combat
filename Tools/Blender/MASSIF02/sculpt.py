"""MASSIF02: hand-directed steep buttress profiles for the east-facing flank.

Offline generation, standard library only.  X/Y/Z are Unity world coordinates.
The macro controls below describe broad signed masses in cross-section, not
separate overlapping props.  The back and ends only close the study volume.
"""
import argparse
import json
import math
import struct
from collections import Counter, defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
OUTPUT = ROOT / 'Resources/Blender/MASSIF02/Massif02_mesh.json'
# Hand-directed station profiles. Z, toe offset, first lip Y, second lip Y,
# high crest Y, near shoulder width, second shoulder width. Three unequal
# buttresses separated by deeper, irregular oblique saddles. No noise field.
CONTROLS = (
    (-155, -12, 100, 145, 190, 25, 36),
    (-128,   1, 115, 156, 204, 32, 38),
    (-106,  18, 147, 195, 231, 39, 49),
    ( -85,  24, 164, 213, 244, 44, 37),
    ( -65,  10, 133, 186, 218, 38, 42),
    ( -48, -12,  98, 147, 194, 19, 28),
    ( -30, -22,  97, 136, 184, 20, 28),
    ( -14,   0, 127, 175, 208, 33, 44),
    (   9,  28, 153, 191, 226, 49, 48),
    (  30,  17, 137, 182, 215, 43, 41),
    (  49, -10, 102, 143, 185, 24, 28),
    (  67, -16, 104, 151, 196, 25, 30),
    (  85,  13, 135, 192, 230, 34, 45),
    ( 102,  21, 148, 204, 236, 42, 42),
    ( 120,   2, 119, 170, 212, 34, 34),
    ( 137, -12, 105, 148, 191, 26, 30),
    ( 155, -19,  95, 137, 182, 23, 28),
)
# Substations add facets without adding random relief. Fixed Z and ordered X
# preserve a single-valued, non-self-intersecting heightfield.
STATIONS = tuple(sorted(set([p[0] for p in CONTROLS] +
    [(a[0]+b[0])/2 for a,b in zip(CONTROLS, CONTROLS[1:]) if b[0]-a[0]>=16])))
COLS = tuple(range(21))


def smooth(x):
    t = max(0.0,min(1.0,x))
    return t*t*(3-2*t)


def clamp(x,a,b):
    return max(a,min(b,x))


def station(z):
    for a,b in zip(CONTROLS,CONTROLS[1:]):
        if a[0]<=z<=b[0]:
            t=(z-a[0])/(b[0]-a[0])
            return tuple(x+(y-x)*t for x,y in zip(a[1:],b[1:]))
    raise ValueError(z)


def profile(z):
    offset,h1,h2,h3,w1,w2=station(z)
    toe=1150-.17*z+offset
    # Each steep riser has 7-12u horizontal run over 45-85u rise;
    # broad inclined shoulders separate the risers. Their widths and heights
    # are controlled independently along the ridge, not identical terraces.
    a=29.; b=a+w1; c=b+11.; d=c+w2; e=d+14.
    # Shoulder widths and lip heights vary along Z, so the interior and
    # outer shoulders do not repeat one constant parallel staircase.
    p=[(0,-22),(10,4),(20,30),(25,57),(29,91),
       (33,max(92,h1-14)),(a+10,h1),(a+10+w1*.48,h1+7),
       (b+10,h1+15),(c+10,h2-19),(c+15,h2),
       (c+15+w2*.45,h2+5),(d+15,h2+12),(e+15,h3-12),
       (e+23,h3),(e+36,h3-8),(e+58,h3-28),(e+83,h3-62),
       (e+111,73),(e+142,22),(e+174,-22)]
    assert len(p)==len(COLS) and all(a[0]<b[0] for a,b in zip(p,p[1:]))
    # Ends are buried ramps, not visible cut-off vertical end panels.
    end=smooth((155-abs(z))/42)
    return [(toe-d, -22+(h+22)*end) for d,h in p]

def f32(x):
    return struct.unpack('f',struct.pack('f',x))[0]


def point(x,y,z):
    return dict(x=f32(x),y=f32(y),z=f32(z))


def vector(p):
    return tuple(p[k] for k in 'xyz')


def sub(a,b):
    return tuple(x-y for x,y in zip(a,b))


def cross(a,b):
    return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])


def norm(a,b,c):
    return cross(sub(b,a),sub(c,a))


def dot(a,b):
    return sum(x*y for x,y in zip(a,b))


def edges(t):
    return ((t[0],t[1]),(t[1],t[2]),(t[2],t[0]))


def build():
    nr,nc=len(STATIONS),len(COLS)
    top=[]
    for r,z in enumerate(STATIONS):
        for c,(x,y) in enumerate(profile(z)):
            top.append(point(x,y,z-100))
    n=len(top)
    vertices=top+[point(p['x'],-112,p['z']) for p in top]
    faces=[]
    uv=[]
    def add(t,kind):
        ps=[vertices[i] for i in t]
        # Atlas tile 0 grass (upper-left), tile 1 rock (upper-right).
        # No high green ledges and no snow in this pure silhouette study.
        label=0 if kind=='top' and max(p['y'] for p in ps)<45 else 1
        faces.append(dict(a=t[0],b=t[1],c=t[2],slot=0,label=label))
        for p in ps:
            # Continuous atlas coordinates per vertex inside each label tile.
            u=.045+.40*clamp((p['x']-500)/800,0,1)+.5*label
            v=.545+.40*clamp((p['z']+255)/310,0,1)
            uv.append(dict(x=f32(u),y=f32(v)))
    for r in range(nr-1):
        for c in range(nc-1):
            a=r*nc+c;b=a+1;d=a+nc;e=d+1
            # Pick the shorter 3D diagonal with a small deterministic bias;
            # do not force a uniform diagonal staircase across the rock face.
            be=math.dist(vector(top[b]),vector(top[d]))
            ae=math.dist(vector(top[a]),vector(top[e]))
            ts=((a,b,d),(b,e,d)) if be<=ae*(1+.045*math.sin(r*2.7+c)) else ((a,b,e),(a,e,d))
            for t in ts: add(t,'top')
    top_count=len(faces)
    for f in faces[:top_count]:
        add((f['a']+n,f['c']+n,f['b']+n),'bottom')
    # The top oriented boundary is a->b along its first row and then +Z
    # along the back, reversed along the last row, then down the outer toe.
    rim=list(range(nc))+[r*nc+nc-1 for r in range(1,nr)]
    rim += [(nr-1)*nc+c for c in range(nc-2,-1,-1)]
    rim += [r*nc for r in range(nr-2,0,-1)]
    for a,b in zip(rim,rim[1:]+rim[:1]):
        add((b,a,a+n),'side');add((b,a+n,b+n),'side')
    return dict(version=1,vertices=vertices,faces=faces,cornerUV=uv,rim=rim),top_count,n


def validate(data,top_count,n):
    ps=[vector(p) for p in data['vertices']]
    ts=[tuple(f[k] for k in 'abc') for f in data['faces']]
    nc=len(COLS)
    assert len(set(ps))==len(ps)
    for r in range(len(STATIONS)):
        row=ps[r*nc:(r+1)*nc]
        assert all(a[0]>b[0] and a[2]==b[2] for a,b in zip(row,row[1:]))
    # Strictly ordered stations + strictly ordered X rows + upward top
    # triangles prove a single-valued, nonintersecting heightfield. The bottom
    # is the same projection at -112; sides close exactly along its rim.
    assert all(norm(*(ps[i] for i in t))[1]>0 for t in ts[:top_count])
    assert all(p[1]>-112 for p in ps[:n])
    assert all(ps[i][0]==ps[i+n][0] and ps[i][2]==ps[i+n][2] and ps[i+n][1]==-112 for i in range(n))
    counts=Counter(e for t in ts for e in edges(t))
    assert all(k==1 and counts[b,a]==1 for (a,b),k in counts.items())
    assert len(ps)-len(counts)//2+len(ts)==2
    volume=0
    for t in ts:
        a,b,c=(ps[i] for i in t)
        v=norm(a,b,c)
        assert dot(v,v)>1e-8
        volume+=dot(a,cross(b,c))/6
    assert volume>0
    for altitude in (78.,f32(78.001)):
        contour=defaultdict(set)
        for t,f in zip(ts,data['faces']):
            cut=[tuple(sorted((a,b))) for a,b in edges(t) if (ps[a][1]>altitude)!=(ps[b][1]>altitude)]
            if cut:
                assert len(cut)==2 and f['label']==1
                a,b=cut;contour[a].add(b);contour[b].add(a)
        assert contour and all(len(v)==2 for v in contour.values())
        visited=set();stack=[next(iter(contour))]
        while stack:
            a=stack.pop()
            if a not in visited:
                visited.add(a);stack.extend(contour[a]-visited)
        assert len(visited)==len(contour), 'disconnected flight section'
        print(f'Y{altitude:.3f}: one closed rock contour, {len(contour)} section edges')
    assert len(data['cornerUV'])==len(ts)*3
    for j,f in enumerate(data['faces']):
        for uv in data['cornerUV'][3*j:3*j+3]:
            assert .5*f['label']<uv['x']<.5*(f['label']+1) and .5<uv['y']<1
    print(f'MASSIF02: {len(ps)} welded vertices, {len(ts)} triangles, positive volume {volume:.0f}; crest Y{max(p[1] for p in ps):.1f}')


def main():
    p=argparse.ArgumentParser();p.add_argument('--output',type=Path,default=OUTPUT);a=p.parse_args()
    data,top,n=build();validate(data,top,n)
    a.output.parent.mkdir(parents=True,exist_ok=True)
    a.output.write_text(json.dumps(data,separators=(',',':'))+'\n',encoding='utf-8')
    print(a.output)
    # Report east-side boundary intersection at selected exact station rows.
    for z in (-85, -30, 9, 85):
        row=profile(z)
        hits=[x+(q-x)*(78-y)/(h-y) for (x,y),(q,h) in zip(row,row[1:]) if (y>78)!=(h>78)]
        print(f'Z{z-100:+}: east Y78 edge X{max(hits):.1f}; review X{max(hits)+30:.1f}')

if __name__=='__main__':main()
