"""Derive three bounded variants from RIDGE03, retaining its XZ triangulation.
Run from repo root: python Tools/Geometry/Ridge04/generate.py [output directory]
Requires numpy, trimesh, shapely. Never modifies RIDGE03.
"""
from pathlib import Path
import sys
import numpy as np
import trimesh
from shapely.geometry import Polygon
from shapely.ops import unary_union

ROOT=Path(__file__).resolve().parents[3]

def source():
    lines=(ROOT/'Assets/_Project/Editor/Ridge03Geometry.txt').read_text().splitlines()
    name,nv,nf,ntop=lines[0].split(); nv,nf,ntop=map(int,(nv,nf,ntop))
    assert name=='RIDGE03' and (nv,nf,ntop)==(348,692,640)
    p=np.array([list(map(float,x.split())) for x in lines[1:1+nv]])
    f=np.array([list(map(int,x.split())) for x in lines[1+nv:]])
    return p,f[:,:3],f[:,3],ntop

def geometry(variant):
    p,f,tag,ntop=source(); old=p.copy(); bottom=old[:,1]==-70; toe=old[:,1]==-9
    p[:,[0,2]]*=.8; p[~bottom,1]*=.8
    # Keep the canonical toe/buried markers; preserve a deeply buried base.
    p[toe,1]=-9
    x,y,z=p.T
    if variant=='B':
        # Broad low foothills: modest raise on selected lower slopes, fading
        # before the crest; no change to outline or high ground.
        w=np.clip((y-1)/18,0,1)*np.clip((55-y)/23,0,1)
        field=5*np.exp(-((x+122)/95)**2-((z+65)/65)**2)+7*np.exp(-((x-99)/110)**2-((z-57)/68)**2)
        p[:,1]+=w*field
    elif variant=='C':
        # Local diagonal rock relief, separate irregular fields, not periodic ribs.
        w=np.clip((y-33)/20,0,1)*np.clip((100-y)/24,0,1)
        def field(cx,cz,angle,along,across,amp):
            a=np.deg2rad(angle);u=(x-cx)*np.cos(a)+(z-cz)*np.sin(a);v=-(x-cx)*np.sin(a)+(z-cz)*np.cos(a)
            return amp*np.exp(-(u/along)**2-(v/across)**2)
        p[:,1]+=w*(field(-128,-35,55,48,17,8)+field(-28,49,115,40,18,-6)+field(87,-42,125,48,19,7)+field(144,55,48,35,17,-5))
    elif variant!='A':raise ValueError(variant)
    # Preserve the same snow/grass face tags for honest palette comparison.
    # B alone extends green on selected gentle lower faces, no arbitrary repaint.
    if variant=='B':
        tri=p[f[:ntop]];n=np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]);cent=tri.mean(axis=1)
        gentle=np.linalg.norm(n[:,[0,2]],axis=1)/n[:,1]<.9
        mask=(tag[:ntop]==2)&(cent[:,1]<34)&gentle
        tag[:ntop][mask]=1
    p=p.astype(np.float32)
    mesh=trimesh.Trimesh(vertices=p,faces=f,process=False)
    assert mesh.is_watertight and mesh.is_winding_consistent and mesh.volume>0 and mesh.euler_number==2 and len(mesh.split())==1
    assert (mesh.face_normals[:ntop,1]>0).all() and mesh.area_faces.min()>1e-5
    poly=[Polygon(p[t][:,[0,2]]) for t in f[:ntop]]
    assert abs(sum(q.area for q in poly)-unary_union(poly).area)<.01
    return p,f,tag,ntop,np.where(toe)[0]

if __name__=='__main__':
    out=Path(sys.argv[1]) if len(sys.argv)>1 else ROOT/'Assets/_Project/Editor'
    out.mkdir(parents=True,exist_ok=True)
    for variant in 'ABC':
        p,f,t,ntop,_=geometry(variant)
        lines=[f'RIDGE04 {len(p)} {len(f)} {ntop}']+[' '.join(f'{v:.9g}' for v in q) for q in p]+[' '.join(map(str,(*q,s))) for q,s in zip(f,t)]
        (out/f'Ridge04{variant}Geometry.txt').write_text('\n'.join(lines)+'\n',encoding='utf-8',newline='\n')
        print(variant,len(p),len(f),p.min(axis=0),p.max(axis=0))
