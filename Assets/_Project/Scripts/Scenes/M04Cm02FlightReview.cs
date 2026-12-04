using System;
using System.Collections.Generic;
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
        [Header("Fictional review event / picture in picture")]
        [SerializeField, Min(1f)] private float storyZoneRadius = 900f;
        [SerializeField, Min(3.2f)] private float reviewResolveSeconds = 3.2f;
        [SerializeField] private bool showLaunchInset = true;

#if UNITY_EDITOR
        private ArcadeCameraFollow follow;
        private bool running, cameraOwned, followWasEnabled, airborneReview;
        private bool invulnerable, cueActive, intercepted, passed;
        private ShipPatrolUnit[] reviewBoats;
        private bool[] usedCue;
        private float cueAge;
        private ShipPatrolUnit insetBoat;
        private Camera insetCamera;
        private RenderTexture insetTexture;
        private float insetRemaining;
        // Authored local visual beats, independent of the abstract story result.
        private const float TurnSeconds = .8f, PrepSeconds = .4f, DepartureSeconds = 1.1f;
        private const float LaunchBeat = TurnSeconds + PrepSeconds;
        private const float VisualEnd = LaunchBeat + DepartureSeconds;
        private const float InsetSeconds = 3.0f;
        private const float ArrivalVignetteSeconds = .85f;
        private sealed class LaunchPose
        {
            public Transform swivel, display;
            public Quaternion rest, facing;
            public bool wasVisible, detached;
        }
        private readonly List<LaunchPose> launchPoses = new List<LaunchPose>();
        private LaunchPose launchPose;
        private GameObject departingProp;
        private bool arrivalStaged;
        private Vector3 arrivalVisualOffset;
        private Vector3 departureOrigin, departureDirection, smokeOrigin;
        private Quaternion departureRotation;
        private GameObject[] smoke;
        private Material smokeMaterial;
        private int testBoat = -1; // -1: actual living boats; 0: none; 1..7: isolated visual test
        private string sourceLabel = "";
        private GameObject flash;
        private Material flashMaterial;
        private float flashAge = -1f;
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
            if (keys.f6Key.wasPressedThisFrame) showLaunchInset = !showLaunchInset;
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
                TickStoryCue(dt);
                if (!intercepted && !cueActive && elapsed >= duration) passed = true;
            }
            TickFlash(dt);
            TickInset(dt);
        }

        private void LateUpdate()
        {
            if (!running) return;
            // Launch transitions happen in the encounter's LateUpdate.
            if ((!airborneReview && launch.PatrolActive) || (airborneReview && !launch.FlightActive))
            { ResetReview(); return; }
            bool paused = MissionPause.IsTacticalMapPausedFor(gameObject.scene);
            if (cameraOwned && view && model && !paused)
                view.transform.SetPositionAndRotation(model.transform.position + cameraOffset, cameraRotation);
            if (insetCamera)
            {
                insetCamera.enabled = !paused && showLaunchInset && insetRemaining > 0f;
                if (insetCamera.enabled && insetBoat && insetBoat.IsAlive)
                {
                    Vector3 center = insetBoat.transform.position + Vector3.up * 2f;
                    Quaternion rotation = view.transform.rotation;
                    insetCamera.transform.SetPositionAndRotation(center - rotation * Vector3.forward * 90f, rotation);
                }
            }
        }

        private void BeginReview()
        {
            if (running) ResetReview();
            elapsed = 0f; running = true; airborneReview = launch.FlightActive;
            cueActive = intercepted = passed = false;
            sourceLabel = ""; cueAge = 0f;
            // Stable IDs across this run; never allow a dead boat to start a cue.
            reviewBoats = GetComponentsInChildren<ShipPatrolUnit>(true);
            Array.Sort(reviewBoats, (a,b) => string.CompareOrdinal(a.name,b.name));
            usedCue = new bool[reviewBoats.Length];
            Pose(0f); model.SetActive(true);
            if (!airborneReview) TakeCamera();
        }

        private int SelectStorySource()
        {
            if (testBoat == 0 || reviewBoats == null) return -1;
            // A circular game-event trigger, not a physical sensor or weapon range.
            // First entry wins; if multiple zones overlap in this frame, prefer
            // the nearest eligible actor for a readable shot.
            float best = storyZoneRadius * storyZoneRadius;
            int selected = -1;
            for (int i = 0; i < reviewBoats.Length; i++)
            {
                var boat = reviewBoats[i];
                if (!boat || !boat.IsAlive || usedCue[i] || (testBoat > 0 && testBoat != i+1)) continue;
                Vector3 delta = boat.transform.position - model.transform.position; delta.y = 0f;
                float d = delta.sqrMagnitude;
                if (d <= best && (selected < 0 || d < best)) { selected = i; best = d; }
            }
            return selected;
        }

        private void TickStoryCue(float dt)
        {
            if (!cueActive)
            {
                if (elapsed >= duration) return;
                int index = SelectStorySource();
                if (index < 0) return;
                usedCue[index] = true;
                var boat = reviewBoats[index];
                cueActive = true; cueAge = 0f; sourceLabel = boat.name;
                BeginLaunchVisual(boat);
                BeginInset(boat);
                return;
            }
            cueAge += dt;
            float resolveAt = Mathf.Max(3.2f, reviewResolveSeconds);
            TickLaunchVisual();
            TickArrivalVignette(resolveAt);
            if (cueAge >= resolveAt)
            {
                cueActive = false;
                StopLaunchEffects();
                BeginFlash();
                if (!invulnerable) { intercepted = true; model.SetActive(false); }
            }
        }

        private void BeginLaunchVisual(ShipPatrolUnit boat)
        {
            StopLaunchEffects();
            launchPose = null;
            var swivel = boat.transform.Find("SHIP02 armament visual/Defensive swivel");
            var display = swivel ? swivel.Find("Defensive display L") : null;
            var filter = display ? display.GetComponent<MeshFilter>() : null;
            var renderer = display ? display.GetComponent<MeshRenderer>() : null;
            if (!swivel || !display || !filter || !filter.sharedMesh || !renderer)
            {
                Debug.LogWarning("SHIP10: missing SHIP09 decorative hierarchy; story result unchanged.", boat);
                return;
            }
            // Cosmetic facing only: one staged pose, no tracking, lead or guidance.
            Vector3 direction = model.transform.position - swivel.position;
            direction.y = 0f;
            Quaternion facing = direction.sqrMagnitude > .001f
                ? Quaternion.Inverse(swivel.parent.rotation) * Quaternion.LookRotation(direction)
                : swivel.localRotation;
            launchPose = new LaunchPose { swivel = swivel, display = display, rest = swivel.localRotation,
                facing = facing, wasVisible = display.gameObject.activeSelf };
            launchPoses.Add(launchPose);
        }

        private void TickLaunchVisual()
        {
            var pose = launchPose;
            if (pose == null) return;
            if (pose.swivel && insetBoat && insetBoat.IsAlive)
                pose.swivel.localRotation = Quaternion.Slerp(pose.rest, pose.facing,
                    Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(cueAge / TurnSeconds)));
            if (cueAge < TurnSeconds) return;
            if (!pose.detached && pose.display && insetBoat && insetBoat.IsAlive)
            {
                smokeOrigin = pose.display.position;
                if (cueAge >= LaunchBeat)
                {
                    pose.detached = true;
                    departureOrigin = pose.display.position;
                    departureRotation = pose.display.rotation;
                    departureDirection = departureRotation * Vector3.forward;
                    var filter = pose.display.GetComponent<MeshFilter>();
                    var renderer = pose.display.GetComponent<MeshRenderer>();
                    // A mesh-only copy reused by both cinematic shots. No projectile component.
                    departingProp = new GameObject("SHIP10 / decorative departure", typeof(MeshFilter), typeof(MeshRenderer));
                    departingProp.GetComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                    departingProp.GetComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
                    departingProp.transform.localScale = pose.display.lossyScale;
                    departingProp.transform.SetPositionAndRotation(departureOrigin, departureRotation);
                    pose.display.gameObject.SetActive(false);
                }
            }
            if ((pose.detached || (insetBoat && insetBoat.IsAlive)) && cueAge < VisualEnd)
                TickSmoke();
            else HideSmoke();
            if (departingProp && !arrivalStaged)
            {
                float t = Mathf.Clamp01((cueAge - LaunchBeat) / DepartureSeconds);
                // Ease-in of a local animation, then leave the inset. Never steered toward CM02.
                Vector3 travel = departureDirection * (52f * t * t) + Vector3.up * (8f * t);
                departingProp.transform.SetPositionAndRotation(departureOrigin + travel, departureRotation);
                if (t >= 1f) departingProp.SetActive(false);
            }
        }

        private void TickArrivalVignette(float resolveAt)
        {
            // Second cinematic shot: reuse the same art as a CM02-local visual FX.
            // The off-screen transition is deliberately omitted. No world-space
            // trajectory, target prediction, steering, collision or weapon model.
            float startAt = Mathf.Max(VisualEnd, resolveAt - ArrivalVignetteSeconds);
            if (!departingProp || cueAge < startAt) return;
            var prop = departingProp.transform;
            if (!arrivalStaged)
            {
                arrivalStaged = true;
                // Stage the second shot on the same side as the actual first shot.
                // Freeze the visual offset in world axes; CM02's yaw must not rotate it.
                Vector3 side = departureOrigin - model.transform.position;
                side.y = 0f;
                if (side.sqrMagnitude < .001f)
                {
                    side = -departureDirection;
                    side.y = 0f;
                }
                if (side.sqrMagnitude < .001f) side = Vector3.back;
                arrivalVisualOffset = side.normalized * 68f;
                prop.rotation = Quaternion.LookRotation(-arrivalVisualOffset, Vector3.up);
            }
            float t = Mathf.InverseLerp(startAt, resolveAt, cueAge);
            // Screen-local cinematic cue with a fixed world-oriented offset.
            // The unseen transition and story result remain abstract.
            prop.position = model.transform.position + Vector3.Lerp(arrivalVisualOffset, Vector3.zero, t);
            departingProp.SetActive(true);
        }

        private void TickSmoke()
        {
            if (smoke == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (!shader) return;
                smokeMaterial = new Material(shader) { name = "SHIP10 placeholder smoke" };
                smokeMaterial.SetColor("_BaseColor", new Color(.64f,.65f,.64f,1f));
                smoke = new GameObject[4];
                for (int i = 0; i < smoke.Length; i++)
                {
                    var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    puff.name = "SHIP10 / smoke placeholder";
                    var collider = puff.GetComponent<Collider>();
                    if (collider) { collider.enabled = false; Destroy(collider); }
                    var renderer = puff.GetComponent<Renderer>(); renderer.sharedMaterial = smokeMaterial;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    puff.SetActive(false); smoke[i] = puff;
                }
            }
            for (int i = 0; i < smoke.Length; i++)
            {
                float age = cueAge - TurnSeconds - i * .09f;
                float t = Mathf.Clamp01(age / .9f);
                var puff = smoke[i];
                bool visible = age >= 0f && age < .9f;
                puff.SetActive(visible);
                if (!visible) continue;
                puff.transform.position = smokeOrigin + new Vector3((i - 1.5f) * .8f * t, t * 2f, -i * .5f * t);
                puff.transform.localScale = Vector3.one * Mathf.Max(.05f, (1f + 4f * t) * (1f - t));
            }
        }

        private void HideSmoke()
        {
            if (smoke != null) foreach (var puff in smoke) if (puff) puff.SetActive(false);
        }

        private void StopLaunchEffects()
        {
            if (departingProp) { departingProp.SetActive(false); Destroy(departingProp); }
            departingProp = null; arrivalStaged = false; arrivalVisualOffset = Vector3.zero; HideSmoke();
        }

        private void RestoreLaunchVisuals()
        {
            StopLaunchEffects();
            foreach (var pose in launchPoses)
            {
                if (pose.swivel) pose.swivel.localRotation = pose.rest;
                if (pose.display) pose.display.gameObject.SetActive(pose.wasVisible);
            }
            launchPoses.Clear(); launchPose = null;
        }

        private void BeginInset(ShipPatrolUnit boat)
        {
            insetBoat = boat; insetRemaining = InsetSeconds;
            if (!insetCamera)
            {
                insetTexture = new RenderTexture(512, 288, 24) { name = "CM02 launch inset" };
                insetTexture.Create();
                var go = new GameObject("CM02 / launch inset camera", typeof(Camera));
                go.transform.SetParent(transform, false);
                insetCamera = go.GetComponent<Camera>();
                insetCamera.CopyFrom(view);
                insetCamera.enabled = false;
                insetCamera.targetTexture = insetTexture;
                insetCamera.rect = new Rect(0f, 0f, 1f, 1f);
                insetCamera.aspect = 512f / 288f;
                insetCamera.orthographic = true; insetCamera.orthographicSize = 23f;
                insetCamera.nearClipPlane = .3f; insetCamera.farClipPlane = 250f;
                insetCamera.depth = view.depth - 1f;
                insetCamera.ResetProjectionMatrix(); insetCamera.ResetWorldToCameraMatrix();
            }
            if (insetCamera)
            {
                Vector3 center = boat.transform.position + Vector3.up * 2f;
                Quaternion rotation = view.transform.rotation;
                insetCamera.transform.SetPositionAndRotation(center - rotation * Vector3.forward * 90f, rotation);
            }
        }

        private void TickInset(float dt)
        {
            insetRemaining = Mathf.Max(0f, insetRemaining - dt);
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
            cueActive = intercepted = passed = false; flashAge = -1f; cueAge = 0f;
            reviewBoats = null; usedCue = null; insetBoat = null; insetRemaining = 0f;
            if (insetCamera) insetCamera.enabled = false;
            RestoreLaunchVisuals();
            if (flash) flash.SetActive(false);
            if (model) { model.SetActive(false); model.transform.SetPositionAndRotation(parkedPosition, parkedRotation); }
        }

        private void OnDisable() { if (running) ResetReview(); }
        private void OnDestroy()
        {
            if (insetCamera) { insetCamera.enabled = false; insetCamera.targetTexture = null; Destroy(insetCamera.gameObject); }
            if (insetTexture) { insetTexture.Release(); Destroy(insetTexture); }
            RestoreLaunchVisuals();
            if (smoke != null) foreach (var puff in smoke) if (puff) Destroy(puff);
            if (smokeMaterial) Destroy(smokeMaterial);
            if (flash) Destroy(flash);
            if (flashMaterial) Destroy(flashMaterial);
        }

        private void OnGUI()
        {
            if (distances == null || MissionPause.IsTacticalMapPausedFor(gameObject.scene) || Event.current.type != EventType.Repaint) return;
            if (!running && launch.PatrolActive && !launch.FlightActive) return;
            if (running && showLaunchInset && insetRemaining > 0f && insetTexture)
            {
                float iw = Mathf.Min(320f, Screen.width * .28f), ih = iw * 9f / 16f;
                var box = new Rect(Screen.width - iw - 18f, 112f, iw + 8f, ih + 32f);
                GUI.Box(box, GUIContent.none);
                GUI.Label(new Rect(box.x + 4f, box.y + 2f, iw, 20f), "LIVE / " + sourceLabel);
                GUI.DrawTexture(new Rect(box.x + 4f, box.y + 24f, iw, ih), insetTexture, ScaleMode.StretchToFill);
            }
            if (label == null) label = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            float w = Mathf.Min(630f, Screen.width-24f);
            var r = new Rect((Screen.width-w)*.5f, 48f, w, 48f);
            string state = intercepted ? "INTERCEPTED (REVIEW)" : passed ? "PASSED (REVIEW)" :
                cueActive ? (cueAge < TurnSeconds ? "TURN / " : cueAge < LaunchBeat ? "PREP / " :
                    cueAge < VisualEnd ? "DEPARTURE / " : "STORY CUE / ") + sourceLabel : running ? $"{elapsed:F1} / {duration:F0}s" : "READY";
            string test = testBoat < 0 ? "LIVE BOATS" : testBoat == 0 ? "NO BOATS (TEST)" : $"BOAT {testBoat} ONLY (TEST)";
            GUI.Box(r, GUIContent.none);
            GUI.Label(new Rect(r.x,r.y,r.width,24), $"CM02 | {state} | {test} | INV {(invulnerable ? "ON" : "OFF")}", label);
            GUI.Label(new Rect(r.x,r.y+24,r.width,24), "F6 inset / F7 source / F8 replay / F9 camera / F10 INV / R reset", label);
        }
#endif
    }
}
