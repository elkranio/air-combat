# Explicit hand-shaped contour cage. Coordinates in Unity X, height Y, Z.
# Traverse anticlockwise in X/Z; top face winding is corrected on export.
RINGS = [
[(-98,-19,-2),(-85,-46,-2),(-59,-67,-2),(-28,-83,-2),(7,-83,-2),(46,-72,-2),(75,-54,-2),(92,-25,-2),(96,9,-2),(80,40,-2),(54,62,-2),(19,78,-2),(-18,83,-2),(-55,67,-2),(-83,42,-2),(-96,12,-2)],
[(-75,-18,4),(-67,-37,5),(-47,-51,6),(-24,-62,4),(8,-65,3),(37,-56,6),(55,-40,7),(73,-18,5),(75,6,6),(62,32,8),(42,49,6),(15,59,5),(-16,65,6),(-43,50,5),(-64,30,7),(-75,7,5)],
[(-51,-15,11),(-49,-29,13),(-34,-43,14),(-13,-49,12),(9,-50,13),(27,-43,11),(35,-25,12),(39,-8,12),(41,10,12),(35,23,14),(26,34,13),(8,46,16),(-13,50,12),(-33,38,14),(-45,20,17),(-53,3,13)],
[(-33,-13,22),(-37,-26,20),(-24,-31,28),(-10,-39,25),(7,-37,23),(17,-27,26),(30,-20,28),(34,-3,21),(35,11,26),(29,19,29),(18,28,30),(4,33,26),(-13,37,30),(-24,26,23),(-30,13,26),(-37,-1,22)],
[(-22,-9,30),(-23,-20,29),(-15,-23,34),(-6,-27,31),(6,-25,30),(13,-19,32),(20,-13,33),(19,-1,28),(22,9,32),(17,14,34),(11,19,33),(1,23,31),(-12,26,34),(-18,16,30),(-20,7,32),(-25,-1,28)]
]
# Input triples (x,z,h), stored in X,Y,Z. Material codes per bay triangle.
# M meadow, G grassy slope, D deeper turf, T dry thin soil, R weathered rock, S rock, F dark fracture.
# Deliberately keep skirt and several tongues of turf climbing up the asymmetric ridge.
# A and B assign individual triangles, not height/slope thresholds.
BANDS = [
('MMMMMMMMMMMMMMMM','MMMMMMMMMMMMMMMM'),
('MGMMGMTGMMMGMDMM','GMMGMMMGGMMGMMGM'),
('GGGGGTSSSTSGGGDG','GGRGTRSFSRRTGDGG'),
('TSSRTSSSFRSSGTRS','GSRSTFSRSSRTGSSG'),
]
# cap: two irregular spine groups split by connected ridge faces (no radial cone).
# 16 perimeter vertices paired against an internal ridge strip from south to north.
SPINE = [(-10,-16,33),(-2,-5,30),(7,7,35),(0,17,32)]
# top cap sectors manually assigned by triangle (left and right sides use irregular exposed colors)
PALETTE = {
'M':('Meadow',(0.4392157,0.60784316,0.34509805)),
'G':('HillGrass',(0.39215687,0.5372549,0.33333334)),
'D':('DeepGrass',(0.37254903,0.5411765,0.29803923)),
'T':('ThinSoil',(0.45,0.48,0.31)),
'R':('WeatheredRock',(0.46,0.405,0.32)),
'S':('Rock',(0.53,0.455,0.365)),
'F':('Fracture',(0.37,0.335,0.28)),
}

