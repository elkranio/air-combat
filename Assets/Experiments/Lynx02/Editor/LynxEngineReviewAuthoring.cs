using System;
using System.Linq;
using AirCombat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Lynx02Study
{
    public static class LynxEngineReviewAuthoring
    {
        const string Root = "Assets/Experiments/Lynx02";
        const string Source = Root + "/Lynx02_Review.unity";
        const string ScenePath = Root + "/Lynx_Flight_Review.unity";
        const string Paint = Root + "/Generated/Livery01/";
        const string Output = Root + "/Generated/FlightReview/";
        const string Art = "Assets/_Project/Art/Aircraft/PF02_Lynx/";
        static readonly string[] Slots = {"Hull", "Wing", "Dark", "Glass", "Mark"};
        [Serializable] sealed class Nozzles { public bool customNozzles; public Vector3 leftNozzle, rightNozzle; }

        [MenuItem("Air Combat/Authoring/Phase 01/Lynx flight and engine review")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("ENGINE01: use saved Edit Mode after compilation.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("ENGINE01: save dirty scenes first.");
            Require<SceneAsset>(Source);
            // Reuse the exact already accepted A2 paint, not a reconstruction.
            var material = Require<Material>(Paint + "RaptorA2.mat");
            var map = Require<Texture2D>(Paint + "RaptorA2_Livery.asset");
            if (material.GetTexture("_BaseMap") != map) throw new Exception("ENGINE01: A2 material/map mismatch.");
            var sources = Slots.Select(s => Require<Mesh>(Paint + "L5_" + s + "_UV.asset")).ToArray();
            if (sources.Sum(m => m.triangles.Length / 3) != 808 || sources.Any(m => m.uv.Length != m.vertexCount))
                throw new Exception("ENGINE01: expected L5's five painted meshes / 808 triangles.");
            var originalMats = Slots.Select(s => Require<Material>(Art + "PF02_" + s + ".mat")).ToArray();
            var nozzles = JsonUtility.FromJson<Nozzles>(Require<TextAsset>(Root + "/Models/L5_Vandal.json").text);
            if (nozzles == null || !nozzles.customNozzles || !Finite(nozzles.leftNozzle) || !Finite(nozzles.rightNozzle) ||
                nozzles.leftNozzle.x >= 0f || nozzles.rightNozzle.x <= 0f || nozzles.leftNozzle.z >= 0f || nozzles.rightNozzle.z >= 0f)
                throw new Exception("ENGINE01: L5 nozzle metadata missing/invalid.");
            bool exists = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if (!exists)
            {
                RefuseUnimported(ScenePath);
                if (!AssetDatabase.CopyAsset(Source, ScenePath)) throw new Exception("ENGINE01: could not copy flight review.");
            }
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var flight = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<FlightController>(true))
                .Single(f => f.Visual && f.Visual.GetComponentInChildren<JetChassis>(true));
            var chassis = flight.Visual.GetComponentInChildren<JetChassis>(true);
            var boost = flight.GetComponent<Afterburner>();
            var stock = flight.Visual.GetComponent<AfterburnerVfx>();
            if (!chassis.HasRequiredSockets || !boost || !stock) throw new Exception("ENGINE01: missing chassis/engine setup.");
            var flame = new SerializedObject(stock).FindProperty("effectMaterial").objectReferenceValue as Material;
            if (!flame) throw new Exception("ENGINE01: legacy effect material missing.");
            var review = flight.Visual.GetComponent<LynxEngineReview>();
            var old = flight.GetComponent<LynxReviewSwitch>();
            if (exists && !review) throw new Exception("ENGINE01: existing scene is not an installed engine review. Inspect it before retrying.");
            MeshFilter[] filters;
            if (review) filters = review.ModelSlots;
            else
            {
                if (!old) throw new Exception("ENGINE01: source model review missing.");
                // The old installer already validated slot order against stock
                // PF02 materials. Read those exact bindings, never infer by name.
                var array = new SerializedObject(old).FindProperty("slots");
                filters = Enumerable.Range(0, array.arraySize)
                    .Select(i => array.GetArrayElementAtIndex(i).objectReferenceValue as MeshFilter).ToArray();
            }
            if (filters == null || filters.Length != Slots.Length || filters.Any(f => !f || !f.GetComponent<MeshRenderer>()) || filters.Distinct().Count() != Slots.Length)
                throw new Exception("ENGINE01: invalid five visual slots.");
            if (!AssetDatabase.IsValidFolder(Output.TrimEnd('/'))) AssetDatabase.CreateFolder(Root + "/Generated", "FlightReview");
            for (int i = 0; i < filters.Length; i++)
            {
                var filter = filters[i];
                Matrix4x4 toFilter = filter.transform.worldToLocalMatrix * chassis.transform.localToWorldMatrix;
                filter.sharedMesh = BakeInFilterSpace(sources[i], toFilter, Slots[i]);
                var renderer = filter.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = i == 2 || i == 3 ? originalMats[i] : material;
                PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                EditorUtility.SetDirty(filter); EditorUtility.SetDirty(renderer);
            }
            chassis.EngineLeft.position = chassis.transform.TransformPoint(nozzles.leftNozzle);
            chassis.EngineRight.position = chassis.transform.TransformPoint(nozzles.rightNozzle);
            PrefabUtility.RecordPrefabInstancePropertyModifications(chassis.EngineLeft);
            PrefabUtility.RecordPrefabInstancePropertyModifications(chassis.EngineRight);
            // Only the copied review loses its hot-swapping component. Geometry
            // studies, livery sandbox, stock aircraft and missions stay intact.
            if (old) Object.DestroyImmediate(old);
            if (!review) review = flight.Visual.gameObject.AddComponent<LynxEngineReview>();
            review.Configure(flight, boost, stock, chassis, flame, filters);
            EditorUtility.SetDirty(review);
            PrefabUtility.RecordPrefabInstancePropertyModifications(review);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new Exception("ENGINE01: review save failed.");
            Selection.activeGameObject = flight.gameObject;
            Debug.Log("ENGINE01: L5/A2 flight review saved. Play, take off, F6 compares stock/new engine effects.");
        }

        static Mesh BakeInFilterSpace(Mesh source, Matrix4x4 matrix, string slot)
        {
            var verts = source.vertices;
            var tris = source.triangles;
            for (int i = 0; i < verts.Length; i++) verts[i] = matrix.MultiplyPoint3x4(verts[i]);
            if (matrix.determinant < 0f)
                for (int i = 0; i < tris.Length; i += 3)
                { int swap = tris[i+1]; tris[i+1] = tris[i+2]; tris[i+2] = swap; }
            string name = "L5_" + slot + "_FlightUV";
            string path = Output + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh) { RefuseUnimported(path); mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, path); }
            else mesh.Clear();
            mesh.name = name;
            mesh.vertices = verts; mesh.triangles = tris; mesh.uv = source.uv;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }
        static bool Finite(Vector3 v) => !float.IsNaN(v.x) && !float.IsInfinity(v.x) &&
            !float.IsNaN(v.y) && !float.IsInfinity(v.y) && !float.IsNaN(v.z) && !float.IsInfinity(v.z);
        static void RefuseUnimported(string path)
        {
            if (System.IO.File.Exists(path) || System.IO.File.Exists(path + ".meta"))
                throw new Exception("ENGINE01: refusing to overwrite unimported " + path);
        }
        static T Require<T>(string path) where T : Object
        {
            var value = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!value) throw new Exception("ENGINE01: missing " + path + "; run LIVERY03 / LYNX13 installers if needed.");
            return value;
        }
    }
}
