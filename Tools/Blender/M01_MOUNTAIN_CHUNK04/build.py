"""Build independent southern chunk using G3 source, actual F excerpt and shared E atlas."""
from pathlib import Path
import sys,json,hashlib
sys.dont_write_bytecode=True
HERE=Path(__file__).resolve().parent;sys.path.insert(0,str(HERE))
from shape import make,Surface,coord
import bpy
from mathutils import Vector
ROOT=HERE.parents[2];RES=ROOT/'Resources'/'Blender';G=RES/'M01_MOUNTAIN_CHUNK02G3';OUT=RES/'M01_MOUNTAIN_CHUNK04';ART=ROOT/'Assets'/'_Project'/'Art'/'Environment'/'M01MountainChunk02E'
base=G/'M01_Mountain_Chunk02G3.blend';source=G/'chunk02g3_mesh.json';context=OUT/'context.json';export=OUT/'chunk04_mesh.json';manifest=OUT/'Manifest.json';blend=OUT/'M01_Mountain_Chunk04.blend'
if any(p.exists() for p in (export,manifest,blend)):raise RuntimeError('CHUNK04 outputs already exist; do not overwrite. If completed, retry Unity Install.')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
textures=[ART/f'Faces_{v}.png' for v in 'ABC']; hashes={p:sha(p) for p in [base,source,context,G/'Manifest.json',*textures]}
ginfo=json.loads((G/'Manifest.json').read_text(encoding='utf-8-sig'));assert ginfo['derivedSha256']==hashes[source] and ginfo['atlasSha256']==[hashes[p] for p in textures]
old=json.loads(source.read_bytes()); ctx=json.loads(context.read_text(encoding='utf-8-sig'));assert ctx['version']==1
tris=[[coord(t[k]) for k in ('a','b','c')] for t in ctx['ground']]; surf=Surface(tris)
d,stats=make(old,lambda x,z:surf.at(x,z)[0]);print('CHUNK04',stats,flush=True)
bpy.ops.wm.open_mainfile(filepath=str(base)); scene=bpy.context.scene
prev=bpy.data.objects.get('CHUNK02G3 / rock exposure');assert prev and prev.type=='MESH' and len(prev.data.polygons)==len(old['faces']) and len(prev.data.vertices)==len(old['vertices'])
for v,p in zip(prev.data.vertices,old['vertices']):assert max(abs(v.co[0]-150-p['x']),abs(v.co[2]-p['y']),abs(v.co[1]-720-p['z']))<1e-4
for i,p in enumerate(prev.data.polygons):
 f=old['faces'][i];assert tuple(p.vertices)==(f['a'],f['c'],f['b'])
mesh=bpy.data.meshes.new('CHUNK04 / southern continuation');mesh.from_pydata([(p['x']+150,p['z']+720,p['y']) for p in d['vertices']],[],[(f['a'],f['c'],f['b']) for f in d['faces']]);mesh.update()
ob=bpy.data.objects.new(mesh.name,mesh);scene.collection.objects.link(ob);mesh.materials.append(prev.data.materials[0]);uv=mesh.uv_layers.new(name='E face atlas')
for i,p in enumerate(mesh.polygons):
 p.use_smooth=False
 for j,k in enumerate((0,2,1)):
  q=d['cornerUV'][3*i+k];uv.data[p.loop_indices[j]].uv=(q['x'],q['y'])
# Replace preview-only ground in the new Blender file. G3 source remains untouched.
ground=bpy.data.objects.get('F ground excerpt / preview only');assert ground
mat=ground.data.materials[0];gm=bpy.data.meshes.new('Expanded F ground excerpt');gv=[];gf=[]
for tri in tris:
 a,b,c=tri;i=len(gv);gv.extend([(p[0]+150,p[2]+720,p[1]) for p in tri]);up=(b[0]-a[0])*(c[2]-a[2])-(b[2]-a[2])*(c[0]-a[0]);gf.append((i,i+1,i+2) if up>0 else (i,i+2,i+1))
gm.from_pydata(gv,[],gf);gm.materials.append(mat);gm.update();ground.data=gm
jet=bpy.data.objects.get('Lynx scale silhouette / preview only')
if jet:jet.hide_render=True
cam=scene.camera;assert cam and cam.data.type=='ORTHO';forward=cam.rotation_euler.to_quaternion()@Vector((0,0,-1));size=cam.data.ortho_scale
focus=Vector((stats['joinX']+150,stats['joinZ']+720-25,78));cam.location=focus-forward*600
for o in bpy.context.selected_objects:o.select_set(False)
ob.select_set(True);bpy.context.view_layer.objects.active=ob
bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(blend))
assert all(sha(p)==h for p,h in hashes.items())
export.write_text(json.dumps(d,separators=(',',':')),encoding='utf-8');manifest.write_text(json.dumps(dict(version=1,sourceSha256=hashes[source],contextSha256=hashes[context],derivedSha256=sha(export),atlasSha256=[hashes[p] for p in textures],**stats),indent=2),encoding='utf-8')
if '--render' in sys.argv:
 for name,offset,scale in [('Join',0,1),('South',-160,1),('Overview',-60,2.4)]:
  cam.location=focus+Vector((0,offset,0))-forward*600;cam.data.ortho_scale=size*scale;scene.render.filepath=str(OUT/f'CHUNK04_{name}.png');bpy.ops.render.render(write_still=True)