def make_geometry():
    v=[(x+0.28*z,h,z*1.08) for ring in RINGS for x,z,h in ring]+[(x+0.28*z,h,z*1.08) for x,z,h in SPINE]
    faces=[]
    def tri(a,b,c,mat):
        ax,ay,az=v[a];bx,by,bz=v[b];cx,cy,cz=v[c]
        ny=(bz-az)*(cx-ax)-(bx-ax)*(cz-az)
        if abs(ny)<1e-8: raise ValueError(f'zero projected triangle: {a,b,c}')
        if ny<0:b,c=c,b
        faces.append((a,b,c,mat))
    for r,(ma,mb) in enumerate(BANDS):
        assert len(ma)==len(mb)==16
        for i in range(16):
            j=(i+1)%16;a=r*16+i;b=r*16+j;c=(r+1)*16+j;d=(r+1)*16+i
            if (i+r)%3==0:tri(a,b,d,ma[i]);tri(b,c,d,mb[i])
            else:tri(a,b,c,ma[i]);tri(a,c,d,mb[i])
    # Perimeter arc from south tip index 3 to north tip index 11 on east and west.
    # Each chain is triangulated against the ridge; manually chosen intervals avoid symmetric fan.
    o=64;s=80
    # South end around indices 1..5, north end around 10..14.
    for i,mat in [(1,'R'),(2,'S'),(3,'T'),(4,'S')]:tri(o+i,o+i+1,s,mat)
    for i,mat in [(10,'R'),(11,'G'),(12,'T'),(13,'G')]:tri(o+i,o+i+1,s+3,mat)
    # East chain 5 -> 10 and west chain 1 -> 14 (decreasing).
    tri(o+5,o+6,s,'S');tri(o+6,s+1,s,'R');tri(o+6,o+7,s+1,'S');tri(o+7,o+8,s+1,'F');tri(o+8,s+2,s+1,'R');tri(o+8,o+9,s+2,'S');tri(o+9,o+10,s+2,'R');tri(o+10,s+3,s+2,'S')
    tri(o+1,o+0,s,'R');tri(o+0,s+1,s,'S');tri(o+0,o+15,s+1,'T');tri(o+15,o+14,s+1,'G');tri(o+14,s+2,s+1,'T');tri(o+14,s+3,s+2,'G')
    return v,faces

