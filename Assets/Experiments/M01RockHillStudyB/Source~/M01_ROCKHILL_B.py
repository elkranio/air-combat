# Authored longitudinal cross sections. Each pair is (X, height), rows run south to north.
# Connected rock ledges follow columns 2-5, with a second short rib on the east.
# The outer two columns are gentle meadow, not a raised skirt.
SECTIONS = [
(-91,[(-56,-2),(-45,-2),(-30,-2),(-15,-2),(0,-2),(14,-2),(29,-2),(42,-2),(55,-2)]),
(-70,[(-82,-2),(-57,0),(-38,3),(-22,8),(-7,12),(12,11),(30,6),(55,0),(79,-2)]),
(-48,[(-95,-2),(-69,1),(-44,7),(-29,13),(-13,26),(8,29),(25,16),(58,3),(91,-2)]),
(-25,[(-99,-2),(-72,2),(-48,9),(-36,15),(-20,30),(3,35),(22,23),(59,4),(93,-2)]),
(-2, [(-94,-2),(-66,2),(-45,9),(-29,16),(-18,30),(5,32),(29,21),(62,3),(98,-2)]),
(23, [(-86,-2),(-59,1),(-38,8),(-22,14),(-8,27),(14,34),(38,24),(68,4),(100,-2)]),
(48, [(-79,-2),(-54,0),(-34,4),(-14,11),(3,23),(23,29),(43,17),(68,2),(91,-2)]),
(72, [(-67,-2),(-44,0),(-24,2),(-6,6),(13,12),(30,14),(49,7),(66,0),(82,-2)]),
(93, [(-37,-2),(-25,-2),(-12,-2),(1,-2),(14,-2),(27,-2),(40,-2),(52,-2),(64,-2)])
]
# Surface patches per macro bay, south to north, west to east. Deliberate continuous stone.
# M meadow, G grassy slope, D deeper turf, T thin soil, R weathered rock, S rock, F fracture.
ZONES = [
'MMGGGGMM',
'MMGTRTGM',
'MMTRSSGM',
'MMTRSSGM',
'MMGFSSRM',
'MMGTRSRM',
'MMGGTRGM',
'MMMGGGMM',
]
PALETTE = {
'M':('Meadow',(0.4392157,0.60784316,0.34509805)),
'G':('HillGrass',(0.39215687,0.5372549,0.33333334)),
'D':('DeepGrass',(0.37254903,0.5411765,0.29803923)),
'T':('ThinSoil',(0.435,0.493,0.342)),
'R':('WeatheredRock',(0.485,0.432,0.365)),
'S':('Rock',(0.52,0.465,0.392)),
'F':('Fracture',(0.45,0.402,0.346)),
}
# Small local turf tongues and fracture faces are authored, not noise or a height mask.
OVERRIDES = {
(3,5):'T',(4,5):'R',(5,6):'F',(6,6):'F',(7,6):'R',
(7,8):'G',(8,8):'G',(8,9):'T',(9,9):'R',
(10,11):'F',(11,11):'F',(12,10):'G',(12,11):'T',
(4,11):'T',(5,11):'R',(6,11):'R',(7,11):'T',
(4,3):'D',(5,3):'D',(6,3):'D',(8,3):'D',(9,3):'D',(10,3):'D',
(13,8):'T',(13,9):'R',(13,10):'T',
}

