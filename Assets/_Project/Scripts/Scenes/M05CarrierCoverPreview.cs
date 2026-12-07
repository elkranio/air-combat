using System;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine.InputSystem;
#endif

namespace AirCombat
{
    // Pure exterior animation. No projectiles, collisions or combat simulation.
    [DisallowMultipleComponent]
    public sealed class M05CarrierCoverPreview : MonoBehaviour
    {
        [SerializeField] private Transform[] covers;
        [SerializeField] private Camera gameplayCamera;
        private Vector3[] restPositions, hingeOffsets;
        private Quaternion[] restRotations;
        private bool ready;
        public const int CoverCount = 6;

        public void Configure(Transform[] exteriorCovers, Camera sourceCamera)
        {
            if (exteriorCovers == null || exteriorCovers.Length != CoverCount || !sourceCamera)
                throw new ArgumentException("M05C01: six covers and the existing camera are required.");
            covers = exteriorCovers;
            gameplayCamera = sourceCamera;
        }

        private void Awake()
        {
            if (covers == null || covers.Length != CoverCount) return;
            restPositions = new Vector3[CoverCount];
            restRotations = new Quaternion[CoverCount];
            hingeOffsets = new Vector3[CoverCount];
            for (int i = 0; i < CoverCount; i++)
            {
                if (!covers[i] || covers[i].parent != transform ||
                    !covers[i].TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh)
                {
                    Debug.LogError("M05C01: invalid decorative cover reference.", this);
                    return;
                }
                restPositions[i] = covers[i].localPosition;
                restRotations[i] = covers[i].localRotation;
                Bounds b = filter.sharedMesh.bounds;
                // Opposite rows fold away from their shared centre; a purely visual pivot.
                hingeOffsets[i] = new Vector3(b.center.x, b.min.y, i < 3 ? b.min.z : b.max.z);
            }
            ready = true;
        }

        public void SetCoverVisual(int index, float openness)
        {
            if (!ready || index < 0 || index >= CoverCount || !covers[index]) return;
            float amount = Mathf.Clamp01(openness);
            if (amount <= 0f)
            {
                covers[index].SetLocalPositionAndRotation(restPositions[index], restRotations[index]);
                return;
            }
            Quaternion rotation = restRotations[index] * Quaternion.AngleAxis((index < 3 ? -1f : 1f) * 74f * amount, Vector3.right);
            Vector3 position = restPositions[index] + restRotations[index] * hingeOffsets[index] - rotation * hingeOffsets[index];
            covers[index].SetLocalPositionAndRotation(position, rotation);
        }

        public void ResetCovers()
        {
            for (int i = 0; i < CoverCount; i++) SetCoverVisual(i, 0f);
        }

#if UNITY_EDITOR
        private Camera reviewCamera;
        private float reviewAge;
        private int viewIndex;
        private bool reviewing, openingSequence;
        private const float ReviewDuration = 8.4f;
        internal static float OpeningSequenceDuration => ReviewDuration;
        private const string StoryPropPath = "Assets/_Project/Prefabs/Environment/DC03b_StoryProp.prefab";
        private readonly GameObject[] storyActors = new GameObject[CoverCount];
        private readonly MeshRenderer[] scenicReliefs = new MeshRenderer[CoverCount];
        private readonly bool[] reliefWasEnabled = new bool[CoverCount];
        private readonly Vector3[] actorRest = new Vector3[CoverCount];

