using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    // M05C01: add only a visual instance to the existing authored scene.
    public static class M05CarrierExteriorAuthoring
    {
        private const string ScenePath = "Assets/_Project/Scenes/Missions/Mission05_Airshow.unity";
        private const string PrefabPath = "Assets/_Project/Prefabs/Environment/DC11_A2_NavalCarrierRefined.prefab";
        private const string InstanceName = "M05 / Dominion carrier exterior (C01)";

        [MenuItem("Air Combat/Authoring/Carrier/M05 Install carrier exterior")]
        private static void FromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Install();
        }

        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("M05C01: exit Play Mode first.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("M05C01: save or discard dirty scenes first.");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!prefab || !AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
                throw new InvalidOperationException("M05C01: existing M05 and A2 prefab required.");
            ValidateCovers(prefab.transform);
            var scene = SceneManager.sceneCount == 1 && SceneManager.GetActiveScene().path == ScenePath
                ? SceneManager.GetActiveScene() : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var mission = roots.SelectMany(r => r.GetComponentsInChildren<Mission05Airshow>(true)).Single();
            var rig = roots.SelectMany(r => r.GetComponentsInChildren<CombatCameraRig>(true)).Single();
            if (!mission.MapWater || !rig.ViewCamera)
                throw new InvalidOperationException("M05C01: missing saved coast or camera.");
            var existing = roots.SelectMany(r => r.GetComponentsInChildren<M05CarrierCoverPreview>(true)).ToArray();
            if (existing.Length > 0)
            {
                if (existing.Length != 1 || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(existing[0].gameObject) != PrefabPath)
                    throw new InvalidOperationException("M05C01: conflicting carrier preview instances.");
                Selection.activeGameObject = existing[0].gameObject;
                Debug.Log("M05C01 already installed; saved placement preserved.", existing[0]);
                return;
            }
            if (roots.Any(r => r.name == InstanceName || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(r) == PrefabPath))
                throw new InvalidOperationException("M05C01: unbound carrier instance already exists.");
            Bounds water = mission.MapWater.GetComponent<Renderer>().bounds;
            // Provisional art-review placement, outside the existing airshow flight rectangle.
            var position = new Vector3(2650f, water.max.y, 200f);
            if (position.x - 180f <= water.min.x || position.x + 180f >= water.max.x ||
                position.z - 180f <= water.min.z || position.z + 180f >= water.max.z ||
                mission.OperationBounds.Contains(new Vector2(position.x, position.z)))
                throw new InvalidOperationException("M05C01: provisional placement no longer fits the saved sea.");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            if (!instance) throw new InvalidOperationException("M05C01: prefab instantiation failed.");
            Undo.RegisterCreatedObjectUndo(instance, "M05C01 carrier exterior");
            instance.name = InstanceName;
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 74f, 0f));
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            var review = Undo.AddComponent<M05CarrierCoverPreview>(instance);
            review.Configure(ValidateCovers(instance.transform), rig.ViewCamera);
            EditorUtility.SetDirty(review);
            PrefabUtility.RecordPrefabInstancePropertyModifications(review);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("M05C01: scene save failed.");
            Selection.activeGameObject = instance;
            Debug.Log("M05C01 carrier exterior installed. Play: F10 review, F11 framing, F12 replay.", instance);
        }

        private static Transform[] ValidateCovers(Transform carrier)
        {
            var result = new Transform[M05CarrierCoverPreview.CoverCount];
            for (int i = 0; i < result.Length; i++)
            {
                var cover = carrier.Find($"Cell_{i + 1:00}");
                if (!cover || !cover.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh ||
                    !cover.GetComponent<MeshRenderer>())
                    throw new InvalidOperationException($"M05C01: missing decorative cover {i + 1:00}.");
                result[i] = cover;
            }
            return result;
        }
    }
}
