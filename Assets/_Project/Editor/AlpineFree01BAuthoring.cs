using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Derive only from the accepted saved A study, never the older strip.
    public static class AlpineFree01BAuthoring
    {
        const string Base = "Assets/_Project/";
        const string Source = AlpineFree01AReview.ScenePath;
        const string Study = AlpineFree01BReview.ScenePath;
        const string Art = Base + "Art/Environment/AlpineFree01B";
        const string SourceMesh = Base + "Art/Environment/AlpineFree01A/Alpine01A.asset";
        const string Export = "Resources/Blender/ALPINE_FREE01B/Alpine01B_Corrected.bin";
        const string Menu = "Air Combat/Authoring/ALPINE_FREE01B/";
        const int TopTriangles = 78408, RimCount = 792, TotalTriangles = TopTriangles + RimCount * 3;
        static readonly string[] Names = { "Original", "Moderate", "Steep" };
        static readonly float[] Strengths = { 0f, .20f, .40f };
        static string MeshPath(int i) => Art + "/Alpine01B_" + Names[i] + ".asset";
        static void Need(bool condition, string message)
        { if (!condition) throw new InvalidOperationException("ALPINE_FREE01B: " + message); }
        static Scene Clean()
        {
            var s = SceneManager.GetActiveScene();
            Need(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                !EditorApplication.isUpdating && SceneManager.sceneCount == 1 && s.IsValid() && s.isLoaded &&
                !s.isDirty && !string.IsNullOrEmpty(s.path) && PrefabStageUtility.GetCurrentPrefabStage() == null,
                "open one clean saved scene in idle Edit Mode");
            return s;
        }
        static T One<T>(Scene s) where T : Component => s.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<T>(true)).Single();
        static bool IsRim(Vector3 p) => p.y == -12f && (Mathf.Abs(p.x) == 500f || Mathf.Abs(p.z) == 500f);
        // Clockwise in XZ; top surface is +Y. Preserve all subdivided rim vertices.
        static float RimOrder(Vector3 p)
        {
            if (p.x == -500f) return p.z + 500f;
            if (p.z == 500f) return 1000f + p.x + 500f;
            if (p.x == 500f) return 2000f + 500f - p.z;
            return 3000f + 500f - p.x;
        }
        // C1 continuous compact profile remap, no XZ shift or new shoulder step.
        // f(78)=78, f'(78)=1+strength, f outside 36..120 is identity.
        static float Height(float y, float strength)
        {
            float t = (y - 78f) / 42f;
            if (Mathf.Abs(t) >= 1f || strength == 0f) return y;
            float w = 1f - t * t;
            return y + strength * (y - 78f) * w * w;
        }
        static float Gradient(float y, float strength)
        {
            float t = (y - 78f) / 42f;
            return Mathf.Abs(t) >= 1f ? 1f : 1f + strength * (1f - t * t) * (1f - 5f * t * t);
        }
        static Mesh Build(Mesh source, int variant)
        {
            Need(source && source.isReadable && source.subMeshCount == 3 && source.vertexCount == TopTriangles * 3,
                "unexpected source mesh");
            // Corrected triangulation differs only around invalid concave cells.
            // Same deterministic A height field, art palette and density.
            Need(File.Exists(Export), "run Tools/Blender/ALPINE_FREE01B/generate.py first");
            var original = new Vector3[TopTriangles * 3];
            var originalNormals = new Vector3[original.Length];
            var vertices = new List<Vector3>(TotalTriangles * 3);
            var normals = new List<Vector3>(TotalTriangles * 3);
            var slots = new[] { new List<int>(), new List<int>(), new List<int>() };
            using (var reader = new BinaryReader(File.OpenRead(Export)))
            {
                Need(reader.ReadByte()==65 && reader.ReadByte()==76 && reader.ReadByte()==80 && reader.ReadByte()==49 &&
                    reader.ReadInt32()==TopTriangles && reader.BaseStream.Length==8L+49L*TopTriangles, "invalid corrected export");
                Vector3 Read() => new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                for (int i=0; i<TopTriangles; i++)
                {
                    int slot=reader.ReadByte(); Need(slot<3,"invalid material slot");
                    for(int j=0;j<3;j++) original[3*i+j]=Read();
                    var n=Read(); Need(n.y>0f && Mathf.Abs(n.sqrMagnitude-1f)<.001f,"invalid art normal");
                    for(int j=0;j<3;j++){originalNormals[3*i+j]=n; slots[slot].Add(3*i+j);}
                }
            }
            float strength = Strengths[variant];
            for (int i = 0; i < original.Length; i++)
            {
                var p = original[i]; p.y = Height(p.y, strength); vertices.Add(p);
                var n = originalNormals[i];
                if (strength != 0f)
                {
                    float factor = Gradient(original[i].y, strength);
                    if (factor != 1f) n = new Vector3(n.x * factor, n.y, n.z * factor).normalized;
                }
                normals.Add(n);
            }
            // Top is an upward single-valued heightfield. Every material seam
            // shares exact geometry, and the original top winding stays intact.
            foreach (var list in slots)
                for (int i = 0; i < list.Count; i += 3)
                    Need(Vector3.Cross(vertices[list[i+1]] - vertices[list[i]], vertices[list[i+2]] - vertices[list[i]]).y > 0f,
                        "degenerate or reversed top triangle");
            var rim = original.Where(IsRim).Distinct().OrderBy(RimOrder).ToArray();
            Need(rim.Length == RimCount, "unexpected buried boundary count");
            var center = new Vector3(0f, -20f, 0f);
            for (int i = 0; i < rim.Length; i++)
            {
                Vector3 a = rim[i], b = rim[(i+1) % rim.Length];
                Need(a.x == b.x || a.z == b.z, "rim crosses the interior");
                Vector3 loA = new Vector3(a.x, -20f, a.z), loB = new Vector3(b.x, -20f, b.z);
                Append(b, a, loA); Append(b, loA, loB); Append(center, loB, loA);
            }
            void Append(Vector3 a, Vector3 b, Vector3 c)
            {
                var cross = Vector3.Cross(b-a,c-a); Need(cross.sqrMagnitude > 1e-8f, "degenerate closure");
                var n = cross.normalized;
                int start = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                normals.Add(n); normals.Add(n); normals.Add(n);
                slots[1].Add(start); slots[1].Add(start+1); slots[1].Add(start+2);
            }
            Need(vertices.Count == TotalTriangles * 3, "unexpected closed mesh count");
            var mesh = new Mesh { name = "ALPINE_FREE01B / " + Names[variant], indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.subMeshCount = 3;
            for (int i = 0; i < 3; i++) mesh.SetTriangles(slots[i], i, false);
            mesh.RecalculateBounds(); return mesh;
        }
        [MenuItem(Menu + "Install or open")]
        public static void Install()
        {
            string previous = Clean().path;
            if (File.Exists(Study)) { Open(); VerifySaved(); return; }
            Need(AssetDatabase.LoadAssetAtPath<SceneAsset>(Source), "saved A scene missing");
            Need(!File.Exists(Study + ".meta") && !Directory.Exists(Art) && !File.Exists(Art + ".meta"), "partial outputs; inspect before retry");
            Need(!EditorBuildSettings.scenes.Any(x => x.path == Study), "review scene must not be in build");
            bool folder = false, copied = false, saved = false;
            try
            {
                var source = AssetDatabase.LoadAssetAtPath<Mesh>(SourceMesh);
                Need(source, "saved A mesh missing");
                Need(!string.IsNullOrEmpty(AssetDatabase.CreateFolder(Base + "Art/Environment", "AlpineFree01B")), "art folder creation failed");
                folder = true;
                // Persist all meshes BEFORE opening another scene. No transient
                // Unity object crosses OpenScene (A installer lifecycle lessons).
                for (int i = 0; i < 3; i++)
                {
                    var mesh = Build(source, i);
                    try { AssetDatabase.CreateAsset(mesh, MeshPath(i)); AssetDatabase.SaveAssetIfDirty(mesh); }
                    finally { if (mesh && !AssetDatabase.Contains(mesh)) Object.DestroyImmediate(mesh); }
                }
                Need(AssetDatabase.CopyAsset(Source, Study), "copy failed"); copied = true;
                var scene = EditorSceneManager.OpenScene(Study, OpenSceneMode.Single);
                var old = scene.GetRootGameObjects().Single(r => r.name == "ALPINE_FREE01A / mountain district");
                var oldFilter = old.GetComponent<MeshFilter>(); var oldRenderer = old.GetComponent<MeshRenderer>();
                Need(oldFilter && oldRenderer && AssetDatabase.GetAssetPath(oldFilter.sharedMesh) == SourceMesh &&
                    old.transform.position == AlpineFree01AReview.Center && old.transform.rotation == Quaternion.identity &&
                    old.transform.localScale == Vector3.one, "unexpected A art binding");
                var materials = oldRenderer.sharedMaterials;
                Need(materials.Length == 3 && materials.All(m => m), "A palette missing");
                var parent = new GameObject("ALPINE_FREE01B / variants"); parent.transform.position = old.transform.position;
                var variants = new GameObject[3];
                for (int i = 0; i < 3; i++)
                {
                    var root = new GameObject("ALPINE_FREE01B / " + Names[i]);
                    root.SetActive(false); root.transform.SetParent(parent.transform, false);
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath(i)); Need(mesh, "mesh reload failed");
                    root.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = root.AddComponent<MeshRenderer>(); renderer.sharedMaterials = materials;
                    renderer.shadowCastingMode = oldRenderer.shadowCastingMode; renderer.receiveShadows = oldRenderer.receiveShadows;
                    root.layer = old.layer; root.AddComponent<RadarTerrainObstacle>(); variants[i] = root;
                }
                Object.DestroyImmediate(old);
                var aReview = One<AlpineFree01AReview>(scene); Object.DestroyImmediate(aReview);
                var player = One<JetAssembly>(scene); var follow = One<ArcadeCameraFollow>(scene);
                var session = One<FlightSession>(scene); var cheats = player.GetComponent<MissionCheats>();
                Need(cheats, "review cheats missing");
                var props = new SerializedObject(cheats); var noClip = props.FindProperty("noClip");
                Need(noClip != null, "noClip property missing"); noClip.boolValue = false;
                props.ApplyModifiedPropertiesWithoutUndo(); PrefabUtility.RecordPrefabInstancePropertyModifications(cheats);
                var review = session.gameObject.AddComponent<AlpineFree01BReview>();
                var sections = new AlpineFree01BReview.Section[3];
                session.gameObject.name = "ALPINE_FREE01B / flight session";
                // Validate actual section of every derivative in Edit Mode. No
                // global union is rebuilt per frame or while flying.
                for (int i = 0; i < 3; i++)
                {
                    variants[i].SetActive(true);
                    Need(TerrainSectionUnion.TryBakeForAuthoring(scene, 78f, out var edges, out var fill, out int count) &&
                        count == 1 && edges.Length > 0 && fill.Length > 0, "invalid Y78 section: " + Names[i]);
                    sections[i] = new AlpineFree01BReview.Section { edges = edges, fill = fill };
                    Debug.Log($"ALPINE_FREE01B {Names[i]}: exact Y78 {edges.Length/2} edges / {fill.Length/3} fill triangles");
                    variants[i].SetActive(false);
                }
                review.Configure(player.transform, follow, variants, sections);
                variants[0].SetActive(true); // Default is Corrected A profile with collision restored.
                EditorSceneManager.MarkSceneDirty(scene);
                Need(EditorSceneManager.SaveScene(scene), "could not save B scene");
                EditorSceneManager.OpenScene(Study, OpenSceneMode.Single); VerifySaved(); saved = true;
                Debug.Log("ALPINE_FREE01B installed. Original/Moderate/Steep: F7/F8/F9; N toggles collision; Dotted warning stays on in NoClip. A source retained.");
            }
            catch
            {
                if (!saved)
                {
                    if (copied) EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
                    if (copied && File.Exists(Study)) AssetDatabase.DeleteAsset(Study);
                    if (folder) AssetDatabase.DeleteAsset(Art);
                }
                throw;
            }
        }
        [MenuItem(Menu + "Open saved study")]
        public static void Open() { Clean(); Need(File.Exists(Study), "install first"); EditorSceneManager.OpenScene(Study, OpenSceneMode.Single); }
        [MenuItem(Menu + "Verify saved study")]
        public static void VerifySaved()
        {
            var s = Clean(); Need(s.path == Study, "wrong scene");
            var review = One<AlpineFree01BReview>(s); Need(review && One<ArcadeCameraFollow>(s) && One<FlightSession>(s), "missing flight bindings");
            var parent = s.GetRootGameObjects().Single(r => r.name == "ALPINE_FREE01B / variants");
            Need(parent.transform.childCount == 3, "expected three variants");
            for (int i = 0; i < 3; i++)
            {
                var root = parent.transform.GetChild(i).gameObject;
                var mesh = root.GetComponent<MeshFilter>().sharedMesh;
                Need(root.name == "ALPINE_FREE01B / " + Names[i] && root.activeSelf == (i == 0) &&
                    root.GetComponent<RadarTerrainObstacle>() && mesh && AssetDatabase.GetAssetPath(mesh) == MeshPath(i) &&
                    mesh.vertexCount == TotalTriangles * 3 && mesh.subMeshCount == 3 &&
                    Enumerable.Range(0,3).Sum(k => (long)mesh.GetIndexCount(k)) == TotalTriangles * 3L,
                    "invalid saved variant " + i);
            }
            Need(s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<RadarTerrainObstacle>(true)).Count() == 3 &&
                !parent.GetComponentsInChildren<Collider>(true).Any(), "unexpected obstacles or physics colliders");
        }
    }
}
