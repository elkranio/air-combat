"""WALL08I5: targeted vertical polish of the accepted I4 topology.
No tessellation, outline changes, wall changes or extra fracture profiles.
"""
import argparse
from pathlib import Path
import sys
import numpy as np
import trimesh
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'Wall08I4'))
from plateau_relief import WEST,EAST,baseheight,projection,section

# Same XZ control points as I4, in source order. Two dominant rises and
# two connected shallow basins; quieter intervening/southern terrain.
HEIGHTS=[0.,3.0,-6.2,-4.5,1.8,7.4,4.0,-1.7,-.6,1.5,0.,
         0.,-4.1,-6.5,1.8,4.2,8.5,5.0,-1.8,0.,
         3.2,-.8,-2.8,-1.7,1.9,2.7,0.]

def generate(source,output):
    lines=Path(source).read_text().splitlines();header,nv,nf=lines[0].split();nv,nf=int(nv),int(nf)
    assert (header,nv,nf)==('WALL08I4',2275,4546)
    v=np.array([list(map(float,l.split())) for l in lines[1:1+nv]],np.float32).astype(float)
    r=np.array([list(map(float,l.split())) for l in lines[1+nv:]])
    f=r[:,:3].astype(int);tags=r[:,3].astype(int);norm=r[:,4:].copy()
    assert len(f)==nf
    p=v.copy();ids=[]
    for (x,z,old),new in zip(WEST+EAST,HEIGHTS,strict=True):
        xz=np.array([x,z],np.float32).astype(float)
        candidates=np.flatnonzero(np.all(v[:,[0,2]]==xz,axis=1))
        assert len(candidates)==1,(x,z,candidates)
        i=candidates[0];ids.append(i)
        # I4 controls computed Y from the authored double XZ, then float32.
        base=baseheight(np.array([[x,0.,z]]))[0]
        assert abs(v[i,1]-np.float32(base+old))<1e-5,(i,v[i,1],base+old)
        assert np.all(tags[np.any(f==i,axis=1)]==0)
        p[i,1]=np.float32(base+new)
    changed=np.flatnonzero(np.any(p!=v,axis=1));affected=np.any(np.isin(f,changed),axis=1)
    assert len(set(ids))==27 and not affected[:4305].any()
    assert np.array_equal(p[:,[0,2]],v[:,[0,2]])
    orig=trimesh.Trimesh(vertices=v,faces=f,process=False);m=trimesh.Trimesh(vertices=p,faces=f,process=False)
    norm[affected]=m.face_normals[affected]
    assert np.array_equal(p[f[~affected]],v[f[~affected]]) and np.array_equal(norm[~affected],r[~affected,4:])
    assert m.is_watertight and m.is_winding_consistent and m.volume>0 and m.euler_number==2 and len(m.split())==1
    assert m.area_faces.min()>1e-5 and np.min(np.einsum('ij,ij->i',norm,m.face_normals))>.94
    assert np.all(m.face_normals[tags==0,1]>0) and not np.any((p[f][:,:,1].min(axis=1)>78.49)&(m.face_normals[:,1]<-1e-5))
    assert len(np.unique(np.rint(p.astype(np.float32)/np.float32(.001)).astype(int),axis=0))==len(p)
    roof,overlap=projection(p,f[tags==0]);oldroof,_=projection(v,f[tags==0]);upper,uo=projection(p,f[p[f][:,:,1].min(axis=1)>=78.49999]);a,b=section(orig,78.001),section(m,78.001)
    assert roof.is_valid and roof.geom_type=='Polygon' and abs(overlap)<.001 and upper.is_valid and upper.geom_type=='Polygon' and abs(uo)<.001
    assert oldroof.symmetric_difference(roof).area<1e-6 and a.boundary.hausdorff_distance(b.boundary)<1e-6
    assert np.min(p[changed,1])>78.5
    print('I5',len(p),len(f),'changed controls',len(changed),'affected faces',sum(affected),'unchanged faces',sum(~affected),'min area',m.area_faces.min(),'roof overlap',overlap,'upper overlap',uo,'Y78 delta',a.boundary.hausdorff_distance(b.boundary),'normal dot min',np.min(np.einsum('ij,ij->i',norm,m.face_normals)))
    fmt=lambda x:format(float(x),'.9g')
    # Preserve exact text for unchanged faces/vertices, including original normals.
    out=[f'WALL08I5 {nv} {nf}']+[' '.join(map(fmt,row)) if i in changed else lines[i+1] for i,row in enumerate(p)]
    out += [' '.join(map(str,row))+f' {tags[i]} '+' '.join(map(fmt,norm[i])) if affected[i] else lines[1+nv+i] for i,row in enumerate(f)]
    Path(output).write_text('\n'.join(out)+'\n',encoding='utf-8',newline='\n')

if __name__=='__main__':
    ap=argparse.ArgumentParser();ap.add_argument('source');ap.add_argument('output');a=ap.parse_args();generate(a.source,a.output)