CSHARP = 'using System;\nusing System.Collections.Generic;\nusing System.Linq;\nusing UnityEditor;\nusing UnityEditor.SceneManagement;\nusing UnityEngine;\nusing UnityEngine.SceneManagement;\nusing Object = UnityEngine.Object;\n\nnamespace M01RockHillStudy\n{\n    public static class RockHillAuthoring\n    {\n        const string Package = "Assets/Experiments/M01RockHillStudy/";\n        const string SourceScene = "Assets/_Project/Scenes/Polish/Mission01_Landscape_Working.unity";\n        const string ReviewScene = Package + "RockHill_A_Review.unity";\n        const string ModelPath = Package + "Models/RockHill_A.fbx";\n        const string PrefabPath = Package + "RockHill_A.prefab";\n        const string Palette = "Assets/_Project/Art/Phase01VisualLock/Materials/";\n        const string RootName = "RockHill A / visual review";\n        const string LandRoot = "Geography Study 02 / Ground";\n        const string NatureRoot = "Geography Study 02 / Decoration anchors";\n        static readonly Vector3 HillPosition = new Vector3(-936f, 0f, -625f);\n        static readonly string[] Slots = {"Meadow", "HillGrass", "DeepGrass", "ThinSoil", "WeatheredRock", "Rock", "Fracture"};\n\n        [MenuItem("Air Combat/Authoring/M01 RockHill Study/Install A review")]\n        public static void Install()\n        {\n            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||\n                SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().isDirty ||\n                string.IsNullOrEmpty(SceneManager.GetActiveScene().path))\n                throw new InvalidOperationException("Finish compiling, save the scene and exit Play Mode first.");\n            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(SourceScene))\n                throw new InvalidOperationException("Missing saved F workbench: " + SourceScene);\n            var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;\n            if (!importer) throw new InvalidOperationException("FBX not imported: " + ModelPath);\n            importer.globalScale = 1f;\n            importer.importNormals = ModelImporterNormals.Import;\n            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;\n            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;\n            importer.importAnimation = false;\n            importer.SaveAndReimport();\n            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);\n            if (!model) throw new InvalidOperationException("Unable to load FBX model.");\n            var materials = new Dictionary<string, Material> {\n                ["Meadow"] = Required("006_Meadow__VISUAL03_.mat"),\n                ["HillGrass"] = Required("011_Hill__VISUAL03_.mat"),\n                ["DeepGrass"] = Required("008_MeadowDeep__VISUAL03_.mat"),\n                ["ThinSoil"] = Local("ThinSoil", new Color(.45f,.48f,.31f)),\n                ["WeatheredRock"] = Local("WeatheredRock", new Color(.46f,.405f,.32f)),\n                ["Rock"] = Local("Rock", new Color(.53f,.455f,.365f)),\n                ["Fracture"] = Local("Fracture", new Color(.37f,.335f,.28f)),\n            };\n            bool created = !AssetDatabase.LoadAssetAtPath<SceneAsset>(ReviewScene);\n            if (created && !AssetDatabase.CopyAsset(SourceScene, ReviewScene))\n                throw new InvalidOperationException("Could not copy F to review scene.");\n            var scene = SceneManager.GetActiveScene().path == ReviewScene ? SceneManager.GetActiveScene() :\n                EditorSceneManager.OpenScene(ReviewScene, OpenSceneMode.Single);\n            GameObject staged = null;\n            try\n            {\n                var roots = scene.GetRootGameObjects();\n                var land = roots.Single(r => r.name == LandRoot);\n                var nature = roots.Single(r => r.name == NatureRoot);\n                foreach (var visual in new[]{land,nature})\n                    if (visual.GetComponentsInChildren<Collider>(true).Length != 0 ||\n                        visual.GetComponentsInChildren<MonoBehaviour>(true).Length != 0)\n                        throw new InvalidOperationException("Review visual root contains gameplay components: " + visual.name);\n                staged = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);\n                staged.name = "RockHill_A";\n                staged.transform.position = Vector3.zero;\n                var renderers = staged.GetComponentsInChildren<MeshRenderer>(true);\n                if (renderers.Length != 1) throw new InvalidOperationException("Expected exactly one mesh renderer.");\n                var renderer = renderers[0];\n                var seen = new HashSet<string>();\n                var mapped = renderer.sharedMaterials.Select(m => {\n                    if (!m) throw new InvalidOperationException("Missing FBX material slot.");\n                    string slot = Slots.SingleOrDefault(s => m.name == "RH_" + s);\n                    if (slot == null) throw new InvalidOperationException("Unexpected FBX material: " + m.name);\n                    seen.Add(slot); return materials[slot];\n                }).ToArray();\n                if (seen.Count != Slots.Length) throw new InvalidOperationException("Not all seven source material slots survived import.");\n                renderer.sharedMaterials = mapped;\n                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;\n                renderer.receiveShadows = true;\n                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;\n                var bounds = renderer.bounds;\n                long triangles = Enumerable.Range(0,mesh.subMeshCount).Sum(i => (long)mesh.GetIndexCount(i)/3L);\n                if (triangles != 150 || Mathf.Abs(bounds.min.y + 2f) > .3f || Mathf.Abs(bounds.max.y - 35f) > .3f ||\n                    Mathf.Abs(bounds.size.x - 201.84f) > 1f || Mathf.Abs(bounds.size.z - 179.28f) > 1f)\n                    throw new InvalidOperationException($"FBX axis/scale/topology mismatch: {triangles} tris, {bounds}. Expected 201.84 x 37 x 179.28, Y -2..35.");\n                if (!PrefabUtility.SaveAsPrefabAsset(staged, PrefabPath))\n                    throw new InvalidOperationException("Failed to save reusable prefab.");\n                Object.DestroyImmediate(staged); staged = null;\n                // Only the copied review scene is altered. F banks remain read-only.\n                var previous = roots.SingleOrDefault(r => r.name == RootName);\n                if (previous) Object.DestroyImmediate(previous);\n                land.SetActive(false); nature.SetActive(false);\n                foreach (var terrain in roots.SelectMany(r => r.GetComponentsInChildren<Terrain>(true)))\n                { terrain.drawHeightmap = false; terrain.drawTreesAndFoliage = false; }\n                var root = new GameObject(RootName);\n                SceneManager.MoveGameObjectToScene(root, scene);\n                var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);\n                ground.name = "Flat visual meadow (review only)";\n                Object.DestroyImmediate(ground.GetComponent<Collider>());\n                ground.transform.SetParent(root.transform, false);\n                ground.transform.position = new Vector3(600f, 0f, 600f);\n                ground.transform.localScale = new Vector3(520f, 1f, 520f);\n                ground.GetComponent<MeshRenderer>().sharedMaterial = materials["Meadow"];\n                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);\n                var hill = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);\n                hill.transform.SetParent(root.transform, false);\n                hill.transform.position = HillPosition;\n                AssetDatabase.SaveAssets();\n                EditorSceneManager.MarkSceneDirty(scene);\n                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Review scene save failed.");\n                Selection.activeGameObject = hill;\n                if (SceneView.lastActiveSceneView != null)\n                    SceneView.lastActiveSceneView.LookAt(HillPosition + Vector3.up*15f, Quaternion.Euler(50f,0f,0f), 125f);\n                Debug.Log($"M01 ROCKHILL_A: {triangles} triangles, one mesh renderer, {seen.Count} materials. Saved {ReviewScene}. F unchanged.");\n            }\n            finally { if (staged) Object.DestroyImmediate(staged); }\n        }\n        static Material Required(string name)\n        {\n            var m = AssetDatabase.LoadAssetAtPath<Material>(Palette + name);\n            if (!m) throw new InvalidOperationException("Missing Locked material " + name);\n            return m;\n        }\n        static Material Local(string name, Color c)\n        {\n            string path = Package + "Materials/" + name + ".mat";\n            var m = AssetDatabase.LoadAssetAtPath<Material>(path);\n            if (!m)\n            {\n                m = new Material(Required("028_Stone__VISUAL02_.mat")) { name = name };\n                AssetDatabase.CreateAsset(m, path);\n            }\n            m.SetColor("_BaseColor", c);\n            if (m.HasProperty("_Color")) m.SetColor("_Color", c);\n            EditorUtility.SetDirty(m);\n            return m;\n        }\n    }\n}\n'
README = '# M01 RockHill A — Blender asset trial\n\nAfter the Bedrock A/B/C study, user and assistant prefer C relative to A/B but reject all three as a final mountain style: exposed rock still reads like an image applied to terrain. The new experiment is a single reusable Blender mesh placed on flat meadow. No changes to F, production M01, the previous study, lighting or gameplay.\n\n## Asset\n\nOne hand-authored asymmetric contour cage and internal ridge strip, 84 source vertices / 150 flat-shaded triangles. The model extends about 202 × 179 units, from Y −2 (buried perimeter) to Y35. Grass apron, rising grassy shoulders and brown-gray rock crest are connected faces of the same mesh; materials are authored per face, not classified by height or painted on top. The outer band uses the exact Locked Meadow material in Unity. Palette and shape are provisional. No collider, runtime script, smoothing modifier or extra surface overlay. Seven material slots on one renderer; actual draw and shadow cost is not measured. The model is intentionally open at the buried underside (not intended for a floating object).\n\n`Source~/RockHill_A.blend` is the editable Blender file; `Models/RockHill_A.fbx` is its Unity export. `Source~/M01_ROCKHILL_A.py` retains the explicit cage and export source. `RockHill_A.prefab` is created by the Unity authoring tool with the shared Locked greens and four local soil/stone materials. To edit the model, open the blend and export FBX again using the same RH_* slot names; the initial Install validates the exact A topology and bounds, so changed topology requires updating those explicit validation expectations.\n\n## Review\n\n`RockHill_A_Review.unity` is a saved copy of the F workbench, created by `M01RockHillStudy.RockHillAuthoring.Install()` after compilation. The copy hides the F visual land and nature roots, turns off built-in terrain rendering, and shows a flat green plane. The new hill is at X −936, Z −625, base Y0. Original mission camera, lighting, airfield, cliffs, flight and mission components remain. All source banks are read-only; no original scene is modified. The tactical map and original invisible collision/data terrain are unchanged, so this is a visual sandbox, not an integrated mission. Start M01 normally or inspect the selected hill in Scene View. No vegetation on the hill in this first isolated comparison.\n\n```bash\nunity command --project-path "E:/Unity/air-combat" script eval \'M01RockHillStudy.RockHillAuthoring.Install();\'\n```\n\nCheck whether a standalone mountain form reads naturally at gameplay scale and whether the grass apron disappears into the plane; inspect the crest from oblique and gameplay views. Check import scale, materials, shadow and no errors. Source cage projection, topology and height range were checked externally. Blender export and Unity validation are pending local execution. No result has been integrated.\n'
HANDOFF = '## RESUME HERE — M01 RockHill A / standalone Blender mesh\n\n2026-12-09 | User and ChatGPT prefer C relative to A/B but reject all three Bedrock variants as a final style: rock looks laid on top. Try a standalone Blender hill, one contiguous grass/stone mesh on flat ground. `Assets/Experiments/M01RockHillStudy/` contains the editable blend, FBX, authoring tool and source cage. Run `M01RockHillStudy.RockHillAuthoring.Install()` after compilation in saved Edit Mode. The separate visual review scene hides F ground/nature and uses a flat meadow at Y0; hill at X=-936 Z=-625, 150 triangles, Y-2..35. Preserve F, Locked and all production missions. Review silhouette, crest, grass contact and lighting from normal flight camera. Blender export runs locally; Unity import/visual checks pending. [RockHill A notes](Assets/Experiments/M01RockHillStudy/README.md).'

