"""Deterministic editor mesh data for ROCK03B3. Python 3 + numpy + shapely.
Run from repository root: python Tools/Art/ROCK03B3_Generate.py.
No runtime geometry generation. Checks manifold winding and actual Y0/Y78 contours.
"""
import json, math, random
from collections import Counter
from pathlib import Path
import numpy as np
from shapely.geometry import Polygon, Point, LineString
from shapely.ops import polygonize
TAU = 2*math.pi
ROT = math.radians(26)
# Unity Y rotation -26: x'=cos*x-sin*z, z'=sin*x+cos*z.

def center(t):
    x,z=530*math.cos(t),330*math.sin(t)
    return np.array([math.cos(ROT)*x-math.sin(ROT)*z, math.sin(ROT)*x+math.cos(ROT)*z])

def gap(t): return 56+15*math.sin(2*t+.45)+11*math.sin(3*t-1.1)+3*math.sin(7*t)
def crest(t,side): return 135+14*math.sin(5*t+side)+9*math.sin(11*t+.8*side)+5*math.sin(23*t+side)
def width(t,side): return (116 if side<0 else 153)+15*math.sin(3*t+side)+10*math.sin(9*t+.8*side)

def build(variant,side):
    rng=random.Random(631+variant*173+side*13)
    # Broad masses interspersed with narrow clefts. Irregular station spacing,
    # no equal-width lattice or intermediate horizontal rings on the canyon face.
    count=148 if variant==1 else 118
    weights=np.array([rng.uniform(.55,1.55)*(1+.22*math.sin(i*.27+side)) for i in range(count)])
    angles=np.r_[0,np.cumsum(weights[:-1])]/weights.sum()*TAU
    pts=[]; signed=[]; faces=[]
    def p(t,offset,y):
        c=center(t); x,z=c+c/np.linalg.norm(c)*(side*(gap(t)+offset))
        return [float(x),float(y),float(z)]
    def vertex(t,offset,y,snowline):
        pts.append(p(t,offset,y)); signed.append(y-snowline)
    # Correlated ridge geometry; no tiny random dents. One dominant long plane
    # and a narrow adjacent fracture at some stations, connected from foot to crest.
    for i,t in enumerate(angles):
        # Short harmonic changes are coherent along height, not noise per vertex.
        phase=side*.71+variant*.4
        broad=6*math.sin(8*t+phase)+3.5*math.sin(17*t-phase)
        ribs=(3.0 if variant==1 else 2.5)*math.sin((37 if variant==1 else 27)*t+phase)
        f=8+broad*.45+ribs
        lean=(.009+.007*math.sin(5*t+phase)) if variant==1 else (.030+.010*math.sin(5*t+phase)+.006*math.sin(11*t))
        # Crest follows same structural ribs; no pin at the flight height.
        tc=t+lean
        h=crest(tc,side)+4.0*math.sin(7*tc+phase)+2.5*math.sin(19*tc+phase)
        # Enough setback for readable safe space, gentle overall inclination.
        top=f+(24 if variant==1 else 29)+broad*.45+2*ribs
        w=width(tc,side)
        # A nonuniform snowline exposes separated high ridge areas; one near start.
        # Whole high cap patches rather than random selected triangles.
        ang=math.atan2(math.sin(tc+math.pi/2),math.cos(tc+math.pi/2))
        patch=math.exp(-((ang-.18)/.21)**2)+.55*math.exp(-((ang+.30)/.17)**2)
        snowline=h*(1.12-.43*min(1,patch))
        # Single continuous facing wall from base to summit. Far-side shoulder
        # is free to slope away. The buried underside closes the ring.
        vertex(t,f,.35,snowline)
        vertex(tc,top,h,snowline)
        vertex(tc+.006*math.sin(9*t+phase),max(top+17,w*.70+broad*.32),h*(.60+.12*math.sin(6*t+phase)),snowline)
        vertex(t,w,-4,snowline)
        vertex(t,f,-4,snowline)
    def tri(a,b,c,slot): faces.append((a,b,c,slot,0))
    for i in range(count):
        for j in range(5):
            a=i*5+j; b=((i+1)%count)*5+j; c=((i+1)%count)*5+(j+1)%5; d=i*5+(j+1)%5
            # No continuous color bands on the visible wall; mainly one stone,
            # shadow produced by long planes rather than a dark base material.
            slot=1 if j<=1 else 0
            if j==0 and math.sin(9*angles[i]+side)+.4*math.sin(19*angles[i])>1.0: slot=2
            if (i*7+j*3)%11<5: tri(a,b,d,slot);tri(b,c,d,slot)
            else: tri(a,b,c,slot);tri(a,c,d,slot)
    v=np.array(pts); volume=sum(np.dot(v[a],np.cross(v[b],v[c]))/6 for a,b,c,_,_ in faces)
    if volume<0: faces=[(a,c,b,s,k) for a,b,c,s,k in faces]
    # F2 and F3 share EXACTLY the same geometry. Split at a continuous scalar
    # contour, including the back slope; cache intersections by shared edge ID.
    if variant==2:
        cuts={}; out=[]
        def cross(a,b):
            if signed[a]==0:return a
            if signed[b]==0:return b
            key=tuple(sorted((a,b)))
            if key not in cuts:
                x,y=key; f=signed[x]/(signed[x]-signed[y]); cuts[key]=len(pts)
                pts.append(list(np.array(pts[x])+(np.array(pts[y])-pts[x])*f)); signed.append(0.)
            return cuts[key]
        for a,b,c,s,_ in faces:
            ids=[a,b,c]
            for k in (0,1):
                poly=[]
                for x,y in zip(ids,ids[1:]+ids[:1]):
                    keep=signed[x]>=0 if k else signed[x]<=0; other=signed[y]>=0 if k else signed[y]<=0
                    if keep and (not poly or poly[-1]!=x):poly.append(x)
                    if keep!=other:
                        q=cross(x,y)
                        if not poly or poly[-1]!=q:poly.append(q)
                if len(poly)>1 and poly[0]==poly[-1]:poly.pop()
                for j in range(1,len(poly)-1):
                    if len({poly[0],poly[j],poly[j+1]})==3:out.append((poly[0],poly[j],poly[j+1],s,k))
        faces=out
    # Quantize once, then validate the exact serialized precision.
    pts=np.round(np.array(pts),5)
    edges=Counter(); orientation=Counter(); volume=0
    for a,b,c,s,k in faces:
        normal=np.cross(pts[b]-pts[a],pts[c]-pts[a]); assert np.linalg.norm(normal)>1e-4
        volume+=np.dot(pts[a],np.cross(pts[b],pts[c]))/6
        for x,y in ((a,b),(b,c),(c,a)):
            key=tuple(sorted((x,y)));edges[key]+=1;orientation[key]+=1 if x<y else -1
    assert all(n==2 for n in edges.values()) and all(n==0 for n in orientation.values()) and volume>0
    if variant==2:assert sum(f[4] for f in faces)>0
    return pts,faces

