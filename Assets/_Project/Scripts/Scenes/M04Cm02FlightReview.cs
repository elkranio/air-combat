using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AirCombat
{
    // Editor-only cinematic review of a decorative game prop and abstract
    // story-event outcome. No physical weapon, sensing or navigation model.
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
        private bool running, cameraOwned, followWasEnabled, airborneReview;
        private bool invulnerable, checkedCue, cueActive, intercepted, passed;
        private int testBoat = -1; // -1: actual living boats; 0: none; 1..7: isolated visual test
        private string sourceLabel = "";
        private Vector3 cueOrigin;
        private LineRenderer streak;
        private GameObject flash;
        private Material cueMaterial, flashMaterial;
        private float flashAge = -1f;
        // Fixed storyboard beats; deliberately independent of world distances.
        private const float CueBeat = .75f, ResolveBeat = .875f;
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
            if (keys.rKey.wasPressedThisFrame ||
                (running && airborneReview && !launch.FlightActive) ||
                (!launch.FlightActive && (launch.PatrolActive || keys.wKey.wasPressedThisFrame)))
            { if (running) ResetReview(); return; }
            if (MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (keys.f10Key.wasPressedThisFrame) invulnerable = !invulnerable;
            if (keys.f7Key.wasPressedThisFrame && (!running || intercepted || passed))
                testBoat = testBoat >= 7 ? -1 : testBoat + 1;
            if (keys.f8Key.wasPressedThisFrame) BeginReview();
            if (!running) return;
            if (keys.f9Key.wasPressedThisFrame)
            { if (cameraOwned) RestoreCamera(); else TakeCamera(); }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (!intercepted && !passed)
            {
                elapsed = Mathf.Min(duration, elapsed + dt);
                float fraction = elapsed / Mathf.Max(1f, duration);
                Pose(fraction);
                TickStoryCue(fraction);
                if (!intercepted && elapsed >= duration) passed = true;
            }
            TickFlash(dt);
        }

        private void LateUpdate()
        {
            if (!running) return;
            // Launch transitions happen in the encounter's LateUpdate.
            if ((!airborneReview && launch.PatrolActive) || (airborneReview && !launch.FlightActive))
            { ResetReview(); return; }
            if (cameraOwned && view && model && !MissionPause.IsTacticalMapPausedFor(gameObject.scene))
                view.transform.SetPositionAndRotation(model.transform.position + cameraOffset, cameraRotation);
        }

        private void BeginReview()
        {
            if (running) ResetReview();
            elapsed = 0f; running = true; airborneReview = launch.FlightActive;
            checkedCue = cueActive = intercepted = passed = false;
            sourceLabel = "";
            Pose(0f); model.SetActive(true);
            if (!airborneReview) TakeCamera();
        }

        private ShipPatrolUnit SelectStorySource()
        {
            if (testBoat == 0) return null;
            // Actual living actors only. Include inactive entries for stable test IDs,
            // but never let a destroyed actor trigger the event.
            var boats = GetComponentsInChildren<ShipPatrolUnit>(true);
            Array.Sort(boats, (a,b) => string.CompareOrdinal(a.name,b.name));
            for (int i = 0; i < boats.Length; i++)
                if (boats[i] && boats[i].IsAlive && (testBoat < 0 || testBoat == i+1)) return boats[i];
            return null;
        }

        private void TickStoryCue(float fraction)
        {
            if (!checkedCue && fraction >= CueBeat)
            {
                checkedCue = true;
                var boat = SelectStorySource();
                if (boat)
                {
                    cueActive = true; sourceLabel = boat.name;
                    cueOrigin = boat.transform.position;
                    // Read a decorative node, not a ballistic launch socket.
                    foreach (var node in boat.GetComponentsInChildren<Transform>())
                        if (node.name == "Defensive display L") { cueOrigin = node.position; break; }
                    EnsureCueVisual();
                }
            }
            if (!cueActive) return;
            if (fraction >= ResolveBeat)
            {
                cueActive = false;
                if (streak) streak.enabled = false;
                BeginFlash();
                if (!invulnerable) { intercepted = true; model.SetActive(false); }
                return;
            }
            // A nonphysical storyboard streak: fixed normalized animation time,
            // no velocity, aiming, collision, tracking controller or hit test.
            if (streak)
            {
                float t = Mathf.InverseLerp(CueBeat, ResolveBeat, fraction);
                Vector3 end = model.transform.position;
                Vector3 head = Vector3.Lerp(cueOrigin, end, t);
                Vector3 tail = Vector3.Lerp(cueOrigin, end, Mathf.Max(0f, t-.035f));
                streak.SetPosition(0, tail); streak.SetPosition(1, head);
                streak.enabled = true;
            }
        }

        private void EnsureCueVisual()
        {
            if (streak) return;
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader) return; // Missing FX cannot alter the story outcome.
            cueMaterial = new Material(shader) { name = "CM02 storyboard streak" };
            cueMaterial.SetColor("_BaseColor", new Color(1f,.83f,.32f,1f));
            var go = new GameObject("CM02 / storyboard streak", typeof(LineRenderer));
            go.transform.SetParent(transform,false);
            streak = go.GetComponent<LineRenderer>();
            streak.sharedMaterial = cueMaterial; streak.useWorldSpace = true;
            streak.positionCount = 2; streak.startWidth = .4f; streak.endWidth = 1.1f;
            streak.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            streak.receiveShadows = false; streak.enabled = false;
        }

        private void BeginFlash()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader) return;
            if (!flash)
            {
                flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                flash.name = "CM02 / storyboard flash";
                flash.transform.SetParent(transform,false);
                var collider = flash.GetComponent<Collider>();
                if (collider) { collider.enabled = false; Destroy(collider); }
                flashMaterial = new Material(shader) { name = "CM02 storyboard flash" };
                flashMaterial.SetColor("_BaseColor", new Color(1f,.65f,.18f,1f));
                var renderer = flash.GetComponent<Renderer>(); renderer.sharedMaterial = flashMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            flash.transform.position = model.transform.position;
            flash.transform.localScale = Vector3.one * 2f;
            flashAge = 0f; flash.SetActive(true);
        }

        private void TickFlash(float dt)
        {
            if (flashAge < 0f || !flash) return;
            flashAge += dt;
            float t = Mathf.Clamp01(flashAge/.45f);
            flash.transform.localScale = Vector3.one * (2f + 13f * Mathf.Sin(Mathf.PI*t));
            if (t >= 1f) { flash.SetActive(false); flashAge = -1f; }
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
            checkedCue = cueActive = intercepted = passed = false; flashAge = -1f;
            if (streak) streak.enabled = false;
            if (flash) flash.SetActive(false);
            if (model) { model.SetActive(false); model.transform.SetPositionAndRotation(parkedPosition, parkedRotation); }
        }

        private void OnDisable() { if (running) ResetReview(); }
        private void OnDestroy()
        {
            if (streak) Destroy(streak.gameObject);
            if (flash) Destroy(flash);
            if (cueMaterial) Destroy(cueMaterial);
            if (flashMaterial) Destroy(flashMaterial);
        }

        private void OnGUI()
        {
            if (distances == null || MissionPause.IsTacticalMapPausedFor(gameObject.scene) || Event.current.type != EventType.Repaint) return;
            if (!running && launch.PatrolActive && !launch.FlightActive) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            float w = Mathf.Min(630f, Screen.width-24f);
            var r = new Rect((Screen.width-w)*.5f, 48f, w, 48f);
            string state = intercepted ? "INTERCEPTED (REVIEW)" : passed ? "PASSED (REVIEW)" :
                cueActive ? "STORY CUE: " + sourceLabel : running ? $"{elapsed:F1} / {duration:F0}s" : "READY";
            string test = testBoat < 0 ? "LIVE BOATS" : testBoat == 0 ? "NO BOATS (TEST)" : $"BOAT {testBoat} ONLY (TEST)";
            GUI.Box(r, GUIContent.none);
            GUI.Label(new Rect(r.x,r.y,r.width,24), $"CM02 | {state} | {test} | INV {(invulnerable ? "ON" : "OFF")}", label);
            GUI.Label(new Rect(r.x,r.y+24,r.width,24), "F7 test source / F8 replay / F9 camera / F10 invulnerability / R reset", label);
        }
#endif
    }
}
