using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    public static class Wall04RadarAuthoring
    {
        private const string Path = "Assets/_Project/Scenes/Sandboxes/Wall04SeamSandbox.unity";
        private const float Y = 78f;
        [MenuItem("Air Combat/Authoring/Rocks/WALL04R - Bake radar union")]
        public static void Bake()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                SceneManager.sceneCount != 1 || !scene.IsValid() || !scene.isLoaded || scene.isDirty || string.IsNullOrEmpty(scene.path))
                throw new InvalidOperationException("WALL04R: requires one clean saved Edit Mode scene.");
            if (scene.path != Path)
            {
                if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Path)) throw new InvalidOperationException("WALL04R: install WALL04 first.");
                scene = EditorSceneManager.OpenScene(Path, OpenSceneMode.Single);
            }
            var roots = scene.GetRootGameObjects();
            var massif = roots.Single(r => r.name.StartsWith("WALL04 - Local seam infill", StringComparison.Ordinal));
            var rocks = roots.SelectMany(r => r.GetComponentsInChildren<RadarTerrainObstacle>())
                .Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
            if (rocks.Length < 26 || rocks.Length > 33 || rocks.Any(r => !r.transform.IsChildOf(massif.transform)))
                throw new InvalidOperationException("WALL04R: unexpected WALL04 obstacle ownership/count.");
            var filters = rocks.SelectMany(r => r.GetComponentsInChildren<MeshFilter>()).ToArray();
            if (filters.Length != rocks.Length || filters.Distinct().Count() != filters.Length ||
                filters.Any(f => !f.sharedMesh || !f.sharedMesh.isReadable || !EditorUtility.IsPersistent(f.sharedMesh)))
                throw new InvalidOperationException("WALL04R: expected one readable persistent mesh per obstacle.");
            var watch = System.Diagnostics.Stopwatch.StartNew();
            if (!TerrainSectionUnion.TryBakeForAuthoring(scene, Y, out var edges, out var fill, out int count) ||
                count != rocks.Length || edges.Length == 0 || edges.Length % 2 != 0 || fill.Length == 0 || fill.Length % 3 != 0 ||
                edges.Concat(fill).Any(p => float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsInfinity(p.x) || float.IsInfinity(p.y)))
                throw new InvalidOperationException("WALL04R: union bake failed; existing scene remains unchanged.");
            watch.Stop();
            var snapshots = roots.SelectMany(r => r.GetComponentsInChildren<WallRadarSnapshot>(true)).ToArray();
            if (snapshots.Length > 1 || (snapshots.Length == 1 && snapshots[0].gameObject != massif))
                throw new InvalidOperationException("WALL04R: unexpected existing snapshot.");
            var snapshot = snapshots.Length == 1 ? snapshots[0] : Undo.AddComponent<WallRadarSnapshot>(massif);
            Undo.RecordObject(snapshot, "Bake WALL04 radar union");
            snapshot.Configure(Y, edges, fill, rocks, filters);
            snapshot.enabled = true;
            EditorUtility.SetDirty(snapshot);
            if (!EditorSceneManager.MarkSceneDirty(scene) || !EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("WALL04R: save failed; inspect unsaved scene.");
            Selection.activeGameObject = massif;
            Debug.Log($"WALL04R: baked {count} sources into {edges.Length/2} outline segments and {fill.Length/3} fill triangles at Y{Y:F0} in {watch.ElapsedMilliseconds} ms (editor only). Original meshes and collision unchanged.", snapshot);
        }
    }
}