def slice_loops(pts,faces,y):
    segments=[]
    for a,b,c,_,_ in faces:
        hit=[]
        for i,j in [(a,b),(b,c),(c,a)]:
            p,q=pts[min(i,j)],pts[max(i,j)]
            if (p[1]>y)==(q[1]>y):continue
            v=p+(q-p)*((y-p[1])/(q[1]-p[1]));hit.append(tuple(np.round(v[[0,2]],6)))
        if len(hit)==2 and hit[0]!=hit[1]:segments.append(LineString(hit))
    # Verify a regular closed ring section, no self intersections. Polygonize
    # the exact shared-edge intersections; a ridge has two nested contours.
    polys=list(polygonize(segments));assert len(polys)==2,(y,len(polys))
    outer=next(p for p in polys if len(p.interiors)==1); inner=next(p for p in polys if len(p.interiors)==0)
    assert outer.is_valid and inner.is_valid and len(outer.interiors)==1
    return Polygon(outer.exterior),Polygon(inner.exterior)

def validate(pair,y):
    inn=slice_loops(*pair[0],y);out=slice_loops(*pair[1],y)
    assert out[1].contains(inn[0]),'walls overlap'
    left=inn[0].boundary;right=out[1].boundary
    assert left.distance(right)>60 if y<1 else left.distance(right)>85
    # Euclidean centreline clearance for 1440 stations; radial width sampled
    # from actual polygon intersections, not parametric nominal width.
    minimum=1e9;lo=1e9;hi=0
    for t in np.linspace(0,TAU,1440,endpoint=False):
        c=center(t);p=Point(c);assert out[1].contains(p) and not inn[0].contains(p)
        minimum=min(minimum,left.distance(p),right.distance(p))
        d=c/np.linalg.norm(c); ray=LineString([(0,0),tuple(d*2000)])
        l=ray.intersection(left);r=ray.intersection(right)
        assert l.geom_type=='Point' and r.geom_type=='Point'
        gap=l.distance(r);lo=min(lo,gap);hi=max(hi,gap)
    print(f'Y{y:.3f}: radial gap {lo:.2f}–{hi:.2f}; minimum centerline {minimum:.2f}; wall separation {left.distance(right):.2f}')
    assert minimum>28 if y<1 else minimum>38

if __name__=='__main__':
    data=[]
    for v in (1,2):
        pair=[build(v,s) for s in (-1,1)]
        print(f'F{v}: triangles {[len(f) for _,f in pair]}, cap {[sum(t[4] for t in f) for _,f in pair]}')
        for y in (.001,78.001):validate(pair,y)
        for pts,faces in pair:
            data.append({'points':[{'x':float(x),'y':float(y),'z':float(z)} for x,y,z in pts], 'faces':[int(n) for f in faces for n in f]})
    dest=Path('Assets/_Project/Editor/ROCK03B3_Geometry.json')
    dest.write_text(json.dumps({'walls':data},separators=(',',':'))+'\n')
    print(dest)
