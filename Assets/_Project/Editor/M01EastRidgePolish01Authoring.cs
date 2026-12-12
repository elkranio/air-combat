using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    public static class M01EastRidgePolish01Authoring
    {
        const string Base = "Assets/_Project/";
        const string ScenePath = Base + "Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string MapPath = Base + "Generated/MissionMaps/M01MountainAuthoringSandbox_f5b06ad1.asset";
        const string Art = Base + "Art/Environment/M01EastRidgePolish01";
        const string Bank = "Resources/Blender/";
        const string Menu = "Air Combat/Authoring/Missions/M01 EAST_RIDGE_POLISH01/";
        const string LayoutLabel = "M01 / EAST_RIDGE_POLISH01 (14 solids)";
        const float FlightY = 78f;
        static readonly string[] Names = Enumerable.Range(12, 6).Select(i => "Layout_" + i).ToArray();
        static readonly Vector2[] Joins =
        {
            new(790, 890), new(920, 580), new(1068, 151),
            new(1183, -246), new(1256, -644), new(1420, -1052)
        };

        [Serializable] sealed class Face { public int a, b, c, slot, label; }
        [Serializable] sealed class Export
        {
            public int version;
            public Vector3[] vertices;
            public Face[] faces;
            public Vector2[] cornerUV;
            public int[] rim;
        }

        sealed class Context
        {
            public Scene Scene;
            public MeshFilter[] East;
            public MeshFilter Crown;
            public TacticalMapView View;
            public BakedGroundSurface Ground;
            public Mission01LaunchSequence Mission;
            public ArcadeCameraFollow Camera;
            public M01ChunkLayoutCorrect02Review Review;
            public Transform Player;
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("EAST_RIDGE_POLISH01: " + message);
        }

        static T[] Active<T>(Scene scene) where T : Behaviour =>
            scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>())
                .Where(x => x.enabled && x.gameObject.activeInHierarchy).ToArray();

        static string OriginalMesh(string name) => Base + "Art/Environment/" +
            (name == "Layout_12" ? "M01RidgeApex01/" : "M01RidgeLayoutCorrect02/") + name + ".asset";

        static string TargetMesh(string name) => Art + "/" + name + ".asset";

        static Context Open(bool installed)
        {
            var scene = SceneManager.GetActiveScene();
            Require(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                    !EditorApplication.isUpdating && SceneManager.sceneCount == 1 && scene.path == ScenePath &&
                    scene.isLoaded && !scene.isDirty, "open the clean saved sandbox in idle Edit Mode");
            var rocks = Active<RadarTerrainObstacle>(scene);
            Require(rocks.Length == 14, "expected 14 active obstacles");
            var east = Names.Select(n => rocks.Single(r => r.name == n).GetComponent<MeshFilter>()).ToArray();
            var crown = rocks.Single(r => r.name == "M01 / RIDGE_APEX03").GetComponent<MeshFilter>();
            Require(crown && AssetDatabase.GetAssetPath(crown.sharedMesh) ==
                    Base + "Art/Environment/M01RidgeApex04D/A5_LeftRockyShoulder.asset", "A5 binding changed");
            foreach (var filter in east)
            {
                Require(filter && filter.transform.localToWorldMatrix.Equals(Matrix4x4.identity) &&
                        filter.GetComponent<MeshRenderer>().enabled &&
                        AssetDatabase.GetAssetPath(filter.sharedMesh) ==
                        (installed ? TargetMesh(filter.name) : OriginalMesh(filter.name)) &&
                        !filter.GetComponentsInChildren<MeshCollider>().Any(c => c.enabled),
                        "unexpected source, transform or collision setup for " + filter.name);
            }
            var view = Active<TacticalMapView>(scene).Single();
            var map = view.GeographyData;
            Require(map && AssetDatabase.GetAssetPath(map) == MapPath &&
                    map.SourceSceneGuid == AssetDatabase.AssetPathToGUID(ScenePath) &&
                    map.ObstacleCount == 14 && map.SectionAltitude == FlightY && map.HasBakedTerrainSection,
                    "expected isolated sandbox map");
            var mission = Active<Mission01LaunchSequence>(scene).Single();
            var ground = Active<MissionGroundSurface>(scene).Single().Data;
            var player = new SerializedObject(view).FindProperty("player").objectReferenceValue as Transform;
            var camera = Active<ArcadeCameraFollow>(scene).Single();
            var review = Active<M01ChunkLayoutCorrect02Review>(scene).Single();
            Require(ground && ground.IsValid && player && camera.GetComponent<Camera>().orthographic &&
                    new SerializedObject(mission).FindProperty("cruiseAltitude").floatValue == FlightY &&
                    mission.OperationBounds == Rect.MinMaxRect(-1100, -1400, 2200, 2550),
                    "unexpected ground, player, flight altitude, camera or operation bounds");
            return new Context
            {
                Scene = scene, East = east, Crown = crown, View = view, Ground = ground,
                Mission = mission, Camera = camera, Review = review, Player = player
            };
        }

        static Export Read(string bank, string name)
        {
            var data = JsonUtility.FromJson<Export>(File.ReadAllText(Bank + bank + "/" + name + "_mesh.json"));
            Require(data != null && data.version == 1 && data.vertices?.Length > 0 && data.faces?.Length > 0 &&
                    data.faces.Length * 3 == data.cornerUV?.Length && data.rim?.Length > 0, "bad export " + name);
            return data;
        }

        static Mesh Build(Context c, MeshFilter filter)
        {
            var name = filter.name;
            var original = filter.sharedMesh;
            var source = Read(name == "Layout_12" ? "M01_RIDGE_APEX01" : "M01_RIDGE_LAYOUT_CORRECT02", name);
            var revised = Read("M01_EAST_RIDGE_POLISH01", name);
            Require(original && original.isReadable && original.subMeshCount == 1 &&
                    original.GetTriangles(0).SequenceEqual(Enumerable.Range(0,source.faces.Length*3)) &&
                    original.uv.SequenceEqual(source.cornerUV), "original native atlas/index binding differs: " + name);
            var positions = original.vertices;
            for (int i = 0; i < source.faces.Length; i++)
            {
                var f = source.faces[i];
                Require(positions[3*i].Equals(source.vertices[f.a]) &&
                        positions[3*i+1].Equals(source.vertices[f.b]) &&
                        positions[3*i+2].Equals(source.vertices[f.c]), "source geometry differs: " + name + "/" + i);
            }
            Require(source.rim.SequenceEqual(revised.rim), "buried rim changed");
            for (int i = 0; i < revised.rim.Length; i++)
            {
                int index = revised.rim[i];
                Vector3 a = revised.vertices[index], b = revised.vertices[revised.rim[(i+1)%revised.rim.Length]];
                Require(a.Equals(source.vertices[index]), "buried rim point moved");
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a,b)/3));
                for (int j = 0; j <= steps; j++)
                {
                    var p = Vector3.Lerp(a,b,j/(float)steps);
                    Require(c.Ground.TrySample(p,out float ground,out _,out _) && ground-p.y>2,
                            "rim not buried in F ground at " + p);
                }
            }
            var flat = new Vector3[revised.faces.Length*3];
            for (int i = 0; i < revised.faces.Length; i++)
            {
                var f = revised.faces[i];
                Require(f.slot == 0 && f.label >= 0 && f.label <= 2, "unsupported atlas slot");
                Vector3 a = revised.vertices[f.a], b = revised.vertices[f.b], d = revised.vertices[f.c];
                float low = Mathf.Min(a.y,b.y,d.y), high = Mathf.Max(a.y,b.y,d.y);
                Require(!(low <= FlightY + .001f && high >= FlightY) || f.label == 1, "Y78 crosses non-rock atlas face");
                flat[3*i] = a; flat[3*i+1] = b; flat[3*i+2] = d;
            }
            var mesh = new Mesh { name = name + "_EastRidgePolish01", indexFormat = original.indexFormat };
            try
            {
                mesh.vertices = flat;
                mesh.uv = revised.cornerUV;
                mesh.SetTriangles(Enumerable.Range(0, flat.Length).ToArray(), 0);
                mesh.RecalculateNormals();
                if (original.tangents.Length == original.vertexCount) mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                var camera = c.Camera.GetComponent<Camera>();
                float down = -camera.transform.forward.y;
                float depth = (camera.transform.position.y - c.Player.position.y - mesh.bounds.max.y + FlightY -
                               camera.orthographicSize * camera.transform.up.y) / down;
                Require(down > .5f && depth > camera.nearClipPlane + 5, "crest risks gameplay clipping: " + name);
                return mesh;
            }
            catch { Object.DestroyImmediate(mesh); throw; }
        }

        static (Vector2[] edges, Vector2[] fill) Validate(Context c)
        {
            foreach (var f in c.East) new Wall02MeshSculpt(f, f.transform).Validate(f.name);
            NeedSection(c, out var edges, out var fill);
            Mission01MountainLayoutCorrect02Authoring.VerifyRetainedRoute(c.Scene,c.Mission.OperationBounds,fill,c.View);

            var chain = new[] { c.Crown }.Concat(c.East).ToArray();
            for (int i = 0; i < Joins.Length; i++)
                for (int x = -1; x <= 1; x++)
                    for (int z = -1; z <= 1; z++)
                    {
                        Vector2 p = Joins[i] + new Vector2(x*4,z*4);
                        Require(Covers(chain[i],p) && Covers(chain[i+1],p),
                                "no Y78 overlap between " + chain[i].name + " and " + chain[i+1].name + " at " + p);
                    }
            return (edges,fill);
        }

        static void NeedSection(Context c, out Vector2[] edges, out Vector2[] fill) =>
            Require(TerrainSectionUnion.TryBakeForAuthoring(c.Scene,FlightY,out edges,out fill,out int count) &&
                    count == 14 && edges.Length > 0 && fill.Length > 0 && fill.Length % 3 == 0,
                    "failed to bake 14-obstacle Y78 union");

        static bool Covers(MeshFilter filter, Vector2 p)
        {
            var vertices = filter.sharedMesh.vertices;
            var indices = filter.sharedMesh.triangles;
            for (int i = 0; i < indices.Length; i += 3)
            {
                Vector3 a = vertices[indices[i]], b = vertices[indices[i+1]], c = vertices[indices[i+2]];
                if (Mathf.Max(a.y,b.y,c.y) <= FlightY) continue;
                float dx = p.x-a.x, dz = p.y-a.z;
                float determinant = (b.x-a.x)*(c.z-a.z)-(b.z-a.z)*(c.x-a.x);
                if (determinant >= -.001f) continue;
                float s = (dx*(c.z-a.z)-dz*(c.x-a.x))/determinant;
                float t = ((b.x-a.x)*dz-(b.z-a.z)*dx)/determinant;
                if (s >= 0 && t >= 0 && s+t <= 1 &&
                    a.y+s*(b.y-a.y)+t*(c.y-a.y) > FlightY+1) return true;
            }
            return false;
        }

        // Runs the caller's ArtCapture requests against transient meshes. No scene save.
        public static void WithPreview(Action review)
        {
            var c = Open(false);
            var source = c.East.Select(f => f.sharedMesh).ToArray();
            var preview = new Mesh[source.Length];
            try
            {
                for (int i = 0; i < preview.Length; i++)
                    c.East[i].sharedMesh = preview[i] = Build(c,c.East[i]);
                review();
            }
            finally
            {
                for (int i = 0; i < source.Length; i++)
                {
                    c.East[i].sharedMesh = source[i];
                    if (preview[i]) Object.DestroyImmediate(preview[i]);
                }
            }
        }

        [MenuItem(Menu + "Install in saved sandbox")]
        public static void Install()
        {
            var c = Open(false);
            Require(!AssetDatabase.IsValidFolder(Art), "derived asset folder already exists");
            var original = c.East.Select(f => f.sharedMesh).ToArray();
            var derived = new Mesh[c.East.Length];
            byte[] scene = File.ReadAllBytes(ScenePath), map = File.ReadAllBytes(MapPath);
            string backup = "Library/TridentElite/EastRidgePolish01/" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
            Directory.CreateDirectory(backup);
            File.WriteAllBytes(Path.Combine(backup,"Original.unity"),scene);
            File.WriteAllBytes(Path.Combine(backup,"OriginalMap.asset"),map);
            bool folder = false;
            bool saving = false;
            try
            {
                for (int i = 0; i < derived.Length; i++)
                    c.East[i].sharedMesh = derived[i] = Build(c,c.East[i]);
                var (edges,fill) = Validate(c);
                folder = !string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base + "Art/Environment","M01EastRidgePolish01"));
                Require(folder, "could not create derived asset folder");
                for (int i = 0; i < derived.Length; i++)
                {
                    AssetDatabase.CreateAsset(derived[i], TargetMesh(c.East[i].name));
                    AssetDatabase.SaveAssetIfDirty(derived[i]);
                }
                saving = true;
                c.Review.SetLayoutLabel(LayoutLabel);
                EditorSceneManager.MarkSceneDirty(c.Scene);
                Require(EditorSceneManager.SaveScene(c.Scene), "sandbox save failed");
                MissionAutoMap.Refresh(c.View,true);
                CompareMap(c,edges,fill);
                Debug.Log($"EAST_RIDGE_POLISH01 installed, {edges.Length/2} section edges, six overlaps checked. Backup {backup}");
            }
            catch
            {
                for (int i = 0; i < original.Length; i++) c.East[i].sharedMesh = original[i];
                if (saving)
                {
                    File.WriteAllBytes(ScenePath,scene);
                    File.WriteAllBytes(MapPath,map);
                    AssetDatabase.ImportAsset(MapPath,ImportAssetOptions.ForceUpdate);
                    EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
                }
                if (folder) AssetDatabase.DeleteAsset(Art);
                foreach (var mesh in derived.Where(m => m && !AssetDatabase.Contains(m))) Object.DestroyImmediate(mesh);
                throw;
            }
        }

        [MenuItem(Menu + "Verify saved sandbox")]
        public static void VerifySaved()
        {
            var c = Open(true);
            Require(new SerializedObject(c.Review).FindProperty("layoutLabel").stringValue == LayoutLabel,
                    "unexpected sandbox review label");
            var (edges,fill) = Validate(c);
            CompareMap(c,edges,fill);
            Debug.Log($"EAST_RIDGE_POLISH01 verified saved Y78 map, {edges.Length/2} edges and {fill.Length/3} triangles.");
        }

        static void CompareMap(Context c, Vector2[] edges, Vector2[] fill)
        {
            var map = c.View.GeographyData;
            Require(!c.Scene.isDirty && AssetDatabase.GetAssetPath(map) == MapPath &&
                    map.SourceSceneGuid == AssetDatabase.AssetPathToGUID(ScenePath) &&
                    map.ObstacleCount == 14 && map.SectionAltitude == FlightY && map.HasBakedTerrainSection,
                    "map bake modified another asset or scene");
            var data = new SerializedObject(map);
            Require(Same(data.FindProperty("terrainEdges"),edges) && Same(data.FindProperty("terrainFill"),fill),
                    "saved map section differs from live mesh section");
        }

        static bool Same(SerializedProperty property, Vector2[] points)
        {
            if (property == null || property.arraySize != points.Length) return false;
            for (int i = 0; i < points.Length; i++)
                if (!property.GetArrayElementAtIndex(i).vector2Value.Equals(points[i])) return false;
            return true;
        }
    }
}
