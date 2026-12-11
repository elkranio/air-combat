using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // M01_MOUNTAIN_AUTHORING01: clean mission-specific workbench, no inherited ridge geometry.
    public static class Mission01MountainAuthoring
    {
        const string Base = "Assets/_Project/";
        const string Source = Base + "Scenes/Missions/Mission01_FirstSortie.unity";
        const string Workbench = Base + "Scenes/Sandboxes/M01MountainAuthoringSandbox.unity";
        const string ChunkRoot = "M01 / Custom mountain chunks";
        const string LegacyRock = "Mission01 / CL06 rock layout v3";
        const string LegacySouth = "Mission01 / Southern massif extension";
        const float FlightY = 78f;

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("M01_MOUNTAIN_AUTHORING01: " + message);
        }

        [MenuItem("Air Combat/Authoring/Missions/M01 - Open mountain authoring workbench")]
        public static void Install()
        {
            var initial = SceneManager.GetActiveScene();
            Require(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                !EditorApplication.isUpdating, "exit Play Mode and finish imports/compile.");
            Require(SceneManager.sceneCount == 1 && initial.IsValid() && initial.isLoaded &&
                !string.IsNullOrEmpty(initial.path) && !initial.isDirty, "open one clean saved scene first.");
            // Reopening never clears authored chunks or re-runs the initial reset.
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Workbench))
            {
                var existing = initial.path == Workbench ? initial : EditorSceneManager.OpenScene(Workbench, OpenSceneMode.Single);
                var root = existing.GetRootGameObjects().SingleOrDefault(g => g.name == ChunkRoot);
                Require(root != null, "existing workbench lacks its chunk root; inspect manually, never regenerate.");
                Selection.activeGameObject = root;
                return;
            }
            Require(AssetDatabase.LoadAssetAtPath<SceneAsset>(Source) != null, "original M01 missing.");
            Require(!File.Exists(Workbench) && !File.Exists(Workbench + ".meta"), "partial workbench exists; inspect first.");
            string previous = initial.path;
            bool copied = false, saved = false;
            string mapPath = null;
            try
            {
                Require(AssetDatabase.CopyAsset(Source, Workbench), "copy of original M01 failed.");
                copied = true;
                var scene = EditorSceneManager.OpenScene(Workbench, OpenSceneMode.Single);
                var roots = scene.GetRootGameObjects();
                var old = roots.Single(g => g.name == LegacyRock);
                var south = roots.Single(g => g.name == LegacySouth);
                Require(old.activeSelf && south.activeSelf, "unexpected original mountain hierarchy state.");
                Require(!roots.Any(g => g.name == ChunkRoot), "custom mountain root already present in source.");
                // Disable whole groups, including R1-R6 and visual-only base debris.
                // Keep serialized instances in this copy only for reference; no legacy
                // renderers, colliders or radar markers remain active under them.
                old.SetActive(false);
                south.SetActive(false);
                var launch = roots.SelectMany(g => g.GetComponentsInChildren<Mission01LaunchSequence>(true)).Single();
                var view = roots.SelectMany(g => g.GetComponentsInChildren<TacticalMapView>(true)).Single();
                Require(MissionAutoMap.TryResolve(scene, out var ground, out var runway, out var altitude) &&
                    ground != null && runway != null && Mathf.Abs(altitude - FlightY) < .001f,
                    "expected original ground/runway and Y78 flight altitude.");
                Require(Mathf.Abs(launch.OperationBounds.yMin + 1400f) < .01f,
                    "operation bounds changed; recheck the future south barrier.");
                var active = roots.SelectMany(g => g.GetComponentsInChildren<RadarTerrainObstacle>(true))
                    .Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
                Require(active.Length == 0, "unexpected remaining rock obstacles: " +
                    string.Join(", ", active.Select(r => r.name)));
                Require(TerrainSectionUnion.TryBakeForAuthoring(scene, FlightY, out var edges, out var fill, out int count) &&
                    count == 0 && edges.Length == 0 && fill.Length == 0, "expected empty mountain flight section.");
                var chunks = new GameObject(ChunkRoot);
                Require(chunks.scene == scene, "custom root must belong to the workbench.");
                string guid = AssetDatabase.AssetPathToGUID(Workbench);
                Require(!string.IsNullOrEmpty(guid) && guid != AssetDatabase.AssetPathToGUID(Source), "invalid independent scene GUID.");
                string candidate = Base + "Generated/MissionMaps/" + scene.name + "_" + guid.Substring(0, 8) + ".asset";
                Require(!File.Exists(candidate) && !File.Exists(candidate + ".meta"), "workbench map path already occupied.");
                mapPath = candidate;
                EditorSceneManager.MarkSceneDirty(scene);
                MissionAutoMap.Refresh(view, true);
                var map = view.GeographyData;
                Require(map != null && AssetDatabase.GetAssetPath(map) == mapPath && map.SourceSceneGuid == guid &&
                    map.HasBakedTerrainSection && map.ObstacleCount == 0 && map.SectionTriangleCount == 0 &&
                    Mathf.Abs(map.SectionAltitude - FlightY) < .001f && map.WorldBounds == launch.OperationBounds,
                    "workbench map must have its own valid empty Y78 section and original operation bounds.");
                EditorUtility.SetDirty(view);
                EditorSceneManager.MarkSceneDirty(scene);
                Require(EditorSceneManager.SaveScene(scene), "cannot save workbench.");
                saved = true;
                Selection.activeGameObject = chunks;
                Debug.Log("M01_MOUNTAIN_AUTHORING01: saved clean original-M01 copy. Zero active mountain obstacles; own empty map. " +
                    "Legacy mountain roots inactive, F ground/forest, actors, camera and lights retained. " +
                    "Mountain route restrictions are intentionally absent until authored chunks are added.");
            }
            catch
            {
                if (!saved)
                {
                    if (copied) EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
                    if (copied) AssetDatabase.DeleteAsset(Workbench);
                    if (mapPath != null) AssetDatabase.DeleteAsset(mapPath);
                }
                throw;
            }
        }
    }
}
