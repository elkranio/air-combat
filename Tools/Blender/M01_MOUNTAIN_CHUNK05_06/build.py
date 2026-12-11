"""Append two new solids to the accepted 04 pair. Preserve every predecessor file."""
from pathlib import Path
import sys,json,hashlib
sys.dont_write_bytecode=True
HERE=Path(__file__).resolve().parent;sys.path.insert(0,str(HERE))
from shape import make,Surface,coord
import bpy
from mathutils import Vector
ROOT=HERE.parents[2];RES=ROOT/'Resources'/'Blender';P=RES/'M01_MOUNTAIN_CHUNK04';OUT=RES/'M01_MOUNTAIN_CHUNK05_06';ART=ROOT/'Assets'/'_Project'/'Art'/'Environment'/'M01MountainChunk02E'
base=P/'M01_Mountain_Chunk04.blend'; source=P/'chunk04_mesh.json'; context=OUT/'context.json'; blend=OUT/'M01_Mountain_Chunk05_06.blend'; manifest=OUT/'Manifest.json'; exports=[OUT/f'chunk{i:02d}_mesh.json' for i in (5,6)]
if any(p.exists() for p in (blend,manifest,*exports)):raise RuntimeError('Existing south extension outputs; do not overwrite. If completed retry Install only.')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
textures=[ART/f'Faces_{v}.png' for v in 'ABC']; hashes={p:sha(p) for p in [base,source,context,P/'Manifest.json',*textures]}
info=json.loads((P/'Manifest.json').read_text(encoding='utf-8-sig'));assert info['derivedSha256']==hashes[source] and info['atlasSha256']==[hashes[p] for p in textures]
old=json.loads(source.read_bytes()); ctx=json.loads(context.read_text(encoding='utf-8-sig'));assert ctx['version']==1 and abs(ctx['southBoundary']+1400)<.01
boundary=ctx['southBoundary'];tris=[[coord(t[k]) for k in ('a','b','c')] for t in ctx['ground']];surf=Surface(tris)
a,sa=make(old,lambda x,z:surf.at(x,z)[0],boundary-40,5);b,sb=make(a,lambda x,z:surf.at(x,z)[0],boundary-410,6)
print('CHUNK05',sa,'CHUNK06',sb,flush=True)
bpy.ops.wm.open_mainfile(filepath=str(base));scene=bpy.context.scene
prev=bpy.data.objects.get('CHUNK04 / southern continuation');assert prev and prev.type=='MESH' and len(prev.data.polygons)==len(old['faces']) and len(prev.data.vertices)==len(old['vertices'])
for v,p in zip(prev.data.vertices,old['vertices']):assert max(abs(v.co[0]-150-p['x']),abs(v.co[2]-p['y']),abs(v.co[1]-720-p['z']))<1e-4
for i,p in enumerate(prev.data.polygons):
 f=old['faces'][i];assert tuple(p.vertices)==(f['a'],f['c'],f['b'])
for idx,d in zip((5,6),(a,b)):
 name=f'CHUNK{idx:02d} / southern extension';mesh=bpy.data.meshes.new(name);mesh.from_pydata([(p['x']+150,p['z']+720,p['y']) for p in d['vertices']],[],[(f['a'],f['c'],f['b']) for f in d['faces']]);mesh.update()
 ob=bpy.data.objects.new(name,mesh);scene.collection.objects.link(ob);mesh.materials.append(prev.data.materials[0]);uv=mesh.uv_layers.new(name='E face atlas')
 for i,p in enumerate(mesh.polygons):
  p.use_smooth=False
  for j,k in enumerate((0,2,1)):
   q=d['cornerUV'][3*i+k];uv.data[p.loop_indices[j]].uv=(q['x'],q['y'])
ground=bpy.data.objects.get('F ground excerpt / preview only');assert ground
mat=ground.data.materials[0];gm=bpy.data.meshes.new('Southern F ground excerpt');gv=[];gf=[]
for tri in tris:
 a0,b0,c0=tri;i=len(gv);gv.extend([(p[0]+150,p[2]+720,p[1]) for p in tri]);up=(b0[0]-a0[0])*(c0[2]-a0[2])-(b0[2]-a0[2])*(c0[0]-a0[0]);gf.append((i,i+1,i+2) if up>0 else (i,i+2,i+1))
gm.from_pydata(gv,[],gf);gm.materials.append(mat);gm.update();ground.data=gm
cam=scene.camera;assert cam and cam.data.type=='ORTHO';forward=cam.rotation_euler.to_quaternion()@Vector((0,0,-1));size=cam.data.ortho_scale
focus=Vector((sa['joinX']+150,sa['joinZ']+720-45,78));cam.location=focus-forward*600
for o in bpy.context.selected_objects:o.select_set(False)
ob.select_set(True);bpy.context.view_layer.objects.active=ob
bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(blend))
assert all(sha(p)==h for p,h in hashes.items())
for p,d in zip(exports,(a,b)):p.write_text(json.dumps(d,separators=(',',':')),encoding='utf-8')
manifest.write_text(json.dumps(dict(version=1,sourceSha256=hashes[source],contextSha256=hashes[context],derivedSha256=[sha(p) for p in exports],atlasSha256=[hashes[p] for p in textures],topFaces=[sa['topFaces'],sb['topFaces']],totalFaces=[sa['totalFaces'],sb['totalFaces']],southBoundary=boundary),indent=2),encoding='utf-8')
if '--render' in sys.argv:
 for name,x,z,scale in [('Join04_05',sa['joinX'],sa['joinZ'],1),('Join05_06',sb['joinX'],sb['joinZ'],1),('Boundary',sb['joinX'],boundary,1),('Overview',sa['joinX'],boundary+180,4.2)]:
  cam.location=Vector((x+150,z+720,78))-forward*600;cam.data.ortho_scale=size*scale;scene.render.filepath=str(OUT/f'South_{name}.png');bpy.ops.render.render(write_still=True)
