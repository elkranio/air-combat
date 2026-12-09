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

namespace M01LandscapeStudy
{
    public static class LandscapeAuthoring
    {
        private const string Study="Assets/Experiments/M01LandscapeStudy/";
        private const string Mission="Assets/_Project/Scenes/Missions/Mission01_FirstSortie.unity";
        private const string Locked="Assets/_Project/Scenes/Polish/Phase01_Airfield_Locked.unity";
        private const string Palette="Assets/_Project/Art/Phase01VisualLock/Materials";
        private const string GroundSource="Mission01 / Phase01 mesh ground";
        private const string StudyRoot="Landscape Study / Baked landscape";
        private const string VolumeName="Landscape Study / Daylight Clear";
        private static readonly string[] Names={"A_RollingMeadow","B_Foothills","C_AuthoredLandscape"};
        private static Rect Area=>LandscapeTopology.Footprint;

        [MenuItem("Air Combat/Authoring/M01 Landscape Study/Bake all variants")]
        public static void BakeAll()=>Bake("ABC");

        [MenuItem("Air Combat/Authoring/M01 Landscape Study/Bake A - Rolling Meadow")]
        public static void BakeA()=>Bake("A");
        [MenuItem("Air Combat/Authoring/M01 Landscape Study/Bake B - Foothills")]
        public static void BakeB()=>Bake("B");
        [MenuItem("Air Combat/Authoring/M01 Landscape Study/Bake C - Authored Landscape")]
        public static void BakeC()=>Bake("C");

        private static void Bake(string variants)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                SceneManager.sceneCount!=1 || SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Use one saved scene with Play Mode stopped and compilation complete.");
            var previous=SceneManager.GetActiveScene().path;
            if(string.IsNullOrEmpty(previous))
                throw new InvalidOperationException("Open a saved scene before baking.");
            var baseline=EditorSceneManager.OpenPreviewScene(Mission);
            Object map;
            try { map=MapSettings(baseline).FindProperty("map").objectReferenceValue; }
            finally { EditorSceneManager.ClosePreviewScene(baseline); }
            if(!map) throw new InvalidOperationException("M01 has no baked tactical map.");
            var reference=EditorSceneManager.OpenPreviewScene(Locked);
            try
            {
                var art=new Reference(reference);
                Folder("Scenes");
                Folder("Baked");
                foreach(var mode in variants)
                {
                    var name=Names[mode-'A'];
                    var path=Study+"Scenes/M01_Landscape_"+name+".unity";
                    bool created=!AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
                    if(created && !AssetDatabase.CopyAsset(Mission,path))
                        throw new IOException("Could not copy M01 into the study package.");
                    try
                    {
                        var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
                        var plan=JsonUtility.FromJson<LandscapePlan>(File.ReadAllText(Study+"Plans/"+name+".json"));
                        var mapSettings=MapSettings(scene);
                        mapSettings.FindProperty("map").objectReferenceValue=map;
                        mapSettings.FindProperty("autoBakeMap").boolValue=false;
                        mapSettings.ApplyModifiedPropertiesWithoutUndo();
                        BakeScene(scene,plan,art,mode,name);
                        if(!EditorSceneManager.SaveScene(scene))
                            throw new IOException("Could not save "+path);
                    }
                    catch
                    {
                        EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                        if(created) AssetDatabase.DeleteAsset(path);
                        throw;
                    }
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(reference); }
        }

        private static SerializedObject MapSettings(Scene scene)=>new SerializedObject(scene.GetRootGameObjects()
            .SelectMany(r=>r.GetComponents<MonoBehaviour>()).Single(b=>b && b.GetType().Name=="TacticalMapView"));

        private static void Folder(string leaf)
        {
            if(!AssetDatabase.IsValidFolder(Study+leaf)) AssetDatabase.CreateFolder(Study.TrimEnd('/'),leaf);
        }