def make_geometry():
    # Subdivide each authored section bay once. Offset only interior samples, preserving
    # actual ledge lines and the broad, almost flat perimeter. No random height scatter.
    v=[]; faces=[]
    def lerp(a,b,t):return a+(b-a)*t
    for j in range(17):
        a=min(j//2,7); t=1.0 if j==16 else (0 if j%2==0 else .44+.06*((a%3)-1))
        za,sa=SECTIONS[a];zb,sb=SECTIONS[a+1]
        for i in range(17):
            b=min(i//2,7); u=1.0 if i==16 else (0 if i%2==0 else .44+.055*((a+b)%3))
            x=lerp(lerp(sa[b][0],sa[b+1][0],u),lerp(sb[b][0],sb[b+1][0],u),t)
            h=lerp(lerp(sa[b][1],sa[b+1][1],u),lerp(sb[b][1],sb[b+1][1],u),t)
            z=lerp(za,zb,t)
            # Modest nonparallel crest rhythm; Z remains ordered between rows.
            if 0<j<16 and 0<i<16:
                z+= (1.2 if (i%4==1) else -1.0 if (i%4==3) else 0)*min(j,16-j,3)/3
                if i%2 and j%2 and 4<=i<=12 and 3<=j<=13:
                    h+= (.65 if (i+j)%4==0 else -.45)
            v.append((x,h,z))
    def tri(a,b,c,mat):
        ax,ay,az=v[a];bx,by,bz=v[b];cx,cy,cz=v[c]
        ny=(bz-az)*(cx-ax)-(bx-ax)*(cz-az)
        if abs(ny)<1e-8:raise ValueError('zero projected triangle')
        if ny<0:b,c=c,b
        faces.append((a,b,c,mat))
    for j in range(16):
        for i in range(16):
            a=j*17+i;b=a+1;d=a+17;c=d+1
            mat=OVERRIDES.get((j,i),ZONES[j//2][i//2])
            # Selectively break boundaries by one face, preserving joined ledge strips.
            other=mat
            if (j,i) in {(2,6),(3,7),(5,5),(6,5),(9,10),(10,12),(12,7),(13,11)}:
                other='T' if mat in 'RSF' else 'R'
            if (i+j)%2:tri(a,b,d,mat);tri(b,c,d,other)
            else:tri(a,b,c,mat);tri(a,c,d,other)
    return v,faces

CSHARP = 'using System;\nusing System.Collections.Generic;\nusing System.Linq;\nusing UnityEditor;\nusing UnityEditor.SceneManagement;\nusing UnityEngine;\nusing UnityEngine.SceneManagement;\nusing Object = UnityEngine.Object;\n\nnamespace M01RockHillStudyB\n{\n    public static class RockHillAuthoring\n    {\n        const string Package = "Assets/Experiments/M01RockHillStudyB/";\n        const string SourceScene = "Assets/_Project/Scenes/Polish/Mission01_Landscape_Working.unity";\n        const string ReviewScene = Package + "RockHill_B_Review.unity";\n        const string ModelPath = Package + "Models/RockHill_B.fbx";\n        const string PrefabPath = Package + "RockHill_B.prefab";\n        const string Palette = "Assets/_Project/Art/Phase01VisualLock/Materials/";\n        const string RootName = "RockHill B / visual review";\n        const string LandRoot = "Geography Study 02 / Ground";\n        const string NatureRoot = "Geography Study 02 / Decoration anchors";\n        static readonly Vector3 HillPosition = new Vector3(-936f, 0f, -625f);\n        static readonly string[] Slots = {"Meadow", "HillGrass", "DeepGrass", "ThinSoil", "WeatheredRock", "Rock", "Fracture"};\n\n        [MenuItem("Air Combat/Authoring/M01 RockHill Study/Install B review")]\n        public static void Install()\n        {\n            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||\n                SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().isDirty ||\n                string.IsNullOrEmpty(SceneManager.GetActiveScene().path))\n                throw new InvalidOperationException("Finish compiling, save the scene and exit Play Mode first.");\n            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(SourceScene))\n                throw new InvalidOperationException("Missing saved F workbench: " + SourceScene);\n            var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;\n            if (!importer) throw new InvalidOperationException("FBX not imported: " + ModelPath);\n            importer.globalScale = 1f;\n            importer.importNormals = ModelImporterNormals.Import;\n            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;\n            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;\n            importer.importAnimation = false;\n            importer.SaveAndReimport();\n            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);\n            if (!model) throw new InvalidOperationException("Unable to load FBX model.");\n            var materials = new Dictionary<string, Material> {\n                ["Meadow"] = Required("006_Meadow__VISUAL03_.mat"),\n                ["HillGrass"] = Required("011_Hill__VISUAL03_.mat"),\n                ["DeepGrass"] = Required("008_MeadowDeep__VISUAL03_.mat"),\n                ["ThinSoil"] = Local("ThinSoil", new Color(.435f,.493f,.342f)),\n                ["WeatheredRock"] = Local("WeatheredRock", new Color(.485f,.432f,.365f)),\n                ["Rock"] = Local("Rock", new Color(.52f,.465f,.392f)),\n                ["Fracture"] = Local("Fracture", new Color(.45f,.402f,.346f)),\n            };\n            bool created = !AssetDatabase.LoadAssetAtPath<SceneAsset>(ReviewScene);\n            if (created && !AssetDatabase.CopyAsset(SourceScene, ReviewScene))\n                throw new InvalidOperationException("Could not copy F to review scene.");\n            var scene = SceneManager.GetActiveScene().path == ReviewScene ? SceneManager.GetActiveScene() :\n                EditorSceneManager.OpenScene(ReviewScene, OpenSceneMode.Single);\n            GameObject staged = null;\n            try\n            {\n                var roots = scene.GetRootGameObjects();\n                var land = roots.Single(r => r.name == LandRoot);\n                var nature = roots.Single(r => r.name == NatureRoot);\n                foreach (var visual in new[]{land,nature})\n                    if (visual.GetComponentsInChildren<Collider>(true).Length != 0 ||\n                        visual.GetComponentsInChildren<MonoBehaviour>(true).Length != 0)\n                        throw new InvalidOperationException("Review visual root contains gameplay components: " + visual.name);\n                staged = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);\n                staged.name = "RockHill_B";\n                staged.transform.position = Vector3.zero;\n                var renderers = staged.GetComponentsInChildren<MeshRenderer>(true);\n                if (renderers.Length != 1) throw new InvalidOperationException("Expected exactly one mesh renderer.");\n                var renderer = renderers[0];\n                var seen = new HashSet<string>();\n                var mapped = renderer.sharedMaterials.Select(m => {\n                    if (!m) throw new InvalidOperationException("Missing FBX material slot.");\n                    string slot = Slots.SingleOrDefault(s => m.name == "RH_" + s);\n                    if (slot == null) throw new InvalidOperationException("Unexpected FBX material: " + m.name);\n                    seen.Add(slot); return materials[slot];\n                }).ToArray();\n                if (seen.Count != Slots.Length) throw new InvalidOperationException("Not all seven source material slots survived import.");\n                renderer.sharedMaterials = mapped;\n                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;\n                renderer.receiveShadows = true;\n                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;\n                var bounds = renderer.bounds;\n                long triangles = Enumerable.Range(0,mesh.subMeshCount).Sum(i => (long)mesh.GetIndexCount(i)/3L);\n                if (triangles != 512 || Mathf.Abs(bounds.min.y + 2f) > .3f || Mathf.Abs(bounds.max.y - 35f) > .3f ||\n                    Mathf.Abs(bounds.size.x - 199f) > 1f || Mathf.Abs(bounds.size.z - 184f) > 1f)\n                    throw new InvalidOperationException($"FBX axis/scale/topology mismatch: {triangles} tris, {bounds}. Expected 199 x 37 x 184, Y -2..35.");\n                if (!PrefabUtility.SaveAsPrefabAsset(staged, PrefabPath))\n                    throw new InvalidOperationException("Failed to save reusable prefab.");\n                Object.DestroyImmediate(staged); staged = null;\n                // Only the copied review scene is altered. F banks remain read-only.\n                var previous = roots.SingleOrDefault(r => r.name == RootName);\n                if (previous) Object.DestroyImmediate(previous);\n                land.SetActive(false); nature.SetActive(false);\n                foreach (var terrain in roots.SelectMany(r => r.GetComponentsInChildren<Terrain>(true)))\n                { terrain.drawHeightmap = false; terrain.drawTreesAndFoliage = false; }\n                var root = new GameObject(RootName);\n                SceneManager.MoveGameObjectToScene(root, scene);\n                var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);\n                ground.name = "Flat visual meadow (review only)";\n                Object.DestroyImmediate(ground.GetComponent<Collider>());\n                ground.transform.SetParent(root.transform, false);\n                ground.transform.position = new Vector3(600f, 0f, 600f);\n                ground.transform.localScale = new Vector3(520f, 1f, 520f);\n                ground.GetComponent<MeshRenderer>().sharedMaterial = materials["Meadow"];\n                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);\n                var hill = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);\n                hill.transform.SetParent(root.transform, false);\n                hill.transform.position = HillPosition;\n                AssetDatabase.SaveAssets();\n                EditorSceneManager.MarkSceneDirty(scene);\n                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Review scene save failed.");\n                Selection.activeGameObject = hill;\n                if (SceneView.lastActiveSceneView != null)\n                    SceneView.lastActiveSceneView.LookAt(HillPosition + Vector3.up*15f, Quaternion.Euler(50f,0f,0f), 125f);\n                Debug.Log($"M01 ROCKHILL_B: {triangles} triangles, one mesh renderer, {seen.Count} materials. Saved {ReviewScene}. F unchanged.");\n            }\n            finally { if (staged) Object.DestroyImmediate(staged); }\n        }\n        static Material Required(string name)\n        {\n            var m = AssetDatabase.LoadAssetAtPath<Material>(Palette + name);\n            if (!m) throw new InvalidOperationException("Missing Locked material " + name);\n            return m;\n        }\n        static Material Local(string name, Color c)\n        {\n            string path = Package + "Materials/" + name + ".mat";\n            var m = AssetDatabase.LoadAssetAtPath<Material>(path);\n            if (!m)\n            {\n                m = new Material(Required("028_Stone__VISUAL02_.mat")) { name = name };\n                AssetDatabase.CreateAsset(m, path);\n            }\n            m.SetColor("_BaseColor", c);\n            if (m.HasProperty("_Color")) m.SetColor("_Color", c);\n            EditorUtility.SetDirty(m);\n            return m;\n        }\n    }\n}\n'
README = '# M01 RockHill B — structural ridge trial\n\nA was reviewed in actual flight: standalone grass/rock mesh direction accepted; oversized triangular facets, abstract shape and noisy palette rejected. B is an independent asset and review scene. No changes to A, F, production M01, or the Codex studies.\n\nB is one continuous mesh: nine hand-authored cross sections and their intermediate samples, coherent crest and ledge lines, irregular turf incursions, connected rock ribs, and low meadow shoulders. 289 vertices, 512 triangles, seven material slots, Y -2..35, 199 x 184 footprint. Material zones and exceptions are explicitly editable in the source cage, not runtime masks. Lower perimeter uses Locked Meadow. Warm, restrained brown palette. No trees, scatter, colliders or runtime code. Open buried edge by design.\n\nEditable `Source~/RockHill_B.blend`, generator `Source~/M01_ROCKHILL_B.py`, FBX in Models. Install via `M01RockHillStudyB.RockHillAuthoring.Install()`; the review copies F and substitutes a flat visual meadow, same position and game camera as A. Source banks remain read-only. Original invisible collision terrain and tactical map are unchanged. Compare A and B in normal flight; check apron contact, actual facet scale, ledges, palette and shadows. Import validation checks topology, bounds and material slots. Mesh projection and edge topology verified outside Blender; actual Blender and Unity test pending. Performance not profiled.\n'
HANDOFF = '## RESUME HERE — M01 RockHill B / structural ridge\n\n2026-12-09 | User flight-reviewed A: standalone mesh direction accepted, but large abstract facets and patchwork palette rejected. B is a separate Blender mesh study under `Assets/Experiments/M01RockHillStudyB/`: hand-authored cross sections, connected ledges and rock faces, quieter warm palette, flatter irregular meadow apron, 512 triangles and Y35 peak. Compile then run `M01RockHillStudyB.RockHillAuthoring.Install()` in saved Edit Mode. Compare `RockHill_B_Review.unity` against A from gameplay camera. Preserve A, F, Locked and production scenes. No vegetation or added gameplay geometry. [B notes](Assets/Experiments/M01RockHillStudyB/README.md). Local Blender export/Unity check pending.'

def blender_export(out):
    import bpy
    from pathlib import Path
    out=Path(out);out.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    verts,faces=make_geometry()
    mesh=bpy.data.meshes.new('RockHill_B_Mesh')
    # Unity X/Y/Z -> Blender X/-Z/Y; same physical shape and outward normals.
    mesh.from_pydata([(x,-z,y) for x,y,z in verts],[],[f[:3] for f in faces]);mesh.update()
    if mesh.validate(verbose=True): raise RuntimeError('Unexpected mesh validation correction')
    obj=bpy.data.objects.new('RockHill_B',mesh);bpy.context.collection.objects.link(obj)
    def linear(c): return c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4
    slots=list(PALETTE)
    for key,(name,rgb) in PALETTE.items():
        mat=bpy.data.materials.new('RH_'+name);mat.use_nodes=True
        rgba=tuple(linear(c) for c in rgb)+(1.,)
        mat.diffuse_color=rgba
        bsdf=mat.node_tree.nodes.get('Principled BSDF')
        bsdf.inputs['Base Color'].default_value=rgba;bsdf.inputs['Roughness'].default_value=.92
        mesh.materials.append(mat)
    for poly,face in zip(mesh.polygons,faces):
        poly.material_index=slots.index(face[3]);poly.use_smooth=False
    bpy.context.view_layer.objects.active=obj;obj.select_set(True)
    # Source opens framed in material-color solid mode, without studio objects in export.
    from mathutils import Quaternion
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type=='VIEW_3D':
                space=area.spaces.active;space.shading.color_type='MATERIAL'
                space.region_3d.view_distance=265
                space.region_3d.view_location=(0,0,13)
                space.region_3d.view_rotation=Quaternion((0.89,0.44,0.10,0.05)).normalized()
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'RockHill_B.blend'))
    bpy.ops.export_scene.fbx(filepath=str(out/'RockHill_B.fbx'),use_selection=True,object_types={'MESH'},
        global_scale=1.0,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',
        use_mesh_modifiers=False,mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False)
    print('RockHill B exported:',len(verts),'vertices',len(faces),'triangles')


def find_blender(explicit):
    import os,shutil,re
    from pathlib import Path
    if explicit:
        p=Path(explicit).expanduser()
        if p.is_file():return str(p)
        raise SystemExit('Blender executable not found: '+str(p))
    env=os.environ.get('BLENDER_EXE')
    if env and Path(env).is_file():return env
    p=shutil.which('blender') or shutil.which('blender.exe')
    if p:return p
    candidates=[]
    for var in ['ProgramFiles','ProgramW6432','ProgramFiles(x86)']:
        if os.environ.get(var):
            candidates.extend((Path(os.environ[var])/'Blender Foundation').glob('Blender */blender.exe'))
    if candidates:return str(max(candidates,key=lambda p:tuple(map(int,re.findall(r'\d+',p.parent.name))) or (0,)))
    raise SystemExit('Blender not found. Pass --blender "C:/path/to/blender.exe" (no project changes made).')


def install(argv):
    import argparse,subprocess,tempfile,shutil,os
    from pathlib import Path
    parser=argparse.ArgumentParser(description='Install the isolated M01 Blender RockHill B study')
    parser.add_argument('--apply',action='store_true',required=True)
    parser.add_argument('--blender',help='Path to Blender executable if not found automatically')
    args=parser.parse_args(argv)
    root=Path.cwd()
    source=root/'Assets/_Project/Scenes/Polish/Mission01_Landscape_Working.unity'
    package=root/'Assets/Experiments/M01RockHillStudyB'
    handoff=root/'HANDOFF.md'
    if not source.is_file() or not handoff.is_file():raise SystemExit('Run from the air-combat repository root after CLEANUP01.')
    if not (root/'Assets/Experiments/M01RockHillStudy/RockHill_A_Review.unity').is_file():raise SystemExit('Missing A review scene; preserve the accepted comparison before installing B.')
    if package.exists():raise SystemExit('Study folder already exists. Refusing to overwrite. For a repeat Unity bake run RockHillAuthoring.Install().')
    old=handoff.read_text(encoding='utf-8-sig')
    pos=old.find('## RESUME HERE')
    if pos<0:raise SystemExit('Missing RESUME HERE heading; no changes made.')
    blender=find_blender(args.blender)
    print('Using Blender:',blender,flush=True)
    script=Path(__file__).resolve()
    with tempfile.TemporaryDirectory(prefix='m01-rockhill-') as tmp:
        temp=Path(tmp)
        subprocess.run([blender,'--background','--factory-startup','--python-exit-code','1','--python',str(script),'--','--blender-export',str(temp)],check=True)
        for name in ['RockHill_B.blend','RockHill_B.fbx']:
            if not (temp/name).is_file() or (temp/name).stat().st_size<100:raise RuntimeError('Export did not create '+name)
        # Stage a complete package outside Assets; publish only after successful export.
        staged=temp/'M01RockHillStudyB';staged.mkdir()
        for d in ['Source~','Models','Editor','Materials']:(staged/d).mkdir()
        shutil.copy2(temp/'RockHill_B.blend',staged/'Source~/RockHill_B.blend')
        shutil.copy2(temp/'RockHill_B.fbx',staged/'Models/RockHill_B.fbx')
        shutil.copy2(script,staged/'Source~/M01_ROCKHILL_B.py')
        (staged/'Editor/RockHillAuthoring.cs').write_text(CSHARP,encoding='utf-8')
        (staged/'README.md').write_text(README,encoding='utf-8')
        (staged/'Materials/.gitkeep').write_text('',encoding='utf-8')
        if package.exists():raise RuntimeError('Study appeared during export; not overwriting')
        shutil.copytree(staged,package)
    previous=old[pos:].replace('## RESUME HERE','## Previous pass',1)
    new=old[:pos]+HANDOFF+'\n\n'+previous
    handoff.write_text(new,encoding='utf-8')
    print('Installed:',package.relative_to(root))
    print('Next: unity recompile, then M01RockHillStudyB.RockHillAuthoring.Install() in saved Edit Mode.')

if __name__=='__main__':
    import sys
    if '--blender-export' in sys.argv:
        i=sys.argv.index('--blender-export');blender_export(sys.argv[i+1])
    else:install(sys.argv[1:])
