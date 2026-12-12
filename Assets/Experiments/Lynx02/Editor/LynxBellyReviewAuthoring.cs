using System;
using System.Collections.Generic;
using System.Linq;
using AirCombat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Lynx02Study
{
    public static class LynxBellyReviewAuthoring
    {
        const string Root = "Assets/Experiments/Lynx02/";
        const string ScenePath = Root + "Lynx_Flight_Review.unity";
        const string Output = Root + "Generated/FlightReview/";
        const string Source = Root + "Generated/Livery01/L5_Hull_UV.asset";
        static readonly string[] Names = { "L5_Belly_B35", "L5_Belly_C60", "L5_Belly_DKeel" };
        // Actual L5 main-shell stations (z, half width, original lower y, taper).
        // Aft ring, exhausts, inlet collars, nose tip, deck, all other slots stay pinned.
        static readonly Vector4[] Stations = {
            new Vector4(-4.80f,2.29f,-.60f,.65f), new Vector4(-2.28f,2.33f,-.60f,1f),
            new Vector4(-.10f,2.14f,-.48f,1f), new Vector4(1.72f,1.71f,-.40f,.95f),
            new Vector4(2.90f,1.12f,-.29f,.90f), new Vector4(5.03f,.62f,-.18f,.72f),
            new Vector4(7.27f,.26f,-.09f,.25f)
        };

        [MenuItem("Air Combat/Authoring/Phase 01/Lynx belly flight review")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("LYNX_BELLY01: use saved Edit Mode after compilation.");
            if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().isDirty ||
                string.IsNullOrEmpty(SceneManager.GetActiveScene().path) || PrefabStageUtility.GetCurrentPrefabStage() != null)
                throw new InvalidOperationException("LYNX_BELLY01: use one clean saved Edit Mode scene outside Prefab Mode.");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) || !AssetDatabase.IsValidFolder(Output.TrimEnd('/')))
                throw new InvalidOperationException("LYNX_BELLY01: existing ENGINE01 flight review required; do not regenerate it.");
            var reference = AssetDatabase.LoadAssetAtPath<Mesh>(Source);
            if (!reference || reference.vertexCount != 1158 || reference.triangles.Length != 1158 || reference.uv.Length != 1158)
                throw new InvalidOperationException("LYNX_BELLY01: expected exact painted L5 hull reference.");
            var scene = SceneManager.GetActiveScene().path == ScenePath ? SceneManager.GetActiveScene() :
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var engine = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<LynxEngineReview>(true)).Single();
            var slots = engine.ModelSlots;
            if (slots == null || slots.Length != 5 || slots.Any(f => !f || !f.sharedMesh || !f.GetComponent<MeshRenderer>()))
                throw new InvalidOperationException("LYNX_BELLY01: expected ENGINE01 five model slots.");
            var chassis = engine.GetComponentInChildren<JetChassis>(true);
            if (!chassis) throw new InvalidOperationException("LYNX_BELLY01: missing review chassis.");
            var hull = slots[0];
            var review = engine.GetComponent<LynxBellyReview>();
            var baseline = review ? review.Baseline : hull.sharedMesh;
            if (!baseline || baseline.vertexCount != 1158 || baseline.triangles.Length != 1158 || baseline.uv.Length != 1158 ||
                slots.Sum(f => f.sharedMesh.triangles.Length / 3) != 808)
                throw new InvalidOperationException("LYNX_BELLY01: expected original painted L5 (808 triangles).");
            var matrix = hull.transform.worldToLocalMatrix * chassis.transform.localToWorldMatrix;
            if (Mathf.Abs(matrix.determinant) < 1e-8f) throw new InvalidOperationException("LYNX_BELLY01: invalid filter transform.");
            var source = reference.vertices;
            var original = baseline.vertices;
            var originalUv = baseline.uv;
            var refUv = reference.uv;
            var indices = baseline.triangles;
            var refIndices = reference.triangles;
            if (matrix.determinant < 0f)
                for (int i = 0; i < refIndices.Length; i += 3)
                { int temp = refIndices[i+1]; refIndices[i+1] = refIndices[i+2]; refIndices[i+2] = temp; }
            if (!indices.SequenceEqual(refIndices)) throw new InvalidOperationException("LYNX_BELLY01: unexpected baseline topology.");
            for (int i = 0; i < original.Length; i++)
                if ((matrix.MultiplyPoint3x4(source[i]) - original[i]).sqrMagnitude > 1e-6f ||
                    (refUv[i] - originalUv[i]).sqrMagnitude > 1e-8f)
                    throw new InvalidOperationException("LYNX_BELLY01: baseline is not the exact L5 painted hull in filter space.");

            var variants = new Mesh[4]; variants[0] = baseline;
            var candidates = new Mesh[3];
            var created = new List<string>();
            bool sceneTouched = false;
            bool committed = false;
            try
            {
                // Validate all candidates before touching saved assets or scene bindings.
                for (int variant = 1; variant <= 3; variant++)
                {
                    var vertices = (Vector3[])original.Clone();
                    var unique = new HashSet<Vector3>();
                    int count = 0;
                    for (int i = 0; i < source.Length; i++)
                    {
                        var p = source[i]; var q = Deform(p, variant);
                        if (q.Equals(p)) continue;
                        if (i >= 202 * 3) throw new InvalidOperationException("LYNX_BELLY01: non-shell vertex selected.");
                        vertices[i] = matrix.MultiplyPoint3x4(q);
                        unique.Add(p); count++;
                    }
                    if (count != 210 || unique.Count != 35)
                        throw new InvalidOperationException($"LYNX_BELLY01: expected 35 lower ring points / 210 duplicated vertices, got {unique.Count}/{count}.");
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        int a = indices[i], b = indices[i+1], c = indices[i+2];
                        var n = Vector3.Cross(original[b]-original[a], original[c]-original[a]);
                        var m = Vector3.Cross(vertices[b]-vertices[a], vertices[c]-vertices[a]);
                        if (m.sqrMagnitude <= 1e-20f || Vector3.Dot(n,m) <= 0f)
                            throw new InvalidOperationException("LYNX_BELLY01: degenerate or reversed face.");
                    }
                    var mesh = Object.Instantiate(baseline);
                    candidates[variant-1] = mesh;
                    mesh.name = Names[variant-1]; mesh.vertices = vertices;
                    mesh.RecalculateNormals(); mesh.RecalculateBounds();
                    if (baseline.tangents.Length == baseline.vertexCount) mesh.RecalculateTangents();
                    string path = Output + mesh.name + ".asset";
                    var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (existing)
                    {
                        if (!existing.vertices.SequenceEqual(vertices) || !existing.triangles.SequenceEqual(indices) ||
                            !existing.uv.SequenceEqual(originalUv))
                            throw new InvalidOperationException("LYNX_BELLY01: existing candidate differs; refusing overwrite: " + path);
                    }
                    else if (System.IO.File.Exists(path) || System.IO.File.Exists(path + ".meta"))
                        throw new InvalidOperationException("LYNX_BELLY01: unimported asset at " + path);
                }
                for (int i = 0; i < candidates.Length; i++)
                {
                    string path = Output + Names[i] + ".asset";
                    var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (existing) variants[i+1] = existing;
                    else
                    {
                        AssetDatabase.CreateAsset(candidates[i], path); created.Add(path);
                        variants[i+1] = candidates[i];
                    }
                }
                AssetDatabase.SaveAssets();
                sceneTouched = true;
                if (!review) review = engine.gameObject.AddComponent<LynxBellyReview>();
                review.Configure(hull, variants);
                hull.sharedMesh = baseline;
                PrefabUtility.RecordPrefabInstancePropertyModifications(hull);
                PrefabUtility.RecordPrefabInstancePropertyModifications(review);
                EditorUtility.SetDirty(hull); EditorUtility.SetDirty(review);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("LYNX_BELLY01: scene save failed.");
                committed = true;
                Debug.Log("LYNX_BELLY01 installed. Play / W takeoff. 1 L5, 2 B35, 3 C60, 4 D keel. Existing F6-F11 FX controls retained.");
            }
            finally
            {
                if (!committed)
                {
                    // No unrelated edits existed on entry; discard only our unsaved changes.
                    if (sceneTouched && scene.isDirty) EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                    foreach (string path in created) AssetDatabase.DeleteAsset(path);
                }
                foreach (var candidate in candidates)
                    if (candidate && !EditorUtility.IsPersistent(candidate)) Object.DestroyImmediate(candidate);
            }
        }

        static Vector3 Deform(Vector3 p, int variant)
        {
            foreach (var s in Stations)
            {
                if (Mathf.Abs(p.z - s.x) >= .0001f || p.y >= 0f) continue;
                float x = Mathf.Abs(p.x);
                bool center = x < .0001f;
                bool bottom = Mathf.Abs(p.y-s.z) < .0001f && (center || Mathf.Abs(x-.55f*s.y) < .0001f);
                bool chine = Mathf.Abs(p.y-.68f*s.z) < .0001f && Mathf.Abs(x-.86f*s.y) < .0001f;
                if (!bottom && !chine) continue;
                float gain = variant == 1 ? .35f : variant == 2 ? .60f : center ? .85f : bottom ? .40f : .12f;
                if (variant < 3 && chine) gain *= .60f;
                p.y *= 1f + gain*s.w;
                return p;
            }
            return p;
        }
    }
}
