"""Complete the western ridge north of CHUNK08 using nine authored profiles. Preserve predecessors."""
import math
from collections import defaultdict, Counter
import numpy as np

class Surface:
    def __init__(self, triangles, labels=None):
        self.p=np.asarray(triangles,dtype=float); self.labels=labels; self.cells=defaultdict(list)
        for i,p in enumerate(self.p):
            lo=np.floor(p[:,[0,2]].min(axis=0)/24).astype(int); hi=np.floor(p[:,[0,2]].max(axis=0)/24).astype(int)
            for x in range(lo[0],hi[0]+1):
                for z in range(lo[1],hi[1]+1): self.cells[x,z].append(i)
    def at(self,x,z):
        best=None; label=0
        for i in self.cells.get((math.floor(x/24),math.floor(z/24)),()):
            a,b,c=self.p[i]; u=b-a; v=c-a; dx=x-a[0]; dz=z-a[2]; det=u[0]*v[2]-u[2]*v[0]
            if abs(det)<1e-8: continue
            j=(dx*v[2]-dz*v[0])/det; k=(u[0]*dz-u[2]*dx)/det
            if min(j,k)>=-1e-7 and j+k<=1+1e-7:
                h=a[1]+j*u[1]+k*v[1]
                if best is None or h>best: best=h; label=0 if self.labels is None else int(self.labels[i])
        return best,label

