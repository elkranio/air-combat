"""Build CHUNK02G2 from the existing 02F shape by changing only face labels/UV."""
from pathlib import Path
import sys,json,hashlib
sys.dont_write_bytecode=True
HERE=Path(__file__).resolve().parent
sys.path[:0]=[str(HERE)]
from exposure import relabel
import bpy
ROOT=HERE.parents[2]; RES=ROOT/'Resources'/'Blender'
F=RES/'M01_MOUNTAIN_CHUNK02F'; E=ROOT/'Assets'/'_Project'/'Art'/'Environment'/'M01MountainChunk02E'; OUT=RES/'M01_MOUNTAIN_CHUNK02G2'
base=F/'M01_Mountain_Chunk02F.blend'; export=F/'chunk02f_mesh.json'; manifest=F/'Manifest.json'
new=OUT/'M01_Mountain_Chunk02G2.blend'; meshfile=OUT/'chunk02g2_mesh.json'; manifestfile=OUT/'Manifest.json'
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
textures=[E/f'Faces_{v}.png' for v in 'ABC']
inputs=[base,export,manifest,*textures]; hashes={p:sha(p) for p in inputs}
if new.exists() or meshfile.exists() or manifestfile.exists(): raise RuntimeError('CHUNK02G2 output already exists; preserve editable source. Retry Unity Install if build completed.')
info=json.loads(manifest.read_text(encoding='utf-8-sig'))
assert info['derivedSha256']==hashes[export]
d=json.loads(export.read_bytes())
out,stats=relabel(d)
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(base)); scene=bpy.context.scene
ob=bpy.data.objects.get('CHUNK02F / localized rock refinement') or bpy.data.objects.get('CHUNK02 / stepped alpine relief')
assert ob and ob.type=='MESH'; mesh=ob.data
assert len(mesh.polygons)==len(out['faces']) and len(mesh.vertices)==len(out['vertices'])
layer=mesh.uv_layers.active or mesh.uv_layers.new(name='E face atlas')
for i,p in enumerate(mesh.polygons):
    p.use_smooth=False
    for j,k in enumerate((0,2,1)):
        q=out['cornerUV'][3*i+k]; layer.data[p.loop_indices[j]].uv=(q['x'],q['y'])
ob.name='CHUNK02G2 / rock exposure'
bpy.context.preferences.filepaths.save_version=0; bpy.ops.wm.save_as_mainfile(filepath=str(new))
meshfile.write_text(json.dumps(out,separators=(',',':')),encoding='utf-8')
manifestfile.write_text(json.dumps({'version':1,'sourceSha256':hashes[export],'derivedSha256':sha(meshfile),'atlasSha256':[hashes[p] for p in textures],**stats},indent=2),encoding='utf-8')
print('CHUNK02G2 saved',new,stats)
if '--render' in sys.argv:
    scene.render.filepath=str(OUT/'CHUNK02G2_GameAngle.png'); bpy.ops.render.render(write_still=True)
