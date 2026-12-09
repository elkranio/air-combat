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
    public static class WatcherBreakupAuthoring
    {
        private const string ScenePath = "Assets/_Project/Scenes/Sandboxes/WatcherDestructionSandbox.unity";
        private const string AssetPath = "Assets/_Project/Art/Aircraft/Dominion/RE01_Watcher/RE01_BreakupReview.asset";
        private static readonly string[] Names = { "Upper", "Gold", "Equipment", "Dark" };

        [MenuItem("Air Combat/Sandbox/Combat/Watcher breakup (DEATH01)")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("DEATH01: use saved Edit Mode after compilation.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("DEATH01: save dirty scenes first.");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
                throw new InvalidOperationException("DEATH01: existing production I1 range required.");
            var scene = SceneManager.sceneCount == 1 && SceneManager.GetActiveScene().path == ScenePath
                ? SceneManager.GetActiveScene() : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var encounter = roots.Select(r => r.GetComponent<WatcherDestructionEncounter>()).Single(e => e);
            var targets = roots.Select(r => r.GetComponent<WatcherTarget>()).Where(t => t).ToArray();
            if (targets.Length != 3) throw new InvalidOperationException("DEATH01: expected three range targets.");
            var models = targets.Select(t => (Transform)new SerializedObject(t).FindProperty("visual").objectReferenceValue).ToArray();
            if (models.Any(t => !t || (t.lossyScale - Vector3.one).sqrMagnitude > .0001f) ||
                (encounter.transform.lossyScale - Vector3.one).sqrMagnitude > .0001f)
                throw new InvalidOperationException("DEATH01: expected unit-scale models and scene owner.");
            var source = Names.ToDictionary(n => n, n => RequireFilter(models[0], n).sharedMesh);
            foreach (var model in models)
                foreach (var n in Names)
                    if (RequireFilter(model, n).sharedMesh != source[n])
                        throw new InvalidOperationException("DEATH01: restore all targets to accepted I1 before baking.");
            if (!AssetDatabase.GetAssetPath(source["Upper"]).Contains("/Production/"))
                throw new InvalidOperationException("DEATH01: run WatcherProductionAuthoring.Install() first.");
            var set = AssetDatabase.LoadAssetAtPath<AircraftBreakupSet>(AssetPath);
            if (!set)
            {
                if (File.Exists(AssetPath) || File.Exists(AssetPath + ".meta")) throw new InvalidOperationException("DEATH01: unimported asset at output path.");
                set = ScriptableObject.CreateInstance<AircraftBreakupSet>();
                set.name = "RE01_BreakupReview";
                var pending = new List<Mesh>();
                try
                {
                    set.sections = new[] {
                        BakeSection(source, AircraftSection.LeftWing, new Vector3(-7f,.04f,-.2f), pending),
                        BakeSection(source, AircraftSection.RightWing, new Vector3(7f,.04f,-.2f), pending),
                        BakeSection(source, AircraftSection.Tail, new Vector3(0f,-.6f,-6.8f), pending)
                    };
                    AssetDatabase.CreateAsset(set, AssetPath);
                    foreach (var mesh in pending) AssetDatabase.AddObjectToAsset(mesh, set);
                    EditorUtility.SetDirty(set);
                    AssetDatabase.SaveAssets();
                }
                catch
                {
                    if (AssetDatabase.Contains(set)) AssetDatabase.DeleteAsset(AssetPath);
                    foreach (var mesh in pending) if (mesh && !AssetDatabase.Contains(mesh)) UnityEngine.Object.DestroyImmediate(mesh);
                    if (set && !AssetDatabase.Contains(set)) UnityEngine.Object.DestroyImmediate(set);
                    throw;
                }
            }
            if (set.sections == null || set.sections.Length != 3 || set.sections.Any(s => s == null || s.pieces == null || s.pieces.Length == 0 ||
                s.pieces.Any(p => p == null || !p.remaining || !p.detached || !source.TryGetValue(p.partName, out var m) || m != p.source)))
                throw new InvalidOperationException("DEATH01: stale breakup asset; remove it only if intentionally rebaking changed geometry.");
            encounter.ConfigureBreakup(set);
            EditorUtility.SetDirty(encounter);
            PrefabUtility.RecordPrefabInstancePropertyModifications(encounter);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("DEATH01: scene save failed.");
            Debug.Log("DEATH01: baked three detachable sections and bound existing range. Play / R reset.");
        }

        private static MeshFilter RequireFilter(Transform model, string name)
        {
            var t = model.Find(name);
            if (!t || !t.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh || f.sharedMesh.subMeshCount != 1 ||
                !t.TryGetComponent<MeshRenderer>(out var r) || r.sharedMaterials.Length != 1 ||
                t.localPosition.sqrMagnitude > .0001f || Quaternion.Angle(t.localRotation, Quaternion.identity) > .01f ||
                (t.localScale - Vector3.one).sqrMagnitude > .0001f)
                throw new InvalidOperationException("DEATH01: unexpected RE01 mesh binding: " + name);
            return f;
        }

        private static AircraftBreakupSet.Section BakeSection(Dictionary<string, Mesh> source, AircraftSection kind, Vector3 pivot, List<Mesh> pending)
        {
            var pieces = new List<AircraftBreakupSet.Piece>();
            foreach (var name in Names)
            {
                var mesh = source[name];
                // Editor-only mesh reads, outside Play/rendering. Import settings stay unchanged.
                var vertices = mesh.vertices;
                var indices = mesh.GetIndices(0);
                if (vertices.Length == 0 || indices.Length % 3 != 0 || mesh.GetTopology(0) != MeshTopology.Triangles)
                    throw new InvalidOperationException("DEATH01: cannot read triangles of " + name);
                var keep = new List<int>(); var cut = new List<int>();
                for (int i = 0; i < indices.Length; i += 3)
                {
                    bool separate = InSection(name, vertices[indices[i]], kind) && InSection(name, vertices[indices[i+1]], kind) && InSection(name, vertices[indices[i+2]], kind);
                    var dst = separate ? cut : keep;
                    dst.Add(indices[i]); dst.Add(indices[i+1]); dst.Add(indices[i+2]);
                }
                if (cut.Count == 0) continue;
                if (keep.Count == 0) throw new InvalidOperationException("DEATH01: unexpected whole-mesh partition " + name);
                var rem = BakeMesh(mesh, keep, kind + "_" + name + "_remaining"); pending.Add(rem);
                var part = BakeMesh(mesh, cut, kind + "_" + name + "_detached"); pending.Add(part);
                pieces.Add(new AircraftBreakupSet.Piece { partName = name, source = mesh, remaining = rem, detached = part });
            }
            string[] expected = kind == AircraftSection.Tail ? new[] { "Equipment", "Dark" } : new[] { "Upper", "Gold", "Dark" };
            if (!pieces.Select(p => p.partName).SequenceEqual(expected))
                throw new InvalidOperationException("DEATH01: section missing expected panels: " + kind);
            return new AircraftBreakupSet.Section { kind = kind, pivot = pivot, pieces = pieces.ToArray() };
        }

        private static bool InSection(string name, Vector3 v, AircraftSection kind)
        {
            if (kind == AircraftSection.Tail)
                return (name == "Equipment" && v.z <= -4.89f) ||
                    (name == "Dark" && v.z >= -6.19f && v.z <= -5.21f);
            float x = kind == AircraftSection.LeftWing ? -v.x : v.x;
            return (name == "Upper" || name == "Gold" || name == "Dark") && x >= 2.499f;
        }

        private static Mesh BakeMesh(Mesh source, List<int> indices, string name)
        {
            var vertices = source.vertices; var normals = source.normals; var uv = source.uv; var tangents = source.tangents;
            if (normals.Length != vertices.Length) throw new InvalidOperationException("DEATH01: missing mesh normals: " + source.name);
            var map = new Dictionary<int, int>();
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<Vector4>();
            var triangles = new int[indices.Count];
            for (int i = 0; i < indices.Count; i++)
            {
                int old = indices[i];
                if (!map.TryGetValue(old, out int index))
                {
                    index = v.Count; map.Add(old, index); v.Add(vertices[old]); n.Add(normals[old]);
                    if (uv.Length == vertices.Length) u.Add(uv[old]);
                    if (tangents.Length == vertices.Length) t.Add(tangents[old]);
                }
                triangles[i] = index;
            }
            var mesh = new Mesh { name = name, vertices = v.ToArray(), normals = n.ToArray(), triangles = triangles };
            if (u.Count == v.Count) mesh.uv = u.ToArray();
            if (t.Count == v.Count) mesh.tangents = t.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
