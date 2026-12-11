"""Local southern slope relief study, derived from accepted RIDGE04A.
No random noise, retriangulation, scale or material tag edits.
Run from repo root: python Tools/Geometry/Ridge05/generate.py [outdir]
"""
from pathlib import Path
import sys
import numpy as np
import trimesh
ROOT=Path(__file__).resolve().parents[3]

def geometry(variant):
    lines=(ROOT/'Assets/_Project/Editor/Ridge04AGeometry.txt').read_text().splitlines()
    name,nv,nf,ntop=lines[0].split();nv,nf,ntop=map(int,(nv,nf,ntop))
    assert (name,nv,nf,ntop)==('RIDGE04',348,692,640)
    p=np.array([list(map(float,x.split())) for x in lines[1:1+nv]])
    faces=np.array([list(map(int,x.split())) for x in lines[1+nv:]])
    f,tag=faces[:,:3],faces[:,3];old=p.copy();x,y,z=old.T
    # Compact elliptical lobes aligned diagonally downhill. Different widths,
    # length, orientation and amplitude; zero outside the footprint.
    def lobe(cx,cz,angle,along,across):
        a=np.deg2rad(angle);u=(x-cx)*np.cos(a)+(z-cz)*np.sin(a);v=-(x-cx)*np.sin(a)+(z-cz)*np.cos(a)
        return np.maximum(0,1-(u/along)**2-(v/across)**2)**1.25
    # Keep toes, existing snow-bearing high crest, ends and opposite slope.
    w=np.clip((y-9)/15,0,1)*np.clip((92-y)/15,0,1)
    w*=np.clip((-z-12)/16,0,1)
    raise1=lobe(-66,-71,112,58,29)
    raise2=lobe(47,-64,58,50,24)
    raise3=lobe(106,-67,130,38,19)
    ravine1=lobe(-10,-65,76,45,24)
    ravine2=lobe(80,-66,104,35,16)
    if variant=='B': delta=w*(29*raise1+25*raise2+15*raise3-5*ravine1-3*ravine2)
    elif variant=='C': delta=w*(40*raise1+35*raise2+22*raise3-17*ravine1-12*ravine2)
    elif variant=='A': delta=np.zeros(len(p))
    else: raise ValueError(variant)
    p[:,1]+=delta;p=p.astype(np.float32)
    mesh=trimesh.Trimesh(vertices=p,faces=f,process=False)
    assert mesh.is_watertight and mesh.is_winding_consistent and mesh.volume>0 and mesh.euler_number==2 and len(mesh.split())==1
    assert (mesh.face_normals[:ntop,1]>0).all() and mesh.area_faces.min()>1e-5
    assert np.array_equal(p[:,[0,2]],old.astype(np.float32)[:,[0,2]])
    print(variant,'changed vertices',np.count_nonzero(delta),'height delta',delta.min(),delta.max(),'changed faces',np.count_nonzero(np.any(delta[f]!=0,axis=1)))
    return p,f,tag,ntop,np.where(old[:,1]==-9)[0]

if __name__=='__main__':
    out=Path(sys.argv[1]) if len(sys.argv)>1 else ROOT/'Assets/_Project/Editor';out.mkdir(parents=True,exist_ok=True)
    for variant in 'BC':
        p,f,t,ntop,_=geometry(variant)
        lines=[f'RIDGE05 {len(p)} {len(f)} {ntop}']+[' '.join(f'{v:.9g}' for v in q) for q in p]+[' '.join(map(str,(*q,s))) for q,s in zip(f,t)]
        (out/f'Ridge05{variant}Geometry.txt').write_text('\n'.join(lines)+'\n',encoding='utf-8',newline='\n')
