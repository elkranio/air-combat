"""Conservative sculpt of the already detailed G3 bend; exact radar plane preserved.
Run from repo root. No Blender/Unity process is started by this geometry pass.
"""
import json, math, struct
from collections import Counter, defaultdict
from pathlib import Path
ROOT = Path(__file__).resolve().parents[3]
SRC = ROOT / 'Resources/Blender/M01_RIDGE_LAYOUT_CORRECT02/Layout_02G3_mesh.json'
OUT = ROOT / 'Resources/Blender/M01_RIDGE_REWORK04/Layout_02G3_BendPolish_mesh.json'
C, ROWS, N, TOP_PARENT = 27, 34, 918, 1716
f32 = lambda x: struct.unpack('f', struct.pack('f', x))[0]
H = f32(f32(78.) + f32(.001))
CUTS = (66., H, 90.)
PROFILE = [(-60,-60),(35,35),(54,48),(66,52),(H,H),(90,104),(110,119),(136,136),(260,260)]

def smooth(x):
    x=max(0.,min(1.,x)); return x*x*(3-2*x)

def interp(knots,t):
    if t<=knots[0][0]:return knots[0][1]
    for (a,v),(b,w) in zip(knots,knots[1:]):
        if t<=b:return v+(w-v)*(t-a)/(b-a)
    return knots[-1][1]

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
    orig=src['vertices'];assert src['version']==1 and len(orig)==2195 and len(src['faces'])==4386 and len(src['rim'])==118
    assert sum(f['parent']<TOP_PARENT for f in src['faces'])==2434
    points=[p.copy() for p in orig]; params=[(i//C,i%C) if i<N else (-1.,-1.) for i in range(len(points))]
    # G3 already has extra relief vertices. Approximate their sculpt coordinates from
    # the nearby regular grid, without touching their actual XZ, UVs or material tiles.
    for i in range(2*N,len(orig)):
        p=orig[i];near=sorted(((p['x']-q['x'])**2+(p['z']-q['z'])**2,j) for j,q in enumerate(orig[:N]))[:4]
        w=[1/max(d,1e-8) for d,j in near];s=sum(w)
        params[i]=(sum(k*(j//C) for k,(d,j) in zip(w,near))/s,sum(k*(j%C) for k,(d,j) in zip(w,near))/s)
    # Freeze all source vertices belonging to the two end bands, and the rim/bottom.
    frozen=set(src['rim'])|set(range(N,2*N))
    for f in src['faces']:
        if f['parent']<TOP_PARENT and (f['parent']//(2*(C-1))<7 or f['parent']//(2*(C-1))>=27):
            frozen.update(f[k] for k in 'abc')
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
        if f['parent']>=TOP_PARENT:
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
    crest=[max(range(C),key=lambda j:orig[r*C+j]['y']) for r in range(ROWS)]
    for i,(r,c) in enumerate(params):
        if r<0 or i in frozen:continue
        y=points[i]['y'];envelope=smooth((r-7)/4)*smooth((27-r)/4)
        if abs(y-H)<1e-8 or envelope==0:continue
        lo=int(r);hi=min(lo+1,ROWS-1);t=r-lo;center=crest[lo]*(1-t)+crest[hi]*t
        # Exterior facing belt; a much softer inner belt. No uniform cliff.
        side=smooth((center-c)/4)*smooth(c/3)
        inner=smooth((c-center)/4)*smooth((26-c)/3)
        strength=envelope*((.72+.12*math.sin(r*.57)+.07*math.cos(r*.91))*side+.19*inner)
        z=y+(interp(PROFILE,y)-y)*strength
        # Two unequal rocky shoulders and a shallow saddle, above the flight plane.
        mass=interp([(7,0),(10,15),(13,8),(16,-5),(19,2),(22,9),(24,5),(27,0)],r)
        shoulder=math.exp(-((abs(c-center)-1.9)/3.2)**2)
        z+=mass*shoulder*smooth((y-112)/31)*envelope
        points[i]['y']=min(194.,z)
        assert (y>H)==(points[i]['y']>H),('section sign',i)
    validate(src,points,faces,uvs,parents,before,frozen)
    print('REWORK04:',len(faces),'triangles;',len(points)-len(orig),'cut vertices;',sum(a!=b for a,b in zip(orig,points)),'source vertices moved; crest',round(max(p['y'] for p in points),2))
    return {**src,'vertices':points,'faces':faces,'cornerUV':uvs}

def validate(src,points,faces,uvs,parents,before,frozen):
    orig=src['vertices'];edges=Counter();sections=defaultdict(list);fp=[{k:f32(p[k]) for k in 'xyz'} for p in points];source_fp=[{k:f32(p[k]) for k in 'xyz'} for p in orig]
    weld=[tuple(round(p[k]/.001) for k in 'xyz') for p in fp];assert len(set(weld))==len(weld),'coincident vertices at Unity weld tolerance'
    for i,p in enumerate(points):
        assert all(math.isfinite(p[k]) for k in 'xyz') and all(p[k]==before[i][k] for k in 'xz')
        if i in frozen:assert p==before[i],('frozen vertex',i)
    for f,fi in zip(faces,parents):
        ids=[f[k] for k in 'abc'];n=normal(*(fp[i] for i in ids));assert area(n)>1e-10,('collapsed face',fi)
        old=src['faces'][fi];oldn=normal(*(source_fp[old[k]] for k in 'abc'))
        # The source G3 contains one pre-existing projected fold (face 1331).
        # Preserve its sign, do not introduce new XZ folds in the derived mesh.
        if old['parent']<TOP_PARENT:assert n[1]*oldn[1]>0,('changed projected winding',fi)
        for a,b in zip(ids,ids[1:]+ids[:1]):edges[a,b]+=1
        s=segment(fp,f)
        if s:sections[fi].extend(s)
        assert all(f[k]==old[k] for k in ('slot','parent','label'))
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
    print('REWORK04 float32 section max error:',worst)

if __name__=='__main__':
    d=derive(json.loads(SRC.read_text(encoding='utf-8')))
    OUT.parent.mkdir(parents=True,exist_ok=True)
    OUT.write_text(json.dumps(d,separators=(',',':'))+'\n',encoding='utf-8')
