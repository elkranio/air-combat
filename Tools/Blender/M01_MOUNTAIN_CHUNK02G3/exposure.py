"""Expand the actual G2 whole-face rock bank, never generate geometry or textures.
Use world-unit distances and a measured projected-area budget, not hop counts.
"""
import heapq, math
from collections import defaultdict
import numpy as np
TILE=1024; PAD=8; INNER=1008; RES=2048
VIEW=np.array([.58,-.81]); VIEW/=np.linalg.norm(VIEW)

def labels(d): return np.array([f['label'] for f in d['faces']],dtype=int)
def uv_array(d):return np.array([[p['x'],p['y']] for p in d['cornerUV']],dtype=np.float64).reshape(-1,3,2)
def geometry_equal(a,b):
    return a['vertices']==b['vertices'] and a['rim']==b['rim'] and len(a['faces'])==len(b['faces']) and all({k:v for k,v in x.items() if k!='label'}=={k:v for k,v in y.items() if k!='label'} for x,y in zip(a['faces'],b['faces']))
def tile(uv):return (uv[:,:,0]>=.5).astype(int)+2*(uv[:,:,1]<.5).astype(int)
def relabel(d,f):
    assert d['version']==f['version']==1 and geometry_equal(d,f),'G2 must be the exact F geometry'
    v=np.array([[p['x'],p['y'],p['z']] for p in d['vertices']],dtype=np.float64)
    fs=np.array([[q[k] for k in ('a','b','c')] for q in d['faces']],dtype=int)
    orig=labels(d); base=labels(f); lab=orig.copy(); uv=uv_array(d)
    assert np.all(tile(uv)==orig[:,None]) and np.all(tile(uv_array(f))==base[:,None])
    assert np.array_equal(orig==2,base==2)
    pts=v[fs]; cent=pts.mean(axis=1); cross=np.cross(pts[:,1]-pts[:,0],pts[:,2]-pts[:,0]); area=np.linalg.norm(cross,axis=1)*.5
    assert (area>1e-8).all()
    norm=cross/(2*area[:,None]); top=norm[:,1]>1e-6
    # Same facing convention as G2 (already visually tested), with a broad
    # centre/right emphasis along the CHUNK02 spine. Positive u = tall NE peak.
    x,z=cent[:,0]+150,cent[:,2]+720; u=.5*x+math.sqrt(.75)*z
    horizontal=norm[:,[0,2]]@VIEW
    # Estimate the local foot from the actual original top-grid rim, not Y78.
    grid=v[:918].reshape(34,27,3); ur=.5*(grid[:,:,0]+150)+math.sqrt(.75)*(grid[:,:,2]+720)
    row_u=ur.mean(axis=1); foot=np.interp(u,row_u,(grid[:,0,1]+grid[:,-1,1])*.5+6.)
    above=cent[:,1]-foot
    # Projected screen area estimate for the fixed 50-degree camera. It is a
    # repeatable proxy (not a raster/visibility measurement).
    pitch=math.radians(50); proj=area*np.maximum(0,norm[:,1]*math.sin(pitch)+horizontal*math.cos(pitch))
    region=top & (horizontal>-.08) & (above>28) & (u>-132) & (u<148)
    before=float(proj[region & (orig==1)].sum()); prev=float(proj[region & (base==1)].sum()); gain=max(0.,before-prev)
    assert before>0,'no visible G2 rock'
    # One more increment comparable to F->G2, with a meaningful minimum if
    # the previous increase was small. Cap to avoid swallowing the grass foot.
    target=float(np.clip(gain,.16*before,.40*before))
    # Manually weighted broad zones, not individual normal/slope thresholds.
    reach=17+15*np.exp(-((u-20)/65)**2)+10*np.exp(-((u-92)/40)**2)
    # No new rock on the backside or at the foot; no snow relabels.
    eligible=region & (orig==0) & (above>32) & (horizontal>-.02)
    edges=defaultdict(list)
    for i,face in enumerate(fs):
        if not top[i]:continue
        for a,b in zip(face,np.roll(face,-1)):edges[tuple(sorted((int(a),int(b))))].append(i)
    adj=[[] for _ in fs]
    for (a,b),ids in edges.items():
        if len(ids)==2:
            i,j=ids; length=float(np.linalg.norm(v[a]-v[b])); step=float(np.linalg.norm((cent[i]-cent[j])[[0,2]]))
            adj[i].append((j,length,max(.1,step)));adj[j].append((i,length,max(.1,step)))
    # Weighted shortest paths from the existing rock border. Each newly
    # selected face is reached through other selected faces; no detached islands.
    dist=np.full(len(fs),np.inf); q=[]
    for i in np.flatnonzero(top & (orig==1)):
        for j,_,step in adj[i]:
            if eligible[j]:
                cost=step*.65/reach[j]
                if cost<dist[j]:dist[j]=cost;heapq.heappush(q,(cost,j))
    added=0.; grown=0
    while q and added<target:
        cost,i=heapq.heappop(q)
        if cost!=dist[i] or lab[i]!=0:continue
        # Normally about 17-38u of horizontal advance; slightly wider in
        # the two central lobes. Never force a distant disconnected change.
        if cost>1.30:break
        lab[i]=1;added+=float(proj[i]);grown+=1
        for j,_,step in adj[i]:
            if not eligible[j] or lab[j]!=0:continue
            c=cost+step/reach[j]
            if c<dist[j]:dist[j]=c;heapq.heappush(q,(c,j))
    # Close concave notches by shared-edge length, not triangle count alone.
    # Fill elongated grass teeth with two rock neighbours if most of their
    # perimeter already touches rock. Permit a little extra budget for cleanup.
    for _ in range(3):
        choices=[]
        for i in np.flatnonzero(eligible & (lab==0)):
            ns=adj[i]; rn=[length for j,length,_ in ns if lab[j]==1]
            total=sum(length for _,length,_ in ns)
            if len(rn)>=2 and sum(rn)>total*.55 and (dist[i]<=1.55 or len(rn)==3):
                choices.append((-(sum(rn)/max(total,1e-9)),int(i)))
        for _,i in sorted(choices):
            if added>=target*1.22:break
            lab[i]=1;added+=float(proj[i])
    # Remove new one-face tips with a short root and long exposed edges.
    # Existing G2 paint stays intact: fill its teeth rather than erase them.
    for _ in range(2):
        shave=[]
        for i in np.flatnonzero((orig==0)&(lab==1)):
            ns=adj[i]; root=[length for j,length,_ in ns if lab[j]==1]
            total=sum(length for _,length,_ in ns)
            if len(root)==1 and root[0]<total*.29:shave.append(i)
        for i in shave:lab[i]=0;added-=float(proj[i])
    changed=np.flatnonzero(lab!=orig)
    assert len(changed)>0 and np.all(orig[changed]==0) and np.all(lab[changed]==1) and np.all(eligible[changed])
    assert np.array_equal(orig==2,lab==2)
    newuv=uv.copy()
    # Grass tile and rock tile are horizontal neighbours. Same local UV,
    # same texture noise, no texture synthesis or interpolation.
    newuv[changed,:,0]+=.5
    assert np.all(tile(newuv)==lab[:,None]) and np.all((newuv>=0)&(newuv<=1))
    out=dict(d);out['faces']=[dict(q,label=int(l)) for q,l in zip(d['faces'],lab)];out['cornerUV']=[dict(x=float(a),y=float(b)) for a,b in newuv.reshape(-1,2)]
    assert geometry_equal(out,d)
    def boundary(l):return sum(length for i,ns in enumerate(adj) for j,length,_ in ns if i<j and {l[i],l[j]}=={0,1} and (region[i] or region[j]))
    stats={'totalFaces':len(fs),'changedFaces':len(changed),'grassToRock':len(changed),'rockToGrass':0,'projectedRockF':prev,'projectedRockG2':before,'projectedRockG3':float(proj[region & (lab==1)].sum()),'targetGain':target,'actualGain':float(proj[changed].sum()),'boundaryG2':boundary(orig),'boundaryG3':boundary(lab)}
    print('CHUNK02G3',stats);return out,stats
