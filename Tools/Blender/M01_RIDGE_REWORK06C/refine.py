"""Layout_05 coherent outer slope from LongRidge (06), not 06B.
One continuous row-wise profile from foot through real Y78 to crest;
only cut at the flight section, preserving it. No separate steep belt.
"""
import json, math, struct
from collections import Counter, defaultdict
from pathlib import Path
ROOT = Path(__file__).resolve().parents[3]
SRC = ROOT / 'Resources/Blender/M01_RIDGE_REWORK06/Layout_05_LongRidge_mesh.json'
OUT = ROOT / 'Resources/Blender/M01_RIDGE_REWORK06C/Layout_05_CoherentFlank_mesh.json'
C, ROWS, N, TOP_PARENT = 23, 44, 1012, 2056
f32 = lambda x: struct.unpack('f', struct.pack('f', x))[0]
H = f32(f32(78.) + f32(.001))
CUTS = (H,)
def clamp(t):return max(0.,min(1.,t))
def smooth(t):
    t=clamp(t);return t*t*(3-2*t)

def hermite(a,b,m0,m1,t):
    t2=t*t;t3=t2*t
    return (2*t3-3*t2+1)*a+(t3-2*t2+t)*m0+(-2*t3+3*t2)*b+(t3-t2)*m1

def row_profile(row):
    k=max(range(C),key=lambda j:row[j]['y']);l=-1.
    for j in range(k):
        a,b=row[j]['y'],row[j+1]['y']
        if a<=H<b:l=j+(H-a)/(b-a);break
    return k,l,row[0]['y'],row[k]['y']

def profile(row,c):
    k,l,base,peak=row
    if l<=0 or k-l<.2 or c>=k:return None
    low=(H-base)/l;hi=(peak-H)/(k-l)
    # Match the derivative on both sides of H. Avoid a sudden steep belt,
    # flattening at the shoulder, or a rounded cap near the crest.
    m=min(1.65*low,1.25*hi,max(.8*low,.86*hi))
    if c<=l:return hermite(base,H,.17*low*l,m*l,clamp(c/l))
    return hermite(H,peak,m*(k-l),.9*hi*(k-l),clamp((c-l)/(k-l)))

def lerp(a,b,t):return {k:a[k]+(b[k]-a[k])*t for k in a}

def normal(a,b,c):
    u=[b[k]-a[k] for k in 'xyz'];v=[c[k]-a[k] for k in 'xyz']
    return (u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0])

def area(n):return sum(x*x for x in n)

def segment(points,face):
    p=[points[face[k]] for k in 'abc'];hits=[]
    for a,b in zip(p,p[1:]+p[:1]):
        if (a['y']>H)==(b['y']>H):continue
        t=(H-a['y'])/(b['y']-a['y']);hits.append((a['x']+(b['x']-a['x'])*t,a['z']+(b['z']-a['z'])*t))
    return hits if len(hits)==2 and math.dist(*hits)>1e-8 else []