def smooth(t): t=max(0.,min(1.,t)); return t*t*(3-2*t)
def interp(xs,ys,x): return float(np.interp(x,xs,ys))
def coord(p): return [p['x'],p['y'],p['z']]
def atlas(x,z,l,ox,oz):
    u=(x-ox+250)/500; v=(z-oz+250)/500
    assert 0<=u<=1 and 0<=v<=1,(u,v)
    return dict(x=float((l%2*1024+8+u*1008)/2048),y=float(1-(l//2*1024+8+(1-v)*1008)/2048))

def locate(old):
    ov=np.array([coord(p) for p in old['vertices']]); of=np.array([[f[k] for k in ('a','b','c')] for f in old['faces']]); pts=ov[of]
    n=np.cross(pts[:,1]-pts[:,0],pts[:,2]-pts[:,0]); top=n[:,1]>1e-6
    previous=Surface(pts[top],np.array([f['label'] for f in old['faces']])[top])
    high=ov[ov[:,1]>=112]; assert len(high)>0
    jz=float(high[:,2].max()-8); xx=np.arange(ov[:,0].min(),ov[:,0].max(),2.)
    heights=[previous.at(x,jz)[0] for x in xx]; jx=float(xx[max(range(len(xx)),key=lambda i:heights[i] if heights[i] is not None else -1e9)])
    jh=previous.at(jx,jz)[0]; assert jh>105,(jx,jz,jh)
    return jx,jz,jh,previous

# Nine hand-authored profiles: length budget, centerline offsets relative to the
# real 08 join, width, peak elevations above F, secondary buttress and snowline.
# Offsets describe the northward path rather than cumulative random drift.
PROFILES=[
 (0.100,[-12,8,35,60,78,87,85,78,66],1.10,[146,158,142,121,134,157,150,119,72],14,132),
 (0.108,[55,33,5,-25,-57,-84,-97,-104,-102],.88,[123,132,142,118,123,136,127,116,68],8,130),
 (0.119,[-112,-138,-155,-165,-153,-129,-99,-72,-58],1.21,[132,157,168,152,130,148,164,141,80],21,137),
 (0.093,[-52,-34,-10,14,30,44,55,61,64],.83,[122,143,130,117,129,142,126,120,67],8,132),
 (0.116,[73,91,104,113,109,91,70,42,18],1.13,[135,158,163,148,123,140,159,137,77],16,135),
 (0.105,[0,-22,-48,-65,-77,-76,-65,-50,-36],.95,[122,146,153,131,117,128,144,135,72],11,132),
 (0.114,[-39,-54,-67,-79,-92,-99,-92,-75,-59],1.17,[133,149,164,145,124,141,160,139,79],20,136),
 (0.116,[-39,-15,14,38,61,80,87,92,95],.90,[126,138,151,134,120,145,151,130,74],10,133),
 (0.129,[104,122,140,153,158,153,140,123,108],1.12,[137,155,166,149,134,156,165,145,82],18,138),
]

def make(old,ground,end_z,variant,anchor_x):
    jx,jz,jh,previous=locate(old)
    def floor(x,z):
        h=ground(x,z); assert h is not None,('no F at',x,z); return float(h)
    T=[-65,-52,-40,-30,-22,-14,-7,0,8,17,28,40,52,64,76,88,100,112,124,136,148,160,172,184,197,210,224,239,255,272,290,308]
    W=[-140,-122,-105,-90,-76,-63,-51,-40,-30,-20,-10,0,10,20,30,40,50,62,75,90,106,123,140]
    S=[0,36,72,110,145,180,215,248,275,308]
    length=end_z-jz
    assert 200<=length<=550,('unexpected continuation length',variant,length,jz,end_z)
    scale=length/308
    _, offsets, width, peaks, buttress, snowbase=PROFILES[variant-9]
    PEAK=[jh-floor(jx,jz)]+peaks
    SHIFT=[0.]+[anchor_x+q-jx for q in offsets]
    # Width and asymmetry change within the chunk. Transition from actual joint
    # width gently, and use slightly different crown profiles for each section.
    if scale>1.10:
        T=[t for t in T if t<0]+[float(t) for t in np.linspace(0,308,math.ceil(length/11)+1)]
    def xy(t,w):
        distance=t if t<=0 else t*scale
        wscale=(1+(width-1)*smooth(t/65))*(.88+.12*math.exp(-((t-135)/110)**2))
        wscale*=1+.08*math.sin(max(0,t)/308*math.pi)*math.sin(variant*1.6)
        return jx+interp(S,SHIFT,t)+w*wscale, jz+distance
    def profile(t,w):
        shift=5*math.sin(t/29+variant*.83)+3*math.sin(t/15+variant*.4)
        q=(w-shift)*(1+.12*math.sin(variant*1.3)*(1 if w>0 else -1))
        frac=interp([-140,-115,-90,-66,-46,-30,-17,-7,8,20,33,49,66,85,110,140],[0,.03,.13,.32,.56,.78,.95,1,1,.94,.78,.53,.30,.15,.035,0],q)
        h=interp(S,PEAK,t)*frac
        h+=buttress*math.exp(-((t-(65+variant%4*13))/37)**2-((q-46)/27)**2)+(.7*buttress)*math.exp(-((t-(176+variant%3*16))/31)**2-((q+40)/29)**2)
        h-=7*math.exp(-((t-(132+variant%3*16)+.18*q)/16)**2-((q-38)/26)**2)
        h+=3.0*math.sin((t+.34*w)/13)*math.exp(-((q-32)/34)**2)*smooth(t/50)*smooth((308-t)/50)
        return max(0,h)*smooth((140-abs(w))/23)*smooth((308-t)/28)
    def height(t,w):
        x,z=xy(t,w); g=floor(x,z); ph=profile(max(t,0),w)
        if t<=0:
            h,_=previous.at(x,z); taper=smooth((t+65)/30)*smooth((140-abs(w))/23)
            off=-5+7*smooth((t+22)/22)
            h=g if h is None else h+off
            relief=max(0,h-g)*taper
            return x,g+relief-3*(1-smooth(relief/8)),z
        sx,_=xy(0,w); h,_=previous.at(sx,jz)
        joint=max(0,(h+2 if h is not None else floor(sx,jz))-floor(sx,jz))*smooth((140-abs(w))/23)
        a=smooth(t/55); relief=(1-a)*joint+a*ph
        return x,g+relief-3*(1-smooth(relief/8)),z
    nv=len(W); nr=len(T); v=[]; params=[]
    for i,t0 in enumerate(T):
        for j,w0 in enumerate(W):
            rim=i in (0,nr-1) or j in (0,nv-1)
            t=t0+(0 if rim or abs(t0)<1 else min(1.35,.20*min(t0-T[i-1],T[i+1]-t0))*math.sin(i*12.23+j*7.13+variant*1.17)); w=w0+(0 if rim else 2.0*math.sin(i*5.31-j*11.77+variant*.91))
            x,y,z=height(t,w)
            if rim: y=floor(x,z)-6
            v.append([x,y,z]); params.append((t,w))
    rim=list(range(nv))+[i*nv+nv-1 for i in range(1,nr)]+[(nr-1)*nv+j for j in range(nv-2,-1,-1)]+[i*nv for i in range(nr-2,0,-1)]
    for a,b in zip(rim,rim[1:]+rim[:1]):
        p,q=v[a],v[b]; steps=max(1,math.ceil(math.hypot(p[0]-q[0],p[2]-q[2])/3)); excess=max(p[1]+(q[1]-p[1])*k/steps-floor(p[0]+(q[0]-p[0])*k/steps,p[2]+(q[2]-p[2])*k/steps)+4 for k in range(steps+1))
        if excess>0: v[a][1]-=excess; v[b][1]-=excess
    faces=[]; labels=[]
    def normal(f):
        a,b,c=np.array([v[k] for k in f]); n=np.cross(b-a,c-a); return n/np.linalg.norm(n)
    def tri(a,b,c,l): faces.append((a,b,c)); labels.append(l)
    for i in range(nr-1):
        for j in range(nv-1):
            a=i*nv+j; b=a+1; d=a+nv; c=d+1
            p=[(a,c,b),(a,d,c)]; q=[(a,d,b),(b,d,c)]
            for f in max((p,q),key=lambda pair:float(normal(pair[0])@normal(pair[1]))):
                n=normal(f); assert n[1]>0,('folded',i,j)
                x,y,z=np.mean([v[k] for k in f],axis=0); t,w=np.mean([params[k] for k in f],axis=0); h=y-floor(x,z)
                oldh,oldl=previous.at(x,z)
                if t<15 and oldh is not None and abs(y-oldh)<18: l=oldl
                else:
                    snowline=snowbase+interp([0,72,145,215,308],[-3,2,-4,4,12],t)+4*math.sin(t/26+variant)
                    rockedge=interp([0,35,85,128,165,208,250,308],[50,65,84,71,62,81,62,0],t)+8*math.sin(t/55+variant)
                    if h>snowline and -18<w<29 and n[1]>.40: l=2
                    elif h>29 and -54<w<rockedge and (h>54 or abs(w)<42): l=1
                    else: l=0
                tri(*f,l)
    edges=defaultdict(list)
    for i,f in enumerate(faces):
        for a,b in zip(f,f[1:]+f[:1]): edges[tuple(sorted((a,b)))].append(i)
    adj=defaultdict(list)
    for ids in edges.values():
        if len(ids)==2: a,b=ids; adj[a].append(b); adj[b].append(a)
    for _ in range(2):
        new=labels.copy()
        for i,ns in adj.items():
            if len(ns)==3 and len(set(labels[j] for j in ns))==1 and min(params[k][0] for k in faces[i])>18: new[i]=labels[ns[0]]
        labels=new
    N=len(v); topcount=len(faces); bottom=min(p[1] for p in v)-30
    v.extend([[x,bottom,z] for x,y,z in v[:N]])
    for a,b,c in faces[:]: tri(a+N,c+N,b+N,0)
    directed=Counter((a,b) for f in faces[:topcount] for a,b in zip(f,f[1:]+f[:1]))
    for a,b in zip(rim,rim[1:]+rim[:1]):
        if directed[a,b]==0: a,b=b,a
        assert directed[a,b]==1
        tri(b,a,a+N,0); tri(b,a+N,b+N,0)
    v=np.asarray(v,dtype=np.float32); f=np.array(faces); normals=np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]])
    assert np.all(np.linalg.norm(normals,axis=1)>1e-5) and (normals[:topcount,1]>0).all()
    count=Counter((a,b) for f in faces for a,b in zip(f,f[1:]+f[:1])); assert all(c==1 and count[b,a]==1 for (a,b),c in count.items())
    new=Surface(v[f[:topcount]])
    probes=[]
    for dz in (-8,0,8):
        for dx in (-8,0,8):
            x,z=jx+dx,jz+dz; a,_=previous.at(x,z); b,_=new.at(x,z)
            if a is not None and b is not None and min(a,b)>85: probes.append(dict(x=float(x),y=78.,z=float(z)))
    assert len(probes)>=6,('insufficient Y78 overlap',len(probes),jx,jz)
    path=[]
    for t in np.linspace(0,248,max(32,math.ceil(248*scale/8)+1)):
        x,z=xy(t,0); h,_=new.at(x,z); assert h is not None and h>80,('gap in northern ridge',t,h); path.append(dict(x=float(x),y=78.,z=float(z)))
    center=(v[:,[0,2]].min(axis=0)+v[:,[0,2]].max(axis=0))/2
    span=max(500.,float(np.ptp(v[:,[0,2]],axis=0).max())+2)
    uv=[atlas((float(v[k,0])-center[0])*500/span,(float(v[k,2])-center[1])*500/span,l,0,0) for f0,l in zip(faces,labels) for k in f0]
    d=dict(version=1,vertices=[dict(x=float(x),y=float(y),z=float(z)) for x,y,z in v],faces=[dict(a=a,b=b,c=c,slot=0,parent=0,label=l) for (a,b,c),l in zip(faces,labels)],cornerUV=uv,rim=rim,overlap=probes,spine=path)
    stats=dict(topFaces=topcount,totalFaces=len(faces),joinX=jx,joinZ=jz,joinY=jh,overlapSamples=len(probes),northZ=float(v[:,2].max()),labels=dict(Counter(labels[:topcount])))
    return d,stats

