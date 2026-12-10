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
    public static class Rock05CHybridAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string Source = Root + "Scenes/Sandboxes/Rock05ReferenceSandbox.unity";
        private const string Destination = Root + "Scenes/Sandboxes/Rock05CHybridSandbox.unity";
        private const string OldArt = Root + "Art/Environment/Rock05Reference";
        private const string OldModel = OldArt + "/ROCK05_Reference.fbx";
        private const string NewModel = Root + "Art/Environment/Rock05CHybrid/ROCK05C_Hybrid.fbx";
        private static readonly string[] Slots = { "Grass", "GrassDark", "Rock", "RockWarm", "Snow", "Bark", "Needles", "NeedlesDark" };

        private static T Require<T>(string path) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!a) throw new InvalidOperationException("ROCK05C: missing " + path);
            return a;
        }
        private static void Normalize(GameObject root, GameObject model, string prefix, Dictionary<string, Material> palette)
        {
            root.SetActive(true);
            root.transform.SetPositionAndRotation(Vector3.zero, model.transform.rotation);
            root.transform.localScale = model.transform.localScale;
            var parts = new Dictionary<string, MeshRenderer>();
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                string name = renderer.gameObject.name;
                if (!name.StartsWith(prefix, StringComparison.Ordinal)) throw new InvalidOperationException("ROCK05C: unexpected part " + name);
                string slot = name.Substring(prefix.Length);
                var mesh = renderer.GetComponent<MeshFilter>();
                if (!palette.ContainsKey(slot) || parts.ContainsKey(slot) || !mesh || !mesh.sharedMesh || mesh.sharedMesh.subMeshCount != 1)
                    throw new InvalidOperationException("ROCK05C: invalid FBX partition " + name);
                parts.Add(slot, renderer);
                renderer.sharedMaterial = palette[slot];
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            foreach (string required in new[]{ "Rock", "Snow", "Grass", "Needles" })
                if (!parts.ContainsKey(required)) throw new InvalidOperationException("ROCK05C: missing " + required);
            Bounds bounds = parts.Values.First().bounds;
            foreach (var part in parts.Values) bounds.Encapsulate(part.bounds);
            if (bounds.size.x < 1150 || bounds.size.x > 1290 || bounds.size.y < 290 || bounds.size.y > 330 || bounds.size.z < 780 || bounds.size.z > 890)
                throw new InvalidOperationException("ROCK05C: full-scale FBX bounds mismatch " + bounds.size);
            if (parts["Snow"].bounds.center.z < 0)
                root.transform.rotation = Quaternion.Euler(0,180,0) * root.transform.rotation;
            PrefabUtility.RecordPrefabInstancePropertyModifications(root.transform);
        }

        [MenuItem("Air Combat/Authoring/Rocks/ROCK05C - Hybrid comparison")]
        public static void Install()
        {
            var initial = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                SceneManager.sceneCount != 1 || !initial.IsValid() || !initial.isLoaded || initial.isDirty || string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException($"ROCK05C: requires clean saved Edit Mode. Playing={EditorApplication.isPlayingOrWillChangePlaymode}, Compiling={EditorApplication.isCompiling}, Updating={EditorApplication.isUpdating}, SceneCount={SceneManager.sceneCount}, Valid={initial.IsValid()}, Loaded={initial.isLoaded}, Dirty={initial.isDirty}, Path={initial.path}");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination))
            { EditorSceneManager.OpenScene(Destination, OpenSceneMode.Single); return; }
            if (File.Exists(Destination) || File.Exists(Destination + ".meta")) throw new InvalidOperationException("ROCK05C: partial scene exists.");
            Require<SceneAsset>(Source); Require<GameObject>(OldModel); Require<GameObject>(NewModel);
            foreach (string slot in Slots) Require<Material>(OldArt + "/FlightMaterials/" + slot + ".mat");
            string previous = initial.path; Scene scene = default; bool copied = false, saved = false;
            try
            {
                if (!AssetDatabase.CopyAsset(Source, Destination)) throw new InvalidOperationException("ROCK05C: scene copy failed.");
                copied = true; scene = EditorSceneManager.OpenScene(Destination, OpenSceneMode.Single);
                if (!scene.IsValid() || !scene.isLoaded || SceneManager.GetActiveScene() != scene || SceneManager.sceneCount != 1)
                    throw new InvalidOperationException("ROCK05C: destination not active.");
                var roots = scene.GetRootGameObjects();
                var session = roots.Select(r=>r.GetComponent<FlightSession>()).Single(r=>r);
                var player = roots.Select(r=>r.GetComponent<JetAssembly>()).Single(r=>r);
                var rig = roots.Select(r=>r.GetComponent<CombatCameraRig>()).Single(r=>r);
                var hud = roots.Select(r=>r.GetComponent<CombatHud>()).Single(r=>r);
                var original = roots.Single(r=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(r)==OldModel);
                if (!session.GetComponent<Rock05ReferenceFlight>() || !RenderSettings.sun || roots.Any(r=>r.GetComponentsInChildren<RadarTerrainObstacle>(true).Length!=0))
                    throw new InvalidOperationException("ROCK05C: unexpected reference flight template.");
                var palette = Slots.ToDictionary(s=>s,s=>Require<Material>(OldArt + "/FlightMaterials/" + s + ".mat"));
                var oldModel = Require<GameObject>(OldModel);
                var newModel = Require<GameObject>(NewModel);
                var refined = (GameObject)PrefabUtility.InstantiatePrefab(newModel, scene);
                if (!refined) throw new InvalidOperationException("ROCK05C: FBX instance failed.");
                Normalize(original,oldModel,"ROCK05_",palette);
                Normalize(refined,newModel,"ROCK05C_",palette);
                original.name = "ROCK05 original (comparison)";
                refined.name = "ROCK05C hybrid massif";
                PrefabUtility.RecordPrefabInstancePropertyModifications(original);
                PrefabUtility.RecordPrefabInstancePropertyModifications(refined);
                var review = session.gameObject.AddComponent<Rock05CReview>();
                review.Configure(original.transform,refined.transform);
                foreach (var model in new[]{original,refined})
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(model);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
                }
                // Shared approach across the three anchored scales. Flight physics,
                // camera projection and all prefab settings remain the original ones.
                Vector3 start = new Vector3(-230,78,-160);
                player.transform.SetPositionAndRotation(start, Quaternion.LookRotation(Vector3.right,Vector3.up));
                rig.transform.position = start + Vector3.up*244f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(rig.transform);
                session.Configure(player,rig,2000f);
                session.ConfigureHud(hud,Array.Empty<RadarAirContact>(),false);
                EditorUtility.SetDirty(session); EditorUtility.SetDirty(review);
                if (!EditorSceneManager.MarkSceneDirty(scene) || !EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("ROCK05C: save failed.");
                saved = true; Selection.activeGameObject = refined;
                Debug.Log("ROCK05C: 1 x0.3 / 2 x0.5 / 3 x1.0, B original/refined, R restart. Same palette and camera, no contact.");
            }
            catch
            {
                if (!saved)
                {
                    if (scene.IsValid() && scene.isLoaded && SceneManager.GetActiveScene()==scene) EditorSceneManager.OpenScene(previous,OpenSceneMode.Single);
                    if (copied) AssetDatabase.DeleteAsset(Destination);
                }
                throw;
            }
        }
    }
}