def derive(src):
    orig=src['vertices'];assert src['version']==1 and len(orig)==2106 and len(src['faces'])==4208 and len(src['rim'])==130
    assert all(not any(N<=f[k]<2*N for k in 'abc') for f in src['faces'][:TOP_PARENT])
    # REWORK06 appends shared-edge midpoint vertices after its paired grid.
    # Recover their exact row/column coordinates from the original grid edges.
    def key(p):return tuple(round(p[k]*1e6) for k in 'xz')
    mid={}
    for i in range(N):
        for j in (i+1,i+22,i+23,i+24):
            if j<N and abs(i%C-j%C)<=1:
                mid[key({k:(orig[i][k]+orig[j][k])/2 for k in 'xz'})]=((i//C+j//C)/2,(i%C+j%C)/2)
    points=[p.copy() for p in orig]
    params=[(i//C,i%C) if i<N else (-1.,-1.) if i<2*N else mid[key(p)] for i,p in enumerate(orig)]
    frozen=set(src['rim'])|{i for i,(r,c) in enumerate(params) if r<=7 or r>=34 or c in (0,22)}
    cache={};faces=[];uvs=[];parents=[]
    def crossing(a,b,h):
        ia,ua,wa=a;ib,ub,wb=b;pa,pb=points[ia],points[ib]
        if abs(pa['y']-h)<1e-10:return a
        if abs(pb['y']-h)<1e-10:return b
        t=(h-pa['y'])/(pb['y']-pa['y']);weights={k:(1-t)*wa.get(k,0)+t*wb.get(k,0) for k in wa.keys()|wb.keys()}
        ids=sorted(k for k,w in weights.items() if w>1e-9);assert len(ids)==2,(ids,h)
        i,j=ids;key=(i,j,h)
        if key not in cache:
            p,q=orig[i],orig[j];f=(h-p['y'])/(q['y']-p['y']);v=lerp(p,q,f);v['y']=h
            cache[key]=len(points);points.append(v);params.append(tuple(a+(b-a)*f for a,b in zip(params[i],params[j])))
            if i in frozen and j in frozen:frozen.add(cache[key])
        return cache[key],lerp(ua,ub,t),weights
    def clip(poly,h,above):
        out=[]
        for a,b in zip(poly,poly[1:]+poly[:1]):
            fa=points[a[0]]['y']>=h if above else points[a[0]]['y']<=h
            fb=points[b[0]]['y']>=h if above else points[b[0]]['y']<=h
            if fa:out.append(a)
            if fa!=fb:out.append(crossing(a,b,h))
        clean=[]
        for v in out:
            if not clean or v[0]!=clean[-1][0]:clean.append(v)
        if len(clean)>1 and clean[0][0]==clean[-1][0]:clean.pop()
        return clean
    for fi,f in enumerate(src['faces']):
        poly=[(f[k],src['cornerUV'][3*fi+j],{f[k]:1.}) for j,k in enumerate('abc')]
        if fi>=TOP_PARENT:
            assert max(points[p[0]]['y'] for p in poly)<CUTS[0];pieces=[poly]
        else:
            pieces=[];remaining=poly
            for h in CUTS:
                if not remaining:break
                ys=[points[p[0]]['y'] for p in remaining]
                if max(ys)<=h:pieces.append(remaining);remaining=[];break
                if min(ys)>=h:continue
                pieces.append(clip(remaining,h,False));remaining=clip(remaining,h,True)
            if remaining:pieces.append(remaining)
        for p in pieces:
            for k in range(1,len(p)-1):
                tri=(p[0],p[k],p[k+1]);ids=[t[0] for t in tri];assert len(set(ids))==3
                faces.append({**f,**dict(zip('abc',ids))});uvs.extend(t[1] for t in tri);parents.append(fi)
    before=[p.copy() for p in points]
    rows=[row_profile(orig[r*C:(r+1)*C]) for r in range(ROWS)]
    for i,(r,c) in enumerate(params):
        if r<0 or i in frozen:continue
        y=before[i]['y'];envelope=smooth((r-7)/4)*smooth((34-r)/4)
        if abs(y-H)<1e-8 or envelope==0:continue
        lo=int(r);hi=min(lo+1,ROWS-1);t=r-lo
        k=rows[lo][0]*(1-t)+rows[hi][0]*t
        if c>=k-.35:continue
        a,b=profile(rows[lo],c),profile(rows[hi],c)
        if a is None or b is None:continue
        target=a+(b-a)*t
        blend=envelope*(.82+.08*math.sin(r*.58))*smooth((k-c)/1.4)
        z=y+(target-y)*blend
        points[i]['y']=max(H+.0005,z) if y>H else min(H-.0005,z)
    # Retain source material assignments and UVs. Do not invent a painted
    # collision stripe; geometry and its natural lighting carry the volume.
    reversals=lambda v:sum(v[r*C+j+1]['y']<v[r*C+j]['y'] for r in range(11,31) for j in range(4,rows[r][0]))
    print('REWORK06C exterior row slope reversals:',reversals(orig),'->',reversals(points))
    assert reversals(points)<=reversals(orig),'new cross-slope reversals'
    validate(src,points,faces,uvs,parents,before,frozen)
    print('REWORK06C:',len(faces),'triangles;',len(points)-len(orig),'cut vertices;',sum(a!=b for a,b in zip(orig,points)),'source vertices moved; crest',round(max(p['y'] for p in points),2))
    return {**src,'vertices':points,'faces':faces,'cornerUV':uvs}

def validate(src,points,faces,uvs,parents,before,frozen):
    orig=src['vertices'];edges=Counter();sections=defaultdict(list);fp=[{k:f32(p[k]) for k in 'xyz'} for p in points];source_fp=[{k:f32(p[k]) for k in 'xyz'} for p in orig]
    weld=[tuple(round(p[k]/.001) for k in 'xyz') for p in fp];assert len(set(weld))==len(weld),'coincident vertices at Unity weld tolerance'
    for i,p in enumerate(points):
        assert all(math.isfinite(p[k]) for k in 'xyz')
        assert all(p[k]==before[i][k] for k in 'xz')
        assert (p['y']>H)==(before[i]['y']>H)
        if i in frozen:assert p==before[i],('frozen vertex',i)
    for f,fi in zip(faces,parents):
        ids=[f[k] for k in 'abc'];n=normal(*(fp[i] for i in ids));assert area(n)>1e-10,('collapsed face',fi)
        old=src['faces'][fi];oldn=normal(*(source_fp[old[k]] for k in 'abc'))
        # Preserve projected winding of each parent triangle.
        if fi<TOP_PARENT:assert n[1]*oldn[1]>0,('changed projected winding',fi)
        else:assert f==old,('lower or side changed',fi)
        for a,b in zip(ids,ids[1:]+ids[:1]):edges[a,b]+=1
        s=segment(fp,f)
        if s:sections[fi].extend(s)
        assert all(f[k]==old[k] for k in ('slot','parent'))
        assert f['label']==old['label']
    assert all(n==1 and edges[b,a]==1 for (a,b),n in edges.items()),'not closed oriented'
    worst=0.
    for fi,f in enumerate(src['faces']):
        s=segment(source_fp,f);t=sections.get(fi,[]);assert bool(s)==bool(t),('missing section',fi)
        if not s:continue
        for p in s:worst=max(worst,min(math.dist(p,q) for q in t))
        a,b=s
        for p in t:
            u=((p[0]-a[0])*(b[0]-a[0])+(p[1]-a[1])*(b[1]-a[1]))/math.dist(a,b)**2;u=max(0,min(1,u));worst=max(worst,math.dist(p,(a[0]+u*(b[0]-a[0]),a[1]+u*(b[1]-a[1]))))
    assert worst<.0002,('float32 section drift',worst)
    assert len(uvs)==len(faces)*3
    assert max(p['y'] for p in points)==max(p['y'] for p in orig),'crest moved'
    print('REWORK06C float32 section max error:',worst)

if __name__=='__main__':
    d=derive(json.loads(SRC.read_text(encoding='utf-8')))
    OUT.parent.mkdir(parents=True,exist_ok=True)
    OUT.write_text(json.dumps(d,separators=(',',':'))+'\n',encoding='utf-8')
