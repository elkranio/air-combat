using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    internal static class M04Crew02RunAuthoring
    {
        private const string ScenePath = "Assets/_Project/Scenes/Mission04_BridgeOperation.unity";

        [MenuItem("Air Combat/Missions/M04 - Install CREW02 run review")]
        private static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var crew = roots.SingleOrDefault(r => r.name == "CREW01 / visual review");
            var tank = roots.SingleOrDefault(r => r.name == "TANK01 / visual review");
            var launch = roots.SelectMany(r => r.GetComponentsInChildren<M04AirfieldLaunch>(true)).SingleOrDefault();
            var env = roots.SingleOrDefault(r => r.name == "M04 Environment");
            var ground = env ? env.transform.Find("M04 - LAYOUT02 riverbed")?.GetComponent<MeshCollider>() : null;
            if (!crew || !tank || !launch || !ground || !CrewHierarchyValid(crew.transform))
            { Debug.LogError("CREW02: install the accepted CREW01/TANK01 reviews first. No changes."); return; }
            // Move only the decorative figure during Play. The approach is to the
            // side of the hull and intentionally ends just outside the visual skirt.
            Vector3 center = tank.transform.position - tank.transform.forward * .5f;
            Vector3 start = center + tank.transform.right * 11.5f;
            Vector3 end = center + tank.transform.right * 3.15f;
            Physics.SyncTransforms();
            for (int i = 0; i <= 20; i++)
            {
                var p = Vector3.Lerp(start, end, i/20f);
                foreach (float lateral in new[] { -.5f, 0f, .5f })
                {
                    Vector3 q = p + tank.transform.forward * lateral;
                    if (!ground.Raycast(new Ray(q + Vector3.up * 150f, Vector3.down), out RaycastHit hit, 250f) || Mathf.Abs(hit.point.y-tank.transform.position.y) > .3f)
                    { Debug.LogError("CREW02: uneven or wet visual approach; no changes."); return; }
                    if (lateral == 0f && i == 0) start.y = hit.point.y;
                    if (lateral == 0f && i == 20) end.y = hit.point.y;
                }
            }
            Undo.IncrementCurrentGroup(); int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("CREW02 run review");
            try
            {
                var review = launch.GetComponent<M04CrewRunReview>();
                if (!review) review = Undo.AddComponent<M04CrewRunReview>(launch.gameObject);
                else Undo.RecordObject(review, "Update CREW02 review");
                review.ConfigureForAuthoring(crew.transform, launch, start, end);
                EditorUtility.SetDirty(review); EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("CREW02: scene save failed.");
                Undo.CollapseUndoOperations(undo); Selection.activeGameObject = crew;
                Debug.Log("CREW02 installed. Play with Skip Takeoff off. F3 toggles repeated run/side boarding, R or W stops it.", crew);
            }
            catch (Exception ex) { Undo.RevertAllDownToGroup(undo); Debug.LogException(ex); }
        }

        // The runtime pose sampler is internal to Assembly-CSharp. Validate the
        // important authored nodes here without cross-assembly internal access.
        private static bool CrewHierarchyValid(Transform root)
        {
            string[] paths = { "Visual/Pelvis/Chest/Head", "Visual/Pelvis/Chest/UpperArmL/ForearmL", "Visual/Pelvis/Chest/UpperArmR/ForearmR",
                "Visual/Pelvis/ThighL/ShinL/BootL", "Visual/Pelvis/ThighR/ShinR/BootR" };
            return paths.All(p => root.Find(p) != null);
        }
    }
}
