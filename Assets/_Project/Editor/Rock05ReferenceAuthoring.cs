using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Imports finished Blender art only. Never builds mountain geometry in Unity.
    public static class Rock05ReferenceAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string Source = Root + "Scenes/Sandboxes/RockCanyonLoopSandbox.unity";
        private const string Destination = Root + "Scenes/Sandboxes/Rock05ReferenceSandbox.unity";
        private const string Art = Root + "Art/Environment/Rock05Reference";
        private const string Model = Art + "/ROCK05_Reference.fbx";
        private const string Materials = Art + "/FlightMaterials";
        private static readonly Dictionary<string,string> Palette = new Dictionary<string,string>
        {
            {"Grass", "#415D39"}, {"GrassDark", "#344B31"}, {"Rock", "#625C57"},
            {"RockWarm", "#76695A"}, {"Snow", "#B9D2DA"}, {"Bark", "#69583E"},
            {"Needles", "#759F63"}, {"NeedlesDark", "#56804E"}
        };
        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("ROCK05: missing " + path);
            return asset;
        }

        [MenuItem("Air Combat/Authoring/Rocks/ROCK05 - Blender reference fly-around")]
        public static void Install()
        {
            Scene initial = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                SceneManager.sceneCount != 1 || !initial.IsValid() || !initial.isLoaded || initial.isDirty || string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("ROCK05: open one clean saved Edit Mode scene after compiling and importing the FBX.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination))
            {
                EditorSceneManager.OpenScene(Destination, OpenSceneMode.Single);
                return;
            }
            if (AssetDatabase.IsValidFolder(Materials) || Directory.Exists(Materials) || File.Exists(Destination) || File.Exists(Destination + ".meta"))
                throw new InvalidOperationException("ROCK05: unexpected partial output. Inspect before deleting anything.");
            Require<SceneAsset>(Source); Require<GameObject>(Model);
            string previous = initial.path;
            Scene scene = default;
            bool copied = false, madeMaterials = false, saved = false;
            try
            {
                if (!AssetDatabase.CopyAsset(Source, Destination)) throw new InvalidOperationException("ROCK05: scene copy failed.");
                copied = true;
                scene = EditorSceneManager.OpenScene(Destination, OpenSceneMode.Single);
                if (!scene.IsValid() || !scene.isLoaded || SceneManager.GetActiveScene() != scene || SceneManager.sceneCount != 1)
                    throw new InvalidOperationException("ROCK05: copied scene not active.");
                var roots = scene.GetRootGameObjects();
                var oldEncounter = roots.Select(r => r.GetComponent<RockCanyonLoopFlight>()).Single(r => r);
                var session = oldEncounter.GetComponent<FlightSession>();
                var player = roots.Select(r => r.GetComponent<JetAssembly>()).Single(r => r);
                var rig = roots.Select(r => r.GetComponent<CombatCameraRig>()).Single(r => r);
                var hud = roots.Select(r => r.GetComponent<CombatHud>()).Single(r => r);
                var oldInner = roots.Single(r => r.name == "Inner ridge");
                var oldOuter = roots.Single(r => r.name == "Outer ridge");
                var oldGuide = roots.Single(r => r.name == "Optional flight-plane guide (G)");
                var floor = roots.Single(r => r.name == "Isolated Locked meadow");
                if (!session || !player || !rig || !hud || !RenderSettings.sun || !floor.GetComponent<MeshRenderer>() ||
                    !oldInner.GetComponent<RadarTerrainObstacle>() || !oldOuter.GetComponent<RadarTerrainObstacle>())
                    throw new InvalidOperationException("ROCK05: unexpected flight template.");
                var art = (GameObject)PrefabUtility.InstantiatePrefab(Require<GameObject>(Model), scene);
                if (!art) throw new InvalidOperationException("ROCK05: FBX instantiation failed.");
                art.name = "ROCK05 reference massif (Blender FBX)";
                var renderers = art.GetComponentsInChildren<MeshRenderer>(true);
                var parts = new Dictionary<string,MeshRenderer>();
                foreach (var renderer in renderers)
                {
                    const string prefix = "ROCK05_";
                    string name = renderer.gameObject.name;
                    if (!name.StartsWith(prefix, StringComparison.Ordinal))
                        throw new InvalidOperationException("ROCK05: unexpected FBX part " + name);
                    string key = name.Substring(prefix.Length);
                    var filter = renderer.GetComponent<MeshFilter>();
                    if (!Palette.ContainsKey(key) || parts.ContainsKey(key) || !filter || !filter.sharedMesh || filter.sharedMesh.subMeshCount != 1)
                        throw new InvalidOperationException("ROCK05: invalid FBX material partition " + name);
                    parts.Add(key, renderer);
                }
                if (!parts.ContainsKey("Rock") || !parts.ContainsKey("Grass") || !parts.ContainsKey("Snow") || !parts.ContainsKey("Needles"))
                    throw new InvalidOperationException("ROCK05: incomplete imported composition.");
                Bounds combined = renderers[0].bounds;
                foreach (var r in renderers) combined.Encapsulate(r.bounds);
                if (combined.size.x < 1150 || combined.size.x > 1290 || combined.size.y < 290 || combined.size.y > 330 ||
                    combined.size.z < 780 || combined.size.z > 890)
                    throw new InvalidOperationException($"ROCK05: FBX scale/axis mismatch {combined}. Expected roughly 1220 x 313 x 830.");
                // Ensure the crown is north of the meadow in our fixed-camera world.
                if (parts["Snow"].bounds.center.z < 0)
                {
                    art.transform.rotation = Quaternion.Euler(0, 180, 0) * art.transform.rotation;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(art.transform);
                }
                if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(Art, "FlightMaterials")))
                    throw new InvalidOperationException("ROCK05: material folder creation failed.");
                madeMaterials = true;
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader) throw new InvalidOperationException("ROCK05: production URP Lit not found.");
                var mats = new Dictionary<string,Material>();
                foreach (var pair in Palette)
                {
                    if (!ColorUtility.TryParseHtmlString(pair.Value, out Color color)) throw new InvalidOperationException("ROCK05: invalid color.");
                    var mat = new Material(shader) {name = "ROCK05 " + pair.Key};
                    mat.SetColor("_BaseColor", color); mat.SetFloat("_Metallic", 0); mat.SetFloat("_Smoothness", 0.05f);
                    AssetDatabase.CreateAsset(mat, Materials + "/" + pair.Key + ".mat"); mats.Add(pair.Key, mat);
                }
                foreach (var pair in parts)
                {
                    pair.Value.sharedMaterial = mats[pair.Key];
                    PrefabUtility.RecordPrefabInstancePropertyModifications(pair.Value);
                }
                // Match the flat surrounding meadow to the outer margin, without touching shared assets.
                floor.GetComponent<MeshRenderer>().sharedMaterial = mats["Grass"];
                // Delete only the copied canyon-specific objects. Keep the saved shared flight rig.
                Object.DestroyImmediate(oldEncounter);
                Object.DestroyImmediate(oldInner); Object.DestroyImmediate(oldOuter); Object.DestroyImmediate(oldGuide);
                session.gameObject.name = "ROCK05 free flight";
                session.gameObject.AddComponent<Rock05ReferenceFlight>();
                var start = new Vector3(-430, 78, -220);
                player.transform.SetPositionAndRotation(start, Quaternion.LookRotation(Vector3.right, Vector3.up));
                rig.transform.position = start + Vector3.up * 244f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(rig.transform);
                session.Configure(player, rig, 2000f);
                session.ConfigureHud(hud, Array.Empty<RadarAirContact>(), false);
                EditorUtility.SetDirty(session);
                if (scene.GetRootGameObjects().Any(r => r.GetComponentsInChildren<RadarTerrainObstacle>(true).Length != 0))
                    throw new InvalidOperationException("ROCK05: unexpected old obstacle in visual study.");
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.MarkSceneDirty(scene) || !EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("ROCK05: scene save failed.");
                saved = true;
                Selection.activeGameObject = art;
                Debug.Log($"ROCK05: imported {parts.Count} Blender mesh parts, bounds {combined.size}; Play to fly around at Y78, A/D W S, R reset. No rock collisions.");
            }
            catch
            {
                if (!saved)
                {
                    if (scene.IsValid() && scene.isLoaded && SceneManager.GetActiveScene() == scene) EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
                    if (copied) AssetDatabase.DeleteAsset(Destination);
                    if (madeMaterials) AssetDatabase.DeleteAsset(Materials);
                }
                throw;
            }
        }
    }
}