        // Review-only stage animation. Copy render data, never instantiate behavior.
        private void CreateStoryActors()
        {
            var prop = AssetDatabase.LoadAssetAtPath<GameObject>(StoryPropPath);
            if (!prop || !prop.TryGetComponent<MeshFilter>(out var source) || !source.sharedMesh ||
                !prop.TryGetComponent<MeshRenderer>(out var paint))
                throw new InvalidOperationException("M05C02b: missing DC03b visual asset.");
            for (int i = 0; i < CoverCount; i++)
            {
                var relief = transform.Find($"CellRelief_{i + 1:00}");
                if (!relief || !relief.TryGetComponent<MeshRenderer>(out var renderer) ||
                    !relief.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh)
                    throw new InvalidOperationException("M05C02b: rebake A2 before entering review.");
                scenicReliefs[i] = renderer;
                reliefWasEnabled[i] = renderer.enabled;
                actorRest[i] = relief.localPosition + Vector3.up *
                    (filter.sharedMesh.bounds.max.y - source.sharedMesh.bounds.max.z);
            }
            for (int i = 0; i < CoverCount; i++)
            {
                var actor = new GameObject($"C02b / scenic actor {i + 1:00}", typeof(MeshFilter), typeof(MeshRenderer));
                storyActors[i] = actor;
                actor.SetActive(false);
                actor.transform.SetParent(transform, false);
                actor.GetComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                actor.GetComponent<MeshRenderer>().sharedMaterials = paint.sharedMaterials;
            }
        }

        private void SampleStoryActors(float time)
        {
            for (int i = 0; i < CoverCount; i++)
            {
                if (!storyActors[i] || !scenicReliefs[i]) continue;
                // Arbitrary local animation poses for the shot, not a flight model.
                float cue = 1.6f + .46f * i;
                float u = Mathf.Clamp01((time - cue) / 2.8f);
                bool started = time >= cue;
                scenicReliefs[i].enabled = reliefWasEnabled[i] && !started;
                storyActors[i].SetActive(started && u < 1f);
                if (!started || u >= 1f) continue;
                float t = Mathf.SmoothStep(0f, 1f, u);
                Vector3 p0 = actorRest[i];
                Vector3 p1 = p0 + new Vector3(0f, 65f, 0f);
                Vector3 p2 = p0 + new Vector3(0f, 90f, 180f);
                Vector3 pos = Vector3.Lerp(Vector3.Lerp(p0, p1, t), Vector3.Lerp(p1, p2, t), t);
                Quaternion pose = Quaternion.Slerp(Quaternion.Euler(-90f, 0f, 0f),
                    Quaternion.Euler(-15f, 0f, 0f), Mathf.SmoothStep(0f, 1f, t));
                storyActors[i].transform.SetLocalPositionAndRotation(pos, pose);
            }
        }

        private void ClearStoryActors()
        {
            for (int i = 0; i < CoverCount; i++)
            {
                if (scenicReliefs[i]) scenicReliefs[i].enabled = reliefWasEnabled[i];
                scenicReliefs[i] = null;
                if (storyActors[i])
                {
                    storyActors[i].SetActive(false);
                    Destroy(storyActors[i]);
                    storyActors[i] = null;
                }
            }
        }

        // C05b reuses the accepted render-only C02b playback, with the
        // caller owning the review camera and exclusive MissionPause.
        internal void BeginOpeningSequence()
        {
            if (!ready || reviewing || openingSequence)
                throw new InvalidOperationException("M05C05b: scenic cover review unavailable.");
            openingSequence = true;
            try
            {
                CreateStoryActors();
                SampleScenicSequence(0f);
            }
            catch
            {
                EndOpeningSequence();
                throw;
            }
        }

        internal void SampleOpeningSequence(float at)
        {
            if (openingSequence) SampleScenicSequence(Mathf.Clamp(at, 0f, ReviewDuration));
        }

        internal void EndOpeningSequence()
        {
            if (!openingSequence) return;
            openingSequence = false;
            ResetCovers();
            ClearStoryActors();
        }

