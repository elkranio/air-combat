"""Build CHUNK02G3 from the existing 02F shape by changing only face labels/UV."""
from pathlib import Path
import sys,json,hashlib
sys.dont_write_bytecode=True
HERE=Path(__file__).resolve().parent
sys.path[:0]=[str(HERE)]
from exposure import relabel, geometry_equal
import bpy
ROOT=HERE.parents[2]; RES=ROOT/'Resources'/'Blender'
F=RES/'M01_MOUNTAIN_CHUNK02F'; E=ROOT/'Assets'/'_Project'/'Art'/'Environment'/'M01MountainChunk02E'; OUT=RES/'M01_MOUNTAIN_CHUNK02G3'
G2=RES/'M01_MOUNTAIN_CHUNK02G2'; base=G2/'M01_Mountain_Chunk02G2.blend'; export=G2/'chunk02g2_mesh.json'; manifest=G2/'Manifest.json'; fexport=F/'chunk02f_mesh.json'
new=OUT/'M01_Mountain_Chunk02G3.blend'; meshfile=OUT/'chunk02g3_mesh.json'; manifestfile=OUT/'Manifest.json'
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
textures=[E/f'Faces_{v}.png' for v in 'ABC']
inputs=[base,export,manifest,fexport,*textures]; hashes={p:sha(p) for p in inputs}
if new.exists() or meshfile.exists() or manifestfile.exists(): raise RuntimeError('CHUNK02G3 output already exists; preserve editable source. Retry Unity Install if build completed.')
info=json.loads(manifest.read_text(encoding='utf-8-sig'))
assert info['derivedSha256']==hashes[export] and info['sourceSha256']==hashes[fexport] and info['atlasSha256']==[hashes[p] for p in textures]
d=json.loads(export.read_bytes())
out,stats=relabel(d,json.loads(fexport.read_bytes()))
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(base)); scene=bpy.context.scene
ob=bpy.data.objects.get('CHUNK02G2 / rock exposure')
assert ob and ob.type=='MESH'; mesh=ob.data
assert len(mesh.polygons)==len(out['faces']) and len(mesh.vertices)==len(out['vertices'])
for vert,point in zip(mesh.vertices,d['vertices']):
    assert max(abs(vert.co[0]-150-point['x']),abs(vert.co[2]-point['y']),abs(vert.co[1]-720-point['z']))<1e-4
layer=mesh.uv_layers.active; assert layer is not None
for i,p in enumerate(mesh.polygons):
    f=out['faces'][i]; assert tuple(p.vertices)==(f['a'],f['c'],f['b']) and p.material_index==f['slot'] and not p.use_smooth
    for j,k in enumerate((0,2,1)):
        q=out['cornerUV'][3*i+k]; layer.data[p.loop_indices[j]].uv=(q['x'],q['y'])
ob.name='CHUNK02G3 / rock exposure'
bpy.context.preferences.filepaths.save_version=0; bpy.ops.wm.save_as_mainfile(filepath=str(new))
assert all(sha(p)==h for p,h in hashes.items())
meshfile.write_text(json.dumps(out,separators=(',',':')),encoding='utf-8')
manifestfile.write_text(json.dumps({'version':1,'sourceSha256':hashes[export],'derivedSha256':sha(meshfile),'atlasSha256':[hashes[p] for p in textures],**stats},indent=2),encoding='utf-8')
print('CHUNK02G3 saved',new,stats)
if '--render' in sys.argv:
    scene.render.filepath=str(OUT/'CHUNK02G3_GameAngle.png'); bpy.ops.render.render(write_still=True)
