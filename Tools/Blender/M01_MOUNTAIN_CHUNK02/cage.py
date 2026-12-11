"""M01 CHUNK02: authored stepped alpine relief, not a subdivided CHUNK01.
Local Blender XY = Unity XZ. The solid uses a single continuous top and buried closure.
"""
import math
from collections import Counter
ORIGIN=(-150.,-720.)
UV_MIN=-250.; UV_SIZE=500.
NOISE={'A':0.,'B':.06,'C':.12}

# Longitudinal profile: u, crest height, crest cross-position, shoulder height.
# Two main summits with a connected saddle, a smaller green shoulder on the near side.
STATIONS=[(-190,0,45,0),(-165,32,49,12),(-138,69,55,26),(-108,105,58,39),
          (-76,145,54,51),(-44,166,43,63),(-17,139,47,75),(12,128,62,69),
          (39,155,68,82),(72,177,70,97),(99,160,79,79),(128,107,83,56),
          (155,61,73,28),(175,25,60,10),(190,0,48,0)]
# Deliberately larger grass faces, tighter cross-spine spacing around the rock bands.
US=[-190,-174,-157,-142,-127,-113,-100,-90,-80,-70,-60,-50,-40,-30,-20,-10,0,10,20,30,40,50,60,70,80,90,100,111,123,136,150,164,177,190]
VS=[-145,-127,-109,-92,-76,-61,-47,-34,-22,-11,0,9,18,27,36,45,54,63,72,81,90,99,108,119,131,141,150]

def interp(xs,x):
    if x<=xs[0][0]:return xs[0][1]
    for (a,y),(b,z) in zip(xs,xs[1:]):
        if x<=b:return y+(z-y)*(x-a)/(b-a)
    return xs[-1][1]

def profile(u):return tuple(interp([(r[0],r[k]) for r in STATIONS],u) for k in (1,2,3))
def clamp(x):return max(0.,min(1.,x))
def smooth(x):x=clamp(x);return x*x*(3-2*x)
def g(x,c,w):return math.exp(-((x-c)/w)**2)

def relief(u,v):
    peak,crest,shoulder=profile(u)
    # Foreground grassy ramp -> first ledge -> recessed bench -> main scarp -> crown.
    # Vary ledge positions along the ridge, rather than a uniform wall.
    wander=7*math.sin((u+20)/37)+4*math.sin(u/17)
    cross=v-crest-wander
    p=[(-220,0),(-158,0),(-122,.055),(-94,.16),(-71,.29),(-52,.37),
       (-40,.58),(-31,.62),(-20,.65),(-10,.91),(0,1.0),(14,.93),
       (31,.70),(49,.40),(67,.15),(96,0),(180,0)]
    h=peak*interp(p,cross)
    # Green lateral spur, connected to the base, and two localized projecting buttresses.
    h+=shoulder*.34*g(v,-43+10*math.sin(u/43),32)*g(u,48,102)
    h+=15*g(u,-75,29)*g(cross,-48,19)+17*g(u,67,30)*g(cross,-35,16)
    # Two incised drainage gullies running down toward the grass. Keep central Y78 mass.
    h-=10*g(u,-5+.31*(cross+40),12)*g(cross,-43,37)
    h-=9*g(u,111-.27*(cross+35),11)*g(cross,-39,33)
    # Small directed beds in the scarp only: coherent relief, not per-vertex random height.
    band=g(cross,-25,40)*smooth(peak/100)
    h+=band*(3.8*math.sin((u+.42*v)/13)+2.6*math.sin((v-.23*u)/9))
    # Small feet and edge taper; exactly buried all around.
    edge=smooth((190-abs(u))/25)*smooth((v+145)/22)*smooth((150-v)/22)
    return max(0,h)*edge

def xy(u,v):
    # Rotate NE, with gentle asymmetric planform curvature.
    shift=9*math.sin(u/55)+5*math.sin((u+37)/27)
    width=.83+.17*g(u,12,125)
    v=v*width+shift
    return .5*u+math.sqrt(.75)*v,math.sqrt(.75)*u-.5*v

