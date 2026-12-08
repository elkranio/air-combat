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
        [Header("Timed sortie playtest (Editor)")]
        [SerializeField, Min(0f)] private float sortieLaunchDelay = 150f;
        [SerializeField, Min(1f)] private float sortieVisualSeconds = 30f;
        [Header("Fictional review event / picture in picture")]
        [SerializeField, Min(1f)] private float storyZoneRadius = 900f;
        [SerializeField, Min(3.2f)] private float reviewResolveSeconds = 3.2f;
        [SerializeField] private bool showLaunchInset = true;

        internal M04AirfieldLaunch ObjectiveAirfield => launch;
        internal MissionObjectiveRow ReadPrimaryObjective()
        {
#if UNITY_EDITOR
            if (isActiveAndEnabled && distances != null && launch && launch.SortieActive)
            {
                if (!running || !timedReview)
                    return new MissionObjectiveRow("Protect Flamingo", MissionObjectiveState.Active,
                        $"LAUNCH {Mathf.CeilToInt(Mathf.Max(0f, sortieLaunchDelay - launch.FlightElapsed))}s");
                if (intercepted) return new MissionObjectiveRow("Protect Flamingo", MissionObjectiveState.Failed, "LOST");
                if (passed) return new MissionObjectiveRow("Protect Flamingo", MissionObjectiveState.Complete, "ARRIVED");
                return new MissionObjectiveRow("Protect Flamingo", MissionObjectiveState.Active,
                    $"{(cueActive ? "AT RISK" : "ETA")} {Mathf.CeilToInt(Mathf.Max(0f, VisualDuration - elapsed))}s");
            }
#endif
            return new MissionObjectiveRow("Protect Flamingo", MissionObjectiveState.Unavailable);
        }