        private static void BakeScene(Scene scene,LandscapePlan plan,Reference art,char mode,string name)
        {
            var roots=scene.GetRootGameObjects();
            var ground=roots.Single(r=>r.name==GroundSource);
            var oldChunks=ground.GetComponentsInChildren<MeshFilter>(true).Where(f=>
            {
                var p=f.GetComponent<MeshRenderer>().bounds.center;
                return Area.Contains(new Vector2(p.x,p.z));
            }).ToArray();
            if(oldChunks.Length!=16)
                throw new InvalidOperationException($"Expected 16 TERRAIN03 chunks in the study, found {oldChunks.Length}.");

            var source=new SurfaceIndex();
            var lattice=new Dictionary<Vector2Int,Vector3>();
            Vector2Int Key(float x,float z)=>new Vector2Int(Mathf.RoundToInt((x+2000f)/16f),
                Mathf.RoundToInt((z+2000f)/16f));
            foreach(var chunk in oldChunks)
            {
                var vertices=chunk.sharedMesh.vertices.Select(chunk.transform.TransformPoint).ToArray();
                foreach(var v in vertices) lattice[Key(v.x,v.z)]=v;
                var triangles=chunk.sharedMesh.triangles;
                for(int i=0;i<triangles.Length;i+=3)
                    source.Add(new Face(vertices[triangles[i]],vertices[triangles[i+1]],vertices[triangles[i+2]]));
            }

            var protectedGround=new Protection(roots);
            float Height(Vector2 p)
            {
                var desired=plan.Height(p,mode)*protectedGround.Weight(p);
                var edge=Mathf.Min(p.x-Area.xMin,Area.xMax-p.x,p.y-Area.yMin,Area.yMax-p.y);
                return edge>=170 ? desired :
                    Mathf.Lerp(source.Sample(p).height,desired,Mathf.SmoothStep(0f,1f,edge/170f));
            }
            var faces=new LandscapeTopology(plan,Height,(x,z)=>lattice[Key(x,z)]).Build(mode);
            var surface=new SurfaceIndex();
            foreach(var f in faces) surface.Add(f);
            // Check the whole reconstructed footprint in the editor, including across chunk ownership boundaries.
            for(float z=Area.yMin+9;z<Area.yMax-8;z+=11.7f)
                for(float x=Area.xMin+9;x<Area.xMax-8;x+=13.1f)
                    surface.Sample(new Vector2(x,z));

            var terrain=SurfaceTiles.Split(faces,f=>TerrainMaterial(f,plan,mode));
            var vegetation=art.Plants.Place(plan,surface,protectedGround.Excluded);
            var previous=roots.SingleOrDefault(r=>r.name==StudyRoot);
            if(previous) Object.DestroyImmediate(previous);
            var root=new GameObject(StudyRoot);
            var terrainGroup=NewChild(root.transform,"Landform tiles");
            var treeGroup=NewChild(root.transform,"Woodland and nature tiles");
            var meshPath=Study+"Baked/"+name+".asset";
            var oldMeshes=AssetDatabase.LoadAllAssetsAtPath(meshPath).OfType<Mesh>().ToDictionary(m=>m.name);
            var stats=WriteTiles(terrain,"Land",terrainGroup,mode!='A');
            var flora=WriteTiles(vegetation.chunks,"Nature",treeGroup,true);
            foreach(var chunk in oldChunks) chunk.GetComponent<MeshRenderer>().enabled=false;
            art.Apply(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"{name} | terrain {terrain.Count} tiles / {stats.vertices} vertices / {stats.triangles} triangles; "+
                $"nature {vegetation.chunks.Count} tiles / {flora.vertices} vertices / {flora.triangles} triangles; "+
                $"{vegetation.trees} trees and {vegetation.smallProps} small props; elevation {stats.min:F1}..{stats.max:F1}.");

            (int vertices,int triangles,float min,float max) WriteTiles(Dictionary<Vector2Int,ChunkMesh> chunks,
                string prefix,Transform parent,bool shadows)
            {
                var min=float.PositiveInfinity; var max=float.NegativeInfinity;
                int vertices=0,triangles=0;
                foreach(var item in chunks.OrderBy(p=>p.Key.y).ThenBy(p=>p.Key.x))
                {
                    var tile=item.Key;
                    var origin=SurfaceTiles.Origin(tile);
                    var key=$"{prefix} {tile.x:00}-{tile.y:00}";
                    var (mesh,slots)=item.Value.Build(key,origin);
                    min=Mathf.Min(min,mesh.bounds.min.y);
                    max=Mathf.Max(max,mesh.bounds.max.y);
                    vertices+=mesh.vertexCount;
                    triangles+=mesh.triangles.Length/3;
                    if(oldMeshes.TryGetValue(key,out var stored))
                    {
                        stored.Clear();
                        stored.indexFormat=mesh.indexFormat;
                        stored.vertices=mesh.vertices;
                        stored.normals=mesh.normals;
                        stored.subMeshCount=mesh.subMeshCount;
                        for(int i=0;i<mesh.subMeshCount;i++)
                            stored.SetTriangles(mesh.GetTriangles(i),i,false);
                        stored.bounds=mesh.bounds;
                        EditorUtility.SetDirty(stored);
                        Object.DestroyImmediate(mesh);
                        mesh=stored;
                    }
                    else if(!AssetDatabase.LoadMainAssetAtPath(meshPath)) AssetDatabase.CreateAsset(mesh,meshPath);
                    else AssetDatabase.AddObjectToAsset(mesh,meshPath);
                    var chunk=NewChild(parent,key);
                    chunk.localPosition=origin;
                    chunk.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var renderer=chunk.gameObject.AddComponent<MeshRenderer>();
                    renderer.sharedMaterials=slots.Select(i=>art.Materials[i]).ToArray();
                    renderer.shadowCastingMode=shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                }
                AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(meshPath));
                AssetDatabase.ImportAsset(meshPath);
                return (vertices,triangles,min,max);
            }
        }