def material(u,v,h,slope):
    peak,crest,_=profile(u)
    cross=v-crest-7*math.sin((u+20)/37)-4*math.sin(u/17)
    # Snow crowns have continuous altitude contours and tongues; steep faces shed snow.
    snowline=115+9*math.sin(u/22)+5*math.sin((u+v)/13)
    tongue=20*g(u,-52,19)*g(cross,-12,28)+18*g(u,79,20)*g(cross,-14,31)
    if h>snowline-tongue and slope<1.50 and -35<cross<37:return 2
    # Localized scarp faces / outcrops; avoid painting the entire grassy mountain rock.
    exposure=max(g(u,-69,50)*g(cross,-37,32),g(u,61,54)*g(cross,-24,36),
                 .68*g(u,116,24)*g(cross,17,28),.58*g(u,-118,20)*g(cross,-68,17))
    if h>25 and ((slope>.97 and exposure>.25) or (slope>.53 and exposure>.64 and h>65) or
                 (h>123 and slope>.74 and -42<cross<48)):return 1
    return 0

def make_cage(sample):
    nr,nc=len(US),len(VS); top=[]; params=[]
    for i,base_u in enumerate(US):
        for j,base_v in enumerate(VS):
            boundary=i in (0,nr-1) or j in (0,nc-1)
            # Irregular but bounded XY only, retain continuous sculpted height field.
            u=base_u+(0 if boundary else 2.45*math.sin(i*12.23+j*7.13))
            v=base_v+(0 if boundary else 2.25*math.sin(i*5.31-j*11.77))
            x,y=xy(u,v); h=relief(u,v)
            top.append((x,y,float(sample(x,y))+h-(5 if boundary else 0)))
            params.append((u,v,h))
    rim=list(range(nc))+[i*nc+nc-1 for i in range(1,nr)]+[(nr-1)*nc+j for j in range(nc-2,-1,-1)]+[i*nc for i in range(nr-2,0,-1)]
    # Conservative per-edge rim burial, using the same 3u check as the Unity installer.
    for a,b in zip(rim,rim[1:]+rim[:1]):
        p,q=top[a],top[b]; count=max(1,math.ceil(math.hypot(q[0]-p[0],q[1]-p[1])/3))
        excess=max(p[2]+(q[2]-p[2])*k/count-sample(p[0]+(q[0]-p[0])*k/count,p[1]+(q[1]-p[1])*k/count)+4 for k in range(count+1))
        if excess>0:
            top[a]=(p[0],p[1],p[2]-excess);top[b]=(q[0],q[1],q[2]-excess)
    verts=top[:]; faces=[]; slots=[]
    def tri(a,b,c,s):faces.append((a,b,c));slots.append(s)
    def normal(f):
        a,b,c=(verts[k] for k in f); p=[b[k]-a[k] for k in range(3)];q=[c[k]-a[k] for k in range(3)]
        n=(p[1]*q[2]-p[2]*q[1],p[2]*q[0]-p[0]*q[2],p[0]*q[1]-p[1]*q[0]);l=math.sqrt(sum(t*t for t in n));assert l>1e-5
        return tuple(t/l for t in n)
    def score(pair):
        a,b=map(normal,pair);return sum(x*y for x,y in zip(a,b))
    for i in range(nr-1):
        for j in range(nc-1):
            a=i*nc+j;b=a+1;d=a+nc;c=d+1
            p=[(a,b,c),(a,c,d)];q=[(a,b,d),(b,c,d)]
            for f in (p if score(p)>=score(q) else q):
                n=normal(f);assert n[2]>0,('folded surface',i,j)
                u,v,h=(sum(params[k][t] for k in f)/3 for t in range(3))
                tri(*f,material(u,v,h,math.hypot(n[0],n[1])/n[2]))
    # Full underside grid is simple, reliably triangulated even with a curved rim.
    N=len(top); bottom=min(p[2] for p in top)-30
    verts.extend((x,y,bottom) for x,y,z in top)
    for a,b,c in faces[:]:tri(a+N,c+N,b+N,0)
    for a,b in zip(rim,rim[1:]+rim[:1]):tri(b,a,a+N,0);tri(b,a+N,b+N,0)
    uv=[((x-UV_MIN)/UV_SIZE,(y-UV_MIN)/UV_SIZE) for x,y,z in verts]
    assert all(0<=u<=1 and 0<=v<=1 for u,v in uv)
    edges=Counter((a,b) for f in faces for a,b in zip(f,f[1:]+f[:1]))
    assert all(n==1 and edges[b,a]==1 for (a,b),n in edges.items())
    return verts,faces,slots,rim,uv

if __name__=='__main__':
    for sample in (lambda x,y:-12.,lambda x,y:10.,lambda x,y:36.,lambda x,y:12+8*math.sin(x/45)*math.cos(y/38)):
        v,f,s,r,uv=make_cage(sample); print(len(v),len(f),Counter(s[:2*(len(US)-1)*(len(VS)-1)]),'closed')