#if UNITY_EDITOR
        private ArcadeCameraFollow follow;
        private bool running, cameraOwned, followWasEnabled, airborneReview;
        private bool invulnerable, cueActive, intercepted, passed;
        private bool timedReview;
        private int seenSortie = -1;
        private float VisualDuration => Mathf.Max(1f, timedReview ? sortieVisualSeconds : duration);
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
        // Fixed artistic height for the review clip, not terrain-following.
        private const float ScenicArcHeight = 32f;
        private sealed class LaunchPose
        {
            public Transform swivel, display;
            public Quaternion rest, facing;
            public bool wasVisible, detached;
        }
        private readonly List<LaunchPose> launchPoses = new List<LaunchPose>();
        private LaunchPose launchPose;
        private GameObject departingProp;
        private bool followDeparture, slowReview;
        private float cueDuration, cueTimelineEnd;
        private Vector3 clipEnd;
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
            if (distances == null) return;
            // Retry is owned by the airfield/encounter, including Skip Takeoff.
            if (seenSortie != launch.SortieRevision)
            {
                if (running) ResetReview();
                seenSortie = launch.SortieRevision;
            }
            var keys = Application.isFocused ? Keyboard.current : null;
            if ((!timedReview && keys != null && keys.rKey.wasPressedThisFrame) ||
                (running && airborneReview && !launch.SortieActive) ||
                (!launch.SortieActive && (launch.PatrolActive || (keys != null && keys.wKey.wasPressedThisFrame))))
            { if (running) ResetReview(); return; }
            if (MissionPause.IsTacticalMapPausedFor(gameObject.scene)) return;
            if (keys != null && keys.f6Key.wasPressedThisFrame) showLaunchInset = !showLaunchInset;
            if (launch.SortieActive)
            {
                // Reuse the sortie clock, including recovery before story resolution.
                if (!running && launch.FlightElapsed >= Mathf.Max(0f, sortieLaunchDelay))
                {
                    BeginReview(true);
                    return;
                }
            }
            else if (keys != null)
            {
                if (keys.f10Key.wasPressedThisFrame) invulnerable = !invulnerable;
                if (keys.f7Key.wasPressedThisFrame && (!running || intercepted || passed))
                    testBoat = testBoat >= 7 ? -1 : testBoat + 1;
                if (keys.f8Key.wasPressedThisFrame) BeginReview(false);
            }
            if (!running) return;
            if (!timedReview && keys != null)
            {
                if (keys.f9Key.wasPressedThisFrame)
                { if (cameraOwned) RestoreCamera(); else TakeCamera(); }
                if (!airborneReview && keys.f4Key.wasPressedThisFrame) slowReview = !slowReview;
                if (keys.f5Key.wasPressedThisFrame && cameraOwned) followDeparture = !followDeparture;
            }
            float dt = Time.deltaTime * (!airborneReview && slowReview ? .25f : 1f);
            if (dt <= 0f) return;
            if (!intercepted && !passed)
            {
                // Keep both decorative animations on the same review clock.
                float step = cueActive ? Mathf.Min(dt, Mathf.Max(0f, cueDuration - cueAge)) : dt;
                elapsed = Mathf.Min(VisualDuration, elapsed + step);
                Pose(elapsed / VisualDuration);
                TickStoryCue(step);
                if (!intercepted && !cueActive && elapsed >= VisualDuration) passed = true;
                if (timedReview && (intercepted || passed)) insetRemaining = InsetSeconds;
            }
            TickFlash(dt);
            TickInset(dt);
        }

        private void LateUpdate()
        {
            if (!running) return;
            // Launch transitions happen in the encounter's LateUpdate.
            if ((!airborneReview && launch.PatrolActive) || (airborneReview && !launch.SortieActive))
            { ResetReview(); return; }
            bool paused = MissionPause.IsTacticalMapPausedFor(gameObject.scene);
            if (cameraOwned && view && model && !paused)
            {
                // Optional inspection camera. After the prop is removed, return to CM02.
                Vector3 center = followDeparture && departingProp
                    ? departingProp.transform.position : model.transform.position;
                view.transform.SetPositionAndRotation(center + cameraOffset, cameraRotation);
            }
            if (insetCamera)
            {
                insetCamera.enabled = !paused && showLaunchInset && InsetVisible;
                if (insetCamera.enabled && timedReview && model)
                {
                    // Track the decorative Flamingo, even when hidden for the
                    // terminal flash. Keep the main pilot view untouched.
                    Vector3 center = model.transform.position;
                    Quaternion rotation = view.transform.rotation;
                    insetCamera.transform.SetPositionAndRotation(center - rotation * Vector3.forward * 120f, rotation);
                }
                else if (insetCamera.enabled && insetBoat && insetBoat.IsAlive)
                {
                    Vector3 center = insetBoat.transform.position + Vector3.up * 2f;
                    Quaternion rotation = view.transform.rotation;
                    insetCamera.transform.SetPositionAndRotation(center - rotation * Vector3.forward * 90f, rotation);
                }
            }
        }

        private void BeginReview(bool scheduled)
        {
            if (running) ResetReview();
            timedReview = scheduled;
            if (timedReview)
            {
                // The actual sortie always uses normal game rules, not parked debug modes.
                testBoat = -1; invulnerable = false;
            }
            elapsed = 0f; running = true; airborneReview = launch.SortieActive;
            cueActive = intercepted = passed = false;
            sourceLabel = ""; cueAge = 0f;
            // Stable IDs across this run; never allow a dead boat to start a cue.
            reviewBoats = GetComponentsInChildren<ShipPatrolUnit>(true);
            Array.Sort(reviewBoats, (a,b) => string.CompareOrdinal(a.name,b.name));
            usedCue = new bool[reviewBoats.Length];
            Pose(0f); model.SetActive(true);
            if (timedReview)
            {
                EnsureInset();
                insetCamera.orthographicSize = 45f;
                insetRemaining = 0f;
            }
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
                if (elapsed >= VisualDuration) return;
                int index = SelectStorySource();
                if (index < 0) return;
                usedCue[index] = true;
                var boat = reviewBoats[index];
                cueActive = true; cueAge = 0f; sourceLabel = boat.name;
                // The end of the clip is another keyframe of the already-authored
                // CM02 timeline, captured once. This is cinematic animation only.
                cueDuration = Mathf.Max(3.2f, reviewResolveSeconds);
                cueTimelineEnd = Mathf.Min(VisualDuration, elapsed + cueDuration);
                clipEnd = SampleTimeline(cueTimelineEnd / VisualDuration, out _);
                BeginLaunchVisual(boat);
                BeginInset(boat);
                return;
            }
            cueAge = Mathf.Min(cueDuration, cueAge + dt);
            if (cueAge >= cueDuration - .0001f)
            {
                cueAge = cueDuration;
                elapsed = cueTimelineEnd;
                Pose(elapsed / VisualDuration);
            }
            TickLaunchVisual();
            if (cueAge >= cueDuration)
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
                    // A single mesh-only actor for the entire cinematic clip.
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
            if (departingProp) PoseDepartureClip();
        }

        private void PoseDepartureClip()
        {
            var prop = departingProp.transform;
            // Preserve the accepted local launch shot exactly. The remainder is
            // a single authored interpolation between two fixed scenic keyframes.
            // No guidance, physics, collision queries or live target tracking.
            Vector3 join = departureOrigin + departureDirection * 52f + Vector3.up * 8f;
            if (cueAge <= VisualEnd)
            {
                float t = Mathf.Clamp01((cueAge - LaunchBeat) / DepartureSeconds);
                Vector3 travel = departureDirection * (52f * t * t) + Vector3.up * (8f * t);
                prop.SetPositionAndRotation(departureOrigin + travel, departureRotation);
                return;
            }

            float u = Mathf.InverseLerp(VisualEnd, cueDuration, cueAge);
            // Raised scenic arc: intentionally artistic, with no terrain sampling.
            Vector3 a = join;
            Vector3 b = join + departureDirection * 24f + Vector3.up * 12f;
            Vector3 c = Vector3.Lerp(join, clipEnd, .78f);
            c.y = Mathf.Max(ScenicArcHeight, Mathf.Max(join.y, clipEnd.y) + 12f);
            Vector3 d = clipEnd;
            float v = 1f - u;
            Vector3 position = v*v*v*a + 3f*v*v*u*b + 3f*v*u*u*c + u*u*u*d;
            Vector3 tangent = v*v*(b-a) + 2f*v*u*(c-b) + u*u*(d-c);
            Quaternion facing = tangent.sqrMagnitude > .001f
                ? Quaternion.LookRotation(tangent, Vector3.up) : departureRotation;
            // Blend the cosmetic orientation at the joint; no position cut.
            Quaternion rotation = Quaternion.Slerp(departureRotation, facing,
                Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u * 5f)));
            prop.SetPositionAndRotation(position, rotation);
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
            departingProp = null; HideSmoke();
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

        private bool InsetVisible => running && (timedReview ? (!intercepted && !passed) || insetRemaining > 0f : insetRemaining > 0f);

        private void EnsureInset()
        {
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
        }

        private void BeginInset(ShipPatrolUnit boat)
        {
            // The authored boat animation still needs its source reference.
            insetBoat = boat;
            if (timedReview) return;
            EnsureInset();
            insetRemaining = InsetSeconds;
            if (insetCamera)
            {
                insetCamera.orthographicSize = 23f;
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
            Vector3 position = SampleTimeline(fraction, out Quaternion rotation);
            model.transform.SetPositionAndRotation(position, rotation);
        }

        private Vector3 SampleTimeline(float fraction, out Quaternion rotation)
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
            rotation = tangent.sqrMagnitude > .001f ? Quaternion.LookRotation(tangent) : model.transform.rotation;
            return Vector3.Lerp(frames[prev], frames[next], t);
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
            RestoreCamera(); running = false; timedReview = false; elapsed = 0f;
            cueActive = intercepted = passed = false; flashAge = -1f; cueAge = 0f;
            cueDuration = cueTimelineEnd = 0f; clipEnd = Vector3.zero; followDeparture = false;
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
            if (showLaunchInset && InsetVisible && insetTexture)
            {
                float iw = Mathf.Min(320f, Screen.width * .28f), ih = iw * 9f / 16f;
                var box = new Rect(Screen.width - iw - 18f, 112f, iw + 8f, ih + 32f);
                GUI.Box(box, GUIContent.none);
                string insetLabel = timedReview ? (intercepted ? "FLAMINGO / LOST" : passed ? "FLAMINGO / ARRIVED" : "LIVE / FLAMINGO") : "LIVE / " + sourceLabel;
                GUI.Label(new Rect(box.x + 4f, box.y + 2f, iw, 20f), insetLabel);
                GUI.DrawTexture(new Rect(box.x + 4f, box.y + 24f, iw, ih), insetTexture, ScaleMode.StretchToFill);
            }
            // The mission's shared panel owns live objective text; retain PiP
            // above and the parked standalone review below.
            if (launch.SortieActive && launch.GetComponent<M04ShipTrial>()) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            if (launch.SortieActive)
            {
                float width = Mathf.Min(500f, Screen.width - 24f);
                var missionBox = new Rect((Screen.width-width)*.5f, 48f, width, 34f);
                string missionStatus = !running
                    ? $"CM02 LAUNCH IN {Mathf.Max(0f, sortieLaunchDelay - launch.FlightElapsed):F1}s"
                    : intercepted ? "CM02 LOST / PRIMARY FAILED (TEST)"
                    : passed ? "CM02 ARRIVED / PRIMARY COMPLETE (TEST)"
                    : cueActive ? $"CM02 UNDER ATTACK / ARRIVAL IN {Mathf.Max(0f, VisualDuration - elapsed):F1}s"
                    : $"CM02 EN ROUTE / ARRIVAL IN {Mathf.Max(0f, VisualDuration - elapsed):F1}s";
                GUI.Box(missionBox, GUIContent.none);
                GUI.Label(missionBox, missionStatus, label);
                return;
            }
            float w = Mathf.Min(760f, Screen.width-24f);
            var r = new Rect((Screen.width-w)*.5f, 48f, w, 72f);
            string state = intercepted ? "INTERCEPTED (REVIEW)" : passed ? "PASSED (REVIEW)" :
                cueActive ? (cueAge < TurnSeconds ? "TURN / " : cueAge < LaunchBeat ? "PREP / " :
                    cueAge < VisualEnd ? "DEPARTURE / " : "FLIGHT CLIP / ") + sourceLabel : running ? $"{elapsed:F1} / {VisualDuration:F0}s" : "READY";
            string test = testBoat < 0 ? "LIVE BOATS" : testBoat == 0 ? "NO BOATS (TEST)" : $"BOAT {testBoat} ONLY (TEST)";
            GUI.Box(r, GUIContent.none);
            GUI.Label(new Rect(r.x,r.y,r.width,24), $"CM02 | {state} | {test} | INV {(invulnerable ? "ON" : "OFF")}", label);
            GUI.Label(new Rect(r.x,r.y+24,r.width,24), "F6 inset / F7 source / F8 replay / F9 camera / F10 INV / R reset", label);
            GUI.Label(new Rect(r.x,r.y+48,r.width,24),
                $"F4 parked slow review {(!airborneReview && slowReview ? "ON" : "OFF")} / F5 prop camera {(followDeparture && cameraOwned ? "ON" : "OFF")}", label);
        }
#endif
    }
}
