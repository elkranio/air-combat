"""Southward continuation of G3. Author a new solid, never change the accepted one.
World coordinates X/Y/Z; heightfield lookup is exact piecewise-linear interpolation.
"""
import math
from collections import defaultdict, Counter
import numpy as np

class Surface:
    def __init__(self, triangles, labels=None):
        self.p=np.asarray(triangles,dtype=float); self.labels=labels; self.cells=defaultdict(list)
        for i,p in enumerate(self.p):
            lo=np.floor(p[:,[0,2]].min(axis=0)/24).astype(int); hi=np.floor(p[:,[0,2]].max(axis=0)/24).astype(int)
            for x in range(lo[0],hi[0]+1):
                for z in range(lo[1],hi[1]+1):self.cells[x,z].append(i)
    def at(self,x,z):
        best=None; label=0
        for i in self.cells.get((math.floor(x/24),math.floor(z/24)),()):
            a,b,c=self.p[i]; u=b-a; v=c-a; dx=x-a[0]; dz=z-a[2]; det=u[0]*v[2]-u[2]*v[0]
            if abs(det)<1e-8:continue
            j=(dx*v[2]-dz*v[0])/det; k=(u[0]*dz-u[2]*dx)/det
            if min(j,k)>=-1e-7 and j+k<=1+1e-7:
                h=a[1]+j*u[1]+k*v[1]
                if best is None or h>best:best=h; label=0 if self.labels is None else int(self.labels[i])
        return best,label

