"""Local crest/facet polish of installed 05C, with identical flight section.
Only large upper rock facets are split; no global subdivision or color noise.
Run from repository root with Python 3.
"""
import json, math, struct
from collections import Counter, defaultdict
from pathlib import Path
ROOT=Path(__file__).resolve().parents[3]
SRC=ROOT/'Resources/Blender/M01_RIDGE_REWORK05C/Layout_04_AngularRidge_mesh.json'
OUT=ROOT/'Resources/Blender/M01_RIDGE_REWORK05D/Layout_04_CrestPolish_mesh.json'
N,C,TOP=736,23,1364
f32=lambda x:struct.unpack('f',struct.pack('f',x))[0]
H=f32(f32(78.)+f32(.001))

def ids(f):return [f[k] for k in 'abc']
def pairs(a):return list(zip(a,a[1:]+a[:1]))
def edge(a,b):return tuple(sorted((a,b)))
def active(i):return i<N and 7<=i//C<=24 and 0<i%C<22
def normal(a,b,c):
    u=[b[k]-a[k] for k in 'xyz'];v=[c[k]-a[k] for k in 'xyz']
    return (u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0])
def area(n):return math.hypot(*n)/2
def distance(a,b):return math.dist(tuple(a[k] for k in 'xyz'),tuple(b[k] for k in 'xyz'))
def midpoint(a,b):return {k:(a[k]+b[k])/2 for k in a}
def projected(n):return abs(n[1]*math.sin(math.radians(50))+n[2]*math.cos(math.radians(50)))/2

def segment(v,f):
    hit=[]
    for a,b in pairs([v[i] for i in ids(f)]):
        if (a['y']>H)==(b['y']>H):continue
        t=(H-a['y'])/(b['y']-a['y']);hit.append((a['x']+(b['x']-a['x'])*t,a['z']+(b['z']-a['z'])*t))
    return hit

