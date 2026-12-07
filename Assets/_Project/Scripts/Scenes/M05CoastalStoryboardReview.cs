#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirCombat
{
    // Editor-only preview of the existing fixed storyboard against the actual
    // M05 scenery. The normal mission and the saved coastal art are not edited.
    [DisallowMultipleComponent]
    public sealed class M05CoastalStoryboardReview : MonoBehaviour
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Missions/Mission05_Airshow.unity";
        private const string CoastalRoot = "M05 / Coastal visual set (C04a.2)";
        private const string SitePath = "Coastal site 04/Bulwark 04";
        private const float PlaybackRate = 1.5f;
        private GameObject stage;
        private Camera reviewCamera;
        private GameObject original;
        private bool originalHidden, combinedReview;
        private BulwarkSequenceDirector director;

        internal float CombinedDuration => director ? director.ReviewDuration : 0f;

        internal void BeginCombinedReview()
        {
            if (stage || combinedReview || !MissionPause.IsVisualReviewPausedFor(gameObject.scene))
                throw new InvalidOperationException("M05 coastal review: combined review requires an idle stage and a visual pause.");
            combinedReview = true;
            try { BuildReview(); }
            catch { EndReview(); throw; }
        }

        internal bool SampleCombinedReview(float elapsed, out Vector3 position, out float size)
        {
            position = default;
            size = 0f;
            if (!combinedReview || !director || !reviewCamera || !director.SampleExternalReview(elapsed)) return false;
            position = reviewCamera.transform.position;
            size = reviewCamera.orthographicSize;
            return true;
        }

        internal void EndCombinedReview()
        {
            if (combinedReview) EndReview();
        }

        [MenuItem("Air Combat/Authoring/Bulwark/M05 Coastal storyboard review (F4 in Play)")]
        public static void OpenMission()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("M05 coastal review: exit Play Mode first.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("M05 coastal review: save or discard dirty scenes first.");
            Require<SceneAsset>(ScenePath);
            if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().path != ScenePath)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Debug.Log("M05 coastal review: Play, then F4 to enter/exit; F12 replay.");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AttachToEditorPlaySession()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) return;
            var host = new GameObject("M05 / temporary coastal storyboard review");
            SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<M05CoastalStoryboardReview>();
        }

        private void Update()
        {
            if (combinedReview) return; // the carrier review owns input and pause
            var keys = Keyboard.current;
            bool focused = Application.isFocused && keys != null;
            if (stage && (!MissionPause.IsOwnedBy(this, MissionPause.Reason.VisualReview) ||
                MissionRetry.WasRequestedThisFrame(gameObject.scene) ||
                (focused && keys.rKey.wasPressedThisFrame)))
            {
                EndReview();
                return;
            }
            if (!focused || !keys.f4Key.wasPressedThisFrame) return;
            if (stage) EndReview(); else BeginReview();
        }

        private void BeginReview()
        {
            if (!MissionPause.CanOpenTacticalMap ||
                !MissionPause.TryAcquire(this, MissionPause.Reason.VisualReview)) return;
            try
            {
                BuildReview();
            }
            catch (Exception ex)
            {
                EndReview();
                Debug.LogException(ex, this);
            }
        }

        private void BuildReview()
        {
            var roots = gameObject.scene.GetRootGameObjects();
            var coast = roots.Single(r => r.name == CoastalRoot);
            var site = coast.transform.Find(SitePath);
            var rig = roots.SelectMany(r => r.GetComponentsInChildren<CombatCameraRig>(false)).Single();
            var sourceView = rig.ViewCamera;
            if (!site || !site.gameObject.activeInHierarchy || !sourceView || !sourceView.orthographic)
                throw new InvalidOperationException("M05 coastal review: expected saved site and production camera.");
            ValidateArtOnly(site.gameObject);
            var prop = Require<GameObject>(Root + "Prefabs/Environment/DC03b_StoryProp.prefab");
            var fragment = Require<GameObject>(Root + "Prefabs/Environment/DC03c_ScenicFragment.prefab");
            var wreckPrefab = Require<GameObject>(Root + "Prefabs/Environment/BulwarkDamaged.prefab");
            ValidateArtOnly(prop);
            ValidateArtOnly(fragment);
            var body = prop.GetComponent<MeshFilter>();
            var bodyPaint = prop.GetComponent<MeshRenderer>();
            var shard = fragment.GetComponent<MeshFilter>();
            var shardPaint = fragment.GetComponent<MeshRenderer>();
            if (!body || !body.sharedMesh || !body.sharedMesh.isReadable || !bodyPaint ||
                !shard || !shard.sharedMesh || !shardPaint)
                throw new InvalidOperationException("M05 coastal review: missing accepted render data.");
            var palette = Root + "Art/Environment/Trident/SAM03_Sentinel/SAM03_";
            var amber = Require<Material>(palette + "Mark.mat");
            var pale = Require<Material>(palette + "Armor.mat");
            var rotation = sourceView.transform.rotation;
            float size = sourceView.orthographicSize;

            stage = new GameObject("M05 / temporary storyboard stage");
            stage.transform.SetParent(transform, false);
            stage.transform.position = site.position;
            var cameraObject = Child(stage.transform, "Temporary review camera");
            reviewCamera = cameraObject.gameObject.AddComponent<Camera>();
            reviewCamera.CopyFrom(sourceView);
            reviewCamera.enabled = false;
            reviewCamera.targetTexture = null;
            reviewCamera.depth = sourceView.depth + 100f;
            reviewCamera.clearFlags = CameraClearFlags.SolidColor;
            reviewCamera.farClipPlane = Mathf.Max(sourceView.farClipPlane, 1000f);
            reviewCamera.orthographic = true;

            // Use a transient visual copy. The pad and every other coastal prop
            // remain exactly where they are in the mission.
            var clean = Place(site.gameObject, stage.transform, "Clean exterior");
            var wreck = Place(wreckPrefab, stage.transform, "Suppressed exterior");
            var fx = wreck.Find("Persistent FX");
            if (fx) fx.gameObject.SetActive(false);
            foreach (var ps in wreck.GetComponentsInChildren<ParticleSystem>(true))
                ps.gameObject.SetActive(false);
            wreck.gameObject.SetActive(false);

            var reveal = Child(stage.transform, "Exterior peel").gameObject.AddComponent<DC03SeparationPreview>();
            reveal.Configure(reviewCamera, body.sharedMesh, bodyPaint.sharedMaterials,
                shard.sharedMesh, shardPaint.sharedMaterials, true);
            var turret = clean.Find("TurretYaw");
            var pitch = turret ? turret.Find("GunPitch") : null;
            var barrels = pitch ? pitch.Find("BarrelCluster") : null;
            if (!turret || !pitch || !barrels)
                throw new InvalidOperationException("M05 coastal review: missing accepted decorative hierarchy.");
            var motion = Child(stage.transform, "Scenic motion").gameObject.AddComponent<BulwarkScenicPreview>();
            motion.Configure(reviewCamera, clean, turret, pitch, barrels);
            var graphics = Child(stage.transform, "Graphic cues");
            var accents = new Transform[3];
            var flashes = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                accents[i] = Place(fragment, graphics, $"Graphic accent {i + 1:00}");
                var flash = Child(graphics, $"Graphic flash {i + 1:00}");
                Flash(flash, "Amber", amber, 1.5f);
                Flash(flash, "Pale core", pale, 1f);
                flash.gameObject.SetActive(false);
                flashes[i] = flash;
            }
            graphics.gameObject.SetActive(false);
            director = stage.AddComponent<BulwarkSequenceDirector>();
            director.Configure(reveal, motion, clean, wreck, graphics, accents, flashes);
            director.ConfigureMissionFraming(rotation, size, PlaybackRate);
            if (combinedReview) director.UseExternalReviewClock();

            original = site.gameObject;
            originalHidden = true;
            original.SetActive(false);
        }

        private static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private static Transform Place(GameObject source, Transform parent, string name)
        {
            var instance = Object.Instantiate(source, parent, false);
            instance.name = name;
            instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            return instance.transform;
        }

        private static void Flash(Transform parent, string name, Material paint, float scale)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            obj.name = name;
            obj.GetComponent<Collider>().enabled = false;
            Object.Destroy(obj.GetComponent<Collider>());
            obj.transform.SetParent(parent, false);
            obj.transform.localScale = Vector3.one * scale;
            obj.GetComponent<MeshRenderer>().sharedMaterial = paint;
        }

        private static void ValidateArtOnly(GameObject source)
        {
            foreach (var component in source.GetComponentsInChildren<Component>(true))
                if (!(component is Transform) && !(component is MeshFilter) && !(component is MeshRenderer))
                    throw new InvalidOperationException("M05 coastal review: expected render-only art: " + source.name);
        }

        private static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("M05 coastal review: missing " + path);
            return asset;
        }

        private void EndReview()
        {
            combinedReview = false;
            director = null;
            if (reviewCamera) reviewCamera.enabled = false;
            reviewCamera = null;
            if (stage)
            {
                stage.SetActive(false);
                Destroy(stage);
                stage = null;
            }
            if (originalHidden && original) original.SetActive(true);
            originalHidden = false;
            original = null;
            MissionPause.Release(this);
        }

        private void OnDisable() => EndReview();
    }
}
#endif
