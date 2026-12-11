"""Local conforming refinement of the actual B mesh, using E clean-face labels.
Never rebuild the heightfield. All parent faces touching or below Y78.01 remain
position/index/slot exact; the new upper mesh is still a single heightfield solid.
"""
import math
from collections import defaultdict, Counter
import numpy as np
GUARD=78.01
TILE=1024; PAD=8; INNER=1008; RES=2048

def labels_from_uv(uv):
    p=np.asarray([[q['x'],q['y']] for q in uv],dtype=np.float64).reshape(-1,3,2)
    tile=(p[:,:,0]>=.5).astype(int)+2*(p[:,:,1]<.5).astype(int)
    assert np.all(tile==tile[:,:1]) and tile.max()<=2
    return tile[:,0]

def atlas_uv(uv,label):
    x,y=uv; return ((label%2*TILE+PAD+x*INNER)/RES,1-(label//2*TILE+PAD+(1-y)*INNER)/RES)

def refine(d,old_uv,rock,snow):
    v=np.array([[p['x'],p['y'],p['z']] for p in d['vertices']],dtype=np.float64)
    uv=np.array([[p['x'],p['y']] for p in d['uv']],dtype=np.float64)
    fs=np.array([[f[k] for k in ('a','b','c')] for f in d['faces']],dtype=int)
    slots=np.array([f['slot'] for f in d['faces']]); labels=labels_from_uv(old_uv)
    assert len(v)==1836 and len(fs)==3668 and len(labels)==len(fs)
    assert rock.shape==snow.shape and rock.ndim==2
    normal=np.cross(v[fs[:,1]]-v[fs[:,0]],v[fs[:,2]]-v[fs[:,0]])
    top=normal[:,1]>1e-6; assert top.sum()==1716
    upper=top & (v[fs,1].min(axis=1)>GUARD)
    edges=defaultdict(list); incident=defaultdict(list)
    def key(a,b):return tuple(sorted((int(a),int(b))))
    for i,f in enumerate(fs):
        for a,b in zip(f,np.roll(f,-1)):
            edges[key(a,b)].append(i);incident[int(a)].append(i)
    assert all(len(q)==2 for q in edges.values())
    # Refine the material border and steep rock, not a global subdivision.
    boundary=np.zeros(len(fs),bool)
    for ids in edges.values():
        a,b=ids
        if top[a] and top[b] and labels[a]!=labels[b]:boundary[a]=boundary[b]=True
    steep=np.linalg.norm(normal[:,[0,2]],axis=1)/np.maximum(np.abs(normal[:,1]),1e-10)
    split={}
    for edge,ids in sorted(edges.items()):
        a,b=ids
        if not (upper[a] and upper[b]):continue
        length=np.linalg.norm(v[edge[0]]-v[edge[1]])
        border=boundary[a] or boundary[b]
        rockface=any(labels[i]==1 and steep[i]>.50 for i in ids)
        if (border and length>12.0) or (rockface and length>13.0):split[edge]=len(v)+len(split)
    assert split, 'no upper rock edges selected'
    # Only the existing rock interior is sculpted. Ribs run down the flank,
    # their axes are deliberately different, and their height is capped at 4.5u.
    movable={i for i,ids in incident.items() if all(upper[j] and labels[j]==1 for j in ids)}
    ymax=float(v[:,1].max())
    def rib(p):
        x,z=p[0]+150,p[2]+720; u=.5*x+math.sqrt(.75)*z; w=math.sqrt(.75)*x-.5*z
        def g(c,width):return math.exp(-(c/width)**2)
        h=(4.5*g(u+66+.20*(w-20),12)-3.4*g(u+42-.14*(w-20),9)
           +4.4*g(u-64-.22*(w-20),13)-3.0*g(u-91+.18*(w-20),10))
        h*=min(1,max(0,(p[1]-GUARD)/22),max(0,(ymax-p[1])/15))
        return max(-4.5,min(4.5,h))
    verts=v.tolist(); coords=uv.tolist()
    for i in movable:
        verts[i][1]=float(np.clip(v[i,1]+rib(v[i]),GUARD+.01,ymax))
    for (a,b),i in split.items():
        p=(v[a]+v[b])*.5
        # Midpoints on a material seam or grass stay on its original edge.
        # Inside rock, interpolate the same continuous rib, tapered at boundary.
        if all(labels[j]==1 for j in edges[a,b]):
            weight=(int(a in movable)+int(b in movable))*.5
            p[1]=np.clip(p[1]+weight*rib(p),GUARD+.01,ymax)
        assert i==len(verts);verts.append(p.tolist());coords.append(((uv[a]+uv[b])*.5).tolist())
    verts=np.asarray(verts);coords=np.asarray(coords)
    def quality(f):
        p=verts[list(f)]; e=np.roll(p,-1,axis=0)-p
        return np.linalg.norm(np.cross(e[0],e[1]))/max(1e-10,float((e*e).sum()))
    out=[];parents=[];newlabels=[]; splitparents=set()
    n=rock.shape[0]
    weights=np.array([[1/3,1/3,1/3],[.6,.2,.2],[.2,.6,.2],[.2,.2,.6],[.45,.45,.1],[.45,.1,.45],[.1,.45,.45]])
    def childlabel(f,i):
        if not boundary[i]:return int(labels[i])
        q=weights@coords[list(f)]; x=np.clip((q[:,0]*n).astype(int),0,n-1); y=np.clip(((1-q[:,1])*n).astype(int),0,n-1)
        votes=np.where(snow[y,x]>=128,2,np.where(rock[y,x]>=128,1,0)); counts=np.bincount(votes,minlength=3)
        # Only allow labels already present in the 1-ring of the parent.
        allowed={int(labels[i])}
        for a,b in zip(fs[i],np.roll(fs[i],-1)):allowed.update(int(labels[j]) for j in edges[key(a,b)])
        winner=max(sorted(allowed),key=lambda j:(counts[j],j==labels[i]))
        return winner
    for i,f in enumerate(fs):
        a,b,c=map(int,f); m=[split.get(key(a,b)),split.get(key(b,c)),split.get(key(c,a))]; k=sum(q is not None for q in m)
        if k==0: children=[(a,b,c)]
        elif k==3:
            x,y,z=m;children=[(a,x,z),(x,b,y),(z,y,c),(x,y,z)]
        elif k==1:
            j=next(j for j,q in enumerate(m) if q is not None);a,b,c=np.roll(f,-j);x=m[j];children=[(a,x,c),(x,b,c)]
        else:
            # Rotate so unsplit edge is c-a; choose best diagonal of quad.
            j=(m.index(None)+1)%3;a,b,c=np.roll(f,-j);x,y=m[j],m[(j+1)%3]
            p=[(a,x,c),(x,y,c)];q=[(a,x,y),(a,y,c)]
            children=[(x,b,y)]+(p if min(map(quality,p))>=min(map(quality,q)) else q)
        if k:splitparents.add(i)
        for f2 in children:
            out.append(tuple(map(int,f2)));parents.append(i);newlabels.append(childlabel(f2,i) if k else int(labels[i]))
    # Clean only refined isolated face labels; never recolour an untouched face.
    adjacency=defaultdict(list)
    for i,f in enumerate(out):
        for a,b in zip(f,f[1:]+f[:1]):adjacency[key(a,b)].append(i)
    neigh=defaultdict(list)
    for a,b in adjacency.values():neigh[a].append(b);neigh[b].append(a)
    old=newlabels.copy()
    for i,ns in neigh.items():
        if parents[i] in splitparents and len(ns)==3 and len(set(old[j] for j in ns))==1:newlabels[i]=old[ns[0]]
    # Keep untouched normals/UV and all original IDs; new vertices are appended.
    fs2=np.asarray(out);nn=np.cross(verts[fs2[:,1]]-verts[fs2[:,0]],verts[fs2[:,2]]-verts[fs2[:,0]])
    assert np.isfinite(verts).all() and (np.linalg.norm(nn,axis=1)>1e-5).all()
    assert (nn[top[np.asarray(parents)],1]>1e-6).all()
    directed=Counter((a,b) for f in out for a,b in zip(f,f[1:]+f[:1]));assert all(n==1 and directed[b,a]==1 for (a,b),n in directed.items())
    assert np.array_equal(v[:,[0,2]],verts[:len(v),[0,2]]) and verts[:,1].max()==ymax
    for i,f in enumerate(out):
        p=parents[i]
        if not upper[p]:assert tuple(fs[p])==f and np.array_equal(v[list(f)],verts[list(f)]) and newlabels[i]==labels[p]
    corneruv=[]
    for i,f in enumerate(out):
        p=parents[i]
        if p not in splitparents:corneruv.extend(old_uv[p*3:p*3+3])
        else:corneruv.extend(dict(x=float(x),y=float(y)) for x,y in (atlas_uv(coords[j],newlabels[i]) for j in f))
    result={'version':1,'vertices':[dict(x=float(x),y=float(y),z=float(z)) for x,y,z in verts], 'faces':[dict(a=a,b=b,c=c,slot=int(slots[p]),parent=int(p),label=int(l)) for (a,b,c),p,l in zip(out,parents,newlabels)],'cornerUV':corneruv,'rim':d['rim']}
    stats={'splitEdges':len(split),'splitParents':len(splitparents),'movedOld':sum(not np.array_equal(v[i],verts[i]) for i in range(len(v))),'topFaces':int(top[np.asarray(parents)].sum()),'totalFaces':len(out),'repaintedChildren':int(sum(l!=labels[p] for p,l in zip(parents,newlabels)))}
    print('CHUNK02F',stats); return result,stats
