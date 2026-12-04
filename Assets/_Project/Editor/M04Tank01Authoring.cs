using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Visual review only. No target, collider, projectile or mission logic.
    internal static class M04Tank01Authoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Mission04_BridgeOperation.unity";
        private const string ArtParent = Root + "Art/Environment/Mission04_BridgeOperation";
        private const string Art = ArtParent + "/TANK01";
        private const string PrefabPath = Root + "Prefabs/Environment/TANK01_DominionPrototype.prefab";
        private const string ModelPath = Root + "Editor/TANK01_Model.json";
        private const string ReviewName = "TANK01 / visual review";
        private static readonly string[] Names = { "Hull_Olive", "Hull_Skirt", "Hull_Tracks", "Hull_Wheels", "Hull_Marks", "Hull_Detail", "Turret_Olive", "Turret_Light", "Turret_Detail", "Turret_Marks" };
        private static readonly Color32[] Palette = { new Color32(91,101,91,255), new Color32(65,75,69,255), new Color32(38,42,43,255), new Color32(100,109,98,255), new Color32(188,63,51,255), new Color32(43,54,56,255), new Color32(91,101,91,255), new Color32(125,133,117,255), new Color32(43,54,56,255), new Color32(188,63,51,255) };
        [Serializable] private sealed class Model { public Part[] parts; }
        [Serializable] private sealed class Part { public string name; public float[] vertices; public int[] indices; }

        [MenuItem("Air Combat/Missions/M04 - Install TANK01 visual review")]
        private static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var review = roots.SingleOrDefault(r => r.name == ReviewName);
            if (review) { Selection.activeGameObject = review; return; }
            var player = roots.SelectMany(r => r.GetComponentsInChildren<JetAssembly>(true))
                .SingleOrDefault(j => j.GetComponent<MissionCheats>() != null);
            var env = roots.SingleOrDefault(r => r.name == "M04 Environment");
            var ground = env ? env.transform.Find("M04 - LAYOUT02 riverbed")?.GetComponent<MeshCollider>() : null;
            if (!player || !ground) { Debug.LogError("TANK01: missing saved M04 player or terrain."); return; }
            Physics.SyncTransforms();
            Vector3 position = player.transform.position + player.transform.right * 20f + player.transform.forward * 3f;
            if (!ground.Raycast(new Ray(new Vector3(position.x,150f,position.z), Vector3.down), out RaycastHit hit, 250f) || Mathf.Abs(hit.point.y) > .6f)
            { Debug.LogError("TANK01: review site not on dry level terrain."); return; }
            // Decorative preview stands next to Lynx; no collision or combat registration.
            position.y = hit.point.y;
            // Validate the entire visual footprint on the existing terrain before saving.
            Quaternion rotation = Quaternion.Euler(0f, player.transform.eulerAngles.y, 0f);
            foreach (float x in new[] {-2.2f, 0f, 2.2f})
            foreach (float z in new[] {-3.7f, 0f, 5.6f})
            {
                Vector3 sample = position + rotation * new Vector3(x, 0f, z);
                if (!ground.Raycast(new Ray(sample + Vector3.up * 150f, Vector3.down), out RaycastHit footprint, 250f) || Mathf.Abs(footprint.point.y-position.y) > .3f)
                { Debug.LogError("TANK01: uneven review site; no changes."); return; }
            }
            bool createdArt = false, createdPrefab = false;
            GameObject temporary = null, instance = null;
            try
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if (!prefab)
                {
                    if (!AssetDatabase.IsValidFolder(ArtParent) || AssetDatabase.IsValidFolder(Art) || AssetDatabase.LoadMainAssetAtPath(PrefabPath))
                        throw new InvalidOperationException("TANK01: unexpected output folder or prefab; no overwrite.");
                    var data = AssetDatabase.LoadAssetAtPath<TextAsset>(ModelPath);
                    var shader = Shader.Find("Universal Render Pipeline/Lit");
                    if (!data || !shader) throw new InvalidOperationException("TANK01: missing mesh JSON or URP Lit.");
                    var model = JsonUtility.FromJson<Model>(data.text);
                    if (model == null || model.parts == null || model.parts.Length != Names.Length)
                        throw new InvalidOperationException("TANK01: invalid model.");
                    for (int i = 0; i < Names.Length; i++) ValidatePart(model.parts[i], Names[i]);
                    if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(ArtParent, "TANK01")))
                        throw new InvalidOperationException("TANK01: art folder creation failed.");
                    createdArt = true;
                    temporary = new GameObject("TANK01_DominionPrototype");
                    var visual = new GameObject("Visual"); visual.transform.SetParent(temporary.transform, false);
                    var turret = new GameObject("Turret"); turret.transform.SetParent(visual.transform, false);
                    for (int i = 0; i < Names.Length; i++)
                    {
                        var part = model.parts[i]; var vertices = new Vector3[part.vertices.Length / 3];
                        for (int v = 0; v < vertices.Length; v++)
                            vertices[v] = new Vector3(part.vertices[3*v], part.vertices[3*v+1], part.vertices[3*v+2]);
                        var mesh = new Mesh { name = "TANK01_" + part.name, vertices = vertices };
                        mesh.SetTriangles(part.indices, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
                        AssetDatabase.CreateAsset(mesh, Art + "/" + mesh.name + ".asset");
                        var material = new Material(shader) { name = "TANK01_" + part.name };
                        material.SetColor("_BaseColor", Palette[i]); material.SetFloat("_Metallic", 0f); material.SetFloat("_Smoothness", .04f);
                        AssetDatabase.CreateAsset(material, Art + "/" + material.name + ".mat");
                        var node = new GameObject(part.name, typeof(MeshFilter), typeof(MeshRenderer));
                        node.transform.SetParent(part.name.StartsWith("Turret_", StringComparison.Ordinal) ? turret.transform : visual.transform, false);
                        node.GetComponent<MeshFilter>().sharedMesh = mesh;
                        node.GetComponent<MeshRenderer>().sharedMaterial = material;
                    }
                    prefab = PrefabUtility.SaveAsPrefabAsset(temporary, PrefabPath, out bool saved);
                    createdPrefab = AssetDatabase.LoadMainAssetAtPath(PrefabPath) != null;
                    if (!saved || !prefab) throw new InvalidOperationException("TANK01: prefab save failed.");
                    Object.DestroyImmediate(temporary); temporary = null; AssetDatabase.SaveAssets();
                }
                instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
                if (!instance) throw new InvalidOperationException("TANK01: review creation failed.");
                instance.name = ReviewName;
                instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f,player.transform.eulerAngles.y,0f));
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                Undo.RegisterCreatedObjectUndo(instance, "TANK01 visual review");
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("TANK01: scene save failed.");
                Selection.activeGameObject = instance;
                Debug.Log("TANK01: visual prefab and review installed. Compare with Lynx before takeoff; no gameplay changes.", instance);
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
        private static void ValidatePart(Part p, string name)
        {
            if (p == null || p.name != name || p.vertices == null || p.vertices.Length == 0 || p.vertices.Length % 3 != 0 ||
                p.indices == null || p.indices.Length == 0 || p.indices.Length % 3 != 0 ||
                p.vertices.Any(v => float.IsNaN(v) || float.IsInfinity(v)) || p.indices.Any(i => i < 0 || i >= p.vertices.Length/3))
                throw new InvalidOperationException("TANK01: invalid part " + name);
        }
    }
}
