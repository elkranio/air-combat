"""More assertive rock exposure redistribution for CHUNK02G2.
Keep geometry unchanged, but push the grass/rock boundary downward on the visible
flank and merge narrow grass slivers into broader rock masses.
"""
import numpy as np
from collections import defaultdict, deque
TILE=1024; PAD=8; INNER=1008; RES=2048

def labels_from_faces(faces):
    return np.array([int(f['label']) for f in faces],dtype=int)

def local_from_atlas(uv,label):
    u,v=uv
    ox=(label%2)*TILE; oy=(label//2)*TILE
    x=((u*RES)-ox-PAD)/INNER
    y=1-(((1-v)*RES)-oy-PAD)/INNER
    return float(np.clip(x,0,1)),float(np.clip(y,0,1))

def atlas_uv(local,label):
    x,y=local
    return ((label%2*TILE+PAD+x*INNER)/RES,1-(label//2*TILE+PAD+(1-y)*INNER)/RES)

def relabel(d):
    v=np.array([[p['x'],p['y'],p['z']] for p in d['vertices']],dtype=np.float64)
    fs=np.array([[f[k] for k in ('a','b','c')] for f in d['faces']],dtype=int)
    labels=labels_from_faces(d['faces'])
    uv=np.array([[q['x'],q['y']] for q in d['cornerUV']],dtype=np.float64).reshape(-1,3,2)
    normals=np.cross(v[fs[:,1]]-v[fs[:,0]],v[fs[:,2]]-v[fs[:,0]])
    areas=np.linalg.norm(normals,axis=1)
    normals=normals/np.maximum(areas[:,None],1e-12)
    top=normals[:,1]>1e-6
    cent=v[fs].mean(axis=1)
    ymax=float(v[:,1].max())
    h=np.clip((cent[:,1]-78.01)/max(1e-6,ymax-78.01),0,1)
    slope=np.linalg.norm(normals[:,[0,2]],axis=1)/np.maximum(np.abs(normals[:,1]),1e-8)
    hv=normals[:,[0,2]]
    nh=np.linalg.norm(hv,axis=1)
    hv=np.divide(hv,np.maximum(nh[:,None],1e-8))
    # approximate camera-facing direction on XZ plane, tuned for current review angle
    view=np.array([0.58,-0.81])
    front=np.clip((hv@view+1)/2,0,1)
    # face adjacency
    edges=defaultdict(list)
    def key(a,b): return tuple(sorted((int(a),int(b))))
    for i,f in enumerate(fs):
        for a,b in zip(f,np.roll(f,-1)): edges[key(a,b)].append(i)
    neigh=[set() for _ in range(len(fs))]
    for pair in edges.values():
        if len(pair)==2:
            a,b=pair; neigh[a].add(b); neigh[b].add(a)

    orig=labels.copy(); lab=labels.copy()

    # Distances from current rock region across top faces.
    dist=np.full(len(fs),999,dtype=int)
    q=deque([i for i in range(len(fs)) if top[i] and lab[i]==1])
    for i in q: dist[i]=0
    while q:
        i=q.popleft()
        for j in neigh[i]:
            if top[j] and dist[j]>dist[i]+1:
                dist[j]=dist[i]+1; q.append(j)

    # PASS 1: assertive expansion down the visible flank.
    out=lab.copy()
    for i in range(len(fs)):
        if not top[i] or lab[i]!=0: continue
        if dist[i]>4: continue
        ns=list(neigh[i])
        rn=sum(lab[j]==1 for j in ns); sn=sum(lab[j]==2 for j in ns)
        if sn>1: continue  # keep snow border stable
        score=(0.34*front[i] + 0.28*min(1.7,slope[i])/1.7 + 0.20*h[i] +
               0.18*(1 - min(dist[i],4)/4.0))
        # Strong bias to convert broad visible flank into rock.
        if ((front[i]>.56 and slope[i]>.70 and dist[i]<=3 and h[i]>.08 and score>.54) or
            (front[i]>.68 and slope[i]>.48 and dist[i]<=2 and h[i]>.04 and score>.52) or
            (rn>=2 and front[i]>.50 and slope[i]>.62 and h[i]>.10 and score>.50)):
            out[i]=1
    lab=out

    # PASS 2: merge narrow grass slivers trapped between rock faces.
    for _ in range(4):
        out=lab.copy()
        for i in range(len(fs)):
            if not top[i] or orig[i]==2: continue
            ns=list(neigh[i])
            counts={k:sum(lab[j]==k for j in ns) for k in (0,1,2)}
            if lab[i]==0:
                # fill teeth / slivers of grass inside rock mass
                if counts[1]>=3 and counts[0]<=1 and front[i]>.42:
                    out[i]=1
                elif counts[1]>=2 and counts[0]==0 and h[i]>.10:
                    out[i]=1
            else:
                # shave only extremely thin rock needles.
                if counts[0]>=3 and counts[1]<=1 and front[i]<.50 and h[i]<.48 and slope[i]<.78:
                    out[i]=0
        lab=out

    # PASS 3: small manual camera-biased push in the center band.
    # This is still data-driven, but intentionally tuned to the current gameplay view.
    zmin,zmax=np.quantile(cent[:,2],[0.28,0.78])
    xmin,xmax=np.quantile(cent[:,0],[0.25,0.70])
    out=lab.copy()
    for i in range(len(fs)):
        if not top[i] or lab[i]!=0 or orig[i]==2: continue
        in_band = (xmin <= cent[i,0] <= xmax) and (zmin <= cent[i,2] <= zmax)
        if in_band and front[i]>.48 and slope[i]>.58 and h[i]>.03 and dist[i]<=4:
            rock_neighbors=sum(lab[j]==1 for j in neigh[i])
            if rock_neighbors>=1:
                out[i]=1
    lab=out

    changed=np.nonzero(lab!=orig)[0]
    newuv=uv.copy()
    for i in changed:
        for j in range(3):
            local=local_from_atlas(uv[i,j],orig[i])
            newuv[i,j]=atlas_uv(local,lab[i])

    out={
        'version':1,
        'vertices':d['vertices'],
        'faces':[dict(a=int(f['a']),b=int(f['b']),c=int(f['c']),slot=int(f['slot']),parent=int(f.get('parent',i)),label=int(l)) for i,(f,l) in enumerate(zip(d['faces'],lab))],
        'cornerUV':[dict(x=float(x),y=float(y)) for face in newuv for x,y in face],
        'rim':d['rim']
    }
    boundary=sum(any(lab[j]!=lab[i] for j in neigh[i]) for i in range(len(fs)) if top[i])
    stats={
        'totalFaces':len(fs),
        'changedFaces':int(len(changed)),
        'grassToRock':int(np.sum((orig==0)&(lab==1))),
        'rockToGrass':int(np.sum((orig==1)&(lab==0))),
        'boundaryFaces':int(boundary)
    }
    print('CHUNK02G2',stats)
    return out,stats
