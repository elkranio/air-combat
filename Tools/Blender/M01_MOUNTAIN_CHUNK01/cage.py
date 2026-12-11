"""M01 CHUNK01: hand-authored asymmetric hill cage in mission units.
No random geometry, no previous ridge mesh. Coordinates are Blender XYZ
(east, north, altitude) relative to the chosen world XZ anchor.
"""
import math
ORIGIN=(-150.,-720.)
# Main mass on the valley side (+v), secondary grassy shoulder on -v.
# Longitudinal stations, cross-section columns, explicit relief above F.
U=[-185,-150,-110,-65,-20,25,70,115,155,185]
V=[-135,-105,-77,-48,-20,8,36,64,92,118,140]
H=[
[-5,-5,-5,-5,-5,-5,-5,-5,-5,-5,-5],
[-5,0,8,16,30,44,58,50,24,7,-5],
[-5,5,16,30,46,74,96,79,45,12,-5],
[-5,9,24,45,62,86,118,145,111,42,-5],
[-5,10,26,52,75,105,143,159,138,70,-5],
[-5,12,36,64,96,115,151,170,145,80,-5],
[-5,15,51,106,119,107,130,158,168,88,-5],
[-5,12,35,74,98,90,100,140,151,66,-5],
[-5,4,19,37,48,54,76,96,74,22,-5],
[-5,-5,-5,-5,-5,-5,-5,-5,-5,-5,-5],
]
# Nonuniform contour and displaced crest. All values authored, not noise.
ROW_SHIFT=[-12,-19,-12,0,8,12,-4,-16,-7,8]
ROW_WIDTH=[.70,.84,.93,1.02,1.06,1.05,1.10,1.02,.85,.66]
# Explicit north/south rock windows. Each cell has two face materials;
# G=grass R=rock S=snow. Deliberately keep long continuous grassy slopes.
CELLS=[
['GG']*10,
['GG','GG','GG','GG','GG','GR','RG','GG','GG','GG'],
['GG','GG','GG','GG','GR','RR','RR','RR','RG','GG'],
['GG','GG','GG','GG','GR','RR','RR','SR','RR','GG'],
['GG','GG','GG','GR','RR','RR','SS','SS','RR','RG'],
['GG','GG','GG','GG','GR','RR','RS','SS','RR','RG'],
['GG','GG','GR','RS','RG','GG','GR','RS','SR','RG'],
['GG','GG','GG','GR','GG','GG','GG','RR','RG','GG'],
['GG','GG','GG','GG','GG','GG','GG','GG','GG','GG'],
]
PALETTE={'Grass':'#82944B','Rock':'#726766','Snow':'#E2D1BF'}
NOISE={'A':0.,'B':.03,'C':.06}
# UV domain in local Blender XY, shared by every material and triangle.
UV_MIN=-250.;UV_SIZE=500.

def xy(i,j):
    # NE spine and SE cross axis. Small authored station skew avoids a grid.
    u=U[i]+[0,-6,3,-4,5,0,-5,4,-3,6,0][j]*(0. if i in (0,len(U)-1) else 1.)
    v=V[j]*ROW_WIDTH[i]+ROW_SHIFT[i]
    return .5*u+math.sqrt(.75)*v, math.sqrt(.75)*u-.5*v

def make_cage(sample):
    nr,nc=len(U),len(V)
    top=[]
    for i in range(nr):
        for j in range(nc):
            x,y=xy(i,j)
            top.append((x,y,float(sample(x,y))+H[i][j]))
    # Keep the entire footprint edge buried along the sampled real F bank.
    rim=[i for i in range(nc)] + [i*nc+nc-1 for i in range(1,nr)] + [(nr-1)*nc+j for j in range(nc-2,-1,-1)] + [i*nc for i in range(nr-2,0,-1)]
    for a,b in zip(rim,rim[1:]+rim[:1]):
        p,q=top[a],top[b];count=max(1,math.ceil(math.hypot(q[0]-p[0],q[1]-p[1])/3.))
        excess=max((p[2]+(q[2]-p[2])*k/count)-sample(p[0]+(q[0]-p[0])*k/count,p[1]+(q[1]-p[1])*k/count)+4. for k in range(count+1))
        if excess>0:
            top[a]=(p[0],p[1],p[2]-excess);top[b]=(q[0],q[1],q[2]-excess)
    N=len(top); bottom_z=min(p[2] for p in top)-30.
    verts=top+[(x,y,bottom_z) for x,y,z in top]
    faces=[];slots=[]
    def tri(a,b,c,s):faces.append((a,b,c));slots.append(s)
    def idx(i,j):return i*nc+j
    def cross(a,b,c):
        p,q,r=[verts[k] for k in (a,b,c)]
        u=[q[k]-p[k] for k in range(3)];v=[r[k]-p[k] for k in range(3)]
        return (u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0])
    def normal(f):
        c=cross(*f);l=math.sqrt(sum(v*v for v in c));return tuple(v/l for v in c)
    def score(pair):
        a,b=[normal(f) for f in pair];return sum(x*y for x,y in zip(a,b))
    # CCW as viewed from above. Pick the more continuous diagonal of each
    # authored patch, rather than a random checkerboard triangulation.
    for i in range(nr-1):
        for j in range(nc-1):
            a,b,c,d=idx(i,j),idx(i,j+1),idx(i+1,j+1),idx(i+1,j)
            p=[(a,b,c),(a,c,d)];q=[(a,b,d),(b,c,d)]
            pair=p if score(p)>=score(q) else q
            for f,m in zip(pair,CELLS[i][j]):
                assert cross(*f)[2]>0, ('folded top',i,j)
                tri(*f,'GRS'.index(m));tri(f[0]+N,f[2]+N,f[1]+N,0)
    # Top CCW perimeter. Close below actual F; no visible duplicate skin.
    for a,b in zip(rim,rim[1:]+rim[:1]):
        tri(b,a,a+N,0);tri(b,a+N,b+N,0)
    uv=[((x-UV_MIN)/UV_SIZE,(y-UV_MIN)/UV_SIZE) for x,y,z in verts]
    return verts,faces,slots,rim,uv

if __name__=='__main__':
    v,f,s,r,uv=make_cage(lambda x,y:10.)
    from collections import Counter
    edges=Counter((a,b) for t in f for a,b in zip(t,t[1:]+t[:1]))
    assert all(n==1 and edges[b,a]==1 for (a,b),n in edges.items())
    print(len(v),len(f),Counter(s),'closed, consistently wound')