        private static int TerrainMaterial(Face f,LandscapePlan plan,char mode)
        {
            var m=f.Center;
            var p=new Vector2(m.x,m.z);
            var slope=1f-Vector3.Cross(f.B-f.A,f.C-f.A).normalized.y;
            if(mode=='C')
            {
                var shelf=plan.strokes[0].Nearest(p);
                if(shelf.side<0 && shelf.distance>14 && shelf.distance<42 && shelf.height>22 && m.y>24 && slope>.09f)
                    return slope>.22f ? 42 : 29;
            }
            if(mode=='B' && m.y>34 && slope>.12f) return 11;
            float forest=0;
            foreach(var grove in plan.groves) forest=Mathf.Max(forest,grove.Weight(p));
            if(forest>.62f) return 13;
            if(forest>.32f) return 12;
            var variation=Mathf.PerlinNoise((m.x+971f)*.0063f,(m.z+2784f)*.0063f);
            if(variation>.66f && slope<.055f && m.y>2) return 15;
            if(variation<.38f && m.y<12) return 8;
            return 6;
        }

        private static Transform NewChild(Transform parent,string name)
        {
            var go=new GameObject(name).transform;
            go.SetParent(parent,false);
            return go;
        }

        private sealed class Protection
        {
            private readonly Transform airfield;
            private readonly Rect field;
            private readonly List<Rect> localPads=new List<Rect>();
            private readonly List<Rect> propExclusions=new List<Rect>();

            internal Protection(GameObject[] roots)
            {
                airfield=roots.Single(g=>g.name=="Mission01 / Airfield").transform.GetChild(0);
                var bounds=new Bounds();
                var first=true;
                foreach(var r in airfield.GetComponentsInChildren<MeshRenderer>().Where(x=>x.enabled))
                {
                    var filter=r.GetComponent<MeshFilter>();
                    if(!filter || !filter.sharedMesh) continue;
                    var vertices=filter.sharedMesh.isReadable ? filter.sharedMesh.vertices : new [] {
                        filter.sharedMesh.bounds.min,filter.sharedMesh.bounds.max};
                    foreach(var vertex in vertices)
                    {
                        var p=airfield.InverseTransformPoint(r.transform.TransformPoint(vertex));
                        if(first) { bounds=new Bounds(p,Vector3.zero); first=false; }
                        else bounds.Encapsulate(p);
                    }
                }
                field=GroundRect(bounds,9f);
                foreach(var root in roots.Where(r=>r.name.Contains("Objectives") || r.name.Contains("ENV04") ||
                    r.name.Contains("CL06") || r.name.Contains("massif extension")))
                    foreach(var r in root.GetComponentsInChildren<MeshRenderer>().Where(x=>x.enabled))
                    {
                        var b=r.bounds;
                        var rect=GroundRect(b,5f);
                        if(!Area.Overlaps(rect)) continue;
                        propExclusions.Add(rect);
                        if(b.size.y<10f && b.min.y<1.6f && b.size.x<55f && b.size.z<55f)
                            localPads.Add(rect);
                    }
            }

            private static Rect GroundRect(Bounds b,float margin)=>
                Rect.MinMaxRect(b.min.x-margin,b.min.z-margin,b.max.x+margin,b.max.z+margin);

            private Vector2 AirfieldPoint(Vector2 p)
            {
                var q=airfield.InverseTransformPoint(new Vector3(p.x,0,p.y));
                return new Vector2(q.x,q.z);
            }

            internal bool Excluded(Vector2 p)=>Distance(field,AirfieldPoint(p))<13 ||
                propExclusions.Any(r=>r.Contains(p));

            internal float Weight(Vector2 p)
            {
                var weight=Mathf.SmoothStep(0,1,Distance(field,AirfieldPoint(p))/90f);
                foreach(var rect in localPads)
                    weight=Mathf.Min(weight,Mathf.SmoothStep(0,1,Distance(rect,p)/32f));
                return weight;
            }

