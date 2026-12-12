using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // One-time promotion of the accepted visual study. No scene regeneration.
    public static class LynxProductionAuthoring
    {
        const string Study = "Assets/Experiments/Lynx02/";
        const string Paint = Study + "Generated/Livery01/";
        const string Art = "Assets/_Project/Art/Aircraft/PF02_Lynx/";
        const string Output = Art + "Production/";
        const string VisualPrefab = "Assets/_Project/Prefabs/Aircraft/PF02_Lynx.prefab";
        const string PlayerPrefab = "Assets/_Project/Prefabs/Aircraft/PlayerLynx_Combat.prefab";
        const string Archive = Study + "Archive/PF02_Lynx_Original.prefab";
        const string EngineShader = "Assets/_Project/Shaders/LynxNozzleRadiance.shader";
        const string MuzzleShader = "Assets/_Project/Shaders/AutocannonMuzzleRadiance.shader";
        static readonly string[] Slots = { "Hull", "Wing", "Dark", "Glass", "Mark" };
        static readonly string[] Missions = { "Mission01_FirstSortie", "Mission02_ConvoyInterdiction",
            "Mission03_SparrowInterception", "Mission04_BridgeOperation", "Mission05_Airshow" };
        [Serializable] sealed class Nozzles { public bool customNozzles; public Vector3 leftNozzle, rightNozzle; }

        [MenuItem("Air Combat/Authoring/Phase 01/Promote accepted Lynx visuals")]
        public static void Install()
        {
            Guard();
            // Resolve and validate all sources before writing any asset.
            var sourceMat = Require<Material>(Paint + "RaptorA2.mat");
            var sourceTexture = Require<Texture2D>(Paint + "RaptorA2_Livery.asset");
            var sourceMeshes = Slots.Select(s => Require<Mesh>(Paint + "L5_" + s + "_UV.asset")).ToArray();
            var stockMats = Slots.Select(s => Require<Material>(Art + "PF02_" + s + ".mat")).ToArray();
            var engine = Require<Shader>(EngineShader);
            var muzzle = Require<Shader>(MuzzleShader);
            if (sourceMat.GetTexture("_BaseMap") != sourceTexture || sourceTexture.width != 512 || sourceTexture.height != 512 ||
                sourceMeshes.Sum(m => m.triangles.Length / 3) != 808 || sourceMeshes.Any(m => m.uv.Length != m.vertexCount))
                throw new InvalidOperationException("LYNXPROD01: accepted A2 / L5 sources do not match review.");
            if (!engine.isSupported || !muzzle.isSupported)
                throw new InvalidOperationException("LYNXPROD01: accepted shaders unsupported; inspect shader compiler log.");
            var nozzles = JsonUtility.FromJson<Nozzles>(Require<TextAsset>(Study + "Models/L5_Vandal.json").text);
            if (nozzles == null || !nozzles.customNozzles || !Finite(nozzles.leftNozzle) || !Finite(nozzles.rightNozzle) ||
                nozzles.leftNozzle.x >= 0 || nozzles.rightNozzle.x <= 0 || nozzles.leftNozzle.z >= 0 || nozzles.rightNozzle.z >= 0)
                throw new InvalidOperationException("LYNXPROD01: invalid nozzle metadata.");
            var visualAsset = Require<GameObject>(VisualPrefab);
            var visualSlots = FindSlots(visualAsset.transform);
            var playerAsset = Require<GameObject>(PlayerPrefab);
            var playerAssembly = ValidatePlayer(playerAsset);
            // PF02 is identity relative to chassis in the accepted review. Do not silently
            // change coordinate systems on an independently edited player prefab.
            var pf02 = playerAssembly.Chassis.transform.Find("PF02_Lynx");
            if (!pf02 || pf02.localPosition.sqrMagnitude > .000001f ||
                Quaternion.Angle(pf02.localRotation, Quaternion.identity) > .01f ||
                (pf02.localScale - Vector3.one).sqrMagnitude > .000001f)
                throw new InvalidOperationException("LYNXPROD01: player PF02 transform no longer matches review.");
            VerifyMissionReferences();

            EnsureFolder(Output.TrimEnd('/'));
            EnsureFolder(Study + "Archive");
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(Archive))
            {
                if (visualSlots.Any(f => AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(Output, StringComparison.Ordinal)))
                    throw new InvalidOperationException("LYNXPROD01: original visual archive missing after promotion; recover from Git.");
                RefuseUnimported(Archive);
                if (!AssetDatabase.CopyAsset(VisualPrefab, Archive)) throw new IOException("Could not archive original PF02.");
            }

            var texture = CopyOnce(sourceTexture, Output + "Trident_A2_Livery.asset");
            var material = CopyOnce(sourceMat, Output + "Trident_A2.mat");
            material.SetTexture("_BaseMap", texture);
            // URP Lit also serializes the legacy alias; clear the study dependency.
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            material.name = "Trident_A2";
            EditorUtility.SetDirty(material);
            // Use identical meshes/UVs and the review's inverse transform bake;
            // keep old PF02 dark/glass materials and asset identifiers unchanged.
            var root = PrefabUtility.LoadPrefabContents(VisualPrefab);
            try
            {
                var filters = FindSlots(root.transform);
                for (int i = 0; i < Slots.Length; i++)
                {
                    var filter = filters[i];
                    var matrix = filter.transform.worldToLocalMatrix * root.transform.localToWorldMatrix;
                    filter.sharedMesh = Bake(sourceMeshes[i], matrix, Slots[i]);
                    var renderer = filter.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = i == 2 || i == 3 ? stockMats[i] : material;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    EditorUtility.SetDirty(filter); EditorUtility.SetDirty(renderer);
                }
                AssetDatabase.SaveAssets();
                PrefabUtility.SaveAsPrefabAsset(root, VisualPrefab, out bool saved);
                if (!saved) throw new IOException("LYNXPROD01: PF02 save failed.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            root = PrefabUtility.LoadPrefabContents(PlayerPrefab);
            try
            {
                var assembly = ValidatePlayer(root);
                var chassis = assembly.Chassis;
                var flight = root.GetComponent<FlightController>();
                var flames = flight.Visual.GetComponent<AfterburnerVfx>();
                chassis.EngineLeft.position = chassis.transform.TransformPoint(nozzles.leftNozzle);
                chassis.EngineRight.position = chassis.transform.TransformPoint(nozzles.rightNozzle);
                EditorUtility.SetDirty(chassis.EngineLeft); EditorUtility.SetDirty(chassis.EngineRight);
                PrefabUtility.RecordPrefabInstancePropertyModifications(chassis.EngineLeft);
                PrefabUtility.RecordPrefabInstancePropertyModifications(chassis.EngineRight);
                // The old component and its fileID are retained for launch sequences.
                var so = new SerializedObject(flames);
                so.FindProperty("lynxRadianceShader").objectReferenceValue = engine;
                so.FindProperty("lynxFlight").objectReferenceValue = flight;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(flames);
                var style = root.GetComponent<AutocannonTracerStyle>();
                if (!style) style = root.AddComponent<AutocannonTracerStyle>();
                style.Variant = 3;
                style.RadiantMuzzle = true;
                style.MuzzleShader = muzzle;
                EditorUtility.SetDirty(style);
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefab, out bool saved);
                if (!saved) throw new IOException("LYNXPROD01: player prefab save failed.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Verify();
            Debug.Log("LYNXPROD01: promoted L5/A2, ENGINE04/05, TRACER03 and MUZZLE01. Missions unchanged; run M01–M05 playtest.");
        }

        [MenuItem("Air Combat/Authoring/Phase 01/Verify production Lynx bindings")]
        public static void Verify()
        {
            VerifyBindings();
            HullGeometry(out var mesh, out _, out var accepted);
            if (!SameVertices(mesh.vertices, accepted))
                throw new InvalidOperationException("LYNXPROD02: production Hull is not accepted C60; run PromoteBelly().");
            Debug.Log("LYNXPROD02: verified accepted C60 hull geometry.");
        }

        static void VerifyBindings()
        {
            Guard();
            var visual = Require<GameObject>(VisualPrefab);
            var filters = FindSlots(visual.transform);
            var texture = Require<Texture2D>(Output + "Trident_A2_Livery.asset");
            var paint = Require<Material>(Output + "Trident_A2.mat");
            if (paint.GetTexture("_BaseMap") != texture || filters.Sum(f => f.sharedMesh.triangles.Length / 3) != 808)
                throw new InvalidOperationException("LYNXPROD01: visual assets failed verification.");
            for (int i = 0; i < Slots.Length; i++)
            {
                var mat = i == 2 || i == 3 ? Require<Material>(Art + "PF02_" + Slots[i] + ".mat") : paint;
                if (filters[i].sharedMesh != Require<Mesh>(Output + "L5_" + Slots[i] + ".asset") ||
                    filters[i].GetComponent<MeshRenderer>().sharedMaterial != mat)
                    throw new InvalidOperationException("LYNXPROD01: visual binding mismatch " + Slots[i]);
            }
            var player = Require<GameObject>(PlayerPrefab);
            var assembly = ValidatePlayer(player);
            var flight = player.GetComponent<FlightController>();
            var chassis = assembly.Chassis;
            var live = FindSlots(chassis.transform.Find("PF02_Lynx"));
            for (int i = 0; i < Slots.Length; i++)
                if (live[i].sharedMesh != filters[i].sharedMesh ||
                    live[i].GetComponent<MeshRenderer>().sharedMaterial != filters[i].GetComponent<MeshRenderer>().sharedMaterial)
                    throw new InvalidOperationException("LYNXPROD01: player overrides block PF02 inheritance: " + Slots[i]);
            var so = new SerializedObject(flight.Visual.GetComponent<AfterburnerVfx>());
            var style = player.GetComponent<AutocannonTracerStyle>();
            if (so.FindProperty("lynxRadianceShader").objectReferenceValue != Require<Shader>(EngineShader) ||
                so.FindProperty("lynxFlight").objectReferenceValue != flight || !style || style.Variant != 3 ||
                !style.RadiantMuzzle || style.MuzzleShader != Require<Shader>(MuzzleShader))
                throw new InvalidOperationException("LYNXPROD01: production VFX binding mismatch.");
            var nozzles = JsonUtility.FromJson<Nozzles>(Require<TextAsset>(Study + "Models/L5_Vandal.json").text);
            if ((chassis.transform.InverseTransformPoint(chassis.EngineLeft.position) - nozzles.leftNozzle).sqrMagnitude > .000001f ||
                (chassis.transform.InverseTransformPoint(chassis.EngineRight.position) - nozzles.rightNozzle).sqrMagnitude > .000001f)
                throw new InvalidOperationException("LYNXPROD01: production nozzle positions mismatch.");
            var leaks = AssetDatabase.GetDependencies(new[] { VisualPrefab, PlayerPrefab }, true)
                .Where(p => p.StartsWith("Assets/Experiments/", StringComparison.Ordinal)).ToArray();
            if (leaks.Length != 0) throw new InvalidOperationException("LYNXPROD01: production references experiment assets: " + string.Join(", ", leaks));
            VerifyMissionReferences();
            Debug.Log("LYNXPROD01: verified five mesh slots, A2, sockets, explicit shader refs, no experiment dependencies, M01–M05 prefab references.");
        }

        static JetAssembly ValidatePlayer(GameObject player)
        {
            var assembly = player.GetComponent<JetAssembly>();
            var flight = player.GetComponent<FlightController>();
            var boost = player.GetComponent<Afterburner>();
            if (!assembly || !assembly.IsConfigured || !flight || !flight.Visual || !boost)
                throw new InvalidOperationException("LYNXPROD01: player assembly/flight wiring missing.");
            var flames = flight.Visual.GetComponent<AfterburnerVfx>();
            if (!flames) throw new InvalidOperationException("LYNXPROD01: existing AfterburnerVfx missing.");
            var so = new SerializedObject(flames);
            if (so.FindProperty("afterburner").objectReferenceValue != boost ||
                so.FindProperty("chassis").objectReferenceValue != assembly.Chassis)
                throw new InvalidOperationException("LYNXPROD01: existing afterburner/chassis wiring mismatch.");
            return assembly;
        }

        static MeshFilter[] FindSlots(Transform root)
        {
            if (!root) throw new InvalidOperationException("LYNXPROD01: missing PF02 model root.");
            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            if (filters.Length != Slots.Length) throw new InvalidOperationException("LYNXPROD01: expected five PF02 mesh slots.");
            var result = Slots.Select(slot => filters.Single(f =>
            {
                for (var t = f.transform; t != null && t != root; t = t.parent)
                    if (t.name == "Lynx_" + slot) return true;
                return false;
            })).ToArray();
            if (result.Distinct().Count() != Slots.Length || result.Any(f => !f.sharedMesh || !f.GetComponent<MeshRenderer>() ||
                f.GetComponent<MeshRenderer>().sharedMaterials.Length != 1))
                throw new InvalidOperationException("LYNXPROD01: invalid distinct visual slots.");
            return result;
        }

        static Mesh Bake(Mesh source, Matrix4x4 matrix, string slot)
        {
            var vertices = slot == "Hull" ? BuildBellyVertices(source) : source.vertices;
            var triangles = source.triangles;
            for (int i = 0; i < vertices.Length; i++) vertices[i] = matrix.MultiplyPoint3x4(vertices[i]);
            if (matrix.determinant < 0f)
                for (int i = 0; i < triangles.Length; i += 3)
                { int swap = triangles[i + 1]; triangles[i + 1] = triangles[i + 2]; triangles[i + 2] = swap; }
            string path = Output + "L5_" + slot + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh) { RefuseUnimported(path); mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, path); }
            else mesh.Clear();
            mesh.name = "L5_" + slot;
            mesh.vertices = vertices; mesh.triangles = triangles; mesh.uv = source.uv;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        // The user selected C from LYNX_BELLY01. Keep the existing production
        // Hull asset/fileID and all five prefab bindings. No scene save or rebuild.
        [MenuItem("Air Combat/Authoring/Phase 01/Promote Lynx C60 belly")]
        public static void PromoteBelly()
        {
            VerifyBindings();
            HullGeometry(out var mesh, out var baseline, out var accepted);
            var previous = mesh.vertices;
            if (SameVertices(previous, accepted))
            {
                Verify();
                Debug.Log("LYNXPROD02: C60 already installed; no asset writes.");
                return;
            }
            if (!SameVertices(previous, baseline))
                throw new InvalidOperationException("LYNXPROD02: unexpected production hull; refusing to overwrite.");
            var normals = mesh.normals;
            var tangents = mesh.tangents;
            var bounds = mesh.bounds;
            try
            {
                mesh.vertices = accepted;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                if (tangents.Length == mesh.vertexCount) mesh.RecalculateTangents();
                EditorUtility.SetDirty(mesh);
                AssetDatabase.SaveAssetIfDirty(mesh);
                Verify();
            }
            catch
            {
                mesh.vertices = previous;
                mesh.normals = normals;
                if (tangents.Length == mesh.vertexCount) mesh.tangents = tangents;
                mesh.bounds = bounds;
                EditorUtility.SetDirty(mesh);
                AssetDatabase.SaveAssetIfDirty(mesh);
                throw;
            }
            Debug.Log("LYNXPROD02: C60 installed in existing L5_Hull asset. Run normal mission flight review.");
        }

        static void HullGeometry(out Mesh mesh, out Vector3[] baseline, out Vector3[] accepted)
        {
            var visual = Require<GameObject>(VisualPrefab);
            var filter = FindSlots(visual.transform)[0];
            mesh = filter.sharedMesh;
            var source = Require<Mesh>(Paint + "L5_Hull_UV.asset");
            var matrix = filter.transform.worldToLocalMatrix * visual.transform.localToWorldMatrix;
            if (Mathf.Abs(matrix.determinant) < 1e-8f)
                throw new InvalidOperationException("LYNXPROD02: invalid hull transform.");
            baseline = source.vertices;
            accepted = BuildBellyVertices(source);
            var indices = source.triangles;
            if (matrix.determinant < 0f)
                for (int i = 0; i < indices.Length; i += 3)
                { int swap = indices[i+1]; indices[i+1] = indices[i+2]; indices[i+2] = swap; }
            if (mesh.vertexCount != baseline.Length || !mesh.triangles.SequenceEqual(indices) ||
                !mesh.uv.SequenceEqual(source.uv))
                throw new InvalidOperationException("LYNXPROD02: production hull topology or UV differs from approved L5.");
            for (int i = 0; i < baseline.Length; i++)
            {
                baseline[i] = matrix.MultiplyPoint3x4(baseline[i]);
                accepted[i] = matrix.MultiplyPoint3x4(accepted[i]);
            }
        }

        static bool SameVertices(Vector3[] a, Vector3[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (!Finite(a[i]) || !Finite(b[i]) || (a[i]-b[i]).sqrMagnitude > 1e-10f) return false;
            return true;
        }

        // Same seven lower shell stations and C deformation as the accepted
        // review, evaluated in the original L5 chassis-local UV mesh space.
        static readonly Vector4[] BellyStations = {
            new Vector4(-4.80f,2.29f,-.60f,.65f), new Vector4(-2.28f,2.33f,-.60f,1f),
            new Vector4(-.10f,2.14f,-.48f,1f), new Vector4(1.72f,1.71f,-.40f,.95f),
            new Vector4(2.90f,1.12f,-.29f,.90f), new Vector4(5.03f,.62f,-.18f,.72f),
            new Vector4(7.27f,.26f,-.09f,.25f)
        };

        static Vector3[] BuildBellyVertices(Mesh source)
        {
            var original = source.vertices;
            var indices = source.triangles;
            if (original.Length != 1158 || indices.Length != 1158 || source.uv.Length != 1158)
                throw new InvalidOperationException("LYNXPROD02: expected exact painted L5 hull reference.");
            var vertices = (Vector3[])original.Clone();
            var unique = new System.Collections.Generic.HashSet<Vector3>();
            int changed = 0;
            for (int i = 0; i < vertices.Length; i++)
            {
                var p = original[i];
                if (!Finite(p)) throw new InvalidOperationException("LYNXPROD02: nonfinite source vertex.");
                foreach (var s in BellyStations)
                {
                    if (Mathf.Abs(p.z-s.x) >= .0001f || p.y >= 0f) continue;
                    float x = Mathf.Abs(p.x);
                    bool bottom = Mathf.Abs(p.y-s.z) < .0001f &&
                        (x < .0001f || Mathf.Abs(x-.55f*s.y) < .0001f);
                    bool chine = Mathf.Abs(p.y-.68f*s.z) < .0001f && Mathf.Abs(x-.86f*s.y) < .0001f;
                    if (!bottom && !chine) continue;
                    if (i >= 202*3) throw new InvalidOperationException("LYNXPROD02: non-shell vertex selected.");
                    float gain = .60f;
                    if (chine) gain *= .60f;
                    p.y *= 1f + gain*s.w;
                    vertices[i] = p;
                    unique.Add(original[i]);
                    changed++;
                    break;
                }
            }
            if (changed != 210 || unique.Count != 35)
                throw new InvalidOperationException("LYNXPROD02: accepted C60 must move exactly 35 lower ring points / 210 vertices.");
            for (int i = 0; i < indices.Length; i += 3)
            {
                int a = indices[i], b = indices[i+1], c = indices[i+2];
                var n = Vector3.Cross(original[b]-original[a], original[c]-original[a]);
                var m = Vector3.Cross(vertices[b]-vertices[a], vertices[c]-vertices[a]);
                if (m.sqrMagnitude <= 1e-20f || Vector3.Dot(n,m) <= 0f)
                    throw new InvalidOperationException("LYNXPROD02: degenerate or reversed face.");
            }
            return vertices;
        }

        static T CopyOnce<T>(T source, string destination) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(destination);
            if (existing) return existing;
            RefuseUnimported(destination);
            if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source), destination))
                throw new IOException("LYNXPROD01: asset copy failed " + destination);
            return Require<T>(destination);
        }

        static void VerifyMissionReferences()
        {
            foreach (var mission in Missions)
            {
                string path = "Assets/_Project/Scenes/Missions/" + mission + ".unity";
                Require<SceneAsset>(path);
                if (!AssetDatabase.GetDependencies(path, true).Contains(PlayerPrefab))
                    throw new InvalidOperationException("LYNXPROD01: missing player prefab dependency " + mission);
            }
        }

        static void Guard()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("LYNXPROD01: saved Edit Mode after successful compilation required.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("LYNXPROD01: save dirty scenes first.");
        }
        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, path.Substring(slash + 1))))
                throw new IOException("LYNXPROD01: cannot create " + path);
        }
        static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("LYNXPROD01: missing " + path);
            return asset;
        }
        static void RefuseUnimported(string path)
        {
            if (File.Exists(path) || File.Exists(path + ".meta")) throw new IOException("LYNXPROD01: refusing to overwrite unimported " + path);
        }
        static bool Finite(Vector3 v) => !float.IsNaN(v.x) && !float.IsInfinity(v.x) &&
            !float.IsNaN(v.y) && !float.IsInfinity(v.y) && !float.IsNaN(v.z) && !float.IsInfinity(v.z);
    }
}
