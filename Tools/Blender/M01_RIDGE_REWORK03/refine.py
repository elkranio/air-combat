"""Layout_07 diagonal rocky ridge. Only this chunk changes; 08C, 09B and A5 are pinned.
Run from repo root: python Tools/Blender/M01_RIDGE_REWORK03/refine.py
Generate closed flat-face JSON for native Unity mesh; no runtime generation.
"""
import json, math, sys, struct
from collections import Counter
from pathlib import Path
ROOT=Path(__file__).resolve().parents[3]
SRC=ROOT/'Resources/Blender/M01_RIDGE_LAYOUT_CORRECT02/Layout_07_mesh.json'
OUT=ROOT/'Resources/Blender/M01_RIDGE_REWORK03/Layout_07_DiagonalCrest_mesh.json'
C,N,ROWS,TOP=23,897,39,1672
H=struct.unpack("f",struct.pack("f",78.001))[0]
# Longitudinal stations: row, inward footprint delta, crest lift, crest column, blend.
# Larger southern node, compressed saddle, smaller northern node; not a repeat of 09B.
STATIONS=[(7,0,0,11,0),(9,9,7,11,.5),(11,28,21,11.4,.85),
 (13,52,39,12,1),(15,63,46,12,1),(17,46,26,11.3,1),
 (19,12,3,10.8,.94),(21,-7,-4,10.5,.85),(23,18,19,10.5,.9),
 (24,32,28,11,.9),(25,20,13,11.6,.65),(27,0,0,12,0)]
WEST=[(0,1),(.09,.86),(.23,.65),(.45,.38),(.66,.19),(.83,.08),(1,0)]
EAST=[(0,1),(.09,.83),(.24,.60),(.42,.34),(.61,.17),(.8,.07),(1,0)]
RIBS=[(12.7,15.2,3.8,2,18,.65),(16,15.9,3.2,1.9,15,.8),
 (18.5,14.4,2.4,1.5,-8,.42),(23.5,14.8,2.8,1.7,12,.6),(14,8,2.9,1.5,7,-.45)]
def interp(knots,t):
    if t<=knots[0][0]: return knots[0][1]
    for (a,v),(b,w) in zip(knots,knots[1:]):
        if t<=b: return v+(w-v)*(t-a)/(b-a)
    return knots[-1][1]
def smooth(t):
    t=max(0,min(1,t));return t*t*(3-2*t)
def normal(a,b,c):
    u=[b[k]-a[k] for k in 'xyz'];w=[c[k]-a[k] for k in 'xyz']
    return (u[1]*w[2]-u[2]*w[1],u[2]*w[0]-u[0]*w[2],u[0]*w[1]-u[1]*w[0])
def width(v,r):
    row=v[r*C:(r+1)*C]; pts=[]
    for a,b in zip(row,row[1:]):
        if (a['y']>78)==(b['y']>78): continue
        t=(78-a['y'])/(b['y']-a['y']);pts.append(tuple(a[k]+t*(b[k]-a[k]) for k in 'xz'))
    return math.dist(pts[0],pts[-1]) if len(pts)>=2 else 0

