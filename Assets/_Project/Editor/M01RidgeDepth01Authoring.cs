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
    // Preserve the front corridor silhouette and add rear mountain mass toward the blocked interior.
    public static class M01RidgeDepth01Authoring
    {
        const string Base = "Assets/_Project/";
        const string ScenePath = Base + "Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string AssetFolder = Base + "Art/Environment/M01RidgeDepth01";
        const string ExportFolder = "Resources/Blender/M01_RIDGE_DEPTH01";
        const string DocPath = "Docs/M01_RIDGE_SCULPT01.md";
        const string Menu = "Air Combat/Authoring/Missions/M01 RIDGE_DEPTH01/";
        const float FlightY = 78f;
        const float Cx = 328.32049f, Cz = 236.79362f, Tx = .28759032f, Tz = .95775352f;
        static readonly string[] Names = { "SourceSnapshot", "G_InnerShoulder", "H_DeepMass", "I_BackMassif" };

        [Serializable] sealed class Face { public int a, b, c, slot, parent, label; }
        [Serializable] sealed class Data { public int version; public Vector3[] vertices; public Face[] faces; public Vector2[] cornerUV; public int[] rim; }
        sealed class Context
        {
            public Scene scene;
            public MeshFilter target;
            public MeshCollider[] colliders;
            public TacticalMapView view;
            public string mapPath;
            public string guid;
            public string boundMeshPath;
            public string boundJsonPath;
        }

        static readonly Dictionary<string, string> KnownJson = new Dictionary<string, string>
        {
            { Base + "Art/Environment/M01RidgeLayoutCorrect02/Layout_08.asset", "Resources/Blender/M01_RIDGE_LAYOUT_CORRECT02/Layout_08_mesh.json" },
            { Base + "Art/Environment/M01RidgeSculpt01/Layout_08_A_Ribs.asset", "Resources/Blender/M01_RIDGE_SCULPT01/Layout_08_A_Ribs_mesh.json" },
            { Base + "Art/Environment/M01RidgeSculpt01/Layout_08_B_Peaks.asset", "Resources/Blender/M01_RIDGE_SCULPT01/Layout_08_B_Peaks_mesh.json" },
            { Base + "Art/Environment/M01RidgeSculpt01/Layout_08_C_UpperShoulders.asset", "Resources/Blender/M01_RIDGE_SCULPT01/Layout_08_C_UpperShoulders_mesh.json" },
            { Base + "Art/Environment/M01RidgeSculpt02/Layout_08_D_Buttresses.asset", "Resources/Blender/M01_RIDGE_SCULPT02/Layout_08_D_Buttresses_mesh.json" },
            { Base + "Art/Environment/M01RidgeSculpt02/Layout_08_E_DeepRibs.asset", "Resources/Blender/M01_RIDGE_SCULPT02/Layout_08_E_DeepRibs_mesh.json" },
            { Base + "Art/Environment/M01RidgeSculpt02/Layout_08_F_OffsetSpines.asset", "Resources/Blender/M01_RIDGE_SCULPT02/Layout_08_F_OffsetSpines_mesh.json" },
            { AssetFolder + "/Layout_08_" + "SourceSnapshot" + ".asset", ExportFolder + "/Layout_08_" + "SourceSnapshot" + "_mesh.json" },
            { AssetFolder + "/Layout_08_" + "G_InnerShoulder" + ".asset", ExportFolder + "/Layout_08_" + "G_InnerShoulder" + "_mesh.json" },
            { AssetFolder + "/Layout_08_" + "H_DeepMass" + ".asset", ExportFolder + "/Layout_08_" + "H_DeepMass" + "_mesh.json" },
            { AssetFolder + "/Layout_08_" + "I_BackMassif" + ".asset", ExportFolder + "/Layout_08_" + "I_BackMassif" + "_mesh.json" },
        };

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("RIDGE_DEPTH01: " + message);
        }
        static T[] Active<T>(Scene scene) where T : Behaviour => scene.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<T>(false)).Where(x => x && x.enabled && x.gameObject.activeInHierarchy).ToArray();
        static string MeshPath(int mode) => AssetFolder + "/Layout_08_" + Names[mode] + ".asset";
        static string JsonPath(int mode) => ExportFolder + "/Layout_08_" + Names[mode] + "_mesh.json";
        static float U(Vector3 p) => (p.x - Cx) * Tx + (p.z - Cz) * Tz;
        static float W(Vector3 p) => (p.x - Cx) * Tz - (p.z - Cz) * Tx;
        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        static float Pulse(float u, float c, float l, float r) { float t = (u - c) / (u < c ? l : r); return Mathf.Exp(-t * t); }

        static Context Open()
        {
            Need(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling && !EditorApplication.isUpdating, "exit Play Mode; finish imports/compilation");
            var s = SceneManager.GetActiveScene();
            Need(SceneManager.sceneCount == 1 && s.IsValid() && s.isLoaded && s.path == ScenePath && !s.isDirty, "open one clean saved M01MountainAuthoringSandbox");
            var root = s.GetRootGameObjects().SingleOrDefault(r => r.name == "M01 / RIDGE_LAYOUT_CORRECT02");
            Need(root && root.activeInHierarchy, "missing corrected ridge root");
            var target = root.transform.Find("Layout_08");
            Need(target && target.gameObject.activeInHierarchy && target.localToWorldMatrix.Equals(Matrix4x4.identity), "unexpected Layout_08 transform");
            var mf = target.GetComponent<MeshFilter>();
            Need(mf && mf.sharedMesh && mf.sharedMesh.isReadable, "missing readable target mesh");
            string boundPath = AssetDatabase.GetAssetPath(mf.sharedMesh);
            Need(KnownJson.TryGetValue(boundPath, out var jsonPath) && File.Exists(jsonPath), "target has unexpected mesh binding: " + boundPath);
            var obstacles = Active<RadarTerrainObstacle>(s);
            Need(obstacles.Length == 15 && obstacles.Any(o => o.transform == target), "expected 15 active ridge obstacles");
            var colliders = target.GetComponentsInChildren<MeshCollider>(true);
            Need(colliders.All(c => c.transform == target && c.sharedMesh == mf.sharedMesh), "unexpected collider proxy");
            var view = Active<TacticalMapView>(s).Single();
            var map = view.GeographyData;
            var guid = AssetDatabase.AssetPathToGUID(s.path);
            var path = AssetDatabase.GetAssetPath(map);
            Need(map && !string.IsNullOrEmpty(guid) && map.SourceSceneGuid == guid && map.ObstacleCount == 15 && map.HasBakedTerrainSection && path == Base + "Generated/MissionMaps/" + s.name + "_" + guid.Substring(0, 8) + ".asset" && File.Exists(path), "missing isolated workbench map");
            return new Context { scene = s, target = mf, colliders = colliders, view = view, mapPath = path, guid = guid, boundMeshPath = boundPath, boundJsonPath = jsonPath };
        }

        static Data Read(Mesh mesh, string path)
        {
            Need(mesh && mesh.isReadable && File.Exists(path), "missing native mesh or export: " + path);
            var d = JsonUtility.FromJson<Data>(File.ReadAllText(path));
            Need(d != null && d.version == 1 && d.vertices != null && d.faces != null && d.rim != null && d.cornerUV != null && d.cornerUV.Length == d.faces.Length * 3 && mesh.vertexCount == d.cornerUV.Length && mesh.uv.SequenceEqual(d.cornerUV), "native/export mismatch: " + path);
            Need(d.rim.All(i => i >= 0 && i < d.vertices.Length), "bad rim indices");
            var v = mesh.vertices;
            var slots = Enumerable.Range(0, mesh.subMeshCount).Select(_ => new List<int>()).ToArray();
            for (int f = 0; f < d.faces.Length; f++)
            {
                var q = d.faces[f]; int[] ids = { q.a, q.b, q.c };
                Need(q.slot >= 0 && q.slot < slots.Length && ids.All(i => i >= 0 && i < d.vertices.Length), "bad face indices");
                for (int j = 0; j < 3; j++) { int k = f * 3 + j; Need(v[k].Equals(d.vertices[ids[j]]), "native vertex/export mismatch at " + k); slots[q.slot].Add(k); }
            }
            for (int k = 0; k < slots.Length; k++) Need(mesh.GetTriangles(k).SequenceEqual(slots[k]), "native index/export mismatch");
            return d;
        }

        static bool[] Locked(Data d)
        {
            var locked = new bool[d.vertices.Length];
            foreach (int i in d.rim) locked[i] = true;
            foreach (var q in d.faces)
            {
                var a = d.vertices[q.a]; var b = d.vertices[q.b]; var c = d.vertices[q.c];
                if (Mathf.Min(a.y, b.y, c.y) <= FlightY || Mathf.Min(U(a), U(b), U(c)) <= -127f || Mathf.Max(U(a), U(b), U(c)) >= 159f)
                    locked[q.a] = locked[q.b] = locked[q.c] = true;
            }
            return locked;
        }

        static Vector3 Desired(Vector3 p, int mode)
        {
            float u = U(p), w = W(p);
            float gate = Smooth(-118f, -80f, u) * (1f - Smooth(108f, 149f, u)) * Smooth(80f, 112f, p.y);
            float inner = Smooth(-4f, 18f, w);                // positive W = blocked interior side of the massif.
            float side = 1f - Smooth(10f, 44f, Mathf.Abs(w)); // front crest protected; deformation mostly behind it.
            float flank = (1f - side) * Smooth(84f, 116f, p.y) * (1f - .35f * Smooth(152f, 176f, p.y));
            float shoulderA = Pulse(u, -54f, 34f, 25f);
            float shoulderB = Pulse(u, 18f, 30f, 31f);
            float shoulderC = Pulse(u, 86f, 26f, 34f);
            float bridge = Pulse(u, 36f, 56f, 52f);
            float recess = Pulse(u, 56f, 18f, 24f);
            float ridge = .62f * shoulderA + 1.05f * shoulderB + .88f * shoulderC;

            float dy, dw, du;
            if (mode == 3)
            {
                dy = gate * inner * ((9f * bridge) + flank * (15f * ridge - 6f * recess));
                dw = gate * inner * ((10f * bridge) + flank * (18f * ridge));
                du = gate * inner * flank * (6f * (shoulderA - .55f * shoulderB + .35f * shoulderC));
            }
            else if (mode == 2)
            {
                dy = gate * inner * ((7f * bridge) + flank * (11f * ridge - 4f * recess));
                dw = gate * inner * ((7f * bridge) + flank * (13f * ridge));
                du = gate * inner * flank * (4.5f * (shoulderA - .5f * shoulderB + .25f * shoulderC));
            }
            else
            {
                dy = gate * inner * ((5f * bridge) + flank * (8f * ridge - 3f * recess));
                dw = gate * inner * ((5f * bridge) + flank * (9f * ridge));
                du = gate * inner * flank * (3f * (shoulderA - .45f * shoulderB + .2f * shoulderC));
            }

            return new Vector3(Tz * dw + Tx * du, dy, -Tx * dw + Tz * du);
        }

        static Mesh Build(Mesh source, Data d, int mode)
        {
            var original = (Vector3[])d.vertices.Clone(); var locked = Locked(d);
            var offsets = new Vector3[original.Length]; var weights = new float[original.Length];
            var oldCross = new Vector3[d.faces.Length]; var bad = new bool[original.Length];
            for (int i = 0; i < original.Length; i++) { weights[i] = 1f; offsets[i] = locked[i] ? Vector3.zero : Desired(original[i], mode); }
            for (int f = 0; f < d.faces.Length; f++)
            {
                var q = d.faces[f]; oldCross[f] = Vector3.Cross(original[q.b] - original[q.a], original[q.c] - original[q.a]);
                Need(oldCross[f].sqrMagnitude > 1e-8f, "invalid source triangle " + f);
            }
            int pass = 0;
            for (; pass < 40; pass++)
            {
                Array.Clear(bad, 0, bad.Length);
                for (int i = 0; i < original.Length; i++) d.vertices[i] = original[i] + offsets[i] * weights[i];
                bool any = false;
                for (int f = 0; f < d.faces.Length; f++)
                {
                    var q = d.faces[f]; var old = oldCross[f];
                    var n = Vector3.Cross(d.vertices[q.b] - d.vertices[q.a], d.vertices[q.c] - d.vertices[q.a]);
                    if (Vector3.Dot(old.normalized, n.normalized) < .33f || n.magnitude < .4f * old.magnitude || (Mathf.Abs(old.y) > .1f && old.y * n.y < 0f))
                    { bad[q.a] = bad[q.b] = bad[q.c] = true; any = true; }
                }
                if (!any) break;
                for (int i = 0; i < weights.Length; i++) if (bad[i] && !locked[i]) weights[i] *= .72f;
            }
            Need(pass < 40, "local face constraints did not converge");

            int moved = 0; float maxY = float.NegativeInfinity, maxSide = 0f;
            for (int i = 0; i < original.Length; i++)
            {
                var p = d.vertices[i];
                if (locked[i]) Need(p.Equals(original[i]), "locked vertex changed");
                if ((p - original[i]).sqrMagnitude > 1e-6f)
                {
                    Need(p.y > FlightY && U(p) > -127f && U(p) < 159f, "deformation escaped upper sculpt zone");
                    moved++; maxSide = Mathf.Max(maxSide, Mathf.Abs(W(p) - W(original[i])));
                }
                maxY = Mathf.Max(maxY, p.y);
            }
            Need(moved >= 60 && moved <= 260, "unexpected sculpt support; source may have changed: " + moved);

            var flat = source.vertices; var normals = source.normals;
            Need(normals.Length == flat.Length, "expected source normals");
            float minCos = 1f, minArea = 1f;
            for (int f = 0; f < d.faces.Length; f++)
            {
                var q = d.faces[f]; int j = f * 3;
                var a = d.vertices[q.a]; var b = d.vertices[q.b]; var c = d.vertices[q.c];
                if (a.Equals(flat[j]) && b.Equals(flat[j + 1]) && c.Equals(flat[j + 2])) continue;
                var old = Vector3.Cross(flat[j + 1] - flat[j], flat[j + 2] - flat[j]);
                var n = Vector3.Cross(b - a, c - a);
                Need(old.sqrMagnitude > 1e-8f && n.sqrMagnitude > 1e-8f, "degenerate triangle " + f);
                float cos = Vector3.Dot(old.normalized, n.normalized), ratio = n.magnitude / old.magnitude;
                Need(cos >= .329f && ratio >= .399f && !(Mathf.Abs(old.y) > .1f && old.y * n.y < 0f), "excessive face distortion " + f);
                minCos = Mathf.Min(minCos, cos); minArea = Mathf.Min(minArea, ratio);
                flat[j] = a; flat[j + 1] = b; flat[j + 2] = c; normals[j] = normals[j + 1] = normals[j + 2] = n.normalized;
            }
            var m = Object.Instantiate(source); m.name = "Layout_08_" + Names[mode]; m.vertices = flat; m.normals = normals;
            if (source.tangents.Length == source.vertexCount) m.RecalculateTangents();
            m.RecalculateBounds();
            Debug.Log($"RIDGE_DEPTH01 {Names[mode]}: moved={moved}, maxY={maxY:F1}, minNormalCos={minCos:F3}, minAreaRatio={minArea:F3}, maxInterior={maxSide:F1}, constraintPasses={pass}");
            return m;
        }

        static (Vector2[] edges, Vector2[] fill) Section(Scene s)
        {
            Need(TerrainSectionUnion.TryBakeForAuthoring(s, FlightY, out var edges, out var fill, out int n) && n == 15 && edges.Length > 0 && fill.Length > 0, "Y78 union bake failed");
            return (edges, fill);
        }
        static void SameSection((Vector2[] edges, Vector2[] fill) before, Scene s)
        {
            var after = Section(s);
            Need(before.edges.SequenceEqual(after.edges) && before.fill.SequenceEqual(after.fill), "Y78 union differs from baseline; refusing save");
        }
        static void Bind(Context c, Mesh m)
        {
            c.target.sharedMesh = m;
            foreach (var mc in c.colliders) mc.sharedMesh = m;
        }
        static void CheckMap(Context c)
        {
            var m = c.view.GeographyData;
            Need(m && m.SourceSceneGuid == c.guid && m.ObstacleCount == 15 && m.HasBakedTerrainSection && AssetDatabase.GetAssetPath(m) == c.mapPath, "isolated map refresh failed");
        }

        [MenuItem(Menu + "Install three depth studies (select H)")]
        public static void Install()
        {
            var c = Open();
            if (Enumerable.Range(0, 4).All(i => AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath(i)) && File.Exists(JsonPath(i)))) { Select(2); return; }
            Need(!AssetDatabase.IsValidFolder(AssetFolder) && !File.Exists(AssetFolder + ".meta") && !Directory.Exists(ExportFolder), "partial study output exists; inspect before retry");

            var source = AssetDatabase.LoadAssetAtPath<Mesh>(c.boundMeshPath);
            var sourceData = Read(source, c.boundJsonPath);
            var baseline = Section(c.scene);
            var meshes = new Mesh[4]; var data = new Data[4]; bool created = false;
            try
            {
                meshes[0] = Object.Instantiate(source); meshes[0].name = "Layout_08_" + Names[0];
                data[0] = Read(source, c.boundJsonPath);
                for (int i = 1; i <= 3; i++)
                {
                    data[i] = Read(source, c.boundJsonPath);
                    meshes[i] = Build(source, data[i], i);
                    Bind(c, meshes[i]); new Wall02MeshSculpt(c.target, c.target.transform).Validate(Names[i]); SameSection(baseline, c.scene);
                }
                Bind(c, source);
                Need(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base + "Art/Environment", "M01RidgeDepth01")), "could not create study assets"); created = true;
                Directory.CreateDirectory(ExportFolder);
                for (int i = 0; i <= 3; i++)
                {
                    AssetDatabase.CreateAsset(meshes[i], MeshPath(i)); AssetDatabase.SaveAssetIfDirty(meshes[i]);
                    File.WriteAllText(JsonPath(i), JsonUtility.ToJson(data[i]));
                    Read(meshes[i], JsonPath(i));
                }
            }
            catch
            {
                Bind(c, source);
                if (created) { AssetDatabase.DeleteAsset(AssetFolder); if (Directory.Exists(ExportFolder)) Directory.Delete(ExportFolder, true); }
                foreach (var m in meshes) if (m && !AssetDatabase.Contains(m)) Object.DestroyImmediate(m);
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); throw;
            }
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Select(2);
        }

        [MenuItem(Menu + "Source snapshot (restore)")] public static void Original() => Select(0);
        [MenuItem(Menu + "G - Inner shoulder")] public static void G() => Select(1);
        [MenuItem(Menu + "H - Deep mass")] public static void H() => Select(2);
        [MenuItem(Menu + "I - Back massif")] public static void I() => Select(3);

        public static void Select(int mode)
        {
            Need(mode >= 0 && mode <= 3, "mode must be 0..3"); var c = Open(); var next = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath(mode));
            Read(next, JsonPath(mode));
            if (c.target.sharedMesh == next) { Debug.Log("RIDGE_DEPTH01 already active: " + Names[mode]); return; }
            var before = Section(c.scene); var sceneBytes = File.ReadAllBytes(ScenePath); var mapBytes = File.ReadAllBytes(c.mapPath);
            var backup = "Library/TridentElite/RidgeDepth01/" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
            Directory.CreateDirectory(backup); File.WriteAllBytes(Path.Combine(backup, "Original.unity"), sceneBytes); File.WriteAllBytes(Path.Combine(backup, "OriginalMap.asset"), mapBytes);
            try
            {
                Bind(c, next); new Wall02MeshSculpt(c.target, c.target.transform).Validate(Names[mode]); SameSection(before, c.scene);
                EditorSceneManager.MarkSceneDirty(c.scene);
                Need(EditorSceneManager.SaveScene(c.scene), "scene save failed");
                MissionAutoMap.Refresh(c.view, true); CheckMap(c);
                if (c.scene.isDirty) { Need(EditorSceneManager.SaveScene(c.scene), "map binding save failed"); MissionAutoMap.Refresh(c.view, true); CheckMap(c); }
                Selection.activeGameObject = c.target.gameObject;
                Debug.Log("RIDGE_DEPTH01 ACTIVE: " + Names[mode] + ". Exact Y78 union unchanged. Backup: " + backup);
            }
            catch
            {
                File.WriteAllBytes(ScenePath, sceneBytes); File.WriteAllBytes(c.mapPath, mapBytes);
                AssetDatabase.ImportAsset(c.mapPath, ImportAssetOptions.ForceUpdate);
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); throw;
            }
        }

        public static void Capture(int mode)
        {
            Select(mode);
            ArtCapture.CapturePoint(Cx - 10f * Tx, Cz - 10f * Tz, 1f, 1600, 900, 130f);
            ArtCapture.CapturePoint(Cx + 34f * Tx, Cz + 34f * Tz, 1f, 1600, 900, 130f);
            ArtCapture.CapturePoint(Cx + 92f * Tx, Cz + 92f * Tz, 1f, 1600, 900, 130f);
            ArtCapture.CaptureFit("Layout_08");
        }
    }
}
