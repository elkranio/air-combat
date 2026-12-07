using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // C04a.2: replace the rejected compact set with separate coastal art props.
    // No mission bindings, colliders, gameplay actors or runtime camera changes.
    public static class M05CoastalSetAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Missions/Mission05_Airshow.unity";
        private const string LegacyName = "M05 / Coastal visual set (C04a)";
        private const string GroupName = "M05 / Coastal visual set (C04a.2)";
        private const string PropPath = Root + "Prefabs/Environment/Bulwark.prefab";
        private const string DeckPath = Root + "Art/Environment/Trident/SAM03_Sentinel/SAM03_BaseDeck.mat";
        private const float PadWidth = 28f, PadLength = 29f, PadTop = .18f;

        // Provisional art composition in the saved M05 world. These are scenic
        // positions only, chosen for a readable coast-wide establishing shot.
        private static readonly Vector3[] Sites =
        {
            new Vector3(421f, 0f, -1920f),
            new Vector3(344f, 0f, -1190f),
            new Vector3(321f, 0f, -405f),
            new Vector3(428f, 0f, 345f),
            new Vector3(358f, 0f, 1160f),
            new Vector3(369f, 0f, 1920f),
        };

        // Small decorative orientation variations, not an aiming system.
        private static readonly float[] DisplayYaw = { -7f, 5f, -3f, 8f, -5f, 2f };

        [MenuItem("Air Combat/Authoring/Bulwark/M05 Replace coastal visual set (C04a.2)")]
        private static void FromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Install();
        }

        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("C04a.2: exit Play Mode first.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("C04a.2: save or discard dirty scenes first.");
            Require<SceneAsset>(ScenePath);
            var scene = SceneManager.sceneCount == 1 && SceneManager.GetActiveScene().path == ScenePath
                ? SceneManager.GetActiveScene() : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var legacy = FindUnique(roots, LegacyName);
            var existing = FindUnique(roots, GroupName);
            if (existing)
            {
                if (legacy) throw new InvalidOperationException("C04a.2: both coastal set versions exist; inspect before replacing.");
                if (existing.transform.childCount == 5)
                {
                    ValidateSet(existing, 5);
                    // Migrate the first five-site C04a.2 pass in place.
                    legacy = existing;
                }
                else
                {
                    ValidateSet(existing, Sites.Length);
                    Review(existing, true);
                    Debug.Log("C04a.2 six-site set already installed; saved placement preserved.", existing);
                    return;
                }
            }
            // Refuse to delete an unexpected hierarchy with a matching name.
            else if (legacy) ValidateLegacy(legacy);
            var mission = roots.SelectMany(r => r.GetComponentsInChildren<Mission05Airshow>(true)).Single();
            ValidateGround(mission);
            var prop = Require<GameObject>(PropPath);
            ValidateRenderOnly(prop);
            var deck = Require<Material>(DeckPath);

            // Construct and validate the replacement before removing the old set.
            // Only this operation participates in the Undo group.
            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            const string action = "M05C04a.2 coastal visual set";
            Undo.SetCurrentGroupName(action);
            GameObject set = null;
            try
            {
                set = new GameObject(GroupName);
                for (int i = 0; i < Sites.Length; i++)
                {
                    var site = new GameObject($"Coastal site {i + 1:00}").transform;
                    site.SetParent(set.transform, false);
                    site.localPosition = Sites[i];
                    CreatePad(site, deck);
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prop, scene);
                    if (!instance) throw new InvalidOperationException("C04a.2: prefab instantiation failed.");
                    instance.transform.SetParent(site, false);
                    instance.name = $"Bulwark {i + 1:00}";
                    instance.transform.localPosition = new Vector3(0f, .20f, 0f);
                    instance.transform.localRotation = Quaternion.Euler(0f, DisplayYaw[i], 0f);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                }
                ValidateSet(set, Sites.Length);
                Undo.RegisterCreatedObjectUndo(set, action);
                if (legacy) Undo.DestroyObjectImmediate(legacy);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new InvalidOperationException("C04a.2: scene save failed.");
                Undo.CollapseUndoOperations(undo);
            }
            catch
            {
                Undo.RevertAllDownToGroup(undo);
                if (set) Object.DestroyImmediate(set);
                throw;
            }
            Review(set, true);
            Debug.Log("C04a.2 saved: six independent render-only coastal sites. Review and commit the scene.", set);
        }

        private static GameObject FindUnique(GameObject[] roots, string name)
        {
            var matches = roots.Where(r => r.name == name).ToArray();
            if (matches.Length > 1) throw new InvalidOperationException("C04a.2: duplicate root " + name);
            return matches.SingleOrDefault();
        }

        private static void ValidateLegacy(GameObject legacy)
        {
            ValidateRenderOnly(legacy);
            var exhibits = legacy.transform.Find("Bulwark exterior props");
            var dressing = legacy.transform.Find("Service-area dressing");
            if (legacy.transform.childCount != 2 || !exhibits || !dressing || exhibits.childCount != 3 ||
                exhibits.Cast<Transform>().Any(t => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject) != PropPath))
                throw new InvalidOperationException("C04a.2: unexpected legacy hierarchy; inspect before deleting.");
        }

        private static void ValidateSet(GameObject set, int expectedCount)
        {
            ValidateRenderOnly(set);
            if (set.transform.childCount != expectedCount)
                throw new InvalidOperationException("C04a.2: unexpected coastal site count.");
            foreach (Transform site in set.transform)
            {
                var pad = site.Find("Concrete pad");
                if (site.childCount != 2 || !pad || !pad.GetComponent<MeshRenderer>() ||
                    site.Cast<Transform>().Count(t => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject) == PropPath) != 1)
                    throw new InvalidOperationException("C04a.2: malformed coastal site " + site.name);
            }
        }

        private static void ValidateGround(Mission05Airshow mission)
        {
            var ground = mission.MapGround ? mission.MapGround.GetComponent<MeshCollider>() : null;
            if (!ground || !ground.enabled)
                throw new InvalidOperationException("C04a.2: saved ground collider required for art placement check.");
            Physics.SyncTransforms();
            // Decorative pads may be inside the existing operation rectangle.
            // Check only that each pad sits on the existing flat ground.
            foreach (var center in Sites)
                for (int x = -1; x <= 1; x++)
                    for (int z = -1; z <= 1; z++)
                    {
                        var point = center + new Vector3(x * PadWidth * .5f, 100f, z * PadLength * .5f);
                        if (!ground.Raycast(new Ray(point, Vector3.down), out var hit, 200f) ||
                            Mathf.Abs(hit.point.y - center.y) > .05f)
                            throw new InvalidOperationException("C04a.2: pad is not on flat saved ground at " + center);
                    }
        }

        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("C04a.2: missing asset " + path);
            return asset;
        }

        private static void ValidateRenderOnly(GameObject root)
        {
            foreach (var component in root.GetComponentsInChildren<Component>(true))
                if (!(component is Transform) && !(component is MeshFilter) && !(component is MeshRenderer))
                    throw new InvalidOperationException("C04a.2: non-visual component under " + root.name);
        }

        private static void CreatePad(Transform site, Material material)
        {
            var pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(pad.GetComponent<Collider>());
            pad.name = "Concrete pad";
            pad.transform.SetParent(site, false);
            pad.transform.localPosition = new Vector3(0f, PadTop * .5f, 0f);
            pad.transform.localScale = new Vector3(PadWidth, PadTop, PadLength);
            pad.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        [MenuItem("Air Combat/Authoring/Bulwark/M05 Review coastal set - game framing")]
        private static void ReviewGame() => ReviewSaved(false);

        [MenuItem("Air Combat/Authoring/Bulwark/M05 Review coastal set - wide framing")]
        private static void ReviewWide() => ReviewSaved(true);

        private static void ReviewSaved(bool wide)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path != ScenePath)
                throw new InvalidOperationException("C04a.2: open the saved M05 first.");
            var set = FindUnique(SceneManager.GetActiveScene().GetRootGameObjects(), GroupName);
            if (!set) throw new InvalidOperationException("C04a.2: replace the coastal set first.");
            ValidateSet(set, Sites.Length);
            Review(set, wide);
        }

        private static void Review(GameObject set, bool wide)
        {
            var view = SceneView.lastActiveSceneView;
            if (!view) view = EditorWindow.GetWindow<SceneView>();
            if (wide)
            {
                Selection.activeGameObject = set;
                view.LookAt(new Vector3(-420f, 0f, 0f), Quaternion.Euler(90f, 0f, 0f),
                    2450f, true, true);
            }
            else
            {
                var site = Selection.activeTransform;
                if (site && site != set.transform && site.IsChildOf(set.transform))
                    while (site.parent != set.transform) site = site.parent;
                else
                    site = set.transform.GetChild(Sites.Length / 2);
                Selection.activeGameObject = site.gameObject;
                view.LookAt(site.position + Vector3.up * 3f, Quaternion.Euler(50f, 0f, 0f),
                    80f, true, true);
            }
            view.Repaint();
        }
    }
}
