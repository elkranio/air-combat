"""Redistribute rock exposure on the existing 02F shape.
Keep geometry unchanged. Move the rock/grass boundary downward on the camera-facing
slope and replace frequent small teeth with broader, cleaner wedges.
"""
import numpy as np
from collections import defaultdict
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
    assert len(fs)==len(labels) and len(fs)*3==len(d['cornerUV'])
    normals=np.cross(v[fs[:,1]]-v[fs[:,0]],v[fs[:,2]]-v[fs[:,0]])
    areas=np.linalg.norm(normals,axis=1)
    normals=normals/np.maximum(areas[:,None],1e-12)
    top=normals[:,1]>1e-6
    cent=v[fs].mean(axis=1)
    ymax=float(v[:,1].max())
    h=np.clip((cent[:,1]-78.01)/max(1e-6,ymax-78.01),0,1)
    slope=np.linalg.norm(normals[:,[0,2]],axis=1)/np.maximum(np.abs(normals[:,1]),1e-8)
    # Approximate camera-facing horizontal normal. Tuned only to prefer the visible flank.
    hv=normals[:,[0,2]]
    nh=np.linalg.norm(hv,axis=1)
    hv=np.divide(hv,np.maximum(nh[:,None],1e-8))
    view=np.array([0.58,-0.81])
    front=np.clip((hv@view+1)/2,0,1)
    # adjacency
    edges=defaultdict(list)
    def key(a,b): return tuple(sorted((int(a),int(b))))
    for i,f in enumerate(fs):
        for a,b in zip(f,np.roll(f,-1)): edges[key(a,b)].append(i)
    neigh=[set() for _ in range(len(fs))]
    for pair in edges.values():
        if len(pair)==2:
            a,b=pair; neigh[a].add(b); neigh[b].add(a)
    orig=labels.copy(); lab=labels.copy()
    # pass 1: broaden rock down the visible flank.
    for _ in range(2):
        out=lab.copy()
        for i in range(len(fs)):
            if not top[i] or lab[i]!=0: continue
            ns=list(neigh[i])
            rn=sum(lab[j]==1 for j in ns); sn=sum(lab[j]==2 for j in ns); gn=sum(lab[j]==0 for j in ns)
            if rn==0 or sn>0: continue
            score=0.52*min(1.6,slope[i])/1.6 + 0.18*front[i] + 0.18*h[i] + 0.12*min(rn,3)/3
            if (rn>=2 and score>.50) or (rn>=1 and front[i]>.72 and slope[i]>.92 and h[i]>.22):
                out[i]=1
        lab=out
    # pass 2: cleanup jagged teeth while preserving broad tongues.
    for _ in range(3):
        out=lab.copy()
        for i in range(len(fs)):
            if not top[i] or orig[i]==2: continue
            ns=list(neigh[i])
            counts={k:sum(lab[j]==k for j in ns) for k in (0,1,2)}
            if lab[i]==1:
                # eliminate narrow rock teeth sticking into grass.
                if counts[0]>=2 and counts[1]<=1 and front[i]<.78 and h[i]<.72:
                    out[i]=0
            elif lab[i]==0:
                # fill narrow grass slivers trapped by rock.
                if counts[1]>=3 and counts[0]==0:
                    out[i]=1
        lab=out
    changed=np.nonzero(lab!=orig)[0]
    # refresh per-face UV only where label changed.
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
    print('CHUNK02G',stats)
    return out,stats
