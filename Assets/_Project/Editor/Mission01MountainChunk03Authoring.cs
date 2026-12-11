using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    public static class Mission01MountainChunk03Authoring
    {
        const string Base = "Assets/_Project/";
        const string Workbench = Base + "Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string Art = Base + "Art/Environment/M01MountainChunk03";
        const string Files = "Resources/Blender/M01_MOUNTAIN_CHUNK03/";
        const string Chunk = "CHUNK03 / Refined alpine study";
        const string Chunk01 = "CHUNK01 / Blender alpine study";
        const string Chunk02 = "CHUNK02 / stepped alpine relief";
        const float OX = -150f, OZ = -720f;
        static readonly string[] Names = { "Grass", "Rock", "Snow" };
        static void Need(bool b, string msg) { if (!b) throw new InvalidOperationException("M01_MOUNTAIN_CHUNK03: " + msg); }
        [Serializable] public struct Tri { public Vector3 a, b, c; }
        [Serializable] public class Context { public int version = 1; public float originX = OX, originZ = OZ, pitch, yaw, orthoSize, flightY, jetWidth, jetLength, sunIntensity; public Vector3 sunForward; public Color sunColor; public Tri[] ground; }
        [Serializable] public struct Face { public int a, b, c, slot; }
        [Serializable] public class MeshData { public int version; public Vector3[] vertices; public Face[] faces; public Vector2[] uv; public int[] rim; }

        static Scene Open()
        {
            Need(!EditorApplication.isPlayingOrWillChangePlaymode, "exit Play Mode.");
            Need(!EditorApplication.isCompiling, "wait for script compilation to finish.");
            Need(!EditorApplication.isUpdating, "wait for imports/refresh to finish.");
            Need(SceneManager.sceneCount == 1, "open one scene only.");
            var s = SceneManager.GetActiveScene();
            Need(s.IsValid() && s.isLoaded, "active scene is not loaded.");
            Need(!s.isDirty, "save or discard scene changes first.");
            Need(!string.IsNullOrEmpty(s.path), "save the current scene first.");
            Need(AssetDatabase.LoadAssetAtPath<SceneAsset>(Workbench), "install the clean workbench first.");
            return s.path == Workbench ? s : EditorSceneManager.OpenScene(Workbench, OpenSceneMode.Single);
        }
        static T One<T>(Scene scene) where T : Component => scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).Single(t => t.gameObject.activeInHierarchy);
        static GameObject Root(Scene scene) => scene.GetRootGameObjects().Single(r => r.name == "M01 / Custom mountain chunks");
        static void LegacyOff(Scene scene)
        {
            foreach (var name in new[] { "Mission01 / CL06 rock layout v3", "Mission01 / Southern massif extension" })
                Need(!scene.GetRootGameObjects().Single(r => r.name == name).activeSelf, "legacy mountains must remain disabled.");
        }
        static GameObject FindChild(Transform parent, string name) => parent.Cast<Transform>().FirstOrDefault(t => t.name == name)?.gameObject;
        static void ShowOnly(Transform parent, string show)
        {
            var children = parent.Cast<Transform>().ToArray();
            Need(children.All(t => t.name == Chunk01 || t.name == Chunk02 || t.name == Chunk), "unexpected chunk hierarchy; inspect before switching.");
            Need(children.Count(t => t.name == show) == 1, "expected exactly one target: " + show);
            foreach (var child in children) child.gameObject.SetActive(child.name == show);
        }

        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK03 - Export Blender context")]
        public static void Prepare()
        {
            var s = Open(); LegacyOff(s);
            var data = One<MissionGroundSurface>(s).Data; Need(data && data.IsValid, "missing authoritative F bank.");
            var bank = new SerializedObject(data); var vp = bank.FindProperty("vertices"); var tp = bank.FindProperty("triangles");
            Need(vp != null && tp != null && tp.arraySize % 3 == 0, "missing F triangle arrays.");
            var verts = new Vector3[vp.arraySize]; for (int i = 0; i < verts.Length; i++) verts[i] = vp.GetArrayElementAtIndex(i).vector3Value;
            var list = new List<Tri>();
            for (int i = 0; i < tp.arraySize; i += 3)
            {
                var a = verts[tp.GetArrayElementAtIndex(i).intValue]; var b = verts[tp.GetArrayElementAtIndex(i + 1).intValue]; var c = verts[tp.GetArrayElementAtIndex(i + 2).intValue];
                if (Mathf.Min(a.x, b.x, c.x) > OX + 420 || Mathf.Max(a.x, b.x, c.x) < OX - 420 || Mathf.Min(a.z, b.z, c.z) > OZ + 420 || Mathf.Max(a.z, b.z, c.z) < OZ - 420) continue;
                list.Add(new Tri { a = a, b = b, c = c });
            }
            Need(list.Count > 0, "empty local F excerpt.");
            var cam = new SerializedObject(One<ArcadeCameraFollow>(s)); var launch = new SerializedObject(One<Mission01LaunchSequence>(s));
            var flight = launch.FindProperty("flight").objectReferenceValue as FlightController; Need(flight && flight.Visual, "player visual missing.");
            var renderers = flight.Visual.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray(); Need(renderers.Length > 0, "no Lynx renderer bounds.");
            var pts = new List<Vector3>();
            foreach (var r in renderers)
            {
                var b = r.localBounds;
                for (int x = -1; x <= 1; x += 2) for (int y = -1; y <= 1; y += 2) for (int z = -1; z <= 1; z += 2)
                        pts.Add(flight.transform.InverseTransformPoint(r.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3(x, y, z)))));
            }
            var sun = s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Light>(true)).Single(l => l.enabled && l.gameObject.activeInHierarchy && l.type == LightType.Directional);
            var ctx = new Context
            {
                ground = list.ToArray(), pitch = cam.FindProperty("pitch").floatValue, yaw = cam.FindProperty("yaw").floatValue, orthoSize = cam.FindProperty("orthographicSize").floatValue,
                flightY = launch.FindProperty("cruiseAltitude").floatValue, jetWidth = pts.Max(p => p.x) - pts.Min(p => p.x), jetLength = pts.Max(p => p.z) - pts.Min(p => p.z),
                sunForward = sun.transform.forward, sunIntensity = sun.intensity, sunColor = sun.color
            };
            Need(Mathf.Abs(ctx.flightY - 78) < .01f && ctx.jetWidth > 0 && ctx.jetLength > 0, "invalid M01 scale context.");
            Directory.CreateDirectory(Files); File.WriteAllText(Files + "context.json", JsonUtility.ToJson(ctx, true));
            Debug.Log($"CHUNK03: exported {list.Count} real F triangles, pitch {ctx.pitch}, yaw {ctx.yaw}, ortho {ctx.orthoSize}, Lynx {ctx.jetWidth:F1}x{ctx.jetLength:F1}u. No scene changes.");
        }

        static bool InFill(Vector2 p, Vector2[] fill)
        {
            float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
            for (int i = 0; i < fill.Length; i += 3)
            {
                var a = fill[i]; var b = fill[i + 1]; var c = fill[i + 2]; if (Mathf.Abs(Cross(b - a, c - a)) < .0001f) continue;
                float u = Cross(b - a, p - a), v = Cross(c - b, p - b), w = Cross(a - c, p - c);
                if ((u >= -.05f && v >= -.05f && w >= -.05f) || (u <= .05f && v <= .05f && w <= .05f)) return true;
            }
            return false;
        }

        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK03 - Import Blender mesh")]
        public static void Install()
        {
            var s = Open(); LegacyOff(s); var parent = Root(s).transform;
            var existing = FindChild(parent, Chunk);
            if (existing)
            {
                Select(Chunk); return;
            }
            Need(File.Exists(Files + "chunk03_mesh.json"), "run the Blender builder first.");
            var d = JsonUtility.FromJson<MeshData>(File.ReadAllText(Files + "chunk03_mesh.json"));
            Need(d != null && d.version == 1 && d.vertices != null && d.faces != null && d.uv != null && d.rim != null && d.vertices.Length == d.uv.Length && d.faces.Length > 1000 && d.rim.Length > 20, "invalid Blender mesh export.");
            var bank = One<MissionGroundSurface>(s).Data; foreach (int i in d.rim) Need(i >= 0 && i < d.vertices.Length, "invalid rim index.");
            for (int i = 0; i < d.rim.Length; i++)
            {
                var a = d.vertices[d.rim[i]]; var b = d.vertices[d.rim[(i + 1) % d.rim.Length]]; int steps = Mathf.Max(1, Mathf.CeilToInt(new Vector2(a.x - b.x, a.z - b.z).magnitude / 3f));
                for (int j = 0; j <= steps; j++) { var p = Vector3.Lerp(a, b, (float)j / steps); Need(bank.TrySample(p, out float h, out _, out _) && p.y < h - 2f, "rim not buried in current F ground at " + p); }
            }
            var view = One<TacticalMapView>(s); var map = view.GeographyData; string mapPath = AssetDatabase.GetAssetPath(map); string guid = AssetDatabase.AssetPathToGUID(Workbench);
            Need(map && map.SourceSceneGuid == guid && !string.IsNullOrEmpty(guid) && mapPath == Base + "Generated/MissionMaps/" + s.name + "_" + guid.Substring(0, 8) + ".asset" && File.Exists(mapPath), "not an isolated workbench map.");
            byte[] oldMap = File.ReadAllBytes(mapPath); var created = new List<string>(); bool mapTouched = false, saved = false; Mesh mesh = null;
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var sub = Enumerable.Range(0, 3).Select(_ => new List<int>()).ToArray();
                foreach (var f in d.faces)
                {
                    Need(f.slot >= 0 && f.slot < 3 && new[] { f.a, f.b, f.c }.All(i => i >= 0 && i < d.vertices.Length), "invalid face.");
                    var a = d.vertices[f.a]; var b = d.vertices[f.b]; var c = d.vertices[f.c]; var normal = Vector3.Cross(b - a, c - a); Need(normal.sqrMagnitude > 1e-8f, "collapsed Blender face."); normal.Normalize(); int j = v.Count;
                    v.AddRange(new[] { a, b, c }); n.AddRange(new[] { normal, normal, normal }); uv.AddRange(new[] { d.uv[f.a], d.uv[f.b], d.uv[f.c] }); sub[f.slot].AddRange(new[] { j, j + 1, j + 2 });
                }
                mesh = new Mesh { name = "M01 CHUNK03 Blender exterior" }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.subMeshCount = 3; for (int i = 0; i < 3; i++) mesh.SetTriangles(sub[i], i, false); mesh.RecalculateBounds();
                var go = new GameObject(Chunk); go.transform.SetParent(parent, false); var mf = go.AddComponent<MeshFilter>(); mf.sharedMesh = mesh;
                new Wall02MeshSculpt(mf, go.transform).Validate("CHUNK03 Blender exterior");
                string meshPath = Art + "/Chunk03.asset"; Need(!File.Exists(meshPath) && !File.Exists(meshPath + ".meta"), "mesh output already exists."); AssetDatabase.CreateAsset(mesh, meshPath); created.Add(meshPath);
                var shader = Shader.Find("Universal Render Pipeline/Lit"); Need(shader, "URP Lit missing."); var variants = new Material[3][];
                for (int k = 0; k < 3; k++)
                {
                    variants[k] = new Material[3];
                    for (int i = 0; i < 3; i++)
                    {
                        string stem = "ABC"[k] + "_" + Names[i]; string texPath = Art + "/" + stem + ".png"; var ti = AssetImporter.GetAtPath(texPath) as TextureImporter; Need(ti != null, "missing Blender texture " + texPath);
                        ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Clamp; ti.filterMode = FilterMode.Trilinear; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.SaveAndReimport();
                        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath); Need(tex, "cannot load texture " + texPath + "."); string path = Art + "/" + stem + ".mat"; Need(!File.Exists(path) && !File.Exists(path + ".meta"), "material output already exists.");
                        var mat = new Material(shader) { name = stem }; mat.SetColor("_BaseColor", Color.white); mat.SetTexture("_BaseMap", tex); mat.SetFloat("_Metallic", 0); mat.SetFloat("_Smoothness", .05f); AssetDatabase.CreateAsset(mat, path); created.Add(path); variants[k][i] = mat;
                    }
                }
                var mr = go.AddComponent<MeshRenderer>(); mr.receiveShadows = true; go.AddComponent<M01Chunk03NoiseReview>().Configure(mr, variants[0], variants[1], variants[2]); go.AddComponent<RadarTerrainObstacle>();
                // Only one candidate can participate in the exact terrain slice.
                ShowOnly(parent, Chunk);
                int blocked = ValidateSection(s);
                EditorSceneManager.MarkSceneDirty(s); mapTouched = true; BakeMap(view, guid);
                Need(EditorSceneManager.SaveScene(s), "save failed."); saved = true; Selection.activeGameObject = go; Debug.Log($"CHUNK03: imported {d.faces.Length} Blender triangles, {blocked} local blocked samples; refined ribs and cleaner material islands. Full mission barrier intentionally unfinished.");
            }
            catch
            {
                if (!saved)
                {
                    try { EditorSceneManager.OpenScene(Workbench, OpenSceneMode.Single); } catch (Exception rollbackError) { Debug.LogException(rollbackError); }
                    if (mapTouched)
                    {
                        try { File.WriteAllBytes(mapPath, oldMap); AssetDatabase.ImportAsset(mapPath, ImportAssetOptions.ForceUpdate); } catch (Exception rollbackError) { Debug.LogException(rollbackError); }
                    }
                    foreach (var path in created)
                    {
                        try { AssetDatabase.DeleteAsset(path); } catch (Exception rollbackError) { Debug.LogException(rollbackError); }
                    }
                    if (mesh && !AssetDatabase.Contains(mesh)) UnityEngine.Object.DestroyImmediate(mesh);
                }
                throw;
            }
        }

        static int ValidateSection(Scene s, bool checkChunk03Core = true)
        {
            var active = s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<RadarTerrainObstacle>(true))
                .Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
            Need(active.Length == 1, "expected one active terrain obstacle, got " + active.Length + ": " + string.Join(", ", active.Select(r => r.name)));
            bool ok = TerrainSectionUnion.TryBakeForAuthoring(s, 78f, out var edges, out var fill, out int count);
            Need(ok && count == 1 && edges.Length > 0 && fill.Length > 0,
                $"Y78 bake: ok={ok}, obstacles={count}, edge vertices={edges.Length}, fill vertices={fill.Length}, active={active[0].name}.");
            int blocked = 0;
            for (int x = -72; x <= 72; x += 8) for (int z = -72; z <= 72; z += 8)
                if (InFill(new Vector2(OX + x, OZ + z), fill)) blocked++;
            Need(!checkChunk03Core || blocked > 42, "insufficient local flight-altitude mountain mass: " + blocked + " blocked samples (need >42).");
            return blocked;
        }
        static void BakeMap(TacticalMapView view, string guid)
        {
            MissionAutoMap.Refresh(view, true);
            Need(view.GeographyData && view.GeographyData.SourceSceneGuid == guid && view.GeographyData.ObstacleCount == 1 && view.GeographyData.HasBakedTerrainSection, "invalid workbench map.");
        }
        static void Select(string name)
        {
            var s = Open(); LegacyOff(s); var parent = Root(s).transform;
            var target = FindChild(parent, name); Need(target, name + " not installed.");
            var view = One<TacticalMapView>(s); var map = view.GeographyData;
            string guid = AssetDatabase.AssetPathToGUID(Workbench), mapPath = AssetDatabase.GetAssetPath(map);
            Need(map && map.SourceSceneGuid == guid && !string.IsNullOrEmpty(guid) && mapPath == Base + "Generated/MissionMaps/" + s.name + "_" + guid.Substring(0, 8) + ".asset" && File.Exists(mapPath), "not an isolated workbench map.");
            byte[] oldMap = File.ReadAllBytes(mapPath); bool touched = false, saved = false;
            try
            {
                ShowOnly(parent, name);
                ValidateSection(s, name == Chunk);
                EditorSceneManager.MarkSceneDirty(s); touched = true; BakeMap(view, guid);
                Need(EditorSceneManager.SaveScene(s), "save failed."); saved = true;
                Selection.activeGameObject = target;
            }
            catch
            {
                if (!saved)
                {
                    try { EditorSceneManager.OpenScene(Workbench, OpenSceneMode.Single); } catch (Exception rollbackError) { Debug.LogException(rollbackError); }
                    if (touched)
                    {
                        try { File.WriteAllBytes(mapPath, oldMap); AssetDatabase.ImportAsset(mapPath, ImportAssetOptions.ForceUpdate); }
                        catch (Exception rollbackError) { Debug.LogException(rollbackError); }
                    }
                }
                throw;
            }
        }
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK03 - Show only CHUNK03")]
        public static void Select03() => Select(Chunk);
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK03 - Show only CHUNK02")]
        public static void Select02() => Select(Chunk02);
        [MenuItem("Air Combat/Authoring/Missions/M01 CHUNK03 - Show only CHUNK01")]
        public static void Select01() => Select(Chunk01);
    }
}
