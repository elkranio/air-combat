"""Append the full northern reach to the saved six-chunk Blender scene."""
from pathlib import Path
import sys,json,hashlib
sys.dont_write_bytecode=True
HERE=Path(__file__).resolve().parent;sys.path.insert(0,str(HERE))
from shape import assemble,Surface,coord
import bpy
from mathutils import Vector
ROOT=HERE.parents[2];RES=ROOT/'Resources'/'Blender';P=RES/'M01_MOUNTAIN_CHUNK07_08';OUT=RES/'M01_RIDGE_NORTH_COMPLETE';ART=ROOT/'Assets'/'_Project'/'Art'/'Environment'/'M01MountainChunk02E'
base=P/'M01_Mountain_Chunk07_08.blend';source=P/'chunk08_mesh.json';context=OUT/'context.json';blend=OUT/'M01_Ridge_North_Complete.blend';manifest=OUT/'Manifest.json';probe_file=OUT/'Spine.json'
ids=tuple(range(9,18));exports=[OUT/f'chunk{i:02d}_mesh.json' for i in ids]
if any(p.exists() for p in (blend,manifest,probe_file,*exports)):raise RuntimeError('North complete outputs already exist. Preserve source; if build completed retry Install only.')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
textures=[ART/f'Faces_{v}.png' for v in 'ABC']
# Preserve both the entire accepted Blender scene and all six accepted exports.
prior=[RES/'M01_MOUNTAIN_CHUNK02G3'/'chunk02g3_mesh.json',RES/'M01_MOUNTAIN_CHUNK04'/'chunk04_mesh.json',RES/'M01_MOUNTAIN_CHUNK05_06'/'chunk05_mesh.json',RES/'M01_MOUNTAIN_CHUNK05_06'/'chunk06_mesh.json',P/'chunk07_mesh.json',source]
hashes={p:sha(p) for p in [base,context,P/'Manifest.json',*prior,*textures]}
info=json.loads((P/'Manifest.json').read_text(encoding='utf-8-sig'))
assert info['derivedSha256']==[hashes[p] for p in prior[-2:]] and info['atlasSha256']==[hashes[p] for p in textures]
ctx=json.loads(context.read_text(encoding='utf-8-sig'));assert ctx['version']==1 and abs(ctx['northBoundary']-2550)<.01
boundary=ctx['northBoundary'];tris=[[coord(t[k]) for k in ('a','b','c')] for t in ctx['ground']];surf=Surface(tris)
old=json.loads(source.read_bytes());chunks,stats,probes=assemble(old,lambda x,z:surf.at(x,z)[0],boundary)
for idx,st in zip(ids,stats):print(f'CHUNK{idx:02d}',st,flush=True)
bpy.ops.wm.open_mainfile(filepath=str(base));scene=bpy.context.scene
names=['CHUNK02G3 / rock exposure','CHUNK04 / southern continuation','CHUNK05 / southern extension','CHUNK06 / southern extension','CHUNK07 / northern extension','CHUNK08 / northern extension']
for name,path in zip(names,prior):
    ob=bpy.data.objects.get(name);d=json.loads(path.read_bytes());assert ob and ob.type=='MESH' and len(ob.data.polygons)==len(d['faces']) and len(ob.data.vertices)==len(d['vertices']),name
    for v,p in zip(ob.data.vertices,d['vertices']):assert max(abs(v.co[0]-150-p['x']),abs(v.co[2]-p['y']),abs(v.co[1]-720-p['z']))<.0005,name
    for i,p in enumerate(ob.data.polygons):
        f=d['faces'][i];assert tuple(p.vertices)==(f['a'],f['c'],f['b']),name
prev=bpy.data.objects[names[-1]];mat=prev.data.materials[0]
for idx,d in zip(ids,chunks):
    name=f'CHUNK{idx:02d} / northern extension';mesh=bpy.data.meshes.new(name);mesh.from_pydata([(p['x']+150,p['z']+720,p['y']) for p in d['vertices']],[],[(f['a'],f['c'],f['b']) for f in d['faces']]);mesh.update()
    ob=bpy.data.objects.new(name,mesh);scene.collection.objects.link(ob);mesh.materials.append(mat);uv=mesh.uv_layers.new(name='E face atlas')
    for i,p in enumerate(mesh.polygons):
        f=d['faces'][i];assert tuple(p.vertices)==(f['a'],f['c'],f['b']);p.use_smooth=False
        for j,k in enumerate((0,2,1)):
            q=d['cornerUV'][3*i+k];uv.data[p.loop_indices[j]].uv=(q['x'],q['y'])
    for v,p in zip(mesh.vertices,d['vertices']):assert max(abs(v.co[0]-150-p['x']),abs(v.co[2]-p['y']),abs(v.co[1]-720-p['z']))<.0005,name
# Restore full F ground preview along the entire ridge in the derived blend.
ground=bpy.data.objects.get('F ground excerpt / preview only');assert ground
mat=ground.data.materials[0];gm=bpy.data.meshes.new('Complete western ridge F excerpt');gv=[];gf=[]
for tri in tris:
    a,b,c=tri;i=len(gv);gv.extend([(p[0]+150,p[2]+720,p[1]) for p in tri]);up=(b[0]-a[0])*(c[2]-a[2])-(b[2]-a[2])*(c[0]-a[0]);gf.append((i,i+1,i+2) if up>0 else (i,i+2,i+1))
gm.from_pydata(gv,[],gf);gm.materials.append(mat);gm.update();ground.data=gm
cam=scene.camera;assert cam and cam.data.type=='ORTHO';forward=cam.rotation_euler.to_quaternion()@Vector((0,0,-1));size=cam.data.ortho_scale
cam.location=Vector((stats[0]['joinX']+150,stats[0]['joinZ']+720+45,78))-forward*600
for o in bpy.context.selected_objects:o.select_set(False)
ob.select_set(True);bpy.context.view_layer.objects.active=ob
bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(blend))
assert all(sha(p)==h for p,h in hashes.items())
for p,d in zip(exports,chunks):p.write_text(json.dumps(d,separators=(',',':')),encoding='utf-8')
probe_file.write_text(json.dumps(dict(points=probes),separators=(',',':')),encoding='utf-8')
manifest.write_text(json.dumps(dict(version=1,sourceSha256=hashes[source],contextSha256=hashes[context],priorSha256=[hashes[p] for p in prior],derivedSha256=[sha(p) for p in exports],atlasSha256=[hashes[p] for p in textures],probeSha256=sha(probe_file),topFaces=[s['topFaces'] for s in stats],totalFaces=[s['totalFaces'] for s in stats],northBoundary=boundary),indent=2),encoding='utf-8')
if '--render' in sys.argv:
    # Actual game-angle review of each new chunk; final wide overview is only for composition.
    shots=[(f'Chunk{i:02d}',s['joinX'],s['joinZ']+125,1.35) for i,s in zip(ids,stats)]
    shots+=[('Boundary',stats[-1]['joinX'],boundary,1),('NorthOverview',stats[0]['joinX'],(stats[0]['joinZ']+boundary)/2,14)]
    for name,x,z,scale in shots:
        distance=max(600.,size*scale*1.5);cam.location=Vector((x+150,z+720,78))-forward*distance;cam.data.ortho_scale=size*scale;cam.data.clip_end=max(cam.data.clip_end,distance+size*scale*2);scene.render.filepath=str(OUT/f'NorthComplete_{name}.png');bpy.ops.render.render(write_still=True)