def derive(src):
    orig=src['vertices'];assert src['version']==1 and len(orig)==2*N and len(src['faces'])==2940 and len(src['rim'])==106
    assert all(max(ids(f))<N for f in src['faces'][:TOP])
    pts=[p.copy() for p in orig];locked=set(src['rim']);adj=defaultdict(list)
    for fi,f in enumerate(src['faces']):
        a=ids(f);ys=[orig[i]['y'] for i in a]
        if min(ys)<=H<=max(ys):locked.update(a)
        for i,j in pairs(a):adj[edge(i,j)].append(fi)
    # Support sharp crests, not rounded caps: minor corrections only in the high interior.
    crest=[max(range(C),key=lambda j:orig[r*C+j]['y']) for r in range(32)]
    heights=[orig[r*C+j]['y'] for r,j in enumerate(crest)]
    for r in range(7,25):
        k=crest[r];peak=heights[r];env=min(1.,(r-6)/3,(25-r)/3)
        if peak<145:continue
        i=r*C+k;gap=peak-max(heights[r-1],heights[r+1])
        if gap>12 and active(i) and i not in locked:pts[i]['y']-=min(4.,gap*.20)*env
        for j in (k-1,k+1):
            i=r*C+j;gap=peak-orig[i]['y']
            if active(i) and i not in locked and orig[i]['y']>115 and 12<=gap<=42:
                pts[i]['y']+=min(6.,gap*.18)*env
    # Select shared edges, including neighboring triangles automatically. Never split
    # a crossing triangle, end band, bottom or rim. XZ remains exactly on the old surface projection.
    def allowed(a,b):
        return active(a) and active(b) and min(orig[a]['y'],orig[b]['y'])>98 and all(fi<TOP and min(orig[i]['y'] for i in ids(src['faces'][fi]))>H for fi in adj[edge(a,b)])
    marked=set()
    for f in src['faces'][:TOP]:
        if not f['label']:continue
        a=ids(f);n=normal(*(pts[i] for i in a));ar=area(n)
        if ar<185 and projected(n)<105:continue
        es=sorted((e for e in pairs(a) if allowed(*e)),key=lambda e:-distance(pts[e[0]],pts[e[1]]))
        marked.update(edge(*e) for e in es[:2 if ar>330 else 1])
    mid={}
    for a,b in sorted(marked):
        p,q=pts[a],pts[b];r=(a//C+b//C)/2;c=(a%C+b%C)/2
        m=midpoint(p,q)
        # Small directional geometric relief. No stochastic per-face colors.
        delta=2.6*math.sin(r*1.72+c*2.35)+1.2*math.sin(r*.81-c*1.41)
        m['y']=max(min(p['y'],q['y'])-1.5,min(max(p['y'],q['y'])+1.5,m['y']+delta))
        mid[a,b]=len(pts);pts.append(m)
    faces=[];uvs=[];parents=[]
    for fi,f in enumerate(src['faces']):
        a=ids(f);m=[mid.get(edge(*e)) for e in pairs(a)];count=sum(x is not None for x in m)
        uv={i:src['cornerUV'][3*fi+j] for j,i in enumerate(a)}
        for j,x in enumerate(m):
            if x is not None:uv[x]=midpoint(uv[a[j]],uv[a[(j+1)%3]])
        if count==0:tris=[a]
        elif count==3:
            x,y,z=m;tris=[[a[0],x,z],[x,a[1],y],[z,y,a[2]],[x,y,z]]
        elif count==1:
            i=next(i for i,x in enumerate(m) if x is not None);x=m[i];A,B,D=(a[(i+j)%3] for j in range(3));tris=[[A,x,D],[x,B,D]]
        else:
            i=next(i for i,x in enumerate(m) if x is not None and m[(i+1)%3] is not None)
            x,y=m[i],m[(i+1)%3];A,B,D=(a[(i+j)%3] for j in range(3));tris=[[A,x,D],[x,y,D],[x,B,y]]
        for t in tris:
            faces.append({**f,**dict(zip('abc',t))});uvs.extend(uv[i].copy() for i in t);parents.append(fi)
    validate(src,pts,faces,uvs,parents,locked)
    result={**src,'vertices':pts,'faces':faces,'cornerUV':uvs}
    print('REWORK05D:',len(mid),'split edges;',len(faces),'triangles;',sum(p!=q for p,q in zip(orig,pts)),'original vertices adjusted')
    stats(src);stats(result)
    return result

def validate(src,pts,faces,uvs,parents,locked):
    orig=src['vertices'];op=[{k:f32(p[k]) for k in 'xyz'} for p in orig];fp=[{k:f32(p[k]) for k in 'xyz'} for p in pts]
    assert len(set(tuple(round(p[k]/.001) for k in 'xyz') for p in fp))==len(fp),'duplicate weld'
    for i,p in enumerate(pts):
        assert all(math.isfinite(p[k]) for k in 'xyz')
        if i<len(orig):
            assert all(p[k]==orig[i][k] for k in 'xz')
            if i in locked or not active(i):assert p==orig[i],('protected vertex moved',i)
            assert (p['y']>H)==(orig[i]['y']>H)
        else:assert p['y']>H
    counts=Counter();seen=Counter()
    for f,fi in zip(faces,parents):
        old=src['faces'][fi];n=normal(*(fp[i] for i in ids(f)));on=normal(*(op[i] for i in ids(old)))
        assert area(n)>1e-5,('collapsed face',fi)
        if fi<TOP:assert n[1]*on[1]>0,('changed projected winding',fi)
        else:assert f==old
        assert all(f[k]==old[k] for k in ('slot','parent','label'))
        for a,b in pairs(ids(f)):counts[a,b]+=1
        s=segment(op,old);t=segment(fp,f);assert s==t,('Y78 section changed',fi)
        if s:seen[fi]+=1
    assert all(n==1 and counts[b,a]==1 for (a,b),n in counts.items()),'not closed oriented'
    assert all(seen[i]==1 for i,f in enumerate(src['faces']) if segment(op,f))
    assert len(uvs)==len(faces)*3
    print('REWORK05D: exact float32 crossing faces, closed topology, winding and welds verified')

def stats(d):
    a=[];p=[]
    for f in d['faces']:
        if not f['label']:continue
        ps=[d['vertices'][i] for i in ids(f)];n=normal(*ps)
        if n[1]<=0 or sum(x['y'] for x in ps)/3<78:continue
        a.append(area(n));p.append(projected(n))
    def quant(v):
        v.sort();return tuple(round(v[int((len(v)-1)*q)],1) for q in (.5,.9))
    print('rock median/p90 area:',quant(a),'projected:',quant(p))

if __name__=='__main__':
    d=derive(json.loads(SRC.read_text(encoding='utf-8')))
    OUT.parent.mkdir(parents=True,exist_ok=True);OUT.write_text(json.dumps(d,separators=(',',':'))+'\n',encoding='utf-8')
