"""Upper-crown-only deformation of the exact CHUNK02 export. No new cage.
Unity coordinates: X/Z fixed, only selected Y values increase. Preserve faces,
slots, UV, rim and all triangles meeting or below the guarded flight plane.
"""
import bisect, copy, math, struct
from collections import Counter

ROWS, COLS = 34, 27
TOP = ROWS * COLS
FACES = 3668
GUARD = 78.01

def f32(x):
    return struct.unpack('<f', struct.pack('<f', x))[0]

def smooth(x):
    t = max(0., min(1., x))
    return t*t*(3-2*t)

def check(d):
    assert d['version']==1 and len(d['vertices'])==len(d['uv'])==2*TOP and len(d['faces'])==FACES
    assert len(d['rim'])==2*(ROWS+COLS)-4
    assert all(math.isfinite(p[k]) for p in d['vertices'] for k in ('x','y','z'))
    # The source generator writes top grid first; the bottom copies its XZ.
    for i in range(TOP):
        a,b=d['vertices'][i],d['vertices'][i+TOP]
        assert a['x']==b['x'] and a['z']==b['z'] and a['y']>b['y']
    assert all(0<=i<TOP for i in d['rim'])
    faces=[tuple(f[k] for k in ('a','b','c')) for f in d['faces']]
    assert all(len(set(f))==3 and min(f)>=0 and max(f)<2*TOP for f in faces)
    edges=Counter((a,b) for f in faces for a,b in zip(f,f[1:]+f[:1]))
    assert all(n==1 and edges[b,a]==1 for (a,b),n in edges.items())
    return faces

def interpolate(xs,ys,x):
    j=bisect.bisect_right(xs,x)-1
    if j<0:return ys[0]
    if j>=len(xs)-1:return ys[-1]
    return ys[j]+(ys[j+1]-ys[j])*(x-xs[j])/(xs[j+1]-xs[j])

def broaden(d):
    faces=check(d); old=d['vertices']; result=copy.deepcopy(d); new=result['vertices']
    protected=set(d['rim'])|set(range(TOP,2*TOP))
    for f in faces:
        if min(old[i]['y'] for i in f)<=GUARD:protected.update(f)
    stats=[]
    for r in range(ROWS):
        ids=list(range(r*COLS,(r+1)*COLS)); h=[old[i]['y'] for i in ids]
        # Cross-spine coordinate in the original CHUNK02 NE frame. XZ unchanged.
        xs=[math.sqrt(.75)*old[i]['x']-.5*old[i]['z'] for i in ids]
        assert all(b>a for a,b in zip(xs,xs[1:])), 'unexpected original cross profile'
        j=max(range(COLS),key=lambda j:h[j]); peak=h[j]; c=xs[j]
        if peak<105:continue
        # Widen around the actual measured row crest. Blend out before the lower
        # scarp; keep the crest sample and row maximum intact. No uniform cap.
        for k,i in enumerate(ids):
            if i in protected or k==j:continue
            x=xs[k]; dist=abs(x-c)
            if dist>=52:continue
            # 1.55 is the nominal width factor, with a smooth taper outside the crown.
            q=c+(x-c)/(1+.55*(1-smooth((dist-24)/28)))
            proposed=interpolate(xs,h,q)
            weight=smooth((h[k]-max(84.,peak-65.))/22.)
            lift=min(18.,max(0.,proposed-h[k])*weight)
            if lift>.025:new[i]['y']=min(peak,f32(h[k]+lift))
        nh=[new[i]['y'] for i in ids]
        def width(ys):
            level=peak-15.; out=0.
            for k in range(COLS-1):
                a,b=ys[k],ys[k+1]; length=xs[k+1]-xs[k]
                if a>=level and b>=level:out+=length
                elif (a>=level)!=(b>=level):out+=length*(max(a,b)-level)/abs(b-a)
            return out
        a,b=width(h),width(nh)
        stats.append((r,peak,a,b))
    changed=[i for i,(a,b) in enumerate(zip(old,new)) if a!=b]
    assert changed and not (set(changed)&protected)
    assert all(a['x']==b['x'] and a['z']==b['z'] and b['y']>=a['y'] and b['y']-a['y']<=18.001 for a,b in zip(old,new))
    assert max(a['y'] for a in old)==max(a['y'] for a in new)
    assert result['faces']==d['faces'] and result['rim']==d['rim'] and result['uv']==d['uv']
    # The same exact triangles cross Y78, with bit-identical coordinates.
    def crossing(verts):
        return [(f,tuple(tuple(verts[i][k] for k in ('x','y','z')) for i in f)) for f in faces if min(verts[i]['y'] for i in f)<=78.001<max(verts[i]['y'] for i in f)]
    assert crossing(old)==crossing(new) and crossing(old)
    # XZ projection untouched: top triangles remain nonfolded and nondegenerate.
    # Bottom/rim are unchanged. Vertical-only moves cannot self-intersect this heightfield.
    for f in faces:
        a,b,c=(new[i] for i in f);p=[b[k]-a[k] for k in ('x','y','z')];q=[c[k]-a[k] for k in ('x','y','z')]
        n=(p[1]*q[2]-p[2]*q[1],p[2]*q[0]-p[0]*q[2],p[0]*q[1]-p[1]*q[0]);assert sum(v*v for v in n)>1e-8
    return result,{'changed':len(changed),'maxLift':max(new[i]['y']-old[i]['y'] for i in changed),'protected':len(protected),'rows':stats}