        private void SampleScenicSequence(float at)
        {
            for (int i = 0; i < CoverCount; i++)
            {
                float t = at - i * .065f;
                float opening = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / .85f));
                float closing = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 6.85f) / .85f));
                SetCoverVisual(i, opening * (1f - closing));
            }
            SampleStoryActors(at);
        }

        private void Update()
        {
            if (openingSequence) return;
            var keys = Keyboard.current;
            if (Application.isFocused && keys != null)
            {
                if (keys.f10Key.wasPressedThisFrame)
                {
                    if (reviewing) EndReview(); else BeginReview();
                }
                if (reviewing && keys.f11Key.wasPressedThisFrame)
                {
                    viewIndex = (viewIndex + 1) % 3;
                    FrameReview();
                }
                if (reviewing && keys.f12Key.wasPressedThisFrame)
                {
                    ResetCovers();
                    reviewAge = 0f;
                    SampleStoryActors(0f);
                }
            }
            if (!reviewing) return;
            if (MissionRetry.WasRequestedThisFrame(gameObject.scene)) { EndReview(); return; }
            reviewAge = Mathf.Min(ReviewDuration, reviewAge + Time.unscaledDeltaTime);
            SampleScenicSequence(reviewAge);
        }

        private void BeginReview()
        {
            if (!ready || !gameplayCamera || !MissionPause.CanOpenTacticalMap ||
                !MissionPause.TryAcquire(this, MissionPause.Reason.VisualReview)) return;
            try
            {
                CreateStoryActors();
                var go = new GameObject("M05C02b / temporary review camera", typeof(Camera));
                go.transform.SetParent(transform, false);
                reviewCamera = go.GetComponent<Camera>();
                reviewCamera.enabled = false;
                reviewCamera.CopyFrom(gameplayCamera);
                reviewCamera.targetTexture = null;
                reviewCamera.depth = gameplayCamera.depth + 100f;
                reviewCamera.clearFlags = CameraClearFlags.SolidColor;
                reviewCamera.orthographic = true;
                reviewCamera.farClipPlane = Mathf.Max(gameplayCamera.farClipPlane, 1000f);
                reviewAge = 0f;
                viewIndex = 0;
                reviewing = true;
                FrameReview();
                reviewCamera.enabled = true;
            }
            catch
            {
                EndReview();
                throw;
            }
        }

        private void FrameReview()
        {
            if (!reviewCamera) return;
            Vector3 point = transform.TransformPoint(viewIndex == 2 ? new Vector3(0f, 22f, 0f) : new Vector3(0f, 26f, -128f));
            Quaternion rotation = Quaternion.Euler(50f, 0f, 0f);
            reviewCamera.transform.SetPositionAndRotation(point - rotation * Vector3.forward * 280f, rotation);
            float aspect = Mathf.Max(.2f, gameplayCamera.aspect);
            reviewCamera.orthographicSize = viewIndex == 0 ? Mathf.Max(27f, 33f / aspect) :
                viewIndex == 1 ? 80f : Mathf.Max(145f, 165f / aspect);
        }

        private void EndReview()
        {
            reviewing = false;
            ResetCovers();
            ClearStoryActors();
            if (reviewCamera)
            {
                reviewCamera.enabled = false;
                Destroy(reviewCamera.gameObject);
                reviewCamera = null;
            }
            MissionPause.Release(this);
        }

        private void OnGUI()
        {
            if (!reviewing) return;
            GUI.Box(new Rect(12f, 12f, 445f, 62f), GUIContent.none);
            GUI.Label(new Rect(22f, 17f, 425f, 22f), "M05C02b / SCENIC SEQUENCE — VISUAL REVIEW");
            string view = viewIndex == 0 ? "DETAIL" : viewIndex == 1 ? "GAME SCALE" : "FULL SHIP";
            GUI.Label(new Rect(22f, 40f, 425f, 22f), $"F10 EXIT  |  F11 {view}  |  F12 REPLAY");
        }
#endif

        private void OnDisable()
        {
#if UNITY_EDITOR
            if (openingSequence) EndOpeningSequence();
            else if (reviewing || reviewCamera) EndReview();
            else ResetCovers();
#else
            ResetCovers();
#endif
        }
    }
}
