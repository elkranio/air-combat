using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Editor-only cinematic review of a decorative game prop. Not a weapon,
    // navigation controller, combat target or mission objective.
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(900)]
    public sealed class M04Cm02FlightReview : MonoBehaviour
    {
        [SerializeField] private GameObject model;
        [SerializeField] private Transform player;
        [SerializeField] private Camera view;
        [SerializeField] private M04AirfieldLaunch launch;
        [SerializeField] private Vector3[] frames;
        [SerializeField, Min(1f)] private float duration = 32f;

#if UNITY_EDITOR
        private ArcadeCameraFollow follow;
        private bool running, cameraOwned, followWasEnabled;
        private float elapsed;
        private Vector3 cameraOffset, parkedPosition;
        private Quaternion cameraRotation, parkedRotation;
        private float[] distances;
        private GUIStyle label;

        public void ConfigureForAuthoring(GameObject prop, Transform aircraft, Camera camera,
            M04AirfieldLaunch airfield, Vector3[] bakedFrames)
        {
            model = prop; player = aircraft; view = camera; launch = airfield; frames = bakedFrames;
        }

        private void Start()
        {
            if (!model || !player || !view || !launch || frames == null || frames.Length < 2)
            { Debug.LogError("CM02-FLIGHT: missing visual-review references.", this); enabled = false; return; }
            follow = view.GetComponent<ArcadeCameraFollow>();
            if (!follow) { Debug.LogError("CM02-FLIGHT: missing camera follow.", this); enabled = false; return; }
            parkedPosition = model.transform.position; parkedRotation = model.transform.rotation;
            distances = new float[frames.Length];
            for (int i = 1; i < frames.Length; i++)
                distances[i] = distances[i-1] + Vector3.Distance(frames[i-1], frames[i]);
            model.SetActive(false);
        }

        private void Update()
        {
            if (distances == null || !Application.isFocused) return;
            var keys = Keyboard.current;
            if (keys == null) return;
            if (launch.PatrolActive || keys.rKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame)
            { if (running) ResetReview(); return; }
            if (MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (keys.f8Key.wasPressedThisFrame) BeginReview();
            if (!running) return;
            if (keys.f9Key.wasPressedThisFrame)
            { if (cameraOwned) RestoreCamera(); else TakeCamera(); }
            elapsed = Mathf.Min(duration, elapsed + Time.deltaTime);
            Pose(elapsed / Mathf.Max(1f, duration));
        }

        private void LateUpdate()
        {
            if (!running) return;
            // Launch transitions happen in the encounter's LateUpdate.
            if (launch.PatrolActive) { ResetReview(); return; }
            if (cameraOwned && view && model && !MissionPause.IsTacticalMapPausedFor(gameObject.scene))
                view.transform.SetPositionAndRotation(model.transform.position + cameraOffset, cameraRotation);
        }

        private void BeginReview()
        {
            if (running) ResetReview();
            elapsed = 0f; running = true;
            Pose(0f); model.SetActive(true); TakeCamera();
        }

        private void Pose(float fraction)
        {
            // Interpolate a baked, authored animation timeline. No scene queries,
            // obstacle avoidance, sensing or dynamic guidance at runtime.
            float d = Mathf.Clamp01(fraction) * distances[distances.Length-1];
            int next = Array.BinarySearch(distances, d);
            if (next < 0) next = ~next;
            next = Mathf.Clamp(next, 1, frames.Length-1);
            int prev = next-1;
            float t = Mathf.InverseLerp(distances[prev], distances[next], d);
            Vector3 a = frames[Mathf.Max(0, prev-1)], b = frames[Mathf.Min(frames.Length-1, next+1)];
            Vector3 tangent = Vector3.Lerp(frames[next]-a, b-frames[prev], t);
            tangent.y = 0f;
            Quaternion rotation = tangent.sqrMagnitude > .001f ? Quaternion.LookRotation(tangent) : model.transform.rotation;
            model.transform.SetPositionAndRotation(Vector3.Lerp(frames[prev], frames[next], t), rotation);
        }

        private void TakeCamera()
        {
            if (cameraOwned || !follow || !view || !player) return;
            cameraOffset = view.transform.position - player.position;
            cameraRotation = view.transform.rotation;
            followWasEnabled = follow.enabled;
            follow.enabled = false; cameraOwned = true;
        }

        private void RestoreCamera()
        {
            if (!cameraOwned) return;
            cameraOwned = false;
            if (follow)
            {
                follow.enabled = followWasEnabled;
                if (followWasEnabled) follow.SnapToAircraft();
            }
        }

        private void ResetReview()
        {
            RestoreCamera(); running = false; elapsed = 0f;
            if (model) { model.SetActive(false); model.transform.SetPositionAndRotation(parkedPosition, parkedRotation); }
        }

        private void OnDisable() { if (running) ResetReview(); }

        private void OnGUI()
        {
            if (!running || MissionPause.IsTacticalMapPausedFor(gameObject.scene) || Event.current.type != EventType.Repaint) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            float w = Mathf.Min(630f, Screen.width-24f);
            var r = new Rect((Screen.width-w)*.5f, 12f, w, 30f);
            string state = elapsed >= duration ? "END OF REVIEW" : $"{elapsed:F1} / {duration:F0}s";
            GUI.Box(r, GUIContent.none); GUI.Label(r, $"CM02 VISUAL | {state} | F8 replay / F9 camera / R reset", label);
        }
#endif
    }
}
