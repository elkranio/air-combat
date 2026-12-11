"""Layout_08 flight readability; split original flat faces along height bands.
No XZ movement, no changes to the runtime section at float32(78+.001).
"""
import json, math, struct
from pathlib import Path
from collections import Counter
from refine import interp, smooth, normal, C, N
ROOT=Path(__file__).resolve().parents[3]
SRC=ROOT/'Resources/Blender/M01_RIDGE_REWORK02/Layout_08_BrokenCrest_mesh.json'
OUT=SRC.with_name('Layout_08_FlightReadability_mesh.json')
H=struct.unpack('f',struct.pack('f',78.001))[0]
CUTS=(66.,H,90.)
# A short steep belt, not a continuous vertical wall. Keep its central contour fixed.
PROFILE=[(-50, -50),(35,35),(54,48),(66,53),(H,H),(90,103),(110,119),(136,136),(260,260)]
def lerp(a,b,t):return {k:a[k]+(b[k]-a[k])*t for k in a}
def derive(src):
    orig=src['vertices']; assert len(orig)==2*N and len(src['faces'])==3860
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
        if fi>=1804:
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
    peaks=[max(orig[r*C:(r+1)*C],key=lambda p:p['y'])['y'] for r in range(42)]
    crestcol=[max(range(C),key=lambda j:orig[r*C+j]['y']) for r in range(42)]
    for i,(r,c) in enumerate(params):
        if r<0:continue
        y=points[i]['y']; envelope=smooth((r-5)/4)*smooth((33-r)/4)
        # Weight falls to zero before the crest; vary intensity along the flank.
        side=smooth((11-c)/2)*smooth((c-2)/2)
        strength=(.79+.14*math.sin(r*.56)+.07*math.cos(r*.91))*envelope*side
        if abs(y-H)<1e-8:continue
        z=y+(interp(PROFILE,y)-y)*strength
        # Give the snow peak a short solid shoulder, not a flat top. Only above belt.
        lo=int(r);hi=min(lo+1,41);t=r-lo;peak=peaks[lo]*(1-t)+peaks[hi]*t;k=crestcol[lo]*(1-t)+crestcol[hi]*t
        gap=peak-y;dist=abs(c-k)
        if peak>150 and y>124 and .55<dist<3.6 and gap>3:
            amount=14*max(0,1-abs(dist-1.6)/2)*smooth((y-124)/22)*envelope
            z=max(z,min(peak-5,y+amount))
        points[i]['y']=z
        assert (y>H)==(z>H) or abs(y-H)<1e-8,('section sign',i)
    edges=Counter();newtop=0;minarea=1e9
    for f,fi in zip(faces,parents):
        ids=[f[k] for k in 'abc'];n=normal(*(points[i] for i in ids));area=math.sqrt(sum(t*t for t in n));minarea=min(minarea,area);assert area>1e-5,('degenerate',fi)
        if fi<1804:assert n[1]>1e-5,('folded top',fi);newtop+=1
        elif fi<3608:assert n[1]<-1e-5
        for a,b in zip(ids,ids[1:]+ids[:1]):edges[a,b]+=1
    assert all(n==1 and edges[b,a]==1 for (a,b),n in edges.items()),'not closed oriented'
    for i,p in enumerate(points):
        assert p['x']==unchanged[i]['x'] and p['z']==unchanged[i]['z']
        if i<len(orig) and (i>=N or i//C<=5 or i//C>=33 or i in src['rim']):assert p==orig[i],('guard',i)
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
        if fi<1804:assert n[1]>0,('float32 folded face',fi)
    print('REWORK02B:',len(faces),'triangles;',newtop,'upper;',len(points)-len(orig),'cut vertices; section error',worst,'min double area',minarea)
    return {**src,'vertices':points,'faces':faces,'cornerUV':uvs}
def main():
    d=derive(json.loads(SRC.read_text(encoding='utf-8')));OUT.write_text(json.dumps(d,separators=(',',':'))+'\n',encoding='utf-8')
if __name__=='__main__':main()
