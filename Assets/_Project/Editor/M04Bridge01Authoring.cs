using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // BRIDGE01: scene-neutral visual bridge; local +Z follows the future rail line.
    // LAYOUT02 coordinates are in world units, with the dry terrain at Y=0.
    internal static class M04Bridge01Authoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Mission04_BridgeOperation.unity";
        private const string ArtParent = Root + "Art/Environment/Mission04_BridgeOperation";
        private const string Art = ArtParent + "/BRIDGE01";
        private const string PrefabPath = Root + "Prefabs/Environment/BRIDGE01_RailBridge.prefab";
        private const string ModelPath = Root + "Editor/BRIDGE01_Model.json";
        private const string InstanceName = "BRIDGE01 / railway bridge";
        private static readonly Vector3 Center = new Vector3(1402.1f, 0f, 920.3f);
        private static readonly Quaternion Rotation = Quaternion.Euler(0f, 147.4451f, 0f);
        private static readonly string[] Names = { "Concrete", "ConcreteDark", "Steel", "SteelLight", "Ballast", "Sleepers", "Rails" };
        private static readonly Color32[] Palette = {
            new Color32(133,138,132,255), new Color32(101,109,105,255),
            new Color32(78,94,97,255), new Color32(111,126,125,255),
            new Color32(103,106,99,255), new Color32(79,74,65,255), new Color32(174,178,169,255)
        };

        [Serializable] private sealed class Model { public Part[] parts; }
        [Serializable] private sealed class Part { public string name; public float[] vertices; public int[] indices; }

        [MenuItem("Air Combat/Missions/M04 - Install BRIDGE01 railway bridge")]
        private static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var existing = roots.SingleOrDefault(g => g.name == InstanceName);
            if (existing != null)
            { Selection.activeGameObject = existing; Debug.Log("BRIDGE01 already installed.", existing); return; }
            var environment = roots.SingleOrDefault(g => g.name == "M04 Environment");
            var ground = environment ? environment.transform.Find("M04 - LAYOUT02 riverbed") : null;
            var water = environment ? environment.transform.Find("M04 Water04") : null;
            var groundCollider = ground ? ground.GetComponent<MeshCollider>() : null;
            if (!groundCollider || !groundCollider.sharedMesh || !water || Mathf.Abs(water.position.y + 16f) > .1f)
            { Debug.LogError("BRIDGE01: expected saved M04 LAYOUT02 ground and water; no changes."); return; }

            // Validate actual ground elevations, not just the design diagram.
            // Ends of both approaches must sit on dry land; the abutments must
            // penetrate the banks, and the main span must cross the channel.
            Physics.SyncTransforms();
            if (!ValidateSite(groundCollider, water.position.y, out string error))
            { Debug.LogError("BRIDGE01: " + error + "; no changes."); return; }

            bool createdArt = false, createdPrefab = false;
            GameObject temporary = null, instance = null;
            try
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if (!prefab)
                {
                    if (!AssetDatabase.IsValidFolder(ArtParent) || AssetDatabase.IsValidFolder(Art) ||
                        AssetDatabase.LoadMainAssetAtPath(PrefabPath) != null)
                        throw new InvalidOperationException("BRIDGE01: unexpected output folder or prefab; refusing overwrite.");
                    var data = AssetDatabase.LoadAssetAtPath<TextAsset>(ModelPath);
                    var shader = Shader.Find("Universal Render Pipeline/Lit");
                    if (!data || !shader) throw new InvalidOperationException("BRIDGE01: missing model JSON or URP Lit.");
                    var model = JsonUtility.FromJson<Model>(data.text);
                    if (model == null || model.parts == null || model.parts.Length != Names.Length)
                        throw new InvalidOperationException("BRIDGE01: malformed model.");
                    for (int i = 0; i < Names.Length; i++) ValidatePart(model.parts[i], Names[i]);
                    if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(ArtParent, "BRIDGE01")))
                        throw new InvalidOperationException("BRIDGE01: could not create art folder.");
                    createdArt = true;
                    temporary = new GameObject("BRIDGE01_RailBridge");
                    for (int i = 0; i < Names.Length; i++)
                    {
                        var part = model.parts[i];
                        var mesh = BuildMesh(part);
                        AssetDatabase.CreateAsset(mesh, Art + "/" + part.name + ".asset");
                        var material = new Material(shader) { name = "BRIDGE01_" + part.name };
                        material.SetColor("_BaseColor", Palette[i]);
                        material.SetFloat("_Metallic", 0f);
                        material.SetFloat("_Smoothness", 0f);
                        AssetDatabase.CreateAsset(material, Art + "/" + material.name + ".mat");
                        var node = new GameObject(part.name, typeof(MeshFilter), typeof(MeshRenderer));
                        node.transform.SetParent(temporary.transform, false);
                        node.GetComponent<MeshFilter>().sharedMesh = mesh;
                        node.GetComponent<MeshRenderer>().sharedMaterial = material;
                    }
                    // Future track integration can use these local reference points.
                    foreach (int side in new[] { -1, 1 })
                    {
                        var socket = new GameObject(side < 0 ? "Rail entry A" : "Rail entry B");
                        socket.transform.SetParent(temporary.transform, false);
                        socket.transform.localPosition = new Vector3(0f, .83f, side * 150f);
                    }
                    prefab = PrefabUtility.SaveAsPrefabAsset(temporary, PrefabPath, out bool savedPrefab);
                    createdPrefab = AssetDatabase.LoadMainAssetAtPath(PrefabPath) != null;
                    if (!savedPrefab || !prefab) throw new InvalidOperationException("BRIDGE01: prefab save failed.");
                    Object.DestroyImmediate(temporary); temporary = null;
                    AssetDatabase.SaveAssets();
                }
                instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
                if (!instance) throw new InvalidOperationException("BRIDGE01: scene instantiation failed.");
                instance.name = InstanceName;
                instance.transform.SetPositionAndRotation(Center, Rotation);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                Undo.RegisterCreatedObjectUndo(instance, "Install BRIDGE01 railway bridge");
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("BRIDGE01: scene save failed.");
                Selection.activeGameObject = instance;
                Debug.Log("BRIDGE01 installed at " + Center + "; 208-unit main span, 300-unit railway including approaches. Visual only. Existing flight trial unchanged.", instance);
            }
            catch (Exception ex)
            {
                if (temporary) Object.DestroyImmediate(temporary);
                if (instance) Object.DestroyImmediate(instance);
                if (createdPrefab) AssetDatabase.DeleteAsset(PrefabPath);
                if (createdArt) AssetDatabase.DeleteAsset(Art);
                Debug.LogException(ex);
            }
        }

        private static bool ValidateSite(MeshCollider ground, float waterY, out string error)
        {
            bool Height(float x, float z, out float y)
            {
                Vector3 p = Center + Rotation * new Vector3(x, 0f, z);
                if (ground.Raycast(new Ray(p + Vector3.up * 160f, Vector3.down), out RaycastHit hit, 250f))
                { y = hit.point.y; return true; }
                y = 0f; return false;
            }
            foreach (float z in new[] { -65f, 0f, 65f })
                if (!Height(0f, z, out float y) || y >= waterY - .1f)
                { error = "span is not above river at local Z=" + z; return false; }
            foreach (int sign in new[] { -1, 1 })
            {
                foreach (float x in new[] { -8f, 0f, 8f })
                {
                    if (!Height(x, sign * 106f, out float bankY) || bankY < -17f || bankY > 2.5f)
                    { error = "abutment does not seat in bank on side " + sign; return false; }
                    foreach (float z in new[] { 119f, 144f, 150f })
                        if (!Height(x, sign * z, out float dryY) || Mathf.Abs(dryY) > .6f)
                        { error = "approach is not on level dry terrain on side " + sign; return false; }
                }
            }
            error = null; return true;
        }

        private static void ValidatePart(Part part, string expected)
        {
            if (part == null || part.name != expected || part.vertices == null || part.vertices.Length == 0 ||
                part.vertices.Length % 3 != 0 || part.indices == null || part.indices.Length == 0 || part.indices.Length % 3 != 0 ||
                part.vertices.Any(v => float.IsNaN(v) || float.IsInfinity(v)) ||
                part.indices.Any(i => i < 0 || i >= part.vertices.Length / 3))
                throw new InvalidOperationException("BRIDGE01: invalid mesh part " + expected);
        }

        private static Mesh BuildMesh(Part part)
        {
            var vertices = new Vector3[part.vertices.Length / 3];
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] = new Vector3(part.vertices[i * 3], part.vertices[i * 3 + 1], part.vertices[i * 3 + 2]);
            var mesh = new Mesh { name = "BRIDGE01_" + part.name, vertices = vertices };
            mesh.SetTriangles(part.indices, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
