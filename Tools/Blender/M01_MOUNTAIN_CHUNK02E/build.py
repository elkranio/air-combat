"""Bake all review modes from existing B geometry and A material regions."""
from pathlib import Path
import sys,json,hashlib,struct
sys.dont_write_bytecode=True
HERE=Path(__file__).resolve().parent;sys.path.insert(0,str(HERE))
from compare import bake,read_mask,NOISE
import bpy
ROOT=HERE.parents[2];RES=ROOT/'Resources'/'Blender'
OLD=RES/'M01_MOUNTAIN_CHUNK02';PAINT=RES/'M01_MOUNTAIN_CHUNK02A';SHAPE=RES/'M01_MOUNTAIN_CHUNK02B';SOURCE=RES/'M01_MOUNTAIN_CHUNK02E';ART=ROOT/'Assets'/'_Project'/'Art'/'Environment'/'M01MountainChunk02E'
new=SOURCE/'M01_Mountain_Chunk02E.blend'
if new.exists():raise RuntimeError('CHUNK02E already built; retry Unity Install only.')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
base=SHAPE/'M01_Mountain_Chunk02B.blend';export=SHAPE/'chunk02b_mesh.json';rock=PAINT/'RockMask.png';snow=PAINT/'SnowMask.png';palette=OLD/'palette.json';orig=OLD/'chunk02_mesh.json'
inputs=[base,export,rock,snow,palette,orig,SHAPE/'Manifest.json'];hashes={p:sha(p) for p in inputs};manifest=json.loads((SHAPE/'Manifest.json').read_text(encoding='utf-8-sig'));assert manifest['derivedSha256']==hashes[export] and manifest['sourceSha256']==hashes[orig]
d=json.loads(export.read_bytes());a=json.loads(orig.read_bytes());assert d['faces']==a['faces'] and d['uv']==a['uv'] and d['rim']==a['rim']
grass=json.loads(palette.read_text(encoding='utf-8-sig'))['grass'];assert len(grass)==6
bpy.ops.wm.open_mainfile(filepath=str(base));scene=bpy.context.scene
ob=bpy.data.objects.get('CHUNK02B / broadened crown');assert ob and ob.type=='MESH';m=ob.data;uv=m.uv_layers.active;assert uv and len(m.vertices)==1836 and len(m.polygons)==3668 and len(m.materials)==3
for v,p in zip(m.vertices,d['vertices']):assert max(abs(v.co[0]-150-p['x']),abs(v.co[2]-p['y']),abs(v.co[1]-720-p['z']))<1e-4
for p,f in zip(m.polygons,d['faces']):
    assert tuple(p.vertices)==(f['a'],f['c'],f['b']) and p.material_index==f['slot'] and not p.use_smooth
    for i in p.loop_indices:
        t=d['uv'][m.loops[i].vertex_index];assert max(abs(uv.data[i].uv.x-t['x']),abs(uv.data[i].uv.y-t['y']))<1e-6
original_uv_name=uv.name
SOURCE.mkdir(parents=True,exist_ok=True);ART.mkdir(parents=True,exist_ok=True)
(faces,flat,labels),rp,sp=bake(d,read_mask(rock),read_mask(snow),grass,ART,SOURCE)
def vecs(a):return [dict(x=float(x),y=float(y)) for x,y in a]
uvpath=SOURCE/'FaceUV.json';uvpath.write_text(json.dumps({'version':1,'continuous':vecs(faces),'flat':vecs(flat)},separators=(',',':')),encoding='utf-8')
(SOURCE/'Contours.json').write_text(json.dumps({'rock':[p.tolist() for p in rp],'snow':[p.tolist() for p in sp]},indent=2),encoding='utf-8')
# Blender preview: use independent UV layers on the same triangles. Unity receives
# equivalent UV-only copies, not a second geometry or a different collision mesh.
for name,arr in [('Faces / continuous',faces),('Faces / flat',flat)]:
    layer=m.uv_layers.new(name=name,do_init=False)
    for i,p in enumerate(m.polygons):
        for j,k in enumerate((0,2,1)):layer.data[p.loop_indices[j]].uv=arr[3*i+k]
material=m.materials[0];mats={}
for mode,family,uvname in [('Faces','Faces','Faces / continuous'),('Polygon','Polygon',original_uv_name),('Guarded','Guarded',original_uv_name),('Flat','Faces','Faces / flat')]:
    for v in NOISE:
        mat=material.copy();mat.name='CHUNK02E / '+mode+' '+v;mat.use_fake_user=True
        tex=next(n for n in mat.node_tree.nodes if n.type=='TEX_IMAGE');tex.image=bpy.data.images.load(str(ART/f'{family}_{v}.png'),check_existing=False);tex.image.pack()
        coords=mat.node_tree.nodes.new('ShaderNodeUVMap');coords.uv_map=uvname;mat.node_tree.links.new(coords.outputs['UV'],tex.inputs['Vector']);mats[mode,v]=mat

def select(mode,v):
    for i in range(len(m.materials)):m.materials[i]=mats[mode,v]
select('Polygon','A');bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(new))
if '--render' in sys.argv:
    for mode in ('Faces','Polygon','Guarded','Flat'):
        select(mode,'C');scene.render.filepath=str(SOURCE/f'CHUNK02E_{mode}_C_GameAngle.png');bpy.ops.render.render(write_still=True)
assert all(sha(p)==h for p,h in hashes.items())
(ART/'Manifest.json').write_text(json.dumps({'version':1,'shapeSha256':hashes[export],'uvSha256':sha(uvpath),'atlasSha256':[sha(ART/f'{f}_{v}.png') for f in ('Faces','Polygon','Guarded') for v in NOISE]},indent=2),encoding='utf-8')
print('CHUNK02E: four modes, same 3668 faces; UV-only copies for face atlases.')
