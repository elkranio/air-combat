"""Derive local rock retopology from the existing B .blend + winning E face atlas."""
from pathlib import Path
import sys,json,hashlib
sys.dont_write_bytecode=True
HERE=Path(__file__).resolve().parent
sys.path[:0]=[str(HERE),str(HERE.parent/'M01_MOUNTAIN_CHUNK02C'),str(HERE.parent/'M01_MOUNTAIN_CHUNK02A')]
from retopo import refine
from sharp import read_mask
import bpy
ROOT=HERE.parents[2];RES=ROOT/'Resources'/'Blender'
SHAPE=RES/'M01_MOUNTAIN_CHUNK02B'; E=RES/'M01_MOUNTAIN_CHUNK02E'; A=RES/'M01_MOUNTAIN_CHUNK02A';OUT=RES/'M01_MOUNTAIN_CHUNK02F'
ART=ROOT/'Assets'/'_Project'/'Art'/'Environment'/'M01MountainChunk02E'
base=SHAPE/'M01_Mountain_Chunk02B.blend'; export=SHAPE/'chunk02b_mesh.json';uvpath=E/'FaceUV.json'; rock=A/'RockMask.png';snow=A/'SnowMask.png'
new=OUT/'M01_Mountain_Chunk02F.blend'; meshfile=OUT/'chunk02f_mesh.json'; manifestfile=OUT/'Manifest.json'
if new.exists() or meshfile.exists() or manifestfile.exists():raise RuntimeError('CHUNK02F output already exists; preserve editable source. Retry Unity Install if build completed.')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
textures=[ART/f'Faces_{v}.png' for v in 'ABC']; manifest=ART/'Manifest.json'
inputs=[base,export,uvpath,rock,snow,manifest,SHAPE/'Manifest.json',*textures]; hashes={p:sha(p) for p in inputs}
shapeinfo=json.loads((SHAPE/'Manifest.json').read_text(encoding='utf-8-sig'));assert shapeinfo['derivedSha256']==hashes[export]
info=json.loads(manifest.read_text(encoding='utf-8-sig'));assert info['shapeSha256']==hashes[export] and info['uvSha256']==hashes[uvpath] and info['atlasSha256'][:3]==[hashes[p] for p in textures]
d=json.loads(export.read_bytes());uv=json.loads(uvpath.read_bytes());assert uv['version']==1
bpy.ops.wm.open_mainfile(filepath=str(base));scene=bpy.context.scene
ob=bpy.data.objects.get('CHUNK02B / broadened crown');assert ob and ob.type=='MESH';m=ob.data
assert len(m.vertices)==1836 and len(m.polygons)==3668 and len(m.materials)==3
for v,p in zip(m.vertices,d['vertices']):assert max(abs(v.co[0]-150-p['x']),abs(v.co[2]-p['y']),abs(v.co[1]-720-p['z']))<1e-4
for p,f in zip(m.polygons,d['faces']):assert tuple(p.vertices)==(f['a'],f['c'],f['b']) and p.material_index==f['slot'] and not p.use_smooth
out,stats=refine(d,uv['continuous'],read_mask(rock),read_mask(snow))
OUT.mkdir(parents=True,exist_ok=True)
# Create a derived datablock on the existing Blender object; no new landscape,
# no new generators, same camera/light and packed original E texture.
mesh=bpy.data.meshes.new('CHUNK02F / localized rock refinement')
mesh.from_pydata([(p['x']+150,p['z']+720,p['y']) for p in out['vertices']],[],[(f['a'],f['c'],f['b']) for f in out['faces']]);mesh.update()
mat=m.materials[0].copy();mat.name='CHUNK02F / existing E face atlas C';mat.use_fake_user=True
tex=next(n for n in mat.node_tree.nodes if n.type=='TEX_IMAGE');tex.image=bpy.data.images.load(str(textures[2]),check_existing=False);tex.image.pack()
for link in list(tex.inputs['Vector'].links):mat.node_tree.links.remove(link)
for i in range(3):mesh.materials.append(mat)
layer=mesh.uv_layers.new(name='E face atlas')
for i,p in enumerate(mesh.polygons):
    p.material_index=out['faces'][i]['slot'];p.use_smooth=False
    for j,k in enumerate((0,2,1)):
        q=out['cornerUV'][3*i+k];layer.data[p.loop_indices[j]].uv=(q['x'],q['y'])
ob.data=mesh;ob.name='CHUNK02F / localized rock refinement'
assert len(mesh.polygons)==stats['totalFaces'] and len(mesh.vertices)==len(out['vertices'])
for p,f in zip(mesh.polygons,out['faces']):assert tuple(p.vertices)==(f['a'],f['c'],f['b'])
# Export the authoritative float32 vertex coordinates (rounding through the
# Blender world/local offset could alter guard faces). Keep exact original
# exported world floats for protected vertices; check every Blender vertex.
for v,p in zip(mesh.vertices,out['vertices']):assert max(abs(v.co[0]-150-p['x']),abs(v.co[2]-p['y']),abs(v.co[1]-720-p['z']))<1e-4
bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(new))
assert all(sha(p)==h for p,h in hashes.items())
meshfile.write_text(json.dumps(out,separators=(',',':')),encoding='utf-8')
manifestfile.write_text(json.dumps({'version':1,'shapeSha256':hashes[export],'uvSha256':hashes[uvpath],'derivedSha256':sha(meshfile),'atlasSha256':[hashes[p] for p in textures],**stats},indent=2),encoding='utf-8')
print('CHUNK02F saved',new,stats)
if '--render' in sys.argv:
    scene.render.filepath=str(OUT/'CHUNK02F_GameAngle.png');bpy.ops.render.render(write_still=True)
