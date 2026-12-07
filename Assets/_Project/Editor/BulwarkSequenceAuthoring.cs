using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Adds a second visual stage to the existing C04c.1 sandbox, never rebakes art.
    public static class BulwarkSequenceAuthoring
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Sandboxes/BulwarkSequenceSandbox.unity";
        private const string GroupName = "C04c.3 / storyboard stage";

        [MenuItem("Air Combat/Sandbox/Art/Bulwark/Install combined sequence review (C04c.3)")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("C04c.3: exit Play Mode first.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("C04c.3: save or discard dirty scenes first.");
            Require<SceneAsset>(ScenePath);
            var scene = SceneManager.sceneCount == 1 && SceneManager.GetActiveScene().path == ScenePath
                ? SceneManager.GetActiveScene() : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var old = roots.SingleOrDefault(r => r.name == GroupName);
            if (old)
            {
                if (!old.GetComponent<BulwarkSequenceDirector>())
                    throw new InvalidOperationException("C04c.3: unexpected existing stage.");
                Selection.activeGameObject = old;
                Debug.Log("C04c.3: existing sequence opened unchanged.", old);
                return;
            }
            var reveal = roots.SelectMany(r => r.GetComponentsInChildren<DC03SeparationPreview>(true)).Single();
            var camera = roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true)).Single();
            var cleanPrefab = Require<GameObject>(Root + "Prefabs/Environment/Bulwark.prefab");
            var wreckPrefab = Require<GameObject>(Root + "Prefabs/Environment/BulwarkDamaged.prefab");
            var fragment = Require<GameObject>(Root + "Prefabs/Environment/DC03c_ScenicFragment.prefab");
            var palette = Root + "Art/Environment/Trident/SAM03_Sentinel/SAM03_";
            var floor = Require<Material>(palette + "BaseDeck.mat");
            var amber = Require<Material>(palette + "Mark.mat");
            var pale = Require<Material>(palette + "Armor.mat");
            if (!cleanPrefab.transform.Find("TurretYaw/GunPitch/BarrelCluster"))
                throw new InvalidOperationException("C04c.3: accepted Bulwark hierarchy missing.");
            ValidateArtOnly(cleanPrefab);
            ValidateArtOnly(fragment);
            var savedCameraPosition = camera.transform.position;
            var savedCameraRotation = camera.transform.rotation;
            var savedCameraSize = camera.orthographicSize;
            var stage = new GameObject(GroupName);
            stage.transform.position = new Vector3(0f, 0f, 1500f);
            try
            {
                var ground = Primitive(stage.transform, "Neutral ground", PrimitiveType.Plane, floor);
                ground.localPosition = Vector3.down * .05f;
                ground.localScale = new Vector3(40f, 1f, 40f);
                var clean = Place(cleanPrefab, stage.transform, scene, "Clean exterior");
                var wreck = Place(wreckPrefab, stage.transform, scene, "Suppressed exterior");
                // The final shot uses only the accepted static art in this atom.
                // Particle playback is deferred to the presentation polish pass.
                var fx = wreck.Find("Persistent FX");
                if (fx) fx.gameObject.SetActive(false);
                foreach (var ps in wreck.GetComponentsInChildren<ParticleSystem>(true))
                    ps.gameObject.SetActive(false);
                wreck.gameObject.SetActive(false);
                var controls = new GameObject("Scenic motion");
                controls.transform.SetParent(stage.transform, false);
                var motion = controls.AddComponent<BulwarkScenicPreview>();
                var turret = clean.Find("TurretYaw");
                var pitch = turret.Find("GunPitch");
                motion.Configure(camera, clean, turret, pitch, pitch.Find("BarrelCluster"));
                var graphics = new GameObject("Graphic cues").transform;
                graphics.SetParent(stage.transform, false);
                var accents = new Transform[3];
                var flashes = new Transform[3];
                for (int i = 0; i < 3; i++)
                {
                    accents[i] = Place(fragment, graphics, scene, $"Graphic accent {i + 1:00}");
                    var flash = new GameObject($"Graphic flash {i + 1:00}").transform;
                    flash.SetParent(graphics, false);
                    Primitive(flash, "Amber", PrimitiveType.Sphere, amber).localScale = Vector3.one * 1.5f;
                    Primitive(flash, "Pale core", PrimitiveType.Sphere, pale).localScale = Vector3.one;
                    flash.gameObject.SetActive(false);
                    flashes[i] = flash;
                }
                graphics.gameObject.SetActive(false);
                var director = stage.AddComponent<BulwarkSequenceDirector>();
                Undo.RecordObject(reveal, "C04c.3 storyboard clock");
                director.Configure(reveal, motion, clean, wreck, graphics, accents, flashes);
                camera.transform.SetPositionAndRotation(savedCameraPosition, savedCameraRotation);
                camera.orthographicSize = savedCameraSize;
                EditorUtility.SetDirty(reveal);
                Undo.RegisterCreatedObjectUndo(stage, "C04c.3 storyboard stage");
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new InvalidOperationException("C04c.3: could not save the existing sequence scene.");
            }
            catch
            {
                Object.DestroyImmediate(stage);
                camera.transform.SetPositionAndRotation(savedCameraPosition, savedCameraRotation);
                camera.orthographicSize = savedCameraSize;
                // Restore the original preview clock on failure without touching other scenes.
                var data = new SerializedObject(reveal);
                data.FindProperty("externalClock").boolValue = false;
                data.ApplyModifiedPropertiesWithoutUndo();
                throw;
            }
            Selection.activeGameObject = stage;
            Debug.Log("C04c.3: combined storyboard saved. Play, F6/F7, Space/arrows, R/F12.", stage);
        }

        private static Transform Place(GameObject prefab, Transform parent, Scene scene, string name)
        {
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            if (!obj) throw new InvalidOperationException("C04c.3: prefab instantiation failed: " + name);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = Vector3.zero;
            obj.transform.localRotation = Quaternion.identity;
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj.transform);
            return obj.transform;
        }

        private static Transform Primitive(Transform parent, string name, PrimitiveType shape, Material paint)
        {
            var obj = GameObject.CreatePrimitive(shape);
            Object.DestroyImmediate(obj.GetComponent<Collider>());
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.GetComponent<MeshRenderer>().sharedMaterial = paint;
            return obj.transform;
        }

        private static void ValidateArtOnly(GameObject prefab)
        {
            foreach (var component in prefab.GetComponentsInChildren<Component>(true))
                if (!(component is Transform) && !(component is MeshFilter) && !(component is MeshRenderer))
                    throw new InvalidOperationException("C04c.3: expected render-only art: " + prefab.name);
        }

        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("C04c.3: missing asset " + path);
            return asset;
        }
    }
}
