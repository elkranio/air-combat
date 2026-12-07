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
    // C05a/b: opening tableau and existing scenic playback. Editor review only.
    // Uses the existing art and never writes scene, prefab or gameplay state.
    [DisallowMultipleComponent]
    public sealed class M05CarrierOpeningReview : MonoBehaviour
    {
        private const string Root = "Assets/_Project/";
        private const string ScenePath = Root + "Scenes/Missions/Mission05_Airshow.unity";
        private const string HarrierPath = Root + "Prefabs/Aircraft/DC07_B_Harrier.prefab";
        private const string ShipName = "M05 / Dominion carrier exterior (C01)";
        private readonly GameObject[] aircraft = new GameObject[6];
        private Transform ship, lift;
        private Vector3 previousLift, lowerLift;
        private Quaternion previousShipRotation;
        private bool liftCaptured, shipCaptured, reviewing, paused, scenicCaptured;
        private float reviewAge;
        private const float OpeningHold = .6f;
        private M05CarrierCoverPreview coverPreview;
        private Camera reviewCamera;

        [MenuItem("Air Combat/Authoring/Carrier/M05 Opening tableau review (F5 in Play)")]
        public static void OpenMission()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("M05C05a: exit Play Mode first.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("M05C05a: save or discard dirty scenes first.");
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
                throw new InvalidOperationException("M05C05a: missing saved M05 scene.");
            if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().path != ScenePath)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Debug.Log("M05C05b: Play, F5 opening sequence, F12 replay, Space pause, arrows scrub, F5 exit.");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AttachToEditorPlaySession()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) return;
            var host = new GameObject("M05 / temporary carrier opening review");
            SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<M05CarrierOpeningReview>();
        }

        private void Update()
        {
            var keys = Keyboard.current;
            bool focused = Application.isFocused && keys != null;
            if (reviewing && (!MissionPause.IsOwnedBy(this, MissionPause.Reason.VisualReview) ||
                MissionRetry.WasRequestedThisFrame(gameObject.scene) ||
                (focused && keys.rKey.wasPressedThisFrame)))
            {
                EndReview();
                return;
            }
            if (focused && keys.f5Key.wasPressedThisFrame)
            {
                if (reviewing) EndReview(); else BeginReview();
                return;
            }
            if (!reviewing) return;
            if (focused && keys.f12Key.wasPressedThisFrame)
            {
                ResetTableau();
                return;
            }
            if (focused && keys.spaceKey.wasPressedThisFrame) paused = !paused;
            if (focused && (keys.leftArrowKey.isPressed || keys.rightArrowKey.isPressed))
            {
                paused = true;
                reviewAge += (keys.rightArrowKey.isPressed ? 1f : -1f) * Time.unscaledDeltaTime;
            }
            else if (!paused) reviewAge += Time.unscaledDeltaTime;
            reviewAge = Mathf.Clamp(reviewAge, 0f, OpeningHold + M05CarrierCoverPreview.OpeningSequenceDuration);
            coverPreview.SampleOpeningSequence(reviewAge - OpeningHold);
        }

        private void BeginReview()
        {
            if (!MissionPause.CanOpenTacticalMap ||
                !MissionPause.TryAcquire(this, MissionPause.Reason.VisualReview)) return;
            try
            {
                BuildTableau();
                reviewing = true;
                Debug.Log("M05C05b: opening sequence ready; six render-only Harriers, lift down.", this);
            }
            catch (Exception ex)
            {
                EndReview();
                Debug.LogException(ex, this);
            }
        }

        private void BuildTableau()
        {
            var roots = gameObject.scene.GetRootGameObjects();
            ship = roots.Single(r => r.name == ShipName).transform;
            var rig = roots.SelectMany(r => r.GetComponentsInChildren<CombatCameraRig>(false)).Single();
            var source = rig.ViewCamera;
            coverPreview = ship.GetComponent<M05CarrierCoverPreview>();
            lift = ship.Find("GroupLift");
            var lower = ship.Find("LiftLower");
            if (!source || !source.orthographic || !coverPreview || !lift || !lower || lower.parent != lift.parent)
                throw new InvalidOperationException("M05C05a: expected saved carrier, lift and gameplay camera.");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HarrierPath);
            if (!prefab) throw new InvalidOperationException("M05C05a: missing accepted Harrier art.");
            foreach (var component in prefab.GetComponentsInChildren<Component>(true))
                if (!(component is Transform) && !(component is MeshFilter) && !(component is MeshRenderer))
                    throw new InvalidOperationException("M05C05a: Harrier must remain render-only.");
            var filter = prefab.GetComponent<MeshFilter>();
            if (!filter || !filter.sharedMesh)
                throw new InvalidOperationException("M05C05a: missing Harrier mesh.");
            float seat = -filter.sharedMesh.bounds.min.y;
            var sockets = new Transform[aircraft.Length];
            for (int i = 0; i < sockets.Length; i++)
            {
                sockets[i] = lift.Find($"VTOL_{i + 1:00}");
                if (!sockets[i] || sockets[i].childCount != 0)
                    throw new InvalidOperationException($"M05C05a: expected empty bay {i + 1:00}.");
            }

            // Capture the existing pose before mutating any scene object.
            previousLift = lift.localPosition;
            lowerLift = lower.localPosition;
            liftCaptured = true;
            previousShipRotation = ship.rotation;
            shipCaptured = true;
            // User-selected opposite visual orientation for this shot only.
            ship.rotation = Quaternion.AngleAxis(180f, Vector3.up) * previousShipRotation;
            for (int i = 0; i < aircraft.Length; i++)
            {
                aircraft[i] = Object.Instantiate(prefab, sockets[i], false);
                aircraft[i].name = $"C05a / scenic Harrier {i + 1:00}";
                aircraft[i].transform.SetLocalPositionAndRotation(Vector3.up * seat, Quaternion.identity);
            }
            coverPreview.BeginOpeningSequence();
            scenicCaptured = true;
            ResetTableau();

            var go = new GameObject("C05a / temporary review camera", typeof(Camera));
            go.transform.SetParent(transform, false);
            reviewCamera = go.GetComponent<Camera>();
            reviewCamera.enabled = false;
            reviewCamera.CopyFrom(source);
            reviewCamera.targetTexture = null;
            reviewCamera.depth = source.depth + 100f;
            reviewCamera.clearFlags = CameraClearFlags.SolidColor;
            reviewCamera.farClipPlane = Mathf.Max(source.farClipPlane, 1000f);
            FrameShip(ship, source);
            reviewCamera.enabled = true;
        }

        private void ResetTableau()
        {
            if (liftCaptured && lift) lift.localPosition = lowerLift;
            reviewAge = 0f;
            paused = false;
            if (scenicCaptured && coverPreview) coverPreview.SampleOpeningSequence(0f);
        }

        private void FrameShip(Transform ship, Camera source)
        {
            // Fit the static visual silhouette, retaining the actual game camera angle.
            var rotation = source.transform.rotation;
            var right = rotation * Vector3.right;
            var up = rotation * Vector3.up;
            var forward = rotation * Vector3.forward;
            Vector3 origin = ship.position;
            float minX = float.PositiveInfinity, minY = float.PositiveInfinity;
            float maxX = float.NegativeInfinity, maxY = float.NegativeInfinity;
            foreach (var renderer in ship.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (!renderer.enabled) continue;
                Bounds b = renderer.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = b.center - origin + Vector3.Scale(b.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    float x = Vector3.Dot(p, right), y = Vector3.Dot(p, up);
                    minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
                    minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
                }
            }
            if (float.IsInfinity(minX)) throw new InvalidOperationException("M05C05a: no visible carrier art.");
            Vector3 center = origin + right * ((minX + maxX) * .5f) + up * ((minY + maxY) * .5f);
            reviewCamera.transform.SetPositionAndRotation(center - forward * 350f, rotation);
            reviewCamera.orthographic = true;
            float aspect = Mathf.Max(.2f, source.aspect);
            reviewCamera.orthographicSize = Mathf.Max(source.orthographicSize,
                1.10f * Mathf.Max((maxY - minY) * .5f, (maxX - minX) * .5f / aspect));
        }

        private void EndReview()
        {
            reviewing = false;
            if (reviewCamera)
            {
                reviewCamera.enabled = false;
                Destroy(reviewCamera.gameObject);
                reviewCamera = null;
            }
            foreach (var actor in aircraft)
                if (actor)
                {
                    // OnDisable also runs during scene teardown, when Unity
                    // forbids reparenting to the deactivating review host.
                    // The actors are owned by this review even under the lift.
                    actor.SetActive(false);
                    Destroy(actor);
                }
            Array.Clear(aircraft, 0, aircraft.Length);
            if (scenicCaptured && coverPreview) coverPreview.EndOpeningSequence();
            scenicCaptured = false;
            if (shipCaptured && ship) ship.rotation = previousShipRotation;
            shipCaptured = false;
            ship = null;
            if (liftCaptured && lift) lift.localPosition = previousLift;
            liftCaptured = false;
            lift = null;
            coverPreview = null;
            MissionPause.Release(this);
        }

        private void OnGUI()
        {
            if (!reviewing) return;
            GUI.Label(new Rect(Mathf.Max(12f, Screen.width - 660f), Screen.height - 36f, 648f, 24f),
                $"C05b / {reviewAge:F1}s   ·   F5 Exit   ·   F12 Replay   ·   Space Pause   ·   Arrows Scrub");
        }

        private void OnDisable() => EndReview();
    }
}
#endif
