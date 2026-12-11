"""M01 CHUNK03: denser bespoke mountain with cleaner material regions.
Deterministic authored field; no previous ridge mesh and no random geometry.
Coordinates are Blender XYZ (east, north, altitude) relative to the chosen world XZ anchor.
"""
import math
ORIGIN=(-150.,-720.)
PALETTE={'Grass':'#6E9558','Rock':'#777579','Snow':'#E6DAC8'}
NOISE={'A':0.,'B':.05,'C':.09}
UV_MIN=-250.;UV_SIZE=500.
U=[-186,-172,-158,-145,-132,-120,-108,-96,-84,-72,-60,-48,-36,-24,-12,0,12,26,40,56,72,90,108,126,144,162,174,186]
V=[-138,-123,-109,-96,-84,-72,-61,-50,-39,-29,-19,-9,1,12,24,37,51,66,82,99,117,136]
ROW_SHIFT=[-11,-15,-16,-15,-13,-10,-8,-7,-5,-4,-2,0,2,5,8,10,11,9,6,4,2,1,0,-1,-2,-4,-6,-8]
ROW_WIDTH=[.72,.77,.81,.85,.89,.93,.96,1.00,1.03,1.06,1.08,1.10,1.12,1.14,1.15,1.16,1.16,1.15,1.13,1.11,1.08,1.04,.99,.95,.90,.84,.78,.72]
ROOT3=math.sqrt(.75)

def gauss(x,c,s):
    return math.exp(-((x-c)/s)**2)

def smooth(a,b,x):
    if x<=a:return 0.
    if x>=b:return 1.
    t=(x-a)/(b-a)
    return t*t*(3-2*t)

def xy(i,j):
    u=U[i]
    v=V[j]*ROW_WIDTH[i]+ROW_SHIFT[i]
    # authored spine skew to avoid a pure regular grid and keep the main crest moving
    skew=(7*math.sin((u+36.)*.025)+4*math.sin((u-20.)*.061))*(0.15+0.85*smooth(-30,80,v))
    x=.5*u+ROOT3*(v+skew)
    y=ROOT3*u-.5*(v+skew)
    return x,y,u,v

def relief(u,v):
    # Broad base mass and supporting shoulder.
    base=26*gauss(v,-24,88)*(0.58+0.42*gauss(u,10,170))
    shoulder=30*gauss(v,18+8*math.sin((u+20)*.03),60)*(0.45+0.55*gauss(u,18,150))
    # Main cliff-side crest line.
    crest_center=66+14*math.sin((u-18)*.032)+8*math.sin((u+70)*.07)
    crest=82*gauss(v,crest_center,28)*(0.42+0.58*gauss(u,48,130))
    # Distinct peaks and saddle.
    peak_a=26*gauss(u,-14,24)*gauss(v,72,18)
    peak_b=42*gauss(u,92,28)*gauss(v,98,20)
    peak_c=20*gauss(u,144,18)*gauss(v,88,18)
    saddle=-24*gauss(u,48,28)*gauss(v,84,20)
    # Secondary ribs / breaks on the rock face.
    rib1=18*gauss(v,78,16)*gauss(u,6,26)
    rib2=22*gauss(v,86,14)*gauss(u,68,22)
    rib3=16*gauss(v,74,14)*gauss(u,122,20)
    notch=-14*gauss(u,-70,24)*gauss(v,58,20)
    # Gentle grass-side undulations.
    grass_wave=8*gauss(v,-12,68)*(0.6*math.sin((u+45)*.055)+0.4*math.sin((u-10)*.11))
    h=base+shoulder+crest+peak_a+peak_b+peak_c+saddle+rib1+rib2+rib3+notch+grass_wave
    # Fade down towards the perimeter so the rim can be buried cleanly.
    fu=min(smooth(-186,-154,u),1-smooth(154,186,u))
    fv=min(smooth(-138,-110,v),1-smooth(110,136,v))
    return h*max(0.,fu)*max(0.,fv)

def make_cage(sample):
    nr,nc=len(U),len(V)
    top=[]
    meta=[]
    for i in range(nr):
        for j in range(nc):
            x,y,u,v=xy(i,j)
            h=relief(u,v)
            if i in (0,nr-1) or j in (0,nc-1):
                h=-6.
            top.append((x,y,float(sample(x,y))+h))
            meta.append((u,v,h))
    rim=[i for i in range(nc)] + [i*nc+nc-1 for i in range(1,nr)] + [(nr-1)*nc+j for j in range(nc-2,-1,-1)] + [i*nc for i in range(nr-2,0,-1)]
    for a,b in zip(rim,rim[1:]+rim[:1]):
        p,q=top[a],top[b]
        count=max(1,math.ceil(math.hypot(q[0]-p[0],q[1]-p[1])/3.))
        excess=max((p[2]+(q[2]-p[2])*k/count)-sample(p[0]+(q[0]-p[0])*k/count,p[1]+(q[1]-p[1])*k/count)+4. for k in range(count+1))
        if excess>0:
            top[a]=(p[0],p[1],p[2]-excess);top[b]=(q[0],q[1],q[2]-excess)
    N=len(top); bottom_z=min(p[2] for p in top)-30.
    verts=top+[(x,y,bottom_z) for x,y,z in top]
    faces=[];slots=[]
    def tri(a,b,c,s): faces.append((a,b,c)); slots.append(s)
    def idx(i,j): return i*nc+j
    def cross(a,b,c):
        p,q,r=[verts[k] for k in (a,b,c)]
        u=[q[k]-p[k] for k in range(3)]; v=[r[k]-p[k] for k in range(3)]
        return (u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0])
    def normal(f):
        c=cross(*f); l=math.sqrt(sum(v*v for v in c)); return tuple(v/l for v in c)
    def score(pair):
        a,b=[normal(f) for f in pair]; return sum(x*y for x,y in zip(a,b))
    def classify(f):
        n=normal(f); up=max(0.,min(1.,n[2]))
        u=sum(meta[i][0] for i in f)/3.
        v=sum(meta[i][1] for i in f)/3.
        h=sum(meta[i][2] for i in f)/3.
        steep=1-up
        snowline=86+6*math.sin((u-10)*.05)
        if h>snowline and v>40 and up>.34:
            return 2
        if (v>26 and h>22 and (steep>.16 or h>62)) or (v>58 and h>14) or (h>46 and up<.88):
            return 1
        return 0
    for i in range(nr-1):
        for j in range(nc-1):
            a,b,c,d=idx(i,j),idx(i,j+1),idx(i+1,j+1),idx(i+1,j)
            p=[(a,b,c),(a,c,d)]; q=[(a,b,d),(b,c,d)]
            pair=p if score(p)>=score(q) else q
            for f in pair:
                assert cross(*f)[2]>0, ('folded top',i,j)
                s=classify(f)
                tri(*f,s); tri(f[0]+N,f[2]+N,f[1]+N,0)
    for a,b in zip(rim,rim[1:]+rim[:1]):
        tri(b,a,a+N,0); tri(b,a+N,b+N,0)
    uv=[((x-UV_MIN)/UV_SIZE,(y-UV_MIN)/UV_SIZE) for x,y,z in verts]
    return verts,faces,slots,rim,uv

if __name__=='__main__':
    v,f,s,r,uv=make_cage(lambda x,y:10.)
    from collections import Counter
    edges=Counter((a,b) for t in f for a,b in zip(t,t[1:]+t[:1]))
    assert all(n==1 and edges[b,a]==1 for (a,b),n in edges.items())
    print(len(v),len(f),Counter(s),'closed, consistently wound')
