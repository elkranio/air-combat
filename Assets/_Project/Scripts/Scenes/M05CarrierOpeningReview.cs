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
    // C05a-d: combined visual storyboard. Editor review only.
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
        // Non-null only during the automatic mission playback. Manual F5
        // review still owns its existing scrub/replay controls.
        private Action<bool, bool> missionStoryEnded;

        internal bool TryBeginMissionStory(Action<bool, bool> ended)
        {
            if (ended == null || reviewing || !BeginReview()) return false;
            missionStoryEnded = ended;
            return true;
        }

        internal void CancelMissionStory()
        {
            if (missionStoryEnded == null) return;
            // Retry/teardown is not a successful cinematic completion.
            missionStoryEnded = null;
            EndReview();
        }
        private const float OpeningHold = .6f;
        private const float LiftDuration = 2.2f;
        private const float DepartureHold = .2f;
        private const float DepartureSpacing = 1.05f;
        private const float DepartureDuration = 2.6f;
        // Two visible departures are sufficient to establish this story beat.
        // Front bays 04 and 05; the other four stay on the raised platform.
        private static readonly int[] DepartureBays = { 3, 4 };
        private static float LiftStart => OpeningHold + M05CarrierCoverPreview.OpeningSequenceDuration;
        private static float FirstDeparture => LiftStart + LiftDuration + DepartureHold;
        private static float SequenceDuration => FirstDeparture + DepartureSpacing + DepartureDuration;
        private float aircraftSeat;
        private M05CarrierCoverPreview coverPreview;
        private Camera reviewCamera;
        private M05CoastalStoryboardReview coastReview;
        private Vector3 carrierViewPosition;
        private Quaternion carrierViewRotation;
        private float carrierViewSize;
        private const float CameraTransferDuration = .7f;
        private float CoastalStart => SequenceDuration + CameraTransferDuration;
        private float FullDuration => CoastalStart + (coastReview ? coastReview.CombinedDuration : 0f);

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
            Debug.Log("M05C05d: Play, F5 combined storyboard, F12 replay, Space pause, arrows scrub, F5 exit.");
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
            if (missionStoryEnded != null)
            {
                // The story runs without scrub/replay controls, using the
                // unscaled clock while gameplay is paused. Only F9 skips it.
                if (focused && keys.f9Key.wasPressedThisFrame)
                    EndReview(storyCompleted: true, storySkipped: true);
                else if (reviewAge >= FullDuration)
                    EndReview(storyCompleted: true);
                else
                    reviewAge = Mathf.Min(FullDuration, reviewAge + Time.unscaledDeltaTime);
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
            reviewAge = Mathf.Clamp(reviewAge, 0f, FullDuration);
        }

        private void LateUpdate()
        {
            if (!reviewing) return;
            if (missionStoryEnded == null)
            {
                SampleCombinedSequence(reviewAge);
                return;
            }
            try { SampleCombinedSequence(reviewAge); }
            catch (Exception ex)
            {
                Debug.LogException(ex, this);
                EndReview();
            }
        }

        private bool BeginReview()
        {
            if (!MissionPause.CanOpenTacticalMap ||
                !MissionPause.TryAcquire(this, MissionPause.Reason.VisualReview)) return false;
            try
            {
                BuildTableau();
                var roots = gameObject.scene.GetRootGameObjects();
                coastReview = roots.SelectMany(r => r.GetComponentsInChildren<M05CoastalStoryboardReview>(false)).Single();
                coastReview.BeginCombinedReview();
                reviewing = true;
                Debug.Log("M05C05d: combined visual storyboard ready.", this);
                return true;
            }
            catch (Exception ex)
            {
                EndReview();
                Debug.LogException(ex, this);
                return false;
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
            aircraftSeat = -filter.sharedMesh.bounds.min.y;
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
                aircraft[i].transform.SetLocalPositionAndRotation(Vector3.up * aircraftSeat, Quaternion.identity);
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
            carrierViewPosition = reviewCamera.transform.position;
            carrierViewRotation = reviewCamera.transform.rotation;
            carrierViewSize = reviewCamera.orthographicSize;
            reviewCamera.enabled = true;
        }

        private void ResetTableau()
        {
            reviewAge = 0f;
            paused = false;
            if (scenicCaptured && coverPreview) SampleSequence(0f);
            if (reviewCamera) ApplyCarrierView();
        }

        private void ApplyCarrierView()
        {
            reviewCamera.transform.SetPositionAndRotation(carrierViewPosition, carrierViewRotation);
            reviewCamera.orthographicSize = carrierViewSize;
        }

        private void SampleCombinedSequence(float at)
        {
            SampleSequence(Mathf.Min(at, SequenceDuration));
            Vector3 coastalPosition = default;
            float coastalSize = 0f;
            bool sampled = coastReview && coastReview.SampleCombinedReview(Mathf.Max(0f, at - CoastalStart),
                out coastalPosition, out coastalSize);
            if (!sampled || at <= SequenceDuration)
            {
                // A failed coastal stage must not be reported as a played story.
                // Start() may not yet have run on the first frame; allow that.
                if (!sampled && missionStoryEnded != null && at > SequenceDuration)
                    throw new InvalidOperationException("M05 story: coastal storyboard unavailable.");
                ApplyCarrierView();
                return;
            }
            // A short editorial move between two independently staged scenes.
            // The camera never rotates and no intervening story action is simulated.
            float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(SequenceDuration, CoastalStart, at));
            reviewCamera.transform.SetPositionAndRotation(
                Vector3.Lerp(carrierViewPosition, coastalPosition, u), carrierViewRotation);
            reviewCamera.orthographicSize = Mathf.Lerp(carrierViewSize, coastalSize, u);
        }

        // Fixed visual keyframes sampled from the same clock as the cover review.
        // No flight controller, physics, collision or combat actor is involved.
        // Keep the temporary models under their original sockets even in the air:
        // scrubbing and teardown never require changing their hierarchy.
        private void SampleSequence(float at)
        {
            coverPreview.SampleOpeningSequence(at - OpeningHold);
            float raise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LiftStart, LiftStart + LiftDuration, at));
            lift.localPosition = Vector3.Lerp(lowerLift, previousLift, raise);
            for (int i = 0; i < aircraft.Length; i++)
                aircraft[i].transform.SetLocalPositionAndRotation(Vector3.up * aircraftSeat, Quaternion.identity);

            for (int i = 0; i < DepartureBays.Length; i++)
            {
                var actor = aircraft[DepartureBays[i]].transform;
                float age = at - FirstDeparture - i * DepartureSpacing;
                if (age <= 0f) continue;
                float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / .85f));
                float drift = Mathf.Clamp01((age - .45f) / (DepartureDuration - .45f));
                // Decorative lift-off, followed by a forward slide in ship space.
                // The accepted 180-degree shot orientation establishes screen direction.
                Vector3 offset = Vector3.up * (32f * rise + 12f * drift)
                    + Vector3.forward * (205f * drift * drift);
                actor.SetLocalPositionAndRotation(Vector3.up * aircraftSeat + offset,
                    Quaternion.Euler(-7f * Mathf.Sin(Mathf.PI * drift), 0f, 0f));
            }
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

        private void EndReview(bool storyCompleted = false, bool storySkipped = false)
        {
            var ended = missionStoryEnded;
            missionStoryEnded = null;
            reviewing = false;
            if (coastReview) coastReview.EndCombinedReview();
            coastReview = null;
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
            // Release camera, staged objects and pause before handing authority back.
            ended?.Invoke(storyCompleted, storySkipped);
        }

        private void OnGUI()
        {
            if (!reviewing) return;
            GUI.Label(new Rect(Mathf.Max(12f, Screen.width - 660f), Screen.height - 36f, 648f, 24f),
                missionStoryEnded != null ? "M05 / F9 SKIP CUTSCENE (DEBUG)" :
                $"C05d / {reviewAge:F1}/{FullDuration:F1}s   ·   F5 Exit   ·   F12 Replay   ·   Space Pause   ·   Arrows Scrub");
        }

        private void OnDisable() => EndReview();
    }
}
#endif