def blender_export(out):
    import bpy
    from pathlib import Path
    out=Path(out);out.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    verts,faces=make_geometry()
    mesh=bpy.data.meshes.new('RockHill_A_Mesh')
    # Unity X/Y/Z -> Blender X/-Z/Y; same physical shape and outward normals.
    mesh.from_pydata([(x,-z,y) for x,y,z in verts],[],[f[:3] for f in faces]);mesh.update()
    if mesh.validate(verbose=True): raise RuntimeError('Unexpected mesh validation correction')
    obj=bpy.data.objects.new('RockHill_A',mesh);bpy.context.collection.objects.link(obj)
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
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'RockHill_A.blend'))
    bpy.ops.export_scene.fbx(filepath=str(out/'RockHill_A.fbx'),use_selection=True,object_types={'MESH'},
        global_scale=1.0,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',
        use_mesh_modifiers=False,mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False)
    print('RockHill A exported:',len(verts),'vertices',len(faces),'triangles')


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
    parser=argparse.ArgumentParser(description='Install the isolated M01 Blender RockHill A study')
    parser.add_argument('--apply',action='store_true',required=True)
    parser.add_argument('--blender',help='Path to Blender executable if not found automatically')
    args=parser.parse_args(argv)
    root=Path.cwd()
    source=root/'Assets/_Project/Scenes/Polish/Mission01_Landscape_Working.unity'
    package=root/'Assets/Experiments/M01RockHillStudy'
    handoff=root/'HANDOFF.md'
    if not source.is_file() or not handoff.is_file():raise SystemExit('Run from the air-combat repository root after CLEANUP01.')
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
        for name in ['RockHill_A.blend','RockHill_A.fbx']:
            if not (temp/name).is_file() or (temp/name).stat().st_size<100:raise RuntimeError('Export did not create '+name)
        # Stage a complete package outside Assets; publish only after successful export.
        staged=temp/'M01RockHillStudy';staged.mkdir()
        for d in ['Source~','Models','Editor','Materials']:(staged/d).mkdir()
        shutil.copy2(temp/'RockHill_A.blend',staged/'Source~/RockHill_A.blend')
        shutil.copy2(temp/'RockHill_A.fbx',staged/'Models/RockHill_A.fbx')
        shutil.copy2(script,staged/'Source~/M01_ROCKHILL_A.py')
        (staged/'Editor/RockHillAuthoring.cs').write_text(CSHARP,encoding='utf-8')
        (staged/'README.md').write_text(README,encoding='utf-8')
        (staged/'Materials/.gitkeep').write_text('',encoding='utf-8')
        if package.exists():raise RuntimeError('Study appeared during export; not overwriting')
        shutil.copytree(staged,package)
    previous=old[pos:].replace('## RESUME HERE','## Previous pass',1)
    new=old[:pos]+HANDOFF+'\n\n'+previous
    handoff.write_text(new,encoding='utf-8')
    print('Installed:',package.relative_to(root))
    print('Next: unity recompile, then M01RockHillStudy.RockHillAuthoring.Install() in saved Edit Mode.')

if __name__=='__main__':
    import sys
    if '--blender-export' in sys.argv:
        i=sys.argv.index('--blender-export');blender_export(sys.argv[i+1])
    else:install(sys.argv[1:])
