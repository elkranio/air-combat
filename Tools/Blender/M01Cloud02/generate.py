"""CLOUD02: deterministic welded cloud masses. Run outside Unity with numpy,
scikit-image and vtk installed. Blender importer consumes the exact same mesh.
No external textures/assets; shapes are authored ellipsoid fields, not ribbons.
"""
from pathlib import Path
import json
import numpy as np
from skimage.measure import marching_cubes
import vtk
from vtk.util.numpy_support import numpy_to_vtk, numpy_to_vtkIdTypeArray, vtk_to_numpy

# (x, y, z, rx, ry, rz); Y is up. Each family has its own mass distribution.
# Low, elongated base lobes blend with offset, taller crown lobes.
SHAPES = {
    'A_Compact': (1000, .115, [
        (-.77,-.10,.10,.65,.36,.48),(-.19,-.12,-.04,.78,.40,.65),
        (.53,-.13,.01,.64,.34,.52),(.97,-.15,-.12,.39,.26,.38),
        (-.52,.17,-.12,.46,.41,.42),(.10,.24,.14,.53,.49,.50),
        (.58,.06,-.22,.42,.33,.40),(-.09,-.02,.52,.45,.28,.37),
        (.36,-.09,.45,.41,.26,.31)]),
    'B_Billows': (2200, .10, [
        (-1.12,-.13,-.03,.58,.28,.46),(-.65,-.10,.08,.72,.36,.53),
        (.02,-.16,-.05,.82,.39,.64),(.71,-.13,.12,.70,.32,.50),
        (1.20,-.16,-.18,.42,.26,.36),(-.85,.13,-.18,.38,.35,.34),
        (-.37,.30,.15,.46,.52,.48),(.18,.19,-.25,.51,.43,.42),
        (.66,.30,.04,.47,.47,.40),(1.04,.04,.30,.35,.29,.31),
        (-.18,.02,.56,.49,.32,.39),(.35,-.06,.53,.43,.26,.37),
        (-.62,-.08,-.43,.44,.28,.35)]),
    'C_Bank': (3800, .13, [
        (-1.36,-.14,.11,.61,.27,.54),(-.84,-.14,-.11,.76,.35,.73),
        (-.11,-.13,.11,.92,.35,.82),(.67,-.16,-.05,.83,.33,.71),
        (1.30,-.14,.05,.54,.27,.53),(-1.04,.13,-.27,.49,.34,.52),
        (-.39,.23,-.33,.56,.44,.53),(.20,.13,-.44,.58,.34,.48),
        (.75,.21,-.19,.51,.42,.49),(1.12,.07,.29,.44,.33,.39),
        (-.79,.02,.50,.53,.30,.46),(-.23,.26,.38,.55,.44,.47),
        (.35,.02,.61,.56,.32,.39),(.68,.16,.40,.43,.34,.46),
        (-1.40,-.10,-.31,.28,.20,.35),(.20,-.08,-.79,.38,.24,.36)]),
    'D_Crown': (4600, .095, [
        (-1.16,-.18,.03,.62,.27,.48),(-.64,-.16,-.10,.76,.32,.62),
        (.10,-.15,.10,.84,.36,.62),(.76,-.17,-.09,.70,.32,.53),
        (1.29,-.20,.13,.43,.24,.38),(-.92,.03,.29,.48,.34,.38),
        (-.52,.34,-.16,.47,.50,.45),(-.11,.49,.05,.50,.55,.50),
        (.34,.32,-.22,.46,.44,.43),(.73,.18,.09,.49,.39,.46),
        (1.07,.00,-.24,.35,.28,.34),(-.24,.14,.52,.46,.35,.38),
        (.31,.02,.54,.48,.28,.38),(-.82,.06,-.47,.38,.30,.34),
        (.14,.13,-.56,.42,.28,.37),(-1.41,-.14,-.20,.31,.20,.30)]),
}

