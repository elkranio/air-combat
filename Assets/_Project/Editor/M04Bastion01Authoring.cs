using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirCombat
{
    internal static class M04Bastion01Authoring
    {
        private const string ScenePath = "Assets/_Project/Scenes/Mission04_BridgeOperation.unity";
        private const string PrefabGuid = "7ceb77f4568832c49a7d69a26e36f0f2";
        private const string LoadoutGuid = "a80e020c000040008000000000000003";
        private const string GroupName = "M04 / Dominion Bastion perimeter";

        [MenuItem("Air Combat/Missions/M04 - Install BASTION01 airfield defense")]
        private static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var trial = roots.SelectMany(r => r.GetComponentsInChildren<M04ShipTrial>(true)).SingleOrDefault();
            var scramble = trial ? trial.GetComponent<M04Scramble>() : null;
            var field = roots.SingleOrDefault(r => r.name == "M04 / Dominion airfield");
            var environment = roots.SingleOrDefault(r => r.name == "M04 Environment");
            var ground = environment ? environment.transform.Find("M04 - LAYOUT02 riverbed")?.GetComponent<MeshCollider>() : null;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(PrefabGuid));
            var loadout = AssetDatabase.LoadAssetAtPath<BastionSamLoadout>(AssetDatabase.GUIDToAssetPath(LoadoutGuid));
            if (!trial || !scramble || !scramble.MapRunway || !field || !ground || !prefab || !loadout || !loadout.IsConfigured || loadout.MaxHp != 6)
            { Debug.LogError("BASTION01: missing installed SCRAMBLE01, ground, existing Bastion prefab or configured 6 HP sandbox loadout. Nothing changed."); return; }
            if (trial.GetComponent<M04BastionDefense>() || roots.Any(r => r.name == GroupName))
            { Debug.Log("BASTION01 already installed or partially present; no duplicate created."); return; }

            Physics.SyncTransforms();
            Vector3 center = scramble.MapRunway.position; center.y = 0f;
            // Four corners around the runway; keep the exact live SAM coverage
            // centered on the airfield, not on the bridge or on a fake no-fly zone.
            var occupied = field.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled && r.gameObject.activeInHierarchy).Select(r => r.bounds).ToArray();
            var positions = new List<Vector3>(4);
            foreach (var offset in new[] { new Vector3(-300,0,-250), new Vector3(290,0,-210), new Vector3(-300,0,250), new Vector3(290,0,250) })
            {
                Vector3 desired = center + offset;
                bool found = false;
                // Prefer exact desired point. Small deterministic search handles
                // actual prefab bounds and the bank, without moving the airfield.
                foreach (var d in CandidateOffsets())
                {
                    Vector3 p = desired + d;
                    if (p.x < -1970f || p.x > 1970f || p.z < -1370f || p.z > 1370f ||
                        Vector3.Distance(p, center) > loadout.EngagementRange - 15f || Vector3.Distance(p, center) < 225f ||
                        positions.Any(q => Vector3.Distance(p,q) < 240f)) continue;
                    if (occupied.Any(b => p.x >= b.min.x-45f && p.x <= b.max.x+45f && p.z >= b.min.z-45f && p.z <= b.max.z+45f)) continue;
                    if (!DryFootprint(p,ground,20f)) continue;
                    positions.Add(p); found = true; break;
                }
                if (!found) { Debug.LogError("BASTION01: no dry clear perimeter position near " + desired + "; scene unchanged."); return; }
            }

            Undo.IncrementCurrentGroup(); int undo = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Install M04 BASTION01");
            try
            {
                var group = new GameObject(GroupName); Undo.RegisterCreatedObjectUndo(group,"Create Bastion perimeter");
                var instances = new GameObject[4];
                for (int i = 0; i < instances.Length; i++)
                {
                    var instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
                    if (!instance) throw new InvalidOperationException("Could not instantiate Bastion prefab.");
                    Undo.RegisterCreatedObjectUndo(instance,"Create Bastion site");
                    instance.transform.SetParent(group.transform, false);
                    instance.name = $"SAM02 / Bastion {i+1:00}";
                    instance.transform.SetPositionAndRotation(positions[i],Quaternion.identity);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                    instances[i] = instance;
                }
                var defense = Undo.AddComponent<M04BastionDefense>(trial.gameObject);
                defense.ConfigureForAuthoring(instances,loadout); EditorUtility.SetDirty(defense);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("BASTION01: scene save failed.");
                Undo.CollapseUndoOperations(undo); Selection.activeGameObject = group;
                Debug.Log($"BASTION01: four sites at {string.Join(", ", positions)}; shared Bastion range {loadout.EngagementRange}u, HP {loadout.MaxHp}, lock {loadout.LockSeconds}s, reload {loadout.ReloadSeconds}s, gap {loadout.SalvoGap}s. No shared tuning or airfield changes.", group);
            }
            catch (Exception ex) { Undo.RevertAllDownToGroup(undo); Debug.LogException(ex); }
        }

        private static IEnumerable<Vector3> CandidateOffsets()
        {
            yield return Vector3.zero;
            for (int r = 20; r <= 100; r += 20)
                for (int x = -r; x <= r; x += 20) for (int z = -r; z <= r; z += 20)
                    if (Mathf.Abs(x) == r || Mathf.Abs(z) == r) yield return new Vector3(x,0,z);
        }

        private static bool DryFootprint(Vector3 p, MeshCollider ground, float half)
        {
            for (int x=-1; x<=1; x++) for (int z=-1; z<=1; z++)
            {
                Vector3 point = p + new Vector3(x*half,150f,z*half);
                if (!ground.Raycast(new Ray(point,Vector3.down),out var hit,250f) || Mathf.Abs(hit.point.y) > .6f) return false;
            }
            return true;
        }
    }
}