def derive(src):
    assert src['version']==1 and len(src['vertices'])==2*N and len(src['faces'])==3584
    old=src['vertices']; d={**src,'vertices':[p.copy() for p in old],'faces':[f.copy() for f in src['faces']], 'cornerUV':[p.copy() for p in src['cornerUV']]}; v=d['vertices']; locked=set()
    for f in src['faces'][:TOP]:
        ids=[f[k] for k in 'abc'];ys=[old[i]['y'] for i in ids]
        if max(i%C for i in ids)<=10 and min(ys)<=H<=max(ys):locked.update(ids)
    centers={}
    for r in range(8,27):
        row=old[r*C:(r+1)*C];w,lift,k,blend=[interp([(s[0],s[j]) for s in STATIONS],r) for j in range(1,5)];centers[r]=k
        vx=row[-1]['x']-row[0]['x'];vz=row[-1]['z']-row[0]['z'];L=math.hypot(vx,vz);vx/=L;vz/=L
        crest=max(p['y'] for p in row)+lift
        for j,p in enumerate(row):
            i=r*C+j
            if i in locked or j==0:continue
            q=v[i];shift=w*max(0,(j-10)/12)
            # Keep each original lower XZ offset, not a forced top/bottom projection.
            for pt in (q,v[i+N]):pt['x']+=vx*shift;pt['z']+=vz*shift
            if j==22:q['y']=p['y']-8*smooth(abs(w)/18);continue
            floor=row[0]['y'] if j<k else row[-1]['y'];u=(k-j)/k if j<k else (j-k)/(22-k)
            target=floor+(crest-floor)*interp(WEST if j<k else EAST,u)
            weight=blend*(smooth((p['y']-80)/32) if j<=10 else 1);y=p['y']+(target-p['y'])*weight
            for rc,jc,rl,jl,h,slant in RIBS:
                t=max(0,1-abs(r-rc)/rl-abs(j-(jc+slant*(r-rc)))/jl)
                if j>10 or p['y']>105:y+=h*t*blend*min(1,max(0,(abs(j-k)-.5)/1.2))
            if 10<=j<=12 and p['y']>90:y=max(y,95)
            q['y']=min(y,195)
    for i,f in enumerate(d['faces'][:TOP]):
        ids=[f[k] for k in 'abc'];row=sum(k//C for k in ids)/3;col=sum(k%C for k in ids)/3;r=round(row)
        if not (8<=row<=26 and r in centers and f['label'] in (1,2)):continue
        ps=[v[k] for k in ids];y=sum(p['y'] for p in ps)/3;n=normal(*ps);ny=n[1]/math.sqrt(sum(t*t for t in n));peak=max(p['y'] for p in v[r*C:(r+1)*C]);cap=22+4*math.sin(row*.65)
        new=2 if y>=max(138,peak-cap) and abs(col-centers[r])<1.6 and ny>.16 else 1
        prev=f['label'];f['label']=new
        dx=(new%2-prev%2)*.5;dy=-(new//2-prev//2)*.5
        for uv in d['cornerUV'][3*i:3*i+3]:uv['x']+=dx;uv['y']+=dy
    validate(src,d,locked)
    return d

def validate(src,d,locked):
    old=src['vertices'];v=d['vertices'];edges=Counter()
    assert d['rim']==src['rim'] and len(v)==len(old) and len(d['faces'])==len(src['faces'])
    for i,p in enumerate(v):
        r=(i%N)//C;j=i%C
        assert all(math.isfinite(p[k]) for k in 'xyz')
        if r<=7 or r>=27 or i in locked:assert p==old[i],('guard',i)
        if j<=10:assert p['x']==old[i]['x'] and p['z']==old[i]['z']
    for i in range(N):
        assert v[i]['y']>v[i+N]['y']
        for k in 'xz':assert abs((v[i][k]-v[i+N][k])-(old[i][k]-old[i+N][k]))<1e-8
    for i,(f,g) in enumerate(zip(src['faces'],d['faces'])):
        assert all(f[k]==g[k] for k in ('a','b','c','slot','parent'))
        ids=[f[k] for k in 'abc'];n=normal(*(v[k] for k in ids));assert sum(t*t for t in n)>1e-8
        for a,b in zip(ids,ids[1:]+ids[:1]):edges[a,b]+=1
        if i<TOP:assert n[1]>1e-4,('folded top',i)
        elif i<2*TOP:assert n[1]<-1e-4,('folded bottom',i)
        if f['label']!=g['label']:assert i<TOP and {f['label'],g['label']}=={1,2}
        dx=(g['label']%2-f['label']%2)*.5;dy=-(g['label']//2-f['label']//2)*.5
        for j in range(3*i,3*i+3):assert abs(d['cornerUV'][j]['x']-src['cornerUV'][j]['x']-dx)<1e-7 and abs(d['cornerUV'][j]['y']-src['cornerUV'][j]['y']-dy)<1e-7
        ys=[old[k]['y'] for k in ids]
        if i<TOP and max(k%C for k in ids)<=10 and min(ys)<=H<=max(ys):assert all(v[k]==old[k] for k in ids)
    assert all(n==1 and edges[b,a]==1 for (a,b),n in edges.items())


CUTS=(66.,H,90.)
# A short steep belt, not a continuous vertical wall. Keep its central contour fixed.
PROFILE=[(-50, -50),(35,35),(54,48),(66,53),(H,H),(90,103),(110,119),(136,136),(260,260)]
def lerp(a,b,t):return {k:a[k]+(b[k]-a[k])*t for k in a}
def readability(src):
    orig=src['vertices']; assert len(orig)==2*N and len(src['faces'])==3584
    points=[p.copy() for p in orig]; params=[(i//C,i%C) if i<N else (-1.,-1.) for i in range(len(points))]; cache={}; faces=[]; uvs=[]; parents=[]
    def crossing(a,b,h):
        # Every cut lies on an original triangle edge. Reuse shared vertices exactly.
        ia,ua,wa=a;ib,ub,wb=b; pa,pb=points[ia],points[ib]
        if abs(pa['y']-h)<1e-10:return a
        if abs(pb['y']-h)<1e-10:return b
        t=(h-pa['y'])/(pb['y']-pa['y']); weights={k:(1-t)*wa.get(k,0)+t*wb.get(k,0) for k in wa.keys()|wb.keys()}
        ids=sorted(k for k,w in weights.items() if w>1e-9);assert len(ids)==2,(ids,h)
        i,j=ids;key=(i,j,h)
        if key not in cache:
            p,q=orig[i],orig[j];f=(h-p['y'])/(q['y']-p['y']);v=lerp(p,q,f);v['y']=h
            cache[key]=len(points);points.append(v);params.append(tuple(a+(b-a)*f for a,b in zip(params[i],params[j])))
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
        if fi>=TOP:
            assert max(points[p[0]]['y'] for p in poly)<CUTS[0],('unexpected tall lower/side face',fi)
            pieces=[poly]
        else:
            pieces=[]; remaining=poly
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
    unchanged=[p.copy() for p in points]
    peaks=[max(orig[r*C:(r+1)*C],key=lambda p:p['y'])['y'] for r in range(ROWS)]
    crestcol=[max(range(C),key=lambda j:orig[r*C+j]['y']) for r in range(ROWS)]
    for i,(r,c) in enumerate(params):
        if r<0:continue
        y=points[i]['y']; envelope=smooth((r-7)/4)*smooth((27-r)/4)
        # Weight falls to zero before the crest; vary intensity along the flank.
        side=smooth((11-c)/2)*smooth((c-2)/2)
        strength=(.53+.10*math.sin(r*.56)+.06*math.cos(r*.91))*envelope*side
        if abs(y-H)<1e-8:continue
        z=y+(interp(PROFILE,y)-y)*strength
        # Give the snow peak a short solid shoulder, not a flat top. Only above belt.
        lo=int(r);hi=min(lo+1,ROWS-1);t=r-lo;peak=peaks[lo]*(1-t)+peaks[hi]*t;k=crestcol[lo]*(1-t)+crestcol[hi]*t
        gap=peak-y;dist=abs(c-k)
        if peak>150 and y>124 and .55<dist<3.6 and gap>3:
            amount=17*max(0,1-abs(dist-1.3)/2)*smooth((y-114)/22)*envelope
            z=max(z,min(peak-5,y+amount))
        points[i]['y']=z
        assert (y>H)==(z>H) or abs(y-H)<1e-8,('section sign',i)
    edges=Counter();newtop=0;minarea=1e9
    for f,fi in zip(faces,parents):
        ids=[f[k] for k in 'abc'];n=normal(*(points[i] for i in ids));area=math.sqrt(sum(t*t for t in n));minarea=min(minarea,area);assert area>1e-5,('degenerate',fi)
        if fi<TOP:assert n[1]>1e-5,('folded top',fi);newtop+=1
        elif fi<2*TOP:assert n[1]<-1e-5
        for a,b in zip(ids,ids[1:]+ids[:1]):edges[a,b]+=1
    assert all(n==1 and edges[b,a]==1 for (a,b),n in edges.items()),'not closed oriented'
    for i,p in enumerate(points):
        assert p['x']==unchanged[i]['x'] and p['z']==unchanged[i]['z']
        if i<len(orig) and (i>=N or i//C<=7 or i//C>=27 or i in src['rim']):assert p==orig[i],('guard',i)
    # Independently compare per-parent section endpoints. No new section segment outside source.
    def segment(v,f):
        p=[v[f[k]] for k in 'abc']; hits=[]
        for a,b in zip(p,p[1:]+p[:1]):
            if (a['y']>H)==(b['y']>H):continue
            if a['y']>b['y']:a,b=b,a
            t=(H-a['y'])/(b['y']-a['y']);hits.append((a['x']+(b['x']-a['x'])*t,a['z']+(b['z']-a['z'])*t))
        return hits if len(hits)==2 and math.dist(*hits)>1e-7 else []
    sections={}
    for f,fi in zip(faces,parents):
        s=segment(points,f)
        if s:sections.setdefault(fi,[]).extend(s)
    worst=0
    for fi,f in enumerate(src['faces']):
        s=segment(orig,f);t=sections.get(fi,[]);assert bool(s)==bool(t),('missing section',fi)
        if not s:continue
        for p in s:worst=max(worst,min(math.dist(p,q) for q in t))
        for p in t:
            a,b=s;u=((p[0]-a[0])*(b[0]-a[0])+(p[1]-a[1])*(b[1]-a[1]))/math.dist(a,b)**2;u=max(0,min(1,u));worst=max(worst,math.dist(p,(a[0]+u*(b[0]-a[0]),a[1]+u*(b[1]-a[1]))))
    assert worst<1e-5,('section drift',worst)
    # Match the Unity float32 mesh and the 0.001u weld check before writing.
    f32=lambda x:struct.unpack('f',struct.pack('f',x))[0]
    fp=[{k:f32(p[k]) for k in 'xyz'} for p in points]
    weld=[tuple(round(p[k]/.001) for k in 'xyz') for p in fp]
    assert len(set(weld))==len(weld),'coincident vertices at editor weld tolerance'
    for f,fi in zip(faces,parents):
        n=normal(*(fp[f[k]] for k in 'abc'));assert sum(t*t for t in n)>1e-10,('float32 collapsed face',fi)
        if fi<TOP:assert n[1]>0,('float32 folded face',fi)
    print('REWORK03 readability:',len(faces),'triangles;',newtop,'upper;',len(points)-len(orig),'cut vertices; section error',worst,'min double area',minarea)
    return {**src,'vertices':points,'faces':faces,'cornerUV':uvs}

def main():
    src=json.loads(SRC.read_text(encoding='utf-8'));mid=derive(src);d=readability(mid)
    OUT.parent.mkdir(parents=True,exist_ok=True)
    OUT.write_text(json.dumps(d,separators=(',',':'))+'\n',encoding='utf-8')
    print('RIDGE_REWORK03:',sum(a!=b for a,b in zip(src['vertices'],mid['vertices'])),'sculpted vertices; crest',max(p['y'] for p in d['vertices']))
    for r in (11,13,15,19,21,24,26):print('row',r,'Y78 width',round(width(src['vertices'],r),1),'->',round(width(mid['vertices'],r),1))
if __name__=='__main__':main()