def make(name, spec):
    target, softness, lobes = spec
    lobes = np.asarray(lobes, dtype=np.float64)
    lo = (lobes[:,:3]-lobes[:,3:]).min(axis=0)-.26
    hi = (lobes[:,:3]+lobes[:,3:]).max(axis=0)+.26
    step=.025
    axes=[np.arange(lo[i],hi[i]+step,step,dtype=np.float32) for i in range(3)]
    x,y,z=np.meshgrid(*axes,indexing='ij',sparse=True)
    # Smooth minimum: coherent exterior, no intersecting sphere shells.
    field=None
    for cx,cy,cz,rx,ry,rz in lobes:
        d=(np.sqrt(((x-cx)/rx)**2+((y-cy)/ry)**2+((z-cz)/rz)**2)-1)*min(rx,ry,rz)
        if field is None: field=d
        else:
            h=np.clip(.5+.5*(d-field)/softness,0,1)
            field=d*(1-h)+field*h-softness*h*(1-h)
    # Subtle large-scale asymmetry, not high-frequency surface noise.
    field+=.008*np.sin(7*x+3*z+2*y)*np.sin(5*z-4*y)*np.cos(8*y-2*x)
    verts,faces,_,_=marching_cubes(field,level=0,spacing=(step,)*3,allow_degenerate=False,gradient_direction='ascent')
    verts+=lo
    pts=vtk.vtkPoints();pts.SetData(numpy_to_vtk(verts.astype(np.float64),deep=True))
    cells=vtk.vtkCellArray();cells.SetData(numpy_to_vtkIdTypeArray(np.arange(0,3*len(faces)+1,3,dtype=np.int64),deep=True),numpy_to_vtkIdTypeArray(faces.astype(np.int64).ravel(),deep=True))
    poly=vtk.vtkPolyData();poly.SetPoints(pts);poly.SetPolys(cells)
    dec=vtk.vtkQuadricDecimation();dec.SetInputData(poly);dec.SetTargetReduction(1-target/len(faces));dec.VolumePreservationOn();dec.Update()
    mesh=dec.GetOutput();v=vtk_to_numpy(mesh.GetPoints().GetData()).astype(np.float64).copy();f=vtk_to_numpy(mesh.GetPolys().GetConnectivityArray()).reshape(-1,3).astype(np.int64).copy()
    # Normalize after simplification: editor controls exact world-space extents.
    v=(v-(v.min(axis=0)+v.max(axis=0))*.5)/np.ptp(v,axis=0)
    # Ensure coherent outward winding independently of extraction convention.
    volume=np.einsum('ij,ij->i',v[f[:,0]],np.cross(v[f[:,1]],v[f[:,2]])).sum()/6
    if volume<0: f=f[:,[0,2,1]];volume=-volume
    v=np.round(v,6)
    assert np.isfinite(v).all() and len(f)>0 and volume>0
    assert len(np.unique(v,axis=0))==len(v)
    e=np.concatenate([f[:,[0,1]],f[:,[1,2]],f[:,[2,0]]]); edges,counts=np.unique(np.sort(e,axis=1),axis=0,return_counts=True)
    assert (counts==2).all() and len(v)-len(edges)+len(f)==2
    sign=np.where(e[:,0]<e[:,1],1,-1); _,inv=np.unique(np.sort(e,axis=1),axis=0,return_inverse=True)
    assert (np.bincount(inv,weights=sign)==0).all()
    cross=np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]])
    assert (np.linalg.norm(cross,axis=1)>1e-8).all()
    # Connected surface (no disconnected interior pieces).
    neighbors=[[] for _ in v]
    for i,j in edges:neighbors[i].append(j);neighbors[j].append(i)
    seen={0};stack=[0]
    while stack:
        for j in neighbors[stack.pop()]:
            if j not in seen:seen.add(j);stack.append(j)
    assert len(seen)==len(v)
    print(name,len(v),len(f),'closed, oriented, connected, volume',round(volume,4))
    return dict(name=name,vertices=v.ravel().tolist(),triangles=f.ravel().tolist())

def main():
    root=Path(__file__).resolve().parents[3]
    output=root/'Resources/Blender/M01_CLOUD02/Shapes.json'
    output.parent.mkdir(parents=True,exist_ok=True)
    output.write_text(json.dumps({'version':1,'shapes':[make(k,s) for k,s in SHAPES.items()]},separators=(',',':'))+'\n',encoding='utf-8')

if __name__=='__main__': main()