def assemble(old,ground,boundary):
    anchor_x,_,_,_=locate(old)
    start=max(p['z'] for p in old['vertices']); terminal=boundary+410.
    assert -130<=start<=150, ('unexpected 08 extent',start)
    assert terminal<=3100., ('terminal outside intended F margin',terminal)
    total=terminal-start
    progress=0.; result=[]; stats=[]
    for i,profile in enumerate(PROFILES):
        progress+=profile[0]
        end=terminal if i==len(PROFILES)-1 else start+total*progress
        new,st=make(old,ground,end,9+i,anchor_x)
        result.append(new);stats.append(st);old=new
    assert abs(stats[-1]['northZ']-terminal)<.01
    # Check blocked cross-sections at the actual operation boundary and beyond.
    # Select the strongest section from all new solids (boundary can fall in a join).
    surfaces=[]
    for d in result:
        v=np.asarray([coord(p) for p in d['vertices']]);f=np.asarray([[p[k] for k in ('a','b','c')] for p in d['faces']]); pts=v[f]
        n=np.cross(pts[:,1]-pts[:,0],pts[:,2]-pts[:,0]);surfaces.append(Surface(pts[n[:,1]>1e-6]))
    terminal_probes=[]
    # Sample the entire spine, including intervals between the individual join probes.
    for z in np.arange(stats[0]['joinZ'],boundary+221,8):
        best=None
        for x in np.arange(anchor_x-230,anchor_x+230,8.):
            hs=[s.at(x,z)[0] for s in surfaces];h=max((v for v in hs if v is not None),default=-1e9)
            if best is None or h>best[0]:best=(h,x)
        assert best and best[0]>85,('combined spine gap',z,best)
        terminal_probes.append(dict(x=float(best[1]),y=78.,z=float(z)))
    for z in np.arange(boundary,boundary+221,20):
        best=None
        for x in np.arange(anchor_x-230,anchor_x+230,4.):
            hs=[s.at(x,z)[0] for s in surfaces];h=max((v for v in hs if v is not None),default=-1e9)
            if best is None or h>best[0]:best=(h,x)
        assert best and best[0]>92,('terminal gap',z,best)
        for dx in (-12,0,12):
            x=best[1]+dx;h=max((v for s in surfaces if (v:=s.at(x,z)[0]) is not None),default=-1e9)
            assert h>85,('terminal flank gap',x,z,h)
            terminal_probes.append(dict(x=float(x),y=78.,z=float(z)))
    return result,stats,terminal_probes
