"""Edit a copy of the actual CHUNK02 .blend and export only the derived mesh."""
from pathlib import Path
import sys,json,hashlib
sys.dont_write_bytecode=True
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE))
from shape import broaden
import bpy
ROOT=HERE.parents[2]
OLD=ROOT/'Resources'/'Blender'/'M01_MOUNTAIN_CHUNK02'
OUT=ROOT/'Resources'/'Blender'/'M01_MOUNTAIN_CHUNK02B'
base=OLD/'M01_Mountain_Chunk02.blend'; export=OLD/'chunk02_mesh.json'
new=OUT/'M01_Mountain_Chunk02B.blend'
if new.exists():raise RuntimeError('CHUNK02B already built. Retry Unity Install only; preserve the editable file.')
def sha(raw):return hashlib.sha256(raw).hexdigest()
raw=export.read_bytes(); before=sha(base.read_bytes()); d=json.loads(raw); out,stats=broaden(d)
bpy.ops.wm.open_mainfile(filepath=str(base))
scene=bpy.context.scene
ob=bpy.data.objects.get('CHUNK02 / stepped alpine relief');assert ob and ob.type=='MESH'
m=ob.data;uv=m.uv_layers.active;assert uv and len(m.vertices)==1836 and len(m.polygons)==3668 and len(m.materials)==3
for v,p in zip(m.vertices,d['vertices']):
    assert max(abs(v.co[0]-150-p['x']),abs(v.co[2]-p['y']),abs(v.co[1]-720-p['z']))<1e-4,'source blend/export mismatch'
for p,f in zip(m.polygons,d['faces']):
    assert tuple(p.vertices)==(f['a'],f['c'],f['b']) and p.material_index==f['slot'] and not p.use_smooth
    for i in p.loop_indices:
        t=d['uv'][m.loops[i].vertex_index];assert max(abs(uv.data[i].uv.x-t['x']),abs(uv.data[i].uv.y-t['y']))<1e-6
for i,v in enumerate(m.vertices):
    if out['vertices'][i]['y']!=d['vertices'][i]['y']:
        v.co.z=out['vertices'][i]['y']
m.update()
for v,p in zip(m.vertices,out['vertices']):
    assert max(abs(v.co[0]-150-p['x']),abs(v.co[2]-p['y']),abs(v.co[1]-720-p['z']))<1e-4
OUT.mkdir(parents=True,exist_ok=True)
ob.name='CHUNK02B / broadened crown';m.name='CHUNK02B / existing topology'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(new))
if '--render' in sys.argv:
    scene.render.filepath=str(OUT/'CHUNK02B_GameAngle.png');bpy.ops.render.render(write_still=True)
assert sha(base.read_bytes())==before and export.read_bytes()==raw,'original source changed'
meshraw=json.dumps(out,indent=2).encode('utf-8');(OUT/'chunk02b_mesh.json').write_bytes(meshraw)
(OUT/'Manifest.json').write_text(json.dumps({'version':1,'sourceSha256':sha(raw),'derivedSha256':sha(meshraw),'changed':stats['changed'],'maxLift':stats['maxLift']},indent=2),encoding='utf-8')
print('CHUNK02B: same topology, changed vertices',stats['changed'],'max lift',stats['maxLift'],'protected',stats['protected'])
print('Crown widths 15u below row peaks (old/new):',[(r,round(a,2),round(b,2)) for r,p,a,b in stats['rows']])
