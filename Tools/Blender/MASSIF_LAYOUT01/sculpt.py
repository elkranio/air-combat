"""M01 MASSIF_LAYOUT01: rough asymmetric inverted-U separator, Unity world X/Y/Z.
One continuous closed loft, not a chain of overlapping proxies. Stdlib only.
Control stations are design choices, not a claim about the live scene's routes.
"""
import argparse
import math
import json
from collections import Counter, defaultdict
from pathlib import Path
import struct
ROOT=Path(__file__).resolve().parents[3]
OUTPUT=ROOT/'Resources/Blender/MASSIF_LAYOUT01/Layout_mesh.json'
# X,Z, outer half width, inner half width, crest. Start south-west, travel
# north around the asymmetric crown, then south-east. Both ends beyond bounds.
CONTROLS=[
 (-265,-1640,110,130,165),(-265,-1360,112,130,176),
 (-305,-1110,128,110,190),(-260,-870,116,124,170),
 (-180,-665,108,115,180),(10,-430,132,142,205),
 (130,-210,110,100,172),(155,55,120,125,183),
 (150,270,99,110,170),(325,480,118,131,197),
 (465,690,130,110,186),(475,900,104,96,173),
 (485,1060,116,86,199),(590,1200,120,76,205),
 (750,1250,132,80,210),(885,1180,114,80,192),
 (927,1000,103,101,179),(910,785,120,124,193),
 (1000,575,116,130,205),(1130,400,128,110,184),
 (1140,155,108,118,174),(1115,-110,104,125,186),
 (1190,-320,133,126,207),(1285,-500,123,105,182),
 (1290,-710,103,118,169),(1400,-935,128,134,196),
 (1430,-1145,110,128,182),(1429,-1390,112,126,173),
 (1425,-1640,115,130,182)]

def f32(x):return struct.unpack('f',struct.pack('f',x))[0]
def mix(a,b,t):return tuple(x+(y-x)*t for x,y in zip(a,b))
def smooth_path(src):
    # Round major joints only; long straight spans are retained. The final
    # topology is checked independently; never accept an inward folded strip.
    a=src
    for _ in range(2):
        a=[a[0]]+[p for x,y in zip(a,a[1:]) for p in (mix(x,y,.25),mix(x,y,.75))]+[a[-1]]
    return a

def stations():
    a=smooth_path(CONTROLS);d=[0.]
    for x,y in zip(a,a[1:]):d.append(d[-1]+math.dist(x[:2],y[:2]))
    n=math.ceil(d[-1]/35.);res=[];j=0
    for i in range(n+1):
        target=d[-1]*i/n
        while j<len(d)-2 and d[j+1]<target:j+=1
        res.append(mix(a[j],a[j+1],(target-d[j])/(d[j+1]-d[j])))
    return res

def p(x,y,z):return dict(x=f32(x),y=f32(y),z=f32(z))
def xyz(p):return tuple(p[k] for k in 'xyz')
def sub(a,b):return tuple(x-y for x,y in zip(a,b))
def cross(a,b):return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def dot(a,b):return sum(x*y for x,y in zip(a,b))
def edges(t):return zip(t,t[1:]+t[:1])
# Fraction of the outer/inner width measured from crest. Different geometry
# on the two sides. Upper broad planes deliberate at layout stage.
OUT=[(1,-55),(.90,9),(.84,55),(.81,94),(.77,137),(.58,147),(.35,183),(0,210)]
IN=[(.30,184),(.55,155),(.74,114),(.82,65),(.91,15),(1,-55)]

def build():
    st=stations();nc=len(OUT)+len(IN);top=[]
    for i,(x,z,ow,iw,h) in enumerate(st):
        a=st[max(0,i-1)];b=st[min(len(st)-1,i+1)];dx,dz=b[0]-a[0],b[1]-a[1];l=math.hypot(dx,dz);nx,nz=dz/l,-dx/l
        # Traversal from west to east: right side points inward. Distances
        # and height are station-specific. No vertical noise or sharp teeth.
        for u,y in OUT+IN:
            outer=len(top)%nc<len(OUT);off=(-ow if outer else iw)*u
            yy=y if y<0 else y*h/210.
            top.append(p(x+nx*off,yy,z+nz*off))
    n=len(top);verts=top+[p(v['x'],-120,v['z']) for v in top];faces=[];uv=[]
    def add(t,kind):
        ps=[verts[i] for i in t];label=0 if kind=='top' and max(v['y'] for v in ps)<45 else 1
        faces.append(dict(a=t[0],b=t[1],c=t[2],slot=0,label=label))
        for v in ps:
            # Existing atlas grass/rock tiles; no new material or color noise.
            u=.045+.40*((v['x']+1100)/3300)+.5*label
            w=.545+.40*((v['z']+1800)/4500)
            uv.append(dict(x=f32(u),y=f32(w)))
    for r in range(len(st)-1):
        for c in range(nc-1):
            a=r*nc+c;b=a+1;d=a+nc;e=d+1
            # Right-handed upward surface in world XZ for our traversal.
            # With +Z station direction and +X column direction, a,d,b is up.
            if math.dist(xyz(top[b]),xyz(top[d]))<=math.dist(xyz(top[a]),xyz(top[e])):
                ts=((a,d,b),(b,d,e))
            else:ts=((a,e,b),(a,d,e))
            for t in ts:add(t,'top')
    nt=len(faces)
    for f in faces[:nt]:add((f['a']+n,f['c']+n,f['b']+n),'bottom')
    rim=list(range(nc))+[r*nc+nc-1 for r in range(1,len(st))]+[(len(st)-1)*nc+c for c in range(nc-2,-1,-1)]+[r*nc for r in range(len(st)-2,0,-1)]
    # This rim follows the *opposite* orientation of the top faces.
    for a,b in edges(rim):add((a,b,a+n),'side');add((b,b+n,a+n),'side')
    return dict(version=1,vertices=verts,faces=faces,cornerUV=uv,rim=rim),nt,n,st