            private static float Distance(Rect r,Vector2 p)
            {
                float x=Mathf.Max(0,r.xMin-p.x,p.x-r.xMax);
                float z=Mathf.Max(0,r.yMin-p.y,p.y-r.yMax);
                return Mathf.Sqrt(x*x+z*z);
            }
        }

        private sealed class Reference
        {
            internal readonly Dictionary<int,Material> Materials;
            internal readonly LandscapeVegetation Plants;
            private readonly Light sun;
            private readonly Camera camera;
            private readonly Volume volume;

            internal Reference(Scene scene)
            {
                var roots=scene.GetRootGameObjects();
                sun=roots.Single(g=>g.name=="Daylight").GetComponent<Light>();
                camera=roots.Single(g=>g.CompareTag("MainCamera")).GetComponent<Camera>();
                volume=roots.Select(r=>r.GetComponent<Volume>()).Single(v=>v);
                var landscape=roots.Single(g=>g.name=="01  Terrain and woodland").transform;
                Plants=new LandscapeVegetation(landscape.Find("North ridge woodland").GetComponent<MeshFilter>().sharedMesh,
                    landscape.Find("Meadow shrubs and exposed stone").GetComponent<MeshFilter>().sharedMesh);
                Materials=AssetDatabase.FindAssets("t:Material",new[]{Palette}).Select(AssetDatabase.GUIDToAssetPath)
                    .ToDictionary(p=>int.Parse(Path.GetFileName(p).Substring(0,3)),AssetDatabase.LoadAssetAtPath<Material>);
            }

            internal void Apply(Scene scene)
            {
                var roots=scene.GetRootGameObjects();
                var sunRoot=roots.Single(r=>r.GetComponents<Behaviour>().Any(b=>b.GetType().Name=="CombatLightingRig"));
                var previousRig=sunRoot.GetComponents<Behaviour>().Single(b=>b.GetType().Name=="CombatLightingRig");
                previousRig.enabled=false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(previousRig);
                var light=sunRoot.GetComponent<Light>();
                EditorUtility.CopySerialized(sun,light);
                sunRoot.transform.rotation=sun.transform.rotation;
                var sourceData=sun.GetComponent<UniversalAdditionalLightData>();
                if(sourceData && sunRoot.TryGetComponent<UniversalAdditionalLightData>(out var lightData))
                    EditorUtility.CopySerialized(sourceData,lightData);
                // Scene-local values recorded by VISUAL_LOCK01 and serialized in Locked.
                RenderSettings.sun=light;
                RenderSettings.ambientMode=AmbientMode.Trilight;
                RenderSettings.ambientSkyColor=new Color(.58f,.65f,.73f);
                RenderSettings.ambientEquatorColor=new Color(.35f,.4f,.45f);
                RenderSettings.ambientGroundColor=new Color(.25f,.27f,.29f);
                RenderSettings.ambientIntensity=1f;
                RenderSettings.skybox=null;
                RenderSettings.fog=false;
                var go=roots.SingleOrDefault(g=>g.name==VolumeName) ?? new GameObject(VolumeName);
                go.layer=volume.gameObject.layer;
                var grade=go.GetComponent<Volume>() ?? go.AddComponent<Volume>();
                grade.isGlobal=volume.isGlobal;
                grade.priority=volume.priority;
                grade.weight=volume.weight;
                grade.sharedProfile=volume.sharedProfile;
                var target=roots.Select(r=>r.GetComponent<Camera>()).Single(c=>c);
                var data=target.GetUniversalAdditionalCameraData();
                var lockedData=camera.GetUniversalAdditionalCameraData();
                data.volumeLayerMask=lockedData.volumeLayerMask;
                data.renderPostProcessing=lockedData.renderPostProcessing;

                foreach(var root in roots.Where(r=>r.name.Contains("CL06") || r.name.Contains("massif extension")))
                    foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>())
                    {
                        var b=renderer.bounds;
                        if(!Area.Contains(new Vector2(b.center.x,b.center.z))) continue;
                        renderer.sharedMaterials=renderer.sharedMaterials.Select((m,i)=>
                            i==0 ? Materials[29] : i==1 ? Materials[42] : Materials[28]).ToArray();
                        PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    }
                PrefabUtility.RecordPrefabInstancePropertyModifications(light);
                PrefabUtility.RecordPrefabInstancePropertyModifications(sunRoot.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(data);
            }
        }
    }
}
