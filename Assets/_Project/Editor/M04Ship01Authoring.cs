using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // SHIP01: visual-only fictional boat, with local +Z forward and Y=0 waterline.
    internal static class M04Ship01Authoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Mission04_BridgeOperation.unity";
        private const string ArtParent = Root + "Art/Environment/Dominion";
        private const string ArtFolder = ArtParent + "/SHIP01";
        private const string PrefabPath = Root + "Prefabs/Environment/SHIP01_PatrolBoat.prefab";
        private const string InstanceName = "SHIP01 / visual review";
        private const string ModelPath = Root + "Editor/SHIP01_Model.json";

        [Serializable] private sealed class Model { public Part[] parts; }
        [Serializable] private sealed class Part { public string name; public float[] vertices; public Surface[] surfaces; }
        [Serializable] private sealed class Surface { public int material; public int[] indices; }

        private static readonly string[] MaterialNames = { "Hull", "Dark", "Deck", "Armor", "Glass", "Steel", "Pale", "Red", "Safety", "LowerHull" };
        private static readonly Color32[] Palette = {
            new Color32(85, 101, 105, 255), new Color32(45, 54, 59, 255),
            new Color32(143, 148, 137, 255), new Color32(108, 121, 119, 255),
            new Color32(32, 54, 62, 255), new Color32(166, 176, 171, 255),
            new Color32(212, 214, 193, 255), new Color32(147, 62, 48, 255),
            new Color32(205, 166, 67, 255), new Color32(47, 65, 69, 255)
        };

        [MenuItem("Air Combat/Missions/M04 - Install SHIP01 visual")]
        private static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var existing = roots.SingleOrDefault(g => g.name == InstanceName);
            if (existing != null)
            {
                Selection.activeGameObject = existing;
                Debug.Log("SHIP01 already placed; existing scene instance selected."); return;
            }
            var environment = roots.SingleOrDefault(g => g.name == "M04 Environment");
            var water = environment != null ? environment.transform.Find("M04 Water04") : null;
            var filter = water != null ? water.GetComponent<MeshFilter>() : null;
            var session = roots.SelectMany(g => g.GetComponentsInChildren<FlightSession>(true)).SingleOrDefault();
            var player = session != null ? new SerializedObject(session).FindProperty("player")?.objectReferenceValue as JetAssembly : null;
            if (environment == null || environment.transform.Find("M04 - LAYOUT02 riverbed") == null ||
                filter == null || filter.sharedMesh == null || !filter.sharedMesh.isReadable || player == null)
            { Debug.LogError("SHIP01: expected LAYOUT02, readable water mesh and player; nothing changed."); return; }

            // Use the real mesh, not a second approximation of the river. Choose
            // a nearby visual review point along the temporary flight direction.
            var rotation = Quaternion.Euler(0f, 85f, 0f);
            if (!TryReviewPosition(filter, player.transform, rotation, out Vector3 position))
            { Debug.LogError("SHIP01: no water review point found; nothing changed."); return; }

            bool createdArt = false, createdPrefab = false;
            GameObject temporary = null, instance = null;
            try
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if (prefab == null)
                {
                    if (AssetDatabase.IsValidFolder(ArtFolder) || AssetDatabase.LoadMainAssetAtPath(PrefabPath) != null)
                        throw new InvalidOperationException("SHIP01 output already exists without the expected prefab. Refusing to overwrite.");
                    var data = AssetDatabase.LoadAssetAtPath<TextAsset>(ModelPath);
                    var shader = Shader.Find("Universal Render Pipeline/Lit");
                    if (data == null || shader == null) throw new InvalidOperationException("SHIP01 model data or URP Lit shader missing.");
                    var model = JsonUtility.FromJson<Model>(data.text);
                    if (model == null || model.parts == null || model.parts.Length != 10)
                        throw new InvalidOperationException("SHIP01 invalid model data.");
                    if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(ArtParent, "SHIP01")))
                        throw new InvalidOperationException("SHIP01 could not create art folder.");
                    createdArt = true;
                    var materials = new Material[Palette.Length];
                    for (int i = 0; i < Palette.Length; i++)
                    {
                        var mat = new Material(shader) { name = "SHIP01_" + MaterialNames[i] };
                        mat.SetColor("_BaseColor", Palette[i]);
                        mat.SetFloat("_Metallic", 0f);
                        mat.SetFloat("_Smoothness", i == 4 ? .12f : 0f);
                        AssetDatabase.CreateAsset(mat, ArtFolder + "/" + mat.name + ".mat");
                        materials[i] = mat;
                    }
                    temporary = new GameObject("SHIP01_PatrolBoat");
                    foreach (var part in model.parts)
                    {
                        var mesh = BuildMesh(part);
                        AssetDatabase.CreateAsset(mesh, ArtFolder + "/" + part.name.Replace(' ', '_') + ".asset");
                        var go = new GameObject(part.name, typeof(MeshFilter), typeof(MeshRenderer));
                        go.transform.SetParent(temporary.transform, false);
                        go.GetComponent<MeshFilter>().sharedMesh = mesh;
                        var renderer = go.GetComponent<MeshRenderer>();
                        renderer.sharedMaterials = part.surfaces.Select(s => materials[s.material]).ToArray();
                        renderer.receiveShadows = true;
                    }
                    prefab = PrefabUtility.SaveAsPrefabAsset(temporary, PrefabPath);
                    createdPrefab = AssetDatabase.LoadMainAssetAtPath(PrefabPath) != null;
                    if (prefab == null) throw new InvalidOperationException("SHIP01 prefab save failed.");
                    UnityEngine.Object.DestroyImmediate(temporary); temporary = null;
                    AssetDatabase.SaveAssets();
                }
                instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
                if (instance == null) throw new InvalidOperationException("SHIP01 prefab instantiation failed.");
                instance.name = InstanceName;
                instance.transform.SetPositionAndRotation(position, rotation);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                Undo.RegisterCreatedObjectUndo(instance, "Place SHIP01 visual review");
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("SHIP01 scene save failed.");
                Selection.activeGameObject = instance;
                Debug.Log($"SHIP01 placed at {position}; 18 x 7.4 units, waterline at local Y0. Visual only. Play from unchanged Lynx spawn.", instance);
            }
            catch (Exception ex)
            {
                if (temporary != null) UnityEngine.Object.DestroyImmediate(temporary);
                if (instance != null) UnityEngine.Object.DestroyImmediate(instance);
                if (createdPrefab) AssetDatabase.DeleteAsset(PrefabPath);
                if (createdArt) AssetDatabase.DeleteAsset(ArtFolder);
                Debug.LogException(ex);
            }
        }

        private static Mesh BuildMesh(Part part)
        {
            if (part.vertices == null || part.vertices.Length % 3 != 0 || part.surfaces == null)
                throw new InvalidOperationException("SHIP01 invalid mesh: " + part.name);
            var vertices = new Vector3[part.vertices.Length / 3];
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] = new Vector3(part.vertices[i*3], part.vertices[i*3+1], part.vertices[i*3+2]);
            var mesh = new Mesh { name = part.name, vertices = vertices, subMeshCount = part.surfaces.Length };
            for (int i = 0; i < part.surfaces.Length; i++)
            {
                var s = part.surfaces[i];
                if (s.material < 0 || s.material >= Palette.Length || s.indices == null || s.indices.Length % 3 != 0 ||
                    s.indices.Any(k => k < 0 || k >= vertices.Length))
                    throw new InvalidOperationException("SHIP01 invalid surface: " + part.name);
                mesh.SetTriangles(s.indices, i, false);
            }
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        private static bool TryReviewPosition(MeshFilter water, Transform player, Quaternion rotation, out Vector3 position)
        {
            var mesh = water.sharedMesh;
            var points = mesh.vertices.Select(water.transform.TransformPoint).ToArray();
            var triangles = mesh.triangles;
            var forward = Vector3.ProjectOnPlane(player.forward, Vector3.up).normalized;
            // All corners of an expanded footprint must be inside the water.
            var corners = new List<Vector3> { Vector3.zero };
            foreach (float x in new[] {-9f, 0f, 9f})
                foreach (float z in new[] {-14f, 0f, 14f})
                    corners.Add(rotation * new Vector3(x, 0f, z));
            for (float distance = 80f; distance <= 700f; distance += 5f)
            {
                var center = player.position + forward * distance;
                center.y = water.transform.position.y;
                if (!corners.All(c => InWater(center + c))) continue;
                position = center; return true;
            }
            position = default; return false;

            bool InWater(Vector3 p)
            {
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    var a = points[triangles[i]]; var b = points[triangles[i+1]]; var c = points[triangles[i+2]];
                    float u = Cross(a, b, p), v = Cross(b, c, p), w = Cross(c, a, p);
                    if ((u >= -.001f && v >= -.001f && w >= -.001f) ||
                        (u <= .001f && v <= .001f && w <= .001f)) return true;
                }
                return false;
            }
            float Cross(Vector3 a, Vector3 b, Vector3 c) => (b.x-a.x)*(c.z-a.z) - (b.z-a.z)*(c.x-a.x);
        }
    }
}