def orient(a,b,c):return (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
def simple(poly):
    # A non-self-intersecting rim plus consistently oriented nondegenerate
    # top triangulation implies an injective planar strip.
    es=list(edges(poly));n=len(es)
    for i,(a,b) in enumerate(es):
        for j in range(i+2,n):
            if i==0 and j==n-1:continue
            c,d=es[j]
            if max(a[0],b[0])<min(c[0],d[0]) or max(c[0],d[0])<min(a[0],b[0]) or max(a[1],b[1])<min(c[1],d[1]) or max(c[1],d[1])<min(a[1],b[1]):continue
            assert orient(a,b,c)*orient(a,b,d)>0 or orient(c,d,a)*orient(c,d,b)>0, ('self-crossing rim',i,j)

def section(data,level):
    points=[xyz(v) for v in data['vertices']];adj=defaultdict(set);hits={}
    for f in data['faces']:
        t=tuple(f[k] for k in 'abc');cut=[]
        for a,b in edges(t):
            if (points[a][1]>level)==(points[b][1]>level):continue
            a,b=sorted((a,b));x,y=points[a],points[b];u=(level-x[1])/(y[1]-x[1]);key=(a,b)
            hits[key]=(x[0]+u*(y[0]-x[0]),x[2]+u*(y[2]-x[2]));cut.append(key)
        if cut:
            assert len(cut)==2 and f['label']==1
            a,b=cut;adj[a].add(b);adj[b].add(a)
    assert adj and all(len(v)==2 for v in adj.values())
    start=next(iter(adj));loop=[start];last=start;cur=next(iter(adj[start]))
    while cur!=start:
        assert len(loop)<len(adj);loop.append(cur);last,cur=cur,next(iter(adj[cur]-{last}))
    assert len(loop)==len(adj),'flight section disconnected'
    print(f'Y{level:.3f}: one closed contour, {len(loop)} edges')
    return [hits[k] for k in loop]

def validate(data,nt,n):
    ps=[xyz(v) for v in data['vertices']];ts=[tuple(f[k] for k in 'abc') for f in data['faces']]
    assert len(set(ps))==len(ps)
    for i,t in enumerate(ts):
        a,b,c=(ps[k] for k in t);normal=cross(sub(b,a),sub(c,a));assert dot(normal,normal)>1e-8
        if i<nt:assert normal[1]>0,('folded top',i,t)
    count=Counter(e for t in ts for e in edges(t));assert all(v==1 and count[b,a]==1 for (a,b),v in count.items())
    assert len(ps)-len(count)//2+len(ts)==2
    assert sum(dot(ps[a],cross(ps[b],ps[c]))/6 for a,b,c in ts)>0
    assert all(ps[i][0]==ps[i+n][0] and ps[i][2]==ps[i+n][2] and ps[i+n][1]<ps[i][1] for i in range(n))
    simple([(ps[i][0],ps[i][2]) for i in data['rim']]);section(data,78.);section(data,f32(78.001))
    for i,f in enumerate(data['faces']):
        for uv in data['cornerUV'][3*i:3*i+3]:assert .5*f['label']<uv['x']<.5*(f['label']+1) and .5<uv['y']<1
    print(f'MASSIF_LAYOUT01: {len(ps)} welded vertices, {len(ts)} triangles, crest {max(p[1] for p in ps):.1f}')

def main():
    a=argparse.ArgumentParser();a.add_argument('--output',type=Path,default=OUTPUT);args=a.parse_args()
    data,nt,n,st=build();validate(data,nt,n);args.output.parent.mkdir(parents=True,exist_ok=True);args.output.write_text(json.dumps(data,separators=(',',':'))+'\n',encoding='utf-8');print(args.output)
if __name__=='__main__':main()