def smooth(t):t=max(0.,min(1.,t));return t*t*(3-2*t)
def interp(xs,ys,x):return float(np.interp(x,xs,ys))
def coord(p):return [p['x'],p['y'],p['z']]
def atlas(x,z,l,ox,oz):
    # Same E atlas tiles/linear noise, world scale 500u. Local coordinates stay inside padded tile.
    u=(x-ox+250)/500;v=(z-oz+250)/500
    assert 0<=u<=1 and 0<=v<=1,(u,v)
    return dict(x=float((l%2*1024+8+u*1008)/2048),y=float(1-(l//2*1024+8+(1-v)*1008)/2048))

def make(old,ground,end_z,variant):
    ov=np.array([coord(p) for p in old['vertices']]); of=np.array([[f[k] for k in ('a','b','c')] for f in old['faces']]); pts=ov[of]
    n=np.cross(pts[:,1]-pts[:,0],pts[:,2]-pts[:,0]); top=n[:,1]>1e-6
    previous=Surface(pts[top],np.array([f['label'] for f in old['faces']])[top])
    high=ov[ov[:,1]>=112]; assert len(high)>0
    # Locate the actual southern high flank, not a guessed copy/paste transform.
    jz=float(high[:,2].min()+8); xx=np.arange(ov[:,0].min(),ov[:,0].max(),2.)
    heights=[previous.at(x,jz)[0] for x in xx]; jx=float(xx[max(range(len(xx)),key=lambda i:heights[i] if heights[i] is not None else -1e9)])
    jh=previous.at(jx,jz)[0];assert jh>105,(jx,jz,jh)
    def floor(x,z):
        h=ground(x,z);assert h is not None,('no F at',x,z);return float(h)
    # t positive south. This is almost vertical in the fixed M01 map view.
    T=[-65,-52,-40,-30,-22,-14,-7,0,8,17,28,40,52,64,76,88,100,112,124,136,148,160,172,184,197,210,224,239,255,272,290,308]
    W=[-140,-122,-105,-90,-76,-63,-51,-40,-30,-20,-10,0,10,20,30,40,50,62,75,90,106,123,140]
    S=[0,36,72,110,145,180,215,248,275,308]
    # Varied connected peaks/saddle, broader crown, steep east-facing rock.
    PEAK=[jh-floor(jx,jz),126,158,138,116,146,153,104,55,0]
    SHIFT=[0,4,11,15,7,-4,-10,-6,3,7]
    # Keep the collar at its original physical length; scale only the south.
    length=jz-end_z; assert 200<=length<=550,('unexpected continuation length',length,jz,end_z)
    scale=length/308
    if variant==5:
        PEAK=[jh-floor(jx,jz),139,145,124,154,144,122,142,63,0]
        SHIFT=[0,-8,-18,-27,-34,-36,-29,-23,-17,-12]
        drift=-.08
    else:
        PEAK=[jh-floor(jx,jz),135,157,142,124,153,148,136,68,0]
        SHIFT=[0,5,14,22,18,8,-2,-10,-14,-18]
        drift=.08
    # Increase longitudinal density when stretched (no larger faces than 04).
    if scale>1.10:
        T=[t for t in T if t<0]+[float(t) for t in np.linspace(0,308,math.ceil(length/11)+1)]
    def xy(t,w):
        distance=t if t<=0 else t*scale
        return jx+interp(S,SHIFT,t)+drift*max(0,distance)+w*(.84+.16*math.exp(-((t-135)/110)**2)), jz-distance
    def profile(t,w):
        shift=4*math.sin(t/31)+3*math.sin(t/17)
        q=w-shift
        # Asymmetric broad top and broad rock band reaching down the near flank.
        frac=interp([-140,-115,-90,-66,-46,-30,-17,-7,8,20,33,49,66,85,110,140], [0,.03,.13,.32,.56,.78,.95,1,1,.94,.78,.53,.30,.15,.035,0],q)
        h=interp(S,PEAK,t)*frac
        h+=12*math.exp(-((t-94)/34)**2-((q-51)/24)**2)+10*math.exp(-((t-204)/27)**2-((q-43)/22)**2)
        h-=8*math.exp(-((t-147+.22*q)/14)**2-((q-45)/29)**2)
        h+=2.8*math.sin((t+.36*w)/14)*math.exp(-((q-36)/34)**2)*smooth(t/50)*smooth((308-t)/50)
        return max(0,h)*smooth((140-abs(w))/23)*smooth((308-t)/28)
    def height(t,w):
        x,z=xy(t,w); g=floor(x,z); ph=profile(max(t,0),w)
        if t<=0:
            h,_=previous.at(x,z); taper=smooth((t+65)/30)*smooth((140-abs(w))/23)
            # At the northern end submerge into old solid; near junction cross
            # its surface obliquely rather than lay a coplanar duplicate on it.
            off=-5+7*smooth((t+22)/22)
            h=g if h is None else h+off
            relief=max(0,h-g)*taper
            return x,g+relief-3*(1-smooth(relief/8)),z
        # Carry the actual section of G3 into the new authored section, then
        # release it into a distinct southbound massif over 55 world units.
        sx,_=xy(0,w); h,_=previous.at(sx,jz)
        joint=max(0,(h+2 if h is not None else floor(sx,jz))-floor(sx,jz))*smooth((140-abs(w))/23)
        a=smooth(t/55); relief=(1-a)*joint+a*ph
        return x,g+relief-3*(1-smooth(relief/8)),z
    nv=len(W); nr=len(T); v=[]; params=[]
    for i,t0 in enumerate(T):
        for j,w0 in enumerate(W):
            rim=i in (0,nr-1) or j in (0,nv-1)
            t=t0+(0 if rim or abs(t0)<1 else min(1.35,.20*min(t0-T[i-1],T[i+1]-t0))*math.sin(i*12.23+j*7.13));w=w0+(0 if rim else 2.0*math.sin(i*5.31-j*11.77))
            x,y,z=height(t,w)
            if rim:y=floor(x,z)-6
            v.append([x,y,z]);params.append((t,w))
    rim=list(range(nv))+[i*nv+nv-1 for i in range(1,nr)]+[(nr-1)*nv+j for j in range(nv-2,-1,-1)]+[i*nv for i in range(nr-2,0,-1)]
    for a,b in zip(rim,rim[1:]+rim[:1]):
        p,q=v[a],v[b];steps=max(1,math.ceil(math.hypot(p[0]-q[0],p[2]-q[2])/3));excess=max(p[1]+(q[1]-p[1])*k/steps-floor(p[0]+(q[0]-p[0])*k/steps,p[2]+(q[2]-p[2])*k/steps)+4 for k in range(steps+1))
        if excess>0:v[a][1]-=excess;v[b][1]-=excess
    faces=[];labels=[]
    def normal(f):
        a,b,c=np.array([v[k] for k in f]);n=np.cross(b-a,c-a);return n/np.linalg.norm(n)
    def tri(a,b,c,l):faces.append((a,b,c));labels.append(l)
    for i in range(nr-1):
        for j in range(nv-1):
            a=i*nv+j;b=a+1;d=a+nv;c=d+1
            p=[(a,b,c),(a,c,d)];q=[(a,b,d),(b,c,d)]
            # X increases across the row; Z decreases with t, so these
            # winding candidates are upward-facing in Unity world coordinates.
            for f in max((p,q),key=lambda pair:float(normal(pair[0])@normal(pair[1]))):
                n=normal(f);assert n[1]>0,('folded',i,j)
                x,y,z=np.mean([v[k] for k in f],axis=0);t,w=np.mean([params[k] for k in f],axis=0); h=y-floor(x,z)
                oldh,oldl=previous.at(x,z)
                # Match existing G3 labels at the overlapping join, then use
                # deliberate broad regions, not thresholding each normal.
                if t<15 and oldh is not None and abs(y-oldh)<18:l=oldl
                else:
                    snowline=interp([0,72,145,215,308],[130,135,125,133,145],t)+5*math.sin(t/24)
                    rockedge=interp([0,35,85,128,165,208,250,308],[48,58,77,65,57,79,52,0],t)
                    if h>snowline and -18<w<29 and n[1]>.40:l=2
                    elif h>29 and -52<w<rockedge and (h>54 or abs(w)<40):l=1
                    else:l=0
                tri(*f,l)
    # Remove isolated one-face grass/rock/snow specks, preserve join paint.
    edges=defaultdict(list)
    for i,f in enumerate(faces):
        for a,b in zip(f,f[1:]+f[:1]):edges[tuple(sorted((a,b)))].append(i)
    adj=defaultdict(list)
    for ids in edges.values():
        if len(ids)==2:a,b=ids;adj[a].append(b);adj[b].append(a)
    for _ in range(2):
        new=labels.copy()
        for i,ns in adj.items():
            if len(ns)==3 and len(set(labels[j] for j in ns))==1 and min(params[k][0] for k in faces[i])>18:new[i]=labels[ns[0]]
        labels=new
    N=len(v);topcount=len(faces);bottom=min(p[1] for p in v)-30
    v.extend([[x,bottom,z] for x,y,z in v[:N]])
    for a,b,c in faces[:]:tri(a+N,c+N,b+N,0)
    # rim direction matches the top boundary? determine explicitly.
    directed=Counter((a,b) for f in faces[:topcount] for a,b in zip(f,f[1:]+f[:1]))
    for a,b in zip(rim,rim[1:]+rim[:1]):
        if directed[a,b]==0:a,b=b,a
        assert directed[a,b]==1
        tri(b,a,a+N,0);tri(b,a+N,b+N,0)
    v=np.asarray(v,dtype=np.float32); f=np.array(faces); normals=np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]])
    assert np.all(np.linalg.norm(normals,axis=1)>1e-5) and (normals[:topcount,1]>0).all()
    count=Counter((a,b) for f in faces for a,b in zip(f,f[1:]+f[:1]));assert all(c==1 and count[b,a]==1 for (a,b),c in count.items())
    new=Surface(v[f[:topcount]])
    # Verify a broad physical overlap at flight altitude, not just touching
    # footprints or two decorative peaks separated by an invisible gap.
    probes=[]
    for dz in (-8,0,8):
        for dx in (-8,0,8):
            x,z=jx+dx,jz+dz; a,_=previous.at(x,z);b,_=new.at(x,z)
            if a is not None and b is not None and min(a,b)>85:probes.append(dict(x=float(x),y=78.,z=float(z)))
    assert len(probes)>=6,('insufficient Y78 overlap',len(probes),jx,jz)
    # Continuous blocked path along the new ridge up to its southern taper.
    path=[]
    for t in np.linspace(0,248,max(32,math.ceil(248*scale/8)+1)):
        x,z=xy(t,0);h,_=new.at(x,z);assert h is not None and h>80,('gap in southern ridge',t,h);path.append(dict(x=float(x),y=78.,z=float(z)))
    # Atlas covers one chunk at the accepted world scale; for longer end pieces
    # fit the full footprint inside the padded tile without clipping.
    center=(v[:,[0,2]].min(axis=0)+v[:,[0,2]].max(axis=0))/2
    span=max(500.,float(np.ptp(v[:,[0,2]],axis=0).max())+2)
    uv=[atlas((float(v[k,0])-center[0])*500/span,(float(v[k,2])-center[1])*500/span,l,0,0) for f,l in zip(faces,labels) for k in f]
    d=dict(version=1,vertices=[dict(x=float(x),y=float(y),z=float(z)) for x,y,z in v],faces=[dict(a=a,b=b,c=c,slot=0,label=l) for (a,b,c),l in zip(faces,labels)],cornerUV=uv,rim=rim,overlap=probes,spine=path)
    stats=dict(topFaces=topcount,totalFaces=len(faces),joinX=jx,joinZ=jz,joinY=jh,overlapSamples=len(probes),southZ=float(v[:,2].min()),labels=dict(Counter(labels[:topcount])))
    if variant==6:
        # Require a full-width blocked transect beyond the operation boundary.
        # Probes are evaluated again with the exact Unity union on installation.
        boundary=end_z+410
        for z in (boundary,boundary-80,boundary-160,boundary-220):
            t=(jz-z)/scale;assert 0<=t<=248,('terminal coverage outside spine',t,z)
            for w in (-16,0,16):
                x,z2=xy(t,w); h,_=new.at(x,z2);assert h is not None and h>85,('terminal transect gap',x,z2,h)
                path.append(dict(x=float(x),y=78.,z=float(z2)))
    return d,stats
