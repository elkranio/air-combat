import numpy as np

def split_local(v,f,ids,axis,cut,guards):
    # Split an edge only where a genuine crease intersects a triangle. Any
    # incident neighbor gets the same vertex, avoiding all T-junctions.
    val=v@axis-cut
    val[np.abs(val)<1e-10]=0
    points=[p.copy() for p in v]; marked={}
    def key(a,b):return tuple(sorted((int(a),int(b))))
    def hit(a,b):
        u,w=key(a,b);t=val[u]/(val[u]-val[w]);return v[u]+t*(v[w]-v[u])
    def active(p,q):
        lo,hi=0.,1.
        for a,b in guards:
            h0=p@a-b;h1=q@a-b
            if h0< -1e-8 and h1< -1e-8:return False
            if h0< -1e-8:lo=max(lo,-h0/(h1-h0))
            if h1< -1e-8:hi=min(hi,-h0/(h1-h0))
            if hi<lo-1e-8:return False
        return True
    for face in f:
        vv=val[face]
        if vv.min()>=0 or vv.max()<=0:continue
        es=[];ps=[v[i] for i in face if val[i]==0]
        for a,b in zip(face,np.roll(face,-1)):
            if val[a]*val[b]<0:es.append(key(a,b));ps.append(hit(a,b))
        if len(ps)!=2:raise ValueError((face,ps))
        if active(*ps):
            for k in es:
                if k not in marked:marked[k]=len(points);points.append(hit(*k))
    if not marked:return v,f,ids
    out=[];tags=[]
    def emit(poly,s):
        for j in range(1,len(poly)-1):out.append([poly[0],poly[j],poly[j+1]]);tags.append(s)
    for face,s in zip(f,ids):
        hits=[marked.get(key(a,b)) for a,b in zip(face,np.roll(face,-1))]
        count=sum(h is not None for h in hits)
        if not count:out.append(face);tags.append(s);continue
        crosses=sum(val[a]*val[b]<0 for a,b in zip(face,np.roll(face,-1)))
        if count==crosses:
            # Both ends of the cut (or existing vertex + marked edge).
            for side in (-1,1):
                poly=[]
                for a,h in zip(face,hits):
                    if side*val[a]>=0:poly.append(a)
                    if h is not None:poly.append(h)
                emit(poly,s)
        else:
            assert count==1
            j=next(j for j,h in enumerate(hits) if h is not None)
            a,b,c=np.roll(face,-j);h=hits[j];out.extend([[a,h,c],[h,b,c]]);tags.extend([s,s])
    return np.array(points),np.array(out),np.array(tags)
