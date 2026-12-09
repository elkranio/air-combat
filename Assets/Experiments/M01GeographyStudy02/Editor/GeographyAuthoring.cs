using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace M01GeographyStudy02
{
    public static class GeographyAuthoring
    {
        internal const string Package="Assets/Experiments/M01GeographyStudy02/";
        internal const string LandRoot="Geography Study 02 / Ground";
        internal const string AnchorRoot="Geography Study 02 / Decoration anchors";
        private const string Mission="Assets/_Project/Scenes/Missions/Mission01_FirstSortie.unity";
        private const string Locked="Assets/_Project/Scenes/Polish/Phase01_Airfield_Locked.unity";
        private const string Art="Assets/_Project/Art/Phase01VisualLock/";
        private static readonly string[] Names={"D_RollingCountry","E_RidgesAndValleys","F_MixedGeography"};

        [MenuItem("Air Combat/Authoring/M01 Geography Study 02/Bake all base geographies")]
        public static void BakeAll()
        {
            foreach(var name in new[]{"D","E","F"}) BakeGeography(name);
        }

        [MenuItem("Air Combat/Authoring/M01 Geography Study 02/Bake D - Rolling Country")]
        public static void BakeD()=>BakeGeography("D");
        [MenuItem("Air Combat/Authoring/M01 Geography Study 02/Bake E - Ridges and Valleys")]
        public static void BakeE()=>BakeGeography("E");
        [MenuItem("Air Combat/Authoring/M01 Geography Study 02/Bake F - Mixed Geography")]
        public static void BakeF()=>BakeGeography("F");

        public static void BakeGeography(string variant)
        {
            var scenePath=ScenePath(variant);
            var state=ReadState(variant,false);
            state.geography=Read<GeographyPlan>($"{Package}Plans/{variant}.json");
            Bake(scenePath,variant,state,GeographyLayout.Tiles().ToArray(),true);
        }

        public static void BakeSector(string variant,string sector)
        {
            int index=Id(sector,GeographyLayout.SectorIds);
            var state=ReadState(variant,true);
            state.sectors[index]=Read<SectorEdit>(Draft(variant,sector));
            Bake(ScenePath(variant),variant,state,GeographyLayout.Tiles()
                .Where(r=>GeographyLayout.Owner(r.center)==index).ToArray(),false);
        }

        public static void BakeTransition(string variant,string seam)
        {
            int index=Id(seam,GeographyLayout.SeamIds);
            var state=ReadState(variant,true);
            var draft=Read<Transition>(Draft(variant,seam));
            draft.Validate();
            var band=GeographyLayout.Band(index,Mathf.Max(state.seams[index].width,draft.width));
            state.seams[index]=draft;
            Bake(ScenePath(variant),variant,state,GeographyLayout.Tiles().Where(r=>r.Overlaps(band)).ToArray(),false);
        }

        public static string PrepareTransitionDraft(string variant,string seam)
        {
            RequireEditMode();
            int index=Id(seam,GeographyLayout.SeamIds);
            var state=ReadState(variant,true);
            var path=Draft(variant,seam);
            if(!File.Exists(path)) Write(path,state.seams[index]);
            return path;
        }

        public static string AddDecorationAnchor(string sector,string name,float x,float z)
        {
            RequireEditMode();
            var scene=SceneManager.GetActiveScene();
            if(!IsStudy(scene.path)) throw new InvalidOperationException("Open a Geography Study 02 scene.");
            int index=Id(sector,GeographyLayout.SectorIds);
            var p=new Vector2(x,z);
            if(GeographyLayout.Owner(p)!=index)
                throw new ArgumentOutOfRangeException(nameof(x),"Anchor must fall inside the selected sector.");
            var roots=scene.GetRootGameObjects();
            var decoration=roots.Single(r=>r.name==AnchorRoot).transform.Find(sector);
            var land=roots.Single(r=>r.name==LandRoot);
            var y=HeightAt(land,p);
            var item=Child(decoration,name);
            item.position=new Vector3(x,y,z);
            Undo.RegisterCreatedObjectUndo(item.gameObject,"Place decoration anchor");
            Selection.activeTransform=item;
            EditorSceneManager.MarkSceneDirty(scene);
            return $"{sector}/{item.name} at {item.position:F2}";
        }

        internal static float HeightAt(GameObject land,Vector2 p)
        {
            foreach(var filter in land.GetComponentsInChildren<MeshFilter>())
            {
                var b=filter.GetComponent<MeshRenderer>().bounds;
                if(p.x<b.min.x || p.x>b.max.x || p.y<b.min.z || p.y>b.max.z) continue;
                var q=filter.transform.InverseTransformPoint(new Vector3(p.x,0,p.y));
                var v=filter.sharedMesh.vertices;
                var t=filter.sharedMesh.triangles;
                for(int i=0;i<t.Length;i+=3)
                {
                    var a=v[t[i]];
                    var u=v[t[i+1]]-a;
                    var w=v[t[i+2]]-a;
                    var d=u.x*w.z-u.z*w.x;
                    var b0=((q.x-a.x)*w.z-(q.z-a.z)*w.x)/d;
                    var c0=(u.x*(q.z-a.z)-u.z*(q.x-a.x))/d;
                    if(b0>=-.00001f && c0>=-.00001f && b0+c0<=1.00001f)
                        return filter.transform.position.y+a.y+b0*u.y+c0*w.y;
                }
            }
            throw new InvalidOperationException($"No baked surface at {p}.");
        }

        private static void Bake(string path,string variant,AppliedGeography state,Rect[] regions,bool whole)
        {
            RequireEditMode();
            var previous=SceneManager.GetActiveScene();
            if(SceneManager.sceneCount!=1 || previous.isDirty || string.IsNullOrEmpty(previous.path))
                throw new InvalidOperationException("Use one saved scene and resolve any pending scene edits before baking.");
            state.Prepare();
            string priorPath=previous.path;
            EnsureFolder(Package+"Scenes");
            EnsureFolder(Package+"Baked/"+variant);
            EnsureFolder(Package+"Drafts/"+variant);
            bool created=!AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            if(created && (!whole || !AssetDatabase.CopyAsset(Mission,path)))
                throw new InvalidOperationException("Could not create the experiment copy.");
            try
            {
                var scene=priorPath==path ? previous : EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
                var roots=scene.GetRootGameObjects();
                var terrain=new GeographyMesh(state,new GroundPads(roots));
                // All geometry is calculated and checked before touching any persistent mesh.
                var staged=new List<Tile>(regions.Length);
                try
                {
                    foreach(var region in regions)
                    {
                        var (mesh,slots)=terrain.Build(region);
                        staged.Add(new Tile(region,mesh,slots));
                    }
                    var land=roots.SingleOrDefault(r=>r.name==LandRoot);
                    if(!land) land=new GameObject(LandRoot);
                    Store(variant,land.transform,staged,state.geography.softHighMeadow);
                    if(whole) ConfigureScene(roots);
                    EditorSceneManager.MarkSceneDirty(scene);
                    if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save "+path);
                    Write(StatePath(variant),state);
                    if(whole)
                        for(int i=0;i<GeographyLayout.SectorIds.Length;i++)
                        {
                            var draft=Draft(variant,GeographyLayout.SectorIds[i]);
                            if(!File.Exists(draft)) Write(draft,state.sectors[i]);
                        }
                    Debug.Log($"{variant}: baked {staged.Count} ground tiles, "+
                        $"{staged.Sum(t=>t.VertexCount):N0} vertices / {staged.Sum(t=>t.Triangles):N0} triangles in the selected region.");
                }
                finally
                {
                    foreach(var tile in staged)
                        if(tile.Mesh && !EditorUtility.IsPersistent(tile.Mesh)) Object.DestroyImmediate(tile.Mesh);
                }
            }
            catch
            {
                if(created)
                {
                    EditorSceneManager.OpenScene(priorPath,OpenSceneMode.Single);
                    AssetDatabase.DeleteAsset(path);
                }
                throw;
            }
        }

        private static void Store(string variant,Transform root,IEnumerable<Tile> tiles,bool softHighMeadow)
        {
            var materials=AssetDatabase.FindAssets("t:Material",new[]{Art+"Materials"})
                .Select(AssetDatabase.GUIDToAssetPath)
                .ToDictionary(p=>int.Parse(Path.GetFileName(p).Substring(0,3)),AssetDatabase.LoadAssetAtPath<Material>);
            if(softHighMeadow)
            {
                // Only replace the high-meadow slot for this variant's baked tiles.
                // Never edit the Locked palette or create per-tile materials.
                var meadow=materials[6];
                var verge=materials[9];
                var tint=Color.Lerp(meadow.GetColor("_BaseColor"),verge.GetColor("_BaseColor"),.30f);
                var materialPath=$"{Package}Baked/{variant}/HighMeadowSoft.mat";
                var soft=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if(!soft)
                {
                    if(AssetDatabase.LoadMainAssetAtPath(materialPath))
                        throw new InvalidOperationException("Unexpected asset at "+materialPath);
                    soft=new Material(meadow) {name="HighMeadowSoft"};
                    soft.SetColor("_BaseColor",tint);
                    if(soft.HasProperty("_Color")) soft.SetColor("_Color",tint);
                    AssetDatabase.CreateAsset(soft,materialPath);
                }
                else if(soft.GetColor("_BaseColor")!=tint)
                {
                    soft.SetColor("_BaseColor",tint);
                    if(soft.HasProperty("_Color")) soft.SetColor("_Color",tint);
                    EditorUtility.SetDirty(soft);
                }
                AssetDatabase.SaveAssetIfDirty(soft);
                materials[9]=soft;
            }
            // Shared, variant-local thin-soil material; never modify Locked assets.
            if(tiles.Any(t=>t.Slots.Contains(100)))
            {
                var meadow=materials[6];
                var tint=Color.Lerp(meadow.GetColor("_BaseColor"),materials[28].GetColor("_BaseColor"),.55f);
                var materialPath=$"{Package}Baked/{variant}/BedrockThinSoil.mat";
                var soil=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if(!soil)
                {
                    if(AssetDatabase.LoadMainAssetAtPath(materialPath)) throw new InvalidOperationException(materialPath);
                    soil=new Material(meadow) {name="BedrockThinSoil"};
                    AssetDatabase.CreateAsset(soil,materialPath);
                }
                soil.SetColor("_BaseColor",tint);
                if(soil.HasProperty("_Color")) soil.SetColor("_Color",tint);
                EditorUtility.SetDirty(soil);
                AssetDatabase.SaveAssetIfDirty(soil);
                materials[100]=soil;
            }
            foreach(var group in tiles.GroupBy(t=>GeographyLayout.BankName(t.Rect)))
            {
                var path=$"{Package}Baked/{variant}/{group.Key}.asset";
                var bank=AssetDatabase.LoadAssetAtPath<TerrainMeshBank>(path);
                if(!bank)
                {
                    bank=ScriptableObject.CreateInstance<TerrainMeshBank>();
                    AssetDatabase.CreateAsset(bank,path);
                }
                var old=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToDictionary(m=>m.name);
                var parent=root.Find(group.Key);
                if(!parent) parent=Child(root,group.Key);
                foreach(var tile in group)
                {
                    var mesh=tile.Mesh;
                    var name=mesh.name;
                    if(old.TryGetValue(name,out var persistent))
                    {
                        persistent.Clear();
                        persistent.indexFormat=mesh.indexFormat;
                        persistent.vertices=mesh.vertices;
                        persistent.normals=mesh.normals;
                        persistent.subMeshCount=mesh.subMeshCount;
                        for(int i=0;i<mesh.subMeshCount;i++) persistent.SetTriangles(mesh.GetTriangles(i),i,false);
                        persistent.bounds=mesh.bounds;
                        EditorUtility.SetDirty(persistent);
                    }
                    else
                    {
                        persistent=mesh;
                        AssetDatabase.AddObjectToAsset(persistent,bank);
                        old.Add(name,persistent);
                    }
                    var node=parent.Find(name);
                    if(!node) node=Child(parent,name);
                    node.position=GeographyLayout.Origin(tile.Rect);
                    if(!node.TryGetComponent<MeshFilter>(out var filter)) filter=node.gameObject.AddComponent<MeshFilter>();
                    filter.sharedMesh=persistent;
                    if(!node.TryGetComponent<MeshRenderer>(out var renderer)) renderer=node.gameObject.AddComponent<MeshRenderer>();
                    renderer.sharedMaterials=tile.Slots.Select(i=>materials[i]).ToArray();
                    // Legacy gameplay cliffs and aircraft still cast onto the study surface.
                    renderer.shadowCastingMode=ShadowCastingMode.Off;
                }
                bank.SaveTiles(old.OrderBy(p=>p.Key,StringComparer.Ordinal).Select(p=>p.Value).ToArray());
                EditorUtility.SetDirty(bank);
                AssetDatabase.SaveAssetIfDirty(bank);
                AssetDatabase.ImportAsset(path);
            }
        }

        private static void ConfigureScene(GameObject[] roots)
        {
            var source=roots.SingleOrDefault(r=>r.name=="Mission01 / Phase01 mesh ground");
            if(source && (source.GetComponentsInChildren<Collider>(true).Length!=0 ||
                source.GetComponentsInChildren<MonoBehaviour>(true).Length!=0))
                throw new InvalidOperationException("The legacy visual ground has acquired gameplay dependencies.");
            var baseline=EditorSceneManager.OpenPreviewScene(Mission);
            try
            {
                var original=MapSettings(baseline.GetRootGameObjects()).FindProperty("map").objectReferenceValue;
                if(!original) throw new InvalidOperationException("M01 has no baked tactical map.");
                var map=MapSettings(roots);
                map.FindProperty("map").objectReferenceValue=original;
                map.FindProperty("autoBakeMap").boolValue=false;
                map.ApplyModifiedPropertiesWithoutUndo();
            }
            finally { EditorSceneManager.ClosePreviewScene(baseline); }

            var anchors=roots.SingleOrDefault(r=>r.name==AnchorRoot) ?? new GameObject(AnchorRoot);
            foreach(var sector in GeographyLayout.SectorIds)
                if(!anchors.transform.Find(sector)) Child(anchors.transform,sector);
            ApplyLighting(roots);
            if(source) Object.DestroyImmediate(source);
        }

        private static void ApplyLighting(GameObject[] roots)
        {
            var locked=EditorSceneManager.OpenPreviewScene(Locked);
            try
            {
                var references=locked.GetRootGameObjects();
                var reference=references.Single(r=>r.name=="Daylight").GetComponent<Light>();
                var sunRoot=roots.Single(r=>r.GetComponents<Behaviour>().Any(b=>b.GetType().Name=="CombatLightingRig"));
                var rig=sunRoot.GetComponents<Behaviour>().Single(b=>b.GetType().Name=="CombatLightingRig");
                rig.enabled=false;
                var sun=sunRoot.GetComponent<Light>();
                EditorUtility.CopySerialized(reference,sun);
                sunRoot.transform.rotation=reference.transform.rotation;
                if(reference.TryGetComponent<UniversalAdditionalLightData>(out var source) &&
                    sunRoot.TryGetComponent<UniversalAdditionalLightData>(out var target))
                {
                    EditorUtility.CopySerialized(source,target);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(target);
                }
                PrefabUtility.RecordPrefabInstancePropertyModifications(rig);
                PrefabUtility.RecordPrefabInstancePropertyModifications(sun);
                PrefabUtility.RecordPrefabInstancePropertyModifications(sunRoot.transform);
                var ambient=Read<LockedAmbient>(Art+"Capture.json");
                RenderSettings.sun=sun;
                RenderSettings.ambientMode=(AmbientMode)ambient.ambientMode;
                RenderSettings.ambientSkyColor=ambient.sky;
                RenderSettings.ambientEquatorColor=ambient.equator;
                RenderSettings.ambientGroundColor=ambient.ground;
                RenderSettings.ambientIntensity=ambient.ambientIntensity;
                RenderSettings.fog=false;
                RenderSettings.skybox=null;
                const string volumeName="Geography Study 02 / Daylight Clear";
                var go=roots.SingleOrDefault(r=>r.name==volumeName) ?? new GameObject(volumeName);
                if(!go.TryGetComponent<Volume>(out var volume)) volume=go.AddComponent<Volume>();
                var approved=references.Select(r=>r.GetComponent<Volume>()).Single(v=>v);
                go.layer=approved.gameObject.layer;
                volume.isGlobal=approved.isGlobal;
                volume.priority=approved.priority;
                volume.weight=approved.weight;
                volume.sharedProfile=approved.sharedProfile;
                var camera=roots.Select(r=>r.GetComponent<Camera>()).Single(c=>c)
                    .GetUniversalAdditionalCameraData();
                camera.volumeLayerMask=ambient.volumeMask;
                camera.renderPostProcessing=ambient.post;
                PrefabUtility.RecordPrefabInstancePropertyModifications(camera);
            }
            finally { EditorSceneManager.ClosePreviewScene(locked); }
        }

        private static SerializedObject MapSettings(GameObject[] roots)=>new SerializedObject(roots
            .SelectMany(r=>r.GetComponents<MonoBehaviour>()).Single(b=>b && b.GetType().Name=="TacticalMapView"));

        private static string ScenePath(string variant)
        {
            if(variant==null || variant.Length!=1 || variant[0]<'D' || variant[0]>'F')
                throw new ArgumentException("Variant must be D, E or F.",nameof(variant));
            return $"{Package}Scenes/M01_Geography_{Names[variant[0]-'D']}.unity";
        }

        internal static bool IsStudy(string path)=>path!=null && path.StartsWith(Package+"Scenes/",StringComparison.Ordinal);
        private static string StatePath(string variant)=>$"{Package}Baked/{variant}/Applied.json";
        private static string Draft(string variant,string id)=>$"{Package}Drafts/{variant}/{id}.json";

        private static AppliedGeography ReadState(string variant,bool required)
        {
            ScenePath(variant);
            var path=StatePath(variant);
            return required || File.Exists(path) ? Read<AppliedGeography>(path) : new AppliedGeography();
        }

        private static T Read<T>(string path) where T:class
        {
            if(!File.Exists(path)) throw new FileNotFoundException("Geography authoring source is missing.",path);
            return JsonUtility.FromJson<T>(File.ReadAllText(path)) ?? throw new InvalidDataException(path);
        }

        private static void Write(string path,object model)
        {
            File.WriteAllText(path,JsonUtility.ToJson(model,true)+"\n");
            AssetDatabase.ImportAsset(path);
        }

        private static int Id(string name,string[] choices)
        {
            int index=Array.IndexOf(choices,name);
            if(index<0) throw new ArgumentException("Expected "+string.Join(", ",choices),nameof(name));
            return index;
        }

        private static void RequireEditMode()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Finish compilation and stop Play Mode first.");
        }

        private static void EnsureFolder(string path)
        {
            if(AssetDatabase.IsValidFolder(path)) return;
            int split=path.LastIndexOf('/');
            var parent=path.Substring(0,split);
            EnsureFolder(parent);
            if(string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent,path.Substring(split+1))))
                throw new IOException("Could not create "+path);
        }

        private static Transform Child(Transform parent,string name)
        {
            var transform=new GameObject(name).transform;
            transform.SetParent(parent,false);
            return transform;
        }

        private sealed class Tile
        {
            internal readonly Rect Rect;
            internal readonly Mesh Mesh;
            internal readonly int[] Slots;
            internal readonly int VertexCount,Triangles;
            internal Tile(Rect rect,Mesh mesh,int[] slots)
            {
                Rect=rect;
                Mesh=mesh;
                Slots=slots;
                VertexCount=mesh.vertexCount;
                Triangles=mesh.triangles.Length/3;
            }
        }

        [Serializable]
        private sealed class LockedAmbient
        {
            public Color sky=Color.gray,equator=Color.gray,ground=Color.gray;
            public float ambientIntensity=1;
            public int ambientMode=1,volumeMask=1<<30;
            public bool post=true;
        }
    }
}
