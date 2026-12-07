using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // C04a: a scene-local, render-only coastal set. No gameplay bindings.
    public static class M05CoastalSetAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Missions/Mission05_Airshow.unity";
        private const string GroupName = "M05 / Coastal visual set (C04a)";
        private const string Environment = Root + "Prefabs/Environment/";
        private const string Palette = Root + "Art/Environment/Trident/SAM03_Sentinel/SAM03_";
        private static readonly Vector3 SetCenter = new Vector3(345f, 0f, 2240f);
        private const float HalfWidth = 82f, HalfLength = 84f;

        [MenuItem("Air Combat/Authoring/Bulwark/M05 Install coastal visual set (C04a)")]
        private static void FromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Install();
        }

        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("C04a: exit Play Mode first.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("C04a: save or discard dirty scenes first.");
            Require<SceneAsset>(ScenePath);
            var scene = SceneManager.sceneCount == 1 && SceneManager.GetActiveScene().path == ScenePath
                ? SceneManager.GetActiveScene() : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var existing = roots.Where(r => r.name == GroupName).ToArray();
            if (existing.Length > 1) throw new InvalidOperationException("C04a: duplicate set roots.");
            if (existing.Length == 1)
            {
                Review(existing[0], true);
                Debug.Log("C04a already installed; saved placement preserved.", existing[0]);
                return;
            }
            var mission = roots.SelectMany(r => r.GetComponentsInChildren<Mission05Airshow>(true)).Single();
            ValidateGround(mission);
            var prop = Require<GameObject>(Environment + "Bulwark.prefab");
            ValidateRenderOnly(prop);
            var hangar = Require<GameObject>(Environment + "Base/B1e_Hangar.prefab");
            var quarters = Require<GameObject>(Environment + "Base/Barracks_B1a.prefab");
            var flag = Require<GameObject>(Environment + "Base/HQ_B1c_Flag.prefab");
            var cargo = Require<GameObject>(Environment + "CG01_SpecialCargo.prefab");
            var pavement = Require<Material>(Root + "Art/Environment/Mission05_Airshow/Promenade.mat");
            var deck = Require<Material>(Palette + "BaseDeck.mat");
            var steel = Require<Material>(Palette + "Steel.mat");
            var mark = Require<Material>(Palette + "Mark.mat");
            var set = new GameObject(GroupName);
            set.transform.position = SetCenter;
            try
            {
                var exhibits = Group(set.transform, "Bulwark exterior props");
                var dressing = Group(set.transform, "Service-area dressing");
                var surfaces = Group(dressing, "Pavement and markings");
                Slab(surfaces, "Service lane", -12f, 0f, 12f, 164f, pavement);
                Slab(surfaces, "Workshop apron", -49f, 0f, 61f, 154f, pavement);
                Slab(surfaces, "Visitor approach", -12f, -80f, 15f, 8f, pavement);
                // Three matching art displays, each on a distinct plinth.
                for (int i = 0; i < 3; i++)
                {
                    float z = (i - 1) * 49f;
                    Slab(surfaces, "Display pad " + (i + 1), 35f, z, 28f, 29f, deck, .18f);
                    Slab(surfaces, "Walkway " + (i + 1), 7f, z, 26f, 6f, pavement);
                    for (int side = -1; side <= 1; side += 2)
                        Slab(surfaces, "Pad edge accent", 35f + side * 12.5f, z, .6f, 24f, mark, .21f);
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prop, scene);
                    if (!instance) throw new InvalidOperationException("C04a: missing exterior instance.");
                    instance.transform.SetParent(exhibits, false);
                    instance.name = $"Bulwark {i + 1:00}";
                    instance.transform.localPosition = new Vector3(35f, .20f, z);
                    instance.transform.localRotation = Quaternion.identity;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                }
                PlaceVisual(dressing, hangar, "Service workshop", new Vector3(-49f, .10f, 35f));
                PlaceVisual(dressing, quarters, "Staff quarters", new Vector3(-51f, .10f, -43f));
                PlaceVisual(dressing, cargo, "Crated equipment A", new Vector3(-59f, .10f, -6f));
                PlaceVisual(dressing, cargo, "Crated equipment B", new Vector3(-42f, .10f, -6f));
                PlaceVisual(dressing, flag, "Trident flag", new Vector3(-27f, .10f, -69f));
                var fence = Group(dressing, "Low perimeter rails");
                Rail(fence, new Vector3(-80f, 0f, -78f), new Vector3(-80f, 0f, 78f), steel);
                Rail(fence, new Vector3(65f, 0f, -78f), new Vector3(65f, 0f, 78f), steel);
                Rail(fence, new Vector3(-80f, 0f, 78f), new Vector3(65f, 0f, 78f), steel);
                Rail(fence, new Vector3(-80f, 0f, -78f), new Vector3(-23f, 0f, -78f), steel);
                Rail(fence, new Vector3(-1f, 0f, -78f), new Vector3(65f, 0f, -78f), steel);
                ValidateRenderOnly(set);
                if (exhibits.childCount != 3) throw new InvalidOperationException("C04a: expected three displays.");
                Undo.RegisterCreatedObjectUndo(set, "M05C04a coastal visual set");
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new InvalidOperationException("C04a: scene save failed.");
            }
            catch
            {
                Object.DestroyImmediate(set);
                throw;
            }
            Review(set, true);
            Debug.Log("C04a saved: three exterior props, render-only dressing. Review and commit the scene.", set);
        }

        // The entire scenic footprint must fit the existing flat ground and
        // stay outside the accepted show rectangle; never move the terrain.
        private static void ValidateGround(Mission05Airshow mission)
        {
            var footprint = new Rect(SetCenter.x - HalfWidth, SetCenter.z - HalfLength,
                HalfWidth * 2f, HalfLength * 2f);
            if (!mission.MapGround || mission.OperationBounds.Overlaps(footprint))
                throw new InvalidOperationException("C04a: scenic footprint overlaps the show or has no ground.");
            var ground = mission.MapGround.GetComponent<MeshCollider>();
            if (!ground || !ground.enabled)
                throw new InvalidOperationException("C04a: saved ground collider required for art placement check.");
            Physics.SyncTransforms();
            for (int x = -1; x <= 1; x++)
                for (int z = -1; z <= 1; z++)
                {
                    var point = SetCenter + new Vector3(x * HalfWidth, 100f, z * HalfLength);
                    if (!ground.Raycast(new Ray(point, Vector3.down), out var hit, 200f) ||
                        Mathf.Abs(hit.point.y - SetCenter.y) > .05f)
                        throw new InvalidOperationException("C04a: scenic footprint is not on flat saved ground.");
                }
        }

        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("C04a: missing asset " + path);
            return asset;
        }

        private static void ValidateRenderOnly(GameObject root)
        {
            foreach (var component in root.GetComponentsInChildren<Component>(true))
                if (!(component is Transform) && !(component is MeshFilter) && !(component is MeshRenderer))
                    throw new InvalidOperationException("C04a: non-visual component under " + root.name);
        }

        private static Transform Group(Transform parent, string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        // Copy visible geometry, not the source prefab's gameplay components.
        private static Transform CopyVisual(Transform source, Transform parent)
        {
            var copy = Group(parent, source.name);
            copy.localPosition = source.localPosition;
            copy.localRotation = source.localRotation;
            copy.localScale = source.localScale;
            var filter = source.GetComponent<MeshFilter>();
            var renderer = source.GetComponent<MeshRenderer>();
            if (filter && filter.sharedMesh && renderer && renderer.enabled)
            {
                copy.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var target = copy.gameObject.AddComponent<MeshRenderer>();
                target.sharedMaterials = renderer.sharedMaterials;
                target.shadowCastingMode = renderer.shadowCastingMode;
                target.receiveShadows = renderer.receiveShadows;
            }
            foreach (Transform child in source)
                if (child.gameObject.activeSelf) CopyVisual(child, copy);
            return copy;
        }

        private static void PlaceVisual(Transform parent, GameObject prefab, string name, Vector3 position)
        {
            var copy = CopyVisual(prefab.transform, parent);
            copy.name = name;
            copy.localPosition = position;
            var renderers = copy.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0) throw new InvalidOperationException("C04a: empty visual " + name);
            copy.position += Vector3.up * (parent.TransformPoint(position).y - renderers.Min(r => r.bounds.min.y));
        }

        private static Transform Box(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(box.GetComponent<Collider>());
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = scale;
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
            return box.transform;
        }

        private static void Slab(Transform parent, string name, float x, float z, float w, float d,
            Material material, float top = .08f)
        {
            Box(parent, name, new Vector3(x, top * .5f, z), new Vector3(w, top, d), material);
        }

        private static void Rail(Transform parent, Vector3 a, Vector3 b, Material material)
        {
            int count = Mathf.CeilToInt(Vector3.Distance(a, b) / 14f);
            for (int i = 0; i <= count; i++)
                Box(parent, "Rail post", Vector3.Lerp(a, b, i / (float)count) + Vector3.up * 1.15f,
                    new Vector3(.35f, 2.3f, .35f), material);
            var delta = b - a;
            var beam = Box(parent, "Upper rail", (a + b) * .5f + Vector3.up * 1.9f,
                new Vector3(.22f, .22f, delta.magnitude), material);
            beam.localRotation = Quaternion.LookRotation(delta, Vector3.up);
        }

        [MenuItem("Air Combat/Authoring/Bulwark/M05 Review coastal set - game framing")]
        private static void ReviewGame() => ReviewSaved(false);

        [MenuItem("Air Combat/Authoring/Bulwark/M05 Review coastal set - wide framing")]
        private static void ReviewWide() => ReviewSaved(true);

        private static void ReviewSaved(bool wide)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path != ScenePath)
                throw new InvalidOperationException("C04a: open the saved M05 first.");
            var set = SceneManager.GetActiveScene().GetRootGameObjects().SingleOrDefault(r => r.name == GroupName);
            if (!set) throw new InvalidOperationException("C04a: install the set first.");
            Review(set, wide);
        }

        private static void Review(GameObject set, bool wide)
        {
            Selection.activeGameObject = set;
            var view = SceneView.lastActiveSceneView;
            if (!view) view = EditorWindow.GetWindow<SceneView>();
            view.LookAt(set.transform.position + Vector3.up * 3f,
                Quaternion.Euler(50f, 0f, 0f), wide ? 155f : 80f, true, true);
            view.Repaint();
        }
    }
}
