using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    public static class M01MassifEast02CTrialAuthoring
    {
        const string Base = "Assets/_Project/";
        const string Scenes = Base + "Scenes/Sandboxes/";
        const string Source = Scenes + "M01MassifEast02CSandbox.unity";
        const string SourceMesh = Base + "Art/Environment/M01MassifEast02C/MASSIF_EAST02C_Exterior.asset";
        const string SourceExport = "Resources/Blender/MASSIF_EAST02C/Layout_mesh.json";
        const string Art = Base + "Art/Environment/M01MassifEast02CTrials";
        const string Menu = "Air Combat/Authoring/Missions/M01 MASSIF_EAST02C Trials/";
        const float Altitude = 78f;
        static readonly Vector2 Spawn = new(1260f,100f);

        [Serializable] sealed class Face { public int a,b,c,slot,label; }
        [Serializable] sealed class Export
        {
            public int version;
            public Vector3[] vertices;
            public Face[] faces;
            public Vector2[] cornerUV;
            public int[] rim;
        }

        static string ScenePath(char trial) => Scenes + "M01MassifEast02CTrial" + trial + "Sandbox.unity";
        static string MeshPath(char trial) => Art + "/MASSIF_EAST02C_" + trial + "_Exterior.asset";
        static string ExportPath(char trial) => "Resources/Blender/MASSIF_EAST02C_TRIALS/" + trial + "_mesh.json";
        static string MapPath(Scene scene) => Base + "Generated/MissionMaps/" + scene.name + "_" +
                                             AssetDatabase.AssetPathToGUID(scene.path).Substring(0,8) + ".asset";

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("MASSIF_EAST02C trials: " + message);
        }

        static Scene Clean()
        {
            var scene = SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                 !EditorApplication.isUpdating && SceneManager.sceneCount == 1 && scene.isLoaded &&
                 !scene.isDirty && !string.IsNullOrEmpty(scene.path), "open one clean saved scene in idle Edit Mode");
            return scene;
        }

        static T Active<T>(Scene scene) where T : Behaviour =>
            scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>())
                .Single(x => x.enabled && x.gameObject.activeInHierarchy);

        static MeshFilter Filter(Scene scene)
        {
            var obstacle = Active<RadarTerrainObstacle>(scene);
            var filter = obstacle.GetComponent<MeshFilter>();
            Need(filter && filter.sharedMesh && filter.transform.localToWorldMatrix.Equals(Matrix4x4.identity) &&
                 !obstacle.GetComponentsInChildren<MeshCollider>().Any(c => c.enabled),
                 "expected one authoritative renderer mesh and no separate collider");
            return filter;
        }

        static Export Read(string path)
        {
            var d = JsonUtility.FromJson<Export>(File.ReadAllText(path));
            Need(d != null && d.version == 1 && d.vertices?.Length > 0 && d.faces?.Length > 0 &&
                 d.cornerUV?.Length == d.faces.Length*3 && d.rim?.Length > 0 &&
                 d.vertices.Length % 2 == 0, "invalid " + path);
            return d;
        }

        static Vector3[] Flat(Export d)
        {
            var vertices = new Vector3[d.faces.Length*3];
            for (int i=0; i<d.faces.Length; i++)
            {
                var f = d.faces[i];
                Need(f.slot == 0 && (f.label == 0 || f.label == 1), "unexpected atlas material");
                vertices[3*i]=d.vertices[f.a];
                vertices[3*i+1]=d.vertices[f.b];
                vertices[3*i+2]=d.vertices[f.c];
                for (int j=0; j<3; j++)
                {
                    Vector2 uv = d.cornerUV[3*i+j];
                    Need(uv.x > .5f*f.label && uv.x < .5f*(f.label+1) && uv.y > .5f && uv.y < 1f,
                         "atlas tile mismatch");
                }
            }
            return vertices;
        }

        static IEnumerable<(Vector3 a,Vector3 b,Vector3 c,Vector2 u,Vector2 v,Vector2 w)>
            FlightFaces(Vector3[] vertices, Vector2[] uv)
        {
            for (int i=0; i<vertices.Length; i+=3)
            {
                Vector3 a=vertices[i], b=vertices[i+1], c=vertices[i+2];
                if (Mathf.Min(a.y,b.y,c.y) <= Altitude+.001f && Mathf.Max(a.y,b.y,c.y) >= Altitude)
                    yield return (a,b,c,uv[i],uv[i+1],uv[i+2]);
            }
        }

        static void CheckBuried(Vector3 a, Vector3 b, BakedGroundSurface ground)
        {
            int steps = Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/5));
            for (int j=0; j<=steps; j++)
            {
                var p = Vector3.Lerp(a,b,j/(float)steps);
                Need(ground.TrySample(p,out float y,out _,out _) && y-p.y>2, "exposed buried rim " + p);
            }
        }

        static Mesh Build(char trial, Export source, Vector3[] original, BakedGroundSurface ground)
        {
            var d = Read(ExportPath(trial));
            var vertices = Flat(d);
            Need(FlightFaces(original,source.cornerUV).SequenceEqual(FlightFaces(vertices,d.cornerUV)),
                 "Y78 or Y78.001 crossing coordinates or UV changed");
            Need(source.rim.SequenceEqual(d.rim), "rim topology changed");
            int half = d.vertices.Length/2, sourceHalf=source.vertices.Length/2;
            for (int i=0; i<d.rim.Length; i++)
            {
                int a=d.rim[i], b=d.rim[(i+1)%d.rim.Length];
                Need(d.vertices[a].Equals(source.vertices[a]) &&
                     d.vertices[half+a].Equals(source.vertices[sourceHalf+a]), "rim coordinates changed");
                CheckBuried(d.vertices[half+a],d.vertices[half+b],ground);
                if (d.vertices[a].y <= -54.9f && d.vertices[b].y <= -54.9f)
                    CheckBuried(d.vertices[a],d.vertices[b],ground);
            }
            var mesh = new Mesh { name = "MASSIF_EAST02C_" + trial + "_Exterior" };
            try
            {
                mesh.vertices=vertices;
                mesh.uv=d.cornerUV;
                mesh.SetTriangles(Enumerable.Range(0,vertices.Length).ToArray(),0);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                Need(vertices.Max(p=>p.y) == original.Max(p=>p.y), "high crest changed");
                return mesh;
            }
            catch { Object.DestroyImmediate(mesh); throw; }
        }

        static (Vector2[] edges,Vector2[] fill) Section(Scene scene)
        {
            Need(TerrainSectionUnion.TryBakeForAuthoring(scene,Altitude,out var edges,out var fill,out int count)
                 && count == 1 && edges.Length > 0 && fill.Length > 0, "invalid live single-solid section");
            return (edges,fill);
        }

        static void CheckSavedMap(Scene scene, Vector2[] edges, Vector2[] fill)
        {
            var view = Active<TacticalMapView>(scene);
            var map = view.GeographyData;
            Need(map && map.SourceSceneGuid == AssetDatabase.AssetPathToGUID(scene.path) &&
                 AssetDatabase.GetAssetPath(map) == MapPath(scene) && map.HasBakedTerrainSection &&
                 map.SectionAltitude == Altitude && map.ObstacleCount==1, "map is missing or shared");
            var data = new SerializedObject(map);
            CheckPoints(data.FindProperty("terrainEdges"),edges);
            CheckPoints(data.FindProperty("terrainFill"),fill);
            var launch = Active<Mission01LaunchSequence>(scene);
            Need(Active<M01Massif02Review>(scene).Matches(Spawn,0), "reference restart position changed");
            var player = new SerializedObject(view).FindProperty("player").objectReferenceValue as Transform;
            Need(player && player.gameObject.activeInHierarchy, "missing active player");
            var options = new SerializedObject(player.GetComponent<MissionCheats>());
            Need(options.FindProperty("skipTakeoff").boolValue &&
                 options.FindProperty("infiniteAfterburner").boolValue && !options.FindProperty("noClip").boolValue,
                 "review flight settings changed");
            Mission01MountainLayoutCorrect02Authoring.VerifyRetainedRoute(scene, launch.OperationBounds, fill, view);
        }

        static void CheckPoints(SerializedProperty p, Vector2[] values)
        {
            Need(p != null && p.arraySize == values.Length, "saved section size mismatch");
            for (int i=0; i<values.Length; i++)
                Need(p.GetArrayElementAtIndex(i).vector2Value.Equals(values[i]), "saved section differs at " + i);
        }

        static void Install(char trial)
        {
            var initial = Clean();
            Need(initial.path==Source, "open the accepted EAST02C sandbox first");
            string study=ScenePath(trial), target=MeshPath(trial);
            Need(!File.Exists(study) && !File.Exists(study+".meta") &&
                 !File.Exists(target) && !File.Exists(target+".meta"), "trial already exists or partial assets present");
            var pinned = new[]{Source,SourceMesh,MapPath(initial),SourceExport}.SelectMany(
                p=>File.Exists(p+".meta")?new[]{p,p+".meta"}:new[]{p}).ToArray();
            var bytes = pinned.Select(File.ReadAllBytes).ToArray();
            var originalFilter = Filter(initial);
            Need(AssetDatabase.GetAssetPath(originalFilter.sharedMesh)==SourceMesh, "unexpected accepted mesh binding");
            var source = Read(SourceExport);
            var original = Flat(source);
            Need(originalFilter.sharedMesh.vertices.SequenceEqual(original) &&
                 originalFilter.sharedMesh.uv.SequenceEqual(source.cornerUV) &&
                 originalFilter.sharedMesh.GetTriangles(0).SequenceEqual(Enumerable.Range(0,original.Length)),
                 "accepted JSON and native mesh differ");
            var (originalEdges,originalFill) = Section(initial);
            CheckSavedMap(initial,originalEdges,originalFill);
            Mesh mesh=null;
            string mapPath=null;
            bool sceneCreated=false, artCreated=false, mapOwned=false;
            try
            {
                Need(AssetDatabase.CopyAsset(Source,study), "could not copy accepted scene");
                sceneCreated=true;
                var scene=EditorSceneManager.OpenScene(study,OpenSceneMode.Single);
                mapPath=MapPath(scene);
                Need(!File.Exists(mapPath) && !File.Exists(mapPath+".meta"), "trial map path occupied");
                mapOwned=true;
                var ground=Active<MissionGroundSurface>(scene).Data;
                Need(ground && ground.IsValid, "invalid F ground");
                mesh=Build(trial,source,original,ground);
                var filter=Filter(scene);
                filter.sharedMesh=mesh;
                new Wall02MeshSculpt(filter,filter.transform).Validate("MASSIF_EAST02C "+trial);
                var (edges,fill)=Section(scene);
                Need(edges.SequenceEqual(originalEdges) && fill.SequenceEqual(originalFill),
                     "live section differs from accepted EAST02C");

                if (!AssetDatabase.IsValidFolder(Art))
                {
                    artCreated = !string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base+"Art/Environment","M01MassifEast02CTrials"));
                    Need(artCreated, "could not create trial art folder");
                }
                AssetDatabase.CreateAsset(mesh,target);
                AssetDatabase.SaveAssetIfDirty(mesh);
                Active<M01ChunkLayoutCorrect02Review>(scene).SetLayoutLabel("M01 / MASSIF_EAST02C Trial "+trial);
                EditorSceneManager.MarkSceneDirty(scene);
                var view=Active<TacticalMapView>(scene);
                MissionAutoMap.Refresh(view,true);
                Need(EditorSceneManager.SaveScene(scene), "could not save isolated trial scene");
                MissionAutoMap.Refresh(view,true);
                Need(!scene.isDirty, "trial scene dirty after map bake");
                scene=EditorSceneManager.OpenScene(study,OpenSceneMode.Single);
                VerifyTrial(trial);
                Need(pinned.Where((p,i)=>!File.ReadAllBytes(p).SequenceEqual(bytes[i])).Count()==0,
                     "approved files changed");
                Debug.Log($"EAST02C Trial {trial} saved, exact Y78 union, {mesh.vertexCount/3} faces; {scene.path}");
            }
            catch
            {
                if (SceneManager.GetActiveScene().path!=Source)
                    EditorSceneManager.OpenScene(Source,OpenSceneMode.Single);
                if (sceneCreated && File.Exists(study)) AssetDatabase.DeleteAsset(study);
                if (mapOwned && mapPath!=null && File.Exists(mapPath)) AssetDatabase.DeleteAsset(mapPath);
                if (AssetDatabase.GetAssetPath(mesh)==target) AssetDatabase.DeleteAsset(target);
                if (artCreated) AssetDatabase.DeleteAsset(Art);
                if (mesh && !AssetDatabase.Contains(mesh)) Object.DestroyImmediate(mesh);
                throw;
            }
        }

        static void Open(char trial)
        {
            Clean();
            Need(File.Exists(ScenePath(trial)), "trial is not installed");
            EditorSceneManager.OpenScene(ScenePath(trial),OpenSceneMode.Single);
        }

        static void VerifyTrial(char trial)
        {
            var scene=Clean();
            Need(scene.path==ScenePath(trial), "wrong trial scene");
            var filter=Filter(scene);
            Need(AssetDatabase.GetAssetPath(filter.sharedMesh)==MeshPath(trial), "wrong isolated mesh");
            var saved=Read(ExportPath(trial));
            Need(filter.sharedMesh.vertices.SequenceEqual(Flat(saved)) &&
                 filter.sharedMesh.uv.SequenceEqual(saved.cornerUV), "native mesh differs from trial export");
            new Wall02MeshSculpt(filter,filter.transform).Validate("MASSIF_EAST02C "+trial);
            var (edges,fill)=Section(scene);
            CheckSavedMap(scene,edges,fill);
        }

        [MenuItem(Menu+"Install all from accepted EAST02C")]
        public static void InstallAll()
        {
            Need(Clean().path==Source, "open the accepted EAST02C sandbox first");
            foreach (char trial in "ABC")
            {
                if (File.Exists(ScenePath(trial)))
                {
                    Open(trial);
                    VerifyTrial(trial);
                }
                else Install(trial);
                EditorSceneManager.OpenScene(Source,OpenSceneMode.Single);
            }
        }

        [MenuItem(Menu+"Open A")] public static void OpenA() => Open('A');
        [MenuItem(Menu+"Open B")] public static void OpenB() => Open('B');
        [MenuItem(Menu+"Open C")] public static void OpenC() => Open('C');

        [MenuItem(Menu+"Verify current trial")]
        public static void VerifySaved()
        {
            var scene=Clean();
            VerifyTrial("ABC".Single(t=>ScenePath(t)==scene.path));
        }
    }
}
