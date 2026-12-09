using System;
using System.Collections.Generic;
using System.Linq;
using AirCombat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lynx02Study
{
    public static class LynxReviewAuthoring
    {
        private const string Root = "Assets/Experiments/Lynx02";
        private const string SourceScene = "Assets/_Project/Scenes/Polish/Mission01_Landscape_Working.unity";
        private const string ReviewScene = Root + "/Lynx02_Review.unity";
        private const string SourceArt = "Assets/_Project/Art/Aircraft/PF02_Lynx/";
        private static readonly string[] Slots = { "Hull", "Wing", "Dark", "Glass", "Mark" };
        private static readonly string[] Models = { "M4_Revenant", "M3B_Revenant", "M2_Revenant", "L5_Vandal", "L4B_Vandal", "M3A_Revenant" };
        [Serializable] private sealed class Part { public string slot; public float[] vertices; }
        [Serializable] private sealed class Model
        {
            public string name;
            public Part[] parts;
            public bool customNozzles;
            public Vector3 leftNozzle, rightNozzle;
        }

        [MenuItem("Air Combat/Authoring/Phase 01/Lynx02 model review")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Lynx02: finish compilation and exit Play Mode first.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Lynx02: save or discard dirty scenes yourself before installing.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SourceScene) == null)
                throw new InvalidOperationException("Lynx02: saved landscape workbench missing: " + SourceScene);
            // Validate before touching the saved review. Upgrade in place; preserve its GUID.
            var models = Models.Select(LoadModel).ToArray();
            bool exists = AssetDatabase.LoadAssetAtPath<SceneAsset>(ReviewScene) != null;
            if (!exists && !AssetDatabase.CopyAsset(SourceScene, ReviewScene))
                throw new InvalidOperationException("Lynx02: could not copy the workbench.");
            var scene = EditorSceneManager.OpenScene(ReviewScene, OpenSceneMode.Single);
            var players = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<FlightController>(true))
                .Where(f => f.Visual != null && f.Visual.GetComponentInChildren<JetChassis>(true) != null).ToArray();
            if (players.Length != 1)
                throw new InvalidOperationException("Lynx02: expected exactly one player flight chassis, got " + players.Length);
            var player = players[0];
            var chassis = player.Visual.GetComponentInChildren<JetChassis>(true);
            if (!chassis.HasRequiredSockets) throw new InvalidOperationException("Lynx02: incomplete original weapon/engine sockets.");
            var stock = chassis.transform.Find("PF02_Lynx");
            if (stock == null) throw new InvalidOperationException("Lynx02: original PF02_Lynx model missing under chassis.");
            var candidates = stock.GetComponentsInChildren<MeshFilter>(true);
            var filters = Slots.Select(s => FindSlot(candidates, s)).ToArray();
            if (filters.Distinct().Count() != Slots.Length || candidates.Length != Slots.Length)
                throw new InvalidOperationException("Lynx02: stock model no longer has the expected five distinct mesh parts.");
            var review = player.GetComponent<LynxReviewSwitch>();
            if (exists && review == null)
                throw new InvalidOperationException("Lynx02: incomplete review copy; inspect before reinstalling.");
            var original = review != null ? review.GetOriginalMeshes() : filters.Select(f => f.sharedMesh).ToArray();
            if (original == null || original.Length != Slots.Length || original.Any(m => m == null))
                throw new InvalidOperationException("Lynx02: original review mesh bindings missing.");
            var choices = new List<LynxReviewSwitch.Choice> {
                new LynxReviewSwitch.Choice { label = "Original PF02", meshes = original }
            };
            if (!AssetDatabase.IsValidFolder(Root + "/Generated")) AssetDatabase.CreateFolder(Root, "Generated");
            foreach (var model in models)
            {
                var result = new Mesh[Slots.Length];
                int count = 0;
                for (int i = 0; i < Slots.Length; ++i)
                {
                    var data = model.parts.Single(p => p.slot == Slots[i]);
                    // Source vertices are in chassis-local coordinates; preserve the existing
                    // imported filter transforms, including a possible mirrored import axis.
                    Matrix4x4 toFilter = filters[i].transform.worldToLocalMatrix * chassis.transform.localToWorldMatrix;
                    string name = model.name + "_" + Slots[i];
                    var mesh = BuildMesh(name, data, toFilter);
                    count += mesh.vertexCount / 3;
                    result[i] = StoreMesh(mesh, Root + "/Generated/" + name + ".asset");
                }
                choices.Add(new LynxReviewSwitch.Choice {
                    label = model.name.Replace('_', ' '), meshes = result,
                    customNozzles = model.customNozzles,
                    leftNozzle = model.leftNozzle, rightNozzle = model.rightNozzle
                });
                Debug.Log("Lynx02: " + model.name + " / " + count + " triangles, five existing material slots.");
            }
            if (review == null) review = player.gameObject.AddComponent<LynxReviewSwitch>();
            review.Configure(filters, choices.ToArray(), chassis);
            review.Select(0);
            EditorUtility.SetDirty(review);
            PrefabUtility.RecordPrefabInstancePropertyModifications(review);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Lynx02: review scene save failed.");
            Selection.activeGameObject = player.gameObject;
            Debug.Log("Lynx02: installed " + ReviewScene + ". Play and use F6–F12 (no modifier). Original mission and prefabs untouched.");
        }

        private static MeshFilter FindSlot(MeshFilter[] filters, string slot)
        {
            string expected = SourceArt + "PF02_" + slot + ".mat";
            var matches = filters.Where(f => {
                var renderer = f.GetComponent<MeshRenderer>();
                return f.sharedMesh != null && renderer != null && renderer.sharedMaterials.Length == 1 &&
                    AssetDatabase.GetAssetPath(renderer.sharedMaterial) == expected;
            }).ToArray();
            // Some scene instances override the material. The authored OBJ part name is a
            // second stable identifier; never silently bind by arbitrary hierarchy order.
            if (matches.Length != 1) matches = filters.Where(f => {
                var renderer = f.GetComponent<MeshRenderer>();
                return f.sharedMesh != null && renderer != null && renderer.sharedMaterials.Length == 1 &&
                    (f.name == "Lynx_" + slot || f.sharedMesh.name == "Lynx_" + slot ||
                     (f.transform.parent != null && f.transform.parent.name == "Lynx_" + slot));
            }).ToArray();
            if (matches.Length != 1) throw new InvalidOperationException("Lynx02: ambiguous or missing stock part " + slot);
            return matches[0];
        }

        private static Model LoadModel(string name)
        {
            var source = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Models/" + name + ".json");
            if (source == null) throw new InvalidOperationException("Lynx02: missing model " + name);
            var model = JsonUtility.FromJson<Model>(source.text);
            if (model == null || model.name != name || model.parts == null || model.parts.Length != Slots.Length)
                throw new InvalidOperationException("Lynx02: invalid model " + name);
            if (model.customNozzles && (!Finite(model.leftNozzle) || !Finite(model.rightNozzle) ||
                model.leftNozzle.x >= 0f || model.rightNozzle.x <= 0f ||
                model.leftNozzle.z >= 0f || model.rightNozzle.z >= 0f))
                throw new InvalidOperationException("Lynx02: invalid custom nozzle positions " + name);
            foreach (string slot in Slots)
            {
                var matches = model.parts.Where(p => p != null && p.slot == slot).ToArray();
                if (matches.Length != 1 || matches[0].vertices == null || matches[0].vertices.Length == 0 ||
                    matches[0].vertices.Length % 9 != 0 || matches[0].vertices.Any(v => float.IsNaN(v) || float.IsInfinity(v)))
                    throw new InvalidOperationException("Lynx02: invalid geometry " + name + "/" + slot);
            }
            return model;
        }

        private static bool Finite(Vector3 v) =>
            !float.IsNaN(v.x) && !float.IsInfinity(v.x) &&
            !float.IsNaN(v.y) && !float.IsInfinity(v.y) &&
            !float.IsNaN(v.z) && !float.IsInfinity(v.z);

        private static Mesh BuildMesh(string name, Part part, Matrix4x4 transform)
        {
            int n = part.vertices.Length / 3;
            var vertices = new Vector3[n];
            var indices = new int[n];
            bool mirrored = transform.determinant < 0;
            for (int i = 0; i < n; ++i)
            {
                vertices[i] = transform.MultiplyPoint3x4(new Vector3(part.vertices[i*3],part.vertices[i*3+1],part.vertices[i*3+2]));
                indices[i] = i;
            }
            for (int i = 0; i < n; i += 3)
            {
                if (Vector3.Cross(vertices[i+1]-vertices[i],vertices[i+2]-vertices[i]).sqrMagnitude < 1e-10f)
                    throw new InvalidOperationException("Lynx02: degenerate triangle in " + name);
                if (mirrored) { indices[i+1] = i+2; indices[i+2] = i+1; }
            }
            var mesh = new Mesh { name = name, vertices = vertices, triangles = indices };
            // Each triangle has private vertices, producing the same flat-shaded language as PF02.
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh StoreMesh(Mesh mesh, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            EditorUtility.CopySerialized(mesh, existing);
            EditorUtility.SetDirty(existing);
            UnityEngine.Object.DestroyImmediate(mesh);
            return existing;
        }
    }
}
