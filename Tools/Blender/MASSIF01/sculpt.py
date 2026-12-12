"""MASSIF01: independent heightfield solid, authored for a single east-facing flank.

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
OUTPUT = ROOT / 'Resources/Blender/MASSIF01/Massif01_mesh.json'
COLS = (0, 13, 27, 43, 61, 80, 102, 127, 154, 183, 215, 249, 285, 324, 366, 410, 485)
HEIGHTS = (-22, 8, 35, 62, 91, 121, 152, 184, 217, 250, 283, 317, 350, 381, 409, 435, 446)
# Uneven longitudinal stations. Z is held constant within each row, so a
# monotone X cross-section is a rigorous non-overlap certificate in XZ.
STATIONS = (-330,-309,-286,-266,-244,-227,-208,-189,-173,-153,-135,-117,
            -100,-81,-62,-42,-23,-5,13,31,51,70,89,109,129,148,167,
            186,205,225,247,269,290,311,330)
# (lower center Z, upper center Z, lower Y, upper Y, unequal widths,
#  X displacement). Broad downhill spurs, two shorter shoulders and a
#  deep diagonal gully, all connected to the base surface.
#  Each feature has a different slope, extent and cross-sectional asymmetry.
MASSES = (
    (-154,-247, 25,392, 56,105, 58),
    (  48, -45, 37,444, 93, 51, 72),
    ( 247, 119, 18,335, 48, 77, 52),
    ( -72,-102, 57,272, 39, 67,-48),
    ( 166,  95, 74,380, 37, 56,-39),
    (-210,-244, 22,165, 49, 35, 23),
    ( 105,  40, 35,174, 60, 33, 25),
)


def smooth(x):
    t = max(0.0,min(1.0,x))
    return t*t*(3-2*t)


def clamp(x,a,b):
    return max(a,min(b,x))


def macro(z,y):
    total = 0.0
    for a,b,lo,hi,wl,wr,amplitude in MASSES:
        t = (y-lo)/(hi-lo)
        if not 0<t<1:
            continue
        center = a+(b-a)*t
        # Triangular, asymmetric lateral profile with a broad foot.
        width = (wl if z<center else wr)*(1.12-.32*t)
        side = max(0.0,1.0-abs(z-center)/width)
        envelope = smooth(t/.22)*smooth((1-t)/.30)
        total += amplitude*side*envelope
    return total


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
        # The outer toe follows a slightly diagonal natural line. Ends taper
        # outside the useful central review run; they are not final mountain art.
        end = smooth((330-abs(z))/93)
        toe = 1150-.28*z + 8*math.sin(z/74) + 4*math.sin(z/31)
        width = .58+.42*end
        for c,(d,h) in enumerate(zip(COLS,HEIGHTS)):
            y = -22+(h+22)*(.085+.915*end)
            if 0<c<nc-1:
                # Restrained deterministic, nonperiodic facet offsets. The
                # large forms come from MASSES; this is only tessellation relief.
                y += end*(3.7*math.sin(r*1.83+c*2.39)+2.4*math.sin(r*.81-c*1.22))*smooth(c/3)
            x = toe-width*d + end*macro(z,h)
            if 0<c<nc-1:
                x += end*2.8*math.sin(r*2.39+c*1.61)*smooth(c/4)
                # A nonfolding profile. Never move a vertex across its adjacent
                # column; the bounded taper retains a valid single surface.
                x = min(x,top[-1]['x']-5.0)
            if c==nc-1:
                x = min(x,top[-1]['x']-35.0)
            top.append(point(x,y,z-100))
    n=len(top)
    vertices=top+[point(p['x'],-112,p['z']) for p in top]
    faces=[]
    uv=[]
    def add(t,kind):
        ps=[vertices[i] for i in t]
        # Atlas tile 0 grass (upper-left), tile 1 rock (upper-right).
        # No high green ledges and no snow in this pure silhouette study.
        label=0 if kind=='top' and max(p['y'] for p in ps)<59 else 1
        faces.append(dict(a=t[0],b=t[1],c=t[2],slot=0,label=label))
        for p in ps:
            # Continuous atlas coordinates per vertex inside each label tile.
            u=.045+.40*clamp((p['x']-500)/800,0,1)+.5*label
            v=.545+.40*clamp((p['z']+430)/660,0,1)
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
    print(f'MASSIF01: {len(ps)} welded vertices, {len(ts)} triangles, positive volume {volume:.0f}; crest Y{max(p[1] for p in ps):.1f}')


def main():
    p=argparse.ArgumentParser();p.add_argument('--output',type=Path,default=OUTPUT);a=p.parse_args()
    data,top,n=build();validate(data,top,n)
    a.output.parent.mkdir(parents=True,exist_ok=True)
    a.output.write_text(json.dumps(data,separators=(',',':'))+'\n',encoding='utf-8')
    print(a.output)

if __name__=='__main__':main()
