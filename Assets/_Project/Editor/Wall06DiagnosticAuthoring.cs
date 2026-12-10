using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    public static class Wall06DiagnosticAuthoring
    {
        private const string Source = "Assets/_Project/Scenes/Sandboxes/Wall06ECleanShoulderSandbox.unity";
        private const string Destination = "Assets/_Project/Scenes/Sandboxes/Wall06FVisualDiagnosticSandbox.unity";

        [MenuItem("Air Combat/Authoring/Rocks/WALL06F - Visual diagnostic")]
        public static void Install()
        {
            var initial = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                SceneManager.sceneCount != 1 || !initial.IsValid() || !initial.isLoaded || initial.isDirty || string.IsNullOrEmpty(initial.path))
                throw new InvalidOperationException("WALL06F: requires one clean saved Edit Mode scene.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Destination))
            { EditorSceneManager.OpenScene(Destination, OpenSceneMode.Single); return; }
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Source) || File.Exists(Destination) || File.Exists(Destination + ".meta"))
                throw new InvalidOperationException("WALL06F: missing saved WALL06E or partial output.");
            string previous = initial.path;
            bool copied = false, saved = false;
            Scene scene = default;
            try
            {
                if (!AssetDatabase.CopyAsset(Source, Destination)) throw new InvalidOperationException("WALL06F: copy failed.");
                copied = true;
                scene = EditorSceneManager.OpenScene(Destination, OpenSceneMode.Single);
                var roots = scene.GetRootGameObjects();
                var root = roots.Single(r => r.name == "WALL06E - Short ramp clean shoulder");
                var front = root.transform.Cast<Transform>().Single(t => t.name == "01 Front cliff / south");
                var group = root.transform.Cast<Transform>().Single(t => t.name == "04 Front seam infill / local bridges");
                var rocks = root.GetComponentsInChildren<RadarTerrainObstacle>(true);
                var filters = rocks.SelectMany(r => r.GetComponentsInChildren<MeshFilter>(true)).ToArray();
                if (rocks.Length != 28 || filters.Length != 28 || filters.Distinct().Count() != 28 ||
                    rocks.Any(r => !r.isActiveAndEnabled) || filters.Any(f => !f.sharedMesh || !f.sharedMesh.isReadable))
                    throw new InvalidOperationException("WALL06F: expected 28 active WALL06E bodies.");
                var renderers = filters.Select(f => f.GetComponent<MeshRenderer>()).ToArray();
                if (renderers.Any(r => !r || !r.enabled) || renderers.Distinct().Count() != 28)
                    throw new InvalidOperationException("WALL06F: unexpected renderer layout.");
                var body = front.GetComponentsInChildren<MeshFilter>(true).Single(f => f.sharedMesh && f.sharedMesh.name == "WALL06E_Front_04_05_06_CleanShoulder");
                var renderer = body.GetComponent<MeshRenderer>();
                if (!renderer || body.sharedMesh.subMeshCount != 4 || renderer.sharedMaterials.Length != 4 || renderer.sharedMaterials.Any(m => !m))
                    throw new InvalidOperationException("WALL06F: unexpected unified material layout.");
                var bridgeFilters = group.GetComponentsInChildren<MeshFilter>(true);
                if (bridgeFilters.Length != 5) throw new InvalidOperationException("WALL06F: expected five retained seam bridges.");
                var bridges = new[] {"WALL04_Seam_03", "WALL04_Seam_04", "WALL04_Seam_05"}
                    .Select(n => bridgeFilters.Single(f => f.sharedMesh && f.sharedMesh.name == n).GetComponent<MeshRenderer>()).ToArray();
                if (bridges.Any(r => !r || !renderers.Contains(r))) throw new InvalidOperationException("WALL06F: unexpected bridge renderer ownership.");
                var snapshot = root.GetComponent<WallRadarSnapshot>();
                if (!snapshot || !snapshot.enabled) throw new InvalidOperationException("WALL06F: missing saved radar snapshot.");
                var flight = roots.Select(r => r.GetComponent<Wall01Flight>()).Single(r => r);
                var diagnostic = root.AddComponent<Wall06VisualDiagnostic>();
                diagnostic.Configure(renderer, bridges, renderers);
                EditorUtility.SetDirty(diagnostic);
                flight.ConfigureReviewName("WALL06F / BASELINE 06E");
                EditorUtility.SetDirty(flight);
                // No mesh, material, transform, obstacle or cache changes. The
                // copied snapshot's serialized scene-local references are remapped by Unity.
                if (!EditorSceneManager.MarkSceneDirty(scene) || !EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("WALL06F: scene save failed.");
                saved = true;
                Selection.activeGameObject = root;
                Debug.Log("WALL06F: diagnostic scene saved. Play: F6 hide bridge visuals, F7 uniform mesa material, F8 disable massif shadow casting, F9 restore. Baseline 06E untouched.", diagnostic);
            }
            catch
            {
                if (!saved)
                {
                    if (scene.IsValid() && scene.isLoaded && SceneManager.GetActiveScene() == scene)
                        EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
                    if (copied) AssetDatabase.DeleteAsset(Destination);
                }
                throw;
            }
        }
    }
}
