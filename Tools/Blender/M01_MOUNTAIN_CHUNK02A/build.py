"""Repaint the installed CHUNK02 source. No cage import or geometry generation."""
from pathlib import Path
import sys,json,hashlib,struct
sys.dont_write_bytecode=True
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE))
from masks import bake,NOISE
import bpy
ROOT=HERE.parents[2]
OLD=ROOT/'Resources'/'Blender'/'M01_MOUNTAIN_CHUNK02'
SOURCE=ROOT/'Resources'/'Blender'/'M01_MOUNTAIN_CHUNK02A'
ART=ROOT/'Assets'/'_Project'/'Art'/'Environment'/'M01MountainChunk02A'
original=OLD/'M01_Mountain_Chunk02.blend'; export=OLD/'chunk02_mesh.json'
new=SOURCE/'M01_Mountain_Chunk02A.blend'
if new.exists():raise RuntimeError('CHUNK02A editable blend already exists; retry Unity Install only, or explicitly archive derived outputs before rebuilding.')
raw=export.read_bytes();d=json.loads(raw);old_hash=hashlib.sha256(raw).hexdigest()
original_hash=hashlib.sha256(original.read_bytes()).hexdigest()
P=json.loads((OLD/'palette.json').read_text(encoding='utf-8-sig'));grass=P['grass'];assert len(grass)==6
bpy.ops.wm.open_mainfile(filepath=str(original))
scene=bpy.context.scene
ob=bpy.data.objects.get('CHUNK02 / stepped alpine relief');assert ob and ob.type=='MESH'
m=ob.data
assert len(m.vertices)==len(d['vertices'])==1836 and len(m.polygons)==len(d['faces'])==3668 and len(m.materials)==3
uv=m.uv_layers.active;assert uv
for v,p in zip(m.vertices,d['vertices']):
    assert max(abs(v.co[0]-150-p['x']),abs(v.co[2]-p['y']),abs(v.co[1]-720-p['z']))<1e-4, 'blend/export position mismatch'
for p,f in zip(m.polygons,d['faces']):
    assert tuple(p.vertices)==(f['a'],f['c'],f['b']) and p.material_index==f['slot'] and not p.use_smooth
    for i in p.loop_indices:
        v=d['uv'][m.loops[i].vertex_index];assert max(abs(uv.data[i].uv.x-v['x']),abs(uv.data[i].uv.y-v['y']))<1e-6

def mesh_hash():
    h=hashlib.sha256()
    for v in m.vertices:h.update(struct.pack('<6f',*v.co,*v.normal))
    for p in m.polygons:h.update(struct.pack('<4i?3f',*p.vertices,p.material_index,p.use_smooth,*p.normal))
    for loop in m.loops:h.update(struct.pack('<2f',*uv.data[loop.index].uv))
    return h.hexdigest()

before=mesh_hash(); SOURCE.mkdir(parents=True,exist_ok=True);ART.mkdir(parents=True,exist_ok=True)
colors=bake(d,grass,ART,SOURCE)
# Preserve original topology, polygon material indices and UV. Each original slot
# points to the same baked atlas in a variant, so old slot edges cannot leak through.
base=m.materials[0]; mats={}
for variant in NOISE:
    mat=base.copy();mat.name='CHUNK02A / '+variant;mat.use_fake_user=True
    tex=next(n for n in mat.node_tree.nodes if n.type=='TEX_IMAGE')
    tex.image=bpy.data.images.load(str(ART/f'{variant}_Albedo.png'),check_existing=False);tex.image.pack();mats[variant]=mat

def select(variant):
    for i in range(len(m.materials)):m.materials[i]=mats[variant]
    assert mesh_hash()==before,'geometry/UV/face-index invariant failed'
select('B');bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(new))
if '--render' in sys.argv:
    for variant in NOISE:
        select(variant);scene.render.filepath=str(SOURCE/f'CHUNK02A_{variant}_GameAngle.png');bpy.ops.render.render(write_still=True)
assert hashlib.sha256(original.read_bytes()).hexdigest()==original_hash and hashlib.sha256(export.read_bytes()).hexdigest()==old_hash,'original file changed'
(ART/'Manifest.json').write_text(json.dumps({'version':1,'exportSha256':old_hash,'vertices':1836,'faces':3668,'blendMeshSha256':before},indent=2),encoding='utf-8')
print('CHUNK02A: source unchanged; Blender mesh/UV/index/normal SHA256',before,'palette',colors)
