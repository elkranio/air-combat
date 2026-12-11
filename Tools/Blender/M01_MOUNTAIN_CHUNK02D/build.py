"""Bake subpixel coverage from the existing A masks; preview on the saved B shape."""
from pathlib import Path
import sys,json,hashlib,struct
sys.dont_write_bytecode=True
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE))
from contour_aa import read_mask,bake,NOISE
import bpy
ROOT=HERE.parents[2]
RES=ROOT/'Resources'/'Blender'
OLD=RES/'M01_MOUNTAIN_CHUNK02'; PAINT=RES/'M01_MOUNTAIN_CHUNK02A'; SHAPE=RES/'M01_MOUNTAIN_CHUNK02B'
SOURCE=RES/'M01_MOUNTAIN_CHUNK02D'
ART=ROOT/'Assets'/'_Project'/'Art'/'Environment'/'M01MountainChunk02D'
old_art=ART.parent/'M01MountainChunk02A'
new=SOURCE/'M01_Mountain_Chunk02D.blend'
if new.exists():raise RuntimeError('CHUNK02D already built; retry Unity Install only.')
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
base=SHAPE/'M01_Mountain_Chunk02B.blend'; export=SHAPE/'chunk02b_mesh.json'
rock=PAINT/'RockMask.png';snow=PAINT/'SnowMask.png';palette=OLD/'palette.json'
original_export=OLD/'chunk02_mesh.json'
inputs=[base,export,rock,snow,palette,original_export,SHAPE/'Manifest.json',old_art/'Manifest.json']+[old_art/f'{v}_Albedo.png' for v in NOISE]
hashes={p:sha(p) for p in inputs}
shape_manifest=json.loads((SHAPE/'Manifest.json').read_text(encoding='utf-8-sig'))
paint_manifest=json.loads((old_art/'Manifest.json').read_text(encoding='utf-8-sig'))
assert shape_manifest['derivedSha256']==hashes[export] and shape_manifest['sourceSha256']==paint_manifest['exportSha256']==hashes[original_export]
d=json.loads(export.read_bytes());a=json.loads(original_export.read_bytes())
assert d['faces']==a['faces'] and d['uv']==a['uv'] and d['rim']==a['rim']
grass=json.loads(palette.read_text(encoding='utf-8-sig'))['grass'];assert len(grass)==6
bpy.ops.wm.open_mainfile(filepath=str(base))
scene=bpy.context.scene
ob=bpy.data.objects.get('CHUNK02B / broadened crown');assert ob and ob.type=='MESH'
m=ob.data;uv=m.uv_layers.active;assert uv and len(m.vertices)==1836 and len(m.polygons)==3668 and len(m.materials)==3
for v,p in zip(m.vertices,d['vertices']):
    assert max(abs(v.co[0]-150-p['x']),abs(v.co[2]-p['y']),abs(v.co[1]-720-p['z']))<1e-4,'B blend/export mismatch'
for p,f in zip(m.polygons,d['faces']):
    assert tuple(p.vertices)==(f['a'],f['c'],f['b']) and p.material_index==f['slot'] and not p.use_smooth
    for i in p.loop_indices:
        t=d['uv'][m.loops[i].vertex_index];assert max(abs(uv.data[i].uv.x-t['x']),abs(uv.data[i].uv.y-t['y']))<1e-6

def mesh_hash():
    h=hashlib.sha256()
    for v in m.vertices:h.update(struct.pack('<6f',*v.co,*v.normal))
    for p in m.polygons:h.update(struct.pack('<4i?3f',*p.vertices,p.material_index,p.use_smooth,*p.normal))
    for loop in m.loops:h.update(struct.pack('<2f',*uv.data[loop.index].uv))
    return h.hexdigest()

before=mesh_hash(); SOURCE.mkdir(parents=True,exist_ok=True);ART.mkdir(parents=True,exist_ok=True)
bake(read_mask(rock),read_mask(snow),grass,ART,SOURCE)
mats={};material=m.materials[0]
for variant in NOISE:
    mat=material.copy();mat.name='CHUNK02D / '+variant;mat.use_fake_user=True
    tex=next(n for n in mat.node_tree.nodes if n.type=='TEX_IMAGE')
    tex.image=bpy.data.images.load(str(ART/f'{variant}_Albedo.png'),check_existing=False);tex.image.pack();mats[variant]=mat

def select(variant):
    for i in range(len(m.materials)):m.materials[i]=mats[variant]
    assert mesh_hash()==before,'geometry changed during repaint'
select('B');bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(new))
if '--render' in sys.argv:
    for variant in NOISE:
        select(variant);scene.render.filepath=str(SOURCE/f'CHUNK02D_{variant}_GameAngle.png');bpy.ops.render.render(write_still=True)
assert all(sha(p)==h for p,h in hashes.items()),'source file changed'
(ART/'Manifest.json').write_text(json.dumps({'version':1,'shapeSha256':hashes[export],'rockSha256':hashes[rock],'snowSha256':hashes[snow], 'paletteSha256':hashes[palette], 'softAlbedoSha256':[hashes[old_art/f'{v}_Albedo.png'] for v in NOISE], 'aaAlbedoSha256':[sha(ART/f'{v}_Albedo.png') for v in NOISE]},indent=2),encoding='utf-8')
print('CHUNK02D: exact B mesh unchanged, SHA256',before)
